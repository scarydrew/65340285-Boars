using System.Collections;
using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// v0.6.0 Decoupled 13-Slot Visible 3D Equipment Controller attached to BOTH the live Hero
    /// AND the Inventory Paperdoll 3D Preview Hero!
    /// - Decoupled 3D slots: Head, Shoulders (fur/pauldrons), Chest (harness/plate), Hands (gloves/gauntlets),
    ///   Legs (breeches/greaves), Feet (boots/sabatons), Backpacks (5 tiers), and Weapons/Tools (25 models/styles)!
    /// - Applies 5 distinct visual tier finishes (Common Leather -> Uncommon Boarhide -> Rare Stormguard Steel
    ///   -> Epic Grand Marshal Gold -> Legendary Radiant Boarslayer) independently per armor slot!
    /// - Hides hair whenever any helmet/hood is worn so zero hair clips through headgear.
    /// </summary>
    public sealed class HeroEquipmentVisuals : MonoBehaviour
    {
        [Header("Default Hair & Base Pants")]
        public GameObject defaultHairVisual;
        public GameObject basePantsVisual;

        [Header("Head Slot Visuals (Real Sculpted Meshes)")]
        public GameObject headLinenHood;
        public GameObject headIronHelm;
        public GameObject headLioncrestHelm;

        [Header("Decoupled Armor Slot Skinned Meshes (T1..T5 via Tier Materials!)")]
        public GameObject[] shouldersParts;
        public GameObject[] chestQuiltedParts;
        public GameObject[] chestChainParts;
        public GameObject[] chestMarshalParts;
        public GameObject[] handsParts;
        public GameObject[] legsLeatherParts;
        public GameObject[] legsSteelParts;
        public GameObject[] legsChampionParts;
        public GameObject[] feetParts;

        [Header("5-Tier Armor Material Overrides (Common -> Uncommon -> Rare -> Epic -> Legendary)")]
        public Material tier1ArmorMaterial;
        public Material tier2ArmorMaterial;
        public Material tier3ArmorMaterial;
        public Material tier4ArmorMaterial;
        public Material tier5ArmorMaterial;

        [Header("Back / Upgradable 3D Backpack Visuals (5 Tiers)")]
        public Transform backpackRoot;
        public GameObject packWovenVisual;
        public GameObject packLeatherVisual;
        public GameObject packStormguardVisual;
        public GameObject packRuneforgedVisual;
        public GameObject packTitanVisual;

        [Header("Hip / Always-On 3D Lantern Visuals (4 Tiers)")]
        public Transform hipLanternRoot;
        public GameObject lanternIronVisual;
        public GameObject lanternBrassVisual;
        public GameObject lanternEmberstoneVisual;
        public GameObject lanternSunforgedVisual;

        [Header("In-Hand Weapon & Tool Visuals (Axes / Pickaxes / Maces / Swords / Daggers / Torch!)")]
        public GameObject toolStoneAxe;
        public GameObject toolIronAxe;
        public GameObject toolIronwoodCleaver;
        public GameObject toolStormwoodWaraxe;
        public GameObject toolWorldsplitterAxe;
        public GameObject toolStonePickaxe;
        public GameObject toolStormsteelPickaxe;
        public GameObject weaponBoarClub;
        public GameObject weaponStormguardMace;
        public GameObject weaponWarhammer;
        public GameObject weaponShortSword;
        public GameObject weaponKnightSword;
        public GameObject weaponBladeOfBoars;
        public GameObject weaponDagger;
        public GameObject weaponTorch;

        [Header("Preview Mode (always display best weapon in paperdoll)")]
        public bool isPaperdollPreview;

        private Coroutine _packBounceRoutine;
        private Vector3 _packBaseScale = Vector3.one;
        private PlayerLightController _lightController;

        // Non-destructive Tuning Studio gear preview overrides (never mutates save state!)
        private bool _studioPreviewActive;
        private string _studioWeaponGearId = "";
        private string _studioHeadGearId = "";
        private int _studioArmorTier = 0; // 0 = keep/unarmored, 1..5 = preview full armor tier
        private string _studioBackpackGearId = "";

        public void SetStudioPreviewOverride(bool active, string weaponGearId, string headGearId, int armorTier, string backpackGearId)
        {
            _studioPreviewActive = active;
            _studioWeaponGearId = weaponGearId ?? string.Empty;
            _studioHeadGearId = headGearId ?? string.Empty;
            _studioArmorTier = Mathf.Clamp(armorTier, 0, 5);
            _studioBackpackGearId = backpackGearId ?? string.Empty;
            RefreshAll();
        }

        public void ClearStudioPreviewOverride()
        {
            if (!_studioPreviewActive) return;
            _studioPreviewActive = false;
            RefreshAll();
        }

        private void Awake()
        {
            if (backpackRoot != null) _packBaseScale = backpackRoot.localScale;
            _lightController = GetComponent<PlayerLightController>();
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

        private Material GetTierMaterial(int tier)
        {
            return tier switch
            {
                1 => tier1ArmorMaterial,
                2 => tier2ArmorMaterial != null ? tier2ArmorMaterial : tier1ArmorMaterial,
                3 => tier3ArmorMaterial != null ? tier3ArmorMaterial : tier2ArmorMaterial,
                4 => tier4ArmorMaterial != null ? tier4ArmorMaterial : tier3ArmorMaterial,
                5 => tier5ArmorMaterial != null ? tier5ArmorMaterial : (tier4ArmorMaterial != null ? tier4ArmorMaterial : tier3ArmorMaterial),
                _ => tier1ArmorMaterial
            };
        }

        public void RefreshAll()
        {
            var state = GameState.Instance;
            string head      = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotHead) : string.Empty;
            string shoulders = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotShoulders) : string.Empty;
            string chest     = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotChest) : string.Empty;
            string hands     = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotHands) : string.Empty;
            string legs      = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotLegs) : string.Empty;
            string feet      = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotFeet) : string.Empty;
            string pack      = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotBackpack) : string.Empty;
            string lantern   = state != null ? state.GetEquippedGearIdInSlot(GameState.SlotLantern) : string.Empty;

            if (_studioPreviewActive)
            {
                head = _studioHeadGearId;
                pack = _studioBackpackGearId;
                if (_studioArmorTier <= 0)
                {
                    shoulders = chest = hands = legs = feet = string.Empty;
                }
                else
                {
                    shoulders = _studioArmorTier switch { 1 => GearCatalog.BurlapMantle, 2 => GearCatalog.BoarhidePauldrons, 3 => GearCatalog.StormSpaulders, 4 => GearCatalog.MarshalPauldrons, _ => GearCatalog.TitanMantle };
                    chest     = _studioArmorTier switch { 1 => GearCatalog.QuiltedTunic, 2 => GearCatalog.RangerJerkin, 3 => GearCatalog.ChainHauberk, 4 => GearCatalog.MarshalPlate, _ => GearCatalog.BoarslayerAegis };
                    hands     = _studioArmorTier switch { 1 => GearCatalog.HempHandwraps, 2 => GearCatalog.BoarGrips, 3 => GearCatalog.IronGauntlets, 4 => GearCatalog.PlateCrushers, _ => GearCatalog.FistsOfBoars };
                    legs      = _studioArmorTier switch { 1 => GearCatalog.LeatherBreeches, 2 => GearCatalog.HideLegguards, 3 => GearCatalog.SteelGreaves, 4 => GearCatalog.ChampionPlates, _ => GearCatalog.SovereignLegs };
                    feet      = _studioArmorTier switch { 1 => GearCatalog.PeasantSandals, 2 => GearCatalog.TrailblazerBoots, 3 => GearCatalog.IronSabatons, 4 => GearCatalog.WarstriderBoots, _ => GearCatalog.WindrunnerBoots };
                }
            }

            // --- HEAD (5 Tiers mapped cleanly across 3 distinct sculpted helms!) ---
            GearDef headDef = !string.IsNullOrEmpty(head) ? GearCatalog.GetGear(head) : null;
            bool hasHead = headDef != null;
            SetActiveSafe(defaultHairVisual, !hasHead);
            SetActiveSafe(headLinenHood, head == GearCatalog.LinenHood || head == GearCatalog.ScoutCap);
            SetActiveSafe(headIronHelm, head == GearCatalog.IronHelm);
            SetActiveSafe(headLioncrestHelm, head == GearCatalog.LioncrestHelm || head == GearCatalog.HighlordCrown);

            // --- SHOULDERS (Decoupled Slot! 5 Tiers) ---
            GearDef shDef = !string.IsNullOrEmpty(shoulders) ? GearCatalog.GetGear(shoulders) : null;
            SetActiveArray(shouldersParts, shDef != null);
            if (shDef != null) ApplyMaterialToArray(shouldersParts, GetTierMaterial(shDef.RequiredStationRank));

            // --- CHEST (Decoupled Slot! 5 Tiers) ---
            GearDef chDef = !string.IsNullOrEmpty(chest) ? GearCatalog.GetGear(chest) : null;
            SetActiveArray(chestQuiltedParts, false);
            SetActiveArray(chestChainParts, false);
            SetActiveArray(chestMarshalParts, false);
            if (chDef != null)
            {
                var mat = GetTierMaterial(chDef.RequiredStationRank);
                if (chDef.RequiredStationRank <= 2)
                {
                    SetActiveArray(chestQuiltedParts, true);
                    ApplyMaterialToArray(chestQuiltedParts, mat);
                }
                else if (chDef.RequiredStationRank == 3)
                {
                    SetActiveArray(chestChainParts, true);
                    ApplyMaterialToArray(chestChainParts, mat);
                }
                else
                {
                    SetActiveArray(chestMarshalParts, true);
                    ApplyMaterialToArray(chestMarshalParts, mat);
                }
            }

            // --- HANDS / GLOVES (Decoupled Slot! 5 Tiers) ---
            GearDef haDef = !string.IsNullOrEmpty(hands) ? GearCatalog.GetGear(hands) : null;
            SetActiveArray(handsParts, haDef != null);
            if (haDef != null) ApplyMaterialToArray(handsParts, GetTierMaterial(haDef.RequiredStationRank));

            // --- LEGS / PANTS (Decoupled Slot! 5 Tiers) ---
            GearDef lgDef = !string.IsNullOrEmpty(legs) ? GearCatalog.GetGear(legs) : null;
            SetActiveArray(legsLeatherParts, false);
            SetActiveArray(legsSteelParts, false);
            SetActiveArray(legsChampionParts, false);
            if (lgDef != null)
            {
                var mat = GetTierMaterial(lgDef.RequiredStationRank);
                if (lgDef.RequiredStationRank <= 2)
                {
                    SetActiveArray(legsLeatherParts, true);
                    ApplyMaterialToArray(legsLeatherParts, mat);
                }
                else if (lgDef.RequiredStationRank == 3)
                {
                    SetActiveArray(legsSteelParts, true);
                    ApplyMaterialToArray(legsSteelParts, mat);
                }
                else
                {
                    SetActiveArray(legsChampionParts, true);
                    ApplyMaterialToArray(legsChampionParts, mat);
                }
                ApplyMaterialToSingle(basePantsVisual, mat);
            }
            else
            {
                ApplyMaterialToSingle(basePantsVisual, tier1ArmorMaterial);
            }

            // --- FEET / BOOTS (Decoupled Slot! 5 Tiers) ---
            GearDef ftDef = !string.IsNullOrEmpty(feet) ? GearCatalog.GetGear(feet) : null;
            SetActiveArray(feetParts, ftDef != null);
            if (ftDef != null) ApplyMaterialToArray(feetParts, GetTierMaterial(ftDef.RequiredStationRank));

            // --- BACKPACKS (5 Tiers!) ---
            SetActiveSafe(packWovenVisual, pack == GearCatalog.PackWoven);
            SetActiveSafe(packLeatherVisual, pack == GearCatalog.PackLeather);
            SetActiveSafe(packStormguardVisual, pack == GearCatalog.PackStormguard);
            SetActiveSafe(packRuneforgedVisual, pack == GearCatalog.PackRuneforged);
            SetActiveSafe(packTitanVisual, pack == GearCatalog.PackTitan);

            // --- ALWAYS-ON HIP LANTERNS (4 Tiers!) ---
            SetActiveSafe(lanternIronVisual, lantern == GearCatalog.LanternIron);
            SetActiveSafe(lanternBrassVisual, lantern == GearCatalog.LanternBrass);
            SetActiveSafe(lanternEmberstoneVisual, lantern == GearCatalog.LanternEmberstone);
            SetActiveSafe(lanternSunforgedVisual, lantern == GearCatalog.LanternSunforged);

            // --- ACTIVE IN-HAND WEAPON / TOOL ---
            string activeHand = _studioPreviewActive
                ? _studioWeaponGearId
                : (state != null ? state.EquippedGearId : string.Empty);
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
            SetActiveSafe(toolStoneAxe, false);
            SetActiveSafe(toolIronAxe, false);
            SetActiveSafe(toolIronwoodCleaver, false);
            SetActiveSafe(toolStormwoodWaraxe, false);
            SetActiveSafe(toolWorldsplitterAxe, false);
            SetActiveSafe(toolStonePickaxe, false);
            SetActiveSafe(toolStormsteelPickaxe, false);
            SetActiveSafe(weaponBoarClub, false);
            SetActiveSafe(weaponStormguardMace, false);
            SetActiveSafe(weaponWarhammer, false);
            SetActiveSafe(weaponShortSword, false);
            SetActiveSafe(weaponKnightSword, false);
            SetActiveSafe(weaponBladeOfBoars, false);
            SetActiveSafe(weaponDagger, false);
            SetActiveSafe(weaponTorch, false);

            if (string.IsNullOrEmpty(gearId))
            {
                if (_lightController != null) _lightController.ApplyLightsImmediate();
                return;
            }
            var def = GearCatalog.GetGear(gearId);
            if (def == null)
            {
                if (_lightController != null) _lightController.ApplyLightsImmediate();
                return;
            }

            // 5 Wood Axes
            if (gearId == GearCatalog.StoneAxe) { SetActiveSafe(toolStoneAxe, true); NotifyLight(); return; }
            if (gearId == GearCatalog.IronAxe) { SetActiveSafe(toolIronAxe != null ? toolIronAxe : toolStoneAxe, true); NotifyLight(); return; }
            if (gearId == GearCatalog.IronwoodHatchet) { SetActiveSafe(toolIronwoodCleaver, true); NotifyLight(); return; }
            if (gearId == GearCatalog.StormwoodWaraxe) { SetActiveSafe(toolStormwoodWaraxe, true); NotifyLight(); return; }
            if (gearId == GearCatalog.WorldsplitterAxe) { SetActiveSafe(toolWorldsplitterAxe != null ? toolWorldsplitterAxe : toolStormwoodWaraxe, true); NotifyLight(); return; }

            // 5 Mining Pickaxes
            if (gearId == GearCatalog.StonePickaxe || gearId == GearCatalog.IronPickaxe)
            {
                SetActiveSafe(toolStonePickaxe, true);
                NotifyLight();
                return;
            }
            if (def.Slot == GearSlot.MiningTool)
            {
                SetActiveSafe(toolStormsteelPickaxe, true);
                NotifyLight();
                return;
            }

            // 5 Clubs / Maces
            if (def.WeaponStyle == WeaponStyle.ClubMace)
            {
                if (def.RequiredStationRank <= 2) SetActiveSafe(weaponBoarClub, true);
                else if (def.RequiredStationRank == 3) SetActiveSafe(weaponStormguardMace, true);
                else SetActiveSafe(weaponWarhammer != null ? weaponWarhammer : weaponStormguardMace, true);
                NotifyLight();
                return;
            }

            // 5 Swords
            if (def.WeaponStyle == WeaponStyle.Sword)
            {
                if (def.RequiredStationRank <= 2) SetActiveSafe(weaponShortSword != null ? weaponShortSword : weaponBladeOfBoars, true);
                else if (def.RequiredStationRank <= 4) SetActiveSafe(weaponKnightSword != null ? weaponKnightSword : weaponBladeOfBoars, true);
                else SetActiveSafe(weaponBladeOfBoars, true);
                NotifyLight();
                return;
            }

            // 5 Daggers
            if (def.WeaponStyle == WeaponStyle.Dagger)
            {
                SetActiveSafe(weaponDagger != null ? weaponDagger : weaponShortSword, true);
                NotifyLight();
                return;
            }

            // Frontier Torch Weapon
            if (def.WeaponStyle == WeaponStyle.Torch)
            {
                SetActiveSafe(weaponTorch != null ? weaponTorch : weaponBoarClub, true);
            }

            NotifyLight();
        }

        private void NotifyLight()
        {
            if (_lightController != null) _lightController.ApplyLightsImmediate();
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
