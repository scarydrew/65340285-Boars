using System.Collections.Generic;
using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// 65,340,285 Boars — Deterministic On-Demand Spatial Chunk Streaming & Procedural Ground Streamer:
    /// - Exact 65,340,285 finite, non-respawning boars across a 579 x 579 chunk grid (23.16 km x 23.16 km)
    ///   packed shoulder-to-shoulder (~195 boars per 40m x 40m chunk).
    /// - Zero RAM bloat: chunks are generated mathematically on-demand in <0.1ms when approached!
    /// - Seamlessly streams stylized procedural ground mesh tiles beyond the central 1,200m Unity Terrain
    ///   so the player can roam all 536 km^2 without hitting an edge until the world boundary (+-11,580m).
    /// - Dense respawning Ghibli Trees (~22/chunk) & Granite Rocks (~13/chunk) everywhere!
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class WorldSpawner : MonoBehaviour
    {
        public static WorldSpawner Instance { get; private set; }
        public static Transform PlayerTransform { get; private set; }

        public const long ExactTargetBoars = 65_340_285L;
        public const int HalfGridChunks = 289;                   // -289..+289 -> 579 x 579 = 335,241 chunks!
        public const int GridSide = HalfGridChunks * 2 + 1;      // 579
        public const int TotalChunkCount = GridSide * GridSide;  // 335,241
        public const int CenterChunkIndex = HalfGridChunks * GridSide + HalfGridChunks; // 167,620
        public const int CenterChunkBoars = 105;                 // Cleanly placed outside 15.2m starter camp
        public const int BaseBoarsPerChunk = 194;
        public const int ExtraBoarChunkThreshold = 303_620;      // 105 + 303,620*195 + 31,620*194 = 65,340,285 EXACTLY!
        public const float ChunkSize = 40f;
        public const float WorldHalfExtent = GridSide * ChunkSize * 0.5f; // 11,580m

        [Header("Target Prefabs")]
        public GameObject boarPrefab;
        public GameObject boarCarcassPrefab;
        public GameObject treePrefab;
        public GameObject rockPrefab;
        public GameObject pickupPrefab;

        [Header("Physical Resource Drop Prefabs")]
        public GameObject woodDropPrefab;
        public GameObject stoneDropPrefab;

        [Header("Procedural Far-World Ground Material")]
        public Material farGroundMaterial;

        [Header("Streaming Settings")]
        [SerializeField] private float campClearRadius = 15.2f;
        [SerializeField] private float campTreeClearRadius = 18.8f;
        [SerializeField] private int boarChunkRadius = 2; // 5x5 = 25 chunks (~100m live boar horizon!)
        [SerializeField] private int envChunkRadius = 4;  // 9x9 = 81 chunks (~180m visible trees & rocks!)
        [SerializeField] private int treesPerChunk = 22;
        [SerializeField] private int rocksPerChunk = 13;

        private const float GroundTileSize = 160f;
        private const int GroundTileRes = 24;

        private sealed class ActiveChunk
        {
            public readonly List<GameObject> EnvObjects = new List<GameObject>(40);
            public readonly List<GameObject> BoarObjects = new List<GameObject>(200);
            public bool HasBoars;
        }

        private readonly Dictionary<Vector2Int, ActiveChunk> _activeChunks = new Dictionary<Vector2Int, ActiveChunk>(128);
        private readonly Dictionary<Vector2Int, GameObject> _farGroundTiles = new Dictionary<Vector2Int, GameObject>(25);

        private readonly Queue<GameObject> _boarPool = new Queue<GameObject>(5000);
        private readonly Queue<GameObject> _treePool = new Queue<GameObject>(2400);
        private readonly Queue<GameObject> _rockPool = new Queue<GameObject>(1500);
        private readonly Queue<GameObject> _groundTilePool = new Queue<GameObject>(25);

        private Transform _poolRoot;
        private Transform _liveRoot;
        private Transform _groundRoot;
        private Vector2Int _lastPlayerChunk = new Vector2Int(int.MinValue, int.MinValue);
        private Vector2Int _lastGroundTile = new Vector2Int(int.MinValue, int.MinValue);
        private float _streamTimer;

        public long TotalWorldBoars => ExactTargetBoars;
        public long TotalWorldTrees => (long)TotalChunkCount * treesPerChunk;
        public long TotalWorldRocks => (long)TotalChunkCount * rocksPerChunk;
        public int LiveActiveCount { get; private set; }
        public Vector2Int CurrentPlayerChunk => _lastPlayerChunk;

        public long BoarsRemaining
        {
            get
            {
                long defeated = GameState.Instance != null ? GameState.Instance.DefeatedBoarCount : 0L;
                return defeated >= ExactTargetBoars ? 0L : ExactTargetBoars - defeated;
            }
        }

        public static int ChunkCoordToIndex(int cx, int cz)
        {
            return (cx + HalfGridChunks) * GridSide + (cz + HalfGridChunks);
        }

        public static bool IsValidChunk(int cx, int cz)
        {
            return cx >= -HalfGridChunks && cx <= HalfGridChunks &&
                   cz >= -HalfGridChunks && cz <= HalfGridChunks;
        }

        public static int GetBoarCountForChunk(int cx, int cz)
        {
            if (!IsValidChunk(cx, cz)) return 0;
            if (cx == 0 && cz == 0) return CenterChunkBoars;
            int idx = ChunkCoordToIndex(cx, cz);
            int nonCenterIdx = idx < CenterChunkIndex ? idx : idx - 1;
            return nonCenterIdx < ExtraBoarChunkThreshold ? BaseBoarsPerChunk + 1 : BaseBoarsPerChunk;
        }

        public static long PackBoarKey(int chunkIdx, int localSlot)
        {
            return ((long)chunkIdx << 16) | (uint)(localSlot & 0xFFFF);
        }

        public static void UnpackBoarKey(long key, out int chunkIdx, out int localSlot)
        {
            chunkIdx = (int)(key >> 16);
            localSlot = (int)(key & 0xFFFF);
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
            _groundRoot = new GameObject("StreamedFarGround").transform;
            _groundRoot.SetParent(transform, false);
            _poolRoot = new GameObject("WorldPools").transform;
            _poolRoot.SetParent(transform, false);
            _poolRoot.gameObject.SetActive(false);

            var playerCtrl = FindAnyObjectByType<ThirdPersonController>();
            if (playerCtrl != null) PlayerTransform = playerCtrl.transform;

            ApplyDrawDistancePreset(GameSettings.DrawDistanceLevel);
            BroadcastBoarPopulation();
        }

        public void ApplyDrawDistancePreset(int level)
        {
            int newBoar = level switch { 0 => 1, 2 => 3, _ => 2 };
            int newEnv  = level switch { 0 => 3, 2 => 5, _ => 4 };
            boarChunkRadius = newBoar;
            envChunkRadius = newEnv;
            if (_liveRoot != null)
                UpdateStreaming(force: true);
        }

        private void Update()
        {
            _streamTimer += Time.deltaTime;
            if (_streamTimer >= 0.18f)
            {
                _streamTimer = 0f;
                UpdateStreaming(force: false);
            }
        }

        public static float SampleGroundHeight(float x, float z)
        {
            // Inside central 1,200m Terrain, sample Unity Terrain directly; beyond +-590m, use identical math field!
            if (Mathf.Abs(x) <= 590f && Mathf.Abs(z) <= 590f)
            {
                var t = Terrain.activeTerrain;
                if (t != null)
                    return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
            }
            return WorldHeightField.SampleHeight(x, z);
        }

        public static Vector3 SampleGroundPosition(Vector3 pos)
        {
            pos.y = SampleGroundHeight(pos.x, pos.z);
            return pos;
        }

        public void NotifyBoarDefeated(long packedBoarKey)
        {
            if (packedBoarKey < 0) return;
            UnpackBoarKey(packedBoarKey, out int chunkIdx, out int localSlot);

            int cx = (chunkIdx / GridSide) - HalfGridChunks;
            int cz = (chunkIdx % GridSide) - HalfGridChunks;
            int chunkTotal = GetBoarCountForChunk(cx, cz);

            GameState.Instance?.MarkBoarDefeated(chunkIdx, localSlot, chunkTotal);
            BroadcastBoarPopulation();

            if (BoarsRemaining == 0 && PlayerTransform != null)
            {
                GameEvents.RaiseFloatingText(
                    PlayerTransform.position + Vector3.up * 2.8f,
                    "ALL 65,340,285 BOARS CLEARED! YOU WON!",
                    Palette.XpGold,
                    true);
            }
        }

        public void NotifyNodeCleared(TargetKind kind, long packedNodeKey)
        {
            if (packedNodeKey < 0) return;
            UnpackBoarKey(packedNodeKey, out int chunkIdx, out int localSlot);
            int total = kind == TargetKind.Tree ? treesPerChunk : rocksPerChunk;
            GameState.Instance?.MarkNodeCleared(kind, chunkIdx, localSlot, total);
        }

        public void ReloadAllChunks()
        {
            var keys = new List<Vector2Int>(_activeChunks.Keys);
            for (int i = 0; i < keys.Count; i++)
                UnloadChunk(keys[i]);
            _lastPlayerChunk = new Vector2Int(int.MinValue, int.MinValue);
            UpdateStreaming(force: true);
            BroadcastBoarPopulation();
        }

        public void ForceRefreshAtCurrentPosition()
        {
            UpdateStreaming(force: true);
        }

        private void HandleCampUpgraded(string id)
        {
            if (id == UpgradeCatalog.CampBoarLure || id == AbilityCatalog.LigGoldenBlessing || id == AbilityCatalog.LigAscension)
                ReloadAllChunks();
        }

        public void BroadcastBoarPopulation()
        {
            GameEvents.RaiseBoarPopulationChanged(BoarsRemaining, ExactTargetBoars);
        }

        private void UpdateStreaming(bool force)
        {
            if (PlayerTransform == null)
            {
                var p = FindAnyObjectByType<ThirdPersonController>();
                if (p != null) PlayerTransform = p.transform;
            }

            Vector3 pPos = PlayerTransform != null ? PlayerTransform.position : Vector3.zero;
            UpdateFarGroundStreaming(pPos, force);

            Vector2Int currentChunk = new Vector2Int(
                Mathf.RoundToInt(pPos.x / ChunkSize),
                Mathf.RoundToInt(pPos.z / ChunkSize));

            if (!force && currentChunk == _lastPlayerChunk)
                return;

            _lastPlayerChunk = currentChunk;

            var toRemove = new List<Vector2Int>();
            foreach (var kv in _activeChunks)
            {
                int dx = Mathf.Abs(kv.Key.x - currentChunk.x);
                int dz = Mathf.Abs(kv.Key.y - currentChunk.y);
                if (dx > envChunkRadius || dz > envChunkRadius)
                {
                    toRemove.Add(kv.Key);
                }
                else if (kv.Value.HasBoars && (dx > boarChunkRadius || dz > boarChunkRadius))
                {
                    UnloadChunkBoarsOnly(kv.Value);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
                UnloadChunk(toRemove[i]);

            for (int dx = -envChunkRadius; dx <= envChunkRadius; dx++)
            {
                for (int dz = -envChunkRadius; dz <= envChunkRadius; dz++)
                {
                    int cx = currentChunk.x + dx;
                    int cz = currentChunk.y + dz;
                    if (!IsValidChunk(cx, cz)) continue;

                    var key = new Vector2Int(cx, cz);
                    bool needBoars = Mathf.Abs(dx) <= boarChunkRadius && Mathf.Abs(dz) <= boarChunkRadius;

                    if (!_activeChunks.TryGetValue(key, out var chunk))
                    {
                        chunk = LoadChunkEnvDeterministic(key);
                        _activeChunks[key] = chunk;
                    }

                    if (needBoars && !chunk.HasBoars)
                        LoadChunkBoarsDeterministic(key, chunk);
                }
            }

            int live = 0;
            foreach (var kv in _activeChunks)
                live += kv.Value.EnvObjects.Count + kv.Value.BoarObjects.Count;
            LiveActiveCount = live;
        }

        private ActiveChunk LoadChunkEnvDeterministic(Vector2Int key)
        {
            int cx = key.x;
            int cz = key.y;
            int chunkIdx = ChunkCoordToIndex(cx, cz);
            var chunk = new ActiveChunk();

            var state = GameState.Instance;
            int seed = (cx + 1000) * 73856093 ^ (cz + 1000) * 19349663 ^ 421337;
            var rng = new System.Random(seed);

            float minX = (cx - 0.5f) * ChunkSize;
            float minZ = (cz - 0.5f) * ChunkSize;
            float treeClearSq = campTreeClearRadius * campTreeClearRadius;

            for (int i = 0; i < treesPerChunk; i++)
            {
                float x = minX + (float)rng.NextDouble() * ChunkSize;
                float z = minZ + (float)rng.NextDouble() * ChunkSize;
                float yaw = (float)rng.NextDouble() * 360f;
                float scale = 0.86f + (float)rng.NextDouble() * 0.42f;
                if (x * x + z * z < treeClearSq) continue;
                if (state != null && state.IsNodeCleared(TargetKind.Tree, chunkIdx, i)) continue;

                long treeKey = PackBoarKey(chunkIdx, i);
                SpawnPooledTarget(chunk.EnvObjects, TargetKind.Tree, new Vector3(x, SampleGroundHeight(x, z), z), yaw, scale, false, treeKey);
            }

            for (int i = 0; i < rocksPerChunk; i++)
            {
                float x = minX + (float)rng.NextDouble() * ChunkSize;
                float z = minZ + (float)rng.NextDouble() * ChunkSize;
                float yaw = (float)rng.NextDouble() * 360f;
                float scale = 0.82f + (float)rng.NextDouble() * 0.46f;
                if (x * x + z * z < treeClearSq - 25f) continue;
                if (state != null && state.IsNodeCleared(TargetKind.Stone, chunkIdx, i)) continue;

                long rockKey = PackBoarKey(chunkIdx, i);
                SpawnPooledTarget(chunk.EnvObjects, TargetKind.Stone, new Vector3(x, SampleGroundHeight(x, z), z), yaw, scale, false, rockKey);
            }

            return chunk;
        }

        private void LoadChunkBoarsDeterministic(Vector2Int key, ActiveChunk chunk)
        {
            chunk.HasBoars = true;
            int cx = key.x;
            int cz = key.y;
            int chunkIdx = ChunkCoordToIndex(cx, cz);

            var state = GameState.Instance;
            float goldenChance = StatCalculator.GetGoldenBoarChance(state);

            int seed = (cx + 2000) * 73856093 ^ (cz + 2000) * 19349663 ^ 913777;
            var rng = new System.Random(seed);

            float minX = (cx - 0.5f) * ChunkSize;
            float minZ = (cz - 0.5f) * ChunkSize;
            float boarClearSq = campClearRadius * campClearRadius;

            int boarCount = GetBoarCountForChunk(cx, cz);
            if (cx == 0 && cz == 0)
            {
                int slot = 0;
                int attempts = 0;
                while (slot < boarCount && attempts < 2000)
                {
                    attempts++;
                    float x = minX + (float)rng.NextDouble() * ChunkSize;
                    float z = minZ + (float)rng.NextDouble() * ChunkSize;
                    float yaw = (float)rng.NextDouble() * 360f;
                    float scale = 0.90f + (float)rng.NextDouble() * 0.22f;
                    float goldRoll = (float)rng.NextDouble();

                    if (x * x + z * z < boarClearSq) continue;

                    int thisSlot = slot++;
                    if (state != null && state.IsBoarDefeated(chunkIdx, thisSlot))
                        continue;

                    long packedKey = PackBoarKey(chunkIdx, thisSlot);
                    SpawnPooledTarget(chunk.BoarObjects, TargetKind.Boar, new Vector3(x, SampleGroundHeight(x, z), z), yaw, scale, goldRoll < goldenChance, packedKey);
                }
            }
            else
            {
                int gridSide = Mathf.CeilToInt(Mathf.Sqrt(boarCount));
                float cell = ChunkSize / gridSide;
                int slot = 0;
                for (int gx = 0; gx < gridSide && slot < boarCount; gx++)
                {
                    for (int gz = 0; gz < gridSide && slot < boarCount; gz++)
                    {
                        float x = minX + (gx + 0.12f + (float)rng.NextDouble() * 0.76f) * cell;
                        float z = minZ + (gz + 0.12f + (float)rng.NextDouble() * 0.76f) * cell;
                        float yaw = (float)rng.NextDouble() * 360f;
                        float scale = 0.90f + (float)rng.NextDouble() * 0.22f;
                        float goldRoll = (float)rng.NextDouble();

                        int thisSlot = slot++;
                        if (state != null && state.IsBoarDefeated(chunkIdx, thisSlot))
                            continue;

                        long packedKey = PackBoarKey(chunkIdx, thisSlot);
                        SpawnPooledTarget(chunk.BoarObjects, TargetKind.Boar, new Vector3(x, SampleGroundHeight(x, z), z), yaw, scale, goldRoll < goldenChance, packedKey);
                    }
                }
            }

            _activeChunks[key] = chunk;
        }

        private void SpawnPooledTarget(
            List<GameObject> bucket,
            TargetKind kind,
            Vector3 pos,
            float yaw,
            float scale,
            bool isGolden,
            long packedKey)
        {
            GameObject go = RentFromPool(kind);
            if (go == null) return;

            go.transform.SetParent(_liveRoot, true);
            go.transform.localScale = Vector3.one * scale;
            go.SetActive(true);

            var target = go.GetComponent<HitTargetBase>();
            if (target != null)
                target.ResetForPoolSpawn(pos, Quaternion.Euler(0f, yaw, 0f), isGolden, true, packedKey);
            else
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

            bucket.Add(go);
        }

        private void UnloadChunkBoarsOnly(ActiveChunk chunk)
        {
            for (int i = 0; i < chunk.BoarObjects.Count; i++)
            {
                var go = chunk.BoarObjects[i];
                if (go != null) ReturnToPool(TargetKind.Boar, go);
            }
            chunk.BoarObjects.Clear();
            chunk.HasBoars = false;
        }

        private void UnloadChunk(Vector2Int key)
        {
            if (!_activeChunks.TryGetValue(key, out var chunk)) return;
            UnloadChunkBoarsOnly(chunk);
            for (int i = 0; i < chunk.EnvObjects.Count; i++)
            {
                var go = chunk.EnvObjects[i];
                if (go == null) continue;
                var target = go.GetComponent<HitTargetBase>();
                TargetKind k = target != null ? target.Kind : TargetKind.Tree;
                ReturnToPool(k, go);
            }
            chunk.EnvObjects.Clear();
            _activeChunks.Remove(key);
        }

        /// <summary>
        /// Streams seamless stylized rolling grass ground tiles whenever the player travels beyond
        /// the central 1,200m x 1,200m Unity Terrain (covers the full 23.16 km x 23.16 km map!).
        /// </summary>
        private void UpdateFarGroundStreaming(Vector3 pPos, bool force)
        {
            Vector2Int tileCoord = new Vector2Int(
                Mathf.RoundToInt(pPos.x / GroundTileSize),
                Mathf.RoundToInt(pPos.z / GroundTileSize));

            if (!force && tileCoord == _lastGroundTile) return;
            _lastGroundTile = tileCoord;

            var toRemove = new List<Vector2Int>();
            foreach (var kv in _farGroundTiles)
            {
                if (Mathf.Abs(kv.Key.x - tileCoord.x) > 2 || Mathf.Abs(kv.Key.y - tileCoord.y) > 2)
                    toRemove.Add(kv.Key);
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                var tileObj = _farGroundTiles[toRemove[i]];
                _farGroundTiles.Remove(toRemove[i]);
                tileObj.SetActive(false);
                tileObj.transform.SetParent(_poolRoot, false);
                _groundTilePool.Enqueue(tileObj);
            }

            for (int dx = -2; dx <= 2; dx++)
            {
                for (int dz = -2; dz <= 2; dz++)
                {
                    var key = new Vector2Int(tileCoord.x + dx, tileCoord.y + dz);
                    // Central Unity Terrain covers [-600..+600] (tiles -3..+3 at 160m)
                    if (Mathf.Abs(key.x) <= 3 && Mathf.Abs(key.y) <= 3) continue;
                    if (_farGroundTiles.ContainsKey(key)) continue;

                    GameObject tileObj = RentOrBuildGroundTile(key);
                    _farGroundTiles[key] = tileObj;
                }
            }
        }

        private GameObject RentOrBuildGroundTile(Vector2Int tileKey)
        {
            GameObject go;
            MeshFilter mf;
            MeshCollider mc;
            if (_groundTilePool.Count > 0)
            {
                go = _groundTilePool.Dequeue();
                go.transform.SetParent(_groundRoot, false);
                go.SetActive(true);
                mf = go.GetComponent<MeshFilter>();
                mc = go.GetComponent<MeshCollider>();
            }
            else
            {
                go = new GameObject("FarGroundTile");
                go.transform.SetParent(_groundRoot, false);
                mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = farGroundMaterial;
                mc = go.AddComponent<MeshCollider>();
            }

            float originX = (tileKey.x - 0.5f) * GroundTileSize;
            float originZ = (tileKey.y - 0.5f) * GroundTileSize;
            go.transform.position = new Vector3(originX, 0f, originZ);
            go.name = $"FarGroundTile_{tileKey.x}_{tileKey.y}";

            int vertsPerSide = GroundTileRes + 1;
            Mesh mesh = mf.sharedMesh;
            if (mesh == null)
            {
                mesh = new Mesh { name = "ProceduralGroundTileMesh" };
                mf.sharedMesh = mesh;
            }

            var verts = new Vector3[vertsPerSide * vertsPerSide];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            float step = GroundTileSize / GroundTileRes;

            for (int z = 0; z < vertsPerSide; z++)
            {
                for (int x = 0; x < vertsPerSide; x++)
                {
                    int idx = z * vertsPerSide + x;
                    float lx = x * step;
                    float lz = z * step;
                    float wx = originX + lx;
                    float wz = originZ + lz;
                    verts[idx] = new Vector3(lx, WorldHeightField.SampleHeight(wx, wz), lz);
                    normals[idx] = WorldHeightField.SampleNormal(wx, wz);
                    uvs[idx] = new Vector2(wx / 14f, wz / 14f);
                }
            }

            var tris = new int[GroundTileRes * GroundTileRes * 6];
            int ti = 0;
            for (int z = 0; z < GroundTileRes; z++)
            {
                for (int x = 0; x < GroundTileRes; x++)
                {
                    int v0 = z * vertsPerSide + x;
                    int v1 = v0 + vertsPerSide;
                    int v2 = v0 + 1;
                    int v3 = v1 + 1;
                    tris[ti++] = v0; tris[ti++] = v1; tris[ti++] = v2;
                    tris[ti++] = v2; tris[ti++] = v1; tris[ti++] = v3;
                }
            }

            mesh.Clear();
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();

            mc.sharedMesh = null;
            mc.sharedMesh = mesh;
            return go;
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
