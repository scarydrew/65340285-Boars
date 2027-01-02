using Incremental.Core;
using Incremental.Progression;
using Incremental.World;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Drives dynamic night-time illumination for the live Player:
    /// - Flickering warm firelight whenever the Frontier Torch is held in hand.
    /// - Always-on hands-free Hip Lantern illumination across 4 escalating tiers
    ///   (Iron -> Brass -> Emberstone -> Sunforged), smoothly brightening from dusk into night
    ///   using a grounded hip glow + elevated wide-area fill light so huge radii stay smooth
    ///   without overexposing the hero.
    /// </summary>
    public sealed class PlayerLightController : MonoBehaviour
    {
        [Header("References")]
        public HeroEquipmentVisuals equipmentVisuals;
        public Transform hipLanternRoot;
        public Light torchLight;
        public Light lanternHipLight;
        public Light lanternAreaLight;

        private ThirdPersonController _tpc;
        private Quaternion _hipBaseLocalRot = Quaternion.identity;
        private bool _hipBaseCaptured;
        private float _flickerSeed;
        private float _swayPhase;
        private float _swayAmp;

        private void Awake()
        {
            _flickerSeed = Random.Range(0f, 100f);
            if (equipmentVisuals == null) equipmentVisuals = GetComponent<HeroEquipmentVisuals>();
            _tpc = GetComponent<ThirdPersonController>();
        }

        private void Start()
        {
            if (hipLanternRoot != null)
            {
                _hipBaseLocalRot = hipLanternRoot.localRotation;
                _hipBaseCaptured = true;
            }
            ApplyLightsImmediate();
        }

        private void OnEnable()
        {
            GameEvents.OnEquipmentChanged += ApplyLightsImmediate;
            GameEvents.OnToolEquipped += HandleToolChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnEquipmentChanged -= ApplyLightsImmediate;
            GameEvents.OnToolEquipped -= HandleToolChanged;
        }

        private void HandleToolChanged(string _) => ApplyLightsImmediate();

        public void ApplyLightsImmediate()
        {
            UpdateLights(0f);
        }

        private void Update()
        {
            UpdateLights(Time.deltaTime);
            UpdateHipLanternSway(Time.deltaTime);
        }

        private void UpdateLights(float dt)
        {
            float night = DayNightController.Instance != null
                ? Mathf.Clamp01(DayNightController.Instance.NightFactor)
                : 0f;

            // Smooth dusk ramp so lanterns and torches kick in warmly as the sun dips below the horizon
            float nightRamp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(night * 1.25f));

            // 1. Held Frontier Torch light (ONLY active while the Torch is visibly held in hand!)
            bool torchHeld = equipmentVisuals != null
                             && !equipmentVisuals.isPaperdollPreview
                             && equipmentVisuals.weaponTorch != null
                             && equipmentVisuals.weaponTorch.activeInHierarchy;

            if (torchLight != null)
            {
                if (torchLight.enabled != torchHeld)
                    torchLight.enabled = torchHeld;

                if (torchHeld)
                {
                    float wave = Mathf.PerlinNoise(Time.time * 6.4f, _flickerSeed);
                    float flicker = Mathf.Lerp(0.86f, 1.16f, wave);
                    torchLight.color = new Color(1.00f, 0.64f, 0.24f);
                    torchLight.intensity = Mathf.Lerp(2.0f, 7.6f, nightRamp) * flicker;
                    torchLight.range = Mathf.Lerp(10.0f, 18.5f, nightRamp);
                }
            }

            // 2. Always-On Hip Lantern lights (4 escalating tiers: Small -> Medium -> Large -> Very Large!)
            int lanternTier = ResolveEquippedLanternTier();
            bool hasLantern = lanternTier > 0 && (equipmentVisuals == null || !equipmentVisuals.isPaperdollPreview);

            if (!hasLantern)
            {
                if (lanternHipLight != null && lanternHipLight.enabled) lanternHipLight.enabled = false;
                if (lanternAreaLight != null && lanternAreaLight.enabled) lanternAreaLight.enabled = false;
                return;
            }

            float lWave = Mathf.PerlinNoise(Time.time * 3.8f, _flickerSeed + 17.3f);
            float lFlicker = Mathf.Lerp(0.94f, 1.06f, lWave);

            Color col;
            float hipDayInt, hipNightInt, hipDayRange, hipNightRange;
            float areaNightInt, areaNightRange, areaHeight;

            switch (lanternTier)
            {
                case 1: // Iron Hip Lantern — small cozy pool (~14m)
                    col = new Color(1.00f, 0.72f, 0.36f);
                    hipDayInt = 0.7f; hipNightInt = 4.2f; hipDayRange = 5.5f; hipNightRange = 14.0f;
                    areaNightInt = 1.8f; areaNightRange = 15.0f; areaHeight = 2.4f;
                    break;
                case 2: // Brass Oil Lantern — medium clear clearing (~26m)
                    col = new Color(1.00f, 0.80f, 0.46f);
                    hipDayInt = 0.9f; hipNightInt = 5.6f; hipDayRange = 6.5f; hipNightRange = 22.0f;
                    areaNightInt = 4.8f; areaNightRange = 28.0f; areaHeight = 3.8f;
                    break;
                case 3: // Emberstone Beacon Lantern — large bright frontier circle (~44m)
                    col = new Color(1.00f, 0.88f, 0.64f);
                    hipDayInt = 1.1f; hipNightInt = 6.5f; hipDayRange = 7.5f; hipNightRange = 28.0f;
                    areaNightInt = 11.5f; areaNightRange = 46.0f; areaHeight = 5.8f;
                    break;
                default: // Sunforged Solar Lantern — massive radiant visibility (~72m)
                    col = new Color(1.00f, 0.94f, 0.78f);
                    hipDayInt = 1.3f; hipNightInt = 7.2f; hipDayRange = 8.5f; hipNightRange = 34.0f;
                    areaNightInt = 26.0f; areaNightRange = 76.0f; areaHeight = 8.5f;
                    break;
            }

            if (lanternHipLight != null)
            {
                if (!lanternHipLight.enabled) lanternHipLight.enabled = true;
                lanternHipLight.color = col;
                lanternHipLight.intensity = Mathf.Lerp(hipDayInt, hipNightInt, nightRamp) * lFlicker;
                lanternHipLight.range = Mathf.Lerp(hipDayRange, hipNightRange, nightRamp);
            }

            if (lanternAreaLight != null)
            {
                bool enableArea = nightRamp > 0.02f;
                if (lanternAreaLight.enabled != enableArea) lanternAreaLight.enabled = enableArea;
                if (enableArea)
                {
                    lanternAreaLight.transform.localPosition = new Vector3(0f, areaHeight, 0f);
                    lanternAreaLight.color = col;
                    lanternAreaLight.intensity = areaNightInt * nightRamp * Mathf.Lerp(0.97f, 1.03f, lWave);
                    lanternAreaLight.range = areaNightRange;
                }
            }
        }

        private void UpdateHipLanternSway(float dt)
        {
            if (hipLanternRoot == null || !_hipBaseCaptured) return;
            if (!hipLanternRoot.gameObject.activeInHierarchy) return;

            float speed = _tpc != null ? _tpc.CurrentPlanarSpeed : 0f;
            float targetAmp = Mathf.Clamp01(speed / 9.5f);
            _swayAmp = Mathf.MoveTowards(_swayAmp, targetAmp, dt * 5.0f);
            _swayPhase += dt * Mathf.Lerp(2.0f, 8.5f, _swayAmp);

            float swayPitch = Mathf.Sin(_swayPhase) * Mathf.Lerp(1.8f, 11.5f, _swayAmp) - _swayAmp * 6.0f;
            float swayRoll = Mathf.Cos(_swayPhase * 0.5f) * Mathf.Lerp(1.2f, 5.5f, _swayAmp);
            hipLanternRoot.localRotation = _hipBaseLocalRot * Quaternion.Euler(swayPitch, 0f, swayRoll);
        }

        public static int ResolveEquippedLanternTier()
        {
            var state = GameState.Instance;
            if (state == null) return 0;
            string id = state.GetEquippedGearIdInSlot(GameState.SlotLantern);
            if (string.IsNullOrEmpty(id)) return 0;
            return id switch
            {
                GearCatalog.LanternIron => 1,
                GearCatalog.LanternBrass => 2,
                GearCatalog.LanternEmberstone => 3,
                GearCatalog.LanternSunforged => 4,
                _ => 0
            };
        }
    }
}
