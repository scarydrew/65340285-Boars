using Incremental.Core;
using Incremental.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Controls the Work Table crafting & gear equipping screen (Stone Axe, Stone Pickaxe, Boar-Bone Club).
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class WorkTableMenuController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }
        public bool IsOpen { get; private set; }

        private VisualElement _backdrop;
        private Label _resSummary;
        private Button _closeBtn;
        private VisualElement _gearList;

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
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);

            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
            GameEvents.OnResourceChanged -= HandleResourceChanged;
            GameEvents.OnItemCrafted -= HandleGearUpdated;
            GameEvents.OnToolEquipped -= HandleGearUpdated;
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null)
                return;

            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _backdrop = Root.Q<VisualElement>("worktable-backdrop");
            _resSummary = Root.Q<Label>("wt-res-summary");
            _closeBtn = Root.Q<Button>("btn-close-wt");
            _gearList = Root.Q<VisualElement>("gear-list");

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
            IsOpen = menu == ActiveMenu.WorkTable;
            SyncVisibility();
            if (IsOpen) RebuildList();
        }

        private void HandleResourceChanged(ResourceType _, double __, double ___)
        {
            if (IsOpen) RebuildList();
        }

        private void HandleGearUpdated(string _)
        {
            if (IsOpen) RebuildList();
        }

        private void SyncVisibility()
        {
            if (_backdrop != null)
                _backdrop.EnableInClassList("hidden", !IsOpen);
        }

        private void RebuildList()
        {
            var state = GameState.Instance;
            if (state == null || _gearList == null) return;

            if (_resSummary != null)
                _resSummary.text = $"Meat: {BigNum.Format(state.Meat)}  ·  Wood: {BigNum.Format(state.Wood)}  ·  Stone: {BigNum.Format(state.Stone)}";

            _gearList.Clear();

            foreach (var gear in GearCatalog.AllGear)
            {
                bool crafted = state.IsGearCrafted(gear.Id);
                bool equipped = state.EquippedGearId == gear.Id;
                bool affordable = !crafted && state.CanAfford(gear.CraftCost);

                var card = new VisualElement();
                card.AddToClassList("upgrade-card");
                if (crafted) card.AddToClassList("upgrade-card-owned");

                var info = new VisualElement();
                info.AddToClassList("card-info");

                var titleRow = new VisualElement();
                titleRow.AddToClassList("card-title-row");
                var title = new Label(gear.DisplayName);
                title.AddToClassList("card-title");
                var badge = new Label(equipped ? "EQUIPPED" : (crafted ? "CRAFTED" : gear.Slot.ToString().ToUpperInvariant()));
                badge.AddToClassList("card-rank");
                titleRow.Add(title);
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

                var costLbl = new Label(crafted ? "Owned" : gear.CraftCost.FormatShort());
                costLbl.AddToClassList("card-cost");

                string capturedId = gear.Id;
                var btn = new Button(() =>
                {
                    if (!crafted)
                    {
                        if (state.TryCraftGear(capturedId))
                            RebuildList();
                    }
                    else if (!equipped)
                    {
                        GameEvents.RaiseUiClick();
                        state.EquipGear(capturedId);
                        RebuildList();
                    }
                });

                btn.text = equipped ? "Equipped" : (crafted ? "Equip" : "Craft");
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
