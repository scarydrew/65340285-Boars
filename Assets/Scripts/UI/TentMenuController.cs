using Incremental.Core;
using Incremental.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Controls the Starter Camp Tent menu (Camp Upgrades & Buildings ONLY).
    /// Character Upgrades & Class Ability Trees live exclusively in the [U] Character Menu!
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
        private Button _resetBtn;
        private VisualElement _listContainer;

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
            GameEvents.OnCampUpgraded += HandleUpgradeChange;
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);

            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
            GameEvents.OnResourceChanged -= HandleAnyUpdate;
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

            if (_resetBtn != null)
                _resetBtn.clicked += OnResetClicked;

            SyncVisibility();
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
                _resSummary.text = $"Meat: {BigNum.Format(state.Meat)}  ·  Wood: {BigNum.Format(state.Wood)}  ·  Stone: {BigNum.Format(state.Stone)}";

            if (_statsLine != null)
            {
                int carry = StatCalculator.GetMaxCarryCapacity(state);
                float scoop = StatCalculator.GetScoopRadius(state);
                float mag = StatCalculator.GetAutoMagnetRadius(state);
                string scoopTxt = scoop > 0.1f ? $"{scoop:0.#}m" : "Off";
                string magTxt = mag > 0.1f ? $"{mag:0.#}m" : "Off";
                string bulkTxt = StatCalculator.HasBulkDepositUnlocked(state) ? "Unlocked" : "Locked";
                string recallTxt = StatCalculator.HasCampRecallUnlocked(state) ? $"{StatCalculator.GetCampRecallCooldown(state):0}s CD" : "Locked";
                _statsLine.text = $"Herd Tier {state.GetCurrentHerdTierIndex()}/5  ·  Carry: {carry:N0}  ·  Scoop: {scoopTxt}  ·  Magnet: {magTxt}  ·  Bulk: {bulkTxt}  ·  [H]: {recallTxt}";
            }

            _listContainer.Clear();
            BuildCampCards(state);
        }

        private void BuildCampCards(GameState state)
        {
            foreach (var def in UpgradeCatalog.CampUpgrades)
            {
                int rank = state.GetCampUpgradeRank(def.Id);
                bool maxed = rank >= def.MaxRank;
                int requiredTier = 1;
                bool tierLocked = !maxed && state.IsCampUpgradeTierLocked(def, out requiredTier);
                bool prereqMet = string.IsNullOrEmpty(def.PrerequisiteId) ||
                                 state.GetCampUpgradeRank(def.PrerequisiteId) >= def.PrerequisiteRank;
                var cost = def.GetCostForRank(rank);
                bool affordable = !maxed && !tierLocked && prereqMet && state.CanAfford(cost);

                var card = new VisualElement();
                card.AddToClassList("upgrade-card");
                if (maxed) card.AddToClassList("upgrade-card-owned");

                var info = new VisualElement();
                info.AddToClassList("card-info");

                var titleRow = new VisualElement();
                titleRow.AddToClassList("card-title-row");
                var title = new Label(def.DisplayName);
                title.AddToClassList("card-title");

                string rankText = def.MaxRank > 1
                    ? (maxed ? $"MAX (Lv {rank}/{def.MaxRank})"
                        : (tierLocked ? $"Lv {rank}/{def.MaxRank} · NEEDS HERD T{requiredTier}"
                            : (rank > 0 ? $"Lv {rank} / {def.MaxRank}" : (prereqMet ? $"Lv 0 / {def.MaxRank}" : "LOCKED"))))
                    : (maxed ? "BUILT" : (prereqMet ? "READY TO BUILD" : "LOCKED"));
                var badge = new Label(rankText);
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

                string prereqLabel = UpgradeCatalog.GetCampUpgrade(def.PrerequisiteId)?.DisplayName ?? "Prerequisite";
                string costText = maxed
                    ? "MAXED"
                    : (tierLocked
                        ? $"Reach Herd Evolution Tier {requiredTier}"
                        : (!prereqMet
                            ? (def.PrerequisiteRank > 1 ? $"Requires {prereqLabel} Lv {def.PrerequisiteRank}" : $"Requires {prereqLabel}")
                            : cost.FormatShort()));

                var costLbl = new Label(costText);
                costLbl.AddToClassList("card-cost");

                string capturedId = def.Id;
                var buyBtn = new Button(() =>
                {
                    if (state.TryBuyCampUpgrade(capturedId))
                        RebuildList();
                });
                buyBtn.text = maxed ? "Maxed" : (tierLocked ? $"Tier {requiredTier} Req" : (rank == 0 ? "Build" : "Upgrade"));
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
