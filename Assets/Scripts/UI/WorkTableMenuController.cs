using System.Collections.Generic;
using Incremental.Core;
using Incremental.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// v0.6.0 Unified Camp Crafting Menu supporting ALL 75 unique tiered items across 4 stations
    /// with crisp category filter pills (Backpacks/Axes/Picks, Maces/Swords/Daggers, 6 Armor Slots, Rings/Amulets)!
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
        private VisualElement _filterBar;

        private CraftingStationKind _activeStation = CraftingStationKind.WorkTable;
        private string _activeFilter = "ALL";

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

            // Create dynamic category filter bar directly above the gear ScrollView
            if (_stationSubtitle != null && _stationSubtitle.parent != null)
            {
                _filterBar = Root.Q<VisualElement>("wt-filter-bar");
                if (_filterBar == null)
                {
                    _filterBar = new VisualElement { name = "wt-filter-bar" };
                    _filterBar.style.flexDirection = FlexDirection.Row;
                    _filterBar.style.flexWrap = Wrap.Wrap;
                    _filterBar.style.marginBottom = 10;
                    int idx = _stationSubtitle.parent.IndexOf(_stationSubtitle);
                    _stationSubtitle.parent.Insert(idx + 1, _filterBar);
                }
            }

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
            bool wasOpen = IsOpen;
            CraftingStationKind prevStation = _activeStation;

            IsOpen = menu == ActiveMenu.WorkTable ||
                     menu == ActiveMenu.WeaponSmithy ||
                     menu == ActiveMenu.ArmorForge ||
                     menu == ActiveMenu.JewelerBench;

            if (menu == ActiveMenu.WorkTable) _activeStation = CraftingStationKind.WorkTable;
            else if (menu == ActiveMenu.WeaponSmithy) _activeStation = CraftingStationKind.WeaponSmithy;
            else if (menu == ActiveMenu.ArmorForge) _activeStation = CraftingStationKind.ArmorForge;
            else if (menu == ActiveMenu.JewelerBench) _activeStation = CraftingStationKind.JewelerBench;

            if (!wasOpen || prevStation != _activeStation)
                _activeFilter = "ALL";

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

        private (string key, string label)[] GetFilterOptions() => _activeStation switch
        {
            CraftingStationKind.WorkTable => new[]
            {
                ("ALL", "All (15)"), ("PACK", "Backpacks (5)"), ("AXE", "Wood Axes (5)"), ("PICK", "Pickaxes (5)")
            },
            CraftingStationKind.WeaponSmithy => new[]
            {
                ("ALL", "All (15)"), ("MACE", "Clubs & Maces (5)"), ("SWORD", "Swords (5)"), ("DAGGER", "Daggers (5)")
            },
            CraftingStationKind.ArmorForge => new[]
            {
                ("ALL", "All (30)"), ("HEAD", "Head"), ("SHOULDERS", "Shoulders"),
                ("CHEST", "Chest"), ("HANDS", "Hands"), ("LEGS", "Legs"), ("FEET", "Feet")
            },
            _ => new[]
            {
                ("ALL", "All (15)"), ("RING", "Rings (10)"), ("AMULET", "Amulets (5)")
            }
        };

        private bool MatchesFilter(GearDef g)
        {
            if (_activeFilter == "ALL") return true;
            return _activeFilter switch
            {
                "PACK"      => g.Slot == GearSlot.Backpack,
                "AXE"       => g.Slot == GearSlot.WoodTool,
                "PICK"      => g.Slot == GearSlot.MiningTool,
                "MACE"      => g.WeaponStyle == WeaponStyle.ClubMace,
                "SWORD"     => g.WeaponStyle == WeaponStyle.Sword,
                "DAGGER"    => g.WeaponStyle == WeaponStyle.Dagger,
                "HEAD"      => g.Slot == GearSlot.Head,
                "SHOULDERS" => g.Slot == GearSlot.Shoulders,
                "CHEST"     => g.Slot == GearSlot.Chest,
                "HANDS"     => g.Slot == GearSlot.Hands,
                "LEGS"      => g.Slot == GearSlot.Legs,
                "FEET"      => g.Slot == GearSlot.Feet,
                "RING"      => g.Slot == GearSlot.Ring,
                "AMULET"    => g.Slot == GearSlot.Necklace,
                _ => true
            };
        }

        private void RebuildFilterBar()
        {
            if (_filterBar == null) return;
            _filterBar.Clear();

            foreach (var (key, label) in GetFilterOptions())
            {
                string capturedKey = key;
                bool selected = _activeFilter == key;
                var btn = new Button(() =>
                {
                    GameEvents.RaiseUiClick();
                    _activeFilter = capturedKey;
                    RebuildList();
                })
                {
                    text = label
                };
                btn.style.height = 30;
                btn.style.marginRight = 6;
                btn.style.marginBottom = 5;
                btn.style.paddingLeft = 12;
                btn.style.paddingRight = 12;
                btn.style.borderTopLeftRadius = 6;
                btn.style.borderTopRightRadius = 6;
                btn.style.borderBottomLeftRadius = 6;
                btn.style.borderBottomRightRadius = 6;
                btn.style.borderTopWidth = 1.5f;
                btn.style.borderBottomWidth = 1.5f;
                btn.style.borderLeftWidth = 1.5f;
                btn.style.borderRightWidth = 1.5f;
                btn.style.fontSize = 13;
                btn.style.unityFontStyleAndWeight = FontStyle.Bold;
                btn.style.backgroundColor = selected ? new Color(0.76f, 0.56f, 0.18f, 1f) : new Color(0.14f, 0.11f, 0.08f, 0.92f);
                btn.style.borderTopColor = btn.style.borderBottomColor = btn.style.borderLeftColor = btn.style.borderRightColor =
                    selected ? new Color(0.98f, 0.84f, 0.44f, 1f) : new Color(0.38f, 0.30f, 0.20f, 0.9f);
                btn.style.color = selected ? new Color(0.08f, 0.06f, 0.03f, 1f) : new Color(0.88f, 0.84f, 0.76f, 1f);
                _filterBar.Add(btn);
            }
        }

        private void RebuildList()
        {
            var state = GameState.Instance;
            if (state == null || _gearList == null) return;

            RebuildFilterBar();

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
                    $"Packs, Axes & Picks (Lv {stationRank}/5)",
                    "Craft 5 Tiers of chained Backpacks, Wood Axes, and Mining Pickaxes! Upgrade Work Table at the Frontier Inn as the Herd evolves.",
                    "Hotbar: [1] Fists  ·  [2] Axe  ·  [3] Pickaxe  ·  [I] 13-Slot Paperdoll"
                ),
                CraftingStationKind.WeaponSmithy => (
                    "WEAPON SMITHY",
                    $"Maces, Swords & Daggers (Lv {stationRank}/5)",
                    "Choose your combat style across 5 Tiers: heavy-crit Clubs & Maces, wide-cleave Swords, or blinding-speed Daggers!",
                    "Hotbar: [1] Fists  ·  [4] Active Weapon  ·  [I] 13-Slot Paperdoll"
                ),
                CraftingStationKind.ArmorForge => (
                    "ARMOR FORGE",
                    $"6-Slot Armor Sets (Lv {stationRank}/5)",
                    "Forge decoupled Head, Shoulders, Chest, Hands (Gloves), Legs & Feet (Boots) across 5 Tiers — every piece appears on your hero!",
                    "Open [I] Inventory anytime to inspect all 13 Paperdoll slots in 3D!"
                ),
                _ => (
                    "JEWELER'S BENCH",
                    $"Rings & Amulets (Lv {stationRank}/5)",
                    "Cut rare gems across 5 Tiers: pair Combat & Harvest Rings (2 slots) with a mythic Amulet!",
                    "Equip up to 2 different Rings and 1 Amulet simultaneously in [I] Inventory!"
                )
            };

            if (_stationKicker != null) _stationKicker.text = kicker;
            if (_stationTitle != null) _stationTitle.text = title;
            if (_stationSubtitle != null) _stationSubtitle.text = subtitle;
            if (_stationFooter != null) _stationFooter.text = footer;

            if (_resSummary != null)
                _resSummary.text = $"Meat: {BigNum.Format(state.Meat)}  ·  Wood: {BigNum.Format(state.Wood)}  ·  Stone: {BigNum.Format(state.Stone)}";

            _gearList.Clear();

            List<GearDef> items = GearCatalog.GetGearForStation(_activeStation);
            foreach (var gear in items)
            {
                if (!MatchesFilter(gear)) continue;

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

                string slotTag = gear.WeaponStyle != WeaponStyle.None
                    ? (gear.WeaponStyle == WeaponStyle.ClubMace ? "MACE" : gear.WeaponStyle.ToString().ToUpperInvariant())
                    : gear.Slot.ToString().ToUpperInvariant();

                string badgeText = equipped
                    ? "EQUIPPED"
                    : (crafted
                        ? "OWNED"
                        : (!rankMet
                            ? $"NEEDS LV {gear.RequiredStationRank} (T{gear.RequiredStationRank})"
                            : (!prereqMet
                                ? "NEEDS PRIOR TIER"
                                : $"T{gear.RequiredStationRank} {GearCatalog.GetRarityLabel(gear.Rarity).ToUpperInvariant()} · {slotTag}")));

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
                    costText = $"Upgrade Station to Lv {gear.RequiredStationRank} (Herd Tier {gear.RequiredStationRank})";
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
