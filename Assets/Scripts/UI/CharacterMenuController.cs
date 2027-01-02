using Incremental.Core;
using Incremental.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Accessible anywhere via [U] or [K]:
    /// - Tab 1: Player Upgrades (spend Meat/Wood/Stone anywhere!)
    /// - Tab 2: 4-Class Tier-Gated Ability Talent Trees (1 point per level-up, deeper tiers require 5/10/15 pts in tree!)
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class CharacterMenuController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }
        public bool IsOpen { get; private set; }

        private VisualElement _backdrop;
        private Label _resSummary;
        private Button _tabUpgrades;
        private Button _tabAbilities;
        private VisualElement _abilitySubbar;
        private Label _lblClassInfo;
        private Button _btnRespec;
        private Button _clsVanguard;
        private Button _clsShadowhand;
        private Button _clsArcanist;
        private Button _clsLightkeeper;
        private VisualElement _contentList;

        private bool _showingAbilitiesTab;
        private AbilityClassId _selectedClass = AbilityClassId.Vanguard;

        private void Awake()
        {
            _panelRenderer = GetComponent<PanelRenderer>();
        }

        private void OnEnable()
        {
            _panelRenderer.RegisterUIReloadCallback(OnUIReload);
            GameEvents.OnMenuStateChanged += HandleMenuChanged;
            GameEvents.OnResourceChanged += HandleResourceChanged;
            GameEvents.OnCharacterUpgraded += HandleAnyUpgrade;
            GameEvents.OnAbilityChanged += HandleAnyUpgrade;
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);
            GameEvents.OnMenuStateChanged -= HandleMenuChanged;
            GameEvents.OnResourceChanged -= HandleResourceChanged;
            GameEvents.OnCharacterUpgraded -= HandleAnyUpgrade;
            GameEvents.OnAbilityChanged -= HandleAnyUpgrade;
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null) return;
            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _backdrop = Root.Q<VisualElement>("char-backdrop");
            _resSummary = Root.Q<Label>("char-res-summary");
            _tabUpgrades = Root.Q<Button>("tab-player-upgrades");
            _tabAbilities = Root.Q<Button>("tab-ability-trees");
            _abilitySubbar = Root.Q<VisualElement>("ability-subbar");
            _lblClassInfo = Root.Q<Label>("lbl-class-info");
            _btnRespec = Root.Q<Button>("btn-respec-abilities");
            _clsVanguard = Root.Q<Button>("cls-vanguard");
            _clsShadowhand = Root.Q<Button>("cls-shadowhand");
            _clsArcanist = Root.Q<Button>("cls-arcanist");
            _clsLightkeeper = Root.Q<Button>("cls-lightkeeper");
            _contentList = Root.Q<VisualElement>("char-content-list");

            Root.Q<Button>("btn-close-char")?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
            });

            _tabUpgrades?.RegisterCallback<ClickEvent>(_ => { GameEvents.RaiseUiClick(); SelectMainTab(false); });
            _tabAbilities?.RegisterCallback<ClickEvent>(_ => { GameEvents.RaiseUiClick(); SelectMainTab(true); });

            _clsVanguard?.RegisterCallback<ClickEvent>(_ => SelectClass(AbilityClassId.Vanguard));
            _clsShadowhand?.RegisterCallback<ClickEvent>(_ => SelectClass(AbilityClassId.Shadowhand));
            _clsArcanist?.RegisterCallback<ClickEvent>(_ => SelectClass(AbilityClassId.Arcanist));
            _clsLightkeeper?.RegisterCallback<ClickEvent>(_ => SelectClass(AbilityClassId.Lightkeeper));

            _btnRespec?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                GameState.Instance?.RespecAllAbilities();
                Rebuild();
            });

            SyncVisibility();
        }

        private void SelectMainTab(bool abilities)
        {
            _showingAbilitiesTab = abilities;
            _tabUpgrades?.EnableInClassList("tab-selected", !abilities);
            _tabAbilities?.EnableInClassList("tab-selected", abilities);
            _abilitySubbar?.EnableInClassList("hidden", !abilities);
            Rebuild();
        }

        private void SelectClass(AbilityClassId cls)
        {
            GameEvents.RaiseUiClick();
            _selectedClass = cls;
            Rebuild();
        }

        private void HandleMenuChanged(ActiveMenu menu)
        {
            IsOpen = menu == ActiveMenu.Character;
            SyncVisibility();
            if (IsOpen) Rebuild();
        }

        private void HandleResourceChanged(ResourceType _, double __, double ___) { if (IsOpen) Rebuild(); }
        private void HandleAnyUpgrade(string _) { if (IsOpen) Rebuild(); }

        private void SyncVisibility()
        {
            _backdrop?.EnableInClassList("hidden", !IsOpen);
        }

        private void Rebuild()
        {
            var state = GameState.Instance;
            if (state == null || _contentList == null) return;

            if (_resSummary != null)
                _resSummary.text = $"Meat: {BigNum.Format(state.Meat)}  ·  Wood: {BigNum.Format(state.Wood)}  ·  Stone: {BigNum.Format(state.Stone)}  ·  Lv {state.Level}  ·  Unspent Ability Pts: {state.UnspentAbilityPoints}";

            if (_tabAbilities != null)
                _tabAbilities.text = $"Class Ability Trees ({state.UnspentAbilityPoints} pts)";

            _contentList.Clear();

            if (!_showingAbilitiesTab)
                BuildPlayerUpgradeCards(state);
            else
                BuildAbilityTreeCards(state);
        }

        private void BuildPlayerUpgradeCards(GameState state)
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
                    if (state.TryBuyCharacterUpgrade(capturedId)) Rebuild();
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
                _contentList.Add(card);
            }
        }

        private void BuildAbilityTreeCards(GameState state)
        {
            _clsVanguard?.EnableInClassList("cls-selected", _selectedClass == AbilityClassId.Vanguard);
            _clsShadowhand?.EnableInClassList("cls-selected", _selectedClass == AbilityClassId.Shadowhand);
            _clsArcanist?.EnableInClassList("cls-selected", _selectedClass == AbilityClassId.Arcanist);
            _clsLightkeeper?.EnableInClassList("cls-selected", _selectedClass == AbilityClassId.Lightkeeper);

            int vanPts = state.GetTreePointsSpent(AbilityClassId.Vanguard);
            int shaPts = state.GetTreePointsSpent(AbilityClassId.Shadowhand);
            int arcPts = state.GetTreePointsSpent(AbilityClassId.Arcanist);
            int ligPts = state.GetTreePointsSpent(AbilityClassId.Lightkeeper);

            if (_clsVanguard != null) _clsVanguard.text = $"Warrior ({vanPts})";
            if (_clsShadowhand != null) _clsShadowhand.text = $"Thief ({shaPts})";
            if (_clsArcanist != null) _clsArcanist.text = $"Mage ({arcPts})";
            if (_clsLightkeeper != null) _clsLightkeeper.text = $"Priest ({ligPts})";

            int treePts = state.GetTreePointsSpent(_selectedClass);
            if (_lblClassInfo != null)
                _lblClassInfo.text = $"{AbilityCatalog.GetClassDisplayName(_selectedClass)} · {treePts} pts in tree · {AbilityCatalog.GetClassTagline(_selectedClass)}";

            var nodes = AbilityCatalog.GetAbilitiesForTree(_selectedClass);
            int lastTier = -1;

            foreach (var ab in nodes)
            {
                if (ab.Tier != lastTier)
                {
                    lastTier = ab.Tier;
                    bool tierUnlocked = treePts >= ab.RequiredTreePts;
                    string tierLblText = ab.Tier == 5
                        ? $"TIER 5 CLASS ULTIMATE [R] — {(tierUnlocked ? "UNLOCKED" : $"REQUIRES {ab.RequiredTreePts} PTS IN THIS TREE ({treePts}/{ab.RequiredTreePts})")}"
                        : (ab.Tier == 4
                            ? $"TIER 4 CAPSTONE — {(tierUnlocked ? "UNLOCKED" : $"REQUIRES {ab.RequiredTreePts} PTS IN THIS TREE ({treePts}/{ab.RequiredTreePts})")}"
                            : $"TIER {ab.Tier} — {(tierUnlocked ? "UNLOCKED" : $"REQUIRES {ab.RequiredTreePts} PTS IN THIS TREE ({treePts}/{ab.RequiredTreePts})")}");
                    var th = new Label(tierLblText);
                    th.AddToClassList("tier-header");
                    _contentList.Add(th);
                }

                int rank = state.GetAbilityRank(ab.Id);
                bool maxed = rank >= ab.MaxRank;
                bool unlocked = treePts >= ab.RequiredTreePts;
                bool canBuy = state.CanUpgradeAbility(ab.Id);

                var card = new VisualElement();
                card.AddToClassList("upgrade-card");
                if (maxed) card.AddToClassList("upgrade-card-owned");
                if (!unlocked) card.AddToClassList("tier-locked-card");

                var info = new VisualElement();
                info.AddToClassList("card-info");

                var titleRow = new VisualElement();
                titleRow.AddToClassList("card-title-row");
                var title = new Label(ab.DisplayName);
                title.AddToClassList("card-title");
                var rankBadge = new Label($"Rank {rank} / {ab.MaxRank}");
                rankBadge.AddToClassList("card-rank");
                titleRow.Add(title);
                titleRow.Add(rankBadge);

                var desc = new Label(ab.Description);
                desc.AddToClassList("card-desc");
                var eff = new Label(ab.EffectPerRank);
                eff.AddToClassList("card-effect");
                info.Add(titleRow);
                info.Add(desc);
                info.Add(eff);

                var action = new VisualElement();
                action.AddToClassList("card-action");
                string costStr = maxed ? "MAXED" : (!unlocked ? $"Need {ab.RequiredTreePts} tree pts" : "1 Ability Point");
                var costLbl = new Label(costStr);
                costLbl.AddToClassList("card-cost");

                string capturedId = ab.Id;
                var buyBtn = new Button(() =>
                {
                    if (state.TryBuyAbility(capturedId)) Rebuild();
                });
                buyBtn.text = maxed ? "Maxed" : (!unlocked ? "Locked" : "Learn (+1)");
                buyBtn.AddToClassList("buy-btn");
                if (!canBuy)
                {
                    buyBtn.AddToClassList("buy-btn-disabled");
                    buyBtn.SetEnabled(false);
                }

                action.Add(costLbl);
                action.Add(buyBtn);
                card.Add(info);
                card.Add(action);
                _contentList.Add(card);
            }
        }
    }
}
