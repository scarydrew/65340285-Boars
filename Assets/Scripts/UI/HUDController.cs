using System.Collections;
using System.Collections.Generic;
using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using Incremental.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Drives the Style #10 Ultra-Minimal Edge Rail HUD via Unity 6000.7 PanelRenderer:
    /// - Floating resource icons & counters
    /// - Zero-chrome scrolling Compass with live ★ Starter Camp beacon & distance
    /// - Finite 65,340,285 Boars countdown
    /// - Stamina bar, unspent Ability Points badge, paperdoll tool hotbar, and [H] Camp Recall chip
    /// - Unified IN HANDS carry indicator, contextual [E] prompt, and full-width bottom XP rail.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class HUDController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }

        private VisualElement _hudRoot;
        private VisualElement _floatingLayer;
        private VisualElement _damageVignette;
        private VisualElement _levelupFlash;
        private VisualElement _levelupBanner;
        private Label _levelupTitle;
        private VisualElement _collapseBanner;
        private Label _collapseSub;
        private VisualElement _evoModalBackdrop;
        private Label _evoModalKicker;
        private Label _evoModalTitle;
        private Label _evoModalMult;
        private Label _evoModalDesc;
        private Button _btnEvoOk;
        private readonly Queue<(int tierIndex, string tierName, long creditPerKill)> _pendingEvolutions =
            new Queue<(int, string, long)>();
        private bool _showingEvoModal;
        private VisualElement _bossRewardModalBackdrop;
        private Label _bossRewKicker;
        private Label _bossRewBossName;
        private Label _bossRewTitle;
        private Label _bossRewSummary;
        private Button _btnBossRewOk;
        private readonly Queue<(string bossId, string bossName, string rewardSummary)> _pendingBossRewards =
            new Queue<(string, string, string)>();
        private bool _showingBossRewardModal;
        private VisualElement _crosshair;

        // Final Boss Siege & Grand Victory Screen elements
        private VisualElement _bossSiegeBanner;
        private Label _bossSiegeText;
        private VisualElement _bossHpWrap;
        private Label _bossHpName;
        private Label _bossHpSub;
        private VisualElement _bossHpFill;
        private Label _bossHpNums;
        private VisualElement _splitHordeBanner;
        private Label _splitHordeText;
        private VisualElement _siegeModalBackdrop;
        private Label _siegeModalTitle;
        private Button _btnSiegeOk;
        private VisualElement _victoryModalBackdrop;
        private Label _vicStatTime;
        private Label _vicStatLevel;
        private Label _vicStatGear;
        private Label _vicStatGather;
        private Label _vicStatRes;
        private Button _btnVictoryContinue;
        private Button _btnVictoryMenu;

        private bool _bossActive;
        private int _bossPhase = 1;
        private string _bossPhaseLabel = "PHASE I · CAMP SIEGE";
        private string _bossName = FinalBossBoar.BossDisplayName;
        private double _bossCurHp;
        private double _bossMaxHp = BoarEvolution.FinalBossBoarHp;
        private Vector3 _bossWorldPos;
        private bool _splitHordeActive;
        private int _splitHordeRemaining;
        private bool _worldBossHudActive;
        private string _worldBossName;
        private string _worldBossSub;
        private int _worldBossTier;
        private double _worldBossCurHp;
        private double _worldBossMaxHp = 1.0;

        private VisualElement _pillMeat;
        private VisualElement _pillWood;
        private VisualElement _pillStone;
        private Label _valMeat;
        private Label _valWood;
        private Label _valStone;
        private Label _valBoars;
        private Label _valBoarsPct;

        // Compass elements
        private readonly (Label lbl, float deg)[] _compassMarks = new (Label, float)[8];
        private Label _cmpCampPin;
        private Label _cmpCampMeta;
        private Label _cmpBoarPin;
        private Label _cmpBoarMeta;
        private Label _cmpBossPin;
        private Label _cmpBossMeta;
        private Label _cmpDeathPin;
        private Label _cmpDeathMeta;
        private int _lastQuestBossDistInt = int.MinValue;
        private string _lastQuestBossCard;
        private int _lastQuestBossTier = -1;
        private bool _boarTrackActive;
        private Vector3 _boarTrackWorldPos;
        private float _boarTrackDist;
        private bool _deathLootActive;
        private Vector3 _deathLootWorldPos;
        private int _deathLootCount;
        private const float CompassWidthPx = 340f;
        private const float CompassFovDeg = 160f;

        private VisualElement _interactPrompt;
        private Label _interactText;
        private VisualElement _onboardingHintToast;
        private Label _onboardingHintKicker;
        private Label _onboardingHintBody;
        private Label _controlsWhisper;
        private string _activeOnboardingHintKey;
        private Coroutine _onboardingHintRoutine;

        private VisualElement _achToast;
        private Label _achToastGlyph;
        private Label _achToastTitle;
        private Label _achToastDesc;
        private readonly Queue<(string id, string title, string desc)> _pendingAchievements =
            new Queue<(string, string, string)>();
        private Coroutine _achToastRoutine;

        private VisualElement _healthFill;
        private Label _healthValue;
        private VisualElement _staminaFill;
        private Label _staminaValue;
        private Label _staminaStatus;

        private Label _levelLabel;
        private Label _apBadge;
        private Label _xpValue;
        private VisualElement _xpFill;

        private VisualElement _slotFists;
        private VisualElement _slotAxe;
        private VisualElement _slotPickaxe;
        private VisualElement _slotClub;
        private Label _slotAxeName;
        private Label _slotPickaxeName;
        private Label _slotClubName;

        private VisualElement _ultChip;
        private Label _ultLabel;
        private VisualElement _recallChip;
        private Label _recallLabel;
        private VisualElement _trackerChip;
        private Label _trackerLabel;
        private VisualElement _recallCastBar;
        private VisualElement _recallCastFill;
        private Label _recallCastText;

        private VisualElement _carryPill;
        private Label _carryTitle;
        private Label _carryHint;
        private VisualElement _processorPill;
        private Label _processorText;
        private VisualElement _procFill;

        private float _displayedXpRatio;
        private float _targetXpRatio;
        private float _displayedHealthRatio = 1f;
        private float _targetHealthRatio = 1f;
        private float _damageVignetteFlash;
        private float _displayedStaminaRatio = 1f;
        private float _targetStaminaRatio = 1f;
        private bool _isResting;
        private ActiveMenu _currentMenu = ActiveMenu.Title;
        private Coroutine _levelUpRoutine;
        private Coroutine _collapseBannerRoutine;

        private sealed class FloatingEntry
        {
            public Label Label;
            public Vector3 WorldPos;
            public float Age;
            public float Duration;
            public float RiseSpeed;
            public bool IsLarge;
        }

        private const int MaxActivePopups = 40;
        private readonly List<FloatingEntry> _activePopups = new List<FloatingEntry>(MaxActivePopups);
        private readonly Stack<FloatingEntry> _popupPool = new Stack<FloatingEntry>(MaxActivePopups);
        private readonly List<string> _carryParts = new List<string>(4);
        private Camera _cam;

        // Dirty-check caches to eliminate per-frame UI Toolkit layout/string churn!
        private float _lastAppliedXpPct = -1f;
        private float _lastAppliedHealthPct = -1f;
        private float _lastAppliedStaminaPct = -1f;
        private float _lastAppliedVignetteAlpha = -1f;
        private readonly float[] _lastCompassMarkPx = new float[8];
        private readonly bool[] _lastCompassMarkVis = new bool[8];
        private float _lastCampPinPx = float.NaN;
        private int _lastCampMetaDistInt = int.MinValue;
        private string _lastCampMetaBearing;
        private bool _lastCampMetaBoss;
        private int _lastBoarTrackDistInt = int.MinValue;
        private string _lastBoarTrackCard;
        private int _lastDeathDistInt = int.MinValue;
        private int _lastDeathCount = -1;
        private string _lastDeathCard;
        private int _lastRecallCdSec = int.MinValue;
        private bool _lastRecallUnlocked;
        private int _lastTrackerCdSec = int.MinValue;
        private bool _lastTrackerUnlocked;
        private bool _lastTrackerGuiding;
        private int _lastSiegeBannerDist = int.MinValue;
        private double _lastBossBarHp = -1.0;
        private double _lastBossBarMaxHp = -1.0;
        private string _lastBossBarName;
        private string _lastBossBarSub;
        private int _lastBossBarPhase = -1;

        private void Awake()
        {
            _panelRenderer = GetComponent<PanelRenderer>();
        }

        private void OnEnable()
        {
            _panelRenderer.RegisterUIReloadCallback(OnUIReload);
            GameEvents.OnResourceChanged += HandleResourceChanged;
            GameEvents.OnXpChanged += HandleXpChanged;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnStaminaChanged += HandleStaminaChanged;
            GameEvents.OnHealthChanged += HandleHealthChanged;
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnPlayerCollapsed += HandlePlayerCollapsed;
            GameEvents.OnDeathLootChanged += HandleDeathLootChanged;
            GameEvents.OnCampfireRestChanged += HandleCampfireRestChanged;
            GameEvents.OnInteractPromptChanged += HandleInteractPrompt;
            GameEvents.OnToolEquipped += HandleToolChanged;
            GameEvents.OnItemCrafted += HandleToolChanged;
            GameEvents.OnEquipmentChanged += HandleEquipmentOrCampChanged;
            GameEvents.OnCampUpgraded += HandleToolChanged;
            GameEvents.OnAbilityChanged += HandleToolChanged;
            GameEvents.OnBoarPopulationChanged += HandleBoarPopulationChanged;
            GameEvents.OnHerdEvolved += HandleHerdEvolved;
            GameEvents.OnMenuStateChanged += HandleMenuStateChanged;
            GameEvents.OnFloatingTextRequested += SpawnFloatingText;
            GameEvents.OnCarryChanged += HandleCarryChanged;
            GameEvents.OnProcessorChanged += HandleProcessorChanged;
            GameEvents.OnCampRecallCastChanged += HandleRecallCastChanged;
            GameEvents.OnBoarTrackerChanged += HandleBoarTrackerChanged;
            GameEvents.OnSettingsChanged += SyncSettingsVisibility;
            GameEvents.OnBossSiegeTriggered += HandleBossSiegeTriggered;
            GameEvents.OnBossStatusChanged += HandleBossStatusChanged;
            GameEvents.OnBossPhaseChanged += HandleBossPhaseChanged;
            GameEvents.OnSplitHordeChanged += HandleSplitHordeChanged;
            GameEvents.OnWorldBossHudChanged += HandleWorldBossHudChanged;
            GameEvents.OnWorldBossDefeated += HandleWorldBossDefeated;
            GameEvents.OnUltimateStateChanged += HandleUltimateStateChanged;
            GameEvents.OnGrieferBossDefeated += HandleGrieferBossDefeated;
            GameEvents.OnVictoryAchieved += HandleVictoryAchieved;
            GameEvents.OnOnboardingHintRequested += HandleOnboardingHintRequested;
            GameEvents.OnOnboardingHintDismissed += HandleOnboardingHintDismissed;
            GameEvents.OnBoarLoadedInProcessor += HandleBoarLoadedDismissHint;
            GameEvents.OnResourceDeposited += HandleResourceDepositedDismissHint;
            GameEvents.OnAchievementUnlocked += HandleAchievementUnlocked;
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);

            GameEvents.OnResourceChanged -= HandleResourceChanged;
            GameEvents.OnXpChanged -= HandleXpChanged;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnStaminaChanged -= HandleStaminaChanged;
            GameEvents.OnHealthChanged -= HandleHealthChanged;
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnPlayerCollapsed -= HandlePlayerCollapsed;
            GameEvents.OnDeathLootChanged -= HandleDeathLootChanged;
            GameEvents.OnCampfireRestChanged -= HandleCampfireRestChanged;
            GameEvents.OnInteractPromptChanged -= HandleInteractPrompt;
            GameEvents.OnToolEquipped -= HandleToolChanged;
            GameEvents.OnItemCrafted -= HandleToolChanged;
            GameEvents.OnEquipmentChanged -= HandleEquipmentOrCampChanged;
            GameEvents.OnCampUpgraded -= HandleToolChanged;
            GameEvents.OnAbilityChanged -= HandleToolChanged;
            GameEvents.OnBoarPopulationChanged -= HandleBoarPopulationChanged;
            GameEvents.OnHerdEvolved -= HandleHerdEvolved;
            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
            GameEvents.OnFloatingTextRequested -= SpawnFloatingText;
            GameEvents.OnCarryChanged -= HandleCarryChanged;
            GameEvents.OnProcessorChanged -= HandleProcessorChanged;
            GameEvents.OnCampRecallCastChanged -= HandleRecallCastChanged;
            GameEvents.OnBoarTrackerChanged -= HandleBoarTrackerChanged;
            GameEvents.OnSettingsChanged -= SyncSettingsVisibility;
            GameEvents.OnBossSiegeTriggered -= HandleBossSiegeTriggered;
            GameEvents.OnBossStatusChanged -= HandleBossStatusChanged;
            GameEvents.OnBossPhaseChanged -= HandleBossPhaseChanged;
            GameEvents.OnSplitHordeChanged -= HandleSplitHordeChanged;
            GameEvents.OnWorldBossHudChanged -= HandleWorldBossHudChanged;
            GameEvents.OnWorldBossDefeated -= HandleWorldBossDefeated;
            GameEvents.OnUltimateStateChanged -= HandleUltimateStateChanged;
            GameEvents.OnGrieferBossDefeated -= HandleGrieferBossDefeated;
            GameEvents.OnVictoryAchieved -= HandleVictoryAchieved;
            GameEvents.OnOnboardingHintRequested -= HandleOnboardingHintRequested;
            GameEvents.OnOnboardingHintDismissed -= HandleOnboardingHintDismissed;
            GameEvents.OnBoarLoadedInProcessor -= HandleBoarLoadedDismissHint;
            GameEvents.OnResourceDeposited -= HandleResourceDepositedDismissHint;
            GameEvents.OnAchievementUnlocked -= HandleAchievementUnlocked;
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null)
                return;

            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _hudRoot = Root.Q<VisualElement>("hud-root");
            _floatingLayer = Root.Q<VisualElement>("floating-layer");
            _damageVignette = Root.Q<VisualElement>("damage-vignette");
            _levelupFlash = Root.Q<VisualElement>("levelup-flash");
            _levelupBanner = Root.Q<VisualElement>("levelup-banner");
            _levelupTitle = Root.Q<Label>("levelup-title");
            _collapseBanner = Root.Q<VisualElement>("collapse-banner");
            _collapseSub = Root.Q<Label>("collapse-sub");
            _evoModalBackdrop = Root.Q<VisualElement>("evo-modal-backdrop");
            _evoModalKicker = Root.Q<Label>("evo-modal-kicker");
            _evoModalTitle = Root.Q<Label>("evo-modal-title");
            _evoModalMult = Root.Q<Label>("evo-modal-mult");
            _evoModalDesc = Root.Q<Label>("evo-modal-desc");
            _btnEvoOk = Root.Q<Button>("btn-evo-ok");
            _btnEvoOk?.RegisterCallback<ClickEvent>(_ => DismissEvolutionModal());

            _bossRewardModalBackdrop = Root.Q<VisualElement>("boss-reward-modal-backdrop");
            _bossRewKicker   = Root.Q<Label>("boss-rew-kicker");
            _bossRewBossName = Root.Q<Label>("boss-rew-bossname");
            _bossRewTitle    = Root.Q<Label>("boss-rew-title");
            _bossRewSummary  = Root.Q<Label>("boss-rew-summary");
            _btnBossRewOk    = Root.Q<Button>("btn-boss-rew-ok");
            _btnBossRewOk?.RegisterCallback<ClickEvent>(_ => DismissBossRewardModal());
            _crosshair = Root.Q<VisualElement>("crosshair");
            _onboardingHintToast = Root.Q<VisualElement>("onboarding-hint-toast");
            _onboardingHintKicker = Root.Q<Label>("onboarding-hint-kicker");
            _onboardingHintBody = Root.Q<Label>("onboarding-hint-body");
            _achToast = Root.Q<VisualElement>("ach-toast");
            _achToastGlyph = Root.Q<Label>("ach-toast-glyph");
            _achToastTitle = Root.Q<Label>("ach-toast-title");
            _achToastDesc = Root.Q<Label>("ach-toast-desc");
            _controlsWhisper = Root.Q<Label>("controls-whisper");
            if (_controlsWhisper != null)
            {
                _controlsWhisper.text = DevToolsController.IsDevToolsAllowed
                    ? "[U] Skills · [I] Inventory · [M] Map · ESC · F1"
                    : "[U] Skills · [I] Inventory · [M] Map · ESC";
            }

            _bossSiegeBanner = Root.Q<VisualElement>("boss-siege-banner");
            _bossSiegeText   = Root.Q<Label>("boss-siege-text");
            _bossHpWrap      = Root.Q<VisualElement>("boss-hp-wrap");
            _bossHpName      = Root.Q<Label>("boss-hp-name");
            _bossHpSub       = Root.Q<Label>("boss-hp-sub");
            _bossHpFill      = Root.Q<VisualElement>("boss-hp-fill");
            _bossHpNums      = Root.Q<Label>("boss-hp-nums");
            _splitHordeBanner = Root.Q<VisualElement>("split-horde-banner");
            _splitHordeText   = Root.Q<Label>("split-horde-text");

            _siegeModalBackdrop = Root.Q<VisualElement>("siege-modal-backdrop");
            _siegeModalTitle    = Root.Q<Label>("siege-modal-title");
            _btnSiegeOk         = Root.Q<Button>("btn-siege-ok");
            _btnSiegeOk?.RegisterCallback<ClickEvent>(_ => DismissSiegeModal());

            _victoryModalBackdrop = Root.Q<VisualElement>("victory-modal-backdrop");
            _vicStatTime          = Root.Q<Label>("vic-stat-time");
            _vicStatLevel         = Root.Q<Label>("vic-stat-level");
            _vicStatGear          = Root.Q<Label>("vic-stat-gear");
            _vicStatGather        = Root.Q<Label>("vic-stat-gather");
            _vicStatRes           = Root.Q<Label>("vic-stat-res");
            _btnVictoryContinue   = Root.Q<Button>("btn-victory-continue");
            _btnVictoryMenu       = Root.Q<Button>("btn-victory-menu");
            _btnVictoryContinue?.RegisterCallback<ClickEvent>(_ => DismissVictoryContinue());
            _btnVictoryMenu?.RegisterCallback<ClickEvent>(_ => ReturnToMainMenuFromVictory());

            _pillMeat = Root.Q<VisualElement>("pill-meat");
            _pillWood = Root.Q<VisualElement>("pill-wood");
            _pillStone = Root.Q<VisualElement>("pill-stone");
            _valMeat = Root.Q<Label>("val-meat");
            _valWood = Root.Q<Label>("val-wood");
            _valStone = Root.Q<Label>("val-stone");
            _valBoars = Root.Q<Label>("val-boars");
            _valBoarsPct = Root.Q<Label>("val-boars-pct");

            _compassMarks[0] = (Root.Q<Label>("cmp-n"), 0f);
            _compassMarks[1] = (Root.Q<Label>("cmp-ne"), 45f);
            _compassMarks[2] = (Root.Q<Label>("cmp-e"), 90f);
            _compassMarks[3] = (Root.Q<Label>("cmp-se"), 135f);
            _compassMarks[4] = (Root.Q<Label>("cmp-s"), 180f);
            _compassMarks[5] = (Root.Q<Label>("cmp-sw"), 225f);
            _compassMarks[6] = (Root.Q<Label>("cmp-w"), 270f);
            _compassMarks[7] = (Root.Q<Label>("cmp-nw"), 315f);
            _cmpCampPin = Root.Q<Label>("cmp-camp-pin");
            _cmpCampMeta = Root.Q<Label>("cmp-camp-meta");
            _cmpBoarPin = Root.Q<Label>("cmp-boar-pin");
            _cmpBoarMeta = Root.Q<Label>("cmp-boar-meta");
            _cmpBossPin = Root.Q<Label>("cmp-boss-pin");
            _cmpBossMeta = Root.Q<Label>("cmp-boss-meta");
            if (_cmpBossPin != null) _cmpBossPin.style.color = new Color(1.0f, 0.36f, 0.24f, 1f);
            if (_cmpBossMeta != null) _cmpBossMeta.style.color = new Color(1.0f, 0.72f, 0.30f, 1f);
            _cmpDeathPin = Root.Q<Label>("cmp-death-pin");
            _cmpDeathMeta = Root.Q<Label>("cmp-death-meta");

            _interactPrompt = Root.Q<VisualElement>("interact-prompt");
            _interactText = Root.Q<Label>("interact-text");

            _healthFill = Root.Q<VisualElement>("health-fill");
            _healthValue = Root.Q<Label>("health-value");
            _staminaFill = Root.Q<VisualElement>("stamina-fill");
            _staminaValue = Root.Q<Label>("stamina-value");
            _staminaStatus = Root.Q<Label>("stamina-status");

            _levelLabel = Root.Q<Label>("level-label");
            _apBadge = Root.Q<Label>("ap-badge");
            _xpValue = Root.Q<Label>("xp-value");
            _xpFill = Root.Q<VisualElement>("xp-fill");

            _slotFists = Root.Q<VisualElement>("slot-fists");
            _slotAxe = Root.Q<VisualElement>("slot-axe");
            _slotPickaxe = Root.Q<VisualElement>("slot-pickaxe");
            _slotClub = Root.Q<VisualElement>("slot-club");
            _slotAxeName = Root.Q<Label>("slot-axe-name");
            _slotPickaxeName = Root.Q<Label>("slot-pickaxe-name");
            _slotClubName = Root.Q<Label>("slot-club-name");

            _ultChip = Root.Q<VisualElement>("ult-chip");
            _ultLabel = Root.Q<Label>("ult-label");
            _recallChip = Root.Q<VisualElement>("recall-chip");
            _recallLabel = Root.Q<Label>("recall-label");
            _trackerChip = Root.Q<VisualElement>("tracker-chip");
            _trackerLabel = Root.Q<Label>("tracker-label");
            _recallCastBar = Root.Q<VisualElement>("recall-cast-bar");
            _recallCastFill = Root.Q<VisualElement>("recall-cast-fill");
            _recallCastText = Root.Q<Label>("recall-cast-text");

            _carryPill = Root.Q<VisualElement>("carry-pill");
            _carryTitle = Root.Q<Label>("carry-title");
            _carryHint = Root.Q<Label>("carry-hint");
            _processorPill = Root.Q<VisualElement>("processor-pill");
            _processorText = Root.Q<Label>("processor-text");
            _procFill = Root.Q<VisualElement>("proc-fill");

            _activePopups.Clear();
            _popupPool.Clear();
            ResetHudDirtyCaches();
            RefreshFromState();
            SyncMenuVisibility();
            SyncSettingsVisibility();
        }

        private void ResetHudDirtyCaches()
        {
            _lastAppliedXpPct = -1f;
            _lastAppliedHealthPct = -1f;
            _lastAppliedStaminaPct = -1f;
            _lastAppliedVignetteAlpha = -1f;
            for (int i = 0; i < _lastCompassMarkPx.Length; i++)
            {
                _lastCompassMarkPx[i] = float.NaN;
                _lastCompassMarkVis[i] = false;
            }
            _lastCampPinPx = float.NaN;
            _lastCampMetaDistInt = int.MinValue;
            _lastCampMetaBearing = null;
            _lastBoarTrackDistInt = int.MinValue;
            _lastBoarTrackCard = null;
            _lastDeathDistInt = int.MinValue;
            _lastDeathCount = -1;
            _lastDeathCard = null;
            _lastRecallCdSec = int.MinValue;
            _lastTrackerCdSec = int.MinValue;
            _lastSiegeBannerDist = int.MinValue;
            _lastBossBarHp = -1.0;
            _lastBossBarMaxHp = -1.0;
            _lastBossBarName = null;
            _lastBossBarSub = null;
            _lastBossBarPhase = -1;
        }

        private int _lastScreenW;
        private int _lastScreenH;
        private Label _fpsCounter;
        private float _fpsSmooth = 60f;
        private float _fpsRefreshTimer;

        private void SyncSettingsVisibility()
        {
            var cmp = Root?.Q<VisualElement>("compass-wrap");
            if (cmp != null)
                cmp.EnableInClassList("hidden", !GameSettings.ShowCompass);

            _fpsCounter = Root?.Q<Label>("fps-counter");
            if (_fpsCounter != null)
                _fpsCounter.EnableInClassList("hidden", !GameSettings.ShowFpsCounter);

            ApplyHudBackdropContrast();
        }

        private void ApplyHudBackdropContrast()
        {
            if (Root == null) return;
            float a = Mathf.Clamp01(GameSettings.HudBackdropOpacity);
            var bg = new Color(0.06f, 0.05f, 0.04f, a * 0.78f);
            var border = new Color(0.84f, 0.70f, 0.34f, a * 0.34f);

            string[] clusters = { "hud-res-cluster", "hud-boar-cluster", "hud-bottom-left", "hud-bottom-right" };
            for (int i = 0; i < clusters.Length; i++)
            {
                var el = Root.Q<VisualElement>(clusters[i]);
                if (el == null) continue;
                el.style.backgroundColor = bg;
                el.style.borderTopColor = border;
                el.style.borderBottomColor = border;
                el.style.borderLeftColor = border;
                el.style.borderRightColor = border;
            }
        }

        private void Update()
        {
            if (Root == null) return;

            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH)
            {
                _lastScreenW = Screen.width;
                _lastScreenH = Screen.height;
                GameSettings.ApplyUiScale();
            }

            float dt = Time.unscaledDeltaTime;
            if (GameSettings.ShowFpsCounter && _fpsCounter != null && dt > 0.0001f)
            {
                _fpsSmooth = Mathf.Lerp(_fpsSmooth, 1f / dt, 0.12f);
                _fpsRefreshTimer += dt;
                if (_fpsRefreshTimer >= 0.25f)
                {
                    _fpsRefreshTimer = 0f;
                    float ms = 1000f / Mathf.Max(1f, _fpsSmooth);
                    _fpsCounter.text = $"{Mathf.RoundToInt(_fpsSmooth)} FPS ({ms:0.0} ms)";
                }
            }
            if (Mathf.Abs(_displayedXpRatio - _targetXpRatio) > 0.0004f)
                _displayedXpRatio = Mathf.Lerp(_displayedXpRatio, _targetXpRatio, Mathf.Clamp01(dt * 9f));
            else
                _displayedXpRatio = _targetXpRatio;

            float xpPct = _displayedXpRatio * 100f;
            if (_xpFill != null && Mathf.Abs(xpPct - _lastAppliedXpPct) > 0.04f)
            {
                _lastAppliedXpPct = xpPct;
                _xpFill.style.width = Length.Percent(xpPct);
            }

            if (Mathf.Abs(_displayedHealthRatio - _targetHealthRatio) > 0.0004f)
                _displayedHealthRatio = Mathf.Lerp(_displayedHealthRatio, _targetHealthRatio, Mathf.Clamp01(dt * 12f));
            else
                _displayedHealthRatio = _targetHealthRatio;

            float hpPct = _displayedHealthRatio * 100f;
            if (_healthFill != null && Mathf.Abs(hpPct - _lastAppliedHealthPct) > 0.04f)
            {
                _lastAppliedHealthPct = hpPct;
                _healthFill.style.width = Length.Percent(hpPct);
            }

            if (_damageVignette != null)
            {
                if (_damageVignetteFlash > 0f)
                    _damageVignetteFlash = Mathf.Max(0f, _damageVignetteFlash - dt * 2.4f);
                float lowHpPulse = (_targetHealthRatio < 0.28f && _currentMenu == ActiveMenu.None)
                    ? (0.16f + 0.14f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f)))
                    : 0f;
                float targetAlpha = Mathf.Clamp01(Mathf.Max(_damageVignetteFlash, lowHpPulse));
                if (Mathf.Abs(targetAlpha - _lastAppliedVignetteAlpha) > 0.003f)
                {
                    _lastAppliedVignetteAlpha = targetAlpha;
                    _damageVignette.style.opacity = targetAlpha;
                }
            }

            if (Mathf.Abs(_displayedStaminaRatio - _targetStaminaRatio) > 0.0004f)
                _displayedStaminaRatio = Mathf.Lerp(_displayedStaminaRatio, _targetStaminaRatio, Mathf.Clamp01(dt * 12f));
            else
                _displayedStaminaRatio = _targetStaminaRatio;

            float stamPct = _displayedStaminaRatio * 100f;
            if (_staminaFill != null && Mathf.Abs(stamPct - _lastAppliedStaminaPct) > 0.04f)
            {
                _lastAppliedStaminaPct = stamPct;
                _staminaFill.style.width = Length.Percent(stamPct);
            }

            UpdateCompass();
            UpdateRecallChip();
            UpdateFloatingPopups(dt);
        }

        private void UpdateCompass()
        {
            if (_cam == null) _cam = Camera.main;
            float camYaw = _cam != null ? _cam.transform.eulerAngles.y : 0f;
            float halfW = CompassWidthPx * 0.5f;
            float halfFov = CompassFovDeg * 0.5f;

            for (int i = 0; i < _compassMarks.Length; i++)
            {
                var lbl = _compassMarks[i].lbl;
                if (lbl == null) continue;
                float delta = Mathf.DeltaAngle(camYaw, _compassMarks[i].deg);
                bool vis = Mathf.Abs(delta) <= halfFov + 10f;
                if (!vis)
                {
                    if (_lastCompassMarkVis[i] || float.IsNaN(_lastCompassMarkPx[i]))
                    {
                        _lastCompassMarkVis[i] = false;
                        _lastCompassMarkPx[i] = -9999f;
                        lbl.style.display = DisplayStyle.None;
                    }
                }
                else
                {
                    if (!_lastCompassMarkVis[i])
                    {
                        _lastCompassMarkVis[i] = true;
                        lbl.style.display = DisplayStyle.Flex;
                    }
                    float px = halfW + (delta / halfFov) * halfW;
                    if (float.IsNaN(_lastCompassMarkPx[i]) || Mathf.Abs(px - _lastCompassMarkPx[i]) > 0.25f)
                    {
                        _lastCompassMarkPx[i] = px;
                        lbl.style.left = px;
                    }
                }
            }

            Vector3 pPos = WorldSpawner.PlayerTransform != null ? WorldSpawner.PlayerTransform.position : Vector3.zero;
            Vector2 toCamp = new Vector2(-pPos.x, -pPos.z);
            float dist = toCamp.magnitude;

            if (_cmpCampPin != null)
            {
                if (dist < 10f)
                {
                    if (!float.IsNaN(_lastCampPinPx))
                    {
                        _lastCampPinPx = float.NaN;
                        _cmpCampPin.style.display = DisplayStyle.None;
                    }
                }
                else
                {
                    if (float.IsNaN(_lastCampPinPx))
                        _cmpCampPin.style.display = DisplayStyle.Flex;
                    float campDeg = Mathf.Atan2(toCamp.x, toCamp.y) * Mathf.Rad2Deg;
                    float delta = Mathf.DeltaAngle(camYaw, campDeg);
                    float clamped = Mathf.Clamp(delta, -halfFov + 8f, halfFov - 8f);
                    float px = halfW + (clamped / halfFov) * halfW;
                    if (float.IsNaN(_lastCampPinPx) || Mathf.Abs(px - _lastCampPinPx) > 0.25f)
                    {
                        _lastCampPinPx = px;
                        _cmpCampPin.style.left = px;
                        string pinTxt = delta < -halfFov + 8f ? "◄★" : (delta > halfFov - 8f ? "★►" : "★");
                        if (_cmpCampPin.text != pinTxt) _cmpCampPin.text = pinTxt;
                    }
                }
            }

            if (_cmpCampMeta != null)
            {
                int roundedDist = dist >= 1000f ? Mathf.RoundToInt(dist * 0.1f) * 10 : Mathf.RoundToInt(dist);
                float campDeg = Mathf.Atan2(toCamp.x, toCamp.y) * Mathf.Rad2Deg;
                string bearing = DegreesToCardinal(campDeg);
                bool insideZone = _bossActive ? dist < 22f : dist < 16f;
                int distKey = insideZone ? -1 : roundedDist;

                if (distKey != _lastCampMetaDistInt || bearing != _lastCampMetaBearing || _bossActive != _lastCampMetaBoss)
                {
                    _lastCampMetaDistInt = distKey;
                    _lastCampMetaBearing = bearing;
                    _lastCampMetaBoss = _bossActive;

                    if (_bossActive)
                    {
                        if (insideZone)
                            _cmpCampMeta.text = "⚠ CAMP UNDER ATTACK! SLAY THE BOSS!";
                        else
                        {
                            string distStr = dist >= 1000f ? $"{dist / 1000f:0.00}km" : $"{roundedDist}m";
                            _cmpCampMeta.text = $"⚠ CAMP UNDER ATTACK! {distStr} {bearing}";
                        }
                        _cmpCampMeta.style.color = new Color(1.0f, 0.42f, 0.30f, 1f);
                    }
                    else
                    {
                        _cmpCampMeta.style.color = StyleKeyword.Null;
                        if (insideZone)
                            _cmpCampMeta.text = "STARTER CAMP";
                        else
                        {
                            string distStr = dist >= 1000f ? $"{dist / 1000f:0.00}km" : $"{roundedDist}m";
                            _cmpCampMeta.text = $"★ CAMP {distStr} {bearing}";
                        }
                    }
                }
            }

            UpdateBossHudElements(dist);

            if (_cmpBoarPin != null && _cmpBoarMeta != null)
            {
                _cmpBoarPin.EnableInClassList("hidden", !_boarTrackActive);
                _cmpBoarMeta.EnableInClassList("hidden", !_boarTrackActive);
                if (_boarTrackActive)
                {
                    Vector2 toBoar = new Vector2(_boarTrackWorldPos.x - pPos.x, _boarTrackWorldPos.z - pPos.z);
                    float bDeg = Mathf.Atan2(toBoar.x, toBoar.y) * Mathf.Rad2Deg;
                    float delta = Mathf.DeltaAngle(camYaw, bDeg);
                    float clamped = Mathf.Clamp(delta, -halfFov + 8f, halfFov - 8f);
                    float px = halfW + (clamped / halfFov) * halfW;
                    _cmpBoarPin.style.left = px;
                    string bPin = delta < -halfFov + 8f ? "◄♦" : (delta > halfFov - 8f ? "♦►" : "♦");
                    if (_cmpBoarPin.text != bPin) _cmpBoarPin.text = bPin;

                    string bCard = DegreesToCardinal(bDeg);
                    int bDistInt = _boarTrackDist >= 1000f ? Mathf.RoundToInt(_boarTrackDist * 0.1f) * 10 : Mathf.RoundToInt(_boarTrackDist);
                    if (bDistInt != _lastBoarTrackDistInt || bCard != _lastBoarTrackCard)
                    {
                        _lastBoarTrackDistInt = bDistInt;
                        _lastBoarTrackCard = bCard;
                        string dStr = _boarTrackDist >= 1000f ? $"{_boarTrackDist / 1000f:0.00}km" : $"{bDistInt}m";
                        _cmpBoarMeta.text = $"♦ NEAREST BOAR: {dStr} {bCard}";
                    }
                }
            }

            if (_cmpBossPin != null && _cmpBossMeta != null)
            {
                var trackedBoss = GameState.Instance != null ? GameState.Instance.GetActiveTrackedRevealedBoss() : null;
                bool showBossPin = trackedBoss != null && !_bossActive;
                _cmpBossPin.EnableInClassList("hidden", !showBossPin);
                _cmpBossMeta.EnableInClassList("hidden", !showBossPin);
                if (showBossPin)
                {
                    Vector2 toBoss = new Vector2(trackedBoss.WorldPosition.x - pPos.x, trackedBoss.WorldPosition.z - pPos.z);
                    float qbDist = toBoss.magnitude;
                    float qbDeg = Mathf.Atan2(toBoss.x, toBoss.y) * Mathf.Rad2Deg;
                    float delta = Mathf.DeltaAngle(camYaw, qbDeg);
                    float clamped = Mathf.Clamp(delta, -halfFov + 8f, halfFov - 8f);
                    float px = halfW + (clamped / halfFov) * halfW;
                    _cmpBossPin.style.left = px;
                    string pinTxt = delta < -halfFov + 8f ? "◄⚔" : (delta > halfFov - 8f ? "⚔►" : "⚔");
                    if (_cmpBossPin.text != pinTxt) _cmpBossPin.text = pinTxt;

                    string qbCard = DegreesToCardinal(qbDeg);
                    int qbDistInt = qbDist >= 1000f ? Mathf.RoundToInt(qbDist * 0.1f) * 10 : Mathf.RoundToInt(qbDist);
                    if (qbDistInt != _lastQuestBossDistInt || qbCard != _lastQuestBossCard || trackedBoss.Tier != _lastQuestBossTier)
                    {
                        _lastQuestBossDistInt = qbDistInt;
                        _lastQuestBossCard = qbCard;
                        _lastQuestBossTier = trackedBoss.Tier;
                        string dStr = qbDist >= 1000f ? $"{qbDist / 1000f:0.00}km" : $"{qbDistInt}m";
                        _cmpBossMeta.text = $"⚔ T{trackedBoss.Tier} {trackedBoss.DisplayName.ToUpperInvariant()}: {dStr} {qbCard}";
                    }
                }
            }

            if (_cmpDeathPin != null && _cmpDeathMeta != null)
            {
                _cmpDeathPin.EnableInClassList("hidden", !_deathLootActive);
                _cmpDeathMeta.EnableInClassList("hidden", !_deathLootActive);
                if (_deathLootActive)
                {
                    Vector2 toDeath = new Vector2(_deathLootWorldPos.x - pPos.x, _deathLootWorldPos.z - pPos.z);
                    float dDist = toDeath.magnitude;
                    float dDeg = Mathf.Atan2(toDeath.x, toDeath.y) * Mathf.Rad2Deg;
                    float delta = Mathf.DeltaAngle(camYaw, dDeg);
                    float clamped = Mathf.Clamp(delta, -halfFov + 8f, halfFov - 8f);
                    float px = halfW + (clamped / halfFov) * halfW;
                    _cmpDeathPin.style.left = px;
                    string dPin = delta < -halfFov + 8f ? "◄☠" : (delta > halfFov - 8f ? "☠►" : "☠");
                    if (_cmpDeathPin.text != dPin) _cmpDeathPin.text = dPin;

                    string dCard = DegreesToCardinal(dDeg);
                    int dDistInt = dDist >= 1000f ? Mathf.RoundToInt(dDist * 0.1f) * 10 : Mathf.RoundToInt(dDist);
                    if (dDistInt != _lastDeathDistInt || _deathLootCount != _lastDeathCount || dCard != _lastDeathCard)
                    {
                        _lastDeathDistInt = dDistInt;
                        _lastDeathCount = _deathLootCount;
                        _lastDeathCard = dCard;
                        string dStr = dDist >= 1000f ? $"{dDist / 1000f:0.00}km" : $"{dDistInt}m";
                        _cmpDeathMeta.text = $"☠ DROPPED PACK ({_deathLootCount}): {dStr} {dCard}";
                    }
                }
            }
        }

        private void HandleBoarTrackerChanged(bool active, Vector3 worldPos, float distanceMeters)
        {
            _boarTrackActive = active;
            _boarTrackWorldPos = worldPos;
            _boarTrackDist = distanceMeters;
        }

        private void UpdateRecallChip()
        {
            var state = GameState.Instance;
            if (_trackerChip != null)
            {
                bool trackUnlocked = StatCalculator.HasBoarTrackerUnlocked(state);
                if (trackUnlocked != _lastTrackerUnlocked || _lastTrackerCdSec == int.MinValue)
                {
                    _lastTrackerUnlocked = trackUnlocked;
                    _trackerChip.EnableInClassList("hidden", !trackUnlocked);
                }
                if (_trackerLabel != null && trackUnlocked)
                {
                    float trackCd = BoarTrackerController.Instance != null ? BoarTrackerController.Instance.CooldownRemaining : 0f;
                    int trackSec = trackCd > 0.1f ? Mathf.CeilToInt(trackCd) : 0;
                    if (trackSec != _lastTrackerCdSec || _boarTrackActive != _lastTrackerGuiding)
                    {
                        _lastTrackerCdSec = trackSec;
                        _lastTrackerGuiding = _boarTrackActive;
                        _trackerChip.EnableInClassList("recall-cooldown", trackSec > 0);
                        _trackerLabel.text = _boarTrackActive
                            ? "Guiding..."
                            : (trackSec > 0 ? BoarTrackerController.FormatCooldown(trackSec) : "Track Boar");
                    }
                }
            }

            if (_recallChip == null || _recallLabel == null) return;
            bool unlocked = StatCalculator.HasCampRecallUnlocked(state);
            if (unlocked != _lastRecallUnlocked || _lastRecallCdSec == int.MinValue)
            {
                _lastRecallUnlocked = unlocked;
                _recallChip.EnableInClassList("hidden", !unlocked);
            }
            if (!unlocked) return;

            float cd = PlayerCombatGatherer.Instance != null ? PlayerCombatGatherer.Instance.RecallCooldownRemaining : 0f;
            int cdSec = cd > 0.1f ? Mathf.CeilToInt(cd) : 0;
            if (cdSec != _lastRecallCdSec)
            {
                _lastRecallCdSec = cdSec;
                _recallChip.EnableInClassList("recall-cooldown", cdSec > 0);
                _recallLabel.text = cdSec > 0 ? $"{cdSec}s" : "Recall";
            }
        }

        public static string DegreesToCardinal(float deg)
        {
            float d = Mathf.Repeat(deg, 360f);
            int idx = Mathf.RoundToInt(d / 45f) % 8;
            return idx switch
            {
                0 => "N", 1 => "NE", 2 => "E", 3 => "SE",
                4 => "S", 5 => "SW", 6 => "W", _ => "NW"
            };
        }

        public void RefreshFromState()
        {
            var state = GameState.Instance;
            if (state != null)
            {
                if (_valMeat != null) _valMeat.text = BigNum.Format(state.Meat);
                if (_valWood != null) _valWood.text = BigNum.Format(state.Wood);
                if (_valStone != null) _valStone.text = BigNum.Format(state.Stone);

                HandleXpChanged(state.Xp, state.XpToNextLevel, state.Level);
                RefreshHotbar(state);
                RefreshAbilityPointBadge(state);
            }

            if (WorldSpawner.Instance != null)
                HandleBoarPopulationChanged(WorldSpawner.Instance.BoarsRemaining, WorldSpawner.Instance.TotalWorldBoars);

            if (PlayerVitals.Instance != null)
            {
                HandleStaminaChanged(PlayerVitals.Instance.CurrentStamina, PlayerVitals.Instance.MaxStamina);
                HandleHealthChanged(PlayerVitals.Instance.CurrentHealth, PlayerVitals.Instance.MaxHealth);
            }

            if (DeathLootPile.ActivePile != null && DeathLootPile.ActivePile.IsInteractAvailable)
                HandleDeathLootChanged(true, DeathLootPile.ActivePile.transform.position, DeathLootPile.ActivePile.ItemCount);
            else
                HandleDeathLootChanged(false, Vector3.zero, 0);

            if (PlayerUltimateController.Instance != null)
            {
                bool hasUlt = PlayerUltimateController.GetBestUnlockedUltimate(state, out _, out _, out string uName);
                HandleUltimateStateChanged(hasUlt, uName, PlayerUltimateController.Instance.IsActive,
                    PlayerUltimateController.Instance.ActiveRemaining, PlayerUltimateController.Instance.CooldownRemaining);
            }
            else if (state != null)
            {
                bool hasUlt = PlayerUltimateController.GetBestUnlockedUltimate(state, out _, out _, out string uName);
                HandleUltimateStateChanged(hasUlt, uName, false, 0f, 0f);
            }

            if (PlayerCarryInventory.Instance != null)
            {
                var c = PlayerCarryInventory.Instance;
                HandleCarryChanged(new CarrySummary
                {
                    Total = c.TotalCarriedCount,
                    MaxCapacity = c.MaxCarryCapacity,
                    Boars = c.CarriedBoarCount,
                    Meat = c.CarriedMeatCount,
                    Wood = c.CarriedWoodCount,
                    Stone = c.CarriedStoneCount
                });
            }
        }

        private void RefreshAbilityPointBadge(GameState state)
        {
            if (_apBadge == null || state == null) return;
            int ap = state.UnspentAbilityPoints;
            _apBadge.EnableInClassList("hidden", ap <= 0);
            if (ap > 0) _apBadge.text = $"+{ap} AP [U]";
        }

        private void HandleCarryChanged(CarrySummary summary)
        {
            if (_carryPill != null)
                _carryPill.EnableInClassList("hidden", summary.Total <= 0);

            if (summary.Total <= 0) return;

            if (_carryTitle != null)
            {
                _carryParts.Clear();
                if (summary.Boars > 0) _carryParts.Add($"{summary.Boars} Boar");
                if (summary.Meat > 0) _carryParts.Add($"{summary.Meat} Meat");
                if (summary.Wood > 0) _carryParts.Add($"{summary.Wood} Wood");
                if (summary.Stone > 0) _carryParts.Add($"{summary.Stone} Stone");
                string container = GameState.Instance != null && GameState.Instance.HasEquippedBackpack ? "PACK" : "HANDS";
                _carryTitle.text = $"{container} {summary.Total}/{summary.MaxCapacity} ({string.Join(" · ", _carryParts)})";
            }

            if (_carryHint != null)
            {
                bool bulk = StatCalculator.HasBulkDepositUnlocked(GameState.Instance);
                int storable = summary.Meat + summary.Wood + summary.Stone;
                string dumpVerb = bulk ? "Dump ALL" : "Toss";
                if (storable > 0 && summary.Boars > 0)
                    _carryHint.text = $"· [E]/[Q] {dumpVerb}";
                else if (storable > 0)
                    _carryHint.text = $"· {dumpVerb} in Chest [E]/[Q]";
                else
                    _carryHint.text = $"· {dumpVerb} in Processor [E]/[Q]";
            }
        }

        private void HandleProcessorChanged(int queuedBoars, int readyMeat, float progress01, float remainingSec)
        {
            if (_processorPill == null) return;
            bool show = queuedBoars > 0;
            _processorPill.EnableInClassList("hidden", !show);
            if (!show) return;

            if (_processorText != null)
                _processorText.text = $"GRINDING {remainingSec:0.0}s · Q: {queuedBoars}";

            if (_procFill != null)
                _procFill.style.width = Length.Percent(Mathf.Clamp01(progress01) * 100f);
        }

        private void HandleRecallCastChanged(bool active, float progress01, float remainingSec)
        {
            if (_recallCastBar == null) return;
            _recallCastBar.EnableInClassList("hidden", !active);
            if (!active) return;

            if (_recallCastFill != null)
                _recallCastFill.style.width = Length.Percent(Mathf.Clamp01(progress01) * 100f);
            if (_recallCastText != null)
                _recallCastText.text = $"CHANNELING CAMP RECALL · {remainingSec:0.0}s";
        }

        private void HandleBoarPopulationChanged(long remaining, long total)
        {
            long slain = System.Math.Max(0L, total - remaining);
            double pct = total > 0 ? System.Math.Clamp((slain * 100.0) / total, 0.0, 100.0) : 0.0;
            string pctStr;
            if (remaining <= 0 || pct >= 99.9995) pctStr = "100%";
            else if (slain == 0) pctStr = "0.00%";
            else if (pct < 0.01) pctStr = $"{pct:0.0000}%";
            else if (pct < 1.0) pctStr = $"{pct:0.000}%";
            else if (pct < 10.0) pctStr = $"{pct:0.00}%";
            else pctStr = $"{pct:0.0}%";

            if (_valBoars != null)
                _valBoars.text = $"{slain:N0} / {total:N0} ({pctStr})";

            if (_valBoarsPct != null)
            {
                long physDefeated = GameState.Instance != null ? GameState.Instance.DefeatedBoarCount : 0L;
                var tier = BoarEvolution.GetCurrentTier(physDefeated);
                if (remaining == 0)
                {
                    _valBoarsPct.text = "100% FRONTIER CLEARED!";
                }
                else if (physDefeated >= BoarEvolution.TotalPhysicalFrontierBoars)
                {
                    _valBoarsPct.text = "FINAL BOSS AT CAMP! · WORTH 340,285 BOARS";
                }
                else
                {
                    // Weighted boar-credit milestone readout (#36): matches main counter (+5 per T2 boar toward 100k, etc.!)
                    string milestoneLabel = tier.TierIndex < 5 ? $"Next Tier (T{tier.TierIndex + 1})" : "Final Frontier";
                    _valBoarsPct.text = $"T{tier.TierIndex} {tier.DisplayName} ({tier.CreditPerKill}x) · {milestoneLabel}: {slain:N0} / {tier.EndCreditInclusive:N0}";
                }
            }
        }

        private void HandleUltimateStateChanged(bool unlocked, string displayName, bool isActive, float activeRem, float cdRem)
        {
            if (_ultChip == null) return;
            _ultChip.EnableInClassList("hidden", !unlocked);
            if (!unlocked) return;

            bool onCd = !isActive && cdRem > 0.1f;
            _ultChip.EnableInClassList("ult-active", isActive);
            _ultChip.EnableInClassList("ult-cooldown", onCd);
            if (_ultLabel != null)
            {
                if (isActive)
                    _ultLabel.text = $"{displayName} {Mathf.CeilToInt(activeRem)}s";
                else if (onCd)
                    _ultLabel.text = $"{displayName} ({Mathf.CeilToInt(cdRem)}s)";
                else
                    _ultLabel.text = $"{displayName} Ready";
            }
        }

        private void HandleHerdEvolved(int tierIndex, string tierName, long creditPerKill)
        {
            if (Root == null) return;
            _pendingEvolutions.Enqueue((tierIndex, tierName, creditPerKill));
            if (!_showingEvoModal && !_showingBossRewardModal)
                ShowNextEvolutionModal();
        }

        private void ShowNextEvolutionModal()
        {
            if (_pendingEvolutions.Count == 0 || _evoModalBackdrop == null) return;
            var evo = _pendingEvolutions.Dequeue();
            _showingEvoModal = true;

            if (_evoModalKicker != null)
                _evoModalKicker.text = $"FRONTIER MILESTONE · HERD EVOLVED TO TIER {evo.tierIndex}!";
            if (_evoModalTitle != null)
                _evoModalTitle.text = evo.tierName.ToUpperInvariant();
            if (_evoModalMult != null)
                _evoModalMult.text = $"EVERY BOAR NOW COUNTS AS {evo.creditPerKill}X BOARS!";
            if (_evoModalDesc != null)
                _evoModalDesc.text = $"All remaining wild boars across the 2.84 km Frontier have evolved into {evo.tierName}s ({evo.creditPerKill}x boar credit per kill)! Boars, Oaks & Boulders have grown significantly tougher AND Settlement Workstation Rank Lv {evo.tierIndex} is now UNLOCKED for crafting Tier {evo.tierIndex} gear!";

            _evoModalBackdrop.RemoveFromClassList("hidden");
            GameEvents.RaiseMenuStateChanged(ActiveMenu.EvolutionModal);
        }

        public void DismissEvolutionModal()
        {
            if (!_showingEvoModal) return;
            GameEvents.RaiseUiClick();

            if (_pendingEvolutions.Count > 0)
            {
                ShowNextEvolutionModal();
                return;
            }

            _showingEvoModal = false;
            _evoModalBackdrop?.AddToClassList("hidden");
            if (_pendingBossRewards.Count > 0)
            {
                ShowNextBossRewardModal();
                return;
            }
            if (_currentMenu == ActiveMenu.EvolutionModal)
                GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
        }

        private void ShowNextBossRewardModal()
        {
            if (_pendingBossRewards.Count == 0 || _bossRewardModalBackdrop == null) return;
            var rew = _pendingBossRewards.Dequeue();
            _showingBossRewardModal = true;

            var def = WorldBossCatalog.GetBoss(rew.bossId);
            int tier = def != null ? def.Tier : 1;
            string blessingTitle = def != null && !string.IsNullOrEmpty(def.RewardTitle)
                ? def.RewardTitle
                : "FRONTIER BOSS BLESSING";
            string summary = !string.IsNullOrEmpty(rew.rewardSummary)
                ? rew.rewardSummary
                : (def != null ? def.RewardSummary : "Permanent Frontier Stat Blessing Unlocked!");

            if (_bossRewKicker != null)
                _bossRewKicker.text = $"TIER {tier} WORLD BOSS VANQUISHED · PERMANENT BLESSING!";
            if (_bossRewBossName != null)
                _bossRewBossName.text = (rew.bossName ?? "WORLD BOSS").ToUpperInvariant();
            if (_bossRewTitle != null)
                _bossRewTitle.text = blessingTitle.ToUpperInvariant();
            if (_bossRewSummary != null)
                _bossRewSummary.text = summary;

            _bossRewardModalBackdrop.RemoveFromClassList("hidden");
            GameEvents.RaiseMenuStateChanged(ActiveMenu.BossRewardModal);
        }

        public void DismissBossRewardModal()
        {
            if (!_showingBossRewardModal) return;
            GameEvents.RaiseUiClick();

            if (_pendingBossRewards.Count > 0)
            {
                ShowNextBossRewardModal();
                return;
            }

            _showingBossRewardModal = false;
            _bossRewardModalBackdrop?.AddToClassList("hidden");
            if (_pendingEvolutions.Count > 0)
            {
                ShowNextEvolutionModal();
                return;
            }
            if (_currentMenu == ActiveMenu.BossRewardModal)
                GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
        }

        private void HandleBossSiegeTriggered(string bossName)
        {
            _bossActive = true;
            _bossName = string.IsNullOrEmpty(bossName) ? FinalBossBoar.BossDisplayName : bossName;
            if (_siegeModalTitle != null)
                _siegeModalTitle.text = $"{_bossName} ATTACKS!";
            _siegeModalBackdrop?.RemoveFromClassList("hidden");
            GameEvents.RaiseMenuStateChanged(ActiveMenu.BossSiegeModal);
        }

        private void DismissSiegeModal()
        {
            GameEvents.RaiseUiClick();
            _siegeModalBackdrop?.AddToClassList("hidden");
            if (_currentMenu == ActiveMenu.BossSiegeModal)
                GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
        }

        private void HandleBossStatusChanged(bool active, string bossName, double currentHp, double maxHp, Vector3 worldPos)
        {
            _bossActive = active;
            if (!string.IsNullOrEmpty(bossName)) _bossName = bossName;
            _bossCurHp = System.Math.Max(0.0, currentHp);
            _bossMaxHp = System.Math.Max(1.0, maxHp);
            _bossWorldPos = worldPos;

            if (!active)
            {
                _bossSiegeBanner?.AddToClassList("hidden");
                _bossHpWrap?.AddToClassList("hidden");
            }
        }

        private void UpdateBossHudElements(float distToCamp)
        {
            if (!_bossActive)
            {
                _bossSiegeBanner?.AddToClassList("hidden");
                if (_worldBossHudActive)
                {
                    _bossHpWrap?.RemoveFromClassList("hidden");
                    int wbPhase = _worldBossTier >= 5 ? 3 : (_worldBossTier >= 3 ? 2 : 1);
                    if (_lastBossBarName != _worldBossName || _lastBossBarSub != _worldBossSub ||
                        _lastBossBarPhase != wbPhase || System.Math.Abs(_lastBossBarHp - _worldBossCurHp) > 0.5)
                    {
                        _lastBossBarName = _worldBossName;
                        _lastBossBarSub = _worldBossSub;
                        _lastBossBarPhase = wbPhase;
                        _lastBossBarHp = _worldBossCurHp;

                        if (_bossHpName != null) _bossHpName.text = _worldBossName;
                        if (_bossHpSub != null) _bossHpSub.text = _worldBossSub;
                        float pct = Mathf.Clamp01((float)(_worldBossCurHp / System.Math.Max(1.0, _worldBossMaxHp)));
                        if (_bossHpFill != null)
                        {
                            _bossHpFill.style.width = Length.Percent(pct * 100f);
                            _bossHpFill.EnableInClassList("boss-hp-fill-p2", wbPhase == 2);
                            _bossHpFill.EnableInClassList("boss-hp-fill-p3", wbPhase >= 3);
                        }
                        if (_bossHpNums != null) _bossHpNums.text = $"{BigNum.Format(_worldBossCurHp)} / {BigNum.Format(_worldBossMaxHp)} HP ({pct * 100f:0.0}%)";
                    }
                }
                else
                {
                    _bossHpWrap?.AddToClassList("hidden");
                }
                return;
            }

            bool showBar = distToCamp <= 85f;
            bool showBanner = distToCamp > 32f;

            _bossSiegeBanner?.EnableInClassList("hidden", !showBanner);
            if (showBanner && _bossSiegeText != null)
            {
                int distInt = distToCamp >= 1000f ? Mathf.RoundToInt(distToCamp * 0.1f) * 10 : Mathf.RoundToInt(distToCamp);
                if (distInt != _lastSiegeBannerDist)
                {
                    _lastSiegeBannerDist = distInt;
                    string dStr = distToCamp >= 1000f ? $"{distToCamp / 1000f:0.00}km" : $"{distInt}m";
                    _bossSiegeText.text = $"CAMP UNDER ATTACK ({dStr})! RUN OR PRESS [H] TO DEFEND CAMP!";
                }
            }

            _bossHpWrap?.EnableInClassList("hidden", !showBar);
            if (showBar)
            {
                if (_lastBossBarName != _bossName || _lastBossBarSub != _bossPhaseLabel ||
                    _lastBossBarPhase != _bossPhase || System.Math.Abs(_lastBossBarHp - _bossCurHp) > 0.5 ||
                    System.Math.Abs(_lastBossBarMaxHp - _bossMaxHp) > 0.5)
                {
                    _lastBossBarName = _bossName;
                    _lastBossBarSub = _bossPhaseLabel;
                    _lastBossBarPhase = _bossPhase;
                    _lastBossBarHp = _bossCurHp;
                    _lastBossBarMaxHp = _bossMaxHp;

                    if (_bossHpName != null) _bossHpName.text = _bossName;
                    if (_bossHpSub != null) _bossHpSub.text = _bossPhaseLabel;
                    float pct = Mathf.Clamp01((float)(_bossCurHp / _bossMaxHp));
                    if (_bossHpFill != null)
                    {
                        _bossHpFill.style.width = Length.Percent(pct * 100f);
                        _bossHpFill.EnableInClassList("boss-hp-fill-p2", _bossPhase == 2);
                        _bossHpFill.EnableInClassList("boss-hp-fill-p3", _bossPhase >= 3);
                    }
                    if (_bossHpNums != null) _bossHpNums.text = $"{BigNum.Format(_bossCurHp)} / {BigNum.Format(_bossMaxHp)} HP ({pct * 100f:0.0}%)";
                }
            }
        }

        private void HandleBossPhaseChanged(int phase, string phaseTitle)
        {
            _bossPhase = phase;
            _bossPhaseLabel = string.IsNullOrEmpty(phaseTitle) ? $"PHASE {phase}" : phaseTitle;
        }

        private void HandleSplitHordeChanged(bool active, int remaining, int totalSpawned)
        {
            _splitHordeActive = active;
            _splitHordeRemaining = remaining;
            _splitHordeBanner?.EnableInClassList("hidden", !active);
            if (active && _splitHordeText != null)
                _splitHordeText.text = $"THE SOVEREIGN SHATTERED! CLEAVE THE HORDE: {remaining:N0} REMAINING!";
        }

        private void HandleWorldBossHudChanged(bool active, string bossName, string subtitle, int tier, double curHp, double maxHp)
        {
            _worldBossHudActive = active;
            _worldBossName = bossName;
            _worldBossSub = subtitle;
            _worldBossTier = tier;
            _worldBossCurHp = curHp;
            _worldBossMaxHp = System.Math.Max(1.0, maxHp);
        }

        private void HandleWorldBossDefeated(string bossId, string bossName, string rewardSummary)
        {
            _worldBossHudActive = false;
            if (Root == null) return;
            _pendingBossRewards.Enqueue((bossId, bossName, rewardSummary));
            if (!_showingBossRewardModal && !_showingEvoModal)
                ShowNextBossRewardModal();
        }

        private void HandleHealthChanged(double current, double max)
        {
            if (_healthValue != null)
                _healthValue.text = $"{BigNum.Format(System.Math.Ceiling(current))} / {BigNum.Format(System.Math.Round(max))}";

            _targetHealthRatio = max > 0.01 ? Mathf.Clamp01((float)(current / max)) : 0f;
            if (_healthFill != null)
            {
                _healthFill.EnableInClassList("health-low", _targetHealthRatio < 0.25f && !_isResting);
                _healthFill.EnableInClassList("health-resting", _isResting);
            }
        }

        private void HandlePlayerDamaged(double finalDamage, double rawDamage, float mitigatedFraction, Vector3 hitDir, string sourceName)
        {
            _damageVignetteFlash = Mathf.Clamp01(_damageVignetteFlash + 0.58f);
        }

        private void HandlePlayerCollapsed(Vector3 deathPos, int droppedCount)
        {
            if (_collapseBanner == null) return;
            if (_collapseSub != null)
            {
                _collapseSub.text = droppedCount > 0
                    ? $"Dropped {droppedCount} carried items! Follow ☠ on Compass & [M] Map to recover your pack."
                    : "Respawning back at Starter Camp...";
            }
            if (_collapseBannerRoutine != null) StopCoroutine(_collapseBannerRoutine);
            _collapseBannerRoutine = StartCoroutine(CollapseBannerRoutine());
        }

        private IEnumerator CollapseBannerRoutine()
        {
            _collapseBanner?.RemoveFromClassList("hidden");
            yield return new WaitForSecondsRealtime(2.35f);
            _collapseBanner?.AddToClassList("hidden");
            _collapseBannerRoutine = null;
        }

        private void HandleDeathLootChanged(bool active, Vector3 worldPos, int itemCount)
        {
            _deathLootActive = active && itemCount > 0;
            _deathLootWorldPos = worldPos;
            _deathLootCount = itemCount;
        }

        private void HandleVictoryAchieved()
        {
            _bossActive = false;
            _bossSiegeBanner?.AddToClassList("hidden");
            _bossHpWrap?.AddToClassList("hidden");

            // After defeating the Final Boar Boss + all its splits, the hero ascends & faces JERRY JANKINS!
            if (CinematicDirector.Instance != null && !CinematicDirector.Instance.IsPlayingCinematic &&
                (GameState.Instance == null || !GameState.Instance.GrieferDefeated))
            {
                CinematicDirector.Instance.PlayGrieferIntroCinematic();
                return;
            }
            ShowVictoryModalNow();
        }

        private void HandleGrieferBossDefeated()
        {
            _bossActive = false;
            _bossSiegeBanner?.AddToClassList("hidden");
            _bossHpWrap?.AddToClassList("hidden");

            if (CinematicDirector.Instance != null && !CinematicDirector.Instance.IsPlayingCinematic)
            {
                CinematicDirector.Instance.PlayOutroCinematic(ShowVictoryModalNow);
                return;
            }
            ShowVictoryModalNow();
        }

        private void ShowVictoryModalNow()
        {
            var state = GameState.Instance;
            if (state != null)
            {
                var ts = System.TimeSpan.FromSeconds(state.PlaytimeSeconds);
                string dur = ts.TotalHours >= 1.0
                    ? $"{(int)ts.TotalHours}h {ts.Minutes:00}m {ts.Seconds:00}s"
                    : $"{ts.Minutes}m {ts.Seconds:00}s";
                if (_vicStatTime != null) _vicStatTime.text = dur;
                if (_vicStatLevel != null) _vicStatLevel.text = $"Level {state.Level}";
                if (_vicStatGear != null) _vicStatGear.text = $"{state.CraftedGearCount} / {GearCatalog.AllGear.Length}";
                if (_vicStatGather != null) _vicStatGather.text = $"{state.TreesChopped:N0} Trees · {state.StonesSmashed:N0} Rocks";
                if (_vicStatRes != null) _vicStatRes.text = $"{BigNum.Format(state.Meat)} Meat · {BigNum.Format(state.Wood)} Wood · {BigNum.Format(state.Stone)} Stone";
            }

            _victoryModalBackdrop?.RemoveFromClassList("hidden");
            GameEvents.RaiseMenuStateChanged(ActiveMenu.VictoryModal);
        }

        private void DismissVictoryContinue()
        {
            GameEvents.RaiseUiClick();
            _victoryModalBackdrop?.AddToClassList("hidden");
            if (_currentMenu == ActiveMenu.VictoryModal)
                GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
        }

        private void ReturnToMainMenuFromVictory()
        {
            GameEvents.RaiseUiClick();
            GameState.Instance?.SaveNow();
            _victoryModalBackdrop?.AddToClassList("hidden");
            GameEvents.RaiseMenuStateChanged(ActiveMenu.Title);
        }

        private void HandleResourceChanged(ResourceType type, double newAmount, double delta)
        {
            switch (type)
            {
                case ResourceType.Meat:
                    if (_valMeat != null) _valMeat.text = BigNum.Format(newAmount);
                    if (delta > 0) PopPill(_pillMeat);
                    break;
                case ResourceType.Wood:
                    if (_valWood != null) _valWood.text = BigNum.Format(newAmount);
                    if (delta > 0) PopPill(_pillWood);
                    break;
                case ResourceType.Stone:
                    if (_valStone != null) _valStone.text = BigNum.Format(newAmount);
                    if (delta > 0) PopPill(_pillStone);
                    break;
            }
        }

        private void HandleXpChanged(double currentXp, double xpToNext, int level)
        {
            if (_levelLabel != null) _levelLabel.text = $"LV {level}";
            if (_xpValue != null) _xpValue.text = $"{BigNum.Format(currentXp)} / {BigNum.Format(xpToNext)} XP";
            _targetXpRatio = xpToNext > 0.0 ? Mathf.Clamp01((float)(currentXp / xpToNext)) : 0f;
            RefreshAbilityPointBadge(GameState.Instance);
        }

        private void HandleLevelUp(int newLevel)
        {
            if (Root == null) return;
            _displayedXpRatio = 0f;
            RefreshAbilityPointBadge(GameState.Instance);
            // Never interrupt or visually compete with the Herd Evolution or Boss Reward modals!
            if (_showingEvoModal || _showingBossRewardModal) return;
            if (_levelUpRoutine != null)
                StopCoroutine(_levelUpRoutine);
            _levelUpRoutine = StartCoroutine(LevelUpMomentRoutine(newLevel));
        }

        private void HandleStaminaChanged(float current, float max)
        {
            if (_staminaValue != null)
                _staminaValue.text = $"{Mathf.CeilToInt(current)} / {Mathf.RoundToInt(max)}";

            _targetStaminaRatio = max > 0.01f ? Mathf.Clamp01(current / max) : 0f;

            if (_staminaFill != null)
            {
                bool isLow = _targetStaminaRatio < 0.22f && !_isResting;
                _staminaFill.EnableInClassList("stamina-low", isLow);
                _staminaFill.EnableInClassList("stamina-resting", _isResting);
            }
        }

        private void HandleCampfireRestChanged(bool resting)
        {
            _isResting = resting;
            if (_staminaStatus != null)
            {
                _staminaStatus.text = resting ? "RESTING" : string.Empty;
                _staminaStatus.EnableInClassList("hidden", !resting);
            }
            if (PlayerVitals.Instance != null)
            {
                HandleStaminaChanged(PlayerVitals.Instance.CurrentStamina, PlayerVitals.Instance.MaxStamina);
                HandleHealthChanged(PlayerVitals.Instance.CurrentHealth, PlayerVitals.Instance.MaxHealth);
            }
        }

        private void HandleInteractPrompt(string prompt)
        {
            if (_interactPrompt == null || _interactText == null) return;
            bool show = !string.IsNullOrEmpty(prompt);
            _interactText.text = prompt ?? string.Empty;
            _interactPrompt.EnableInClassList("hidden", !show);
        }

        private void HandleToolChanged(string _) => HandleEquipmentOrCampChanged();

        private void HandleEquipmentOrCampChanged()
        {
            var state = GameState.Instance;
            if (state == null) return;
            RefreshHotbar(state);
            RefreshAbilityPointBadge(state);
        }

        private void HandleMenuStateChanged(ActiveMenu menu)
        {
            _currentMenu = menu;
            SyncMenuVisibility();
        }

        private void SyncMenuVisibility()
        {
            if (_hudRoot != null)
                _hudRoot.EnableInClassList("hidden",
                    _currentMenu == ActiveMenu.Title ||
                    _currentMenu == ActiveMenu.Cinematic ||
                    _currentMenu == ActiveMenu.NpcDialogue);
            if (_crosshair != null)
                _crosshair.EnableInClassList("hidden", _currentMenu != ActiveMenu.None);
            if (_levelupBanner != null && _currentMenu != ActiveMenu.None)
                _levelupBanner.AddToClassList("hidden");
            if (_siegeModalBackdrop != null)
                _siegeModalBackdrop.EnableInClassList("hidden", _currentMenu != ActiveMenu.BossSiegeModal);
            if (_victoryModalBackdrop != null)
                _victoryModalBackdrop.EnableInClassList("hidden", _currentMenu != ActiveMenu.VictoryModal);
        }

        private void RefreshHotbar(GameState state)
        {
            string eq = state.EquippedGearId;
            string woodId = state.GetEquippedGearIdInSlot(GameState.SlotWoodTool);
            string mineId = state.GetEquippedGearIdInSlot(GameState.SlotMiningTool);
            string weapId = state.GetEquippedGearIdInSlot(GameState.SlotWeapon);

            if (_slotFists != null) _slotFists.EnableInClassList("slot-active", string.IsNullOrEmpty(eq));

            if (_slotAxe != null)
            {
                bool has = !string.IsNullOrEmpty(woodId);
                _slotAxe.EnableInClassList("slot-locked", !has);
                _slotAxe.EnableInClassList("slot-active", has && eq == woodId);
                if (_slotAxeName != null && has)
                {
                    var g = GearCatalog.GetGear(woodId);
                    _slotAxeName.text = ShortGearLabel(g != null ? g.DisplayName : "Axe");
                }
            }

            if (_slotPickaxe != null)
            {
                bool has = !string.IsNullOrEmpty(mineId);
                _slotPickaxe.EnableInClassList("slot-locked", !has);
                _slotPickaxe.EnableInClassList("slot-active", has && eq == mineId);
                if (_slotPickaxeName != null && has)
                {
                    var g = GearCatalog.GetGear(mineId);
                    _slotPickaxeName.text = ShortGearLabel(g != null ? g.DisplayName : "Pickaxe");
                }
            }

            if (_slotClub != null)
            {
                bool has = !string.IsNullOrEmpty(weapId);
                _slotClub.EnableInClassList("slot-locked", !has);
                _slotClub.EnableInClassList("slot-active", has && eq == weapId);
                if (_slotClubName != null && has)
                {
                    var g = GearCatalog.GetGear(weapId);
                    _slotClubName.text = ShortGearLabel(g != null ? g.DisplayName : "Weapon");
                }
            }
        }

        private static string ShortGearLabel(string displayName)
        {
            if (string.IsNullOrEmpty(displayName)) return "Gear";
            if (displayName.Length <= 11) return displayName;
            string[] words = displayName.Split(' ');
            return words.Length >= 2 ? words[words.Length - 1] : displayName.Substring(0, 11);
        }

        private void PopPill(VisualElement pill)
        {
            if (pill == null) return;
            pill.AddToClassList("res-pill-pop");
            pill.schedule.Execute(() => pill.RemoveFromClassList("res-pill-pop")).StartingIn(150);
        }

        private void SpawnFloatingText(FloatingTextRequest req)
        {
            if (_floatingLayer == null || !GameSettings.ShowFloatingNumbers) return;

            FloatingEntry entry;
            if (_popupPool.Count > 0)
            {
                entry = _popupPool.Pop();
            }
            else if (_activePopups.Count >= MaxActivePopups)
            {
                // Recycle the oldest active popup instead of growing unboundedly during massive cleaves!
                entry = _activePopups[0];
                _activePopups.RemoveAt(0);
            }
            else
            {
                var lbl = new Label();
                lbl.pickingMode = PickingMode.Ignore;
                lbl.AddToClassList("floating-popup");
                _floatingLayer.Add(lbl);
                entry = new FloatingEntry { Label = lbl };
            }

            var label = entry.Label;
            label.text = req.Text;
            if (entry.IsLarge != req.IsLarge)
            {
                entry.IsLarge = req.IsLarge;
                label.EnableInClassList("floating-popup-large", req.IsLarge);
            }
            float baseFont = req.IsLarge ? 32f : 23f;
            label.style.fontSize = Mathf.RoundToInt(baseFont * GameSettings.FloatingTextScale);
            label.style.color = req.Color;
            label.style.opacity = 1f;
            label.style.display = DisplayStyle.Flex;

            entry.WorldPos = req.WorldPosition;
            entry.Age = 0f;
            entry.Duration = req.IsLarge ? 0.95f : 0.72f;
            entry.RiseSpeed = req.IsLarge ? 1.35f : 1.05f;

            _activePopups.Add(entry);
            PositionPopup(entry);
        }

        private void UpdateFloatingPopups(float dt)
        {
            if (_activePopups.Count == 0) return;
            if (_cam == null) _cam = Camera.main;

            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                var entry = _activePopups[i];
                entry.Age += dt;
                if (entry.Age >= entry.Duration)
                {
                    entry.Label.style.display = DisplayStyle.None;
                    _activePopups.RemoveAt(i);
                    _popupPool.Push(entry);
                    continue;
                }

                entry.WorldPos += Vector3.up * (entry.RiseSpeed * dt);
                float p = entry.Age / entry.Duration;
                entry.Label.style.opacity = 1f - Ease.OutCubic(Mathf.Clamp01((p - 0.35f) / 0.65f));
                PositionPopup(entry);
            }
        }

        private void PositionPopup(FloatingEntry entry)
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null || _floatingLayer == null) return;

            Vector3 screenPt = _cam.WorldToScreenPoint(entry.WorldPos);
            if (screenPt.z <= 0f)
            {
                entry.Label.style.display = DisplayStyle.None;
                return;
            }

            entry.Label.style.display = DisplayStyle.Flex;
            float w = _floatingLayer.resolvedStyle.width;
            float h = _floatingLayer.resolvedStyle.height;
            if (w <= 1f || h <= 1f) return;

            float x = (screenPt.x / Mathf.Max(1f, Screen.width)) * w;
            float y = (1f - screenPt.y / Mathf.Max(1f, Screen.height)) * h;
            entry.Label.style.left = x - 36f;
            entry.Label.style.top = y - 16f;
        }

        private IEnumerator LevelUpMomentRoutine(int newLevel)
        {
            yield return BannerMomentRoutine($"LEVEL {newLevel}");
        }

        private IEnumerator BannerMomentRoutine(string bannerText)
        {
            if (_levelupFlash != null)
            {
                StartCoroutine(Ease.Tween(0.14f, t =>
                {
                    if (_levelupFlash != null)
                        _levelupFlash.style.opacity = Mathf.Lerp(0.45f, 0f, t);
                }, Ease.OutCubic, unscaled: true));
            }

            if (_levelupTitle != null)
                _levelupTitle.text = bannerText;

            if (_levelupBanner != null)
            {
                _levelupBanner.RemoveFromClassList("hidden");
                _levelupBanner.style.scale = new Scale(Vector2.zero);
                yield return Ease.Tween(0.35f, t =>
                {
                    if (_levelupBanner != null)
                        _levelupBanner.style.scale = new Scale(new Vector2(t, t));
                }, Ease.OutBack, unscaled: true);

                yield return new WaitForSecondsRealtime(1.35f);

                yield return Ease.Tween(0.22f, t =>
                {
                    if (_levelupBanner != null)
                    {
                        float s = 1f - t;
                        _levelupBanner.style.scale = new Scale(new Vector2(s, s));
                    }
                }, Ease.OutCubic, unscaled: true);

                _levelupBanner.AddToClassList("hidden");
            }

            _levelUpRoutine = null;
        }

        private void HandleOnboardingHintRequested(string hintKey, string kicker, string body)
        {
            if (_onboardingHintToast == null) return;
            _activeOnboardingHintKey = hintKey;
            if (_onboardingHintKicker != null) _onboardingHintKicker.text = kicker;
            if (_onboardingHintBody != null) _onboardingHintBody.text = body;
            if (_onboardingHintRoutine != null) StopCoroutine(_onboardingHintRoutine);
            _onboardingHintRoutine = StartCoroutine(OnboardingHintRoutine());
        }

        private void HandleOnboardingHintDismissed(string hintKey)
        {
            if (_onboardingHintToast == null || string.IsNullOrEmpty(_activeOnboardingHintKey)) return;
            if (!string.IsNullOrEmpty(hintKey) && _activeOnboardingHintKey != hintKey) return;
            HideOnboardingHintImmediate();
        }

        private void HandleBoarLoadedDismissHint(bool _)
        {
            if (_activeOnboardingHintKey == "boar")
                HideOnboardingHintImmediate();
        }

        private void HandleResourceDepositedDismissHint(ResourceType type, double _)
        {
            string expected = type switch
            {
                ResourceType.Meat => "meat",
                ResourceType.Wood => "wood",
                _ => "stone"
            };
            if (_activeOnboardingHintKey == expected)
                HideOnboardingHintImmediate();
        }

        private void HideOnboardingHintImmediate()
        {
            if (_onboardingHintRoutine != null)
            {
                StopCoroutine(_onboardingHintRoutine);
                _onboardingHintRoutine = null;
            }
            _activeOnboardingHintKey = null;
            if (_onboardingHintToast != null)
            {
                _onboardingHintToast.style.opacity = 1f;
                _onboardingHintToast.AddToClassList("hidden");
            }
        }

        private IEnumerator OnboardingHintRoutine()
        {
            _onboardingHintToast.RemoveFromClassList("hidden");
            _onboardingHintToast.style.opacity = 0f;
            yield return Ease.Tween(0.22f, t =>
            {
                if (_onboardingHintToast != null) _onboardingHintToast.style.opacity = t;
            }, Ease.OutCubic, unscaled: true);

            yield return new WaitForSecondsRealtime(7.5f);

            yield return Ease.Tween(0.35f, t =>
            {
                if (_onboardingHintToast != null) _onboardingHintToast.style.opacity = 1f - t;
            }, Ease.OutCubic, unscaled: true);

            HideOnboardingHintImmediate();
        }

        private void HandleAchievementUnlocked(string id, string title, string desc)
        {
            _pendingAchievements.Enqueue((id, title, desc));
            if (_achToastRoutine == null)
                _achToastRoutine = StartCoroutine(AchievementToastQueueRoutine());
        }

        private IEnumerator AchievementToastQueueRoutine()
        {
            while (_pendingAchievements.Count > 0)
            {
                var (id, title, desc) = _pendingAchievements.Dequeue();
                if (_achToast != null)
                {
                    var def = AchievementCatalog.Get(id);
                    if (_achToastGlyph != null) _achToastGlyph.text = def != null ? def.BadgeGlyph : "★";
                    if (_achToastTitle != null) _achToastTitle.text = title;
                    if (_achToastDesc != null) _achToastDesc.text = desc;

                    _achToast.RemoveFromClassList("hidden");
                    _achToast.style.opacity = 0f;
                    yield return Ease.Tween(0.22f, t =>
                    {
                        if (_achToast != null) _achToast.style.opacity = t;
                    }, Ease.OutCubic, unscaled: true);

                    yield return new WaitForSecondsRealtime(4.0f);

                    yield return Ease.Tween(0.30f, t =>
                    {
                        if (_achToast != null) _achToast.style.opacity = 1f - t;
                    }, Ease.OutCubic, unscaled: true);

                    _achToast.AddToClassList("hidden");
                    _achToast.style.opacity = 1f;
                }
                yield return new WaitForSecondsRealtime(0.25f);
            }
            _achToastRoutine = null;
        }
    }
}
