using System;
using System.Collections.Generic;
using System.IO;
using Incremental.Player;
using Incremental.Progression;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Core
{
    [Serializable]
    internal sealed class AchievementStoreDto
    {
        public List<string> unlockedIds = new List<string>();
    }

    /// <summary>
    /// Account-wide Achievement Tracker persisted in Application.persistentDataPath/boars_achievements.json
    /// and auto-forwarded to Steamworks via SteamBridge whenever an achievement unlocks!
    /// Auto-bootstraps via RuntimeInitializeOnLoadMethod so no scene wiring is required.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class AchievementManager : MonoBehaviour
    {
        public static AchievementManager Instance { get; private set; }

        private readonly HashSet<string> _unlocked = new HashSet<string>();
        private bool _loaded;

        public int UnlockedCount => _unlocked.Count;
        public int TotalCount => AchievementCatalog.All.Length;

        private static string StorePath =>
            Path.Combine(Application.persistentDataPath, "boars_achievements.json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            EnsureInstance();
        }

        public static AchievementManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("AchievementManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AchievementManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SteamBridge.Initialize();
            LoadFromDisk();
        }

        private void OnEnable()
        {
            GameEvents.OnBoarKilled += HandleBoarKilled;
            GameEvents.OnBoarLoadedInProcessor += HandleBoarLoaded;
            GameEvents.OnItemCrafted += HandleItemCrafted;
            GameEvents.OnHerdEvolved += HandleHerdEvolved;
            GameEvents.OnWorldBossDefeated += HandleWorldBossDefeated;
            GameEvents.OnAbilityChanged += HandleAbilityChanged;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnGrieferBossDefeated += HandleGrieferDefeated;
            GameEvents.OnVictoryAchieved += HandleVictory;
            GameEvents.OnEquipmentChanged += HandleSyncFromState;
        }

        private void OnDisable()
        {
            GameEvents.OnBoarKilled -= HandleBoarKilled;
            GameEvents.OnBoarLoadedInProcessor -= HandleBoarLoaded;
            GameEvents.OnItemCrafted -= HandleItemCrafted;
            GameEvents.OnHerdEvolved -= HandleHerdEvolved;
            GameEvents.OnWorldBossDefeated -= HandleWorldBossDefeated;
            GameEvents.OnAbilityChanged -= HandleAbilityChanged;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnGrieferBossDefeated -= HandleGrieferDefeated;
            GameEvents.OnVictoryAchieved -= HandleVictory;
            GameEvents.OnEquipmentChanged -= HandleSyncFromState;
        }

        private void Update()
        {
            SteamBridge.RunCallbacks();
        }

        private void OnApplicationQuit()
        {
            SteamBridge.Shutdown();
        }

        public bool IsUnlocked(string id)
        {
            if (!_loaded) LoadFromDisk();
            return !string.IsNullOrEmpty(id) && _unlocked.Contains(id);
        }

        public bool TryUnlock(string id, bool silent = false)
        {
            if (!_loaded) LoadFromDisk();
            if (string.IsNullOrEmpty(id)) return false;
            var def = AchievementCatalog.Get(id);
            if (def == null) return false;
            if (!_unlocked.Add(id)) return false;

            SaveToDisk();
            SteamBridge.UnlockAchievement(id);
            if (!silent)
                GameEvents.RaiseAchievementUnlocked(def.Id, def.Title, def.Description);
            return true;
        }

        /// <summary>
        /// Retroactively unlocks any milestones already satisfied by a loaded save slot (silently so
        /// loading a maxed save doesn't flood 15 popups at once).
        /// </summary>
        public void SyncFromCurrentGameState(bool silent = true)
        {
            var st = GameState.Instance;
            if (st == null || !st.IsSessionActive) return;

            if (st.BoarsSlain >= 1) TryUnlock(AchievementCatalog.FirstBoar, silent);
            if (st.Meat > 0) TryUnlock(AchievementCatalog.MeatGrinder, silent);
            if (st.CraftedGearCount >= 1) TryUnlock(AchievementCatalog.FirstCraft, silent);
            if (st.CraftedGearCount >= 25) TryUnlock(AchievementCatalog.Forge25Gear, silent);
            if (st.Level >= 25) TryUnlock(AchievementCatalog.Level25, silent);

            var tier = BoarEvolution.GetCurrentTier(st.DefeatedBoarCount);
            if (tier.TierIndex >= 2 || st.BoarsSlain >= 1_000L) TryUnlock(AchievementCatalog.Tier2, silent);
            if (tier.TierIndex >= 3 || st.BoarsSlain >= 100_000L) TryUnlock(AchievementCatalog.Tier3, silent);
            if (tier.TierIndex >= 4 || st.BoarsSlain >= 4_000_000L) TryUnlock(AchievementCatalog.Tier4, silent);
            if (tier.TierIndex >= 5 || st.BoarsSlain >= 21_420_000L) TryUnlock(AchievementCatalog.Tier5, silent);

            CheckBossAchievements(st, silent);

            if (PlayerUltimateController.GetBestUnlockedUltimate(st, out _, out _, out _))
                TryUnlock(AchievementCatalog.UnlockUltimate, silent);

            if (st.FinalBossDefeated)
                TryUnlock(AchievementCatalog.DreadSovereign, silent);
            if (st.GrieferDefeated && st.BoarsSlain >= BoarEvolution.ExactGrandTargetBoars)
                TryUnlock(AchievementCatalog.PlayTheGame, silent);
        }

        private void CheckBossAchievements(GameState st, bool silent)
        {
            if (st == null) return;
            bool b1 = st.IsWorldBossDefeated(WorldBossCatalog.BossT1Werewolf);
            bool b2 = st.IsWorldBossDefeated(WorldBossCatalog.BossT2Orc);
            bool b3 = st.IsWorldBossDefeated(WorldBossCatalog.BossT3Cyclops);
            bool b4 = st.IsWorldBossDefeated(WorldBossCatalog.BossT4Hydra);
            bool b5 = st.IsWorldBossDefeated(WorldBossCatalog.BossT5DemonLord);

            if (b1) TryUnlock(AchievementCatalog.BossT1, silent);
            if (b2) TryUnlock(AchievementCatalog.BossT2, silent);
            if (b3) TryUnlock(AchievementCatalog.BossT3, silent);
            if (b4) TryUnlock(AchievementCatalog.BossT4, silent);
            if (b5) TryUnlock(AchievementCatalog.BossT5, silent);
            if (b1 && b2 && b3 && b4 && b5) TryUnlock(AchievementCatalog.AllBosses, silent);
        }

        private void HandleBoarKilled(bool _) => TryUnlock(AchievementCatalog.FirstBoar);
        private void HandleBoarLoaded(bool _) => TryUnlock(AchievementCatalog.MeatGrinder);

        private void HandleItemCrafted(string _)
        {
            TryUnlock(AchievementCatalog.FirstCraft);
            if (GameState.Instance != null && GameState.Instance.CraftedGearCount >= 25)
                TryUnlock(AchievementCatalog.Forge25Gear);
        }

        private void HandleHerdEvolved(int tierIndex, string _, long __)
        {
            if (tierIndex >= 2) TryUnlock(AchievementCatalog.Tier2);
            if (tierIndex >= 3) TryUnlock(AchievementCatalog.Tier3);
            if (tierIndex >= 4) TryUnlock(AchievementCatalog.Tier4);
            if (tierIndex >= 5) TryUnlock(AchievementCatalog.Tier5);
        }

        private void HandleWorldBossDefeated(string bossId, string _, string __)
        {
            if (bossId == WorldBossCatalog.BossT1Werewolf) TryUnlock(AchievementCatalog.BossT1);
            else if (bossId == WorldBossCatalog.BossT2Orc) TryUnlock(AchievementCatalog.BossT2);
            else if (bossId == WorldBossCatalog.BossT3Cyclops) TryUnlock(AchievementCatalog.BossT3);
            else if (bossId == WorldBossCatalog.BossT4Hydra) TryUnlock(AchievementCatalog.BossT4);
            else if (bossId == WorldBossCatalog.BossT5DemonLord) TryUnlock(AchievementCatalog.BossT5);

            CheckBossAchievements(GameState.Instance, silent: false);
        }

        private void HandleAbilityChanged(string abilityId)
        {
            if (PlayerUltimateController.GetBestUnlockedUltimate(GameState.Instance, out _, out _, out _))
                TryUnlock(AchievementCatalog.UnlockUltimate);
        }

        private void HandleLevelUp(int newLevel)
        {
            if (newLevel >= 25) TryUnlock(AchievementCatalog.Level25);
        }

        private void HandleGrieferDefeated()
        {
            TryUnlock(AchievementCatalog.PlayTheGame);
        }

        private void HandleVictory()
        {
            TryUnlock(AchievementCatalog.DreadSovereign);
            if (GameState.Instance != null && GameState.Instance.GrieferDefeated)
                TryUnlock(AchievementCatalog.PlayTheGame);
        }

        private void HandleSyncFromState()
        {
            SyncFromCurrentGameState(silent: true);
        }

        private void LoadFromDisk()
        {
            _loaded = true;
            _unlocked.Clear();
            try
            {
                if (!File.Exists(StorePath)) return;
                string json = File.ReadAllText(StorePath);
                if (string.IsNullOrWhiteSpace(json)) return;
                var dto = JsonUtility.FromJson<AchievementStoreDto>(json);
                if (dto?.unlockedIds == null) return;
                for (int i = 0; i < dto.unlockedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(dto.unlockedIds[i]))
                        _unlocked.Add(dto.unlockedIds[i]);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AchievementManager] Load skipped: {ex.Message}");
            }
        }

        private void SaveToDisk()
        {
            try
            {
                string dir = Path.GetDirectoryName(StorePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var dto = new AchievementStoreDto { unlockedIds = new List<string>(_unlocked) };
                File.WriteAllText(StorePath, JsonUtility.ToJson(dto, prettyPrint: true));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AchievementManager] Save failed: {ex.Message}");
            }
        }
    }
}
