using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Progression
{
    public struct ResourceCost
    {
        public int Meat;
        public int Wood;
        public int Stone;

        public ResourceCost(int meat, int wood, int stone)
        {
            Meat = meat;
            Wood = wood;
            Stone = stone;
        }

        public string FormatShort()
        {
            var parts = new List<string>(3);
            if (Meat > 0) parts.Add($"{Meat} Meat");
            if (Wood > 0) parts.Add($"{Wood} Wood");
            if (Stone > 0) parts.Add($"{Stone} Stone");
            return parts.Count > 0 ? string.Join("  ·  ", parts) : "Free";
        }
    }

    public sealed class CharacterUpgradeDef
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public string EffectFormat;
        public int MaxRank;
        public ResourceCost BaseCost;
        public float CostScale;

        public ResourceCost GetCostForRank(int currentRank)
        {
            float mult = Mathf.Pow(CostScale, currentRank);
            return new ResourceCost(
                BaseCost.Meat > 0 ? Mathf.CeilToInt(BaseCost.Meat * mult) : 0,
                BaseCost.Wood > 0 ? Mathf.CeilToInt(BaseCost.Wood * mult) : 0,
                BaseCost.Stone > 0 ? Mathf.CeilToInt(BaseCost.Stone * mult) : 0
            );
        }
    }

    public sealed class CampUpgradeDef
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public string BenefitText;
        public ResourceCost Cost;
        public string PrerequisiteId;
    }

    [NoAutoStaticsCleanup]
    public static class UpgradeCatalog
    {
        public const string CharIronKnuckles    = "char_iron_knuckles";
        public const string CharHeartyEndurance = "char_hearty_endurance";
        public const string CharQuickHands      = "char_quick_hands";
        public const string CharBountiful       = "char_bountiful_harvest";
        public const string CharBoarCrit        = "char_boar_crit";
        public const string CharSwiftStride     = "char_swift_stride";
        public const string CharSeasonedGrinder = "char_seasoned_grinder";

        public const string CampWorkTable       = "camp_work_table";
        public const string CampRoastingSpit    = "camp_roasting_spit";
        public const string CampBoarLure        = "camp_boar_lure";
        public const string CampGathererStash   = "camp_gatherer_stash";

        public static readonly CharacterUpgradeDef[] CharacterUpgrades =
        {
            new CharacterUpgradeDef
            {
                Id = CharIronKnuckles,
                DisplayName = "Iron Knuckles",
                Description = "Harden your fists to deal more damage to boars, trees, and stones.",
                EffectFormat = "+1 Base Damage / rank",
                MaxRank = 15,
                BaseCost = new ResourceCost(meat: 3, wood: 0, stone: 0),
                CostScale = 1.55f
            },
            new CharacterUpgradeDef
            {
                Id = CharHeartyEndurance,
                DisplayName = "Hearty Endurance",
                Description = "Expand your Stamina pool so you can grind longer before resting by the fire.",
                EffectFormat = "+15 Max Stamina / rank",
                MaxRank = 12,
                BaseCost = new ResourceCost(meat: 2, wood: 2, stone: 0),
                CostScale = 1.48f
            },
            new CharacterUpgradeDef
            {
                Id = CharQuickHands,
                DisplayName = "Quick Hands",
                Description = "Swing faster between every manual punch and tool strike.",
                EffectFormat = "+12% Swing Speed / rank",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 4, wood: 2, stone: 0),
                CostScale = 1.6f
            },
            new CharacterUpgradeDef
            {
                Id = CharBountiful,
                DisplayName = "Bountiful Harvest",
                Description = "Bonus chance to yield extra Meat, Wood, and Stone from every kill or node.",
                EffectFormat = "+30% Extra Drops / rank",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 0, wood: 4, stone: 4),
                CostScale = 1.65f
            },
            new CharacterUpgradeDef
            {
                Id = CharBoarCrit,
                DisplayName = "Hunter's Instinct",
                Description = "Land devastating critical punches with explosive golden feedback.",
                EffectFormat = "+8% Crit Chance, +0.25x Crit Dmg / rank",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 5, wood: 0, stone: 3),
                CostScale = 1.6f
            },
            new CharacterUpgradeDef
            {
                Id = CharSwiftStride,
                DisplayName = "Swift Stride",
                Description = "Move faster between the boar woods and your starter campfire.",
                EffectFormat = "+10% Move Speed / rank",
                MaxRank = 8,
                BaseCost = new ResourceCost(meat: 3, wood: 3, stone: 0),
                CostScale = 1.55f
            },
            new CharacterUpgradeDef
            {
                Id = CharSeasonedGrinder,
                DisplayName = "Live to Win",
                Description = "Earn bonus XP from every wild boar you fell in the forest.",
                EffectFormat = "+25% Boar XP / rank",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 5, wood: 0, stone: 4),
                CostScale = 1.6f
            }
        };

        public static readonly CampUpgradeDef[] CampUpgrades =
        {
            new CampUpgradeDef
            {
                Id = CampWorkTable,
                DisplayName = "Work Table",
                Description = "Build a sturdy timber crafting table in camp to forge stone tools and gear.",
                BenefitText = "Unlocks Work Table crafting (Stone Axe, Stone Pickaxe, Boar-Bone Club)",
                Cost = new ResourceCost(meat: 3, wood: 5, stone: 5),
                PrerequisiteId = null
            },
            new CampUpgradeDef
            {
                Id = CampRoastingSpit,
                DisplayName = "Campfire Roasting Spit",
                Description = "Upgrade your campfire with a roasting spit for hearty recovery and richer harvests.",
                BenefitText = "2x Campfire Stamina recovery, wider warm aura, +1 Meat per boar",
                Cost = new ResourceCost(meat: 8, wood: 8, stone: 6),
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampBoarLure,
                DisplayName = "Boar Feeding Trough",
                Description = "Attract faster boar respawns and rare Golden Boars worth 5x Meat & XP.",
                BenefitText = "Faster boar respawns + 12% chance for Golden Boars",
                Cost = new ResourceCost(meat: 14, wood: 10, stone: 8),
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampGathererStash,
                DisplayName = "Camp Supply Crates",
                Description = "Organize your camp stores to pull dropped loot from farther away with bonus yield.",
                BenefitText = "+2.5m pickup magnet radius & +1 bonus drops on all nodes",
                Cost = new ResourceCost(meat: 12, wood: 14, stone: 14),
                PrerequisiteId = CampRoastingSpit
            }
        };

        public static CharacterUpgradeDef GetCharacterUpgrade(string id)
        {
            foreach (var def in CharacterUpgrades)
                if (def.Id == id) return def;
            return null;
        }

        public static CampUpgradeDef GetCampUpgrade(string id)
        {
            foreach (var def in CampUpgrades)
                if (def.Id == id) return def;
            return null;
        }
    }
}
