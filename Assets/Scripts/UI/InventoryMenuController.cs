using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Classic WoW-Inspired Character Paperdoll, Inventory & Live Stats Screen ([I] / [B]):
    /// - Displays the LIVE 3D Character Preview wearing all equipped armor, helmets, backpacks & weapons!
    /// - Surrounds the character with 10 classic WoW rarity-bordered equipment slots (Left/Right/Bottom).
    /// - Drag on the character preview or click ◄ / ► to spin the hero 360 degrees.
    /// </summary>
    [NoAutoStaticsCleanup]
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class InventoryMenuController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }
        public bool IsOpen { get; private set; }

        private VisualElement _backdrop;
        private Label _heroName;
        private Label _subtitle;
        private Label _valMeat;
        private Label _valWood;
        private Label _valStone;
        private Label _clearedSummary;

        private VisualElement _colLeft;
        private VisualElement _colRight;
        private VisualElement _rowBottom;
        private VisualElement _previewImg;
        private Label _ownedHeader;
        private VisualElement _ownedList;
        private VisualElement _statsSheet;

        private string _selectedSlot = GameState.SlotWeapon;
        private bool _draggingPreview;
        private float _lastDragX;

        private static readonly (string key, string label, string glyph)[] LeftSlots =
        {
            (GameState.SlotHead,      "HEAD",      "⛨"),
            (GameState.SlotNecklace,  "NECK",      "◈"),
            (GameState.SlotShoulders, "SHOULDERS", "⛊"),
            (GameState.SlotBackpack,  "BACK",      "🎒"),
            (GameState.SlotChest,     "CHEST",     "▣")
        };

        private static readonly (string key, string label, string glyph)[] RightSlots =
        {
            (GameState.SlotHands, "HANDS",  "✋"),
            (GameState.SlotLegs,  "LEGS",   "⫼"),
            (GameState.SlotFeet,  "FEET",   "👢"),
            (GameState.SlotRing1, "RING 1", "◎"),
            (GameState.SlotRing2, "RING 2", "◎")
        };

        private static readonly (string key, string label, string glyph)[] BottomSlots =
        {
            (GameState.SlotWeapon,     "WEAPON",      "⚔"),
            (GameState.SlotWoodTool,   "WOOD AXE",    "🪓"),
            (GameState.SlotMiningTool, "MINING PICK", "⛏"),
            (GameState.SlotLantern,    "HIP LANTERN", "☀")
        };

        private void Awake()
        {
            _panelRenderer = GetComponent<PanelRenderer>();
        }

        private void OnEnable()
        {
            _panelRenderer.RegisterUIReloadCallback(OnUIReload);
            GameEvents.OnMenuStateChanged += HandleMenuChanged;
            GameEvents.OnEquipmentChanged += RefreshAll;
            GameEvents.OnCharacterUpgraded += HandleChanged;
            GameEvents.OnCampUpgraded += HandleChanged;
            GameEvents.OnAbilityChanged += HandleChanged;
            GameEvents.OnResourceChanged += HandleResourceChanged;
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);
            GameEvents.OnMenuStateChanged -= HandleMenuChanged;
            GameEvents.OnEquipmentChanged -= RefreshAll;
            GameEvents.OnCharacterUpgraded -= HandleChanged;
            GameEvents.OnCampUpgraded -= HandleChanged;
            GameEvents.OnAbilityChanged -= HandleChanged;
            GameEvents.OnResourceChanged -= HandleResourceChanged;
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null) return;
            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _backdrop       = Root.Q<VisualElement>("inv-backdrop");
            _heroName       = Root.Q<Label>("inv-hero-name");
            _subtitle       = Root.Q<Label>("inv-subtitle");
            _valMeat        = Root.Q<Label>("inv-val-meat");
            _valWood        = Root.Q<Label>("inv-val-wood");
            _valStone       = Root.Q<Label>("inv-val-stone");
            _clearedSummary = Root.Q<Label>("inv-cleared-summary");

            _colLeft        = Root.Q<VisualElement>("col-slots-left");
            _colRight       = Root.Q<VisualElement>("col-slots-right");
            _rowBottom      = Root.Q<VisualElement>("row-slots-bottom");
            _previewImg     = Root.Q<VisualElement>("hero-preview-image");
            _ownedHeader    = Root.Q<Label>("lbl-owned-header");
            _ownedList      = Root.Q<VisualElement>("owned-gear-list");
            _statsSheet     = Root.Q<VisualElement>("stats-sheet");

            Root.Q<Button>("btn-close-inv")?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
            });

            Root.Q<Button>("btn-rot-left")?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                CharacterPreviewStudio.Instance?.RotateBy(-30f);
            });
            Root.Q<Button>("btn-rot-right")?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                CharacterPreviewStudio.Instance?.RotateBy(30f);
            });
            Root.Q<Button>("btn-rot-reset")?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                CharacterPreviewStudio.Instance?.ResetRotation();
            });

            if (_previewImg != null)
            {
                _previewImg.RegisterCallback<PointerDownEvent>(e =>
                {
                    _draggingPreview = true;
                    _lastDragX = e.position.x;
                });
                _previewImg.RegisterCallback<PointerMoveEvent>(e =>
                {
                    if (!_draggingPreview) return;
                    float dx = e.position.x - _lastDragX;
                    _lastDragX = e.position.x;
                    CharacterPreviewStudio.Instance?.RotateBy(-dx * 0.75f);
                });
                _previewImg.RegisterCallback<PointerUpEvent>(_ => _draggingPreview = false);
                _previewImg.RegisterCallback<PointerLeaveEvent>(_ => _draggingPreview = false);
            }

            SyncVisibility();
        }

        private void HandleMenuChanged(ActiveMenu menu)
        {
            IsOpen = menu == ActiveMenu.Inventory;
            SyncVisibility();
            if (CharacterPreviewStudio.Instance != null)
                CharacterPreviewStudio.Instance.SetPreviewActive(IsOpen);
            if (IsOpen) RefreshAll();
        }

        private void HandleChanged(string _) { if (IsOpen) RefreshAll(); }
        private void HandleResourceChanged(ResourceType _, double __, double ___) { if (IsOpen) RefreshAll(); }

        private void SyncVisibility()
        {
            if (_backdrop != null)
                _backdrop.EnableInClassList("hidden", !IsOpen);
        }

        public void RefreshAll()
        {
            var state = GameState.Instance;
            if (state == null || Root == null) return;

            if (_heroName != null)
                _heroName.text = state.Level >= 20 ? "CHAMPION OF ALDERWOOD" : (state.Level >= 8 ? "STORMGUARD FOOTMAN" : "ALDERWOOD PEASANT");

            if (_subtitle != null)
                _subtitle.text = $"Level {state.Level} · {state.UnspentAbilityPoints} Unspent AP · Drag Hero to Rotate";

            if (_valMeat != null) _valMeat.text = $"{BigNum.Format(state.Meat)} Meat";
            if (_valWood != null) _valWood.text = $"{BigNum.Format(state.Wood)} Wood";
            if (_valStone != null) _valStone.text = $"{BigNum.Format(state.Stone)} Stone";
            if (_clearedSummary != null)
                _clearedSummary.text = $"Boars: {state.BoarsSlain:N0} · Trees: {state.TreesChopped:N0} · Rocks: {state.StonesSmashed:N0}";

            // Bind live 3D RenderTexture to the center paperdoll viewport!
            if (_previewImg != null && CharacterPreviewStudio.Instance != null)
            {
                var rt = CharacterPreviewStudio.Instance.Texture;
                if (rt != null)
                    _previewImg.style.backgroundImage = Background.FromRenderTexture(rt);
                CharacterPreviewStudio.Instance.SetPreviewActive(IsOpen);
            }

            BuildSlotGroup(_colLeft, LeftSlots, state);
            BuildSlotGroup(_colRight, RightSlots, state);
            BuildSlotGroup(_rowBottom, BottomSlots, state);
            BuildOwnedForSelectedSlot(state);
            BuildStatsSheet(state);
        }

        private void BuildSlotGroup(VisualElement container, (string key, string label, string glyph)[] defs, GameState state)
        {
            if (container == null) return;
            container.Clear();

            foreach (var s in defs)
            {
                string eqId = state.GetEquippedGearIdInSlot(s.key);
                GearDef eqDef = !string.IsNullOrEmpty(eqId) ? GearCatalog.GetGear(eqId) : null;

                var card = new VisualElement();
                card.AddToClassList("wow-slot");
                if (eqDef != null) card.AddToClassList(GearCatalog.GetRarityClass(eqDef.Rarity));
                if (_selectedSlot == s.key) card.AddToClassList("wow-slot-selected");

                var lblTag = new Label(s.label);
                lblTag.AddToClassList("slot-tag");
                card.Add(lblTag);

                if (eqDef != null)
                {
                    var lblItem = new Label(eqDef.DisplayName);
                    lblItem.AddToClassList("slot-item-name");
                    lblItem.AddToClassList("text-" + GearCatalog.GetRarityClass(eqDef.Rarity));
                    card.Add(lblItem);
                }
                else
                {
                    var glyph = new Label(s.glyph);
                    glyph.AddToClassList("slot-glyph");
                    card.Add(glyph);

                    var empty = new Label("Empty");
                    empty.AddToClassList("slot-empty-text");
                    card.Add(empty);
                }

                string captured = s.key;
                card.RegisterCallback<ClickEvent>(_ =>
                {
                    GameEvents.RaiseUiClick();
                    _selectedSlot = captured;
                    RefreshAll();
                });

                container.Add(card);
            }
        }

        private void BuildOwnedForSelectedSlot(GameState state)
        {
            if (_ownedList == null) return;
            _ownedList.Clear();

            GearSlot targetEnum = _selectedSlot switch
            {
                GameState.SlotWeapon => GearSlot.Weapon,
                GameState.SlotWoodTool => GearSlot.WoodTool,
                GameState.SlotMiningTool => GearSlot.MiningTool,
                GameState.SlotHead => GearSlot.Head,
                GameState.SlotShoulders => GearSlot.Shoulders,
                GameState.SlotChest => GearSlot.Chest,
                GameState.SlotHands => GearSlot.Hands,
                GameState.SlotLegs => GearSlot.Legs,
                GameState.SlotFeet => GearSlot.Feet,
                GameState.SlotBackpack => GearSlot.Backpack,
                GameState.SlotLantern => GearSlot.Lantern,
                GameState.SlotRing1 => GearSlot.Ring,
                GameState.SlotRing2 => GearSlot.Ring,
                _ => GearSlot.Necklace
            };

            if (_ownedHeader != null)
                _ownedHeader.text = $"{_selectedSlot.ToUpperInvariant()} SLOT — CRAFTED GEAR";

            string currentInSlot = state.GetEquippedGearIdInSlot(_selectedSlot);
            int found = 0;

            foreach (var g in GearCatalog.AllGear)
            {
                if (g.Slot != targetEnum || !state.IsGearCrafted(g.Id)) continue;
                found++;

                var row = new VisualElement();
                row.AddToClassList("owned-row");
                row.AddToClassList(GearCatalog.GetRarityClass(g.Rarity));

                var left = new VisualElement();
                left.AddToClassList("owned-info");

                var nm = new Label(g.DisplayName);
                nm.AddToClassList("owned-name");
                nm.AddToClassList("text-" + GearCatalog.GetRarityClass(g.Rarity));
                left.Add(nm);

                var bn = new Label(g.BonusSummary);
                bn.AddToClassList("owned-bonus");
                left.Add(bn);
                row.Add(left);

                bool isEquippedHere = currentInSlot == g.Id;
                var btn = new Button(() =>
                {
                    GameEvents.RaiseUiClick();
                    if (isEquippedHere) state.UnequipSlot(_selectedSlot);
                    else state.EquipGear(g.Id);
                    RefreshAll();
                })
                {
                    text = isEquippedHere ? "Unequip" : "Equip"
                };
                btn.AddToClassList("owned-btn");
                row.Add(btn);

                _ownedList.Add(row);
            }

            if (found == 0)
            {
                var hint = new Label("None crafted yet — craft gear at the Work Table, Armor Forge, or Jeweler's Bench!");
                hint.AddToClassList("owned-bonus");
                _ownedList.Add(hint);
            }
        }

        private void BuildStatsSheet(GameState state)
        {
            if (_statsSheet == null) return;
            _statsSheet.Clear();

            AddStat("Max Health", BigNum.Format(StatCalculator.GetMaxHealth(state)));
            int activeTier = state.GetCurrentHerdTierIndex();
            float drPct = StatCalculator.GetDamageReductionFraction(state, activeTier) * 100f;
            AddStat("Armor / Defense", $"{BigNum.Format(StatCalculator.GetTotalDefense(state))} ({drPct:0.0}% DR vs T{activeTier})");
            AddStat("Base Punch Damage", BigNum.Format(StatCalculator.GetBaseDamage(state)));
            AddStat("Damage vs Boars", BigNum.Format(StatCalculator.GetDamageAgainst(state, TargetKind.Boar, out _)));
            AddStat("Damage vs Trees", BigNum.Format(StatCalculator.GetDamageAgainst(state, TargetKind.Tree, out _)));
            AddStat("Damage vs Rocks", BigNum.Format(StatCalculator.GetDamageAgainst(state, TargetKind.Stone, out _)));
            AddStat("Cleave Targets / Reach", $"{StatCalculator.GetMaxCleaveTargets(state)} ({StatCalculator.GetCleaveReachRadius(state):0.0}m)");
            AddStat("Overkill Cascade Splash", $"{Mathf.RoundToInt(StatCalculator.GetOverkillSplashFraction(state) * 100f)}%");
            AddStat("Swing Speed", $"{1f / Mathf.Max(0.05f, StatCalculator.GetSwingCooldown(state)):0.0} / sec");
            AddStat("Crit Chance / Mult", $"{Mathf.RoundToInt(StatCalculator.GetCritChance(state) * 100f)}% / {StatCalculator.GetCritMultiplier(state):0.00}x");
            AddStat("Double-Strike Proc", $"{Mathf.RoundToInt(StatCalculator.GetDoubleStrikeChance(state) * 100f)}%");
            AddStat("Max Stamina", $"{Mathf.RoundToInt(StatCalculator.GetMaxStamina(state))} (Cost {StatCalculator.GetPunchStaminaCost(state):0.00})");
            AddStat("Move Speed", $"{StatCalculator.GetMoveSpeed(state):0.0} m/s");
            AddStat("Carry Capacity", $"{StatCalculator.GetMaxCarryCapacity(state):N0} ({(state.HasEquippedBackpack ? "Backpack Warp" : "In Arms")})");
            AddStat("Scoop / Auto-Magnet", $"{StatCalculator.GetScoopRadius(state):0.0}m / {StatCalculator.GetAutoMagnetRadius(state):0.0}m");
            AddStat("Meat / Wood / Stone Yield", $"x{BigNum.Format(StatCalculator.GetTotalYieldMultiplier(state, TargetKind.Boar))} / x{BigNum.Format(StatCalculator.GetTotalYieldMultiplier(state, TargetKind.Tree))} / x{BigNum.Format(StatCalculator.GetTotalYieldMultiplier(state, TargetKind.Stone))}");
            AddStat("Golden Boar / Tree / Rock", $"{Mathf.RoundToInt(StatCalculator.GetGoldenBoarChance(state) * 100f)}% / {Mathf.RoundToInt(StatCalculator.GetGoldenTreeChance(state) * 100f)}% / {Mathf.RoundToInt(StatCalculator.GetGoldenRockChance(state) * 100f)}%");
            AddStat("Boar XP Per Kill", $"{BigNum.Format(StatCalculator.GetBoarXp(state))} XP");
            string lanternId = state.GetEquippedGearIdInSlot(GameState.SlotLantern);
            var lanternDef = !string.IsNullOrEmpty(lanternId) ? GearCatalog.GetGear(lanternId) : null;
            bool torchEq = state.GetEquippedGearIdInSlot(GameState.SlotWeapon) == GearCatalog.FrontierTorch;
            string lightStr = lanternDef != null
                ? $"{lanternDef.DisplayName} ({lanternDef.LightRadius:0}m Hip)"
                : (torchEq ? "Frontier Torch (18m Held)" : "None (Craft Torch/Lantern at Work Table)");
            AddStat("Night Illumination", lightStr);
            AddStat("World Boss Blessings", $"{state.DefeatedWorldBossCount} / {WorldBossCatalog.AllBosses.Length} Slain");
        }

        private void AddStat(string k, string v)
        {
            var row = new VisualElement();
            row.AddToClassList("stat-row");
            var lk = new Label(k); lk.AddToClassList("stat-key");
            var lv = new Label(v); lv.AddToClassList("stat-val");
            row.Add(lk);
            row.Add(lv);
            _statsSheet.Add(row);
        }
    }
}
