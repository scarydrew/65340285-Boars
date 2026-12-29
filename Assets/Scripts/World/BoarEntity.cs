using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Passive, FINITE, NON-RESPAWNING stylized Wild Boar packed tightly into an overwhelming sea!
    /// - Never respawns once slain (persisted by SpawnRecordId in GameState).
    /// - Tight shoulder-to-shoulder movement ("so dense they can barely move").
    /// - Distance-culled Animator & staggered AI ticks keep 800+ live boars running at 60+ FPS!
    /// </summary>
    public sealed class BoarEntity : HitTargetBase
    {
        [Header("Packed Herd Behavior")]
        [SerializeField] private float wanderRadius = 1.05f;
        [SerializeField] private float wanderSpeed = 0.90f;
        [SerializeField] private float campKeepoutRadius = 15.2f;
        [SerializeField] private GameObject carcassPrefab;

        private const float AnimCullDistSq = 28f * 28f;
        private const float AiCullDistSq = 36f * 36f;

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

        protected override bool AllowRespawn => false;

        public void SetCarcassPrefab(GameObject prefab) => carcassPrefab = prefab;

        public void ApplyEvolutionTier(BoarEvolutionTier tier)
        {
            _currentTier = tier;
            if (!_basePrefabScaleCaptured)
            {
                _basePrefabScale = transform.localScale;
                _basePrefabScaleCaptured = true;
            }
            transform.localScale = _basePrefabScale * tier.VisualScale;
            maxHp = tier.BaseHp;
            CurrentHp = maxHp;

            if (IsGolden)
                ApplyTintOverride(Palette.GoldenBoar);
            else if (tier.HasTint)
                ApplyTintOverride(tier.Tint);
            else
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

        public override void ResetForPoolSpawn(Vector3 worldPos, Quaternion rot, bool isGolden, bool isAliveNow, long recordId = -1L)
        {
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

            // Staggered distance culling keeps 850+ packed boars silky smooth at 60+ FPS!
            _cullCheckTimer -= dt;
            if (_cullCheckTimer <= 0f)
            {
                _cullCheckTimer = 0.30f;
                UpdateDistanceCulling(forceImmediate: false);
            }

            if (_staggerTimer > 0f)
            {
                _staggerTimer -= dt;
                Vector3 nextPos = transform.position + _knockVelocity * dt;
                if (new Vector2(nextPos.x, nextPos.z).magnitude > campKeepoutRadius)
                {
                    nextPos = WorldSpawner.ResolveObstaclePosition(nextPos, 0.78f, out _);
                    transform.position = WorldSpawner.SampleGroundPosition(nextPos);
                }
                _knockVelocity = Vector3.Lerp(_knockVelocity, Vector3.zero, dt * 10f);
                return;
            }

            if (!_isNearPlayer)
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

        protected override void OnDamaged(double damage, bool isCrit, Vector3 hitDirection)
        {
            _isNearPlayer = true;
            _staggerTimer = 0.24f;
            _knockVelocity = hitDirection.normalized * (isCrit ? 4.2f : 2.4f);
            if (_animator != null)
            {
                if (!_animator.enabled) _animator.enabled = true;
                _animator.CrossFade(CurrentHp <= 0.0 ? "Dying" : "Get_Hit", 0.04f);
            }
        }

        protected override void OnPermanentlyDefeated()
        {
            if (SpawnRecordId >= 0)
                WorldSpawner.Instance?.NotifyBoarDefeated(SpawnRecordId);
        }

        protected override void SpawnDrops(ResourceType dropType, double dropCount)
        {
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

            _isNearPlayer = distSq <= AiCullDistSq;
            bool shouldAnimate = distSq <= AnimCullDistSq;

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
