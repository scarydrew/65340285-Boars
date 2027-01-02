using Incremental.Core;
using Incremental.Progression;
using Incremental.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incremental.Player
{
    /// <summary>
    /// Hunter's Boar-Sense Horn ([G]):
    /// - Unlocked & upgradable via Camp Tent (UpgradeCatalog.CampBoarTracker, Ranks 1–9: 180s down to 20s CD).
    /// - Pressing [G] locates the exact closest remaining wild boar anywhere across all 5,041 chunks
    ///   of the 2.84 km Grand Frontier and launches a glowing golden spirit wisp (NS_FX_Projectile_Fire)
    ///   gliding 15 meters over 3 seconds in that exact direction!
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class BoarTrackerController : MonoBehaviour
    {
        public static BoarTrackerController Instance { get; private set; }

        [Header("Golden Spirit Wisp VFX (NS_FX_Projectile_Fire)")]
        public GameObject wispPrefab;
        [SerializeField] private float travelDistanceMeters = 15f;
        [SerializeField] private float travelDurationSeconds = 3.0f;
        [SerializeField] private float wispHoverHeight = 1.45f;
        [SerializeField] private float wispScale = 1.65f;

        private bool _isTracking;
        private Vector3 _trackedWorldPos;
        private float _trackingBeaconRemaining;
        private float _beaconRefreshTimer;
        private float _cooldownRemaining;
        private const float TrackingBeaconDuration = 45.0f;

        private GameObject _activeWisp;
        private Light _activeWispLight;
        private Vector3 _flightStartXZ;
        private Vector3 _flightDirXZ;
        private float _flightDistance;
        private float _flightElapsed;
        private bool _wispFlying;

        private ActiveMenu _activeMenu = ActiveMenu.Title;
        private bool _devToolsOpen;

        public bool IsTracking => _isTracking;
        public Vector3 TrackedWorldPos => _trackedWorldPos;
        public float CooldownRemaining => _cooldownRemaining;

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.OnMenuStateChanged += HandleMenuChanged;
            GameEvents.OnDevToolsToggled += HandleDevTools;
        }

        private void OnDisable()
        {
            GameEvents.OnMenuStateChanged -= HandleMenuChanged;
            GameEvents.OnDevToolsToggled -= HandleDevTools;
            CleanupActiveWispImmediate();
        }

        private void Update()
        {
            if (_cooldownRemaining > 0f)
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - Time.deltaTime);

            if (_activeMenu == ActiveMenu.None && !_devToolsOpen && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
                TriggerBoarPing();

            // Keep compass beacon locked onto the distant boar while running toward it!
            if (_isTracking && !_wispFlying)
            {
                _trackingBeaconRemaining -= Time.deltaTime;
                _beaconRefreshTimer += Time.deltaTime;
                Vector2 toTarget = new Vector2(_trackedWorldPos.x - transform.position.x, _trackedWorldPos.z - transform.position.z);
                float curDist = toTarget.magnitude;

                if (_trackingBeaconRemaining <= 0f || curDist <= 10.0f)
                {
                    _isTracking = false;
                    GameEvents.RaiseBoarTrackerChanged(false, Vector3.zero, 0f);
                }
                else if (_beaconRefreshTimer >= 0.25f)
                {
                    _beaconRefreshTimer = 0f;
                    GameEvents.RaiseBoarTrackerChanged(true, _trackedWorldPos, curDist);
                }
            }

            if (!_wispFlying) return;

            _flightElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_flightElapsed / Mathf.Max(0.1f, travelDurationSeconds));

            // Smooth glide outward over 15 meters in 3 seconds
            float easedDist = _flightDistance * t;
            Vector3 flatPos = _flightStartXZ + _flightDirXZ * easedDist;
            float groundY = WorldHeightField.SampleHeight(flatPos.x, flatPos.z);
            float bob = Mathf.Sin(_flightElapsed * 4.5f) * 0.14f;
            // Gentle lift as it launches from chest height, then subtle rise as it fades near the end
            float endLift = t > 0.8f ? ((t - 0.8f) / 0.2f) * 0.55f : 0f;
            Vector3 worldPos = new Vector3(flatPos.x, groundY + wispHoverHeight + bob + endLift, flatPos.z);

            if (_activeWisp != null)
            {
                _activeWisp.transform.position = worldPos;
                if (_flightDirXZ.sqrMagnitude > 0.001f)
                    _activeWisp.transform.rotation = Quaternion.LookRotation(_flightDirXZ, Vector3.up);

                // Smooth fade out of light & scale in final 20%
                float fadeOut = t > 0.8f ? 1f - ((t - 0.8f) / 0.2f) : 1f;
                if (_activeWispLight != null)
                    _activeWispLight.intensity = (3.4f + Mathf.Sin(_flightElapsed * 7f) * 0.6f) * fadeOut;
            }

            if (_flightElapsed >= travelDurationSeconds)
                FinishWispFlight();
        }

        public bool TriggerBoarPing()
        {
            if (!StatCalculator.HasBoarTrackerUnlocked(GameState.Instance))
            {
                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * 2.2f,
                    "Unlock Hunter's Boar-Sense Horn at Camp Tent!",
                    Palette.StaminaWarm,
                    false);
                return false;
            }

            if (_cooldownRemaining > 0.05f)
            {
                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * 2.2f,
                    $"Boar-Sense Horn ready in {FormatCooldown(_cooldownRemaining)}",
                    Palette.StaminaWarm,
                    false);
                return false;
            }

            var spawner = WorldSpawner.Instance;
            if (spawner == null || !spawner.TryFindNearestRemainingBoar(transform.position, out Vector3 foundPos, out float dist))
            {
                ClearTracking();
                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * 2.3f,
                    "NO WILD BOARS REMAIN ON THE FRONTIER!",
                    Palette.XpGold,
                    true);
                return false;
            }

            // Start multi-rank cooldown (180s at Lv 1 down to 20s at Lv 9)
            _cooldownRemaining = StatCalculator.GetBoarTrackerCooldown(GameState.Instance);
            _trackedWorldPos = foundPos;
            _trackingBeaconRemaining = TrackingBeaconDuration;
            _beaconRefreshTimer = 0f;
            _isTracking = true;

            LaunchGuidingWisp(foundPos, dist);
            GameEvents.RaiseBoarTrackerChanged(true, _trackedWorldPos, dist);

            Vector2 dir2 = new Vector2(foundPos.x - transform.position.x, foundPos.z - transform.position.z);
            float deg = Mathf.Atan2(dir2.x, dir2.y) * Mathf.Rad2Deg;
            string card = Incremental.UI.HUDController.DegreesToCardinal(deg);
            string distTxt = dist >= 1000f ? $"{dist / 1000f:0.00}km" : $"{Mathf.RoundToInt(dist)}m";
            GameEvents.RaiseFloatingText(
                transform.position + Vector3.up * 2.35f,
                $"NEAREST BOAR: {distTxt} {card}!",
                Palette.GoldenBoar,
                true);

            return true;
        }

        private void LaunchGuidingWisp(Vector3 targetPos, float distToBoar)
        {
            CleanupActiveWispImmediate();

            Vector3 delta = targetPos - transform.position;
            delta.y = 0f;
            _flightDirXZ = delta.sqrMagnitude > 0.001f ? delta.normalized : transform.forward;
            _flightDirXZ.y = 0f;
            if (_flightDirXZ.sqrMagnitude < 0.001f) _flightDirXZ = Vector3.forward;
            _flightDirXZ.Normalize();

            _flightStartXZ = new Vector3(transform.position.x, 0f, transform.position.z) + _flightDirXZ * 0.75f;
            _flightDistance = Mathf.Min(travelDistanceMeters, Mathf.Max(3.0f, distToBoar));
            _flightElapsed = 0f;
            _wispFlying = true;

            float startY = WorldHeightField.SampleHeight(_flightStartXZ.x, _flightStartXZ.z) + wispHoverHeight;
            Vector3 spawnPos = new Vector3(_flightStartXZ.x, startY, _flightStartXZ.z);
            Quaternion spawnRot = Quaternion.LookRotation(_flightDirXZ, Vector3.up);

            if (wispPrefab != null)
            {
                _activeWisp = Instantiate(wispPrefab, spawnPos, spawnRot);
                _activeWisp.name = "BoarTrackerSpiritWisp";
                _activeWisp.transform.localScale = Vector3.one * wispScale;

                // Strip any demo projectile controller so BoarTrackerController drives the exact 15m/3s glide cleanly
                foreach (var mb in _activeWisp.GetComponentsInChildren<MonoBehaviour>(true))
                    Destroy(mb);

                // Ensure particle trails simulate in World space so the gliding wisp leaves a luminous comet trail!
                foreach (var ps in _activeWisp.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    ps.Play(true);
                }
            }
            else
            {
                _activeWisp = new GameObject("BoarTrackerSpiritWisp");
                _activeWisp.transform.SetPositionAndRotation(spawnPos, spawnRot);
            }

            var lightGo = new GameObject("WispLight");
            lightGo.transform.SetParent(_activeWisp.transform, false);
            _activeWispLight = lightGo.AddComponent<Light>();
            _activeWispLight.type = LightType.Point;
            _activeWispLight.color = new Color(1.0f, 0.78f, 0.30f);
            _activeWispLight.intensity = 3.4f;
            _activeWispLight.range = 8.0f;
            _activeWispLight.shadows = LightShadows.None;
        }

        private void FinishWispFlight()
        {
            _wispFlying = false;
            // Keep _isTracking compass beacon active for distant boars so you can follow it across the whole map!
            Vector2 rem = new Vector2(_trackedWorldPos.x - transform.position.x, _trackedWorldPos.z - transform.position.z);
            if (rem.magnitude <= 12.0f)
            {
                _isTracking = false;
                GameEvents.RaiseBoarTrackerChanged(false, Vector3.zero, 0f);
            }
            else
            {
                GameEvents.RaiseBoarTrackerChanged(true, _trackedWorldPos, rem.magnitude);
            }

            if (_activeWisp != null)
            {
                // Let emitted glow/trail particles dissipate naturally before destroying
                foreach (var ps in _activeWisp.GetComponentsInChildren<ParticleSystem>(true))
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (_activeWispLight != null)
                    _activeWispLight.enabled = false;
                Destroy(_activeWisp, 0.75f);
                _activeWisp = null;
                _activeWispLight = null;
            }
        }

        public void ClearTracking()
        {
            _wispFlying = false;
            _isTracking = false;
            CleanupActiveWispImmediate();
            GameEvents.RaiseBoarTrackerChanged(false, Vector3.zero, 0f);
        }

        private void CleanupActiveWispImmediate()
        {
            if (_activeWisp != null)
            {
                Destroy(_activeWisp);
                _activeWisp = null;
                _activeWispLight = null;
            }
        }

        public static string FormatCooldown(float seconds)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            if (s >= 60)
                return $"{s / 60}:{s % 60:00}";
            return $"{s}s";
        }

        private void HandleMenuChanged(ActiveMenu menu)
        {
            _activeMenu = menu;
            if (menu == ActiveMenu.Title)
            {
                _cooldownRemaining = 0f;
                ClearTracking();
            }
        }

        private void HandleDevTools(bool open) => _devToolsOpen = open;
    }
}
