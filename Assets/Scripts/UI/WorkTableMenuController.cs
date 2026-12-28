using Incremental.Core;
using Incremental.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Unified camp crafting menu dynamically titled for all 4 stations:
    /// - Camp Work Table (Axes, Pickaxes & Tiered Backpacks)
    /// - Weapon Smithy (Boar-Club, Stormguard War Mace & Blade of a Thousand Boars)
    /// - Armor Forge (Helms, Chestplates & Legplates)
    /// - Jeweler's Bench (Rings, Signets & Necklaces)
    /// Enforces both station rank AND tiered prerequisite ingredients (e.g. prior Backpack tier)!
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class WorkTableMenuController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }
        public bool IsOpen { get; private set; }

        private VisualElement _backdrop;
        private Label _stationKicker;
        private Label _stationTitle;
        private Label _stationSubtitle;
        private Label _stationFooter;
        private Label _resSummary;
        private Button _closeBtn;
        private VisualElement _gearList;

        private CraftingStationKind _activeStation = CraftingStationKind.WorkTable;

        private void Awake()
        {
            _panelRenderer = GetComponent<PanelRenderer>();
        }

        private void OnEnable()
        {
            _panelRenderer.RegisterUIReloadCallback(OnUIReload);
            GameEvents.OnMenuStateChanged += HandleMenuStateChanged;
            GameEvents.OnResourceChanged += HandleResourceChanged;
            GameEvents.OnItemCrafted += HandleGearUpdated;
            GameEvents.OnToolEquipped += HandleGearUpdated;
            GameEvents.OnEquipmentChanged += HandleEquipChanged;
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);

            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
            GameEvents.OnResourceChanged -= HandleResourceChanged;
            GameEvents.OnItemCrafted -= HandleGearUpdated;
            GameEvents.OnToolEquipped -= HandleGearUpdated;
            GameEvents.OnEquipmentChanged -= HandleEquipChanged;
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null) return;
            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _backdrop        = Root.Q<VisualElement>("worktable-backdrop");
            _stationKicker   = Root.Q<Label>("wt-kicker");
            _stationTitle    = Root.Q<Label>("wt-title");
            _stationSubtitle = Root.Q<Label>("wt-subtitle");
            _stationFooter   = Root.Q<Label>("wt-footer");
            _resSummary      = Root.Q<Label>("wt-res-summary");
            _closeBtn        = Root.Q<Button>("btn-close-wt");
            _gearList        = Root.Q<VisualElement>("gear-list");

            if (_closeBtn != null)
            {
                _closeBtn.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
                };
            }

            SyncVisibility();
        }

        private void HandleMenuStateChanged(ActiveMenu menu)
        {
            IsOpen = menu == ActiveMenu.WorkTable ||
                     menu == ActiveMenu.WeaponSmithy ||
                     menu == ActiveMenu.ArmorForge ||
                     menu == ActiveMenu.JewelerBench;

            if (menu == ActiveMenu.WorkTable) _activeStation = CraftingStationKind.WorkTable;
            else if (menu == ActiveMenu.WeaponSmithy) _activeStation = CraftingStationKind.WeaponSmithy;
            else if (menu == ActiveMenu.ArmorForge) _activeStation = CraftingStationKind.ArmorForge;
            else if (menu == ActiveMenu.JewelerBench) _activeStation = CraftingStationKind.JewelerBench;

            SyncVisibility();
            if (IsOpen) RebuildList();
        }

        private void HandleResourceChanged(ResourceType _, double __, double ___) { if (IsOpen) RebuildList(); }
        private void HandleGearUpdated(string _) { if (IsOpen) RebuildList(); }
        private void HandleEquipChanged() { if (IsOpen) RebuildList(); }

        private void SyncVisibility()
        {
            if (_backdrop != null)
                _backdrop.EnableInClassList("hidden", !IsOpen);
        }

        private void RebuildList()
        {
            var state = GameState.Instance;
            if (state == null || _gearList == null) return;

            string stationUpgradeId = _activeStation switch
            {
                CraftingStationKind.WorkTable => UpgradeCatalog.CampWorkTable,
                CraftingStationKind.WeaponSmithy => UpgradeCatalog.CampWeaponSmithy,
                CraftingStationKind.ArmorForge => UpgradeCatalog.CampArmorForge,
                _ => UpgradeCatalog.CampJewelerBench
            };
            int stationRank = state.GetCampUpgradeRank(stationUpgradeId);

            (string kicker, string title, string subtitle, string footer) = _activeStation switch
            {
                CraftingStationKind.WorkTable => (
                    "CAMP WORK TABLE",
                    $"Axes, Pickaxes & Tiered Backpacks  (Lv {stationRank})",
                    "Craft gathering tools and tiered backpacks (each backpack tier upgrades directly from the previous pack!).",
                    "Hotbar: [1] Fists  ·  [2] Axe  ·  [3] Pickaxe  ·  [I] Inventory & Paperdoll"
                ),
                CraftingStationKind.WeaponSmithy => (
                    "WEAPON SMITHY",
                    $"Boar-Slaying Weapons  (Lv {stationRank})",
                    "Forge heavy clubs, flanged Stormguard maces, and legendary blades with authentic weapon swings & impacts!",
                    "Hotbar: [1] Fists  ·  [4] Active Weapon  ·  [I] Inventory & Paperdoll"
                ),
                CraftingStationKind.ArmorForge => (
                    "ARMOR FORGE",
                    $"Helms, Chestplates & Legplates  (Lv {stationRank})",
                    "Forge real Stormguard-inspired armor pieces that visibly appear on your hero in-world and in your Paperdoll.",
                    "Open [I] Inventory anytime to inspect your equipped armor in 3D!"
                ),
                _ => (
                    "JEWELER'S BENCH",
                    $"Rings, Signets & Amulets  (Lv {stationRank})",
                    "Cut rare gemstones and forge potent rings & amulets to multiply Crit, Yield, Speed, and Boar XP.",
                    "You can equip up to 2 different Rings and 1 Amulet simultaneously in [I] Inventory!"
                )
            };

            if (_stationKicker != null) _stationKicker.text = kicker;
            if (_stationTitle != null) _stationTitle.text = title;
            if (_stationSubtitle != null) _stationSubtitle.text = subtitle;
            if (_stationFooter != null) _stationFooter.text = footer;

            if (_resSummary != null)
                _resSummary.text = $"Meat: {BigNum.Format(state.Meat)}  ·  Wood: {BigNum.Format(state.Wood)}  ·  Stone: {BigNum.Format(state.Stone)}";

            _gearList.Clear();

            foreach (var gear in GearCatalog.GetGearForStation(_activeStation))
            {
                bool crafted = state.IsGearCrafted(gear.Id);
                bool equipped = state.IsGearEquippedAnywhere(gear.Id);
                bool rankMet = stationRank >= gear.RequiredStationRank;
                var prereqGear = !string.IsNullOrEmpty(gear.PrerequisiteGearId) ? GearCatalog.GetGear(gear.PrerequisiteGearId) : null;
                bool prereqMet = prereqGear == null || state.IsGearCrafted(prereqGear.Id);
                bool affordable = !crafted && rankMet && prereqMet && state.CanAfford(gear.CraftCost);

                var card = new VisualElement();
                card.AddToClassList("upgrade-card");
                if (crafted) card.AddToClassList("upgrade-card-owned");

                var info = new VisualElement();
                info.AddToClassList("card-info");

                var titleRow = new VisualElement();
                titleRow.AddToClassList("card-title-row");
                var titleLbl = new Label(gear.DisplayName);
                titleLbl.AddToClassList("card-title");
                titleLbl.style.color = gear.Rarity switch
                {
                    GearRarity.Uncommon => new Color(0.12f, 1.0f, 0.0f),
                    GearRarity.Rare => new Color(0.18f, 0.64f, 1.0f),
                    GearRarity.Epic => new Color(0.78f, 0.42f, 1.0f),
                    GearRarity.Legendary => new Color(1.0f, 0.55f, 0.10f),
                    _ => new Color(0.95f, 0.94f, 0.92f)
                };

                string badgeText = equipped
                    ? "EQUIPPED"
                    : (crafted
                        ? "OWNED"
                        : (!rankMet
                            ? $"NEEDS LV {gear.RequiredStationRank}"
                            : (!prereqMet
                                ? "NEEDS PRIOR TIER"
                                : $"{GearCatalog.GetRarityLabel(gear.Rarity).ToUpperInvariant()} · {gear.Slot.ToString().ToUpperInvariant()}")));

                var badge = new Label(badgeText);
                badge.AddToClassList("card-rank");
                titleRow.Add(titleLbl);
                titleRow.Add(badge);

                var desc = new Label(gear.Description);
                desc.AddToClassList("card-desc");
                var bonus = new Label(gear.BonusSummary);
                bonus.AddToClassList("card-effect");

                info.Add(titleRow);
                info.Add(desc);
                info.Add(bonus);

                var action = new VisualElement();
                action.AddToClassList("card-action");

                string costText;
                if (crafted)
                    costText = "Owned";
                else if (!rankMet)
                    costText = $"Upgrade Station to Lv {gear.RequiredStationRank}";
                else if (!prereqMet)
                    costText = $"Requires {prereqGear.DisplayName} + {gear.CraftCost.FormatShort()}";
                else if (prereqGear != null)
                    costText = $"{prereqGear.DisplayName} + {gear.CraftCost.FormatShort()}";
                else
                    costText = gear.CraftCost.FormatShort();

                var costLbl = new Label(costText);
                costLbl.AddToClassList("card-cost");

                string capturedId = gear.Id;
                var btn = new Button(() =>
                {
                    if (!crafted)
                    {
                        if (state.TryCraftGear(capturedId)) RebuildList();
                    }
                    else if (!equipped)
                    {
                        GameEvents.RaiseUiClick();
                        state.EquipGear(capturedId);
                        RebuildList();
                    }
                });

                btn.text = equipped ? "Equipped" : (crafted ? "Equip" : (prereqGear != null ? "Upgrade" : "Craft"));
                btn.AddToClassList("buy-btn");
                if ((!crafted && !affordable) || equipped)
                {
                    btn.AddToClassList("buy-btn-disabled");
                    btn.SetEnabled(false);
                }

                action.Add(costLbl);
                action.Add(btn);

                card.Add(info);
                card.Add(action);
                _gearList.Add(card);
            }
        }
    }
}
