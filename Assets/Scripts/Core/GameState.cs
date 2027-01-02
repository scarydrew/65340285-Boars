using System;
using System.Collections.Generic;
using System.IO;
using Incremental.Player;
using Incremental.Progression;
using Incremental.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Core
{
    [Serializable]
    public sealed class StringIntPair
    {
        public string key;
        public int value;
    }

    [Serializable]
    public sealed class StringStringPair
    {
        public string key;
        public string value;
    }

    [Serializable]
    public sealed class SaveData
    {
        public int saveVersion = GameState.CurrentSaveVersion;
        public int slotIndex = 1;
        public string lastSavedUtc = "";
        public double playtimeSeconds;
        public double meat;
        public double wood;
        public double stone;
        public int level = 1;
        public double xp;
        public long boarsSlain;
        public long physicalBoarsSlain;
        public bool finalBossSpawned;
        public bool finalBossDefeated;
        public long treesChopped;
        public long stonesSmashed;
        public string equippedGearId = "";
        public float playerX;
        public float playerY = 0.08f;
        public float playerZ = -4.6f;
        public bool hasSavedPlayerPos;
        public float timeOfDay = 10.5f;
        public List<StringIntPair> characterUpgradeRanks = new List<StringIntPair>();
        public List<StringIntPair> campUpgradeRanks = new List<StringIntPair>();
        public List<string> unlockedCampUpgrades = new List<string>(); // Legacy v0.2 compat
        public List<StringIntPair> abilityRanks = new List<StringIntPair>();
        public List<string> craftedGearIds = new List<string>();
        public List<StringStringPair> equippedSlots = new List<StringStringPair>();
        public List<string> defeatedWorldBossIds = new List<string>();
        public List<int> revealedBossTiers = new List<int>();
        public bool grieferDefeated;
        public bool hasDeathLoot;
        public float deathLootX;
        public float deathLootY;
        public float deathLootZ;
        public List<int> deathLootKinds = new List<int>();
        public List<double> deathLootValues = new List<double>();
        public bool shownHintBoarGrinder;
        public bool shownHintMeatChest;
        public bool shownHintWoodChest;
        public bool shownHintStoneChest;
    }

    public struct SaveSlotSummary
    {
        public int SlotIndex;
        public bool HasSave;
        public int Level;
        public long BoarsSlain;
        public long BoarsRemaining;
        public double Meat;
        public double Wood;
        public double Stone;
        public double PlaytimeSeconds;
        public string LastSavedUtc;
    }

    /// <summary>
    /// Persistent 3-slot Save System:
    /// - Double-precision resources & character upgrade ranks
    /// - Multi-rank Camp Building upgrades (Forge, Jeweler, Totem, Hearthstone, Bulk Dump, etc.)
    /// - 4-Class Tier-Gated Ability Talent Trees (1 point per level-up + free respec)
    /// - 9-Slot RPG Paperdoll Equipment (Weapon, WoodTool, MiningTool, Head, Chest, Legs, Ring1, Ring2, Necklace)
    /// - Permanent sparse-bitset registries for ALL 65,340,285 Boars, Trees, and Rocks!
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }
        public const int MaxSaveSlots = 3;
        public const int CurrentSaveVersion = 2; // v2 = 2.84 km Grand Frontier (71x71 chunks, 1M physical boars + Herd Evolution)

        public const string SlotWeapon     = "Weapon";
        public const string SlotWoodTool   = "WoodTool";
        public const string SlotMiningTool = "MiningTool";
        public const string SlotHead       = "Head";
        public const string SlotShoulders  = "Shoulders";
        public const string SlotChest      = "Chest";
        public const string SlotHands      = "Hands";
        public const string SlotLegs       = "Legs";
        public const string SlotFeet       = "Feet";
        public const string SlotBackpack   = "Backpack";
        public const string SlotLantern    = "Lantern";
        public const string SlotRing1      = "Ring1";
        public const string SlotRing2      = "Ring2";
        public const string SlotNecklace   = "Necklace";

        public static readonly string[] AllEquipSlotKeys =
        {
            SlotHead, SlotShoulders, SlotNecklace, SlotChest, SlotHands,
            SlotBackpack, SlotLantern, SlotLegs, SlotFeet,
            SlotRing1, SlotRing2, SlotWeapon, SlotWoodTool, SlotMiningTool
        };

        private SaveData _data = new SaveData();
        private readonly Dictionary<string, int> _charRanks = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _campRanks = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _abilityRanks = new Dictionary<string, int>();
        private readonly HashSet<string> _craftedGear = new HashSet<string>();
        private readonly Dictionary<string, string> _equippedSlots = new Dictionary<string, string>();
        private readonly HashSet<string> _defeatedWorldBosses = new HashSet<string>();
        private readonly HashSet<int> _revealedBossTiers = new HashSet<int>();
        private readonly List<GearDef> _cachedEquippedGear = new List<GearDef>(13);
        private bool _equippedGearCacheDirty = true;
        private int _cachedSpentAbilityPoints;
        private bool _spentApCacheDirty = true;
        private ThirdPersonController _cachedPlayerCtrl;

        public int StatVersion { get; private set; }

        private void InvalidateStats(bool equipmentChanged = false, bool abilitiesChanged = false)
        {
            StatVersion++;
            if (equipmentChanged) _equippedGearCacheDirty = true;
            if (abilitiesChanged) _spentApCacheDirty = true;
        }

        private readonly BoarClearRegistry _boarRegistry = new BoarClearRegistry();
        private readonly BoarClearRegistry _treeRegistry = new BoarClearRegistry();
        private readonly BoarClearRegistry _rockRegistry = new BoarClearRegistry();
        private readonly HashSet<int> _exploredClearedChunks = new HashSet<int>();

        private float _saveTimer;
        private bool _dirty;
        private bool _boarsDirty;
        private bool _treesDirty;
        private bool _rocksDirty;

        public int ActiveSlot { get; private set; } = -1;
        public bool IsSessionActive => ActiveSlot >= 1 && ActiveSlot <= MaxSaveSlots;

        public double Meat => _data.meat;
        public double Wood => _data.wood;
        public double Stone => _data.stone;
        public int Level => _data.level;
        public double Xp => _data.xp;
        public double XpToNextLevel => CalculateXpToNext(_data.level);
        public long BoarsSlain => _data.boarsSlain;
        public bool FinalBossSpawned => _data.finalBossSpawned;
        public bool FinalBossDefeated => _data.finalBossDefeated;
        public int CraftedGearCount => _craftedGear.Count;
        public long TreesChopped => _data.treesChopped;
        public long StonesSmashed => _data.stonesSmashed;
        public long DefeatedBoarCount => Math.Max(_data.physicalBoarsSlain, _boarRegistry.TotalDefeatedCount);
        public long ClearedTreeCount => _treeRegistry.TotalDefeatedCount;
        public long ClearedRockCount => _rockRegistry.TotalDefeatedCount;
        public int TouchedBoarChunks => _boarRegistry.TouchedChunkCount;
        public string EquippedGearId => _data.equippedGearId ?? string.Empty;
        public double PlaytimeSeconds => _data.playtimeSeconds;

        // Ability Points: 1 point earned for every level-up (Level - 1) + any Dev Tools bonus points
        public int DevBonusAbilityPoints { get; private set; }
        public int TotalAbilityPoints => Math.Max(0, _data.level - 1) + DevBonusAbilityPoints;
        public bool HasEquippedBackpack => !string.IsNullOrEmpty(GetEquippedGearIdInSlot(SlotBackpack));
        public int SpentAbilityPoints
        {
            get
            {
                if (_spentApCacheDirty)
                {
                    int sum = 0;
                    foreach (var kv in _abilityRanks) sum += kv.Value;
                    _cachedSpentAbilityPoints = sum;
                    _spentApCacheDirty = false;
                }
                return _cachedSpentAbilityPoints;
            }
        }
        public int UnspentAbilityPoints => Math.Max(0, TotalAbilityPoints - SpentAbilityPoints);

        private static string GetSlotJsonPath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"boars_save_slot_{slot}.json");
        private static string GetSlotBackupJsonPath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"boars_save_slot_{slot}.json.bak");
        private static string GetSlotTempJsonPath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"boars_save_slot_{slot}.json.tmp");
        private static string GetSlotBoarsPath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"boars_save_slot_{slot}_boars.bin");
        private static string GetSlotTreesPath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"boars_save_slot_{slot}_trees.bin");
        private static string GetSlotRocksPath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"boars_save_slot_{slot}_rocks.bin");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            MigrateLegacyDefaultCompanySaves();
        }

        /// <summary>
        /// One-time non-destructive migration from pre-Steam "DefaultCompany" save folder to "Scarydrew Studio"
        /// so existing players keep all 3 save slots seamlessly.
        /// </summary>
        private static void MigrateLegacyDefaultCompanySaves()
        {
            try
            {
                string currentDir = Application.persistentDataPath;
                if (string.IsNullOrEmpty(currentDir)) return;

                string productDirName = Path.GetFileName(currentDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                string companyParent = Directory.GetParent(currentDir)?.Parent?.FullName;
                if (string.IsNullOrEmpty(companyParent) || string.IsNullOrEmpty(productDirName)) return;

                string legacyDir = Path.Combine(companyParent, "DefaultCompany", productDirName);
                if (!Directory.Exists(legacyDir)) return;
                if (string.Equals(Path.GetFullPath(legacyDir), Path.GetFullPath(currentDir), StringComparison.OrdinalIgnoreCase)) return;

                Directory.CreateDirectory(currentDir);
                foreach (string srcFile in Directory.GetFiles(legacyDir, "boars_save_slot_*"))
                {
                    string dstFile = Path.Combine(currentDir, Path.GetFileName(srcFile));
                    if (!File.Exists(dstFile))
                        File.Copy(srcFile, dstFile, overwrite: false);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameState] Legacy save migration skipped: {ex.Message}");
            }
        }

        private void Start()
        {
            GameSettings.ApplyAll();
            BroadcastAll();
        }

        private void Update()
        {
            if (IsSessionActive && Time.timeScale > 0.001f)
                _data.playtimeSeconds += Time.unscaledDeltaTime;

            if (_dirty && IsSessionActive)
            {
                _saveTimer += Time.unscaledDeltaTime;
                if (_saveTimer >= 2.0f)
                    SaveNow();
            }
        }

        private void OnApplicationQuit()
        {
            if (_dirty && IsSessionActive)
                SaveNow();
        }

        public static double CalculateXpToNext(int level) =>
            Math.Round(60.0 * Math.Pow(1.40, Math.Max(0, level - 1)));

        public bool IsChunkClearedAny(int chunkIdx) => _exploredClearedChunks.Contains(chunkIdx);

        /// <summary>
        /// Minimal one-time first-grab hints so brand-new players immediately know where to drop off
        /// their first boar carcass, meat, wood, and stone. Persisted per save slot!
        /// </summary>
        public bool TryConsumeOnboardingHint(CarryKind kind, out string hintKey, out string kicker, out string body)
        {
            hintKey = null;
            kicker = null;
            body = null;
            if (!IsSessionActive) return false;

            switch (kind)
            {
                case CarryKind.Boar:
                case CarryKind.GoldenBoar:
                    if (_data.shownHintBoarGrinder) return false;
                    _data.shownHintBoarGrinder = true;
                    MarkDirty();
                    hintKey = "boar";
                    kicker = "TIP · MEAT GRINDER";
                    body = "Bring this boar back to camp and press [E] at the Meat Grinder to grind it into Meat.";
                    return true;

                case CarryKind.Meat:
                    if (_data.shownHintMeatChest) return false;
                    _data.shownHintMeatChest = true;
                    MarkDirty();
                    hintKey = "meat";
                    kicker = "TIP · STORAGE CHEST";
                    body = "Put Meat into the Camp Storage Chest ([E]) so you can spend it on upgrades and gear!";
                    return true;

                case CarryKind.Wood:
                    if (_data.shownHintWoodChest) return false;
                    _data.shownHintWoodChest = true;
                    MarkDirty();
                    hintKey = "wood";
                    kicker = "TIP · STORAGE CHEST";
                    body = "Put Wood into the Camp Storage Chest ([E]) to store it for crafting and camp upgrades.";
                    return true;

                case CarryKind.Stone:
                    if (_data.shownHintStoneChest) return false;
                    _data.shownHintStoneChest = true;
                    MarkDirty();
                    hintKey = "stone";
                    kicker = "TIP · STORAGE CHEST";
                    body = "Put Stone into the Camp Storage Chest ([E]) to store it for crafting and camp upgrades.";
                    return true;

                default:
                    return false;
            }
        }

        public SaveSlotSummary GetSlotSummary(int slotIndex)
        {
            slotIndex = Mathf.Clamp(slotIndex, 1, MaxSaveSlots);
            string path = GetSlotJsonPath(slotIndex);
            string bakPath = GetSlotBackupJsonPath(slotIndex);
            if (!File.Exists(path) && !File.Exists(bakPath))
            {
                return new SaveSlotSummary
                {
                    SlotIndex = slotIndex,
                    HasSave = false,
                    Level = 1,
                    BoarsRemaining = WorldSpawner.ExactTargetBoars
                };
            }

            try
            {
                SaveData data = TryReadSaveData(path) ?? TryReadSaveData(bakPath);
                if (data == null)
                    return new SaveSlotSummary { SlotIndex = slotIndex, HasSave = false, Level = 1, BoarsRemaining = WorldSpawner.ExactTargetBoars };

                long remaining = Math.Max(0L, WorldSpawner.ExactTargetBoars - data.boarsSlain);
                return new SaveSlotSummary
                {
                    SlotIndex = slotIndex,
                    HasSave = true,
                    Level = Math.Max(1, data.level),
                    BoarsSlain = data.boarsSlain,
                    BoarsRemaining = remaining,
                    Meat = data.meat,
                    Wood = data.wood,
                    Stone = data.stone,
                    PlaytimeSeconds = data.playtimeSeconds,
                    LastSavedUtc = data.lastSavedUtc
                };
            }
            catch
            {
                return new SaveSlotSummary { SlotIndex = slotIndex, HasSave = false, Level = 1, BoarsRemaining = WorldSpawner.ExactTargetBoars };
            }
        }

        public bool HasAnySave()
        {
            for (int i = 1; i <= MaxSaveSlots; i++)
                if (File.Exists(GetSlotJsonPath(i)) || File.Exists(GetSlotBackupJsonPath(i))) return true;
            return false;
        }

        private static SaveData TryReadSaveData(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch
            {
                return null;
            }
        }

        public void StartNewGameInSlot(int slotIndex)
        {
            slotIndex = Mathf.Clamp(slotIndex, 1, MaxSaveSlots);
            DeleteSlotFiles(slotIndex);

            ActiveSlot = slotIndex;
            _data = new SaveData
            {
                slotIndex = slotIndex,
                level = 1,
                timeOfDay = 10.5f,
                playerX = 0f,
                playerY = 0.08f,
                playerZ = -4.6f,
                hasSavedPlayerPos = true
            };
            _data.equippedGearId = string.Empty;
            _charRanks.Clear();
            _campRanks.Clear();
            _abilityRanks.Clear();
            _craftedGear.Clear();
            _equippedSlots.Clear();
            _defeatedWorldBosses.Clear();
            _revealedBossTiers.Clear();
            DevBonusAbilityPoints = 0;
            _boarRegistry.Clear();
            _treeRegistry.Clear();
            _rockRegistry.Clear();
            _exploredClearedChunks.Clear();
            _boarsDirty = _treesDirty = _rocksDirty = true;
            InvalidateStats(equipmentChanged: true, abilitiesChanged: true);

            ResetWorldRuntimeToSpawn(new Vector3(0f, 0.08f, -4.6f), 10.5f);
            SaveNow();
            BroadcastAll();
            GameEvents.RaiseCampUpgraded(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            GameEvents.RaiseAbilityChanged(string.Empty);
            GameEvents.RaiseEquipmentChanged();
        }

        public bool LoadGameFromSlot(int slotIndex)
        {
            slotIndex = Mathf.Clamp(slotIndex, 1, MaxSaveSlots);
            string path = GetSlotJsonPath(slotIndex);
            string bakPath = GetSlotBackupJsonPath(slotIndex);
            if (!File.Exists(path) && !File.Exists(bakPath)) return false;

            ActiveSlot = slotIndex;
            _data.equippedGearId = string.Empty;
            _charRanks.Clear();
            _campRanks.Clear();
            _abilityRanks.Clear();
            _craftedGear.Clear();
            _equippedSlots.Clear();
            _defeatedWorldBosses.Clear();
            _revealedBossTiers.Clear();
            DevBonusAbilityPoints = 0;
            _boarRegistry.Clear();
            _treeRegistry.Clear();
            _rockRegistry.Clear();
            _exploredClearedChunks.Clear();

            bool migratedFromLegacy = false;
            try
            {
                SaveData loaded = TryReadSaveData(path);
                if (loaded == null)
                {
                    loaded = TryReadSaveData(bakPath);
                    if (loaded != null)
                        Debug.LogWarning($"[GameState] Primary save for slot {slotIndex} was unreadable; recovered cleanly from .bak backup!");
                }
                if (loaded == null) return false;

                _data = loaded;
                _data.slotIndex = slotIndex;
                if (_data.level < 1) _data.level = 1;

                // Don't nag existing mid-game saves with first-grab newbie hints
                if (_data.boarsSlain >= 5 || _data.meat > 0) _data.shownHintBoarGrinder = true;
                if (_data.meat > 0) _data.shownHintMeatChest = true;
                if (_data.wood > 0) _data.shownHintWoodChest = true;
                if (_data.stone > 0) _data.shownHintStoneChest = true;

                if (_data.characterUpgradeRanks != null)
                    foreach (var p in _data.characterUpgradeRanks)
                        if (!string.IsNullOrEmpty(p.key)) _charRanks[p.key] = p.value;

                // Load legacy single-rank camp upgrades first, then multi-rank map overrides
                if (_data.unlockedCampUpgrades != null)
                    foreach (var id in _data.unlockedCampUpgrades)
                        if (!string.IsNullOrEmpty(id)) _campRanks[id] = 1;

                if (_data.campUpgradeRanks != null)
                    foreach (var p in _data.campUpgradeRanks)
                        if (!string.IsNullOrEmpty(p.key) && p.value > 0) _campRanks[p.key] = p.value;

                // Seamless v0.5 -> v0.6 migration: move legacy Player Grinder ranks into Settlement CampFastGrinder!
                if (_charRanks.TryGetValue(UpgradeCatalog.LegacyCharFastGrinder, out int legacyGrinderRank) && legacyGrinderRank > 0)
                {
                    int cur = _campRanks.TryGetValue(UpgradeCatalog.CampFastGrinder, out int existing) ? existing : 0;
                    _campRanks[UpgradeCatalog.CampFastGrinder] = Math.Max(cur, legacyGrinderRank);
                    _charRanks.Remove(UpgradeCatalog.LegacyCharFastGrinder);
                }

                if (_data.abilityRanks != null)
                    foreach (var p in _data.abilityRanks)
                        if (!string.IsNullOrEmpty(p.key) && p.value > 0) _abilityRanks[p.key] = p.value;

                if (_data.craftedGearIds != null)
                    foreach (var id in _data.craftedGearIds)
                        if (!string.IsNullOrEmpty(id)) _craftedGear.Add(id);

                if (_data.defeatedWorldBossIds != null)
                    foreach (var id in _data.defeatedWorldBossIds)
                        if (!string.IsNullOrEmpty(id)) _defeatedWorldBosses.Add(id);

                if (_data.revealedBossTiers != null)
                    foreach (var t in _data.revealedBossTiers)
                        if (t >= 1 && t <= 5) _revealedBossTiers.Add(t);

                if (_data.equippedSlots != null)
                    foreach (var p in _data.equippedSlots)
                        if (!string.IsNullOrEmpty(p.key) && !string.IsNullOrEmpty(p.value) && _craftedGear.Contains(p.value))
                            _equippedSlots[p.key] = p.value;

                // Auto-populate crafted tools into paperdoll slots if migrating a v0.2 save
                if (_equippedSlots.Count == 0 && _craftedGear.Count > 0)
                {
                    foreach (var gid in _craftedGear)
                        AutoEquipIntoEmptySlot(gid);
                }

                // Schema v1 (579x579 23km world) -> v2 (71x71 2.84km Grand Frontier):
                // Preserve ALL character progression, resources, upgrades, skills & gear while resetting incompatible chunk indices!
                if (_data.saveVersion < CurrentSaveVersion)
                {
                    migratedFromLegacy = true;
                    _data.saveVersion = CurrentSaveVersion;
                    _data.physicalBoarsSlain = 0L;
                    _data.boarsSlain = 0L;
                    if (Mathf.Abs(_data.playerX) > 1380f || Mathf.Abs(_data.playerZ) > 1380f)
                    {
                        _data.playerX = 0f;
                        _data.playerY = 0.08f;
                        _data.playerZ = -4.6f;
                    }
                    _boarsDirty = _treesDirty = _rocksDirty = true;
                    Debug.Log($"[GameState] Migrated slot {slotIndex} from legacy save schema to v{CurrentSaveVersion} (2.84 km Grand Frontier).");
                }
                else
                {
                    _boarRegistry.LoadFromFile(GetSlotBoarsPath(slotIndex));
                    _treeRegistry.LoadFromFile(GetSlotTreesPath(slotIndex));
                    _rockRegistry.LoadFromFile(GetSlotRocksPath(slotIndex));

                    long phys = Math.Max(_data.physicalBoarsSlain, _boarRegistry.TotalDefeatedCount);
                    _data.physicalBoarsSlain = phys;
                    long expectedCredit = BoarEvolution.CalculateTotalCredit(phys) +
                                          (_data.finalBossDefeated ? BoarEvolution.FinalBossBoarCredit : 0L);
                    if (expectedCredit > _data.boarsSlain)
                        _data.boarsSlain = expectedCredit;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameState] Failed to load slot {slotIndex}: {ex.Message}");
                return false;
            }

            Vector3 spawnPos = _data.hasSavedPlayerPos
                ? new Vector3(_data.playerX, _data.playerY, _data.playerZ)
                : new Vector3(0f, 0.08f, -4.6f);

            ResetWorldRuntimeToSpawn(spawnPos, _data.timeOfDay > 0.01f ? _data.timeOfDay : 10.5f);
            InvalidateStats(equipmentChanged: true, abilitiesChanged: true);
            if (migratedFromLegacy) SaveNow();
            BroadcastAll();
            GameEvents.RaiseCampUpgraded(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            GameEvents.RaiseAbilityChanged(string.Empty);
            GameEvents.RaiseEquipmentChanged();
            return true;
        }

        public void DeleteSlot(int slotIndex)
        {
            slotIndex = Mathf.Clamp(slotIndex, 1, MaxSaveSlots);
            DeleteSlotFiles(slotIndex);
            if (ActiveSlot == slotIndex) ActiveSlot = -1;
        }

        private static void DeleteSlotFiles(int slotIndex)
        {
            string[] paths =
            {
                GetSlotJsonPath(slotIndex),
                GetSlotBackupJsonPath(slotIndex),
                GetSlotTempJsonPath(slotIndex),
                GetSlotBoarsPath(slotIndex),
                GetSlotTreesPath(slotIndex),
                GetSlotRocksPath(slotIndex)
            };
            for (int i = 0; i < paths.Length; i++)
                if (File.Exists(paths[i])) File.Delete(paths[i]);
        }

        private void ResetWorldRuntimeToSpawn(Vector3 playerPos, float timeOfDay)
        {
            PlayerCarryInventory.Instance?.ClearAll();
            PlayerVitals.Instance?.RefillFull();
            PlayerCombatGatherer.Instance?.ResetCooldowns();
            FindAnyObjectByType<CampMeatProcessor>()?.ClearAll();

            if (WorldDropManager.Instance != null)
            {
                WorldDropManager.Instance.ClearAllActiveDrops();
            }
            else
            {
                foreach (var item in FindObjectsByType<PhysicalResourceItem>()) Destroy(item.gameObject);
                foreach (var c in FindObjectsByType<BoarCarcass>()) Destroy(c.gameObject);
            }

            FindAnyObjectByType<ThirdPersonController>()?.TeleportTo(playerPos);
            DayNightController.Instance?.SetTimeOfDay(timeOfDay);
            DeathLootPile.ClearActive();
            if (_data.hasDeathLoot && _data.deathLootKinds != null && _data.deathLootKinds.Count > 0)
            {
                var restored = new List<CarriedEntry>(_data.deathLootKinds.Count);
                for (int i = 0; i < _data.deathLootKinds.Count; i++)
                {
                    double v = (_data.deathLootValues != null && i < _data.deathLootValues.Count) ? _data.deathLootValues[i] : 1.0;
                    restored.Add(new CarriedEntry { Kind = (CarryKind)_data.deathLootKinds[i], Value = v });
                }
                DeathLootPile.SpawnOrReplace(new Vector3(_data.deathLootX, _data.deathLootY, _data.deathLootZ), restored);
            }
            WorldSpawner.Instance?.DespawnFinalBoss();
            WorldSpawner.Instance?.ReloadAllChunks();
            if ((_data.finalBossSpawned || _data.physicalBoarsSlain >= BoarEvolution.TotalPhysicalFrontierBoars) && !_data.finalBossDefeated)
            {
                _data.finalBossSpawned = true;
                WorldSpawner.Instance?.SpawnFinalBossInCamp(showSiegeAlert: false);
            }
        }

        public void SaveActiveDeathLoot(Vector3 pos, List<CarriedEntry> entries)
        {
            _data.hasDeathLoot = entries != null && entries.Count > 0;
            _data.deathLootX = pos.x;
            _data.deathLootY = pos.y;
            _data.deathLootZ = pos.z;
            _data.deathLootKinds.Clear();
            _data.deathLootValues.Clear();
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    _data.deathLootKinds.Add((int)entries[i].Kind);
                    _data.deathLootValues.Add(entries[i].Value);
                }
            }
            MarkDirty();
            if (IsSessionActive) SaveNow();
        }

        public void ClearSavedDeathLoot()
        {
            _data.hasDeathLoot = false;
            _data.deathLootKinds.Clear();
            _data.deathLootValues.Clear();
            MarkDirty();
            if (IsSessionActive) SaveNow();
        }

        // ===== PERMANENT CLEAR REGISTRIES (Boars, Trees, Rocks) =====
        public bool IsBoarChunkFullyCleared(int chunkIdx) => _boarRegistry.IsChunkFullyCleared(chunkIdx);
        public bool IsBoarDefeated(int chunkIdx, int localSlot) => _boarRegistry.IsDefeated(chunkIdx, localSlot);

        public bool MarkBoarDefeated(int chunkIdx, int localSlot, int chunkBoarTotal)
        {
            long prevPhys = Math.Max(_data.physicalBoarsSlain, _boarRegistry.TotalDefeatedCount);
            var prevTier = BoarEvolution.GetCurrentTier(prevPhys);
            if (_boarRegistry.MarkDefeated(chunkIdx, localSlot, chunkBoarTotal))
            {
                _exploredClearedChunks.Add(chunkIdx);
                _data.physicalBoarsSlain = Math.Max(_data.physicalBoarsSlain + 1L, _boarRegistry.TotalDefeatedCount);
                if (_data.physicalBoarsSlain > BoarEvolution.TotalPhysicalFrontierBoars)
                    _data.physicalBoarsSlain = BoarEvolution.TotalPhysicalFrontierBoars;

                _data.boarsSlain = BoarEvolution.CalculateTotalCredit(_data.physicalBoarsSlain) +
                                   (_data.finalBossDefeated ? BoarEvolution.FinalBossBoarCredit : 0L);
                _boarsDirty = true;
                MarkDirty();

                var newTier = BoarEvolution.GetCurrentTier(_data.physicalBoarsSlain);
                if (newTier.TierIndex > prevTier.TierIndex)
                {
                    InvalidateStats();
                    GameEvents.RaiseHerdEvolved(newTier.TierIndex, newTier.DisplayName, newTier.CreditPerKill);
                }

                // Always refresh the HUD counter BEFORE spawning the Final Boss so it cleanly reads 65,000,000!
                WorldSpawner.Instance?.BroadcastBoarPopulation();

                // The moment the 1,000,000th regular boar falls, summon the building-sized Final Boss Boar attacking Camp!
                if (_data.physicalBoarsSlain >= BoarEvolution.TotalPhysicalFrontierBoars &&
                    !_data.finalBossSpawned && !_data.finalBossDefeated)
                {
                    _data.finalBossSpawned = true;
                    MarkDirty();
                    WorldSpawner.Instance?.SpawnFinalBossInCamp(showSiegeAlert: true);
                }

                return true;
            }
            return false;
        }

        /// <summary>
        /// Credits a failsafe straggler boar spawned by Derrick Hartman so any playthrough stuck short of 65,000,000
        /// cleanly reaches exact 1,000,000 physical boars (65,000,000) and triggers the Final Boss Siege!
        /// </summary>
        public void MarkFailsafeBoarDefeated()
        {
            long prevPhys = Math.Max(_data.physicalBoarsSlain, _boarRegistry.TotalDefeatedCount);
            if (prevPhys >= BoarEvolution.TotalPhysicalFrontierBoars) return;

            var prevTier = BoarEvolution.GetCurrentTier(prevPhys);
            _data.physicalBoarsSlain = Math.Min(BoarEvolution.TotalPhysicalFrontierBoars, prevPhys + 1L);
            _data.boarsSlain = BoarEvolution.CalculateTotalCredit(_data.physicalBoarsSlain) +
                               (_data.finalBossDefeated ? BoarEvolution.FinalBossBoarCredit : 0L);
            _boarsDirty = true;
            MarkDirty();

            var newTier = BoarEvolution.GetCurrentTier(_data.physicalBoarsSlain);
            if (newTier.TierIndex > prevTier.TierIndex)
            {
                InvalidateStats();
                GameEvents.RaiseHerdEvolved(newTier.TierIndex, newTier.DisplayName, newTier.CreditPerKill);
            }

            WorldSpawner.Instance?.BroadcastBoarPopulation();

            if (_data.physicalBoarsSlain >= BoarEvolution.TotalPhysicalFrontierBoars &&
                !_data.finalBossSpawned && !_data.finalBossDefeated)
            {
                _data.finalBossSpawned = true;
                MarkDirty();
                WorldSpawner.Instance?.SpawnFinalBossInCamp(showSiegeAlert: true);
            }
        }

        public bool IsWorldBossDefeated(string bossId) =>
            !string.IsNullOrEmpty(bossId) && _defeatedWorldBosses.Contains(bossId);

        public int DefeatedWorldBossCount => _defeatedWorldBosses.Count;

        public bool IsWorldBossRevealed(int tier) => _revealedBossTiers.Contains(tier);

        public bool RevealWorldBossTier(int tier)
        {
            if (tier < 1 || tier > 5) return false;
            bool added = _revealedBossTiers.Add(tier);
            if (added)
            {
                MarkDirty();
                GameEvents.RaiseBossIntelRevealed(tier);
            }
            return added;
        }

        /// <summary>
        /// Returns the lowest World Boss tier (1..currentHerdTier) that has NOT yet been revealed by Derrick Hartman
        /// AND has NOT already been defeated, or 0 if Derrick Hartman has no new boss intel right now.
        /// Tier 1 unlocks after killing 100 boars; Tiers 2..5 unlock when reaching each new Boar Evolution Tier!
        /// </summary>
        public int GetPendingHartmanBossTier()
        {
            int curTier = GetCurrentHerdTierIndex();
            var all = WorldBossCatalog.AllBosses;
            for (int i = 0; i < all.Length; i++)
            {
                int t = all[i].Tier;
                if (t > curTier) continue;
                if (t == 1 && DefeatedBoarCount < 100L && BoarsSlain < 100L) continue;
                if (_defeatedWorldBosses.Contains(all[i].Id)) continue;
                if (_revealedBossTiers.Contains(t)) continue;
                return t;
            }
            return 0;
        }

        /// <summary>
        /// Returns the highest-priority revealed & still-alive World Boss for HUD Compass guidance (null if none).
        /// </summary>
        public WorldBossDef GetActiveTrackedRevealedBoss()
        {
            var all = WorldBossCatalog.AllBosses;
            for (int i = 0; i < all.Length; i++)
            {
                if (_revealedBossTiers.Contains(all[i].Tier) && !_defeatedWorldBosses.Contains(all[i].Id))
                    return all[i];
            }
            return null;
        }

        public bool GrieferDefeated => _data.grieferDefeated;

        public void MarkGrieferDefeated()
        {
            if (_data.grieferDefeated) return;
            _data.grieferDefeated = true;
            MarkDirty();
            SaveNow();
        }

        public bool MarkWorldBossDefeated(string bossId)
        {
            if (string.IsNullOrEmpty(bossId) || !_defeatedWorldBosses.Add(bossId))
                return false;
            InvalidateStats();
            MarkDirty();
            GameEvents.RaiseCharacterUpgraded(bossId);
            if (IsSessionActive) SaveNow();
            return true;
        }

        public void DevResetWorldBosses()
        {
            _defeatedWorldBosses.Clear();
            InvalidateStats();
            MarkDirty();
            WorldSpawner.Instance?.RespawnAllWorldBosses();
            GameEvents.RaiseCharacterUpgraded(string.Empty);
        }

        public void DevSetOneBoarBeforeFinalBoss()
        {
            _data.physicalBoarsSlain = BoarEvolution.TotalPhysicalFrontierBoars - 1L;
            _data.finalBossSpawned = false;
            _data.finalBossDefeated = false;
            _data.boarsSlain = BoarEvolution.CalculateTotalCredit(_data.physicalBoarsSlain);
            InvalidateStats();
            MarkDirty();
            WorldSpawner.Instance?.DespawnFinalBoss();
            WorldSpawner.Instance?.ReapplyActiveTierToStreamedWorld(BoarEvolution.GetTierByIndex(5));
            WorldSpawner.Instance?.BroadcastBoarPopulation();
        }

        public void DevEquipTierLoadout(int tierIndex)
        {
            int targetTier = Mathf.Clamp(tierIndex, 1, 5);
            int targetLevel = targetTier switch { 1 => 6, 2 => 16, 3 => 30, 4 => 48, _ => 70 };
            if (_data.level < targetLevel)
            {
                _data.level = targetLevel;
                _data.xp = 0;
            }

            // Ensure crafting stations match target tier so station multipliers & gear feel realistic
            string[] stations =
            {
                UpgradeCatalog.CampWorkTable,
                UpgradeCatalog.CampWeaponSmithy,
                UpgradeCatalog.CampArmorForge,
                UpgradeCatalog.CampJewelerBench
            };
            for (int i = 0; i < stations.Length; i++)
            {
                int cur = GetCampUpgradeRank(stations[i]);
                if (cur < targetTier) _campRanks[stations[i]] = targetTier;
            }

            // Scale core combat character upgrades sensibly for the tier
            int charTarget = targetTier switch { 1 => 2, 2 => 5, 3 => 9, 4 => 14, _ => 20 };
            string[] combatUps =
            {
                UpgradeCatalog.CharIronKnuckles,
                UpgradeCatalog.CharIronVitality,
                UpgradeCatalog.CharQuickHands,
                UpgradeCatalog.CharBoarCrit,
                UpgradeCatalog.CharWideCleave,
                UpgradeCatalog.CharHeartyEndurance
            };
            for (int i = 0; i < combatUps.Length; i++)
            {
                var def = UpgradeCatalog.GetCharacterUpgrade(combatUps[i]);
                if (def == null) continue;
                int want = Math.Min(def.MaxRank, charTarget);
                if (GetCharacterUpgradeRank(combatUps[i]) < want)
                    _charRanks[combatUps[i]] = want;
            }

            // Craft & equip one best-in-tier piece for every slot (prefers Swords for Weapon)
            GearDef bestRing1 = null;
            GearDef bestRing2 = null;
            for (int i = 0; i < GearCatalog.AllGear.Length; i++)
            {
                var g = GearCatalog.AllGear[i];
                if (g.RequiredStationRank != targetTier) continue;
                if (g.Slot == GearSlot.Weapon && g.WeaponStyle != WeaponStyle.Sword) continue;

                _craftedGear.Add(g.Id);
                if (g.Slot == GearSlot.Ring)
                {
                    if (bestRing1 == null) bestRing1 = g;
                    else if (bestRing2 == null) bestRing2 = g;
                }
                else
                {
                    string slotKey = ResolveSlotKey(g);
                    _equippedSlots[slotKey] = g.Id;
                    if (g.Slot == GearSlot.Weapon)
                        _data.equippedGearId = g.Id;
                }
            }
            if (bestRing1 != null) _equippedSlots[SlotRing1] = bestRing1.Id;
            if (bestRing2 != null) _equippedSlots[SlotRing2] = bestRing2.Id;

            InvalidateStats(equipmentChanged: true, abilitiesChanged: true);
            MarkDirty();
            PlayerVitals.Instance?.RefillFull();
            GameEvents.RaiseXpChanged(_data.xp, XpToNextLevel, _data.level);
            GameEvents.RaiseToolEquipped(_data.equippedGearId ?? string.Empty);
            GameEvents.RaiseEquipmentChanged();
            GameEvents.RaiseCampUpgraded(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
        }

        public void MarkFinalBossDefeated()
        {
            _data.finalBossSpawned = true;
            _data.finalBossDefeated = true;
            _data.physicalBoarsSlain = BoarEvolution.TotalPhysicalFrontierBoars;
            _data.boarsSlain = BoarEvolution.ExactGrandTargetBoars;
            SaveNow();
        }

        public void DevForceTier(int tierIndex)
        {
            var tier = BoarEvolution.GetTierByIndex(tierIndex);
            _data.physicalBoarsSlain = tier.StartPhysicalExclusive;
            _data.finalBossSpawned = false;
            _data.finalBossDefeated = false;
            _data.boarsSlain = BoarEvolution.CalculateTotalCredit(_data.physicalBoarsSlain);
            InvalidateStats();
            MarkDirty();
            WorldSpawner.Instance?.DespawnFinalBoss();
            WorldSpawner.Instance?.ReapplyActiveTierToStreamedWorld(tier);
            WorldSpawner.Instance?.BroadcastBoarPopulation();
        }

        public void DevTriggerFinalBoss()
        {
            _data.physicalBoarsSlain = BoarEvolution.TotalPhysicalFrontierBoars;
            _data.finalBossSpawned = true;
            _data.finalBossDefeated = false;
            _data.boarsSlain = BoarEvolution.RegularFrontierCreditTotal;
            InvalidateStats();
            MarkDirty();
            WorldSpawner.Instance?.ReapplyActiveTierToStreamedWorld(BoarEvolution.GetTierByIndex(5));
            WorldSpawner.Instance?.BroadcastBoarPopulation();
            WorldSpawner.Instance?.SpawnFinalBossInCamp(showSiegeAlert: true);
        }

        public bool IsNodeCleared(TargetKind kind, int chunkIdx, int localSlot) => kind switch
        {
            TargetKind.Tree => _treeRegistry.IsDefeated(chunkIdx, localSlot),
            TargetKind.Stone => _rockRegistry.IsDefeated(chunkIdx, localSlot),
            _ => _boarRegistry.IsDefeated(chunkIdx, localSlot)
        };

        public bool MarkNodeCleared(TargetKind kind, int chunkIdx, int localSlot, int chunkTotal)
        {
            if (kind == TargetKind.Tree)
            {
                if (_treeRegistry.MarkDefeated(chunkIdx, localSlot, chunkTotal))
                {
                    _exploredClearedChunks.Add(chunkIdx);
                    _treesDirty = true;
                    MarkDirty();
                    return true;
                }
            }
            else if (kind == TargetKind.Stone)
            {
                if (_rockRegistry.MarkDefeated(chunkIdx, localSlot, chunkTotal))
                {
                    _exploredClearedChunks.Add(chunkIdx);
                    _rocksDirty = true;
                    MarkDirty();
                    return true;
                }
            }
            return false;
        }

        // ===== RESOURCES & XP =====
        public double GetResource(ResourceType type) => type switch
        {
            ResourceType.Meat => _data.meat,
            ResourceType.Wood => _data.wood,
            ResourceType.Stone => _data.stone,
            _ => 0
        };

        public void AddResource(ResourceType type, double amount)
        {
            amount = Math.Floor(amount);
            if (amount <= 0) return;

            switch (type)
            {
                case ResourceType.Meat: _data.meat += amount; break;
                case ResourceType.Wood: _data.wood += amount; break;
                case ResourceType.Stone: _data.stone += amount; break;
            }

            MarkDirty();
            GameEvents.RaiseResourceChanged(type, GetResource(type), amount);
            GameEvents.RaiseResourceGathered(type, amount);
        }

        public bool CanAfford(ResourceCost cost) =>
            _data.meat + 0.001 >= cost.Meat &&
            _data.wood + 0.001 >= cost.Wood &&
            _data.stone + 0.001 >= cost.Stone;

        public bool Spend(ResourceCost cost)
        {
            if (!CanAfford(cost)) return false;

            if (cost.Meat > 0)
            {
                _data.meat = Math.Max(0, _data.meat - cost.Meat);
                GameEvents.RaiseResourceChanged(ResourceType.Meat, _data.meat, -cost.Meat);
            }
            if (cost.Wood > 0)
            {
                _data.wood = Math.Max(0, _data.wood - cost.Wood);
                GameEvents.RaiseResourceChanged(ResourceType.Wood, _data.wood, -cost.Wood);
            }
            if (cost.Stone > 0)
            {
                _data.stone = Math.Max(0, _data.stone - cost.Stone);
                GameEvents.RaiseResourceChanged(ResourceType.Stone, _data.stone, -cost.Stone);
            }

            MarkDirty();
            return true;
        }

        public void AddXp(double amount)
        {
            amount = Math.Round(amount);
            if (amount <= 0) return;

            _data.xp += amount;
            bool leveled = false;
            while (_data.xp >= XpToNextLevel)
            {
                _data.xp -= XpToNextLevel;
                _data.level++;
                leveled = true;
            }

            MarkDirty();
            GameEvents.RaiseXpChanged(_data.xp, XpToNextLevel, _data.level);
            if (leveled)
            {
                InvalidateStats();
                // Fire ONE level-up event with the final level so multi-level XP bursts never stack 20 audio blasts!
                GameEvents.RaiseLevelUp(_data.level);
                GameEvents.RaiseAbilityChanged(string.Empty);
                if (IsSessionActive) SaveNow();
            }
        }

        public void RecordKillOrGather(TargetKind kind, bool isGolden = false)
        {
            switch (kind)
            {
                case TargetKind.Boar:
                    GameEvents.RaiseBoarKilled(isGolden);
                    break;
                case TargetKind.Tree:
                    _data.treesChopped++;
                    break;
                case TargetKind.Stone:
                    _data.stonesSmashed++;
                    break;
            }
            MarkDirty();
        }

        // ===== CHARACTER & MULTI-RANK CAMP UPGRADES =====
        public int GetCharacterUpgradeRank(string id) =>
            _charRanks.TryGetValue(id, out int rank) ? rank : 0;

        public bool TryBuyCharacterUpgrade(string id)
        {
            var def = UpgradeCatalog.GetCharacterUpgrade(id);
            if (def == null) return false;
            int rank = GetCharacterUpgradeRank(id);
            if (rank >= def.MaxRank) return false;
            if (!Spend(def.GetCostForRank(rank))) return false;

            _charRanks[id] = rank + 1;
            InvalidateStats();
            MarkDirty();
            GameEvents.RaiseCharacterUpgraded(id);
            if (IsSessionActive) SaveNow();
            return true;
        }

        public int GetCampUpgradeRank(string id) =>
            !string.IsNullOrEmpty(id) && _campRanks.TryGetValue(id, out int r) ? r : 0;

        public bool IsCampUpgradeUnlocked(string id) => GetCampUpgradeRank(id) > 0;

        public int GetCurrentHerdTierIndex() =>
            BoarEvolution.GetCurrentTier(DefeatedBoarCount).TierIndex;

        public bool IsCampUpgradeTierLocked(CampUpgradeDef def, out int requiredTier)
        {
            requiredTier = 1;
            if (def == null || !def.TierGatedRanks) return false;
            int nextRank = GetCampUpgradeRank(def.Id) + 1;
            if (nextRank > def.MaxRank) return false;
            requiredTier = nextRank;
            return GetCurrentHerdTierIndex() < requiredTier;
        }

        public bool TryBuyCampUpgrade(string id)
        {
            var def = UpgradeCatalog.GetCampUpgrade(id);
            if (def == null) return false;
            int rank = GetCampUpgradeRank(id);
            if (rank >= def.MaxRank) return false;
            if (IsCampUpgradeTierLocked(def, out _)) return false;
            if (!string.IsNullOrEmpty(def.PrerequisiteId) && GetCampUpgradeRank(def.PrerequisiteId) < def.PrerequisiteRank)
                return false;
            if (!Spend(def.GetCostForRank(rank))) return false;

            _campRanks[id] = rank + 1;
            InvalidateStats();
            MarkDirty();
            GameEvents.RaiseCampUpgraded(id);
            if (IsSessionActive) SaveNow();
            return true;
        }

        // ===== 4-CLASS ABILITY TALENT TREES =====
        public int GetAbilityRank(string abilityId) =>
            !string.IsNullOrEmpty(abilityId) && _abilityRanks.TryGetValue(abilityId, out int r) ? r : 0;

        public int GetTreePointsSpent(AbilityClassId tree)
        {
            int pts = 0;
            foreach (var ab in AbilityCatalog.AllAbilities)
                if (ab.Tree == tree) pts += GetAbilityRank(ab.Id);
            return pts;
        }

        public bool CanUpgradeAbility(string abilityId)
        {
            var def = AbilityCatalog.GetAbility(abilityId);
            if (def == null) return false;
            if (UnspentAbilityPoints <= 0) return false;
            int rank = GetAbilityRank(abilityId);
            if (rank >= def.MaxRank) return false;
            return GetTreePointsSpent(def.Tree) >= def.RequiredTreePts;
        }

        public bool TryBuyAbility(string abilityId)
        {
            if (!CanUpgradeAbility(abilityId)) return false;
            _abilityRanks[abilityId] = GetAbilityRank(abilityId) + 1;
            InvalidateStats(abilitiesChanged: true);
            MarkDirty();
            GameEvents.RaiseAbilityChanged(abilityId);
            GameEvents.RaiseCharacterUpgraded(abilityId);
            if (IsSessionActive) SaveNow();
            return true;
        }

        public void RespecAllAbilities()
        {
            if (_abilityRanks.Count == 0) return;
            _abilityRanks.Clear();
            InvalidateStats(abilitiesChanged: true);
            MarkDirty();
            GameEvents.RaiseAbilityChanged(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            if (IsSessionActive) SaveNow();
        }

        // ===== 9-SLOT RPG PAPERDOLL EQUIPMENT & CRAFTING =====
        public bool IsGearCrafted(string id) =>
            !string.IsNullOrEmpty(id) && _craftedGear.Contains(id);

        public string GetEquippedGearIdInSlot(string slotKey) =>
            _equippedSlots.TryGetValue(slotKey, out string id) ? id : string.Empty;

        public bool IsGearEquippedAnywhere(string gearId)
        {
            if (string.IsNullOrEmpty(gearId)) return false;
            foreach (var kv in _equippedSlots)
                if (kv.Value == gearId) return true;
            return false;
        }

        public List<GearDef> GetAllEquippedGear()
        {
            if (_equippedGearCacheDirty)
            {
                _cachedEquippedGear.Clear();
                foreach (var kv in _equippedSlots)
                {
                    var def = GearCatalog.GetGear(kv.Value);
                    if (def != null) _cachedEquippedGear.Add(def);
                }
                _equippedGearCacheDirty = false;
            }
            return _cachedEquippedGear;
        }

        public bool TryCraftGear(string id)
        {
            var def = GearCatalog.GetGear(id);
            if (def == null || IsGearCrafted(id)) return false;

            string stationUpgradeId = def.Station switch
            {
                CraftingStationKind.WorkTable => UpgradeCatalog.CampWorkTable,
                CraftingStationKind.WeaponSmithy => UpgradeCatalog.CampWeaponSmithy,
                CraftingStationKind.ArmorForge => UpgradeCatalog.CampArmorForge,
                _ => UpgradeCatalog.CampJewelerBench
            };
            if (GetCampUpgradeRank(stationUpgradeId) < def.RequiredStationRank) return false;
            if (!string.IsNullOrEmpty(def.PrerequisiteGearId) && !IsGearCrafted(def.PrerequisiteGearId)) return false;
            if (!Spend(def.CraftCost)) return false;

            _craftedGear.Add(id);
            EquipGear(id);
            MarkDirty();
            GameEvents.RaiseItemCrafted(id);
            GameEvents.RaiseEquipmentChanged();
            if (IsSessionActive) SaveNow();
            return true;
        }

        public void EquipGear(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                _data.equippedGearId = string.Empty;
                InvalidateStats(equipmentChanged: true);
                MarkDirty();
                GameEvents.RaiseToolEquipped(string.Empty);
                return;
            }
            if (!_craftedGear.Contains(id)) return;
            var def = GearCatalog.GetGear(id);
            if (def == null) return;

            string slotKey = ResolveSlotKey(def);
            if (def.Slot == GearSlot.Ring)
            {
                // If Ring1 already holds another ring and Ring2 is free, equip into Ring2!
                string r1 = GetEquippedGearIdInSlot(SlotRing1);
                string r2 = GetEquippedGearIdInSlot(SlotRing2);
                if (!string.IsNullOrEmpty(r1) && r1 != id && string.IsNullOrEmpty(r2))
                    slotKey = SlotRing2;
                else if (r2 == id)
                    slotKey = SlotRing2;
                else
                    slotKey = SlotRing1;
            }

            // Prevent equipping the exact same ring in both slots
            if (def.Slot == GearSlot.Ring)
            {
                if (slotKey == SlotRing1 && GetEquippedGearIdInSlot(SlotRing2) == id) _equippedSlots.Remove(SlotRing2);
                if (slotKey == SlotRing2 && GetEquippedGearIdInSlot(SlotRing1) == id) _equippedSlots.Remove(SlotRing1);
            }

            _equippedSlots[slotKey] = id;
            InvalidateStats(equipmentChanged: true);

            // Update active in-hand visual for weapons/tools
            if (def.Slot == GearSlot.Weapon || def.Slot == GearSlot.WoodTool || def.Slot == GearSlot.MiningTool)
            {
                _data.equippedGearId = id;
                GameEvents.RaiseToolEquipped(id);
            }

            MarkDirty();
            GameEvents.RaiseEquipmentChanged();
            GameEvents.RaiseCharacterUpgraded(id);
        }

        public void UnequipSlot(string slotKey)
        {
            if (!_equippedSlots.ContainsKey(slotKey)) return;
            string removed = _equippedSlots[slotKey];
            _equippedSlots.Remove(slotKey);
            InvalidateStats(equipmentChanged: true);
            if (_data.equippedGearId == removed)
            {
                _data.equippedGearId = string.Empty;
                GameEvents.RaiseToolEquipped(string.Empty);
            }
            MarkDirty();
            GameEvents.RaiseEquipmentChanged();
            GameEvents.RaiseCharacterUpgraded(string.Empty);
        }

        private void AutoEquipIntoEmptySlot(string gearId)
        {
            var def = GearCatalog.GetGear(gearId);
            if (def == null) return;
            string slotKey = ResolveSlotKey(def);
            if (!_equippedSlots.ContainsKey(slotKey))
                _equippedSlots[slotKey] = gearId;
        }

        public static string ResolveSlotKey(GearDef def) => def.Slot switch
        {
            GearSlot.Weapon => SlotWeapon,
            GearSlot.WoodTool => SlotWoodTool,
            GearSlot.MiningTool => SlotMiningTool,
            GearSlot.Head => SlotHead,
            GearSlot.Shoulders => SlotShoulders,
            GearSlot.Chest => SlotChest,
            GearSlot.Hands => SlotHands,
            GearSlot.Legs => SlotLegs,
            GearSlot.Feet => SlotFeet,
            GearSlot.Backpack => SlotBackpack,
            GearSlot.Lantern => SlotLantern,
            GearSlot.Ring => SlotRing1,
            _ => SlotNecklace
        };

        // ===== DEV TOOLS TESTING HELPERS =====
        public void DevSetLevel(int targetLevel)
        {
            targetLevel = Mathf.Clamp(targetLevel, 1, 200);
            int prev = _data.level;
            _data.level = targetLevel;
            _data.xp = 0;
            InvalidateStats();
            MarkDirty();
            GameEvents.RaiseXpChanged(_data.xp, XpToNextLevel, _data.level);
            if (targetLevel > prev) GameEvents.RaiseLevelUp(_data.level);
            GameEvents.RaiseAbilityChanged(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
        }

        public void DevAddAbilityPoints(int bonus)
        {
            DevBonusAbilityPoints = Math.Max(0, DevBonusAbilityPoints + bonus);
            GameEvents.RaiseAbilityChanged(string.Empty);
        }

        public void DevUnlockAllCampMax()
        {
            foreach (var up in UpgradeCatalog.CampUpgrades)
                _campRanks[up.Id] = up.MaxRank;
            InvalidateStats();
            MarkDirty();
            GameEvents.RaiseCampUpgraded(UpgradeCatalog.CampWorkTable);
            GameEvents.RaiseCampUpgraded(UpgradeCatalog.CampWeaponSmithy);
            GameEvents.RaiseCampUpgraded(UpgradeCatalog.CampArmorForge);
            GameEvents.RaiseCampUpgraded(UpgradeCatalog.CampJewelerBench);
            GameEvents.RaiseCampUpgraded(UpgradeCatalog.CampLootMagnet);
            GameEvents.RaiseCampUpgraded(UpgradeCatalog.CampBoarTracker);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
        }

        public void DevCraftAllGear()
        {
            foreach (var g in GearCatalog.AllGear)
                _craftedGear.Add(g.Id);
            InvalidateStats(equipmentChanged: true);
            MarkDirty();
            GameEvents.RaiseEquipmentChanged();
            GameEvents.RaiseCharacterUpgraded(string.Empty);
        }

        public void DevMaxAllAbilities()
        {
            int needed = 0;
            foreach (var ab in AbilityCatalog.AllAbilities)
            {
                _abilityRanks[ab.Id] = ab.MaxRank;
                needed += ab.MaxRank;
            }
            int fromLevel = Math.Max(0, _data.level - 1);
            if (fromLevel + DevBonusAbilityPoints < needed)
                DevBonusAbilityPoints = needed - fromLevel;

            InvalidateStats(abilitiesChanged: true);
            MarkDirty();
            GameEvents.RaiseAbilityChanged(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            if (IsSessionActive) SaveNow();
        }

        public void DevMaxAllCharacterUpgrades()
        {
            foreach (var up in UpgradeCatalog.CharacterUpgrades)
                _charRanks[up.Id] = up.MaxRank;
            InvalidateStats();
            MarkDirty();
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            if (IsSessionActive) SaveNow();
        }

        public void DevResetLevelToOne()
        {
            _data.level = 1;
            _data.xp = 0;
            InvalidateStats();
            MarkDirty();
            GameEvents.RaiseXpChanged(_data.xp, XpToNextLevel, _data.level);
            GameEvents.RaiseAbilityChanged(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            if (IsSessionActive) SaveNow();
        }

        public void DevResetAbilitiesToZero()
        {
            _abilityRanks.Clear();
            DevBonusAbilityPoints = 0;
            InvalidateStats(abilitiesChanged: true);
            MarkDirty();
            GameEvents.RaiseAbilityChanged(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            if (IsSessionActive) SaveNow();
        }

        public void DevResetCharacterUpgradesToZero()
        {
            _charRanks.Clear();
            InvalidateStats();
            MarkDirty();
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            if (IsSessionActive) SaveNow();
        }

        public void DevResetCampUpgradesToZero()
        {
            _campRanks.Clear();
            InvalidateStats();
            MarkDirty();
            GameEvents.RaiseCampUpgraded(UpgradeCatalog.CampWorkTable);
            GameEvents.RaiseCampUpgraded(UpgradeCatalog.CampWeaponSmithy);
            GameEvents.RaiseCampUpgraded(UpgradeCatalog.CampArmorForge);
            GameEvents.RaiseCampUpgraded(UpgradeCatalog.CampJewelerBench);
            GameEvents.RaiseCampUpgraded(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            if (IsSessionActive) SaveNow();
        }

        public void DevResetGearToZero()
        {
            _craftedGear.Clear();
            _equippedSlots.Clear();
            _data.equippedGearId = string.Empty;
            InvalidateStats(equipmentChanged: true);
            MarkDirty();
            GameEvents.RaiseToolEquipped(string.Empty);
            GameEvents.RaiseEquipmentChanged();
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            if (IsSessionActive) SaveNow();
        }

        public void DevResetBoarsToZero()
        {
            _boarRegistry.Clear();
            _data.physicalBoarsSlain = 0L;
            _data.boarsSlain = 0L;
            _boarsDirty = true;
            InvalidateStats();
            WorldDropManager.Instance?.ClearAllActiveDrops();
            MarkDirty();
            WorldSpawner.Instance?.ReloadAllChunks();
            if (IsSessionActive) SaveNow();
        }

        public void BroadcastAll()
        {
            GameEvents.RaiseResourceChanged(ResourceType.Meat, _data.meat, 0);
            GameEvents.RaiseResourceChanged(ResourceType.Wood, _data.wood, 0);
            GameEvents.RaiseResourceChanged(ResourceType.Stone, _data.stone, 0);
            GameEvents.RaiseXpChanged(_data.xp, XpToNextLevel, _data.level);
            GameEvents.RaiseToolEquipped(_data.equippedGearId ?? string.Empty);
            WorldSpawner.Instance?.BroadcastBoarPopulation();
        }

        public void ResetProgress()
        {
            if (IsSessionActive) StartNewGameInSlot(ActiveSlot);
            else StartNewGameInSlot(1);
        }

        public void SaveNow()
        {
            if (!IsSessionActive) return;

            _dirty = false;
            _saveTimer = 0f;

            _data.saveVersion = CurrentSaveVersion;
            _data.slotIndex = ActiveSlot;
            _data.lastSavedUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm");

            if (_cachedPlayerCtrl == null)
                _cachedPlayerCtrl = FindAnyObjectByType<ThirdPersonController>();
            if (_cachedPlayerCtrl != null)
            {
                Vector3 p = _cachedPlayerCtrl.transform.position;
                _data.playerX = p.x;
                _data.playerY = p.y;
                _data.playerZ = p.z;
                _data.hasSavedPlayerPos = true;
            }

            if (DayNightController.Instance != null)
                _data.timeOfDay = DayNightController.Instance.TimeOfDay;

            _data.characterUpgradeRanks.Clear();
            foreach (var kv in _charRanks)
                _data.characterUpgradeRanks.Add(new StringIntPair { key = kv.Key, value = kv.Value });

            _data.campUpgradeRanks.Clear();
            _data.unlockedCampUpgrades.Clear();
            foreach (var kv in _campRanks)
            {
                if (kv.Value <= 0) continue;
                _data.campUpgradeRanks.Add(new StringIntPair { key = kv.Key, value = kv.Value });
                _data.unlockedCampUpgrades.Add(kv.Key);
            }

            _data.abilityRanks.Clear();
            foreach (var kv in _abilityRanks)
                if (kv.Value > 0) _data.abilityRanks.Add(new StringIntPair { key = kv.Key, value = kv.Value });

            _data.craftedGearIds.Clear();
            foreach (var id in _craftedGear)
                _data.craftedGearIds.Add(id);

            _data.defeatedWorldBossIds.Clear();
            foreach (var id in _defeatedWorldBosses)
                _data.defeatedWorldBossIds.Add(id);

            _data.revealedBossTiers.Clear();
            foreach (var t in _revealedBossTiers)
                _data.revealedBossTiers.Add(t);

            _data.equippedSlots.Clear();
            foreach (var kv in _equippedSlots)
                _data.equippedSlots.Add(new StringStringPair { key = kv.Key, value = kv.Value });

            try
            {
                string jsonPath = GetSlotJsonPath(ActiveSlot);
                string bakPath  = GetSlotBackupJsonPath(ActiveSlot);
                string tmpPath  = GetSlotTempJsonPath(ActiveSlot);

                // Atomic save with .bak protection: write .tmp -> rotate existing .json to .bak -> move .tmp to .json!
                File.WriteAllText(tmpPath, JsonUtility.ToJson(_data, true));
                if (File.Exists(jsonPath))
                    File.Copy(jsonPath, bakPath, overwrite: true);
                if (File.Exists(jsonPath))
                    File.Delete(jsonPath);
                File.Move(tmpPath, jsonPath);

                if (_boarsDirty || !File.Exists(GetSlotBoarsPath(ActiveSlot)))
                {
                    _boarRegistry.SaveToFile(GetSlotBoarsPath(ActiveSlot));
                    _boarsDirty = false;
                }
                if (_treesDirty || !File.Exists(GetSlotTreesPath(ActiveSlot)))
                {
                    _treeRegistry.SaveToFile(GetSlotTreesPath(ActiveSlot));
                    _treesDirty = false;
                }
                if (_rocksDirty || !File.Exists(GetSlotRocksPath(ActiveSlot)))
                {
                    _rockRegistry.SaveToFile(GetSlotRocksPath(ActiveSlot));
                    _rocksDirty = false;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameState] Could not write save slot {ActiveSlot}: {ex.Message}");
            }
        }

        private void MarkDirty()
        {
            _dirty = true;
            _saveTimer = 0f;
        }
    }
}
