using System;
using System.Collections.Generic;
using Incremental.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Base class for punchable targets (Finite Boars, Respawning Ghibli Trees, Respawning Granite Stones).
    /// Supports double-precision HP/damage, zero-allocation MaterialPropertyBlock hit flash, wobble & death tween
    /// driven from a single centralized active-FX list (zero per-hit Coroutine/WaitForSeconds/lambda GC!).
    /// </summary>
    [NoAutoStaticsCleanup]
    public abstract class HitTargetBase : MonoBehaviour
    {
        private static readonly List<HitTargetBase> ActiveFxTargets = new List<HitTargetBase>(64);
        private static MaterialPropertyBlock _sharedMpb;
        private static MaterialPropertyBlock SharedMpb => _sharedMpb ??= new MaterialPropertyBlock();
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
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        // Zero-allocation centralized FX state (replaces per-hit Coroutines & WaitForSeconds!)
        private int _fxListIndex = -1;
        private float _flashRemaining;
        private bool _wobbleActive;
        private float _wobbleElapsed;
        private float _wobbleAmp;
        private byte _deathPhase; // 0=None, 1=Shrinking/Falling, 2=WaitingRespawn, 3=PopInRespawn
        private float _deathElapsed;
        private float _respawnWait;
        private Quaternion _deathStartRot;
        private Quaternion _deathEndRot;

        public static void TickAllActiveFx(float dt)
        {
            for (int i = ActiveFxTargets.Count - 1; i >= 0; i--)
            {
                var t = ActiveFxTargets[i];
                if (t == null || !t.gameObject.activeInHierarchy)
                {
                    RemoveFxAt(i);
                    continue;
                }
                if (!t.TickLocalFx(dt))
                    RemoveFxAt(i);
            }
        }

        private void EnsureRegisteredForFx()
        {
            if (_fxListIndex >= 0) return;
            _fxListIndex = ActiveFxTargets.Count;
            ActiveFxTargets.Add(this);
        }

        private void UnregisterFromFx()
        {
            if (_fxListIndex < 0) return;
            RemoveFxAt(_fxListIndex);
        }

        private static void RemoveFxAt(int idx)
        {
            int last = ActiveFxTargets.Count - 1;
            var removed = ActiveFxTargets[idx];
            if (removed != null) removed._fxListIndex = -1;
            if (idx < last)
            {
                var swapped = ActiveFxTargets[last];
                ActiveFxTargets[idx] = swapped;
                if (swapped != null) swapped._fxListIndex = idx;
            }
            ActiveFxTargets.RemoveAt(last);
        }

        protected virtual void Awake()
        {
            if (visualRoot == null) visualRoot = transform;
            BaseVisualScale = visualRoot.localScale;
            HomePosition = transform.position;
            _renderers = GetComponentsInChildren<Renderer>(true);
            _colliders = GetComponentsInChildren<Collider>(true);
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
                ApplyTintOverride(Palette.HitFlash);
                _flashRemaining = 0.08f;
                _wobbleActive = true;
                _wobbleElapsed = 0f;
                _wobbleAmp = isCrit ? 0.22f : 0.12f;
                EnsureRegisteredForFx();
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
                _wobbleActive = false;
                _deathStartRot = visualRoot != null ? visualRoot.localRotation : Quaternion.identity;
                Vector3 fallAxis = Vector3.Cross(Vector3.up, hitDirection.sqrMagnitude > 0.01f ? hitDirection.normalized : Vector3.forward);
                if (fallAxis.sqrMagnitude < 0.01f) fallAxis = Vector3.right;
                _deathEndRot = kind == TargetKind.Tree
                    ? Quaternion.AngleAxis(82f, fallAxis) * _deathStartRot
                    : _deathStartRot;
                _deathPhase = 1;
                _deathElapsed = 0f;
                EnsureRegisteredForFx();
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
            if (_renderers == null) return;
            var mpb = SharedMpb;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                if (tintColor.HasValue)
                {
                    mpb.SetColor(BaseColorId, tintColor.Value);
                    mpb.SetColor(EmissionColorId, tintColor.Value * 0.35f);
                }
                else
                {
                    mpb.Clear();
                }
                r.SetPropertyBlock(mpb);
            }
        }

        private void StopAllLocalRoutines()
        {
            _flashRemaining = 0f;
            _wobbleActive = false;
            _deathPhase = 0;
            UnregisterFromFx();
        }

        protected virtual void RestoreRestingVisuals()
        {
            if (IsGolden)
                ApplyTintOverride(Palette.GoldenBoar);
            else
                ApplyTintOverride(null);
        }

        private bool TickLocalFx(float dt)
        {
            bool anyActive = false;

            if (_flashRemaining > 0f)
            {
                _flashRemaining -= dt;
                if (_flashRemaining <= 0f)
                {
                    _flashRemaining = 0f;
                    RestoreRestingVisuals();
                }
                else
                {
                    anyActive = true;
                }
            }

            if (_wobbleActive)
            {
                const float dur = 0.16f;
                _wobbleElapsed += dt;
                if (_wobbleElapsed < dur)
                {
                    float s = Mathf.Sin((_wobbleElapsed / dur) * Mathf.PI);
                    if (visualRoot != null)
                    {
                        visualRoot.localScale = new Vector3(
                            BaseVisualScale.x * (1f + _wobbleAmp * s),
                            BaseVisualScale.y * (1f - _wobbleAmp * 0.85f * s),
                            BaseVisualScale.z * (1f + _wobbleAmp * s));
                    }
                    anyActive = true;
                }
                else
                {
                    _wobbleActive = false;
                    if (visualRoot != null && _deathPhase == 0)
                        visualRoot.localScale = BaseVisualScale;
                }
            }

            if (_deathPhase == 1)
            {
                const float dur = 0.28f;
                _deathElapsed += dt;
                float rawT = Mathf.Clamp01(_deathElapsed / dur);
                float t = Ease.OutCubic(rawT);
                if (visualRoot != null)
                {
                    visualRoot.localRotation = Quaternion.Slerp(_deathStartRot, _deathEndRot, t);
                    visualRoot.localScale = Vector3.Lerp(BaseVisualScale, BaseVisualScale * 0.05f, t);
                }

                if (rawT >= 1f)
                {
                    SetVisualVisible(false);
                    if (!AllowRespawn)
                    {
                        _deathPhase = 0;
                    }
                    else
                    {
                        _deathPhase = 2;
                        _respawnWait = GetEffectiveRespawnTime();
                        anyActive = true;
                    }
                }
                else
                {
                    anyActive = true;
                }
            }
            else if (_deathPhase == 2)
            {
                _respawnWait -= dt;
                if (_respawnWait <= 0f)
                {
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
                    _deathPhase = 3;
                    _deathElapsed = 0f;
                }
                anyActive = true;
            }
            else if (_deathPhase == 3)
            {
                const float dur = 0.28f;
                _deathElapsed += dt;
                float rawT = Mathf.Clamp01(_deathElapsed / dur);
                float t = Ease.OutBack(rawT);
                if (visualRoot != null)
                    visualRoot.localScale = rawT >= 1f ? BaseVisualScale : BaseVisualScale * t;

                if (rawT >= 1f)
                    _deathPhase = 0;
                else
                    anyActive = true;
            }

            return anyActive;
        }
    }
}
