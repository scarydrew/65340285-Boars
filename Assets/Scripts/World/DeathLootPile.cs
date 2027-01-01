using System.Collections.Generic;
using Incremental.Core;
using Incremental.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Dropped satchel left behind at the exact world position where the player collapsed!
    /// - Holds every carried Boar, Meat, Wood, and Stone from PlayerCarryInventory.
    /// - Emits a tall golden-crimson beacon column visible from afar AND shows a ☠ indicator on Compass & [M] World Map.
    /// - Auto-recovers when walking over it OR pressing [E]; any overflow beyond current bag space is safely banked!
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class DeathLootPile : MonoBehaviour, IInteractable
    {
        public static DeathLootPile ActivePile { get; private set; }

        private readonly List<CarriedEntry> _entries = new List<CarriedEntry>(64);
        private readonly List<Material> _runtimeMats = new List<Material>(4);
        private Transform _satchelVisual;
        private Transform _beaconBeam;
        private Light _beaconLight;
        private float _spawnTime;
        private bool _recovered;

        public Vector3 InteractPosition => transform.position;
        public bool IsInteractAvailable => !_recovered && _entries.Count > 0;
        public int ItemCount => _entries.Count;
        public IReadOnlyList<CarriedEntry> Entries => _entries;

        public string PromptText => $"[E] Recover Dropped Pack ({_entries.Count} {(_entries.Count == 1 ? "item" : "items")})";

        public static DeathLootPile SpawnOrReplace(Vector3 worldPos, List<CarriedEntry> droppedEntries)
        {
            // If an older unrecovered death pile exists, merge its entries into the new pile so nothing is ever lost!
            if (ActivePile != null)
            {
                if (ActivePile._entries.Count > 0 && droppedEntries != null)
                    droppedEntries.AddRange(ActivePile._entries);
                ActivePile.DestroySilently();
            }

            if (droppedEntries == null || droppedEntries.Count == 0)
            {
                GameEvents.RaiseDeathLootChanged(false, Vector3.zero, 0);
                return null;
            }

            Vector3 grounded = WorldSpawner.SampleGroundPosition(worldPos);
            var go = new GameObject("DeathLootPile");
            go.transform.position = grounded;
            var pile = go.AddComponent<DeathLootPile>();
            pile.Initialize(droppedEntries);
            return pile;
        }

        public static void ClearActive()
        {
            if (ActivePile != null)
                ActivePile.DestroySilently();
            GameEvents.RaiseDeathLootChanged(false, Vector3.zero, 0);
        }

        private void Initialize(List<CarriedEntry> droppedEntries)
        {
            ActivePile = this;
            _entries.Clear();
            _entries.AddRange(droppedEntries);
            _spawnTime = Time.unscaledTime;
            _recovered = false;

            BuildVisuals();
            InteractableRegistry.Register(this);
            GameEvents.RaiseDeathLootChanged(true, transform.position, _entries.Count);
        }

        private void OnDestroy()
        {
            InteractableRegistry.Unregister(this);
            if (ActivePile == this)
                ActivePile = null;
            for (int i = 0; i < _runtimeMats.Count; i++)
                if (_runtimeMats[i] != null) Destroy(_runtimeMats[i]);
            _runtimeMats.Clear();
        }

        private void DestroySilently()
        {
            _recovered = true;
            InteractableRegistry.Unregister(this);
            if (ActivePile == this)
                ActivePile = null;
            Destroy(gameObject);
        }

        private void Update()
        {
            if (_recovered) return;

            float t = Time.time;
            if (_satchelVisual != null)
            {
                _satchelVisual.localPosition = new Vector3(0f, 0.42f + Mathf.Sin(t * 2.8f) * 0.10f, 0f);
                _satchelVisual.Rotate(0f, 42f * Time.deltaTime, 0f, Space.World);
            }
            if (_beaconBeam != null)
            {
                float pulse = 0.85f + 0.20f * Mathf.Sin(t * 3.6f);
                _beaconBeam.localScale = new Vector3(0.45f * pulse, 26f, 0.45f * pulse);
            }
            if (_beaconLight != null)
            {
                _beaconLight.intensity = 6.5f + 2.2f * Mathf.Sin(t * 4.2f);
            }

            // Allow convenient walk-over recovery once 2.5s have passed since collapsing (so you don't insta-loot while collapsing!)
            if (Time.unscaledTime - _spawnTime >= 2.5f &&
                PlayerVitals.Instance != null && !PlayerVitals.Instance.IsDead &&
                WorldSpawner.PlayerTransform != null)
            {
                Vector3 d = WorldSpawner.PlayerTransform.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude <= 2.2f * 2.2f)
                    Interact();
            }
        }

        public void Interact()
        {
            if (_recovered) return;
            _recovered = true;

            int count = _entries.Count;
            var carry = PlayerCarryInventory.Instance;
            if (carry != null)
                carry.RestoreCarriedEntries(_entries);

            _entries.Clear();
            InteractableRegistry.Unregister(this);
            if (ActivePile == this)
                ActivePile = null;

            GameState.Instance?.ClearSavedDeathLoot();
            GameEvents.RaiseDeathLootChanged(false, Vector3.zero, 0);
            GameEvents.RaiseDeathLootRecovered(count);
            GameEvents.RaiseFloatingText(
                transform.position + Vector3.up * 2.0f,
                $"RECOVERED DROPPED PACK ({count} items)!",
                Palette.XpGold,
                true);

            Destroy(gameObject);
        }

        private void BuildVisuals()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader unlitShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");

            var satchelRoot = new GameObject("SatchelVisual");
            satchelRoot.transform.SetParent(transform, false);
            satchelRoot.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            _satchelVisual = satchelRoot.transform;

            var leatherMat = new Material(litShader);
            leatherMat.color = new Color(0.55f, 0.28f, 0.14f);
            _runtimeMats.Add(leatherMat);
            var goldMat = new Material(litShader);
            goldMat.color = new Color(1.0f, 0.80f, 0.20f);
            _runtimeMats.Add(goldMat);
            if (goldMat.HasProperty("_EmissionColor"))
            {
                goldMat.EnableKeyword("_EMISSION");
                goldMat.SetColor("_EmissionColor", new Color(0.45f, 0.28f, 0.04f));
            }

            // Stylized adventurers' satchel + gold buckle clasps
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(_satchelVisual, false);
            body.transform.localScale = new Vector3(0.66f, 0.50f, 0.44f);
            body.GetComponent<Renderer>().sharedMaterial = leatherMat;

            var flap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(flap.GetComponent<Collider>());
            flap.transform.SetParent(_satchelVisual, false);
            flap.transform.localPosition = new Vector3(0f, 0.22f, 0.03f);
            flap.transform.localScale = new Vector3(0.70f, 0.14f, 0.48f);
            flap.GetComponent<Renderer>().sharedMaterial = leatherMat;

            var clasp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(clasp.GetComponent<Collider>());
            clasp.transform.SetParent(_satchelVisual, false);
            clasp.transform.localPosition = new Vector3(0f, 0.06f, 0.24f);
            clasp.transform.localScale = new Vector3(0.18f, 0.18f, 0.08f);
            clasp.GetComponent<Renderer>().sharedMaterial = goldMat;

            // Ground ring indicator
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            ring.transform.localScale = new Vector3(2.2f, 0.02f, 2.2f);
            var ringMat = new Material(unlitShader);
            ringMat.color = new Color(1.0f, 0.35f, 0.22f, 0.42f);
            _runtimeMats.Add(ringMat);
            ring.GetComponent<Renderer>().sharedMaterial = ringMat;

            // Tall translucent crimson-gold skyward spirit beacon visible from afar!
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(beam.GetComponent<Collider>());
            beam.name = "DeathBeaconBeam";
            beam.transform.SetParent(transform, false);
            beam.transform.localPosition = new Vector3(0f, 26f, 0f);
            beam.transform.localScale = new Vector3(0.45f, 26f, 0.45f);
            var beamMat = new Material(unlitShader);
            beamMat.color = new Color(1.0f, 0.44f, 0.22f, 0.28f);
            _runtimeMats.Add(beamMat);
            beam.GetComponent<Renderer>().sharedMaterial = beamMat;
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _beaconBeam = beam.transform;

            var lightGo = new GameObject("DeathLootLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            _beaconLight = lightGo.AddComponent<Light>();
            _beaconLight.type = LightType.Point;
            _beaconLight.color = new Color(1.0f, 0.48f, 0.20f);
            _beaconLight.intensity = 7f;
            _beaconLight.range = 10f;
            _beaconLight.shadows = LightShadows.None;
        }
    }
}
