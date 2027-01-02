using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Incremental.Progression
{
    public sealed class AchievementDef
    {
        public string Id;          // Exact Steamworks API Name (e.g. ACH_FIRST_BOAR)
        public string Title;
        public string Description;
        public string BadgeGlyph;
    }

    /// <summary>
    /// 18 Frontier Milestone Achievements with exact Steamworks API IDs.
    /// Unlocked locally in persistentDataPath right now and auto-forwarded to SteamUserStats
    /// via SteamBridge the moment Steamworks.NET is added!
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class AchievementCatalog
    {
        public const string FirstBoar      = "ACH_FIRST_BOAR";
        public const string MeatGrinder    = "ACH_MEAT_GRINDER";
        public const string FirstCraft     = "ACH_FIRST_CRAFT";
        public const string Tier2          = "ACH_BOARS_1K";
        public const string Tier3          = "ACH_BOARS_100K";
        public const string Tier4          = "ACH_BOARS_4M";
        public const string Tier5          = "ACH_BOARS_21M";
        public const string BossT1         = "ACH_BOSS_T1";
        public const string BossT2         = "ACH_BOSS_T2";
        public const string BossT3         = "ACH_BOSS_T3";
        public const string BossT4         = "ACH_BOSS_T4";
        public const string BossT5         = "ACH_BOSS_T5";
        public const string AllBosses      = "ACH_ALL_BOSSES";
        public const string UnlockUltimate = "ACH_UNLOCK_ULT";
        public const string Level25        = "ACH_LEVEL_25";
        public const string Forge25Gear    = "ACH_MASTER_FORGE";
        public const string DreadSovereign = "ACH_DREAD_SOVEREIGN";
        public const string PlayTheGame    = "ACH_PLAY_THE_GAME";

        public static readonly AchievementDef[] All =
        {
            new AchievementDef { Id = FirstBoar,      BadgeGlyph = "⚔", Title = "First Blood",               Description = "Slay your first wild boar on the Frontier." },
            new AchievementDef { Id = MeatGrinder,    BadgeGlyph = "⚙", Title = "Fresh Off the Grinder",     Description = "Load a boar into the Camp Meat Processor." },
            new AchievementDef { Id = FirstCraft,     BadgeGlyph = "⚒", Title = "Frontier Craftsman",        Description = "Forge your first weapon, tool, or armor piece at camp." },
            new AchievementDef { Id = Tier2,          BadgeGlyph = "II", Title = "Bristleback Awakening",    Description = "Evolve the Frontier herd to Tier 2 (1,000 Boars)." },
            new AchievementDef { Id = Tier3,          BadgeGlyph = "III", Title = "Ironhide Hunter",         Description = "Evolve the Frontier herd to Tier 3 (100,000 Boars)." },
            new AchievementDef { Id = Tier4,          BadgeGlyph = "IV", Title = "Ancient Slayer",           Description = "Evolve the Frontier herd to Tier 4 (4,000,000 Boars)." },
            new AchievementDef { Id = Tier5,          BadgeGlyph = "V",  Title = "Warboar Reckoning",        Description = "Evolve the Frontier herd to Tier 5 (21,420,000 Boars)." },
            new AchievementDef { Id = BossT1,         BadgeGlyph = "★", Title = "Alpha Predator",            Description = "Defeat Bloodfang Alpha (Tier 1 World Boss)." },
            new AchievementDef { Id = BossT2,         BadgeGlyph = "★", Title = "Warlord's Bane",            Description = "Defeat Ironjaw Warlord (Tier 2 World Boss)." },
            new AchievementDef { Id = BossT3,         BadgeGlyph = "★", Title = "Giant Killer",              Description = "Defeat Cragheart Cyclops (Tier 3 World Boss)." },
            new AchievementDef { Id = BossT4,         BadgeGlyph = "★", Title = "Hydra Severed",             Description = "Defeat Venommaw Hydra (Tier 4 World Boss)." },
            new AchievementDef { Id = BossT5,         BadgeGlyph = "★", Title = "Demon Vanquisher",          Description = "Defeat Malakor the Dread Lord (Tier 5 World Boss)." },
            new AchievementDef { Id = AllBosses,      BadgeGlyph = "♛", Title = "Bane of the Frontier",      Description = "Vanquish all 5 Frontier World Bosses." },
            new AchievementDef { Id = UnlockUltimate, BadgeGlyph = "✦", Title = "Unleashed",                 Description = "Unlock a Tier 5 Class Ultimate ([R])." },
            new AchievementDef { Id = Level25,        BadgeGlyph = "▲", Title = "Seasoned Veteran",          Description = "Reach Hero Level 25." },
            new AchievementDef { Id = Forge25Gear,    BadgeGlyph = "◆", Title = "Master Armorer",            Description = "Forge 25 pieces of camp gear." },
            new AchievementDef { Id = DreadSovereign, BadgeGlyph = "☠", Title = "Sovereign Shattered",       Description = "Defeat The Dread Sovereign and its 363-boar splitting horde." },
            new AchievementDef { Id = PlayTheGame,    BadgeGlyph = "🏆", Title = "Now You Can Finally Play", Description = "Slay all 65,340,285 Boars and defeat The Lifeless One." }
        };

        private static Dictionary<string, AchievementDef> _byId;

        public static AchievementDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_byId == null)
            {
                _byId = new Dictionary<string, AchievementDef>(All.Length);
                for (int i = 0; i < All.Length; i++)
                    _byId[All[i].Id] = All[i];
            }
            return _byId.TryGetValue(id, out var def) ? def : null;
        }
    }
}
