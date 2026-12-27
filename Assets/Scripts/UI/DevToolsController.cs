using Incremental.Core;
using Incremental.Player;
using Incremental.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Incremental.UI
{
    /// <summary>
    /// Collapsible In-Game Developer Tools console (toggled with F1 or ` Backquote):
    /// Live Day/Night cycle & lighting sliders, FPS/world telemetry, infinite stamina,
    /// speed/time-scale sliders, resource grants, and 23 km frontier teleports!
    /// </summary>
    [RequireComponent(typeof(PanelRenderer))]
    public sealed class DevToolsController : MonoBehaviour
    {
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;

        public VisualElement Root { get; private set; }
        public bool IsOpen { get; private set; }

        private VisualElement _drawerRoot;
        private Label _lblTelemetry;
        private Label _lblBoars;

        private Toggle _tglAutoCycle;
        private Label _valClock;
        private Slider _sldTime;
        private Label _valTime;
        private Slider _sldCycleSpeed;
        private Label _valCycleSpeed;
        private Slider _sldSun;
        private Label _valSun;
        private Slider _sldFog;
        private Label _valFog;
        private Slider _sldExposure;
        private Label _valExposure;
        private Slider _sldShadow;
        private Label _valShadow;

        private Toggle _tglStamina;
        private Slider _sldSpeed;
        private Label _valSpeed;
        private Slider _sldTimeScale;
        private Label _valTimeScale;

        private bool _syncing;
        private float _telemetryTimer;

        private void Awake()
        {
            _panelRenderer = GetComponent<PanelRenderer>();
        }

        private void OnEnable()
        {
            _panelRenderer.RegisterUIReloadCallback(OnUIReload);
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);
        }

        private void OnUIReload(PanelRenderer renderer, VisualElement rootElement, int version)
        {
            if (version == _uiVersion && Root != null)
                return;

            _uiVersion = version;
            Root = rootElement;
            if (Root == null) return;

            _drawerRoot   = Root.Q<VisualElement>("devtools-root");
            _lblTelemetry = Root.Q<Label>("lbl-dev-telemetry");
            _lblBoars     = Root.Q<Label>("lbl-dev-boars");

            _tglAutoCycle  = Root.Q<Toggle>("tgl-dev-autocycle");
            _valClock      = Root.Q<Label>("val-dev-clock");
            _sldTime       = Root.Q<Slider>("sld-dev-time");
            _valTime       = Root.Q<Label>("val-dev-time");
            _sldCycleSpeed = Root.Q<Slider>("sld-dev-cyclespeed");
            _valCycleSpeed = Root.Q<Label>("val-dev-cyclespeed");
            _sldSun        = Root.Q<Slider>("sld-dev-sun");
            _valSun        = Root.Q<Label>("val-dev-sun");
            _sldFog        = Root.Q<Slider>("sld-dev-fog");
            _valFog        = Root.Q<Label>("val-dev-fog");
            _sldExposure   = Root.Q<Slider>("sld-dev-exposure");
            _valExposure   = Root.Q<Label>("val-dev-exposure");
            _sldShadow     = Root.Q<Slider>("sld-dev-shadow");
            _valShadow     = Root.Q<Label>("val-dev-shadow");

            _tglStamina   = Root.Q<Toggle>("tgl-dev-stamina");
            _sldSpeed     = Root.Q<Slider>("sld-dev-speed");
            _valSpeed     = Root.Q<Label>("val-dev-speed");
            _sldTimeScale = Root.Q<Slider>("sld-dev-timescale");
            _valTimeScale = Root.Q<Label>("val-dev-timescale");

            WireControls();
            SyncFromWorld();
            SyncVisibility();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame))
            {
                SetOpen(!IsOpen);
            }

            if (!IsOpen) return;

            _telemetryTimer += Time.unscaledDeltaTime;
            if (_telemetryTimer >= 0.25f)
            {
                _telemetryTimer = 0f;
                RefreshTelemetryAndClock();
            }
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            SyncVisibility();
            if (IsOpen)
            {
                SyncFromWorld();
                RefreshTelemetryAndClock();
            }
            GameEvents.RaiseDevToolsToggled(IsOpen);
        }

        private void WireControls()
        {
            Root.Q<Button>("btn-dev-close")?.RegisterCallback<ClickEvent>(_ => SetOpen(false));

            _tglAutoCycle?.RegisterValueChangedCallback(e =>
            {
                if (_syncing || DayNightController.Instance == null) return;
                DayNightController.Instance.AutoCycle = e.newValue;
            });

            _sldTime?.RegisterValueChangedCallback(e =>
            {
                if (_syncing || DayNightController.Instance == null) return;
                DayNightController.Instance.SetTimeOfDay(e.newValue);
                if (_valTime != null) _valTime.text = $"{e.newValue:0.0}h";
                if (_valClock != null) _valClock.text = DayNightController.Instance.FormatClock();
            });

            Root.Q<Button>("btn-time-dawn")?.RegisterCallback<ClickEvent>(_ => ApplyPresetTime(6.2f));
            Root.Q<Button>("btn-time-noon")?.RegisterCallback<ClickEvent>(_ => ApplyPresetTime(12.0f));
            Root.Q<Button>("btn-time-sunset")?.RegisterCallback<ClickEvent>(_ => ApplyPresetTime(17.6f));
            Root.Q<Button>("btn-time-night")?.RegisterCallback<ClickEvent>(_ => ApplyPresetTime(23.0f));

            _sldCycleSpeed?.RegisterValueChangedCallback(e =>
            {
                if (_syncing || DayNightController.Instance == null) return;
                DayNightController.Instance.CycleSpeedMultiplier = e.newValue;
                if (_valCycleSpeed != null) _valCycleSpeed.text = $"{e.newValue:0.0}x";
            });

            _sldSun?.RegisterValueChangedCallback(e =>
            {
                if (_syncing || DayNightController.Instance == null) return;
                DayNightController.Instance.SunIntensityMultiplier = e.newValue;
                if (_valSun != null) _valSun.text = $"{e.newValue:0.00}x";
            });

            _sldFog?.RegisterValueChangedCallback(e =>
            {
                if (_syncing || DayNightController.Instance == null) return;
                DayNightController.Instance.FogDensityMultiplier = e.newValue;
                if (_valFog != null) _valFog.text = $"{e.newValue:0.00}x";
            });

            _sldExposure?.RegisterValueChangedCallback(e =>
            {
                if (_syncing || DayNightController.Instance == null) return;
                DayNightController.Instance.ExposureOffset = e.newValue;
                if (_valExposure != null) _valExposure.text = $"{e.newValue:0.00}";
            });

            _sldShadow?.RegisterValueChangedCallback(e =>
            {
                if (_syncing || DayNightController.Instance == null) return;
                DayNightController.Instance.ShadowStrength = e.newValue;
                if (_valShadow != null) _valShadow.text = $"{e.newValue:0.00}";
            });

            Root.Q<Button>("btn-dev-reset-light")?.RegisterCallback<ClickEvent>(_ =>
            {
                if (DayNightController.Instance == null) return;
                DayNightController.Instance.ResetLightingOverrides();
                SyncFromWorld();
            });

            _tglStamina?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                PlayerVitals.DevInfiniteStamina = e.newValue;
                if (e.newValue) PlayerVitals.Instance?.RefillFull();
            });

            _sldSpeed?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                ThirdPersonController.DevMoveSpeedMultiplier = e.newValue;
                if (_valSpeed != null) _valSpeed.text = $"{e.newValue:0.0}x";
            });

            _sldTimeScale?.RegisterValueChangedCallback(e =>
            {
                if (_syncing) return;
                Time.timeScale = e.newValue;
                if (_valTimeScale != null) _valTimeScale.text = $"{e.newValue:0.00}x";
            });

            Root.Q<Button>("btn-grant-100")?.RegisterCallback<ClickEvent>(_ => GrantAllResources(100));
            Root.Q<Button>("btn-grant-10k")?.RegisterCallback<ClickEvent>(_ => GrantAllResources(10_000));
            Root.Q<Button>("btn-grant-1m")?.RegisterCallback<ClickEvent>(_ => GrantAllResources(1_000_000));

            Root.Q<Button>("btn-tp-camp")?.RegisterCallback<ClickEvent>(_ => TeleportPlayer(new Vector3(0f, 0.2f, -4.6f)));
            Root.Q<Button>("btn-tp-deep")?.RegisterCallback<ClickEvent>(_ => TeleportPlayer(new Vector3(0f, 0.2f, 650f)));
            Root.Q<Button>("btn-tp-far")?.RegisterCallback<ClickEvent>(_ => TeleportPlayer(new Vector3(0f, 0.2f, 5000f)));
        }

        private void ApplyPresetTime(float hours)
        {
            if (DayNightController.Instance == null) return;
            DayNightController.Instance.SetTimeOfDay(hours);
            SyncFromWorld();
        }

        private static void GrantAllResources(double amount)
        {
            var state = GameState.Instance;
            if (state == null) return;
            state.AddResource(ResourceType.Meat, amount);
            state.AddResource(ResourceType.Wood, amount);
            state.AddResource(ResourceType.Stone, amount);
        }

        private static void TeleportPlayer(Vector3 target)
        {
            var tpc = FindAnyObjectByType<ThirdPersonController>();
            tpc?.TeleportTo(target);
        }

        private void SyncFromWorld()
        {
            _syncing = true;
            var dn = DayNightController.Instance;
            if (dn != null)
            {
                if (_tglAutoCycle != null) _tglAutoCycle.value = dn.AutoCycle;
                if (_valClock != null) _valClock.text = dn.FormatClock();
                if (_sldTime != null) _sldTime.value = dn.TimeOfDay;
                if (_valTime != null) _valTime.text = $"{dn.TimeOfDay:0.0}h";
                if (_sldCycleSpeed != null) _sldCycleSpeed.value = dn.CycleSpeedMultiplier;
                if (_valCycleSpeed != null) _valCycleSpeed.text = $"{dn.CycleSpeedMultiplier:0.0}x";
                if (_sldSun != null) _sldSun.value = dn.SunIntensityMultiplier;
                if (_valSun != null) _valSun.text = $"{dn.SunIntensityMultiplier:0.00}x";
                if (_sldFog != null) _sldFog.value = dn.FogDensityMultiplier;
                if (_valFog != null) _valFog.text = $"{dn.FogDensityMultiplier:0.00}x";
                if (_sldExposure != null) _sldExposure.value = dn.ExposureOffset;
                if (_valExposure != null) _valExposure.text = $"{dn.ExposureOffset:0.00}";
                if (_sldShadow != null) _sldShadow.value = dn.ShadowStrength;
                if (_valShadow != null) _valShadow.text = $"{dn.ShadowStrength:0.00}";
            }

            if (_tglStamina != null) _tglStamina.value = PlayerVitals.DevInfiniteStamina;
            if (_sldSpeed != null) _sldSpeed.value = ThirdPersonController.DevMoveSpeedMultiplier;
            if (_valSpeed != null) _valSpeed.text = $"{ThirdPersonController.DevMoveSpeedMultiplier:0.0}x";
            if (_sldTimeScale != null) _sldTimeScale.value = Time.timeScale;
            if (_valTimeScale != null) _valTimeScale.text = $"{Time.timeScale:0.00}x";
            _syncing = false;
        }

        private void RefreshTelemetryAndClock()
        {
            float fps = 1f / Mathf.Max(0.0001f, Time.smoothDeltaTime);
            Vector3 pPos = WorldSpawner.PlayerTransform != null ? WorldSpawner.PlayerTransform.position : Vector3.zero;
            var sp = WorldSpawner.Instance;
            Vector2Int chunk = sp != null ? sp.CurrentPlayerChunk : Vector2Int.zero;

            if (_lblTelemetry != null)
                _lblTelemetry.text = $"FPS: {fps:0}  ·  Pos: ({pPos.x:0}, {pPos.z:0})  ·  Chunk: ({chunk.x}, {chunk.y})";

            if (_lblBoars != null && sp != null)
                _lblBoars.text = $"Boars Left: {sp.BoarsRemaining:N0}  ·  Live: {sp.LiveActiveCount}";

            var dn = DayNightController.Instance;
            if (dn != null && dn.AutoCycle)
            {
                _syncing = true;
                if (_valClock != null) _valClock.text = dn.FormatClock();
                if (_sldTime != null) _sldTime.value = dn.TimeOfDay;
                if (_valTime != null) _valTime.text = $"{dn.TimeOfDay:0.0}h";
                _syncing = false;
            }
        }

        private void SyncVisibility()
        {
            if (_drawerRoot != null)
                _drawerRoot.EnableInClassList("hidden", !IsOpen);
        }
    }
}
