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
        public int MaxRank = 1;
        public ResourceCost BaseCost;
        public double CostScale = 2.0;
        public string PrerequisiteId;
        public int PrerequisiteRank = 1;

        public ResourceCost GetCostForRank(int currentRank)
        {
            if (currentRank <= 0) return BaseCost;
            double mult = Math.Pow(CostScale, currentRank);
            return new ResourceCost(
                BaseCost.Meat > 0 ? Math.Ceiling(BaseCost.Meat * mult) : 0,
                BaseCost.Wood > 0 ? Math.Ceiling(BaseCost.Wood * mult) : 0,
                BaseCost.Stone > 0 ? Math.Ceiling(BaseCost.Stone * mult) : 0
            );
        }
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
        public const string CampWeaponSmithy    = "camp_weapon_smithy";
        public const string CampArmorForge      = "camp_armor_forge";
        public const string CampJewelerBench    = "camp_jeweler_bench";
        public const string CampWovenPack       = "camp_woven_pack";
        public const string CampLootMagnet      = "camp_loot_magnet";
        public const string CampBulkDump        = "camp_bulk_dump";
        public const string CampHearthstone     = "camp_hearthstone";
        public const string CampBoarTracker     = "camp_boar_tracker";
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
                Description = "Start hauling 1 item at a time — train your arms to carry huge armloads of Boars, Meat, Wood, and Stone.",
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
                Description = "Expand your Stamina pool to push miles deep into the endless boar forest.",
                EffectFormat = "+8 Max Stamina / rank (+10% compounding after Lv 4)",
                MaxRank = 20,
                BaseCost = new ResourceCost(meat: 3, wood: 3, stone: 0),
                CostScale = 1.75
            },
            new CharacterUpgradeDef
            {
                Id = CharQuickHands,
                DisplayName = "Quick Hands",
                Description = "Trim swing recovery bit by bit until your strikes blur.",
                EffectFormat = "+6% Swing Speed / rank",
                MaxRank = 18,
                BaseCost = new ResourceCost(meat: 5, wood: 3, stone: 0),
                CostScale = 1.85
            },
            new CharacterUpgradeDef
            {
                Id = CharWideCleave,
                DisplayName = "Sweeping Cleave",
                Description = "Widen your punch arc to smash dozens of packed boars, oaks, and boulders in one blow.",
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
                Description = "Land explosive golden critical strikes.",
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
                DisplayName = "Camp Work Table",
                Description = "Build & upgrade a timber crafting workbench to craft Axes, Pickaxes, and Tiered Backpacks.",
                BenefitText = "Lv 1: Builds Work Table · Lv 2–4: Unlocks Higher-Tier Tools & Backpacks · +12% Tool Dmg per extra rank",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 4, wood: 6, stone: 6),
                CostScale = 2.6,
                PrerequisiteId = null
            },
            new CampUpgradeDef
            {
                Id = CampWeaponSmithy,
                DisplayName = "Weapon Smithy",
                Description = "Build a dedicated camp weapon rack & smithy to forge Clubs, Stormguard War Maces, and the Blade of a Thousand Boars.",
                BenefitText = "Lv 1: Builds Weapon Smithy (Boar-Club) · Lv 2–3: War Mace & Mythic Blade · +12% Weapon Dmg per extra rank",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 10, wood: 12, stone: 14),
                CostScale = 2.6,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampArmorForge,
                DisplayName = "Armor Smithy & Forge",
                Description = "Build a roaring royal-forged anvil smithy in camp to craft Helms, Chestplates, and Legplates.",
                BenefitText = "Lv 1: Builds Armor Forge · Lv 2–3: Chainmail & Lioncrest Plate · +15% Armor stats per extra rank",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 14, wood: 18, stone: 22),
                CostScale = 2.6,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampJewelerBench,
                DisplayName = "Jeweler's Bench",
                Description = "Build a master gemcutter's desk in camp to craft potent Rings and Necklaces.",
                BenefitText = "Lv 1: Builds Jeweler's Bench · Lv 2–3: Master Signets & Amulets · +15% Jewelry stats per extra rank",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 40, wood: 28, stone: 38),
                CostScale = 2.7,
                PrerequisiteId = CampArmorForge
            },
            new CampUpgradeDef
            {
                Id = CampWovenPack,
                DisplayName = "Woven Satchel & Wide Scoop",
                Description = "BREAKTHROUGH: Shatter the 1-item bottleneck! Multiply carry capacity and scoop entire piles with one [E] press.",
                BenefitText = "Lv 1: x3 Carry & 4.5m Wide Scoop · Each extra rank: +50% Carry Mult & +1.5m Scoop Radius",
                MaxRank = 8,
                BaseCost = new ResourceCost(meat: 18, wood: 22, stone: 16),
                CostScale = 2.35,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampLootMagnet,
                DisplayName = "Magnetic Satchel Charm",
                Description = "BREAKTHROUGH: Enchant your pack with a passive Auto-Collect Magnet that vacuums fallen boars, wood, and stone while you run (processor meat stays piled for manual scoop!).",
                BenefitText = "Lv 1: 6.5m Passive Auto-Collect Magnet · Each extra rank: +2.5m Magnet Radius (up to 24m!)",
                MaxRank = 8,
                BaseCost = new ResourceCost(meat: 32, wood: 30, stone: 35),
                CostScale = 2.10,
                PrerequisiteId = CampWovenPack
            },
            new CampUpgradeDef
            {
                Id = CampBulkDump,
                DisplayName = "Bulk Chute & Drop Hopper",
                Description = "BREAKTHROUGH: Enables instant DEPOSIT ALL — one [E] press dumps every carried Boar into the Processor or all Meat/Wood/Stone into the Chest!",
                BenefitText = "Unlocks 1-Click Deposit All at both Meat Processor and Storage Chest",
                MaxRank = 1,
                BaseCost = new ResourceCost(meat: 45, wood: 55, stone: 50),
                CostScale = 1.0,
                PrerequisiteId = CampWovenPack
            },
            new CampUpgradeDef
            {
                Id = CampHearthstone,
                DisplayName = "Wayfarer's Hearthstone",
                Description = "Bind your soul to the Starter Campfire! Hold/press [H] anywhere in the 2.84 km frontier (2.5s cast) to teleport straight back to camp.",
                BenefitText = "Lv 1: Unlocks [H] Camp Recall (120s CD) · Each extra rank: -10s Cooldown (down to 30s) + Full Stamina",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 22, wood: 26, stone: 28),
                CostScale = 2.15,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampBoarTracker,
                DisplayName = "Hunter's Boar-Sense Horn",
                Description = "Never hunt blindly for stray boars! Press [G] anywhere in the Frontier to fire a golden spirit wisp gliding 15m in the exact direction of the nearest remaining boar.",
                BenefitText = "Lv 1: Unlocks [G] Guiding Wisp (180s CD) · Each extra rank: -20s Cooldown (down to 20s at Lv 9!)",
                MaxRank = 9,
                BaseCost = new ResourceCost(meat: 50, wood: 40, stone: 45),
                CostScale = 2.05,
                PrerequisiteId = CampHearthstone
            },
            new CampUpgradeDef
            {
                Id = CampRoastingSpit,
                DisplayName = "Campfire Roasting Spit",
                Description = "Upgradable campfire spit for rapid stamina recovery, wider warmth aura, and richer processed meat.",
                BenefitText = "+35% Campfire Regen · +1.0m Warmth Radius · +20% Meat Yield per rank",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 24, wood: 22, stone: 18),
                CostScale = 2.0,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampBoarLure,
                DisplayName = "Golden Boar Shrine",
                Description = "Build & upgrade a gleaming stone shrine topped with a Golden Boar statue that blesses wild boars into rare Golden Boars worth 5x Meat & XP.",
                BenefitText = "Starts at 1% Golden Boar chance (Lv 1), improving +1% per rank (up to 25%!)",
                MaxRank = 25,
                BaseCost = new ResourceCost(meat: 28, wood: 24, stone: 24),
                CostScale = 1.80,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampHaulersHarness,
                DisplayName = "Hauler's Harness",
                Description = "BREAKTHROUGH: Heavy leather straps let you haul massive loads and sprint faster across cleared land.",
                BenefitText = "Lv 1: x4 Carry (stacks!) · Each extra rank: +100% Carry Mult & +6% Move Speed",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 140, wood: 110, stone: 95),
                CostScale = 2.65,
                PrerequisiteId = CampWovenPack
            },
            new CampUpgradeDef
            {
                Id = CampGathererStash,
                DisplayName = "Titan's Hauling Rig",
                Description = "MEGA BREAKTHROUGH: Haul hundreds at once, vacuum massive clearings, and multiply all stored resource yield!",
                BenefitText = "Lv 1: x5 Carry & x2.5 Yield · Each extra rank: +100% Stored Yield & +3m Scoop",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 650, wood: 500, stone: 480),
                CostScale = 2.8,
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
