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
                bool upgraded = GameState.Instance != null &&
                                GameState.Instance.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit);
                float mult = (upgraded ? 1.25f : 1f) * NightBoostMultiplier;
                fireLight.intensity = _baseLightIntensity * mult * Mathf.Lerp(0.84f, 1.18f, wave);
            }

            if (flameVisual != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 8.5f) * 0.12f;
                flameVisual.localScale = new Vector3(0.42f * pulse, 0.65f * (1f + Mathf.Cos(Time.time * 11f) * 0.15f), 0.42f * pulse);
                flameVisual.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
            }

            if (roastingSpitRotisserie != null && roastingSpitVisual != null && roastingSpitVisual.activeSelf)
            {
                roastingSpitRotisserie.Rotate(34f * Time.deltaTime, 0f, 0f, Space.Self);
            }

            if (_vitals == null)
                _vitals = FindAnyObjectByType<PlayerVitals>();

            if (_vitals == null) return;

            float radius = StatCalculator.GetCampfireRadius(GameState.Instance);
            Vector3 diff = _vitals.transform.position - transform.position;
            diff.y = 0f;
            bool inside = diff.sqrMagnitude <= radius * radius;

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
            bool hasSpit = GameState.Instance != null &&
                           GameState.Instance.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit);

            if (roastingSpitVisual != null)
                roastingSpitVisual.SetActive(hasSpit);

            if (auraRing != null)
            {
                float radius = StatCalculator.GetCampfireRadius(GameState.Instance);
                auraRing.localScale = new Vector3(radius * 2f, 0.03f, radius * 2f);
            }
        }
    }
}
