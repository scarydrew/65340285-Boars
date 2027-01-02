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
    /// Manual click/key per punch combat & gathering controller with:
    /// - Wide Cleave AoE (Character + Vanguard talents + Gear)
    /// - Shadowhand Double-Strike proc
    /// - Arcanist Arcane Nova / Pyroblast AoE blast proc
    /// - [H] Wayfarer's Hearthstone Camp Recall on cooldown!
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class PlayerCombatGatherer : MonoBehaviour
    {
        public static PlayerCombatGatherer Instance { get; private set; }

        [Header("References")]
        [SerializeField] private ThirdPersonController controller;
        [SerializeField] private PlayerProceduralAnim proceduralAnim;
        [SerializeField] private PlayerVitals vitals;

        [Header("Melee Reach")]
        [SerializeField] private float forwardBias = 1.25f;

        private float _cooldownTimer;
        private float _recallCooldownRemaining;
        private bool _isCastingRecall;
        private float _recallCastElapsed;
        private Vector3 _recallCastOrigin;
        private const float RecallCastDuration = 2.5f;
        private int _swingCounter;
        private bool _menuOpen = true;
        private bool _devToolsOpen;
        private readonly Collider[] _hitBuffer = new Collider[1024];
        private readonly List<(HitTargetBase target, float score)> _candidates = new List<(HitTargetBase, float)>(256);
        private readonly HashSet<HitTargetBase> _seen = new HashSet<HitTargetBase>();
        private readonly Collider[] _splashBuffer = new Collider[48];

        public float RecallCooldownRemaining => _recallCooldownRemaining;
        public bool IsCastingRecall => _isCastingRecall;

        public void ResetCooldowns()
        {
            _cooldownTimer = 0f;
            _recallCooldownRemaining = 0f;
            CancelRecallCast(silent: true);
            _swingCounter = 0;
            PlayerUltimateController.Instance?.ResetState();
        }

        private void Awake()
        {
            Instance = this;
            if (controller == null) controller = GetComponent<ThirdPersonController>();
            if (proceduralAnim == null) proceduralAnim = GetComponent<PlayerProceduralAnim>();
            if (vitals == null) vitals = GetComponent<PlayerVitals>();
        }

        private void OnEnable()
        {
            GameEvents.OnMenuStateChanged += HandleMenuState;
            GameEvents.OnDevToolsToggled += HandleDevTools;
        }

        private void OnDisable()
        {
            GameEvents.OnMenuStateChanged -= HandleMenuState;
            GameEvents.OnDevToolsToggled -= HandleDevTools;
        }

        private void Update()
        {
            if (_cooldownTimer > 0f)
                _cooldownTimer -= Time.deltaTime;
            if (_recallCooldownRemaining > 0f)
                _recallCooldownRemaining = Mathf.Max(0f, _recallCooldownRemaining - Time.deltaTime);

            if (_menuOpen || _devToolsOpen || (vitals != null && vitals.IsDead))
            {
                if (_isCastingRecall) CancelRecallCast(silent: true);
                return;
            }

            if (_isCastingRecall)
            {
                Vector3 delta = transform.position - _recallCastOrigin;
                delta.y = 0f;
                if (delta.sqrMagnitude > 0.75f * 0.75f)
                {
                    CancelRecallCast(silent: false);
                }
                else
                {
                    _recallCastElapsed += Time.deltaTime;
                    float p = Mathf.Clamp01(_recallCastElapsed / RecallCastDuration);
                    float rem = Mathf.Max(0f, RecallCastDuration - _recallCastElapsed);
                    GameEvents.RaiseCampRecallCastChanged(true, p, rem);

                    if (_recallCastElapsed >= RecallCastDuration)
                    {
                        CompleteCampRecall();
                        return;
                    }
                }
            }

            HandleToolHotkeys();

            if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
            {
                TryTriggerCampRecall();
                return;
            }

            bool swingPressed = false;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                UnityEngine.Cursor.lockState == CursorLockMode.Locked)
            {
                swingPressed = true;
            }
            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            {
                swingPressed = true;
            }

            if (swingPressed && _cooldownTimer <= 0f)
            {
                if (_isCastingRecall) CancelRecallCast(silent: false);
                TryPerformManualSwing();
            }
        }

        public bool TryTriggerCampRecall()
        {
            if (_isCastingRecall) return false;

            var state = GameState.Instance;
            if (!StatCalculator.HasCampRecallUnlocked(state))
            {
                GameEvents.RaiseFloatingText(transform.position + Vector3.up * 2.2f,
                    "Unlock Wayfarer's Hearthstone at Camp Tent!", Palette.StaminaWarm, false);
                return false;
            }

            if (_recallCooldownRemaining > 0.1f)
            {
                GameEvents.RaiseFloatingText(transform.position + Vector3.up * 2.2f,
                    $"Camp Recall Ready in {Mathf.CeilToInt(_recallCooldownRemaining)}s", Palette.StaminaWarm, false);
                return false;
            }

            _isCastingRecall = true;
            _recallCastElapsed = 0f;
            _recallCastOrigin = transform.position;
            GameEvents.RaiseCampRecallCastChanged(true, 0f, RecallCastDuration);
            GameEvents.RaiseFloatingText(transform.position + Vector3.up * 2.2f,
                "Channeling Camp Recall (2.5s)...", Palette.XpGold, false);
            return true;
        }

        private void CancelRecallCast(bool silent)
        {
            if (!_isCastingRecall) return;
            _isCastingRecall = false;
            _recallCastElapsed = 0f;
            GameEvents.RaiseCampRecallCastChanged(false, 0f, 0f);
            if (!silent)
            {
                GameEvents.RaiseFloatingText(transform.position + Vector3.up * 2.15f,
                    "Recall Interrupted!", Palette.StaminaWarm, false);
            }
        }

        private void CompleteCampRecall()
        {
            var state = GameState.Instance;
            _isCastingRecall = false;
            _recallCastElapsed = 0f;
            GameEvents.RaiseCampRecallCastChanged(false, 0f, 0f);

            _recallCooldownRemaining = StatCalculator.GetCampRecallCooldown(state);
            controller?.TeleportTo(new Vector3(0f, 0.1f, -4.6f));
            if (state != null && state.GetCampUpgradeRank(UpgradeCatalog.CampHearthstone) >= 2)
                vitals?.RefillFull();

            GameEvents.RaiseCampRecallTriggered();
            GameEvents.RaiseFloatingText(transform.position + Vector3.up * 2.4f,
                "RECALLED TO STARTER CAMP!", Palette.XpGold, true);
        }

        public bool TryPerformManualSwing()
        {
            if (_menuOpen || _cooldownTimer > 0f || (vitals != null && vitals.IsDead)) return false;

            var state = GameState.Instance;
            if (vitals != null && !vitals.TryConsumeStamina(vitals.PunchStaminaCost))
                return false;

            float cd = StatCalculator.GetSwingCooldown(state);
            _cooldownTimer = cd;
            _swingCounter++;

            int maxTargets = StatCalculator.GetMaxCleaveTargets(state);
            float reachRadius = StatCalculator.GetCleaveReachRadius(state);

            FindTargetsInArc(reachRadius);
            string usedGear = state != null ? state.EquippedGearId : string.Empty;

            if (_candidates.Count > 0)
            {
                int hitCount = Mathf.Min(maxTargets, _candidates.Count);
                var primary = _candidates[0].target;
                controller?.FaceToward(primary.transform.position);

                StatCalculator.GetDamageAgainst(state, primary.Kind, out usedGear);
                proceduralAnim?.TriggerSwing(cd, usedGear);

                float dblChance = StatCalculator.GetDoubleStrikeChance(state);
                bool doubleStrike = dblChance > 0f && Random.value < dblChance;

                for (int i = 0; i < hitCount; i++)
                {
                    var target = _candidates[i].target;
                    if (target == null || !target.IsAlive) continue;

                    ApplySingleHitToTarget(state, target, 1.0);
                    if (doubleStrike && target.IsAlive)
                        ApplySingleHitToTarget(state, target, 1.0);
                }

                if (doubleStrike)
                {
                    Incremental.Feel.SpellVfxManager.EnsureInstance().PlayDoubleStrikeGlint(primary.transform.position);
                    GameEvents.RaiseFloatingText(transform.position + Vector3.up * 2.35f,
                        "SHADOW DOUBLE-STRIKE!", Palette.DamageCrit, false);
                }

                // Warrior Sweeping Cleave / Titan Sweep crescent slash arc
                int cleaveRank = state != null ? state.GetAbilityRank(AbilityCatalog.VanBroadCleave) : 0;
                int titanRank  = state != null ? state.GetAbilityRank(AbilityCatalog.VanWhirlwind) : 0;
                if (cleaveRank > 0 || titanRank > 0 || hitCount >= 2)
                {
                    Incremental.Feel.SpellVfxManager.EnsureInstance().PlayCleaveSlash(
                        transform.position, transform.forward, reachRadius, titanRank > 0, false);
                }

                // Arcanist Frost Nova / Pyroblast Overdrive AoE proc
                if (StatCalculator.HasArcaneNova(state, out int everyN, out float novaRadius, out double novaMult) &&
                    (_swingCounter % Mathf.Max(1, everyN) == 0))
                {
                    TriggerArcaneNova(state, primary.transform.position, novaRadius, novaMult);
                }
            }
            else
            {
                proceduralAnim?.TriggerSwing(cd, usedGear);
            }

            return true;
        }

        private void ApplySingleHitToTarget(GameState state, HitTargetBase target, double extraMult, bool allowOverkillSplash = true)
        {
            double baseDmg = StatCalculator.GetDamageAgainst(state, target.Kind, out string usedGear) * extraMult;
            bool isCrit = Random.value < StatCalculator.GetCritChance(state);
            double finalDmg = isCrit
                ? System.Math.Max(baseDmg + 1.0, System.Math.Round(baseDmg * StatCalculator.GetCritMultiplier(state)))
                : System.Math.Max(1.0, System.Math.Round(baseDmg));

            double hpBefore = target.CurrentHp;
            Vector3 knockDir = target.transform.position - transform.position;
            knockDir.y = 0f;
            knockDir = knockDir.sqrMagnitude > 0.001f ? knockDir.normalized : transform.forward;
            target.ApplyHit(finalDmg, isCrit, knockDir, usedGear);

            // Overkill Cascade (CharExecutioner): excess killing-blow damage splashes onto neighboring targets!
            if (allowOverkillSplash && !target.IsAlive && finalDmg > hpBefore + 0.5)
            {
                float splashFrac = StatCalculator.GetOverkillSplashFraction(state);
                if (splashFrac > 0.01f)
                {
                    double splashDmg = System.Math.Round((finalDmg - hpBefore) * splashFrac);
                    if (splashDmg >= 1.0)
                        ApplyOverkillCascade(target.transform.position, target.Kind, splashDmg, usedGear);
                }
            }
        }

        private void ApplyOverkillCascade(Vector3 center, TargetKind matchKind, double splashDmg, string usedGear)
        {
            int count = Physics.OverlapSphereNonAlloc(center, 5.5f, _splashBuffer);
            int splashed = 0;
            for (int i = 0; i < count && splashed < 3; i++)
            {
                var col = _splashBuffer[i];
                if (col == null) continue;
                var other = col.GetComponentInParent<HitTargetBase>();
                if (other == null || !other.IsAlive || other.Kind != matchKind) continue;

                Vector3 dir = other.transform.position - center;
                dir.y = 0f;
                dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
                other.ApplyHit(splashDmg, false, dir, usedGear);
                splashed++;
            }
        }

        private void TriggerArcaneNova(GameState state, Vector3 center, float radius, double dmgMult)
        {
            int count = Physics.OverlapSphereNonAlloc(center, radius, _hitBuffer);
            _seen.Clear();
            int blasted = 0;
            for (int i = 0; i < count; i++)
            {
                var col = _hitBuffer[i];
                if (col == null) continue;
                var target = col.GetComponentInParent<HitTargetBase>();
                if (target == null || !target.IsAlive || !_seen.Add(target)) continue;
                ApplySingleHitToTarget(state, target, dmgMult);
                blasted++;
            }

            if (blasted > 0)
            {
                bool isPyro = state != null && state.GetAbilityRank(AbilityCatalog.ArcPyroblast) > 0;
                var vfx = Incremental.Feel.SpellVfxManager.EnsureInstance();
                if (isPyro) vfx.PlayPyroblastOverdrive(center, radius);
                else vfx.PlayFrostNova(center, radius);

                GameEvents.RaiseFloatingText(center + Vector3.up * 2.2f,
                    isPyro ? $"PYROBLAST! (x{blasted})" : $"FROST NOVA! (x{blasted})",
                    isPyro ? Palette.CampfireFlame : new Color(0.48f, 0.90f, 1.00f), true);
            }
        }

        private void FindTargetsInArc(float reachRadius)
        {
            _candidates.Clear();
            _seen.Clear();

            Vector3 probeCenter = transform.position + Vector3.up * 0.85f + transform.forward * forwardBias;
            int count = Physics.OverlapSphereNonAlloc(probeCenter, reachRadius, _hitBuffer);

            for (int i = 0; i < count; i++)
            {
                var col = _hitBuffer[i];
                if (col == null) continue;
                var target = col.GetComponentInParent<HitTargetBase>();
                if (target == null || !target.IsAlive || !_seen.Add(target)) continue;

                // Measure to closest point on collider so huge targets (e.g. building-sized Final Boss) are always hittable in melee!
                Vector3 closestPt = col.ClosestPoint(probeCenter);
                Vector3 toClosest = closestPt - transform.position;
                toClosest.y = 0f;
                float dist = toClosest.magnitude;
                if (dist > reachRadius + 1.5f) continue;

                Vector3 toCenter = target.transform.position - transform.position;
                toCenter.y = 0f;
                float centerDist = toCenter.magnitude;
                float dot = centerDist > 0.01f ? Vector3.Dot(transform.forward, toCenter / centerDist) : 1f;
                if (dot < -0.35f && dist > 2.4f) continue;

                float score = dist - dot * 1.1f;
                _candidates.Add((target, score));
            }

            _candidates.Sort((a, b) => a.score.CompareTo(b.score));
        }

        private void HandleToolHotkeys()
        {
            var kb = Keyboard.current;
            var state = GameState.Instance;
            if (kb == null || state == null) return;

            if (kb.digit1Key.wasPressedThisFrame)
                state.EquipGear(string.Empty);
            else if (kb.digit2Key.wasPressedThisFrame)
            {
                string id = state.GetEquippedGearIdInSlot(GameState.SlotWoodTool);
                if (!string.IsNullOrEmpty(id)) state.EquipGear(id);
            }
            else if (kb.digit3Key.wasPressedThisFrame)
            {
                string id = state.GetEquippedGearIdInSlot(GameState.SlotMiningTool);
                if (!string.IsNullOrEmpty(id)) state.EquipGear(id);
            }
            else if (kb.digit4Key.wasPressedThisFrame)
            {
                string id = state.GetEquippedGearIdInSlot(GameState.SlotWeapon);
                if (!string.IsNullOrEmpty(id)) state.EquipGear(id);
            }
        }

        private void HandleMenuState(ActiveMenu menu) => _menuOpen = menu != ActiveMenu.None;
        private void HandleDevTools(bool open) => _devToolsOpen = open;
    }
}
