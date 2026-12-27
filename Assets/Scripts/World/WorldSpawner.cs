using System.Collections.Generic;
using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// 50x World Spatial Chunk Streaming & Pooling Manager:
    /// - ~85,000+ FINITE, NON-RESPAWNING boars packed shoulder-to-shoulder ("so dense they can barely move")
    ///   across a 1,160m x 1,160m rolling stylized world. Goal: clear the entire land!
    /// - ~18,000+ respawning stylized Ghibli trees & ~10,000+ respawning stylized rocks (3-4x density).
    /// - Symmetric centered chunk streaming + Animator distance culling keeps 850+ live boars at 60+ FPS!
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class WorldSpawner : MonoBehaviour
    {
        public static WorldSpawner Instance { get; private set; }
        public static Transform PlayerTransform { get; private set; }

        [Header("Target Prefabs")]
        public GameObject boarPrefab;
        public GameObject boarCarcassPrefab;
        public GameObject treePrefab;
        public GameObject rockPrefab;
        public GameObject pickupPrefab;

        [Header("Physical Resource Drop Prefabs")]
        public GameObject woodDropPrefab;
        public GameObject stoneDropPrefab;

        [Header("50x World Layout (Centered Chunks)")]
        [SerializeField] private float campClearRadius = 15.2f;
        [SerializeField] private float campTreeClearRadius = 18.8f;
        [SerializeField] private float chunkSize = 40f;
        [SerializeField] private int halfGridChunks = 14;   // 29x29 = 841 chunks -> 1,160m x 1,160m!
        [SerializeField] private int activeChunkRadius = 1; // 3x3 = 9 symmetric chunks (120m x 120m live sea around player)

        [Header("Ultra-Dense Finite Boar Sea & 3-4x Respawning Resources")]
        [SerializeField] private int boarsPerChunk = 195;   // ~165,000+ finite non-respawning boars packed shoulder-to-shoulder!
        [SerializeField] private int treesPerChunk = 22;    // ~18,000+ respawning stylized trees!
        [SerializeField] private int rocksPerChunk = 13;    // ~10,500+ respawning stylized rocks!

        private struct SpawnRecord
        {
            public TargetKind Kind;
            public int BoarId;
            public Vector3 Position;
            public float Yaw;
            public float Scale;
            public bool GoldenCandidate;
        }

        private sealed class ActiveChunk
        {
            public readonly List<GameObject> LiveObjects = new List<GameObject>(160);
        }

        private readonly Dictionary<Vector2Int, List<SpawnRecord>> _chunkData = new Dictionary<Vector2Int, List<SpawnRecord>>(900);
        private readonly Dictionary<Vector2Int, ActiveChunk> _activeChunks = new Dictionary<Vector2Int, ActiveChunk>(16);

        private readonly Queue<GameObject> _boarPool = new Queue<GameObject>(1100);
        private readonly Queue<GameObject> _treePool = new Queue<GameObject>(260);
        private readonly Queue<GameObject> _rockPool = new Queue<GameObject>(160);

        private Transform _poolRoot;
        private Transform _liveRoot;
        private Vector2Int _lastPlayerChunk = new Vector2Int(int.MinValue, int.MinValue);
        private float _streamTimer;

        public int TotalWorldBoars { get; private set; }
        public int TotalWorldTrees { get; private set; }
        public int TotalWorldRocks { get; private set; }
        public int LiveActiveCount { get; private set; }

        public int BoarsRemaining
        {
            get
            {
                int defeated = GameState.Instance != null ? GameState.Instance.DefeatedBoarCount : 0;
                return Mathf.Max(0, TotalWorldBoars - defeated);
            }
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.OnCampUpgraded += HandleCampUpgraded;
        }

        private void OnDisable()
        {
            GameEvents.OnCampUpgraded -= HandleCampUpgraded;
        }

        private void Start()
        {
            _liveRoot = new GameObject("StreamedWorld").transform;
            _liveRoot.SetParent(transform, false);
            _poolRoot = new GameObject("WorldPools").transform;
            _poolRoot.SetParent(transform, false);
            _poolRoot.gameObject.SetActive(false);

            var playerCtrl = FindAnyObjectByType<ThirdPersonController>();
            if (playerCtrl != null) PlayerTransform = playerCtrl.transform;

            GenerateWorldManifest();
            UpdateStreaming(force: true);
            BroadcastBoarPopulation();
        }

        private void Update()
        {
            _streamTimer += Time.deltaTime;
            if (_streamTimer >= 0.22f)
            {
                _streamTimer = 0f;
                UpdateStreaming(force: false);
            }
        }

        public static float SampleGroundHeight(float x, float z)
        {
            var t = Terrain.activeTerrain;
            if (t != null)
                return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
            return 0f;
        }

        public static Vector3 SampleGroundPosition(Vector3 pos)
        {
            pos.y = SampleGroundHeight(pos.x, pos.z);
            return pos;
        }

        public void NotifyBoarDefeated(int boarId)
        {
            if (GameState.Instance != null)
                GameState.Instance.MarkBoarDefeated(boarId);

            BroadcastBoarPopulation();

            if (BoarsRemaining == 0 && TotalWorldBoars > 0 && PlayerTransform != null)
            {
                GameEvents.RaiseFloatingText(
                    PlayerTransform.position + Vector3.up * 2.8f,
                    "THE ENTIRE LAND IS CLEARED OF BOARS!",
                    Palette.XpGold,
                    true);
            }
        }

        public void ReloadAllChunksForReset()
        {
            var keys = new List<Vector2Int>(_activeChunks.Keys);
            for (int i = 0; i < keys.Count; i++)
                UnloadChunk(keys[i]);
            _lastPlayerChunk = new Vector2Int(int.MinValue, int.MinValue);
            UpdateStreaming(force: true);
            BroadcastBoarPopulation();
        }

        private void HandleCampUpgraded(string id)
        {
            if (id == UpgradeCatalog.CampBoarLure)
            {
                // Bless remaining wild boars in live chunks so Golden Boars appear immediately!
                var keys = new List<Vector2Int>(_activeChunks.Keys);
                for (int i = 0; i < keys.Count; i++)
                    UnloadChunk(keys[i]);
                _lastPlayerChunk = new Vector2Int(int.MinValue, int.MinValue);
                UpdateStreaming(force: true);
            }
        }

        private void BroadcastBoarPopulation()
        {
            GameEvents.RaiseBoarPopulationChanged(BoarsRemaining, TotalWorldBoars);
        }

        private void GenerateWorldManifest()
        {
            _chunkData.Clear();
            TotalWorldBoars = 0;
            TotalWorldTrees = 0;
            TotalWorldRocks = 0;

            float boarClearSq = campClearRadius * campClearRadius;
            float treeClearSq = campTreeClearRadius * campTreeClearRadius;
            int nextBoarId = 0;

            for (int cx = -halfGridChunks; cx <= halfGridChunks; cx++)
            {
                for (int cz = -halfGridChunks; cz <= halfGridChunks; cz++)
                {
                    var key = new Vector2Int(cx, cz);
                    bool isNearCamp = Mathf.Abs(cx) <= 1 && Mathf.Abs(cz) <= 1;
                    int bCount = isNearCamp ? boarsPerChunk + 30 : boarsPerChunk;
                    int tCount = treesPerChunk;
                    int rCount = rocksPerChunk;

                    var list = new List<SpawnRecord>(bCount + tCount + rCount);
                    int seed = (cx + 100) * 73856093 ^ (cz + 100) * 19349663 ^ 421337;
                    var rng = new System.Random(seed);

                    float minX = (cx - 0.5f) * chunkSize;
                    float minZ = (cz - 0.5f) * chunkSize;

                    for (int i = 0; i < tCount; i++)
                    {
                        float x = minX + (float)rng.NextDouble() * chunkSize;
                        float z = minZ + (float)rng.NextDouble() * chunkSize;
                        if (x * x + z * z < treeClearSq) continue;
                        list.Add(new SpawnRecord
                        {
                            Kind = TargetKind.Tree,
                            BoarId = -1,
                            Position = SampleGroundPosition(new Vector3(x, 0f, z)),
                            Yaw = (float)rng.NextDouble() * 360f,
                            Scale = 0.86f + (float)rng.NextDouble() * 0.42f
                        });
                        TotalWorldTrees++;
                    }

                    for (int i = 0; i < rCount; i++)
                    {
                        float x = minX + (float)rng.NextDouble() * chunkSize;
                        float z = minZ + (float)rng.NextDouble() * chunkSize;
                        if (x * x + z * z < treeClearSq - 25f) continue;
                        list.Add(new SpawnRecord
                        {
                            Kind = TargetKind.Stone,
                            BoarId = -1,
                            Position = SampleGroundPosition(new Vector3(x, 0f, z)),
                            Yaw = (float)rng.NextDouble() * 360f,
                            Scale = 0.82f + (float)rng.NextDouble() * 0.46f
                        });
                        TotalWorldRocks++;
                    }

                    // Stratified jittered grid for ultra-dense shoulder-to-shoulder boar sea!
                    int gridSide = Mathf.CeilToInt(Mathf.Sqrt(bCount));
                    float cell = chunkSize / gridSide;
                    int placed = 0;
                    for (int gx = 0; gx < gridSide && placed < bCount; gx++)
                    {
                        for (int gz = 0; gz < gridSide && placed < bCount; gz++)
                        {
                            float x = minX + (gx + 0.15f + (float)rng.NextDouble() * 0.70f) * cell;
                            float z = minZ + (gz + 0.15f + (float)rng.NextDouble() * 0.70f) * cell;
                            placed++;
                            if (x * x + z * z < boarClearSq) continue;

                            list.Add(new SpawnRecord
                            {
                                Kind = TargetKind.Boar,
                                BoarId = nextBoarId++,
                                Position = SampleGroundPosition(new Vector3(x, 0f, z)),
                                Yaw = (float)rng.NextDouble() * 360f,
                                Scale = 0.90f + (float)rng.NextDouble() * 0.22f,
                                GoldenCandidate = rng.NextDouble() < 0.16
                            });
                            TotalWorldBoars++;
                        }
                    }

                    _chunkData[key] = list;
                }
            }
        }

        private void UpdateStreaming(bool force)
        {
            if (PlayerTransform == null)
            {
                var p = FindAnyObjectByType<ThirdPersonController>();
                if (p != null) PlayerTransform = p.transform;
            }

            Vector3 pPos = PlayerTransform != null ? PlayerTransform.position : Vector3.zero;
            Vector2Int currentChunk = new Vector2Int(
                Mathf.RoundToInt(pPos.x / chunkSize),
                Mathf.RoundToInt(pPos.z / chunkSize));

            if (!force && currentChunk == _lastPlayerChunk)
                return;

            _lastPlayerChunk = currentChunk;

            var toRemove = new List<Vector2Int>();
            foreach (var kv in _activeChunks)
            {
                if (Mathf.Abs(kv.Key.x - currentChunk.x) > activeChunkRadius ||
                    Mathf.Abs(kv.Key.y - currentChunk.y) > activeChunkRadius)
                {
                    toRemove.Add(kv.Key);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
                UnloadChunk(toRemove[i]);

            for (int dx = -activeChunkRadius; dx <= activeChunkRadius; dx++)
            {
                for (int dz = -activeChunkRadius; dz <= activeChunkRadius; dz++)
                {
                    var key = new Vector2Int(currentChunk.x + dx, currentChunk.y + dz);
                    if (!_activeChunks.ContainsKey(key) && _chunkData.ContainsKey(key))
                        LoadChunk(key);
                }
            }

            int live = 0;
            foreach (var kv in _activeChunks)
                live += kv.Value.LiveObjects.Count;
            LiveActiveCount = live;
        }

        private void LoadChunk(Vector2Int key)
        {
            var records = _chunkData[key];
            var chunk = new ActiveChunk();
            var state = GameState.Instance;
            bool hasGoldenTotem = state != null && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampBoarLure);

            for (int i = 0; i < records.Count; i++)
            {
                var rec = records[i];

                // FINITE BOARS: skip permanently defeated boars so they NEVER respawn!
                if (rec.Kind == TargetKind.Boar && state != null && state.IsBoarDefeated(rec.BoarId))
                    continue;

                GameObject go = RentFromPool(rec.Kind);
                if (go == null) continue;

                go.transform.SetParent(_liveRoot, true);
                go.transform.localScale = Vector3.one * rec.Scale;
                go.SetActive(true);

                var target = go.GetComponent<HitTargetBase>();
                if (target != null)
                {
                    bool golden = rec.Kind == TargetKind.Boar && hasGoldenTotem && rec.GoldenCandidate;
                    target.ResetForPoolSpawn(rec.Position, Quaternion.Euler(0f, rec.Yaw, 0f), golden, true, rec.BoarId);
                }
                else
                {
                    go.transform.SetPositionAndRotation(rec.Position, Quaternion.Euler(0f, rec.Yaw, 0f));
                }

                chunk.LiveObjects.Add(go);
            }

            _activeChunks[key] = chunk;
        }

        private void UnloadChunk(Vector2Int key)
        {
            if (!_activeChunks.TryGetValue(key, out var chunk)) return;
            for (int i = 0; i < chunk.LiveObjects.Count; i++)
            {
                var go = chunk.LiveObjects[i];
                if (go == null) continue;
                var target = go.GetComponent<HitTargetBase>();
                TargetKind k = target != null ? target.Kind : TargetKind.Boar;
                ReturnToPool(k, go);
            }
            _activeChunks.Remove(key);
        }

        private GameObject RentFromPool(TargetKind kind)
        {
            var pool = kind switch
            {
                TargetKind.Boar => _boarPool,
                TargetKind.Tree => _treePool,
                _ => _rockPool
            };

            if (pool.Count > 0)
                return pool.Dequeue();

            GameObject prefab = kind switch
            {
                TargetKind.Boar => boarPrefab,
                TargetKind.Tree => treePrefab,
                _ => rockPrefab
            };

            if (prefab == null) return null;

            var go = Instantiate(prefab, _liveRoot);
            if (kind == TargetKind.Boar)
            {
                var boar = go.GetComponent<BoarEntity>();
                if (boar != null)
                {
                    Transform vis = go.transform.Find("Visual");
                    boar.ConfigureRuntime(TargetKind.Boar, 80.0, 0f, vis != null ? vis : go.transform, pickupPrefab);
                    if (boarCarcassPrefab != null) boar.SetCarcassPrefab(boarCarcassPrefab);
                }
            }
            else
            {
                var node = go.GetComponent<ResourceNode>();
                if (node != null)
                {
                    Transform vis = go.transform.Find("Visual");
                    float respawn = kind == TargetKind.Tree ? 16f : 18f;
                    node.ConfigureRuntime(kind, 80.0, respawn, vis != null ? vis : go.transform, pickupPrefab);
                    node.SetDropPrefabs(woodDropPrefab, stoneDropPrefab);
                }
            }
            return go;
        }

        private void ReturnToPool(TargetKind kind, GameObject go)
        {
            go.SetActive(false);
            go.transform.SetParent(_poolRoot, false);
            switch (kind)
            {
                case TargetKind.Boar: _boarPool.Enqueue(go); break;
                case TargetKind.Tree: _treePool.Enqueue(go); break;
                default: _rockPool.Enqueue(go); break;
            }
        }
    }
}
