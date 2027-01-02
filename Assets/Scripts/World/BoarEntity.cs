using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using Incremental.Tuning;
using UnityEngine;
using UnityEngine.Rendering;

namespace Incremental.World
{
    /// <summary>
    /// Stylized Wild Boar with:
    /// - Passive-until-attacked retaliation AI (mini-charge lunge + hop back up, spicy on new tiers with Cleave,
    ///   instantly harmless once 1-shotted!).
    /// - Dramatic tier-by-tier size scaling & fur-masked URP reshading across Tiers 1..5.
    /// - Distance-culled Animator & staggered AI ticks + Split Horde mode for the Matryoshka Boss Finale!
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class BoarEntity : HitTargetBase
    {
        private enum RetaliationPhase
        {
            None,
            Chase,
            Windup,
            MiniCharge,
            HopBack,
            Cooldown
        }

        [Header("Packed Herd Behavior")]
        [SerializeField] private float wanderRadius = 1.05f;
        [SerializeField] private float wanderSpeed = 0.90f;
        [SerializeField] private float campKeepoutRadius = 15.2f;
        [SerializeField] private GameObject carcassPrefab;

        private const float AnimCullDistSq   = 28f * 28f;
        private const float ShadowCullDistSq = 34f * 34f;
        private const float AiCullDistSq     = 36f * 36f;
        private const float DeaggroDistSq    = 22f * 22f;
        private const int MaxActiveSplitAnimators = 40;
        private const int DormantChecksPerFrame = 256;

        private static int _activeSplitAnimatorCount;

        // Centralized partitioned boar registries: eliminates 5,000-9,700 per-frame MonoBehaviour.Update() calls!
        private static readonly System.Collections.Generic.List<BoarEntity> ActiveBoars =
            new System.Collections.Generic.List<BoarEntity>(512);
        private static readonly System.Collections.Generic.List<BoarEntity> DormantBoars =
            new System.Collections.Generic.List<BoarEntity>(5120);
        private static int _dormantScanCursor;

        // Pre-hashed Animator state IDs (zero per-transition StringToHash calls)
        private static readonly int HashIdle             = Animator.StringToHash("Idle");
        private static readonly int HashWalking          = Animator.StringToHash("Walking");
        private static readonly int HashRun              = Animator.StringToHash("Run");
        private static readonly int HashGetHit           = Animator.StringToHash("Get_Hit");
        private static readonly int HashDying            = Animator.StringToHash("Dying");
        private static readonly int HashAttackChargeGore = Animator.StringToHash("Attack_Charge_Gore");

        private int _regIndex = -1;
        private byte _regBucket; // 0 = unregistered, 1 = ActiveBoars, 2 = DormantBoars
        private bool _shadowsEnabled = true;

        private Animator _animator;
        private Vector3 _wanderTarget;
        private float _idleTimer;
        private float _staggerTimer;
        private float _cullCheckTimer;
        private Vector3 _knockVelocity;
        private bool _isWalkingAnim;
        private bool _isNearPlayer = true;
        private Vector3 _basePrefabScale = Vector3.one;
        private bool _basePrefabScaleCaptured;
        private BoarEvolutionTier _currentTier;
        private Material _originalSharedMat;

        // Reactive retaliation state (100% passive until player damages it!)
        private bool _isAggroed;
        private RetaliationPhase _retaliationPhase = RetaliationPhase.None;
        private float _phaseTimer;
        private Vector3 _chargeDir;
        private bool _dealtHitThisLunge;

        // Matryoshka Split Horde Finale & Derrick Hartman Straggler Failsafe properties
        public bool IsSplitHordeBoar { get; private set; }
        public int SplitTierIndex { get; private set; }
        public bool IsFailsafeStraggler { get; private set; }
        private bool _hasSplitAnimatorSlot;
        private Vector3 _spawnHopVelocity;
        private float _spawnHopTimer;

        private static readonly System.Collections.Generic.Dictionary<int, Material> TierMaterials =
            new System.Collections.Generic.Dictionary<int, Material>();
        private static readonly int BaseColorId   = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId       = Shader.PropertyToID("_Color");
        private static readonly int BaseMapId     = Shader.PropertyToID("_BaseMap");
        private static readonly int EmissionId    = Shader.PropertyToID("_EmissionColor");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        private static readonly int SpecColorId   = Shader.PropertyToID("_SpecColor");
        private static readonly int SmoothnessId  = Shader.PropertyToID("_Smoothness");
        private static float _auraEmitTimer;

        private Transform _boneHead;
        private Transform _boneChest;
        private Vector3 _boneHeadBaseScale = Vector3.one;
        private Vector3 _boneChestBaseScale = Vector3.one;
        private bool _bonesCaptured;

        protected override bool AllowRespawn => false;

        public void SetCarcassPrefab(GameObject prefab) => carcassPrefab = prefab;

        public static void ResetSplitAnimatorBudget() => _activeSplitAnimatorCount = 0;

        /// <summary>
        /// Single centralized per-frame tick for ALL live boars (called once by WorldSpawner.Update).
        /// Active nearby/aggroed boars tick every frame; distant dormant boars are distance-checked
        /// in a sliced round-robin budget of 256/frame (~0.04ms) instead of 5,000+ Unity Update() calls!
        /// </summary>
        public static void TickAllBoars(float dt)
        {
            Transform player = WorldSpawner.PlayerTransform;
            Vector3 pPos = player != null ? player.position : Vector3.zero;
            bool hasPlayer = player != null;

            // 1. Tick all active (near/aggroed/staggered/split) boars
            for (int i = ActiveBoars.Count - 1; i >= 0; i--)
            {
                var b = ActiveBoars[i];
                if (b == null || !b.gameObject.activeInHierarchy)
                {
                    UnregisterStatic(b, ActiveBoars, i);
                    continue;
                }
                b.TickActive(dt, pPos, hasPlayer);
            }

            // 1b. Subtle distance-culled ember/gold spark wisps on nearby T4/T5 boars (single shared emitter, auto-off in Low-VFX!)
            if (hasPlayer && !GameSettings.LowVfxEnabled && ActiveBoars.Count > 0)
            {
                _auraEmitTimer += dt;
                if (_auraEmitTimer >= 0.18f)
                {
                    _auraEmitTimer = 0f;
                    var vfx = Incremental.Feel.SpellVfxManager.Instance;
                    if (vfx != null)
                    {
                        int emitted = 0;
                        for (int i = 0; i < ActiveBoars.Count && emitted < 12; i++)
                        {
                            var b = ActiveBoars[i];
                            if (b == null || !b.IsAlive || b._currentTier.TierIndex < 4) continue;
                            Vector3 d = b.transform.position - pPos;
                            if (d.x * d.x + d.z * d.z > 20f * 20f) continue;
                            if (Random.value < 0.48f)
                            {
                                vfx.EmitBoarTierWisp(b.transform.position, b._currentTier.TierIndex);
                                emitted++;
                            }
                        }
                    }
                }
            }

            // 2. Sliced distance promotion check across dormant distant boars
            int dormantCount = DormantBoars.Count;
            if (!hasPlayer || dormantCount == 0) return;

            int checks = dormantCount < DormantChecksPerFrame ? dormantCount : DormantChecksPerFrame;
            if (_dormantScanCursor >= dormantCount) _dormantScanCursor = 0;

            for (int c = 0; c < checks && DormantBoars.Count > 0; c++)
            {
                if (_dormantScanCursor >= DormantBoars.Count) _dormantScanCursor = 0;
                int idx = _dormantScanCursor;
                var b = DormantBoars[idx];
                if (b == null || !b.gameObject.activeInHierarchy)
                {
                    UnregisterStatic(b, DormantBoars, idx);
                    continue;
                }

                if (!b.IsAlive)
                {
                    _dormantScanCursor++;
                    continue;
                }

                Vector3 diff = b.transform.position - pPos;
                float distSq = diff.x * diff.x + diff.z * diff.z;
                if (distSq <= AiCullDistSq)
                {
                    // Promote to ActiveBoars and refresh animator/shadows immediately
                    b.MoveToBucket(1);
                    b.ApplyDistanceCullingFromDistSq(distSq, forceImmediate: false);
                    // Don't advance cursor since swap-remove moved a new element into idx
                }
                else
                {
                    _dormantScanCursor++;
                }
            }
        }

        private void MoveToBucket(byte targetBucket)
        {
            if (_regBucket == targetBucket) return;
            UnregisterFromBuckets();
            if (targetBucket == 1)
            {
                _regIndex = ActiveBoars.Count;
                ActiveBoars.Add(this);
                _regBucket = 1;
            }
            else if (targetBucket == 2)
            {
                _regIndex = DormantBoars.Count;
                DormantBoars.Add(this);
                _regBucket = 2;
            }
        }

        private void UnregisterFromBuckets()
        {
            if (_regBucket == 1 && _regIndex >= 0 && _regIndex < ActiveBoars.Count)
                UnregisterStatic(this, ActiveBoars, _regIndex);
            else if (_regBucket == 2 && _regIndex >= 0 && _regIndex < DormantBoars.Count)
                UnregisterStatic(this, DormantBoars, _regIndex);
            _regBucket = 0;
            _regIndex = -1;
        }

        private static void UnregisterStatic(BoarEntity item, System.Collections.Generic.List<BoarEntity> list, int idx)
        {
            int last = list.Count - 1;
            if (item != null)
            {
                item._regBucket = 0;
                item._regIndex = -1;
            }
            if (idx < last)
            {
                var swapped = list[last];
                list[idx] = swapped;
                if (swapped != null) swapped._regIndex = idx;
            }
            list.RemoveAt(last);
        }

        public static Material GetOrCreateTierMaterial(Material sourceMat, BoarEvolutionTier tier, bool isGolden)
        {
            if (sourceMat == null) return null;
            int key = isGolden ? 99 : tier.TierIndex;
            if (TierMaterials.TryGetValue(key, out var cached) && cached != null)
                return cached;

            var mat = new Material(sourceMat);
            mat.name = isGolden ? "WildBoar_Golden_Runtime" : $"WildBoar_T{tier.TierIndex}_{tier.DisplayName}_Runtime";
            mat.enableInstancing = true;

            Color baseCol = isGolden ? new Color(1.00f, 0.82f, 0.24f) : tier.Tint;
            Color emCol   = isGolden ? new Color(0.18f, 0.12f, 0.01f) : tier.EmissionColor;
            Color specCol = isGolden ? new Color(1.00f, 0.92f, 0.55f) : tier.SpecularColor;
            float smooth  = isGolden ? 0.72f : tier.Smoothness;

            // Load UV-accurate per-tier hide albedo & targeted emission masks (T2..T5) so tusks stay sharp
            // and only glowing eyes, frost ridges, molten cracks, and gilded runes emit light!
            Texture2D customAlbedo = (!isGolden && tier.TierIndex >= 2)
                ? Resources.Load<Texture2D>($"BoarTiers/Boar_T{tier.TierIndex}_Albedo")
                : null;
            Texture2D customEmission = (!isGolden && tier.TierIndex >= 2)
                ? Resources.Load<Texture2D>($"BoarTiers/Boar_T{tier.TierIndex}_Emission")
                : null;

            if (customAlbedo != null)
            {
                mat.mainTexture = customAlbedo;
                if (mat.HasProperty(BaseMapId)) mat.SetTexture(BaseMapId, customAlbedo);
                // Keep base color pure white so the UV-painted fur/tusks/eyes render at full fidelity!
                baseCol = Color.white;
            }

            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, baseCol);
            if (mat.HasProperty(ColorId))     mat.SetColor(ColorId, baseCol);
            if (mat.HasProperty(SpecColorId)) mat.SetColor(SpecColorId, specCol);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, smooth);

