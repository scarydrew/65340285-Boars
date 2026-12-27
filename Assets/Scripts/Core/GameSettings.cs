using Incremental.Feel;
using Unity.Cinemachine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Incremental.Core
{
    /// <summary>
    /// Persistent game settings (Audio, Camera Sensitivity, FOV, Graphics Shadows, Fullscreen)
    /// backed by PlayerPrefs and applied live across the scene.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class GameSettings
    {
        private const string KeyMasterVol = "boars_set_master";
        private const string KeyMusicVol  = "boars_set_music";
        private const string KeyAmbVol    = "boars_set_ambient";
        private const string KeySfxVol    = "boars_set_sfx";
        private const string KeyMouseSens = "boars_set_sens";
        private const string KeyFov       = "boars_set_fov";
        private const string KeyShadow    = "boars_set_shadow";
        private const string KeyFull      = "boars_set_fullscreen";

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(KeyMasterVol, 1.0f);
            set { PlayerPrefs.SetFloat(KeyMasterVol, Mathf.Clamp01(value)); ApplyAudio(); }
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(KeyMusicVol, 0.24f);
            set { PlayerPrefs.SetFloat(KeyMusicVol, Mathf.Clamp01(value)); ApplyAudio(); }
        }

        public static float AmbientVolume
        {
            get => PlayerPrefs.GetFloat(KeyAmbVol, 0.26f);
            set { PlayerPrefs.SetFloat(KeyAmbVol, Mathf.Clamp01(value)); ApplyAudio(); }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(KeySfxVol, 0.85f);
            set { PlayerPrefs.SetFloat(KeySfxVol, Mathf.Clamp01(value)); ApplyAudio(); }
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(KeyMouseSens, 1.0f);
            set { PlayerPrefs.SetFloat(KeyMouseSens, Mathf.Clamp(value, 0.2f, 3.0f)); ApplyCamera(); }
        }

        public static float FieldOfView
        {
            get => PlayerPrefs.GetFloat(KeyFov, 55f);
            set { PlayerPrefs.SetFloat(KeyFov, Mathf.Clamp(value, 45f, 85f)); ApplyCamera(); }
        }

        public static float ShadowDistance
        {
            get => PlayerPrefs.GetFloat(KeyShadow, 65f);
            set { PlayerPrefs.SetFloat(KeyShadow, Mathf.Clamp(value, 20f, 140f)); ApplyGraphics(); }
        }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(KeyFull, Screen.fullScreen ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KeyFull, value ? 1 : 0);
                if (!Application.isEditor)
                    Screen.fullScreen = value;
            }
        }

        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey(KeyMasterVol);
            PlayerPrefs.DeleteKey(KeyMusicVol);
            PlayerPrefs.DeleteKey(KeyAmbVol);
            PlayerPrefs.DeleteKey(KeySfxVol);
            PlayerPrefs.DeleteKey(KeyMouseSens);
            PlayerPrefs.DeleteKey(KeyFov);
            PlayerPrefs.DeleteKey(KeyShadow);
            PlayerPrefs.DeleteKey(KeyFull);
            PlayerPrefs.Save();
            ApplyAll();
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }

        public static void ApplyAll()
        {
            ApplyAudio();
            ApplyCamera();
            ApplyGraphics();
            GameEvents.RaiseSettingsChanged();
        }

        public static void ApplyAudio()
        {
            float m = MasterVolume;
            var audio = Object.FindAnyObjectByType<ProceduralAudio>();
            if (audio != null)
                audio.SetVolumes(MusicVolume * m, SfxVolume * m, AmbientVolume * m);
            else
            {
                ProceduralAudio.MusicGain = MusicVolume * m;
                ProceduralAudio.SfxGain = SfxVolume * m;
                ProceduralAudio.AmbientGain = AmbientVolume * m;
            }
        }

        public static void ApplyCamera()
        {
            float fov = FieldOfView;
            var vcam = Object.FindAnyObjectByType<CinemachineCamera>();
            if (vcam != null)
                vcam.Lens.FieldOfView = fov;

            var mainCam = Camera.main;
            if (mainCam != null)
                mainCam.fieldOfView = fov;

            float sens = MouseSensitivity;
            var axisCtrl = Object.FindAnyObjectByType<CinemachineInputAxisController>();
            if (axisCtrl != null && axisCtrl.Controllers != null)
            {
                for (int i = 0; i < axisCtrl.Controllers.Count; i++)
                {
                    var c = axisCtrl.Controllers[i];
                    if (c.Name == "Look Orbit X") c.Input.Gain = 1.0f * sens;
                    else if (c.Name == "Look Orbit Y") c.Input.Gain = -1.0f * sens;
                }
            }
        }

        public static void ApplyGraphics()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                urp.shadowDistance = ShadowDistance;
        }
    }
}
