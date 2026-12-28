using System;
using Incremental.Progression;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Core
{
    /// <summary>
    /// Unified stat engine combining Character Upgrades, Multi-Rank Camp Upgrades,
    /// 4 Class Ability Talent Trees, All 10 Equipped Paperdoll Gear Slots (incl. Upgradable Backpacks),
    /// and live Dev Tools Stat Overrides!
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class StatCalculator
    {
        // Live Dev Tools Stat Overrides (defaults = neutral)
        public static float DevDamageMultiplier { get; set; } = 1f;
        public static float DevSwingSpeedMultiplier { get; set; } = 1f;
        public static float DevYieldMultiplier { get; set; } = 1f;
        public static int DevCarryOverride { get; set; } = 0;        // 0 = disabled
        public static float DevCritChanceOverride { get; set; } = -1f; // <0 = disabled
        public static bool DevZeroRecallCooldown { get; set; } = false;

        public static void ResetDevOverrides()
        {
            DevDamageMultiplier = 1f;
            DevSwingSpeedMultiplier = 1f;
            DevYieldMultiplier = 1f;
            DevCarryOverride = 0;
            DevCritChanceOverride = -1f;
            DevZeroRecallCooldown = false;
        }
        private static double GetStationGearMult(GameState state, CraftingStationKind station)
        {
            if (state == null) return 1.0;
            int rank = station switch
            {
                CraftingStationKind.WorkTable => state.GetCampUpgradeRank(UpgradeCatalog.CampWorkTable),
                CraftingStationKind.WeaponSmithy => state.GetCampUpgradeRank(UpgradeCatalog.CampWeaponSmithy),
                CraftingStationKind.ArmorForge => state.GetCampUpgradeRank(UpgradeCatalog.CampArmorForge),
                _ => state.GetCampUpgradeRank(UpgradeCatalog.CampJewelerBench)
            };
            if (rank <= 1) return 1.0;
            double bonusPerRank = (station == CraftingStationKind.WorkTable || station == CraftingStationKind.WeaponSmithy) ? 0.12 : 0.15;
            return 1.0 + (rank - 1) * bonusPerRank;
        }

        public static double GetBaseDamage(GameState state)
        {
            if (state == null) return 10.0;
            int knuckles = state.GetCharacterUpgradeRank(UpgradeCatalog.CharIronKnuckles);
            double linear = 10.0 + Math.Min(knuckles, 3) * 2.0 + Math.Max(0, state.Level - 1) * 0.8;
            double expMult = knuckles > 3 ? Math.Pow(1.18, knuckles - 3) : 1.0;

            double gearGeneral = 0.0;
            foreach (var g in state.GetAllEquippedGear())
                gearGeneral += g.GeneralDamageBonus * GetStationGearMult(state, g.Station);

            // Class Ability multipliers
            double abilityMult = 1.0;
            abilityMult *= 1.0 + state.GetAbilityRank(AbilityCatalog.VanBrutalStrikes) * 0.15;
            abilityMult *= 1.0 + state.GetAbilityRank(AbilityCatalog.LigBlessingMight) * 0.12;
            int vanCap = state.GetAbilityRank(AbilityCatalog.VanBoarslayer);
            if (vanCap > 0) abilityMult *= Math.Pow(1.8, vanCap);

            return Math.Max(1.0, Math.Round((linear * expMult + gearGeneral) * abilityMult * DevDamageMultiplier));
        }

        public static double GetDamageAgainst(GameState state, TargetKind target, out string usedGearId)
        {
            usedGearId = state != null ? state.EquippedGearId : string.Empty;
            double dmg = GetBaseDamage(state);
            if (state == null) return dmg;

            GearDef bestSpec = null;
            double bestBonus = 0.0;
            foreach (var g in state.GetAllEquippedGear())
            {
                if (g.HasSpecialtyTarget && g.SpecialtyTarget == target)
                {
                    double bonus = g.SpecialtyDamageBonus * GetStationGearMult(state, g.Station);
                    if (bonus > bestBonus)
                    {
                        bestBonus = bonus;
                        bestSpec = g;
                    }
                }
            }

            if (bestSpec != null)
            {
                double abilityMult = 1.0 + state.GetAbilityRank(AbilityCatalog.VanBrutalStrikes) * 0.15
                                         + state.GetAbilityRank(AbilityCatalog.LigBlessingMight) * 0.12;
                int vanCap = state.GetAbilityRank(AbilityCatalog.VanBoarslayer);
                if (vanCap > 0) abilityMult *= Math.Pow(1.8, vanCap);

                dmg += bestBonus * abilityMult * DevDamageMultiplier;
                usedGearId = bestSpec.Id;
            }

            return Math.Max(1.0, Math.Round(dmg));
        }

        public static int GetMaxCleaveTargets(GameState state)
        {
            if (state == null) return 1;
            int total = 1 + state.GetCharacterUpgradeRank(UpgradeCatalog.CharWideCleave);
            total += state.GetAbilityRank(AbilityCatalog.VanBroadCleave);
            total += state.GetAbilityRank(AbilityCatalog.VanWhirlwind) * 2;
            total += state.GetAbilityRank(AbilityCatalog.VanBoarslayer) * 8;
            foreach (var g in state.GetAllEquippedGear())
                total += g.CleaveBonus;
            return total;
        }

        public static float GetCleaveReachRadius(GameState state)
        {
            if (state == null) return 3.1f;
            float r = 3.1f + state.GetCharacterUpgradeRank(UpgradeCatalog.CharWideCleave) * 0.45f;
            r += state.GetAbilityRank(AbilityCatalog.VanWhirlwind) * 1.1f;
            return r;
        }

        public static float GetCritChance(GameState state)
        {
            if (DevCritChanceOverride >= 0f) return Mathf.Clamp(DevCritChanceOverride, 0f, 1f);
            if (state == null) return 0.04f;
            float chance = 0.04f + state.GetCharacterUpgradeRank(UpgradeCatalog.CharBoarCrit) * 0.04f;
            chance += state.GetAbilityRank(AbilityCatalog.ShaLethality) * 0.05f;
            chance += state.GetAbilityRank(AbilityCatalog.ShaBladeMastery) * 0.15f;
            foreach (var g in state.GetAllEquippedGear())
                chance += g.CritChanceBonus * (float)GetStationGearMult(state, g.Station);
            return Mathf.Clamp(chance, 0f, 0.95f);
        }

        public static double GetCritMultiplier(GameState state)
        {
            if (state == null) return 1.8;
            double mult = 1.8 + state.GetCharacterUpgradeRank(UpgradeCatalog.CharBoarCrit) * 0.25;
            mult += state.GetAbilityRank(AbilityCatalog.VanCrushingBlows) * 0.35;
            mult += state.GetAbilityRank(AbilityCatalog.ShaBladeMastery) * 1.20;
            foreach (var g in state.GetAllEquippedGear())
                mult += g.CritMultBonus * GetStationGearMult(state, g.Station);
            return mult;
        }

        public static float GetDoubleStrikeChance(GameState state)
        {
            if (state == null) return 0f;
            float c = state.GetAbilityRank(AbilityCatalog.ShaShadowFlurry) * 0.18f
                    + state.GetAbilityRank(AbilityCatalog.ShaBladeMastery) * 0.35f;
            return Mathf.Clamp01(c);
        }

        public static bool HasArcaneNova(GameState state, out int triggerEveryNHits, out float radius, out double dmgMult)
        {
            triggerEveryNHits = 4;
            radius = 0f;
            dmgMult = 0.0;
            if (state == null) return false;

            int pyro = state.GetAbilityRank(AbilityCatalog.ArcPyroblast);
            int frost = state.GetAbilityRank(AbilityCatalog.ArcFrostNova);
            if (pyro > 0)
            {
                triggerEveryNHits = 1;
                radius = 5.5f + frost * 0.8f;
                dmgMult = 1.6 * pyro + frost * 0.4;
                return true;
            }
            if (frost > 0)
            {
                triggerEveryNHits = 4;
                radius = 3.5f + frost * 1.5f;
                dmgMult = 0.8 * frost;
                return true;
            }
            return false;
        }

        public static float GetSwingCooldown(GameState state)
        {
            if (state == null) return 0.48f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharQuickHands);
            float speedMult = 1f + rank * 0.06f + (rank > 5 ? (rank - 5) * 0.06f : 0f);
            speedMult += state.GetAbilityRank(AbilityCatalog.ShaSliceAndDice) * 0.10f;
            foreach (var g in state.GetAllEquippedGear())
                speedMult += g.SwingSpeedBonus * (float)GetStationGearMult(state, g.Station);
            speedMult *= Mathf.Max(0.1f, DevSwingSpeedMultiplier);
            return Mathf.Max(0.06f, 0.48f / speedMult);
        }

        public static float GetMoveSpeed(GameState state)
        {
            if (state == null) return 6.4f;
            float mult = 1f + state.GetCharacterUpgradeRank(UpgradeCatalog.CharSwiftStride) * 0.05f;
            mult += state.GetAbilityRank(AbilityCatalog.ShaFleetfoot) * 0.08f;
            mult += state.GetAbilityRank(AbilityCatalog.ArcBlinkMastery) * 0.06f;
            int harness = state.GetCampUpgradeRank(UpgradeCatalog.CampHaulersHarness);
            if (harness > 1) mult += (harness - 1) * 0.06f;
            foreach (var g in state.GetAllEquippedGear())
                mult += g.MoveSpeedBonus * (float)GetStationGearMult(state, g.Station);
            return 6.4f * mult;
        }

        public static float GetMaxStamina(GameState state)
        {
            if (state == null) return 40f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharHeartyEndurance);
            float baseStam = 40f + rank * 8f;
            if (rank > 4) baseStam *= Mathf.Pow(1.10f, rank - 4);

            foreach (var g in state.GetAllEquippedGear())
                baseStam += g.MaxStaminaBonus * (float)GetStationGearMult(state, g.Station);

            float mult = 1f + state.GetAbilityRank(AbilityCatalog.VanThickSkinned) * 0.20f
                            + state.GetAbilityRank(AbilityCatalog.ArcIntellect) * 0.12f;
            return Mathf.Round(baseStam * mult);
        }

        public static float GetPunchStaminaCost(GameState state)
        {
            if (state == null) return 1.0f;
            int rank = state.GetAbilityRank(AbilityCatalog.ArcIntellect);
            return Mathf.Max(0.35f, 1.0f * (1f - rank * 0.12f));
        }

        public static float GetPassiveStaminaRegenPerSec(GameState state)
        {
            if (state == null) return 0f;
            return state.GetAbilityRank(AbilityCatalog.LigAuraVigor) * 2.5f
                 + state.GetAbilityRank(AbilityCatalog.LigAscension) * 15.0f;
        }

        public static float GetCampfireStaminaRegenPerSec(GameState state)
        {
            float baseRate = 22f + GetMaxStamina(state) * 0.22f;
            int spit = state != null ? state.GetCampUpgradeRank(UpgradeCatalog.CampRoastingSpit) : 0;
            if (spit > 0) baseRate *= (1f + spit * 0.35f);
            return baseRate;
        }

        public static float GetCampfireRadius(GameState state)
        {
            int spit = state != null ? state.GetCampUpgradeRank(UpgradeCatalog.CampRoastingSpit) : 0;
            return 6.5f + spit * 1.0f;
        }

        public static float GetGoldenBoarChance(GameState state)
        {
            if (state == null) return 0f;
            // Totem starts at 1% at Lv 1 and improves +1% per rank!
            float chance = state.GetCampUpgradeRank(UpgradeCatalog.CampBoarLure) * 0.01f;
            chance += state.GetAbilityRank(AbilityCatalog.LigGoldenBlessing) * 0.02f;
            chance += state.GetAbilityRank(AbilityCatalog.LigAscension) * 0.06f;
            return Mathf.Clamp(chance, 0f, 0.75f);
        }

        public static bool HasCampRecallUnlocked(GameState state) =>
            state != null && state.GetCampUpgradeRank(UpgradeCatalog.CampHearthstone) > 0;

        public static bool HasBoarTrackerUnlocked(GameState state) =>
            state != null && state.GetCampUpgradeRank(UpgradeCatalog.CampBoarTracker) > 0;

        public static float GetBoarTrackerCooldown(GameState state)
        {
            if (DevZeroRecallCooldown) return 1.0f;
            if (state == null) return 180f;
            int rank = state.GetCampUpgradeRank(UpgradeCatalog.CampBoarTracker);
            return Mathf.Max(20f, 180f - Mathf.Max(0, rank - 1) * 20f);
        }

        public static float GetCampRecallCooldown(GameState state)
        {
            if (DevZeroRecallCooldown) return 0.5f;
            if (state == null) return 120f;
            int rank = state.GetCampUpgradeRank(UpgradeCatalog.CampHearthstone);
            float baseCd = Mathf.Max(30f, 120f - Mathf.Max(0, rank - 1) * 10f);
            float blinkReduction = 1f - state.GetAbilityRank(AbilityCatalog.ArcBlinkMastery) * 0.10f;
            return Mathf.Max(12f, baseCd * blinkReduction);
        }

        public static bool HasBulkDepositUnlocked(GameState state) =>
            state != null && state.GetCampUpgradeRank(UpgradeCatalog.CampBulkDump) > 0;

        public static int GetMaxCarryCapacity(GameState state)
        {
            if (DevCarryOverride > 0) return DevCarryOverride;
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

            float gearCarryMult = 1f;
            if (state != null)
            {
                foreach (var g in state.GetAllEquippedGear())
                {
                    baseCap += g.CarryFlatBonus * (float)GetStationGearMult(state, g.Station);
                    if (g.CarryMultiplier > 1f) gearCarryMult *= g.CarryMultiplier;
                }
            }

            float mult = gearCarryMult;
            if (state != null)
            {
                int woven = state.GetCampUpgradeRank(UpgradeCatalog.CampWovenPack);
                if (woven > 0) mult *= 3f * (1f + (woven - 1) * 0.50f);

                int harness = state.GetCampUpgradeRank(UpgradeCatalog.CampHaulersHarness);
                if (harness > 0) mult *= 4f * (1f + (harness - 1) * 1.0f);

                int titan = state.GetCampUpgradeRank(UpgradeCatalog.CampGathererStash);
                if (titan > 0) mult *= 5f;

                mult *= 1f + state.GetAbilityRank(AbilityCatalog.ShaPickpocketHaul) * 0.25f;
            }

            return Mathf.Max(1, Mathf.RoundToInt(baseCap * mult));
        }

        public static float GetScoopRadius(GameState state)
        {
            if (state == null) return 0f;
            float r = 0f;
            foreach (var g in state.GetAllEquippedGear())
                if (g.ScoopRadiusBonus > r) r = g.ScoopRadiusBonus;

            int woven = state.GetCampUpgradeRank(UpgradeCatalog.CampWovenPack);
            if (woven > 0) r = Mathf.Max(r, 4.5f + (woven - 1) * 1.5f);

            int harness = state.GetCampUpgradeRank(UpgradeCatalog.CampHaulersHarness);
            if (harness > 0) r = Mathf.Max(r, 8.5f + (harness - 1) * 1.5f);

            int titan = state.GetCampUpgradeRank(UpgradeCatalog.CampGathererStash);
            if (titan > 0) r = Mathf.Max(r, 14.0f + (titan - 1) * 3.0f);

            r += state.GetAbilityRank(AbilityCatalog.ArcConjuredSatchel) * 3.0f;
            return r;
        }

        public static float GetAutoMagnetRadius(GameState state)
        {
            if (state == null) return 0f;
            int rank = state.GetCampUpgradeRank(UpgradeCatalog.CampLootMagnet);
            if (rank <= 0) return 0f;
            return 6.5f + (rank - 1) * 2.5f;
        }

        public static float GetPickupMagnetRadius(GameState state)
        {
            return 3.5f + Mathf.Max(GetScoopRadius(state), GetAutoMagnetRadius(state));
        }

        public static int GetTossBurstCount(GameState state)
        {
            if (HasBulkDepositUnlocked(state)) return 999999; // Deposit ALL at once!
            if (state == null) return 1;
            if (state.GetCampUpgradeRank(UpgradeCatalog.CampGathererStash) > 0) return 12;
            if (state.GetCampUpgradeRank(UpgradeCatalog.CampHaulersHarness) > 0) return 5;
            if (state.GetCampUpgradeRank(UpgradeCatalog.CampWovenPack) > 0) return 2;
            return 1;
        }

        public static float GetMeatProcessDuration(GameState state)
        {
            int rank = state != null ? state.GetCharacterUpgradeRank(UpgradeCatalog.CharFastGrinder) : 0;
            int lig = state != null ? state.GetAbilityRank(AbilityCatalog.LigSwiftGrind) : 0;
            return Mathf.Max(0.35f, 3.8f * Mathf.Pow(0.88f, rank + lig));
        }

        public static int GetProcessorBatchSize(GameState state)
        {
            int rank = state != null ? state.GetCharacterUpgradeRank(UpgradeCatalog.CharFastGrinder) : 0;
            int lig = state != null ? state.GetAbilityRank(AbilityCatalog.LigSwiftGrind) : 0;
            return 1 + (rank / 2) + lig;
        }

        public static double GetTotalYieldMultiplier(GameState state, TargetKind target)
        {
            double yieldVal = 1.0;
            if (state == null) return yieldVal;

            int harvestRank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharBountiful);
            if (harvestRank > 0) yieldVal *= Math.Pow(1.32, harvestRank);

            foreach (var g in state.GetAllEquippedGear())
            {
                double stMult = GetStationGearMult(state, g.Station);
                if (g.AllYieldMultiplier > 1.0)
                    yieldVal *= 1.0 + (g.AllYieldMultiplier - 1.0) * stMult;
                if (g.HasSpecialtyTarget && g.SpecialtyTarget == target && g.SpecialtyYieldMultiplier > 1.0)
                    yieldVal *= 1.0 + (g.SpecialtyYieldMultiplier - 1.0) * stMult;
            }

            int spit = state.GetCampUpgradeRank(UpgradeCatalog.CampRoastingSpit);
            if (target == TargetKind.Boar && spit > 0)
                yieldVal *= 1.0 + spit * 0.20;

            int titan = state.GetCampUpgradeRank(UpgradeCatalog.CampGathererStash);
            if (titan > 0)
                yieldVal *= 2.5 * (1.0 + (titan - 1) * 1.0);

            // Class Ability yield bonuses
            yieldVal *= 1.0 + state.GetAbilityRank(AbilityCatalog.LigBlessingMight) * 0.15;
            yieldVal *= 1.0 + state.GetAbilityRank(AbilityCatalog.ArcConjuredSatchel) * 0.35;
            yieldVal *= 1.0 + state.GetAbilityRank(AbilityCatalog.ArcPyroblast) * 0.50;
            int cons = state.GetAbilityRank(AbilityCatalog.LigConsecrated);
            if (cons > 0) yieldVal *= Math.Pow(1.35, cons);
            int asc = state.GetAbilityRank(AbilityCatalog.LigAscension);
            if (asc > 0) yieldVal *= Math.Pow(2.0, asc);

            return yieldVal * Math.Max(0.1, DevYieldMultiplier);
        }

        public static double RollDropAmount(GameState state, TargetKind target, bool isGolden = false)
        {
            double yieldVal = GetTotalYieldMultiplier(state, target);
            if (isGolden)
            {
                double goldMult = 5.0 * (1.0 + (state != null ? state.GetAbilityRank(AbilityCatalog.LigGoldenBlessing) * 0.30 : 0.0));
                yieldVal *= goldMult;
            }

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
                if (rank > 0) xp *= Math.Pow(1.25, rank);

                int spit = state.GetCampUpgradeRank(UpgradeCatalog.CampRoastingSpit);
                if (spit > 0) xp *= 1.0 + spit * 0.12;

                xp *= 1.0 + state.GetAbilityRank(AbilityCatalog.ArcSpark) * 0.22;
                int cons = state.GetAbilityRank(AbilityCatalog.LigConsecrated);
                if (cons > 0) xp *= Math.Pow(1.35, cons);

                foreach (var g in state.GetAllEquippedGear())
                {
                    if (g.XpMultiplier > 1.0)
                        xp *= 1.0 + (g.XpMultiplier - 1.0) * GetStationGearMult(state, g.Station);
                }
            }
            if (isGolden) xp *= 5.0;
            return Math.Max(1.0, Math.Round(xp));
        }
    }
}
