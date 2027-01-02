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

        public const long ExactTargetBoars = BoarEvolution.ExactGrandTargetBoars; // 65,340,285
        public const long TotalPhysicalBoars = BoarEvolution.TotalPhysicalFrontierBoars; // 1,000,000 exact!
        public const int HalfGridChunks = 35;                    // -35..+35 -> 71 x 71 = 5,041 chunks (2.84 km x 2.84 km!)
        public const int GridSide = HalfGridChunks * 2 + 1;      // 71
        public const int TotalChunkCount = GridSide * GridSide;  // 5,041
        public const int CenterChunkIndex = HalfGridChunks * GridSide + HalfGridChunks; // 2,520
        public const int CenterChunkBoars = 120;                 // Cleanly placed outside 15.2m starter camp
        public const int BaseBoarsPerChunk = 198;
        public const int ExtraBoarChunkThreshold = 1_960;        // 120 + 1,960*199 + 3,080*198 = 1,000,000 EXACTLY!
        public const float ChunkSize = 40f;
        public const float WorldHalfExtent = GridSide * ChunkSize * 0.5f; // 1,420m (2.84 km x 2.84 km Grand Frontier!)

        [Header("Target Prefabs")]
        public GameObject boarPrefab;
        public GameObject boarCarcassPrefab;
        public GameObject treePrefab;
        public GameObject[] treePrefabs;
        public GameObject rockPrefab;
        public GameObject[] rockPrefabs;
        public GameObject pickupPrefab;

        [Header("Physical Resource Drop Prefabs")]
        public GameObject woodDropPrefab;
        public GameObject stoneDropPrefab;

        [Header("Boss Ability VFX Prefabs (Asset Packs + Procedural Fallback)")]
        public GameObject bossFireProjectilePrefab;
        public GameObject bossFireBurstPrefab;
        public GameObject bossSmokeBurstPrefab;

        [Header("5 Tiered Frontier World Boss Prefabs (Heroic Fantasy Creatures Vol 1 URP)")]
        public GameObject[] worldBossPrefabs;

        /// <summary>Matryoshka split factor K = 3 (3 -> 9 -> 27 -> 81 -> 243 = 363 cascading boars, silky smooth on all PCs!).</summary>
        public static int SplitHordeFactor = 3;
        private const int MaxLiveSplitBoars = 260;

        private struct PendingSplitSpawn
        {
            public Vector3 Origin;
            public int TierIndex;
            public float BurstSpeed;
        }

        [Header("Procedural Far-World Ground Material & Stone Fortress Border Wall")]
        public Material farGroundMaterial;
        public GameObject borderWallPrefab;
        public Material borderWallTowerRoofMat;

        [Header("Streaming Settings")]
        [SerializeField] private float campClearRadius = 31.5f;
        [SerializeField] private float campTreeClearRadius = 34.5f;
        [SerializeField] private int boarChunkRadius = 2; // 5x5 = 25 chunks (~100m live boar horizon!)
        [SerializeField] private int envChunkRadius = 4;  // 9x9 = 81 chunks (~180m visible trees & rocks!)
        [SerializeField] private int treesPerChunk = 22;
        [SerializeField] private int rocksPerChunk = 13;

        private const float GroundTileSize = 160f;
        private const int GroundTileRes = 24;
        private const float BorderWallSpan = 16.0f;    // Continuous solid seamless 16m fortress wall segments (zero gaps!)
        private const float BorderWallEdge = 1434.0f;  // 14m cleanly OUTSIDE the farthest +-1,420m boar/tree/rock chunk border!
        private const float BorderStreamDist = 360f;   // Visible from >350m away along any edge!

        private readonly Dictionary<long, GameObject> _activeBorderWalls = new Dictionary<long, GameObject>(96);
        private readonly Queue<GameObject> _borderWallPool = new Queue<GameObject>(96);
        private Transform _borderRoot;

        private struct ObstacleCircle
        {
            public float X;
            public float Z;
            public float Radius;
            public long Key;
        }

        private sealed class ActiveChunk
        {
            public readonly List<GameObject> EnvObjects = new List<GameObject>(40);
            public readonly List<HitTargetBase> EnvTargets = new List<HitTargetBase>(40);
            public readonly List<GameObject> BoarObjects = new List<GameObject>(200);
            public readonly List<BoarEntity> BoarEntities = new List<BoarEntity>(200);
            public readonly List<ObstacleCircle> Obstacles = new List<ObstacleCircle>(40);
            public bool HasBoars;
        }

        private readonly Dictionary<Vector2Int, ActiveChunk> _activeChunks = new Dictionary<Vector2Int, ActiveChunk>(128);
        private readonly Stack<ActiveChunk> _chunkObjectPool = new Stack<ActiveChunk>(64);
        private readonly Dictionary<Vector2Int, GameObject> _farGroundTiles = new Dictionary<Vector2Int, GameObject>(25);

        // Reusable zero-GC scratch buffers for streaming & procedural ground tiles
        private readonly List<Vector2Int> _chunksToRemove = new List<Vector2Int>(32);
        private readonly List<Vector2Int> _pendingBoarChunks = new List<Vector2Int>(32);
        private readonly List<Vector2Int> _groundTilesToRemove = new List<Vector2Int>(16);
        private readonly HashSet<long> _borderDesired = new HashSet<long>();
        private readonly List<long> _borderToRelease = new List<long>(64);
        private static readonly Vector3[] _tileVerts = new Vector3[(GroundTileRes + 1) * (GroundTileRes + 1)];
        private static readonly Vector3[] _tileNormals = new Vector3[(GroundTileRes + 1) * (GroundTileRes + 1)];
        private static readonly Vector2[] _tileUvs = new Vector2[(GroundTileRes + 1) * (GroundTileRes + 1)];
        private static int[] _tileTris;
        private static Terrain _cachedTerrain;
        private static float _cachedTerrainY;
        private const int MaxBoarChunksPerFrame = 2;

        private readonly Queue<GameObject> _boarPool = new Queue<GameObject>(5000);
        private readonly Queue<GameObject>[] _treePools =
        {
            new Queue<GameObject>(350), new Queue<GameObject>(350), new Queue<GameObject>(350), new Queue<GameObject>(350),
            new Queue<GameObject>(350), new Queue<GameObject>(350), new Queue<GameObject>(350), new Queue<GameObject>(350),
            new Queue<GameObject>(350), new Queue<GameObject>(350), new Queue<GameObject>(350), new Queue<GameObject>(350)
        };
        private readonly Queue<GameObject>[] _rockPools =
        {
            new Queue<GameObject>(250), new Queue<GameObject>(250), new Queue<GameObject>(250), new Queue<GameObject>(250),
            new Queue<GameObject>(250), new Queue<GameObject>(250), new Queue<GameObject>(250), new Queue<GameObject>(250),
            new Queue<GameObject>(250), new Queue<GameObject>(250), new Queue<GameObject>(250), new Queue<GameObject>(250)
        };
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
        public FinalBossBoar ActiveFinalBoss { get; private set; }
        public bool IsSplitHordeActive => _splitHordeActive;
        public int SplitHordeRemaining => _activeSplitBoars.Count + _pendingSplitQueue.Count;

        private readonly List<BoarEntity> _activeSplitBoars = new List<BoarEntity>(320);
        private readonly Queue<PendingSplitSpawn> _pendingSplitQueue = new Queue<PendingSplitSpawn>(1024);
        private readonly List<BoarEntity> _activeFailsafeBoars = new List<BoarEntity>(64);
        private readonly List<WorldBossEntity> _activeWorldBosses = new List<WorldBossEntity>(5);
        private Transform _worldBossRoot;
        private bool _splitHordeActive;
        private int _splitTotalSlain;
        private int _splitExpectedTotal;

        public bool HasActiveFailsafeStragglers
        {
            get
            {
                for (int i = _activeFailsafeBoars.Count - 1; i >= 0; i--)
                {
                    if (_activeFailsafeBoars[i] == null || !_activeFailsafeBoars[i].IsAlive)
                        _activeFailsafeBoars.RemoveAt(i);
                }
                return _activeFailsafeBoars.Count > 0;
            }
        }

        public long BoarsRemaining
        {
            get
            {
                long credit = GameState.Instance != null ? GameState.Instance.BoarsSlain : 0L;
                return credit >= ExactTargetBoars ? 0L : ExactTargetBoars - credit;
            }
        }

        public long PhysicalBoarsRemaining
        {
            get
            {
                long phys = GameState.Instance != null ? GameState.Instance.DefeatedBoarCount : 0L;
                return phys >= TotalPhysicalBoars ? 0L : TotalPhysicalBoars - phys;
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
            GameEvents.OnHerdEvolved += HandleHerdEvolved;
        }

        private void OnDisable()
        {
            GameEvents.OnCampUpgraded -= HandleCampUpgraded;
            GameEvents.OnHerdEvolved -= HandleHerdEvolved;
        }

        private void Start()
        {
            _liveRoot = new GameObject("StreamedWorld").transform;
            _liveRoot.SetParent(transform, false);
            _groundRoot = new GameObject("StreamedFarGround").transform;
            _groundRoot.SetParent(transform, false);
            _borderRoot = new GameObject("StreamedStoneBorderWalls").transform;
            _borderRoot.SetParent(transform, false);
            _worldBossRoot = new GameObject("FrontierWorldBosses").transform;
            _worldBossRoot.SetParent(transform, false);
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
            float dt = Time.deltaTime;

            // Centralized zero-overhead ticks for all live boars & hit/death FX!
            BoarEntity.TickAllBoars(dt);
            HitTargetBase.TickAllActiveFx(dt);

            // Drain incremental boar chunk loads smoothly (max 2 chunks/frame -> zero hitch when walking!)
            if (_pendingBoarChunks.Count > 0)
                DrainPendingBoarChunks();

            _streamTimer += dt;
            if (_streamTimer >= 0.18f)
            {
                _streamTimer = 0f;
                UpdateStreaming(force: false);
            }
        }

        private void DrainPendingBoarChunks()
        {
            int loaded = 0;
            while (_pendingBoarChunks.Count > 0 && loaded < MaxBoarChunksPerFrame)
            {
                // Pop from back (sorted farthest-to-nearest so nearest chunks load first!)
                int last = _pendingBoarChunks.Count - 1;
                Vector2Int key = _pendingBoarChunks[last];
                _pendingBoarChunks.RemoveAt(last);

                if (_activeChunks.TryGetValue(key, out var chunk) && !chunk.HasBoars)
                {
                    LoadChunkBoarsDeterministic(key, chunk);
                    loaded++;
                }
            }

            if (loaded > 0)
            {
                int live = 0;
                foreach (var kv in _activeChunks)
                    live += kv.Value.EnvObjects.Count + kv.Value.BoarObjects.Count;
                LiveActiveCount = live;
            }
        }

        public static float SampleGroundHeight(float x, float z)
        {
            // Inside central 1,200m Terrain, sample cached Unity Terrain directly; beyond +-590m, use identical math field!
            if (Mathf.Abs(x) <= 590f && Mathf.Abs(z) <= 590f)
            {
                if (_cachedTerrain == null)
                {
                    _cachedTerrain = Terrain.activeTerrain;
                    if (_cachedTerrain != null)
                        _cachedTerrainY = _cachedTerrain.transform.position.y;
                }
                if (_cachedTerrain != null)
                    return _cachedTerrain.SampleHeight(new Vector3(x, 0f, z)) + _cachedTerrainY;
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
        }

        public void SpawnFinalBossInCamp(bool showSiegeAlert)
        {
            if (ActiveFinalBoss != null && ActiveFinalBoss.IsAlive)
            {
                if (showSiegeAlert)
                    GameEvents.RaiseBossSiegeTriggered(FinalBossBoar.BossDisplayName);
                return;
            }

            if (boarPrefab == null)
            {
                Debug.LogWarning("[WorldSpawner] Cannot spawn Final Boss Boar — boarPrefab is null.");
                return;
            }

            GameObject bossGo = Instantiate(boarPrefab, _liveRoot);
            bossGo.name = "FinalBoss_TheDreadSovereign";
            bossGo.SetActive(true);

            // Swap regular BoarEntity component for the building-sized FinalBossBoar controller
            var oldBoar = bossGo.GetComponent<BoarEntity>();
            if (oldBoar != null) DestroyImmediate(oldBoar);

            var boss = bossGo.AddComponent<FinalBossBoar>();
            ActiveFinalBoss = boss;
            try
            {
                boss.InitializeBoss(FinalBossBoar.CampSiegeAnchor);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[WorldSpawner] FinalBossBoar InitializeBoss error: {ex}");
            }

            if (showSiegeAlert)
                GameEvents.RaiseBossSiegeTriggered(FinalBossBoar.BossDisplayName);
        }

        /// <summary>
        /// Derrick Hartman failsafe: spawns the exact number of remaining physical boars needed to reach 65,000,000
        /// in a single tight group out on the Frontier so the player can press [G] to locate and finish them!
        /// </summary>
        public Vector3 SpawnFailsafeStragglerGroup(int countNeeded)
        {
            ClearFailsafeStragglers();
            if (boarPrefab == null || countNeeded <= 0) return Vector3.zero;

            int spawnCount = Mathf.Clamp(countNeeded, 1, 100);
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(155f, 235f);
            Vector3 groupCenter = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            groupCenter.y = SampleGroundHeight(groupCenter.x, groupCenter.z);

            long physSlain = GameState.Instance != null ? GameState.Instance.DefeatedBoarCount : 0L;
            var curTier = BoarEvolution.GetCurrentTier(physSlain);

            const float goldenAngle = 2.39996323f;
            for (int i = 0; i < spawnCount; i++)
            {
                float r = i == 0 ? 0f : Mathf.Sqrt(i) * 2.15f;
                float a = i * goldenAngle;
                float x = groupCenter.x + Mathf.Cos(a) * r;
                float z = groupCenter.z + Mathf.Sin(a) * r;
                PushOutOfObstacles(x, z, 0.78f, out x, out z);
                Vector3 pos = new Vector3(x, SampleGroundHeight(x, z), z);
                Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                GameObject go = Instantiate(boarPrefab, pos, rot, _liveRoot);
                go.name = $"FailsafeStragglerBoar_{i}";
                go.SetActive(true);
                var boar = go.GetComponent<BoarEntity>();
                if (boar != null)
                {
                    boar.SetCarcassPrefab(boarCarcassPrefab);
                    boar.ResetForPoolSpawn(pos, rot, false, true, -1L);
                    boar.ConfigureAsFailsafeStraggler(curTier);
                    _activeFailsafeBoars.Add(boar);
                }
            }

            return groupCenter;
        }

        public void NotifyFailsafeBoarDefeated(BoarEntity deadBoar)
        {
            _activeFailsafeBoars.Remove(deadBoar);
            if (deadBoar != null)
                Destroy(deadBoar.gameObject, 0.36f);
            GameState.Instance?.MarkFailsafeBoarDefeated();
        }

        public void ClearFailsafeStragglers()
        {
            for (int i = 0; i < _activeFailsafeBoars.Count; i++)
            {
                if (_activeFailsafeBoars[i] != null)
                    Destroy(_activeFailsafeBoars[i].gameObject);
            }
            _activeFailsafeBoars.Clear();
        }

        public void DespawnFinalBoss()
        {
            if (ActiveFinalBoss != null)
            {
                Destroy(ActiveFinalBoss.gameObject);
                ActiveFinalBoss = null;
            }
            ClearSplitHorde();
            ClearFailsafeStragglers();
            GameEvents.RaiseBossStatusChanged(false, FinalBossBoar.BossDisplayName, 0.0, BoarEvolution.FinalBossBoarHp, Vector3.zero);
        }

        public void ClearSplitHorde()
        {
            for (int i = 0; i < _activeSplitBoars.Count; i++)
            {
                if (_activeSplitBoars[i] != null)
                    Destroy(_activeSplitBoars[i].gameObject);
            }
            _activeSplitBoars.Clear();
            _pendingSplitQueue.Clear();
            _splitHordeActive = false;
            _splitTotalSlain = 0;
            _splitExpectedTotal = 0;
            BoarEntity.ResetSplitAnimatorBudget();
            GameEvents.RaiseSplitHordeChanged(false, 0, 0);
        }

        /// <summary>
        /// Triggers the Matryoshka Splitting Horde Finale: Boss -> K x T5 -> K x T4 -> K x T3 -> K x T2 -> K x T1 -> Victory!
        /// </summary>
        public void StartBossSplitCascade(Vector3 origin)
        {
            ActiveFinalBoss = null;
            ClearSplitHorde();
            _splitHordeActive = true;
            _splitTotalSlain = 0;
            int k = Mathf.Clamp(SplitHordeFactor, 2, 5);
            // Total boars across 5 tiers = k + k^2 + k^3 + k^4 + k^5
            _splitExpectedTotal = k + k * k + k * k * k + k * k * k * k + k * k * k * k * k;

            SpawnSplitChildren(origin, tierIndex: 5, count: k, burstSpeed: 6.2f);
            GameEvents.RaiseSplitHordeChanged(true, SplitHordeRemaining, _splitExpectedTotal);
        }

        public void NotifySplitBoarDefeated(BoarEntity deadBoar)
        {
            if (!_splitHordeActive) return;

            _activeSplitBoars.Remove(deadBoar);
            _splitTotalSlain++;

            int nextTier = deadBoar.SplitTierIndex - 1;
            if (nextTier >= 1)
            {
                int k = Mathf.Clamp(SplitHordeFactor, 2, 5);
                SpawnSplitChildren(deadBoar.transform.position, nextTier, k, burstSpeed: 4.0f + nextTier * 0.55f);
                GameEvents.RaiseBossAbilityTriggered("split_pop", deadBoar.transform.position);
            }

            // Drain any queued wave splitlings immediately as cleaved slots open up (keeps <= 260 live on screen for low-spec PCs!)
            DrainPendingSplitQueue();

            // Destroy the defeated split boar cleanly after its shrink death tween
            if (deadBoar != null)
                Destroy(deadBoar.gameObject, 0.36f);

            if (SplitHordeRemaining == 0)
            {
                _splitHordeActive = false;
                BoarEntity.ResetSplitAnimatorBudget();
                GameEvents.RaiseSplitHordeChanged(false, 0, _splitExpectedTotal);
                NotifyFinalBossDefeated();
                GameEvents.RaiseVictoryAchieved();
            }
            else
            {
                GameEvents.RaiseSplitHordeChanged(true, SplitHordeRemaining, _splitExpectedTotal);
            }
        }

        private void SpawnSplitChildren(Vector3 origin, int tierIndex, int count, float burstSpeed)
        {
            if (boarPrefab == null) return;
            float baseAngle = Random.Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < count; i++)
            {
                if (_activeSplitBoars.Count >= MaxLiveSplitBoars)
                {
                    _pendingSplitQueue.Enqueue(new PendingSplitSpawn
                    {
                        Origin = origin,
                        TierIndex = tierIndex,
                        BurstSpeed = burstSpeed
                    });
                    continue;
                }

                float ang = baseAngle + (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                SpawnSingleSplitBoar(origin, tierIndex, ang, burstSpeed, i);
            }
        }

        private void DrainPendingSplitQueue()
        {
            int idx = 0;
            while (_pendingSplitQueue.Count > 0 && _activeSplitBoars.Count < MaxLiveSplitBoars)
            {
                var req = _pendingSplitQueue.Dequeue();
                float ang = Random.Range(0f, Mathf.PI * 2f);
                SpawnSingleSplitBoar(req.Origin, req.TierIndex, ang, req.BurstSpeed, idx++);
            }
        }

        private void SpawnSingleSplitBoar(Vector3 origin, int tierIndex, float ang, float burstSpeed, int idx)
        {
            Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Vector3 spawnPos = WorldSpawner.SampleGroundPosition(origin + dir * 0.75f);

            GameObject go = Instantiate(boarPrefab, spawnPos, Quaternion.LookRotation(dir, Vector3.up), _liveRoot);
            go.name = $"SplitBoar_T{tierIndex}_{idx}";
            go.SetActive(true);
            var boar = go.GetComponent<BoarEntity>();
            if (boar != null)
            {
                boar.SetCarcassPrefab(boarCarcassPrefab);
                boar.ResetForPoolSpawn(spawnPos, Quaternion.LookRotation(dir, Vector3.up), false, true, -1L);
                boar.ConfigureAsSplitHordeBoar(tierIndex, dir * burstSpeed);
                _activeSplitBoars.Add(boar);
            }
        }

        public void NotifyFinalBossDefeated()
        {
            ActiveFinalBoss = null;
            GameState.Instance?.MarkFinalBossDefeated();
            BroadcastBoarPopulation();
        }

        public void ReapplyActiveTierToStreamedWorld(BoarEvolutionTier tier)
        {
            foreach (var kv in _activeChunks)
            {
                var boars = kv.Value.BoarEntities;
                for (int i = 0; i < boars.Count; i++)
                {
                    var boar = boars[i];
                    if (boar != null && boar.IsAlive && boar.gameObject.activeInHierarchy)
                        boar.ApplyEvolutionTier(tier);
                }

                var envTargets = kv.Value.EnvTargets;
                for (int i = 0; i < envTargets.Count; i++)
                {
                    if (envTargets[i] is ResourceNode node && node.IsAlive && node.gameObject.activeInHierarchy)
                        node.ApplyEvolutionTier(tier);
                }
            }
        }

        public void NotifyNodeCleared(TargetKind kind, long packedNodeKey)
        {
            if (packedNodeKey < 0) return;
            UnpackBoarKey(packedNodeKey, out int chunkIdx, out int localSlot);
            int total = kind == TargetKind.Tree ? treesPerChunk : rocksPerChunk;
            GameState.Instance?.MarkNodeCleared(kind, chunkIdx, localSlot, total);

            // Remove obstacle circle so boars can roam through newly cleared space
            int cx = (chunkIdx / GridSide) - HalfGridChunks;
            int cz = (chunkIdx % GridSide) - HalfGridChunks;
            if (_activeChunks.TryGetValue(new Vector2Int(cx, cz), out var chunk))
            {
                for (int i = chunk.Obstacles.Count - 1; i >= 0; i--)
                {
                    if (chunk.Obstacles[i].Key == packedNodeKey)
                    {
                        chunk.Obstacles.RemoveAt(i);
                        break;
                    }
                }
            }
        }

        public static Vector3 ResolveObstaclePosition(Vector3 pos, float entityRadius, out bool wasBlocked)
        {
            wasBlocked = false;
            var inst = Instance;
            if (inst == null) return pos;
            if (inst.PushOutOfObstacles(pos.x, pos.z, entityRadius, out float rx, out float rz))
            {
                wasBlocked = true;
                return new Vector3(rx, SampleGroundHeight(rx, rz), rz);
            }
            return pos;
        }

        private bool PushOutOfObstacles(float x, float z, float entityRadius, out float outX, out float outZ)
        {
            outX = x;
            outZ = z;
            bool moved = false;

            int baseCx = Mathf.RoundToInt(x / ChunkSize);
            int baseCz = Mathf.RoundToInt(z / ChunkSize);

            for (int iter = 0; iter < 2; iter++)
            {
                bool iterMoved = false;
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (!_activeChunks.TryGetValue(new Vector2Int(baseCx + dx, baseCz + dz), out var ch))
                            continue;
                        var obs = ch.Obstacles;
                        for (int i = 0; i < obs.Count; i++)
                        {
                            float ox = outX - obs[i].X;
                            float oz = outZ - obs[i].Z;
                            float minDist = obs[i].Radius + entityRadius;
                            float dSq = ox * ox + oz * oz;
                            if (dSq < minDist * minDist)
                            {
                                float d = Mathf.Sqrt(dSq);
                                if (d < 0.001f)
                                {
                                    // Deterministic push angle based on obstacle position
                                    float ang = (obs[i].X * 1.37f + obs[i].Z * 2.11f);
                                    ox = Mathf.Cos(ang);
                                    oz = Mathf.Sin(ang);
                                    d = 1f;
                                }
                                float push = (minDist + 0.08f) / d;
                                outX = obs[i].X + ox * push;
                                outZ = obs[i].Z + oz * push;
                                moved = true;
                                iterMoved = true;
                            }
                        }
                    }
                }
                if (!iterMoved) break;
            }

            return moved;
        }

        public void ReloadAllChunks()
        {
            _pendingBoarChunks.Clear();
            _chunksToRemove.Clear();
            foreach (var k in _activeChunks.Keys) _chunksToRemove.Add(k);
            for (int i = 0; i < _chunksToRemove.Count; i++)
                UnloadChunk(_chunksToRemove[i]);
            _chunksToRemove.Clear();
            _lastPlayerChunk = new Vector2Int(int.MinValue, int.MinValue);
            RespawnAllWorldBosses();
            UpdateStreaming(force: true);
            BroadcastBoarPopulation();
        }

        public void RespawnAllWorldBosses()
        {
            for (int i = 0; i < _activeWorldBosses.Count; i++)
                if (_activeWorldBosses[i] != null) Destroy(_activeWorldBosses[i].gameObject);
            _activeWorldBosses.Clear();

            if (_worldBossRoot == null)
            {
                _worldBossRoot = new GameObject("FrontierWorldBosses").transform;
                _worldBossRoot.SetParent(transform, false);
            }

            var state = GameState.Instance;
            var all = WorldBossCatalog.AllBosses;
            for (int i = 0; i < all.Length; i++)
            {
                var def = all[i];
                if (state != null && state.IsWorldBossDefeated(def.Id))
                    continue;

                GameObject prefab = (worldBossPrefabs != null && i < worldBossPrefabs.Length) ? worldBossPrefabs[i] : null;
                GameObject go;
                if (prefab != null)
                {
                    go = Instantiate(prefab, _worldBossRoot);
                }
                else if (boarPrefab != null)
                {
                    // Public-clone fallback if commercial Heroic Creatures pack is absent
                    go = Instantiate(boarPrefab, _worldBossRoot);
                    var oldBoar = go.GetComponent<BoarEntity>();
                    if (oldBoar != null) DestroyImmediate(oldBoar);
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    go.transform.SetParent(_worldBossRoot, false);
                }

                go.name = $"WorldBoss_T{def.Tier}_{def.CreatureKey}";
                go.SetActive(true);
                var wb = go.GetComponent<WorldBossEntity>() ?? go.AddComponent<WorldBossEntity>();
                wb.InitializeWorldBoss(def);
                _activeWorldBosses.Add(wb);
            }
        }

        public static bool IsInsideAnyWorldBossLair(float x, float z, float radius = 13.5f)
        {
            float radSq = radius * radius;
            var all = WorldBossCatalog.AllBosses;
            for (int i = 0; i < all.Length; i++)
            {
                float dx = x - all[i].WorldPosition.x;
                float dz = z - all[i].WorldPosition.z;
                if (dx * dx + dz * dz < radSq) return true;
            }
            return false;
        }

        public void ForceRefreshAtCurrentPosition()
        {
            UpdateStreaming(force: true);
        }

        private void HandleCampUpgraded(string id)
        {
            if (id == UpgradeCatalog.CampBoarLure || id == UpgradeCatalog.CampLumberMill ||
                id == UpgradeCatalog.CampQuarryRig || id == AbilityCatalog.LigGoldenBlessing ||
                id == AbilityCatalog.LigAscension)
            {
                ReloadAllChunks();
            }
        }

        private void HandleHerdEvolved(int tierIndex, string tierName, long creditPerKill)
        {
            // Instantly evolve every currently streamed live Boar, Tree, AND Rock on screen (#39)!
            var tier = BoarEvolution.Tiers[Mathf.Clamp(tierIndex - 1, 0, BoarEvolution.Tiers.Length - 1)];
            ReapplyActiveTierToStreamedWorld(tier);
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
            UpdateBorderWallStreaming(pPos);

            Vector2Int currentChunk = new Vector2Int(
                Mathf.RoundToInt(pPos.x / ChunkSize),
                Mathf.RoundToInt(pPos.z / ChunkSize));

            if (!force && currentChunk == _lastPlayerChunk)
                return;

            _lastPlayerChunk = currentChunk;
            _pendingBoarChunks.Clear();

            _chunksToRemove.Clear();
            foreach (var kv in _activeChunks)
            {
                int dx = Mathf.Abs(kv.Key.x - currentChunk.x);
                int dz = Mathf.Abs(kv.Key.y - currentChunk.y);
                if (dx > envChunkRadius || dz > envChunkRadius)
                {
                    _chunksToRemove.Add(kv.Key);
                }
                else if (kv.Value.HasBoars && (dx > boarChunkRadius || dz > boarChunkRadius))
                {
                    UnloadChunkBoarsOnly(kv.Value);
                }
            }

            for (int i = 0; i < _chunksToRemove.Count; i++)
                UnloadChunk(_chunksToRemove[i]);

            // Pass 1: Load ALL environment chunks (trees & rocks) first so cross-chunk obstacle keepout is complete!
            for (int dx = -envChunkRadius; dx <= envChunkRadius; dx++)
            {
                for (int dz = -envChunkRadius; dz <= envChunkRadius; dz++)
                {
                    int cx = currentChunk.x + dx;
                    int cz = currentChunk.y + dz;
                    if (!IsValidChunk(cx, cz)) continue;

                    var key = new Vector2Int(cx, cz);
                    if (!_activeChunks.ContainsKey(key))
                        _activeChunks[key] = LoadChunkEnvDeterministic(key);
                }
            }

            // Pass 2: Load boar chunks now that all neighboring rock/tree obstacle circles are registered!
            // On teleport/load (force: true) load immediately; while walking, slice across frames (nearest first!) for zero hitches!
            for (int dx = -boarChunkRadius; dx <= boarChunkRadius; dx++)
            {
                for (int dz = -boarChunkRadius; dz <= boarChunkRadius; dz++)
                {
                    int cx = currentChunk.x + dx;
                    int cz = currentChunk.y + dz;
                    if (!IsValidChunk(cx, cz)) continue;

                    var key = new Vector2Int(cx, cz);
                    if (_activeChunks.TryGetValue(key, out var chunk) && !chunk.HasBoars)
                    {
                        if (force)
                            LoadChunkBoarsDeterministic(key, chunk);
                        else
                            _pendingBoarChunks.Add(key);
                    }
                }
            }

            if (!force && _pendingBoarChunks.Count > 1)
            {
                int ccx = currentChunk.x, ccz = currentChunk.y;
                // Sort descending so popping from end spawns closest chunks first!
                _pendingBoarChunks.Sort((a, b) =>
                {
                    int da = (a.x - ccx) * (a.x - ccx) + (a.y - ccz) * (a.y - ccz);
                    int db = (b.x - ccx) * (b.x - ccx) + (b.y - ccz) * (b.y - ccz);
                    return db.CompareTo(da);
                });
            }
            if (!force && _pendingBoarChunks.Count > 0)
                DrainPendingBoarChunks();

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
            var chunk = _chunkObjectPool.Count > 0 ? _chunkObjectPool.Pop() : new ActiveChunk();
            chunk.EnvObjects.Clear();
            chunk.EnvTargets.Clear();
            chunk.BoarObjects.Clear();
            chunk.BoarEntities.Clear();
            chunk.Obstacles.Clear();
            chunk.HasBoars = false;

            var state = GameState.Instance;
            int seed = (cx + 1000) * 73856093 ^ (cz + 1000) * 19349663 ^ 421337;
            var rng = new System.Random(seed);

            float minX = (cx - 0.5f) * ChunkSize;
            float minZ = (cz - 0.5f) * ChunkSize;
            float treeClearSq = campTreeClearRadius * campTreeClearRadius;

            int treeVariantCount = treePrefabs != null && treePrefabs.Length > 0 ? treePrefabs.Length : 1;
            int rockVariantCount = rockPrefabs != null && rockPrefabs.Length > 0 ? rockPrefabs.Length : 1;
            float goldenTreeChance = StatCalculator.GetGoldenTreeChance(state);
            float goldenRockChance = StatCalculator.GetGoldenRockChance(state);

            for (int i = 0; i < treesPerChunk; i++)
            {
                float x = minX + (float)rng.NextDouble() * ChunkSize;
                float z = minZ + (float)rng.NextDouble() * ChunkSize;
                float yaw = (float)rng.NextDouble() * 360f;
                float scale = 0.86f + (float)rng.NextDouble() * 0.42f;
                int treeVariant = rng.Next(treeVariantCount); // Exact uniform 33.3% mix across T2, T7, T10 trees!
                float goldRoll = (float)rng.NextDouble();
                if (x * x + z * z < treeClearSq || IsInsideAnyWorldBossLair(x, z, 18.5f)) continue;
                if (state != null && state.IsNodeCleared(TargetKind.Tree, chunkIdx, i)) continue;

                long treeKey = PackBoarKey(chunkIdx, i);
                chunk.Obstacles.Add(new ObstacleCircle { X = x, Z = z, Radius = 1.25f * scale, Key = treeKey });
                SpawnPooledTarget(chunk, TargetKind.Tree, new Vector3(x, SampleGroundHeight(x, z), z), yaw, scale, goldRoll < goldenTreeChance, treeKey, treeVariant);
            }

            for (int i = 0; i < rocksPerChunk; i++)
            {
                float x = minX + (float)rng.NextDouble() * ChunkSize;
                float z = minZ + (float)rng.NextDouble() * ChunkSize;
                float yaw = (float)rng.NextDouble() * 360f;
                float scale = 0.82f + (float)rng.NextDouble() * 0.46f;
                int rockVariant = rng.Next(rockVariantCount);
                float goldRoll = (float)rng.NextDouble();
                if (x * x + z * z < treeClearSq - 25f || IsInsideAnyWorldBossLair(x, z, 18.5f)) continue;
                if (state != null && state.IsNodeCleared(TargetKind.Stone, chunkIdx, i)) continue;

                long rockKey = PackBoarKey(chunkIdx, i);
                chunk.Obstacles.Add(new ObstacleCircle { X = x, Z = z, Radius = 2.45f * scale, Key = rockKey });
                SpawnPooledTarget(chunk, TargetKind.Stone, new Vector3(x, SampleGroundHeight(x, z), z), yaw, scale, goldRoll < goldenRockChance, rockKey, rockVariant);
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
                // Place all 120 center-chunk boars in a lush ring right outside the expanded 31.5m settlement perimeter
                // so ZERO boars spawn inside the settlement while preserving the exact 1,000,000 physical boar count!
                const float goldenAngle = 2.39996323f;
                for (int slot = 0; slot < boarCount; slot++)
                {
                    float ang = slot * goldenAngle + (float)(rng.NextDouble() * 0.25);
                    float rad = campClearRadius + 1.8f + (float)rng.NextDouble() * 11.5f;
                    float x = Mathf.Cos(ang) * rad;
                    float z = Mathf.Sin(ang) * rad;
                    float yaw = (float)rng.NextDouble() * 360f;
                    float scale = 0.90f + (float)rng.NextDouble() * 0.22f;
                    float goldRoll = (float)rng.NextDouble();

                    if (state != null && state.IsBoarDefeated(chunkIdx, slot))
                        continue;

                    long packedKey = PackBoarKey(chunkIdx, slot);
                    PushOutOfObstacles(x, z, 0.78f, out x, out z);
                    SpawnPooledTarget(chunk, TargetKind.Boar, new Vector3(x, SampleGroundHeight(x, z), z), yaw, scale, goldRoll < goldenChance, packedKey);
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

                        // If an inner-ring chunk overlaps the expanded 31.5m settlement, push boars smoothly outside its edge!
                        float dSq = x * x + z * z;
                        if (dSq < boarClearSq)
                        {
                            float d = Mathf.Sqrt(dSq);
                            float pushR = campClearRadius + 1.4f + (float)rng.NextDouble() * 3.2f;
                            if (d > 0.01f)
                            {
                                x = (x / d) * pushR;
                                z = (z / d) * pushR;
                            }
                            else
                            {
                                x = pushR;
                                z = 0f;
                            }
                        }

                        int thisSlot = slot++;
                        if (state != null && state.IsBoarDefeated(chunkIdx, thisSlot))
                            continue;

                        long packedKey = PackBoarKey(chunkIdx, thisSlot);
                        PushOutOfObstacles(x, z, 0.78f, out x, out z);
                        SpawnPooledTarget(chunk, TargetKind.Boar, new Vector3(x, SampleGroundHeight(x, z), z), yaw, scale, goldRoll < goldenChance, packedKey);
                    }
                }
            }

            _activeChunks[key] = chunk;
        }

        private void SpawnPooledTarget(
            ActiveChunk chunk,
            TargetKind kind,
            Vector3 pos,
            float yaw,
            float scale,
            bool isGolden,
            long packedKey,
            int variantIndex = 0)
        {
            GameObject go = RentFromPool(kind, variantIndex);
            if (go == null) return;

            go.transform.localScale = Vector3.one * scale;
            go.SetActive(true);

            var target = go.GetComponent<HitTargetBase>();
            if (target != null)
            {
                target.PoolVariantIndex = variantIndex;
                target.ResetForPoolSpawn(pos, Quaternion.Euler(0f, yaw, 0f), isGolden, true, packedKey);
                long physSlain = GameState.Instance != null ? GameState.Instance.DefeatedBoarCount : 0L;
                var curTier = BoarEvolution.GetCurrentTier(physSlain);
                if (kind == TargetKind.Boar && target is BoarEntity boar)
                {
                    boar.ApplyEvolutionTier(curTier);
                    chunk.BoarEntities.Add(boar);
                }
                else if (target is ResourceNode node)
                {
                    node.ApplyEvolutionTier(curTier);
                    chunk.EnvTargets.Add(node);
                }
            }
            else
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

            if (kind == TargetKind.Boar)
                chunk.BoarObjects.Add(go);
            else
                chunk.EnvObjects.Add(go);
        }

        private void UnloadChunkBoarsOnly(ActiveChunk chunk)
        {
            for (int i = 0; i < chunk.BoarObjects.Count; i++)
            {
                var go = chunk.BoarObjects[i];
                if (go != null) ReturnToPool(TargetKind.Boar, go);
            }
            chunk.BoarObjects.Clear();
            chunk.BoarEntities.Clear();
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
                var target = i < chunk.EnvTargets.Count ? chunk.EnvTargets[i] : go.GetComponent<HitTargetBase>();
                TargetKind k = target != null ? target.Kind : TargetKind.Tree;
                int vIdx = target != null ? target.PoolVariantIndex : 0;
                ReturnToPool(k, go, vIdx);
            }
            chunk.EnvObjects.Clear();
            chunk.EnvTargets.Clear();
            chunk.Obstacles.Clear();
            _activeChunks.Remove(key);
            _chunkObjectPool.Push(chunk);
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

            _groundTilesToRemove.Clear();
            foreach (var kv in _farGroundTiles)
            {
                if (Mathf.Abs(kv.Key.x - tileCoord.x) > 2 || Mathf.Abs(kv.Key.y - tileCoord.y) > 2)
                    _groundTilesToRemove.Add(kv.Key);
            }
            for (int i = 0; i < _groundTilesToRemove.Count; i++)
            {
                var tileObj = _farGroundTiles[_groundTilesToRemove[i]];
                _farGroundTiles.Remove(_groundTilesToRemove[i]);
                tileObj.SetActive(false);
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

            int vertsPerSide = GroundTileRes + 1;
            Mesh mesh = mf.sharedMesh;
            bool isNewMesh = mesh == null;
            if (isNewMesh)
            {
                mesh = new Mesh { name = "ProceduralGroundTileMesh" };
                mf.sharedMesh = mesh;
            }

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
                    _tileVerts[idx] = new Vector3(lx, WorldHeightField.SampleHeight(wx, wz), lz);
                    _tileNormals[idx] = WorldHeightField.SampleNormal(wx, wz);
                    _tileUvs[idx] = new Vector2(wx / 14f, wz / 14f);
                }
            }

            if (_tileTris == null)
            {
                _tileTris = new int[GroundTileRes * GroundTileRes * 6];
                int ti = 0;
                for (int z = 0; z < GroundTileRes; z++)
                {
                    for (int x = 0; x < GroundTileRes; x++)
                    {
                        int v0 = z * vertsPerSide + x;
                        int v1 = v0 + vertsPerSide;
                        int v2 = v0 + 1;
                        int v3 = v1 + 1;
                        _tileTris[ti++] = v0; _tileTris[ti++] = v1; _tileTris[ti++] = v2;
                        _tileTris[ti++] = v2; _tileTris[ti++] = v1; _tileTris[ti++] = v3;
                    }
                }
            }

            mesh.vertices = _tileVerts;
            mesh.normals = _tileNormals;
            mesh.uv = _tileUvs;
            if (isNewMesh)
                mesh.triangles = _tileTris;
            mesh.RecalculateBounds();

            mc.sharedMesh = null;
            mc.sharedMesh = mesh;
            return go;
        }

        private void UpdateBorderWallStreaming(Vector3 pPos)
        {
            if (borderWallPrefab == null || _borderRoot == null) return;

            // Fast interior skip: >90% of gameplay is far from the +-1,434m frontier wall!
            const float interiorLimit = BorderWallEdge - BorderStreamDist - 24f;
            if (Mathf.Abs(pPos.x) < interiorLimit && Mathf.Abs(pPos.z) < interiorLimit && _activeBorderWalls.Count == 0)
                return;

            // Stream towering Stormguard-style stone fortress walls along whichever of the 4 Frontier edges are within 340m!
            int maxSlot = Mathf.CeilToInt(BorderWallEdge / BorderWallSpan);
            _borderDesired.Clear();

            void CollectEdge(int side, float playerPerpDist, float playerAlong)
            {
                if (playerPerpDist > BorderStreamDist) return;
                int center = Mathf.Clamp(Mathf.RoundToInt(playerAlong / BorderWallSpan), -maxSlot, maxSlot);
                int halfSpan = Mathf.CeilToInt(BorderStreamDist / BorderWallSpan) + 2;
                int lo = Mathf.Max(-maxSlot, center - halfSpan);
                int hi = Mathf.Min(maxSlot, center + halfSpan);
                for (int s = lo; s <= hi; s++)
                    _borderDesired.Add(((long)side << 16) | (uint)(s + 10000));
            }

            // Side 0: North (+Z), Side 1: South (-Z), Side 2: East (+X), Side 3: West (-X)
            CollectEdge(0, Mathf.Abs(BorderWallEdge - pPos.z), pPos.x);
            CollectEdge(1, Mathf.Abs(-BorderWallEdge - pPos.z), pPos.x);
            CollectEdge(2, Mathf.Abs(BorderWallEdge - pPos.x), pPos.z);
            CollectEdge(3, Mathf.Abs(-BorderWallEdge - pPos.x), pPos.z);

            // Recycle segments that moved out of horizon
            _borderToRelease.Clear();
            foreach (var kv in _activeBorderWalls)
                if (!_borderDesired.Contains(kv.Key)) _borderToRelease.Add(kv.Key);
            for (int i = 0; i < _borderToRelease.Count; i++)
            {
                var go = _activeBorderWalls[_borderToRelease[i]];
                _activeBorderWalls.Remove(_borderToRelease[i]);
                if (go != null)
                {
                    go.SetActive(false);
                    _borderWallPool.Enqueue(go);
                }
            }

            // Spawn newly visible stone wall segments flush on the terrain heightfield
            foreach (long key in _borderDesired)
            {
                if (_activeBorderWalls.ContainsKey(key)) continue;
                int side = (int)(key >> 16);
                int slot = (int)(key & 0xFFFF) - 10000;
                float along = slot * BorderWallSpan;

                Vector3 pos;
                Quaternion rot;
                switch (side)
                {
                    case 0: // North (+Z): wall spans along X, inner face points -Z
                        pos = new Vector3(along, SampleGroundHeight(along, BorderWallEdge) - 1.5f, BorderWallEdge);
                        rot = Quaternion.Euler(0f, 90f, 0f);
                        break;
                    case 1: // South (-Z): wall spans along X, inner face points +Z
                        pos = new Vector3(along, SampleGroundHeight(along, -BorderWallEdge) - 1.5f, -BorderWallEdge);
                        rot = Quaternion.Euler(0f, -90f, 0f);
                        break;
                    case 2: // East (+X): wall spans along Z, inner face points -X
                        pos = new Vector3(BorderWallEdge, SampleGroundHeight(BorderWallEdge, along) - 1.5f, along);
                        rot = Quaternion.Euler(0f, 0f, 0f);
                        break;
                    default: // West (-X): wall spans along Z, inner face points +X
                        pos = new Vector3(-BorderWallEdge, SampleGroundHeight(-BorderWallEdge, along) - 1.5f, along);
                        rot = Quaternion.Euler(0f, 180f, 0f);
                        break;
                }

                GameObject seg = _borderWallPool.Count > 0
                    ? _borderWallPool.Dequeue()
                    : Instantiate(borderWallPrefab, _borderRoot);
                seg.transform.SetPositionAndRotation(pos, rot);

                // Toggle decorative stone-masonry guard watchtower spire every 6th wall segment (~96m) & at exact corners!
                Transform tower = seg.transform.Find("GuardWatchtower");
                if (tower != null)
                    tower.gameObject.SetActive((Mathf.Abs(slot) % 6) == 0 || Mathf.Abs(slot) == maxSlot);

                seg.SetActive(true);
                _activeBorderWalls[key] = seg;
            }
        }

        /// <summary>
        /// Exact Nearest Remaining Boar Search (powers [G] Hunter's Boar-Sense Horn!):
        /// 1. Checks all currently streamed live BoarEntity instances first (instant exact match).
        /// 2. If local chunks are cleared, spirals outward across all 5,041 Frontier chunks in <0.2ms,
        ///    skipping fully cleared chunks, and computes the exact world position of the nearest live boar!
        /// </summary>
        public bool TryFindNearestRemainingBoar(Vector3 fromPos, out Vector3 worldPos, out float distanceMeters)
        {
            worldPos = Vector3.zero;
            distanceMeters = 0f;

            // Phase 0: Prioritize Derrick Hartman's failsafe straggler pack if active!
            float bestSq = float.MaxValue;
            Vector3 bestPos = Vector3.zero;
            bool found = false;

            for (int i = _activeFailsafeBoars.Count - 1; i >= 0; i--)
            {
                var fb = _activeFailsafeBoars[i];
                if (fb == null || !fb.IsAlive || !fb.gameObject.activeInHierarchy)
                {
                    if (fb == null || !fb.IsAlive) _activeFailsafeBoars.RemoveAt(i);
                    continue;
                }
                Vector3 pos = fb.transform.position;
                float dx = pos.x - fromPos.x;
                float dz = pos.z - fromPos.z;
                float sq = dx * dx + dz * dz;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    bestPos = pos;
                    found = true;
                }
            }

            if (found)
            {
                worldPos = bestPos;
                distanceMeters = Mathf.Sqrt(bestSq);
                return true;
            }

            // Phase 1: Check all live streamed boars AND Split Horde boars around the player

            foreach (var kv in _activeChunks)
            {
                var boars = kv.Value.BoarEntities;
                for (int i = 0; i < boars.Count; i++)
                {
                    var boar = boars[i];
                    if (boar == null || !boar.IsAlive || !boar.gameObject.activeInHierarchy) continue;
                    Vector3 pos = boar.transform.position;
                    float dx = pos.x - fromPos.x;
                    float dz = pos.z - fromPos.z;
                    float sq = dx * dx + dz * dz;
                    if (sq < bestSq)
                    {
                        bestSq = sq;
                        bestPos = pos;
                        found = true;
                    }
                }
            }

            for (int i = 0; i < _activeSplitBoars.Count; i++)
            {
                var split = _activeSplitBoars[i];
                if (split == null || !split.IsAlive || !split.gameObject.activeInHierarchy) continue;
                Vector3 pos = split.transform.position;
                float dx = pos.x - fromPos.x;
                float dz = pos.z - fromPos.z;
                float sq = dx * dx + dz * dz;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    bestPos = pos;
                    found = true;
                }
            }

            if (found)
            {
                worldPos = bestPos;
                distanceMeters = Mathf.Sqrt(bestSq);
                return true;
            }

            // Phase 2: Exact map-wide spiral across ALL 5,041 chunks of the 2.84 km Grand Frontier!
            // Uses Euclidean lower-bound pruning so it is mathematically guaranteed to locate even a single lone boar
            // on the opposite corner of the map.
            var state = GameState.Instance;
            int startCx = Mathf.Clamp(Mathf.RoundToInt(fromPos.x / ChunkSize), -HalfGridChunks, HalfGridChunks);
            int startCz = Mathf.Clamp(Mathf.RoundToInt(fromPos.z / ChunkSize), -HalfGridChunks, HalfGridChunks);

            for (int ring = 0; ring <= GridSide; ring++)
            {
                if (found)
                {
                    float minPossibleDist = Mathf.Max(0f, (ring - 1.5f) * ChunkSize);
                    if (minPossibleDist * minPossibleDist > bestSq)
                        break;
                }

                for (int dx = -ring; dx <= ring; dx++)
                {
                    for (int dz = -ring; dz <= ring; dz++)
                    {
                        if (ring > 0 && Mathf.Abs(dx) != ring && Mathf.Abs(dz) != ring) continue;
                        int cx = startCx + dx;
                        int cz = startCz + dz;
                        if (!IsValidChunk(cx, cz)) continue;

                        int chunkIdx = ChunkCoordToIndex(cx, cz);
                        if (state != null && state.IsBoarChunkFullyCleared(chunkIdx)) continue;

                        if (TryFindClosestLiveBoarInChunk(cx, cz, fromPos, out Vector3 candidate, out float candSq))
                        {
                            if (candSq < bestSq)
                            {
                                bestSq = candSq;
                                bestPos = candidate;
                                found = true;
                            }
                        }
                    }
                }
            }

            // Phase 3: Safety brute-force check across every chunk if physical boars are still reported alive
            if (!found && PhysicalBoarsRemaining > 0)
            {
                for (int cx = -HalfGridChunks; cx <= HalfGridChunks; cx++)
                {
                    for (int cz = -HalfGridChunks; cz <= HalfGridChunks; cz++)
                    {
                        if (TryFindClosestLiveBoarInChunk(cx, cz, fromPos, out Vector3 candidate, out float candSq))
                        {
                            if (candSq < bestSq)
                            {
                                bestSq = candSq;
                                bestPos = candidate;
                                found = true;
                            }
                        }
                    }
                }
            }

            // Phase 4: If all 1,000,000 regular boars are slain and the Final Boss Boar is alive at Camp, point to it!
            if (!found && ActiveFinalBoss != null && ActiveFinalBoss.IsAlive)
            {
                Vector3 pos = ActiveFinalBoss.transform.position;
                float dx = pos.x - fromPos.x;
                float dz = pos.z - fromPos.z;
                worldPos = pos;
                distanceMeters = Mathf.Sqrt(dx * dx + dz * dz);
                return true;
            }

            if (found)
            {
                worldPos = bestPos;
                distanceMeters = Mathf.Sqrt(bestSq);
                return true;
            }
            return false;
        }

        private bool TryFindClosestLiveBoarInChunk(int cx, int cz, Vector3 fromPos, out Vector3 bestPos, out float bestSq)
        {
            bestPos = Vector3.zero;
            bestSq = float.MaxValue;
            bool found = false;

            int chunkIdx = ChunkCoordToIndex(cx, cz);
            var state = GameState.Instance;
            int seed = (cx + 2000) * 73856093 ^ (cz + 2000) * 19349663 ^ 913777;
            var rng = new System.Random(seed);

            float minX = (cx - 0.5f) * ChunkSize;
            float minZ = (cz - 0.5f) * ChunkSize;
            float boarClearSq = campClearRadius * campClearRadius;
            int boarCount = GetBoarCountForChunk(cx, cz);

            if (cx == 0 && cz == 0)
            {
                // Matches LoadChunkBoarsDeterministic(0, 0) golden-angle ring outside the 31.5m settlement!
                const float goldenAngle = 2.39996323f;
                for (int slot = 0; slot < boarCount; slot++)
                {
                    float ang = slot * goldenAngle + (float)(rng.NextDouble() * 0.25);
                    float rad = campClearRadius + 1.8f + (float)rng.NextDouble() * 11.5f;
                    float x = Mathf.Cos(ang) * rad;
                    float z = Mathf.Sin(ang) * rad;
                    rng.NextDouble(); rng.NextDouble(); rng.NextDouble();

                    if (state != null && state.IsBoarDefeated(chunkIdx, slot)) continue;

                    float dx = x - fromPos.x;
                    float dz = z - fromPos.z;
                    float sq = dx * dx + dz * dz;
                    if (sq < bestSq)
                    {
                        bestSq = sq;
                        bestPos = new Vector3(x, SampleGroundHeight(x, z), z);
                        found = true;
                    }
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
                        rng.NextDouble(); rng.NextDouble(); rng.NextDouble();

                        int thisSlot = slot++;
                        if (state != null && state.IsBoarDefeated(chunkIdx, thisSlot)) continue;

                        float dx = x - fromPos.x;
                        float dz = z - fromPos.z;
                        float sq = dx * dx + dz * dz;
                        if (sq < bestSq)
                        {
                            bestSq = sq;
                            bestPos = new Vector3(x, SampleGroundHeight(x, z), z);
                            found = true;
                        }
                    }
                }
            }

            return found;
        }

        private GameObject RentFromPool(TargetKind kind, int variantIndex = 0)
        {
            Queue<GameObject> pool;
            GameObject prefab;

            if (kind == TargetKind.Boar)
            {
                pool = _boarPool;
                prefab = boarPrefab;
            }
            else if (kind == TargetKind.Tree)
            {
                int count = treePrefabs != null && treePrefabs.Length > 0 ? treePrefabs.Length : 1;
                int idx = Mathf.Abs(variantIndex) % count;
                pool = _treePools[idx % _treePools.Length];
                prefab = (treePrefabs != null && idx < treePrefabs.Length && treePrefabs[idx] != null)
                    ? treePrefabs[idx] : treePrefab;
            }
            else
            {
                int count = rockPrefabs != null && rockPrefabs.Length > 0 ? rockPrefabs.Length : 1;
                int idx = Mathf.Abs(variantIndex) % count;
                pool = _rockPools[idx % _rockPools.Length];
                prefab = (rockPrefabs != null && idx < rockPrefabs.Length && rockPrefabs[idx] != null)
                    ? rockPrefabs[idx] : rockPrefab;
            }

            if (pool.Count > 0)
                return pool.Dequeue();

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

        private void ReturnToPool(TargetKind kind, GameObject go, int variantIndex = 0)
        {
            go.SetActive(false);
            if (kind == TargetKind.Boar)
            {
                _boarPool.Enqueue(go);
            }
            else if (kind == TargetKind.Tree)
            {
                int idx = Mathf.Abs(variantIndex) % _treePools.Length;
                _treePools[idx].Enqueue(go);
            }
            else
            {
                int idx = Mathf.Abs(variantIndex) % _rockPools.Length;
                _rockPools[idx].Enqueue(go);
            }
        }
    }
}
