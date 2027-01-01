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
        private VisualElement _levelupFlash;
        private VisualElement _levelupBanner;
        private Label _levelupTitle;
        private VisualElement _evoModalBackdrop;
        private Label _evoModalKicker;
        private Label _evoModalTitle;
        private Label _evoModalMult;
        private Label _evoModalDesc;
        private Button _btnEvoOk;
        private readonly Queue<(int tierIndex, string tierName, long creditPerKill)> _pendingEvolutions =
            new Queue<(int, string, long)>();
        private bool _showingEvoModal;
        private VisualElement _crosshair;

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
        private bool _boarTrackActive;
        private Vector3 _boarTrackWorldPos;
        private float _boarTrackDist;
        private const float CompassWidthPx = 340f;
        private const float CompassFovDeg = 160f;

        private VisualElement _interactPrompt;
        private Label _interactText;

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
        private float _displayedStaminaRatio = 1f;
        private float _targetStaminaRatio = 1f;
        private bool _isResting;
        private ActiveMenu _currentMenu = ActiveMenu.Title;
        private Coroutine _levelUpRoutine;

        private sealed class FloatingEntry
        {
            public Label Label;
            public Vector3 WorldPos;
            public float Age;
            public float Duration;
            public float RiseSpeed;
        }

        private readonly List<FloatingEntry> _activePopups = new List<FloatingEntry>(24);
        private Camera _cam;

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
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);

            GameEvents.OnResourceChanged -= HandleResourceChanged;
            GameEvents.OnXpChanged -= HandleXpChanged;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnStaminaChanged -= HandleStaminaChanged;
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
            _levelupFlash = Root.Q<VisualElement>("levelup-flash");
            _levelupBanner = Root.Q<VisualElement>("levelup-banner");
            _levelupTitle = Root.Q<Label>("levelup-title");
            _evoModalBackdrop = Root.Q<VisualElement>("evo-modal-backdrop");
            _evoModalKicker = Root.Q<Label>("evo-modal-kicker");
            _evoModalTitle = Root.Q<Label>("evo-modal-title");
            _evoModalMult = Root.Q<Label>("evo-modal-mult");
            _evoModalDesc = Root.Q<Label>("evo-modal-desc");
            _btnEvoOk = Root.Q<Button>("btn-evo-ok");
            _btnEvoOk?.RegisterCallback<ClickEvent>(_ => DismissEvolutionModal());
            _crosshair = Root.Q<VisualElement>("crosshair");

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

            _interactPrompt = Root.Q<VisualElement>("interact-prompt");
            _interactText = Root.Q<Label>("interact-text");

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
            RefreshFromState();
            SyncMenuVisibility();
            SyncSettingsVisibility();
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
            _displayedXpRatio = Mathf.Lerp(_displayedXpRatio, _targetXpRatio, Mathf.Clamp01(dt * 9f));
            if (_xpFill != null)
                _xpFill.style.width = Length.Percent(_displayedXpRatio * 100f);

            _displayedStaminaRatio = Mathf.Lerp(_displayedStaminaRatio, _targetStaminaRatio, Mathf.Clamp01(dt * 12f));
            if (_staminaFill != null)
                _staminaFill.style.width = Length.Percent(_displayedStaminaRatio * 100f);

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
                if (Mathf.Abs(delta) > halfFov + 10f)
                {
                    lbl.style.display = DisplayStyle.None;
                }
                else
                {
                    lbl.style.display = DisplayStyle.Flex;
                    float px = halfW + (delta / halfFov) * halfW;
                    lbl.style.left = px;
                }
            }

            Vector3 pPos = WorldSpawner.PlayerTransform != null ? WorldSpawner.PlayerTransform.position : Vector3.zero;
            Vector2 toCamp = new Vector2(-pPos.x, -pPos.z);
            float dist = toCamp.magnitude;

            if (_cmpCampPin != null)
            {
                if (dist < 10f)
                {
                    _cmpCampPin.style.display = DisplayStyle.None;
                }
                else
                {
                    _cmpCampPin.style.display = DisplayStyle.Flex;
                    float campDeg = Mathf.Atan2(toCamp.x, toCamp.y) * Mathf.Rad2Deg;
                    float delta = Mathf.DeltaAngle(camYaw, campDeg);
                    float clamped = Mathf.Clamp(delta, -halfFov + 8f, halfFov - 8f);
                    float px = halfW + (clamped / halfFov) * halfW;
                    _cmpCampPin.style.left = px;
                    _cmpCampPin.text = delta < -halfFov + 8f ? "◄★" : (delta > halfFov - 8f ? "★►" : "★");
                }
            }

            if (_cmpCampMeta != null)
            {
                if (dist < 16f)
                {
                    _cmpCampMeta.text = "STARTER CAMP";
                }
                else
                {
                    float campDeg = Mathf.Atan2(toCamp.x, toCamp.y) * Mathf.Rad2Deg;
                    string bearing = DegreesToCardinal(campDeg);
                    string distStr = dist >= 1000f ? $"{dist / 1000f:0.00}km" : $"{Mathf.RoundToInt(dist)}m";
                    _cmpCampMeta.text = $"★ CAMP {distStr} {bearing}";
                }
            }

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
                    _cmpBoarPin.text = delta < -halfFov + 8f ? "◄♦" : (delta > halfFov - 8f ? "♦►" : "♦");

                    string bCard = DegreesToCardinal(bDeg);
                    string dStr = _boarTrackDist >= 1000f ? $"{_boarTrackDist / 1000f:0.00}km" : $"{Mathf.RoundToInt(_boarTrackDist)}m";
                    _cmpBoarMeta.text = $"♦ NEAREST BOAR: {dStr} {bCard}";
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
                _trackerChip.EnableInClassList("hidden", !trackUnlocked);
                if (_trackerLabel != null && trackUnlocked)
                {
                    float trackCd = BoarTrackerController.Instance != null ? BoarTrackerController.Instance.CooldownRemaining : 0f;
                    bool trackOnCd = trackCd > 0.1f;
                    _trackerChip.EnableInClassList("recall-cooldown", trackOnCd);
                    _trackerLabel.text = _boarTrackActive
                        ? "Guiding..."
                        : (trackOnCd ? BoarTrackerController.FormatCooldown(trackCd) : "Track Boar");
                }
            }

            if (_recallChip == null || _recallLabel == null) return;
            bool unlocked = StatCalculator.HasCampRecallUnlocked(state);
            _recallChip.EnableInClassList("hidden", !unlocked);
            if (!unlocked) return;

            float cd = PlayerCombatGatherer.Instance != null ? PlayerCombatGatherer.Instance.RecallCooldownRemaining : 0f;
            bool onCd = cd > 0.1f;
            _recallChip.EnableInClassList("recall-cooldown", onCd);
            _recallLabel.text = onCd ? $"{Mathf.CeilToInt(cd)}s" : "Recall";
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
                HandleStaminaChanged(PlayerVitals.Instance.CurrentStamina, PlayerVitals.Instance.MaxStamina);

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
                var parts = new List<string>(4);
                if (summary.Boars > 0) parts.Add($"{summary.Boars} Boar");
                if (summary.Meat > 0) parts.Add($"{summary.Meat} Meat");
                if (summary.Wood > 0) parts.Add($"{summary.Wood} Wood");
                if (summary.Stone > 0) parts.Add($"{summary.Stone} Stone");
                string container = GameState.Instance != null && GameState.Instance.HasEquippedBackpack ? "PACK" : "HANDS";
                _carryTitle.text = $"{container} {summary.Total}/{summary.MaxCapacity} ({string.Join(" · ", parts)})";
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
            if (_valBoars != null)
                _valBoars.text = $"{slain:N0} / {total:N0}";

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
                    _valBoarsPct.text = $"T{tier.TierIndex} {tier.DisplayName} ({tier.CreditPerKill}x) · Frontier Complete: 65,000,000 / 65,000,000";
                }
                else
                {
                    // Weighted boar-credit milestone readout (#36): matches main counter (+5 per T2 boar toward 100k, etc.!)
                    string milestoneLabel = tier.TierIndex < 5 ? $"Next Tier (T{tier.TierIndex + 1})" : "Final Frontier";
                    _valBoarsPct.text = $"T{tier.TierIndex} {tier.DisplayName} ({tier.CreditPerKill}x) · {milestoneLabel}: {slain:N0} / {tier.EndCreditInclusive:N0}";
                }
            }
        }

        private void HandleHerdEvolved(int tierIndex, string tierName, long creditPerKill)
        {
            if (Root == null) return;
            _pendingEvolutions.Enqueue((tierIndex, tierName, creditPerKill));
            if (!_showingEvoModal)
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
            if (_currentMenu == ActiveMenu.EvolutionModal)
                GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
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
            // Never interrupt or visually compete with the Herd Evolution Milestone modal!
            if (_showingEvoModal) return;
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
                HandleStaminaChanged(PlayerVitals.Instance.CurrentStamina, PlayerVitals.Instance.MaxStamina);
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
                _hudRoot.EnableInClassList("hidden", _currentMenu == ActiveMenu.Title);
            if (_crosshair != null)
                _crosshair.EnableInClassList("hidden", _currentMenu != ActiveMenu.None);
            if (_levelupBanner != null && _currentMenu != ActiveMenu.None)
                _levelupBanner.AddToClassList("hidden");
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

            var lbl = new Label(req.Text);
            lbl.pickingMode = PickingMode.Ignore;
            lbl.AddToClassList("floating-popup");
            if (req.IsLarge)
                lbl.AddToClassList("floating-popup-large");
            float baseFont = req.IsLarge ? 32f : 23f;
            lbl.style.fontSize = Mathf.RoundToInt(baseFont * GameSettings.FloatingTextScale);
            lbl.style.color = req.Color;
            _floatingLayer.Add(lbl);

            var entry = new FloatingEntry
            {
                Label = lbl,
                WorldPos = req.WorldPosition,
                Age = 0f,
                Duration = req.IsLarge ? 0.95f : 0.72f,
                RiseSpeed = req.IsLarge ? 1.35f : 1.05f
            };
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
                    entry.Label.RemoveFromHierarchy();
                    _activePopups.RemoveAt(i);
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
    }
}
