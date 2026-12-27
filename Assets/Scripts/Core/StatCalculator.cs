using System;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.Core
{
    /// <summary>
    /// Slow-start -> breakthrough exponential incremental stat formulas:
    /// - Base targets are 80 HP and base punch is 10 dmg (8 hits initially).
    /// - Unified carry capacity starts at 1 single item, then hits huge multiplier breakthroughs
    ///   (Woven Satchel x3 + Wide Scoop, Hauler's Harness x4, Titan's Rig x5 = x60 total!).
    /// </summary>
    public static class StatCalculator
    {
        public static double GetBaseDamage(GameState state)
        {
            if (state == null) return 10.0;
            int knuckles = state.GetCharacterUpgradeRank(UpgradeCatalog.CharIronKnuckles);
            double linear = 10.0 + Math.Min(knuckles, 3) * 2.0 + Math.Max(0, state.Level - 1) * 0.8;
            double expMult = knuckles > 3 ? Math.Pow(1.18, knuckles - 3) : 1.0;
            return Math.Round(linear * expMult);
        }

        public static double GetDamageAgainst(GameState state, TargetKind target, out string usedGearId)
        {
            usedGearId = state != null ? state.EquippedGearId : string.Empty;
            double dmg = GetBaseDamage(state);
            if (state == null) return dmg;

            GearDef bestSpecialty = null;
            double bestGeneral = 0;

            foreach (var gear in GearCatalog.AllGear)
            {
                if (!state.IsGearCrafted(gear.Id)) continue;
                if (gear.GeneralDamageBonus > bestGeneral)
                    bestGeneral = gear.GeneralDamageBonus;
                if (gear.SpecialtyTarget == target &&
                    (bestSpecialty == null || gear.SpecialtyDamageBonus > bestSpecialty.SpecialtyDamageBonus))
                {
                    bestSpecialty = gear;
                }
            }

            dmg += bestGeneral;
            if (bestSpecialty != null)
            {
                dmg += bestSpecialty.SpecialtyDamageBonus;
                usedGearId = bestSpecialty.Id;
            }

            return Math.Max(1.0, Math.Round(dmg));
        }

        public static int GetMaxCleaveTargets(GameState state)
        {
            int rank = state != null ? state.GetCharacterUpgradeRank(UpgradeCatalog.CharWideCleave) : 0;
            return 1 + rank;
        }

        public static float GetCleaveReachRadius(GameState state)
        {
            int rank = state != null ? state.GetCharacterUpgradeRank(UpgradeCatalog.CharWideCleave) : 0;
            return 3.1f + rank * 0.45f;
        }

        public static float GetCritChance(GameState state)
        {
            if (state == null) return 0.04f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharBoarCrit);
            float chance = 0.04f + rank * 0.04f;
            if (state.IsGearCrafted(GearCatalog.BoarBoneClub))
                chance += GearCatalog.GetGear(GearCatalog.BoarBoneClub).CritChanceBonus;
            return Mathf.Clamp(chance, 0f, 0.85f);
        }

        public static double GetCritMultiplier(GameState state)
        {
            if (state == null) return 1.8;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharBoarCrit);
            return 1.8 + rank * 0.25;
        }

        public static float GetSwingCooldown(GameState state)
        {
            if (state == null) return 0.48f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharQuickHands);
            float speedMult = 1f + rank * 0.06f + (rank > 5 ? (rank - 5) * 0.06f : 0f);
            return Mathf.Max(0.11f, 0.48f / speedMult);
        }

        public static float GetMoveSpeed(GameState state)
        {
            if (state == null) return 6.4f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharSwiftStride);
            return 6.4f * (1f + rank * 0.05f);
        }

        public static float GetMaxStamina(GameState state)
        {
            if (state == null) return 40f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharHeartyEndurance);
            float baseStam = 40f + rank * 8f;
            if (rank > 4)
                baseStam *= Mathf.Pow(1.10f, rank - 4);
            return Mathf.Round(baseStam);
        }

        public static float GetCampfireStaminaRegenPerSec(GameState state)
        {
            float baseRate = 22f + GetMaxStamina(state) * 0.22f;
            if (state != null && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit))
                baseRate *= 2.0f;
            return baseRate;
        }

        public static float GetCampfireRadius(GameState state)
        {
            float radius = 6.5f;
            if (state != null && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit))
                radius += 2.5f;
            return radius;
        }

        public static float GetPickupMagnetRadius(GameState state)
        {
            // Kept for legacy PickupItem compatibility; Wood/Stone/Meat now use manual pickup + Wide Scoop!
            return 2.5f;
        }

        /// <summary>
        /// Unified Carry Capacity for ALL carried items (Boar, Meat, Wood, Stone):
        /// Starts at exactly 1 item total!
        /// Early Strong Arms: 1 -> 2 -> 3 -> 5 -> 8 -> exponential.
        /// Breakthrough Camp Upgrades multiply this dramatically: x3 -> x12 -> x60!
        /// </summary>
        public static int GetMaxCarryCapacity(GameState state)
        {
            int rank = state != null ? state.GetCharacterUpgradeRank(UpgradeCatalog.CharStrongBack) : 0;
            float baseCap = rank switch
            {
                0 => 1f,
                1 => 2f,
                2 => 3f,
                3 => 5f,
                4 => 8f,
                _ => 8f * Mathf.Pow(1.28f, rank - 4)
            };

            float mult = 1f;
            if (state != null)
            {
                if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampWovenPack)) mult *= 3f;
                if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampHaulersHarness)) mult *= 4f;
                if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampGathererStash)) mult *= 5f;
            }

            return Mathf.Max(1, Mathf.RoundToInt(baseCap * mult));
        }

        /// <summary>
        /// Radius around the picked-up item where [E] automatically scoops additional ground items
        /// up to MaxCarryCapacity. 0m initially (pure 1-by-1 bottleneck!), then 4.5m -> 8.5m -> 14m!
        /// </summary>
        public static float GetScoopRadius(GameState state)
        {
            if (state == null) return 0f;
            if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampGathererStash)) return 14.0f;
            if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampHaulersHarness)) return 8.5f;
            if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampWovenPack)) return 4.5f;
            return 0f;
        }

        /// <summary>
        /// How many items are volleyed per toss press at the Processor or Storage Chest.
        /// Starts at 1, scales to 2 -> 5 -> 12 with breakthrough hauling upgrades!
        /// </summary>
        public static int GetTossBurstCount(GameState state)
        {
            if (state == null) return 1;
            if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampGathererStash)) return 12;
            if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampHaulersHarness)) return 5;
            if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampWovenPack)) return 2;
            return 1;
        }

        public static float GetMeatProcessDuration(GameState state)
        {
            int rank = state != null ? state.GetCharacterUpgradeRank(UpgradeCatalog.CharFastGrinder) : 0;
            return Mathf.Max(0.55f, 3.8f * Mathf.Pow(0.88f, rank));
        }

        public static int GetProcessorBatchSize(GameState state)
        {
            int rank = state != null ? state.GetCharacterUpgradeRank(UpgradeCatalog.CharFastGrinder) : 0;
            return 1 + (rank / 2);
        }

        /// <summary>
        /// Compounding drop yield: starts at exactly 1 at Rank 0, scales smoothly into
        /// tens, hundreds, and thousands at high ranks to match exponential upgrade costs.
        /// </summary>
        public static double RollDropAmount(GameState state, TargetKind target, bool isGolden = false)
        {
            double yieldVal = 1.0;
            if (state != null)
            {
                int harvestRank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharBountiful);
                if (harvestRank > 0)
                    yieldVal *= Math.Pow(1.32, harvestRank);

                foreach (var gear in GearCatalog.AllGear)
                {
                    if (gear.SpecialtyTarget == target && gear.SpecialtyYieldMultiplier > 1.0 && state.IsGearCrafted(gear.Id))
                        yieldVal *= gear.SpecialtyYieldMultiplier;
                }

                if (target == TargetKind.Boar && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit))
                    yieldVal *= 1.5;

                if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampGathererStash))
                    yieldVal *= 2.5;
            }

            if (isGolden)
                yieldVal *= 5.0;

            double floored = Math.Floor(yieldVal);
            double frac = yieldVal - floored;
            if (frac > 0.001 && UnityEngine.Random.value < frac)
                floored += 1.0;

            return Math.Max(1.0, floored);
        }

        public static double GetBoarXp(GameState state, bool isGolden = false)
        {
            double xp = 10.0;
            if (state != null)
            {
                int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharSeasonedGrinder);
                if (rank > 0)
                    xp *= Math.Pow(1.25, rank);
                if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit))
                    xp *= 1.25;
            }
            if (isGolden)
                xp *= 5.0;
            return Math.Max(1.0, Math.Round(xp));
        }
    }
}
