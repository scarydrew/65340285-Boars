using System;
using Incremental.Core;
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
        private VisualElement _viewPause;

        private Button _btnNewGame;
        private Button _btnLoadGame;
        private Button _btnTitleSettings;
        private Button _btnTitleExit;

        private Label _slotsTitle;
        private Label _slotsSubtitle;
        private VisualElement _slotsList;
        private Button _btnSlotsBack;

        private Slider _sldMaster;
        private Slider _sldMusic;
        private Slider _sldAmbient;
        private Slider _sldSfx;
        private Slider _sldSens;
        private Slider _sldFov;
        private Slider _sldShadow;
        private Toggle _tglFullscreen;
        private Label _valMaster;
        private Label _valMusic;
        private Label _valAmbient;
        private Label _valSfx;
        private Label _valSens;
        private Label _valFov;
        private Label _valShadow;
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
            _viewMain     = Root.Q<VisualElement>("view-main");
            _viewSlots    = Root.Q<VisualElement>("view-slots");
            _viewSettings = Root.Q<VisualElement>("view-settings");
            _viewPause    = Root.Q<VisualElement>("view-pause");

            _btnNewGame       = Root.Q<Button>("btn-new-game");
            _btnLoadGame      = Root.Q<Button>("btn-load-game");
            _btnTitleSettings = Root.Q<Button>("btn-title-settings");
            _btnTitleExit     = Root.Q<Button>("btn-title-exit");

            _slotsTitle    = Root.Q<Label>("slots-title");
            _slotsSubtitle = Root.Q<Label>("slots-subtitle");
            _slotsList     = Root.Q<VisualElement>("slots-list");
            _btnSlotsBack  = Root.Q<Button>("btn-slots-back");

            _sldMaster     = Root.Q<Slider>("sld-master");
            _sldMusic      = Root.Q<Slider>("sld-music");
            _sldAmbient    = Root.Q<Slider>("sld-ambient");
            _sldSfx        = Root.Q<Slider>("sld-sfx");
            _sldSens       = Root.Q<Slider>("sld-sens");
            _sldFov        = Root.Q<Slider>("sld-fov");
            _sldShadow     = Root.Q<Slider>("sld-shadow");
            _tglFullscreen = Root.Q<Toggle>("tgl-fullscreen");

            _valMaster  = Root.Q<Label>("val-master");
            _valMusic   = Root.Q<Label>("val-music");
            _valAmbient = Root.Q<Label>("val-ambient");
            _valSfx     = Root.Q<Label>("val-sfx");
            _valSens    = Root.Q<Label>("val-sens");
            _valFov     = Root.Q<Label>("val-fov");
            _valShadow  = Root.Q<Label>("val-shadow");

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

            if (_btnTitleSettings != null)
            {
                _btnTitleSettings.clicked += () =>
                {
                    GameEvents.RaiseUiClick();
                    OpenSettingsView(fromPause: false);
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
            _sldSens?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.MouseSensitivity = e.newValue;
                if (_valSens != null) _valSens.text = $"{e.newValue:0.0}x";
            });
            _sldFov?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.FieldOfView = e.newValue;
                if (_valFov != null) _valFov.text = $"{Mathf.RoundToInt(e.newValue)}°";
            });
            _sldShadow?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.ShadowDistance = e.newValue;
                if (_valShadow != null) _valShadow.text = $"{Mathf.RoundToInt(e.newValue)}m";
            });
            _tglFullscreen?.RegisterValueChangedCallback(e =>
            {
                if (_updatingSliders) return;
                GameSettings.Fullscreen = e.newValue;
            });
        }

        private void HandleMenuChanged(ActiveMenu menu)
        {
            _activeMenu = menu;
            Time.timeScale = (menu == ActiveMenu.Pause) ? 0f : 1f;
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
            RefreshSettingsUI();
        }

        private void RefreshSettingsUI()
        {
            _updatingSliders = true;
            if (_sldMaster != null) _sldMaster.value = GameSettings.MasterVolume;
            if (_sldMusic != null) _sldMusic.value = GameSettings.MusicVolume;
            if (_sldAmbient != null) _sldAmbient.value = GameSettings.AmbientVolume;
            if (_sldSfx != null) _sldSfx.value = GameSettings.SfxVolume;
            if (_sldSens != null) _sldSens.value = GameSettings.MouseSensitivity;
            if (_sldFov != null) _sldFov.value = GameSettings.FieldOfView;
            if (_sldShadow != null) _sldShadow.value = GameSettings.ShadowDistance;
            if (_tglFullscreen != null) _tglFullscreen.value = GameSettings.Fullscreen;

            if (_valMaster != null) _valMaster.text = $"{Mathf.RoundToInt(GameSettings.MasterVolume * 100f)}%";
            if (_valMusic != null) _valMusic.text = $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100f)}%";
            if (_valAmbient != null) _valAmbient.text = $"{Mathf.RoundToInt(GameSettings.AmbientVolume * 100f)}%";
            if (_valSfx != null) _valSfx.text = $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100f)}%";
            if (_valSens != null) _valSens.text = $"{GameSettings.MouseSensitivity:0.0}x";
            if (_valFov != null) _valFov.text = $"{Mathf.RoundToInt(GameSettings.FieldOfView)}°";
            if (_valShadow != null) _valShadow.text = $"{Mathf.RoundToInt(GameSettings.ShadowDistance)}m";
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

        private void SetOnlyVisible(VisualElement target)
        {
            _viewMain?.EnableInClassList("hidden", target != _viewMain);
            _viewSlots?.EnableInClassList("hidden", target != _viewSlots);
            _viewSettings?.EnableInClassList("hidden", target != _viewSettings);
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
