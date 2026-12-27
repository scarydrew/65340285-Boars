using System;
using System.Collections.Generic;
using Incremental.Core;
using Unity.Scripting.LifecycleManagement;

namespace Incremental.Progression
{
    public struct ResourceCost
    {
        public double Meat;
        public double Wood;
        public double Stone;

        public ResourceCost(double meat, double wood, double stone)
        {
            Meat = meat;
            Wood = wood;
            Stone = stone;
        }

        public string FormatShort()
        {
            var parts = new List<string>(3);
            if (Meat > 0) parts.Add($"{BigNum.Format(Meat)} Meat");
            if (Wood > 0) parts.Add($"{BigNum.Format(Wood)} Wood");
            if (Stone > 0) parts.Add($"{BigNum.Format(Stone)} Stone");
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
        public double CostScale;

        public ResourceCost GetCostForRank(int currentRank)
        {
            // Deliberate early steps, then steep exponential incremental curve reaching thousands+
            double mult = Math.Pow(CostScale, currentRank);
            if (currentRank >= 4)
                mult *= Math.Pow(1.12, currentRank - 3);

            return new ResourceCost(
                BaseCost.Meat > 0 ? Math.Ceiling(BaseCost.Meat * mult) : 0,
                BaseCost.Wood > 0 ? Math.Ceiling(BaseCost.Wood * mult) : 0,
                BaseCost.Stone > 0 ? Math.Ceiling(BaseCost.Stone * mult) : 0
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
        public const string CharWideCleave      = "char_wide_cleave";
        public const string CharBountiful       = "char_bountiful_harvest";
        public const string CharBoarCrit        = "char_boar_crit";
        public const string CharSwiftStride     = "char_swift_stride";
        public const string CharSeasonedGrinder = "char_seasoned_grinder";
        public const string CharStrongBack      = "char_strong_back";
        public const string CharFastGrinder     = "char_fast_grinder";

        public const string CampWorkTable       = "camp_work_table";
        public const string CampWovenPack       = "camp_woven_pack";
        public const string CampRoastingSpit    = "camp_roasting_spit";
        public const string CampBoarLure        = "camp_boar_lure";
        public const string CampHaulersHarness  = "camp_haulers_harness";
        public const string CampGathererStash   = "camp_gatherer_stash";

        public static readonly CharacterUpgradeDef[] CharacterUpgrades =
        {
            new CharacterUpgradeDef
            {
                Id = CharStrongBack,
                DisplayName = "Strong Arms",
                Description = "Start hauling 1 item at a time — train your arms to carry bigger bundles of Boars, Meat, Wood, and Stone.",
                EffectFormat = "1 -> 2 -> 3 -> 5 -> 8+ Base Carry (multiplied by Pack & Harness breakthroughs!)",
                MaxRank = 15,
                BaseCost = new ResourceCost(meat: 3, wood: 3, stone: 0),
                CostScale = 1.95
            },
            new CharacterUpgradeDef
            {
                Id = CharIronKnuckles,
                DisplayName = "Iron Knuckles",
                Description = "Slow, steady fist training early — exploding into massive damage at higher ranks.",
                EffectFormat = "+2 Base Dmg early, compounding x1.18/rank after Lv 3",
                MaxRank = 25,
                BaseCost = new ResourceCost(meat: 4, wood: 0, stone: 0),
                CostScale = 1.90
            },
            new CharacterUpgradeDef
            {
                Id = CharHeartyEndurance,
                DisplayName = "Hearty Endurance",
                Description = "Gradually expand your Stamina pool to clear deeper into the endless boar sea.",
                EffectFormat = "+8 Max Stamina / rank (+10% compounding at high ranks)",
                MaxRank = 20,
                BaseCost = new ResourceCost(meat: 3, wood: 3, stone: 0),
                CostScale = 1.75
            },
            new CharacterUpgradeDef
            {
                Id = CharQuickHands,
                DisplayName = "Quick Hands",
                Description = "Trim swing recovery bit by bit until your punches blur.",
                EffectFormat = "+6% Swing Speed / rank",
                MaxRank = 18,
                BaseCost = new ResourceCost(meat: 5, wood: 3, stone: 0),
                CostScale = 1.85
            },
            new CharacterUpgradeDef
            {
                Id = CharWideCleave,
                DisplayName = "Sweeping Cleave",
                Description = "Widen your punch arc to smash dozens of packed boars, trees, and rocks in one blow.",
                EffectFormat = "+1 Target Hit & +0.45m Reach / rank",
                MaxRank = 14,
                BaseCost = new ResourceCost(meat: 14, wood: 10, stone: 10),
                CostScale = 2.15
            },
            new CharacterUpgradeDef
            {
                Id = CharBountiful,
                DisplayName = "Bountiful Harvest",
                Description = "Compounding drop multiplier so late-game hauls yield hundreds and thousands of resources.",
                EffectFormat = "x1.32 Meat, Wood & Stone Yield / rank (compounding)",
                MaxRank = 22,
                BaseCost = new ResourceCost(meat: 0, wood: 6, stone: 6),
                CostScale = 2.05
            },
            new CharacterUpgradeDef
            {
                Id = CharFastGrinder,
                DisplayName = "Heavy Crank & Batch Hopper",
                Description = "Speed up the Meat Processor and grind multiple boar carcasses simultaneously.",
                EffectFormat = "-12% Process Time / rank · +1 Batch Slot every 2 ranks",
                MaxRank = 12,
                BaseCost = new ResourceCost(meat: 6, wood: 0, stone: 5),
                CostScale = 2.00
            },
            new CharacterUpgradeDef
            {
                Id = CharBoarCrit,
                DisplayName = "Hunter's Instinct",
                Description = "Land explosive golden critical punches.",
                EffectFormat = "+4% Crit Chance, +0.25x Crit Dmg / rank",
                MaxRank = 15,
                BaseCost = new ResourceCost(meat: 8, wood: 0, stone: 5),
                CostScale = 1.90
            },
            new CharacterUpgradeDef
            {
                Id = CharSwiftStride,
                DisplayName = "Swift Stride",
                Description = "Move faster across the vast land and haul resources back to camp.",
                EffectFormat = "+5% Move Speed / rank",
                MaxRank = 15,
                BaseCost = new ResourceCost(meat: 4, wood: 4, stone: 0),
                CostScale = 1.80
            },
            new CharacterUpgradeDef
            {
                Id = CharSeasonedGrinder,
                DisplayName = "Live to Win",
                Description = "Compounding XP bonus from every wild boar you clear from the land.",
                EffectFormat = "x1.25 Boar XP / rank (compounding)",
                MaxRank = 18,
                BaseCost = new ResourceCost(meat: 6, wood: 0, stone: 6),
                CostScale = 1.90
            }
        };

        public static readonly CampUpgradeDef[] CampUpgrades =
        {
            new CampUpgradeDef
            {
                Id = CampWorkTable,
                DisplayName = "Work Table",
                Description = "Build a timber crafting workbench in camp to forge Stone Axe, Stone Pickaxe, and Boar-Bone Club.",
                BenefitText = "Unlocks Work Table crafting (Stone Axe, Stone Pickaxe, Boar-Bone Club)",
                Cost = new ResourceCost(meat: 4, wood: 6, stone: 6),
                PrerequisiteId = null
            },
            new CampUpgradeDef
            {
                Id = CampWovenPack,
                DisplayName = "Woven Satchel & Wide Scoop",
                Description = "BREAKTHROUGH: Shatter the early carry bottleneck! Triple your carry limit and scoop entire piles with one [E] press.",
                BenefitText = "x3 Carry Capacity · Unlocks 4.5m Wide Scoop · Toss x2 per press",
                Cost = new ResourceCost(meat: 18, wood: 22, stone: 16),
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampRoastingSpit,
                DisplayName = "Campfire Roasting Spit",
                Description = "Upgrade your campfire for rapid stamina recovery and richer meat harvests.",
                BenefitText = "2x Campfire Stamina recovery · x1.5 Meat Yield from Processor",
                Cost = new ResourceCost(meat: 28, wood: 25, stone: 20),
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampBoarLure,
                DisplayName = "Golden Boar Totem",
                Description = "Awaken ancient forest magic that blesses remaining wild boars into rare Golden Boars worth 5x Meat & XP.",
                BenefitText = "16% of remaining wild boars become Golden Boars (5x yield & XP)",
                Cost = new ResourceCost(meat: 110, wood: 85, stone: 65),
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampHaulersHarness,
                DisplayName = "Hauler's Harness",
                Description = "BREAKTHROUGH: Heavy leather straps let you haul massive loads and volley 5 items per toss into Processor or Chest!",
                BenefitText = "x4 Carry Capacity (stacks to x12!) · 8.5m Wide Scoop · Rapid Toss x5",
                Cost = new ResourceCost(meat: 140, wood: 110, stone: 95),
                PrerequisiteId = CampWovenPack
            },
            new CampUpgradeDef
            {
                Id = CampGathererStash,
                DisplayName = "Titan's Hauling Rig",
                Description = "MEGA BREAKTHROUGH: Haul hundreds at once, vacuum a 14m clearing with one Scoop, and supercharge Chest storage value!",
                BenefitText = "x5 Carry Capacity (x60 total!) · 14m Mega-Scoop · Toss x12 · x2.5 Stored Yield",
                Cost = new ResourceCost(meat: 650, wood: 500, stone: 480),
                PrerequisiteId = CampHaulersHarness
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
