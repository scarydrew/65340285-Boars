using System.Collections;
using System.Collections.Generic;
using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Drives the main UI Toolkit HUD via Unity 6000.7 PanelRenderer:
    /// resource pills with pop feedback, Stamina bar + campfire glow, animated XP bar,
    /// Level-Up celebration banner, gear hotbar, [E] prompt, and world-projected floating text pool.
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class HUDController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }

        private VisualElement _floatingLayer;
        private VisualElement _levelupFlash;
        private VisualElement _levelupBanner;
        private Label _levelupTitle;
        private VisualElement _crosshair;

        private VisualElement _pillMeat;
        private VisualElement _pillWood;
        private VisualElement _pillStone;
        private Label _valMeat;
        private Label _valWood;
        private Label _valStone;
        private Label _valBoars;

        private VisualElement _interactPrompt;
        private Label _interactText;

        private VisualElement _staminaFill;
        private Label _staminaValue;
        private Label _staminaStatus;

        private Label _levelLabel;
        private Label _xpValue;
        private VisualElement _xpFill;

        private VisualElement _slotFists;
        private VisualElement _slotAxe;
        private VisualElement _slotPickaxe;
        private VisualElement _slotClub;
        private Label _slotAxeName;
        private Label _slotPickaxeName;
        private Label _slotClubName;

        private float _displayedXpRatio;
        private float _targetXpRatio;
        private float _displayedStaminaRatio = 1f;
        private float _targetStaminaRatio = 1f;
        private bool _isResting;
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
            GameEvents.OnBoarKilled += HandleBoarKilled;
            GameEvents.OnMenuStateChanged += HandleMenuStateChanged;
            GameEvents.OnFloatingTextRequested += SpawnFloatingText;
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
            GameEvents.OnBoarKilled -= HandleBoarKilled;
            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
            GameEvents.OnFloatingTextRequested -= SpawnFloatingText;
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null)
                return;

            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _floatingLayer = Root.Q<VisualElement>("floating-layer");
            _levelupFlash = Root.Q<VisualElement>("levelup-flash");
            _levelupBanner = Root.Q<VisualElement>("levelup-banner");
            _levelupTitle = Root.Q<Label>("levelup-title");
            _crosshair = Root.Q<VisualElement>("crosshair");

            _pillMeat = Root.Q<VisualElement>("pill-meat");
            _pillWood = Root.Q<VisualElement>("pill-wood");
            _pillStone = Root.Q<VisualElement>("pill-stone");
            _valMeat = Root.Q<Label>("val-meat");
            _valWood = Root.Q<Label>("val-wood");
            _valStone = Root.Q<Label>("val-stone");
            _valBoars = Root.Q<Label>("val-boars");

            _interactPrompt = Root.Q<VisualElement>("interact-prompt");
            _interactText = Root.Q<Label>("interact-text");

            _staminaFill = Root.Q<VisualElement>("stamina-fill");
            _staminaValue = Root.Q<Label>("stamina-value");
            _staminaStatus = Root.Q<Label>("stamina-status");

            _levelLabel = Root.Q<Label>("level-label");
            _xpValue = Root.Q<Label>("xp-value");
            _xpFill = Root.Q<VisualElement>("xp-fill");

            _slotFists = Root.Q<VisualElement>("slot-fists");
            _slotAxe = Root.Q<VisualElement>("slot-axe");
            _slotPickaxe = Root.Q<VisualElement>("slot-pickaxe");
            _slotClub = Root.Q<VisualElement>("slot-club");
            _slotAxeName = Root.Q<Label>("slot-axe-name");
            _slotPickaxeName = Root.Q<Label>("slot-pickaxe-name");
            _slotClubName = Root.Q<Label>("slot-club-name");

            _activePopups.Clear();
            RefreshFromState();
        }

        private void Update()
        {
            if (Root == null) return;

            // Smooth bar fills (numbers animate, never snap)
            float dt = Time.unscaledDeltaTime;
            _displayedXpRatio = Mathf.Lerp(_displayedXpRatio, _targetXpRatio, Mathf.Clamp01(dt * 9f));
            if (_xpFill != null)
                _xpFill.style.width = Length.Percent(_displayedXpRatio * 100f);

            _displayedStaminaRatio = Mathf.Lerp(_displayedStaminaRatio, _targetStaminaRatio, Mathf.Clamp01(dt * 12f));
            if (_staminaFill != null)
                _staminaFill.style.width = Length.Percent(_displayedStaminaRatio * 100f);

            UpdateFloatingPopups(dt);
        }

        public void RefreshFromState()
        {
            var state = GameState.Instance;
            if (state != null)
            {
                if (_valMeat != null) _valMeat.text = state.Meat.ToString();
                if (_valWood != null) _valWood.text = state.Wood.ToString();
                if (_valStone != null) _valStone.text = state.Stone.ToString();
                if (_valBoars != null) _valBoars.text = state.BoarsSlain.ToString();

                HandleXpChanged(state.Xp, state.XpToNextLevel, state.Level);
                RefreshHotbar(state);
            }

            if (PlayerVitals.Instance != null)
                HandleStaminaChanged(PlayerVitals.Instance.CurrentStamina, PlayerVitals.Instance.MaxStamina);
        }

        private void HandleResourceChanged(ResourceType type, int newAmount, int delta)
        {
            switch (type)
            {
                case ResourceType.Meat:
                    if (_valMeat != null) _valMeat.text = newAmount.ToString();
                    if (delta > 0) PopPill(_pillMeat);
                    break;
                case ResourceType.Wood:
                    if (_valWood != null) _valWood.text = newAmount.ToString();
                    if (delta > 0) PopPill(_pillWood);
                    break;
                case ResourceType.Stone:
                    if (_valStone != null) _valStone.text = newAmount.ToString();
                    if (delta > 0) PopPill(_pillStone);
                    break;
            }
        }

        private void HandleBoarKilled(bool _)
        {
            if (_valBoars != null && GameState.Instance != null)
                _valBoars.text = GameState.Instance.BoarsSlain.ToString();
        }

        private void HandleXpChanged(int currentXp, int xpToNext, int level)
        {
            if (_levelLabel != null) _levelLabel.text = $"LEVEL {level}";
            if (_xpValue != null) _xpValue.text = $"{currentXp} / {xpToNext} XP";
            _targetXpRatio = xpToNext > 0 ? Mathf.Clamp01(currentXp / (float)xpToNext) : 0f;
        }

        private void HandleLevelUp(int newLevel)
        {
            if (Root == null) return;
            _displayedXpRatio = 0f;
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
                _staminaStatus.text = resting ? "CAMPFIRE RESTING" : string.Empty;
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

        private void HandleToolChanged(string _)
        {
            if (GameState.Instance != null)
                RefreshHotbar(GameState.Instance);
        }

        private void HandleMenuStateChanged(ActiveMenu menu)
        {
            if (_crosshair != null)
                _crosshair.EnableInClassList("hidden", menu != ActiveMenu.None);
        }

        private void RefreshHotbar(GameState state)
        {
            string eq = state.EquippedGearId;
            bool hasAxe = state.IsGearCrafted(GearCatalog.StoneAxe);
            bool hasPick = state.IsGearCrafted(GearCatalog.StonePickaxe);
            bool hasClub = state.IsGearCrafted(GearCatalog.BoarBoneClub);

            if (_slotFists != null) _slotFists.EnableInClassList("slot-active", string.IsNullOrEmpty(eq));

            if (_slotAxe != null)
            {
                _slotAxe.EnableInClassList("slot-locked", !hasAxe);
                _slotAxe.EnableInClassList("slot-active", eq == GearCatalog.StoneAxe);
            }
            if (_slotAxeName != null) _slotAxeName.text = hasAxe ? "Stone Axe" : "Locked";

            if (_slotPickaxe != null)
            {
                _slotPickaxe.EnableInClassList("slot-locked", !hasPick);
                _slotPickaxe.EnableInClassList("slot-active", eq == GearCatalog.StonePickaxe);
            }
            if (_slotPickaxeName != null) _slotPickaxeName.text = hasPick ? "Pickaxe" : "Locked";

            if (_slotClub != null)
            {
                _slotClub.EnableInClassList("slot-locked", !hasClub);
                _slotClub.EnableInClassList("slot-active", eq == GearCatalog.BoarBoneClub);
            }
            if (_slotClubName != null) _slotClubName.text = hasClub ? "Bone Club" : "Locked";
        }

        private void PopPill(VisualElement pill)
        {
            if (pill == null) return;
            pill.AddToClassList("res-pill-pop");
            pill.schedule.Execute(() => pill.RemoveFromClassList("res-pill-pop")).StartingIn(150);
        }

        private void SpawnFloatingText(FloatingTextRequest req)
        {
            if (_floatingLayer == null) return;

            var lbl = new Label(req.Text);
            lbl.pickingMode = PickingMode.Ignore;
            lbl.AddToClassList("floating-popup");
            if (req.IsLarge)
                lbl.AddToClassList("floating-popup-large");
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
            if (_levelupFlash != null)
            {
                StartCoroutine(Ease.Tween(0.14f, t =>
                {
                    if (_levelupFlash != null)
                        _levelupFlash.style.opacity = Mathf.Lerp(0.45f, 0f, t);
                }, Ease.OutCubic, unscaled: true));
            }

            if (_levelupTitle != null)
                _levelupTitle.text = $"LEVEL {newLevel}";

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
