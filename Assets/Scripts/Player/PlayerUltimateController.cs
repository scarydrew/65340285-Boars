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
        private Texture2D _shockRingTex;
        private Texture2D _holySigilTex;
        private Texture2D _slashArcTex;
        private Transform _whirlwindBladesRoot;
        private Material _whirlwindBladeMat;
        private ParticleSystem _swirlPs;
        private ParticleSystem _knifeBurstPs;
        private float _knifeBurstTimer;
        private GameObject _mageFireRingRoot;
        private readonly List<GameObject> _mageFireEmitters = new List<GameObject>(3);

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
            GameEvents.OnSettingsChanged += HandleSettingsChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnMenuStateChanged -= HandleMenuState;
            GameEvents.OnDevToolsToggled -= HandleDevTools;
            GameEvents.OnAbilityChanged -= HandleAbilityChanged;
            GameEvents.OnSettingsChanged -= HandleSettingsChanged;
        }

        private void OnDestroy()
        {
            if (_auraRingMat != null) { Destroy(_auraRingMat); _auraRingMat = null; }
            if (_whirlwindBladeMat != null) { Destroy(_whirlwindBladeMat); _whirlwindBladeMat = null; }
        }

        private void Start()
        {
            Incremental.Feel.SpellVfxManager.EnsureInstance();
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
            _vfxRoot.transform.localPosition = new Vector3(0f, 0.10f, 0f);

            _shockRingTex = Resources.Load<Texture2D>("VFX/T_Vfx_ShockRing");
            _holySigilTex = Resources.Load<Texture2D>("VFX/T_Vfx_HolySigil");
            _slashArcTex  = Resources.Load<Texture2D>("VFX/T_Vfx_SlashArc");

            // 1. Crisp textured ground ring / Priest sacred sigil (~2.8-3.4m visual footprint, zero flat cylinder look!)
            var ringGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(ringGo.GetComponent<Collider>());
            ringGo.name = "UltimateGroundSigil";
            ringGo.transform.SetParent(_vfxRoot.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ringGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ringGo.transform.localScale = new Vector3(3.0f, 3.0f, 1f);
            _auraRingTransform = ringGo.transform;
            _auraRingRenderer = ringGo.GetComponent<MeshRenderer>();
            if (_auraRingRenderer != null)
            {
                _auraRingMat = RuntimeShaderUtil.CreateSafeMaterial(RuntimeShaderUtil.FindUnlit(), new Color(0.8f, 0.9f, 1.0f, 0.55f), 3040);
                if (_auraRingMat != null && _shockRingTex != null)
                {
                    _auraRingMat.mainTexture = _shockRingTex;
                    if (_auraRingMat.HasProperty("_BaseMap")) _auraRingMat.SetTexture("_BaseMap", _shockRingTex);
                }
                if (_auraRingMat != null) _auraRingRenderer.sharedMaterial = _auraRingMat;
                _auraRingRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _auraRingRenderer.receiveShadows = false;
            }

            // 1b. Warrior Whirlwind: 2 opposing spinning translucent horizontal crescent blades tightly around the hero!
            _whirlwindBladesRoot = new GameObject("WarriorWhirlwindBlades").transform;
            _whirlwindBladesRoot.SetParent(_vfxRoot.transform, false);
            _whirlwindBladesRoot.localPosition = new Vector3(0f, 0.85f, 0f);
            _whirlwindBladeMat = RuntimeShaderUtil.CreateSafeMaterial(RuntimeShaderUtil.FindUnlit(), new Color(0.84f, 0.93f, 1.0f, 0.68f), 3052);
            if (_whirlwindBladeMat != null && _slashArcTex != null)
            {
                _whirlwindBladeMat.mainTexture = _slashArcTex;
                if (_whirlwindBladeMat.HasProperty("_BaseMap")) _whirlwindBladeMat.SetTexture("_BaseMap", _slashArcTex);
            }
            for (int b = 0; b < 2; b++)
            {
                var blade = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(blade.GetComponent<Collider>());
                blade.name = $"WhirlwindArc_{b}";
                blade.transform.SetParent(_whirlwindBladesRoot, false);
                blade.transform.localPosition = new Vector3(0f, b * 0.14f - 0.07f, 0f);
                blade.transform.localRotation = Quaternion.Euler(90f, b * 180f, b == 0 ? 6f : -6f);
                blade.transform.localScale = new Vector3(3.1f, 3.1f, 1f);
                var bmr = blade.GetComponent<MeshRenderer>();
                if (bmr != null)
                {
                    if (_whirlwindBladeMat != null) bmr.sharedMaterial = _whirlwindBladeMat;
                    bmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    bmr.receiveShadows = false;
                }
            }
            _whirlwindBladesRoot.gameObject.SetActive(false);

            // 2. Orbiting / rising class aura particles using Nora Squad additive glow/star materials!
            var psGo = new GameObject("UltimateSwirlParticles");
            psGo.transform.SetParent(_vfxRoot.transform, false);
            psGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            _swirlPs = psGo.AddComponent<ParticleSystem>();
            var main = _swirlPs.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 1.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.30f);
            main.maxParticles = 32;
            var em = _swirlPs.emission;
            em.rateOverTime = 24f;
            var shape = _swirlPs.shape;
            shape.shapeType = ParticleSystemShapeType.Donut;
            shape.radius = 1.25f;
            shape.donutRadius = 0.22f;
            var vel = _swirlPs.velocityOverLifetime;
            vel.enabled = true;
            vel.orbitalY = new ParticleSystem.MinMaxCurve(3.5f);
            var colOver = _swirlPs.colorOverLifetime;
            colOver.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.25f), new GradientAlphaKey(0f, 1f) });
            colOver.color = grad;

            var psr = psGo.GetComponent<ParticleSystemRenderer>();
            if (glowAdditiveMat != null) psr.sharedMaterial = glowAdditiveMat;

            // 2b. Thief Fan of Knives: crisp radial throwing-dagger star burst emitter (tight 3m ring!)
            var knifeGo = new GameObject("ThiefFanOfKnivesPS");
            knifeGo.transform.SetParent(_vfxRoot.transform, false);
            knifeGo.transform.localPosition = new Vector3(0f, 0.92f, 0f);
            _knifeBurstPs = knifeGo.AddComponent<ParticleSystem>();
            _knifeBurstPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var kMain = _knifeBurstPs.main;
            kMain.loop = false;
            kMain.playOnAwake = false;
            kMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            kMain.startLifetime = 0.28f;
            kMain.startSpeed = 9.5f;
            kMain.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.36f);
            kMain.maxParticles = 40;
            var kEm = _knifeBurstPs.emission;
            kEm.enabled = false;
            var kCol = _knifeBurstPs.colorOverLifetime;
            kCol.enabled = true;
            kCol.color = grad;
            var kPsr = knifeGo.GetComponent<ParticleSystemRenderer>();
            if (kPsr != null)
            {
                kPsr.renderMode = ParticleSystemRenderMode.Stretch;
                kPsr.lengthScale = 3.2f;
                kPsr.velocityScale = 0.08f;
                if (starAdditiveMat != null) kPsr.sharedMaterial = starAdditiveMat;
                else if (glowAdditiveMat != null) kPsr.sharedMaterial = glowAdditiveMat;
            }

            // 3. Mage Inferno Nova: 3 subtle orbiting Glimvale PS_FireParticle flames hugging hero's feet!
            if (fireParticlePrefab != null)
            {
                _mageFireRingRoot = new GameObject("MageInfernoFireRing");
                _mageFireRingRoot.transform.SetParent(_vfxRoot.transform, false);
                _mageFireRingRoot.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                for (int i = 0; i < 3; i++)
                {
                    float ang = (i / 3f) * Mathf.PI * 2f;
                    var flame = Instantiate(fireParticlePrefab, _mageFireRingRoot.transform);
                    flame.name = $"InfernoOrbitFlame_{i}";
                    flame.transform.localPosition = new Vector3(Mathf.Cos(ang) * 1.15f, 0f, Mathf.Sin(ang) * 1.15f);
                    flame.transform.localScale = Vector3.one * 0.36f;
                    foreach (var ps in flame.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var m = ps.main;
                        m.simulationSpace = ParticleSystemSimulationSpace.Local;
                        m.maxParticles = 10;
                        var e = ps.emission;
                        e.rateOverTimeMultiplier *= 0.40f;
                    }
                    _mageFireEmitters.Add(flame);
                }
                _mageFireRingRoot.SetActive(false);
            }

            _vfxRoot.SetActive(false);
        }

        private void SetVfxActive(bool active, AbilityClassId cls)
        {
            if (_vfxRoot == null) return;
            _vfxRoot.SetActive(active);
            if (!active) return;

            bool lowVfx = GameSettings.LowVfxEnabled;
            Color c = GetClassColor(cls);

            if (_auraRingMat != null)
            {
                Texture2D targetTex = cls == AbilityClassId.Lightkeeper && _holySigilTex != null
                    ? _holySigilTex
                    : _shockRingTex;
                if (targetTex != null)
                {
                    _auraRingMat.mainTexture = targetTex;
                    if (_auraRingMat.HasProperty("_BaseMap")) _auraRingMat.SetTexture("_BaseMap", targetTex);
                }
                float alpha = cls == AbilityClassId.Lightkeeper ? 0.62f : 0.46f;
                _auraRingMat.color = new Color(c.r, c.g, c.b, lowVfx ? alpha * 0.65f : alpha);
            }

            if (_whirlwindBladesRoot != null)
                _whirlwindBladesRoot.gameObject.SetActive(cls == AbilityClassId.Vanguard && !lowVfx);

            if (_swirlPs != null)
            {
                var main = _swirlPs.main;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(c.r, c.g, c.b, 0.72f),
                    new Color(1f, 1f, 1f, 0.50f));
                main.gravityModifier = cls == AbilityClassId.Lightkeeper ? -0.35f : 0f;

                var em = _swirlPs.emission;
                em.rateOverTime = lowVfx ? 7f : 24f;

                var vel = _swirlPs.velocityOverLifetime;
                vel.orbitalY = cls switch
                {
                    AbilityClassId.Vanguard => new ParticleSystem.MinMaxCurve(6.8f),   // Fast whirlwind cyclone
                    AbilityClassId.Shadowhand => new ParticleSystem.MinMaxCurve(4.6f), // Swift dagger swirl
                    AbilityClassId.Arcanist => new ParticleSystem.MinMaxCurve(3.0f),   // Rolling firestorm
                    _ => new ParticleSystem.MinMaxCurve(1.1f)                          // Serene radiant rise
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

            if (_mageFireRingRoot != null)
                _mageFireRingRoot.SetActive(cls == AbilityClassId.Arcanist && !lowVfx);

            _knifeBurstTimer = 0.05f;
        }

        private void AnimateSubtleVfx(float dt)
        {
            if (_auraRingTransform != null)
            {
                float baseScale = _activeClass == AbilityClassId.Lightkeeper ? 3.5f : 2.9f;
                float pulse = 1.0f + Mathf.Sin(Time.time * 4.8f) * 0.07f;
                _auraRingTransform.localScale = new Vector3(baseScale * pulse, baseScale * pulse, 1f);
                float spinSpeed = _activeClass == AbilityClassId.Vanguard ? 240f : (_activeClass == AbilityClassId.Lightkeeper ? 28f : 110f);
                _auraRingTransform.Rotate(0f, 0f, spinSpeed * dt, Space.Self);
            }

            if (_whirlwindBladesRoot != null && _whirlwindBladesRoot.gameObject.activeSelf)
                _whirlwindBladesRoot.Rotate(0f, 620f * dt, 0f, Space.Self);

            if (_mageFireRingRoot != null && _mageFireRingRoot.activeSelf)
                _mageFireRingRoot.transform.Rotate(0f, 165f * dt, 0f, Space.Self);

            // Thief Fan of Knives periodic radial dagger bursts
            if (_activeClass == AbilityClassId.Shadowhand && _knifeBurstPs != null)
            {
                _knifeBurstTimer -= dt;
                if (_knifeBurstTimer <= 0f)
                {
                    bool lowVfx = GameSettings.LowVfxEnabled;
                    _knifeBurstTimer = lowVfx ? 0.50f : 0.26f;
                    int knives = lowVfx ? 5 : 10;
                    float offset = Random.Range(0f, Mathf.PI * 2f);
                    for (int i = 0; i < knives; i++)
                    {
                        float a = offset + (i / (float)knives) * Mathf.PI * 2f;
                        var ep = new ParticleSystem.EmitParams
                        {
                            position = new Vector3(Mathf.Cos(a) * 0.45f, 0f, Mathf.Sin(a) * 0.45f),
                            velocity = new Vector3(Mathf.Cos(a) * 9.5f, Random.Range(-0.4f, 0.5f), Mathf.Sin(a) * 9.5f),
                            startColor = i % 2 == 0 ? new Color(1.00f, 0.32f, 0.46f, 0.92f) : new Color(0.92f, 0.95f, 1.00f, 0.88f)
                        };
                        _knifeBurstPs.Emit(ep, 1);
                    }
                }
            }
        }

        private void HandleSettingsChanged()
        {
            if (_isActive)
                SetVfxActive(true, _activeClass);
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
