using System.Collections;
using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Modular WoW-Style Visible 3D Equipment Controller attached to BOTH the live Hero AND the
    /// Inventory Paperdoll 3D Preview Hero!
    /// - Supports Stylized Warrior 02 (4K modular Viking armor + tiered leather/Stormguard/Grand Marshal finishes
    ///   + 3 sculpted head helms) with automatic fallback to free GanzSe modular armor.
    /// - Automatically hides hair when a helmet/hood is equipped so hair never clips through headgear.
    /// - Plays a juicy squash-and-stretch bulge on the equipped Backpack when loot warps inside!
    /// </summary>
    public sealed class HeroEquipmentVisuals : MonoBehaviour
    {
        [Header("Default Hair (Hidden While Wearing Head Armor)")]
        public GameObject defaultHairVisual;

        [Header("Head Slot Visuals (Real Sculpted Meshes)")]
        public GameObject headLinenHood;
        public GameObject headIronHelm;
        public GameObject headLioncrestHelm;

        [Header("Chest + Arms + Belt Visuals (Real Sculpted Skinned Meshes)")]
        public GameObject[] chestQuiltedParts;
        public GameObject[] chestChainParts;
        public GameObject[] chestMarshalParts;

        [Header("Legs + Boots Visuals (Real Sculpted Skinned Meshes)")]
        public GameObject[] legsLeatherParts;
        public GameObject[] legsSteelParts;
        public GameObject[] legsChampionParts;
        public GameObject basePantsVisual;

        [Header("Optional Tiered Armor Material Overrides (for shared modular meshes)")]
        public Material tier1ArmorMaterial;
        public Material tier2ArmorMaterial;
        public Material tier3ArmorMaterial;

        [Header("Back / Upgradable 3D Backpack Visuals (4 Tiers, Properly Oriented)")]
        public Transform backpackRoot;
        public GameObject packWovenVisual;
        public GameObject packLeatherVisual;
        public GameObject packStormguardVisual;
        public GameObject packTitanVisual;

        [Header("In-Hand Weapon & Tool Visuals (8 Unique 3D Models!)")]
        public GameObject toolStoneAxe;
        public GameObject toolIronwoodCleaver;
        public GameObject toolStormwoodWaraxe;
        public GameObject toolStonePickaxe;
        public GameObject toolStormsteelPickaxe;
        public GameObject weaponBoarClub;
        public GameObject weaponStormguardMace;
        public GameObject weaponBladeOfBoars;

        [Header("Preview Mode (always display best weapon in paperdoll)")]
        public bool isPaperdollPreview;

        private Coroutine _packBounceRoutine;
        private Vector3 _packBaseScale = Vector3.one;

        private void Awake()
        {
            if (backpackRoot != null) _packBaseScale = backpackRoot.localScale;
        }

        private void OnEnable()
        {
            GameEvents.OnEquipmentChanged += RefreshAll;
            GameEvents.OnToolEquipped += HandleToolEquipped;
            RefreshAll();
        }

        private void OnDisable()
        {
            GameEvents.OnEquipmentChanged -= RefreshAll;
            GameEvents.OnToolEquipped -= HandleToolEquipped;
        }

        private void Start()
        {
            RefreshAll();
        }

        private void HandleToolEquipped(string _) => RefreshAll();

        public void RefreshAll()
        {
            var state = GameState.Instance;
            string head  = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotHead) : string.Empty;
            string chest = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotChest) : string.Empty;
            string legs  = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotLegs) : string.Empty;
            string pack  = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotBackpack) : string.Empty;

            // Head (hide hair whenever any helmet/hood is worn so zero hair clips through!)
            bool hasHeadGear = head == GearCatalog.LinenHood ||
                               head == GearCatalog.IronHelm ||
                               head == GearCatalog.LioncrestHelm;
            SetActiveSafe(defaultHairVisual, !hasHeadGear);
            SetActiveSafe(headLinenHood, head == GearCatalog.LinenHood);
            SetActiveSafe(headIronHelm, head == GearCatalog.IronHelm);
            SetActiveSafe(headLioncrestHelm, head == GearCatalog.LioncrestHelm);

            // Chest + Pauldrons/Arms + Belt (disable all first so shared modular meshes toggle cleanly!)
            SetActiveArray(chestQuiltedParts, false);
            SetActiveArray(chestChainParts, false);
            SetActiveArray(chestMarshalParts, false);
            if (chest == GearCatalog.QuiltedTunic)
            {
                SetActiveArray(chestQuiltedParts, true);
                ApplyMaterialToArray(chestQuiltedParts, tier1ArmorMaterial);
            }
            else if (chest == GearCatalog.ChainHauberk)
            {
                SetActiveArray(chestChainParts, true);
                ApplyMaterialToArray(chestChainParts, tier2ArmorMaterial);
            }
            else if (chest == GearCatalog.MarshalPlate)
            {
                SetActiveArray(chestMarshalParts, true);
                ApplyMaterialToArray(chestMarshalParts, tier3ArmorMaterial);
            }

            // Legs + Boots (disable all first so shared modular meshes toggle cleanly!)
            SetActiveArray(legsLeatherParts, false);
            SetActiveArray(legsSteelParts, false);
            SetActiveArray(legsChampionParts, false);
            if (legs == GearCatalog.LeatherBreeches)
            {
                SetActiveArray(legsLeatherParts, true);
                ApplyMaterialToArray(legsLeatherParts, tier1ArmorMaterial);
                ApplyMaterialToSingle(basePantsVisual, tier1ArmorMaterial);
            }
            else if (legs == GearCatalog.SteelGreaves)
            {
                SetActiveArray(legsSteelParts, true);
                ApplyMaterialToArray(legsSteelParts, tier2ArmorMaterial);
                ApplyMaterialToSingle(basePantsVisual, tier2ArmorMaterial);
            }
            else if (legs == GearCatalog.ChampionPlates)
            {
                SetActiveArray(legsChampionParts, true);
                ApplyMaterialToArray(legsChampionParts, tier3ArmorMaterial);
                ApplyMaterialToSingle(basePantsVisual, tier3ArmorMaterial);
            }
            else
            {
                ApplyMaterialToSingle(basePantsVisual, tier1ArmorMaterial);
            }

            // Upgradable 3D Backpacks
            SetActiveSafe(packWovenVisual, pack == GearCatalog.PackWoven);
            SetActiveSafe(packLeatherVisual, pack == GearCatalog.PackLeather);
            SetActiveSafe(packStormguardVisual, pack == GearCatalog.PackStormguard);
            SetActiveSafe(packTitanVisual, pack == GearCatalog.PackTitan);

            // Active In-Hand Weapon / Tool
            string activeHand = state != null ? state.EquippedGearId : string.Empty;
            if (isPaperdollPreview && string.IsNullOrEmpty(activeHand) && state != null)
            {
                activeHand = state.GetEquippedGearIdInSlot(GameState.SlotWeapon);
                if (string.IsNullOrEmpty(activeHand)) activeHand = state.GetEquippedGearIdInSlot(GameState.SlotWoodTool);
                if (string.IsNullOrEmpty(activeHand)) activeHand = state.GetEquippedGearIdInSlot(GameState.SlotMiningTool);
            }
            ApplyHandWeaponVisual(activeHand);
        }

        public void ApplyHandWeaponVisual(string gearId)
        {
            SetActiveSafe(toolStoneAxe, gearId == GearCatalog.StoneAxe);
            SetActiveSafe(toolIronwoodCleaver, gearId == GearCatalog.IronwoodHatchet);
            SetActiveSafe(toolStormwoodWaraxe, gearId == GearCatalog.StormwoodWaraxe);
            SetActiveSafe(toolStonePickaxe, gearId == GearCatalog.StonePickaxe);
            SetActiveSafe(toolStormsteelPickaxe, gearId == GearCatalog.SteelPickaxe);
            SetActiveSafe(weaponBoarClub, gearId == GearCatalog.BoarBoneClub);
            SetActiveSafe(weaponStormguardMace, gearId == GearCatalog.StormguardMace);
            SetActiveSafe(weaponBladeOfBoars, gearId == GearCatalog.BladeOfBoars);
        }

        public Vector3 GetBackpackWorldPoint()
        {
            if (backpackRoot != null) return backpackRoot.position;
            return transform.position + Vector3.up * 1.15f - transform.forward * 0.25f;
        }

        public void PulseBackpackBounce()
        {
            if (backpackRoot == null || !isActiveAndEnabled) return;
            if (_packBounceRoutine != null) StopCoroutine(_packBounceRoutine);
            _packBounceRoutine = StartCoroutine(BackpackBounceRoutine());
        }

        private IEnumerator BackpackBounceRoutine()
        {
            yield return Ease.Tween(0.11f, t =>
            {
                if (backpackRoot != null)
                {
                    float s = Mathf.Lerp(1f, 1.28f, t);
                    backpackRoot.localScale = new Vector3(_packBaseScale.x * s, _packBaseScale.y * (1f / Mathf.Sqrt(s)), _packBaseScale.z * s);
                }
            }, Ease.OutCubic, unscaled: false);

            yield return Ease.Tween(0.18f, t =>
            {
                if (backpackRoot != null)
                    backpackRoot.localScale = Vector3.Lerp(backpackRoot.localScale, _packBaseScale, t);
            }, Ease.OutBack, unscaled: false);

            if (backpackRoot != null) backpackRoot.localScale = _packBaseScale;
            _packBounceRoutine = null;
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }

        private static void SetActiveArray(GameObject[] arr, bool active)
        {
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] != null && arr[i].activeSelf != active) arr[i].SetActive(active);
        }

        private static void ApplyMaterialToArray(GameObject[] arr, Material mat)
        {
            if (arr == null || mat == null) return;
            for (int i = 0; i < arr.Length; i++)
                ApplyMaterialToSingle(arr[i], mat);
        }

        private static void ApplyMaterialToSingle(GameObject go, Material mat)
        {
            if (go == null || mat == null) return;
            var r = go.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != mat)
                r.sharedMaterial = mat;
        }
    }
}
