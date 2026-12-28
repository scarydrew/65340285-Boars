using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Progression
{
    public struct BoarEvolutionTier
    {
        public int TierIndex;          // 1..5
        public string DisplayName;
        public long StartPhysicalExclusive; // Previous tier max
        public long EndPhysicalInclusive;   // This tier max
        public long CreditPerKill;
        public double BaseHp;
        public float VisualScale;
        public Color Tint;
        public bool HasTint;
    }

    /// <summary>
    /// Deterministic Automatic Herd Evolution for the 2.84 km Grand Frontier (1,000,000 finite physical boars):
    /// - Tier 1 (1 -> 5,000):         Wild Boar          (1x)   =      5,000
    /// - Tier 2 (5,001 -> 32,000):    Bristleback Boar   (5x)   =    135,000  (cum:    140,000)
    /// - Tier 3 (32,001 -> 100,000):  Ironhide Razorback (20x)  =  1,360,000  (cum:  1,500,000)
    /// - Tier 4 (100,001 -> 630,000): Ancient Tusker     (50x)  = 26,500,000  (cum: 28,000,000)
    /// - Tier 5 (630,001 -> 1,000,000): Colossal Warboar (100x) = 37,000,000  (cum: 65,000,000 EXACT!)
    ///
    /// Clearing all 1,000,000 regular boars lands EVERY playthrough on exact 65,000,000 boars slain,
    /// leaving the final 340,285 for the Splitting-Horde Final Boss Boar -> 65,340,285!
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class BoarEvolution
    {
        public const long TotalPhysicalFrontierBoars = 1_000_000L;
        public const long RegularFrontierCreditTotal = 65_000_000L;
        public const long FinalBossBoarCredit        = 340_285L;
        public const long ExactGrandTargetBoars      = 65_340_285L;

        public static readonly BoarEvolutionTier[] Tiers =
        {
            new BoarEvolutionTier
            {
                TierIndex = 1, DisplayName = "Wild Boar",
                StartPhysicalExclusive = 0L, EndPhysicalInclusive = 5_000L,
                CreditPerKill = 1L, BaseHp = 80.0, VisualScale = 1.00f,
                HasTint = false, Tint = Color.white
            },
            new BoarEvolutionTier
            {
                TierIndex = 2, DisplayName = "Bristleback Boar",
                StartPhysicalExclusive = 5_000L, EndPhysicalInclusive = 32_000L,
                CreditPerKill = 5L, BaseHp = 160.0, VisualScale = 1.14f,
                HasTint = true, Tint = new Color(0.82f, 0.48f, 0.34f)
            },
            new BoarEvolutionTier
            {
                TierIndex = 3, DisplayName = "Ironhide Razorback",
                StartPhysicalExclusive = 32_000L, EndPhysicalInclusive = 100_000L,
                CreditPerKill = 20L, BaseHp = 420.0, VisualScale = 1.28f,
                HasTint = true, Tint = new Color(0.62f, 0.70f, 0.80f)
            },
            new BoarEvolutionTier
            {
                TierIndex = 4, DisplayName = "Ancient Tusker",
                StartPhysicalExclusive = 100_000L, EndPhysicalInclusive = 630_000L,
                CreditPerKill = 50L, BaseHp = 1200.0, VisualScale = 1.44f,
                HasTint = true, Tint = new Color(0.92f, 0.42f, 0.32f)
            },
            new BoarEvolutionTier
            {
                TierIndex = 5, DisplayName = "Colossal Warboar",
                StartPhysicalExclusive = 630_000L, EndPhysicalInclusive = 1_000_000L,
                CreditPerKill = 100L, BaseHp = 3200.0, VisualScale = 1.62f,
                HasTint = true, Tint = new Color(0.68f, 0.46f, 0.94f)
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
