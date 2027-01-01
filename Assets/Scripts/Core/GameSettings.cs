using System.Collections.Generic;
using Incremental.Feel;
using Incremental.World;
using Unity.Cinemachine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Incremental.Core
{
    /// <summary>
    /// Comprehensive modern PC game settings backed by PlayerPrefs and applied live:
    /// Audio (Master/Music/Ambient/SFX/UI/MuteUnfocused),
    /// Display & Graphics (Window Mode, Resolution with Native auto-detect, VSync, FPS Cap,
    /// Render Scale, MSAA, Shadow Distance, Draw Distance preset, Bloom, Vignette),
    /// Controls & Camera (Sensitivity, Invert Y, FOV, Camera Distance, Screen Shake, Hit-Stop),
    /// and Interface & Accessibility (UI Scale, Auto-Boost Small Screens, HUD Text Backdrop Contrast,
    /// Floating Text Scale, Floating Numbers, Compass).
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class GameSettings
    {
        public const int BaseReferenceWidth  = 1920;
        public const int BaseReferenceHeight = 1080;

        private const string KMasterVol    = "boars_set_master";
        private const string KMusicVol     = "boars_set_music";
        private const string KAmbVol       = "boars_set_ambient";
        private const string KSfxVol       = "boars_set_sfx";
        private const string KUiVol        = "boars_set_ui";
        private const string KMuteUnfocus  = "boars_set_mute_unfocus";

        private const string KFullMode     = "boars_set_fullmode";
        private const string KResW         = "boars_set_resw";
        private const string KResH         = "boars_set_resh";
        private const string KVSync        = "boars_set_vsync";
        private const string KFpsCap       = "boars_set_fpscap";
        private const string KRenderScale  = "boars_set_rscale";
        private const string KMsaa         = "boars_set_msaa";
        private const string KShadow       = "boars_set_shadow";
        private const string KDrawDist     = "boars_set_drawdist";
        private const string KBloom        = "boars_set_bloom";
        private const string KVignette     = "boars_set_vignette";

        private const string KMouseSens    = "boars_set_sens";
        private const string KInvertY      = "boars_set_inverty";
        private const string KFov          = "boars_set_fov";
        private const string KCamDist      = "boars_set_camdist";
        private const string KShake        = "boars_set_shake";
        private const string KHitStop      = "boars_set_hitstop";

        private const string KUiScale      = "boars_set_uiscale";
        private const string KSmallBoost   = "boars_set_smallboost";
        private const string KHudBgAlpha   = "boars_set_hudbg";
        private const string KFloatScale   = "boars_set_floatscale";
        private const string KFloatNums    = "boars_set_floatnums";
        private const string KShowCompass  = "boars_set_compass";

        private static bool _appliedStartupDisplay;

        // ===== AUDIO =====
        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(KMasterVol, 1.0f);
            set { PlayerPrefs.SetFloat(KMasterVol, Mathf.Clamp01(value)); ApplyAudio(); }
        }
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(KMusicVol, 0.45f);
            set { PlayerPrefs.SetFloat(KMusicVol, Mathf.Clamp01(value)); ApplyAudio(); }
        }
        public static float AmbientVolume
        {
            get => PlayerPrefs.GetFloat(KAmbVol, 0.45f);
            set { PlayerPrefs.SetFloat(KAmbVol, Mathf.Clamp01(value)); ApplyAudio(); }
        }
        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(KSfxVol, 0.85f);
            set { PlayerPrefs.SetFloat(KSfxVol, Mathf.Clamp01(value)); ApplyAudio(); }
        }
        public static float UiVolume
        {
            get => PlayerPrefs.GetFloat(KUiVol, 0.80f);
            set { PlayerPrefs.SetFloat(KUiVol, Mathf.Clamp01(value)); ApplyAudio(); }
        }
        public static bool MuteWhenUnfocused
        {
            get => PlayerPrefs.GetInt(KMuteUnfocus, 1) == 1;
            set { PlayerPrefs.SetInt(KMuteUnfocus, value ? 1 : 0); ApplyAudio(); }
        }

        // ===== DISPLAY & GRAPHICS =====
        // 0 = Borderless Fullscreen, 1 = Exclusive Fullscreen, 2 = Windowed
        public static int FullscreenModeIndex
        {
            get => PlayerPrefs.GetInt(KFullMode, 0);
            set
            {
                int clamped = Mathf.Clamp(value, 0, 2);
                PlayerPrefs.SetInt(KFullMode, clamped);
                ApplyScreenModeAndResolution();
            }
        }
        public static bool Fullscreen
        {
            get => FullscreenModeIndex != 2;
            set => FullscreenModeIndex = value ? 0 : 2;
        }
        // 0 = Auto / Native optimal monitor resolution
        public static int ResolutionWidth
        {
            get => PlayerPrefs.GetInt(KResW, 0);
            set => PlayerPrefs.SetInt(KResW, Mathf.Max(0, value));
        }
        public static int ResolutionHeight
        {
            get => PlayerPrefs.GetInt(KResH, 0);
            set => PlayerPrefs.SetInt(KResH, Mathf.Max(0, value));
        }
        public static bool IsNativeResolutionSelected => ResolutionWidth <= 0 || ResolutionHeight <= 0;

        public static void SetResolution(int width, int height)
        {
            ResolutionWidth = width;
            ResolutionHeight = height;
            ApplyScreenModeAndResolution();
            ApplyUiScale();
        }

        public static Vector2Int GetNativeResolution()
        {
            var info = Screen.mainWindowDisplayInfo;
            if (info.width >= 800 && info.height >= 600)
                return new Vector2Int(info.width, info.height);
            if (Display.main != null && Display.main.systemWidth >= 800 && Display.main.systemHeight >= 600)
                return new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
            if (Screen.currentResolution.width >= 800 && Screen.currentResolution.height >= 600)
                return new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
            return new Vector2Int(1920, 1080);
        }

        public static Vector2Int GetRecommendedWindowedResolution()
        {
            var native = GetNativeResolution();
            int maxW = Mathf.RoundToInt(native.x * 0.85f);
            int maxH = Mathf.RoundToInt(native.y * 0.85f);

            Vector2Int[] candidates =
            {
                new Vector2Int(2560, 1440),
                new Vector2Int(1920, 1080),
                new Vector2Int(1600, 900),
                new Vector2Int(1366, 768),
                new Vector2Int(1280, 720)
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (candidates[i].x <= maxW && candidates[i].y <= maxH)
                    return candidates[i];
            }
            return new Vector2Int(Mathf.Max(1024, maxW), Mathf.Max(600, maxH));
        }

        public static List<Vector2Int> GetSupportedResolutions()
        {
            var seen = new HashSet<long>();
            var list = new List<Vector2Int>();

            // Index 0 sentinel = (0, 0) meaning Native/Optimal auto-detect
            list.Add(Vector2Int.zero);

            var native = GetNativeResolution();
            void TryAdd(int w, int h)
            {
                if (w < 1024 || h < 720) return;
                if (w > native.x || h > native.y) return;
                long key = ((long)w << 32) | (uint)h;
                if (seen.Add(key)) list.Add(new Vector2Int(w, h));
            }

            TryAdd(native.x, native.y);

            var sysRes = Screen.resolutions;
            if (sysRes != null)
            {
                for (int i = 0; i < sysRes.Length; i++)
                    TryAdd(sysRes[i].width, sysRes[i].height);
            }

            // Ensure common 16:9 / 16:10 options are present when within native bounds
            TryAdd(3840, 2160);
            TryAdd(2560, 1440);
            TryAdd(1920, 1200);
            TryAdd(1920, 1080);
            TryAdd(1600, 900);
            TryAdd(1366, 768);
            TryAdd(1280, 720);

            // Sort resolutions descending (keep Native sentinel at index 0)
            list.Sort(1, list.Count - 1, Comparer<Vector2Int>.Create((a, b) =>
            {
                int cmp = b.x.CompareTo(a.x);
                return cmp != 0 ? cmp : b.y.CompareTo(a.y);
            }));

            return list;
        }

        public static string GetActiveResolutionLabel()
        {
            var native = GetNativeResolution();
            if (IsNativeResolutionSelected)
            {
                if (FullscreenModeIndex == 2)
                {
                    var win = GetRecommendedWindowedResolution();
                    return $"Auto ({win.x}×{win.y})";
                }
                return $"Native ({native.x}×{native.y})";
            }
            return $"{ResolutionWidth}×{ResolutionHeight}";
        }

        public static void CycleResolution()
        {
            var list = GetSupportedResolutions();
            if (list.Count <= 1) return;

            int curIdx = 0;
            if (!IsNativeResolutionSelected)
            {
                for (int i = 1; i < list.Count; i++)
                {
                    if (list[i].x == ResolutionWidth && list[i].y == ResolutionHeight)
                    {
                        curIdx = i;
                        break;
                    }
                }
            }

            int nextIdx = (curIdx + 1) % list.Count;
            var next = list[nextIdx];
            SetResolution(next.x, next.y);
        }

        public static bool VSyncEnabled
        {
            get => PlayerPrefs.GetInt(KVSync, 1) == 1;
            set { PlayerPrefs.SetInt(KVSync, value ? 1 : 0); ApplyDisplay(); }
        }
        // 0=Uncapped, 30, 60, 120, 144
        public static int TargetFps
        {
            get => PlayerPrefs.GetInt(KFpsCap, 0);
            set { PlayerPrefs.SetInt(KFpsCap, value); ApplyDisplay(); }
        }
        public static float RenderScale
        {
            get => PlayerPrefs.GetFloat(KRenderScale, 1.0f);
            set { PlayerPrefs.SetFloat(KRenderScale, Mathf.Clamp(value, 0.6f, 1.25f)); ApplyGraphics(); }
        }
        // 1=Off, 2=2x, 4=4x
        public static int MsaaLevel
        {
            get => PlayerPrefs.GetInt(KMsaa, 2);
            set { PlayerPrefs.SetInt(KMsaa, value == 4 ? 4 : (value == 2 ? 2 : 1)); ApplyGraphics(); }
        }
        public static float ShadowDistance
        {
            get => PlayerPrefs.GetFloat(KShadow, 95f);
            set { PlayerPrefs.SetFloat(KShadow, Mathf.Clamp(value, 25f, 180f)); ApplyGraphics(); }
        }
        // 0=Standard, 1=Far (default), 2=Ultra
        public static int DrawDistanceLevel
        {
            get => PlayerPrefs.GetInt(KDrawDist, 1);
            set { PlayerPrefs.SetInt(KDrawDist, Mathf.Clamp(value, 0, 2)); ApplyGraphics(); }
        }
        public static bool BloomEnabled
        {
            get => PlayerPrefs.GetInt(KBloom, 1) == 1;
            set { PlayerPrefs.SetInt(KBloom, value ? 1 : 0); ApplyGraphics(); }
        }
        public static bool VignetteEnabled
        {
            get => PlayerPrefs.GetInt(KVignette, 1) == 1;
            set { PlayerPrefs.SetInt(KVignette, value ? 1 : 0); ApplyGraphics(); }
        }

        // ===== CONTROLS & CAMERA =====
        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(KMouseSens, 1.0f);
            set { PlayerPrefs.SetFloat(KMouseSens, Mathf.Clamp(value, 0.2f, 3.0f)); ApplyCamera(); }
        }
        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(KInvertY, 0) == 1;
            set { PlayerPrefs.SetInt(KInvertY, value ? 1 : 0); ApplyCamera(); }
        }
        public static float FieldOfView
        {
            get => PlayerPrefs.GetFloat(KFov, 58f);
            set { PlayerPrefs.SetFloat(KFov, Mathf.Clamp(value, 45f, 85f)); ApplyCamera(); }
        }
        public static float CameraDistance
        {
            get => PlayerPrefs.GetFloat(KCamDist, 6.8f);
            set { PlayerPrefs.SetFloat(KCamDist, Mathf.Clamp(value, 4.0f, 12.0f)); ApplyCamera(); }
        }
        public static float ScreenShakeIntensity
        {
            get => PlayerPrefs.GetFloat(KShake, 1.0f);
            set { PlayerPrefs.SetFloat(KShake, Mathf.Clamp(value, 0f, 1.5f)); }
        }
        public static bool HitStopEnabled
        {
            get => PlayerPrefs.GetInt(KHitStop, 1) == 1;
            set { PlayerPrefs.SetInt(KHitStop, value ? 1 : 0); }
        }

        // ===== INTERFACE & ACCESSIBILITY =====
        // 0.75 to 1.50 (75% - 150%), default 1.00 (100%)
        public static float UiScale
        {
            get => PlayerPrefs.GetFloat(KUiScale, 1.0f);
            set
            {
                float snapped = Mathf.Round(Mathf.Clamp(value, 0.75f, 1.50f) * 20f) / 20f;
                PlayerPrefs.SetFloat(KUiScale, snapped);
                ApplyUiScale();
                GameEvents.RaiseSettingsChanged();
            }
        }
        public static bool AutoSmallScreenBoost
        {
            get => PlayerPrefs.GetInt(KSmallBoost, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(KSmallBoost, value ? 1 : 0);
                ApplyUiScale();
                GameEvents.RaiseSettingsChanged();
            }
        }
        // 0.0 (pure zero-chrome) to 1.0 (solid dark pill backing behind HUD text)
        public static float HudBackdropOpacity
        {
            get => PlayerPrefs.GetFloat(KHudBgAlpha, 0.48f);
            set
            {
                PlayerPrefs.SetFloat(KHudBgAlpha, Mathf.Clamp01(value));
                GameEvents.RaiseSettingsChanged();
            }
        }
        // 0.75 to 1.60 (75% - 160%) scale for 3D-projected floating damage & loot popups
        public static float FloatingTextScale
        {
            get => PlayerPrefs.GetFloat(KFloatScale, 1.0f);
            set
            {
                float snapped = Mathf.Round(Mathf.Clamp(value, 0.75f, 1.60f) * 20f) / 20f;
                PlayerPrefs.SetFloat(KFloatScale, snapped);
                GameEvents.RaiseSettingsChanged();
            }
        }
        public static bool ShowFloatingNumbers
        {
            get => PlayerPrefs.GetInt(KFloatNums, 1) == 1;
            set { PlayerPrefs.SetInt(KFloatNums, value ? 1 : 0); GameEvents.RaiseSettingsChanged(); }
        }
        public static bool ShowCompass
        {
            get => PlayerPrefs.GetInt(KShowCompass, 1) == 1;
            set { PlayerPrefs.SetInt(KShowCompass, value ? 1 : 0); GameEvents.RaiseSettingsChanged(); }
        }

        public static void ResetToDefaults()
        {
            string[] keys =
            {
                KMasterVol, KMusicVol, KAmbVol, KSfxVol, KUiVol, KMuteUnfocus,
                KFullMode, KResW, KResH, KVSync, KFpsCap, KRenderScale, KMsaa, KShadow, KDrawDist, KBloom, KVignette,
                KMouseSens, KInvertY, KFov, KCamDist, KShake, KHitStop,
                KUiScale, KSmallBoost, KHudBgAlpha, KFloatScale, KFloatNums, KShowCompass
            };
            for (int i = 0; i < keys.Length; i++) PlayerPrefs.DeleteKey(keys[i]);
            PlayerPrefs.Save();
            _appliedStartupDisplay = false;
            ApplyAll();
        }

        public static void Save() => PlayerPrefs.Save();

        public static void ApplyAll()
        {
            ApplyAudio();
            ApplyDisplay();
            if (!_appliedStartupDisplay)
            {
                _appliedStartupDisplay = true;
                ApplyScreenModeAndResolution();
            }
            ApplyUiScale();
            ApplyCamera();
            ApplyGraphics();
            GameEvents.RaiseSettingsChanged();
        }

        public static void ApplyAudio()
        {
            float m = MasterVolume;
            var audio = Object.FindAnyObjectByType<ProceduralAudio>();
            if (audio != null)
                audio.SetVolumes(MusicVolume * m, SfxVolume * m, AmbientVolume * m, UiVolume * m);
            else
            {
                ProceduralAudio.MusicGain = MusicVolume * m;
                ProceduralAudio.SfxGain = SfxVolume * m;
                ProceduralAudio.AmbientGain = AmbientVolume * m;
                ProceduralAudio.UiGain = UiVolume * m;
            }
        }

        public static void ApplyDisplay()
        {
            QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;
            Application.targetFrameRate = VSyncEnabled ? -1 : (TargetFps > 0 ? TargetFps : -1);
        }

        public static void ApplyScreenModeAndResolution()
        {
            if (Application.isEditor) return;

            FullScreenMode mode = FullscreenModeIndex switch
            {
                1 => FullScreenMode.ExclusiveFullScreen,
                2 => FullScreenMode.Windowed,
                _ => FullScreenMode.FullScreenWindow
            };

            Vector2Int target;
            if (IsNativeResolutionSelected)
            {
                target = mode == FullScreenMode.Windowed
                    ? GetRecommendedWindowedResolution()
                    : GetNativeResolution();
            }
            else
            {
                var native = GetNativeResolution();
                target = new Vector2Int(
                    Mathf.Clamp(ResolutionWidth, 1024, native.x),
                    Mathf.Clamp(ResolutionHeight, 720, native.y));
            }

            if (Screen.width != target.x || Screen.height != target.y || Screen.fullScreenMode != mode)
                Screen.SetResolution(target.x, target.y, mode);
        }

        public static float GetEffectiveUiScale()
        {
            float scale = UiScale;
            if (AutoSmallScreenBoost && Screen.width > 0 && Screen.height > 0)
            {
                float screenRatio = Mathf.Min(
                    Screen.width / (float)BaseReferenceWidth,
                    Screen.height / (float)BaseReferenceHeight);
                if (screenRatio < 0.85f)
                {
                    float boost = Mathf.Clamp(0.85f / Mathf.Max(0.55f, screenRatio), 1.0f, 1.18f);
                    scale *= boost;
                }
            }
            return Mathf.Clamp(scale, 0.75f, 1.55f);
        }

        public static void ApplyUiScale()
        {
            float effective = GetEffectiveUiScale();
            int refW = Mathf.RoundToInt(BaseReferenceWidth / effective);
            int refH = Mathf.RoundToInt(BaseReferenceHeight / effective);
            var targetRef = new Vector2Int(refW, refH);

            var visited = new HashSet<PanelSettings>();
            var renderers = Object.FindObjectsByType<PanelRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                var ps = renderers[i] != null ? renderers[i].panelSettings : null;
                if (ps != null && visited.Add(ps))
                    ApplyScaleToPanelSettings(ps, targetRef);
            }

            var docs = Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < docs.Length; i++)
            {
                var ps = docs[i] != null ? docs[i].panelSettings : null;
                if (ps != null && visited.Add(ps))
                    ApplyScaleToPanelSettings(ps, targetRef);
            }
        }

        private static void ApplyScaleToPanelSettings(PanelSettings ps, Vector2Int targetRef)
        {
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            if (ps.referenceResolution != targetRef)
                ps.referenceResolution = targetRef;
        }

        public static void ApplyCamera()
        {
            float fov = FieldOfView;
            var vcam = Object.FindAnyObjectByType<CinemachineCamera>();
            if (vcam != null)
            {
                vcam.Lens.FieldOfView = fov;
                var orbital = vcam.GetComponent<CinemachineOrbitalFollow>();
                if (orbital != null) orbital.Radius = CameraDistance;
            }

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.fieldOfView = fov;
                mainCam.farClipPlane = DrawDistanceLevel switch
                {
                    0 => 550f,
                    2 => 1200f,
                    _ => 900f
                };
            }

            float sens = MouseSensitivity;
            float ySign = InvertY ? 1f : -1f;
            var axisCtrl = Object.FindAnyObjectByType<CinemachineInputAxisController>();
            if (axisCtrl != null && axisCtrl.Controllers != null)
            {
                for (int i = 0; i < axisCtrl.Controllers.Count; i++)
                {
                    var c = axisCtrl.Controllers[i];
                    if (c.Name == "Look Orbit X") c.Input.Gain = 1.0f * sens;
                    else if (c.Name == "Look Orbit Y") c.Input.Gain = ySign * sens;
                }
            }
        }

        public static void ApplyGraphics()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.shadowDistance = ShadowDistance;
                urp.renderScale = RenderScale;
                urp.msaaSampleCount = MsaaLevel;
            }

            var vol = Object.FindAnyObjectByType<Volume>();
            if (vol != null && vol.sharedProfile != null)
            {
                if (vol.sharedProfile.TryGet<Bloom>(out var bloom)) bloom.active = BloomEnabled;
                if (vol.sharedProfile.TryGet<Vignette>(out var vig)) vig.active = VignetteEnabled;
            }

            ApplyCamera();
            WorldSpawner.Instance?.ApplyDrawDistancePreset(DrawDistanceLevel);
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void RegisterEditorResetHook()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= HandleEditorPlayModeChanged;
            UnityEditor.EditorApplication.playModeStateChanged += HandleEditorPlayModeChanged;
        }

        private static void HandleEditorPlayModeChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.EnteredEditMode)
            {
                _appliedStartupDisplay = false;
                var ps = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/PanelSettings.asset");
                if (ps != null)
                {
                    var baseline = new Vector2Int(BaseReferenceWidth, BaseReferenceHeight);
                    if (ps.referenceResolution != baseline)
                        ps.referenceResolution = baseline;
                }
            }
        }
#endif
    }
}
