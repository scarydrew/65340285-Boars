using System.Collections.Generic;
using Incremental.Core;
using Unity.Scripting.LifecycleManagement;

namespace Incremental.Progression
{
    public enum GearRarity
    {
        Common,     // Tier 1 — White
        Uncommon,   // Tier 2 — Classic RPG Green
        Rare,       // Tier 3 — Classic RPG Blue
        Epic,       // Tier 4 — Classic RPG Purple
        Legendary   // Tier 5 — Classic RPG Orange-Gold
    }

    public enum GearSlot
    {
        Weapon,
        WoodTool,
        MiningTool,
        Head,
        Shoulders,
        Chest,
        Hands,
        Legs,
        Feet,
        Backpack,
        Lantern,
        Ring,
        Necklace
    }

    public enum WeaponStyle
    {
        None,
        ClubMace,
        Sword,
        Dagger,
        Torch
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
        public WeaponStyle WeaponStyle = WeaponStyle.None;
        public CraftingStationKind Station;
        public int RequiredStationRank = 1;
        public string PrerequisiteGearId;
        public TargetKind SpecialtyTarget;
        public bool HasSpecialtyTarget;

        public double GeneralDamageBonus;
        public double SpecialtyDamageBonus;
        public double DefenseBonus;
        public double MaxHealthBonus;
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
        public float LightRadius;
        public ResourceCost CraftCost;
    }

