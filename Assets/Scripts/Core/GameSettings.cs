using Incremental.Feel;
using Incremental.World;
using Unity.Cinemachine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Incremental.Core
{
    /// <summary>
    /// Comprehensive modern PC game settings backed by PlayerPrefs and applied live:
    /// Audio (Master/Music/Ambient/SFX/UI/MuteUnfocused), Display & Graphics (Fullscreen mode, VSync,
    /// FPS cap, Render Scale, MSAA, Shadow Distance, Draw Distance preset, Bloom, Vignette),
    /// Controls & Camera (Sensitivity, Invert Y, FOV, Camera Distance, Screen Shake, Hit-Stop),
    /// and Gameplay/UI (Floating Numbers, Compass).
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class GameSettings
    {
        private const string KMasterVol    = "boars_set_master";
        private const string KMusicVol     = "boars_set_music";
        private const string KAmbVol       = "boars_set_ambient";
        private const string KSfxVol       = "boars_set_sfx";
        private const string KUiVol        = "boars_set_ui";
        private const string KMuteUnfocus  = "boars_set_mute_unfocus";

        private const string KFullMode     = "boars_set_fullmode";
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

        private const string KFloatNums    = "boars_set_floatnums";
        private const string KShowCompass  = "boars_set_compass";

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
                PlayerPrefs.SetInt(KFullMode, Mathf.Clamp(value, 0, 2));
                if (!Application.isEditor)
                {
                    Screen.fullScreenMode = value switch
                    {
                        1 => FullScreenMode.ExclusiveFullScreen,
                        2 => FullScreenMode.Windowed,
                        _ => FullScreenMode.FullScreenWindow
                    };
                }
            }
        }
        public static bool Fullscreen
        {
            get => FullscreenModeIndex != 2;
            set => FullscreenModeIndex = value ? 0 : 2;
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

        // ===== GAMEPLAY & UI =====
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
                KFullMode, KVSync, KFpsCap, KRenderScale, KMsaa, KShadow, KDrawDist, KBloom, KVignette,
                KMouseSens, KInvertY, KFov, KCamDist, KShake, KHitStop, KFloatNums, KShowCompass
            };
            for (int i = 0; i < keys.Length; i++) PlayerPrefs.DeleteKey(keys[i]);
            PlayerPrefs.Save();
            ApplyAll();
        }

        public static void Save() => PlayerPrefs.Save();

        public static void ApplyAll()
        {
            ApplyAudio();
            ApplyDisplay();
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
    }
}
