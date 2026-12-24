using Incremental.Progression;
using UnityEngine;

namespace Incremental.Core
{
    /// <summary>
    /// Computes effective player stats from base values, Character Upgrades, Camp Upgrades,
    /// and crafted Gear (with clean hooks for future RPG Class bonuses).
    /// </summary>
    public static class StatCalculator
    {
        public static int GetBaseDamage(GameState state)
        {
            if (state == null) return 1;
            int knuckles = state.GetCharacterUpgradeRank(UpgradeCatalog.CharIronKnuckles);
            int levelBonus = (state.Level - 1) / 3; // gentle RPG scaling every 3 levels
            return 1 + knuckles + levelBonus;
        }

        /// <summary>
        /// Returns effective damage vs. a specific target kind, applying crafted tool/weapon bonuses.
        /// Crafted tools automatically assist their matching node even if another tool is in hand,
        /// while also showing the best matching crafted tool visually during swings.
        /// </summary>
        public static int GetDamageAgainst(GameState state, TargetKind target, out string usedGearId)
        {
            usedGearId = state != null ? state.EquippedGearId : string.Empty;
            int dmg = GetBaseDamage(state);
            if (state == null) return dmg;

            GearDef bestSpecialty = null;
            int bestGeneral = 0;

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

            return Mathf.Max(1, dmg);
        }

        public static float GetCritChance(GameState state)
        {
            if (state == null) return 0.05f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharBoarCrit);
            float chance = 0.05f + rank * 0.08f;
            if (state.IsGearCrafted(GearCatalog.BoarBoneClub))
                chance += GearCatalog.GetGear(GearCatalog.BoarBoneClub).CritChanceBonus;
            return Mathf.Clamp(chance, 0f, 0.85f);
        }

        public static float GetCritMultiplier(GameState state)
        {
            if (state == null) return 2.0f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharBoarCrit);
            return 2.0f + rank * 0.25f;
        }

        public static float GetSwingCooldown(GameState state)
        {
            if (state == null) return 0.42f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharQuickHands);
            float speedMult = 1f + rank * 0.12f;
            return Mathf.Max(0.14f, 0.42f / speedMult);
        }

        public static float GetMoveSpeed(GameState state)
        {
            if (state == null) return 6.2f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharSwiftStride);
            return 6.2f * (1f + rank * 0.10f);
        }

        public static float GetMaxStamina(GameState state)
        {
            if (state == null) return 40f;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharHeartyEndurance);
            return 40f + rank * 15f;
        }

        public static float GetCampfireStaminaRegenPerSec(GameState state)
        {
            float baseRate = 22f;
            if (state != null && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit))
                baseRate *= 2.0f;
            return baseRate;
        }

        public static float GetCampfireRadius(GameState state)
        {
            float radius = 6.2f;
            if (state != null && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit))
                radius += 2.2f;
            return radius;
        }

        public static float GetPickupMagnetRadius(GameState state)
        {
            float radius = 3.2f;
            if (state != null && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampGathererStash))
                radius += 2.5f;
            return radius;
        }

        public static int RollDropAmount(GameState state, TargetKind target, bool isGolden = false)
        {
            int drops = 1;
            if (state != null)
            {
                // Character upgrade: Bountiful Harvest (+30% extra drop per rank)
                int harvestRank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharBountiful);
                float extra = harvestRank * 0.30f;
                int guaranteed = Mathf.FloorToInt(extra);
                float remainder = extra - guaranteed;
                drops += guaranteed;
                if (remainder > 0.001f && Random.value < remainder)
                    drops += 1;

                // Gear specialty drop bonuses
                foreach (var gear in GearCatalog.AllGear)
                {
                    if (gear.SpecialtyTarget == target && gear.SpecialtyDropBonus > 0 && state.IsGearCrafted(gear.Id))
                        drops += gear.SpecialtyDropBonus;
                }

                // Camp bonuses
                if (target == TargetKind.Boar && state.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit))
                    drops += 1;
                if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampGathererStash))
                    drops += 1;
            }

            if (isGolden)
                drops *= 5;

            return Mathf.Max(1, drops);
        }

        public static int GetBoarXp(GameState state, bool isGolden = false)
        {
            float xp = 10f;
            if (state != null)
            {
                int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharSeasonedGrinder);
                xp *= (1f + rank * 0.25f);
                if (state.IsCampUpgradeUnlocked(UpgradeCatalog.CampRoastingSpit))
                    xp *= 1.25f;
            }
            if (isGolden)
                xp *= 5f;
            return Mathf.Max(1, Mathf.RoundToInt(xp));
        }
    }
}