    /// <summary>
    /// Complete 80-Item / 14-Slot Classic RPG Equipment Catalog (Monte Carlo balanced across 5,000 runs!):
    /// - Work Table (20 items): 5 Chained Backpacks + 5 Wood Axes + 5 Mining Pickaxes + 1 Frontier Torch + 4 Chained Hip Lanterns (T1..T5)
    /// - Weapon Smithy (15 weapons): 5 Clubs/Maces + 5 Swords + 5 Daggers (T1..T5)
    /// - Armor Forge (30 items): 5 Head + 5 Shoulders + 5 Chest + 5 Hands (Gloves) + 5 Legs + 5 Feet (Boots) (T1..T5)
    /// - Jeweler's Bench (15 items): 10 Rings (2 per tier: Combat & Harvest) + 5 Amulets (T1..T5)
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class GearCatalog
    {
        // ===== WORK TABLE: 5 BACKPACKS =====
        public const string PackWoven           = "gear_pack_woven";
        public const string PackLeather         = "gear_pack_leather";
        public const string PackStormguard      = "gear_pack_stormguard";
        public const string PackRuneforged      = "gear_pack_runeforged";
        public const string PackTitan           = "gear_pack_titan";

        // ===== WORK TABLE: TORCH WEAPON & 4 HIP LANTERNS =====
        public const string FrontierTorch       = "gear_frontier_torch";
        public const string LanternIron         = "gear_lantern_iron";
        public const string LanternBrass        = "gear_lantern_brass";
        public const string LanternEmberstone   = "gear_lantern_emberstone";
        public const string LanternSunforged    = "gear_lantern_sunforged";

        // ===== WORK TABLE: 5 WOOD AXES =====
        public const string StoneAxe            = "gear_stone_axe";
        public const string IronAxe             = "gear_iron_axe";
        public const string IronwoodHatchet     = "gear_ironwood_hatchet";
        public const string StormwoodWaraxe     = "gear_stormwood_waraxe";
        public const string WorldsplitterAxe    = "gear_worldsplitter_axe";

        // ===== WORK TABLE: 5 MINING PICKAXES =====
        public const string StonePickaxe        = "gear_stone_pickaxe";
        public const string IronPickaxe         = "gear_iron_pickaxe";
        public const string SteelPickaxe        = "gear_steel_pickaxe";
        public const string MithrilPickaxe      = "gear_mithril_pickaxe";
        public const string CataclysmPickaxe    = "gear_cataclysm_pickaxe";

        // ===== WEAPON SMITHY: 5 CLUBS / MACES =====
        public const string BoarBoneClub        = "gear_boar_bone_club";
        public const string IronboundCudgel     = "gear_ironbound_cudgel";
        public const string StormguardMace      = "gear_stormguard_mace";
        public const string CrusaderHammer      = "gear_crusader_hammer";
        public const string TitanMaul           = "gear_titan_maul";

        // ===== WEAPON SMITHY: 5 SWORDS =====
        public const string MilitiaSword        = "gear_militia_sword";
        public const string FootmanBroadsword   = "gear_footman_broadsword";
        public const string KnightGreatsword    = "gear_knight_greatsword";
        public const string AlderwoodRuneblade  = "gear_alderwood_runeblade";
        public const string BladeOfBoars        = "gear_blade_thousand_boars";

        // ===== WEAPON SMITHY: 5 DAGGERS =====
        public const string FlintKnife          = "gear_flint_knife";
        public const string BoartuskDirk        = "gear_boartusk_dirk";
        public const string ShadowStiletto      = "gear_shadow_stiletto";
        public const string NightbladeFang      = "gear_nightblade_fang";
        public const string EvisceratorDagger   = "gear_eviscerator_dagger";

        // ===== ARMOR FORGE: 5 HEAD =====
        public const string LinenHood           = "gear_linen_hood";
        public const string ScoutCap            = "gear_scout_cap";
        public const string IronHelm            = "gear_iron_helm";
        public const string LioncrestHelm       = "gear_lioncrest_helm";
        public const string HighlordCrown       = "gear_highlord_crown";

        // ===== ARMOR FORGE: 5 SHOULDERS =====
        public const string BurlapMantle        = "gear_burlap_mantle";
        public const string BoarhidePauldrons   = "gear_boarhide_pauldrons";
        public const string StormSpaulders      = "gear_storm_spaulders";
        public const string MarshalPauldrons    = "gear_marshal_pauldrons";
        public const string TitanMantle         = "gear_titan_mantle";

        // ===== ARMOR FORGE: 5 CHEST =====
        public const string QuiltedTunic        = "gear_quilted_tunic";
        public const string RangerJerkin        = "gear_ranger_jerkin";
        public const string ChainHauberk        = "gear_chain_hauberk";
        public const string MarshalPlate        = "gear_marshal_plate";
        public const string BoarslayerAegis     = "gear_boarslayer_aegis";

        // ===== ARMOR FORGE: 5 HANDS / GLOVES =====
        public const string HempHandwraps       = "gear_hemp_handwraps";
        public const string BoarGrips           = "gear_boar_grips";
        public const string IronGauntlets       = "gear_iron_gauntlets";
        public const string PlateCrushers       = "gear_plate_crushers";
        public const string FistsOfBoars        = "gear_fists_of_boars";

        // ===== ARMOR FORGE: 5 LEGS =====
        public const string LeatherBreeches     = "gear_leather_breeches";
        public const string HideLegguards       = "gear_hide_legguards";
        public const string SteelGreaves        = "gear_steel_greaves";
        public const string ChampionPlates      = "gear_champion_plates";
        public const string SovereignLegs       = "gear_sovereign_legs";

        // ===== ARMOR FORGE: 5 FEET / BOOTS =====
        public const string PeasantSandals      = "gear_peasant_sandals";
        public const string TrailblazerBoots    = "gear_trailblazer_boots";
        public const string IronSabatons        = "gear_iron_sabatons";
        public const string WarstriderBoots     = "gear_warstrider_boots";
        public const string WindrunnerBoots     = "gear_windrunner_boots";

        // ===== JEWELER'S BENCH: 10 RINGS (2 per Tier!) =====
        public const string CopperBoarRing      = "gear_copper_boar_ring";
        public const string WoodcutterBand      = "gear_woodcutter_band";
        public const string SilverHunterRing    = "gear_silver_hunter_ring";
        public const string QuarryGarnetRing    = "gear_quarry_garnet_ring";
        public const string CrimsonCritRing     = "gear_crimson_crit_ring";
        public const string EmeraldHaulRing     = "gear_emerald_haul_ring";
        public const string SapphireTempest     = "gear_sapphire_tempest";
        public const string SunforgedSignet     = "gear_sunforged_signet";
        public const string GoldenTuskRing      = "gear_golden_tusk_ring";
        public const string EndlessCleaveRing   = "gear_endless_cleave_ring";

        // ===== JEWELER'S BENCH: 5 AMULETS =====
        public const string BoneCharm           = "gear_bone_charm";
        public const string HearthPendant       = "gear_hearth_pendant";
        public const string ValorMedallion      = "gear_valor_medallion";
        public const string ForestHeart         = "gear_forest_heart";
        public const string GrindAmulet         = "gear_grind_amulet";

        public static readonly GearDef[] AllGear =
        {
            // =========================================================================
            // WORK TABLE: 5 TIERED BACKPACKS (Chained upgrades T1 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = PackWoven, DisplayName = "Woven Peasant Pack", Rarity = GearRarity.Common,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 1, Slot = GearSlot.Backpack,
                Description = "A sturdy hemp rucksack worn on your back. Picked-up loot warps straight inside!",
                BonusSummary = "x2.6 Carry · +2 Base Carry · 4.5m Scoop · Warp-to-Bag",
                CarryMultiplier = 2.6f, CarryFlatBonus = 2, ScoopRadiusBonus = 4.5f,
                CraftCost = new ResourceCost(8, 10, 6)
            },
            new GearDef
            {
                Id = PackLeather, DisplayName = "Explorer's Leather Pack", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 2, Slot = GearSlot.Backpack,
                PrerequisiteGearId = PackWoven,
                Description = "Upgrades your Woven Pack with reinforced bristleback hide, side pouches, and brass buckles.",
                BonusSummary = "x5.0 Carry · +4 Base Carry · 8m Scoop · +7% Speed · x1.18 Yield",
                CarryMultiplier = 5.0f, CarryFlatBonus = 4, ScoopRadiusBonus = 8.0f, MoveSpeedBonus = 0.07f, AllYieldMultiplier = 1.18,
                CraftCost = new ResourceCost(560, 480, 450)
            },
            new GearDef
            {
                Id = PackStormguard, DisplayName = "Stormguard Campaign Pack", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 3, Slot = GearSlot.Backpack,
                PrerequisiteGearId = PackLeather,
                Description = "Upgrades your Leather Pack into an emerald-steel warpack issued to veteran frontier scouts.",
                BonusSummary = "x10 Carry · +8 Base Carry · 12m Scoop · +14% Speed · x1.45 Yield",
                CarryMultiplier = 10.0f, CarryFlatBonus = 8, ScoopRadiusBonus = 12.0f, MoveSpeedBonus = 0.14f, AllYieldMultiplier = 1.45,
                CraftCost = new ResourceCost(58_000, 50_000, 48_000)
            },
            new GearDef
            {
                Id = PackRuneforged, DisplayName = "Runeforged Expedition Pack", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 4, Slot = GearSlot.Backpack,
                PrerequisiteGearId = PackStormguard,
                Description = "Arcane-stitched sapphire expedition pack enchanted to compress thousands of boar carcasses.",
                BonusSummary = "x18 Carry · +14 Base Carry · 16m Scoop · +22% Speed · x1.85 Yield",
                CarryMultiplier = 18.0f, CarryFlatBonus = 14, ScoopRadiusBonus = 16.0f, MoveSpeedBonus = 0.22f, AllYieldMultiplier = 1.85,
                CraftCost = new ResourceCost(9_500_000, 8_200_000, 7_800_000)
            },
            new GearDef
            {
                Id = PackTitan, DisplayName = "Titan's Dimensional Pack", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 5, Slot = GearSlot.Backpack,
                PrerequisiteGearId = PackRuneforged,
                Description = "Gilded spatial war-pack forged for the final purge of the Colossal Warboar frontier.",
                BonusSummary = "x32 Carry · +22 Base Carry · 22m Scoop · +30% Speed · x2.50 Yield",
                CarryMultiplier = 32.0f, CarryFlatBonus = 22, ScoopRadiusBonus = 22.0f, MoveSpeedBonus = 0.30f, AllYieldMultiplier = 2.50,
                CraftCost = new ResourceCost(950_000_000, 820_000_000, 780_000_000)
            },

            // =========================================================================
            // WORK TABLE: FRONTIER TORCH (WEAPON SLOT) & 4 CHAINED HIP LANTERNS (T2 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = FrontierTorch, DisplayName = "Frontier Torch", Rarity = GearRarity.Common,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 1,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Torch, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "A blazing pitch-wrapped torch held in your weapon hand to illuminate dark nights. Replaces your combat weapon, dealing far less damage.",
                BonusSummary = "18m Firelight · +4 Boar Dmg · +1 Base (Replaces Weapon)",
                GeneralDamageBonus = 1, SpecialtyDamageBonus = 4, LightRadius = 18.0f,
                CraftCost = new ResourceCost(2, 8, 3)
            },
            new GearDef
            {
                Id = LanternIron, DisplayName = "Iron Hip Lantern", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 2, Slot = GearSlot.Lantern,
                Description = "A rugged iron candle lantern clipped permanently to your hip so your hands stay free for weapons and tools. Illuminates a small area at night.",
                BonusSummary = "14m Hip Glow · Always-On Hands-Free Night Light",
                LightRadius = 14.0f,
                CraftCost = new ResourceCost(420, 380, 440)
            },
            new GearDef
            {
                Id = LanternBrass, DisplayName = "Brass Oil Lantern", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 3, Slot = GearSlot.Lantern,
                PrerequisiteGearId = LanternIron,
                Description = "Upgrades your hip lantern with a polished brass oil reservoir and brighter lens, casting a clear golden halo through the night forest.",
                BonusSummary = "26m Hip Glow · Always-On Hands-Free Night Light",
                LightRadius = 26.0f,
                CraftCost = new ResourceCost(48_000, 42_000, 54_000)
            },
            new GearDef
            {
                Id = LanternEmberstone, DisplayName = "Emberstone Beacon Lantern", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 4, Slot = GearSlot.Lantern,
                PrerequisiteGearId = LanternBrass,
                Description = "Upgrades your hip lantern with a blazing emberstone crystal core that lights up a broad expanse of the Frontier after dusk.",
                BonusSummary = "44m Hip Glow · Always-On Hands-Free Night Light",
                LightRadius = 44.0f,
                CraftCost = new ResourceCost(7_800_000, 6_800_000, 8_600_000)
            },
            new GearDef
            {
                Id = LanternSunforged, DisplayName = "Sunforged Solar Lantern", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 5, Slot = GearSlot.Lantern,
                PrerequisiteGearId = LanternEmberstone,
                Description = "Gilded mythic hip lantern radiating miniature sunlight — turns even the darkest Frontier night into a vast, crystal-clear hunting ground.",
                BonusSummary = "72m Solar Beacon · Always-On Hands-Free Night Light",
                LightRadius = 72.0f,
                CraftCost = new ResourceCost(820_000_000, 720_000_000, 920_000_000)
            },

