using System.Collections.Generic;
using Incremental.Core;
using Incremental.Progression;
using Incremental.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incremental.Player
{
    /// <summary>
    /// Castable 5-Rank Class Ultimate Controller ([R]) for Warrior (Whirlwind), Thief (Fan of Knives),
    /// Mage (Inferno Nova), and Priest (Consecration):
    /// - Covers the player's full max Cleave area as you sprint through boars hands-free!
    /// - Exact 5-rank durations & post-expiration cooldowns:
    ///     R1: 5s / 30s CD · R2: 10s / 25s CD · R3: 15s / 20s CD · R4: 20s / 10s CD · R5: 30s / 5s CD
    /// - Subtle, non-cluttering asset-pack spell VFX tightly hugging the hero while the actual AoE reaches wide.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class PlayerUltimateController : MonoBehaviour
    {
        public static PlayerUltimateController Instance { get; private set; }
        public static bool IsUltimateTicking { get; private set; }

        [Header("Asset-Pack Spell VFX References")]
        public Material glowAdditiveMat;
        public Material starAdditiveMat;
        public GameObject fireParticlePrefab;

        private bool _menuOpen = true;
        private bool _devToolsOpen;
        private bool _isActive;
        private float _activeRemaining;
        private float _cooldownRemaining;
        private float _pendingCooldown;
        private float _tickTimer;
        private AbilityClassId _activeClass = AbilityClassId.Vanguard;

        private GameObject _vfxRoot;
        private Transform _auraRingTransform;
        private MeshRenderer _auraRingRenderer;
        private Material _auraRingMat;
        private ParticleSystem _swirlPs;
        private GameObject _mageFireVfx;

        private readonly Collider[] _hitBuffer = new Collider[1024];
        private readonly HashSet<HitTargetBase> _seen = new HashSet<HitTargetBase>(256);

        private bool _lastBroadcastUnlocked;
        private string _lastBroadcastName;
        private bool _lastBroadcastActive;
        private int _lastBroadcastActiveSec = -1;
        private int _lastBroadcastCdSec = -1;

        public bool IsActive => _isActive;
        public float ActiveRemaining => _activeRemaining;
        public float CooldownRemaining => _cooldownRemaining;

        private void Awake()
        {
            Instance = this;
            BuildSubtleVfxRig();
        }

        private void OnEnable()
        {
            GameEvents.OnMenuStateChanged += HandleMenuState;
            GameEvents.OnDevToolsToggled += HandleDevTools;
            GameEvents.OnAbilityChanged += HandleAbilityChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnMenuStateChanged -= HandleMenuState;
            GameEvents.OnDevToolsToggled -= HandleDevTools;
            GameEvents.OnAbilityChanged -= HandleAbilityChanged;
        }

        private void OnDestroy()
        {
            if (_auraRingMat != null)
            {
                Destroy(_auraRingMat);
                _auraRingMat = null;
            }
        }

        private void Start()
        {
            BroadcastUltimateHud(force: true);
        }

        public void ResetState()
        {
            _isActive = false;
            _activeRemaining = 0f;
            _cooldownRemaining = 0f;
            _pendingCooldown = 0f;
            _tickTimer = 0f;
            SetVfxActive(false, _activeClass);
            BroadcastUltimateHud(force: true);
        }

        public static bool GetBestUnlockedUltimate(GameState state, out AbilityClassId bestClass, out int bestRank, out string displayName)
        {
            return GetUltimateSummary(state, out bestClass, out bestRank, out _, out displayName, out _);
        }

        /// <summary>
        /// Unified [R] multi-ultimate resolution:
        /// - The highest-ranked Ultimate sets base Duration & Cooldown (zero cooldown mismatch!).
        /// - Every rank invested in secondary Ultimates adds +0.5s bonus active duration AND scales that class's
        ///   unique effect linearly from Rank 1 to Rank 5!
        /// </summary>
        public static bool GetUltimateSummary(
            GameState state,
            out AbilityClassId primaryClass,
            out int highestRank,
            out int secondaryRanks,
            out string displayName,
            out int unlockedCount)
        {
            primaryClass = AbilityClassId.Vanguard;
            highestRank = 0;
            secondaryRanks = 0;
            displayName = "Ultimate";
            unlockedCount = 0;
            if (state == null) return false;

            int rWar = state.GetAbilityRank(AbilityCatalog.UltWarriorWhirlwind);
            int rThi = state.GetAbilityRank(AbilityCatalog.UltThiefFanOfKnives);
            int rMag = state.GetAbilityRank(AbilityCatalog.UltMageInfernoNova);
            int rPri = state.GetAbilityRank(AbilityCatalog.UltPriestConsecration);

            if (rWar > 0) unlockedCount++;
            if (rThi > 0) unlockedCount++;
            if (rMag > 0) unlockedCount++;
            if (rPri > 0) unlockedCount++;

            if (rWar > highestRank) { highestRank = rWar; primaryClass = AbilityClassId.Vanguard; displayName = "Whirlwind"; }
            if (rThi > highestRank) { highestRank = rThi; primaryClass = AbilityClassId.Shadowhand; displayName = "Fan of Knives"; }
            if (rMag > highestRank) { highestRank = rMag; primaryClass = AbilityClassId.Arcanist; displayName = "Inferno Nova"; }
            if (rPri > highestRank) { highestRank = rPri; primaryClass = AbilityClassId.Lightkeeper; displayName = "Consecration"; }

            int totalRanks = rWar + rThi + rMag + rPri;
            secondaryRanks = Mathf.Max(0, totalRanks - highestRank);

            if (unlockedCount > 1)
                displayName = $"{displayName} +{unlockedCount - 1}";

            return highestRank > 0;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            var state = GameState.Instance;

            if (_isActive)
            {
                bool dead = PlayerVitals.Instance != null && PlayerVitals.Instance.IsDead;
                if (dead)
                {
                    EndActiveCast();
                    return;
                }

                if (!_menuOpen && !_devToolsOpen)
                {
                    _activeRemaining -= dt;
                    AnimateSubtleVfx(dt);

                    // Priest Consecration restores HP & Stamina scaled by rank (1-5 -> 2%..10%/s)!
                    int rPri = state != null ? state.GetAbilityRank(AbilityCatalog.UltPriestConsecration) : 0;
                    if (rPri > 0 && PlayerVitals.Instance != null)
                        PlayerVitals.Instance.RestoreFromUltimate(dt, rPri);

                    // Thief Fan of Knives accelerates pulse cadence per rank (0.34s down to 0.20s at R5)!
                    int rThi = state != null ? state.GetAbilityRank(AbilityCatalog.UltThiefFanOfKnives) : 0;
                    float tickInterval = rThi > 0 ? Mathf.Max(0.20f, 0.34f - 0.028f * rThi) : 0.34f;
                    _tickTimer -= dt;
                    if (_tickTimer <= 0f)
                    {
                        _tickTimer = tickInterval;
                        PerformUltimatePulse(state);
                    }

                    if (_activeRemaining <= 0f)
                        EndActiveCast();
                }
            }
            else if (_cooldownRemaining > 0f)
            {
                if (!_menuOpen && !_devToolsOpen)
                    _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - dt);
            }

            if (!_menuOpen && !_devToolsOpen && (PlayerVitals.Instance == null || !PlayerVitals.Instance.IsDead))
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                    TryCastUltimate();
            }

            BroadcastUltimateHud(force: false);
        }

        public bool TryCastUltimate()
        {
            var state = GameState.Instance;
            if (!GetUltimateSummary(state, out AbilityClassId cls, out int rank, out int secondaryRanks, out string ultName, out _))
                return false;

            if (_isActive) return false;

            if (_cooldownRemaining > 0.1f)
            {
                GameEvents.RaiseFloatingText(transform.position + Vector3.up * 2.25f,
                    $"{ultName} Ready in {Mathf.CeilToInt(_cooldownRemaining)}s", Palette.StaminaWarm, false);
                return false;
            }

            // Highest rank sets Duration & Cooldown; secondary ultimate ranks add +0.5s bonus duration each!
            (float baseDur, float cd) = AbilityCatalog.GetUltimateDurationAndCooldown(rank);
            float dur = baseDur + secondaryRanks * 0.5f;
            if (StatCalculator.DevZeroRecallCooldown) cd = 1.0f;

            _activeClass = cls;
            _isActive = true;
            _activeRemaining = dur;
            _pendingCooldown = cd;
            _tickTimer = 0.05f; // Immediate first pulse!

            SetVfxActive(true, cls);
            string durLabel = Mathf.Abs(dur - Mathf.Round(dur)) > 0.05f ? $"{dur:0.0}s" : $"{dur:0}s";
            GameEvents.RaiseFloatingText(transform.position + Vector3.up * 2.4f,
                $"{ultName.ToUpperInvariant()}! ({durLabel})", GetClassColor(cls), true);
            BroadcastUltimateHud(force: true);
            return true;
        }

        private void EndActiveCast()
        {
            _isActive = false;
            _activeRemaining = 0f;
            _cooldownRemaining = _pendingCooldown;
            SetVfxActive(false, _activeClass);
            BroadcastUltimateHud(force: true);
        }

        private void PerformUltimatePulse(GameState state)
        {
            if (state == null) return;

            int rWar = state.GetAbilityRank(AbilityCatalog.UltWarriorWhirlwind);
            int rThi = state.GetAbilityRank(AbilityCatalog.UltThiefFanOfKnives);
            int rMag = state.GetAbilityRank(AbilityCatalog.UltMageInfernoNova);

            // Actual AoE radius matches the player's full max Cleave area (Mage Inferno Nova scales +8%..+40% radius!)
            float radius = Mathf.Max(10.0f, StatCalculator.GetCleaveReachRadius(state));
            if (rMag > 0) radius *= (1.0f + 0.08f * rMag);

            // Warrior Whirlwind scales +10%..+50% Ultimate Damage!
            double warMult = rWar > 0 ? (1.0 + 0.10 * rWar) : 1.0;
            double baseBoarDmg = StatCalculator.GetDamageAgainst(state, TargetKind.Boar, out string usedGear) * warMult;

            // Thief Fan of Knives scales +6%..+30% Crit Chance!
            float critChance = Mathf.Clamp(StatCalculator.GetCritChance(state) + (rThi > 0 ? 0.06f * rThi : 0f), 0f, 0.98f);
            double critMult = StatCalculator.GetCritMultiplier(state);

            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.8f, radius, _hitBuffer);
            _seen.Clear();

            IsUltimateTicking = true;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    var col = _hitBuffer[i];
                    if (col == null) continue;
                    var target = col.GetComponentInParent<HitTargetBase>();
                    if (target == null || !target.IsAlive || target.Kind != TargetKind.Boar || !_seen.Add(target))
                        continue;

                    bool isCrit = Random.value < critChance;
                    double finalDmg = isCrit
                        ? System.Math.Max(baseBoarDmg + 1.0, System.Math.Round(baseBoarDmg * critMult))
                        : System.Math.Max(1.0, System.Math.Round(baseBoarDmg));

                    Vector3 dir = target.transform.position - transform.position;
                    dir.y = 0f;
                    dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
                    target.ApplyHit(finalDmg, isCrit, dir, usedGear);
                }
            }
            finally
            {
                IsUltimateTicking = false;
            }
        }

        private void BuildSubtleVfxRig()
        {
            _vfxRoot = new GameObject("ClassUltimateVFX");
            _vfxRoot.transform.SetParent(transform, false);
            _vfxRoot.transform.localPosition = new Vector3(0f, 0.08f, 0f);

            // 1. Subtle translucent ring closely hugging the hero (~2.2m visual footprint, never clutters the screen!)
            var ringGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ringGo.GetComponent<Collider>());
            ringGo.name = "UltimateGroundHalo";
            ringGo.transform.SetParent(_vfxRoot.transform, false);
            ringGo.transform.localPosition = Vector3.zero;
            ringGo.transform.localScale = new Vector3(2.4f, 0.012f, 2.4f);
            _auraRingTransform = ringGo.transform;
            _auraRingRenderer = ringGo.GetComponent<MeshRenderer>();
            if (_auraRingRenderer != null)
            {
                Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                _auraRingMat = new Material(sh);
                _auraRingMat.color = new Color(0.8f, 0.9f, 1.0f, 0.22f);
                _auraRingMat.renderQueue = 3040;
                _auraRingRenderer.sharedMaterial = _auraRingMat;
                _auraRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // 2. Subtle orbiting spell particles using Nora Squad additive glow/star materials!
            var psGo = new GameObject("UltimateSwirlParticles");
            psGo.transform.SetParent(_vfxRoot.transform, false);
            psGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            _swirlPs = psGo.AddComponent<ParticleSystem>();
            var main = _swirlPs.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.maxParticles = 28;
            var em = _swirlPs.emission;
            em.rateOverTime = 22f;
            var shape = _swirlPs.shape;
            shape.shapeType = ParticleSystemShapeType.Donut;
            shape.radius = 1.15f;
            shape.donutRadius = 0.22f;
            var vel = _swirlPs.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(3.5f);
            var colOver = _swirlPs.colorOverLifetime;
            colOver.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colOver.color = grad;

            var psr = psGo.GetComponent<ParticleSystemRenderer>();
            if (glowAdditiveMat != null) psr.sharedMaterial = glowAdditiveMat;

            // 3. Optional subtle fire ring accent for Mage Inferno Nova using Glimvale PS_FireParticle
            if (fireParticlePrefab != null)
            {
                _mageFireVfx = Instantiate(fireParticlePrefab, _vfxRoot.transform);
                _mageFireVfx.name = "MageInfernoAccent";
                _mageFireVfx.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                _mageFireVfx.transform.localScale = Vector3.one * 0.42f;
                foreach (var ps in _mageFireVfx.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var m = ps.main;
                    m.simulationSpace = ParticleSystemSimulationSpace.Local;
                    m.maxParticles = 14;
                    var e = ps.emission;
                    e.rateOverTimeMultiplier *= 0.45f;
                }
                _mageFireVfx.SetActive(false);
            }

            _vfxRoot.SetActive(false);
        }

        private void SetVfxActive(bool active, AbilityClassId cls)
        {
            if (_vfxRoot == null) return;
            _vfxRoot.SetActive(active);
            if (!active) return;

            Color c = GetClassColor(cls);
            if (_auraRingMat != null)
                _auraRingMat.color = new Color(c.r, c.g, c.b, 0.22f);

            if (_swirlPs != null)
            {
                var main = _swirlPs.main;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(c.r, c.g, c.b, 0.65f),
                    new Color(1f, 1f, 1f, 0.45f));

                var vel = _swirlPs.velocityOverLifetime;
                vel.orbitalY = cls switch
                {
                    AbilityClassId.Vanguard => new ParticleSystem.MinMaxCurve(6.0f),   // Fast whirlwind spin
                    AbilityClassId.Shadowhand => new ParticleSystem.MinMaxCurve(4.2f), // Swift dagger swirl
                    AbilityClassId.Arcanist => new ParticleSystem.MinMaxCurve(2.8f),   // Rolling firestorm
                    _ => new ParticleSystem.MinMaxCurve(1.4f)                          // Serene radiant rise
                };

                var psr = _swirlPs.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    if ((cls == AbilityClassId.Shadowhand || cls == AbilityClassId.Lightkeeper) && starAdditiveMat != null)
                        psr.sharedMaterial = starAdditiveMat;
                    else if (glowAdditiveMat != null)
                        psr.sharedMaterial = glowAdditiveMat;
                }
            }

            if (_mageFireVfx != null)
                _mageFireVfx.SetActive(cls == AbilityClassId.Arcanist);
        }

        private void AnimateSubtleVfx(float dt)
        {
            if (_auraRingTransform == null) return;
            float pulse = 1.0f + Mathf.Sin(Time.time * 5.2f) * 0.08f;
            _auraRingTransform.localScale = new Vector3(2.4f * pulse, 0.012f, 2.4f * pulse);
            _auraRingTransform.Rotate(0f, 140f * dt, 0f, Space.Self);
        }

        private static Color GetClassColor(AbilityClassId cls) => cls switch
        {
            AbilityClassId.Vanguard => new Color(0.75f, 0.88f, 1.00f),   // Steel Whirlwind
            AbilityClassId.Shadowhand => new Color(1.00f, 0.38f, 0.48f), // Crimson Fan of Knives
            AbilityClassId.Arcanist => new Color(1.00f, 0.56f, 0.16f),   // Blazing Inferno Nova
            _ => new Color(1.00f, 0.90f, 0.44f)                          // Golden Consecration
        };

        private void BroadcastUltimateHud(bool force)
        {
            bool unlocked = GetBestUnlockedUltimate(GameState.Instance, out _, out _, out string ultName);
            int actSec = _isActive ? Mathf.CeilToInt(_activeRemaining) : 0;
            int cdSec = (!_isActive && _cooldownRemaining > 0.05f) ? Mathf.CeilToInt(_cooldownRemaining) : 0;

            if (!force && unlocked == _lastBroadcastUnlocked && ultName == _lastBroadcastName &&
                _isActive == _lastBroadcastActive && actSec == _lastBroadcastActiveSec && cdSec == _lastBroadcastCdSec)
                return;

            _lastBroadcastUnlocked = unlocked;
            _lastBroadcastName = ultName;
            _lastBroadcastActive = _isActive;
            _lastBroadcastActiveSec = actSec;
            _lastBroadcastCdSec = cdSec;

            GameEvents.RaiseUltimateStateChanged(unlocked, ultName, _isActive, _activeRemaining, _cooldownRemaining);
        }

        private void HandleMenuState(ActiveMenu menu) => _menuOpen = menu != ActiveMenu.None;
        private void HandleDevTools(bool open) => _devToolsOpen = open;
        private void HandleAbilityChanged(string _) => BroadcastUltimateHud(force: true);
    }
}
