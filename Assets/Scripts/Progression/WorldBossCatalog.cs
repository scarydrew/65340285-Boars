using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Progression
{
    public sealed class WorldBossDef
    {
        public string Id;
        public int Tier;                     // Fixed 1..5 regardless of player's current Herd Evolution tier!
        public string DisplayName;
        public string Title;
        public string CreatureKey;           // Werewolf, Orc, Cyclops, Hydra, DemonLord
        public Vector3 WorldPosition;        // Fixed radial placement (119m -> 1,152m from Starter Camp)
        public float VisualScale;
        public double FixedMaxHp;
        public double AttackDamage;
        public double SlamDamage;
        public double BonusXp;
        public string RewardTitle;
        public string RewardSummary;
        public Color AuraColor;
    }

    /// <summary>
    /// 5 Fixed-Tier Frontier World Bosses built from Heroic Fantasy Creatures Full Pack Vol 1 (URP):
    /// - Fixed tier HP & damage from minute 0: wandering into a T4 boss at T2 sends you packing back to camp!
    /// - Tier 1 is ~119m from Camp (well clear of camp, easily reached before hitting Tier 2).
    /// - Tier 5 is ~1,152m across the 2.84 km Frontier — the ultimate guardian before the Final Boar Boss.
    /// - Slaying each boss permanently unlocks a stackable account-wide (save-slot) Blessing!
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class WorldBossCatalog
    {
        public const string BossT1Werewolf  = "world_boss_t1_werewolf";
        public const string BossT2Orc       = "world_boss_t2_orc";
        public const string BossT3Cyclops   = "world_boss_t3_cyclops";
        public const string BossT4Hydra     = "world_boss_t4_hydra";
        public const string BossT5DemonLord = "world_boss_t5_demonlord";

        public static readonly WorldBossDef[] AllBosses =
        {
            new WorldBossDef
            {
                Id = BossT1Werewolf,
                Tier = 1,
                DisplayName = "BLOODFANG ALPHA",
                Title = "TIER 1 WORLD BOSS · PROWLER OF THE OUTER WOODS",
                CreatureKey = "Werewolf",
                WorldPosition = new Vector3(84f, 0f, 84f), // 119m NE of Starter Camp
                VisualScale = 1.20f,
                FixedMaxHp = 2_200.0,
                AttackDamage = 46.0,
                SlamDamage = 82.0,
                BonusXp = 220.0,
                RewardTitle = "Mark of the Alpha",
                RewardSummary = "+40% Base Damage, +20% Move Speed & +15% Swing Speed (Permanent)",
                AuraColor = new Color(0.95f, 0.32f, 0.22f)
            },
            new WorldBossDef
            {
                Id = BossT2Orc,
                Tier = 2,
                DisplayName = "IRONJAW WARLORD",
                Title = "TIER 2 WORLD BOSS · BRISTLEBACK CHIEFTAIN",
                CreatureKey = "Orc",
                WorldPosition = new Vector3(-210f, 0f, 195f), // 287m NW of Starter Camp
                VisualScale = 1.35f,
                FixedMaxHp = 62_000.0,
                AttackDamage = 235.0,
                SlamDamage = 410.0,
                BonusXp = 1_800.0,
                RewardTitle = "Warlord's Bastion",
                RewardSummary = "+50% Max Health, +50% Armor Defense & +30% Max Stamina (Permanent)",
                AuraColor = new Color(0.98f, 0.56f, 0.16f)
            },
            new WorldBossDef
            {
                Id = BossT3Cyclops,
                Tier = 3,
                DisplayName = "CRAGHEART CYCLOPS",
                Title = "TIER 3 WORLD BOSS · IRONHIDE COLOSSUS",
                CreatureKey = "Cyclops",
                WorldPosition = new Vector3(380f, 0f, -370f), // 530m SE of Starter Camp
                VisualScale = 1.30f,
                FixedMaxHp = 8_200_000.0,
                AttackDamage = 1_100.0,
                SlamDamage = 1_900.0,
                BonusXp = 18_000.0,
                RewardTitle = "Cyclopean Sweep",
                RewardSummary = "+8 Cleave Targets, +3.5m Cleave Reach & +25% All Resource Yield (Permanent)",
                AuraColor = new Color(0.36f, 0.72f, 1.00f)
            },
            new WorldBossDef
            {
                Id = BossT4Hydra,
                Tier = 4,
                DisplayName = "VENOMMAW HYDRA",
                Title = "TIER 4 WORLD BOSS · ANCIENT FRONTIER TERROR",
                CreatureKey = "Hydra",
                WorldPosition = new Vector3(-590f, 0f, -580f), // 827m SW of Starter Camp
                VisualScale = 1.15f,
                FixedMaxHp = 3_100_000_000.0,
                AttackDamage = 4_800.0,
                SlamDamage = 8_400.0,
                BonusXp = 185_000.0,
                RewardTitle = "Hydra's Venom",
                RewardSummary = "+20% Crit Chance, +1.50x Crit Multiplier & +35% Boar XP (Permanent)",
                AuraColor = new Color(0.30f, 0.95f, 0.45f)
            },
            new WorldBossDef
            {
                Id = BossT5DemonLord,
                Tier = 5,
                DisplayName = "MALAKOR THE DREAD LORD",
                Title = "TIER 5 WORLD BOSS · WARDEN OF THE FAR REACH",
                CreatureKey = "DemonLord",
                WorldPosition = new Vector3(165f, 0f, 1140f), // 1,152m N of Starter Camp
                VisualScale = 1.25f,
                FixedMaxHp = 280_000_000_000.0,
                AttackDamage = 21_000.0,
                SlamDamage = 36_000.0,
                BonusXp = 1_800_000.0,
                RewardTitle = "Dread Lord's Dominion",
                RewardSummary = "+75% All Resource Yield, +75% Boar XP, +50% Base Damage & +4.0m Cleave Reach (Permanent)",
                AuraColor = new Color(0.76f, 0.28f, 1.00f)
            }
        };

        private static System.Collections.Generic.Dictionary<string, WorldBossDef> _bossById;

        public static WorldBossDef GetBoss(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_bossById == null)
            {
                _bossById = new System.Collections.Generic.Dictionary<string, WorldBossDef>(AllBosses.Length);
                for (int i = 0; i < AllBosses.Length; i++)
                    _bossById[AllBosses[i].Id] = AllBosses[i];
            }
            return _bossById.TryGetValue(id, out var def) ? def : null;
        }

        public static WorldBossDef GetByTier(int tier)
        {
            for (int i = 0; i < AllBosses.Length; i++)
                if (AllBosses[i].Tier == tier) return AllBosses[i];
            return null;
        }
    }
}
