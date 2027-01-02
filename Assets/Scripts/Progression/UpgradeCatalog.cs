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
        public double ExpAfter4Scale = 1.13;

        public ResourceCost GetCostForRank(int currentRank)
        {
            double mult = Math.Pow(CostScale, currentRank);
            if (currentRank >= 4)
                mult *= Math.Pow(ExpAfter4Scale, currentRank - 3);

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
        /// <summary>When true, upgrading to Rank k requires the Frontier Herd to have reached Evolution Tier k (T1..T5)!</summary>
        public bool TierGatedRanks;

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
        // ===== 13 CHARACTER UPGRADES ([U] Menu) =====
        public const string CharStrongBack      = "char_strong_back";
        public const string CharIronKnuckles    = "char_iron_knuckles";
        public const string CharHeartyEndurance = "char_hearty_endurance";
        public const string CharIronVitality    = "char_iron_vitality";
        public const string CharQuickHands      = "char_quick_hands";
        public const string CharWideCleave      = "char_wide_cleave";
        public const string CharBountiful       = "char_bountiful_harvest";
        public const string CharBoarCrit        = "char_boar_crit";
        public const string CharSwiftStride     = "char_swift_stride";
        public const string CharSeasonedGrinder = "char_seasoned_grinder";
        public const string CharShockwave       = "char_shockwave";
        public const string CharBloodlust       = "char_bloodlust";
        public const string CharExecutioner     = "char_executioner";

        // Legacy v0.5.0 ID kept only for automatic save migration -> CampFastGrinder!
        public const string LegacyCharFastGrinder = "char_fast_grinder";

        // ===== 17 CAMP UPGRADES (Frontier Inn -> Settlement Upgrades) =====
        public const string CampWorkTable       = "camp_work_table";
        public const string CampWeaponSmithy    = "camp_weapon_smithy";
        public const string CampArmorForge      = "camp_armor_forge";
        public const string CampJewelerBench    = "camp_jeweler_bench";
        public const string CampWovenPack       = "camp_woven_pack";
        public const string CampFastGrinder     = "camp_fast_grinder";
        public const string CampBulkDump        = "camp_bulk_dump";
        public const string CampHearthstone     = "camp_hearthstone";
        public const string CampBoarTracker     = "camp_boar_tracker";
        public const string CampRoastingSpit    = "camp_roasting_spit";
        public const string CampBoarLure        = "camp_boar_lure";
        public const string CampLumberMill      = "camp_lumber_mill";
        public const string CampQuarryRig       = "camp_quarry_rig";
        public const string CampWarBanner       = "camp_war_banner";
        public const string CampHaulersHarness  = "camp_haulers_harness";
        public const string CampGathererStash   = "camp_gatherer_stash";
        public const string CampLootMagnet      = "camp_loot_magnet";

        public static readonly CharacterUpgradeDef[] CharacterUpgrades =
        {
            new CharacterUpgradeDef
            {
                Id = CharStrongBack,
                DisplayName = "Strong Arms",
                Description = "Train your carrying strength from 1 item at a time into heavy hauls (multiplied cleanly by Backpacks & Harnesses).",
                EffectFormat = "1 -> 3 -> 5 -> 8 -> 11 (+3/rank after Lv 4) Base Carry",
                MaxRank = 16,
                BaseCost = new ResourceCost(meat: 2, wood: 2, stone: 0),
                CostScale = 2.55, ExpAfter4Scale = 1.13
            },
            new CharacterUpgradeDef
            {
                Id = CharIronKnuckles,
                DisplayName = "Iron Knuckles",
                Description = "Steady martial conditioning that scales exponentially to shatter higher-tier Boars, Oaks, and Boulders.",
                EffectFormat = "+2 Base Dmg early, compounding x1.12/rank after Lv 3",
                MaxRank = 28,
                BaseCost = new ResourceCost(meat: 3, wood: 0, stone: 0),
                CostScale = 2.80, ExpAfter4Scale = 1.15
            },
            new CharacterUpgradeDef
            {
                Id = CharHeartyEndurance,
                DisplayName = "Hearty Endurance",
                Description = "Expand your Stamina pool to push deep across the 2.84 km Frontier without returning to camp.",
                EffectFormat = "+14 Max Stamina / rank (x1.13 compounding after Lv 4)",
                MaxRank = 22,
                BaseCost = new ResourceCost(meat: 3, wood: 3, stone: 0),
                CostScale = 2.40, ExpAfter4Scale = 1.10
            },
            new CharacterUpgradeDef
            {
                Id = CharIronVitality,
                DisplayName = "Iron Vitality",
                Description = "Harden your health pool and natural toughness against retaliating boars and Dread Sovereign siege attacks.",
                EffectFormat = "+25 Max Health & +4 Defense early (x1.22 HP compounding after Lv 4) · Faster Health Regen",
                MaxRank = 24,
                BaseCost = new ResourceCost(meat: 4, wood: 2, stone: 2),
                CostScale = 2.55, ExpAfter4Scale = 1.13
            },
            new CharacterUpgradeDef
            {
                Id = CharQuickHands,
                DisplayName = "Quick Hands",
                Description = "Sharpen your swing cadence until weapons blur through entire herds.",
                EffectFormat = "+8% Swing Speed / rank (+16%/rank after Lv 5)",
                MaxRank = 20,
                BaseCost = new ResourceCost(meat: 4, wood: 2, stone: 0),
                CostScale = 2.70, ExpAfter4Scale = 1.13
            },
            new CharacterUpgradeDef
            {
                Id = CharWideCleave,
                DisplayName = "Sweeping Cleave",
                Description = "Widen your melee strike arc to hit multiple packed boars, oaks, and boulders in one blow.",
                EffectFormat = "+1 Target Hit & +0.45m Reach / rank",
                MaxRank = 16,
                BaseCost = new ResourceCost(meat: 8, wood: 6, stone: 6),
                CostScale = 2.80, ExpAfter4Scale = 1.14
            },
            new CharacterUpgradeDef
            {
                Id = CharBountiful,
                DisplayName = "Bountiful Harvest",
                Description = "Compounding drop multiplier scaling all gathered Meat, Wood, and Stone into millions and billions.",
                EffectFormat = "x1.20 Meat, Wood & Stone Yield / rank (compounding)",
                MaxRank = 26,
                BaseCost = new ResourceCost(meat: 0, wood: 5, stone: 5),
                CostScale = 2.75, ExpAfter4Scale = 1.14
            },
            new CharacterUpgradeDef
            {
                Id = CharBoarCrit,
                DisplayName = "Hunter's Instinct",
                Description = "Land explosive golden critical strikes that crush evolved beasts.",
                EffectFormat = "+3% Crit Chance & +0.20x Crit Multiplier / rank",
                MaxRank = 18,
                BaseCost = new ResourceCost(meat: 7, wood: 0, stone: 5),
                CostScale = 2.75, ExpAfter4Scale = 1.14
            },
            new CharacterUpgradeDef
            {
                Id = CharSwiftStride,
                DisplayName = "Swift Stride",
                Description = "Sprint rapidly across cleared territory and carve wider swaths through dense herds.",
                EffectFormat = "+10% Move Speed / rank",
                MaxRank = 20,
                BaseCost = new ResourceCost(meat: 3, wood: 3, stone: 0),
                CostScale = 2.42, ExpAfter4Scale = 1.11
            },
            new CharacterUpgradeDef
            {
                Id = CharSeasonedGrinder,
                DisplayName = "Live to Win",
                Description = "Compounding XP multiplier from every wild boar cleared across the Frontier.",
                EffectFormat = "x1.22 Boar XP / rank (compounding)",
                MaxRank = 20,
                BaseCost = new ResourceCost(meat: 7, wood: 0, stone: 7),
                CostScale = 2.70, ExpAfter4Scale = 1.13
            },
            new CharacterUpgradeDef
            {
                Id = CharShockwave,
                DisplayName = "Earthshaker Shockwave",
                Description = "NEW INCREMENTAL BREAKTHROUGH: Every swing unleashes a roaring ground tremor that obliterates massive screens of boars, trees, and rocks!",
                EffectFormat = "+1.55m Shockwave Reach & exponential AoE Targets / rank",
                MaxRank = 18,
                BaseCost = new ResourceCost(meat: 48, wood: 42, stone: 45),
                CostScale = 3.05, ExpAfter4Scale = 1.17
            },
            new CharacterUpgradeDef
            {
                Id = CharBloodlust,
                DisplayName = "Boar-Slayer's Frenzy",
                Description = "NEW MOMENTUM UPGRADE: Slaying boars fuels a relentless battle frenzy boosting Damage, Swing Speed, and Sprint Speed!",
                EffectFormat = "+12% Damage · +14% Swing Speed · +12% Move Speed / rank",
                MaxRank = 15,
                BaseCost = new ResourceCost(meat: 45, wood: 38, stone: 42),
                CostScale = 3.10, ExpAfter4Scale = 1.16
            },
            new CharacterUpgradeDef
            {
                Id = CharExecutioner,
                DisplayName = "Overkill Cascade",
                Description = "NEW CHAIN-CLEAR UPGRADE: Excess damage from a killing blow splashes directly onto neighboring boars in a domino chain reaction!",
                EffectFormat = "22% (+6%/rank) Overkill Damage Splash onto nearby targets",
                MaxRank = 14,
                BaseCost = new ResourceCost(meat: 75, wood: 65, stone: 70),
                CostScale = 3.15, ExpAfter4Scale = 1.16
            }
        };

        public static readonly CampUpgradeDef[] CampUpgrades =
        {
            new CampUpgradeDef
            {
                Id = CampWorkTable,
                DisplayName = "Camp Work Table",
                Description = "Build & tier up your timber workbench (Lv 1–5 unlock with Herd Evolution Tiers 1–5) to craft Axes, Pickaxes, Backpacks, a Frontier Torch & 4 Hip Lanterns!",
                BenefitText = "Lv 1–5 (Tier-Gated): Unlocks T1–T5 Axes, Pickaxes, Backpacks, Torch & Hip Lanterns · +12% Tool/Pack stats per extra rank",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 3, wood: 4, stone: 4),
                CostScale = 65.0,
                PrerequisiteId = null,
                TierGatedRanks = true
            },
            new CampUpgradeDef
            {
                Id = CampWeaponSmithy,
                DisplayName = "Weapon Smithy",
                Description = "Build & tier up the camp forge (Lv 1–5 unlock with Herd Tiers 1–5) to craft 15 Weapons across Clubs/Maces, Swords & Daggers!",
                BenefitText = "Lv 1–5 (Tier-Gated): Unlocks T1–T5 Maces, Swords & Daggers · +12% Weapon stats per extra rank",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 8, wood: 10, stone: 12),
                CostScale = 62.0,
                PrerequisiteId = CampWorkTable,
                TierGatedRanks = true
            },
            new CampUpgradeDef
            {
                Id = CampArmorForge,
                DisplayName = "Armor Smithy & Forge",
                Description = "Build & tier up the royal anvil (Lv 1–5 unlock with Herd Tiers 1–5) to craft 30 Armor pieces across Head, Shoulders, Chest, Hands, Legs & Feet!",
                BenefitText = "Lv 1–5 (Tier-Gated): Unlocks T1–T5 Full 6-Slot Armor Sets · +14% Armor stats per extra rank",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 14, wood: 16, stone: 18),
                CostScale = 62.0,
                PrerequisiteId = CampWorkTable,
                TierGatedRanks = true
            },
            new CampUpgradeDef
            {
                Id = CampJewelerBench,
                DisplayName = "Jeweler's Bench",
                Description = "Build & tier up the gemcutter's atelier (Lv 1–5 unlock with Herd Tiers 1–5) to craft 10 Rings & 5 Amulets!",
                BenefitText = "Lv 1–5 (Tier-Gated): Unlocks T1–T5 Combat/Harvest Rings & Amulets · +14% Jewelry stats per extra rank",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 52, wood: 45, stone: 52),
                CostScale = 60.0,
                PrerequisiteId = CampArmorForge,
                TierGatedRanks = true
            },
            new CampUpgradeDef
            {
                Id = CampWovenPack,
                DisplayName = "Wide Scoop & Harvest Net",
                Description = "BREAKTHROUGH: Scoop entire piles of fallen boars, meat, wood, and stone with a single [E] press! (Dedicated to Scoop Range — bag space scales via Backpacks & Strong Arms.)",
                BenefitText = "Lv 1: 4.5m Wide Scoop · Each extra rank: +1.6m Wide Scoop Radius (up to 15.7m!)",
                MaxRank = 8,
                BaseCost = new ResourceCost(meat: 8, wood: 10, stone: 8),
                CostScale = 5.60,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampFastGrinder,
                DisplayName = "Turbo Grinder & Batch Hopper",
                Description = "Upgrade your settlement Meat Processor with heavy iron gears to grind huge batches of boars rapidly!",
                BenefitText = "-15% Process Time / rank · +Batch Size every 2 ranks (massive throughput after Lv 4!)",
                MaxRank = 12,
                BaseCost = new ResourceCost(meat: 6, wood: 5, stone: 6),
                CostScale = 4.10,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampBulkDump,
                DisplayName = "Bulk Chute & Drop Hopper",
                Description = "BREAKTHROUGH: Enables instant DEPOSIT ALL — one [E] press dumps every carried Boar into the Processor or all Meat/Wood/Stone into the Chest!",
                BenefitText = "Unlocks 1-Click Deposit All at both Meat Processor and Storage Chest",
                MaxRank = 1,
                BaseCost = new ResourceCost(meat: 20, wood: 24, stone: 22),
                CostScale = 1.0,
                PrerequisiteId = CampWovenPack
            },
            new CampUpgradeDef
            {
                Id = CampHearthstone,
                DisplayName = "Wayfarer's Hearthstone",
                Description = "Bind your soul to the Starter Campfire! Press [H] anywhere in the 2.84 km Frontier (2.5s cast) to teleport straight back to camp.",
                BenefitText = "Lv 1: Unlocks [H] Camp Recall (120s CD) · Each extra rank: -10s Cooldown (down to 30s) + Full Stamina",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 15, wood: 16, stone: 18),
                CostScale = 4.00,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampBoarTracker,
                DisplayName = "Hunter's Boar-Sense Horn",
                Description = "Never hunt blindly for stray boars! Press [G] anywhere in the Frontier to fire a golden spirit wisp gliding 15m toward the nearest remaining boar.",
                BenefitText = "Lv 1: Unlocks [G] Guiding Wisp (180s CD) · Each extra rank: -20s Cooldown (down to 20s at Lv 9!)",
                MaxRank = 9,
                BaseCost = new ResourceCost(meat: 55, wood: 48, stone: 52),
                CostScale = 4.20,
                PrerequisiteId = CampHearthstone
            },
            new CampUpgradeDef
            {
                Id = CampRoastingSpit,
                DisplayName = "Campfire Roasting Spit",
                Description = "Upgradable campfire spit for rapid stamina recovery, wider warmth aura, richer processed meat, and bonus XP.",
                BenefitText = "+35% Campfire Regen · +1.0m Warmth · +12% Meat Yield · +10% Boar XP / rank",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 14, wood: 12, stone: 11),
                CostScale = 4.70,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampBoarLure,
                DisplayName = "Golden Boar Shrine",
                Description = "Build & upgrade a gleaming stone shrine topped with a Golden Boar statue that blesses wild boars into rare Golden Boars worth 5x Meat & XP.",
                BenefitText = "+1% Golden Boar chance per rank (up to 15% from Shrine, stacking with Lightkeeper!)",
                MaxRank = 15,
                BaseCost = new ResourceCost(meat: 42, wood: 38, stone: 38),
                CostScale = 3.55,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampLumberMill,
                DisplayName = "Frontier Sawmill",
                Description = "NEW SETTLEMENT UPGRADE: Build timber milling rigs that multiply felled Wood yield and bless ancient oaks into gleaming Golden Oaks (5x Wood)!",
                BenefitText = "x1.10 Wood Yield (compounding) & +1.2% Golden Oak chance per rank",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 28, wood: 22, stone: 25),
                CostScale = 4.70,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampQuarryRig,
                DisplayName = "Stormguard Quarry Derrick",
                Description = "NEW SETTLEMENT UPGRADE: Erect stonecutter winches that multiply mined Stone yield and expose rich Golden Ore Veins (5x Stone)!",
                BenefitText = "x1.11 Stone Yield (compounding) & +1.2% Golden Boulder chance per rank",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 28, wood: 25, stone: 22),
                CostScale = 4.70,
                PrerequisiteId = CampWorkTable
            },
            new CampUpgradeDef
            {
                Id = CampWarBanner,
                DisplayName = "Frontier War Banner",
                Description = "NEW SETTLEMENT UPGRADE: Hoist gilded Stormguard war standards over your settlement, empowering your hero across the entire Frontier!",
                BenefitText = "x1.10 Total Damage & x1.14 Boar XP per rank (compounding!)",
                MaxRank = 10,
                BaseCost = new ResourceCost(meat: 110, wood: 92, stone: 105),
                CostScale = 5.60,
                PrerequisiteId = CampWeaponSmithy
            },
            new CampUpgradeDef
            {
                Id = CampHaulersHarness,
                DisplayName = "Hauler's Harness",
                Description = "BREAKTHROUGH: Heavy iron-riveted leather straps boost your total carry capacity, scoop reach, and sprint pace!",
                BenefitText = "Lv 1: x1.30 Carry & 9m Scoop · Each extra rank: +30% Carry Mult, +1.5m Scoop & +10% Move Speed",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 320, wood: 280, stone: 260),
                CostScale = 17.0,
                PrerequisiteId = CampWovenPack,
                PrerequisiteRank = 2
            },
            new CampUpgradeDef
            {
                Id = CampGathererStash,
                DisplayName = "Grand Quartermaster Vault",
                Description = "LATE-GAME BREAKTHROUGH: Expand settlement logistics to multiply ALL resource yield, carry capacity, and scoop reach!",
                BenefitText = "Lv 1: x1.65 All Yield, x1.30 Carry & 15m Scoop · Each extra rank: +55% Yield, +30% Carry & +3m Scoop",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 80_000, wood: 70_000, stone: 70_000),
                CostScale = 24.0,
                PrerequisiteId = CampHaulersHarness,
                PrerequisiteRank = 2
            },
            new CampUpgradeDef
            {
                Id = CampLootMagnet,
                DisplayName = "Magnetic Satchel Charm",
                Description = "TIER 3+ LATE-GAME BREAKTHROUGH: Enchant your backpack with a passive warp magnet that pulls fallen boars, wood, and stone straight inside as you charge (processor meat stays piled for manual scoop!).",
                BenefitText = "Requires Work Table Lv 3 · Lv 1: 8m Auto-Magnet · +5m per rank (5 Ranks -> 28m!)",
                MaxRank = 5,
                BaseCost = new ResourceCost(meat: 280_000, wood: 240_000, stone: 260_000),
                CostScale = 18.0,
                PrerequisiteId = CampWorkTable,
                PrerequisiteRank = 3
            }
        };

        private static System.Collections.Generic.Dictionary<string, CharacterUpgradeDef> _charById;
        private static System.Collections.Generic.Dictionary<string, CampUpgradeDef> _campById;

        public static CharacterUpgradeDef GetCharacterUpgrade(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_charById == null)
            {
                _charById = new System.Collections.Generic.Dictionary<string, CharacterUpgradeDef>(CharacterUpgrades.Length);
                for (int i = 0; i < CharacterUpgrades.Length; i++)
                    _charById[CharacterUpgrades[i].Id] = CharacterUpgrades[i];
            }
            return _charById.TryGetValue(id, out var def) ? def : null;
        }

        public static CampUpgradeDef GetCampUpgrade(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_campById == null)
            {
                _campById = new System.Collections.Generic.Dictionary<string, CampUpgradeDef>(CampUpgrades.Length);
                for (int i = 0; i < CampUpgrades.Length; i++)
                    _campById[CampUpgrades[i].Id] = CampUpgrades[i];
            }
            return _campById.TryGetValue(id, out var def) ? def : null;
        }
    }
}
