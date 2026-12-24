using Incremental.Core;
using Unity.Scripting.LifecycleManagement;

namespace Incremental.Progression
{
    /// <summary>
    /// Extensible gear slot layout ready for future RPG armor, weapons, and class equipment.
    /// </summary>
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
        public int GeneralDamageBonus;
        public int SpecialtyDamageBonus;
        public int SpecialtyDropBonus;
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
                Description = "A lashed granite hatchet that cleaves pine trunks in a fraction of the swings.",
                BonusSummary = "+3 Tree Dmg · +1 Base Dmg · +1 Wood / Tree",
                Slot = GearSlot.Tool,
                SpecialtyTarget = TargetKind.Tree,
                GeneralDamageBonus = 1,
                SpecialtyDamageBonus = 3,
                SpecialtyDropBonus = 1,
                CritChanceBonus = 0f,
                CraftCost = new ResourceCost(meat: 0, wood: 4, stone: 4)
            },
            new GearDef
            {
                Id = StonePickaxe,
                DisplayName = "Stone Pickaxe",
                Description = "A weighted stone pick built to shatter granite boulders and expose fresh ore.",
                BonusSummary = "+3 Stone Dmg · +1 Base Dmg · +1 Stone / Rock",
                Slot = GearSlot.Tool,
                SpecialtyTarget = TargetKind.Stone,
                GeneralDamageBonus = 1,
                SpecialtyDamageBonus = 3,
                SpecialtyDropBonus = 1,
                CritChanceBonus = 0f,
                CraftCost = new ResourceCost(meat: 0, wood: 4, stone: 5)
            },
            new GearDef
            {
                Id = BoarBoneClub,
                DisplayName = "Boar-Bone Club",
                Description = "A heavy tusk-studded cudgel that turns boar grinding into a breeze.",
                BonusSummary = "+4 Boar Dmg · +1 Base Dmg · +10% Crit Chance",
                Slot = GearSlot.Weapon,
                SpecialtyTarget = TargetKind.Boar,
                GeneralDamageBonus = 1,
                SpecialtyDamageBonus = 4,
                SpecialtyDropBonus = 0,
                CritChanceBonus = 0.10f,
                CraftCost = new ResourceCost(meat: 6, wood: 4, stone: 3)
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
