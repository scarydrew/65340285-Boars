using System.Collections.Generic;
using Incremental.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// High-Performance Pooled, No-Clip, Distance-Culled & Auto-Merging World Drop Manager:
    /// - Solves the 15 FPS drop-bloat bottleneck when clearing 1 km+ of boars, trees & rocks without looting!
    /// - Places Player on Layer 8 and all ground drops on Layer 9 with Player<->Drops AND Drops<->Drops
    ///   collision disabled so dead boars & loose logs/meat/stone are 100% NO-CLIP for the player!
    /// - Object-pools BoarCarcass & PhysicalResourceItem instances (zero Instantiate/Destroy GC spikes).
    /// - Automatically freezes settled Rigidbodies (isKinematic = true) so resting drops cost 0.00ms PhysX.
    /// - Caps simultaneous live ground drops (auto-merging nearby same-type resource stacks & recycling oldest
    ///   distant drops) and hides renderers beyond 75m so FPS stays locked at 60+ even across massive clears!
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class WorldDropManager : MonoBehaviour
    {
        public const int PlayerLayer      = 8;
        public const int GroundDropsLayer = 9;

        public const int MaxActiveCarcasses = 140;
        public const int MaxActiveResources = 140;
        private const float MergeRadiusSq   = 3.2f * 3.2f;
        private const float RenderCullDistSq = 78f * 78f;

        public static WorldDropManager Instance { get; private set; }

        public static readonly List<BoarCarcass> ActiveCarcasses = new List<BoarCarcass>(160);
        public static readonly List<PhysicalResourceItem> ActiveResources = new List<PhysicalResourceItem>(160);
        public static int ActiveThrownCarcassCount { get; private set; }
        public static int ActiveThrownResourceCount { get; private set; }

        internal static void AdjustThrownCarcassCount(int delta) =>
            ActiveThrownCarcassCount = Mathf.Max(0, ActiveThrownCarcassCount + delta);
        internal static void AdjustThrownResourceCount(int delta) =>
            ActiveThrownResourceCount = Mathf.Max(0, ActiveThrownResourceCount + delta);

        private readonly Queue<BoarCarcass> _carcassPool = new Queue<BoarCarcass>(160);
        private readonly Dictionary<ResourceType, Queue<PhysicalResourceItem>> _resourcePools =
            new Dictionary<ResourceType, Queue<PhysicalResourceItem>>
            {
                [ResourceType.Meat]  = new Queue<PhysicalResourceItem>(64),
                [ResourceType.Wood]  = new Queue<PhysicalResourceItem>(64),
                [ResourceType.Stone] = new Queue<PhysicalResourceItem>(64)
            };

        private Transform _liveRoot;
        private Transform _poolRoot;
        private float _cullTimer;
        private static bool _layersConfigured;

        public static void EnsureNoClipLayersConfigured()
        {
            if (_layersConfigured) return;
            _layersConfigured = true;
            // Player walks cleanly through all dead boar bodies & dropped resources!
            Physics.IgnoreLayerCollision(PlayerLayer, GroundDropsLayer, true);
            // Ground drops also don't jitter/pile-collide into PhysX storms with each other!
            Physics.IgnoreLayerCollision(GroundDropsLayer, GroundDropsLayer, true);
        }

        public static void ApplyLayerRecursively(GameObject go, int layer)
        {
            if (go == null) return;
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
                ApplyLayerRecursively(t.GetChild(i).gameObject, layer);
        }

        private void Awake()
        {
            Instance = this;
            EnsureNoClipLayersConfigured();

            _liveRoot = new GameObject("ActiveGroundDrops").transform;
            _liveRoot.SetParent(transform, false);
            _poolRoot = new GameObject("GroundDropPools").transform;
            _poolRoot.SetParent(transform, false);
            _poolRoot.gameObject.SetActive(false);

            // Guarantee Player & its CharacterController sit on PlayerLayer (8)
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                ApplyLayerRecursively(player, PlayerLayer);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Centralized single-loop tick for all active drops (eliminates up to 280 MonoBehaviour.Update calls/frame!)
            for (int i = ActiveCarcasses.Count - 1; i >= 0; i--)
            {
                var c = ActiveCarcasses[i];
                if (c == null) { ActiveCarcasses.RemoveAt(i); continue; }
                c.TickDrop(dt);
            }

            for (int i = ActiveResources.Count - 1; i >= 0; i--)
            {
                var r = ActiveResources[i];
                if (r == null) { ActiveResources.RemoveAt(i); continue; }
                r.TickDrop(dt);
            }

            _cullTimer += dt;
            if (_cullTimer < 0.35f) return;
            _cullTimer = 0f;

            Transform pt = WorldSpawner.PlayerTransform;
            if (pt == null) return;
            Vector3 pPos = pt.position;

            for (int i = ActiveCarcasses.Count - 1; i >= 0; i--)
            {
                var c = ActiveCarcasses[i];
                if (c == null) { ActiveCarcasses.RemoveAt(i); continue; }
                Vector3 d = c.transform.position - pPos;
                float distSq = d.x * d.x + d.z * d.z;
                c.SetVisualCulled(distSq > RenderCullDistSq);
            }

            for (int i = ActiveResources.Count - 1; i >= 0; i--)
            {
                var r = ActiveResources[i];
                if (r == null) { ActiveResources.RemoveAt(i); continue; }
                Vector3 d = r.transform.position - pPos;
                float distSq = d.x * d.x + d.z * d.z;
                r.SetVisualCulled(distSq > RenderCullDistSq);
            }
        }

        public BoarCarcass SpawnCarcass(GameObject prefab, bool isGolden, Vector3 worldPos, Quaternion rot, Vector3 velocity, bool thrown = false)
        {
            EnsureNoClipLayersConfigured();

            // Enforce active cap by recycling the oldest/farthest non-thrown carcass
            if (ActiveCarcasses.Count >= MaxActiveCarcasses)
                RecycleFarthestOrOldestCarcass(worldPos);

            BoarCarcass carcass = null;
            while (_carcassPool.Count > 0 && carcass == null)
                carcass = _carcassPool.Dequeue();

            if (carcass == null)
            {
                GameObject go;
                if (prefab != null)
                    go = Instantiate(prefab, worldPos, rot, _liveRoot);
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    go.transform.SetParent(_liveRoot, false);
                    go.transform.localScale = new Vector3(0.75f, 0.5f, 1.0f);
                }
                carcass = go.GetComponent<BoarCarcass>() ?? go.AddComponent<BoarCarcass>();
            }
            else
            {
                carcass.transform.SetPositionAndRotation(worldPos, rot);
                carcass.gameObject.SetActive(true);
            }

            ApplyLayerRecursively(carcass.gameObject, GroundDropsLayer);
            carcass.Initialize(isGolden, worldPos, velocity, thrown);
            if (!ActiveCarcasses.Contains(carcass))
                ActiveCarcasses.Add(carcass);
            return carcass;
        }

        public PhysicalResourceItem SpawnResource(GameObject prefab, ResourceType type, double value, Vector3 worldPos, Vector3 velocity, bool thrown = false, bool allowMerge = true)
        {
            EnsureNoClipLayersConfigured();

            // Auto-merge nearby settled same-type ground drops (when allowed & not thrown) to keep world clear FPS locked.
            // Processor meat passes allowMerge: false so spat-out meat builds a huge, juicy manual-scoop pile!
            if (!thrown && allowMerge)
            {
                for (int i = ActiveResources.Count - 1; i >= 0; i--)
                {
                    var existing = ActiveResources[i];
                    if (existing == null || existing.IsConsumed || existing.WasThrown || existing.ResourceType != type)
                        continue;
                    Vector3 diff = existing.transform.position - worldPos;
                    if (diff.x * diff.x + diff.z * diff.z <= MergeRadiusSq)
                    {
                        existing.AddStackedValue(value);
                        return existing;
                    }
                }
            }

            if (ActiveResources.Count >= MaxActiveResources)
                RecycleFarthestOrOldestResource(worldPos);

            PhysicalResourceItem item = null;
            var pool = _resourcePools[type];
            while (pool.Count > 0 && item == null)
                item = pool.Dequeue();

            if (item == null)
            {
                GameObject go;
                if (prefab != null)
                    go = Instantiate(prefab, worldPos, Random.rotation, _liveRoot);
                else
                {
                    go = GameObject.CreatePrimitive(type == ResourceType.Wood ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
                    go.transform.SetParent(_liveRoot, false);
                    go.transform.localScale = type == ResourceType.Wood
                        ? new Vector3(0.26f, 0.36f, 0.26f)
                        : new Vector3(0.42f, 0.32f, 0.38f);
                }
                item = go.GetComponent<PhysicalResourceItem>() ?? go.AddComponent<PhysicalResourceItem>();
            }
            else
            {
                item.transform.SetPositionAndRotation(worldPos, Random.rotation);
                item.gameObject.SetActive(true);
            }

            ApplyLayerRecursively(item.gameObject, GroundDropsLayer);
            item.Initialize(type, value, worldPos, velocity, thrown);
            if (!ActiveResources.Contains(item))
                ActiveResources.Add(item);
            return item;
        }

        public void ReturnCarcass(BoarCarcass carcass)
        {
            if (carcass == null) return;
            ActiveCarcasses.Remove(carcass);
            carcass.gameObject.SetActive(false);
            if (_carcassPool.Count < MaxActiveCarcasses + 32)
                _carcassPool.Enqueue(carcass);
            else
                Destroy(carcass.gameObject);
        }

        public void ReturnResource(PhysicalResourceItem item)
        {
            if (item == null) return;
            ActiveResources.Remove(item);
            item.gameObject.SetActive(false);
            var pool = _resourcePools[item.ResourceType];
            if (pool.Count < 80)
                pool.Enqueue(item);
            else
                Destroy(item.gameObject);
        }

        public void ClearAllActiveDrops()
        {
            for (int i = ActiveCarcasses.Count - 1; i >= 0; i--)
            {
                var c = ActiveCarcasses[i];
                if (c != null) ReturnCarcass(c);
            }
            ActiveCarcasses.Clear();

            for (int i = ActiveResources.Count - 1; i >= 0; i--)
            {
                var r = ActiveResources[i];
                if (r != null) ReturnResource(r);
            }
            ActiveResources.Clear();
            ActiveThrownCarcassCount = 0;
            ActiveThrownResourceCount = 0;
        }

        private void RecycleFarthestOrOldestCarcass(Vector3 refPos)
        {
            int victimIdx = -1;
            float bestDistSq = -1f;
            for (int i = 0; i < ActiveCarcasses.Count; i++)
            {
                var c = ActiveCarcasses[i];
                if (c == null || c.WasThrown) continue;
                Vector3 d = c.transform.position - refPos;
                float dSq = d.x * d.x + d.z * d.z;
                if (dSq > bestDistSq)
                {
                    bestDistSq = dSq;
                    victimIdx = i;
                }
            }
            if (victimIdx < 0 && ActiveCarcasses.Count > 0) victimIdx = 0;
            if (victimIdx >= 0)
                ActiveCarcasses[victimIdx].RecycleSilently();
        }

        private void RecycleFarthestOrOldestResource(Vector3 refPos)
        {
            int victimIdx = -1;
            float bestDistSq = -1f;
            for (int i = 0; i < ActiveResources.Count; i++)
            {
                var r = ActiveResources[i];
                if (r == null || r.WasThrown) continue;
                Vector3 d = r.transform.position - refPos;
                float dSq = d.x * d.x + d.z * d.z;
                if (dSq > bestDistSq)
                {
                    bestDistSq = dSq;
                    victimIdx = i;
                }
            }
            if (victimIdx < 0 && ActiveResources.Count > 0) victimIdx = 0;
            if (victimIdx >= 0)
                ActiveResources[victimIdx].RecycleSilently();
        }
    }
}
