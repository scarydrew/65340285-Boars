using System.Collections;
using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Pre-tiered Frontier World Boss powered by Heroic Fantasy Creatures Full Pack Vol 1 (URP) models & animations!
    /// - Fixed Tier 1..5 HP & Attack Damage regardless of player's current Herd Evolution tier:
    ///   stumbling onto a Tier 4 boss at Tier 2 makes it unmistakably clear you need stronger gear first!
    /// - Auto-discovers each creature's real Animator clips/states (Idle, Walk/Run, Attack, GetHit, Death) so all 5
    ///   creatures (Werewolf, Orc, Cyclops, Hydra, Demon Lord) animate cleanly with zero missing-state warnings!
    /// - Uses melee strikes + a telegraphed Red-Circle Ground Slam; leashes cleanly if the player retreats >38m.
    /// - Permanently grants its account-wide Blessing upon first defeat!
    /// </summary>
    [NoAutoStaticsCleanup]
    public sealed class WorldBossEntity : HitTargetBase
    {
        private enum BossState
        {
            GuardIdle,
            Chase,
            MeleeAttack,
            SlamTelegraph,
            LeashReturn
        }

        private WorldBossDef _def;
        private Animator _animator;
        private BossState _state = BossState.GuardIdle;
        private float _stateTimer;
        private float _attackCooldown = 1.6f;
        private float _slamCooldown = 6.0f;
        private bool _hudBroadcastActive;
        private double _lastHudHp = -1.0;
        private int _lastHudPlayerTier = -1;
        private string _cachedHudSubtitle;
        private Material _auraMat;
        private bool _hitApplied;
        private bool _deathTriggered;

        private GameObject _slamRingRoot;
        private Transform _slamFillDisk;
        private Vector3 _slamCenter;
        private float _slamElapsed;
        private const float SlamRadius = 4.2f;
        private const float SlamFuse = 1.25f;

        // Auto-detected animator state hashes from each creature's native AnimatorController
        private int _hashIdle;
        private int _hashMove;
        private int _hashAttack1;
        private int _hashAttack2;
        private int _hashHit;
        private int _hashDeath;
        private int _currentAnimHash;

        private static Material _ringBorderMat;
        private static Material _ringFillMat;

        public WorldBossDef Def => _def;
        protected override bool AllowRespawn => false;

        public void InitializeWorldBoss(WorldBossDef def)
        {
            _def = def;
            kind = TargetKind.Boar; // Benefits from Boar weapons & combat damage!
            maxHp = def.FixedMaxHp;
            CurrentHp = maxHp;
            IsAlive = true;
            IsGolden = false;
            popupHeight = 2.6f * def.VisualScale;

            Vector3 grounded = WorldSpawner.SampleGroundPosition(def.WorldPosition);
            transform.position = grounded;
            HomePosition = grounded;
            transform.localScale = Vector3.one * def.VisualScale;
            BaseVisualScale = visualRoot != null ? visualRoot.localScale : transform.localScale;

            _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null)
            {
                _animator.enabled = true;
                _animator.applyRootMotion = false; // We drive clean deterministic ground movement!
                _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                CacheCreatureAnimatorStates();
                PlayAnim(_hashIdle, 0.05f);
            }

            EnsureBossCollider();
            AttachBossLairAura(def.AuraColor);
        }

        private void EnsureBossCollider()
        {
            var cols = GetComponentsInChildren<Collider>(true);
            bool hasCol = false;
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null)
                {
                    cols[i].enabled = true;
                    hasCol = true;
                }
            }
            if (!hasCol)
            {
                var cap = gameObject.AddComponent<CapsuleCollider>();
                cap.radius = 0.85f;
                cap.height = 2.4f;
                cap.center = new Vector3(0f, 1.2f, 0f);
            }
        }

        private void AttachBossLairAura(Color auraColor)
        {
            Shader unlit = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");

            // Subtle glowing rune ring beneath the boss so players spot them clearly in the forest!
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.name = "WorldBossAuraRing";
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ring.transform.localScale = new Vector3(2.8f, 0.015f, 2.8f);
            var mr = ring.GetComponent<MeshRenderer>();
            if (mr != null && unlit != null)
            {
                _auraMat = new Material(unlit);
                _auraMat.color = new Color(auraColor.r, auraColor.g, auraColor.b, 0.36f);
                _auraMat.renderQueue = 3020;
                mr.sharedMaterial = _auraMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var lightGo = new GameObject("WorldBossAuraLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = auraColor;
            l.intensity = 9f;
            l.range = 12f;
            l.shadows = LightShadows.None;
        }

        private void CacheCreatureAnimatorStates()
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;

            // Exact verified native state names from Heroic Fantasy Creatures Full Pack Vol 1 controllers!
            _hashIdle    = TryResolveValidStateHash("idleBreathe", "IdleCombat", "idleLookAround", "IdleBreathe", "Idle", "IdleNormal");
            _hashMove    = TryResolveValidStateHash("run", "Run", "walk", "Walk");
            _hashAttack1 = TryResolveValidStateHash("clawsAttack2HitCombo", "Attack1", "rightHandAttack", "Bite3HitCombo", "SwordAttack1");
            _hashAttack2 = TryResolveValidStateHash("jumpBiteAttack", "2HitComboA", "2fistsCrushAttack", "RoarSpreadToxicBreath", "WhipAttack", "Attack2");
            _hashHit     = TryResolveValidStateHash("getHit1", "GetHit", "GetHitFront1", "GetHit1");
            _hashDeath   = TryResolveValidStateHash("death", "Death");
        }

        private int TryResolveValidStateHash(params string[] candidates)
        {
            if (_animator == null) return 0;
            for (int i = 0; i < candidates.Length; i++)
            {
                if (string.IsNullOrEmpty(candidates[i])) continue;
                int h = Animator.StringToHash(candidates[i]);
                if (_animator.HasState(0, h)) return h;
                // Also try stripping _RM suffix if state lacks it
                if (candidates[i].EndsWith("_RM"))
                {
                    int h2 = Animator.StringToHash(candidates[i].Substring(0, candidates[i].Length - 3));
                    if (_animator.HasState(0, h2)) return h2;
                }
            }
            return 0;
        }

        private void PlayAnim(int stateHash, float fade = 0.12f, bool force = false)
        {
            if (_animator == null || !_animator.enabled || stateHash == 0) return;
            if (!force && _currentAnimHash == stateHash) return;
            _currentAnimHash = stateHash;
            _animator.CrossFade(stateHash, fade, 0);
        }

        private void OnDestroy()
        {
            ClearSlamVisual();
            if (_auraMat != null)
            {
                Destroy(_auraMat);
                _auraMat = null;
            }
            if (_hudBroadcastActive)
            {
                _hudBroadcastActive = false;
                GameEvents.RaiseWorldBossHudChanged(false, string.Empty, string.Empty, 1, 0, 1);
            }
        }

        private void Update()
        {
            if (!IsAlive || _def == null) return;

            Transform player = WorldSpawner.PlayerTransform;
            if (player == null) return;

            float dt = Time.deltaTime;
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            float distToPlayer = toPlayer.magnitude;

            // Only tick full AI when player is within 65m
            if (distToPlayer > 65f)
            {
                if (_hudBroadcastActive)
                {
                    _hudBroadcastActive = false;
                    GameEvents.RaiseWorldBossHudChanged(false, string.Empty, string.Empty, _def.Tier, 0, 1);
                }
                if (_animator != null && _animator.enabled) _animator.enabled = false;
                return;
            }

            if (_animator != null && !_animator.enabled)
            {
                _animator.enabled = true;
                PlayAnim(_hashIdle, 0.05f, force: true);
            }

            // Broadcast Boss HUD Bar only when visibility, tier, or HP changes (eliminates per-frame string GC!)
            bool shouldShowHud = distToPlayer <= 38f &&
                                 (WorldSpawner.Instance == null || WorldSpawner.Instance.ActiveFinalBoss == null);
            if (shouldShowHud)
            {
                int playerTier = GameState.Instance != null ? GameState.Instance.GetCurrentHerdTierIndex() : 1;
                if (!_hudBroadcastActive || playerTier != _lastHudPlayerTier || System.Math.Abs(CurrentHp - _lastHudHp) > 0.5)
                {
                    if (playerTier != _lastHudPlayerTier || string.IsNullOrEmpty(_cachedHudSubtitle))
                    {
                        _lastHudPlayerTier = playerTier;
                        string dangerTag = _def.Tier > playerTier ? $" · ⚠ DANGER (T{_def.Tier} BOSS!)" : $" · REWARD: {_def.RewardTitle.ToUpperInvariant()}";
                        _cachedHudSubtitle = $"TIER {_def.Tier} WORLD BOSS{dangerTag}";
                    }
                    _hudBroadcastActive = true;
                    _lastHudHp = CurrentHp;
                    GameEvents.RaiseWorldBossHudChanged(true, _def.DisplayName, _cachedHudSubtitle, _def.Tier, CurrentHp, MaxHp);
                }
            }
            else if (_hudBroadcastActive)
            {
                _hudBroadcastActive = false;
                _lastHudHp = -1.0;
                GameEvents.RaiseWorldBossHudChanged(false, string.Empty, string.Empty, _def.Tier, 0, 1);
            }

            bool playerDead = PlayerVitals.Instance != null && PlayerVitals.Instance.IsDead;
            float distFromHome = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z),
                                                  new Vector3(HomePosition.x, 0f, HomePosition.z));

            if (playerDead || distFromHome > 38f || distToPlayer > 42f)
            {
                if (_state != BossState.GuardIdle && _state != BossState.LeashReturn)
                {
                    ClearSlamVisual();
                    _state = BossState.LeashReturn;
                }
            }

            _attackCooldown = Mathf.Max(0f, _attackCooldown - dt);
            _slamCooldown = Mathf.Max(0f, _slamCooldown - dt);

            switch (_state)
            {
                case BossState.GuardIdle:
                    PlayAnim(_hashIdle, 0.16f);
                    // Aggro if player wanders close into its sacred clearing (<= 13.5m)
                    if (!playerDead && distToPlayer <= 13.5f)
                    {
                        _state = BossState.Chase;
                        GameEvents.RaiseBoarAggroAttack(transform.position, true);
                    }
                    break;

                case BossState.LeashReturn:
                {
                    Vector3 toHome = HomePosition - transform.position;
                    toHome.y = 0f;
                    // Slowly regenerate HP while resetting so retreating & returning resets the duel cleanly
                    CurrentHp = System.Math.Min(MaxHp, CurrentHp + MaxHp * 0.25 * dt);
                    if (toHome.sqrMagnitude < 1.2f)
                    {
                        CurrentHp = MaxHp;
                        _state = BossState.GuardIdle;
                        PlayAnim(_hashIdle, 0.15f);
                    }
                    else
                    {
                        Vector3 d = toHome.normalized;
                        Vector3 next = transform.position + d * (7.5f * dt);
                        transform.position = WorldSpawner.SampleGroundPosition(next);
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d, Vector3.up), dt * 7f);
                        PlayAnim(_hashMove, 0.12f);
                    }
                    break;
                }

                case BossState.Chase:
                {
                    Vector3 dir = distToPlayer > 0.01f ? toPlayer / distToPlayer : transform.forward;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), dt * 8f);

                    float meleeRange = 2.6f + _def.VisualScale * 0.85f;
                    if (_slamCooldown <= 0f && distToPlayer <= 10.5f)
                    {
                        StartSlamTelegraph(player.position);
                        return;
                    }

                    if (distToPlayer <= meleeRange && _attackCooldown <= 0f)
                    {
                        _state = BossState.MeleeAttack;
                        _stateTimer = 0.72f;
                        _hitApplied = false;
                        PlayAnim(Random.value < 0.5f ? _hashAttack1 : _hashAttack2, 0.06f, force: true);
                        GameEvents.RaiseBoarAggroAttack(transform.position, true);
                        return;
                    }

                    if (distToPlayer > meleeRange * 0.85f)
                    {
                        float speed = 5.4f + _def.Tier * 0.45f;
                        Vector3 next = WorldSpawner.ResolveObstaclePosition(transform.position + dir * (speed * dt), 1.2f, out _);
                        transform.position = WorldSpawner.SampleGroundPosition(next);
                        PlayAnim(_hashMove, 0.12f);
                    }
                    else
                    {
                        PlayAnim(_hashIdle, 0.14f);
                    }
                    break;
                }

                case BossState.MeleeAttack:
                {
                    _stateTimer -= dt;
                    if (!_hitApplied && _stateTimer <= 0.36f)
                    {
                        _hitApplied = true;
                        float strikeReach = 3.2f + _def.VisualScale * 0.95f;
                        if (distToPlayer <= strikeReach && PlayerVitals.Instance != null)
                        {
                            Vector3 dir = distToPlayer > 0.01f ? toPlayer / distToPlayer : transform.forward;
                            PlayerVitals.Instance.TakeDamage(_def.AttackDamage, _def.Tier, dir, _def.DisplayName);
                        }
                    }
                    if (_stateTimer <= 0f)
                    {
                        _state = BossState.Chase;
                        _attackCooldown = 1.55f;
                    }
                    break;
                }

                case BossState.SlamTelegraph:
                {
                    _slamElapsed += dt;
                    float p = Mathf.Clamp01(_slamElapsed / SlamFuse);
                    if (_slamFillDisk != null)
                    {
                        float d = Mathf.Max(0.2f, SlamRadius * 2f * p);
                        _slamFillDisk.localScale = new Vector3(d, 0.025f, d);
                    }

                    if (_slamElapsed >= SlamFuse)
                    {
                        PlayAnim(_hashAttack2 != 0 ? _hashAttack2 : _hashAttack1, 0.05f, force: true);
                        GameEvents.RaiseBossAbilityTriggered("aoe_blast", _slamCenter);

                        Vector3 diff = player.position - _slamCenter;
                        diff.y = 0f;
                        if (diff.sqrMagnitude <= SlamRadius * SlamRadius && PlayerVitals.Instance != null)
                        {
                            Vector3 knock = diff.sqrMagnitude > 0.01f ? diff.normalized : transform.forward;
                            PlayerVitals.Instance.TakeDamage(_def.SlamDamage, _def.Tier, knock, $"{_def.DisplayName} (Heavy Slam)");
                        }

                        ClearSlamVisual();
                        _state = BossState.Chase;
                        _slamCooldown = 6.5f;
                        _attackCooldown = 1.2f;
                    }
                    break;
                }
            }
        }

        private void StartSlamTelegraph(Vector3 targetPos)
        {
            ClearSlamVisual();
            EnsureTelegraphMaterials();

            _slamCenter = WorldSpawner.SampleGroundPosition(targetPos);
            _slamElapsed = 0f;
            _state = BossState.SlamTelegraph;

            _slamRingRoot = new GameObject("WorldBossSlamTelegraph");
            _slamRingRoot.transform.position = _slamCenter + Vector3.up * 0.09f;

            var outer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(outer.GetComponent<Collider>());
            outer.transform.SetParent(_slamRingRoot.transform, false);
            outer.transform.localScale = new Vector3(SlamRadius * 2f, 0.02f, SlamRadius * 2f);
            var omr = outer.GetComponent<MeshRenderer>();
            omr.sharedMaterial = _ringBorderMat;
            omr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(inner.GetComponent<Collider>());
            inner.transform.SetParent(_slamRingRoot.transform, false);
            inner.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            inner.transform.localScale = new Vector3(0.2f, 0.025f, 0.2f);
            var imr = inner.GetComponent<MeshRenderer>();
            imr.sharedMaterial = _ringFillMat;
            imr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _slamFillDisk = inner.transform;

            GameEvents.RaiseBossAbilityTriggered("aoe_warn", _slamCenter);
        }

        private void ClearSlamVisual()
        {
            if (_slamRingRoot != null)
            {
                Destroy(_slamRingRoot);
                _slamRingRoot = null;
                _slamFillDisk = null;
            }
        }

        private static void EnsureTelegraphMaterials()
        {
            if (_ringBorderMat == null)
            {
                Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                _ringBorderMat = new Material(sh);
                _ringBorderMat.color = new Color(0.95f, 0.16f, 0.12f, 0.40f);
                _ringBorderMat.renderQueue = 3050;
            }
            if (_ringFillMat == null)
            {
                Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                _ringFillMat = new Material(sh);
                _ringFillMat.color = new Color(1.0f, 0.30f, 0.14f, 0.72f);
                _ringFillMat.renderQueue = 3060;
            }
        }

        protected override void OnDamaged(double damage, bool isCrit, Vector3 hitDirection)
        {
            if (_state == BossState.GuardIdle || _state == BossState.LeashReturn)
                _state = BossState.Chase;
            if (CurrentHp > 0.0 && _state == BossState.Chase && _hashHit != 0)
                PlayAnim(_hashHit, 0.04f, force: true);
        }

        protected override void HandleDefeated(Vector3 hitDirection)
        {
            if (_deathTriggered) return;
            _deathTriggered = true;
            IsAlive = false;
            SetCollidersEnabled(false);
            ClearSlamVisual();

            if (_hudBroadcastActive)
            {
                _hudBroadcastActive = false;
                GameEvents.RaiseWorldBossHudChanged(false, string.Empty, string.Empty, _def != null ? _def.Tier : 1, 0, 1);
            }

            PlayAnim(_hashDeath, 0.06f, force: true);

            if (_def != null)
            {
                GameState.Instance?.MarkWorldBossDefeated(_def.Id);
                GameState.Instance?.AddXp(_def.BonusXp);
                GameEvents.RaiseWorldBossDefeated(_def.Id, _def.DisplayName, _def.RewardSummary);

                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * (popupHeight + 0.6f),
                    $"{_def.DisplayName} SLAIN! PERMANENT BUFF: {_def.RewardTitle.ToUpperInvariant()}!",
                    Palette.XpGold,
                    true);
            }

            StartCoroutine(DeathDespawnRoutine());
        }

        private IEnumerator DeathDespawnRoutine()
        {
            yield return new WaitForSeconds(2.2f);
            Destroy(gameObject);
        }
    }
}
