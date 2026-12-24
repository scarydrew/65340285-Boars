using System.Collections;
using Incremental.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Base class for punchable targets (Boars, Pine Trees, Granite Stones).
    /// Handles HP, MaterialPropertyBlock hit flash, squash/wobble, damage popups,
    /// loot orb drops, and clean pooling/respawn.
    /// </summary>
    [NoAutoStaticsCleanup]
    public abstract class HitTargetBase : MonoBehaviour
    {
        [Header("Target Stats")]
        [SerializeField] protected TargetKind kind = TargetKind.Boar;
        [SerializeField] protected int maxHp = 7;
        [SerializeField] protected float respawnSeconds = 12f;
        [SerializeField] protected float popupHeight = 1.6f;

        [Header("Visual Root")]
        [SerializeField] protected Transform visualRoot;
        [SerializeField] protected GameObject pickupPrefab;

        public TargetKind Kind => kind;
        public int MaxHp => maxHp;
        public int CurrentHp { get; protected set; }
        public bool IsAlive { get; protected set; } = true;
        public bool IsGolden { get; protected set; }

        protected Vector3 BaseVisualScale = Vector3.one;
        protected Vector3 HomePosition;
        private Renderer[] _renderers;
        private Collider[] _colliders;
        private MaterialPropertyBlock _mpb;
        private Coroutine _flashRoutine;
        private Coroutine _wobbleRoutine;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        protected virtual void Awake()
        {
            if (visualRoot == null) visualRoot = transform;
            BaseVisualScale = visualRoot.localScale;
            HomePosition = transform.position;
            _renderers = GetComponentsInChildren<Renderer>(true);
            _colliders = GetComponentsInChildren<Collider>(true);
            _mpb = new MaterialPropertyBlock();
            CurrentHp = maxHp;
        }

        public void ConfigureRuntime(
            TargetKind targetKind,
            int hp,
            float respawn,
            Transform visual,
            GameObject pickup)
        {
            kind = targetKind;
            maxHp = hp;
            respawnSeconds = respawn;
            visualRoot = visual != null ? visual : transform;
            pickupPrefab = pickup;
            BaseVisualScale = visualRoot.localScale;
            HomePosition = transform.position;
            _renderers = GetComponentsInChildren<Renderer>(true);
            _colliders = GetComponentsInChildren<Collider>(true);
            CurrentHp = maxHp;
            IsAlive = true;
        }

        public virtual void ApplyHit(int damage, bool isCrit, Vector3 hitDirection)
        {
            if (!IsAlive) return;

            CurrentHp = Mathf.Max(0, CurrentHp - damage);
            bool killed = CurrentHp <= 0;

            Vector3 popupPos = transform.position + Vector3.up * popupHeight +
                               new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0f, 0.25f), Random.Range(-0.35f, 0.35f));

            GameEvents.RaiseFloatingText(
                popupPos,
                isCrit ? $"{damage}!" : damage.ToString(),
                isCrit ? Palette.DamageCrit : Palette.DamageWhite,
                isCrit || killed);

            GameEvents.RaiseTargetHit(new HitEventData
            {
                Position = transform.position + Vector3.up * (popupHeight * 0.6f),
                Kind = kind,
                Damage = damage,
                IsCrit = isCrit,
                IsKill = killed,
                IsGolden = IsGolden
            });

            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(HitFlashRoutine());

            if (_wobbleRoutine != null) StopCoroutine(_wobbleRoutine);
            _wobbleRoutine = StartCoroutine(HitWobbleRoutine(hitDirection, isCrit));

            OnDamaged(damage, isCrit, hitDirection);

            if (killed)
                HandleDefeated(hitDirection);
        }

        protected virtual void OnDamaged(int damage, bool isCrit, Vector3 hitDirection) { }

        protected virtual void HandleDefeated(Vector3 hitDirection)
        {
            IsAlive = false;
            SetCollidersEnabled(false);

            var state = GameState.Instance;
            state?.RecordKillOrGather(kind, IsGolden);

            ResourceType dropType = kind switch
            {
                TargetKind.Boar => ResourceType.Meat,
                TargetKind.Tree => ResourceType.Wood,
                _ => ResourceType.Stone
            };

            int dropCount = StatCalculator.RollDropAmount(state, kind, IsGolden);
            SpawnPickups(dropType, dropCount);

            if (kind == TargetKind.Boar && state != null)
            {
                int xp = StatCalculator.GetBoarXp(state, IsGolden);
                state.AddXp(xp);
                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * (popupHeight + 0.5f),
                    $"+{xp} XP",
                    Palette.XpGold,
                    IsGolden);
            }

            StartCoroutine(DeathAndRespawnRoutine(hitDirection));
        }

        protected virtual float GetEffectiveRespawnTime() => respawnSeconds;

        protected virtual void OnRespawned() { }

        protected void SetVisualVisible(bool visible)
        {
            if (visualRoot != null)
                visualRoot.gameObject.SetActive(visible);
        }

        protected void SetCollidersEnabled(bool enabled)
        {
            if (_colliders == null) return;
            for (int i = 0; i < _colliders.Length; i++)
                if (_colliders[i] != null)
                    _colliders[i].enabled = enabled;
        }

        protected void SpawnPickups(ResourceType type, int totalAmount)
        {
            // Spawn individual orbs up to 5 (grouping surplus into the last orb so drops stay snappy)
            int orbCount = Mathf.Clamp(totalAmount, 1, 5);
            int basePerOrb = totalAmount / orbCount;
            int remainder = totalAmount % orbCount;

            for (int i = 0; i < orbCount; i++)
            {
                int amt = basePerOrb + (i < remainder ? 1 : 0);
                Vector3 spawnPos = transform.position + Vector3.up * 0.7f;
                GameObject orbObj = pickupPrefab != null
                    ? Instantiate(pickupPrefab, spawnPos, Quaternion.identity)
                    : PickupItem.CreateRuntimePickup(spawnPos);

                var pickup = orbObj.GetComponent<PickupItem>();
                if (pickup != null)
                    pickup.Initialize(type, amt, spawnPos);
            }
        }

        protected void ApplyTintOverride(Color? tintColor)
        {
            if (_renderers == null || _mpb == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                if (tintColor.HasValue)
                {
                    _mpb.SetColor(BaseColorId, tintColor.Value);
                    _mpb.SetColor(EmissionColorId, tintColor.Value * 0.35f);
                }
                else
                {
                    _mpb.Clear();
                }
                r.SetPropertyBlock(_mpb);
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            ApplyTintOverride(Palette.HitFlash);
            yield return new WaitForSeconds(0.08f);
            if (IsGolden)
                ApplyTintOverride(Palette.GoldenBoar);
            else
                ApplyTintOverride(null);
            _flashRoutine = null;
        }

        private IEnumerator HitWobbleRoutine(Vector3 hitDir, bool isCrit)
        {
            float amp = isCrit ? 0.24f : 0.14f;
            float elapsed = 0f;
            const float dur = 0.16f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float p = elapsed / dur;
                float s = Mathf.Sin(p * Mathf.PI);
                if (visualRoot != null)
                {
                    visualRoot.localScale = new Vector3(
                        BaseVisualScale.x * (1f + amp * s),
                        BaseVisualScale.y * (1f - amp * 0.85f * s),
                        BaseVisualScale.z * (1f + amp * s));
                }
                yield return null;
            }
            if (visualRoot != null)
                visualRoot.localScale = BaseVisualScale;
            _wobbleRoutine = null;
        }

        private IEnumerator DeathAndRespawnRoutine(Vector3 hitDirection)
        {
            // Quick collapse / topple animation
            Quaternion startRot = visualRoot.localRotation;
            Vector3 fallAxis = Vector3.Cross(Vector3.up, hitDirection.sqrMagnitude > 0.01f ? hitDirection.normalized : Vector3.forward);
            if (fallAxis.sqrMagnitude < 0.01f) fallAxis = Vector3.right;
            Quaternion endRot = kind == TargetKind.Tree
                ? Quaternion.AngleAxis(82f, fallAxis) * startRot
                : startRot;

            yield return Ease.Tween(0.24f, t =>
            {
                if (visualRoot == null) return;
                visualRoot.localRotation = Quaternion.Slerp(startRot, endRot, t);
                visualRoot.localScale = Vector3.Lerp(BaseVisualScale, BaseVisualScale * 0.05f, t);
            }, Ease.OutCubic, unscaled: false);

            SetVisualVisible(false);

            yield return new WaitForSeconds(GetEffectiveRespawnTime());

            // Respawn with juicy OutBack pop!
            transform.position = HomePosition;
            CurrentHp = maxHp;
            IsAlive = true;
            OnRespawned();

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.identity;
                visualRoot.localScale = Vector3.zero;
            }
            SetVisualVisible(true);
            SetCollidersEnabled(true);

            yield return Ease.Tween(0.28f, t =>
            {
                if (visualRoot != null)
                    visualRoot.localScale = BaseVisualScale * t;
            }, Ease.OutBack, unscaled: false);

            if (visualRoot != null)
                visualRoot.localScale = BaseVisualScale;
        }
    }
}
