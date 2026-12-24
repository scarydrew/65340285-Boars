using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Passive wild boar roaming the forest around the starter camp.
    /// Does not fight back (aggressive enemies are planned for later milestones).
    /// Supports rare Golden Boar spawns once the Boar Feeding Trough camp upgrade is unlocked.
    /// </summary>
    public sealed class BoarEntity : HitTargetBase
    {
        [Header("Boar Behavior")]
        [SerializeField] private float wanderRadius = 5.5f;
        [SerializeField] private float wanderSpeed = 1.65f;
        [SerializeField] private float campKeepoutRadius = 11.5f;

        private Vector3 _wanderTarget;
        private float _idleTimer;
        private float _staggerTimer;
        private Vector3 _knockVelocity;
        private float _phaseOffset;

        protected override void Awake()
        {
            kind = TargetKind.Boar;
            if (maxHp <= 0) maxHp = 7;
            popupHeight = 1.45f;
            base.Awake();
            _phaseOffset = Random.Range(0f, 100f);
            PickNextWanderPoint();
        }

        private void Update()
        {
            if (!IsAlive) return;

            float dt = Time.deltaTime;
            if (_staggerTimer > 0f)
            {
                _staggerTimer -= dt;
                Vector3 nextPos = transform.position + _knockVelocity * dt;
                nextPos.y = HomePosition.y;
                if (new Vector2(nextPos.x, nextPos.z).magnitude > campKeepoutRadius)
                    transform.position = nextPos;
                _knockVelocity = Vector3.Lerp(_knockVelocity, Vector3.zero, dt * 10f);
                return;
            }

            if (_idleTimer > 0f)
            {
                _idleTimer -= dt;
                // Gentle grazing bob while idling
                if (visualRoot != null)
                {
                    float bob = Mathf.Sin((Time.time + _phaseOffset) * 2.4f) * 0.025f;
                    visualRoot.localPosition = new Vector3(0f, bob, 0f);
                }
                return;
            }

            Vector3 toTarget = _wanderTarget - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.25f)
            {
                _idleTimer = Random.Range(1.4f, 4.2f);
                PickNextWanderPoint();
                return;
            }

            Vector3 dir = toTarget.normalized;
            Vector3 candidate = transform.position + dir * (wanderSpeed * dt);
            candidate.y = HomePosition.y;

            // Keep boars outside the starter camp sanctuary
            if (new Vector2(candidate.x, candidate.z).magnitude < campKeepoutRadius)
            {
                PickNextWanderPoint();
                return;
            }

            transform.position = candidate;
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(dir, Vector3.up),
                dt * 6f);

            // Trotting hop
            if (visualRoot != null)
            {
                float hop = Mathf.Abs(Mathf.Sin((Time.time + _phaseOffset) * 9f)) * 0.06f;
                visualRoot.localPosition = new Vector3(0f, hop, 0f);
            }
        }

        protected override void OnDamaged(int damage, bool isCrit, Vector3 hitDirection)
        {
            _staggerTimer = 0.22f;
            _knockVelocity = hitDirection.normalized * (isCrit ? 5.2f : 3.1f);
        }

        protected override float GetEffectiveRespawnTime()
        {
            bool hasLure = GameState.Instance != null &&
                           GameState.Instance.IsCampUpgradeUnlocked(UpgradeCatalog.CampBoarLure);
            return hasLure ? respawnSeconds * 0.55f : respawnSeconds;
        }

        protected override void OnRespawned()
        {
            bool hasLure = GameState.Instance != null &&
                           GameState.Instance.IsCampUpgradeUnlocked(UpgradeCatalog.CampBoarLure);
            IsGolden = hasLure && Random.value < 0.14f;
            ApplyTintOverride(IsGolden ? Palette.GoldenBoar : (Color?)null);
            PickNextWanderPoint();
        }

        private void PickNextWanderPoint()
        {
            for (int attempt = 0; attempt < 6; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * wanderRadius;
                Vector3 pt = HomePosition + new Vector3(offset.x, 0f, offset.y);
                if (new Vector2(pt.x, pt.z).magnitude >= campKeepoutRadius + 1f)
                {
                    _wanderTarget = pt;
                    return;
                }
            }
            _wanderTarget = HomePosition;
        }
    }
}
