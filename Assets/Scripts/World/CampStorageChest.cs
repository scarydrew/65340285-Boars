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

        private readonly Collider[] _catchBuffer = new Collider[32];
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
                int burst = StatCalculator.GetTossBurstCount(GameState.Instance);
                return burst > 1 && carry.CarriedStorableCount > 1
                    ? $"[E] Toss Resources into Chest (x{Mathf.Min(burst, carry.CarriedStorableCount)})"
                    : "[E] Toss Resource into Storage Chest";
            }
        }

        public Vector3 InteractPosition => transform.position;
        public bool IsInteractAvailable =>
            PlayerCarryInventory.Instance != null && PlayerCarryInventory.Instance.CarriedStorableCount > 0;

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
                int burst = StatCalculator.GetTossBurstCount(GameState.Instance);
                carry.TryTossStorable(DepositCenter, burst);
            }
        }

        private void Update()
        {
            int count = Physics.OverlapSphereNonAlloc(DepositCenter, catchRadius, _catchBuffer);
            for (int i = 0; i < count; i++)
            {
                var col = _catchBuffer[i];
                if (col == null) continue;
                var item = col.GetComponentInParent<PhysicalResourceItem>();
                if (item != null && !item.IsConsumed && item.WasThrown)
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
                        DepositCenter + Vector3.up * 1.15f,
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
