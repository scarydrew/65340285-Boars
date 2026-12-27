using Incremental.Core;
using Unity.Scripting.LifecycleManagement;

namespace Incremental.Progression
{
    public enum GearSlot
    {
        Tool,
        Weapon,
        Head,
        Chest,
        Legs
    }

    public sealed class GearDef
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public string BonusSummary;
        public GearSlot Slot;
        public TargetKind SpecialtyTarget;
        public double GeneralDamageBonus;
        public double SpecialtyDamageBonus;
        public double SpecialtyYieldMultiplier;
        public float CritChanceBonus;
        public ResourceCost CraftCost;
    }

    [NoAutoStaticsCleanup]
    public static class GearCatalog
    {
        public const string StoneAxe     = "gear_stone_axe";
        public const string StonePickaxe = "gear_stone_pickaxe";
        public const string BoarBoneClub = "gear_boar_bone_club";

        public static readonly GearDef[] AllGear =
        {
            new GearDef
            {
                Id = StoneAxe,
                DisplayName = "Stone Axe",
                Description = "A forged woodsman's axe that cleaves towering pines in half the swings.",
                BonusSummary = "+12 Tree Dmg · +3 Base Dmg · x1.8 Wood Yield",
                Slot = GearSlot.Tool,
                SpecialtyTarget = TargetKind.Tree,
                GeneralDamageBonus = 3,
                SpecialtyDamageBonus = 12,
                SpecialtyYieldMultiplier = 1.8,
                CritChanceBonus = 0f,
                CraftCost = new ResourceCost(meat: 0, wood: 5, stone: 5)
            },
            new GearDef
            {
                Id = StonePickaxe,
                DisplayName = "Stone Pickaxe",
                Description = "A rough stone pick built to fracture massive boulders and expose veins.",
                BonusSummary = "+12 Stone Dmg · +3 Base Dmg · x1.8 Stone Yield",
                Slot = GearSlot.Tool,
                SpecialtyTarget = TargetKind.Stone,
                GeneralDamageBonus = 3,
                SpecialtyDamageBonus = 12,
                SpecialtyYieldMultiplier = 1.8,
                CritChanceBonus = 0f,
                CraftCost = new ResourceCost(meat: 0, wood: 5, stone: 6)
            },
            new GearDef
            {
                Id = BoarBoneClub,
                DisplayName = "Boar-Bone Club",
                Description = "A heavy tusk-studded cudgel built for mowing down dense boar herds.",
                BonusSummary = "+16 Boar Dmg · +4 Base Dmg · +8% Crit Chance",
                Slot = GearSlot.Weapon,
                SpecialtyTarget = TargetKind.Boar,
                GeneralDamageBonus = 4,
                SpecialtyDamageBonus = 16,
                SpecialtyYieldMultiplier = 1.0,
                CritChanceBonus = 0.08f,
                CraftCost = new ResourceCost(meat: 10, wood: 6, stone: 5)
            }
        };

        public static GearDef GetGear(string id)
        {
            foreach (var g in AllGear)
                if (g.Id == id) return g;
            return null;
        }
    }
}
