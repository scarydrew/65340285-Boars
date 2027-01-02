using System;
using System.Collections.Generic;
using UnityEngine;

namespace Incremental.Tuning
{
    [Serializable]
    public sealed class HeroAnimTuning
    {
        public float globalAnimSpeed = 1.0f;
        public float stepFreq = 2.6f;
        public float locomotionSpeedMult = 1.0f;

        // 3-Hit Weapon Swing
        public float weaponSwingSpeedMult = 1.0f;
        public float weaponSwingMinDur = 0.22f;
        public float weaponSwingMaxDur = 0.58f;

        // Bare-Handed Boxing Punch IK
        public float punchDurationScale = 1.0f;
        public float punchReachZ = 0.98f;
        public float punchHeightY = 1.38f;
        public float punchSpreadX = 0.08f;
        public float punchStartX = 0.28f;
        public float punchStartY = 1.16f;
        public float punchStartZ = -0.06f;
        public float punchElbowFlareX = 0.26f;
        public float punchElbowHeightY = 1.24f;
        public float punchTorsoYawDeg = 22.0f;
        public float punchForwardPitchDeg = 6.0f;

        // Carry, Pickup & Toss IK
        public float carryAnchorOffsetX = 0.0f;
        public float carryAnchorOffsetY = 0.0f;
        public float carryAnchorOffsetZ = 0.0f;
        public float carryHandSpreadX = 0.22f;
        public float carryHandOffsetY = -0.05f;
        public float carryWalkBobAmp = 0.025f;
        public float pickupCrouchY = -0.12f;
        public float pickupPitchDeg = 14.0f;
        public float tossHeaveHeight = 0.36f;
        public float tossHeaveForward = 0.34f;

        // Land Squash
        public float landSquashWidth = 0.07f;
        public float landSquashHeight = 0.10f;
        public float landSquashDuration = 0.14f;
    }

    [Serializable]
    public sealed class HeroProportionTuning
    {
        public float overallScale = 1.0f;
        public float widthScale = 1.0f;
        public float heightScale = 1.0f;
        public float depthScale = 1.0f;

        public float headScale = 1.0f;
        public float neckScale = 1.0f;
        public float chestWidth = 1.0f;
        public float chestHeight = 1.0f;
        public float chestDepth = 1.0f;
        public float shoulderWidth = 1.0f;
        public float upperArmScale = 1.0f;
        public float forearmScale = 1.0f;
        public float handScale = 1.0f;
        public float hipsScale = 1.0f;
        public float thighScale = 1.0f;
        public float calfScale = 1.0f;
        public float footScale = 1.0f;
    }

    [Serializable]
    public sealed class WeaponGripOverride
    {
        public string weaponKey = "";
        public float posX;
        public float posY;
        public float posZ;
        public float rotX;
        public float rotY;
        public float rotZ;
        public float scale = 1.0f;
    }

    [Serializable]
    public sealed class EquipmentOffsetTuning
    {
        // Active hand-weapon offset (or quick global tweak on top of per-weapon override)
        public float weaponPosX;
        public float weaponPosY;
        public float weaponPosZ;
        public float weaponRotX;
        public float weaponRotY;
        public float weaponRotZ;
        public float weaponScale = 1.0f;

        // Backpack offset
        public float backpackPosX;
        public float backpackPosY;
        public float backpackPosZ;
        public float backpackRotX;
        public float backpackRotY;
        public float backpackRotZ;
        public float backpackScale = 1.0f;

        // Helmet / HeadArmorRoot offset
        public float helmetPosX;
        public float helmetPosY;
        public float helmetPosZ;
        public float helmetRotX;
        public float helmetRotY;
        public float helmetRotZ;
        public float helmetScale = 1.0f;

        // Per-weapon saved overrides (matched by GameObject name like "Tool_StoneAxe", "Weapon_BladeOfBoars", etc.)
        public List<WeaponGripOverride> weaponOverrides = new List<WeaponGripOverride>();
    }

    [Serializable]
    public sealed class BoarTierTuning
    {
        public int tierIndex = 1;
        public float visualScale = 0.68f;
        public float widthX = 1.0f;
        public float heightY = 1.0f;
        public float lengthZ = 1.0f;
        public float tintR = 1.0f;
        public float tintG = 0.96f;
        public float tintB = 0.90f;
        public float smoothness = 0.16f;
        public float emissionMult = 1.0f;
    }

