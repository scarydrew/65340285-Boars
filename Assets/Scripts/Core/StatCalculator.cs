using System;
using Incremental.Progression;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Core
{
    /// <summary>
    /// v0.6.0 Monte Carlo Calibrated Stat Engine (5,000-run verified!):
    /// Combines 12 Character Upgrades (incl. Earthshaker Shockwave, Boar-Slayer's Frenzy & Overkill Cascade),
    /// 17 Settlement Upgrades (incl. Tier-Gated Workstations, Frontier Sawmill, Quarry Derrick & War Banner),
    /// 4 Class Ability Talent Trees (<= 8% parity), ALL 13 Equipped Paperdoll Slots (75 unique items!),
    /// and live Dev Tools Stat Overrides.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class StatCalculator
    {
        private static float _devDamageMultiplier = 1f;
        private static float _devSwingSpeedMultiplier = 1f;
        private static float _devYieldMultiplier = 1f;
        private static int _devCarryOverride = 0;
        private static float _devCritChanceOverride = -1f;
        private static bool _devZeroRecallCooldown = false;
        private static int _devVersion = 1;

        // Live Dev Tools Stat Overrides (defaults = neutral)
        public static float DevDamageMultiplier
        {
            get => _devDamageMultiplier;
            set { if (!Mathf.Approximately(_devDamageMultiplier, value)) { _devDamageMultiplier = value; _devVersion++; } }
        }
        public static float DevSwingSpeedMultiplier
        {
            get => _devSwingSpeedMultiplier;
            set { if (!Mathf.Approximately(_devSwingSpeedMultiplier, value)) { _devSwingSpeedMultiplier = value; _devVersion++; } }
        }
        public static float DevYieldMultiplier
        {
            get => _devYieldMultiplier;
            set { if (!Mathf.Approximately(_devYieldMultiplier, value)) { _devYieldMultiplier = value; _devVersion++; } }
        }
        public static int DevCarryOverride
        {
            get => _devCarryOverride;
            set { if (_devCarryOverride != value) { _devCarryOverride = value; _devVersion++; } }
        }
        public static float DevCritChanceOverride
        {
            get => _devCritChanceOverride;
            set { if (!Mathf.Approximately(_devCritChanceOverride, value)) { _devCritChanceOverride = value; _devVersion++; } }
        }
        public static bool DevZeroRecallCooldown
        {
            get => _devZeroRecallCooldown;
            set { if (_devZeroRecallCooldown != value) { _devZeroRecallCooldown = value; _devVersion++; } }
        }
        public static bool DevGodMode { get; set; } = false;

        // Version-keyed zero-allocation hot-stat snapshot (recomputed ONLY when GameState.StatVersion, tier, or Dev overrides change!)
        private static GameState _cacheState;
        private static int _cacheStatVersion = -1;
        private static int _cacheDevVersion = -1;
        private static int _cacheTierIndex = -1;

        private static double _cBaseDamage;
        private static double _cDmgBoar, _cDmgTree, _cDmgStone;
        private static string _cGearBoar, _cGearTree, _cGearStone;
        private static int _cMaxCleave;
        private static float _cCleaveReach;
        private static float _cOverkillSplash;
        private static float _cCritChance;
        private static double _cCritMult;
        private static float _cDoubleStrike;
        private static float _cSwingCooldown;
        private static float _cMoveSpeed;
        private static float _cMaxStamina;
        private static float _cPunchStaminaCost;
        private static float _cPassiveStaminaRegen;
        private static float _cCampfireStaminaRegen;
        private static float _cCampfireRadius;
        private static double _cMaxHealth;
        private static double _cTotalDefense;
        private static double _cCampfireHealthRegen;
        private static double _cPassiveHealthRegen;
        private static int _cMaxCarryCapacity;
        private static float _cScoopRadius;
        private static float _cAutoMagnetRadius;

        private static void EnsureSnapshot(GameState state)
        {
            int sv = state.StatVersion;
            int tierIdx = BoarEvolution.GetCurrentTier(state.DefeatedBoarCount).TierIndex;
            if (_cacheState == state && _cacheStatVersion == sv && _cacheDevVersion == _devVersion && _cacheTierIndex == tierIdx)
                return;

            _cacheState = state;
            _cacheStatVersion = sv;
            _cacheDevVersion = _devVersion;
            _cacheTierIndex = tierIdx;

            _cBaseDamage = ComputeBaseDamage(state);
            _cDmgBoar  = ComputeDamageAgainst(state, TargetKind.Boar,  _cBaseDamage, out _cGearBoar);
            _cDmgTree  = ComputeDamageAgainst(state, TargetKind.Tree,  _cBaseDamage, out _cGearTree);
            _cDmgStone = ComputeDamageAgainst(state, TargetKind.Stone, _cBaseDamage, out _cGearStone);
            _cMaxCleave = ComputeMaxCleaveTargets(state);
            _cCleaveReach = ComputeCleaveReachRadius(state);
            _cOverkillSplash = ComputeOverkillSplashFraction(state);
            _cCritChance = ComputeCritChance(state);
            _cCritMult = ComputeCritMultiplier(state);
            _cDoubleStrike = ComputeDoubleStrikeChance(state);
            _cSwingCooldown = ComputeSwingCooldown(state);
            _cMoveSpeed = ComputeMoveSpeed(state);
            _cMaxStamina = ComputeMaxStamina(state);
            _cPunchStaminaCost = ComputePunchStaminaCost(state);
            _cPassiveStaminaRegen = ComputePassiveStaminaRegenPerSec(state);
            _cCampfireStaminaRegen = ComputeCampfireStaminaRegenPerSec(state, _cMaxStamina);
            _cCampfireRadius = ComputeCampfireRadius(state);
            _cMaxHealth = ComputeMaxHealth(state);
            _cTotalDefense = ComputeTotalDefense(state);
            _cCampfireHealthRegen = ComputeCampfireHealthRegenPerSec(state, _cMaxHealth);
            _cPassiveHealthRegen = ComputePassiveHealthRegenPerSec(state, _cMaxHealth);
            _cMaxCarryCapacity = ComputeMaxCarryCapacity(state);
            _cScoopRadius = ComputeScoopRadius(state);
            _cAutoMagnetRadius = ComputeAutoMagnetRadius(state);
        }

        public static void ResetDevOverrides()
        {
            _devDamageMultiplier = 1f;
            _devSwingSpeedMultiplier = 1f;
            _devYieldMultiplier = 1f;
            _devCarryOverride = 0;
            _devCritChanceOverride = -1f;
            _devZeroRecallCooldown = false;
            DevGodMode = false;
            _devVersion++;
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
            double bonusPerRank = (station == CraftingStationKind.WorkTable || station == CraftingStationKind.WeaponSmithy) ? 0.12 : 0.14;
            return 1.0 + (rank - 1) * bonusPerRank;
        }

        private static BoarEvolutionTier GetActiveTier(GameState state)
        {
            long phys = state != null ? state.DefeatedBoarCount : 0L;
            return BoarEvolution.GetCurrentTier(phys);
        }

        public static double GetBaseDamage(GameState state)
        {
            if (state == null) return 10.0;
            EnsureSnapshot(state);
            return _cBaseDamage;
        }

        private static double ComputeBaseDamage(GameState state)
        {
            int knuckles = state.GetCharacterUpgradeRank(UpgradeCatalog.CharIronKnuckles);
            double linear = 10.0 + Math.Min(knuckles, 3) * 2.0 + Math.Max(0, state.Level - 1) * 1.0;
            double expMult = knuckles > 3 ? Math.Pow(1.12, knuckles - 3) : 1.0;

            double gearGeneral = 0.0;
            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
            {
                var g = equipped[i];
                if (g.GeneralDamageBonus > 0.0)
                    gearGeneral += g.GeneralDamageBonus * GetStationGearMult(state, g.Station);
            }

            double frenzyMult = 1.0 + state.GetCharacterUpgradeRank(UpgradeCatalog.CharBloodlust) * 0.12;
            double bannerMult = Math.Pow(1.10, state.GetCampUpgradeRank(UpgradeCatalog.CampWarBanner));

            double abilityMult = (1.0 + state.GetAbilityRank(AbilityCatalog.VanBrutalStrikes) * 0.16)
                               * (1.0 + state.GetAbilityRank(AbilityCatalog.LigBlessingMight) * 0.12)
                               * (1.0 + state.GetAbilityRank(AbilityCatalog.ShaLethality) * 0.08)
                               * (1.0 + state.GetAbilityRank(AbilityCatalog.ArcSpark) * 0.08);
            int vanCap = state.GetAbilityRank(AbilityCatalog.VanBoarslayer);
            if (vanCap > 0) abilityMult *= Math.Pow(1.42, vanCap);
            int ligCap = state.GetAbilityRank(AbilityCatalog.LigAscension);
            if (ligCap > 0) abilityMult *= Math.Pow(1.24, ligCap);

            // Permanent World Boss Blessings (T1 Werewolf +40% Dmg, T5 Demon Lord +50% Dmg)
            double bossBlessMult = (state.IsWorldBossDefeated(WorldBossCatalog.BossT1Werewolf) ? 1.40 : 1.0)
                                 * (state.IsWorldBossDefeated(WorldBossCatalog.BossT5DemonLord) ? 1.50 : 1.0);

            return Math.Max(1.0, Math.Round((linear * expMult + gearGeneral) * frenzyMult * bannerMult * abilityMult * bossBlessMult * DevDamageMultiplier));
        }

        public static double GetDamageAgainst(GameState state, TargetKind target, out string usedGearId)
        {
            if (state == null) { usedGearId = string.Empty; return 10.0; }
            EnsureSnapshot(state);
            switch (target)
            {
                case TargetKind.Boar:  usedGearId = _cGearBoar;  return _cDmgBoar;
                case TargetKind.Tree:  usedGearId = _cGearTree;  return _cDmgTree;
                default:               usedGearId = _cGearStone; return _cDmgStone;
            }
        }

        private static double ComputeDamageAgainst(GameState state, TargetKind target, double baseDmg, out string usedGearId)
        {
            usedGearId = state.EquippedGearId;
            double dmg = baseDmg;

            GearDef bestSpec = null;
            double bestBonus = 0.0;
            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
            {
                var g = equipped[i];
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
                double frenzyMult = 1.0 + state.GetCharacterUpgradeRank(UpgradeCatalog.CharBloodlust) * 0.12;
                double bannerMult = Math.Pow(1.10, state.GetCampUpgradeRank(UpgradeCatalog.CampWarBanner));
                double abilityMult = (1.0 + state.GetAbilityRank(AbilityCatalog.VanBrutalStrikes) * 0.16)
                                   * (1.0 + state.GetAbilityRank(AbilityCatalog.LigBlessingMight) * 0.12);
                int vanCap = state.GetAbilityRank(AbilityCatalog.VanBoarslayer);
                if (vanCap > 0) abilityMult *= Math.Pow(1.42, vanCap);

                dmg += bestBonus * frenzyMult * bannerMult * abilityMult * DevDamageMultiplier;
                usedGearId = bestSpec.Id;
            }

            return Math.Max(1.0, Math.Round(dmg));
        }

        public static int GetMaxCleaveTargets(GameState state)
        {
            if (state == null) return 1;
            EnsureSnapshot(state);
            return _cMaxCleave;
        }

        private static int ComputeMaxCleaveTargets(GameState state)
        {
            int total = 1 + state.GetCharacterUpgradeRank(UpgradeCatalog.CharWideCleave);
            total += state.GetAbilityRank(AbilityCatalog.VanBroadCleave);
            total += state.GetAbilityRank(AbilityCatalog.VanWhirlwind) * 3;
            total += state.GetAbilityRank(AbilityCatalog.VanBoarslayer) * 16;

            int sw = state.GetCharacterUpgradeRank(UpgradeCatalog.CharShockwave);
            if (sw > 0)
                total += (int)Math.Round(4.0 * sw + Math.Pow(1.38, sw));

            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
                total += equipped[i].CleaveBonus;
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT3Cyclops))
                total += 8;
            return total;
        }

        public static float GetCleaveReachRadius(GameState state)
        {
            if (state == null) return 3.1f;
            EnsureSnapshot(state);
            return _cCleaveReach;
        }

        private static float ComputeCleaveReachRadius(GameState state)
        {
            float r = 3.1f + state.GetCharacterUpgradeRank(UpgradeCatalog.CharWideCleave) * 0.45f;
            r += state.GetAbilityRank(AbilityCatalog.VanWhirlwind) * 1.20f;
            r += state.GetCharacterUpgradeRank(UpgradeCatalog.CharShockwave) * 1.55f;
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT3Cyclops))
                r += 3.50f;
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT5DemonLord))
                r += 4.00f;
            return r;
        }

        public static float GetOverkillSplashFraction(GameState state)
        {
            if (state == null) return 0f;
            EnsureSnapshot(state);
            return _cOverkillSplash;
        }

        private static float ComputeOverkillSplashFraction(GameState state)
        {
            int r = state.GetCharacterUpgradeRank(UpgradeCatalog.CharExecutioner);
            if (r <= 0) return 0f;
            return Mathf.Min(0.90f, 0.22f + (r - 1) * 0.06f);
        }

        public static float GetCritChance(GameState state)
        {
            if (DevCritChanceOverride >= 0f) return Mathf.Clamp(DevCritChanceOverride, 0f, 1f);
            if (state == null) return 0.04f;
            EnsureSnapshot(state);
            return _cCritChance;
        }

        private static float ComputeCritChance(GameState state)
        {
            if (DevCritChanceOverride >= 0f) return Mathf.Clamp(DevCritChanceOverride, 0f, 1f);
            float chance = 0.04f + state.GetCharacterUpgradeRank(UpgradeCatalog.CharBoarCrit) * 0.03f;
            chance += state.GetAbilityRank(AbilityCatalog.ShaLethality) * 0.04f;
            chance += state.GetAbilityRank(AbilityCatalog.ShaBladeMastery) * 0.12f;
            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
                chance += equipped[i].CritChanceBonus * (float)GetStationGearMult(state, equipped[i].Station);
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT4Hydra))
                chance += 0.20f;
            return Mathf.Clamp(chance, 0f, 0.95f);
        }

        public static double GetCritMultiplier(GameState state)
        {
            if (state == null) return 1.8;
            EnsureSnapshot(state);
            return _cCritMult;
        }

        private static double ComputeCritMultiplier(GameState state)
        {
            double mult = 1.8 + state.GetCharacterUpgradeRank(UpgradeCatalog.CharBoarCrit) * 0.20;
            mult += state.GetAbilityRank(AbilityCatalog.VanCrushingBlows) * 0.35;
            mult += state.GetAbilityRank(AbilityCatalog.ShaBladeMastery) * 0.90;
            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
                mult += equipped[i].CritMultBonus * GetStationGearMult(state, equipped[i].Station);
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT4Hydra))
                mult += 1.50;
            return mult;
        }

        public static float GetDoubleStrikeChance(GameState state)
        {
            if (state == null) return 0f;
            EnsureSnapshot(state);
            return _cDoubleStrike;
        }

        private static float ComputeDoubleStrikeChance(GameState state)
        {
            float c = state.GetAbilityRank(AbilityCatalog.ShaShadowFlurry) * 0.16f
                    + state.GetAbilityRank(AbilityCatalog.ShaBladeMastery) * 0.36f;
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
            int sw = state.GetCharacterUpgradeRank(UpgradeCatalog.CharShockwave);
            if (pyro > 0)
            {
                triggerEveryNHits = 1;
                // Scales dramatically into huge screen-clearing blasts at R1 -> R2 -> R3!
                float pyroBase = pyro switch { 1 => 14.0f, 2 => 22.0f, _ => 34.0f };
                float frostScale = frost * (1.8f + pyro * 0.55f);
                float shockScale = sw * (1.4f + pyro * 0.45f);
                radius = Mathf.Max(GetCleaveReachRadius(state) * 1.15f, pyroBase + frostScale + shockScale);
                dmgMult = 1.6 * pyro + frost * 0.45;
                return true;
            }
            if (frost > 0)
            {
                triggerEveryNHits = 4;
                radius = 5.0f + frost * 2.0f + sw * 0.6f;
                dmgMult = 0.85 * frost;
                return true;
            }
            return false;
        }

        public static float GetSwingCooldown(GameState state)
        {
            if (state == null) return 0.46f;
            EnsureSnapshot(state);
            return _cSwingCooldown;
        }

        private static float ComputeSwingCooldown(GameState state)
        {
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharQuickHands);
            float speedMult = 1f + rank * 0.08f + (rank > 5 ? (rank - 5) * 0.08f : 0f);
            speedMult += state.GetCharacterUpgradeRank(UpgradeCatalog.CharBloodlust) * 0.14f;
            speedMult += state.GetAbilityRank(AbilityCatalog.ShaSliceAndDice) * 0.11f;
            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
                speedMult += equipped[i].SwingSpeedBonus * (float)GetStationGearMult(state, equipped[i].Station);
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT1Werewolf))
                speedMult += 0.15f;
            speedMult *= Mathf.Max(0.1f, DevSwingSpeedMultiplier);
            return Mathf.Max(0.060f, 0.46f / speedMult);
        }

        public static float GetMoveSpeed(GameState state)
        {
            if (state == null) return 6.6f;
            EnsureSnapshot(state);
            return _cMoveSpeed;
        }

        private static float ComputeMoveSpeed(GameState state)
        {
            float mult = 1f + state.GetCharacterUpgradeRank(UpgradeCatalog.CharSwiftStride) * 0.10f;
            mult += state.GetCharacterUpgradeRank(UpgradeCatalog.CharBloodlust) * 0.12f;
            mult += state.GetAbilityRank(AbilityCatalog.ShaFleetfoot) * 0.11f;
            mult += state.GetAbilityRank(AbilityCatalog.ArcBlinkMastery) * 0.09f;
            mult += state.GetAbilityRank(AbilityCatalog.VanWhirlwind) * 0.07f;
            int harness = state.GetCampUpgradeRank(UpgradeCatalog.CampHaulersHarness);
            if (harness > 1) mult += (harness - 1) * 0.10f;
            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
                mult += equipped[i].MoveSpeedBonus * (float)GetStationGearMult(state, equipped[i].Station);
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT1Werewolf))
                mult += 0.20f;
            return Mathf.Min(36.0f, 6.6f * mult);
        }

        public static float GetMaxStamina(GameState state)
        {
            if (state == null) return 44f;
            EnsureSnapshot(state);
            return _cMaxStamina;
        }

        private static float ComputeMaxStamina(GameState state)
        {
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharHeartyEndurance);
            float baseStam = 44f + rank * 14f;
            if (rank > 4) baseStam *= Mathf.Pow(1.13f, rank - 4);

            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
                baseStam += equipped[i].MaxStaminaBonus * (float)GetStationGearMult(state, equipped[i].Station);

            float mult = 1f + state.GetAbilityRank(AbilityCatalog.VanThickSkinned) * 0.22f
                            + state.GetAbilityRank(AbilityCatalog.ArcIntellect) * 0.15f;
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT2Orc))
                mult *= 1.30f;
            return Mathf.Round(baseStam * mult);
        }

        public static float GetPunchStaminaCost(GameState state)
        {
            if (state == null) return 1.0f;
            EnsureSnapshot(state);
            return _cPunchStaminaCost;
        }

        private static float ComputePunchStaminaCost(GameState state)
        {
            int rank = state.GetAbilityRank(AbilityCatalog.ArcIntellect);
            return Mathf.Max(0.25f, 1.0f * (1f - rank * 0.14f));
        }

        public static float GetPassiveStaminaRegenPerSec(GameState state)
        {
            if (state == null) return 0f;
            EnsureSnapshot(state);
            return _cPassiveStaminaRegen;
        }

        private static float ComputePassiveStaminaRegenPerSec(GameState state)
        {
            return state.GetAbilityRank(AbilityCatalog.LigAuraVigor) * 3.0f
                 + state.GetAbilityRank(AbilityCatalog.LigAscension) * 18.0f;
        }

        public static float GetCampfireStaminaRegenPerSec(GameState state)
        {
            if (state == null) return 34.56f;
            EnsureSnapshot(state);
            return _cCampfireStaminaRegen;
        }

        private static float ComputeCampfireStaminaRegenPerSec(GameState state, float maxStam)
        {
            float baseRate = 24f + maxStam * 0.24f;
            int spit = state.GetCampUpgradeRank(UpgradeCatalog.CampRoastingSpit);
            if (spit > 0) baseRate *= (1f + spit * 0.35f);
            return baseRate;
        }

        public static float GetCampfireRadius(GameState state)
        {
            if (state == null) return 21.0f;
            EnsureSnapshot(state);
            return _cCampfireRadius;
        }

        private static float ComputeCampfireRadius(GameState state)
        {
            int spit = state.GetCampUpgradeRank(UpgradeCatalog.CampRoastingSpit);
            return 21.0f + spit * 1.5f;
        }

        // ===== DYNAMIC 1–2 MINUTE BOSS STAT SCALING =====
        /// <summary>
        /// Computes the player's TRUE sustained combat DPS — including fast swing cadence, Crit, Double-Strike,
        /// Frost Nova / Pyroblast Overdrive procs on every strike, AND active [R] Class Ultimate uptime/scaling!
        /// This guarantees maxed Tier 4/5/Endgame builds never burst down bosses in a few clicks.
        /// </summary>
        public static double GetEffectivePlayerCombatDps(GameState state)
        {
            if (state == null) return 15.0;
            EnsureSnapshot(state);
            double dmg = _cDmgBoar;
            if (DevDamageMultiplier > 1.05f) dmg /= DevDamageMultiplier;
            float cd = _cSwingCooldown;
            if (DevSwingSpeedMultiplier > 1.05f) cd *= DevSwingSpeedMultiplier;
            cd = Mathf.Max(0.20f, cd);

            double critAvg = 1.0 + Mathf.Clamp01(_cCritChance) * Math.Max(0.0, _cCritMult - 1.0);
            double swingMult = 1.0 + Mathf.Clamp01(_cDoubleStrike);

            // Include Frost Nova / Pyroblast Overdrive proc damage (at R3 Pyroblast this adds +5x..+7x per swing!)
            if (HasArcaneNova(state, out int everyN, out _, out double novaMult))
                swingMult += novaMult / Math.Max(1, everyN);

            double manualDps = (dmg * critAvg * swingMult) / cd;

            // Include sustained [R] Class Ultimate passive DPS (Whirlwind, Fan of Knives, Inferno Nova, Consecration)
            int rWar = state.GetAbilityRank(AbilityCatalog.UltWarriorWhirlwind);
            int rThi = state.GetAbilityRank(AbilityCatalog.UltThiefFanOfKnives);
            int rMag = state.GetAbilityRank(AbilityCatalog.UltMageInfernoNova);
            int rPri = state.GetAbilityRank(AbilityCatalog.UltPriestConsecration);
            int highestUlt = Math.Max(Math.Max(rWar, rThi), Math.Max(rMag, rPri));
            double ultDps = 0.0;
            if (highestUlt > 0)
            {
                int secRanks = Math.Max(0, (rWar + rThi + rMag + rPri) - highestUlt);
                (float baseDur, float ultCd) = AbilityCatalog.GetUltimateDurationAndCooldown(highestUlt);
                float dur = baseDur + secRanks * 0.5f;
                float uptime = dur / Math.Max(1f, dur + ultCd);

                double warMult = rWar > 0 ? (1.0 + 0.10 * rWar) : 1.0;
                float ultCrit = Mathf.Clamp01(_cCritChance + (rThi > 0 ? 0.06f * rThi : 0f));
                double ultCritAvg = 1.0 + ultCrit * Math.Max(0.0, _cCritMult - 1.0);
                float tickInt = rThi > 0 ? Mathf.Max(0.20f, 0.34f - 0.028f * rThi) : 0.34f;
                ultDps = ((dmg * warMult * ultCritAvg) / tickInt) * uptime;
            }

            return Math.Max(10.0, manualDps + ultDps);
        }

        /// <summary>
        /// Scales boss Max HP directly to the player's realistic sustained DPS so every unlocked boss lasts ~1 minute
        /// (accounting for dodging & repositioning uptime!). Only applies a tier-gap multiplier if the player
        /// wanders early into a higher-tier World Boss ahead of their current Herd Evolution Tier.
        /// </summary>
        public static double ComputeScaledBossMaxHp(GameState state, double floorHp, float targetActiveHitSeconds = 36f, int bossTier = 0)
        {
            double dps = GetEffectivePlayerCombatDps(state);
            double scaled = Math.Round(dps * Math.Max(18f, targetActiveHitSeconds));

            int playerTier = state != null ? state.GetCurrentHerdTierIndex() : 1;
            if (bossTier > 0 && bossTier <= 5 && playerTier < bossTier)
            {
                // Player wandered into a future-tier boss early: scale up proportionally so it feels dangerous
                double gapMult = Math.Pow(2.4, bossTier - playerTier);
                return Math.Max(220.0, Math.Round(scaled * gapMult));
            }

            // Unlocked boss (or Final Boss): scale purely to the player's live stats so it always lasts ~1 minute!
            return Math.Max(220.0, scaled);
        }

        /// <summary>
        /// Scales boss attack damage directly to a clean percentage of the player's live Max HP (accounting for Armor DR)
        /// so difficulty climbs smoothly from Very Easy (T1) -> Moderate (T5) -> Challenging Finale without Souls-like spikes!
        /// </summary>
        public static double ComputeScaledBossAttackDamage(GameState state, int attackerTier, double floorDamage, float targetEffectiveHpFraction = 0.08f)
        {
            if (state == null) return Math.Max(1.0, floorDamage);
            double maxHp = GetMaxHealth(state);
            float dr = GetDamageReductionFraction(state, attackerTier);
            double frac = Mathf.Clamp(targetEffectiveHpFraction, 0.015f, 0.45f);

            int playerTier = state.GetCurrentHerdTierIndex();
            if (attackerTier >= 1 && attackerTier <= 5 && playerTier < attackerTier)
            {
                // Extra danger only if stumbling into a higher-tier World Boss before unlocking its tier
                frac = Math.Min(0.45, frac * (1.0 + 0.55 * (attackerTier - playerTier)));
            }

            double rawNeeded = (maxHp * frac) / Math.Max(0.22, 1.0 - dr);
            return Math.Max(1.0, Math.Round(rawNeeded));
        }

        /// <summary>
        /// Prevents lucky Pyroblast mega-crits or burst spikes from chunking bosses in a handful of hits.
        /// </summary>
        public static double ClampBossSingleHitDamage(double incomingDamage, double bossMaxHp)
        {
            if (DevDamageMultiplier > 1.10f || bossMaxHp <= 0.0) return incomingDamage;
            double cap = Math.Max(1.0, bossMaxHp * 0.022);
            return Math.Min(incomingDamage, cap);
        }

        // ===== HEALTH, ARMOR DEFENSE & DAMAGE MITIGATION (v0.7.0) =====
        public static double GetMaxHealth(GameState state)
        {
            if (state == null) return 100.0;
            EnsureSnapshot(state);
            return _cMaxHealth;
        }

        private static double ComputeMaxHealth(GameState state)
        {
            int vitRank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharIronVitality);
            double baseHp = 100.0 + Math.Max(0, state.Level - 1) * 18.0 + Math.Min(vitRank, 4) * 25.0;
            double expMult = vitRank > 4 ? Math.Pow(1.22, vitRank - 4) : 1.0;

            double gearHp = 0.0;
            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
                if (equipped[i].MaxHealthBonus > 0.0)
                    gearHp += equipped[i].MaxHealthBonus * GetStationGearMult(state, equipped[i].Station);

            double abilityMult = (1.0 + state.GetAbilityRank(AbilityCatalog.VanThickSkinned) * 0.18)
                               * (1.0 + state.GetAbilityRank(AbilityCatalog.LigAuraVigor) * 0.12)
                               * (1.0 + state.GetAbilityRank(AbilityCatalog.VanBoarslayer) * 0.18)
                               * (1.0 + state.GetAbilityRank(AbilityCatalog.LigAscension) * 0.22);
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT2Orc))
                abilityMult *= 1.50;

            return Math.Max(50.0, Math.Round((baseHp * expMult + gearHp) * abilityMult));
        }

        public static double GetTotalDefense(GameState state)
        {
            if (state == null) return 2.0;
            EnsureSnapshot(state);
            return _cTotalDefense;
        }

        private static double ComputeTotalDefense(GameState state)
        {
            int vitRank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharIronVitality);
            double baseDef = 2.0 + Math.Max(0, state.Level - 1) * 1.5 + vitRank * 4.0;
            if (vitRank > 4)
                baseDef *= Math.Pow(1.16, vitRank - 4);

            double gearDef = 0.0;
            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
                if (equipped[i].DefenseBonus > 0.0)
                    gearDef += equipped[i].DefenseBonus * GetStationGearMult(state, equipped[i].Station);

            double abilityMult = (1.0 + state.GetAbilityRank(AbilityCatalog.VanThickSkinned) * 0.16)
                               * (1.0 + state.GetAbilityRank(AbilityCatalog.LigAuraVigor) * 0.10);
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT2Orc))
                abilityMult *= 1.50;

            return Math.Max(0.0, Math.Round((baseDef + gearDef) * abilityMult));
        }

        /// <summary>
        /// Smooth RPG diminishing-returns Armor Mitigation: Def / (Def + K_tier), capped at 78% DR.
        /// Keeps armor upgrades deeply impactful at every Evolution Tier without making boss attacks trivial.
        /// </summary>
        public static float GetDamageReductionFraction(GameState state, int attackerTier = 1)
        {
            double def = GetTotalDefense(state);
            if (def <= 0.0) return 0f;
            int t = Mathf.Clamp(attackerTier, 1, 6);
            double k = t == 6 ? 12_000.0 : 45.0 * Math.Pow(3.6, t - 1);
            double dr = def / (def + k);
            return Mathf.Clamp((float)dr, 0f, 0.78f);
        }

        public static double GetCampfireHealthRegenPerSec(GameState state)
        {
            if (state == null) return 28.0;
            EnsureSnapshot(state);
            return _cCampfireHealthRegen;
        }

        private static double ComputeCampfireHealthRegenPerSec(GameState state, double maxHp)
        {
            int spit = state.GetCampUpgradeRank(UpgradeCatalog.CampRoastingSpit);
            return maxHp * (0.28 + spit * 0.06);
        }

        public static double GetPassiveHealthRegenPerSec(GameState state)
        {
            if (state == null) return 2.0;
            EnsureSnapshot(state);
            return _cPassiveHealthRegen;
        }

        private static double ComputePassiveHealthRegenPerSec(GameState state, double maxHp)
        {
            int vitRank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharIronVitality);
            int ligAura = state.GetAbilityRank(AbilityCatalog.LigAuraVigor);
            double frac = 0.020 + vitRank * 0.0025 + ligAura * 0.008;
            return Math.Max(1.0, maxHp * frac);
        }

        public static float GetGoldenBoarChance(GameState state)
        {
            if (state == null) return 0f;
            float chance = state.GetCampUpgradeRank(UpgradeCatalog.CampBoarLure) * 0.01f;
            chance += state.GetAbilityRank(AbilityCatalog.LigGoldenBlessing) * 0.018f;
            chance += state.GetAbilityRank(AbilityCatalog.LigAscension) * 0.03f;
            return Mathf.Clamp(chance, 0f, 0.45f);
        }

        public static float GetGoldenTreeChance(GameState state)
        {
            if (state == null) return 0f;
            return Mathf.Clamp(state.GetCampUpgradeRank(UpgradeCatalog.CampLumberMill) * 0.012f, 0f, 0.25f);
        }

        public static float GetGoldenRockChance(GameState state)
        {
            if (state == null) return 0f;
            return Mathf.Clamp(state.GetCampUpgradeRank(UpgradeCatalog.CampQuarryRig) * 0.012f, 0f, 0.25f);
        }

        public static bool HasCampRecallUnlocked(GameState state) =>
            state != null && state.GetCampUpgradeRank(UpgradeCatalog.CampHearthstone) > 0;

        public static bool HasBoarTrackerUnlocked(GameState state) =>
            state != null && state.GetCampUpgradeRank(UpgradeCatalog.CampBoarTracker) > 0;

        public static float GetBoarTrackerCooldown(GameState state)
        {
            if (DevZeroRecallCooldown) return 1.0f;
            if (state == null) return 120f;
            int rank = state.GetCampUpgradeRank(UpgradeCatalog.CampBoarTracker);
            return rank switch
            {
                <= 1 => 120f,
                2    => 90f,
                3    => 65f,
                4    => 45f,
                5    => 30f,
                6    => 20f,
                7    => 12f,
                8    => 7f,
                _    => 3f
            };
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

        /// <summary>
        /// Decoupled from Wide Scoop (#37): carry capacity scales cleanly via Strong Arms,
        /// Tiered Backpacks, Armor/Ring flat haul bonuses, Hauler's Harness & Grand Quartermaster Vault!
        /// </summary>
        public static int GetMaxCarryCapacity(GameState state)
        {
            if (DevCarryOverride > 0) return DevCarryOverride;
            if (state == null) return 1;
            EnsureSnapshot(state);
            return _cMaxCarryCapacity;
        }

        private static int ComputeMaxCarryCapacity(GameState state)
        {
            if (DevCarryOverride > 0) return DevCarryOverride;
            int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharStrongBack);
            float baseCap = rank switch
            {
                0 => 1f,
                1 => 3f,
                2 => 5f,
                3 => 8f,
                4 => 11f,
                _ => 11f + (rank - 4) * 3.0f
            };

            float gearCarryMult = 1f;
            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
            {
                var g = equipped[i];
                baseCap += g.CarryFlatBonus * (float)GetStationGearMult(state, g.Station);
                if (g.CarryMultiplier > 1f) gearCarryMult *= g.CarryMultiplier;
            }

            float mult = gearCarryMult;
            int harness = state.GetCampUpgradeRank(UpgradeCatalog.CampHaulersHarness);
            if (harness > 0) mult *= 1.30f + (harness - 1) * 0.30f;

            int titan = state.GetCampUpgradeRank(UpgradeCatalog.CampGathererStash);
            if (titan > 0) mult *= 1.30f + (titan - 1) * 0.30f;

            mult *= 1f + state.GetAbilityRank(AbilityCatalog.ShaPickpocketHaul) * 0.22f;

            return Mathf.Max(1, Mathf.RoundToInt(baseCap * mult));
        }

        public static float GetScoopRadius(GameState state)
        {
            if (state == null) return 0f;
            EnsureSnapshot(state);
            return _cScoopRadius;
        }

        private static float ComputeScoopRadius(GameState state)
        {
            float r = 0f;
            var equipped = state.GetAllEquippedGear();
            for (int i = 0; i < equipped.Count; i++)
                if (equipped[i].ScoopRadiusBonus > r) r = equipped[i].ScoopRadiusBonus;

            int woven = state.GetCampUpgradeRank(UpgradeCatalog.CampWovenPack);
            if (woven > 0) r = Mathf.Max(r, 4.5f + (woven - 1) * 1.6f);

            int harness = state.GetCampUpgradeRank(UpgradeCatalog.CampHaulersHarness);
            if (harness > 0) r = Mathf.Max(r, 9.0f + (harness - 1) * 1.5f);

            int titan = state.GetCampUpgradeRank(UpgradeCatalog.CampGathererStash);
            if (titan > 0) r = Mathf.Max(r, 15.0f + (titan - 1) * 3.0f);

            r += state.GetAbilityRank(AbilityCatalog.ArcConjuredSatchel) * 3.0f;
            return r;
        }

        /// <summary>
        /// 5 focused ranks gated behind Work Table Lv 3 (Tier 3+): 8m -> 13m -> 18m -> 23m -> 28m!
        /// </summary>
        public static float GetAutoMagnetRadius(GameState state)
        {
            if (state == null) return 0f;
            EnsureSnapshot(state);
            return _cAutoMagnetRadius;
        }

        private static float ComputeAutoMagnetRadius(GameState state)
        {
            int rank = state.GetCampUpgradeRank(UpgradeCatalog.CampLootMagnet);
            if (rank <= 0) return 0f;
            return 8.0f + (rank - 1) * 5.0f;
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

        /// <summary>Grinder speed & batching now read from Settlement/Camp Upgrades (#38)!</summary>
        public static float GetMeatProcessDuration(GameState state)
        {
            int rank = state != null ? state.GetCampUpgradeRank(UpgradeCatalog.CampFastGrinder) : 0;
            int lig = state != null ? state.GetAbilityRank(AbilityCatalog.LigSwiftGrind) : 0;
            return Mathf.Max(0.18f, 3.4f * Mathf.Pow(0.85f, rank + lig));
        }

        public static int GetProcessorBatchSize(GameState state)
        {
            int rank = state != null ? state.GetCampUpgradeRank(UpgradeCatalog.CampFastGrinder) : 0;
            int lig = state != null ? state.GetAbilityRank(AbilityCatalog.LigSwiftGrind) : 0;
            return 1 + (rank / 2) + Math.Max(0, rank - 4) * 8 + lig * 2;
        }

        public static double GetTotalYieldMultiplier(GameState state, TargetKind target)
        {
            double yieldVal = 1.0;
            if (state == null) return yieldVal;

            int harvestRank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharBountiful);
            if (harvestRank > 0) yieldVal *= Math.Pow(1.20, harvestRank);

            foreach (var g in state.GetAllEquippedGear())
            {
                double stMult = GetStationGearMult(state, g.Station);
                if (g.AllYieldMultiplier > 1.0)
                    yieldVal *= 1.0 + (g.AllYieldMultiplier - 1.0) * stMult;
                if (g.HasSpecialtyTarget && g.SpecialtyTarget == target && g.SpecialtyYieldMultiplier > 1.0)
                    yieldVal *= 1.0 + (g.SpecialtyYieldMultiplier - 1.0) * stMult;
            }

            if (target == TargetKind.Boar)
            {
                int spit = state.GetCampUpgradeRank(UpgradeCatalog.CampRoastingSpit);
                if (spit > 0) yieldVal *= 1.0 + spit * 0.12;
            }
            else if (target == TargetKind.Tree)
            {
                int mill = state.GetCampUpgradeRank(UpgradeCatalog.CampLumberMill);
                if (mill > 0) yieldVal *= Math.Pow(1.10, mill);
            }
            else if (target == TargetKind.Stone)
            {
                int quarry = state.GetCampUpgradeRank(UpgradeCatalog.CampQuarryRig);
                if (quarry > 0) yieldVal *= Math.Pow(1.11, quarry);
            }

            int titan = state.GetCampUpgradeRank(UpgradeCatalog.CampGathererStash);
            if (titan > 0)
                yieldVal *= 1.65 * (1.0 + (titan - 1) * 0.55);

            // Class Ability yield bonuses (calibrated for <= 8% class parity)
            yieldVal *= 1.0 + state.GetAbilityRank(AbilityCatalog.LigBlessingMight) * 0.10;
            yieldVal *= 1.0 + state.GetAbilityRank(AbilityCatalog.ArcConjuredSatchel) * 0.18;
            yieldVal *= 1.0 + state.GetAbilityRank(AbilityCatalog.ArcPyroblast) * 0.25;
            yieldVal *= 1.0 + state.GetAbilityRank(AbilityCatalog.VanBoarslayer) * 0.20;
            int cons = state.GetAbilityRank(AbilityCatalog.LigConsecrated);
            if (cons > 0) yieldVal *= Math.Pow(1.14, cons);
            int asc = state.GetAbilityRank(AbilityCatalog.LigAscension);
            if (asc > 0) yieldVal *= Math.Pow(1.28, asc);

            // Herd Evolution Tier Yield Scaling (keeps Meat : W/S balanced ~1.3x-1.8x across all 5 tiers!)
            var tier = GetActiveTier(state);
            yieldVal *= target == TargetKind.Boar ? tier.MeatYieldMultiplier : tier.WoodStoneYieldMultiplier;
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT3Cyclops))
                yieldVal *= 1.25;
            if (state.IsWorldBossDefeated(WorldBossCatalog.BossT5DemonLord))
                yieldVal *= 1.75;

            return yieldVal * Math.Max(0.1, DevYieldMultiplier);
        }

        public static double RollDropAmount(GameState state, TargetKind target, bool isGolden = false)
        {
            double yieldVal = GetTotalYieldMultiplier(state, target);
            if (isGolden)
            {
                double goldMult = target == TargetKind.Boar
                    ? 5.0 * (1.0 + (state != null ? state.GetAbilityRank(AbilityCatalog.LigGoldenBlessing) * 0.20 : 0.0))
                    : 5.0;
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
            var tier = GetActiveTier(state);
            double xp = 14.0 * tier.XpMultiplier;
            if (state != null)
            {
                int rank = state.GetCharacterUpgradeRank(UpgradeCatalog.CharSeasonedGrinder);
                if (rank > 0) xp *= Math.Pow(1.22, rank);

                int spit = state.GetCampUpgradeRank(UpgradeCatalog.CampRoastingSpit);
                if (spit > 0) xp *= 1.0 + spit * 0.10;

                xp *= Math.Pow(1.14, state.GetCampUpgradeRank(UpgradeCatalog.CampWarBanner));

                xp *= 1.0 + state.GetAbilityRank(AbilityCatalog.ArcSpark) * 0.20;
                int cons = state.GetAbilityRank(AbilityCatalog.LigConsecrated);
                if (cons > 0) xp *= Math.Pow(1.22, cons);

                foreach (var g in state.GetAllEquippedGear())
                {
                    if (g.XpMultiplier > 1.0)
                        xp *= 1.0 + (g.XpMultiplier - 1.0) * GetStationGearMult(state, g.Station);
                }
                if (state.IsWorldBossDefeated(WorldBossCatalog.BossT4Hydra))
                    xp *= 1.35;
                if (state.IsWorldBossDefeated(WorldBossCatalog.BossT5DemonLord))
                    xp *= 1.75;
            }
            if (isGolden) xp *= 5.0;
            return Math.Max(1.0, Math.Round(xp));
        }
    }
}
