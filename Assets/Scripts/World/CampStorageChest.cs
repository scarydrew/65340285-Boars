using System.Collections;
using Incremental.Core;
using Incremental.Player;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Unified Stylized Camp Storage Chest (Zeatrex GameReady Stylized Wooden Chest):
    /// - Displays NO stacked meat inside — clean rustic treasure/supply chest!
    /// - Catches tossed Meat, Wood Logs, AND Stone Chunks flying into the chest
    ///   (or press [E] near it to toss carried resources straight inside!).
    /// - Only once deposited into this Chest do Meat, Wood, and Stone become spendable on upgrades!
    /// </summary>
    public sealed class CampStorageChest : MonoBehaviour, IInteractable
    {
        [Header("Chest Catch Zone")]
        public Transform depositCenter;
        [SerializeField] private float catchRadius = 2.65f;

        [Header("Lid & Bounce Visuals")]
        public Transform chestVisualRoot;
        public Transform lidBone;

        private Vector3 _baseVisualScale = Vector3.one;
        private Quaternion _lidClosedRot = Quaternion.identity;
        private Coroutine _popRoutine;

        public Vector3 DepositCenter => depositCenter != null ? depositCenter.position : transform.position + Vector3.up * 0.95f;

        public string PromptText
        {
            get
            {
                var carry = PlayerCarryInventory.Instance;
                if (carry == null || carry.CarriedStorableCount == 0)
                    return "[E] Storage Chest";
                if (StatCalculator.HasBulkDepositUnlocked(GameState.Instance) && carry.CarriedStorableCount > 1)
                    return $"[E] Deposit ALL into Storage Chest (x{carry.CarriedStorableCount})";
                int burst = StatCalculator.GetTossBurstCount(GameState.Instance);
                return burst > 1 && carry.CarriedStorableCount > 1
                    ? $"[E] Toss Resources into Chest (x{Mathf.Min(burst, carry.CarriedStorableCount)})"
                    : "[E] Toss Resource into Storage Chest";
            }
        }

        public Vector3 InteractPosition => transform.position;
        public bool IsInteractAvailable =>
            PlayerCarryInventory.Instance != null && PlayerCarryInventory.Instance.CarriedStorableCount > 0;

        private void OnEnable() => InteractableRegistry.Register(this);
        private void OnDisable() => InteractableRegistry.Unregister(this);

        private void Awake()
        {
            if (chestVisualRoot != null)
                _baseVisualScale = chestVisualRoot.localScale;
            if (lidBone != null)
                _lidClosedRot = lidBone.localRotation;
        }

        public void Interact()
        {
            var carry = PlayerCarryInventory.Instance;
            if (carry != null && carry.CarriedStorableCount > 0)
            {
                var ctrl = carry.GetComponent<ThirdPersonController>();
                ctrl?.FaceToward(DepositCenter);
                if (StatCalculator.HasBulkDepositUnlocked(GameState.Instance))
                    carry.TryDepositAllStorables(this);
                else
                    carry.TryTossStorable(DepositCenter, StatCalculator.GetTossBurstCount(GameState.Instance));
            }
        }

        public void DepositBulkTotals(double meat, double wood, double stone)
        {
            var parts = new System.Collections.Generic.List<string>(3);
            if (meat > 0)
            {
                GameState.Instance?.AddResource(ResourceType.Meat, meat);
                GameEvents.RaiseResourceDeposited(ResourceType.Meat, meat);
                parts.Add($"+{BigNum.Format(meat)} Meat");
            }
            if (wood > 0)
            {
                GameState.Instance?.AddResource(ResourceType.Wood, wood);
                GameEvents.RaiseResourceDeposited(ResourceType.Wood, wood);
                parts.Add($"+{BigNum.Format(wood)} Wood");
            }
            if (stone > 0)
            {
                GameState.Instance?.AddResource(ResourceType.Stone, stone);
                GameEvents.RaiseResourceDeposited(ResourceType.Stone, stone);
                parts.Add($"+{BigNum.Format(stone)} Stone");
            }

            if (parts.Count > 0)
            {
                GameEvents.RaiseFloatingText(
                    DepositCenter + Vector3.up * 1.2f,
                    string.Join(" · ", parts) + " Stored!",
                    Palette.XpGold,
                    true);
                TriggerLidPop();
            }
        }

        private void Update()
        {
            if (WorldDropManager.ActiveThrownResourceCount <= 0) return;
            var list = WorldDropManager.ActiveResources;
            if (list.Count == 0) return;

            float rSq = catchRadius * catchRadius;
            Vector3 center = DepositCenter;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                var item = list[i];
                if (item == null || item.IsConsumed || !item.WasThrown) continue;
                if ((item.transform.position - center).sqrMagnitude <= rSq)
                {
                    ResourceType rType = item.ResourceType;
                    double val = item.Value;
                    item.ConsumeByChest();

                    GameState.Instance?.AddResource(rType, val);
                    GameEvents.RaiseResourceDeposited(rType, val);

                    Color popupColor = rType switch
                    {
                        ResourceType.Meat => Palette.MeatRed,
                        ResourceType.Wood => Palette.WoodBrown,
                        _ => Palette.StoneGray
                    };
                    string name = rType switch
                    {
                        ResourceType.Meat => "Meat",
                        ResourceType.Wood => "Wood",
                        _ => "Stone"
                    };

                    GameEvents.RaiseFloatingText(
                        center + Vector3.up * 1.15f,
                        $"+{BigNum.Format(val)} {name} Stored!",
                        popupColor,
                        val >= 5.0);

                    TriggerLidPop();
                }
            }
        }

        private void TriggerLidPop()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_popRoutine != null) StopCoroutine(_popRoutine);
            _popRoutine = StartCoroutine(LidPopRoutine());
        }

        private IEnumerator LidPopRoutine()
        {
            const float dur = 0.36f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / dur);
                float wave = Mathf.Sin(p * Mathf.PI);

                if (chestVisualRoot != null)
                {
                    chestVisualRoot.localScale = new Vector3(
                        _baseVisualScale.x * (1f + 0.08f * wave),
                        _baseVisualScale.y * (1f - 0.06f * wave + 0.10f * Mathf.Sin(p * Mathf.PI * 2f) * (1f - p)),
                        _baseVisualScale.z * (1f + 0.08f * wave));
                }

                if (lidBone != null)
                {
                    lidBone.localRotation = _lidClosedRot * Quaternion.Euler(-42f * wave, 0f, 0f);
                }

                yield return null;
            }

            if (chestVisualRoot != null) chestVisualRoot.localScale = _baseVisualScale;
            if (lidBone != null) lidBone.localRotation = _lidClosedRot;
            _popRoutine = null;
        }
    }
}