    [Serializable]
    public sealed class BoarTuning
    {
        public float globalAnimSpeed = 1.0f;
        public float wanderSpeedMult = 1.0f;
        public float chaseSpeedMult = 1.0f;
        public float chargeLungeMult = 1.0f;
        public float hopHeightMult = 1.0f;
        public List<BoarTierTuning> tiers = new List<BoarTierTuning>();
    }

    [Serializable]
    public sealed class BossTuning
    {
        public float worldBossAnimSpeed = 1.0f;
        public float werewolfScale = 1.20f;
        public float orcScale = 1.35f;
        public float cyclopsScale = 1.30f;
        public float hydraScale = 1.15f;
        public float demonLordScale = 1.25f;

        public float dreadSovereignPhase1Scale = 4.80f;
        public float dreadSovereignPhase3Scale = 6.20f;
        public float dreadSovereignEyeOffsetX = 0.088f;
        public float dreadSovereignEyeOffsetY = 0.215f;
        public float dreadSovereignEyeOffsetZ = 0.072f;
        public float dreadSovereignAnimSpeed = 1.0f;
    }

    [Serializable]
    public sealed class StudioTuning
    {
        public float timeScale = 1.0f;
        public bool paused = false;
        public float cameraYaw = -24.0f;
        public float cameraPitch = 14.0f;
        public float cameraDistance = 3.8f;
        public float cameraHeightOffset = 1.15f;
        public float showcaseDistance = 2.4f;
        public float showcaseYawOffset = 155.0f;
    }

    [Serializable]
    public sealed class ModelAnimTuningData
    {
        public int schemaVersion = 1;
        public HeroAnimTuning heroAnim = new HeroAnimTuning();
        public HeroProportionTuning heroProportions = new HeroProportionTuning();
        public EquipmentOffsetTuning equipment = new EquipmentOffsetTuning();
        public BoarTuning boars = new BoarTuning();
        public BossTuning bosses = new BossTuning();
        public StudioTuning studio = new StudioTuning();

        public static ModelAnimTuningData CreateDefault()
        {
            var data = new ModelAnimTuningData();
            data.boars.tiers = new List<BoarTierTuning>
            {
                new BoarTierTuning { tierIndex = 1, visualScale = 0.68f, tintR = 1.00f, tintG = 0.96f, tintB = 0.90f, smoothness = 0.16f, emissionMult = 1.0f },
                new BoarTierTuning { tierIndex = 2, visualScale = 0.94f, tintR = 1.00f, tintG = 0.56f, tintB = 0.34f, smoothness = 0.32f, emissionMult = 1.0f },
                new BoarTierTuning { tierIndex = 3, visualScale = 1.24f, tintR = 0.54f, tintG = 0.68f, tintB = 0.86f, smoothness = 0.62f, emissionMult = 1.0f },
                new BoarTierTuning { tierIndex = 4, visualScale = 1.58f, tintR = 0.95f, tintG = 0.34f, tintB = 0.24f, smoothness = 0.48f, emissionMult = 1.0f },
                new BoarTierTuning { tierIndex = 5, visualScale = 2.00f, tintR = 0.875f, tintG = 0.047f, tintB = 0.047f, smoothness = 0.65f, emissionMult = 1.0f }
            };
            return data;
        }

        public BoarTierTuning GetBoarTier(int tierIndex)
        {
            if (boars == null || boars.tiers == null || boars.tiers.Count == 0)
                return null;
            int idx = Mathf.Clamp(tierIndex - 1, 0, boars.tiers.Count - 1);
            return boars.tiers[idx];
        }

        public WeaponGripOverride FindWeaponOverride(string weaponKey)
        {
            if (string.IsNullOrEmpty(weaponKey) || equipment == null || equipment.weaponOverrides == null)
                return null;
            for (int i = 0; i < equipment.weaponOverrides.Count; i++)
            {
                var o = equipment.weaponOverrides[i];
                if (o != null && string.Equals(o.weaponKey, weaponKey, StringComparison.OrdinalIgnoreCase))
                    return o;
            }
            return null;
        }

        public void EnsureValid()
        {
            if (heroAnim == null) heroAnim = new HeroAnimTuning();
            if (heroProportions == null) heroProportions = new HeroProportionTuning();
            if (equipment == null) equipment = new EquipmentOffsetTuning();
            if (equipment.weaponOverrides == null) equipment.weaponOverrides = new List<WeaponGripOverride>();
            if (boars == null) boars = new BoarTuning();
            if (boars.tiers == null || boars.tiers.Count < 5)
            {
                var def = CreateDefault();
                boars.tiers = def.boars.tiers;
            }
            if (bosses == null) bosses = new BossTuning();
            if (studio == null) studio = new StudioTuning();
        }
    }
}