            // =========================================================================
            // WORK TABLE: 5 WOOD AXES (T1 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = StoneAxe, DisplayName = "Stone Hatchet", Rarity = GearRarity.Common,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 1,
                Slot = GearSlot.WoodTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Tree,
                Description = "A hand-lashed woodsman's axe that fells Alderwood oaks cleanly.",
                BonusSummary = "+14 Tree Dmg · +2 Base Dmg · x1.6 Wood Yield",
                GeneralDamageBonus = 2, SpecialtyDamageBonus = 14, SpecialtyYieldMultiplier = 1.6,
                CraftCost = new ResourceCost(0, 4, 4)
            },
            new GearDef
            {
                Id = IronAxe, DisplayName = "Forester's Iron Axe", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 2,
                Slot = GearSlot.WoodTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Tree,
                Description = "Heavy cast-iron felling axe balanced to chop tough Tier 2 timber.",
                BonusSummary = "+190 Tree Dmg · +18 Base Dmg · x2.4 Wood Yield",
                GeneralDamageBonus = 18, SpecialtyDamageBonus = 190, SpecialtyYieldMultiplier = 2.4,
                CraftCost = new ResourceCost(340, 480, 400)
            },
            new GearDef
            {
                Id = IronwoodHatchet, DisplayName = "Ironwood Cleaver", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 3,
                Slot = GearSlot.WoodTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Tree,
                Description = "Tempered emerald-steel forest axe that clears entire groves in seconds.",
                BonusSummary = "+4.6K Tree Dmg · +340 Base Dmg · x3.8 Wood Yield",
                GeneralDamageBonus = 340, SpecialtyDamageBonus = 4_600, SpecialtyYieldMultiplier = 3.8,
                CraftCost = new ResourceCost(42_000, 60_000, 50_000)
            },
            new GearDef
            {
                Id = StormwoodWaraxe, DisplayName = "Alderwood Emerald Waraxe", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 4,
                Slot = GearSlot.WoodTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Tree,
                Description = "Twin-bladed masterwork felling axe engraved with frontier runes.",
                BonusSummary = "+115K Tree Dmg · +7.2K Base Dmg · x6.2 Wood Yield · +1 Cleave",
                GeneralDamageBonus = 7_200, SpecialtyDamageBonus = 115_000, SpecialtyYieldMultiplier = 6.2, CleaveBonus = 1,
                CraftCost = new ResourceCost(6_800_000, 9_600_000, 8_000_000)
            },
            new GearDef
            {
                Id = WorldsplitterAxe, DisplayName = "Worldsplitter Lumber-Axe", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 5,
                Slot = GearSlot.WoodTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Tree,
                Description = "Crimson-runed mythic greataxe capable of felling ancient forests in a single shockwave.",
                BonusSummary = "+2.8M Tree Dmg · +160K Base Dmg · x10.5 Wood Yield · +3 Cleave",
                GeneralDamageBonus = 160_000, SpecialtyDamageBonus = 2_800_000, SpecialtyYieldMultiplier = 10.5, CleaveBonus = 3,
                CraftCost = new ResourceCost(720_000_000, 1_050_000_000, 860_000_000)
            },

            // =========================================================================
            // WORK TABLE: 5 MINING PICKAXES (T1 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = StonePickaxe, DisplayName = "Rough Timber Pickaxe", Rarity = GearRarity.Common,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 1,
                Slot = GearSlot.MiningTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Stone,
                Description = "A sturdy hand-carved miner's pick built to crack forest boulders.",
                BonusSummary = "+14 Stone Dmg · +2 Base Dmg · x1.7 Stone Yield",
                GeneralDamageBonus = 2, SpecialtyDamageBonus = 14, SpecialtyYieldMultiplier = 1.7,
                CraftCost = new ResourceCost(0, 4, 5)
            },
            new GearDef
            {
                Id = IronPickaxe, DisplayName = "Quarryman's Iron Pickaxe", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 2,
                Slot = GearSlot.MiningTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Stone,
                Description = "Weighted iron miner's pick forged for shattering dense Tier 2 granite.",
                BonusSummary = "+190 Stone Dmg · +18 Base Dmg · x2.6 Stone Yield",
                GeneralDamageBonus = 18, SpecialtyDamageBonus = 190, SpecialtyYieldMultiplier = 2.6,
                CraftCost = new ResourceCost(340, 400, 500)
            },
            new GearDef
            {
                Id = SteelPickaxe, DisplayName = "Stormsteel Pickaxe", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 3,
                Slot = GearSlot.MiningTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Stone,
                Description = "Forged Stormsteel pickaxe that splits cliff boulders into rich veins.",
                BonusSummary = "+4.6K Stone Dmg · +340 Base Dmg · x4.2 Stone Yield",
                GeneralDamageBonus = 340, SpecialtyDamageBonus = 4_600, SpecialtyYieldMultiplier = 4.2,
                CraftCost = new ResourceCost(42_000, 50_000, 65_000)
            },
            new GearDef
            {
                Id = MithrilPickaxe, DisplayName = "Mithril-Tipped Breaker", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 4,
                Slot = GearSlot.MiningTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Stone,
                Description = "Gleaming silver-blue mithril pick that turns massive boulders to rubble.",
                BonusSummary = "+115K Stone Dmg · +7.2K Base Dmg · x6.8 Stone Yield · +1 Cleave",
                GeneralDamageBonus = 7_200, SpecialtyDamageBonus = 115_000, SpecialtyYieldMultiplier = 6.8, CleaveBonus = 1,
                CraftCost = new ResourceCost(6_800_000, 8_000_000, 10_500_000)
            },
            new GearDef
            {
                Id = CataclysmPickaxe, DisplayName = "Cataclysm Earthbreaker", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.WorkTable, RequiredStationRank = 5,
                Slot = GearSlot.MiningTool, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Stone,
                Description = "Golden seismic pickaxe infused with mountain fury — shatters entire stone outcrops.",
                BonusSummary = "+2.8M Stone Dmg · +160K Base Dmg · x11.5 Stone Yield · +3 Cleave",
                GeneralDamageBonus = 160_000, SpecialtyDamageBonus = 2_800_000, SpecialtyYieldMultiplier = 11.5, CleaveBonus = 3,
                CraftCost = new ResourceCost(720_000_000, 860_000_000, 1_150_000_000)
            },

            // =========================================================================
            // WEAPON SMITHY: 5 CLUBS / MACES (Crushing Base Damage + Huge Crit Mult)
            // =========================================================================
            new GearDef
            {
                Id = BoarBoneClub, DisplayName = "Spiked Boar-Club", Rarity = GearRarity.Common,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 1,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.ClubMace, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Heavy oak & bone cudgel built for bone-crushing impacts on wild boars.",
                BonusSummary = "+18 Boar Dmg · +4 Base · +4% Crit · +0.25x Crit Dmg",
                GeneralDamageBonus = 4, SpecialtyDamageBonus = 18, CritChanceBonus = 0.04f, CritMultBonus = 0.25,
                CraftCost = new ResourceCost(8, 7, 5)
            },
            new GearDef
            {
                Id = IronboundCudgel, DisplayName = "Ironbound Cudgel", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 2,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.ClubMace, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Iron-banded war club weighted to smash through thick Bristleback hides.",
                BonusSummary = "+310 Boar Dmg · +52 Base · +6% Crit · +0.45x Crit Dmg · +1 Cleave",
                GeneralDamageBonus = 52, SpecialtyDamageBonus = 310, CritChanceBonus = 0.06f, CritMultBonus = 0.45, CleaveBonus = 1,
                CraftCost = new ResourceCost(720, 580, 760)
            },
            new GearDef
            {
                Id = StormguardMace, DisplayName = "Stormguard War Mace", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 3,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.ClubMace, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Flanged steel war-mace that shatters Ironhide Razorbacks in thunderous arcs.",
                BonusSummary = "+7.8K Boar Dmg · +1.05K Base · +8% Crit · +0.75x Crit Dmg · +3 Cleave",
                GeneralDamageBonus = 1_050, SpecialtyDamageBonus = 7_800, CritChanceBonus = 0.08f, CritMultBonus = 0.75, CleaveBonus = 3,
                CraftCost = new ResourceCost(85_000, 68_000, 92_000)
            },
            new GearDef
            {
                Id = CrusaderHammer, DisplayName = "Crusader's Greathammer", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 4,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.ClubMace, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Towering consecrated warhammer forged to cave in Ancient Tusker skulls.",
                BonusSummary = "+195K Boar Dmg · +22K Base · +10% Crit · +1.15x Crit Dmg · +6 Cleave",
                GeneralDamageBonus = 22_000, SpecialtyDamageBonus = 195_000, CritChanceBonus = 0.10f, CritMultBonus = 1.15, CleaveBonus = 6,
                CraftCost = new ResourceCost(16_500_000, 13_200_000, 17_800_000)
            },
            new GearDef
            {
                Id = TitanMaul, DisplayName = "Colossal Titan Maul", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 5,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.ClubMace, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Seismic gilded war-maul of mythic weight — turns Colossal Warboars into craters.",
                BonusSummary = "+4.8M Boar Dmg · +480K Base · +12% Crit · +1.75x Crit Dmg · +10 Cleave · x1.5 Yield",
                GeneralDamageBonus = 480_000, SpecialtyDamageBonus = 4_800_000, CritChanceBonus = 0.12f, CritMultBonus = 1.75, CleaveBonus = 10, AllYieldMultiplier = 1.5,
                CraftCost = new ResourceCost(3_800_000_000, 2_900_000_000, 4_100_000_000)
            },

            // =========================================================================
            // WEAPON SMITHY: 5 SWORDS (Wide Cleave Arcs + Balanced Power)
            // =========================================================================
            new GearDef
            {
                Id = MilitiaSword, DisplayName = "Militia Shortsword", Rarity = GearRarity.Common,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 1,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Sword, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "A trusty town-watch blade whose sweeping arcs cleave multiple boars at once.",
                BonusSummary = "+15 Boar Dmg · +3 Base · +6% Crit · +1 Cleave",
                GeneralDamageBonus = 3, SpecialtyDamageBonus = 15, CritChanceBonus = 0.06f, CleaveBonus = 1,
                CraftCost = new ResourceCost(10, 7, 7)
            },
            new GearDef
            {
                Id = FootmanBroadsword, DisplayName = "Footman's Broadsword", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 2,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Sword, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Classic blue-hilted Stormguard infantry broadsword built for carving wide paths.",
                BonusSummary = "+255 Boar Dmg · +42 Base · +8% Crit · +2 Cleave",
                GeneralDamageBonus = 42, SpecialtyDamageBonus = 255, CritChanceBonus = 0.08f, CleaveBonus = 2,
                CraftCost = new ResourceCost(800, 640, 800)
            },
            new GearDef
            {
                Id = KnightGreatsword, DisplayName = "Knight's Bastard Sword", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 3,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Sword, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Long tempered greatsword whose sweeping steel arcs slice through packs of Razorbacks.",
                BonusSummary = "+6.4K Boar Dmg · +880 Base · +10% Crit · +5 Cleave",
                GeneralDamageBonus = 880, SpecialtyDamageBonus = 6_400, CritChanceBonus = 0.10f, CleaveBonus = 5,
                CraftCost = new ResourceCost(94_000, 75_000, 94_000)
            },
            new GearDef
            {
                Id = AlderwoodRuneblade, DisplayName = "Alderwood Runeblade", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 4,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Sword, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Emerald-etched champion claymore radiating forest energy across sweeping cleaves.",
                BonusSummary = "+160K Boar Dmg · +18.5K Base · +13% Crit · +9 Cleave · x1.2 Yield",
                GeneralDamageBonus = 18_500, SpecialtyDamageBonus = 160_000, CritChanceBonus = 0.13f, CleaveBonus = 9, AllYieldMultiplier = 1.20,
                CraftCost = new ResourceCost(18_500_000, 14_800_000, 18_500_000)
            },
            new GearDef
            {
                Id = BladeOfBoars, DisplayName = "Blade of a Thousand Boars", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 5,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Sword, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Foretold on an ancient flash drive: the mythic sword forged to end 65,340,285 boars.",
                BonusSummary = "+3.9M Boar Dmg · +400K Base · +16% Crit · +0.8x Crit · +16 Cleave · x1.6 Yield",
                GeneralDamageBonus = 400_000, SpecialtyDamageBonus = 3_900_000, CritChanceBonus = 0.16f, CritMultBonus = 0.80, CleaveBonus = 16, AllYieldMultiplier = 1.60,
                CraftCost = new ResourceCost(4_500_000_000, 3_500_000_000, 4_300_000_000)
            },

            // =========================================================================
            // WEAPON SMITHY: 5 DAGGERS (Blinding Swing Speed + High Crit!)
            // =========================================================================
            new GearDef
            {
                Id = FlintKnife, DisplayName = "Flint Skinner's Knife", Rarity = GearRarity.Common,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 1,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Dagger, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Razor-sharp hunter's dagger built for lightning-fast strikes and vital crits.",
                BonusSummary = "+12 Boar Dmg · +2 Base · +10% Crit · +0.20x Crit · +14% Swing Speed",
                GeneralDamageBonus = 2, SpecialtyDamageBonus = 12, CritChanceBonus = 0.10f, CritMultBonus = 0.20, SwingSpeedBonus = 0.14f,
                CraftCost = new ResourceCost(8, 5, 7)
            },
            new GearDef
            {
                Id = BoartuskDirk, DisplayName = "Boar-Tusk Dirk", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 2,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Dagger, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Curved ivory-hilted dirk that slips between bristled armor plates effortlessly.",
                BonusSummary = "+215 Boar Dmg · +34 Base · +14% Crit · +0.45x Crit · +24% Swing Speed",
                GeneralDamageBonus = 34, SpecialtyDamageBonus = 215, CritChanceBonus = 0.14f, CritMultBonus = 0.45, SwingSpeedBonus = 0.24f,
                CraftCost = new ResourceCost(680, 540, 720)
            },
            new GearDef
            {
                Id = ShadowStiletto, DisplayName = "Shadowhand Stiletto", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 3,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Dagger, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Slender blackened steel stiletto prized by frontier rogues for blurred flurries.",
                BonusSummary = "+5.2K Boar Dmg · +700 Base · +18% Crit · +0.8x Crit · +35% Speed · +2 Cleave",
                GeneralDamageBonus = 700, SpecialtyDamageBonus = 5_200, CritChanceBonus = 0.18f, CritMultBonus = 0.80, SwingSpeedBonus = 0.35f, CleaveBonus = 2,
                CraftCost = new ResourceCost(80_000, 64_000, 86_000)
            },
            new GearDef
            {
                Id = NightbladeFang, DisplayName = "Nightblade Viper-Fang", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 4,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Dagger, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Amethyst-edged assassin blade that triggers non-stop blinding critical strikes.",
                BonusSummary = "+130K Boar Dmg · +15K Base · +22% Crit · +1.2x Crit · +48% Speed · +4 Cleave",
                GeneralDamageBonus = 15_000, SpecialtyDamageBonus = 130_000, CritChanceBonus = 0.22f, CritMultBonus = 1.20, SwingSpeedBonus = 0.48f, CleaveBonus = 4,
                CraftCost = new ResourceCost(15_500_000, 12_400_000, 16_800_000)
            },
            new GearDef
            {
                Id = EvisceratorDagger, DisplayName = "Eviscerator Boar-Fang", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.WeaponSmithy, RequiredStationRank = 5,
                Slot = GearSlot.Weapon, WeaponStyle = WeaponStyle.Dagger, HasSpecialtyTarget = true, SpecialtyTarget = TargetKind.Boar,
                Description = "Mythic gilded twin-edge fang — delivers blinding crits faster than the eye can follow.",
                BonusSummary = "+3.2M Boar Dmg · +330K Base · +28% Crit · +1.8x Crit · +65% Speed · +7 Cleave · x1.45 Yield",
                GeneralDamageBonus = 330_000, SpecialtyDamageBonus = 3_200_000, CritChanceBonus = 0.28f, CritMultBonus = 1.80, SwingSpeedBonus = 0.65f, CleaveBonus = 7, AllYieldMultiplier = 1.45,
                CraftCost = new ResourceCost(3_400_000_000, 2_650_000_000, 3_700_000_000)
            },

            // =========================================================================
            // ARMOR FORGE: 5 HEAD (T1 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = LinenHood, DisplayName = "Wayfarer's Linen Hood", Rarity = GearRarity.Common,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 1, Slot = GearSlot.Head,
                Description = "Simple stitched adventurer's cowl that keeps forest sun and tusks at bay.",
                BonusSummary = "+8 Def · +18 HP · +14 Max Stamina · +12% Boar XP",
                DefenseBonus = 8, MaxHealthBonus = 18, MaxStaminaBonus = 14f, XpMultiplier = 1.12,
                CraftCost = new ResourceCost(14, 18, 12)
            },
            new GearDef
            {
                Id = ScoutCap, DisplayName = "Frontier Scout's Cap", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 2, Slot = GearSlot.Head,
                Description = "Boar-hide reinforced helm lined with warm fur for extended hunts.",
                BonusSummary = "+30 Def · +72 HP · +38 Stamina · +20 Base Dmg · +4% Crit · +25% XP",
                DefenseBonus = 30, MaxHealthBonus = 72, MaxStaminaBonus = 38f, GeneralDamageBonus = 20, CritChanceBonus = 0.04f, XpMultiplier = 1.25,
                CraftCost = new ResourceCost(900, 800, 900)
            },
            new GearDef
            {
                Id = IronHelm, DisplayName = "Footman's Iron Helm", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 3, Slot = GearSlot.Head,
                Description = "Classic brimmed Stormsteel footman helmet hammered on the camp anvil.",
                BonusSummary = "+120 Def · +270 HP · +85 Stamina · +380 Base Dmg · +7% Crit · +45% XP",
                DefenseBonus = 120, MaxHealthBonus = 270, MaxStaminaBonus = 85f, GeneralDamageBonus = 380, CritChanceBonus = 0.07f, XpMultiplier = 1.45,
                CraftCost = new ResourceCost(108_000, 90_000, 125_000)
            },
            new GearDef
            {
                Id = LioncrestHelm, DisplayName = "Lioncrest Greathelm", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 4, Slot = GearSlot.Head,
                Description = "Gilded royal crusader greathelm radiating relentless focus across the frontier.",
                BonusSummary = "+480 Def · +1.05K HP · +180 Stamina · +9K Base Dmg · +10% Crit · +2 Cleave",
                DefenseBonus = 480, MaxHealthBonus = 1_050, MaxStaminaBonus = 180f, GeneralDamageBonus = 9_000, CritChanceBonus = 0.10f, CleaveBonus = 2, XpMultiplier = 1.75,
                CraftCost = new ResourceCost(20_000_000, 16_000_000, 23_000_000)
            },
            new GearDef
            {
                Id = HighlordCrown, DisplayName = "Crown of the Highlord", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 5, Slot = GearSlot.Head,
                Description = "Radiant golden sovereign warhelm worn by the ultimate conqueror of 65,340,285 boars.",
                BonusSummary = "+1.95K Def · +4.1K HP · +360 Stamina · +210K Dmg · +14% Crit · +4 Cleave",
                DefenseBonus = 1_950, MaxHealthBonus = 4_100, MaxStaminaBonus = 360f, GeneralDamageBonus = 210_000, CritChanceBonus = 0.14f, CleaveBonus = 4, XpMultiplier = 2.20,
                CraftCost = new ResourceCost(2_200_000_000, 1_700_000_000, 2_500_000_000)
            },

            // =========================================================================
            // ARMOR FORGE: 5 SHOULDERS (DECOUPLED SLOT! T1 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = BurlapMantle, DisplayName = "Burlap Shoulder Mantle", Rarity = GearRarity.Common,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 1, Slot = GearSlot.Shoulders,
                Description = "Padded peasant shoulder wraps stitched for extra swinging leverage.",
                BonusSummary = "+7 Def · +16 HP · +2 Base Dmg · +10 Max Stamina",
                DefenseBonus = 7, MaxHealthBonus = 16, GeneralDamageBonus = 2, MaxStaminaBonus = 10f,
                CraftCost = new ResourceCost(13, 15, 12)
            },
            new GearDef
            {
                Id = BoarhidePauldrons, DisplayName = "Boarhide Fur Pauldrons", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 2, Slot = GearSlot.Shoulders,
                Description = "Thick pelted boar-fur mantle that visibly frames your warrior's shoulders.",
                BonusSummary = "+28 Def · +64 HP · +30 Base Dmg · +28 Stamina · +1 Cleave",
                DefenseBonus = 28, MaxHealthBonus = 64, GeneralDamageBonus = 30, MaxStaminaBonus = 28f, CleaveBonus = 1,
                CraftCost = new ResourceCost(960, 860, 960)
            },
            new GearDef
            {
                Id = StormSpaulders, DisplayName = "Stormguard Steel Spaulders", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 3, Slot = GearSlot.Shoulders,
                Description = "Riveted royal-blue iron spaulders built to power wide cleaving arcs.",
                BonusSummary = "+112 Def · +245 HP · +600 Base Dmg · +68 Stamina · +2 Cleave",
                DefenseBonus = 112, MaxHealthBonus = 245, GeneralDamageBonus = 600, MaxStaminaBonus = 68f, CleaveBonus = 2,
                CraftCost = new ResourceCost(120_000, 98_000, 140_000)
            },
            new GearDef
            {
                Id = MarshalPauldrons, DisplayName = "Grand Marshal's Pauldrons", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 4, Slot = GearSlot.Shoulders,
                Description = "Towering gilded lion-crested pauldrons forged for frontline warlords.",
                BonusSummary = "+440 Def · +960 HP · +14.5K Base Dmg · +145 Stamina · +3 Cleave",
                DefenseBonus = 440, MaxHealthBonus = 960, GeneralDamageBonus = 14_500, MaxStaminaBonus = 145f, CleaveBonus = 3,
                CraftCost = new ResourceCost(23_000_000, 18_500_000, 26_500_000)
            },
            new GearDef
            {
                Id = TitanMantle, DisplayName = "Mantle of the Boar-Titan", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 5, Slot = GearSlot.Shoulders,
                Description = "Colossal radiant shoulder plates infused with the fury of a million vanquished boars.",
                BonusSummary = "+1.80K Def · +3.8K HP · +340K Base Dmg · +290 Stamina · +6 Cleave",
                DefenseBonus = 1_800, MaxHealthBonus = 3_800, GeneralDamageBonus = 340_000, MaxStaminaBonus = 290f, CleaveBonus = 6,
                CraftCost = new ResourceCost(2_800_000_000, 2_200_000_000, 3_200_000_000)
            },

            // =========================================================================
            // ARMOR FORGE: 5 CHEST (T1 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = QuiltedTunic, DisplayName = "Quilted Leather Harness", Rarity = GearRarity.Common,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 1, Slot = GearSlot.Chest,
                Description = "Reinforced leather chest straps and belt for early hunting & hauling.",
                BonusSummary = "+14 Def · +32 HP · +18 Stamina · +2 Base Carry · +3 Base Dmg",
                DefenseBonus = 14, MaxHealthBonus = 32, MaxStaminaBonus = 18f, CarryFlatBonus = 2, GeneralDamageBonus = 3,
                CraftCost = new ResourceCost(18, 20, 14)
            },
            new GearDef
            {
                Id = RangerJerkin, DisplayName = "Outrider's Bristle Jerkin", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 2, Slot = GearSlot.Chest,
                Description = "Tough boiled boar-hide vest studded with iron clasps and extra haul hooks.",
                BonusSummary = "+56 Def · +125 HP · +48 Stamina · +4 Base Carry · +40 Base Dmg",
                DefenseBonus = 56, MaxHealthBonus = 125, MaxStaminaBonus = 48f, CarryFlatBonus = 4, GeneralDamageBonus = 40,
                CraftCost = new ResourceCost(1_250, 1_100, 1_250)
            },
            new GearDef
            {
                Id = ChainHauberk, DisplayName = "Stormguard Chain Hauberk", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 3, Slot = GearSlot.Chest,
                Description = "Steel breastplate and royal blue tabard worn by veteran frontier guards.",
                BonusSummary = "+220 Def · +480 HP · +110 Stamina · +7 Base Carry · +780 Base Dmg",
                DefenseBonus = 220, MaxHealthBonus = 480, MaxStaminaBonus = 110f, CarryFlatBonus = 7, GeneralDamageBonus = 780,
                CraftCost = new ResourceCost(150_000, 120_000, 168_000)
            },
            new GearDef
            {
                Id = MarshalPlate, DisplayName = "Grand Marshal's Breastplate", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 4, Slot = GearSlot.Chest,
                Description = "Gleaming gold-trimmed plate armor of an Alderwood frontier commander.",
                BonusSummary = "+880 Def · +1.85K HP · +240 Stamina · +12 Carry · +19K Dmg · x1.30 Yield",
                DefenseBonus = 880, MaxHealthBonus = 1_850, MaxStaminaBonus = 240f, CarryFlatBonus = 12, GeneralDamageBonus = 19_000, AllYieldMultiplier = 1.30,
                CraftCost = new ResourceCost(29_000_000, 23_000_000, 33_000_000)
            },
            new GearDef
            {
                Id = BoarslayerAegis, DisplayName = "Aegis of the Boarslayer", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 5, Slot = GearSlot.Chest,
                Description = "Mythic sovereign warplate forged in dragon-fire to withstand Colossal Warboars.",
                BonusSummary = "+3.5K Def · +7.2K HP · +480 Stamina · +20 Carry · +440K Dmg · x1.60 Yield",
                DefenseBonus = 3_500, MaxHealthBonus = 7_200, MaxStaminaBonus = 480f, CarryFlatBonus = 20, GeneralDamageBonus = 440_000, AllYieldMultiplier = 1.60,
                CraftCost = new ResourceCost(5_500_000_000, 4_300_000_000, 6_200_000_000)
            },

            // =========================================================================
            // ARMOR FORGE: 5 HANDS / GLOVES (DECOUPLED SLOT! T1 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = HempHandwraps, DisplayName = "Hemp Fighter's Handwraps", Rarity = GearRarity.Common,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 1, Slot = GearSlot.Hands,
                Description = "Tightly bound forearm wraps that protect your knuckles and speed up punches.",
                BonusSummary = "+5 Def · +12 HP · +5% Swing Speed · +2 Base Dmg",
                DefenseBonus = 5, MaxHealthBonus = 12, SwingSpeedBonus = 0.05f, GeneralDamageBonus = 2,
                CraftCost = new ResourceCost(12, 14, 11)
            },
            new GearDef
            {
                Id = BoarGrips, DisplayName = "Boar-Hide War Grips", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 2, Slot = GearSlot.Hands,
                Description = "Heavy leather bracers and fingerless gloves giving iron grip on any weapon.",
                BonusSummary = "+20 Def · +48 HP · +10% Swing Speed · +28 Base Dmg · +3% Crit",
                DefenseBonus = 20, MaxHealthBonus = 48, SwingSpeedBonus = 0.10f, GeneralDamageBonus = 28, CritChanceBonus = 0.03f,
                CraftCost = new ResourceCost(880, 780, 880)
            },
            new GearDef
            {
                Id = IronGauntlets, DisplayName = "Stormsteel Iron Gauntlets", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 3, Slot = GearSlot.Hands,
                Description = "Articulated steel gauntlets that turn every blow into a weighted hammer strike.",
                BonusSummary = "+82 Def · +180 HP · +15% Swing Speed · +540 Base Dmg · +5% Crit",
                DefenseBonus = 82, MaxHealthBonus = 180, SwingSpeedBonus = 0.15f, GeneralDamageBonus = 540, CritChanceBonus = 0.05f,
                CraftCost = new ResourceCost(105_000, 86_000, 120_000)
            },
            new GearDef
            {
                Id = PlateCrushers, DisplayName = "Marshal's Plate Crushers", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 4, Slot = GearSlot.Hands,
                Description = "Gilded battle-gauntlets with spiked knuckles for devastating critical strikes.",
                BonusSummary = "+330 Def · +720 HP · +22% Swing Speed · +13K Dmg · +8% Crit · +0.40x Crit",
                DefenseBonus = 330, MaxHealthBonus = 720, SwingSpeedBonus = 0.22f, GeneralDamageBonus = 13_000, CritChanceBonus = 0.08f, CritMultBonus = 0.40,
                CraftCost = new ResourceCost(19_500_000, 15_500_000, 22_500_000)
            },
            new GearDef
            {
                Id = FistsOfBoars, DisplayName = "Gauntlets of a Thousand Boars", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 5, Slot = GearSlot.Hands,
                Description = "Radiant runeforged gauntlets pulsing with unstoppable battle haste.",
                BonusSummary = "+1.35K Def · +2.8K HP · +30% Swing Speed · +310K Dmg · +12% Crit",
                DefenseBonus = 1_350, MaxHealthBonus = 2_800, SwingSpeedBonus = 0.30f, GeneralDamageBonus = 310_000, CritChanceBonus = 0.12f, CritMultBonus = 0.80,
                CraftCost = new ResourceCost(2_000_000_000, 1_550_000_000, 2_300_000_000)
            },

            // =========================================================================
            // ARMOR FORGE: 5 LEGS / PANTS (T1 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = LeatherBreeches, DisplayName = "Stitched Strider Breeches", Rarity = GearRarity.Common,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 1, Slot = GearSlot.Legs,
                Description = "Supple leather leggings tailored for leaping over dense wild boar herds.",
                BonusSummary = "+9 Def · +20 HP · +14 Max Stamina · +5% Move Speed",
                DefenseBonus = 9, MaxHealthBonus = 20, MaxStaminaBonus = 14f, MoveSpeedBonus = 0.05f,
                CraftCost = new ResourceCost(15, 15, 12)
            },
            new GearDef
            {
                Id = HideLegguards, DisplayName = "Bristle-Hide Legguards", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 2, Slot = GearSlot.Legs,
                Description = "Thick pelted thigh guards stitched with iron studs for relentless frontier marches.",
                BonusSummary = "+36 Def · +80 HP · +40 Stamina · +9% Move Speed · +25 Base Dmg",
                DefenseBonus = 36, MaxHealthBonus = 80, MaxStaminaBonus = 40f, MoveSpeedBonus = 0.09f, GeneralDamageBonus = 25,
                CraftCost = new ResourceCost(1_060, 940, 1_060)
            },
            new GearDef
            {
                Id = SteelGreaves, DisplayName = "Riveted Steel Greaves", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 3, Slot = GearSlot.Legs,
                Description = "Balanced Stormguard tassets and thigh plates boosting sprint & strike momentum.",
                BonusSummary = "+142 Def · +305 HP · +95 Stamina · +14% Move Speed · +480 Base Dmg",
                DefenseBonus = 142, MaxHealthBonus = 305, MaxStaminaBonus = 95f, MoveSpeedBonus = 0.14f, GeneralDamageBonus = 480,
                CraftCost = new ResourceCost(128_000, 104_000, 145_000)
            },
            new GearDef
            {
                Id = ChampionPlates, DisplayName = "Champion's Warplates", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 4, Slot = GearSlot.Legs,
                Description = "Gold-crested plate leggings turning your hero into an unstoppable juggernaut.",
                BonusSummary = "+560 Def · +1.18K HP · +200 Stamina · +20% Speed · +11.5K Dmg · +1 Cleave",
                DefenseBonus = 560, MaxHealthBonus = 1_180, MaxStaminaBonus = 200f, MoveSpeedBonus = 0.20f, GeneralDamageBonus = 11_500, CleaveBonus = 1,
                CraftCost = new ResourceCost(24_500_000, 19_500_000, 27_500_000)
            },
            new GearDef
            {
                Id = SovereignLegs, DisplayName = "Sovereign Titan Legplates", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 5, Slot = GearSlot.Legs,
                Description = "Mythic gilded war-greaves built to stride effortlessly across all 2.84 km of frontier.",
                BonusSummary = "+2.25K Def · +4.6K HP · +400 Stamina · +26% Speed · +280K Dmg · +3 Cleave",
                DefenseBonus = 2_250, MaxHealthBonus = 4_600, MaxStaminaBonus = 400f, MoveSpeedBonus = 0.26f, GeneralDamageBonus = 280_000, CleaveBonus = 3,
                CraftCost = new ResourceCost(3_100_000_000, 2_400_000_000, 3_500_000_000)
            },

            // =========================================================================
            // ARMOR FORGE: 5 FEET / BOOTS (DECOUPLED SLOT! T1 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = PeasantSandals, DisplayName = "Cobbled Leather Boots", Rarity = GearRarity.Common,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 1, Slot = GearSlot.Feet,
                Description = "Sturdy stitched peasant boots so you stop chasing boars barefoot.",
                BonusSummary = "+5 Def · +12 HP · +7% Move Speed · +8 Max Stamina",
                DefenseBonus = 5, MaxHealthBonus = 12, MoveSpeedBonus = 0.07f, MaxStaminaBonus = 8f,
                CraftCost = new ResourceCost(12, 13, 10)
            },
            new GearDef
            {
                Id = TrailblazerBoots, DisplayName = "Trailblazer Fur-Lined Boots", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 2, Slot = GearSlot.Feet,
                Description = "Thick boar-fur trimmed frontier boots engineered for heavy hauling.",
                BonusSummary = "+20 Def · +46 HP · +14% Move Speed · +25 Stamina · +2 Base Carry",
                DefenseBonus = 20, MaxHealthBonus = 46, MoveSpeedBonus = 0.14f, MaxStaminaBonus = 25f, CarryFlatBonus = 2,
                CraftCost = new ResourceCost(840, 720, 840)
            },
            new GearDef
            {
                Id = IronSabatons, DisplayName = "Stormguard Iron Sabatons", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 3, Slot = GearSlot.Feet,
                Description = "Steel-plated battle boots that stomp clean paths through thick brush.",
                BonusSummary = "+78 Def · +175 HP · +22% Move Speed · +60 Stamina · +4 Base Carry",
                DefenseBonus = 78, MaxHealthBonus = 175, MoveSpeedBonus = 0.22f, MaxStaminaBonus = 60f, CarryFlatBonus = 4,
                CraftCost = new ResourceCost(100_000, 82_000, 115_000)
            },
            new GearDef
            {
                Id = WarstriderBoots, DisplayName = "Warstrider Plated Boots", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 4, Slot = GearSlot.Feet,
                Description = "Enchanted gilded sabatons that make sprinting across miles feel weightless.",
                BonusSummary = "+310 Def · +680 HP · +30% Move Speed · +130 Stamina · +8 Base Carry",
                DefenseBonus = 310, MaxHealthBonus = 680, MoveSpeedBonus = 0.30f, MaxStaminaBonus = 130f, CarryFlatBonus = 8,
                CraftCost = new ResourceCost(18_500_000, 14_800_000, 21_200_000)
            },
            new GearDef
            {
                Id = WindrunnerBoots, DisplayName = "Boots of the Endless Frontier", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.ArmorForge, RequiredStationRank = 5, Slot = GearSlot.Feet,
                Description = "Winged mythic warboots that turn your hero into a golden blur across the plains.",
                BonusSummary = "+1.25K Def · +2.6K HP · +40% Move Speed · +260 Stamina · +14 Carry",
                DefenseBonus = 1_250, MaxHealthBonus = 2_600, MoveSpeedBonus = 0.40f, MaxStaminaBonus = 260f, CarryFlatBonus = 14,
                CraftCost = new ResourceCost(1_850_000_000, 1_450_000_000, 2_150_000_000)
            },

            // =========================================================================
            // JEWELER'S BENCH: 10 RINGS (2 per Tier across T1..T5: Combat & Harvest!)
            // =========================================================================
            new GearDef
            {
                Id = CopperBoarRing, DisplayName = "Copper Boar-Tooth Ring", Rarity = GearRarity.Common,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 1, Slot = GearSlot.Ring,
                Description = "A carved tusk combat band prized by rookie Alderwood hunters.",
                BonusSummary = "+4% Crit · +4 Base Dmg",
                CritChanceBonus = 0.04f, GeneralDamageBonus = 4,
                CraftCost = new ResourceCost(70, 56, 70)
            },
            new GearDef
            {
                Id = WoodcutterBand, DisplayName = "Woodcutter's Amber Band", Rarity = GearRarity.Common,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 1, Slot = GearSlot.Ring,
                Description = "Warm pine-amber harvest ring that enriches every haul.",
                BonusSummary = "x1.15 Resource Yield · +2 Base Carry",
                AllYieldMultiplier = 1.15, CarryFlatBonus = 2,
                CraftCost = new ResourceCost(65, 65, 62)
            },
            new GearDef
            {
                Id = SilverHunterRing, DisplayName = "Silver Hunter's Signet", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 2, Slot = GearSlot.Ring,
                Description = "Engraved silver band sharpening swing cadence and lethal precision.",
                BonusSummary = "+7% Crit · +45 Base Dmg · +8% Swing Speed",
                CritChanceBonus = 0.07f, GeneralDamageBonus = 45, SwingSpeedBonus = 0.08f,
                CraftCost = new ResourceCost(2_600, 2_100, 2_850)
            },
            new GearDef
            {
                Id = QuarryGarnetRing, DisplayName = "Quarryman's Garnet Ring", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 2, Slot = GearSlot.Ring,
                Description = "Deep crimson garnet band favored by frontier loggers and miners.",
                BonusSummary = "x1.30 Resource Yield · +4 Base Carry",
                AllYieldMultiplier = 1.30, CarryFlatBonus = 4,
                CraftCost = new ResourceCost(2_400, 2_400, 2_700)
            },
            new GearDef
            {
                Id = CrimsonCritRing, DisplayName = "Crimson Fury Band", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 3, Slot = GearSlot.Ring,
                Description = "Cut ruby ring pulsing with explosive critical fury.",
                BonusSummary = "+10% Crit · +0.55x Crit Dmg · +12% Swing Speed · +820 Base Dmg",
                CritChanceBonus = 0.10f, CritMultBonus = 0.55, SwingSpeedBonus = 0.12f, GeneralDamageBonus = 820,
                CraftCost = new ResourceCost(250_000, 205_000, 278_000)
            },
            new GearDef
            {
                Id = EmeraldHaulRing, DisplayName = "Emerald Harvest Signet", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 3, Slot = GearSlot.Ring,
                Description = "Verdant forest signet that multiplies every drop and haul.",
                BonusSummary = "x1.55 Resource Yield · +8 Base Carry",
                AllYieldMultiplier = 1.55, CarryFlatBonus = 8,
                CraftCost = new ResourceCost(228_000, 228_000, 252_000)
            },
            new GearDef
            {
                Id = SapphireTempest, DisplayName = "Sapphire Tempest Band", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 4, Slot = GearSlot.Ring,
                Description = "Storm-cut sapphire ring crackling with devastating cleave power.",
                BonusSummary = "+13% Crit · +0.90x Crit Dmg · +2 Cleave · +18K Base Dmg",
                CritChanceBonus = 0.13f, CritMultBonus = 0.90, CleaveBonus = 2, GeneralDamageBonus = 18_000,
                CraftCost = new ResourceCost(42_000_000, 34_000_000, 46_000_000)
            },
            new GearDef
            {
                Id = SunforgedSignet, DisplayName = "Sunforged Prosperity Signet", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 4, Slot = GearSlot.Ring,
                Description = "Radiant gold-amber seal multiplying yield, XP, and carrying capacity.",
                BonusSummary = "x1.95 Yield · +45% Boar XP · +14 Base Carry",
                AllYieldMultiplier = 1.95, XpMultiplier = 1.45, CarryFlatBonus = 14,
                CraftCost = new ResourceCost(38_000_000, 38_000_000, 42_000_000)
            },
            new GearDef
            {
                Id = GoldenTuskRing, DisplayName = "Golden Tusk Royal Signet", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 5, Slot = GearSlot.Ring,
                Description = "Masterwork royal ring worn only by legends of the boar frontier.",
                BonusSummary = "x2.30 Yield · +16% Crit · +360K Base Dmg · +80% Boar XP",
                AllYieldMultiplier = 2.30, CritChanceBonus = 0.16f, GeneralDamageBonus = 360_000, XpMultiplier = 1.80,
                CraftCost = new ResourceCost(7_200_000_000, 5_600_000_000, 7_600_000_000)
            },
            new GearDef
            {
                Id = EndlessCleaveRing, DisplayName = "Ring of Endless Cleaving", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 5, Slot = GearSlot.Ring,
                Description = "Mythic warband inlaid with blood-diamonds — amplifies every swing into a whirlwind.",
                BonusSummary = "+14% Crit · +1.20x Crit Dmg · +6 Cleave · +22% Speed · +390K Base Dmg",
                CritChanceBonus = 0.14f, CritMultBonus = 1.20, CleaveBonus = 6, SwingSpeedBonus = 0.22f, GeneralDamageBonus = 390_000,
                CraftCost = new ResourceCost(8_000_000_000, 6_200_000_000, 8_400_000_000)
            },

            // =========================================================================
            // JEWELER'S BENCH: 5 AMULETS (T1 -> T5)
            // =========================================================================
            new GearDef
            {
                Id = BoneCharm, DisplayName = "Carved Boar-Bone Charm", Rarity = GearRarity.Common,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 1, Slot = GearSlot.Necklace,
                Description = "Simple knotted bone talisman that bolsters early health, stamina and XP.",
                BonusSummary = "+10 Def · +30 HP · +20 Max Stamina · +15% Boar XP",
                DefenseBonus = 10, MaxHealthBonus = 30, MaxStaminaBonus = 20f, XpMultiplier = 1.15,
                CraftCost = new ResourceCost(82, 72, 82)
            },
            new GearDef
            {
                Id = HearthPendant, DisplayName = "Hearthfire Pendant", Rarity = GearRarity.Uncommon,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 2, Slot = GearSlot.Necklace,
                Description = "Warm amber crystal medallion linked to the frontier campfire.",
                BonusSummary = "+38 Def · +115 HP · +55 Stamina · +10% Speed · +35% XP · x1.18 Yield",
                DefenseBonus = 38, MaxHealthBonus = 115, MaxStaminaBonus = 55f, MoveSpeedBonus = 0.10f, XpMultiplier = 1.35, AllYieldMultiplier = 1.18,
                CraftCost = new ResourceCost(3_200, 2_600, 3_200)
            },
            new GearDef
            {
                Id = ValorMedallion, DisplayName = "Stormguard Valor Medallion", Rarity = GearRarity.Rare,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 3, Slot = GearSlot.Necklace,
                Description = "Crested sapphire-and-steel amulet awarded to veterans of the Ironhide purge.",
                BonusSummary = "+155 Def · +440 HP · +120 Stamina · +15% Speed · +60% XP · +900 Dmg",
                DefenseBonus = 155, MaxHealthBonus = 440, MaxStaminaBonus = 120f, MoveSpeedBonus = 0.15f, XpMultiplier = 1.60, GeneralDamageBonus = 900, AllYieldMultiplier = 1.42,
                CraftCost = new ResourceCost(305_000, 248_000, 305_000)
            },
            new GearDef
            {
                Id = ForestHeart, DisplayName = "Heart of Alderwood", Rarity = GearRarity.Epic,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 4, Slot = GearSlot.Necklace,
                Description = "Living emerald core pulsing with ancient woodland power across every stat.",
                BonusSummary = "+620 Def · +1.7K HP · +240 Stamina · +20% Speed · +3 Cleave · +21K Dmg",
                DefenseBonus = 620, MaxHealthBonus = 1_700, MaxStaminaBonus = 240f, MoveSpeedBonus = 0.20f, XpMultiplier = 2.00, CleaveBonus = 3, GeneralDamageBonus = 21_000, AllYieldMultiplier = 1.80,
                CraftCost = new ResourceCost(52_000_000, 42_000_000, 52_000_000)
            },
            new GearDef
            {
                Id = GrindAmulet, DisplayName = "Amulet of the Eternal Grind", Rarity = GearRarity.Legendary,
                Station = CraftingStationKind.JewelerBench, RequiredStationRank = 5, Slot = GearSlot.Necklace,
                Description = "Live to Win! The ultimate mythic pendant radiating pure incremental momentum across every stat.",
                BonusSummary = "+2.5K Def · +6.5K HP · x2.40 Yield · x2.80 XP · +25% Speed · +7 Cleave",
                DefenseBonus = 2_500, MaxHealthBonus = 6_500, AllYieldMultiplier = 2.40, XpMultiplier = 2.80, SwingSpeedBonus = 0.25f, CleaveBonus = 7, GeneralDamageBonus = 460_000, MaxStaminaBonus = 460f,
                CraftCost = new ResourceCost(14_000_000_000, 11_000_000_000, 14_000_000_000)
            }
        };

        private static Dictionary<string, GearDef> _gearById;
        private static Dictionary<CraftingStationKind, List<GearDef>> _gearByStation;

        private static void EnsureCaches()
        {
            if (_gearById != null) return;
            _gearById = new Dictionary<string, GearDef>(AllGear.Length);
            _gearByStation = new Dictionary<CraftingStationKind, List<GearDef>>(4);
            for (int i = 0; i < AllGear.Length; i++)
            {
                var g = AllGear[i];
                _gearById[g.Id] = g;
                if (!_gearByStation.TryGetValue(g.Station, out var list))
                {
                    list = new List<GearDef>(32);
                    _gearByStation[g.Station] = list;
                }
                list.Add(g);
            }
        }

        public static GearDef GetGear(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            EnsureCaches();
            return _gearById.TryGetValue(id, out var def) ? def : null;
        }

        public static List<GearDef> GetGearForStation(CraftingStationKind station)
        {
            EnsureCaches();
            return _gearByStation.TryGetValue(station, out var list) ? list : new List<GearDef>(0);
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
