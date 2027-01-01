using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Incremental.Progression
{
    public enum AbilityClassId
    {
        Vanguard,   // Warrior-inspired heavy cleave & brute damage
        Shadowhand, // Rogue-inspired attack speed, crits & double-strike
        Arcanist,   // Mage-inspired AoE nova procs, recall mastery & scoop
        Lightkeeper // Paladin/Cleric-inspired stamina aura, golden boars & yield
    }

    public sealed class AbilityNodeDef
    {
        public string Id;
        public AbilityClassId Tree;
        public int Tier;             // 1..4
        public int RequiredTreePts;  // 0, 5, 10, 15 points spent in THIS class tree!
        public string DisplayName;
        public string Description;
        public string EffectPerRank;
        public int MaxRank;
    }

    /// <summary>
    /// 4-Class Tier-Gated Talent Trees (1 Ability Point per Level-Up):
    /// Players may invest in any tree, but deeper tiers (5 / 10 / 15 pts spent in that tree)
    /// unlock dramatically stronger capstones, rewarding focused class builds!
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class AbilityCatalog
    {
        // Vanguard (Warrior)
        public const string VanBrutalStrikes  = "ab_van_brutal";
        public const string VanBroadCleave    = "ab_van_cleave";
        public const string VanCrushingBlows  = "ab_van_crush";
        public const string VanThickSkinned   = "ab_van_thick";
        public const string VanWhirlwind      = "ab_van_whirlwind";
        public const string VanBoarslayer     = "ab_van_capstone";

        // Shadowhand (Rogue)
        public const string ShaSliceAndDice   = "ab_sha_slice";
        public const string ShaFleetfoot      = "ab_sha_fleet";
        public const string ShaLethality      = "ab_sha_lethal";
        public const string ShaPickpocketHaul = "ab_sha_haul";
        public const string ShaShadowFlurry   = "ab_sha_flurry";
        public const string ShaBladeMastery   = "ab_sha_capstone";

        // Arcanist (Mage)
        public const string ArcSpark          = "ab_arc_spark";
        public const string ArcBlinkMastery   = "ab_arc_blink";
        public const string ArcFrostNova      = "ab_arc_nova";
        public const string ArcIntellect      = "ab_arc_intellect";
        public const string ArcConjuredSatchel = "ab_arc_satchel";
        public const string ArcPyroblast      = "ab_arc_capstone";

        // Lightkeeper (Paladin / Cleric)
        public const string LigBlessingMight  = "ab_lig_might";
        public const string LigAuraVigor      = "ab_lig_vigor";
        public const string LigGoldenBlessing = "ab_lig_golden";
        public const string LigSwiftGrind     = "ab_lig_grind";
        public const string LigConsecrated    = "ab_lig_consecrate";
        public const string LigAscension      = "ab_lig_capstone";

        public static readonly AbilityNodeDef[] AllAbilities =
        {
            // ===== VANGUARD (WARRIOR) =====
            new AbilityNodeDef
            {
                Id = VanBrutalStrikes, Tree = AbilityClassId.Vanguard, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Brutal Strikes",
                Description = "Channel raw Stormguard footman grit into every melee blow.",
                EffectPerRank = "+16% Total Damage / rank"
            },
            new AbilityNodeDef
            {
                Id = VanBroadCleave, Tree = AbilityClassId.Vanguard, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Broad Cleave",
                Description = "Widen your melee arc to smash tightly packed boar packs.",
                EffectPerRank = "+1 Cleave Target / rank"
            },
            new AbilityNodeDef
            {
                Id = VanCrushingBlows, Tree = AbilityClassId.Vanguard, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Crushing Blows",
                Description = "Critical hits shatter bones with devastating force.",
                EffectPerRank = "+0.35x Crit Multiplier / rank"
            },
            new AbilityNodeDef
            {
                Id = VanThickSkinned, Tree = AbilityClassId.Vanguard, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Iron Stamina",
                Description = "Battle-hardened lungs let you swing far longer before resting.",
                EffectPerRank = "+20% Max Stamina / rank"
            },
            new AbilityNodeDef
            {
                Id = VanWhirlwind, Tree = AbilityClassId.Vanguard, Tier = 3, RequiredTreePts = 10, MaxRank = 5,
                DisplayName = "Whirlwind Sweep",
                Description = "Massive sweeping swings tear open whole glades of boars and timber.",
                EffectPerRank = "+3 Cleave Targets, +1.2m Reach & +7% Speed / rank"
            },
            new AbilityNodeDef
            {
                Id = VanBoarslayer, Tree = AbilityClassId.Vanguard, Tier = 4, RequiredTreePts = 15, MaxRank = 3,
                DisplayName = "Avatar of the Boarslayer",
                Description = "CAPSTONE: Unleash legendary warlord fury across the forest.",
                EffectPerRank = "x1.42 Total Damage, +16 Cleave Targets & +20% Yield / rank"
            },

            // ===== SHADOWHAND (ROGUE) =====
            new AbilityNodeDef
            {
                Id = ShaSliceAndDice, Tree = AbilityClassId.Shadowhand, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Slice & Dice",
                Description = "Accelerate your hands into a relentless flurry of strikes.",
                EffectPerRank = "+11% Swing Speed / rank"
            },
            new AbilityNodeDef
            {
                Id = ShaFleetfoot, Tree = AbilityClassId.Shadowhand, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Fleetfoot Sprint",
                Description = "Light-footed strides make hauling across the frontier effortless.",
                EffectPerRank = "+11% Move Speed / rank"
            },
            new AbilityNodeDef
            {
                Id = ShaLethality, Tree = AbilityClassId.Shadowhand, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Lethality",
                Description = "Find every boar's weak spot with surgical precision.",
                EffectPerRank = "+4% Crit Chance & +8% Base Dmg / rank"
            },
            new AbilityNodeDef
            {
                Id = ShaPickpocketHaul, Tree = AbilityClassId.Shadowhand, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Smuggler's Pockets",
                Description = "Clever strapping lets you carry significantly heavier hauls.",
                EffectPerRank = "+22% Carry Capacity / rank"
            },
            new AbilityNodeDef
            {
                Id = ShaShadowFlurry, Tree = AbilityClassId.Shadowhand, Tier = 3, RequiredTreePts = 10, MaxRank = 5,
                DisplayName = "Shadow Double-Strike",
                Description = "Each punch can instantly trigger a phantom bonus hit!",
                EffectPerRank = "+16% Double-Strike Chance / rank"
            },
            new AbilityNodeDef
            {
                Id = ShaBladeMastery, Tree = AbilityClassId.Shadowhand, Tier = 4, RequiredTreePts = 15, MaxRank = 3,
                DisplayName = "Eviscerate Mastery",
                Description = "CAPSTONE: Blinding speed and guaranteed lethal double strikes.",
                EffectPerRank = "+0.9x Crit Mult, +12% Crit & +36% Double-Strike / rank"
            },

            // ===== ARCANIST (MAGE) =====
            new AbilityNodeDef
            {
                Id = ArcSpark, Tree = AbilityClassId.Arcanist, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Arcane Scholar",
                Description = "Attune to the forest ley lines to gain rapid RPG experience.",
                EffectPerRank = "+20% Boar XP & +8% Base Dmg / rank"
            },
            new AbilityNodeDef
            {
                Id = ArcBlinkMastery, Tree = AbilityClassId.Arcanist, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Wayfarer's Blink",
                Description = "Bend space to sprint faster and recharge Camp Recall sooner.",
                EffectPerRank = "-10% Camp Recall Cooldown & +9% Move Speed / rank"
            },
            new AbilityNodeDef
            {
                Id = ArcFrostNova, Tree = AbilityClassId.Arcanist, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Arcane Nova Proc",
                Description = "Every 4th punch unleashes a shockwave blasting surrounding targets.",
                EffectPerRank = "+80% Nova AoE Damage & +1.5m Blast Radius / rank"
            },
            new AbilityNodeDef
            {
                Id = ArcIntellect, Tree = AbilityClassId.Arcanist, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Arcane Brilliance",
                Description = "Channel arcane energy to slash punch stamina drain.",
                EffectPerRank = "-14% Punch Stamina Cost & +15% Max Stamina / rank"
            },
            new AbilityNodeDef
            {
                Id = ArcConjuredSatchel, Tree = AbilityClassId.Arcanist, Tier = 3, RequiredTreePts = 10, MaxRank = 5,
                DisplayName = "Telekinetic Scoop",
                Description = "Pull distant drops into your arms and multiply gathered yield.",
                EffectPerRank = "+3.0m Scoop Radius & +18% All Yield / rank"
            },
            new AbilityNodeDef
            {
                Id = ArcPyroblast, Tree = AbilityClassId.Arcanist, Tier = 4, RequiredTreePts = 15, MaxRank = 3,
                DisplayName = "Pyroblast Overdrive",
                Description = "CAPSTONE: Every single strike erupts in fiery AoE devastation!",
                EffectPerRank = "Every punch triggers 7m AoE blast (x1.6 Dmg) & +25% Yield / rank"
            },

            // ===== LIGHTKEEPER (PALADIN / CLERIC) =====
            new AbilityNodeDef
            {
                Id = LigBlessingMight, Tree = AbilityClassId.Lightkeeper, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Blessing of Might",
                Description = "Sacred light bolsters both your blows and your harvest.",
                EffectPerRank = "+12% Damage & +10% Resource Yield / rank"
            },
            new AbilityNodeDef
            {
                Id = LigAuraVigor, Tree = AbilityClassId.Lightkeeper, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Aura of Vigor",
                Description = "Regenerate Stamina passively anywhere in the wild!",
                EffectPerRank = "+3.0 Passive Stamina/sec anywhere / rank"
            },
            new AbilityNodeDef
            {
                Id = LigGoldenBlessing, Tree = AbilityClassId.Lightkeeper, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Golden Providence",
                Description = "Bless wild herds with more Golden Boars and richer drops.",
                EffectPerRank = "+1.8% Golden Boar Chance & +20% Golden Bonus / rank"
            },
            new AbilityNodeDef
            {
                Id = LigSwiftGrind, Tree = AbilityClassId.Lightkeeper, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Hallowed Industry",
                Description = "Supercharge your camp Meat Processor with tireless grace.",
                EffectPerRank = "-15% Process Time & +2 Batch Slots / rank"
            },
            new AbilityNodeDef
            {
                Id = LigConsecrated, Tree = AbilityClassId.Lightkeeper, Tier = 3, RequiredTreePts = 10, MaxRank = 5,
                DisplayName = "Consecrated Harvest",
                Description = "Every slain boar, felled oak, and boulder overflows with bounty.",
                EffectPerRank = "x1.14 All Resource Yield & x1.22 Boar XP / rank"
            },
            new AbilityNodeDef
            {
                Id = LigAscension, Tree = AbilityClassId.Lightkeeper, Tier = 4, RequiredTreePts = 15, MaxRank = 3,
                DisplayName = "Crusader's Ascension",
                Description = "CAPSTONE: Radiant mastery over stamina, golden herds, and bounty.",
                EffectPerRank = "+18 Stamina/sec, +3% Golden Boar, x1.24 Dmg & x1.28 Yield / rank"
            }
        };

        public static string GetClassDisplayName(AbilityClassId id) => id switch
        {
            AbilityClassId.Vanguard => "Vanguard (Warrior)",
            AbilityClassId.Shadowhand => "Shadowhand (Rogue)",
            AbilityClassId.Arcanist => "Arcanist (Mage)",
            _ => "Lightkeeper (Paladin)"
        };

        public static string GetClassTagline(AbilityClassId id) => id switch
        {
            AbilityClassId.Vanguard => "Massive melee damage, wide cleaves & whirlwind sweeps.",
            AbilityClassId.Shadowhand => "Blinding speed, deadly crits & phantom double-strikes.",
            AbilityClassId.Arcanist => "Explosive AoE procs, huge scoop reach & fast Camp Recall.",
            _ => "Passive stamina regen anywhere, golden herds & massive yield."
        };

        private static Dictionary<string, AbilityNodeDef> _abilityById;
        private static Dictionary<AbilityClassId, List<AbilityNodeDef>> _abilitiesByTree;

        private static void EnsureCaches()
        {
            if (_abilityById != null) return;
            _abilityById = new Dictionary<string, AbilityNodeDef>(AllAbilities.Length);
            _abilitiesByTree = new Dictionary<AbilityClassId, List<AbilityNodeDef>>(4);
            for (int i = 0; i < AllAbilities.Length; i++)
            {
                var ab = AllAbilities[i];
                _abilityById[ab.Id] = ab;
                if (!_abilitiesByTree.TryGetValue(ab.Tree, out var list))
                {
                    list = new List<AbilityNodeDef>(6);
                    _abilitiesByTree[ab.Tree] = list;
                }
                list.Add(ab);
            }
        }

        public static AbilityNodeDef GetAbility(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            EnsureCaches();
            return _abilityById.TryGetValue(id, out var def) ? def : null;
        }

        public static List<AbilityNodeDef> GetAbilitiesForTree(AbilityClassId tree)
        {
            EnsureCaches();
            return _abilitiesByTree.TryGetValue(tree, out var list) ? list : new List<AbilityNodeDef>(0);
        }
    }
}
