using System;
using Incremental.Core;
using Incremental.Progression;
using Incremental.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Manages the "65,340,285 Boars" Title Screen, 3-Slot New/Load Game picker,
    /// live Settings panel, and in-game Pause Menu ([ESC]).
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class TitleMenuController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }

        private VisualElement _overlay;
        private VisualElement _viewMain;
        private VisualElement _viewSlots;
        private VisualElement _viewSettings;
        private VisualElement _viewAchievements;
        private VisualElement _viewCredits;
        private VisualElement _viewPause;

        private Button _btnNewGame;
        private Button _btnLoadGame;
        private Button _btnTitleAchievements;
        private Button _btnTitleSettings;
        private Button _btnTitleCredits;
        private Button _btnTitleExit;
        private Button _btnAchBack;
        private Button _btnPauseAchievements;
        private Label _achModalSummary;
        private ScrollView _achScroll;
        private VisualElement _achList;
        private bool _achFromPause;
        private Button _btnCreditsBack;
        private ScrollView _creditsScroll;
        private Label _lblVersion;
        private Label _lblKeybindUlt;

        private Label _slotsTitle;
        private Label _slotsSubtitle;
        private VisualElement _slotsList;
        private Button _btnSlotsBack;

        private Slider _sldMaster, _sldMusic, _sldAmbient, _sldSfx, _sldUi;
        private Slider _sldBrightness, _sldRScale, _sldShadow, _sldSens, _sldFov, _sldCamDist, _sldShake;
        private Slider _sldUiScale, _sldUiScaleQuick, _sldHudBg, _sldFloatScale;
        private Toggle _tglMuteUnfocus, _tglVsync, _tglShowFps, _tglBloom, _tglVignette, _tglLowVfx, _tglInvertY, _tglInvertX, _tglHitStop, _tglSmallBoost, _tglFloatNums, _tglCompass, _tglSubtitles;
        private Button _btnWindowMode, _btnResolution, _btnFpsCap, _btnQualityPreset, _btnTexQuality, _btnDrawDist, _btnMsaa, _btnAniso;
        private Label _valMaster, _valMusic, _valAmbient, _valSfx, _valUi;
        private Label _valBrightness, _valRScale, _valShadow, _valSens, _valFov, _valCamDist, _valShake;
        private Label _valUiScale, _valUiScaleQuick, _valHudBg, _valFloatScale;

        private Button[] _settingsTabs;
        private VisualElement[] _settingsPanes;
        private ScrollView _settingsScroll;
        private int _activeSettingsTab;
        private Button _btnSettingsDefaults;
        private Button _btnSettingsBack;

        private Label _pauseSlotInfo;
        private Button _btnPauseResume;
        private Button _btnPauseSave;
        private Button _btnPauseSettings;
        private Button _btnPauseTitle;
        private Button _btnPauseExit;

        private ActiveMenu _activeMenu = ActiveMenu.Title;
        private bool _slotsModeIsNewGame = true;
        private bool _settingsFromPause;
        private int _confirmDeleteSlot = -1;
        private int _confirmOverwriteSlot = -1;
        private bool _updatingSliders;

        private void Awake()
        {
            _panelRenderer = GetComponent<PanelRenderer>();
        }

        private void OnEnable()
        {
            _panelRenderer.RegisterUIReloadCallback(OnUIReload);
            GameEvents.OnMenuStateChanged += HandleMenuChanged;
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);
            GameEvents.OnMenuStateChanged -= HandleMenuChanged;
        }

        private void Start()
        {
            // Launch cleanly onto the live-backdrop Title Screen!
            GameEvents.RaiseMenuStateChanged(ActiveMenu.Title);
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null)
                return;

            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _overlay      = Root.Q<VisualElement>("title-overlay");
            _viewMain         = Root.Q<VisualElement>("view-main");
            _viewSlots        = Root.Q<VisualElement>("view-slots");
            _viewSettings     = Root.Q<VisualElement>("view-settings");
            _viewAchievements = Root.Q<VisualElement>("view-achievements");
            _viewCredits      = Root.Q<VisualElement>("view-credits");
            _viewPause        = Root.Q<VisualElement>("view-pause");

            _btnNewGame           = Root.Q<Button>("btn-new-game");
            _btnLoadGame          = Root.Q<Button>("btn-load-game");
            _btnTitleAchievements = Root.Q<Button>("btn-title-achievements");
            _btnTitleSettings     = Root.Q<Button>("btn-title-settings");
            _btnTitleCredits      = Root.Q<Button>("btn-title-credits");
            _btnTitleExit         = Root.Q<Button>("btn-title-exit");
            _btnAchBack           = Root.Q<Button>("btn-ach-back");
            _btnPauseAchievements = Root.Q<Button>("btn-pause-achievements");
            _achModalSummary      = Root.Q<Label>("ach-modal-summary");
            _achScroll            = Root.Q<ScrollView>("ach-scroll");
            _achList              = Root.Q<VisualElement>("ach-list");
            _btnCreditsBack       = Root.Q<Button>("btn-credits-back");
            _creditsScroll    = Root.Q<ScrollView>("credits-scroll");
            _lblVersion       = Root.Q<Label>("lbl-version");
            _lblKeybindUlt    = Root.Q<Label>("lbl-keybind-ult");

            if (_lblVersion != null)
            {
                _lblVersion.text = DevToolsController.IsDevToolsAllowed
                    ? "v0.7.5  ·  [R] Ultimate · [U] Skills · [I] Inventory · [M] Map · [F1] Dev Tools"
                    : "v0.7.5  ·  [R] Ultimate · [U] Skills · [I] Inventory · [M] Map";
            }
            if (_lblKeybindUlt != null)
            {
                _lblKeybindUlt.text = DevToolsController.IsDevToolsAllowed
                    ? "R — Class Ultimate   ·   H — Recall to Camp   ·   G — Track Nearest Boar   ·   ESC — Pause   ·   F1 — Dev Tools"
                    : "R — Class Ultimate   ·   H — Recall to Camp   ·   G — Track Nearest Boar   ·   ESC — Pause";
            }

            _slotsTitle    = Root.Q<Label>("slots-title");
            _slotsSubtitle = Root.Q<Label>("slots-subtitle");
            _slotsList     = Root.Q<VisualElement>("slots-list");
            _btnSlotsBack  = Root.Q<Button>("btn-slots-back");

            _sldMaster       = Root.Q<Slider>("sld-master");
            _sldMusic        = Root.Q<Slider>("sld-music");
            _sldAmbient      = Root.Q<Slider>("sld-ambient");
            _sldSfx          = Root.Q<Slider>("sld-sfx");
            _sldUi           = Root.Q<Slider>("sld-ui");
            _sldBrightness   = Root.Q<Slider>("sld-brightness");
            _sldRScale       = Root.Q<Slider>("sld-rscale");
            _sldShadow       = Root.Q<Slider>("sld-shadow");
            _sldSens         = Root.Q<Slider>("sld-sens");
            _sldFov          = Root.Q<Slider>("sld-fov");
            _sldCamDist      = Root.Q<Slider>("sld-camdist");
            _sldShake        = Root.Q<Slider>("sld-shake");
            _sldUiScale      = Root.Q<Slider>("sld-uiscale");
            _sldUiScaleQuick = Root.Q<Slider>("sld-uiscale-quick");
            _sldHudBg        = Root.Q<Slider>("sld-hudbg");
            _sldFloatScale   = Root.Q<Slider>("sld-floatscale");

            _tglMuteUnfocus  = Root.Q<Toggle>("tgl-mute-unfocus");
            _tglVsync        = Root.Q<Toggle>("tgl-vsync");
            _tglShowFps      = Root.Q<Toggle>("tgl-showfps");
            _tglBloom        = Root.Q<Toggle>("tgl-bloom");
            _tglVignette     = Root.Q<Toggle>("tgl-vignette");
            _tglLowVfx       = Root.Q<Toggle>("tgl-lowvfx");
            _tglInvertY      = Root.Q<Toggle>("tgl-inverty");
            _tglInvertX      = Root.Q<Toggle>("tgl-invertx");
            _tglHitStop      = Root.Q<Toggle>("tgl-hitstop");
            _tglSmallBoost   = Root.Q<Toggle>("tgl-smallboost");
            _tglFloatNums    = Root.Q<Toggle>("tgl-floatnums");
            _tglCompass      = Root.Q<Toggle>("tgl-compass");
            _tglSubtitles    = Root.Q<Toggle>("tgl-subtitles");

            _btnWindowMode    = Root.Q<Button>("btn-window-mode");
            _btnResolution    = Root.Q<Button>("btn-resolution");
            _btnFpsCap        = Root.Q<Button>("btn-fps-cap");
            _btnQualityPreset = Root.Q<Button>("btn-quality-preset");
            _btnTexQuality    = Root.Q<Button>("btn-tex-quality");
            _btnDrawDist      = Root.Q<Button>("btn-draw-dist");
            _btnMsaa          = Root.Q<Button>("btn-msaa");
            _btnAniso         = Root.Q<Button>("btn-aniso");

            _valMaster       = Root.Q<Label>("val-master");
            _valMusic        = Root.Q<Label>("val-music");
            _valAmbient      = Root.Q<Label>("val-ambient");
            _valSfx          = Root.Q<Label>("val-sfx");
            _valUi           = Root.Q<Label>("val-ui");
            _valBrightness   = Root.Q<Label>("val-brightness");
            _valRScale       = Root.Q<Label>("val-rscale");
            _valShadow       = Root.Q<Label>("val-shadow");
            _valSens         = Root.Q<Label>("val-sens");
            _valFov          = Root.Q<Label>("val-fov");
            _valCamDist      = Root.Q<Label>("val-camdist");
            _valShake        = Root.Q<Label>("val-shake");
            _valUiScale      = Root.Q<Label>("val-uiscale");
            _valUiScaleQuick = Root.Q<Label>("val-uiscale-quick");
            _valHudBg        = Root.Q<Label>("val-hudbg");
            _valFloatScale   = Root.Q<Label>("val-floatscale");

            _settingsScroll = Root.Q<ScrollView>("settings-scroll");
            _settingsTabs = new[]
            {
                Root.Q<Button>("tab-set-display"),
                Root.Q<Button>("tab-set-graphics"),
                Root.Q<Button>("tab-set-interface"),
                Root.Q<Button>("tab-set-audio"),
                Root.Q<Button>("tab-set-controls")
            };
            _settingsPanes = new[]
            {
                Root.Q<VisualElement>("pane-set-display"),
                Root.Q<VisualElement>("pane-set-graphics"),
                Root.Q<VisualElement>("pane-set-interface"),
                Root.Q<VisualElement>("pane-set-audio"),
                Root.Q<VisualElement>("pane-set-controls")
            };

            _btnSettingsDefaults = Root.Q<Button>("btn-settings-defaults");
            _btnSettingsBack     = Root.Q<Button>("btn-settings-back");

            _pauseSlotInfo    = Root.Q<Label>("pause-slot-info");
            _btnPauseResume   = Root.Q<Button>("btn-pause-resume");
            _btnPauseSave     = Root.Q<Button>("btn-pause-save");
            _btnPauseSettings = Root.Q<Button>("btn-pause-settings");
            _btnPauseTitle    = Root.Q<Button>("btn-pause-title");
            _btnPauseExit     = Root.Q<Button>("btn-pause-exit");

            WireButtons();
            WireSettingsControls();
            SyncView();
        }

        private void WireButtons()
        {
            if (_btnNewGame != null)
            {
                _btnNewGame.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    OpenSlotsView(isNewGame: true);
                };
            }

            if (_btnLoadGame != null)
            {
                _btnLoadGame.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    OpenSlotsView(isNewGame: false);
                };
            }

            if (_btnTitleAchievements != null)
            {
                _btnTitleAchievements.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    OpenAchievementsView(fromPause: false);
                };
            }

            if (_btnPauseAchievements != null)
            {
                _btnPauseAchievements.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    OpenAchievementsView(fromPause: true);
                };
            }

            if (_btnAchBack != null)
            {
                _btnAchBack.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    if (_achFromPause) ShowPauseView();
                    else ShowMainTitleView();
                };
            }

            if (_btnTitleSettings != null)
            {
                _btnTitleSettings.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    OpenSettingsView(fromPause: false);
                };
            }

            if (_btnTitleCredits != null)
            {
                _btnTitleCredits.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    SetOnlyVisible(_viewCredits);
                    if (_creditsScroll != null) _creditsScroll.scrollOffset = Vector2.zero;
                };
            }

            if (_btnCreditsBack != null)
            {
                _btnCreditsBack.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    ShowMainTitleView();
                };
            }

            if (_btnTitleExit != null)
            {
                _btnTitleExit.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    ExitGame();
                };
            }

            if (_btnSlotsBack != null)
            {
                _btnSlotsBack.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    ShowMainTitleView();
                };
            }

            if (_btnSettingsDefaults != null)
            {
                _btnSettingsDefaults.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    GameSettings.ResetToDefaults();
                    RefreshSettingsUI();
                };
            }

            if (_btnSettingsBack != null)
            {
                _btnSettingsBack.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    GameSettings.Save();
                    if (_settingsFromPause)
                        ShowPauseView();
                    else
                        ShowMainTitleView();
                };
            }

            if (_btnPauseResume != null)
            {
                _btnPauseResume.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
                };
            }

            if (_btnPauseSave != null)
            {
                _btnPauseSave.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    GameState.Instance?.SaveNow();
                    _btnPauseSave.text = "SAVED!";
                    _btnPauseSave.schedule.Execute(() => _btnPauseSave.text = "SAVE GAME NOW").StartingIn(1100);
                    RefreshPauseHeader();
                };
            }

            if (_btnPauseSettings != null)
            {
                _btnPauseSettings.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    OpenSettingsView(fromPause: true);
                };
            }

            if (_btnPauseTitle != null)
            {
                _btnPauseTitle.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    GameState.Instance?.SaveNow();
                    GameEvents.RaiseMenuStateChanged(ActiveMenu.Title);
                };
            }

            if (_btnPauseExit != null)
            {
                _btnPauseExit.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    GameState.Instance?.SaveNow();
                    ExitGame();
                };
            }
        }

        private void WireSettingsControls()
        {
            _sldMaster?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.MasterVolume = e.newValue;
                if (_valMaster != null) _valMaster.text = $"{Mathf.RoundToInt(e.newValue * 100f)}%";
            });
            _sldMusic?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.MusicVolume = e.newValue;
                if (_valMusic != null) _valMusic.text = $"{Mathf.RoundToInt(e.newValue * 100f)}%";
            });
            _sldAmbient?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.AmbientVolume = e.newValue;
                if (_valAmbient != null) _valAmbient.text = $"{Mathf.RoundToInt(e.newValue * 100f)}%";
            });
            _sldSfx?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.SfxVolume = e.newValue;
                if (_valSfx != null) _valSfx.text = $"{Mathf.RoundToInt(e.newValue * 100f)}%";
            });
            _sldUi?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.UiVolume = e.newValue;
                if (_valUi != null) _valUi.text = $"{Mathf.RoundToInt(e.newValue * 100f)}%";
            });
            _tglMuteUnfocus?.RegisterValueChangedCallback(e => { if (!_updatingSliders) GameSettings.MuteWhenUnfocused = e.newValue; });

            if (_settingsTabs != null)
            {
                for (int i = 0; i < _settingsTabs.Length; i++)
                {
                    int tabIdx = i;
                    if (_settingsTabs[i] != null)
                    {
                        _settingsTabs[i].clicked += () =>
                        {
                            GameEvents.RaiseUiClick();
                            SelectSettingsTab(tabIdx);
                        };
                    }
                }
            }

            _btnWindowMode?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                GameSettings.FullscreenModeIndex = (GameSettings.FullscreenModeIndex + 1) % 3;
                RefreshSettingsUI();
            });
            _btnResolution?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                GameSettings.CycleResolution();
                RefreshSettingsUI();
            });
            _tglVsync?.RegisterValueChangedCallback(e => { if (!_updatingSliders) GameSettings.VSyncEnabled = e.newValue; });
            _btnFpsCap?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                int[] caps = { 0, 30, 60, 120, 144, 240 };
                int idx = Array.IndexOf(caps, GameSettings.TargetFps);
                GameSettings.TargetFps = caps[(idx + 1 + caps.Length) % caps.Length];
                RefreshSettingsUI();
            });
            _sldBrightness?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.Brightness = e.newValue;
                if (_valBrightness != null) _valBrightness.text = $"{Mathf.RoundToInt(e.newValue * 100f)}%";
            });
            _tglShowFps?.RegisterValueChangedCallback(e => { if (!_updatingSliders) GameSettings.ShowFpsCounter = e.newValue; });

            _btnQualityPreset?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                int next = GameSettings.QualityPreset >= 3 ? 0 : (GameSettings.QualityPreset + 1);
                GameSettings.QualityPreset = next;
                RefreshSettingsUI();
            });
            _btnTexQuality?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                GameSettings.TextureQuality = (GameSettings.TextureQuality + 1) % 3;
                RefreshSettingsUI();
            });
            _btnDrawDist?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                GameSettings.DrawDistanceLevel = (GameSettings.DrawDistanceLevel + 1) % 3;
                RefreshSettingsUI();
            });
            _sldRScale?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.RenderScale = e.newValue;
                if (_valRScale != null) _valRScale.text = $"{Mathf.RoundToInt(e.newValue * 100f)}%";
                UpdateQualityPresetLabel();
            });
            _btnMsaa?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                GameSettings.MsaaLevel = GameSettings.MsaaLevel == 1 ? 2 : (GameSettings.MsaaLevel == 2 ? 4 : 1);
                RefreshSettingsUI();
            });
            _btnAniso?.RegisterCallback<ClickEvent>(_ =>
            {
                GameEvents.RaiseUiClick();
                GameSettings.AnisoLevel = (GameSettings.AnisoLevel + 1) % 3;
                RefreshSettingsUI();
            });
            _sldShadow?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.ShadowDistance = e.newValue;
                if (_valShadow != null) _valShadow.text = $"{Mathf.RoundToInt(e.newValue)}m";
                UpdateQualityPresetLabel();
            });
            _tglBloom?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.BloomEnabled = e.newValue;
                UpdateQualityPresetLabel();
            });
            _tglVignette?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.VignetteEnabled = e.newValue;
                UpdateQualityPresetLabel();
            });
            _tglLowVfx?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.LowVfxEnabled = e.newValue;
            });

            _sldSens?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.MouseSensitivity = e.newValue;
                if (_valSens != null) _valSens.text = $"{e.newValue:0.0}x";
            });
            _tglInvertY?.RegisterValueChangedCallback(e => { if (!_updatingSliders) GameSettings.InvertY = e.newValue; });
            _tglInvertX?.RegisterValueChangedCallback(e => { if (!_updatingSliders) GameSettings.InvertX = e.newValue; });
            _sldFov?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.FieldOfView = e.newValue;
                if (_valFov != null) _valFov.text = $"{Mathf.RoundToInt(e.newValue)}°";
            });
            _sldCamDist?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.CameraDistance = e.newValue;
                if (_valCamDist != null) _valCamDist.text = $"{e.newValue:0.0}m";
            });
            _sldShake?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.ScreenShakeIntensity = e.newValue;
                if (_valShake != null) _valShake.text = $"{Mathf.RoundToInt(e.newValue * 100f)}%";
            });
            _tglHitStop?.RegisterValueChangedCallback(e => { if (!_updatingSliders) GameSettings.HitStopEnabled = e.newValue; });
            void HandleUiScaleSlider(float rawVal)
            {
                if (_updatingSliders) return;
                float snapped = Mathf.Round(rawVal * 20f) / 20f;
                GameSettings.UiScale = snapped;
                _updatingSliders = true;
                if (_sldUiScale != null) _sldUiScale.value = snapped;
                if (_sldUiScaleQuick != null) _sldUiScaleQuick.value = snapped;
                string txt = $"{Mathf.RoundToInt(snapped * 100f)}%";
                if (_valUiScale != null) _valUiScale.text = txt;
                if (_valUiScaleQuick != null) _valUiScaleQuick.text = txt;
                _updatingSliders = false;
            }
            _sldUiScale?.RegisterValueChangedCallback(e => HandleUiScaleSlider(e.newValue));
            _sldUiScaleQuick?.RegisterValueChangedCallback(e => HandleUiScaleSlider(e.newValue));
            _tglSmallBoost?.RegisterValueChangedCallback(e => { if (!_updatingSliders) GameSettings.AutoSmallScreenBoost = e.newValue; });
            _sldHudBg?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.HudBackdropOpacity = e.newValue;
                if (_valHudBg != null) _valHudBg.text = $"{Mathf.RoundToInt(e.newValue * 100f)}%";
            });
            _sldFloatScale?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                float snapped = Mathf.Round(e.newValue * 20f) / 20f;
                GameSettings.FloatingTextScale = snapped;
                if (_valFloatScale != null) _valFloatScale.text = $"{Mathf.RoundToInt(snapped * 100f)}%";
            });
            _tglFloatNums?.RegisterValueChangedCallback(e => { if (!_updatingSliders) GameSettings.ShowFloatingNumbers = e.newValue; });
            _tglCompass?.RegisterValueChangedCallback(e => { if (!_updatingSliders) GameSettings.ShowCompass = e.newValue; });
            _tglSubtitles?.RegisterValueChangedCallback(e => { if (!_updatingSliders) GameSettings.SubtitlesEnabled = e.newValue; });
        }

        private void HandleMenuChanged(ActiveMenu menu)
        {
            _activeMenu = menu;
            Time.timeScale = (menu == ActiveMenu.Pause ||
                              menu == ActiveMenu.EvolutionModal ||
                              menu == ActiveMenu.BossRewardModal ||
                              menu == ActiveMenu.BossSiegeModal ||
                              menu == ActiveMenu.VictoryModal) ? 0f : 1f;
            SyncView();
        }

        private void SyncView()
        {
            if (_overlay == null) return;

            bool showOverlay = _activeMenu == ActiveMenu.Title || _activeMenu == ActiveMenu.Pause;
            _overlay.EnableInClassList("hidden", !showOverlay);
            if (!showOverlay) return;

            if (_activeMenu == ActiveMenu.Title)
                ShowMainTitleView();
            else if (_activeMenu == ActiveMenu.Pause)
                ShowPauseView();
        }

        private void ShowMainTitleView()
        {
            SetOnlyVisible(_viewMain);
            if (_btnLoadGame != null)
            {
                bool hasSave = GameState.Instance != null && GameState.Instance.HasAnySave();
                _btnLoadGame.SetEnabled(hasSave);
            }
        }

        private void ShowPauseView()
        {
            SetOnlyVisible(_viewPause);
            RefreshPauseHeader();
        }

        private void RefreshPauseHeader()
        {
            if (_pauseSlotInfo == null) return;
            var state = GameState.Instance;
            long rem = WorldSpawner.Instance != null ? WorldSpawner.Instance.BoarsRemaining : WorldSpawner.ExactTargetBoars;
            int slot = state != null && state.IsSessionActive ? state.ActiveSlot : 1;
            _pauseSlotInfo.text = $"Save Slot {slot}  ·  {rem:N0} Boars Remaining";
        }

        private void OpenSlotsView(bool isNewGame)
        {
            _slotsModeIsNewGame = isNewGame;
            _confirmDeleteSlot = -1;
            _confirmOverwriteSlot = -1;
            SetOnlyVisible(_viewSlots);

            if (_slotsTitle != null)
                _slotsTitle.text = isNewGame ? "START NEW GAME — CHOOSE SLOT" : "LOAD GAME — CHOOSE SLOT";
            if (_slotsSubtitle != null)
                _slotsSubtitle.text = isNewGame
                    ? "Pick an empty slot, or click an existing slot twice to overwrite it."
                    : "Resume any of your 3 saved campaigns right where you left off.";

            RebuildSlotCards();
        }

        private void OpenSettingsView(bool fromPause)
        {
            _settingsFromPause = fromPause;
            SetOnlyVisible(_viewSettings);
            SelectSettingsTab(_activeSettingsTab);
            RefreshSettingsUI();
        }

        private void SelectSettingsTab(int index)
        {
            if (_settingsTabs == null || _settingsPanes == null) return;
            _activeSettingsTab = Mathf.Clamp(index, 0, _settingsTabs.Length - 1);
            for (int i = 0; i < _settingsTabs.Length; i++)
            {
                _settingsTabs[i]?.EnableInClassList("settings-tab-active", i == _activeSettingsTab);
                _settingsPanes[i]?.EnableInClassList("hidden", i != _activeSettingsTab);
            }
            if (_settingsScroll != null)
                _settingsScroll.scrollOffset = Vector2.zero;
        }

        private void UpdateQualityPresetLabel()
        {
            if (_btnQualityPreset == null) return;
            _btnQualityPreset.text = GameSettings.QualityPreset switch
            {
                0 => "Low",
                1 => "Medium",
                2 => "High",
                3 => "Ultra",
                _ => "Custom"
            };
        }

        private void RefreshSettingsUI()
        {
            _updatingSliders = true;
            if (_sldMaster != null) _sldMaster.value = GameSettings.MasterVolume;
            if (_sldMusic != null) _sldMusic.value = GameSettings.MusicVolume;
            if (_sldAmbient != null) _sldAmbient.value = GameSettings.AmbientVolume;
            if (_sldSfx != null) _sldSfx.value = GameSettings.SfxVolume;
            if (_sldUi != null) _sldUi.value = GameSettings.UiVolume;
            if (_tglMuteUnfocus != null) _tglMuteUnfocus.value = GameSettings.MuteWhenUnfocused;

            if (_btnWindowMode != null)
                _btnWindowMode.text = GameSettings.FullscreenModeIndex switch { 1 => "Exclusive", 2 => "Windowed", _ => "Borderless" };
            if (_btnResolution != null)
                _btnResolution.text = GameSettings.GetActiveResolutionLabel();
            if (_tglVsync != null) _tglVsync.value = GameSettings.VSyncEnabled;
            if (_btnFpsCap != null)
                _btnFpsCap.text = GameSettings.TargetFps > 0 ? $"{GameSettings.TargetFps} FPS" : "Uncapped";
            if (_sldBrightness != null) _sldBrightness.value = GameSettings.Brightness;
            if (_tglShowFps != null) _tglShowFps.value = GameSettings.ShowFpsCounter;

            UpdateQualityPresetLabel();
            if (_btnTexQuality != null)
                _btnTexQuality.text = GameSettings.TextureQuality switch { 1 => "Half", 2 => "Quarter", _ => "Full" };
            if (_btnDrawDist != null)
                _btnDrawDist.text = GameSettings.DrawDistanceLevel switch { 0 => "Standard", 2 => "Ultra", _ => "Far" };
            if (_sldRScale != null) _sldRScale.value = GameSettings.RenderScale;
            if (_btnMsaa != null)
                _btnMsaa.text = GameSettings.MsaaLevel <= 1 ? "Off" : $"{GameSettings.MsaaLevel}x MSAA";
            if (_btnAniso != null)
                _btnAniso.text = GameSettings.AnisoLevel switch { 0 => "Off", 1 => "Per-Texture", _ => "Forced On" };
            if (_sldShadow != null) _sldShadow.value = GameSettings.ShadowDistance;
            if (_tglBloom != null) _tglBloom.value = GameSettings.BloomEnabled;
            if (_tglVignette != null) _tglVignette.value = GameSettings.VignetteEnabled;
            if (_tglLowVfx != null) _tglLowVfx.value = GameSettings.LowVfxEnabled;

            if (_sldSens != null) _sldSens.value = GameSettings.MouseSensitivity;
            if (_tglInvertY != null) _tglInvertY.value = GameSettings.InvertY;
            if (_tglInvertX != null) _tglInvertX.value = GameSettings.InvertX;
            if (_sldFov != null) _sldFov.value = GameSettings.FieldOfView;
            if (_sldCamDist != null) _sldCamDist.value = GameSettings.CameraDistance;
            if (_sldShake != null) _sldShake.value = GameSettings.ScreenShakeIntensity;
            if (_tglHitStop != null) _tglHitStop.value = GameSettings.HitStopEnabled;
            if (_sldUiScale != null) _sldUiScale.value = GameSettings.UiScale;
            if (_sldUiScaleQuick != null) _sldUiScaleQuick.value = GameSettings.UiScale;
            if (_tglSmallBoost != null) _tglSmallBoost.value = GameSettings.AutoSmallScreenBoost;
            if (_sldHudBg != null) _sldHudBg.value = GameSettings.HudBackdropOpacity;
            if (_sldFloatScale != null) _sldFloatScale.value = GameSettings.FloatingTextScale;
            if (_tglFloatNums != null) _tglFloatNums.value = GameSettings.ShowFloatingNumbers;
            if (_tglCompass != null) _tglCompass.value = GameSettings.ShowCompass;
            if (_tglSubtitles != null) _tglSubtitles.value = GameSettings.SubtitlesEnabled;

            if (_valMaster != null) _valMaster.text = $"{Mathf.RoundToInt(GameSettings.MasterVolume * 100f)}%";
            if (_valMusic != null) _valMusic.text = $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100f)}%";
            if (_valAmbient != null) _valAmbient.text = $"{Mathf.RoundToInt(GameSettings.AmbientVolume * 100f)}%";
            if (_valSfx != null) _valSfx.text = $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100f)}%";
            if (_valUi != null) _valUi.text = $"{Mathf.RoundToInt(GameSettings.UiVolume * 100f)}%";
            if (_valBrightness != null) _valBrightness.text = $"{Mathf.RoundToInt(GameSettings.Brightness * 100f)}%";
            if (_valRScale != null) _valRScale.text = $"{Mathf.RoundToInt(GameSettings.RenderScale * 100f)}%";
            if (_valShadow != null) _valShadow.text = $"{Mathf.RoundToInt(GameSettings.ShadowDistance)}m";
            if (_valSens != null) _valSens.text = $"{GameSettings.MouseSensitivity:0.0}x";
            if (_valFov != null) _valFov.text = $"{Mathf.RoundToInt(GameSettings.FieldOfView)}°";
            if (_valCamDist != null) _valCamDist.text = $"{GameSettings.CameraDistance:0.0}m";
            if (_valShake != null) _valShake.text = $"{Mathf.RoundToInt(GameSettings.ScreenShakeIntensity * 100f)}%";
            string uiScaleTxt = $"{Mathf.RoundToInt(GameSettings.UiScale * 100f)}%";
            if (_valUiScale != null) _valUiScale.text = uiScaleTxt;
            if (_valUiScaleQuick != null) _valUiScaleQuick.text = uiScaleTxt;
            if (_valHudBg != null) _valHudBg.text = $"{Mathf.RoundToInt(GameSettings.HudBackdropOpacity * 100f)}%";
            if (_valFloatScale != null) _valFloatScale.text = $"{Mathf.RoundToInt(GameSettings.FloatingTextScale * 100f)}%";
            _updatingSliders = false;
        }

        private void RebuildSlotCards()
        {
            if (_slotsList == null || GameState.Instance == null) return;
            _slotsList.Clear();

            for (int slot = 1; slot <= GameState.MaxSaveSlots; slot++)
            {
                var summary = GameState.Instance.GetSlotSummary(slot);
                int capturedSlot = slot;

                var card = new VisualElement();
                card.AddToClassList("slot-card");
                if (summary.HasSave) card.AddToClassList("slot-card-occupied");

                var info = new VisualElement();
                info.AddToClassList("slot-info");

                var title = new Label(summary.HasSave
                    ? $"SAVE SLOT {slot}   ·   LEVEL {summary.Level}"
                    : $"SAVE SLOT {slot}   ·   EMPTY");
                title.AddToClassList("slot-title");
                info.Add(title);

                if (summary.HasSave)
                {
                    double pct = ((double)summary.BoarsSlain / WorldSpawner.ExactTargetBoars) * 100.0;
                    var meta = new Label($"{summary.BoarsRemaining:N0} Boars Left  ({pct:0.0000}% Cleared)");
                    meta.AddToClassList("slot-meta");
                    info.Add(meta);

                    var timeSpan = TimeSpan.FromSeconds(summary.PlaytimeSeconds);
                    string dur = timeSpan.TotalHours >= 1.0
                        ? $"{(int)timeSpan.TotalHours}h {timeSpan.Minutes:00}m"
                        : $"{timeSpan.Minutes}m {timeSpan.Seconds:00}s";
                    var sub = new Label($"Meat: {BigNum.Format(summary.Meat)} · Wood: {BigNum.Format(summary.Wood)} · Stone: {BigNum.Format(summary.Stone)} · Played {dur}");
                    sub.AddToClassList("slot-sub");
                    info.Add(sub);
                }
                else
                {
                    var meta = new Label("65,340,285 Boars waiting to be cleared.");
                    meta.AddToClassList("slot-meta");
                    info.Add(meta);
                }

                var actions = new VisualElement();
                actions.AddToClassList("slot-actions");

                if (_slotsModeIsNewGame)
                {
                    var startBtn = new Button(() =>
                    {
                        GameEvents.RaiseUiClick();
                        if (summary.HasSave && _confirmOverwriteSlot != capturedSlot)
                        {
                            _confirmOverwriteSlot = capturedSlot;
                            _confirmDeleteSlot = -1;
                            RebuildSlotCards();
                            return;
                        }
                        GameState.Instance.StartNewGameInSlot(capturedSlot);
                        var director = CinematicDirector.Instance ?? FindAnyObjectByType<CinematicDirector>();
                        if (director != null)
                            director.PlayIntroCinematic();
                        else
                            GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
                    });
                    startBtn.text = !summary.HasSave
                        ? "START"
                        : (_confirmOverwriteSlot == slot ? "CONFIRM?" : "OVERWRITE");
                    startBtn.AddToClassList("menu-btn");
                    startBtn.AddToClassList("menu-btn-primary");
                    startBtn.AddToClassList("slot-action-btn");
                    actions.Add(startBtn);
                }
                else
                {
                    var loadBtn = new Button(() =>
                    {
                        GameEvents.RaiseUiClick();
                        if (GameState.Instance.LoadGameFromSlot(capturedSlot))
                            GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
                    });
                    loadBtn.text = "LOAD";
                    loadBtn.AddToClassList("menu-btn");
                    loadBtn.AddToClassList("menu-btn-primary");
                    loadBtn.AddToClassList("slot-action-btn");
                    loadBtn.SetEnabled(summary.HasSave);
                    actions.Add(loadBtn);
                }

                if (summary.HasSave)
                {
                    var delBtn = new Button(() =>
                    {
                        GameEvents.RaiseUiClick();
                        if (_confirmDeleteSlot != capturedSlot)
                        {
                            _confirmDeleteSlot = capturedSlot;
                            _confirmOverwriteSlot = -1;
                            RebuildSlotCards();
                            return;
                        }
                        GameState.Instance.DeleteSlot(capturedSlot);
                        _confirmDeleteSlot = -1;
                        RebuildSlotCards();
                    });
                    delBtn.text = _confirmDeleteSlot == slot ? "SURE?" : "DELETE";
                    delBtn.AddToClassList("menu-btn");
                    delBtn.AddToClassList("menu-btn-danger");
                    delBtn.AddToClassList("slot-delete-btn");
                    actions.Add(delBtn);
                }

                card.Add(info);
                card.Add(actions);
                _slotsList.Add(card);
            }
        }

        private void OpenAchievementsView(bool fromPause)
        {
            _achFromPause = fromPause;
            SetOnlyVisible(_viewAchievements);
            RebuildAchievementsList();
            if (_achScroll != null) _achScroll.scrollOffset = Vector2.zero;
        }

        private void RebuildAchievementsList()
        {
            if (_achList == null) return;
            _achList.Clear();

            var mgr = AchievementManager.EnsureInstance();
            mgr.SyncFromCurrentGameState(silent: true);

            int unlocked = mgr.UnlockedCount;
            int total = AchievementCatalog.All.Length;
            if (_achModalSummary != null)
                _achModalSummary.text = $"{unlocked} / {total} UNLOCKED  ({Mathf.RoundToInt(unlocked * 100f / Mathf.Max(1, total))}%)";

            for (int i = 0; i < total; i++)
            {
                var def = AchievementCatalog.All[i];
                bool isUnlocked = mgr.IsUnlocked(def.Id);

                var row = new VisualElement();
                row.AddToClassList("ach-row");
                if (isUnlocked) row.AddToClassList("ach-row-unlocked");

                var glyph = new Label(def.BadgeGlyph);
                glyph.AddToClassList("ach-row-glyph");
                row.Add(glyph);

                var info = new VisualElement();
                info.AddToClassList("ach-row-info");
                var titleLbl = new Label(def.Title);
                titleLbl.AddToClassList("ach-row-title");
                var descLbl = new Label(def.Description);
                descLbl.AddToClassList("ach-row-desc");
                info.Add(titleLbl);
                info.Add(descLbl);
                row.Add(info);

                var status = new Label(isUnlocked ? "UNLOCKED" : "LOCKED");
                status.AddToClassList("ach-row-status");
                row.Add(status);

                _achList.Add(row);
            }
        }

        private void SetOnlyVisible(VisualElement target)
        {
            _viewMain?.EnableInClassList("hidden", target != _viewMain);
            _viewSlots?.EnableInClassList("hidden", target != _viewSlots);
            _viewSettings?.EnableInClassList("hidden", target != _viewSettings);
            _viewAchievements?.EnableInClassList("hidden", target != _viewAchievements);
            _viewCredits?.EnableInClassList("hidden", target != _viewCredits);
            _viewPause?.EnableInClassList("hidden", target != _viewPause);
        }

        private static void ExitGame()
        {
            GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
