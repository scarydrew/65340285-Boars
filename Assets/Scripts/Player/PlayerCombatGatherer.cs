using System.Collections.Generic;
using Incremental.Core;
using Incremental.Progression;
using Incremental.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incremental.Player
{
    /// <summary>
    /// Manual click/key per punch combat and resource gathering controller.
    /// Supports Wide Cleave AoE (hits multiple boars/trees/rocks in one sweep at higher ranks for
    /// huge screen-clear incremental dopamine!).
    /// </summary>
    public sealed class PlayerCombatGatherer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ThirdPersonController controller;
        [SerializeField] private PlayerProceduralAnim proceduralAnim;
        [SerializeField] private PlayerVitals vitals;

        [Header("Melee Reach")]
        [SerializeField] private float forwardBias = 1.25f;

        private float _cooldownTimer;
        private bool _menuOpen = true;
        private bool _devToolsOpen;
        private readonly Collider[] _hitBuffer = new Collider[96];
        private readonly List<(HitTargetBase target, float score)> _candidates = new List<(HitTargetBase, float)>(32);
        private readonly HashSet<HitTargetBase> _seen = new HashSet<HitTargetBase>();

        private void Awake()
        {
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

            if (_menuOpen || _devToolsOpen) return;

            HandleToolHotkeys();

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
                TryPerformManualSwing();
            }
        }

        public bool TryPerformManualSwing()
        {
            if (_menuOpen || _cooldownTimer > 0f) return false;

            var state = GameState.Instance;
            if (vitals != null && !vitals.TryConsumeStamina(vitals.PunchStaminaCost))
                return false;

            float cd = StatCalculator.GetSwingCooldown(state);
            _cooldownTimer = cd;

            int maxTargets = StatCalculator.GetMaxCleaveTargets(state);
            float reachRadius = StatCalculator.GetCleaveReachRadius(state);

            FindTargetsInArc(reachRadius);
            string usedGear = state != null ? state.EquippedGearId : string.Empty;

            if (_candidates.Count > 0)
            {
                int hitCount = Mathf.Min(maxTargets, _candidates.Count);
                var primary = _candidates[0].target;
                controller?.FaceToward(primary.transform.position);

                // Resolve tool visual from primary target
                StatCalculator.GetDamageAgainst(state, primary.Kind, out usedGear);
                proceduralAnim?.TriggerSwing(cd, usedGear);

                for (int i = 0; i < hitCount; i++)
                {
                    var target = _candidates[i].target;
                    if (target == null || !target.IsAlive) continue;

                    double baseDmg = StatCalculator.GetDamageAgainst(state, target.Kind, out _);
                    bool isCrit = Random.value < StatCalculator.GetCritChance(state);
                    double finalDmg = isCrit
                        ? System.Math.Max(baseDmg + 1.0, System.Math.Round(baseDmg * StatCalculator.GetCritMultiplier(state)))
                        : baseDmg;

                    Vector3 knockDir = target.transform.position - transform.position;
                    knockDir.y = 0f;
                    knockDir = knockDir.sqrMagnitude > 0.001f ? knockDir.normalized : transform.forward;

                    target.ApplyHit(finalDmg, isCrit, knockDir);
                }
            }
            else
            {
                proceduralAnim?.TriggerSwing(cd, usedGear);
            }

            return true;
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

                Vector3 toTarget = target.transform.position - transform.position;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                if (dist > reachRadius + 1.3f) continue;

                float dot = dist > 0.01f ? Vector3.Dot(transform.forward, toTarget / dist) : 1f;
                if (dot < -0.35f && dist > 2.2f) continue;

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
            else if (kb.digit2Key.wasPressedThisFrame && state.IsGearCrafted(GearCatalog.StoneAxe))
                state.EquipGear(GearCatalog.StoneAxe);
            else if (kb.digit3Key.wasPressedThisFrame && state.IsGearCrafted(GearCatalog.StonePickaxe))
                state.EquipGear(GearCatalog.StonePickaxe);
            else if (kb.digit4Key.wasPressedThisFrame && state.IsGearCrafted(GearCatalog.BoarBoneClub))
                state.EquipGear(GearCatalog.BoarBoneClub);
        }

        private void HandleMenuState(ActiveMenu menu)
        {
            _menuOpen = menu != ActiveMenu.None;
        }

        private void HandleDevTools(bool open)
        {
            _devToolsOpen = open;
        }
    }
}
