using System.Collections.Generic;
using Incremental.Core;
using Unity.Scripting.LifecycleManagement;

namespace Incremental.Progression
{
    public enum GearRarity
    {
        Common,     // White
        Uncommon,   // Classic RPG Green
        Rare,       // Classic RPG Blue
        Epic,       // Classic RPG Purple
        Legendary   // Classic RPG Orange-Gold
    }

    public enum GearSlot
    {
        Weapon,
        WoodTool,
        MiningTool,
        Head,
        Chest,
        Legs,
        Backpack,
        Ring,
        Necklace
    }

    public enum CraftingStationKind
    {
        WorkTable,
        WeaponSmithy,
        ArmorForge,
        JewelerBench
    }

    public sealed class GearDef
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public string BonusSummary;
        public GearRarity Rarity = GearRarity.Common;
        public GearSlot Slot;
        public CraftingStationKind Station;
        public int RequiredStationRank = 1;
        public string PrerequisiteGearId;
        public TargetKind SpecialtyTarget;
        public bool HasSpecialtyTarget;

        public double GeneralDamageBonus;
        public double SpecialtyDamageBonus;
        public double SpecialtyYieldMultiplier = 1.0;
        public double AllYieldMultiplier = 1.0;
        public double XpMultiplier = 1.0;
        public float CritChanceBonus;
        public double CritMultBonus;
        public float MaxStaminaBonus;
        public float MoveSpeedBonus;
        public float SwingSpeedBonus;
        public int CleaveBonus;
        public int CarryFlatBonus;
        public float CarryMultiplier = 1.0f;
        public float ScoopRadiusBonus;
        public ResourceCost CraftCost;
    }

    /// <summary>
    /// Classic WoW / South Park-inspired RPG Equipment Catalog with 27 unique tiered items
    /// across Work Table (Weapons, Tools, Upgradable Backpacks), Armor Forge (Head/Chest/Legs),
    /// and Jeweler's Bench (Rings/Necklaces). Every item has a unique 3D visual / icon and upgrades cleanly!
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class GearCatalog
    {
        // Work Table Weapons & Tools (8 distinct tiered models!)
        public const string StoneAxe          = "gear_stone_axe";
        public const string IronwoodHatchet   = "gear_ironwood_hatchet";
        public const string StormwoodWaraxe   = "gear_stormwood_waraxe";
        public const string StonePickaxe      = "gear_stone_pickaxe";
        public const string SteelPickaxe      = "gear_steel_pickaxe";
        public const string BoarBoneClub      = "gear_boar_bone_club";
        public const string StormguardMace    = "gear_stormguard_mace";
        public const string BladeOfBoars      = "gear_blade_thousand_boars";

        // Work Table Upgradable Backpacks (4 visible tiered 3D packs + warp-in pickup!)
        public const string PackWoven         = "gear_pack_woven";
        public const string PackLeather       = "gear_pack_leather";
        public const string PackStormguard    = "gear_pack_stormguard";
        public const string PackTitan         = "gear_pack_titan";

        // Armor Forge (Head / Chest / Legs — all visibly appear on the unarmored hero!)
        public const string LinenHood         = "gear_linen_hood";
        public const string IronHelm          = "gear_iron_helm";
        public const string LioncrestHelm     = "gear_lioncrest_helm";
        public const string QuiltedTunic      = "gear_quilted_tunic";
        public const string ChainHauberk      = "gear_chain_hauberk";
        public const string MarshalPlate      = "gear_marshal_plate";
        public const string LeatherBreeches   = "gear_leather_breeches";
        public const string SteelGreaves      = "gear_steel_greaves";
        public const string ChampionPlates    = "gear_champion_plates";

        // Jeweler's Bench (Rings & Necklaces)
        public const string CopperBoarRing    = "gear_copper_boar_ring";
        public const string CrimsonCritRing   = "gear_crimson_crit_ring";
        public const string EmeraldHaulRing   = "gear_emerald_haul_ring";
        public const string GoldenTuskRing    = "gear_golden_tusk_ring";
        public const string HearthPendant     = "gear_hearth_pendant";
        public const string GrindAmulet       = "gear_grind_amulet";

        public static readonly GearDef[] AllGear =
        {
            // ===== WORK TABLE: BACKPACKS (Equipable, visible on back, warps pickups inside!) =====
            new GearDef
            {
                Id = PackWoven, DisplayName = "Woven Peasant Pack", Rarity = GearRarity.Common,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 1, Slot = GearSlot.Backpack,
                Description = "A sturdy hemp rucksack worn on your back. Picked-up loot warps straight inside!",
                BonusSummary = "x3 Carry · 4.5m Wide Scoop · Warp-to-Bag Pickup",
                CarryMultiplier = 3.0f, ScoopRadiusBonus = 4.5f,
                CraftCost = new ResourceCost(18, 22, 10)
            },
            new GearDef
            {
                Id = PackLeather, DisplayName = "Explorer's Leather Pack", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 2, Slot = GearSlot.Backpack,
                PrerequisiteGearId = PackWoven,
                Description = "Upgrades your Woven Peasant Pack with reinforced boar-hide leather, side pouches, and brass buckles.",
                BonusSummary = "x8 Carry · 8.0m Scoop · +8% Move Speed · +4 Base Carry",
                CarryMultiplier = 8.0f, CarryFlatBonus = 4, ScoopRadiusBonus = 8.0f, MoveSpeedBonus = 0.08f,
                CraftCost = new ResourceCost(75, 65, 45)
            },
            new GearDef
            {
                Id = PackStormguard, DisplayName = "Stormguard Campaign Pack", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 3, Slot = GearSlot.Backpack,
                PrerequisiteGearId = PackLeather,
                Description = "Upgrades your Explorer's Leather Pack into an emerald-steel warpack issued to veteran frontier scouts.",
                BonusSummary = "x20 Carry · 12.0m Scoop · +15% Speed · x1.35 Yield",
                CarryMultiplier = 20.0f, CarryFlatBonus = 10, ScoopRadiusBonus = 12.0f, MoveSpeedBonus = 0.15f, AllYieldMultiplier = 1.35,
                CraftCost = new ResourceCost(260, 200, 180)
            },
            new GearDef
            {
                Id = PackTitan, DisplayName = "Titan's Dimensional Pack", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 4, Slot = GearSlot.Backpack,
                PrerequisiteGearId = PackStormguard,
                Description = "Upgrades your Stormguard Campaign Pack into a gilded spatial pack that vacuums entire herds.",
                BonusSummary = "x50 Carry · 18.0m Scoop · +22% Speed · x2.2 Yield",
                CarryMultiplier = 50.0f, CarryFlatBonus = 20, ScoopRadiusBonus = 18.0f, MoveSpeedBonus = 0.22f, AllYieldMultiplier = 2.2,
                CraftCost = new ResourceCost(1200, 950, 950)
            },

            // ===== WORK TABLE: WEAPONS & TOOLS =====
            new GearDef
            {
                Id = StoneAxe, DisplayName = "Stone Hatchet", Rarity = GearRarity.Common,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 1,
                Slot = GearSlot.WoodTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Tree,
                Description = "A hand-lashed woodsman's axe that fells Alderwood oaks fast.",
                BonusSummary = "+12 Tree Dmg · +3 Base Dmg · x1.8 Wood Yield",
                GeneralDamageBonus = 3, SpecialtyDamageBonus = 12, SpecialtyYieldMultiplier = 1.8,
                CraftCost = new ResourceCost(0, 5, 5)
            },
            new GearDef
            {
                Id = IronwoodHatchet, DisplayName = "Ironwood Cleaver", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 2,
                Slot = GearSlot.WoodTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Tree,
                Description = "Tempered emerald-steel forest axe that clears groves in seconds.",
                BonusSummary = "+42 Tree Dmg · +10 Base Dmg · x3.2 Wood Yield",
                GeneralDamageBonus = 10, SpecialtyDamageBonus = 42, SpecialtyYieldMultiplier = 3.2,
                CraftCost = new ResourceCost(30, 55, 45)
            },
            new GearDef
            {
                Id = StormwoodWaraxe, DisplayName = "Alderwood Emerald Waraxe", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 3,
                Slot = GearSlot.WoodTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Tree,
                Description = "Twin-bladed masterwork felling axe engraved with forest runes.",
                BonusSummary = "+120 Tree Dmg · +28 Base Dmg · x6.0 Wood Yield · +1 Cleave",
                GeneralDamageBonus = 28, SpecialtyDamageBonus = 120, SpecialtyYieldMultiplier = 6.0, CleaveBonus = 1,
                CraftCost = new ResourceCost(180, 260, 220)
            },
            new GearDef
            {
                Id = StonePickaxe, DisplayName = "Rough Timber Pickaxe", Rarity = GearRarity.Common,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 1,
                Slot = GearSlot.MiningTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Stone,
                Description = "A sturdy hand-carved miner's pick built to crack forest boulders.",
                BonusSummary = "+12 Stone Dmg · +3 Base Dmg · x1.8 Stone Yield",
                GeneralDamageBonus = 3, SpecialtyDamageBonus = 12, SpecialtyYieldMultiplier = 1.8,
                CraftCost = new ResourceCost(0, 5, 6)
            },
            new GearDef
            {
                Id = SteelPickaxe, DisplayName = "Stormsteel Pickaxe", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 2,
                Slot = GearSlot.MiningTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Stone,
                Description = "Forged Stormsteel pickaxe that shatters granite into rich chunks.",
                BonusSummary = "+48 Stone Dmg · +12 Base Dmg · x3.5 Stone Yield",
                GeneralDamageBonus = 12, SpecialtyDamageBonus = 48, SpecialtyYieldMultiplier = 3.5,
                CraftCost = new ResourceCost(30, 45, 60)
            },
            // ===== WEAPON SMITHY (Boar-Slaying Weapons!) =====
            new GearDef
            {
                Id = BoarBoneClub, DisplayName = "Spiked Boar-Club", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 1,
                Slot = GearSlot.Weapon, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "A heavy spiked cudgel crafted for thinning dense boar herds.",
                BonusSummary = "+16 Boar Dmg · +4 Base Dmg · +8% Crit",
                GeneralDamageBonus = 4, SpecialtyDamageBonus = 16, CritChanceBonus = 0.08f,
                CraftCost = new ResourceCost(10, 6, 5)
            },
            new GearDef
            {
                Id = StormguardMace, DisplayName = "Stormguard War Mace", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 2,
                Slot = GearSlot.Weapon, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Flanged steel war-mace that crushes multiple boars in one thunderous arc.",
                BonusSummary = "+56 Boar Dmg · +18 Base Dmg · +12% Crit · +1 Cleave",
                GeneralDamageBonus = 18, SpecialtyDamageBonus = 56, CritChanceBonus = 0.12f, CleaveBonus = 1,
                CraftCost = new ResourceCost(75, 55, 80)
            },
            new GearDef
            {
                Id = BladeOfBoars, DisplayName = "Blade of a Thousand Boars", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 3,
                Slot = GearSlot.Weapon, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Foretold on an ancient flash drive: the mythic sword forged to end 65,340,285 boars.",
                BonusSummary = "+140 Boar Dmg · +45 Base Dmg · +18% Crit · +3 Cleave · x1.5 Yield",
                GeneralDamageBonus = 45, SpecialtyDamageBonus = 140, CritChanceBonus = 0.18f, CritMultBonus = 0.6,
                CleaveBonus = 3, AllYieldMultiplier = 1.5,
                CraftCost = new ResourceCost(260, 180, 220)
            },

            // ===== ARMOR FORGE (Visible Head / Chest / Legs armor!) =====
            new GearDef
            {
                Id = LinenHood, DisplayName = "Wayfarer's Linen Hood", Rarity = GearRarity.Common,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 1, Slot = GearSlot.Head,
                Description = "Simple stitched adventurer's cowl that keeps sun and tusks at bay.",
                BonusSummary = "+15 Max Stamina · +15% Boar XP",
                MaxStaminaBonus = 15f, XpMultiplier = 1.15,
                CraftCost = new ResourceCost(12, 16, 8)
            },
            new GearDef
            {
                Id = IronHelm, DisplayName = "Footman's Iron Helm", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 2, Slot = GearSlot.Head,
                Description = "Classic brimmed iron footman helmet hammered on the camp anvil.",
                BonusSummary = "+45 Max Stamina · +6% Crit · +30% Boar XP",
                MaxStaminaBonus = 45f, CritChanceBonus = 0.06f, XpMultiplier = 1.30,
                CraftCost = new ResourceCost(65, 45, 85)
            },
            new GearDef
            {
                Id = LioncrestHelm, DisplayName = "Lioncrest Greathelm", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 3, Slot = GearSlot.Head,
                Description = "Gilded royal crusader greathelm radiating relentless focus.",
                BonusSummary = "+120 Max Stamina · +12% Crit · +1 Cleave · +60% Boar XP",
                MaxStaminaBonus = 120f, CritChanceBonus = 0.12f, CleaveBonus = 1, XpMultiplier = 1.60,
                CraftCost = new ResourceCost(320, 220, 380)
            },
            new GearDef
            {
                Id = QuiltedTunic, DisplayName = "Quilted Leather Harness", Rarity = GearRarity.Common,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 1, Slot = GearSlot.Chest,
                Description = "Reinforced leather chest straps and shoulder pads for early hauling.",
                BonusSummary = "+20 Max Stamina · +2 Base Carry · +4 Base Dmg",
                MaxStaminaBonus = 20f, CarryFlatBonus = 2, GeneralDamageBonus = 4,
                CraftCost = new ResourceCost(16, 18, 12)
            },
            new GearDef
            {
                Id = ChainHauberk, DisplayName = "Stormguard Chain Hauberk", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 2, Slot = GearSlot.Chest,
                Description = "Steel breastplate and royal blue tabard with rounded iron pauldrons.",
                BonusSummary = "+65 Max Stamina · +5 Base Carry · +18 Base Dmg",
                MaxStaminaBonus = 65f, CarryFlatBonus = 5, GeneralDamageBonus = 18,
                CraftCost = new ResourceCost(90, 65, 115)
            },
            new GearDef
            {
                Id = MarshalPlate, DisplayName = "Grand Marshal's Breastplate", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 3, Slot = GearSlot.Chest,
                Description = "Gleaming gold-trimmed plate and towering lion pauldrons of a frontier legend.",
                BonusSummary = "+180 Max Stamina · +12 Base Carry · +60 Base Dmg · x1.4 Yield",
                MaxStaminaBonus = 180f, CarryFlatBonus = 12, GeneralDamageBonus = 60, AllYieldMultiplier = 1.4,
                CraftCost = new ResourceCost(420, 280, 480)
            },
            new GearDef
            {
                Id = LeatherBreeches, DisplayName = "Stitched Strider Guards", Rarity = GearRarity.Common,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 1, Slot = GearSlot.Legs,
                Description = "Supple leather knee guards built for leaping over dense boar herds.",
                BonusSummary = "+10% Move Speed · +12 Max Stamina",
                MoveSpeedBonus = 0.10f, MaxStaminaBonus = 12f,
                CraftCost = new ResourceCost(14, 14, 10)
            },
            new GearDef
            {
                Id = SteelGreaves, DisplayName = "Riveted Steel Greaves", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 2, Slot = GearSlot.Legs,
                Description = "Balanced steel shin and thigh plates boosting sprint & swing cadence.",
                BonusSummary = "+18% Move Speed · +12% Swing Speed · +40 Max Stamina",
                MoveSpeedBonus = 0.18f, SwingSpeedBonus = 0.12f, MaxStaminaBonus = 40f,
                CraftCost = new ResourceCost(75, 55, 95)
            },
            new GearDef
            {
                Id = ChampionPlates, DisplayName = "Champion's Warplates", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 3, Slot = GearSlot.Legs,
                Description = "Gold-crested plate leggings turning you into an unstoppable juggernaut.",
                BonusSummary = "+28% Move Speed · +22% Swing Speed · +100 Max Stamina · +2 Cleave",
                MoveSpeedBonus = 0.28f, SwingSpeedBonus = 0.22f, MaxStaminaBonus = 100f, CleaveBonus = 2,
                CraftCost = new ResourceCost(360, 240, 420)
            },

            // ===== JEWELER'S BENCH (Rings & Necklaces) =====
            new GearDef
            {
                Id = CopperBoarRing, DisplayName = "Copper Boar-Tooth Ring", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 1, Slot = GearSlot.Ring,
                Description = "A carved tusk band prized by rookie Alderwood hunters.",
                BonusSummary = "+6% Crit · +15% Resource Yield",
                CritChanceBonus = 0.06f, AllYieldMultiplier = 1.15,
                CraftCost = new ResourceCost(35, 20, 35)
            },
            new GearDef
            {
                Id = CrimsonCritRing, DisplayName = "Crimson Fury Band", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 2, Slot = GearSlot.Ring,
                Description = "Cut ruby ring pulsing with explosive critical power.",
                BonusSummary = "+12% Crit · +0.60x Crit Dmg · +14% Swing Speed",
                CritChanceBonus = 0.12f, CritMultBonus = 0.60, SwingSpeedBonus = 0.14f,
                CraftCost = new ResourceCost(120, 75, 130)
            },
            new GearDef
            {
                Id = EmeraldHaulRing, DisplayName = "Emerald Harvest Signet", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 2, Slot = GearSlot.Ring,
                Description = "Verdant forest signet that multiplies every drop and haul.",
                BonusSummary = "x1.55 Resource Yield · +6 Base Carry",
                AllYieldMultiplier = 1.55, CarryFlatBonus = 6,
                CraftCost = new ResourceCost(110, 95, 125)
            },
            new GearDef
            {
                Id = GoldenTuskRing, DisplayName = "Golden Tusk Royal Signet", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 3, Slot = GearSlot.Ring,
                Description = "Masterwork signet worn only by legends of the boar frontier.",
                BonusSummary = "x2.0 Resource Yield · +15% Crit · +35 Base Dmg · +40% Boar XP",
                AllYieldMultiplier = 2.0, CritChanceBonus = 0.15f, GeneralDamageBonus = 35, XpMultiplier = 1.40,
                CraftCost = new ResourceCost(450, 320, 460)
            },
            new GearDef
            {
                Id = HearthPendant, DisplayName = "Hearthfire Pendant", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 1, Slot = GearSlot.Necklace,
                Description = "Warm amber crystal medallion worn at the collar, linked to camp hearth.",
                BonusSummary = "+35 Max Stamina · +12% Move Speed · +25% Boar XP",
                MaxStaminaBonus = 35f, MoveSpeedBonus = 0.12f, XpMultiplier = 1.25,
                CraftCost = new ResourceCost(50, 35, 50)
            },
            new GearDef
            {
                Id = GrindAmulet, DisplayName = "Amulet of Endless Grind", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 3, Slot = GearSlot.Necklace,
                Description = "Live to Win! Radiates pure incremental momentum across every stat.",
                BonusSummary = "x2.2 Yield · x2.0 Boar XP · +20% Swing Speed · +2 Cleave · +120 Stamina",
                AllYieldMultiplier = 2.2, XpMultiplier = 2.0, SwingSpeedBonus = 0.20f, CleaveBonus = 2, MaxStaminaBonus = 120f,
                CraftCost = new ResourceCost(550, 400, 550)
            }
        };

        public static GearDef GetGear(string id)
        {
            for (int i = 0; i < AllGear.Length; i++)
                if (AllGear[i].Id == id) return AllGear[i];
            return null;
        }

        public static List<GearDef> GetGearForStation(CraftingStationKind station)
        {
            var list = new List<GearDef>(12);
            for (int i = 0; i < AllGear.Length; i++)
                if (AllGear[i].Station == station) list.Add(AllGear[i]);
            return list;
        }

        public static string GetRarityClass(GearRarity rarity) => rarity switch
        {
            GearRarity.Uncommon => "rarity-uncommon",
            GearRarity.Rare => "rarity-rare",
            GearRarity.Epic => "rarity-epic",
            GearRarity.Legendary => "rarity-legendary",
            _ => "rarity-common"
        };

        public static string GetRarityLabel(GearRarity rarity) => rarity switch
        {
            GearRarity.Uncommon => "Uncommon",
            GearRarity.Rare => "Rare",
            GearRarity.Epic => "Epic",
            GearRarity.Legendary => "Legendary",
            _ => "Common"
        };
    }
}
