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
    public sealed class SaveData
    {
        public int slotIndex = 1;
        public string lastSavedUtc = "";
        public double playtimeSeconds;
        public double meat;
        public double wood;
        public double stone;
        public int level = 1;
        public double xp;
        public long boarsSlain;
        public long treesChopped;
        public long stonesSmashed;
        public string equippedGearId = "";
        public float playerX;
        public float playerY = 0.08f;
        public float playerZ = -4.6f;
        public bool hasSavedPlayerPos;
        public float timeOfDay = 10.5f;
        public List<StringIntPair> characterUpgradeRanks = new List<StringIntPair>();
        public List<string> unlockedCampUpgrades = new List<string>();
        public List<string> craftedGearIds = new List<string>();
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
    /// Persistent 3-slot Save System + double-precision incremental state +
    /// sparse packed-bitset BoarClearRegistry supporting all 65,340,285 finite boars.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }
        public const int MaxSaveSlots = 3;

        private SaveData _data = new SaveData();
        private readonly Dictionary<string, int> _charRanks = new Dictionary<string, int>();
        private readonly HashSet<string> _campUnlocked = new HashSet<string>();
        private readonly HashSet<string> _craftedGear = new HashSet<string>();
        private readonly BoarClearRegistry _boarRegistry = new BoarClearRegistry();

        private float _saveTimer;
        private bool _dirty;
        private bool _boarsDirty;

        public int ActiveSlot { get; private set; } = -1;
        public bool IsSessionActive => ActiveSlot >= 1 && ActiveSlot <= MaxSaveSlots;

        public double Meat => _data.meat;
        public double Wood => _data.wood;
        public double Stone => _data.stone;
        public int Level => _data.level;
        public double Xp => _data.xp;
        public double XpToNextLevel => CalculateXpToNext(_data.level);
        public long BoarsSlain => _data.boarsSlain;
        public long TreesChopped => _data.treesChopped;
        public long StonesSmashed => _data.stonesSmashed;
        public long DefeatedBoarCount => _boarRegistry.TotalDefeatedCount;
        public int TouchedBoarChunks => _boarRegistry.TouchedChunkCount;
        public string EquippedGearId => _data.equippedGearId ?? string.Empty;
        public double PlaytimeSeconds => _data.playtimeSeconds;

        private static string GetSlotJsonPath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"boars_save_slot_{slot}.json");

        private static string GetSlotBoarsPath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"boars_save_slot_{slot}_boars.bin");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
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

        public static double CalculateXpToNext(int level)
        {
            return Math.Round(60.0 * Math.Pow(1.42, Math.Max(0, level - 1)));
        }

        public SaveSlotSummary GetSlotSummary(int slotIndex)
        {
            slotIndex = Mathf.Clamp(slotIndex, 1, MaxSaveSlots);
            string path = GetSlotJsonPath(slotIndex);
            if (!File.Exists(path))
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
                string json = File.ReadAllText(path);
                var data = JsonUtility.FromJson<SaveData>(json);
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
                if (File.Exists(GetSlotJsonPath(i)))
                    return true;
            return false;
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
            _charRanks.Clear();
            _campUnlocked.Clear();
            _craftedGear.Clear();
            _boarRegistry.Clear();
            _boarsDirty = true;

            ResetWorldRuntimeToSpawn(new Vector3(0f, 0.08f, -4.6f), 10.5f);
            SaveNow();
            BroadcastAll();
            GameEvents.RaiseCampUpgraded(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
        }

        public bool LoadGameFromSlot(int slotIndex)
        {
            slotIndex = Mathf.Clamp(slotIndex, 1, MaxSaveSlots);
            string path = GetSlotJsonPath(slotIndex);
            if (!File.Exists(path))
                return false;

            ActiveSlot = slotIndex;
            _charRanks.Clear();
            _campUnlocked.Clear();
            _craftedGear.Clear();
            _boarRegistry.Clear();

            try
            {
                string json = File.ReadAllText(path);
                _data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData { slotIndex = slotIndex };
                _data.slotIndex = slotIndex;
                if (_data.level < 1) _data.level = 1;

                if (_data.characterUpgradeRanks != null)
                {
                    foreach (var pair in _data.characterUpgradeRanks)
                        if (!string.IsNullOrEmpty(pair.key))
                            _charRanks[pair.key] = pair.value;
                }
                if (_data.unlockedCampUpgrades != null)
                {
                    foreach (var id in _data.unlockedCampUpgrades)
                        if (!string.IsNullOrEmpty(id))
                            _campUnlocked.Add(id);
                }
                if (_data.craftedGearIds != null)
                {
                    foreach (var id in _data.craftedGearIds)
                        if (!string.IsNullOrEmpty(id))
                            _craftedGear.Add(id);
                }

                _boarRegistry.LoadFromFile(GetSlotBoarsPath(slotIndex));
                if (_boarRegistry.TotalDefeatedCount > _data.boarsSlain)
                    _data.boarsSlain = _boarRegistry.TotalDefeatedCount;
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
            BroadcastAll();
            GameEvents.RaiseCampUpgraded(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
            return true;
        }

        public void DeleteSlot(int slotIndex)
        {
            slotIndex = Mathf.Clamp(slotIndex, 1, MaxSaveSlots);
            DeleteSlotFiles(slotIndex);
            if (ActiveSlot == slotIndex)
                ActiveSlot = -1;
        }

        private static void DeleteSlotFiles(int slotIndex)
        {
            string jp = GetSlotJsonPath(slotIndex);
            string bp = GetSlotBoarsPath(slotIndex);
            if (File.Exists(jp)) File.Delete(jp);
            if (File.Exists(bp)) File.Delete(bp);
        }

        private void ResetWorldRuntimeToSpawn(Vector3 playerPos, float timeOfDay)
        {
            PlayerCarryInventory.Instance?.ClearAll();
            PlayerVitals.Instance?.RefillFull();

            var proc = FindAnyObjectByType<CampMeatProcessor>();
            proc?.ClearAll();

            foreach (var item in FindObjectsByType<PhysicalResourceItem>())
                Destroy(item.gameObject);
            foreach (var c in FindObjectsByType<BoarCarcass>())
                Destroy(c.gameObject);

            var tpc = FindAnyObjectByType<ThirdPersonController>();
            tpc?.TeleportTo(playerPos);

            var dn = FindAnyObjectByType<DayNightController>();
            if (dn != null) dn.SetTimeOfDay(timeOfDay);

            WorldSpawner.Instance?.ReloadAllChunks();
        }

        public bool IsBoarDefeated(int chunkIdx, int localSlot)
        {
            return _boarRegistry.IsDefeated(chunkIdx, localSlot);
        }

        public bool MarkBoarDefeated(int chunkIdx, int localSlot, int chunkBoarTotal)
        {
            if (_boarRegistry.MarkDefeated(chunkIdx, localSlot, chunkBoarTotal))
            {
                _boarsDirty = true;
                MarkDirty();
                return true;
            }
            return false;
        }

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

        public bool CanAfford(ResourceCost cost)
        {
            return _data.meat + 0.001 >= cost.Meat &&
                   _data.wood + 0.001 >= cost.Wood &&
                   _data.stone + 0.001 >= cost.Stone;
        }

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
                GameEvents.RaiseLevelUp(_data.level);
            }

            MarkDirty();
            GameEvents.RaiseXpChanged(_data.xp, XpToNextLevel, _data.level);
            if (leveled && IsSessionActive)
                SaveNow();
        }

        public void RecordKillOrGather(TargetKind kind, bool isGolden = false)
        {
            switch (kind)
            {
                case TargetKind.Boar:
                    _data.boarsSlain++;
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

        public int GetCharacterUpgradeRank(string id)
        {
            return _charRanks.TryGetValue(id, out int rank) ? rank : 0;
        }

        public bool TryBuyCharacterUpgrade(string id)
        {
            var def = UpgradeCatalog.GetCharacterUpgrade(id);
            if (def == null) return false;

            int rank = GetCharacterUpgradeRank(id);
            if (rank >= def.MaxRank) return false;

            var cost = def.GetCostForRank(rank);
            if (!Spend(cost)) return false;

            _charRanks[id] = rank + 1;
            MarkDirty();
            GameEvents.RaiseCharacterUpgraded(id);
            if (IsSessionActive) SaveNow();
            return true;
        }

        public bool IsCampUpgradeUnlocked(string id)
        {
            return !string.IsNullOrEmpty(id) && _campUnlocked.Contains(id);
        }

        public bool TryBuyCampUpgrade(string id)
        {
            var def = UpgradeCatalog.GetCampUpgrade(id);
            if (def == null || IsCampUpgradeUnlocked(id)) return false;
            if (!string.IsNullOrEmpty(def.PrerequisiteId) && !IsCampUpgradeUnlocked(def.PrerequisiteId))
                return false;
            if (!Spend(def.Cost)) return false;

            _campUnlocked.Add(id);
            MarkDirty();
            GameEvents.RaiseCampUpgraded(id);
            if (IsSessionActive) SaveNow();
            return true;
        }

        public bool IsGearCrafted(string id)
        {
            return !string.IsNullOrEmpty(id) && _craftedGear.Contains(id);
        }

        public bool TryCraftGear(string id)
        {
            var def = GearCatalog.GetGear(id);
            if (def == null || IsGearCrafted(id)) return false;
            if (!IsCampUpgradeUnlocked(UpgradeCatalog.CampWorkTable)) return false;
            if (!Spend(def.CraftCost)) return false;

            _craftedGear.Add(id);
            EquipGear(id);
            MarkDirty();
            GameEvents.RaiseItemCrafted(id);
            if (IsSessionActive) SaveNow();
            return true;
        }

        public void EquipGear(string id)
        {
            if (!string.IsNullOrEmpty(id) && !_craftedGear.Contains(id))
                return;

            _data.equippedGearId = id ?? string.Empty;
            MarkDirty();
            GameEvents.RaiseToolEquipped(_data.equippedGearId);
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
            if (IsSessionActive)
                StartNewGameInSlot(ActiveSlot);
            else
                StartNewGameInSlot(1);
        }

        public void SaveNow()
        {
            if (!IsSessionActive) return;

            _dirty = false;
            _saveTimer = 0f;

            _data.slotIndex = ActiveSlot;
            _data.lastSavedUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm");

            var tpc = FindAnyObjectByType<ThirdPersonController>();
            if (tpc != null)
            {
                Vector3 p = tpc.transform.position;
                _data.playerX = p.x;
                _data.playerY = p.y;
                _data.playerZ = p.z;
                _data.hasSavedPlayerPos = true;
            }

            var dn = FindAnyObjectByType<DayNightController>();
            if (dn != null)
                _data.timeOfDay = dn.TimeOfDay;

            _data.characterUpgradeRanks.Clear();
            foreach (var kv in _charRanks)
                _data.characterUpgradeRanks.Add(new StringIntPair { key = kv.Key, value = kv.Value });

            _data.unlockedCampUpgrades.Clear();
            foreach (var id in _campUnlocked)
                _data.unlockedCampUpgrades.Add(id);

            _data.craftedGearIds.Clear();
            foreach (var id in _craftedGear)
                _data.craftedGearIds.Add(id);

            try
            {
                string json = JsonUtility.ToJson(_data, true);
                File.WriteAllText(GetSlotJsonPath(ActiveSlot), json);

                if (_boarsDirty || !File.Exists(GetSlotBoarsPath(ActiveSlot)))
                {
                    _boarRegistry.SaveToFile(GetSlotBoarsPath(ActiveSlot));
                    _boarsDirty = false;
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
