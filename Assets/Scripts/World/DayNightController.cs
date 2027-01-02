using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Incremental.World
{
    /// <summary>
    /// Stylized 24-hour Day/Night & Lighting Controller with live Dev Tools overrides:
    /// - Drives sun elevation/color/intensity, trilight ambient, fog color/density, skybox exposure,
    ///   URP post-processing exposure/bloom, and automatic Campfire warm glow boost at night!
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class DayNightController : MonoBehaviour
    {
        public static DayNightController Instance { get; private set; }

        [Header("Scene Lighting References")]
        public Light sunLight;
        public Volume globalVolume;
        public CampfireSanctuary campfireSanctuary;

        [Header("Day / Night Cycle")]
        [SerializeField, Range(0f, 24f)] private float timeOfDay = 10.5f;
        [SerializeField] private bool autoCycle = true;
        [SerializeField] private float baseHoursPerSecond = 0.0167f; // 1 real min = 1 game hour (24-min full day)
        [SerializeField] private float cycleSpeedMultiplier = 1.0f;

        [Header("Dev Tools Overrides")]
        [SerializeField] private float sunIntensityMultiplier = 1.0f;
        [SerializeField] private float fogDensityMultiplier = 1.0f;
        [SerializeField] private float exposureOffset = 0f;
        [SerializeField] private float shadowStrength = 0.68f;
        [SerializeField] private float sunYawOffset = -32f;

        private ColorAdjustments _colorAdjustments;
        private Bloom _bloom;
        private Material _runtimeSkybox;
        private bool _skyHasExposure;
        private bool _skyHasTint;
        private float _autoCycleApplyTimer;
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private static readonly int TintId     = Shader.PropertyToID("_Tint");
        private float _baseFireIntensity = 4.6f;

        public float TimeOfDay => timeOfDay;
        public float DayFactor { get; private set; } = 1f;
        public float NightFactor => 1f - DayFactor;
        public bool AutoCycle { get => autoCycle; set => autoCycle = value; }
        public float CycleSpeedMultiplier { get => cycleSpeedMultiplier; set => cycleSpeedMultiplier = Mathf.Clamp(value, 0.1f, 60f); }
        public float SunIntensityMultiplier { get => sunIntensityMultiplier; set { sunIntensityMultiplier = Mathf.Clamp(value, 0f, 3f); ApplyLighting(); } }
        public float FogDensityMultiplier { get => fogDensityMultiplier; set { fogDensityMultiplier = Mathf.Clamp(value, 0f, 4f); ApplyLighting(); } }
        public float ExposureOffset { get => exposureOffset; set { exposureOffset = Mathf.Clamp(value, -2f, 2f); ApplyLighting(); } }
        public float ShadowStrength { get => shadowStrength; set { shadowStrength = Mathf.Clamp01(value); ApplyLighting(); } }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (sunLight == null) sunLight = RenderSettings.sun;
            if (globalVolume == null) globalVolume = FindAnyObjectByType<Volume>();
            if (campfireSanctuary == null) campfireSanctuary = FindAnyObjectByType<CampfireSanctuary>();

            if (campfireSanctuary != null && campfireSanctuary.fireLight != null)
                _baseFireIntensity = campfireSanctuary.fireLight.intensity;

            if (globalVolume != null && globalVolume.sharedProfile != null)
            {
                globalVolume.sharedProfile.TryGet(out _colorAdjustments);
                globalVolume.sharedProfile.TryGet(out _bloom);
            }

            // Instance skybox material at runtime so live exposure/tint edits never dirty the asset on disk!
            if (RenderSettings.skybox != null)
            {
                _runtimeSkybox = new Material(RenderSettings.skybox);
                _skyHasExposure = _runtimeSkybox.HasProperty(ExposureId);
                _skyHasTint = _runtimeSkybox.HasProperty(TintId);
                RenderSettings.skybox = _runtimeSkybox;
            }

            ApplyLighting();
        }

        private void OnDestroy()
        {
            if (_runtimeSkybox != null)
            {
                Destroy(_runtimeSkybox);
                _runtimeSkybox = null;
            }
        }

        private void Update()
        {
            if (autoCycle && Time.timeScale > 0.001f)
            {
                float dt = Time.deltaTime;
                timeOfDay = (timeOfDay + dt * baseHoursPerSecond * cycleSpeedMultiplier) % 24f;
                // Throttle smooth 24-minute cycle lighting writes to ~15 Hz (manual sliders still apply immediately!)
                _autoCycleApplyTimer += dt;
                if (_autoCycleApplyTimer >= 0.066f)
                {
                    _autoCycleApplyTimer = 0f;
                    ApplyLighting();
                }
            }
        }

        public void SetTimeOfDay(float hours)
        {
            timeOfDay = Mathf.Repeat(hours, 24f);
            ApplyLighting();
        }

        public void ResetLightingOverrides()
        {
            sunIntensityMultiplier = 1.0f;
            fogDensityMultiplier = 1.0f;
            exposureOffset = 0f;
            shadowStrength = 0.68f;
            cycleSpeedMultiplier = 1.0f;
            ApplyLighting();
        }

        public string FormatClock()
        {
            int h = Mathf.FloorToInt(timeOfDay) % 24;
            int m = Mathf.FloorToInt((timeOfDay - Mathf.Floor(timeOfDay)) * 60f);
            return $"{h:00}:{m:00}";
        }

        public void ApplyLighting()
        {
            // Normalized sun arc: 6:00 sunrise (0 deg), 12:00 zenith (62 deg), 18:00 sunset (180 deg)
            float dayPhase = (timeOfDay - 6f) / 24f; // 0 at 6am, 0.25 at noon, 0.5 at 6pm, 0.75 at midnight
            float sunElevRad = dayPhase * Mathf.PI * 2f;
            float sunHeight = Mathf.Sin(sunElevRad); // +1 noon, 0 dawn/dusk, -1 midnight

            // Daylight factor 0 (night) -> 1 (full day), plus warm golden hour bell around dawn & dusk
            float dayFactor = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((sunHeight + 0.14f) / 0.45f));
            DayFactor = dayFactor;
            float goldenHour = Mathf.Clamp01(1f - Mathf.Abs(sunHeight - 0.08f) / 0.28f);

            // Keep stylized directional light angled cleanly (moonlight angle at night so terrain still has depth!)
            if (sunLight != null)
            {
                float pitch = sunHeight >= -0.05f
                    ? Mathf.Lerp(10f, 58f, Mathf.Clamp01(sunHeight))
                    : Mathf.Lerp(14f, 44f, Mathf.Clamp01(-sunHeight));
                float yaw = sunYawOffset + (timeOfDay - 10.5f) * 11f;
                sunLight.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

                Color daySun    = new Color(1.00f, 0.94f, 0.82f);
                Color goldenSun = new Color(1.00f, 0.66f, 0.36f);
                Color moonLight = new Color(0.54f, 0.68f, 0.96f);

                Color lightCol = Color.Lerp(moonLight, daySun, dayFactor);
                lightCol = Color.Lerp(lightCol, goldenSun, goldenHour * 0.72f);
                sunLight.color = lightCol;

                float baseInt = Mathf.Lerp(0.42f, 1.44f, dayFactor);
                sunLight.intensity = baseInt * sunIntensityMultiplier;
                sunLight.shadowStrength = Mathf.Lerp(0.42f, shadowStrength, dayFactor);
            }

            // Ambient Trilight colors
            Color skyDay     = new Color(0.62f, 0.78f, 0.96f);
            Color skyGolden  = new Color(0.84f, 0.58f, 0.46f);
            Color skyNight   = new Color(0.14f, 0.20f, 0.34f);

            Color eqDay      = new Color(0.76f, 0.78f, 0.74f);
            Color eqGolden   = new Color(0.86f, 0.62f, 0.44f);
            Color eqNight    = new Color(0.16f, 0.20f, 0.30f);

            Color gndDay     = new Color(0.36f, 0.31f, 0.24f);
            Color gndNight   = new Color(0.10f, 0.11f, 0.16f);

            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(skyNight, skyDay, dayFactor), skyGolden, goldenHour * 0.55f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(eqNight, eqDay, dayFactor), eqGolden, goldenHour * 0.62f);
            RenderSettings.ambientGroundColor = Color.Lerp(gndNight, gndDay, dayFactor);

            // Fog color & density
            Color fogDay    = new Color(0.76f, 0.85f, 0.90f);
            Color fogGolden = new Color(0.88f, 0.62f, 0.44f);
            Color fogNight  = new Color(0.10f, 0.14f, 0.24f);

            RenderSettings.fogColor = Color.Lerp(Color.Lerp(fogNight, fogDay, dayFactor), fogGolden, goldenHour * 0.65f);
            float baseFog = Mathf.Lerp(0.0058f, 0.0044f, dayFactor);
            RenderSettings.fogDensity = baseFog * fogDensityMultiplier;

            // Runtime Skybox exposure & tint
            if (_runtimeSkybox != null)
            {
                if (_skyHasExposure)
                    _runtimeSkybox.SetFloat(ExposureId, Mathf.Lerp(0.28f, 1.12f, dayFactor) * Mathf.Pow(2f, exposureOffset * 0.5f));
                if (_skyHasTint)
                {
                    Color tint = Color.Lerp(new Color(0.28f, 0.34f, 0.54f), new Color(0.55f, 0.55f, 0.55f), dayFactor);
                    tint = Color.Lerp(tint, new Color(0.76f, 0.52f, 0.40f), goldenHour * 0.55f);
                    _runtimeSkybox.SetColor(TintId, tint);
                }
            }

            // Post-Processing exposure & subtle night bloom boost
            if (_colorAdjustments != null)
            {
                _colorAdjustments.postExposure.overrideState = true;
                _colorAdjustments.postExposure.value = exposureOffset;
            }
            if (_bloom != null)
            {
                _bloom.intensity.overrideState = true;
                _bloom.intensity.value = Mathf.Lerp(0.42f, 0.26f, dayFactor);
            }

            // Make the Starter Campfire feel extra cozy & bright at dusk/night!
            if (campfireSanctuary != null && campfireSanctuary.fireLight != null)
            {
                float nightBoost = Mathf.Lerp(1.65f, 1.0f, dayFactor);
                campfireSanctuary.NightBoostMultiplier = nightBoost;
                campfireSanctuary.fireLight.range = Mathf.Lerp(26f, 18f, dayFactor);
            }
        }
    }
}
