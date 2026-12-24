using Incremental.Core;
using Incremental.Progression;
using Incremental.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incremental.Player
{
    /// <summary>
    /// Manual click/key per punch combat and resource gathering controller.
    /// Drains Stamina via PlayerVitals, applies Character + Camp + Gear bonuses,
    /// and automatically shows the matching crafted tool when striking boars, trees, or rocks.
    /// </summary>
    public sealed class PlayerCombatGatherer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ThirdPersonController controller;
        [SerializeField] private PlayerProceduralAnim proceduralAnim;
        [SerializeField] private PlayerVitals vitals;

        [Header("Melee Reach")]
        [SerializeField] private float reachRadius = 3.1f;
        [SerializeField] private float forwardBias = 1.15f;

        private float _cooldownTimer;
        private bool _menuOpen;
        private readonly Collider[] _hitBuffer = new Collider[48];

        private void Awake()
        {
            if (controller == null) controller = GetComponent<ThirdPersonController>();
            if (proceduralAnim == null) proceduralAnim = GetComponent<PlayerProceduralAnim>();
            if (vitals == null) vitals = GetComponent<PlayerVitals>();
        }

        private void OnEnable()
        {
            GameEvents.OnMenuStateChanged += HandleMenuState;
        }

        private void OnDisable()
        {
            GameEvents.OnMenuStateChanged -= HandleMenuState;
        }

        private void Update()
        {
            if (_cooldownTimer > 0f)
                _cooldownTimer -= Time.deltaTime;

            if (_menuOpen) return;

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

        /// <summary>
        /// Public entry point so both live input and automated verification tests can trigger one punch.
        /// </summary>
        public bool TryPerformManualSwing()
        {
            if (_menuOpen || _cooldownTimer > 0f) return false;

            var state = GameState.Instance;
            if (vitals != null && !vitals.TryConsumeStamina(vitals.PunchStaminaCost))
                return false;

            float cd = StatCalculator.GetSwingCooldown(state);
            _cooldownTimer = cd;

            HitTargetBase target = FindBestTarget();
            string usedGear = state != null ? state.EquippedGearId : string.Empty;

            if (target != null)
            {
                int baseDmg = StatCalculator.GetDamageAgainst(state, target.Kind, out usedGear);
                bool isCrit = Random.value < StatCalculator.GetCritChance(state);
                int finalDmg = isCrit
                    ? Mathf.Max(baseDmg + 1, Mathf.RoundToInt(baseDmg * StatCalculator.GetCritMultiplier(state)))
                    : baseDmg;

                controller?.FaceToward(target.transform.position);
                proceduralAnim?.TriggerSwing(cd, usedGear);

                Vector3 knockDir = (target.transform.position - transform.position);
                knockDir.y = 0f;
                knockDir = knockDir.sqrMagnitude > 0.001f ? knockDir.normalized : transform.forward;

                target.ApplyHit(finalDmg, isCrit, knockDir);
            }
            else
            {
                proceduralAnim?.TriggerSwing(cd, usedGear);
            }

            return true;
        }

        private HitTargetBase FindBestTarget()
        {
            Vector3 probeCenter = transform.position + Vector3.up * 0.8f + transform.forward * forwardBias;
            int count = Physics.OverlapSphereNonAlloc(probeCenter, reachRadius, _hitBuffer);

            HitTargetBase best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var col = _hitBuffer[i];
                if (col == null) continue;
                var target = col.GetComponentInParent<HitTargetBase>();
                if (target == null || !target.IsAlive) continue;

                Vector3 toTarget = target.transform.position - transform.position;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;
                if (dist > reachRadius + 1.2f) continue;

                float dot = dist > 0.01f ? Vector3.Dot(transform.forward, toTarget / dist) : 1f;
                if (dot < -0.25f && dist > 1.8f) continue;

                // Prefer targets in front of the player and closer
                float score = dist - dot * 1.1f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = target;
                }
            }

            return best;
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
    }
}
