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

            // Force per-pixel URP lighting so player torch & lantern lights are NEVER culled by camp lights!
            if (torchLight != null) torchLight.renderMode = LightRenderMode.ForcePixel;
            if (lanternHipLight != null) lanternHipLight.renderMode = LightRenderMode.ForcePixel;
            if (lanternAreaLight != null) lanternAreaLight.renderMode = LightRenderMode.ForcePixel;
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
                    float flicker = Mathf.Lerp(0.88f, 1.14f, wave);
                    torchLight.color = new Color(1.00f, 0.64f, 0.24f);
                    torchLight.intensity = Mathf.Lerp(3.5f, 22.0f, nightRamp) * flicker;
                    torchLight.range = Mathf.Lerp(12.0f, 26.0f, nightRamp);
                }
            }

            // 2. Always-On Hip Lantern lights (4 escalating tiers calibrated for URP physical inverse-square falloff!)
            //    Rank 1 (Iron):       clear ~16m pool around hero
            //    Rank 2 (Brass):      bright ~24-26m clearing around hero (vividly lights >= 20m!)
            //    Rank 3 (Emberstone): expansive ~44m frontier beacon
            //    Rank 4 (Sunforged):  massive ~72m+ solar illumination
            int lanternTier = ResolveEquippedLanternTier();
            bool hasLantern = lanternTier > 0 && (equipmentVisuals == null || !equipmentVisuals.isPaperdollPreview);

            if (!hasLantern)
            {
                if (lanternHipLight != null && lanternHipLight.enabled) lanternHipLight.enabled = false;

                // When wielding the Frontier Torch without a Hip Lantern, give it a warm overhead bounce pool too!
                if (lanternAreaLight != null)
                {
                    bool enableTorchFill = torchHeld && nightRamp > 0.02f;
                    if (lanternAreaLight.enabled != enableTorchFill) lanternAreaLight.enabled = enableTorchFill;
                    if (enableTorchFill)
                    {
                        float tWave = Mathf.PerlinNoise(Time.time * 5.2f, _flickerSeed + 9.1f);
                        lanternAreaLight.transform.localPosition = new Vector3(0f, 4.5f, 0f);
                        lanternAreaLight.color = new Color(1.00f, 0.68f, 0.30f);
                        lanternAreaLight.intensity = 42.0f * nightRamp * Mathf.Lerp(0.92f, 1.08f, tWave);
                        lanternAreaLight.range = 30.0f;
                    }
                }
                return;
            }

            float lWave = Mathf.PerlinNoise(Time.time * 3.8f, _flickerSeed + 17.3f);
            float lFlicker = Mathf.Lerp(0.95f, 1.05f, lWave);

            Color col;
            float hipDayInt, hipNightInt, hipDayRange, hipNightRange;
            float areaNightInt, areaNightRange, areaHeight;

            switch (lanternTier)
            {
                case 1: // Iron Hip Lantern (Rank 1) — warm ~16m clear circle around hero
                    col = new Color(1.00f, 0.76f, 0.40f);
                    hipDayInt = 1.4f; hipNightInt = 14.0f; hipDayRange = 7.0f; hipNightRange = 20.0f;
                    areaNightInt = 58.0f; areaNightRange = 32.0f; areaHeight = 5.0f;
                    break;
                case 2: // Brass Oil Lantern (Rank 2) — vividly illuminates 20–26m+ around the player!
                    col = new Color(1.00f, 0.84f, 0.52f);
                    hipDayInt = 1.8f; hipNightInt = 20.0f; hipDayRange = 8.5f; hipNightRange = 28.0f;
                    areaNightInt = 195.0f; areaNightRange = 52.0f; areaHeight = 7.8f;
                    break;
                case 3: // Emberstone Beacon Lantern (Rank 3) — bright ~44m wide frontier clearing
                    col = new Color(1.00f, 0.90f, 0.68f);
                    hipDayInt = 2.2f; hipNightInt = 26.0f; hipDayRange = 10.0f; hipNightRange = 38.0f;
                    areaNightInt = 480.0f; areaNightRange = 82.0f; areaHeight = 11.5f;
                    break;
                default: // Sunforged Solar Lantern (Rank 4) — massive ~72m+ sunlit night visibility!
                    col = new Color(1.00f, 0.95f, 0.82f);
                    hipDayInt = 2.6f; hipNightInt = 32.0f; hipDayRange = 12.0f; hipNightRange = 48.0f;
                    areaNightInt = 1200.0f; areaNightRange = 130.0f; areaHeight = 16.5f;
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
