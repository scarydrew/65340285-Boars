using System.Collections;
using Incremental.Core;
using Incremental.Feel;
using Incremental.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// JERRY JANKINS — "HE WHO HAS NO LIFE" (Stylized Warrior 04)
    /// The Ultimate 3-Phase Post-Boar-Boss Final Showdown in Starter Camp!
    /// - Dynamically scaled to the player's live DPS & Max HP so the fight lasts ~1.5-2 minutes (never one-shot!).
    /// - Phase 1 (100% -> 66%): Normal heavy weapon swings + Red-Rectangle Ground-Telegraphed Charge Attack.
    /// - Phase 2 (66% -> 33%): Grows larger (1.28x -> 1.52x) + blazing purple/crimson fiery spell aura + adds
    ///   Jumping Ground Pound (leaps high into the air, projects a red circle telegraph, slams down with collision VFX!).
    /// - Phase 3 (33% -> 0%): Grows larger still (1.52x -> 1.78x) + crackling storm/flame aura + adds
    ///   Conal Lightning Sweeping Slash (raises weapon shooting lightning skyward, projects a red ground cone,
    ///   then swings the blazing lightning down across the cone!).
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class GrieferFinalBoss : HitTargetBase
    {
        public static GrieferFinalBoss ActiveInstance { get; private set; }
        public static bool IsFightActive => ActiveInstance != null && ActiveInstance.IsAlive;

        public const string BossDisplayName = "THE LIFELESS ONE";
        public const string BossTitleSubtitle = "SCOURGE OF THE STARTER ZONE";

        private enum State
        {
            Prowl,
            MeleeWindup,
            ChargeTelegraph,
            ChargeDash,
            JumpPoundRise,
            JumpPoundSlam,
            LightningWindup,
            LightningSweep,
            PhaseTransition
        }

        private Animator _animator;
        private Light _auraLight;
        private ParticleSystem _auraEmbers;
        private ParticleSystem _phaseFireAura;
        private ParticleSystem _phaseStormAura;
        private Transform _weaponTipAnchor;

        private int _phase = 1;
        private float _curScale = 1.28f;
        private float _targetScale = 1.28f;
        private State _state = State.Prowl;
        private float _stateTimer;
        private float _meleeCooldown = 1.4f;
        private float _abilityCooldown = 3.0f;
        private int _abilityCycle;
        private bool _meleeHitApplied;
        private bool _deathTriggered;

        // Charge attack state
        private Vector3 _chargeOrigin;
        private Vector3 _chargeDir;
        private float _chargeDistance;
        private float _chargeTraveled;
        private bool _chargeHitPlayer;
        private GameObject _chargeRectRoot;
        private Transform _chargeFillQuad;

        // Phase 2 Jumping Ground Pound state
        private Vector3 _jumpStartPos;
        private Vector3 _jumpTargetPos;
        private float _jumpElapsed;
        private const float JumpDuration = 1.15f;
        private const float JumpRadius = 4.6f;
        private GameObject _poundCircleRoot;
        private Transform _poundFillDisk;

        // Phase 3 Conal Lightning Sweep state
        private Vector3 _coneOrigin;
        private Vector3 _coneForward;
        private float _coneElapsed;
        private bool _coneHitPlayer;
        private const float ConeRange = 15.5f;
        private const float ConeHalfAngleDeg = 28f; // 56-degree wide cone
        private const float LightningWindupDur = 0.95f;
        private const float LightningSweepDur = 0.58f;
        private GameObject _coneRoot;
        private Transform _coneFillMeshTr;
        private GameObject _lightningRoot;
        private LineRenderer[] _lightningBolts;
        private Light _lightningLight;

        private static Material _telegraphBorderMat;
        private static Material _telegraphFillMat;
        private static Material _lightningMat;
        private static Material _shockwaveMat;

        private static readonly int HashIdle    = Animator.StringToHash("Idle");
        private static readonly int HashWalk    = Animator.StringToHash("Walk");
        private static readonly int HashRun     = Animator.StringToHash("Run");
        private static readonly int HashAttack1 = Animator.StringToHash("Attack1");
        private static readonly int HashAttack2 = Animator.StringToHash("Attack2");
        private static readonly int HashAttack3 = Animator.StringToHash("Attack3");

        private int _currentAnimHash;

        protected override bool AllowRespawn => false;

        public void BeginBossFight(Vector3 spawnPos)
        {
            ActiveInstance = this;
            kind = TargetKind.Boar;
            maxHp = StatCalculator.ComputeScaledBossMaxHp(GameState.Instance, 1000.0, 40f);
            CurrentHp = maxHp;
            IsAlive = true;
            IsGolden = false;
            _deathTriggered = false;
            _phase = 1;
            _curScale = 1.28f;
            _targetScale = 1.28f;
            popupHeight = 3.2f;

            Vector3 grounded = WorldSpawner.SampleGroundPosition(spawnPos);
            transform.position = grounded;
            HomePosition = grounded;
            visualRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
            if (visualRoot != null) visualRoot.localScale = Vector3.one * _curScale;
            BaseVisualScale = visualRoot != null ? visualRoot.localScale : Vector3.one * _curScale;

            _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null)
            {
                _animator.enabled = true;
                _animator.applyRootMotion = false;
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                PlayAnim(HashIdle, 0.05f, force: true);
            }

            _auraLight = GetComponentInChildren<Light>(true);
            _auraEmbers = GetComponentInChildren<ParticleSystem>(true);

            EnsureBossCollider();
            LocateWeaponTipAnchor();
            BuildPhaseAuraSystems();

            _state = State.Prowl;
            _meleeCooldown = 1.3f;
            _abilityCooldown = 3.2f;

            GameEvents.RaiseBossPhaseChanged(1, "PHASE I · OVERGEARED GRIEFER");
            GameEvents.RaiseBossStatusChanged(true, $"{BossDisplayName} · {BossTitleSubtitle}", CurrentHp, MaxHp, transform.position);
        }

        private void OnDestroy()
        {
            CleanupAllTelegraphs();
            if (ActiveInstance == this) ActiveInstance = null;
        }

        public override void ApplyHit(double damage, bool isCrit, Vector3 hitDirection, string usedGearId = "")
        {
            if (!IsAlive) return;
            damage = StatCalculator.ClampBossSingleHitDamage(damage, maxHp);
            base.ApplyHit(damage, isCrit, hitDirection, usedGearId);
        }

        public void DevAdvancePhase()
        {
            if (!IsAlive) return;
            if (_phase == 1)
                ApplyHit(Mathf.Max(1f, (float)(CurrentHp - MaxHp * 0.63)), false, Vector3.forward);
            else if (_phase == 2)
                ApplyHit(Mathf.Max(1f, (float)(CurrentHp - MaxHp * 0.30)), false, Vector3.forward);
            else
                ApplyHit(CurrentHp * 2.0, true, Vector3.forward);
        }

        private void EnsureBossCollider()
        {
            var cap = GetComponent<CapsuleCollider>();
            if (cap == null) cap = gameObject.AddComponent<CapsuleCollider>();
            cap.radius = 1.05f;
            cap.height = 2.85f;
            cap.center = new Vector3(0f, 1.42f, 0f);
            cap.enabled = true;
        }

        private void LocateWeaponTipAnchor()
        {
            // Find right hand or cudgel bone so lightning shoots straight out of Jerry Jankins' raised weapon!
            Transform best = null;
            foreach (var tr in GetComponentsInChildren<Transform>(true))
            {
                string n = tr.name.ToLowerInvariant();
                if (n.Contains("cudgel") || n.Contains("weapon") || n.Contains("hand_r") || n.Contains("righthand"))
                {
                    best = tr;
                    if (n.Contains("cudgel") || n.Contains("weapon")) break;
                }
            }
            var anchor = new GameObject("WeaponLightningTip").transform;
            if (best != null)
            {
                anchor.SetParent(best, false);
                anchor.localPosition = new Vector3(0f, 0.55f, 0.15f);
            }
            else
            {
                anchor.SetParent(transform, false);
                anchor.localPosition = new Vector3(0.55f, 2.35f, 0.45f);
            }
            _weaponTipAnchor = anchor;
        }

        private void BuildPhaseAuraSystems()
        {
            Shader psShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");

            // Phase 2 Blazing Fiery Crimson/Purple Spell Aura
            var fireGo = new GameObject("Phase2FieryAura");
            fireGo.transform.SetParent(transform, false);
            fireGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            _phaseFireAura = fireGo.AddComponent<ParticleSystem>();
            var fm = _phaseFireAura.main;
            fm.loop = true;
            fm.playOnAwake = false;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.6f);
            fm.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.55f);
            fm.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.35f, 0.08f), new Color(0.85f, 0.16f, 0.95f));
            fm.maxParticles = 90;
            var fem = _phaseFireAura.emission;
            fem.rateOverTime = 45f;
            var fsh = _phaseFireAura.shape;
            fsh.shapeType = ParticleSystemShapeType.Cone;
            fsh.radius = 0.85f;
            fsh.angle = 18f;
            var fpsr = fireGo.GetComponent<ParticleSystemRenderer>();
            if (psShader != null)
            {
                var m = new Material(psShader);
                m.color = new Color(1f, 0.48f, 0.22f, 0.85f);
                fpsr.sharedMaterial = m;
            }
            fireGo.SetActive(false);

            // Phase 3 Crackling Storm Lightning Aura
            var stormGo = new GameObject("Phase3StormAura");
            stormGo.transform.SetParent(transform, false);
            stormGo.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            _phaseStormAura = stormGo.AddComponent<ParticleSystem>();
            var sm = _phaseStormAura.main;
            sm.loop = true;
            sm.playOnAwake = false;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.92f, 1.0f), new Color(0.95f, 0.98f, 1.0f));
            sm.maxParticles = 80;
            var sem = _phaseStormAura.emission;
            sem.rateOverTime = 55f;
            var ssh = _phaseStormAura.shape;
            ssh.shapeType = ParticleSystemShapeType.Sphere;
            ssh.radius = 1.35f;
            var spsr = stormGo.GetComponent<ParticleSystemRenderer>();
            if (psShader != null)
            {
                var m2 = new Material(psShader);
                m2.color = new Color(0.65f, 0.94f, 1f, 0.95f);
                spsr.sharedMaterial = m2;
            }
            stormGo.SetActive(false);
        }

        private void Update()
        {
            if (!IsAlive) return;

            // Smoothly grow boss size on phase escalation!
            if (!Mathf.Approximately(_curScale, _targetScale))
            {
                _curScale = Mathf.MoveTowards(_curScale, _targetScale, Time.deltaTime * 0.45f);
                if (visualRoot != null) visualRoot.localScale = Vector3.one * _curScale;
                BaseVisualScale = visualRoot != null ? visualRoot.localScale : Vector3.one * _curScale;
                popupHeight = 2.5f * _curScale;
            }

            Transform player = WorldSpawner.PlayerTransform;
            if (player == null) return;
            if (PlayerVitals.Instance != null && PlayerVitals.Instance.IsDead)
            {
                PlayAnim(HashIdle, 0.14f);
                return;
            }

            float dt = Time.deltaTime;
            _meleeCooldown = Mathf.Max(0f, _meleeCooldown - dt);
            _abilityCooldown = Mathf.Max(0f, _abilityCooldown - dt);

            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            switch (_state)
            {
                case State.PhaseTransition:
                    _stateTimer -= dt;
                    FaceDirection(toPlayer, dt * 6f);
                    if (_stateTimer <= 0f)
                        _state = State.Prowl;
                    break;

                case State.Prowl:
                    TickProwl(player, toPlayer, dist, dt);
                    break;

                case State.MeleeWindup:
                    TickMelee(player, toPlayer, dist, dt);
                    break;

                case State.ChargeTelegraph:
                    TickChargeTelegraph(dt);
                    break;

                case State.ChargeDash:
                    TickChargeDash(player, dt);
                    break;

                case State.JumpPoundRise:
                    TickJumpPound(player, dt);
                    break;

                case State.LightningWindup:
                    TickLightningWindup(player, dt);
                    break;

                case State.LightningSweep:
                    TickLightningSweep(player, dt);
                    break;
            }
        }

        private void TickProwl(Transform player, Vector3 toPlayer, float dist, float dt)
        {
            FaceDirection(toPlayer, dt * 7f);

            // Pick a phase-appropriate signature ability when off cooldown
            if (_abilityCooldown <= 0f && dist <= 22f)
            {
                if (_phase == 1)
                {
                    StartChargeAttack(player.position);
                    return;
                }
                if (_phase == 2)
                {
                    _abilityCycle = (_abilityCycle + 1) % 2;
                    if (_abilityCycle == 0) StartJumpGroundPound(player.position);
                    else StartChargeAttack(player.position);
                    return;
                }
                // Phase 3 rotates ALL 3 signature abilities: Conal Lightning, Jump Ground Pound, Charge!
                _abilityCycle = (_abilityCycle + 1) % 3;
                if (_abilityCycle == 0) StartConalLightning(player.position);
                else if (_abilityCycle == 1) StartJumpGroundPound(player.position);
                else StartChargeAttack(player.position);
                return;
            }

            float meleeReach = 2.6f + _curScale * 0.85f;
            if (dist <= meleeReach && _meleeCooldown <= 0f)
            {
                _state = State.MeleeWindup;
                _stateTimer = 0.72f;
                _meleeHitApplied = false;
                int pick = Random.Range(0, 3);
                PlayAnim(pick == 0 ? HashAttack1 : (pick == 1 ? HashAttack2 : HashAttack3), 0.05f, force: true);
                GameEvents.RaiseBoarAggroAttack(transform.position, true);
                return;
            }

            if (dist > meleeReach * 0.82f)
            {
                float moveSpeed = 5.8f + _phase * 0.75f;
                Vector3 dir = dist > 0.01f ? toPlayer / dist : transform.forward;
                Vector3 next = ClampInsideCampArena(transform.position + dir * (moveSpeed * dt));
                transform.position = WorldSpawner.SampleGroundPosition(next);
                PlayAnim(dist > 8.5f ? HashRun : HashWalk, 0.10f);
            }
            else
            {
                PlayAnim(HashIdle, 0.12f);
            }
        }

        private void TickMelee(Transform player, Vector3 toPlayer, float dist, float dt)
        {
            _stateTimer -= dt;
            FaceDirection(toPlayer, dt * 4f);
            if (!_meleeHitApplied && _stateTimer <= 0.34f)
            {
                _meleeHitApplied = true;
                float reach = 3.2f + _curScale * 0.95f;
                if (dist <= reach && PlayerVitals.Instance != null)
                {
                    Vector3 dir = dist > 0.01f ? toPlayer / dist : transform.forward;
                    double dmg = StatCalculator.ComputeScaledBossAttackDamage(GameState.Instance, 6, 160.0, 0.13f);
                    PlayerVitals.Instance.TakeDamage(dmg, 6, dir, $"{BossDisplayName} (Heavy Cleave)");
                }
            }
            if (_stateTimer <= 0f)
            {
                _state = State.Prowl;
                _meleeCooldown = Mathf.Max(1.25f, 1.85f - _phase * 0.18f);
            }
        }

        // =========================================================================
        //  PHASE 1+ ABILITY: RED-RECTANGLE GROUND-TELEGRAPHED CHARGE
        // =========================================================================

        private void StartChargeAttack(Vector3 targetPos)
        {
            CleanupChargeTelegraph();
            EnsureSharedMaterials();

            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.Normalize();

            _chargeOrigin = transform.position;
            _chargeDir = dir;
            _chargeDistance = Mathf.Clamp(Vector3.Distance(transform.position, targetPos) + 5.0f, 9.0f, 19.0f);
            _chargeTraveled = 0f;
            _chargeHitPlayer = false;
            _state = State.ChargeTelegraph;
            _stateTimer = Mathf.Max(0.85f, 1.15f - _phase * 0.10f);

            FaceDirection(_chargeDir, 1f);
            PlayAnim(HashIdle, 0.08f);

            float width = 2.6f * (_curScale / 1.28f);
            _chargeRectRoot = new GameObject("GrieferChargeTelegraph");
            _chargeRectRoot.transform.position = WorldSpawner.SampleGroundPosition(_chargeOrigin + _chargeDir * (_chargeDistance * 0.5f)) + Vector3.up * 0.09f;
            _chargeRectRoot.transform.rotation = Quaternion.LookRotation(_chargeDir, Vector3.up);

            var border = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(border.GetComponent<Collider>());
            border.transform.SetParent(_chargeRectRoot.transform, false);
            border.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            border.transform.localScale = new Vector3(width, _chargeDistance, 1f);
            var bmr = border.GetComponent<MeshRenderer>();
            bmr.sharedMaterial = _telegraphBorderMat;
            bmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(_chargeRectRoot.transform, false);
            fill.transform.localPosition = new Vector3(0f, 0.02f, -_chargeDistance * 0.5f);
            fill.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            fill.transform.localScale = new Vector3(width * 0.92f, 0.2f, 1f);
            var fmr = fill.GetComponent<MeshRenderer>();
            fmr.sharedMaterial = _telegraphFillMat;
            fmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _chargeFillQuad = fill.transform;

            GameEvents.RaiseBossAbilityTriggered("charge_warn", transform.position);
        }

        private void TickChargeTelegraph(float dt)
        {
            float maxDur = Mathf.Max(0.85f, 1.15f - _phase * 0.10f);
            _stateTimer -= dt;
            float u = Mathf.Clamp01(1f - (_stateTimer / maxDur));
            if (_chargeFillQuad != null)
            {
                float curLen = Mathf.Max(0.2f, _chargeDistance * u);
                Vector3 sc = _chargeFillQuad.localScale;
                sc.y = curLen;
                _chargeFillQuad.localScale = sc;
                _chargeFillQuad.localPosition = new Vector3(0f, 0.02f, -_chargeDistance * 0.5f + curLen * 0.5f);
            }
            if (_stateTimer <= 0f)
            {
                _state = State.ChargeDash;
                PlayAnim(HashRun, 0.04f, force: true);
                GameEvents.RaiseBossAbilityTriggered("charge_dash", transform.position);
            }
        }

        private void TickChargeDash(Transform player, float dt)
        {
            float dashSpeed = 23f + _phase * 2.5f;
            float step = dashSpeed * dt;
            _chargeTraveled += step;

            Vector3 next = ClampInsideCampArena(transform.position + _chargeDir * step);
            transform.position = WorldSpawner.SampleGroundPosition(next);

            if (!_chargeHitPlayer && player != null)
            {
                Vector3 diff = player.position - transform.position;
                diff.y = 0f;
                float hitRad = 1.9f + _curScale * 0.6f;
                if (diff.sqrMagnitude <= hitRad * hitRad && PlayerVitals.Instance != null)
                {
                    _chargeHitPlayer = true;
                    double dmg = StatCalculator.ComputeScaledBossAttackDamage(GameState.Instance, 6, 240.0, 0.20f);
                    PlayerVitals.Instance.TakeDamage(dmg, 6, _chargeDir, $"{BossDisplayName} (Reckless Charge)");
                }
            }

            if (_chargeTraveled >= _chargeDistance)
            {
                CleanupChargeTelegraph();
                _state = State.Prowl;
                _abilityCooldown = Mathf.Max(2.6f, 4.2f - _phase * 0.45f);
                _meleeCooldown = 0.85f;
                PlayAnim(HashIdle, 0.10f);
            }
        }

        // =========================================================================
        //  PHASE 2+ ABILITY: JUMPING GROUND POUND (RED CIRCLE + COLLISION VFX!)
        // =========================================================================

        private void StartJumpGroundPound(Vector3 targetPos)
        {
            CleanupPoundTelegraph();
            EnsureSharedMaterials();

            _jumpStartPos = transform.position;
            _jumpTargetPos = WorldSpawner.SampleGroundPosition(ClampInsideCampArena(targetPos));
            _jumpElapsed = 0f;
            _state = State.JumpPoundRise;

            FaceDirection(_jumpTargetPos - _jumpStartPos, 1f);
            PlayAnim(HashAttack2, 0.06f, force: true);

            _poundCircleRoot = new GameObject("GrieferGroundPoundTelegraph");
            _poundCircleRoot.transform.position = _jumpTargetPos + Vector3.up * 0.09f;

            var outer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(outer.GetComponent<Collider>());
            outer.transform.SetParent(_poundCircleRoot.transform, false);
            outer.transform.localScale = new Vector3(JumpRadius * 2f, 0.02f, JumpRadius * 2f);
            var omr = outer.GetComponent<MeshRenderer>();
            omr.sharedMaterial = _telegraphBorderMat;
            omr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(inner.GetComponent<Collider>());
            inner.transform.SetParent(_poundCircleRoot.transform, false);
            inner.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            inner.transform.localScale = new Vector3(0.25f, 0.025f, 0.25f);
            var imr = inner.GetComponent<MeshRenderer>();
            imr.sharedMaterial = _telegraphFillMat;
            imr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _poundFillDisk = inner.transform;

            GameEvents.RaiseBossAbilityTriggered("aoe_warn", _jumpTargetPos);
        }

        private void TickJumpPound(Transform player, float dt)
        {
            _jumpElapsed += dt;
            float u = Mathf.Clamp01(_jumpElapsed / JumpDuration);

            // Dramatic high-arc leap into fast slam!
            Vector3 planar = Vector3.Lerp(_jumpStartPos, _jumpTargetPos, Ease.OutCubic(u));
            float arcY = Mathf.Sin(u * Mathf.PI) * 6.2f;
            transform.position = new Vector3(planar.x, WorldSpawner.SampleGroundHeight(planar.x, planar.z) + arcY, planar.z);

            if (_poundFillDisk != null)
            {
                float d = Mathf.Max(0.25f, JumpRadius * 2f * u);
                _poundFillDisk.localScale = new Vector3(d, 0.025f, d);
            }

            if (u >= 1f)
            {
                transform.position = WorldSpawner.SampleGroundPosition(_jumpTargetPos);
                CleanupPoundTelegraph();

                // Heavy Ground Collision VFX + Shockwave Ring + Explosion Audio!
                SpawnGroundPoundImpactVfx(_jumpTargetPos);
                GameEvents.RaiseBossAbilityTriggered("aoe_blast", _jumpTargetPos);

                if (player != null && PlayerVitals.Instance != null)
                {
                    Vector3 diff = player.position - _jumpTargetPos;
                    diff.y = 0f;
                    if (diff.sqrMagnitude <= JumpRadius * JumpRadius)
                    {
                        Vector3 knock = diff.sqrMagnitude > 0.01f ? diff.normalized : transform.forward;
                        double dmg = StatCalculator.ComputeScaledBossAttackDamage(GameState.Instance, 6, 280.0, 0.22f);
                        PlayerVitals.Instance.TakeDamage(dmg, 6, knock, $"{BossDisplayName} (Ground Pound)");
                    }
                }

                _state = State.Prowl;
                _abilityCooldown = Mathf.Max(2.8f, 4.4f - _phase * 0.4f);
                _meleeCooldown = 1.0f;
                PlayAnim(HashIdle, 0.10f);
            }
        }

        private void SpawnGroundPoundImpactVfx(Vector3 center)
        {
            EnsureSharedMaterials();

            // 1. Expanding ground shockwave ring
            var ringGo = new GameObject("GroundPoundShockwave");
            ringGo.transform.position = center + Vector3.up * 0.12f;
            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(cyl.GetComponent<Collider>());
            cyl.transform.SetParent(ringGo.transform, false);
            cyl.transform.localScale = new Vector3(1.2f, 0.04f, 1.2f);
            var mr = cyl.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _shockwaveMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            StartCoroutine(ExpandShockwaveRoutine(ringGo, cyl.transform, JumpRadius * 2.25f, 0.42f));

            // 2. Fiery crater debris & burst particles
            var burstGo = new GameObject("GroundPoundDebrisBurst");
            burstGo.transform.position = center + Vector3.up * 0.25f;
            var ps = burstGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.7f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5.5f, 12.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.72f);
            main.gravityModifier = 1.4f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.55f, 0.15f), new Color(0.85f, 0.20f, 0.95f));
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 1.4f;
            var psr = burstGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = _shockwaveMat;
            ps.Emit(48);
            Destroy(burstGo, 1.6f);
        }

        private static IEnumerator ExpandShockwaveRoutine(GameObject root, Transform ring, float targetDiameter, float duration)
        {
            float t = 0f;
            while (t < duration && root != null && ring != null)
            {
                t += Time.deltaTime;
                float u = Ease.OutCubic(Mathf.Clamp01(t / duration));
                float d = Mathf.Lerp(1.2f, targetDiameter, u);
                ring.localScale = new Vector3(d, Mathf.Lerp(0.08f, 0.01f, u), d);
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        // =========================================================================
        //  PHASE 3 ABILITY: CONAL LIGHTNING SWEEPING SLASH
        // =========================================================================

        private void StartConalLightning(Vector3 targetPos)
        {
            CleanupLightningCone();
            EnsureSharedMaterials();

            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.Normalize();

            _coneOrigin = WorldSpawner.SampleGroundPosition(transform.position);
            _coneForward = dir;
            _coneElapsed = 0f;
            _coneHitPlayer = false;
            _state = State.LightningWindup;

            FaceDirection(_coneForward, 1f);
            PlayAnim(HashAttack3, 0.06f, force: true); // Raises weapon high!

            // Build procedural Red Conal Ground Indicator (outer fan + filling inner fan!)
            _coneRoot = new GameObject("GrieferLightningConeTelegraph");
            _coneRoot.transform.position = _coneOrigin + Vector3.up * 0.10f;
            _coneRoot.transform.rotation = Quaternion.LookRotation(_coneForward, Vector3.up);

            Mesh fanMesh = BuildConeFanMesh(1.0f, ConeHalfAngleDeg, 18);

            var borderObj = new GameObject("ConeBorder");
            borderObj.transform.SetParent(_coneRoot.transform, false);
            borderObj.transform.localScale = new Vector3(ConeRange, 1f, ConeRange);
            borderObj.AddComponent<MeshFilter>().sharedMesh = fanMesh;
            var bmr = borderObj.AddComponent<MeshRenderer>();
            bmr.sharedMaterial = _telegraphBorderMat;
            bmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var fillObj = new GameObject("ConeFill");
            fillObj.transform.SetParent(_coneRoot.transform, false);
            fillObj.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            fillObj.transform.localScale = new Vector3(0.5f, 1f, 0.5f);
            fillObj.AddComponent<MeshFilter>().sharedMesh = fanMesh;
            var fmr = fillObj.GetComponent<MeshRenderer>();
            fmr.sharedMaterial = _telegraphFillMat;
            fmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _coneFillMeshTr = fillObj.transform;

            // Build jagged blue-white lightning bolts shooting UP out of the raised weapon!
            _lightningRoot = new GameObject("GrieferWeaponLightningFX");
            _lightningBolts = new LineRenderer[5];
            for (int i = 0; i < _lightningBolts.Length; i++)
            {
                var bgo = new GameObject($"Bolt_{i}");
                bgo.transform.SetParent(_lightningRoot.transform, false);
                var lr = bgo.AddComponent<LineRenderer>();
                lr.positionCount = 10;
                lr.startWidth = 0.24f;
                lr.endWidth = 0.08f;
                lr.sharedMaterial = _lightningMat;
                lr.startColor = new Color(0.85f, 0.97f, 1.0f, 1f);
                lr.endColor = new Color(0.32f, 0.72f, 1.0f, 0.95f);
                lr.useWorldSpace = true;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _lightningBolts[i] = lr;
            }

            var lgo = new GameObject("LightningFlashLight");
            lgo.transform.SetParent(_lightningRoot.transform, false);
            _lightningLight = lgo.AddComponent<Light>();
            _lightningLight.type = LightType.Point;
            _lightningLight.color = new Color(0.55f, 0.88f, 1.0f);
            _lightningLight.intensity = 14f;
            _lightningLight.range = 18f;
            _lightningLight.shadows = LightShadows.None;

            GameEvents.RaiseBossAbilityTriggered("fireball", transform.position);
        }

        private void TickLightningWindup(Transform player, float dt)
        {
            _coneElapsed += dt;
            float u = Mathf.Clamp01(_coneElapsed / LightningWindupDur);

            if (_coneFillMeshTr != null)
            {
                float r = Mathf.Lerp(0.5f, ConeRange, u);
                _coneFillMeshTr.localScale = new Vector3(r, 1f, r);
            }

            // Lightning shoots UPWARD out of Jerry Jankins' raised weapon into the sky!
            Vector3 tip = _weaponTipAnchor != null ? _weaponTipAnchor.position : transform.position + Vector3.up * (2.6f * _curScale);
            if (_lightningLight != null) _lightningLight.transform.position = tip;
            if (_lightningBolts != null)
            {
                for (int b = 0; b < _lightningBolts.Length; b++)
                {
                    Vector3 skyEnd = tip + new Vector3(
                        Mathf.Sin(Time.time * 22f + b * 1.9f) * 1.6f,
                        7.5f + b * 0.7f,
                        Mathf.Cos(Time.time * 19f + b * 2.3f) * 1.6f);
                    UpdateJaggedBolt(_lightningBolts[b], tip, skyEnd, 0.52f);
                }
            }

            if (_coneElapsed >= LightningWindupDur)
            {
                // Swing weapon violently DOWN in front of him while lightning stays blazing!
                _state = State.LightningSweep;
                _coneElapsed = 0f;
                PlayAnim(HashAttack1, 0.04f, force: true);
                GameEvents.RaiseBossAbilityTriggered("aoe_blast", _coneOrigin + _coneForward * 5f);
            }
        }

        private void TickLightningSweep(Transform player, float dt)
        {
            _coneElapsed += dt;
            float u = Mathf.Clamp01(_coneElapsed / LightningSweepDur);

            // Sweep blazing lightning arcs DOWN from the weapon across the entire red ground cone!
            Vector3 tip = _weaponTipAnchor != null ? _weaponTipAnchor.position : transform.position + Vector3.up * (1.8f * _curScale);
            if (_lightningLight != null) _lightningLight.transform.position = Vector3.Lerp(tip, _coneOrigin + _coneForward * 6f, u);

            if (_lightningBolts != null)
            {
                int count = _lightningBolts.Length;
                for (int b = 0; b < count; b++)
                {
                    float frac = count > 1 ? (b / (float)(count - 1)) * 2f - 1f : 0f; // -1..+1 across cone
                    float angle = frac * ConeHalfAngleDeg;
                    Vector3 rayDir = Quaternion.Euler(0f, angle, 0f) * _coneForward;
                    float curDist = Mathf.Lerp(2.0f, ConeRange, Ease.OutCubic(Mathf.Clamp01(u * 1.6f)));
                    Vector3 groundEnd = WorldSpawner.SampleGroundPosition(_coneOrigin + rayDir * curDist) + Vector3.up * 0.18f;
                    // Blend from skyward to ground-cone slam during the first 30% of the downward swing!
                    Vector3 skyPos = tip + Vector3.up * 6.5f;
                    Vector3 targetEnd = Vector3.Lerp(skyPos, groundEnd, Ease.OutCubic(Mathf.Clamp01(u * 2.8f)));
                    UpdateJaggedBolt(_lightningBolts[b], tip, targetEnd, 0.65f);
                }
            }

            // Deal heavy lightning damage if player is inside the red conal zone during the slash!
            if (!_coneHitPlayer && u >= 0.22f && player != null && PlayerVitals.Instance != null)
            {
                Vector3 toP = player.position - _coneOrigin;
                toP.y = 0f;
                float d = toP.magnitude;
                if (d <= ConeRange)
                {
                    float ang = d > 0.05f ? Vector3.Angle(_coneForward, toP / d) : 0f;
                    if (ang <= ConeHalfAngleDeg + 2.5f)
                    {
                        _coneHitPlayer = true;
                        Vector3 knock = d > 0.05f ? toP / d : _coneForward;
                        double dmg = StatCalculator.ComputeScaledBossAttackDamage(GameState.Instance, 6, 320.0, 0.24f);
                        PlayerVitals.Instance.TakeDamage(dmg, 6, knock, $"{BossDisplayName} (Storm Cleave)");
                    }
                }
            }

            if (u >= 1f)
            {
                CleanupLightningCone();
                _state = State.Prowl;
                _abilityCooldown = 3.1f;
                _meleeCooldown = 1.0f;
                PlayAnim(HashIdle, 0.12f);
            }
        }

        private static void UpdateJaggedBolt(LineRenderer lr, Vector3 start, Vector3 end, float jitterAmp)
        {
            if (lr == null) return;
            int n = lr.positionCount;
            lr.SetPosition(0, start);
            lr.SetPosition(n - 1, end);
            for (int i = 1; i < n - 1; i++)
            {
                float t = i / (float)(n - 1);
                Vector3 pt = Vector3.Lerp(start, end, t);
                float env = Mathf.Sin(t * Mathf.PI);
                pt += new Vector3(
                    Random.Range(-jitterAmp, jitterAmp) * env,
                    Random.Range(-jitterAmp * 0.6f, jitterAmp * 0.6f) * env,
                    Random.Range(-jitterAmp, jitterAmp) * env);
                lr.SetPosition(i, pt);
            }
        }

        private static Mesh BuildConeFanMesh(float radius, float halfAngleDeg, int segments)
        {
            var mesh = new Mesh { name = "GrieferConeFan" };
            var verts = new Vector3[segments + 2];
            var tris = new int[segments * 3];
            verts[0] = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(-halfAngleDeg, halfAngleDeg, i / (float)segments) * Mathf.Deg2Rad;
                verts[i + 1] = new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius);
            }
            for (int i = 0; i < segments; i++)
            {
                tris[i * 3 + 0] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }

        // =========================================================================
        //  PHASE ESCALATION & DEFEAT
        // =========================================================================

        protected override void OnDamaged(double damage, bool isCrit, Vector3 hitDirection)
        {
            CheckPhaseEscalation();
            GameEvents.RaiseBossStatusChanged(true, $"{BossDisplayName} · {BossTitleSubtitle}", CurrentHp, MaxHp, transform.position);
        }

        private void CheckPhaseEscalation()
        {
            if (MaxHp <= 0.0) return;
            double frac = CurrentHp / MaxHp;

            if (_phase == 1 && frac <= 0.66)
            {
                _phase = 2;
                _targetScale = 1.52f;
                _state = State.PhaseTransition;
                _stateTimer = 0.85f;
                CleanupAllTelegraphs();

                if (_phaseFireAura != null) { _phaseFireAura.gameObject.SetActive(true); _phaseFireAura.Play(); }
                if (_auraLight != null) { _auraLight.color = new Color(1.0f, 0.34f, 0.14f); _auraLight.intensity = 10f; _auraLight.range = 14f; }

                GameEvents.RaiseBossPhaseChanged(2, "PHASE II · GROUND POUND FURY");
                GameEvents.RaiseFloatingText(transform.position + Vector3.up * 4.2f, "THE LIFELESS ONE ENRAGES! PHASE II!", new Color(1f, 0.36f, 0.14f), true);
                FindAnyObjectByType<ProceduralAudio>()?.PlayBossRoarPublic();
            }
            else if (_phase == 2 && frac <= 0.33)
            {
                _phase = 3;
                _targetScale = 1.78f;
                _state = State.PhaseTransition;
                _stateTimer = 0.95f;
                CleanupAllTelegraphs();

                if (_phaseStormAura != null) { _phaseStormAura.gameObject.SetActive(true); _phaseStormAura.Play(); }
                if (_auraLight != null) { _auraLight.color = new Color(0.55f, 0.88f, 1.0f); _auraLight.intensity = 14f; _auraLight.range = 18f; }

                GameEvents.RaiseBossPhaseChanged(3, "PHASE III · LIFELESS STORM");
                GameEvents.RaiseFloatingText(transform.position + Vector3.up * 4.8f, "MAXIMUM OVERGEAR! PHASE III LIGHTNING!", new Color(0.55f, 0.92f, 1.0f), true);
                FindAnyObjectByType<ProceduralAudio>()?.PlayBossRoarPublic();
            }
        }

        protected override void HandleDefeated(Vector3 hitDirection)
        {
            if (_deathTriggered) return;
            _deathTriggered = true;
            IsAlive = false;
            SetCollidersEnabled(false);
            CleanupAllTelegraphs();

            GameEvents.RaiseBossStatusChanged(false, BossDisplayName, 0.0, MaxHp, transform.position);
            GameState.Instance?.MarkGrieferDefeated();
            GameEvents.RaiseFloatingText(transform.position + Vector3.up * 4.5f, "THE LIFELESS ONE DEFEATED!!", Palette.XpGold, true);

            StartCoroutine(DefeatSequenceRoutine());
        }

        private IEnumerator DefeatSequenceRoutine()
        {
            // Dramatic collapse fall
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.deltaTime;
                float u = Ease.OutCubic(Mathf.Clamp01(t / 1.1f));
                transform.rotation = startRot * Quaternion.Euler(-85f * u, 0f, 0f);
                transform.position = startPos + new Vector3(0f, 0.25f * u, 0f);
                yield return null;
            }

            yield return new WaitForSeconds(0.55f);

            // Reset rig cleanly & disable before launching the grand voiced Ending Cinematic!
            transform.rotation = startRot;
            transform.position = startPos;
            if (visualRoot != null) visualRoot.localScale = Vector3.one * 1.28f;
            if (_phaseFireAura != null) _phaseFireAura.gameObject.SetActive(false);
            if (_phaseStormAura != null) _phaseStormAura.gameObject.SetActive(false);
            gameObject.SetActive(false);

            GameEvents.RaiseGrieferBossDefeated();
        }

        // =========================================================================
        //  UTILITIES
        // =========================================================================

        private static Vector3 ClampInsideCampArena(Vector3 pos)
        {
            const float maxR = 19.2f;
            float rSq = pos.x * pos.x + pos.z * pos.z;
            if (rSq > maxR * maxR)
            {
                float r = Mathf.Sqrt(rSq);
                pos.x = (pos.x / r) * maxR;
                pos.z = (pos.z / r) * maxR;
            }
            return pos;
        }

        private void FaceDirection(Vector3 dir, float lerpT)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0004f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), Mathf.Clamp01(lerpT));
        }

        private void PlayAnim(int stateHash, float fade, bool force = false)
        {
            if (_animator == null || !_animator.enabled || _animator.runtimeAnimatorController == null) return;
            if (!force && _currentAnimHash == stateHash) return;
            if (_animator.HasState(0, stateHash))
            {
                _currentAnimHash = stateHash;
                _animator.CrossFade(stateHash, fade, 0);
            }
        }

        private void CleanupChargeTelegraph()
        {
            if (_chargeRectRoot != null) { Destroy(_chargeRectRoot); _chargeRectRoot = null; _chargeFillQuad = null; }
        }

        private void CleanupPoundTelegraph()
        {
            if (_poundCircleRoot != null) { Destroy(_poundCircleRoot); _poundCircleRoot = null; _poundFillDisk = null; }
        }

        private void CleanupLightningCone()
        {
            if (_coneRoot != null) { Destroy(_coneRoot); _coneRoot = null; _coneFillMeshTr = null; }
            if (_lightningRoot != null) { Destroy(_lightningRoot); _lightningRoot = null; _lightningBolts = null; _lightningLight = null; }
        }

        private void CleanupAllTelegraphs()
        {
            CleanupChargeTelegraph();
            CleanupPoundTelegraph();
            CleanupLightningCone();
        }

        private static void EnsureSharedMaterials()
        {
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (_telegraphBorderMat == null && sh != null)
            {
                _telegraphBorderMat = new Material(sh) { color = new Color(0.95f, 0.14f, 0.12f, 0.38f), renderQueue = 3050 };
            }
            if (_telegraphFillMat == null && sh != null)
            {
                _telegraphFillMat = new Material(sh) { color = new Color(1.0f, 0.28f, 0.14f, 0.72f), renderQueue = 3060 };
            }
            if (_lightningMat == null && sh != null)
            {
                _lightningMat = new Material(sh) { color = new Color(0.75f, 0.96f, 1.0f, 1.0f), renderQueue = 3100 };
            }
            if (_shockwaveMat == null && sh != null)
            {
                _shockwaveMat = new Material(sh) { color = new Color(1.0f, 0.56f, 0.18f, 0.78f), renderQueue = 3070 };
            }
        }
    }
}