            if (customEmission != null)
            {
                float emBoost = tier.TierIndex switch { 2 => 0.70f, 3 => 1.15f, 4 => 1.75f, _ => 1.95f };
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                if (mat.HasProperty(EmissionMapId)) mat.SetTexture(EmissionMapId, customEmission);
                if (mat.HasProperty(EmissionId))    mat.SetColor(EmissionId, new Color(emBoost, emBoost, emBoost, 1f));
            }
            else
            {
                Texture baseTex = mat.HasProperty(BaseMapId) ? mat.GetTexture(BaseMapId) : mat.mainTexture;
                bool hasEmission = emCol.maxColorComponent > 0.005f;
                if (hasEmission)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                    if (baseTex != null && mat.HasProperty(EmissionMapId)) mat.SetTexture(EmissionMapId, baseTex);
                    if (mat.HasProperty(EmissionId)) mat.SetColor(EmissionId, emCol);
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                    if (mat.HasProperty(EmissionId)) mat.SetColor(EmissionId, Color.black);
                }
            }

            TierMaterials[key] = mat;
            return mat;
        }

        public static void UpdateCachedTierMaterialVisuals(int tierIndex, BoarTierTuning tierCfg)
        {
            if (tierCfg == null) return;
            if (!TierMaterials.TryGetValue(tierIndex, out var mat) || mat == null) return;
            Color baseCol = new Color(tierCfg.tintR, tierCfg.tintG, tierCfg.tintB, 1f);
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, baseCol);
            if (mat.HasProperty(ColorId)) mat.SetColor(ColorId, baseCol);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, Mathf.Clamp01(tierCfg.smoothness));
            var evo = BoarEvolution.GetTierByIndex(tierIndex);
            Color emCol = evo.EmissionColor * Mathf.Clamp(tierCfg.emissionMult, 0f, 5f);
            if (emCol.maxColorComponent > 0.005f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty(EmissionId)) mat.SetColor(EmissionId, emCol);
            }
            else if (mat.HasProperty(EmissionId))
            {
                mat.SetColor(EmissionId, Color.black);
            }
        }

        public static void ApplyLiveTuningToAllBoars(BoarTuning cfg)
        {
            if (cfg == null) return;
            if (cfg.tiers != null)
            {
                for (int i = 0; i < cfg.tiers.Count; i++)
                {
                    var t = cfg.tiers[i];
                    if (t != null) UpdateCachedTierMaterialVisuals(t.tierIndex, t);
                }
            }

            void RefreshList(System.Collections.Generic.List<BoarEntity> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var b = list[i];
                    if (b == null) continue;
                    b.ApplyLiveScaleAndAnimSpeed(cfg);
                }
            }
            RefreshList(ActiveBoars);
            RefreshList(DormantBoars);
        }

        private void ApplyLiveScaleAndAnimSpeed(BoarTuning cfg)
        {
            if (cfg == null) return;
            int idx = Mathf.Clamp(_currentTier.TierIndex > 0 ? _currentTier.TierIndex : 1, 1, 5);
            var t = ModelAnimTuningManager.Current.GetBoarTier(idx);
            if (t != null && _basePrefabScaleCaptured)
            {
                transform.localScale = new Vector3(
                    _basePrefabScale.x * t.visualScale * t.widthX,
                    _basePrefabScale.y * t.visualScale * t.heightY,
                    _basePrefabScale.z * t.visualScale * t.lengthZ);
                popupHeight = 1.45f * Mathf.Max(0.75f, t.visualScale * t.heightY);
            }
            if (_animator != null)
                _animator.speed = Mathf.Clamp(cfg.globalAnimSpeed, 0.05f, 4.0f);
        }

        public void ApplyEvolutionTier(BoarEvolutionTier tier)
        {
            _currentTier = tier;
            if (!_basePrefabScaleCaptured)
            {
                _basePrefabScale = transform.localScale;
                _basePrefabScaleCaptured = true;
            }
            var t = ModelAnimTuningManager.Current.GetBoarTier(tier.TierIndex);
            float vs = t != null ? t.visualScale : tier.VisualScale;
            float wx = t != null ? t.widthX : 1f;
            float hy = t != null ? t.heightY : 1f;
            float lz = t != null ? t.lengthZ : 1f;
            transform.localScale = new Vector3(_basePrefabScale.x * vs * wx, _basePrefabScale.y * vs * hy, _basePrefabScale.z * vs * lz);
            popupHeight = 1.45f * Mathf.Max(0.75f, vs * hy);
            maxHp = tier.BaseHp;
            CurrentHp = maxHp;

            ApplyTierShading();
            ApplyOrganicTierBones(tier.TierIndex);
            var armor = GetComponent<BoarTierArmorVisuals>();
            if (armor == null && tier.TierIndex >= 2)
                armor = gameObject.AddComponent<BoarTierArmorVisuals>();
            if (armor != null)
                armor.ApplyTierArmor(tier.TierIndex);
            if (_animator != null)
                _animator.speed = Mathf.Clamp(ModelAnimTuningManager.Current.boars.globalAnimSpeed, 0.05f, 4.0f);
        }

        /// <summary>
        /// Configures this boar as a Matryoshka Split Horde boar spawned inside Starter Camp after defeating the Boss!
        /// </summary>
        public void ConfigureAsSplitHordeBoar(int tierIndex, Vector3 hopVelocity)
        {
            IsSplitHordeBoar = true;
            SplitTierIndex = Mathf.Clamp(tierIndex, 1, 5);

            var tier = BoarEvolution.GetTierByIndex(SplitTierIndex);
            ApplyEvolutionTier(tier);

            // Split boars are tuned as a fun, gratifying 1-shottable cleave pinata horde at endgame gear!
            double hpScale = SplitTierIndex switch
            {
                5 => 0.18,
                4 => 0.25,
                3 => 0.40,
                2 => 0.65,
                _ => 1.00
            };
            maxHp = System.Math.Max(20.0, System.Math.Round(tier.BaseHp * hpScale));
            CurrentHp = maxHp;

            _spawnHopVelocity = hopVelocity;
            _spawnHopTimer = 0.42f;
            _isAggroed = false; // Still passive until cleaved, OR playful scatter around camp!
            _retaliationPhase = RetaliationPhase.None;

            // Disable shadow casting on splitlings for massive GPU savings when hundreds spawn!
            SetShadowCasting(false);

            // Cap live Split Horde animators so even large cascades stay silky smooth!
            if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null)
            {
                if (_activeSplitAnimatorCount < MaxActiveSplitAnimators)
                {
                    _hasSplitAnimatorSlot = true;
                    _activeSplitAnimatorCount++;
                    _animator.enabled = true;
                    _animator.CrossFade(HashRun, 0.05f);
                }
                else
                {
                    _hasSplitAnimatorSlot = false;
                    _animator.enabled = false;
                }
            }
            MoveToBucket(1);
        }

        private void SetShadowCasting(bool enabled)
        {
            if (_shadowsEnabled == enabled) return;
            _shadowsEnabled = enabled;
            var rends = Renderers;
            if (rends == null) return;
            ShadowCastingMode mode = enabled ? ShadowCastingMode.On : ShadowCastingMode.Off;
            for (int i = 0; i < rends.Length; i++)
                if (rends[i] != null) rends[i].shadowCastingMode = mode;
        }

        private void ApplyTierShading()
        {
            var rends = Renderers;
            if (rends == null || rends.Length == 0) return;
            if (_originalSharedMat == null)
            {
                for (int i = 0; i < rends.Length; i++)
                {
                    if (rends[i] != null && rends[i].sharedMaterial != null)
                    {
                        _originalSharedMat = rends[i].sharedMaterial;
                        break;
                    }
                }
            }

            var tierMat = GetOrCreateTierMaterial(_originalSharedMat, _currentTier, IsGolden);
            if (tierMat != null)
            {
                for (int i = 0; i < rends.Length; i++)
                {
                    if (rends[i] != null)
                        rends[i].sharedMaterial = tierMat;
                }
            }
            ApplyTintOverride(null);
        }

        /// <summary>
        /// Subtle organic muscular bone-scale progression across T1..T5 (broader shoulders & fierce head silhouette,
        /// zero blocky primitive armor!).
        /// </summary>
        private void ApplyOrganicTierBones(int tierIndex)
        {
            if (!_bonesCaptured)
            {
                _bonesCaptured = true;
                foreach (var tr in GetComponentsInChildren<Transform>(true))
                {
                    if (_boneHead == null && tr.name.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _boneHead = tr;
                        _boneHeadBaseScale = tr.localScale;
                    }
                    else if (_boneChest == null && (tr.name.IndexOf("Chest", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                    tr.name.IndexOf("Spine1", System.StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        _boneChest = tr;
                        _boneChestBaseScale = tr.localScale;
                    }
                }
            }

            float chestBulk = tierIndex switch { 2 => 1.05f, 3 => 1.10f, 4 => 1.15f, 5 => 1.20f, _ => 1.00f };
            float headBulk  = tierIndex switch { 2 => 1.04f, 3 => 1.08f, 4 => 1.12f, 5 => 1.16f, _ => 1.00f };
            if (_boneChest != null) _boneChest.localScale = _boneChestBaseScale * chestBulk;
            if (_boneHead != null)  _boneHead.localScale  = _boneHeadBaseScale * headBulk;
        }

        protected override void RestoreRestingVisuals()
        {
            ApplyTintOverride(null);
        }

        protected override void Awake()
        {
            kind = TargetKind.Boar;
            if (maxHp <= 0) maxHp = 80.0;
            popupHeight = 1.55f;
            base.Awake();
            _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null)
                _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            _cullCheckTimer = Random.Range(0f, 0.35f);
            PickNextWanderPoint();
        }

        private void OnEnable()
        {
            if (IsAlive && _regBucket == 0)
                MoveToBucket(_isNearPlayer || _isAggroed || IsSplitHordeBoar ? (byte)1 : (byte)2);
        }

        private void OnDisable()
        {
            UnregisterFromBuckets();
            ReleaseSplitAnimatorSlot();
        }

        private void OnDestroy()
        {
            UnregisterFromBuckets();
            ReleaseSplitAnimatorSlot();
        }

        private void ReleaseSplitAnimatorSlot()
        {
            if (_hasSplitAnimatorSlot)
            {
                _hasSplitAnimatorSlot = false;
                _activeSplitAnimatorCount = Mathf.Max(0, _activeSplitAnimatorCount - 1);
            }
        }

        public override void ResetForPoolSpawn(Vector3 worldPos, Quaternion rot, bool isGolden, bool isAliveNow, long recordId = -1L)
        {
            ReleaseSplitAnimatorSlot();
            IsSplitHordeBoar = false;
            SplitTierIndex = 0;
            IsFailsafeStraggler = false;
            _spawnHopTimer = 0f;
            _isAggroed = false;
            _retaliationPhase = RetaliationPhase.None;
            _phaseTimer = 0f;
            _dealtHitThisLunge = false;

            _basePrefabScale = transform.localScale;
            _basePrefabScaleCaptured = true;
            base.ResetForPoolSpawn(worldPos, rot, isGolden, isAliveNow, recordId);
            _staggerTimer = 0f;
            _knockVelocity = Vector3.zero;
            _idleTimer = Random.Range(0.4f, 3.8f);
            _cullCheckTimer = Random.Range(0f, 0.35f);
            _isWalkingAnim = false;

            if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
            UpdateDistanceCulling(forceImmediate: true);
            MoveToBucket(_isNearPlayer ? (byte)1 : (byte)2);
            if (_animator != null && _animator.enabled && isAliveNow)
                _animator.CrossFade(HashIdle, 0.05f);
            PickNextWanderPoint();
        }

        private void TickActive(float dt, Vector3 playerPos, bool hasPlayer)
        {
            if (!IsAlive)
            {
                MoveToBucket(2);
                return;
            }

            // Initial fountain hop-out when freshly burst from a Split Horde parent!
            if (_spawnHopTimer > 0f)
            {
                _spawnHopTimer -= dt;
                Vector3 hopNext = transform.position + _spawnHopVelocity * dt;
                float hopArc = Mathf.Sin(Mathf.Clamp01(_spawnHopTimer / 0.42f) * Mathf.PI) * 1.45f;
                Vector3 grounded = WorldSpawner.SampleGroundPosition(hopNext);
                // Keep split boars inside the open 21m camp plaza
                Vector2 flat = new Vector2(grounded.x, grounded.z);
                if (flat.magnitude > 21.5f)
                {
                    flat = flat.normalized * 21.5f;
                    grounded = WorldSpawner.SampleGroundPosition(new Vector3(flat.x, 0f, flat.y));
                }
                transform.position = grounded + Vector3.up * hopArc;
                if (_spawnHopVelocity.sqrMagnitude > 0.05f)
                {
                    Vector3 face = new Vector3(_spawnHopVelocity.x, 0f, _spawnHopVelocity.z);
                    if (face.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.LookRotation(face.normalized, Vector3.up);
                }
                _spawnHopVelocity = Vector3.Lerp(_spawnHopVelocity, Vector3.zero, dt * 3.5f);
                return;
            }

            if (!IsSplitHordeBoar && hasPlayer)
            {
                _cullCheckTimer -= dt;
                if (_cullCheckTimer <= 0f)
                {
                    _cullCheckTimer = 0.30f;
                    Vector3 diff = transform.position - playerPos;
                    float distSq = diff.x * diff.x + diff.z * diff.z;
                    ApplyDistanceCullingFromDistSq(distSq, forceImmediate: false);
                    if (!_isNearPlayer && !_isAggroed && _staggerTimer <= 0f)
                    {
                        MoveToBucket(2);
                        return;
                    }
                }
            }

            if (_staggerTimer > 0f)
            {
                _staggerTimer -= dt;
                Vector3 nextPos = transform.position + _knockVelocity * dt;
                if (IsSplitHordeBoar || new Vector2(nextPos.x, nextPos.z).magnitude > campKeepoutRadius)
                {
                    if (!IsSplitHordeBoar)
                        nextPos = WorldSpawner.ResolveObstaclePosition(nextPos, 0.78f, out _);
                    transform.position = WorldSpawner.SampleGroundPosition(nextPos);
                }
                _knockVelocity = Vector3.Lerp(_knockVelocity, Vector3.zero, dt * 10f);
                return;
            }

            // Reactive Retaliation Loop: ONLY active once the player has attacked this boar!
            if (_isAggroed)
            {
                UpdateRetaliationAI(dt);
                return;
            }

            if (!_isNearPlayer || IsSplitHordeBoar)
                return;

            if (_idleTimer > 0f)
            {
                _idleTimer -= dt;
                SetWalkingAnim(false);
                return;
            }

            Vector3 toTarget = _wanderTarget - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.12f)
            {
                _idleTimer = Random.Range(2.0f, 5.5f);
                PickNextWanderPoint();
                return;
            }

            Vector3 dir = toTarget.normalized;
            float wMult = Mathf.Clamp(ModelAnimTuningManager.Current.boars.wanderSpeedMult, 0.1f, 5.0f);
            Vector3 candidate = transform.position + dir * (wanderSpeed * wMult * dt);
            if (new Vector2(candidate.x, candidate.z).magnitude < campKeepoutRadius)
            {
                PickNextWanderPoint();
                return;
            }

            Vector3 resolved = WorldSpawner.ResolveObstaclePosition(candidate, 0.78f, out bool blockedByObstacle);
            if (blockedByObstacle)
            {
                transform.position = WorldSpawner.SampleGroundPosition(resolved);
                PickNextWanderPoint();
                return;
            }

            transform.position = WorldSpawner.SampleGroundPosition(candidate);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(dir, Vector3.up),
                dt * 4.5f);
            SetWalkingAnim(true);
        }

        private void UpdateRetaliationAI(float dt)
        {
            Transform player = WorldSpawner.PlayerTransform;
            var vitals = PlayerVitals.Instance;
            if (player == null || (vitals != null && vitals.IsDead))
            {
                ClearAggro();
                return;
            }

            Vector3 pPos = player.position;
            // Regular forest boars respect Starter Camp sanctuary and won't chase inside camp!
            if (!IsSplitHordeBoar && (pPos.x * pPos.x + pPos.z * pPos.z) < (campKeepoutRadius + 3.5f) * (campKeepoutRadius + 3.5f))
            {
                ClearAggro();
                return;
            }

            Vector3 toPlayer = pPos - transform.position;
            toPlayer.y = 0f;
            float distSq = toPlayer.sqrMagnitude;
            if (!IsSplitHordeBoar && distSq > DeaggroDistSq)
            {
                ClearAggro();
                return;
            }

            float dist = Mathf.Sqrt(distSq);
            float scale = Mathf.Max(0.68f, _currentTier.VisualScale);
            float strikeDist = 2.0f + scale * 0.75f;
            Vector3 dirToPlayer = dist > 0.01f ? toPlayer / dist : transform.forward;

            switch (_retaliationPhase)
            {
                case RetaliationPhase.Chase:
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirToPlayer, Vector3.up), dt * 10f);
                    if (dist <= strikeDist)
                    {
                        _retaliationPhase = RetaliationPhase.Windup;
                        _phaseTimer = 0.24f;
                        _chargeDir = dirToPlayer;
                        _dealtHitThisLunge = false;
                        if (_animator != null && _animator.enabled)
                            _animator.CrossFade(HashAttackChargeGore, 0.06f);
                        GameEvents.RaiseBoarAggroAttack(transform.position, false);
                    }
                    else
                    {
                        float chaseMult = Mathf.Clamp(ModelAnimTuningManager.Current.boars.chaseSpeedMult, 0.1f, 5.0f);
                        float chaseSpeed = (4.6f + _currentTier.TierIndex * 0.35f) * chaseMult;
                        MoveBoarPlanar(transform.position + dirToPlayer * (chaseSpeed * dt));
                        if (_animator != null && _animator.enabled && _animator.GetCurrentAnimatorStateInfo(0).shortNameHash != HashRun)
                            _animator.CrossFade(HashRun, 0.10f);
                    }
                    break;
                }

                case RetaliationPhase.Windup:
                {
                    // Brief telegraph crouch before mini-charging forward
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirToPlayer, Vector3.up), dt * 12f);
                    _chargeDir = dirToPlayer;
                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f)
                    {
                        _retaliationPhase = RetaliationPhase.MiniCharge;
                        _phaseTimer = 0.24f;
                    }
                    break;
                }

                case RetaliationPhase.MiniCharge:
                {
                    // Snappy forward mini-charge lunge!
                    float lungeMult = Mathf.Clamp(ModelAnimTuningManager.Current.boars.chargeLungeMult, 0.1f, 5.0f);
                    float lungeSpeed = (9.2f + scale * 1.4f) * lungeMult;
                    MoveBoarPlanar(transform.position + _chargeDir * (lungeSpeed * dt));

                    float hitReach = 1.75f + scale * 0.60f;
                    if (!_dealtHitThisLunge && dist <= hitReach && vitals != null)
                    {
                        _dealtHitThisLunge = true;
                        double dmg = _currentTier.AttackDamage * (IsSplitHordeBoar ? 0.30 : 1.0);
                        vitals.TakeDamage(dmg, Mathf.Max(1, _currentTier.TierIndex), _chargeDir, _currentTier.DisplayName);
                    }

                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f)
                    {
                        _retaliationPhase = RetaliationPhase.HopBack;
                        _phaseTimer = 0.36f;
                        if (_animator != null && _animator.enabled)
                            _animator.CrossFade(HashWalking, 0.08f);
                    }
                    break;
                }

                case RetaliationPhase.HopBack:
                {
                    // Fun readable hop-back / back-up recovery before the next charge!
                    Vector3 backDir = -dirToPlayer;
                    Vector3 next = transform.position + backDir * (3.6f * dt);
                    float hopMult = Mathf.Clamp(ModelAnimTuningManager.Current.boars.hopHeightMult, 0.0f, 5.0f);
                    float hopY = Mathf.Sin(Mathf.Clamp01(_phaseTimer / 0.36f) * Mathf.PI) * 0.22f * hopMult;
                    MoveBoarPlanar(next, hopY);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirToPlayer, Vector3.up), dt * 10f);

                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f)
                    {
                        _retaliationPhase = RetaliationPhase.Cooldown;
                        _phaseTimer = Random.Range(0.95f, 1.40f);
                        if (_animator != null && _animator.enabled)
                            _animator.CrossFade(HashIdle, 0.12f);
                    }
                    break;
                }

                case RetaliationPhase.Cooldown:
                default:
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirToPlayer, Vector3.up), dt * 6f);
                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f)
                        _retaliationPhase = RetaliationPhase.Chase;
                    break;
                }
            }
        }

        private void MoveBoarPlanar(Vector3 candidate, float extraY = 0f)
        {
            if (!IsSplitHordeBoar)
            {
                if (new Vector2(candidate.x, candidate.z).magnitude < campKeepoutRadius)
                    return;
                candidate = WorldSpawner.ResolveObstaclePosition(candidate, 0.78f, out _);
            }
            else
            {
                Vector2 flat = new Vector2(candidate.x, candidate.z);
                if (flat.magnitude > 21.5f)
                {
                    flat = flat.normalized * 21.5f;
                    candidate.x = flat.x;
                    candidate.z = flat.y;
                }
            }
            transform.position = WorldSpawner.SampleGroundPosition(candidate) + Vector3.up * extraY;
        }

        private void ClearAggro()
        {
            _isAggroed = false;
            _retaliationPhase = RetaliationPhase.None;
            _idleTimer = Random.Range(0.6f, 1.8f);
            PickNextWanderPoint();
        }

        protected override void OnDamaged(double damage, bool isCrit, Vector3 hitDirection)
        {
            _isNearPlayer = true;
            _staggerTimer = 0.22f;
            _knockVelocity = hitDirection.normalized * (isCrit ? 4.0f : 2.2f);
            MoveToBucket(1);

            // If this boar SURVIVES the hit, it immediately retaliates! (1-shot boars die cleanly and never hit back!)
            if (CurrentHp > 0.0 && !_isAggroed)
            {
                _isAggroed = true;
                _retaliationPhase = RetaliationPhase.Chase;
            }

            if (_animator != null && (!IsSplitHordeBoar || _hasSplitAnimatorSlot))
            {
                if (!_animator.enabled) _animator.enabled = true;
                _animator.CrossFade(CurrentHp <= 0.0 ? HashDying : HashGetHit, 0.04f);
            }
        }

        public void ConfigureAsFailsafeStraggler(BoarEvolutionTier tier)
        {
            IsFailsafeStraggler = true;
            IsSplitHordeBoar = false;
            SplitTierIndex = 0;
            ApplyEvolutionTier(tier);
            MoveToBucket(1);
        }

        protected override void OnPermanentlyDefeated()
        {
            ReleaseSplitAnimatorSlot();
            if (IsFailsafeStraggler)
            {
                WorldSpawner.Instance?.NotifyFailsafeBoarDefeated(this);
                return;
            }
            if (IsSplitHordeBoar)
            {
                WorldSpawner.Instance?.NotifySplitBoarDefeated(this);
                return;
            }

            if (SpawnRecordId >= 0)
                WorldSpawner.Instance?.NotifyBoarDefeated(SpawnRecordId);
        }

        protected override void SpawnDrops(ResourceType dropType, double dropCount)
        {
            // Split horde boars are a pure joyful cascade finale — skip spamming 1,000+ physical ground carcasses!
            if (IsSplitHordeBoar) return;

            Vector3 dropPos = WorldSpawner.SampleGroundPosition(transform.position) + Vector3.up * 0.45f;
            if (WorldDropManager.Instance != null)
            {
                WorldDropManager.Instance.SpawnCarcass(carcassPrefab, IsGolden, dropPos, transform.rotation, Vector3.up * 2.2f, thrown: false);
                return;
            }

            GameObject carcassObj;
            if (carcassPrefab != null)
                carcassObj = Instantiate(carcassPrefab, dropPos, transform.rotation);
            else
            {
                carcassObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                carcassObj.transform.position = dropPos;
                carcassObj.transform.localScale = new Vector3(0.75f, 0.5f, 1.0f);
                carcassObj.AddComponent<BoarCarcass>();
            }

            var carcass = carcassObj.GetComponent<BoarCarcass>();
            if (carcass != null)
                carcass.Initialize(IsGolden, dropPos, Vector3.up * 2.2f);
        }

        private void UpdateDistanceCulling(bool forceImmediate)
        {
            Transform player = WorldSpawner.PlayerTransform;
            if (player == null) return;

            Vector3 diff = transform.position - player.position;
            float distSq = diff.x * diff.x + diff.z * diff.z;
            ApplyDistanceCullingFromDistSq(distSq, forceImmediate);
        }

        private void ApplyDistanceCullingFromDistSq(float distSq, bool forceImmediate)
        {
            _isNearPlayer = _isAggroed || distSq <= AiCullDistSq;
            bool shouldAnimate = _isAggroed || distSq <= AnimCullDistSq;

            // Distance-cull shadow casting on distant boars (>34m) for huge GPU shadow-pass savings!
            if (!IsSplitHordeBoar)
                SetShadowCasting(_isAggroed || distSq <= ShadowCullDistSq);

            if (_animator != null && (_animator.enabled != shouldAnimate || forceImmediate))
            {
                _animator.enabled = shouldAnimate;
                if (shouldAnimate && IsAlive)
                    _animator.CrossFade(_isWalkingAnim ? HashWalking : HashIdle, 0.08f);
            }
        }

        private void SetWalkingAnim(bool walking)
        {
            if (_isWalkingAnim == walking) return;
            _isWalkingAnim = walking;
            if (_animator != null && _animator.enabled)
                _animator.CrossFade(walking ? HashWalking : HashIdle, 0.18f);
        }

        private void PickNextWanderPoint()
        {
            for (int attempt = 0; attempt < 6; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * wanderRadius;
                Vector3 pt = HomePosition + new Vector3(offset.x, 0f, offset.y);
                if (new Vector2(pt.x, pt.z).magnitude >= campKeepoutRadius + 0.6f)
                {
                    Vector3 resolved = WorldSpawner.ResolveObstaclePosition(pt, 0.78f, out bool blocked);
                    if (!blocked)
                    {
                        _wanderTarget = WorldSpawner.SampleGroundPosition(resolved);
                        return;
                    }
                }
            }
            _wanderTarget = WorldSpawner.ResolveObstaclePosition(HomePosition, 0.78f, out _);
        }
    }
}
