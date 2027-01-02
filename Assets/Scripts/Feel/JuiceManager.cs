using System.Collections;
using Incremental.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace Incremental.Feel
{
    /// <summary>
    /// Single manager for hitstop, Cinemachine impulse camera shake, and color-coded hit/level-up bursts.
    /// </summary>
    public sealed class JuiceManager : MonoBehaviour
    {
        [Header("Camera Impulse")]
        [SerializeField] private CinemachineImpulseSource impulseSource;

        [Header("Particle Burst")]
        [SerializeField] private Material particleMaterial;

        private ParticleSystem _burstPs;
        private float _hitstopRemaining;
        private bool _hitstopActive;
        private float _lastHitShakeTime = -10f;
        private float _lastHitstopTime = -10f;
        private int _lastBurstFrame = -1;
        private int _burstsThisFrame;
        private Incremental.World.CampWorkTable _cachedWorkTable;

        private void Awake()
        {
            if (impulseSource == null)
                impulseSource = GetComponent<CinemachineImpulseSource>();

            BuildBurstParticleSystem();
        }

        private void OnEnable()
        {
            GameEvents.OnTargetHit += HandleTargetHit;
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnPlayerCollapsed += HandlePlayerCollapsed;
            GameEvents.OnDeathLootRecovered += HandleDeathLootRecovered;
            GameEvents.OnBossPhaseChanged += HandleBossPhaseChanged;
            GameEvents.OnBossAbilityTriggered += HandleBossAbilityTriggered;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnCampUpgraded += HandleCampUpgraded;
        }

        private void OnDisable()
        {
            GameEvents.OnTargetHit -= HandleTargetHit;
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnPlayerCollapsed -= HandlePlayerCollapsed;
            GameEvents.OnDeathLootRecovered -= HandleDeathLootRecovered;
            GameEvents.OnBossPhaseChanged -= HandleBossPhaseChanged;
            GameEvents.OnBossAbilityTriggered -= HandleBossAbilityTriggered;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnCampUpgraded -= HandleCampUpgraded;
        }

        private void HandleTargetHit(HitEventData data)
        {
            float now = Time.unscaledTime;

            // Subtle, strictly throttled micro camera shake so wide cleaves, Pyroblast & Ultimates NEVER stack impulses!
            float shakeScale = GameSettings.ScreenShakeIntensity;
            bool suppressAbilityShake = Incremental.Player.PlayerUltimateController.IsUltimateTicking;
            if (!suppressAbilityShake && impulseSource != null && shakeScale > 0.01f && (now - _lastHitShakeTime) >= 0.22f)
            {
                _lastHitShakeTime = now;
                float force = (data.IsKill ? 0.11f : (data.IsCrit ? 0.09f : 0.045f)) * shakeScale;
                impulseSource.GenerateImpulseWithVelocity(new Vector3(
                    Random.Range(-0.35f, 0.35f), -0.55f, Random.Range(-0.35f, 0.35f)) * force);
            }

            // Cap hit particle bursts per frame so screen-wide AoEs stay crisp and clutter-free
            if (Time.frameCount != _lastBurstFrame)
            {
                _lastBurstFrame = Time.frameCount;
                _burstsThisFrame = 0;
            }
            int maxBursts = GameSettings.LowVfxEnabled ? 2 : 5;
            if (_burstsThisFrame < maxBursts)
            {
                _burstsThisFrame++;
                Color burstColor = data.IsCrit ? Palette.DamageCrit : data.Kind switch
                {
                    TargetKind.Boar => data.IsGolden ? Palette.GoldenBoar : Palette.MeatRed,
                    TargetKind.Tree => Palette.WoodBrown,
                    _ => Palette.StoneGray
                };
                int count = data.IsKill ? 12 : (data.IsCrit ? 9 : 5);
                if (GameSettings.LowVfxEnabled) count = Mathf.Max(2, count / 3);
                EmitBurst(data.Position, burstColor, count, data.IsKill ? 4.4f : 3.0f);
            }

            // Brief throttled hitstop on manual crits/kills (skipped during passive Ultimate ticks so running feels buttery smooth!)
            if (!suppressAbilityShake && GameSettings.HitStopEnabled && (data.IsKill || data.IsCrit) && (now - _lastHitstopTime) >= 0.38f)
            {
                _lastHitstopTime = now;
                TriggerHitstop(data.IsKill ? 0.032f : 0.024f);
            }
        }

        private void HandlePlayerDamaged(double finalDmg, double rawDmg, float mitigatedFrac, Vector3 hitDir, string sourceName)
        {
            float shakeScale = GameSettings.ScreenShakeIntensity;
            if (impulseSource != null && shakeScale > 0.01f)
            {
                float force = 0.28f * shakeScale;
                impulseSource.GenerateImpulseWithVelocity(new Vector3(hitDir.x, -0.45f, hitDir.z) * force);
            }
            var player = Incremental.World.WorldSpawner.PlayerTransform;
            if (player != null)
                EmitBurst(player.position + Vector3.up * 1.1f, new Color(0.95f, 0.20f, 0.16f), 10, 3.8f);
        }

        private void HandlePlayerCollapsed(Vector3 deathPos, int droppedCount)
        {
            float shakeScale = GameSettings.ScreenShakeIntensity;
            if (impulseSource != null && shakeScale > 0.01f)
                impulseSource.GenerateImpulseWithVelocity(Vector3.down * (0.55f * shakeScale));
            EmitBurst(deathPos + Vector3.up * 0.9f, new Color(0.95f, 0.22f, 0.16f), 26, 4.8f);
        }

        private void HandleDeathLootRecovered(int itemCount)
        {
            var player = Incremental.World.WorldSpawner.PlayerTransform;
            Vector3 pos = player != null ? player.position + Vector3.up * 1.2f : Vector3.up * 1.2f;
            EmitBurst(pos, Palette.XpGold, 24, 5.2f);
        }

        private void HandleBossPhaseChanged(int phase, string phaseTitle)
        {
            if (phase < 2) return;
            float shakeScale = GameSettings.ScreenShakeIntensity;
            if (impulseSource != null && shakeScale > 0.01f)
                impulseSource.GenerateImpulseWithVelocity(Vector3.down * (0.28f * shakeScale));
        }

        private void HandleBossAbilityTriggered(string abilityKind, Vector3 pos)
        {
            float shakeScale = GameSettings.ScreenShakeIntensity;
            if (impulseSource != null && shakeScale > 0.01f)
            {
                if (abilityKind == "aoe_blast" || abilityKind == "split_burst")
                    impulseSource.GenerateImpulseWithVelocity(Vector3.down * (0.22f * shakeScale));
                else if (abilityKind == "charge_dash")
                    impulseSource.GenerateImpulseWithVelocity(new Vector3(Random.Range(-0.2f, 0.2f), -0.18f, Random.Range(-0.2f, 0.2f)) * shakeScale);
            }
            if (abilityKind == "split_pop")
                EmitBurst(pos + Vector3.up * 0.7f, Palette.XpGold, 10, 4.2f);
        }

        private void HandleLevelUp(int newLevel)
        {
            float shakeScale = GameSettings.ScreenShakeIntensity;
            if (impulseSource != null && shakeScale > 0.01f)
                impulseSource.GenerateImpulseWithVelocity(Vector3.up * (0.10f * shakeScale));

            var player = Incremental.World.WorldSpawner.PlayerTransform;
            Vector3 pos = player != null ? player.position + Vector3.up * 1.4f : Vector3.up * 1.4f;
            EmitBurst(pos, Palette.XpGold, 32, 6.2f);
            EmitBurst(pos, Palette.CampfireFlame, 18, 5.2f);
        }

        private void HandleCampUpgraded(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (_cachedWorkTable == null) _cachedWorkTable = FindAnyObjectByType<Incremental.World.CampWorkTable>();
            Vector3 pos = _cachedWorkTable != null ? _cachedWorkTable.transform.position + Vector3.up * 0.8f : Vector3.up;
            EmitBurst(pos, Palette.XpGold, 24, 5.0f);
            EmitBurst(pos, Palette.WorkTableWood, 16, 4.2f);
        }

        private void Update()
        {
            if (!_hitstopActive) return;
            _hitstopRemaining -= Time.unscaledDeltaTime;
            if (_hitstopRemaining <= 0f)
            {
                _hitstopActive = false;
                if (Time.timeScale > 0.001f) // Don't unpause if a modal/pause menu froze time!
                    Time.timeScale = 1f;
            }
        }

        private void TriggerHitstop(float durationUnscaled)
        {
            if (Time.timeScale <= 0.001f) return;
            _hitstopActive = true;
            _hitstopRemaining = durationUnscaled;
            Time.timeScale = 0.08f;
        }

        private void EmitBurst(Vector3 pos, Color color, int count, float speed)
        {
            if (_burstPs == null) return;
            _burstPs.transform.position = pos;
            var main = _burstPs.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.55f, speed);
            main.startColor = color;
            _burstPs.Emit(count);
        }

        private void BuildBurstParticleSystem()
        {
            var go = new GameObject("HitBurstParticles");
            go.transform.SetParent(transform, false);
            _burstPs = go.AddComponent<ParticleSystem>();
            _burstPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _burstPs.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.gravityModifier = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;

            var emission = _burstPs.emission;
            emission.enabled = false;

            var shape = _burstPs.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sizeOverLife = _burstPs.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var psRenderer = go.GetComponent<ParticleSystemRenderer>();
            psRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            psRenderer.mesh = cube.GetComponent<MeshFilter>().sharedMesh;
            Destroy(cube);

            if (particleMaterial != null)
            {
                psRenderer.sharedMaterial = particleMaterial;
            }
            else
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Sprites/Default");
                if (sh != null)
                    psRenderer.sharedMaterial = new Material(sh);
            }
        }
    }
}
