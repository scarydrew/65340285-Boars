using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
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

        private const float AnimCullDistSq = 28f * 28f;
        private const float AiCullDistSq = 36f * 36f;
        private const float DeaggroDistSq = 22f * 22f;
        private const int MaxActiveSplitAnimators = 40;

        private static int _activeSplitAnimatorCount;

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

        // Matryoshka Split Horde Finale properties
        public bool IsSplitHordeBoar { get; private set; }
        public int SplitTierIndex { get; private set; }
        private bool _hasSplitAnimatorSlot;
        private Vector3 _spawnHopVelocity;
        private float _spawnHopTimer;

        private static readonly System.Collections.Generic.Dictionary<int, Material> TierMaterials =
            new System.Collections.Generic.Dictionary<int, Material>();
        private static readonly int BaseColorId   = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId       = Shader.PropertyToID("_Color");
        private static readonly int EmissionId    = Shader.PropertyToID("_EmissionColor");
        private static readonly int SpecColorId   = Shader.PropertyToID("_SpecColor");
        private static readonly int SmoothnessId  = Shader.PropertyToID("_Smoothness");

        protected override bool AllowRespawn => false;

        public void SetCarcassPrefab(GameObject prefab) => carcassPrefab = prefab;

        public static void ResetSplitAnimatorBudget() => _activeSplitAnimatorCount = 0;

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

            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, baseCol);
            if (mat.HasProperty(ColorId))     mat.SetColor(ColorId, baseCol);
            if (mat.HasProperty(SpecColorId)) mat.SetColor(SpecColorId, specCol);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, smooth);

            Texture baseTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : mat.mainTexture;
            bool hasEmission = emCol.maxColorComponent > 0.005f;
            if (hasEmission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                if (baseTex != null && mat.HasProperty("_EmissionMap")) mat.SetTexture("_EmissionMap", baseTex);
                if (mat.HasProperty(EmissionId)) mat.SetColor(EmissionId, emCol);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                if (mat.HasProperty(EmissionId)) mat.SetColor(EmissionId, Color.black);
            }

            TierMaterials[key] = mat;
            return mat;
        }

        public void ApplyEvolutionTier(BoarEvolutionTier tier)
        {
            _currentTier = tier;
            if (!_basePrefabScaleCaptured)
            {
                _basePrefabScale = transform.localScale;
                _basePrefabScaleCaptured = true;
            }
            transform.localScale = _basePrefabScale * tier.VisualScale;
            popupHeight = 1.45f * Mathf.Max(0.75f, tier.VisualScale);
            maxHp = tier.BaseHp;
            CurrentHp = maxHp;

            ApplyTierShading();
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
            var rends = Renderers;
            if (rends != null)
            {
                for (int i = 0; i < rends.Length; i++)
                    if (rends[i] != null) rends[i].shadowCastingMode = ShadowCastingMode.Off;
            }

            // Cap live Split Horde animators so even large cascades stay silky smooth!
            if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null)
            {
                if (_activeSplitAnimatorCount < MaxActiveSplitAnimators)
                {
                    _hasSplitAnimatorSlot = true;
                    _activeSplitAnimatorCount++;
                    _animator.enabled = true;
                    _animator.CrossFade("Run", 0.05f);
                }
                else
                {
                    _hasSplitAnimatorSlot = false;
                    _animator.enabled = false;
                }
            }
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

        private void OnDisable()
        {
            ReleaseSplitAnimatorSlot();
        }

        private void OnDestroy()
        {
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
            _spawnHopTimer = 0f;
            _isAggroed = false;
            _retaliationPhase = RetaliationPhase.None;
            _phaseTimer = 0f;
            _dealtHitThisLunge = false;

            // Restore normal shadow casting for regular chunk-streamed boars
            var rends = Renderers;
            if (rends != null)
            {
                for (int i = 0; i < rends.Length; i++)
                    if (rends[i] != null) rends[i].shadowCastingMode = ShadowCastingMode.On;
            }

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
            if (_animator != null && _animator.enabled && isAliveNow)
                _animator.CrossFade("Idle", 0.05f);
            PickNextWanderPoint();
        }

        private void Update()
        {
            if (!IsAlive) return;

            float dt = Time.deltaTime;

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

            if (!IsSplitHordeBoar)
            {
                _cullCheckTimer -= dt;
                if (_cullCheckTimer <= 0f)
                {
                    _cullCheckTimer = 0.30f;
                    UpdateDistanceCulling(forceImmediate: false);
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
            Vector3 candidate = transform.position + dir * (wanderSpeed * dt);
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
                            _animator.CrossFade("Attack_Charge_Gore", 0.06f);
                        GameEvents.RaiseBoarAggroAttack(transform.position, false);
                    }
                    else
                    {
                        float chaseSpeed = 4.6f + _currentTier.TierIndex * 0.35f;
                        MoveBoarPlanar(transform.position + dirToPlayer * (chaseSpeed * dt));
                        if (_animator != null && _animator.enabled && !_animator.GetCurrentAnimatorStateInfo(0).IsName("Run"))
                            _animator.CrossFade("Run", 0.10f);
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
                    float lungeSpeed = 9.2f + scale * 1.4f;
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
                            _animator.CrossFade("Walking", 0.08f);
                    }
                    break;
                }

                case RetaliationPhase.HopBack:
                {
                    // Fun readable hop-back / back-up recovery before the next charge!
                    Vector3 backDir = -dirToPlayer;
                    Vector3 next = transform.position + backDir * (3.6f * dt);
                    float hopY = Mathf.Sin(Mathf.Clamp01(_phaseTimer / 0.36f) * Mathf.PI) * 0.22f;
                    MoveBoarPlanar(next, hopY);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirToPlayer, Vector3.up), dt * 10f);

                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f)
                    {
                        _retaliationPhase = RetaliationPhase.Cooldown;
                        _phaseTimer = Random.Range(0.95f, 1.40f);
                        if (_animator != null && _animator.enabled)
                            _animator.CrossFade("Idle", 0.12f);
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

            // If this boar SURVIVES the hit, it immediately retaliates! (1-shot boars die cleanly and never hit back!)
            if (CurrentHp > 0.0 && !_isAggroed)
            {
                _isAggroed = true;
                _retaliationPhase = RetaliationPhase.Chase;
            }

            if (_animator != null && (!IsSplitHordeBoar || _hasSplitAnimatorSlot))
            {
                if (!_animator.enabled) _animator.enabled = true;
                _animator.CrossFade(CurrentHp <= 0.0 ? "Dying" : "Get_Hit", 0.04f);
            }
        }

        protected override void OnPermanentlyDefeated()
        {
            ReleaseSplitAnimatorSlot();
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

            _isNearPlayer = _isAggroed || distSq <= AiCullDistSq;
            bool shouldAnimate = _isAggroed || distSq <= AnimCullDistSq;

            if (_animator != null && (_animator.enabled != shouldAnimate || forceImmediate))
            {
                _animator.enabled = shouldAnimate;
                if (shouldAnimate && IsAlive)
                    _animator.CrossFade(_isWalkingAnim ? "Walking" : "Idle", 0.08f);
            }
        }

        private void SetWalkingAnim(bool walking)
        {
            if (_isWalkingAnim == walking) return;
            _isWalkingAnim = walking;
            if (_animator != null && _animator.enabled)
                _animator.CrossFade(walking ? "Walking" : "Idle", 0.18f);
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
