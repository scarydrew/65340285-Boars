using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Starter Campfire restoration sanctuary.
    /// Restores Stamina rapidly when the player stands near the fire (and Health/Mana later),
    /// flickers warmly, and reveals the Roasting Spit upgrade visual when purchased at the Tent.
    /// </summary>
    public sealed class CampfireSanctuary : MonoBehaviour
    {
        [Header("Visuals")]
        public Light fireLight;
        public Transform flameVisual;
        public Transform auraRing;
        public GameObject roastingSpitVisual;
        public Transform roastingSpitRotisserie;
        public ParticleSystem emberParticles;

        private PlayerVitals _vitals;
        private float _baseLightIntensity = 3.2f;
        private float _flickerSeed;
        private bool _playerInside;
        private bool _hasSpitUpgrade;
        private float _campfireRadiusSq = 6.5f * 6.5f;

        public float NightBoostMultiplier { get; set; } = 1.0f;

        private void Awake()
        {
            _flickerSeed = Random.Range(0f, 50f);
            if (fireLight != null)
                _baseLightIntensity = fireLight.intensity;
        }

        private void OnEnable()
        {
            GameEvents.OnCampUpgraded += RefreshCampfireUpgrades;
        }

        private void OnDisable()
        {
            GameEvents.OnCampUpgraded -= RefreshCampfireUpgrades;
        }

        private void Start()
        {
            _vitals = FindAnyObjectByType<PlayerVitals>();
            RefreshCampfireUpgrades(string.Empty);
        }

        private void Update()
        {
            // Warm cozy flicker
            if (fireLight != null)
            {
                float wave = Mathf.PerlinNoise(Time.time * 4.5f, _flickerSeed);
                float mult = (_hasSpitUpgrade ? 1.25f : 1f) * NightBoostMultiplier;
                fireLight.intensity = _baseLightIntensity * mult * Mathf.Lerp(0.84f, 1.18f, wave);
            }

            if (flameVisual != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 8.5f) * 0.12f;
                flameVisual.localScale = new Vector3(0.42f * pulse, 0.65f * (1f + Mathf.Cos(Time.time * 11f) * 0.15f), 0.42f * pulse);
                flameVisual.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
            }

            if (roastingSpitRotisserie != null && _hasSpitUpgrade)
            {
                roastingSpitRotisserie.Rotate(34f * Time.deltaTime, 0f, 0f, Space.Self);
            }

            if (_vitals == null)
                _vitals = PlayerVitals.Instance;

            if (_vitals == null) return;

            Vector3 diff = _vitals.transform.position - transform.position;
            diff.y = 0f;
            bool inside = diff.sqrMagnitude <= _campfireRadiusSq;

            if (inside != _playerInside)
            {
                _playerInside = inside;
                _vitals.SetRestingAtCampfire(inside);
            }

            if (inside)
                _vitals.RestoreAtCampfire(Time.deltaTime);
        }

        private void RefreshCampfireUpgrades(string _)
        {
            _hasSpitUpgrade = GameState.Instance != null &&
                              GameState.Instance.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit);

            if (roastingSpitVisual != null)
                roastingSpitVisual.SetActive(_hasSpitUpgrade);

            float radius = StatCalculator.GetCampfireRadius(GameState.Instance);
            _campfireRadiusSq = radius * radius;

            // Keep ground aura ring subtle around the fire itself while recovery covers nearly the entire camp!
            if (auraRing != null)
            {
                float visualRad = Mathf.Min(radius, 7.5f);
                auraRing.localScale = new Vector3(visualRad * 2f, 0.03f, visualRad * 2f);
            }
        }
    }
}
