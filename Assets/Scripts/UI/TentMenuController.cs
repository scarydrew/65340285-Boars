using Incremental.Core;
using Incremental.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Controls the Starter Camp Tent menu (Character Upgrades & Camp Upgrades tabs).
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class TentMenuController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }
        public bool IsOpen { get; private set; }

        private VisualElement _backdrop;
        private Label _resSummary;
        private Label _statsLine;
        private Button _closeBtn;
        private Button _tabChar;
        private Button _tabCamp;
        private Button _resetBtn;
        private VisualElement _listContainer;

        private bool _showingCampTab;
        private bool _confirmResetPending;

        private void Awake()
        {
            _panelRenderer = GetComponent<PanelRenderer>();
        }

        private void OnEnable()
        {
            _panelRenderer.RegisterUIReloadCallback(OnUIReload);
            GameEvents.OnMenuStateChanged += HandleMenuStateChanged;
            GameEvents.OnResourceChanged += HandleAnyUpdate;
            GameEvents.OnCharacterUpgraded += HandleUpgradeChange;
            GameEvents.OnCampUpgraded += HandleUpgradeChange;
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);

            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
            GameEvents.OnResourceChanged -= HandleAnyUpdate;
            GameEvents.OnCharacterUpgraded -= HandleUpgradeChange;
            GameEvents.OnCampUpgraded -= HandleUpgradeChange;
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null)
                return;

            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _backdrop = Root.Q<VisualElement>("tent-backdrop");
            _resSummary = Root.Q<Label>("tent-res-summary");
            _statsLine = Root.Q<Label>("tent-stats-line");
            _closeBtn = Root.Q<Button>("btn-close-tent");
            _tabChar = Root.Q<Button>("tab-character");
            _tabCamp = Root.Q<Button>("tab-camp");
            _resetBtn = Root.Q<Button>("btn-reset-save");
            _listContainer = Root.Q<VisualElement>("upgrade-list");

            if (_closeBtn != null)
            {
                _closeBtn.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
                };
            }

            if (_tabChar != null)
            {
                _tabChar.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    SelectTab(campTab: false);
                };
            }

            if (_tabCamp != null)
            {
                _tabCamp.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    SelectTab(campTab: true);
                };
            }

            if (_resetBtn != null)
            {
                _resetBtn.clicked += OnResetClicked;
            }

            SyncVisibility();
        }

        public void SelectTab(bool campTab)
        {
            _showingCampTab = campTab;
            if (_tabChar != null) _tabChar.EnableInClassList("tab-selected", !campTab);
            if (_tabCamp != null) _tabCamp.EnableInClassList("tab-selected", campTab);
            RebuildList();
        }

        private void HandleMenuStateChanged(ActiveMenu menu)
        {
            IsOpen = menu == ActiveMenu.Tent;
            _confirmResetPending = false;
            if (_resetBtn != null) _resetBtn.text = "Reset Progress";
            SyncVisibility();
            if (IsOpen)
                RebuildList();
        }

        private void HandleAnyUpdate(ResourceType _, double __, double ___)
        {
            if (IsOpen) RebuildList();
        }

        private void HandleUpgradeChange(string _)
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
            if (state == null || _listContainer == null) return;

            if (_resSummary != null)
                _resSummary.text = $"Meat: {BigNum.Format(state.Meat)}  ·  Wood: {BigNum.Format(state.Wood)}  ·  Stone: {BigNum.Format(state.Stone)}  ·  Lv {state.Level}";

            if (_statsLine != null)
            {
                double baseDmg = StatCalculator.GetBaseDamage(state);
                float maxStam = StatCalculator.GetMaxStamina(state);
                int carry = StatCalculator.GetMaxCarryCapacity(state);
                float scoop = StatCalculator.GetScoopRadius(state);
                int cleave = StatCalculator.GetMaxCleaveTargets(state);
                string scoopTxt = scoop > 0.1f ? $"{scoop:0.#}m" : "Off";
                _statsLine.text = $"Dmg: {BigNum.Format(baseDmg)}  ·  Carry: {carry}  ·  Scoop: {scoopTxt}  ·  Cleave: {cleave}  ·  Stamina: {maxStam:0}";
            }

            _listContainer.Clear();

            if (!_showingCampTab)
                BuildCharacterCards(state);
            else
                BuildCampCards(state);
        }

        private void BuildCharacterCards(GameState state)
        {
            foreach (var def in UpgradeCatalog.CharacterUpgrades)
            {
                int rank = state.GetCharacterUpgradeRank(def.Id);
                bool maxed = rank >= def.MaxRank;
                var cost = def.GetCostForRank(rank);
                bool affordable = !maxed && state.CanAfford(cost);

                var card = new VisualElement();
                card.AddToClassList("upgrade-card");
                if (maxed) card.AddToClassList("upgrade-card-owned");

                var info = new VisualElement();
                info.AddToClassList("card-info");

                var titleRow = new VisualElement();
                titleRow.AddToClassList("card-title-row");
                var title = new Label(def.DisplayName);
                title.AddToClassList("card-title");
                var rankBadge = new Label($"Rank {rank} / {def.MaxRank}");
                rankBadge.AddToClassList("card-rank");
                titleRow.Add(title);
                titleRow.Add(rankBadge);

                var desc = new Label(def.Description);
                desc.AddToClassList("card-desc");
                var eff = new Label(def.EffectFormat);
                eff.AddToClassList("card-effect");

                info.Add(titleRow);
                info.Add(desc);
                info.Add(eff);

                var action = new VisualElement();
                action.AddToClassList("card-action");

                var costLbl = new Label(maxed ? "MAXED" : cost.FormatShort());
                costLbl.AddToClassList("card-cost");

                string capturedId = def.Id;
                var buyBtn = new Button(() =>
                {
                    if (state.TryBuyCharacterUpgrade(capturedId))
                        RebuildList();
                });
                buyBtn.text = maxed ? "Maxed" : "Upgrade";
                buyBtn.AddToClassList("buy-btn");
                if (!affordable)
                {
                    buyBtn.AddToClassList("buy-btn-disabled");
                    buyBtn.SetEnabled(false);
                }

                action.Add(costLbl);
                action.Add(buyBtn);

                card.Add(info);
                card.Add(action);
                _listContainer.Add(card);
            }
        }

        private void BuildCampCards(GameState state)
        {
            foreach (var def in UpgradeCatalog.CampUpgrades)
            {
                bool unlocked = state.IsCampUpgradeUnlocked(def.Id);
                bool prereqMet = string.IsNullOrEmpty(def.PrerequisiteId) ||
                                 state.IsCampUpgradeUnlocked(def.PrerequisiteId);
                bool affordable = !unlocked && prereqMet && state.CanAfford(def.Cost);

                var card = new VisualElement();
                card.AddToClassList("upgrade-card");
                if (unlocked) card.AddToClassList("upgrade-card-owned");

                var info = new VisualElement();
                info.AddToClassList("card-info");

                var titleRow = new VisualElement();
                titleRow.AddToClassList("card-title-row");
                var title = new Label(def.DisplayName);
                title.AddToClassList("card-title");
                var badge = new Label(unlocked ? "BUILT" : (prereqMet ? "READY TO BUILD" : "LOCKED"));
                badge.AddToClassList("card-rank");
                titleRow.Add(title);
                titleRow.Add(badge);

                var desc = new Label(def.Description);
                desc.AddToClassList("card-desc");
                var benefit = new Label(def.BenefitText);
                benefit.AddToClassList("card-effect");

                info.Add(titleRow);
                info.Add(desc);
                info.Add(benefit);

                var action = new VisualElement();
                action.AddToClassList("card-action");

                string costText = unlocked
                    ? "Built in Camp"
                    : (!prereqMet ? $"Requires {UpgradeCatalog.GetCampUpgrade(def.PrerequisiteId)?.DisplayName}" : def.Cost.FormatShort());

                var costLbl = new Label(costText);
                costLbl.AddToClassList("card-cost");

                string capturedId = def.Id;
                var buyBtn = new Button(() =>
                {
                    if (state.TryBuyCampUpgrade(capturedId))
                        RebuildList();
                });
                buyBtn.text = unlocked ? "Built" : "Build";
                buyBtn.AddToClassList("buy-btn");
                if (!affordable)
                {
                    buyBtn.AddToClassList("buy-btn-disabled");
                    buyBtn.SetEnabled(false);
                }

                action.Add(costLbl);
                action.Add(buyBtn);

                card.Add(info);
                card.Add(action);
                _listContainer.Add(card);
            }
        }

        private void OnResetClicked()
        {
            GameEvents.RaiseUiClick();
            if (!_confirmResetPending)
            {
                _confirmResetPending = true;
                if (_resetBtn != null) _resetBtn.text = "Click Again to Confirm Reset";
                return;
            }

            _confirmResetPending = false;
            if (_resetBtn != null) _resetBtn.text = "Reset Progress";
            GameState.Instance?.ResetProgress();
            Incremental.Player.PlayerVitals.Instance?.RefillFull();
            Incremental.Player.PlayerCarryInventory.Instance?.ClearAll();
            FindAnyObjectByType<Incremental.World.CampMeatProcessor>()?.ClearAll();
            RebuildList();
        }
    }
}
