using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Progression
{
    public struct BoarEvolutionTier
    {
        public int TierIndex;               // 1..5
        public string DisplayName;
        public long StartPhysicalExclusive; // Previous tier physical max
        public long EndPhysicalInclusive;   // This tier physical max
        public long StartCreditExclusive;   // Weighted credit at start of tier
        public long EndCreditInclusive;     // Weighted credit at end of tier
        public long CreditPerKill;
        public double BaseHp;
        public double TreeHp;
        public double RockHp;
        public double AttackDamage;
        public double XpMultiplier;
        public double MeatYieldMultiplier;
        public double WoodStoneYieldMultiplier;
        public float VisualScale;
        public Color Tint;
        public bool HasTint;
        public Color EmissionColor;
        public Color SpecularColor;
        public float Smoothness;
    }

    /// <summary>
    /// v0.7.0 5-Tier Automatic Herd Evolution with dramatic size scaling & tier-by-tier reshading:
    /// - Tier 1 (1 -> 1,000):           Wild Boar          (1x)   - 0.68x compact woodland boar
    /// - Tier 2 (1,001 -> 20,800):      Bristleback Boar   (5x)   - 0.94x russet-copper bruiser
    /// - Tier 3 (20,801 -> 215,800):    Ironhide Razorback (20x)  - 1.24x gunmetal-frost armored beast
    /// - Tier 4 (215,801 -> 564,200):   Ancient Tusker     (50x)  - 1.58x molten obsidian-crimson titan
    /// - Tier 5 (564,201 -> 1,000,000): Colossal Warboar   (100x) - 2.00x mythic void-amethyst apex warboar
    ///
    /// Clearing all 1,000,000 regular boars lands EVERY playthrough on exact 65,000,000 boars slain,
    /// triggering the building-sized Final Boss Boar ("The Dread Sovereign", worth 340,285 boars) -> 65,340,285!
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class BoarEvolution
    {
        public const long TotalPhysicalFrontierBoars = 1_000_000L;
        public const long RegularFrontierCreditTotal = 65_000_000L;
        public const long FinalBossBoarCredit        = 340_285L;
        public const long ExactGrandTargetBoars      = 65_340_285L;
        public const double FinalBossBoarHp          = 650_000_000_000.0; // 5,000-run calibrated ~35s 3-phase climax!
        public const double BossMeleeDamage          = 20_000.0;
        public const double BossChargeDamage         = 42_000.0;
        public const double BossProjectileDamage     = 26_000.0;
        public const double BossAoeDamage            = 44_000.0;

        public static readonly BoarEvolutionTier[] Tiers =
        {
            new BoarEvolutionTier
            {
                TierIndex = 1, DisplayName = "Wild Boar",
                StartPhysicalExclusive = 0L, EndPhysicalInclusive = 1_000L,
                StartCreditExclusive = 0L, EndCreditInclusive = 1_000L,
                CreditPerKill = 1L,
                BaseHp = 80.0, TreeHp = 72.0, RockHp = 72.0, AttackDamage = 15.0,
                XpMultiplier = 1.0, MeatYieldMultiplier = 1.0, WoodStoneYieldMultiplier = 1.0,
                VisualScale = 0.68f, HasTint = true,
                Tint = new Color(1.000f, 0.960f, 0.900f),
                EmissionColor = Color.black,
                SpecularColor = new Color(0.24f, 0.20f, 0.18f),
                Smoothness = 0.16f
            },
            new BoarEvolutionTier
            {
                TierIndex = 2, DisplayName = "Bristleback Boar",
                StartPhysicalExclusive = 1_000L, EndPhysicalInclusive = 20_800L,
                StartCreditExclusive = 1_000L, EndCreditInclusive = 100_000L,
                CreditPerKill = 5L,
                BaseHp = 1_350.0, TreeHp = 960.0, RockHp = 960.0, AttackDamage = 110.0,
                XpMultiplier = 5.5, MeatYieldMultiplier = 4.8, WoodStoneYieldMultiplier = 4.8,
                VisualScale = 0.94f, HasTint = true,
                Tint = new Color(1.000f, 0.560f, 0.340f),
                EmissionColor = Color.black,
                SpecularColor = new Color(0.75f, 0.45f, 0.24f),
                Smoothness = 0.32f
            },
            new BoarEvolutionTier
            {
                TierIndex = 3, DisplayName = "Ironhide Razorback",
                StartPhysicalExclusive = 20_800L, EndPhysicalInclusive = 215_800L,
                StartCreditExclusive = 100_000L, EndCreditInclusive = 4_000_000L,
                CreditPerKill = 20L,
                BaseHp = 135_000.0, TreeHp = 92_000.0, RockHp = 92_000.0, AttackDamage = 390.0,
                XpMultiplier = 32.0, MeatYieldMultiplier = 26.0, WoodStoneYieldMultiplier = 25.0,
                VisualScale = 1.24f, HasTint = true,
                Tint = new Color(0.540f, 0.680f, 0.860f),
                EmissionColor = Color.black,
                SpecularColor = new Color(0.88f, 0.95f, 1.00f),
                Smoothness = 0.62f
            },
            new BoarEvolutionTier
            {
                TierIndex = 4, DisplayName = "Ancient Tusker",
                StartPhysicalExclusive = 215_800L, EndPhysicalInclusive = 564_200L,
                StartCreditExclusive = 4_000_000L, EndCreditInclusive = 21_420_000L,
                CreditPerKill = 50L,
                BaseHp = 42_000_000.0, TreeHp = 28_000_000.0, RockHp = 28_000_000.0, AttackDamage = 2_200.0,
                XpMultiplier = 190.0, MeatYieldMultiplier = 175.0, WoodStoneYieldMultiplier = 160.0,
                VisualScale = 1.58f, HasTint = true,
                Tint = new Color(0.950f, 0.340f, 0.240f),
                EmissionColor = new Color(0.11f, 0.025f, 0.005f),
                SpecularColor = new Color(1.00f, 0.50f, 0.24f),
                Smoothness = 0.48f
            },
            new BoarEvolutionTier
            {
                TierIndex = 5, DisplayName = "Colossal Warboar",
                StartPhysicalExclusive = 564_200L, EndPhysicalInclusive = 1_000_000L,
                StartCreditExclusive = 21_420_000L, EndCreditInclusive = 65_000_000L,
                CreditPerKill = 100L,
                BaseHp = 2_600_000_000.0, TreeHp = 1_700_000_000.0, RockHp = 1_700_000_000.0, AttackDamage = 13_000.0,
                XpMultiplier = 1_200.0, MeatYieldMultiplier = 1_350.0, WoodStoneYieldMultiplier = 1_200.0,
                VisualScale = 2.00f, HasTint = true,
                Tint = new Color(0.875f, 0.047f, 0.047f),
                EmissionColor = new Color(0.16f, 0.015f, 0.015f),
                SpecularColor = new Color(1.00f, 0.72f, 0.38f),
                Smoothness = 0.65f
            }
        };

        /// <summary>
        /// Returns the active evolution tier for the NEXT boar to be slain (given physicalDefeated so far).
        /// </summary>
        public static BoarEvolutionTier GetCurrentTier(long physicalDefeated)
        {
            long nextKillNumber = physicalDefeated + 1L;
            for (int i = 0; i < Tiers.Length; i++)
            {
                if (nextKillNumber <= Tiers[i].EndPhysicalInclusive)
                    return Tiers[i];
            }
            return Tiers[Tiers.Length - 1];
        }

        public static BoarEvolutionTier GetTierByIndex(int tierIndex)
        {
            int idx = Mathf.Clamp(tierIndex - 1, 0, Tiers.Length - 1);
            return Tiers[idx];
        }

        /// <summary>
        /// Exact deterministic cumulative boar credit for any count of regular physical boars defeated (0..1,000,000).
        /// CalculateTotalCredit(1,000,000) == 65,000,000 EXACTLY!
        /// </summary>
        public static long CalculateTotalCredit(long physicalDefeated)
        {
            if (physicalDefeated <= 0L) return 0L;
            long clamped = physicalDefeated > TotalPhysicalFrontierBoars ? TotalPhysicalFrontierBoars : physicalDefeated;
            long total = 0L;
            for (int i = 0; i < Tiers.Length; i++)
            {
                var t = Tiers[i];
                if (clamped <= t.StartPhysicalExclusive) break;
                long inTier = System.Math.Min(clamped, t.EndPhysicalInclusive) - t.StartPhysicalExclusive;
                total += inTier * t.CreditPerKill;
            }
            return total;
        }
    }
}
