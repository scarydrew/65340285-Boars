using System;
using System.Collections.Generic;
using System.IO;
using Incremental.Progression;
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
        public int meat;
        public int wood;
        public int stone;
        public int level = 1;
        public int xp;
        public int boarsSlain;
        public int treesChopped;
        public int stonesSmashed;
        public string equippedGearId = "";
        public List<StringIntPair> characterUpgradeRanks = new List<StringIntPair>();
        public List<string> unlockedCampUpgrades = new List<string>();
        public List<string> craftedGearIds = new List<string>();
    }

    /// <summary>
    /// Persistent player/camp state with JSON auto-save.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }

        [Header("Debug / Save")]
        [SerializeField] private bool loadSaveOnAwake = true;

        private SaveData _data = new SaveData();
        private readonly Dictionary<string, int> _charRanks = new Dictionary<string, int>();
        private readonly HashSet<string> _campUnlocked = new HashSet<string>();
        private readonly HashSet<string> _craftedGear = new HashSet<string>();
        private float _saveTimer;
        private bool _dirty;

        public int Meat => _data.meat;
        public int Wood => _data.wood;
        public int Stone => _data.stone;
        public int Level => _data.level;
        public int Xp => _data.xp;
        public int XpToNextLevel => CalculateXpToNext(_data.level);
        public int BoarsSlain => _data.boarsSlain;
        public int TreesChopped => _data.treesChopped;
        public int StonesSmashed => _data.stonesSmashed;
        public string EquippedGearId => _data.equippedGearId ?? string.Empty;

        private string SavePath => Path.Combine(Application.persistentDataPath, "incremental_save.json");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (loadSaveOnAwake)
                Load();
        }

        private void Start()
        {
            BroadcastAll();
        }

        private void Update()
        {
            if (_dirty)
            {
                _saveTimer += Time.unscaledDeltaTime;
                if (_saveTimer >= 1.5f)
                {
                    SaveNow();
                }
            }
        }

        private void OnApplicationQuit()
        {
            if (_dirty)
                SaveNow();
        }

        public static int CalculateXpToNext(int level)
        {
            return Mathf.RoundToInt(50f * Mathf.Pow(1.38f, Mathf.Max(0, level - 1)));
        }

        public int GetResource(ResourceType type) => type switch
        {
            ResourceType.Meat => _data.meat,
            ResourceType.Wood => _data.wood,
            ResourceType.Stone => _data.stone,
            _ => 0
        };

        public void AddResource(ResourceType type, int amount)
        {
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
            return _data.meat >= cost.Meat && _data.wood >= cost.Wood && _data.stone >= cost.Stone;
        }

        public bool Spend(ResourceCost cost)
        {
            if (!CanAfford(cost)) return false;

            if (cost.Meat > 0)
            {
                _data.meat -= cost.Meat;
                GameEvents.RaiseResourceChanged(ResourceType.Meat, _data.meat, -cost.Meat);
            }
            if (cost.Wood > 0)
            {
                _data.wood -= cost.Wood;
                GameEvents.RaiseResourceChanged(ResourceType.Wood, _data.wood, -cost.Wood);
            }
            if (cost.Stone > 0)
            {
                _data.stone -= cost.Stone;
                GameEvents.RaiseResourceChanged(ResourceType.Stone, _data.stone, -cost.Stone);
            }

            MarkDirty();
            return true;
        }

        public void AddXp(int amount)
        {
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
            if (leveled)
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
            SaveNow();
            return true;
        }

        public bool IsCampUpgradeUnlocked(string id)
        {
            return !string.IsNullOrEmpty(id) && _campUnlocked.Contains(id);
        }

        public bool CanUnlockCampUpgrade(string id)
        {
            var def = UpgradeCatalog.GetCampUpgrade(id);
            if (def == null || IsCampUpgradeUnlocked(id)) return false;
            if (!string.IsNullOrEmpty(def.PrerequisiteId) && !IsCampUpgradeUnlocked(def.PrerequisiteId))
                return false;
            return CanAfford(def.Cost);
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
            SaveNow();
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
            SaveNow();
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
        }

        public void ResetProgress()
        {
            _data = new SaveData();
            _charRanks.Clear();
            _campUnlocked.Clear();
            _craftedGear.Clear();
            if (File.Exists(SavePath))
                File.Delete(SavePath);
            BroadcastAll();
            GameEvents.RaiseCampUpgraded(string.Empty);
            GameEvents.RaiseCharacterUpgraded(string.Empty);
        }

        public void SaveNow()
        {
            _dirty = false;
            _saveTimer = 0f;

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
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameState] Could not write save file: {ex.Message}");
            }
        }

        public void Load()
        {
            _charRanks.Clear();
            _campUnlocked.Clear();
            _craftedGear.Clear();

            if (!File.Exists(SavePath))
            {
                _data = new SaveData();
                return;
            }

            try
            {
                string json = File.ReadAllText(SavePath);
                _data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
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
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GameState] Failed to load save, starting fresh: {ex.Message}");
                _data = new SaveData();
            }
        }

        private void MarkDirty()
        {
            _dirty = true;
            _saveTimer = 0f;
        }
    }
}
