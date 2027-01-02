using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Incremental.Progression
{
    public enum AbilityClassId
    {
        Vanguard,   // Warrior — heavy cleave, brute damage & Whirlwind ultimate
        Shadowhand, // Thief — attack speed, crits, double-strike & Fan of Knives ultimate
        Arcanist,   // Mage — massive AoE novas, telekinetic scoop & Inferno Nova ultimate
        Lightkeeper // Priest — stamina aura, golden herds, yield & Consecration ultimate
    }

    public sealed class AbilityNodeDef
    {
        public string Id;
        public AbilityClassId Tree;
        public int Tier;             // 1..5 (Tier 5 = Castable 5-Rank Class Ultimate!)
        public int RequiredTreePts;  // 0, 5, 10, 15, 18 points spent in THIS class tree!
        public string DisplayName;
        public string Description;
        public string EffectPerRank;
        public int MaxRank;
        public bool IsUltimate;
    }

    /// <summary>
    /// 4-Class Tier-Gated Talent Trees (Warrior, Thief, Mage, Priest — 1 Ability Point per Level-Up):
    /// - Tiers 1-4: Passive & proc talents (0 / 5 / 10 / 15 pts spent in tree)
    /// - Tier 5 (18 pts): Castable 5-Rank Class Ultimate ([R]) covering the full max Cleave area:
    ///     R1: 5s / 30s CD · R2: 10s / 25s CD · R3: 15s / 20s CD · R4: 20s / 10s CD · R5: 30s / 5s CD
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class AbilityCatalog
    {
        // Warrior (enum: Vanguard — preserved for save compatibility)
        public const string VanBrutalStrikes     = "ab_van_brutal";
        public const string VanBroadCleave       = "ab_van_cleave";
        public const string VanCrushingBlows     = "ab_van_crush";
        public const string VanThickSkinned      = "ab_van_thick";
        public const string VanWhirlwind         = "ab_van_whirlwind";
        public const string VanBoarslayer        = "ab_van_capstone";
        public const string UltWarriorWhirlwind  = "ab_ult_warrior_whirlwind";

        // Thief (enum: Shadowhand — preserved for save compatibility)
        public const string ShaSliceAndDice      = "ab_sha_slice";
        public const string ShaFleetfoot         = "ab_sha_fleet";
        public const string ShaLethality         = "ab_sha_lethal";
        public const string ShaPickpocketHaul    = "ab_sha_haul";
        public const string ShaShadowFlurry      = "ab_sha_flurry";
        public const string ShaBladeMastery      = "ab_sha_capstone";
        public const string UltThiefFanOfKnives  = "ab_ult_thief_fan_of_knives";

        // Mage (enum: Arcanist — preserved for save compatibility)
        public const string ArcSpark             = "ab_arc_spark";
        public const string ArcBlinkMastery      = "ab_arc_blink";
        public const string ArcFrostNova         = "ab_arc_nova";
        public const string ArcIntellect         = "ab_arc_intellect";
        public const string ArcConjuredSatchel   = "ab_arc_satchel";
        public const string ArcPyroblast         = "ab_arc_capstone";
        public const string UltMageInfernoNova   = "ab_ult_mage_inferno_nova";

        // Priest (enum: Lightkeeper — preserved for save compatibility)
        public const string LigBlessingMight     = "ab_lig_might";
        public const string LigAuraVigor         = "ab_lig_vigor";
        public const string LigGoldenBlessing    = "ab_lig_golden";
        public const string LigSwiftGrind        = "ab_lig_grind";
        public const string LigConsecrated       = "ab_lig_consecrate";
        public const string LigAscension         = "ab_lig_capstone";
        public const string UltPriestConsecration = "ab_ult_priest_consecration";

        public static readonly AbilityNodeDef[] AllAbilities =
        {
            // ===== WARRIOR =====
            new AbilityNodeDef
            {
                Id = VanBrutalStrikes, Tree = AbilityClassId.Vanguard, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Brutal Strikes",
                Description = "Channel raw warrior strength into every melee blow.",
                EffectPerRank = "+16% Total Damage / rank"
            },
            new AbilityNodeDef
            {
                Id = VanBroadCleave, Tree = AbilityClassId.Vanguard, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Sweeping Cleave",
                Description = "Widen your melee arc to smash tightly packed boar herds.",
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
                Description = "Battle-hardened endurance boosts Max Health, Defense & Stamina.",
                EffectPerRank = "+22% Max Stamina, +18% Max HP & +16% Defense / rank"
            },
            new AbilityNodeDef
            {
                Id = VanWhirlwind, Tree = AbilityClassId.Vanguard, Tier = 3, RequiredTreePts = 10, MaxRank = 5,
                DisplayName = "Titan Sweep",
                Description = "Massive sweeping strikes tear open whole glades of boars and timber.",
                EffectPerRank = "+3 Cleave Targets, +1.2m Reach & +7% Move Speed / rank"
            },
            new AbilityNodeDef
            {
                Id = VanBoarslayer, Tree = AbilityClassId.Vanguard, Tier = 4, RequiredTreePts = 15, MaxRank = 3,
                DisplayName = "Avatar of War",
                Description = "CAPSTONE: Unleash legendary warlord fury across the frontier.",
                EffectPerRank = "x1.42 Total Damage, +16 Cleave Targets & +20% Yield / rank"
            },
            new AbilityNodeDef
            {
                Id = UltWarriorWhirlwind, Tree = AbilityClassId.Vanguard, Tier = 5, RequiredTreePts = 18, MaxRank = 5, IsUltimate = true,
                DisplayName = "Whirlwind [R]",
                Description = "CASTABLE ULTIMATE: Spin a steel cyclone covering your entire max Cleave area — run through boars and auto-slay without clicking! Multi-ultimate synergy: your highest-ranked Ultimate sets [R] Duration/CD, while every rank here adds +10% Ult Damage (+0.5s bonus duration if secondary).",
                EffectPerRank = "R1–R5: 5s/30s -> 30s/5s CD · +10% Ult Damage / rank (up to +50%)"
            },

            // ===== THIEF =====
            new AbilityNodeDef
            {
                Id = ShaSliceAndDice, Tree = AbilityClassId.Shadowhand, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Quick Strikes",
                Description = "Accelerate your hands into a relentless flurry of blows.",
                EffectPerRank = "+11% Swing Speed / rank"
            },
            new AbilityNodeDef
            {
                Id = ShaFleetfoot, Tree = AbilityClassId.Shadowhand, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Fleetfoot Sprint",
                Description = "Nimble thief footwork makes sprinting and hauling effortless.",
                EffectPerRank = "+11% Move Speed / rank"
            },
            new AbilityNodeDef
            {
                Id = ShaLethality, Tree = AbilityClassId.Shadowhand, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Backstab Precision",
                Description = "Find every boar's weak spot with surgical precision.",
                EffectPerRank = "+4% Crit Chance & +8% Base Dmg / rank"
            },
            new AbilityNodeDef
            {
                Id = ShaPickpocketHaul, Tree = AbilityClassId.Shadowhand, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Pickpocket's Haul",
                Description = "Hidden straps and pouches let you carry significantly heavier hauls.",
                EffectPerRank = "+22% Carry Capacity / rank"
            },
            new AbilityNodeDef
            {
                Id = ShaShadowFlurry, Tree = AbilityClassId.Shadowhand, Tier = 3, RequiredTreePts = 10, MaxRank = 5,
                DisplayName = "Double-Strike",
                Description = "Each strike can instantly trigger a phantom follow-up hit!",
                EffectPerRank = "+16% Double-Strike Chance / rank"
            },
            new AbilityNodeDef
            {
                Id = ShaBladeMastery, Tree = AbilityClassId.Shadowhand, Tier = 4, RequiredTreePts = 15, MaxRank = 3,
                DisplayName = "Assassin's Mastery",
                Description = "CAPSTONE: Blinding speed and guaranteed lethal double strikes.",
                EffectPerRank = "+0.9x Crit Mult, +12% Crit & +36% Double-Strike / rank"
            },
            new AbilityNodeDef
            {
                Id = UltThiefFanOfKnives, Tree = AbilityClassId.Shadowhand, Tier = 5, RequiredTreePts = 18, MaxRank = 5, IsUltimate = true,
                DisplayName = "Fan of Knives [R]",
                Description = "CASTABLE ULTIMATE: Unleash a storm of throwing daggers across your max Cleave area while sprinting! Multi-ultimate synergy: your highest-ranked Ultimate sets [R] Duration/CD, while every rank here adds +6% Crit Chance & faster dagger pulses (+0.5s bonus duration if secondary).",
                EffectPerRank = "R1–R5: 5s/30s -> 30s/5s CD · +6% Crit & faster pulses / rank (up to +30% Crit)"
            },

            // ===== MAGE =====
            new AbilityNodeDef
            {
                Id = ArcSpark, Tree = AbilityClassId.Arcanist, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Arcane Scholar",
                Description = "Study the frontier ley lines to earn rapid RPG experience.",
                EffectPerRank = "+20% Boar XP & +8% Base Dmg / rank"
            },
            new AbilityNodeDef
            {
                Id = ArcBlinkMastery, Tree = AbilityClassId.Arcanist, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Blink Mastery",
                Description = "Bend space to sprint faster and recharge Camp Recall sooner.",
                EffectPerRank = "-10% Camp Recall Cooldown & +9% Move Speed / rank"
            },
            new AbilityNodeDef
            {
                Id = ArcFrostNova, Tree = AbilityClassId.Arcanist, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Frost Nova",
                Description = "Every 4th strike unleashes a shockwave blasting surrounding targets.",
                EffectPerRank = "+85% Nova AoE Damage & +2.0m Blast Radius / rank"
            },
            new AbilityNodeDef
            {
                Id = ArcIntellect, Tree = AbilityClassId.Arcanist, Tier = 2, RequiredTreePts = 5, MaxRank = 5,
                DisplayName = "Arcane Brilliance",
                Description = "Channel arcane energy to slash attack stamina drain.",
                EffectPerRank = "-14% Stamina Cost & +15% Max Stamina / rank"
            },
            new AbilityNodeDef
            {
                Id = ArcConjuredSatchel, Tree = AbilityClassId.Arcanist, Tier = 3, RequiredTreePts = 10, MaxRank = 5,
                DisplayName = "Telekinetic Pull",
                Description = "Pull distant drops straight into your pack and multiply gathered yield.",
                EffectPerRank = "+3.0m Scoop Radius & +18% All Yield / rank"
            },
            new AbilityNodeDef
            {
                Id = ArcPyroblast, Tree = AbilityClassId.Arcanist, Tier = 4, RequiredTreePts = 15, MaxRank = 3,
                DisplayName = "Pyroblast Overdrive",
                Description = "CAPSTONE: Every single strike triggers a screen-clearing fiery blast that scales massively in radius with Rank, Frost Nova & Shockwave!",
                EffectPerRank = "Massive AoE Blast (14m -> 22m -> 34m+ base) · x1.6 Dmg & +25% Yield / rank"
            },
            new AbilityNodeDef
            {
                Id = UltMageInfernoNova, Tree = AbilityClassId.Arcanist, Tier = 5, RequiredTreePts = 18, MaxRank = 5, IsUltimate = true,
                DisplayName = "Inferno Nova [R]",
                Description = "CASTABLE ULTIMATE: Engulf the battlefield in a rolling firestorm wider than your max Cleave area without clicking! Multi-ultimate synergy: your highest-ranked Ultimate sets [R] Duration/CD, while every rank here adds +8% AoE Radius (+0.5s bonus duration if secondary).",
                EffectPerRank = "R1–R5: 5s/30s -> 30s/5s CD · +8% Ult AoE Radius / rank (up to +40%)"
            },

            // ===== PRIEST =====
            new AbilityNodeDef
            {
                Id = LigBlessingMight, Tree = AbilityClassId.Lightkeeper, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Blessing of Might",
                Description = "Sacred power bolsters both your strikes and your harvest.",
                EffectPerRank = "+12% Damage & +10% Resource Yield / rank"
            },
            new AbilityNodeDef
            {
                Id = LigAuraVigor, Tree = AbilityClassId.Lightkeeper, Tier = 1, RequiredTreePts = 0, MaxRank = 5,
                DisplayName = "Aura of Vigor",
                Description = "Regenerate Stamina & Health passively anywhere across the frontier!",
                EffectPerRank = "+3.0 Passive Stamina/sec, +12% HP & +10% Defense / rank"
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
                DisplayName = "Sacred Harvest",
                Description = "Every slain boar, felled oak, and boulder overflows with bounty.",
                EffectPerRank = "x1.14 All Resource Yield & x1.22 Boar XP / rank"
            },
            new AbilityNodeDef
            {
                Id = LigAscension, Tree = AbilityClassId.Lightkeeper, Tier = 4, RequiredTreePts = 15, MaxRank = 3,
                DisplayName = "Divine Ascension",
                Description = "CAPSTONE: Radiant mastery over stamina, golden herds, and bounty.",
                EffectPerRank = "+18 Stamina/sec, +3% Golden Boar, x1.24 Dmg & x1.28 Yield / rank"
            },
            new AbilityNodeDef
            {
                Id = UltPriestConsecration, Tree = AbilityClassId.Lightkeeper, Tier = 5, RequiredTreePts = 18, MaxRank = 5, IsUltimate = true,
                DisplayName = "Consecration [R]",
                Description = "CASTABLE ULTIMATE: Radiate holy light across your max Cleave area, smiting boars automatically while restoring HP & Stamina! Multi-ultimate synergy: your highest-ranked Ultimate sets [R] Duration/CD, while every rank here scales HP & Stamina regen (+0.5s bonus duration if secondary).",
                EffectPerRank = "R1–R5: 5s/30s -> 30s/5s CD · +2% Max HP & Stamina/sec / rank (up to 10%/s)"
            }
        };

        /// <summary>
        /// Exact 5-rank cast duration & post-expiration cooldown for all 4 Class Ultimates:
        /// R1: 5s / 30s CD · R2: 10s / 25s CD · R3: 15s / 20s CD · R4: 20s / 10s CD · R5: 30s / 5s CD
        /// </summary>
        public static (float durationSec, float cooldownSec) GetUltimateDurationAndCooldown(int rank) => rank switch
        {
            1 => (5f, 30f),
            2 => (10f, 25f),
            3 => (15f, 20f),
            4 => (20f, 10f),
            >= 5 => (30f, 5f),
            _ => (0f, 0f)
        };

        public static string GetClassShortName(AbilityClassId id) => id switch
        {
            AbilityClassId.Vanguard => "Warrior",
            AbilityClassId.Shadowhand => "Thief",
            AbilityClassId.Arcanist => "Mage",
            _ => "Priest"
        };

        public static string GetClassDisplayName(AbilityClassId id) => GetClassShortName(id);

        public static string GetClassTagline(AbilityClassId id) => id switch
        {
            AbilityClassId.Vanguard => "Heavy melee damage, massive cleaves & Whirlwind ultimate.",
            AbilityClassId.Shadowhand => "Blinding speed, deadly crits, double-strikes & Fan of Knives ultimate.",
            AbilityClassId.Arcanist => "Screen-wide Pyroblast blasts, telekinetic pull & Inferno Nova ultimate.",
            _ => "Passive stamina regen, golden herds, massive yield & Consecration ultimate."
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
                    list = new List<AbilityNodeDef>(8);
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
