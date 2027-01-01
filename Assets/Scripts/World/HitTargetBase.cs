using System;
using System.Collections;
using Incremental.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Base class for punchable targets (Finite Boars, Respawning Ghibli Trees, Respawning Granite Stones).
    /// Supports double-precision HP/damage, MaterialPropertyBlock hit flash, wobble,
    /// chunk-pooled recycling on 50x terrain, optional non-respawning permanence, and custom drop hooks.
    /// </summary>
    [NoAutoStaticsCleanup]
    public abstract class HitTargetBase : MonoBehaviour
    {
        [Header("Target Stats")]
        [SerializeField] protected TargetKind kind = TargetKind.Boar;
        [SerializeField] protected double maxHp = 80.0;
        [SerializeField] protected float respawnSeconds = 12f;
        [SerializeField] protected float popupHeight = 1.6f;

        [Header("Visual Root")]
        [SerializeField] protected Transform visualRoot;
        [SerializeField] protected GameObject pickupPrefab;

        public TargetKind Kind => kind;
        public double MaxHp => maxHp;
        public double CurrentHp { get; protected set; }
        public bool IsAlive { get; protected set; } = true;
        public bool IsGolden { get; protected set; }
        public long SpawnRecordId { get; set; } = -1L;
        public int PoolVariantIndex { get; set; }

        protected virtual bool AllowRespawn => true;

        /// <summary>Optional callback fired when defeated so WorldSpawner can track persistent/chunk state.</summary>
        public Action<HitTargetBase> OnDefeatedCallback;

        protected Vector3 BaseVisualScale = Vector3.one;
        protected Vector3 HomePosition;
        protected Renderer[] Renderers => _renderers;
        private Renderer[] _renderers;
        private Collider[] _colliders;
        private MaterialPropertyBlock _mpb;
        private Coroutine _flashRoutine;
        private Coroutine _wobbleRoutine;
        private Coroutine _deathRoutine;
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
            double hp,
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
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            CurrentHp = maxHp;
            IsAlive = true;
        }

        public virtual void ResetForPoolSpawn(Vector3 worldPos, Quaternion rot, bool isGolden, bool isAliveNow, long recordId = -1L)
        {
            StopAllLocalRoutines();
            transform.SetPositionAndRotation(worldPos, rot);
            HomePosition = worldPos;
            SpawnRecordId = recordId;
            IsGolden = isGolden;
            CurrentHp = maxHp;
            IsAlive = isAliveNow;

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.identity;
                visualRoot.localScale = BaseVisualScale;
                visualRoot.gameObject.SetActive(isAliveNow);
            }

            SetCollidersEnabled(isAliveNow);
            ApplyTintOverride(isGolden ? Palette.GoldenBoar : (Color?)null);
        }

        public virtual void ApplyHit(double damage, bool isCrit, Vector3 hitDirection, string usedGearId = "")
        {
            if (!IsAlive) return;

            CurrentHp = Math.Max(0.0, CurrentHp - damage);
            bool killed = CurrentHp <= 0.0;

            Vector3 popupPos = transform.position + Vector3.up * popupHeight +
                               new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(0f, 0.25f), UnityEngine.Random.Range(-0.35f, 0.35f));

            string dmgText = BigNum.Format(damage);
            GameEvents.RaiseFloatingText(
                popupPos,
                isCrit ? $"{dmgText}!" : dmgText,
                isCrit ? Palette.DamageCrit : Palette.DamageWhite,
                isCrit || killed);

            GameEvents.RaiseTargetHit(new HitEventData
            {
                Position = transform.position + Vector3.up * (popupHeight * 0.6f),
                Kind = kind,
                Damage = damage,
                IsCrit = isCrit,
                IsKill = killed,
                IsGolden = IsGolden,
                UsedGearId = usedGearId ?? string.Empty
            });

            if (gameObject.activeInHierarchy)
            {
                if (_flashRoutine != null) StopCoroutine(_flashRoutine);
                _flashRoutine = StartCoroutine(HitFlashRoutine());

                if (_wobbleRoutine != null) StopCoroutine(_wobbleRoutine);
                _wobbleRoutine = StartCoroutine(HitWobbleRoutine(hitDirection, isCrit));
            }

            OnDamaged(damage, isCrit, hitDirection);

            if (killed)
                HandleDefeated(hitDirection);
        }

        protected virtual void OnDamaged(double damage, bool isCrit, Vector3 hitDirection) { }

        protected virtual void OnPermanentlyDefeated() { }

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

            double dropCount = StatCalculator.RollDropAmount(state, kind, IsGolden);
            SpawnDrops(dropType, dropCount);

            if (kind == TargetKind.Boar && state != null)
            {
                double xp = StatCalculator.GetBoarXp(state, IsGolden);
                state.AddXp(xp);
                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * (popupHeight + 0.55f),
                    $"+{BigNum.Format(xp)} XP",
                    Palette.XpGold,
                    IsGolden);
            }

            if (!AllowRespawn)
                OnPermanentlyDefeated();

            OnDefeatedCallback?.Invoke(this);

            if (gameObject.activeInHierarchy)
            {
                if (_deathRoutine != null) StopCoroutine(_deathRoutine);
                _deathRoutine = StartCoroutine(DeathAndRespawnRoutine(hitDirection));
            }
        }

        protected virtual void SpawnDrops(ResourceType dropType, double dropCount)
        {
            SpawnPickups(dropType, dropCount);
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

        protected void SpawnPickups(ResourceType type, double totalAmount)
        {
            int orbCount = totalAmount < 4.0 ? (int)Math.Max(1.0, Math.Round(totalAmount)) : 4;
            double perOrb = Math.Floor(totalAmount / orbCount);
            double remainder = totalAmount - perOrb * orbCount;

            for (int i = 0; i < orbCount; i++)
            {
                double amt = perOrb + (i == 0 ? remainder : 0.0);
                if (amt <= 0) continue;
                Vector3 spawnPos = transform.position + Vector3.up * 0.75f;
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

        private void StopAllLocalRoutines()
        {
            if (_flashRoutine != null) { StopCoroutine(_flashRoutine); _flashRoutine = null; }
            if (_wobbleRoutine != null) { StopCoroutine(_wobbleRoutine); _wobbleRoutine = null; }
            if (_deathRoutine != null) { StopCoroutine(_deathRoutine); _deathRoutine = null; }
        }

        protected virtual void RestoreRestingVisuals()
        {
            if (IsGolden)
                ApplyTintOverride(Palette.GoldenBoar);
            else
                ApplyTintOverride(null);
        }

        private IEnumerator HitFlashRoutine()
        {
            ApplyTintOverride(Palette.HitFlash);
            yield return new WaitForSeconds(0.08f);
            RestoreRestingVisuals();
            _flashRoutine = null;
        }

        private IEnumerator HitWobbleRoutine(Vector3 hitDir, bool isCrit)
        {
            float amp = isCrit ? 0.22f : 0.12f;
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
            Quaternion startRot = visualRoot.localRotation;
            Vector3 fallAxis = Vector3.Cross(Vector3.up, hitDirection.sqrMagnitude > 0.01f ? hitDirection.normalized : Vector3.forward);
            if (fallAxis.sqrMagnitude < 0.01f) fallAxis = Vector3.right;
            Quaternion endRot = kind == TargetKind.Tree
                ? Quaternion.AngleAxis(82f, fallAxis) * startRot
                : startRot;

            yield return Ease.Tween(0.28f, t =>
            {
                if (visualRoot == null) return;
                visualRoot.localRotation = Quaternion.Slerp(startRot, endRot, t);
                visualRoot.localScale = Vector3.Lerp(BaseVisualScale, BaseVisualScale * 0.05f, t);
            }, Ease.OutCubic, unscaled: false);

            SetVisualVisible(false);

            if (!AllowRespawn)
            {
                _deathRoutine = null;
                yield break;
            }

            yield return new WaitForSeconds(GetEffectiveRespawnTime());

            // Respawn flush on terrain with OutBack pop!
            transform.position = WorldSpawner.SampleGroundPosition(HomePosition);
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

            _deathRoutine = null;
        }
    }
}
