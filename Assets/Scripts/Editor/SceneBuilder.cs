using System.Collections.Generic;
using System.IO;
using Incremental.Core;
using Incremental.Feel;
using Incremental.Player;
using Incremental.Progression;
using Incremental.UI;
using Incremental.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Incremental.Editor
{
    public static class SceneBuilder
    {
        private const string ArtDir = "Assets/Art";
        private const string MatDir = "Assets/Art/Materials";
        private const string PrefabDir = "Assets/Art/Prefabs";
        private const string TerrainDir = "Assets/Art/Terrain";
        private const string ScenePath = "Assets/Scenes/MainCamp.unity";
        private const string VolumeProfilePath = "Assets/Art/MainCampVolumeProfile.asset";
        private const string PanelSettingsPath = "Assets/UI/PanelSettings.asset";

        // Modern Stylized 3D Hero (Stylized Warrior 02 from PaidAssets when present, auto-falling back to free GanzSe!)
        private const string PathBoarPrefab          = "Assets/Wild Boar/Prefabs/URP/Mobile/Wild_Boar.prefab";
        private const string PathPaidWarrior02Fbx    = "Assets/PaidAssets/StylizedWarrior_02/BaseMesh/SK_Warrior_02.fbx";
        private const string PathPaidW02ClothMat     = "Assets/PaidAssets/StylizedWarrior_02/Materials/M_Warrior_02_Cloth.mat";
        private const string PathPaidW02ClipIdle     = "Assets/PaidAssets/StylizedWarrior_02/Animations/AS_idle.fbx";
        private const string PathPaidW02ClipWalk     = "Assets/PaidAssets/StylizedWarrior_02/Animations/AS_walk.fbx";
        private const string PathPaidW02ClipRun      = "Assets/PaidAssets/StylizedWarrior_02/Animations/AS_run.fbx";
        private const string PathPaidW02ClipSprint   = "Assets/PaidAssets/StylizedWarrior_02/Animations/AS_run_weapon.fbx";
        private const string PathPaidW02ClipJump     = "Assets/PaidAssets/StylizedWarrior_02/Animations/AS_jump_loop.fbx";
        private const string PathPaidW02ClipAttack1  = "Assets/PaidAssets/StylizedWarrior_02/Animations/AS_attack_01.fbx";
        private const string PathPaidW02ClipAttack2  = "Assets/PaidAssets/StylizedWarrior_02/Animations/AS_attack_02.fbx";
        private const string PathPaidW02ClipAttack3  = "Assets/PaidAssets/StylizedWarrior_02/Animations/AS_attack_03.fbx";

        // Overgeared Intro Villain (Stylized Warrior 04) & Main Town Strategist NPC (Stylized Warrior 06)
        private const string PathPaidWarrior04Prefab = "Assets/PaidAssets/StylizedWarrior_04/Prefab/SK_Warrior_04.prefab";
        private const string PathPaidWarrior04Fbx    = "Assets/PaidAssets/StylizedWarrior_04/BaseMesh/SK_Warrior_04.fbx";
        private const string PathPaidW04Controller   = "Assets/PaidAssets/StylizedWarrior_04/Warrior04CinematicController.controller";
        private const string PathPaidW04ClipIdle     = "Assets/PaidAssets/StylizedWarrior_04/Animations/AS_idle_aggressive_weapon.fbx";
        private const string PathPaidW04ClipWalk     = "Assets/PaidAssets/StylizedWarrior_04/Animations/AS_walk_weapon.fbx";
        private const string PathPaidW04ClipRun      = "Assets/PaidAssets/StylizedWarrior_04/Animations/AS_run_weapon.fbx";
        private const string PathPaidW04ClipAttack1  = "Assets/PaidAssets/StylizedWarrior_04/Animations/AS_attack_01.fbx";
        private const string PathPaidW04ClipAttack2  = "Assets/PaidAssets/StylizedWarrior_04/Animations/AS_attack_02.fbx";
        private const string PathPaidW04ClipAttack3  = "Assets/PaidAssets/StylizedWarrior_04/Animations/AS_attack_03.fbx";

        private const string PathPaidWarrior06Prefab = "Assets/PaidAssets/StylizedWarrior_06/Prefab/SK_Warrior_06.prefab";
        private const string PathPaidWarrior06Fbx    = "Assets/PaidAssets/StylizedWarrior_06/BaseMesh/SK_Warrior_06.fbx";
        private const string PathPaidW06Controller   = "Assets/PaidAssets/StylizedWarrior_06/Warrior06NpcController.controller";
        private const string PathPaidW06ClipIdle     = "Assets/PaidAssets/StylizedWarrior_06/Animations/AS_idle.fbx";
        private const string PathPaidW06ClipWalk     = "Assets/PaidAssets/StylizedWarrior_06/Animations/AS_walk.fbx";
        private const string PathPaidW06ClipTalk     = "Assets/PaidAssets/StylizedWarrior_06/Animations/AS_idle_weapon.fbx";
        private const string PathPaidW06ClipCeleb    = "Assets/PaidAssets/StylizedWarrior_06/Animations/AS_attack_01.fbx";
        private const string PathFallbackNpcPrefab   = "Assets/Hodaart/StylizedCharacterCollection1/Prefabs/Man.prefab";
        private const string PathFallbackGriefer     = "Assets/RPGHero/Prefabs/RPGHeroPBR.prefab";
        private const string PathModularHeroPrefab   = "Assets/URP GanzSe Free Modular Character Pack/Prefabs/Modular Character/GanzSe Free Modular Character Update 1_1.prefab";
        private const string PathHeroController      = "Assets/Art/ModularHeroController.controller";
        private const string PathClipIdle            = "Assets/RPGHero/Animations/Idle_SwordShield.anim";
        private const string PathClipWalk            = "Assets/RPGHero/Animations/Walk_SwordShield.anim";
        private const string PathClipRun             = "Assets/RPGHero/Animations/Run_SwordShield.anim";
        private const string PathClipSprint          = "Assets/RPGHero/Animations/Sprint_SwordShield.anim";
        private const string PathClipJump            = "Assets/Hodaart/StylizedCharacterCollection1/Animations/Jump.anim";
        private const string PathClipAttack1         = "Assets/RPGHero/Animations/NormalAttack01_SwordShield.anim";
        private const string PathClipAttack2         = "Assets/RPGHero/Animations/NormalAttack02_SwordShield.anim";
        private const string PathGhibliTreePrefab    = "Assets/3D set of stylized nature - GHIBLI style/Art/Prefabs/Tree_03.prefab";
        private const string PathTreeT2DeepForest    = "Assets/ForestVision/Prefabs/Deep Forest 2.prefab";
        private const string PathTreeT7Handpainted   = "Assets/Handpainted_Forest_pack/Models/Pine_v1_1.prefab";
        private const string PathTreeT10MeadowOak    = "Assets/PolyAnarchy/MeadowLands/Prefabs/tree_oakB.prefab";
        // Owned Hivemind Stylized Forest, Rocks, Ground Foliage & Birds (.gitignored, auto-fallback to free assets on public clones!)
        private const string PathPaidTreeWildwood02  = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Tree_02.prefab";
        private const string PathPaidTreeWildwood13  = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Tree_13.prefab";
        private const string PathPaidTreeGlimvale01  = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Tree_01.prefab";
        private const string PathPaidTreeGlimvale05  = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Tree_05.prefab";
        private const string PathPaidTreeStylFir     = "Assets/HIVEMIND/OniValley/URP/Art/Prefabs/SM_Fir.prefab";
        private const string PathPaidRockWildwood04  = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Boulder_04.prefab";
        private const string PathPaidRockWildwood07  = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Boulder_07.prefab";
        private const string PathPaidRockStyl1       = "Assets/HIVEMIND/OniValley/URP/Art/Prefabs/SM_Boulder_1.prefab";
        private const string PathPaidRockStyl2       = "Assets/HIVEMIND/OniValley/URP/Art/Prefabs/SM_Boulder_2.prefab";
        private const string PathPaidGrassWildwood   = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Grass_01.prefab";
        private const string PathPaidFernStyl        = "Assets/HIVEMIND/OniValley/URP/Art/Prefabs/SM_Fern.prefab";
        private const string PathPaidFlowerYellow    = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Yellow_Flower.prefab";
        private const string PathPaidFlowerBlue      = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Blue_Flower.prefab";
        private const string PathPaidFlowerPink      = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Flowers_Pink_03.prefab";
        private const string PathPaidFlowerWhite     = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Flowers_White_03.prefab";
        private const string PathPaidSkyRaven        = "Assets/PaidAssets/Birds/Raven/SkyRaven.prefab";
        private const string PathPaidSkyPigeon       = "Assets/PaidAssets/Birds/Pigeon/SkyPigeon.prefab";
        private const string PathRockPrefab          = "Assets/3D set of stylized nature - GHIBLI style/Art/Prefabs/Rock_06.prefab";
        private const string PathRockR1Cluster       = "Assets/StylizedRocksPackFREE/Prefabs/Rocks/PF_RockPack_RockGroups_02_B.prefab";
        private const string PathRockR2Cliff         = "Assets/StylizedRocksPackFREE/Prefabs/Rocks/PF_RockPack_Cliff_07_A.prefab";
        private const string PathRockR4Boulder       = "Assets/Fristy stylize Modular Assets 2/Prefabs/Boulder 3.prefab";
        private const string PathTentPrefab          = "Assets/POLY - Medieval Camp/Prefabs/Tent_03.prefab";
        private const string PathFirepitPrefab       = "Assets/MurUp Creative/Cozy Camp/Prefabs/Firepit.prefab";
        private const string PathWoodLogPrefab       = "Assets/MurUp Creative/Cozy Camp/Prefabs/Big_Log_1.prefab";
        private const string PathChestPrefab         = "Assets/Fantasy Chests PBR/Prefabs/Mesh_Chest_01_PBR.prefab";
        private const string PathButcherStallPrefab  = "Assets/ithappy/Fantasy_FREE/Prefabs/stall_table_001.prefab";
        private const string PathBarrelsPrefab       = "Assets/Multistory Dungeons 2/Prefabs/Props/Barrels_Preset_03.prefab";
        private const string PathSupplyCratesPrefab  = "Assets/Sun_Temple/Prefabs/Props/Prop_BarrelCrates_C.prefab";
        private const string PathBannerStandMesh     = "Assets/Inguz Media Studio/The Beauty Medieval War Banners and PROPS/Meshs/Banner War C. Alone.fbx";
        private const string PathBannerFlagMesh      = "Assets/Inguz Media Studio/The Beauty Medieval War Banners and PROPS/Meshs/Flag Model 01/Flag Model 01.fbx";
        private const string PathShrineAltarPrefab   = "Assets/KatsBits-fantasy-base/Prefabs/Props/Prop.Altar.Lrg.A.prefab";
        private const string PathStoneWallPrefab     = "Assets/StoneKeep/Prefabs/Wall_c_ii.prefab";
        private const string PathHamPrefab           = "Assets/RPG Food & Drinks Pack/Assets/Prefabs/Ham.prefab";
        private const string PathSkyboxMat           = "Assets/Polyart/PolyartStudio/Farmlands/Materials/Terrain/M_Farmlands_Skybox.mat";
        private const string PathWorkBenchPrefab     = "Assets/3DForge/Fantasy_Interiors/Villages_&_Towns/Prefabs/Forge/fi_vil_forge_workbensh_large1.prefab";
        private const string PathJewelerBenchPrefab  = "Assets/3DForge/Fantasy_Interiors/Villages_&_Towns/Prefabs/Forge/fi_vil_forge_workbensh_small1.prefab";
        private const string PathWeaponRackPrefab    = "Assets/3DForge/Fantasy_Interiors/Villages_&_Towns/Prefabs/Forge/Forge_Blades/fi_vil_forge_weaponrack3_full.prefab";
        private const string PathAnvilForgePrefab    = "Assets/Daniel Mistage/Stylized Fantasy Armory/Prefabs/Extra Content/Stylized Anvil-Hammer/Stylized_Anvil_001.prefab";

        // Unique 3D Equipment Assets (Real sculpted backpacks & 8 unique weapons/tools!)
        private const string PathPackWovenPrefab     = "Assets/CubePeopleDemo/Prefabs/Equipment/Item_Backpack00.prefab";
        private const string PathPackLeatherPrefab   = "Assets/URP GanzSe Free Character Accessories/Prefabs/FCA_Backpack_Type1_Color1.prefab";
        private const string PathPackCampaignPrefab  = "Assets/URP GanzSe Free Character Accessories/Prefabs/FCA_Backpack_Type1_Color3.prefab";
        private const string PathAxeT1Prefab         = "Assets/Raft Builder Kit/Prefabs/SmallitemsTools/Axe.prefab";
        private const string PathAxeT2PaidPrefab     = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Axe.prefab";
        private const string PathAxeT2Prefab         = "Assets/Fantasy Weapon Pack - Wings of Victory/Prefabs/Axe_V1/Axe_V1_Green.prefab";
        private const string PathAxeT3Prefab         = "Assets/Fantasy Weapon Pack - Wings of Victory/Prefabs/Axe_V2/Axe_V2_Green.prefab";
        private const string PathAxeT5Prefab         = "Assets/Fantasy Weapon Pack - Wings of Victory/Prefabs/Axe_V1/Axe_V1_Red.prefab";
        private const string PathPickT1Prefab        = "Assets/WeaponsAndPropsAssetPack_NAS/Prefabs/Survival/RoughPickaxe.prefab";
        private const string PathPickT2Mesh          = "Assets/VoxelNest/cozy_Fantasy_Weapons_And_Tools_FREE/Meshes/steelPickaxe.fbx";
        private const string PathPickT2Mat           = "Assets/VoxelNest/cozy_Fantasy_Weapons_And_Tools_FREE/Materials/steelPickaxe.mat";
        private const string PathClubT1Prefab        = "Assets/LowPolyWeaponsPack/Prefabs/Clubs/Diamond/ClubSpiked3.prefab";
        private const string PathMaceT2Prefab        = "Assets/LowPolySkeleton/LowPolySkeleton_PropsPrefabs/LowPolySkeleton_Mace.prefab";
        private const string PathHammerPaidPrefab    = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Hammer.prefab";
        private const string PathShortSwordFreeMesh  = "Assets/RPGHero/Meshes/Sword.fbx";
        private const string PathKnightSwordPaid     = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Sword.prefab";
        private const string PathDaggerPaidPrefab    = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Knife.prefab";
        private const string PathGreatswordPrefab    = "Assets/EmbersStorm-Magic Weapons & Shields Pack/Prefabs/Greatsword (Forest).prefab";
        private const string PathLowPolyWeaponsFbx   = "Assets/LowPolyWeaponsPack/FBX/LowPolyWeaponsPack.fbx";
        private const string PathTorchBrazierFbx     = "Assets/HIVEMIND/Hearthvale/URP/Art/VFX/FireVFX/Commons/Props/WallBraziers/SM_Brazier_03.fbx";
        private const string PathHipLanternPrefab    = "Assets/HIVEMIND/Hearthvale/URP/Art/Prefabs/SM_Lantern_a.prefab";
        private const string PathLanternAlbedoTex    = "Assets/HIVEMIND/Hearthvale/URP/Art/Textures/Unique/T_Emberstone_Lanterns_BaseColor.png";
        private const string PathLanternNormalTex    = "Assets/HIVEMIND/Hearthvale/URP/Art/Textures/Unique/T_Emberstone_Lanterns_Normal.png";
        private const string PathLanternEmissiveTex  = "Assets/HIVEMIND/Hearthvale/URP/Art/Textures/Unique/T_Emberstone_Lanterns_Emissive.png";

        private const string PathPaidGroundMossAlbedo = "Assets/HIVEMIND/OniValley/URP/Art/Textures/Terrain_meshes/T_Ancienmoss_basecolor.PNG";
        private const string PathPaidGroundMossNormal = "Assets/HIVEMIND/OniValley/URP/Art/Textures/Terrain_meshes/T_Ancienmoss_normal.PNG";
        private const string PathGrassAlbedo         = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Grass_ground_Base_Color.png";
        private const string PathGrassNormal         = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Grass_ground_Normal.png";
        private const string PathMossAlbedo          = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Mossy_Base_Color.png";
        private const string PathMossNormal          = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Mossy_Normal.png";
        private const string PathRockAlbedo          = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Rock_001_Base_Color.png";
        private const string PathRockNormal          = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Rock_001_Normal.png";

        // Full WoW-Inspired Fantasy RPG Audio & Music (Zero 8-bit Beeps!)
        private const string PathCampTavernMusic     = "Assets/RPG Album - 011518/mp3 - 320k/6. Guild Tavern.mp3";
        private const string PathForestHeroMusic     = "Assets/HERO Epic Fantasy Orchestral Music Pack v1.2/Tracks WAV/01b Hero's Journey [Loop].wav";
        private const string PathForestGloryMusic    = "Assets/HERO Epic Fantasy Orchestral Music Pack v1.2/Tracks WAV/08.1b We Fight For Glory (full) [Loop].wav";
        private const string PathForestHumanMusic    = "Assets/2016_ON_Music_Pack_01/2016_ON_Just_Music_Pack_01_OGG/004_Brave_Human_Loop1.ogg";
        private const string PathForestDayMusic      = "Assets/Music/Looped/Music Loops_Pablo Wunderlich - Forest Day Theme.wav";
        private const string PathPlayerHurtClip      = "Assets/RegularImpactsSFX/ImpactPunchBag01/SFX_impactpunchbag05.wav";
        private const string PathVictoryFanfareClip  = "Assets/8-bit SFX & UI Sounds/Victory/3_Victory.wav";
        private const string PathCoinSparkleClip     = "Assets/Score and Times - Game Sound Solutions/8 bits/coin_1_c.wav";
        private const string PathBossFireProjPrefab  = "Assets/Nora Squad/Demo Particles/Prefabs/NS_FX_Projectile_Fire.prefab";
        private const string PathBossFireBurstPrefab = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/VFX/Fire&Smoke/Prefabs/PS_FireParticle.prefab";
        private const string PathBossSmokeBurstPrefab= "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/VFX/Fire&Smoke/Prefabs/PS_SmokeParticle.prefab";
        private const string PathWbT1Werewolf        = "Assets/PaidAssets/HeroicCreatures/Assets/HeroicFantasyCreaturesFullPackVol1/Mythological Creatures Pack/Werewolf/Prefabs/Werewolf.prefab";
        private const string PathWbT2Orc             = "Assets/PaidAssets/HeroicCreatures/Assets/HeroicFantasyCreaturesFullPackVol1/Must Have Fantasy Villains Pack/Orc/Prefabs/Orc.prefab";
        private const string PathWbT3Cyclops         = "Assets/PaidAssets/HeroicCreatures/Assets/HeroicFantasyCreaturesFullPackVol1/Must Have Fantasy Villains Pack/Cyclops/Prefabs/Cyclops.prefab";
        private const string PathWbT4Hydra           = "Assets/PaidAssets/HeroicCreatures/Assets/HeroicFantasyCreaturesFullPackVol1/Fantasy Lizards Pack/Hydra/Prefabs/Hydra_PBR.prefab";
        private const string PathWbT5DemonLord       = "Assets/PaidAssets/HeroicCreatures/Assets/HeroicFantasyCreaturesFullPackVol1/Demonic Creatures Pack/Demon Lord/Prefabs/DemonLord_PBR.prefab";
        private const string PaidSfxDir              = "Assets/PaidAssets/UniversalSoundFX";
        private const string PathForestAmbClip       = "Assets/Nature - Essentials/Ambiance_Forest_Birds_Loop_Stereo.wav";
        private const string PathFireAmbClip         = "Assets/Nature - Essentials/Ambiance_Firecamp_Small_Loop_Mono.wav";
        private const string PathFistBoarClip        = "Assets/Leohpaz/RPG_Essentials_Free/10_Battle_SFX/15_Impact_flesh_02.wav";
        private const string PathClubHitClip         = "Assets/IdiaSoftware/Blades&Bludgeonings-Free/BluntImpact-Wooden2-Free-1.ogg";
        private const string PathMaceHitClip         = "Assets/IdiaSoftware/Blades&Bludgeonings-Free/BluntImpact-Wooden2-Free-1.ogg";
        private const string PathSwordHitClip        = "Assets/Nature Sound FX/__Gift__/Weapons SFX/Sword/Sword_hitting the body (3).wav";
        private const string PathFistWoodClip        = "Assets/RegularImpactsSFX/ImpactWoodRaw01/SFX_impactwoodraw07.wav";
        private const string PathWoodChopClip        = "Assets/EG/KitchenAudioPack/kitchen_sfx/17_cut on wood.wav";
        private const string PathFistRockClip        = "Assets/RegularImpactsSFX/ImpactRaw01/SFX_impactraw02.wav";
        private const string PathRockMineClip        = "Assets/Cartoon Game Sound 2.0/s_ef_ce_mine_e.wav";
        private const string PathChestOpenClip       = "Assets/Small Sound Kit/Doors/Drs_Chest_Open_01.wav";
        private const string PathDepositSackClip     = "Assets/Shapeforms Audio Free Sound Effects/The Mint – Coins and Money Preview/AUDIO/Coins in Sack Dropped on Soft Surface.wav";
        private const string PathUpgradeSackClip     = "Assets/Shapeforms Audio Free Sound Effects/The Mint – Coins and Money Preview/AUDIO/Coins In Sack Dropped on Wood.wav";
        private const string PathPickupItemClip      = "Assets/Western Demo Audio Assets/Objects/Wood Item Pickup.wav";
        private const string PathBackpackWarpClip    = "Assets/A.M.P. DEMO/AMP_Cast_General_04.wav";
        private const string PathTossWhooshClip      = "Assets/Whooshes SFX Pack LITE Edition Unity/Extra Fast/Light/MOVEActv_ExtraFastLight_HA_WHOOSH_06.wav";
        private const string PathEquipLeatherClip    = "Assets/Small Sound Kit/Clothes/Leather_001.wav";
        private const string PathBagRustleClip       = "Assets/FPS Horror Sound Pack/Foley Sounds/Bag/Bag_Handling5.wav";
        private const string PathLevelUpClip         = "Assets/Universal UI, Game & Notification Sound Effects/FX5 - LevelUp 1.wav";
        private const string PathAnvilClip           = "Assets/Horror Elements/Hits/Hit_Anvil.wav";
        private const string PathTeleportClip        = "Assets/Leohpaz/RPG_Essentials_Free/12_Player_Movement_SFX/88_Teleport_02.wav";
        private const string PathUiClickClip         = "Assets/Free UI Click Sound Effects Pack/AUDIO/Plastic/SFX_UI_Click_Organic_Plastic_Wooden_Thin_Generic_1.wav";

        public static void BuildAllBatch()
        {
            Debug.Log("[SceneBuilder.BuildAllBatch] " + BuildAll());
        }

        public static void BuildSceneAndWindowsPlayerBatch()
        {
            Debug.Log("[SceneBuilder.BuildSceneAndWindowsPlayerBatch] " + BuildAll());
            TuningBuildHelper.BuildWindowsPlayer();
        }

        [MenuItem("Incremental/Build MainCamp Scene")]
        public static string BuildAll()
        {
            PlayerSettings.productName = "65,340,285 Boars";
            EnsureFolders();
            EnsureAlwaysIncludedShaders();

            AssetDatabase.ImportAsset("Assets/UI/Icons/icon_meat.png", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/Icons/icon_wood.png", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/Icons/icon_stone.png", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/Tokens.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/Theme.tss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/HUD.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/TentMenu.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/TitleMenu.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/DevTools.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/CharacterMenu.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/InventoryMenu.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/WorldMap.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/HUD.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/TentMenu.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/WorkTableMenu.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/TitleMenu.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/DevTools.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/CharacterMenu.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/InventoryMenu.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/WorldMap.uxml", ImportAssetOptions.ForceUpdate);

            var mats = CreatePaletteMaterials();
            var skyboxMat = AssetDatabase.LoadAssetAtPath<Material>(PathSkyboxMat) ?? CreatePaletteSkybox();
            var farGroundMat = CreateFarGroundMaterial();

            var pickupPrefab = BuildPickupPrefab(mats);
            var meatDropPrefab = BuildMeatDropPrefab(mats);
            var woodDropPrefab = BuildWoodDropPrefab(mats);
            var stoneDropPrefab = BuildStoneDropPrefab(mats);
            var boarCarcassPrefab = BuildBoarCarcassPrefab(mats);
            var boarPrefab = BuildBoarPrefab(mats, pickupPrefab, boarCarcassPrefab);
            var treePrefabs = BuildAllTreePrefabs(mats, pickupPrefab, woodDropPrefab, stoneDropPrefab);
            var rockPrefabs = BuildAllRockPrefabs(mats, pickupPrefab, woodDropPrefab, stoneDropPrefab);
            var borderWallPrefab = BuildBorderWallPrefab(mats);

            var volumeProfile = CreateVolumeProfile();
            var panelSettings = EnsurePanelSettings();
            var heroController = EnsureModularHeroAnimatorController();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLightingAndEnvironment(skyboxMat, volumeProfile);
            Build50xStylizedTerrain();
            BuildCampfire(mats);
            BuildTent(mats);
            BuildWorkTableAndProps(mats);
            BuildWeaponSmithyStation(mats);
            BuildArmorForgeStation(mats);
            BuildJewelerBenchStation(mats);
            BuildMeatProcessor(mats, meatDropPrefab);
            BuildStorageChest(mats);
            SettlementBuilder.BuildLivingCourtyard(mats);

            var player = BuildPlayer(mats, heroController, boarCarcassPrefab, meatDropPrefab, woodDropPrefab, stoneDropPrefab);
            BuildCharacterPreviewStudio(mats, heroController);
            var camAxis = BuildCameras(player);

            var tpc = player.GetComponent<ThirdPersonController>();
            var tpcSo = new SerializedObject(tpc);
            tpcSo.FindProperty("cameraInputAxis").objectReferenceValue = camAxis;
            tpcSo.ApplyModifiedPropertiesWithoutUndo();

            BuildManagers(
                boarPrefab, boarCarcassPrefab, treePrefabs, rockPrefabs,
                pickupPrefab, woodDropPrefab, stoneDropPrefab, borderWallPrefab, farGroundMat, mats["Particle"], mats["StormwindBlue"]);
            BuildTownNpcAndCinematics(mats, player);
            BuildUI(panelSettings);

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildSettingsScene(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Built 65,340,285 Boars scene at {ScenePath} with 2.84 km Grand Frontier (1M physical boars + Herd Evolution), WorldDropManager no-clip pooling, Title Screen, 3 Save Slots, Settings, Day/Night Cycle, and Expanded Dev Tools.";
        }

        private static void EnsureAlwaysIncludedShaders()
        {
            var graphicsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsAssets == null || graphicsAssets.Length == 0) return;
            var so = new SerializedObject(graphicsAssets[0]);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null || !arr.isArray) return;

            string[] required =
            {
                "Sprites/Default",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Particles/Unlit",
                "Universal Render Pipeline/Lit"
            };

            bool changed = false;
            for (int r = 0; r < required.Length; r++)
            {
                Shader sh = Shader.Find(required[r]);
                if (sh == null) continue;
                bool exists = false;
                for (int i = 0; i < arr.arraySize; i++)
                {
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    int idx = arr.arraySize;
                    arr.InsertArrayElementAtIndex(idx);
                    arr.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                    changed = true;
                }
            }

            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "Art");
            EnsureFolder(ArtDir, "Materials");
            EnsureFolder(ArtDir, "Prefabs");
            EnsureFolder(ArtDir, "Terrain");
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "UI");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string full = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(full))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static Dictionary<string, Material> CreatePaletteMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader particle = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? lit;

            return new Dictionary<string, Material>
            {
                ["TreeBark"]      = SaveLitMat("Mat_TreeBark", lit, Palette.TreeBark, 0.12f),
                ["Granite"]       = SaveLitMat("Mat_Granite", lit, Palette.GraniteStone, 0.22f),
                ["GraniteDark"]   = SaveLitMat("Mat_GraniteDark", lit, Palette.GraniteDark, 0.25f),
                ["BoarHide"]      = SaveLitMat("Mat_BoarHide", lit, Palette.BoarHide, 0.18f),
                ["BoarHideDark"]  = SaveLitMat("Mat_BoarHideDark", lit, Palette.BoarHideDark, 0.18f),
                ["BoarTusk"]      = SaveLitMat("Mat_BoarTusk", lit, Palette.BoarTusk, 0.35f),
                ["TentTrim"]      = SaveLitMat("Mat_TentTrim", lit, Palette.TentTrim, 0.15f),
                ["CampfireEmber"] = SaveLitMat("Mat_CampfireEmber", lit, Palette.CampfireEmber, 0.2f, Palette.CampfireEmber * 2.5f),
                ["CampfireFlame"] = SaveLitMat("Mat_CampfireFlame", lit, Palette.CampfireFlame, 0.1f, Palette.CampfireFlame * 2.8f),
                ["WorkTableWood"] = SaveLitMat("Mat_WorkTableWood", lit, Palette.WorkTableWood, 0.18f),
                ["StoneToolHead"] = SaveLitMat("Mat_StoneToolHead", lit, Palette.StoneToolHead, 0.35f),
                ["BoneClub"]      = SaveLitMat("Mat_BoneClub", lit, Palette.BoneClub, 0.3f),
                ["MeatProp"]      = SaveLitMat("Mat_MeatProp", lit, Palette.MeatRed, 0.28f),
                ["GoldenBoar"]    = SaveLitMat("Mat_GoldenBoar", lit, Palette.GoldenBoar, 0.45f, Palette.GoldenBoar * 0.4f),
                ["StormwindBlue"] = SaveLitMat("Mat_StormwindBlue", lit, new Color(0.11f, 0.27f, 0.58f), 0.28f),
                ["StormwindGold"] = SaveLitMat("Mat_StormwindGold", lit, new Color(0.88f, 0.69f, 0.22f), 0.68f, new Color(0.24f, 0.16f, 0.03f)),
                ["ArmorSteel"]    = SaveLitMat("Mat_ArmorSteel", lit, new Color(0.62f, 0.66f, 0.72f), 0.72f),
                ["ArmorLeather"]  = SaveLitMat("Mat_ArmorLeather", lit, new Color(0.42f, 0.27f, 0.16f), 0.22f),
                ["LinenCloth"]    = SaveLitMat("Mat_LinenCloth", lit, new Color(0.76f, 0.68f, 0.52f), 0.12f),
                ["GemRuby"]       = SaveLitMat("Mat_GemRuby", lit, new Color(0.88f, 0.14f, 0.22f), 0.85f, new Color(0.60f, 0.08f, 0.14f)),
                ["GemEmerald"]    = SaveLitMat("Mat_GemEmerald", lit, new Color(0.14f, 0.82f, 0.42f), 0.85f, new Color(0.08f, 0.52f, 0.24f)),
                ["ProgressBg"]    = SaveLitMat("Mat_ProgressBg", lit, Palette.BoarHideDark, 0.1f),
                ["ProgressFill"]  = SaveLitMat("Mat_ProgressFill", lit, Palette.XpGold, 0.2f, Palette.XpGold * 1.2f),
                ["PickupOrb"]     = SaveLitMat("Mat_PickupOrb", lit, Palette.XpGold, 0.55f, Palette.XpGold * 0.9f),
                ["Particle"]      = SaveSimpleMat("Mat_HitParticle", particle, Palette.DamageWhite)
            };
        }

        private static Material SaveLitMat(string name, Shader shader, Color baseColor, float smoothness, Color? emission = null)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = shader;

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material SaveSimpleMat(string name, Shader shader, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateFarGroundMaterial()
        {
            string path = $"{TerrainDir}/Mat_FarWorldGround.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = lit;

            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PathGrassAlbedo));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PathGrassNormal));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.08f);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreatePaletteSkybox()
        {
            string path = $"{MatDir}/Mat_ElwynnSkybox.mat";
            Shader sh = Shader.Find("Skybox/Procedural");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = sh;

            mat.SetFloat("_SunSize", 0.045f);
            mat.SetFloat("_SunSizeConvergence", 6f);
            mat.SetFloat("_AtmosphereThickness", 0.90f);
            mat.SetColor("_SkyTint", Palette.SkyTop);
            mat.SetColor("_GroundColor", Palette.CampDirtRing);
            mat.SetFloat("_Exposure", 1.18f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static VolumeProfile CreateVolumeProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath) != null)
                AssetDatabase.DeleteAsset(VolumeProfilePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            var tone = profile.Add<Tonemapping>(true);
            tone.active = true;
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;
            AssetDatabase.AddObjectToAsset(tone, profile);

            var bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.08f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.28f;
            AssetDatabase.AddObjectToAsset(bloom, profile);

            var vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.16f;
            AssetDatabase.AddObjectToAsset(vig, profile);

            var ca = profile.Add<ColorAdjustments>(true);
            ca.active = true;
            ca.saturation.overrideState = true;
            ca.saturation.value = 14f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 8f;
            AssetDatabase.AddObjectToAsset(ca, profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static PanelSettings EnsurePanelSettings()
        {
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (ps == null)
            {
                ps = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(ps, PanelSettingsPath);
            }

            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/Theme.tss");
            var textSettings = AssetDatabase.LoadAssetAtPath<PanelTextSettings>("Assets/UI/PanelTextSettings.asset");
            if (textSettings == null)
            {
                textSettings = ScriptableObject.CreateInstance<PanelTextSettings>();
                AssetDatabase.CreateAsset(textSettings, "Assets/UI/PanelTextSettings.asset");
            }
            var defaultFont = AssetDatabase.LoadAssetAtPath<UnityEngine.TextCore.Text.FontAsset>("Assets/Resources/Fonts/Inter-Regular SDF.asset");
            if (defaultFont != null)
            {
                var soTs = new SerializedObject(textSettings);
                var propDef = soTs.FindProperty("m_DefaultFontAsset");
                if (propDef != null) propDef.objectReferenceValue = defaultFont;
                var propClr = soTs.FindProperty("m_ClearDynamicDataOnBuild");
                if (propClr != null) propClr.boolValue = false;
                soTs.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(textSettings);
            }
            ps.textSettings = textSettings;
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            EditorUtility.SetDirty(ps);
            return ps;
        }

        /// <summary>
        /// Generates a rich painted stylized soil/dirt albedo PNG for the organic camp clearing terrain layer.
        /// Eliminates flat primitive ground discs completely!
        /// </summary>
        private static string EnsureStylizedDirtTexture()
        {
            string texPath = $"{TerrainDir}/Tex_StylizedCampDirt.png";
            if (!File.Exists(texPath))
            {
                const int res = 256;
                var tex = new Texture2D(res, res, TextureFormat.RGBA32, true);
                Color colLight = new Color(0.56f, 0.43f, 0.29f);
                Color colMid   = new Color(0.45f, 0.34f, 0.22f);
                Color colDark  = new Color(0.35f, 0.26f, 0.17f);

                for (int y = 0; y < res; y++)
                {
                    for (int x = 0; x < res; x++)
                    {
                        float u = x / (float)res;
                        float v = y / (float)res;
                        // Tileable smooth stylized brushstrokes via domain-wrapped trig/Perlin mix
                        float angleX = u * Mathf.PI * 2f;
                        float angleY = v * Mathf.PI * 2f;
                        float n1 = Mathf.PerlinNoise(Mathf.Cos(angleX) * 1.4f + 3f, Mathf.Sin(angleY) * 1.4f + 3f);
                        float n2 = Mathf.PerlinNoise(Mathf.Sin(angleX) * 3.2f + 11f, Mathf.Cos(angleY) * 3.2f + 11f);
                        float pebble = Mathf.PerlinNoise(Mathf.Cos(angleX * 2f) * 6f + 23f, Mathf.Sin(angleY * 2f) * 6f + 23f);

                        float blend = Mathf.Clamp01(n1 * 0.6f + n2 * 0.4f);
                        Color c = Color.Lerp(colDark, colLight, blend);
                        if (pebble > 0.72f)
                            c = Color.Lerp(c, colMid * 1.18f, (pebble - 0.72f) * 2.2f);
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply();
                File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            }
            return texPath;
        }

        private static void Build50xStylizedTerrain()
        {
            const int hmRes = 257;
            const float size = 1200f;
            const float maxHeight = 22f;

            string tdPath = $"{TerrainDir}/MainCampTerrainData.asset";
            var td = AssetDatabase.LoadAssetAtPath<TerrainData>(tdPath);
            if (td == null)
            {
                td = new TerrainData();
                AssetDatabase.CreateAsset(td, tdPath);
            }

            td.heightmapResolution = hmRes;
            td.size = new Vector3(size, maxHeight, size);

            float[,] heights = new float[hmRes, hmRes];
            for (int z = 0; z < hmRes; z++)
            {
                for (int x = 0; x < hmRes; x++)
                {
                    float wx = (x / (float)(hmRes - 1) - 0.5f) * size;
                    float wz = (z / (float)(hmRes - 1) - 0.5f) * size;
                    heights[z, x] = WorldHeightField.SampleNormalized(wx, wz);
                }
            }
            td.SetHeights(0, 0, heights);

            string dirtPath = EnsureStylizedDirtTexture();

            // 4 Stylized PBR Terrain Layers: Prime-ratio non-repeating tiling eliminates grid artifacts on distant hills!
            string activeMossAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(PathPaidGroundMossAlbedo) != null
                ? PathPaidGroundMossAlbedo : PathMossAlbedo;
            string activeMossNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(PathPaidGroundMossNormal) != null
                ? PathPaidGroundMossNormal : PathMossNormal;

            var grassLayer = SaveTerrainLayer("TL_Grass", PathGrassAlbedo, PathGrassNormal, new Vector2(11.5f, 11.5f));
            var mossLayer  = SaveTerrainLayer("TL_Moss", activeMossAlbedo, activeMossNormal, new Vector2(17.3f, 17.3f));
            var rockLayer  = SaveTerrainLayer("TL_Rock", PathRockAlbedo, PathRockNormal, new Vector2(12f, 12f));
            var dirtLayer  = SaveTerrainLayer("TL_CampDirt", dirtPath, PathRockNormal, new Vector2(9f, 9f));
            td.terrainLayers = new[] { grassLayer, mossLayer, rockLayer, dirtLayer };

            // Higher-res splatmap (512x512) so the feathered camp dirt clearing looks crisp and organic!
            const int alphaRes = 512;
            td.alphamapResolution = alphaRes;
            float[,,] alpha = new float[alphaRes, alphaRes, 4];
            for (int z = 0; z < alphaRes; z++)
            {
                for (int x = 0; x < alphaRes; x++)
                {
                    float wx = (x / (float)(alphaRes - 1) - 0.5f) * size;
                    float wz = (z / (float)(alphaRes - 1) - 0.5f) * size;
                    float dist = Mathf.Sqrt(wx * wx + wz * wz);
                    float steep = td.GetSteepness(x / (float)(alphaRes - 1), z / (float)(alphaRes - 1));
                    float mossNoise = Mathf.PerlinNoise((wx + 900f) * 0.018f, (wz + 900f) * 0.018f);
                    float edgeNoise = (Mathf.PerlinNoise((wx + 400f) * 0.14f, (wz + 400f) * 0.14f) - 0.5f) * 4.5f;

                    // Expanded 32m organic painted Frontier Settlement courtyard plaza with radiating dirt roads (N/S/E/W)!
                    float dirtFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((dist + edgeNoise - 21.5f) / 8.5f));
                    float wDirt = (1f - dirtFade) * 0.88f;
                    // Four wide welcoming dirt roads leading out N/S/E/W through the archway & open fence gaps!
                    bool onMainRoad = (Mathf.Abs(wx) < 3.6f && Mathf.Abs(wz) < 34f) || (Mathf.Abs(wz) < 3.4f && Mathf.Abs(wx) < 34f);
                    if (onMainRoad)
                    {
                        float roadFade = 1f - Mathf.Clamp01((dist - 24f) / 11f);
                        wDirt = Mathf.Max(wDirt, 0.86f * roadFade);
                    }
                    float pathNoise = Mathf.PerlinNoise((wx + 120f) * 0.045f, (wz + 120f) * 0.045f);
                    if (dist < 33f && pathNoise > 0.58f)
                        wDirt = Mathf.Max(wDirt, (pathNoise - 0.58f) * 1.4f * (1f - dist / 33f));

                    float wRock = (1f - wDirt) * Mathf.Clamp01((steep - 14f) / 18f);
                    float wMoss = (1f - wDirt - wRock) * Mathf.Clamp01((mossNoise - 0.42f) * 2.2f);
                    float wGrass = Mathf.Max(0.02f, 1f - wDirt - wRock - wMoss);
                    float sum = wGrass + wMoss + wRock + wDirt;

                    alpha[z, x, 0] = wGrass / sum;
                    alpha[z, x, 1] = wMoss / sum;
                    alpha[z, x, 2] = wRock / sum;
                    alpha[z, x, 3] = wDirt / sum;
                }
            }
            td.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(td);

            var terrainGo = Terrain.CreateTerrainGameObject(td);
            terrainGo.name = "AlderwoodForestTerrain";
            terrainGo.transform.position = new Vector3(-size * 0.5f, 0f, -size * 0.5f);

            var terrain = terrainGo.GetComponent<Terrain>();
            Shader terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (terrainShader != null)
            {
                string tMatPath = $"{TerrainDir}/Mat_URPTerrain.mat";
                var tMat = AssetDatabase.LoadAssetAtPath<Material>(tMatPath);
                if (tMat == null)
                {
                    tMat = new Material(terrainShader);
                    AssetDatabase.CreateAsset(tMat, tMatPath);
                }
                terrain.materialTemplate = tMat;
            }
            terrain.heightmapPixelError = 5f;
            terrain.basemapDistance = 900f;
        }

        private static TerrainLayer SaveTerrainLayer(string name, string albedoPath, string normalPath, Vector2 tileSize)
        {
            string path = $"{TerrainDir}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            layer.tileSize = tileSize;
            layer.smoothness = 0.08f;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static GameObject BuildPickupPrefab(Dictionary<string, Material> mats)
        {
            var root = new GameObject("PickupOrb");
            var orb = MakePart(root.transform, "Mesh", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.one * 0.36f, mats["PickupOrb"]);
            orb.transform.localRotation = Quaternion.Euler(20f, 45f, 15f);
            root.AddComponent<PickupItem>();
            return SaveAsPrefab(root, $"{PrefabDir}/PickupOrb.prefab");
        }

        private static GameObject BuildMeatDropPrefab(Dictionary<string, Material> mats)
        {
            var root = new GameObject("MeatDrop");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1.0f;
            rb.linearDamping = 0.55f;
            rb.angularDamping = 1.25f;
            var bc = root.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.54f, 0.30f, 0.42f);

            var hamAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathHamPrefab);
            if (hamAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(hamAsset);
                inst.transform.SetParent(root.transform, false);
                inst.transform.localPosition = new Vector3(0f, -0.06f, 0f);
                inst.transform.localScale = Vector3.one * 1.45f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
                foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true))
                    Object.DestroyImmediate(mb);
                UpgradeNonUrpMaterials(inst);
            }
            else
            {
                MakePart(root.transform, "SteakCut", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.48f, 0.18f, 0.34f), mats["MeatProp"]);
                MakePart(root.transform, "MeatBone", PrimitiveType.Cylinder, new Vector3(0.14f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.10f, 0.22f, 0.10f), mats["BoarTusk"]);
            }
            root.AddComponent<PhysicalResourceItem>();
            WorldDropManager.ApplyLayerRecursively(root, WorldDropManager.GroundDropsLayer);
            return SaveAsPrefab(root, $"{PrefabDir}/MeatDrop.prefab");
        }

        private static GameObject BuildWoodDropPrefab(Dictionary<string, Material> mats)
        {
            var root = new GameObject("WoodDrop");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1.1f;
            rb.linearDamping = 0.55f;
            rb.angularDamping = 1.3f;
            var bc = root.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.32f, 0.30f, 0.68f);

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathWoodLogPrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(root.transform, false);
                inst.transform.localPosition = new Vector3(0f, -0.10f, 0f);
                inst.transform.localScale = Vector3.one * 0.24f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }
            else
            {
                MakePart(root.transform, "FallbackLog", PrimitiveType.Cylinder, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.24f, 0.34f, 0.24f), mats["TreeBark"]);
            }

            var item = root.AddComponent<PhysicalResourceItem>();
            var so = new SerializedObject(item);
            so.FindProperty("resourceType").enumValueIndex = (int)ResourceType.Wood;
            so.ApplyModifiedPropertiesWithoutUndo();
            WorldDropManager.ApplyLayerRecursively(root, WorldDropManager.GroundDropsLayer);
            return SaveAsPrefab(root, $"{PrefabDir}/WoodDrop.prefab");
        }

        private static GameObject BuildStoneDropPrefab(Dictionary<string, Material> mats)
        {
            var root = new GameObject("StoneDrop");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1.6f;
            rb.linearDamping = 0.60f;
            rb.angularDamping = 1.35f;
            var sc = root.AddComponent<SphereCollider>();
            sc.radius = 0.28f;

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathRockPrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(root.transform, false);
                inst.transform.localPosition = new Vector3(0f, -0.14f, 0f);
                inst.transform.localScale = Vector3.one * 0.32f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }
            else
            {
                MakePart(root.transform, "FallbackStone", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.42f, 0.32f, 0.38f), mats["Granite"]);
            }

            var item = root.AddComponent<PhysicalResourceItem>();
            var so = new SerializedObject(item);
            so.FindProperty("resourceType").enumValueIndex = (int)ResourceType.Stone;
            so.ApplyModifiedPropertiesWithoutUndo();
            WorldDropManager.ApplyLayerRecursively(root, WorldDropManager.GroundDropsLayer);
            return SaveAsPrefab(root, $"{PrefabDir}/StoneDrop.prefab");
        }

        private static GameObject BuildBoarCarcassPrefab(Dictionary<string, Material> mats)
        {
            var root = new GameObject("BoarCarcass");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 2.2f;
            rb.linearDamping = 0.65f;
            rb.angularDamping = 1.4f;
            var sc = root.AddComponent<SphereCollider>();
            sc.radius = 0.52f;
            sc.center = Vector3.up * 0.1f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathBoarPrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(visual, false);
                inst.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                inst.transform.localRotation = Quaternion.Euler(0f, 0f, 88f);
                inst.transform.localScale = Vector3.one * 0.64f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }
            else
            {
                MakePart(visual, "FallbackBody", PrimitiveType.Sphere, Vector3.zero, new Vector3(0f, 0f, 82f), new Vector3(0.68f, 0.56f, 0.96f), mats["BoarHide"]);
            }

            root.AddComponent<BoarCarcass>();
            WorldDropManager.ApplyLayerRecursively(root, WorldDropManager.GroundDropsLayer);
            return SaveAsPrefab(root, $"{PrefabDir}/BoarCarcass.prefab");
        }

        private static GameObject BuildBoarPrefab(Dictionary<string, Material> mats, GameObject pickupPrefab, GameObject boarCarcassPrefab)
        {
            var root = new GameObject("Boar");
            var col = root.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.62f, 0f);
            col.radius = 0.88f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathBoarPrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(visual, false);
                inst.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.78f;
                StripCollidersAndAnimators(inst, disableAnimator: false);
            }
            else
            {
                MakePart(visual, "FallbackBoar", PrimitiveType.Sphere, new Vector3(0f, 0.54f, 0f), Vector3.zero, new Vector3(0.76f, 0.62f, 1.06f), mats["BoarHide"]);
            }

            var boar = root.AddComponent<BoarEntity>();
            boar.ConfigureRuntime(TargetKind.Boar, 80.0, 0f, visual, pickupPrefab);
            boar.SetCarcassPrefab(boarCarcassPrefab);
            return SaveAsPrefab(root, $"{PrefabDir}/Boar.prefab");
        }

        private static GameObject[] BuildAllTreePrefabs(
            Dictionary<string, Material> mats,
            GameObject pickupPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab)
        {
            // Upgrade foliage cutout/bark materials cleanly to Unity 6 URP Lit before building prefabs
            UpgradeFoliageCutoutMaterial("Assets/ForestVision/Materials/Foliage/Foliage_2.mat",
                "Assets/ForestVision/Materials/Foliage/Textures/Foliage_2.png",
                "Assets/ForestVision/Materials/Foliage/Textures/Foliage_2_Normal.png", 0.45f);
            UpgradeFoliageCutoutMaterial("Assets/Handpainted_Forest_pack/Models/Source/Pine_v1.mat",
                "Assets/Handpainted_Forest_pack/Models/Source/Pine_v1.png", null, 0.42f);
            UpgradeFoliageCutoutMaterial("Assets/PolyAnarchy/MeadowLands/Materials/treeOakCanopy.mat",
                "Assets/PolyAnarchy/MeadowLands/Textures/TEX_tree_oak_canopy.png", null, 0.42f);
            UpgradeOpaqueNatureMaterial("Assets/PolyAnarchy/MeadowLands/Materials/treeOakTrunk.mat",
                "Assets/PolyAnarchy/MeadowLands/Textures/TEX_tree_oak_trunk.png", null);
            UpgradeOpaqueNatureMaterial("Assets/PolyAnarchy/MeadowLands/Materials/treeStumpOld.mat",
                "Assets/PolyAnarchy/MeadowLands/Textures/TEX_tree_stump_old.png", null);

            var list = new List<GameObject>(6);
            bool hasPaidTrees = AssetDatabase.LoadAssetAtPath<GameObject>(PathPaidTreeWildwood02) != null;
            if (hasPaidTrees)
            {
                const string paidPrefDir = "Assets/PaidAssets/Prefabs";
                Directory.CreateDirectory(paidPrefDir);
                list.Add(BuildTreeVariantPrefab("StylizedTree_WildwoodOak",   PathPaidTreeWildwood02, new Vector3(0f, 0.05f, 0f), 0.46f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
                list.Add(BuildTreeVariantPrefab("StylizedTree_WildwoodBirch", PathPaidTreeWildwood13, new Vector3(0f, 0.04f, 0f), 1.35f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
                list.Add(BuildTreeVariantPrefab("StylizedTree_GlimvaleOak1",  PathPaidTreeGlimvale01, new Vector3(0f, -0.02f, 0f), 1.20f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
                list.Add(BuildTreeVariantPrefab("StylizedTree_GlimvaleOak2",  PathPaidTreeGlimvale05, new Vector3(0f, -0.02f, 0f), 1.38f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
                list.Add(BuildTreeVariantPrefab("StylizedTree_AlpineFir",     PathPaidTreeStylFir,    new Vector3(0f, 0.25f, 0f), 0.55f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
                list.Add(BuildTreeVariantPrefab("StylizedTree_HandpaintedPine", PathTreeT7Handpainted, new Vector3(0f, -0.04f, 0f), 1.28f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab));
                // User-picked Wildwood Ancient Tree 09 (40.6m native -> 0.28f = 11.4m!) & mossy weathered deadwood logs!
                if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathWildTree09) != null)
                    list.Add(BuildTreeVariantPrefab("StylizedTree_WildwoodGiant09", SettlementBuilder.PathWildTree09, new Vector3(0f, 0.14f, 0f), 0.28f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
                if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathWildDeadTrunk03) != null)
                    list.Add(BuildTreeVariantPrefab("StylizedTree_DeadTrunk03", SettlementBuilder.PathWildDeadTrunk03, new Vector3(0f, 0.16f, 0f), 0.85f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
                if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathWildDeadTrunk04) != null)
                    list.Add(BuildTreeVariantPrefab("StylizedTree_DeadTrunk04", SettlementBuilder.PathWildDeadTrunk04, new Vector3(0f, 0.12f, 0f), 0.62f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
            }
            else
            {
                list.Add(BuildTreeVariantPrefab("StylizedTree_DeepForest", PathTreeT2DeepForest, new Vector3(0f, 0.55f, 0f), 0.40f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab));
                list.Add(BuildTreeVariantPrefab("StylizedTree_HandpaintedPine", PathTreeT7Handpainted, new Vector3(0f, -0.04f, 0f), 1.28f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab));
                list.Add(BuildTreeVariantPrefab("StylizedTree_MeadowOak", PathTreeT10MeadowOak, new Vector3(0f, 0.85f, 0f), 0.72f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab));
            }
            return list.ToArray();
        }

        private static GameObject BuildTreeVariantPrefab(
            string prefabName,
            string assetPath,
            Vector3 localOffset,
            float scale,
            Dictionary<string, Material> mats,
            GameObject pickupPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab,
            string outDir = PrefabDir)
        {
            var root = new GameObject(prefabName);
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 2.8f, 0f);
            col.radius = 0.90f;
            col.height = 5.8f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(visual, false);
                inst.transform.localPosition = localOffset;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * scale;
                StripCollidersAndAnimators(inst, disableAnimator: true);
                foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true))
                    Object.DestroyImmediate(mb);
                UpgradeNonUrpMaterials(inst);
            }
            else
            {
                MakePart(visual, "FallbackTrunk", PrimitiveType.Cylinder, new Vector3(0f, 1.0f, 0f), Vector3.zero, new Vector3(0.48f, 1.05f, 0.48f), mats["TreeBark"]);
            }

            var node = root.AddComponent<ResourceNode>();
            node.ConfigureRuntime(TargetKind.Tree, 80.0, 16f, visual, pickupPrefab);
            node.SetDropPrefabs(woodDropPrefab, stoneDropPrefab);
            return SaveAsPrefab(root, $"{outDir}/{prefabName}.prefab");
        }

        private static GameObject[] BuildAllRockPrefabs(
            Dictionary<string, Material> mats,
            GameObject pickupPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab)
        {
            // Upgrade Fristy R4 boulder materials cleanly to URP Lit
            UpgradeOpaqueNatureMaterial("Assets/Fristy stylize Modular Assets 2/Rocks/2_Rock/Materials/2_Rock.mat",
                "Assets/Fristy stylize Modular Assets 2/Rocks/2_Rock/Maps/2_Rock_Diffuse.psd",
                "Assets/Fristy stylize Modular Assets 2/Rocks/2_Rock/Maps/2_Rock_normals.png");
            UpgradeOpaqueNatureMaterial("Assets/Fristy stylize Modular Assets 2/Rocks/3_Rocks/Materials/3_Rock.mat",
                "Assets/Fristy stylize Modular Assets 2/Rocks/3_Rocks/Maps/3_Rock_Difuse.psd",
                "Assets/Fristy stylize Modular Assets 2/Rocks/3_Rocks/Maps/3_Rock_normals.png");

            var rocks = new List<GameObject>(8)
            {
                BuildRockVariantPrefab("GraniteRock", PathRockPrefab, Vector3.zero, 1.65f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab),
                BuildRockVariantPrefab("GraniteRock_Cluster", PathRockR1Cluster, new Vector3(0f, 0.08f, 0f), 0.44f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab),
                // Flip Cliff_07_A 180 X so its broad flat top (5.17m^2) sits solidly in the dirt instead of balancing on its narrow tip!
                BuildRockVariantPrefab("GraniteRock_Crag", PathRockR2Cliff, new Vector3(0f, 0.82f, 0f), 0.30f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, PrefabDir, new Vector3(180f, 0f, 0f)),
                BuildRockVariantPrefab("GraniteRock_MossBoulder", PathRockR4Boulder, new Vector3(0f, 0.24f, 0f), 0.34f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab)
            };
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PathPaidRockWildwood04) != null)
            {
                const string paidPrefDir = "Assets/PaidAssets/Prefabs";
                Directory.CreateDirectory(paidPrefDir);
                // Keep SM_Boulder_04 right-side-up (0 X) so its wide 4.05m^2 base sits solidly in the earth!
                rocks.Add(BuildRockVariantPrefab("GraniteRock_Wildwood04", PathPaidRockWildwood04, new Vector3(0f, 0.48f, 0f), 0.90f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
                rocks.Add(BuildRockVariantPrefab("GraniteRock_Wildwood07", PathPaidRockWildwood07, new Vector3(0f, 0.62f, 0f), 0.62f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
                rocks.Add(BuildRockVariantPrefab("GraniteRock_MossyStyl1", PathPaidRockStyl1,      new Vector3(0f, 0.56f, 0f), 1.90f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
                rocks.Add(BuildRockVariantPrefab("GraniteRock_MossyStyl2", PathPaidRockStyl2,      new Vector3(0f, 0.52f, 0f), 1.35f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab, paidPrefDir));
            }
            return rocks.ToArray();
        }

        private static GameObject BuildRockVariantPrefab(
            string prefabName,
            string assetPath,
            Vector3 localOffset,
            float scale,
            Dictionary<string, Material> mats,
            GameObject pickupPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab,
            string outDir = PrefabDir,
            Vector3? localEuler = null)
        {
            var root = new GameObject(prefabName);
            var col = root.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.radius = 1.15f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(visual, false);
                inst.transform.localPosition = localOffset;
                inst.transform.localRotation = localEuler.HasValue ? Quaternion.Euler(localEuler.Value) : Quaternion.identity;
                inst.transform.localScale = Vector3.one * scale;
                StripCollidersAndAnimators(inst, disableAnimator: true);
                foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true))
                    Object.DestroyImmediate(mb);
                UpgradeNonUrpMaterials(inst);
            }
            else
            {
                MakePart(visual, "FallbackRock", PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), Vector3.zero, new Vector3(1.45f, 1.12f, 1.32f), mats["Granite"]);
            }

            var node = root.AddComponent<ResourceNode>();
            node.ConfigureRuntime(TargetKind.Stone, 80.0, 18f, visual, pickupPrefab);
            node.SetDropPrefabs(woodDropPrefab, stoneDropPrefab);
            return SaveAsPrefab(root, $"{outDir}/{prefabName}.prefab");
        }

        private static void UpgradeFoliageCutoutMaterial(string matPath, string texPath, string normPath, float cutoff)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null || urpLit == null) return;
            mat.shader = urpLit;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            if (!string.IsNullOrEmpty(normPath))
            {
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
                if (n != null) { mat.SetTexture("_BumpMap", n); mat.EnableKeyword("_NORMALMAP"); }
            }
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", cutoff);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Cull", 0f); // Double-sided foliage leaves!
            mat.SetFloat("_Smoothness", 0.08f);
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(mat);
        }

        private static void UpgradeOpaqueNatureMaterial(string matPath, string texPath, string normPath)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null || urpLit == null) return;
            mat.shader = urpLit;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            if (!string.IsNullOrEmpty(normPath))
            {
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
                if (n != null) { mat.SetTexture("_BumpMap", n); mat.EnableKeyword("_NORMALMAP"); }
            }
            mat.SetFloat("_Smoothness", 0.14f);
            EditorUtility.SetDirty(mat);
        }

        private static Material CreateTiledStoneWallMaterial(string assetName, Vector2 tiling)
        {
            string outPath = $"{MatDir}/{assetName}.mat";
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(outPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, outPath);
            }
            else mat.shader = urpLit;

            var stoneTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/StoneKeep/Textures/Stone_diffuse.tga");
            if (stoneTex != null)
            {
                mat.SetTexture("_BaseMap", stoneTex);
                mat.SetTextureScale("_BaseMap", tiling);
                mat.SetColor("_BaseColor", new Color(0.88f, 0.87f, 0.84f));
            }
            else
            {
                mat.SetColor("_BaseColor", Palette.GraniteStone);
            }
            var rockNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(PathRockNormal);
            if (rockNorm != null)
            {
                mat.SetTexture("_BumpMap", rockNorm);
                mat.SetTextureScale("_BumpMap", tiling * 1.4f);
                mat.SetFloat("_BumpScale", 0.7f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", 0.14f);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildBorderWallPrefab(Dictionary<string, Material> mats)
        {
            var root = new GameObject("FrontierStoneWallSegment");

            // Fully textured, 100% SOLID medieval stone-block fortress wall (zero gaps, zero untextured faces!)
            var wallMat  = CreateTiledStoneWallMaterial("Mat_FrontierWallStone", new Vector2(3.2f, 3.0f));
            var trimMat  = CreateTiledStoneWallMaterial("Mat_FrontierWallTrim",  new Vector2(2.4f, 0.8f));
            var towerMat = CreateTiledStoneWallMaterial("Mat_FrontierTowerStone", new Vector2(2.4f, 5.2f));

            // Continuous 16.4m-wide (0.4m overlap so zero seams on slopes!) x 19m-tall x 5.5m-thick solid stone curtain wall
            MakePart(root.transform, "SolidCurtainWall", PrimitiveType.Cube,
                new Vector3(0f, 9.0f, 0f), Vector3.zero, new Vector3(5.6f, 19.0f, 16.4f), wallMat, keepCollider: true);

            // Sloped stone foundation plinth embedded into terrain so hills never expose a gap underneath
            MakePart(root.transform, "FoundationPlinth", PrimitiveType.Cube,
                new Vector3(0f, -1.5f, 0f), Vector3.zero, new Vector3(7.4f, 7.0f, 16.6f), trimMat);

            // Upper parapet walkway cornice ledge & royal blue-gold heraldic stone belt
            MakePart(root.transform, "ParapetLedge", PrimitiveType.Cube,
                new Vector3(0f, 18.6f, 0f), Vector3.zero, new Vector3(6.8f, 1.3f, 16.5f), trimMat);
            MakePart(root.transform, "HeraldicTrimBand", PrimitiveType.Cube,
                new Vector3(-2.9f, 16.2f, 0f), Vector3.zero, new Vector3(0.35f, 1.1f, 16.4f), mats["StormwindBlue"]);
            MakePart(root.transform, "GoldTrimLine", PrimitiveType.Cube,
                new Vector3(-2.95f, 15.55f, 0f), Vector3.zero, new Vector3(0.40f, 0.28f, 16.4f), mats["StormwindGold"]);

            // Sculpted medieval battlements (crenellations/merlons) along both inner and outer top edges
            for (int m = -2; m <= 2; m++)
            {
                float mz = m * 3.2f;
                MakePart(root.transform, $"MerlonIn_{m}", PrimitiveType.Cube,
                    new Vector3(-2.65f, 20.3f, mz), Vector3.zero, new Vector3(1.45f, 2.2f, 1.85f), trimMat);
                MakePart(root.transform, $"MerlonOut_{m}", PrimitiveType.Cube,
                    new Vector3(2.65f, 20.3f, mz), Vector3.zero, new Vector3(1.45f, 2.2f, 1.85f), trimMat);
            }

            // Heavy carved stone buttresses spaced along the inner face for authentic Stormguard fortress depth
            MakePart(root.transform, "ButtressA", PrimitiveType.Cube,
                new Vector3(-3.35f, 8.2f, -4.0f), Vector3.zero, new Vector3(1.6f, 17.5f, 2.1f), trimMat);
            MakePart(root.transform, "ButtressB", PrimitiveType.Cube,
                new Vector3(-3.35f, 8.2f, 4.0f), Vector3.zero, new Vector3(1.6f, 17.5f, 2.1f), trimMat);

            // Optional medieval stone-masonry Guard Watchtower (fully textured stone + royal blue roof + gold spire!)
            var tower = new GameObject("GuardWatchtower");
            tower.transform.SetParent(root.transform, false);
            tower.transform.localPosition = Vector3.zero;
            MakePart(tower.transform, "TowerKeep", PrimitiveType.Cube,
                new Vector3(0f, 13.5f, 0f), Vector3.zero, new Vector3(10.8f, 29.0f, 10.8f), towerMat, keepCollider: true);
            MakePart(tower.transform, "TowerCrown", PrimitiveType.Cube,
                new Vector3(0f, 28.4f, 0f), Vector3.zero, new Vector3(12.2f, 2.0f, 12.2f), trimMat);
            MakePart(tower.transform, "TowerBlueBelt", PrimitiveType.Cube,
                new Vector3(0f, 25.4f, 0f), Vector3.zero, new Vector3(11.2f, 1.3f, 11.2f), mats["StormwindBlue"]);
            MakePart(tower.transform, "TowerRoofBlue", PrimitiveType.Cylinder,
                new Vector3(0f, 31.8f, 0f), Vector3.zero, new Vector3(10.8f, 2.8f, 10.8f), mats["StormwindBlue"]);
            MakePart(tower.transform, "TowerRoofCap", PrimitiveType.Sphere,
                new Vector3(0f, 34.4f, 0f), Vector3.zero, new Vector3(9.4f, 4.2f, 9.4f), mats["StormwindBlue"]);
            MakePart(tower.transform, "TowerSpireGold", PrimitiveType.Cylinder,
                new Vector3(0f, 37.8f, 0f), Vector3.zero, new Vector3(0.45f, 2.6f, 0.45f), mats["StormwindGold"]);
            MakePart(tower.transform, "TowerFinial", PrimitiveType.Sphere,
                new Vector3(0f, 40.4f, 0f), Vector3.zero, new Vector3(1.45f, 1.45f, 1.45f), mats["StormwindGold"]);
            tower.SetActive(false);

            return SaveAsPrefab(root, $"{PrefabDir}/FrontierStoneWallSegment.prefab");
        }

        private static void SetupLightingAndEnvironment(Material skyboxMat, VolumeProfile volumeProfile)
        {
            // Golden-sunlit Elwynn Forest atmosphere: crisp emerald canopy + warm golden sunbeams
            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.77f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.82f, 0.81f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.34f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.86f, 0.88f);
            RenderSettings.fogDensity = 0.0014f; // Clear long-range Elwynn vistas!

            var sunGo = new GameObject("SunKeyLight");
            sunGo.transform.rotation = Quaternion.Euler(38f, -34f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.92f, 0.76f);
            sun.intensity = 1.52f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;
            RenderSettings.sun = sun;

            var volGo = new GameObject("GlobalVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;
        }

        private static void BuildCampfire(Dictionary<string, Material> mats)
        {
            var root = new GameObject("StarterCampfire");
            root.transform.position = Vector3.zero;

            var glimBonfire = AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathGlimBonfire);
            if (glimBonfire != null)
            {
                SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimBonfire, "GlimvaleBonfire", Vector3.zero, 15f, 1.65f, addBoxCollider: false);
            }
            else
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathFirepitPrefab);
                if (asset != null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                    inst.transform.SetParent(root.transform, false);
                    inst.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                    inst.transform.localScale = Vector3.one * 0.95f;
                    StripCollidersAndAnimators(inst, disableAnimator: true);
                }
            }

            // Layered roaring stylized fire VFX (outer flames + bright core + rising sparks + soft translucent smoke wisps!)
            ParticleSystem firePs = SettlementBuilder.BuildRoaringFireVFX(
                root.transform,
                new Vector3(0f, 0.34f, 0f),
                fireScale: 1.12f,
                includeSmoke: true,
                fallbackFlameMat: mats["CampfireFlame"]);

            var lightGo = new GameObject("CampfireLight");
            lightGo.transform.SetParent(root.transform, false);
            // Position firelight right inside the blazing flames BELOW the spit-roasted boar (y=1.52) so the fire glows on the boar's underside!
            lightGo.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Palette.CampfireEmber;
            pt.intensity = 5.8f;
            pt.range = 24f;
            pt.shadows = LightShadows.None;

            var fireClip = AssetDatabase.LoadAssetAtPath<AudioClip>(PathFireAmbClip);
            if (fireClip != null)
            {
                var fireSrc = root.AddComponent<AudioSource>();
                fireSrc.clip = fireClip;
                fireSrc.loop = true;
                fireSrc.playOnAwake = true;
                fireSrc.spatialBlend = 1.0f;
                fireSrc.minDistance = 2.5f;
                fireSrc.maxDistance = 26f;
                fireSrc.volume = 0.55f;
            }

            // Cozy decorative sitting log beside the campfire
            var logAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathWoodLogPrefab);
            if (logAsset != null)
            {
                var seatLog = (GameObject)PrefabUtility.InstantiatePrefab(logAsset);
                seatLog.name = "CampfireBenchLog";
                seatLog.transform.SetParent(root.transform, false);
                seatLog.transform.localPosition = new Vector3(-2.95f, 0.06f, 1.65f);
                seatLog.transform.localRotation = Quaternion.Euler(0f, -28f, 0f);
                seatLog.transform.localScale = Vector3.one * 0.72f;
                StripCollidersAndAnimators(seatLog, disableAnimator: true);
            }

            var spitRoot = new GameObject("RoastingSpitVisual");
            spitRoot.transform.SetParent(root.transform, false);
            // Sturdy forked wooden spit posts + iron rotisserie rod + crank handle
            MakePart(spitRoot.transform, "PostL", PrimitiveType.Cylinder, new Vector3(-1.55f, 0.84f, 0f), new Vector3(0f, 0f, -6f), new Vector3(0.13f, 0.88f, 0.13f), mats["TreeBark"]);
            MakePart(spitRoot.transform, "PostR", PrimitiveType.Cylinder, new Vector3( 1.55f, 0.84f, 0f), new Vector3(0f, 0f,  6f), new Vector3(0.13f, 0.88f, 0.13f), mats["TreeBark"]);
            MakePart(spitRoot.transform, "ForkL1", PrimitiveType.Cylinder, new Vector3(-1.52f, 1.58f,  0.11f), new Vector3( 28f, 0f, 0f), new Vector3(0.08f, 0.24f, 0.08f), mats["TreeBark"]);
            MakePart(spitRoot.transform, "ForkL2", PrimitiveType.Cylinder, new Vector3(-1.52f, 1.58f, -0.11f), new Vector3(-28f, 0f, 0f), new Vector3(0.08f, 0.24f, 0.08f), mats["TreeBark"]);
            MakePart(spitRoot.transform, "ForkR1", PrimitiveType.Cylinder, new Vector3( 1.52f, 1.58f,  0.11f), new Vector3( 28f, 0f, 0f), new Vector3(0.08f, 0.24f, 0.08f), mats["TreeBark"]);
            MakePart(spitRoot.transform, "ForkR2", PrimitiveType.Cylinder, new Vector3( 1.52f, 1.58f, -0.11f), new Vector3(-28f, 0f, 0f), new Vector3(0.08f, 0.24f, 0.08f), mats["TreeBark"]);

            var rotisserie = new GameObject("SpitRotisserie").transform;
            rotisserie.SetParent(spitRoot.transform, false);
            rotisserie.localPosition = new Vector3(0f, 1.52f, 0f);
            MakePart(rotisserie, "IronSpitRod", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.055f, 1.78f, 0.055f), mats["GraniteDark"]);
            MakePart(rotisserie, "SpitCrankArm", PrimitiveType.Cube, new Vector3(1.76f, 0.16f, 0f), Vector3.zero, new Vector3(0.05f, 0.34f, 0.05f), mats["GraniteDark"]);
            MakePart(rotisserie, "SpitCrankGrip", PrimitiveType.Cylinder, new Vector3(1.88f, 0.31f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.065f, 0.14f, 0.065f), mats["WorkTableWood"]);

            var boarAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathBoarPrefab);
            if (boarAsset != null)
            {
                var roastBoar = (GameObject)PrefabUtility.InstantiatePrefab(boarAsset);
                roastBoar.name = "SpitRoastBoar";
                roastBoar.transform.SetParent(rotisserie, false);
                // Skewer the real boar cleanly lengthwise through the center of its torso along the iron spit rod
                roastBoar.transform.localPosition = new Vector3(-0.10f, -0.35f, 0f);
                roastBoar.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                roastBoar.transform.localScale = Vector3.one * 0.64f;
                StripCollidersAndAnimators(roastBoar, disableAnimator: true);

                // Warm golden-brown roasted glaze material preserving the boar's real fur/skin texture
                Material roastMat = null;
                var firstSmr = roastBoar.GetComponentInChildren<Renderer>(true);
                if (firstSmr != null && firstSmr.sharedMaterial != null)
                {
                    string roastMatPath = "Assets/Art/Materials/Mat_SpitRoastBoar.mat";
                    roastMat = AssetDatabase.LoadAssetAtPath<Material>(roastMatPath);
                    if (roastMat == null)
                    {
                        roastMat = new Material(firstSmr.sharedMaterial);
                        AssetDatabase.CreateAsset(roastMat, roastMatPath);
                    }
                    else
                    {
                        roastMat.CopyPropertiesFromMaterial(firstSmr.sharedMaterial);
                    }
                    if (roastMat.HasProperty("_BaseColor"))
                        roastMat.SetColor("_BaseColor", new Color(0.82f, 0.48f, 0.22f, 1f));
                    if (roastMat.HasProperty("_Smoothness"))
                        roastMat.SetFloat("_Smoothness", 0.36f);
                    EditorUtility.SetDirty(roastMat);

                    foreach (var r in roastBoar.GetComponentsInChildren<Renderer>(true))
                    {
                        var arr = r.sharedMaterials;
                        for (int i = 0; i < arr.Length; i++) arr[i] = roastMat;
                        r.sharedMaterials = arr;
                    }
                }

                // Slightly open the jaw bone and wedge a bright glossy apple right inside the boar's mouth!
                Transform jawBone = null;
                foreach (var t in roastBoar.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.Equals("Jaw", System.StringComparison.OrdinalIgnoreCase))
                    {
                        jawBone = t;
                        break;
                    }
                }
                if (jawBone != null)
                    jawBone.localRotation *= Quaternion.Euler(16f, 0f, 0f);

                // Place real SM_Apple (or crisp fallback red apple) cleanly in the boar's mouth!
                var appleAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathDocksApple);
                if (appleAsset != null)
                {
                    var apple = (GameObject)PrefabUtility.InstantiatePrefab(appleAsset);
                    apple.name = "RoastBoarApple";
                    apple.transform.SetParent(roastBoar.transform, false);
                    apple.transform.localPosition = new Vector3(0.0f, 0.485f, 0.875f);
                    apple.transform.localRotation = Quaternion.Euler(12f, 25f, -15f);
                    apple.transform.localScale = Vector3.one * 1.48f;
                    StripCollidersAndAnimators(apple, disableAnimator: true);
                }
                else
                {
                    var appleGo = MakePart(roastBoar.transform, "RoastBoarApple", PrimitiveType.Sphere,
                        new Vector3(0.0f, 0.485f, 0.875f), Vector3.zero, Vector3.one * 0.17f, mats["GemRuby"]);
                    MakePart(appleGo.transform, "AppleStem", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.55f, 0f), new Vector3(0f, 0f, 14f), new Vector3(0.12f, 0.25f, 0.12f), mats["TreeBark"]);
                }
            }
            else
            {
                MakePart(rotisserie, "RoastBoarFallback", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.92f, 0.48f, 0.52f), mats["MeatProp"]);
            }
            spitRoot.SetActive(false);

            var sanctuary = root.AddComponent<CampfireSanctuary>();
            sanctuary.fireLight = pt;
            sanctuary.emberParticles = firePs;
            sanctuary.roastingSpitVisual = spitRoot;
            sanctuary.roastingSpitRotisserie = rotisserie;
        }

        private static void BuildTent(Dictionary<string, Material> mats)
        {
            var root = new GameObject("StarterTent");
            var glimInnAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathGlimInn);
            if (glimInnAsset != null)
            {
                // Rotate SM_Mill +90 Y so its REAL built-in wooden staircase & doorway face directly SOUTH!
                // Place innPivotPos.x = 0.0f so the tall gabled hall & front stairs sit DEAD-CENTER on X = 0!
                root.transform.position = new Vector3(0f, 0f, 16.5f);
                root.transform.rotation = Quaternion.identity;

                Vector3 innPivotPos = new Vector3(0.0f, 0f, 17.2f);
                var innBody = SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimInn, "GlimvaleFrontierInn", innPivotPos, 90f, 1.05f, addBoxCollider: true);

                Vector3 frontDoorPos = new Vector3(0f, 0f, 10.6f);
                if (innBody != null)
                {
                    // Raycast directly from South (+Z ray) onto the REAL front timber wall centered above the doorway (x = 0)
                    float wallZ = 11.4f;
                    if (SettlementBuilder.RaycastBuildingSurface(innBody, new Vector3(0f, 4.3f, 2f), Vector3.forward, out Vector3 wallHit))
                        wallZ = wallHit.z;

                    // Hearthvale Mounted Wild Boar Trophy Head DEAD-CENTER above the built-in doorway!
                    var boarBust = SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathHearthBoarBust, "InnBoarTrophy",
                        new Vector3(0f, 3.85f, wallZ - 0.04f), 90f, 1.12f);
                    if (boarBust != null)
                    {
                        var bb = SettlementBuilder.GetWorldRendererBounds(boarBust, out bool hasBb);
                        if (hasBb) boarBust.transform.position += new Vector3(0f, 0f, wallZ - bb.max.z + 0.06f);
                    }

                    // Glimvale Wall Sconce Lanterns mounted flush on the front wall symmetrically flanking the doorway!
                    foreach (float lx in new[] { -1.85f, 1.85f })
                    {
                        if (SettlementBuilder.RaycastBuildingSurface(innBody, new Vector3(lx, 2.75f, 2f), Vector3.forward, out Vector3 sHit))
                        {
                            var sconce = SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimWallSconce,
                                lx < 0 ? "InnWallSconceL" : "InnWallSconceR",
                                new Vector3(lx, 2.35f, sHit.z - 0.16f), 180f, 1.05f);
                            if (sconce != null)
                            {
                                var sb = SettlementBuilder.GetWorldRendererBounds(sconce, out bool hasSb);
                                if (hasSb) sconce.transform.position += new Vector3(0f, 0f, sHit.z - sb.max.z + 0.03f);
                            }
                        }
                    }

                    // Hanging Medieval Tavern Sign mounted flush to the right front corner timber post!
                    if (SettlementBuilder.RaycastBuildingSurface(innBody, new Vector3(2.45f, 3.15f, 2f), Vector3.forward, out Vector3 signHit))
                    {
                        var sign = SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathDocksTavernSign, "InnTavernSign",
                            new Vector3(2.45f, 2.30f, signHit.z - 0.65f), 180f, 0.95f);
                        if (sign != null)
                        {
                            var sgb = SettlementBuilder.GetWorldRendererBounds(sign, out bool hasSgb);
                            if (hasSgb) sign.transform.position += new Vector3(0f, 0f, signHit.z - sgb.max.z + 0.05f);
                        }
                    }

                    // Grounded Mailbox neatly beside the bottom right of the front stairs
                    Bounds innBounds = SettlementBuilder.GetWorldRendererBounds(innBody, out bool hasInnB);
                    float frontStepZ = hasInnB ? innBounds.min.z - 0.55f : wallZ - 1.5f;
                    frontDoorPos = new Vector3(0f, 0f, frontStepZ - 0.35f);
                    SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimMailBox, "InnMailbox",
                        new Vector3(-2.85f, 0f, frontStepZ - 0.10f), 95f, 1.10f, addBoxCollider: true);

                    // Warm welcoming porch light above the front steps
                    var porchLightGo = new GameObject("InnPorchLight");
                    porchLightGo.transform.SetParent(root.transform, false);
                    porchLightGo.transform.position = new Vector3(0f, 3.6f, frontStepZ - 0.5f);
                    var pl = porchLightGo.AddComponent<Light>();
                    pl.type = LightType.Point;
                    pl.color = new Color(1.0f, 0.80f, 0.46f);
                    pl.intensity = 3.4f;
                    pl.range = 15f;
                    pl.shadows = LightShadows.None;
                }

                // Put interactable anchor right at the bottom of the built-in front stairs so [E] triggers effortlessly!
                var porchAnchor = new GameObject("InnPorchInteractAnchor").transform;
                porchAnchor.SetParent(root.transform, false);
                porchAnchor.position = frontDoorPos;

                // Clear floating world-space signpost right over the Inn entrance
                WorldStationIndicator.Attach(
                    porchAnchor,
                    new Vector3(0f, 4.9f, 0.4f),
                    "FRONTIER INN",
                    "[E] Settlement Upgrades",
                    new Color(0.98f, 0.80f, 0.28f));

                var tentComp = root.AddComponent<CampTent>();
                tentComp.promptLabel = "[E] Frontier Inn — Settlement Upgrades";
                tentComp.interactAnchor = porchAnchor;
                return;
            }

            // Graceful fallback for public GitHub clones without Assets/HIVEMIND
            root.transform.position = new Vector3(-5.8f, 0f, 4.0f);
            Vector3 toCampfire = (Vector3.zero - root.transform.position);
            toCampfire.y = 0f;
            root.transform.rotation = Quaternion.LookRotation(toCampfire.normalized, Vector3.up);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.35f, 0f);
            col.size = new Vector3(3.6f, 2.7f, 3.6f);

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathTentPrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(root.transform, false);
                inst.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                inst.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                inst.transform.localScale = Vector3.one * 1.45f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
                UpgradeNonUrpMaterials(inst);
            }
            else
            {
                MakePart(root.transform, "FallbackTent", PrimitiveType.Cube, new Vector3(0f, 1.0f, 0f), Vector3.zero, new Vector3(2.4f, 2.0f, 3.2f), mats["TentTrim"]);
            }

            var tentFallback = root.AddComponent<CampTent>();
            tentFallback.promptLabel = "[E] Camp Tent — Camp Upgrades";
            BuildOutpostBanner(root.transform, new Vector3(2.55f, 0f, 1.35f), mats);
        }

        private static void BuildOutpostBanner(Transform parent, Vector3 localPos, Dictionary<string, Material> mats)
        {
            var banner = new GameObject("OutpostBanner").transform;
            banner.SetParent(parent, false);
            banner.localPosition = localPos;
            banner.localRotation = Quaternion.Euler(0f, -15f, 0f);

            var standAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathBannerStandMesh);
            var flagAsset  = AssetDatabase.LoadAssetAtPath<GameObject>(PathBannerFlagMesh);
            if (standAsset != null && flagAsset != null)
            {
                var stand = (GameObject)PrefabUtility.InstantiatePrefab(standAsset);
                stand.name = "MedievalBannerStand";
                stand.transform.SetParent(banner, false);
                stand.transform.localPosition = Vector3.zero;
                stand.transform.localRotation = Quaternion.identity;
                stand.transform.localScale = Vector3.one * 0.58f;
                StripCollidersAndAnimators(stand, disableAnimator: true);
                foreach (var r in stand.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = mats["WorkTableWood"];

                var flag = (GameObject)PrefabUtility.InstantiatePrefab(flagAsset);
                flag.name = "MedievalWarFlag";
                flag.transform.SetParent(banner, false);
                flag.transform.localPosition = Vector3.zero;
                flag.transform.localRotation = Quaternion.identity;
                flag.transform.localScale = Vector3.one * 0.58f;
                StripCollidersAndAnimators(flag, disableAnimator: true);
                foreach (var r in flag.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = mats["StormwindBlue"];

                MakePart(banner, "BannerGoldCrest", PrimitiveType.Sphere, new Vector3(0f, 2.05f, 0.28f), Vector3.zero, new Vector3(0.36f, 0.44f, 0.08f), mats["StormwindGold"]);
                MakePart(banner, "BannerTopFinial", PrimitiveType.Sphere, new Vector3(0f, 3.82f, 0f), Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), mats["StormwindGold"]);
            }
            else
            {
                MakePart(banner, "Pole", PrimitiveType.Cylinder, new Vector3(0f, 1.85f, 0f), Vector3.zero, new Vector3(0.10f, 1.85f, 0.10f), mats["TreeBark"]);
                MakePart(banner, "PennantBlue", PrimitiveType.Cube, new Vector3(0f, 2.55f, 0.08f), Vector3.zero, new Vector3(0.86f, 1.55f, 0.04f), mats["StormwindBlue"]);
            }
        }

        private static void BuildWorkTableAndProps(Dictionary<string, Material> mats)
        {
            var root = new GameObject("WorkTableStation");
            root.transform.position = new Vector3(-10.6f, 0f, 6.8f);
            root.transform.rotation = Quaternion.Euler(0f, 128f, 0f);

            var marker = new GameObject("BuildSiteMarker");
            marker.transform.SetParent(root.transform, false);
            MakePart(marker.transform, "StakeFL", PrimitiveType.Cylinder, new Vector3(-1.2f, 0.25f, 0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeFR", PrimitiveType.Cylinder, new Vector3(1.2f, 0.25f, 0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBL", PrimitiveType.Cylinder, new Vector3(-1.2f, 0.25f, -0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBR", PrimitiveType.Cylinder, new Vector3(1.2f, 0.25f, -0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);

            var table = new GameObject("WorkTableVisual");
            table.transform.SetParent(root.transform, false);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathGlimMarketStall) != null)
            {
                // Intentional Carpenter & Outfitter Workbench: striped canopy + clean timber workbench out front
                // topped ONLY with lumber planks, carpenter's axe, and crafting hammer (ZERO books or indoor bookshelves!)
                SettlementBuilder.PlaceGrounded(table.transform, SettlementBuilder.PathGlimMarketStall, "WorkStallCanopy", root.transform.position - root.transform.forward * 0.45f, 128f, 1.05f);
                Vector3 benchCenter = root.transform.position + root.transform.forward * 0.72f;
                var benchGo = SettlementBuilder.PlaceGrounded(table.transform, SettlementBuilder.PathGlimTableA, "CarpenterBench", benchCenter, 38f, 0.88f);
                float benchTopY = 0.83f;
                if (benchGo != null)
                {
                    var bb = SettlementBuilder.GetWorldRendererBounds(benchGo, out bool ok);
                    if (ok) benchTopY = bb.max.y;
                }
                SettlementBuilder.PlaceGrounded(table.transform, SettlementBuilder.PathGlimPlanks, "WorkbenchPlanks",
                    benchCenter + root.transform.right * -0.45f + Vector3.up * benchTopY, 38f, 1.0f);
                SettlementBuilder.PlaceGrounded(table.transform, SettlementBuilder.PathGlimHammer, "WorkbenchHammer",
                    benchCenter + root.transform.right * 0.38f + Vector3.up * benchTopY, 0f, 0.85f, customEuler: new Vector3(90f, 55f, 0f));
                SettlementBuilder.PlaceGrounded(table.transform, SettlementBuilder.PathGlimAxe, "WorkbenchAxe",
                    benchCenter + root.transform.right * 0.05f + root.transform.forward * 0.12f + Vector3.up * benchTopY, 0f, 0.85f, customEuler: new Vector3(90f, -20f, 0f));
                // Grounded supply sack & water bucket neatly beside the canopy leg
                SettlementBuilder.PlaceGrounded(table.transform, SettlementBuilder.PathGlimBucket, "WorkBucket",
                    root.transform.position + root.transform.right * 1.55f + root.transform.forward * 0.55f, 0f, 1.05f);
                SettlementBuilder.PlaceGrounded(table.transform, SettlementBuilder.PathHfFoodPack, "WorkSupplySacks",
                    root.transform.position - root.transform.right * 1.85f - root.transform.forward * 0.25f, 145f, 0.72f);
            }
            else
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathWorkBenchPrefab);
                if (asset != null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                    inst.transform.SetParent(table.transform, false);
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    inst.transform.localScale = Vector3.one * 1.18f;
                    StripCollidersAndAnimators(inst, disableAnimator: true);
                    UpgradeNonUrpMaterials(inst);
                }
            }
            var tCol = table.AddComponent<BoxCollider>();
            tCol.center = new Vector3(0f, 1.05f, 0f);
            tCol.size = new Vector3(3.4f, 2.1f, 2.2f);
            table.SetActive(false);

            WorldStationIndicator.Attach(
                root.transform,
                new Vector3(0f, 3.25f, 0f),
                "WORK TABLE",
                "[E] Craft Tools, Packs & Lights",
                new Color(0.92f, 0.68f, 0.30f),
                builtGate: table);

            // Golden Boar Shrine: Carved medieval stone altar topped with a gleaming gilded 3D Boar statue & Glimvale crystals!
            var shrineProp = new GameObject("GoldenBoarShrine");
            shrineProp.transform.position = new Vector3(16.8f, 0f, 10.5f);
            shrineProp.transform.rotation = Quaternion.Euler(0f, -128f, 0f);

            var altarAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathShrineAltarPrefab);
            if (altarAsset != null)
            {
                var altar = (GameObject)PrefabUtility.InstantiatePrefab(altarAsset);
                altar.name = "ShrineStoneAltar";
                altar.transform.SetParent(shrineProp.transform, false);
                altar.transform.localPosition = Vector3.zero;
                altar.transform.localRotation = Quaternion.identity;
                altar.transform.localScale *= 1.35f;
                StripCollidersAndAnimators(altar, disableAnimator: true);
                UpgradeNonUrpMaterials(altar);
            }
            else
            {
                MakePart(shrineProp.transform, "AltarFallback", PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), Vector3.zero, new Vector3(2.0f, 0.8f, 1.8f), mats["GraniteDark"]);
            }

            MakePart(shrineProp.transform, "GildedPlinth", PrimitiveType.Cube, new Vector3(0f, 0.74f, 0f), Vector3.zero, new Vector3(1.45f, 0.14f, 1.45f), mats["StormwindGold"]);
            var boarAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathBoarPrefab);
            if (boarAsset != null)
            {
                var goldenStatue = (GameObject)PrefabUtility.InstantiatePrefab(boarAsset);
                goldenStatue.name = "GoldenBoarStatue";
                goldenStatue.transform.SetParent(shrineProp.transform, false);
                goldenStatue.transform.localPosition = new Vector3(0f, 0.82f, 0f);
                goldenStatue.transform.localRotation = Quaternion.identity;
                goldenStatue.transform.localScale = Vector3.one * 1.18f;
                StripCollidersAndAnimators(goldenStatue, disableAnimator: true);
                foreach (var r in goldenStatue.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = mats["GoldenBoar"];
            }
            SettlementBuilder.PlaceGrounded(shrineProp.transform, SettlementBuilder.PathGlimCrystalA, "ShrineCrystalL", shrineProp.transform.position + shrineProp.transform.right * -1.15f, 15f, 2.2f);
            SettlementBuilder.PlaceGrounded(shrineProp.transform, SettlementBuilder.PathGlimCrystalC, "ShrineCrystalR", shrineProp.transform.position + shrineProp.transform.right *  1.15f, 55f, 2.0f);

            var shrineLightGo = new GameObject("GoldenShrineGlow");
            shrineLightGo.transform.SetParent(shrineProp.transform, false);
            shrineLightGo.transform.localPosition = new Vector3(0f, 2.35f, 0.35f);
            var sl = shrineLightGo.AddComponent<Light>();
            sl.type = LightType.Point;
            sl.color = Palette.GoldenBoar;
            sl.intensity = 4.5f;
            sl.range = 12f;
            sl.shadows = LightShadows.None;

            var shrineCol = shrineProp.AddComponent<BoxCollider>();
            shrineCol.center = new Vector3(0f, 1.1f, 0f);
            shrineCol.size = new Vector3(2.2f, 2.2f, 2.2f);
            shrineProp.SetActive(false);

            // Supply Crates & Provision Barrels unlocked via Camp Supply Crates upgrade
            var cratesProp = new GameObject("CampSupplyCrates");
            cratesProp.transform.position = new Vector3(-7.5f, 0f, 13.5f);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathGlimBox2) != null)
            {
                SettlementBuilder.PlaceGrounded(cratesProp.transform, SettlementBuilder.PathGlimBox2,  "SupplyBoxA",   cratesProp.transform.position, 18f, 1.20f);
                SettlementBuilder.PlaceGrounded(cratesProp.transform, SettlementBuilder.PathGlimBox2,  "SupplyBoxB",   cratesProp.transform.position + new Vector3(0.95f, 0f, -0.35f), -32f, 1.08f);
                SettlementBuilder.PlaceGrounded(cratesProp.transform, SettlementBuilder.PathGlimBarrel,"SupplyBarrel", cratesProp.transform.position + new Vector3(-0.90f, 0f, -0.35f), 10f, 1.02f);
                SettlementBuilder.PlaceGrounded(cratesProp.transform, SettlementBuilder.PathHfFoodPack,"SupplyBags",   cratesProp.transform.position + new Vector3(0.10f, 0f, 0.90f), 45f, 0.72f);
            }
            else
            {
                var crateAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathSupplyCratesPrefab);
                if (crateAsset != null)
                {
                    var c1 = (GameObject)PrefabUtility.InstantiatePrefab(crateAsset);
                    c1.transform.SetParent(cratesProp.transform, false);
                    c1.transform.localPosition = Vector3.zero;
                    c1.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
                    c1.transform.localScale = Vector3.one * 1.25f;
                    StripCollidersAndAnimators(c1, disableAnimator: true);
                    UpgradeNonUrpMaterials(c1);
                }
            }
            var cratesCol = cratesProp.AddComponent<BoxCollider>();
            cratesCol.center = new Vector3(0.05f, 0.75f, 0.1f);
            cratesCol.size = new Vector3(2.5f, 1.5f, 1.9f);
            cratesProp.SetActive(false);

            var wt = root.AddComponent<CampWorkTable>();
            wt.tableVisual = table;
            wt.buildSiteMarker = marker;
            wt.boarLureProp = shrineProp;
            wt.supplyCratesProp = cratesProp;
        }

        private static void BuildWeaponSmithyStation(Dictionary<string, Material> mats)
        {
            var root = new GameObject("WeaponSmithyStation");
            root.transform.position = new Vector3(-12.2f, 0f, 0.2f);
            Vector3 toFire = (Vector3.zero - root.transform.position);
            toFire.y = 0f;
            root.transform.rotation = Quaternion.LookRotation(toFire.normalized, Vector3.up);

            var marker = new GameObject("BuildSiteMarker");
            marker.transform.SetParent(root.transform, false);
            MakePart(marker.transform, "StakeFL", PrimitiveType.Cylinder, new Vector3(-1.05f, 0.25f, 0.55f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeFR", PrimitiveType.Cylinder, new Vector3(1.05f, 0.25f, 0.55f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBL", PrimitiveType.Cylinder, new Vector3(-1.05f, 0.25f, -0.55f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBR", PrimitiveType.Cylinder, new Vector3(1.05f, 0.25f, -0.55f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);

            var visual = new GameObject("WeaponSmithyVisual");
            visual.transform.SetParent(root.transform, false);

            // Hearthvale tall medieval Armory Rack + Weapon Rack + Grindstone + real Sword & Shield props!
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathHearthRackA) != null)
            {
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathHearthRackA, "HearthvaleArmoryRack",
                    root.transform.position - root.transform.forward * 0.65f, root.transform.eulerAngles.y, 0.90f);
            }

            var rackAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathWeaponRackPrefab);
            if (rackAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(rackAsset);
                inst.transform.SetParent(visual.transform, false);
                inst.transform.localPosition = new Vector3(0f, -0.55f, 0.12f);
                inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                inst.transform.localScale = Vector3.one * 0.92f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
                UpgradeNonUrpMaterials(inst);
            }
            else
            {
                MakePart(visual.transform, "FallbackRack", PrimitiveType.Cube, new Vector3(0f, 1.0f, 0f), Vector3.zero, new Vector3(1.8f, 2.0f, 0.6f), mats["WorkTableWood"]);
            }

            // Real hand-painted Glimvale wooden weaponsmith bench (replaces basic brown cube!) + grindstone wheel + sword & shield
            float smithBenchTopY = 0.72f;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathGlimTableA) != null)
            {
                var sbGo = SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimTableA, "WeaponsmithGlimvaleBench",
                    root.transform.TransformPoint(new Vector3(0f, 0f, 0.72f)), root.transform.eulerAngles.y + 90f, 0.76f);
                if (sbGo != null)
                {
                    var sbb = SettlementBuilder.GetWorldRendererBounds(sbGo, out bool ok);
                    if (ok) smithBenchTopY = sbb.max.y;
                }
            }
            else
            {
                MakePart(visual.transform, "WeaponsmithBench", PrimitiveType.Cube, new Vector3(0f, 0.36f, 0.62f), Vector3.zero, new Vector3(1.75f, 0.72f, 0.62f), mats["WorkTableWood"]);
            }
            MakePart(visual.transform, "GrindstoneWheel", PrimitiveType.Cylinder, new Vector3(-1.38f, 0.50f, 0.45f), new Vector3(0f, 0f, 90f), new Vector3(0.56f, 0.14f, 0.56f), mats["Granite"]);

            // Sword lying cleanly flat on the weaponsmith bench + shield propped beside the rack!
            SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimSword, "SmithyBenchSword",
                root.transform.TransformPoint(new Vector3(0.05f, smithBenchTopY, 0.72f)), 0f, 0.95f, customEuler: new Vector3(90f, root.transform.eulerAngles.y + 82f, 0f));
            SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimShield, "SmithyDisplayShield",
                root.transform.TransformPoint(new Vector3(1.38f, 0f, 0.25f)), root.transform.eulerAngles.y - 75f, 1.15f);

            var col = visual.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.25f, 0.0f);
            col.size = new Vector3(3.1f, 2.5f, 1.8f);
            visual.SetActive(false);

            WorldStationIndicator.Attach(
                root.transform,
                new Vector3(0f, 3.25f, 0f),
                "WEAPON SMITHY",
                "[E] Craft Weapons",
                new Color(0.88f, 0.34f, 0.28f),
                builtGate: visual);

            var station = root.AddComponent<CampCraftingStation>();
            station.stationKind = CraftingStationKind.WeaponSmithy;
            station.campUpgradeId = UpgradeCatalog.CampWeaponSmithy;
            station.menuToOpen = ActiveMenu.WeaponSmithy;
            station.promptLabel = "[E] Weapon Smithy — Craft Weapons";
            station.stationVisual = visual;
            station.buildSiteMarker = marker;
        }

        private static void BuildArmorForgeStation(Dictionary<string, Material> mats)
        {
            var root = new GameObject("ArmorForgeStation");
            root.transform.position = new Vector3(-11.2f, 0f, -6.8f);
            root.transform.rotation = Quaternion.Euler(0f, 58f, 0f);

            var marker = new GameObject("BuildSiteMarker");
            marker.transform.SetParent(root.transform, false);
            MakePart(marker.transform, "StakeFL", PrimitiveType.Cylinder, new Vector3(-1.1f, 0.25f, 0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeFR", PrimitiveType.Cylinder, new Vector3(1.1f, 0.25f, 0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBL", PrimitiveType.Cylinder, new Vector3(-1.1f, 0.25f, -0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBR", PrimitiveType.Cylinder, new Vector3(1.1f, 0.25f, -0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);

            var visual = new GameObject("ArmorForgeVisual");
            visual.transform.SetParent(root.transform, false);

            // Real Sculpted Stone Blacksmith Furnace (SM_Forge) with live crackling fire + Heavy Iron Anvil + Quench Bucket + Crucible!
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathHfForge) != null)
            {
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathHfForge, "StoneBlacksmithForge",
                    root.transform.position + root.transform.right * 0.95f - root.transform.forward * 0.15f, root.transform.eulerAngles.y - 12f, 1.18f);
                MakePart(visual.transform, "AnvilStump", PrimitiveType.Cylinder, new Vector3(-0.75f, 0.34f, 0.25f), Vector3.zero, new Vector3(0.72f, 0.34f, 0.72f), mats["TreeBark"]);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathDocksAnvil, "BlacksmithIronAnvil",
                    root.transform.TransformPoint(new Vector3(-0.75f, 0.66f, 0.25f)), root.transform.eulerAngles.y + 15f, 1.35f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimBucket, "QuenchBucket",
                    root.transform.TransformPoint(new Vector3(-1.55f, 0f, 0.45f)), 20f, 1.25f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathHfMetalPot, "SmeltingCrucible",
                    root.transform.TransformPoint(new Vector3(0.15f, 0f, 0.65f)), -25f, 1.15f);
                MakePart(visual.transform, "ForgeCoals", PrimitiveType.Cube, new Vector3(0.95f, 0.96f, -0.05f), Vector3.zero, new Vector3(0.68f, 0.14f, 0.62f), mats["CampfireEmber"]);
                // Live roaring forge flames right inside the stone arch!
                SettlementBuilder.BuildRoaringFireVFX(visual.transform, new Vector3(0.95f, 1.06f, 0.02f), fireScale: 0.58f, includeSmoke: false, fallbackFlameMat: mats["CampfireFlame"]);
            }
            else
            {
                var anvilAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathAnvilForgePrefab);
                if (anvilAsset != null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(anvilAsset);
                    inst.transform.SetParent(visual.transform, false);
                    inst.transform.localPosition = new Vector3(-0.35f, 0.02f, 0.1f);
                    inst.transform.localScale = Vector3.one * 1.15f;
                    StripCollidersAndAnimators(inst, disableAnimator: true);
                    UpgradeNonUrpMaterials(inst);
                }
                MakePart(visual.transform, "ForgeBase", PrimitiveType.Cube, new Vector3(1.05f, 0.55f, -0.15f), Vector3.zero, new Vector3(1.25f, 1.1f, 1.1f), mats["GraniteDark"]);
                MakePart(visual.transform, "ForgeCoals", PrimitiveType.Cube, new Vector3(1.05f, 1.12f, -0.15f), Vector3.zero, new Vector3(0.88f, 0.16f, 0.78f), mats["CampfireEmber"]);
            }

            var forgeLightGo = new GameObject("ForgeGlowLight");
            forgeLightGo.transform.SetParent(visual.transform, false);
            forgeLightGo.transform.localPosition = new Vector3(0.95f, 1.55f, 0.12f);
            var fl = forgeLightGo.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = Palette.CampfireEmber;
            fl.intensity = 3.8f;
            fl.range = 12f;
            fl.shadows = LightShadows.None;

            var col = visual.AddComponent<BoxCollider>();
            col.center = new Vector3(0.15f, 1.1f, 0.05f);
            col.size = new Vector3(3.2f, 2.2f, 2.0f);
            visual.SetActive(false);

            WorldStationIndicator.Attach(
                root.transform,
                new Vector3(0.15f, 3.15f, 0f),
                "ARMOR FORGE",
                "[E] Craft Armor",
                new Color(0.96f, 0.52f, 0.18f),
                builtGate: visual);

            var station = root.AddComponent<CampCraftingStation>();
            station.stationKind = CraftingStationKind.ArmorForge;
            station.campUpgradeId = UpgradeCatalog.CampArmorForge;
            station.menuToOpen = ActiveMenu.ArmorForge;
            station.promptLabel = "[E] Armor Forge — Craft Armor";
            station.stationVisual = visual;
            station.buildSiteMarker = marker;
        }

        private static void BuildJewelerBenchStation(Dictionary<string, Material> mats)
        {
            var root = new GameObject("JewelerBenchStation");
            root.transform.position = new Vector3(10.8f, 0f, 7.6f);
            root.transform.rotation = Quaternion.Euler(0f, -138f, 0f);

            var marker = new GameObject("BuildSiteMarker");
            marker.transform.SetParent(root.transform, false);
            MakePart(marker.transform, "StakeFL", PrimitiveType.Cylinder, new Vector3(-1.15f, 0.25f,  0.75f), Vector3.zero, new Vector3(0.08f, 0.26f, 0.08f), mats["StormwindGold"]);
            MakePart(marker.transform, "StakeFR", PrimitiveType.Cylinder, new Vector3( 1.15f, 0.25f,  0.75f), Vector3.zero, new Vector3(0.08f, 0.26f, 0.08f), mats["StormwindGold"]);
            MakePart(marker.transform, "StakeBL", PrimitiveType.Cylinder, new Vector3(-1.15f, 0.25f, -0.75f), Vector3.zero, new Vector3(0.08f, 0.26f, 0.08f), mats["StormwindGold"]);
            MakePart(marker.transform, "StakeBR", PrimitiveType.Cylinder, new Vector3( 1.15f, 0.25f, -0.75f), Vector3.zero, new Vector3(0.08f, 0.26f, 0.08f), mats["StormwindGold"]);

            var visual = new GameObject("JewelerBenchVisual");
            visual.transform.SetParent(root.transform, false);

            if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathGlimTableC) != null)
            {
                float rootYaw = root.transform.eulerAngles.y;

                // 1. Open-Air Regal Jeweler's Atelier Framing (ZERO low canvas hiding the bench!):
                //    Warm overarching Glimvale Lantern Post + forward-facing flanking Guild Banners!
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimLampPost, "JewelerOverheadLampPost",
                    root.transform.TransformPoint(new Vector3(-1.35f, 0f, -1.25f)), rootYaw + 20f, 0.88f);
                SettlementBuilder.PlaceGrounded(visual.transform, "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Flag_Var1.prefab", "JewelerBannerLeft",
                    root.transform.TransformPoint(new Vector3(-2.15f, 0f, -1.05f)), rootYaw + 102f, 0.92f);
                SettlementBuilder.PlaceGrounded(visual.transform, "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Flag_Var2.prefab", "JewelerBannerRight",
                    root.transform.TransformPoint(new Vector3( 2.15f, 0f, -1.05f)), rootYaw + 78f, 0.92f);

                // 2. Central Master Gemcutter's Workbench (SM_Stylized_Table_C)
                var tableGo = SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimTableC, "JewelerGlimvaleTable",
                    root.transform.TransformPoint(new Vector3(0f, 0f, 0.05f)), rootYaw, 1.22f);
                float topY = 1.13f;
                if (tableGo != null)
                {
                    var tb = SettlementBuilder.GetWorldRendererBounds(tableGo, out bool ok);
                    if (ok) topY = tb.max.y;
                }

                // Royal-blue velvet display mat with gold inlay frame seated cleanly on tabletop
                MakePart(visual.transform, "VelvetTrimFrame", PrimitiveType.Cube, new Vector3(0f, topY + 0.008f, 0.08f), Vector3.zero, new Vector3(1.16f, 0.016f, 0.74f), mats["StormwindGold"]);
                MakePart(visual.transform, "VelvetWorkMat",   PrimitiveType.Cube, new Vector3(0f, topY + 0.015f, 0.08f), Vector3.zero, new Vector3(1.08f, 0.018f, 0.66f), mats["StormwindBlue"]);
                float matTopY = topY + 0.024f;

                // 3. Curated Gemcutting Layout openly displayed on the Workbench:
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimCrystalA, "JewelerCrystalA",
                    root.transform.TransformPoint(new Vector3(-0.68f, topY, -0.22f)), rootYaw + 18f, 1.65f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimCrystalB, "JewelerCrystalB",
                    root.transform.TransformPoint(new Vector3(-0.40f, matTopY, 0.12f)), rootYaw + 64f, 1.45f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimCrystalC, "JewelerCrystalC",
                    root.transform.TransformPoint(new Vector3(-0.10f, matTopY, -0.06f)), rootYaw + 42f, 1.55f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimCrystalE, "JewelerCrystalE",
                    root.transform.TransformPoint(new Vector3( 0.16f, matTopY,  0.14f)), rootYaw + 115f, 1.45f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimCrystalF, "JewelerCrystalF",
                    root.transform.TransformPoint(new Vector3( 0.66f, topY, -0.22f)), rootYaw - 28f, 1.75f);

                // Stacked Gold Coins & Gilded Chalice (real Hearthvale + Docks meshes!)
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathHearthCoinsA, "JewelerGoldCoinsA",
                    root.transform.TransformPoint(new Vector3( 0.34f, matTopY, 0.02f)), rootYaw + 20f, 3.35f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathHearthCoinsB, "JewelerGoldCoinsB",
                    root.transform.TransformPoint(new Vector3( 0.44f, matTopY, 0.20f)), rootYaw - 35f, 3.25f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathDocksGoblet, "JewelerGildedGoblet",
                    root.transform.TransformPoint(new Vector3(-0.70f, topY, 0.26f)), rootYaw + 15f, 1.52f);

                // Gem-polishing elixir vials & arcane blueprint scrolls
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimPotionA, "JewelerElixirA",
                    root.transform.TransformPoint(new Vector3(-0.46f, topY, -0.44f)), rootYaw + 25f, 1.48f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimPotionC, "JewelerElixirC",
                    root.transform.TransformPoint(new Vector3(-0.26f, topY, -0.48f)), rootYaw - 15f, 1.48f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathHearthScrollB, "JewelerBlueprintScroll",
                    root.transform.TransformPoint(new Vector3( 0.02f, matTopY, 0.28f)), rootYaw + 12f, 1.32f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimParchment1, "JewelerRingDiagram",
                    root.transform.TransformPoint(new Vector3( 0.22f, topY, -0.44f)), rootYaw + 82f, 0.90f);

                // Precision chasing hammer resting flat on the right bench corner
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimHammer, "JewelerChasingHammer",
                    root.transform.TransformPoint(new Vector3( 0.68f, topY, 0.24f)), 0f, 0.64f,
                    customEuler: new Vector3(90f, rootYaw + 32f, 0f));

                // Warm glowing Hearthvale Inspection Lantern on back-right of workbench
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathHearthLanternA, "JewelerDeskLantern",
                    root.transform.TransformPoint(new Vector3( 0.66f, topY, -0.46f)), rootYaw - 22f, 0.92f);

                // 4. Left Side: Freestanding Tripod Gold-Smelting Brazier + Crucible Pot cleanly grounded on dirt!
                var brazierGo = SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathHearthBrazier, "JewelerGoldBrazier",
                    root.transform.TransformPoint(new Vector3(-1.62f, 0f, -0.08f)), rootYaw + 15f, 1.05f);
                float brazierFireY = 0.62f;
                if (brazierGo != null)
                {
                    var bb = SettlementBuilder.GetWorldRendererBounds(brazierGo, out bool ok);
                    if (ok) brazierFireY = bb.max.y - 0.14f;
                }
                MakePart(visual.transform, "BrazierEmbers", PrimitiveType.Cylinder,
                    new Vector3(-1.62f, brazierFireY - 0.04f, -0.08f), Vector3.zero, new Vector3(0.48f, 0.045f, 0.48f), mats["CampfireEmber"]);
                SettlementBuilder.BuildRoaringFireVFX(visual.transform, new Vector3(-1.62f, brazierFireY + 0.02f, -0.08f),
                    fireScale: 0.36f, includeSmoke: false, fallbackFlameMat: mats["CampfireFlame"]);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathHfMetalPot, "GoldSmeltingCrucible",
                    root.transform.TransformPoint(new Vector3(-1.35f, 0f, 0.72f)), rootYaw - 25f, 0.96f);

                // 5. Right Side: Master's Locked Gem Strongbox + Raw Crystal Ore Shipment Crate!
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimChest, "JewelerStrongbox",
                    root.transform.TransformPoint(new Vector3( 1.56f, 0f, 0.25f)), rootYaw - 32f, 0.98f);
                var oreCrate = SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimBox2, "RawCrystalCrate",
                    root.transform.TransformPoint(new Vector3( 1.58f, 0f, -0.62f)), rootYaw + 18f, 0.84f);
                float crateTopY = 0.58f;
                if (oreCrate != null)
                {
                    var cb = SettlementBuilder.GetWorldRendererBounds(oreCrate, out bool ok);
                    if (ok) crateTopY = cb.max.y - 0.04f;
                }
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimCrystalA, "CrateCrystal1",
                    root.transform.TransformPoint(new Vector3( 1.48f, crateTopY, -0.58f)), rootYaw + 15f, 2.05f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimCrystalB, "CrateCrystal2",
                    root.transform.TransformPoint(new Vector3( 1.66f, crateTopY, -0.66f)), rootYaw + 105f, 1.90f);
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathGlimCrystalE, "CrateCrystal3",
                    root.transform.TransformPoint(new Vector3( 1.58f, crateTopY, -0.50f)), rootYaw - 48f, 1.85f);

                // 6. Front-Left: Jeweler's Artisan Stool tucked neatly by the bench
                SettlementBuilder.PlaceGrounded(visual.transform, SettlementBuilder.PathDocksStoolShort, "JewelerWorkStool",
                    root.transform.TransformPoint(new Vector3(-0.35f, 0f, 1.18f)), rootYaw + 18f, 1.15f);

                // 7. Dual Atmospheric Lighting (Warm Gold Brazier/Lantern + Arcane Sapphire Crystal Glow)
                var jLightGo = new GameObject("JewelerCrystalGlow");
                jLightGo.transform.SetParent(visual.transform, false);
                jLightGo.transform.localPosition = new Vector3(0.25f, 1.85f, 0.05f);
                var jl = jLightGo.AddComponent<Light>();
                jl.type = LightType.Point;
                jl.color = new Color(0.55f, 0.88f, 1.0f);
                jl.intensity = 2.8f;
                jl.range = 9f;
                jl.shadows = LightShadows.None;

                var warmGo = new GameObject("JewelerBrazierGlow");
                warmGo.transform.SetParent(visual.transform, false);
                warmGo.transform.localPosition = new Vector3(-1.55f, 1.55f, -0.10f);
                var wl = warmGo.AddComponent<Light>();
                wl.type = LightType.Point;
                wl.color = new Color(1.0f, 0.68f, 0.28f);
                wl.intensity = 3.2f;
                wl.range = 10f;
                wl.shadows = LightShadows.None;

                // Subtle rising magical crystal shimmer motes over the velvet gem mat
                var sparkleGo = new GameObject("JewelerGemShimmer");
                sparkleGo.transform.SetParent(visual.transform, false);
                sparkleGo.transform.localPosition = new Vector3(0f, topY + 0.16f, 0.06f);
                var spPs = sparkleGo.AddComponent<ParticleSystem>();
                var sm = spPs.main;
                sm.loop = true;
                sm.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
                sm.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
                sm.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
                sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.92f, 1.0f, 0.9f), new Color(1.0f, 0.88f, 0.42f, 0.9f));
                sm.maxParticles = 32;
                var sem = spPs.emission;
                sem.rateOverTime = 8f;
                var ssh = spPs.shape;
                ssh.shapeType = ParticleSystemShapeType.Box;
                ssh.scale = new Vector3(1.1f, 0.12f, 0.65f);
                var ssol = spPs.sizeOverLifetime;
                ssol.enabled = true;
                ssol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));
                var spRend = sparkleGo.GetComponent<ParticleSystemRenderer>();
                spRend.sharedMaterial = mats["Particle"];
            }
            else
            {
                var benchAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathJewelerBenchPrefab);
                if (benchAsset != null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(benchAsset);
                    inst.transform.SetParent(visual.transform, false);
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    inst.transform.localScale = Vector3.one * 1.18f;
                    StripCollidersAndAnimators(inst, disableAnimator: true);
                    UpgradeNonUrpMaterials(inst);
                }
                MakePart(visual.transform, "VelvetRunner", PrimitiveType.Cube, new Vector3(0f, 1.12f, 0f), Vector3.zero, new Vector3(1.22f, 0.04f, 0.62f), mats["StormwindBlue"]);
                MakePart(visual.transform, "RubyCrystal", PrimitiveType.Cube, new Vector3(-0.34f, 1.24f, 0.08f), new Vector3(32f, 45f, 18f), new Vector3(0.20f, 0.20f, 0.20f), mats["GemRuby"]);
                MakePart(visual.transform, "EmeraldCrystal", PrimitiveType.Cube, new Vector3(0.04f, 1.28f, -0.05f), new Vector3(20f, 15f, 38f), new Vector3(0.24f, 0.24f, 0.24f), mats["GemEmerald"]);
                MakePart(visual.transform, "GoldSignet", PrimitiveType.Cylinder, new Vector3(0.38f, 1.18f, 0.06f), new Vector3(18f, 0f, 0f), new Vector3(0.22f, 0.06f, 0.22f), mats["StormwindGold"]);
            }

            var col = visual.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.0f, 0f);
            col.size = new Vector3(3.6f, 2.0f, 2.2f);
            visual.SetActive(false);

            WorldStationIndicator.Attach(
                root.transform,
                new Vector3(0f, 3.25f, 0f),
                "JEWELER'S BENCH",
                "[E] Craft Jewelry",
                new Color(0.45f, 0.85f, 1.0f),
                builtGate: visual);

            var station = root.AddComponent<CampCraftingStation>();
            station.stationKind = CraftingStationKind.JewelerBench;
            station.campUpgradeId = UpgradeCatalog.CampJewelerBench;
            station.menuToOpen = ActiveMenu.JewelerBench;
            station.promptLabel = "[E] Jeweler's Bench — Craft Jewelry";
            station.stationVisual = visual;
            station.buildSiteMarker = marker;
        }

        private static void BuildMeatProcessor(Dictionary<string, Material> mats, GameObject meatDropPrefab)
        {
            var root = new GameObject("CampMeatProcessor");
            root.transform.position = new Vector3(11.4f, 0f, -3.8f);
            root.transform.rotation = Quaternion.Euler(0f, -108f, 0f);

            var bodyCol = root.AddComponent<BoxCollider>();
            bodyCol.center = new Vector3(0f, 1.05f, 0.15f);
            bodyCol.size = new Vector3(3.2f, 2.1f, 1.8f);

            var grinderBody = new GameObject("GrinderBody").transform;
            grinderBody.SetParent(root.transform, false);
            grinderBody.localPosition = Vector3.zero;

            // COMPLETELY OPEN-AIR Medieval Butcher's Mill & Meat Grinder (ZERO tent hiding it!)
            // Sturdy Glimvale Butcher Table (SM_Stylized_Table_B) + Dark-Iron Hopper/Chute + Spinning Glimvale Wooden Wheel!
            float tableTopY = 0.93f;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathGlimTableB) != null)
            {
                // SM_Stylized_Table_B is 3.47m along Z -> rotate 90 Y relative to root so broad butcher counter faces the player!
                var butcherTable = SettlementBuilder.PlaceGrounded(grinderBody, SettlementBuilder.PathGlimTableB, "ButcherTimberTable",
                    root.transform.position, root.transform.eulerAngles.y + 90f, 0.92f);
                if (butcherTable != null)
                {
                    var bt = SettlementBuilder.GetWorldRendererBounds(butcherTable, out bool ok);
                    if (ok) tableTopY = bt.max.y;
                }
                // Butcher cutting board, cleaver, and fresh meat cuts neatly arranged on the right end of the open butcher counter!
                SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimCuttingBoard, "ButcherBoard",
                    root.transform.TransformPoint(new Vector3(0.95f, tableTopY, 0.05f)), root.transform.eulerAngles.y + 15f, 1.25f);
                SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimKnife, "ButcherCleaver",
                    root.transform.TransformPoint(new Vector3(0.98f, tableTopY + 0.03f, 0.08f)), root.transform.eulerAngles.y + 70f, 1.15f);
                SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimMeatBone, "ButcherMeatCut",
                    root.transform.TransformPoint(new Vector3(1.28f, tableTopY, -0.18f)), root.transform.eulerAngles.y - 25f, 1.35f);
                SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimCookingPot, "ButcherStewPot",
                    root.transform.TransformPoint(new Vector3(2.25f, 0f, -0.10f)), 25f, 1.0f);
                SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimBarrel, "ButcherBrineBarrel",
                    root.transform.TransformPoint(new Vector3(-2.15f, 0f, -0.20f)), 10f, 1.02f);
            }
            else
            {
                MakePart(grinderBody, "WoodBaseFrame", PrimitiveType.Cube, new Vector3(0f, 0.46f, 0.0f), Vector3.zero, new Vector3(2.4f, 0.92f, 1.15f), mats["TreeBark"]);
            }

            // Heavy riveted dark-iron meat grinder mill seated cleanly atop the left-center of the open butcher table!
            float gY = tableTopY;
            MakePart(grinderBody, "IronMillBase",   PrimitiveType.Cube,     new Vector3(-0.28f, gY + 0.28f, 0.0f),  Vector3.zero,             new Vector3(1.18f, 0.56f, 0.88f), mats["GraniteDark"]);
            MakePart(grinderBody, "HopperFunnel",   PrimitiveType.Cylinder, new Vector3(-0.28f, gY + 0.72f, 0.0f),  Vector3.zero,             new Vector3(0.96f, 0.24f, 0.96f), mats["ArmorSteel"]);
            MakePart(grinderBody, "HopperBrassRim", PrimitiveType.Cube,     new Vector3(-0.28f, gY + 0.54f, 0.0f),  Vector3.zero,             new Vector3(1.24f, 0.08f, 0.94f), mats["StormwindGold"]);
            MakePart(grinderBody, "OutputSpout",    PrimitiveType.Cylinder, new Vector3(-0.18f, gY + 0.24f, 0.62f), new Vector3(90f, 22f, 0f), new Vector3(0.42f, 0.34f, 0.42f), mats["GraniteDark"]);
            MakePart(grinderBody, "SpoutLip",       PrimitiveType.Cylinder, new Vector3(-0.10f, gY + 0.24f, 0.81f), new Vector3(90f, 22f, 0f), new Vector3(0.48f, 0.06f, 0.48f), mats["StormwindGold"]);

            // Authentic spinning Glimvale wooden crank wheel mounted cleanly on the left side of the iron mill!
            var crank = new GameObject("CrankWheel").transform;
            crank.SetParent(grinderBody, false);
            crank.localPosition = new Vector3(-0.92f, gY + 0.32f, 0.0f);
            crank.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var wheelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathGlimWheel);
            if (wheelAsset != null)
            {
                var wInst = (GameObject)PrefabUtility.InstantiatePrefab(wheelAsset);
                wInst.name = "StylizedGrinderWheel";
                wInst.transform.SetParent(crank, false);
                wInst.transform.localPosition = Vector3.zero;
                wInst.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                wInst.transform.localScale = Vector3.one * 1.12f;
                StripCollidersAndAnimators(wInst, disableAnimator: true);
            }
            else
            {
                MakePart(crank, "WheelHub", PrimitiveType.Cylinder, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.46f, 0.10f, 0.46f), mats["TreeBark"]);
                MakePart(crank, "SpokeA", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.84f, 0.10f, 0.10f), mats["WorkTableWood"]);
                MakePart(crank, "SpokeB", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.10f, 0.84f, 0.10f), mats["WorkTableWood"]);
            }

            var hopperCenter = new GameObject("HopperCenter").transform;
            hopperCenter.SetParent(root.transform, false);
            hopperCenter.localPosition = new Vector3(-0.28f, gY + 0.72f, 0.65f);

            var chuteOut = new GameObject("OutputChutePoint").transform;
            chuteOut.SetParent(root.transform, false);
            chuteOut.localPosition = new Vector3(0.05f, gY + 0.28f, 1.38f);
            chuteOut.localRotation = Quaternion.Euler(0f, 22f, 0f);

            WorldStationIndicator.Attach(
                root.transform,
                new Vector3(0f, 3.05f, 0f),
                "MEAT GRINDER",
                "[E] Process Boar Carcasses",
                new Color(0.92f, 0.28f, 0.24f));

            var proc = root.AddComponent<CampMeatProcessor>();
            proc.hopperCenter = hopperCenter;
            proc.outputChutePoint = chuteOut;
            proc.meatDropPrefab = meatDropPrefab;
            proc.grinderBody = grinderBody;
            proc.crankWheel = crank;
            proc.progressFillBar = null;
        }

        private static void BuildStorageChest(Dictionary<string, Material> mats)
        {
            var root = new GameObject("CampStorageChest");
            root.transform.position = new Vector3(11.0f, 0f, 2.2f);
            root.transform.rotation = Quaternion.Euler(0f, -104f, 0f);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.88f, 0f);
            col.size = new Vector3(2.35f, 1.75f, 1.65f);

            var visualRoot = new GameObject("ChestVisual").transform;
            visualRoot.SetParent(root.transform, false);
            Transform lidBone = null;

            // Clean outdoor Storage Bay: Master Ornate Chest + Glimvale Companion Chest + Barrels & Provision Sacks (ZERO indoor shelves!)
            if (AssetDatabase.LoadAssetAtPath<GameObject>(SettlementBuilder.PathFurnChestA) != null)
            {
                SettlementBuilder.PlaceGrounded(visualRoot, SettlementBuilder.PathFurnChestA, "GrandTreasuryChest",
                    root.transform.position, root.transform.eulerAngles.y + 90f, 1.18f);
                SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimChest, "SideCompanionChest",
                    root.transform.TransformPoint(new Vector3(-1.75f, 0f, 0.15f)), root.transform.eulerAngles.y + 18f, 1.20f, addBoxCollider: true);
                SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathGlimBarrel, "TreasuryBarrel",
                    root.transform.TransformPoint(new Vector3(1.65f, 0f, -0.25f)), 20f, 1.02f, addBoxCollider: true);
                SettlementBuilder.PlaceGrounded(root.transform, SettlementBuilder.PathHfFoodPack, "TreasurySacks",
                    root.transform.TransformPoint(new Vector3(0.15f, 0f, -1.35f)), root.transform.eulerAngles.y + 12f, 0.72f);
            }
            else
            {
                var chestAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathChestPrefab);
                if (chestAsset != null)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(chestAsset);
                    inst.transform.SetParent(visualRoot, false);
                    inst.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                    inst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    inst.transform.localScale = Vector3.one * 1.15f;
                    StripCollidersAndAnimators(inst, disableAnimator: true);
                    UpgradeNonUrpMaterials(inst);

                    foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                    {
                        string lower = t.name.ToLowerInvariant();
                        if (lower == "up" || lower.Contains("lid") || lower.Contains("top"))
                        {
                            lidBone = t;
                            break;
                        }
                    }
                }
                else
                {
                    MakePart(visualRoot, "FallbackChest", PrimitiveType.Cube, new Vector3(0f, 0.65f, 0f), Vector3.zero, new Vector3(1.8f, 1.3f, 1.2f), mats["WorkTableWood"]);
                }
            }

            WorldStationIndicator.Attach(
                root.transform,
                new Vector3(0f, 2.65f, 0f),
                "STORAGE CHEST",
                "[E] Deposit Meat, Wood & Stone",
                new Color(0.95f, 0.76f, 0.25f));

            var depositCenter = new GameObject("ChestDepositCenter").transform;
            depositCenter.SetParent(root.transform, false);
            depositCenter.localPosition = new Vector3(0f, 1.05f, 0.25f);

            var chest = root.AddComponent<CampStorageChest>();
            chest.depositCenter = depositCenter;
            chest.chestVisualRoot = visualRoot;
            chest.lidBone = lidBone;
        }

        private static GameObject BuildPlayer(
            Dictionary<string, Material> mats,
            RuntimeAnimatorController heroController,
            GameObject boarCarcassPrefab,
            GameObject meatDropPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab)
        {
            var root = new GameObject("Player");
            root.tag = "Player";
            root.transform.position = new Vector3(0f, 0.0f, -6.2f);

            // Grounded CharacterController: center.y(0.98) - height/2(0.90) - skinWidth(0.08) == 0.00m local!
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.80f;
            cc.radius = 0.40f;
            cc.skinWidth = 0.08f;
            cc.center = new Vector3(0f, 0.98f, 0f);

            var bodyRoot = new GameObject("BodyRoot").transform;
            bodyRoot.SetParent(root.transform, false);

            var anim = root.AddComponent<PlayerProceduralAnim>();
            anim.bodyRoot = bodyRoot;

            var equip = root.AddComponent<HeroEquipmentVisuals>();
            equip.isPaperdollPreview = false;
            anim.equipmentVisuals = equip;

            Light torchLight = BuildModularHeroBody(bodyRoot, mats, heroController, anim, equip);

            // Dynamic Night Illumination Controller (Held Frontier Torch + 4 Always-On Hip Lanterns!)
            var lightCtrl = root.AddComponent<PlayerLightController>();
            lightCtrl.equipmentVisuals = equip;
            lightCtrl.hipLanternRoot = equip.hipLanternRoot;
            lightCtrl.torchLight = torchLight;

            if (equip.hipLanternRoot != null)
            {
                var hipLightGo = new GameObject("HipLanternGlowLight");
                hipLightGo.transform.SetParent(equip.hipLanternRoot, false);
                hipLightGo.transform.localPosition = new Vector3(-0.04f, -0.16f, 0.04f);
                var hipPt = hipLightGo.AddComponent<Light>();
                hipPt.type = LightType.Point;
                hipPt.color = new Color(1.00f, 0.78f, 0.42f);
                hipPt.intensity = 4.2f;
                hipPt.range = 14f;
                hipPt.shadows = LightShadows.None;
                hipPt.enabled = false;
                lightCtrl.lanternHipLight = hipPt;
            }

            var areaLightGo = new GameObject("HipLanternAreaFillLight");
            areaLightGo.transform.SetParent(root.transform, false);
            areaLightGo.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            var areaPt = areaLightGo.AddComponent<Light>();
            areaPt.type = LightType.Point;
            areaPt.color = new Color(1.00f, 0.84f, 0.54f);
            areaPt.intensity = 2.0f;
            areaPt.range = 16f;
            areaPt.shadows = LightShadows.None;
            areaPt.enabled = false;
            lightCtrl.lanternAreaLight = areaPt;

            var handsAnchor = new GameObject("HandsCarryAnchor").transform;
            handsAnchor.SetParent(bodyRoot, false);
            handsAnchor.localPosition = new Vector3(0f, 1.04f, 0.42f);
            anim.handsCarryAnchor = handsAnchor;

            var camTarget = new GameObject("CameraTarget").transform;
            camTarget.SetParent(root.transform, false);
            camTarget.localPosition = new Vector3(0f, 1.55f, 0f);

            var carryInv = root.AddComponent<PlayerCarryInventory>();
            carryInv.handsCarryAnchor = handsAnchor;
            carryInv.proceduralAnim = anim;
            carryInv.equipmentVisuals = equip;
            carryInv.boarCarcassPrefab = boarCarcassPrefab;
            carryInv.meatDropPrefab = meatDropPrefab;
            carryInv.woodDropPrefab = woodDropPrefab;
            carryInv.stoneDropPrefab = stoneDropPrefab;
            carryInv.boarHideMat = mats["BoarHide"];
            carryInv.boarGoldenMat = mats["GoldenBoar"];
            carryInv.meatCutMat = mats["MeatProp"];
            carryInv.woodLogMat = mats["TreeBark"];
            carryInv.stoneChunkMat = mats["Granite"];
            carryInv.boneMat = mats["BoarTusk"];

            root.AddComponent<PlayerVitals>();
            var tpc = root.AddComponent<ThirdPersonController>();
            var tpcSo = new SerializedObject(tpc);
            tpcSo.FindProperty("proceduralAnim").objectReferenceValue = anim;
            tpcSo.FindProperty("cameraFollowTarget").objectReferenceValue = camTarget;
            tpcSo.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<PlayerCombatGatherer>();
            root.AddComponent<PlayerInteractor>();

            // Castable 5-Rank Class Ultimate Controller ([R]) with subtle asset-pack spell VFX
            var ultCtrl = root.AddComponent<PlayerUltimateController>();
            ultCtrl.glowAdditiveMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Nora Squad/Demo Particles/Materials/M_NS_FX_Glow_Additive.mat");
            ultCtrl.starAdditiveMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Nora Squad/Demo Particles/Materials/M_NS_FX_Star_Additive.mat");
            ultCtrl.fireParticlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PathBossFireBurstPrefab);

            // Golden Spirit Wisp VFX (NS_FX_Projectile_Fire) for [G] Hunter's Boar-Sense Horn!
            var tracker = root.AddComponent<BoarTrackerController>();
            tracker.wispPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Nora Squad/Demo Particles/Prefabs/NS_FX_Projectile_Fire.prefab");

            WorldDropManager.ApplyLayerRecursively(root, WorldDropManager.PlayerLayer);

            return root;
        }

        private static void BuildCharacterPreviewStudio(Dictionary<string, Material> mats, RuntimeAnimatorController heroController)
        {
            var studioGo = new GameObject("CharacterPreviewStudio");
            studioGo.transform.position = new Vector3(0f, -250f, 0f);

            // Stone pedestal beneath hero's feet
            MakePart(studioGo.transform, "StudioPedestal", PrimitiveType.Cylinder,
                new Vector3(0f, -0.09f, 0f), Vector3.zero, new Vector3(1.65f, 0.09f, 1.65f), mats["GraniteDark"]);
            MakePart(studioGo.transform, "StudioGoldRing", PrimitiveType.Cylinder,
                new Vector3(0f, -0.01f, 0f), Vector3.zero, new Vector3(1.70f, 0.02f, 1.70f), mats["StormwindGold"]);

            var turntable = new GameObject("PreviewTurntable").transform;
            turntable.SetParent(studioGo.transform, false);

            var equip = studioGo.AddComponent<HeroEquipmentVisuals>();
            equip.isPaperdollPreview = true;
            BuildModularHeroBody(turntable, mats, heroController, null, equip);

            // Dramatic 3-point WoW portrait lighting
            var keyGo = new GameObject("PreviewKeyLight");
            keyGo.transform.SetParent(studioGo.transform, false);
            keyGo.transform.localPosition = new Vector3(1.8f, 2.4f, 2.2f);
            var keyL = keyGo.AddComponent<Light>();
            keyL.type = LightType.Point;
            keyL.color = new Color(1.0f, 0.92f, 0.78f);
            keyL.intensity = 10f;
            keyL.range = 10f;

            var rimGo = new GameObject("PreviewRimLight");
            rimGo.transform.SetParent(studioGo.transform, false);
            rimGo.transform.localPosition = new Vector3(-2.0f, 2.1f, -1.8f);
            var rimL = rimGo.AddComponent<Light>();
            rimL.type = LightType.Point;
            rimL.color = new Color(0.45f, 0.68f, 1.0f);
            rimL.intensity = 7.5f;
            rimL.range = 10f;

            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(studioGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.18f, 3.85f);
            camGo.transform.LookAt(studioGo.transform.position + new Vector3(0f, 1.04f, 0f));

            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.055f, 0.045f, 0.038f, 1f);
            cam.fieldOfView = 30f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            cam.enabled = false;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = false;

            var studio = studioGo.AddComponent<CharacterPreviewStudio>();
            studio.previewCamera = cam;
            studio.turntableRoot = turntable;
            studio.previewEquipment = equip;
        }

        private static AnimationClip LoadFirstAnimationClip(string assetPath)
        {
            var direct = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            if (direct != null) return direct;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    return clip;
            }
            return null;
        }

        private static RuntimeAnimatorController EnsureModularHeroAnimatorController()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(PathHeroController) != null)
                AssetDatabase.DeleteAsset(PathHeroController);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(PathHeroController);
            var ctrlLayers = ctrl.layers;
            ctrlLayers[0].iKPass = true;
            ctrl.layers = ctrlLayers;
            var sm = ctrl.layers[0].stateMachine;
            bool usePaidW02 = AssetDatabase.LoadAssetAtPath<GameObject>(PathPaidWarrior02Fbx) != null;

            void AddClipState(string stateName, string primaryPath, string fallbackPath, bool isDefault = false)
            {
                var st = sm.AddState(stateName);
                var clip = LoadFirstAnimationClip(primaryPath) ?? (!string.IsNullOrEmpty(fallbackPath) ? LoadFirstAnimationClip(fallbackPath) : null);
                if (clip != null) st.motion = clip;
                if (isDefault) sm.defaultState = st;
            }

            if (usePaidW02)
            {
                AddClipState("Idle",         PathPaidW02ClipIdle,    PathClipIdle,    isDefault: true);
                AddClipState("Walk",         PathPaidW02ClipWalk,    PathClipWalk);
                AddClipState("Run",          PathPaidW02ClipRun,     PathClipRun);
                AddClipState("Sprint",       PathPaidW02ClipSprint,  PathClipSprint);
                AddClipState("Jump",         PathPaidW02ClipJump,    PathClipJump);
                AddClipState("WeaponSwing1", PathPaidW02ClipAttack1, PathClipAttack1);
                AddClipState("WeaponSwing2", PathPaidW02ClipAttack2, PathClipAttack2);
                AddClipState("WeaponSwing3", PathPaidW02ClipAttack3, PathClipAttack1);
            }
            else
            {
                AddClipState("Idle",         PathClipIdle,    null, isDefault: true);
                AddClipState("Walk",         PathClipWalk,    null);
                AddClipState("Run",          PathClipRun,     null);
                AddClipState("Sprint",       PathClipSprint,  null);
                AddClipState("Jump",         PathClipJump,    null);
                AddClipState("WeaponSwing1", PathClipAttack1, null);
                AddClipState("WeaponSwing2", PathClipAttack2, null);
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static Material CreateWarriorArmorTierMaterial(Material srcMat, string outPath, Color tint, float metallic, float smoothness, Color emission)
        {
            if (srcMat == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(outPath);
            if (mat == null)
            {
                mat = new Material(srcMat);
                AssetDatabase.CreateAsset(mat, outPath);
            }
            else
            {
                mat.CopyPropertiesFromMaterial(srcMat);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0.001f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject MountHeadArmorFromGanzSe(Transform headRoot, GameObject ganzSePrefab, string smrName, float scale, Vector3 localOffset)
        {
            if (headRoot == null || ganzSePrefab == null) return null;
            foreach (var smr in ganzSePrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.gameObject.name != smrName || smr.sharedMesh == null) continue;
                var go = new GameObject(smrName.Replace(" ", "_"));
                go.transform.SetParent(headRoot, false);
                go.transform.localPosition = localOffset;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one * scale;

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = smr.sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = smr.sharedMaterials;
                UpgradeNonUrpMaterials(go);
                go.SetActive(false);
                return go;
            }
            return null;
        }

        private static Light BuildModularHeroBody(
            Transform parent,
            Dictionary<string, Material> mats,
            RuntimeAnimatorController heroController,
            PlayerProceduralAnim anim,
            HeroEquipmentVisuals equip)
        {
            Transform hipsBone = null, chestBone = null, upperChestBone = null, spineBone = null;
            Transform headBone = null, lArm = null, rArm = null, rFore = null, lLeg = null, rLeg = null, rHand = null;

            var paidW02Asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathPaidWarrior02Fbx);
            var ganzSeAsset  = AssetDatabase.LoadAssetAtPath<GameObject>(PathModularHeroPrefab);
            bool usePaidW02  = paidW02Asset != null;

            if (usePaidW02)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(paidW02Asset);
                inst.transform.SetParent(parent, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.94f;
                UpgradeNonUrpMaterials(inst);

                var hAnim = inst.GetComponentInChildren<Animator>(true);
                if (hAnim != null && hAnim.isHuman)
                {
                    hAnim.runtimeAnimatorController = heroController;
                    hAnim.applyRootMotion = false;
                    hAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    hAnim.enabled = true;

                    hipsBone       = hAnim.GetBoneTransform(HumanBodyBones.Hips);
                    spineBone      = hAnim.GetBoneTransform(HumanBodyBones.Spine);
                    chestBone      = hAnim.GetBoneTransform(HumanBodyBones.Chest) ?? spineBone;
                    upperChestBone = hAnim.GetBoneTransform(HumanBodyBones.UpperChest) ?? chestBone;
                    headBone       = hAnim.GetBoneTransform(HumanBodyBones.Head);
                    lArm           = hAnim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                    rArm           = hAnim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    rFore          = hAnim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                    lLeg           = hAnim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                    rLeg           = hAnim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                    rHand          = hAnim.GetBoneTransform(HumanBodyBones.RightHand);

                    if (anim != null)
                    {
                        anim.characterAnimator = hAnim;
                        anim.spine        = spineBone;
                        anim.chest        = chestBone;
                        anim.head         = headBone;
                        anim.leftArm      = lArm;
                        anim.leftForearm  = hAnim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                        anim.rightArm     = rArm;
                        anim.rightForearm = rFore;
                        anim.leftLeg      = lLeg;
                        anim.rightLeg     = rLeg;
                    }
                }

                // Wire Stylized Warrior 02 modular 4K meshes (Starter = bare muscular peasant + trousers!)
                var byName = new Dictionary<string, GameObject>(32);
                foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    string n = smr.gameObject.name;
                    byName[n] = smr.gameObject;
                    bool keepDefault =
                        n == "SK_body" || n == "SK_eyes" || n == "SK_glass" ||
                        n == "SK_brows" || n == "SK_hair" || n == "SK_beard" ||
                        n == "SK_moustache" || n == "SK_teeth" || n == "SK_tongue" ||
                        n == "SK_pants";
                    smr.gameObject.SetActive(keepDefault);
                }

                GameObject FindSmr(string key) => byName.TryGetValue(key, out var go) ? go : null;
                GameObject[] FindSet(params string[] keys)
                {
                    var list = new List<GameObject>(keys.Length);
                    foreach (var k in keys) if (byName.TryGetValue(k, out var go)) list.Add(go);
                    return list.ToArray();
                }

                equip.defaultHairVisual = FindSmr("SK_hair");
                equip.basePantsVisual   = FindSmr("SK_pants");

                // 5-Tier 4K PBR armor materials (kept inside .gitignored PaidAssets!)
                var baseClothMat = AssetDatabase.LoadAssetAtPath<Material>(PathPaidW02ClothMat);
                const string w02MatDir = "Assets/PaidAssets/StylizedWarrior_02/Materials";
                equip.tier1ArmorMaterial = baseClothMat;
                equip.tier2ArmorMaterial = CreateWarriorArmorTierMaterial(baseClothMat, w02MatDir + "/M_Warrior_02_Outrider.mat",
                    new Color(0.88f, 0.72f, 0.56f), metallic: 0.20f, smoothness: 0.42f, emission: Color.black);
                equip.tier3ArmorMaterial = CreateWarriorArmorTierMaterial(baseClothMat, w02MatDir + "/M_Warrior_02_Stormguard.mat",
                    new Color(0.70f, 0.80f, 0.96f), metallic: 0.44f, smoothness: 0.54f, emission: Color.black);
                equip.tier4ArmorMaterial = CreateWarriorArmorTierMaterial(baseClothMat, w02MatDir + "/M_Warrior_02_GrandMarshal.mat",
                    new Color(1.00f, 0.84f, 0.44f), metallic: 0.62f, smoothness: 0.64f, emission: new Color(0.12f, 0.08f, 0.01f));
                equip.tier5ArmorMaterial = CreateWarriorArmorTierMaterial(baseClothMat, w02MatDir + "/M_Warrior_02_Boarslayer.mat",
                    new Color(1.00f, 0.74f, 0.32f), metallic: 0.78f, smoothness: 0.74f, emission: new Color(0.24f, 0.14f, 0.02f));

                // Decoupled 6-Slot Modular Armor Progression (Shoulders, Chest, Hands, Legs, Feet all independent!):
                equip.shouldersParts    = FindSet("SK_fur");
                equip.chestQuiltedParts = FindSet("SK_suspenders", "SK_belt");
                equip.chestChainParts   = FindSet("SK_suspenders", "SK_belt", "SK_buckle");
                equip.chestMarshalParts = FindSet("SK_suspenders", "SK_belt", "SK_buckle");
                equip.handsParts        = FindSet("SK_gloves");
                equip.legsLeatherParts  = FindSet("SK_belt_planes");
                equip.legsSteelParts    = FindSet("SK_belt_planes");
                equip.legsChampionParts = FindSet("SK_belt_planes");
                equip.feetParts         = FindSet("SK_boots");

                // Head Slot: mount 3 real sculpted 3D helms/hoods onto world-aligned HeadArmorRoot (Viking beard pokes out!)
                if (headBone != null && ganzSeAsset != null)
                {
                    var headRoot = new GameObject("HeadArmorRoot").transform;
                    headRoot.position = headBone.position;
                    headRoot.rotation = parent.rotation;
                    headRoot.SetParent(headBone, worldPositionStays: true);

                    // GanzSe helm mesh vertices are baked around Y=1.544 head origin -> lower snugly onto W02's brow!
                    const float helmScale = 0.88f;
                    Vector3 helmOffset = new Vector3(0f, -1.544f * helmScale - 0.055f, 0.022f);
                    equip.headLinenHood     = MountHeadArmorFromGanzSe(headRoot, ganzSeAsset, "Head Armor Type 1 Color 3", helmScale, helmOffset);
                    equip.headIronHelm      = MountHeadArmorFromGanzSe(headRoot, ganzSeAsset, "Head Armor Type 4 Color 2", helmScale, helmOffset + new Vector3(0f, -0.01f, -0.015f));
                    equip.headLioncrestHelm = MountHeadArmorFromGanzSe(headRoot, ganzSeAsset, "Head Armor Type 2 Color 3", helmScale, helmOffset);
                }

                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }
            else if (ganzSeAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(ganzSeAsset);
                inst.transform.SetParent(parent, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.96f;
                UpgradeNonUrpMaterials(inst);

                var hAnim = inst.GetComponentInChildren<Animator>(true);
                if (hAnim != null && hAnim.isHuman)
                {
                    hAnim.runtimeAnimatorController = heroController;
                    hAnim.applyRootMotion = false;
                    hAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    hAnim.enabled = true;

                    hipsBone       = hAnim.GetBoneTransform(HumanBodyBones.Hips);
                    spineBone      = hAnim.GetBoneTransform(HumanBodyBones.Spine);
                    chestBone      = hAnim.GetBoneTransform(HumanBodyBones.Chest) ?? spineBone;
                    upperChestBone = hAnim.GetBoneTransform(HumanBodyBones.UpperChest) ?? chestBone;
                    headBone       = hAnim.GetBoneTransform(HumanBodyBones.Head);
                    lArm           = hAnim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                    rArm           = hAnim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    rFore          = hAnim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                    lLeg           = hAnim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                    rLeg           = hAnim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                    rHand          = hAnim.GetBoneTransform(HumanBodyBones.RightHand);

                    if (anim != null)
                    {
                        anim.characterAnimator = hAnim;
                        anim.spine        = spineBone;
                        anim.chest        = chestBone;
                        anim.head         = headBone;
                        anim.leftArm      = lArm;
                        anim.leftForearm  = hAnim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                        anim.rightArm     = rArm;
                        anim.rightForearm = rFore;
                        anim.leftLeg      = lLeg;
                        anim.rightLeg     = rLeg;
                    }
                }

                var byName = new Dictionary<string, GameObject>(256);
                foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    string n = smr.gameObject.name;
                    byName[n] = smr.gameObject;
                    bool keepDefault =
                        n == "Base Character Mesh" ||
                        n == "Eyes Type 1 Color 1" ||
                        n == "Eyebrow Type 1 Color 1" ||
                        n == "Ear Type 1" ||
                        n == "Nose Type 1" ||
                        n == "Hair Type 2 Color 2";
                    smr.gameObject.SetActive(keepDefault);
                }

                GameObject FindSmr(string key) => byName.TryGetValue(key, out var go) ? go : null;
                GameObject[] FindSet(params string[] keys)
                {
                    var list = new List<GameObject>(keys.Length);
                    foreach (var k in keys) if (byName.TryGetValue(k, out var go)) list.Add(go);
                    return list.ToArray();
                }

                equip.defaultHairVisual = FindSmr("Hair Type 2 Color 2");
                equip.headLinenHood     = FindSmr("Head Armor Type 1 Color 3");
                equip.headIronHelm      = FindSmr("Head Armor Type 4 Color 2");
                equip.headLioncrestHelm = FindSmr("Head Armor Type 2 Color 3");
                equip.shouldersParts    = FindSet("Belt Armor Type 1 Color 3");
                equip.chestQuiltedParts = FindSet("Chest Armor Type 2 Color 3", "Belt Armor Type 2 Color 3");
                equip.chestChainParts   = FindSet("Chest Armor Type 4 Color 2", "Belt Armor Type 4 Color 2");
                equip.chestMarshalParts = FindSet("Chest Armor Type 1 Color 3", "Belt Armor Type 1 Color 3");
                equip.handsParts        = FindSet("Arm Armor Type 4 Color 2");
                equip.legsLeatherParts  = FindSet("Legs Armor Type 4 Color 2");
                equip.legsSteelParts    = FindSet("Legs Armor Type 2 Color 3");
                equip.legsChampionParts = FindSet("Legs Armor Type 1 Color 3");
                equip.feetParts         = FindSet("Feet Armor Type 2 Color 3");

                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }

            Transform handSocket = new GameObject("RightHandSocket").transform;
            if (rHand != null)
            {
                if (usePaidW02 && rFore != null)
                {
                    // Align RightHandSocket in world space so weapon blades point cleanly FORWARD along the thumb & upright!
                    Vector3 armDir = (rHand.position - rFore.position).normalized;
                    Vector3 thumbFwd = Vector3.ProjectOnPlane(parent.forward, armDir).normalized;
                    if (thumbFwd.sqrMagnitude < 0.01f) thumbFwd = parent.forward;
                    Vector3 sockRight = -thumbFwd;
                    Vector3 sockFwd = Vector3.Cross(sockRight, armDir).normalized;
                    handSocket.position = rHand.position + armDir * 0.085f + thumbFwd * 0.02f;
                    handSocket.rotation = Quaternion.AngleAxis(48f, armDir) * Quaternion.LookRotation(sockFwd, armDir);
                    handSocket.SetParent(rHand, worldPositionStays: true);
                }
                else
                {
                    handSocket.SetParent(rHand, false);
                    handSocket.localPosition = new Vector3(0f, 0.06f, 0.02f);
                    handSocket.localRotation = Quaternion.Euler(0f, 90f, 0f);
                }
            }
            else
            {
                handSocket.SetParent(parent, false);
                handSocket.localPosition = new Vector3(0.4f, 0.95f, 0.2f);
            }
            if (anim != null) anim.rightHandSocket = handSocket;

            // ===== UPGRADABLE 3D BACKPACKS (4 Real Medieval RPG Packs, World-Aligned Outward at 0°!) =====
            Transform packParent = upperChestBone != null ? upperChestBone : (chestBone != null ? chestBone : parent);
            var packRoot = new GameObject("BackpackMountRoot").transform;
            if (usePaidW02 && packParent != null)
            {
                packRoot.position = packParent.position - parent.forward * 0.22f + Vector3.up * 0.04f;
                packRoot.rotation = parent.rotation;
                packRoot.SetParent(packParent, worldPositionStays: true);
            }
            else
            {
                packRoot.SetParent(packParent, false);
                packRoot.localPosition = new Vector3(0f, 0.05f, -0.22f);
                packRoot.localRotation = Quaternion.identity;
            }
            equip.backpackRoot = packRoot;

            equip.packWovenVisual = MountEquipPrefab(packRoot, "Pack_Woven", PathPackWovenPrefab,
                new Vector3(0f, 0.02f, -0.02f), Vector3.zero, Vector3.one * 0.78f, mats["LinenCloth"]);
            equip.packLeatherVisual = MountEquipPrefab(packRoot, "Pack_Leather", PathPackLeatherPrefab,
                new Vector3(0f, 0.00f, -0.02f), Vector3.zero, Vector3.one * 0.84f, mats["ArmorLeather"]);
            equip.packStormguardVisual = MountEquipPrefab(packRoot, "Pack_Stormguard", PathPackCampaignPrefab,
                new Vector3(0f, 0.00f, -0.03f), Vector3.zero, Vector3.one * 0.94f, mats["StormwindBlue"]);
            equip.packRuneforgedVisual = MountEquipPrefab(packRoot, "Pack_Runeforged", PathPackCampaignPrefab,
                new Vector3(0f, 0.01f, -0.035f), Vector3.zero, Vector3.one * 0.99f, mats["StormwindBlue"]);
            equip.packTitanVisual = MountEquipPrefab(packRoot, "Pack_Titan", PathPackCampaignPrefab,
                new Vector3(0f, 0.01f, -0.04f), Vector3.zero, Vector3.one * 1.05f, mats["StormwindGold"]);
            ApplyGoldenTintClone(equip.packTitanVisual, "Mat_PackTitan_Gilded");

            // ===== ALL 14 HAND-MOUNTED 3D WEAPONS & TOOLS (Mathematically audited & visually verified in palm!) =====
            // Canonical RightHandSocket frame:
            //   -X = blade/shaft tip forward out of thumb side of fist
            //   +X = handle/pommel tucked snugly in palm (+0.05..+0.16)
            //   +Y = cutting edge / hammer striking plane / crossguard plane
            //    Z = flat blade thickness centered at 0
            Quaternion rotUprightY       = Quaternion.Euler(0f, 0f, 90f);
            Quaternion rotUprightYBladeZ = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(0f, 90f, 0f);
            Quaternion rotUprightZBladeX = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(-90f, 0f, 0f);
            Quaternion rotFlipBladeY     = Quaternion.Euler(180f, 0f, 0f) * rotUprightYBladeZ;
            Quaternion rotHammerHeadY    = Quaternion.Euler(90f, 0f, 0f) * rotUprightY;
            Quaternion rotShortSwordFix  = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(90f, 0f, 0f) * rotUprightYBladeZ;
            Quaternion rotDaggerForward  = Quaternion.Euler(0f, 0f, 90f) * rotUprightYBladeZ;

            equip.toolStoneAxe = MountEquipPrefab(handSocket, "Tool_StoneAxe", PathAxeT1Prefab,
                new Vector3(-0.37f, 0.04f, 0f), Quaternion.identity, Vector3.one * 1.25f, mats["StoneToolHead"]);
            bool hasPaidAxe = File.Exists(PathAxeT2PaidPrefab);
            equip.toolIronAxe = MountEquipPrefab(handSocket, "Tool_IronAxe", hasPaidAxe ? PathAxeT2PaidPrefab : PathAxeT1Prefab,
                hasPaidAxe ? new Vector3(-0.22f, 0.00f, 0f) : new Vector3(-0.37f, 0.04f, 0f),
                hasPaidAxe ? rotFlipBladeY : Quaternion.identity,
                Vector3.one * (hasPaidAxe ? 0.95f : 1.32f), mats["ArmorSteel"]);
            equip.toolIronwoodCleaver = MountEquipPrefab(handSocket, "Tool_IronwoodCleaver", PathAxeT2Prefab,
                new Vector3(-0.48f, 0.04f, 0f), rotUprightYBladeZ, Vector3.one * 0.85f, mats["GemEmerald"]);
            equip.toolStormwoodWaraxe = MountEquipPrefab(handSocket, "Tool_StormwoodWaraxe", PathAxeT3Prefab,
                new Vector3(-0.56f, 0.04f, 0f), rotUprightYBladeZ, Vector3.one * 0.90f, mats["GemEmerald"]);
            equip.toolWorldsplitterAxe = MountEquipPrefab(handSocket, "Tool_WorldsplitterAxe", PathAxeT5Prefab,
                new Vector3(-0.56f, 0.04f, 0f), rotUprightYBladeZ, Vector3.one * 0.96f, mats["StormwindGold"]);
            equip.toolStonePickaxe = MountEquipPrefab(handSocket, "Tool_StonePickaxe", PathPickT1Prefab,
                new Vector3(-0.06f, 0.04f, 0f), rotUprightY, Vector3.one * 1.15f, mats["TreeBark"]);
            equip.toolStormsteelPickaxe = MountEquipPrefab(handSocket, "Tool_StormsteelPickaxe", PathPickT2Mesh,
                new Vector3(-0.10f, 0.04f, 0.03f), rotUprightZBladeX, Vector3.one * 1.30f, mats["ArmorSteel"],
                overrideMatPath: PathPickT2Mat);

            // Clubs / Maces / Warhammers
            equip.weaponBoarClub = MountEquipPrefab(handSocket, "Weapon_BoarClub", PathMaceT2Prefab,
                new Vector3(0f, 0.04f, 0f), rotUprightY, Vector3.one * 1.25f, mats["BoneClub"]);
            equip.weaponStormguardMace = MountEquipPrefab(handSocket, "Weapon_StormguardMace", PathClubT1Prefab,
                new Vector3(0f, 0.03f, 0f), rotUprightY, Vector3.one * 0.19f, mats["ArmorSteel"]);
            bool hasPaidHammer = File.Exists(PathHammerPaidPrefab);
            equip.weaponWarhammer = MountEquipPrefab(handSocket, "Weapon_Warhammer", hasPaidHammer ? PathHammerPaidPrefab : PathClubT1Prefab,
                new Vector3(-0.05f, 0.04f, 0f),
                hasPaidHammer ? rotHammerHeadY : rotUprightY,
                Vector3.one * (hasPaidHammer ? 1.05f : 0.23f), mats["StormwindGold"]);

            // Swords (Shortsword -> Knight Greatsword -> Blade of a Thousand Boars)
            equip.weaponShortSword = MountEquipPrefab(handSocket, "Weapon_ShortSword", PathShortSwordFreeMesh,
                new Vector3(-0.02f, 0.04f, 0f), rotShortSwordFix, Vector3.one * 0.72f, mats["ArmorSteel"]);
            bool hasPaidSword = File.Exists(PathKnightSwordPaid);
            equip.weaponKnightSword = MountEquipPrefab(handSocket, "Weapon_KnightSword", hasPaidSword ? PathKnightSwordPaid : PathGreatswordPrefab,
                hasPaidSword ? new Vector3(0.02f, 0.04f, 0.058f) : new Vector3(0.02f, 0.04f, 0f),
                rotUprightYBladeZ,
                Vector3.one * (hasPaidSword ? 0.95f : 0.48f), mats["ArmorSteel"]);
            equip.weaponBladeOfBoars = MountEquipPrefab(handSocket, "Weapon_BladeOfBoars", PathGreatswordPrefab,
                new Vector3(0.02f, 0.04f, 0f), rotUprightYBladeZ, Vector3.one * 0.56f, mats["StormwindGold"]);

            // Daggers (Stylized Dagger with free scaled-sword fallback on public clones!)
            bool hasPaidDagger = File.Exists(PathDaggerPaidPrefab);
            equip.weaponDagger = MountEquipPrefab(handSocket, "Weapon_Dagger", hasPaidDagger ? PathDaggerPaidPrefab : PathShortSwordFreeMesh,
                hasPaidDagger ? new Vector3(-0.21f, 0.04f, 0f) : new Vector3(-0.01f, 0.04f, 0f),
                hasPaidDagger ? rotDaggerForward : rotShortSwordFix,
                Vector3.one * (hasPaidDagger ? 0.95f : 0.42f), mats["ArmorSteel"]);

            // ===== FRONTIER TORCH WEAPON (Real Asset Club Shaft + Hearthvale Brazier Head + Glimvale Fire VFX!) =====
            Light torchLight = BuildTorchWeaponVisual(handSocket, mats, rotUprightY, equip.isPaperdollPreview, out GameObject torchGo);
            equip.weaponTorch = torchGo;

            // ===== ALWAYS-ON HIP LANTERNS (4 Escalating Tiers Mounted on Left Hip!) =====
            BuildHipLanternMount(parent, hipsBone, spineBone, mats, equip);

            return torchLight;
        }

        private static Mesh FindSubMeshInFbx(string fbxPath, string meshName)
        {
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is Mesh m && m.name == meshName)
                    return m;
            }
            return null;
        }

        private static Light BuildTorchWeaponVisual(
            Transform handSocket,
            Dictionary<string, Material> mats,
            Quaternion rotUprightY,
            bool isPaperdollPreview,
            out GameObject torchHolder)
        {
            torchHolder = new GameObject("Weapon_Torch");
            torchHolder.transform.SetParent(handSocket, false);

            var rig = new GameObject("TorchRig").transform;
            rig.SetParent(torchHolder.transform, false);
            rig.localPosition = new Vector3(0.06f, 0.04f, 0f);
            rig.localRotation = rotUprightY;

            // 1. Sculpted wooden torch shaft (reuses LowPolyWeaponsPack's clean wooden Club mesh with weathered bark material!)
            Mesh clubMesh = FindSubMeshInFbx(PathLowPolyWeaponsFbx, "Club");
            if (clubMesh != null)
            {
                var shaft = new GameObject("TorchWoodShaft");
                shaft.transform.SetParent(rig, false);
                shaft.transform.localPosition = new Vector3(0f, -0.08f, 0f);
                shaft.transform.localRotation = Quaternion.identity;
                shaft.transform.localScale = new Vector3(0.145f, 0.155f, 0.145f);
                var mf = shaft.AddComponent<MeshFilter>();
                mf.sharedMesh = clubMesh;
                var mr = shaft.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mats["TreeBark"];
            }
            else
            {
                MakePart(rig, "TorchWoodShaft", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(0.055f, 0.34f, 0.055f), mats["TreeBark"]);
            }

            // Leather grip wrap near palm + dark iron neck collar
            MakePart(rig, "TorchGripWrap", PrimitiveType.Cylinder,
                new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.068f, 0.11f, 0.068f), mats["ArmorLeather"]);
            MakePart(rig, "TorchIronCollar", PrimitiveType.Cylinder,
                new Vector3(0f, 0.50f, 0f), Vector3.zero, new Vector3(0.095f, 0.045f, 0.095f), mats["GraniteDark"]);

            // 2. Iron fire-cup brazier cage at the top (Hearthvale SM_Brazier_03 auto-fitted to torch head!)
            var brazierAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathTorchBrazierFbx);
            if (brazierAsset != null)
            {
                var bz = (GameObject)PrefabUtility.InstantiatePrefab(brazierAsset);
                bz.name = "TorchBrazierHead";
                bz.transform.SetParent(rig, false);
                bz.transform.localPosition = new Vector3(0f, 0.52f, 0f);
                bz.transform.localRotation = Quaternion.identity;
                bz.transform.localScale = Vector3.one;
                StripCollidersAndAnimators(bz, disableAnimator: true);
                foreach (var r in bz.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = mats["GraniteDark"];

                Bounds b = SettlementBuilder.GetWorldRendererBounds(bz, out bool hasB);
                if (hasB && b.size.magnitude > 0.001f)
                {
                    float maxHoriz = Mathf.Max(b.size.x, b.size.z, 0.01f);
                    float targetScale = 0.17f / maxHoriz;
                    bz.transform.localScale = Vector3.one * targetScale;
                    // Re-seat cup bottom flush onto collar at local y=0.49
                    Vector3 centerOff = rig.InverseTransformPoint(b.center) - bz.transform.localPosition;
                    bz.transform.localPosition = new Vector3(-centerOff.x * targetScale, 0.55f - centerOff.y * targetScale, -centerOff.z * targetScale);
                }
            }
            else
            {
                MakePart(rig, "TorchPitchWrap", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.56f, 0f), Vector3.zero, new Vector3(0.12f, 0.09f, 0.12f), mats["GraniteDark"]);
            }

            // 3. Glowing hot ember coal core right inside the torch crown
            MakePart(rig, "TorchEmberCore", PrimitiveType.Sphere,
                new Vector3(0f, 0.61f, 0f), Vector3.zero, new Vector3(0.115f, 0.135f, 0.115f), mats["CampfireEmber"]);

            // 4. Real stylized Glimvale flipbook fire VFX + trailing sparks!
            SettlementBuilder.BuildRoaringFireVFX(
                rig,
                new Vector3(0f, 0.64f, 0f),
                fireScale: 0.24f,
                includeSmoke: false,
                fallbackFlameMat: mats["CampfireFlame"]);

            // Keep core flame particles in Local space so the flame hugs the moving torch tip while sparks trail in World space!
            foreach (var ps in rig.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                bool isSparks = ps.gameObject.name.Contains("Spark");
                main.simulationSpace = isSparks ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
                if (!isSparks)
                {
                    main.maxParticles = 18;
                    var em = ps.emission;
                    em.rateOverTimeMultiplier *= 0.85f;
                }
                else
                {
                    main.maxParticles = 18;
                    var em = ps.emission;
                    em.rateOverTime = 10f;
                }
            }

            // 5. Dynamic Point Light mounted at flame crown (live player only — Paperdoll stays cleanly lit!)
            Light torchLight = null;
            if (!isPaperdollPreview)
            {
                var lightGo = new GameObject("TorchFireLight");
                lightGo.transform.SetParent(rig, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
                torchLight = lightGo.AddComponent<Light>();
                torchLight.type = LightType.Point;
                torchLight.color = new Color(1.00f, 0.64f, 0.24f);
                torchLight.intensity = 6.5f;
                torchLight.range = 18f;
                torchLight.shadows = LightShadows.None;
                torchLight.enabled = false;
            }

            torchHolder.SetActive(false);
            return torchLight;
        }

        private static Material SaveHipLanternMaterial(string matName, Color tint, float metallic, float smoothness, Color emissionColor)
        {
            string path = $"{MatDir}/{matName}.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = lit;

            var albedoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PathLanternAlbedoTex);
            var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PathLanternNormalTex);
            var emissTex  = AssetDatabase.LoadAssetAtPath<Texture2D>(PathLanternEmissiveTex);

            if (albedoTex != null) mat.SetTexture("_BaseMap", albedoTex);
            if (normalTex != null)
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.EnableKeyword("_EMISSION");
            if (emissTex != null) mat.SetTexture("_EmissionMap", emissTex);
            mat.SetColor("_EmissionColor", emissionColor);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildHipLanternMount(
            Transform heroRoot,
            Transform hipsBone,
            Transform spineBone,
            Dictionary<string, Material> mats,
            HeroEquipmentVisuals equip)
        {
            Transform hipParent = hipsBone != null ? hipsBone : (spineBone != null ? spineBone : heroRoot);
            var hipRoot = new GameObject("HipLanternMountRoot").transform;
            if (hipsBone != null)
            {
                // World-aligned belt anchor on the hero's LEFT hip (cleanly outside thigh & tunic, zero bone-axis twist!)
                hipRoot.position = hipsBone.position - heroRoot.right * 0.24f + heroRoot.forward * 0.04f - Vector3.up * 0.02f;
                hipRoot.rotation = heroRoot.rotation;
                hipRoot.SetParent(hipsBone, worldPositionStays: true);
            }
            else
            {
                hipRoot.SetParent(hipParent, false);
                hipRoot.localPosition = new Vector3(-0.24f, 0.92f, 0.04f);
                hipRoot.localRotation = Quaternion.identity;
            }
            equip.hipLanternRoot = hipRoot;

            var matT1 = SaveHipLanternMaterial("Mat_HipLantern_T1_Iron",
                new Color(0.58f, 0.55f, 0.52f), metallic: 0.35f, smoothness: 0.34f, new Color(1.50f, 0.78f, 0.22f));
            var matT2 = SaveHipLanternMaterial("Mat_HipLantern_T2_Brass",
                new Color(0.95f, 0.76f, 0.44f), metallic: 0.62f, smoothness: 0.52f, new Color(2.40f, 1.48f, 0.42f));
            var matT3 = SaveHipLanternMaterial("Mat_HipLantern_T3_Emberstone",
                new Color(0.76f, 0.86f, 1.00f), metallic: 0.78f, smoothness: 0.68f, new Color(3.60f, 2.50f, 1.05f));
            var matT4 = SaveHipLanternMaterial("Mat_HipLantern_T4_Sunforged",
                new Color(1.00f, 0.88f, 0.46f), metallic: 0.88f, smoothness: 0.82f, new Color(5.20f, 4.30f, 2.40f));

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var coreT1 = SaveLitMat("Mat_LanternCore_T1", lit, new Color(1.0f, 0.74f, 0.32f), 0.2f, new Color(2.2f, 1.2f, 0.35f));
            var coreT2 = SaveLitMat("Mat_LanternCore_T2", lit, new Color(1.0f, 0.84f, 0.46f), 0.2f, new Color(3.2f, 2.1f, 0.65f));
            var coreT3 = SaveLitMat("Mat_LanternCore_T3", lit, new Color(1.0f, 0.92f, 0.68f), 0.2f, new Color(4.6f, 3.4f, 1.50f));
            var coreT4 = SaveLitMat("Mat_LanternCore_T4", lit, new Color(1.0f, 0.97f, 0.84f), 0.2f, new Color(6.5f, 5.5f, 3.20f));

            equip.lanternIronVisual       = MountHipLanternTier(hipRoot, "HipLantern_T1_Iron",       0.56f, matT1, coreT1, addSolarMotes: false, mats["CampfireFlame"]);
            equip.lanternBrassVisual      = MountHipLanternTier(hipRoot, "HipLantern_T2_Brass",      0.62f, matT2, coreT2, addSolarMotes: false, mats["CampfireFlame"]);
            equip.lanternEmberstoneVisual = MountHipLanternTier(hipRoot, "HipLantern_T3_Emberstone", 0.68f, matT3, coreT3, addSolarMotes: false, mats["CampfireFlame"]);
            equip.lanternSunforgedVisual  = MountHipLanternTier(hipRoot, "HipLantern_T4_Sunforged",  0.74f, matT4, coreT4, addSolarMotes: true,  mats["CampfireFlame"]);
        }

        private static GameObject MountHipLanternTier(
            Transform hipRoot,
            string objName,
            float scale,
            Material bodyMat,
            Material coreGlowMat,
            bool addSolarMotes,
            Material particleMat)
        {
            var holder = new GameObject(objName);
            holder.transform.SetParent(hipRoot, false);

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathHipLanternPrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.name = "LanternMesh";
                inst.transform.SetParent(holder.transform, false);
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * scale;
                // SM_Lantern_a top handle ring sits at local y = 0.44m -> offset downward so the ring clips directly to the belt!
                inst.transform.localPosition = new Vector3(0f, -0.44f * scale, 0f);

                StripCollidersAndAnimators(inst, disableAnimator: true);
                foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true))
                    Object.DestroyImmediate(mb);
                foreach (var l in inst.GetComponentsInChildren<Light>(true))
                    Object.DestroyImmediate(l.gameObject);

                // Remove LODGroup & lower LOD meshes so the compact hip lantern ALWAYS renders crisp LOD0!
                var lodGrp = inst.GetComponentInChildren<LODGroup>(true);
                if (lodGrp != null) Object.DestroyImmediate(lodGrp);
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.gameObject.name.Contains("_LOD1") || r.gameObject.name.Contains("_LOD2"))
                    {
                        Object.DestroyImmediate(r.gameObject);
                        continue;
                    }
                    r.sharedMaterial = bodyMat;
                }

                // Glowing inner lantern core visible through the medieval iron lattice
                MakePart(holder.transform, "LanternGlowCore", PrimitiveType.Sphere,
                    new Vector3(0f, -0.27f * scale, 0f), Vector3.zero, Vector3.one * (0.11f * scale), coreGlowMat);
            }
            else
            {
                // Clean sculpted fallback hip lantern if HIVEMIND pack is absent
                MakePart(holder.transform, "LanternRing", PrimitiveType.Cylinder,
                    new Vector3(0f, -0.02f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.05f, 0.012f, 0.05f), bodyMat);
                MakePart(holder.transform, "LanternCap", PrimitiveType.Cylinder,
                    new Vector3(0f, -0.07f * scale, 0f), Vector3.zero, new Vector3(0.18f * scale, 0.03f * scale, 0.18f * scale), bodyMat);
                MakePart(holder.transform, "LanternGlass", PrimitiveType.Cylinder,
                    new Vector3(0f, -0.19f * scale, 0f), Vector3.zero, new Vector3(0.14f * scale, 0.11f * scale, 0.14f * scale), coreGlowMat);
                MakePart(holder.transform, "LanternBase", PrimitiveType.Cylinder,
                    new Vector3(0f, -0.31f * scale, 0f), Vector3.zero, new Vector3(0.18f * scale, 0.03f * scale, 0.18f * scale), bodyMat);
            }

            if (addSolarMotes)
            {
                var motesGo = new GameObject("SolarLanternMotes");
                motesGo.transform.SetParent(holder.transform, false);
                motesGo.transform.localPosition = new Vector3(0f, -0.26f * scale, 0f);
                var ps = motesGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;
                main.playOnAwake = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.055f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.94f, 0.62f), new Color(1.0f, 0.78f, 0.24f));
                main.maxParticles = 14;
                var em = ps.emission;
                em.rateOverTime = 8f;
                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Sphere;
                sh.radius = 0.09f;
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
                var pr = motesGo.GetComponent<ParticleSystemRenderer>();
                if (particleMat != null) pr.sharedMaterial = particleMat;
            }

            holder.SetActive(false);
            return holder;
        }

        private static void ApplyGoldenTintClone(GameObject root, string matAssetName)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var src = r.sharedMaterial;
                if (src == null) continue;
                string outPath = $"{MatDir}/{matAssetName}.mat";
                var goldMat = AssetDatabase.LoadAssetAtPath<Material>(outPath);
                if (goldMat == null)
                {
                    goldMat = new Material(src);
                    AssetDatabase.CreateAsset(goldMat, outPath);
                }
                else
                {
                    goldMat.CopyPropertiesFromMaterial(src);
                }
                if (goldMat.HasProperty("_BaseColor"))
                    goldMat.SetColor("_BaseColor", new Color(1.0f, 0.84f, 0.42f));
                goldMat.EnableKeyword("_EMISSION");
                if (goldMat.HasProperty("_EmissionColor"))
                    goldMat.SetColor("_EmissionColor", new Color(0.22f, 0.16f, 0.04f));
                EditorUtility.SetDirty(goldMat);
                r.sharedMaterial = goldMat;
            }
        }

        private static GameObject MountEquipPrefab(
            Transform parent, string name, string prefabPath,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material fallbackMat,
            string overrideMatPath = null)
        {
            return MountEquipPrefab(parent, name, prefabPath, localPos, Quaternion.Euler(localEuler), localScale, fallbackMat, overrideMatPath);
        }

        private static GameObject MountEquipPrefab(
            Transform parent, string name, string prefabPath,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, Material fallbackMat,
            string overrideMatPath = null)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(holder.transform, false);
                inst.transform.localPosition = localPos;
                inst.transform.localRotation = localRot;
                inst.transform.localScale = localScale;
                StripCollidersAndAnimators(inst, disableAnimator: true);
                foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true))
                    Object.DestroyImmediate(mb);
                if (!string.IsNullOrEmpty(overrideMatPath))
                {
                    var ovMat = AssetDatabase.LoadAssetAtPath<Material>(overrideMatPath);
                    if (ovMat != null)
                    {
                        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                            r.sharedMaterial = ovMat;
                    }
                }
                UpgradeNonUrpMaterials(inst);
            }
            else
            {
                Debug.LogWarning($"[SceneBuilder] Equipment asset not found at '{prefabPath}' for {name}; using fallback.");
                MakePart(holder.transform, "FallbackMesh", PrimitiveType.Cube, localPos, localRot.eulerAngles, localScale * 0.3f, fallbackMat);
            }
            holder.SetActive(false);
            return holder;
        }

        private static CinemachineInputAxisController BuildCameras(GameObject player)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = player.transform.position + new Vector3(0f, 3.8f, -6.8f);
            camGo.transform.LookAt(player.transform.position + Vector3.up * 1.4f);

            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 58f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 900f;

            var urpData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = true;

            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();

            var vcamGo = new GameObject("PlayerFollowCamera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var target = player.transform.Find("CameraTarget") ?? player.transform;
            vcam.Target.TrackingTarget = target;
            vcam.Lens.FieldOfView = 58f;

            var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
            orbital.Radius = 6.8f;
            orbital.TargetOffset = new Vector3(0f, 0.25f, 0f);
            orbital.HorizontalAxis.Value = 0f;
            orbital.VerticalAxis.Value = 18f;
            orbital.VerticalAxis.Range = new Vector2(6f, 65f);
            orbital.RadialAxis.Range = new Vector2(0.55f, 1.85f);
            orbital.RadialAxis.Value = 1.0f;

            var composer = vcamGo.AddComponent<CinemachineRotationComposer>();
            composer.TargetOffset = new Vector3(0f, 0.25f, 0f);

            var inputAxis = vcamGo.AddComponent<CinemachineInputAxisController>();
            inputAxis.AutoEnableInputs = true;

            vcamGo.AddComponent<CinemachineImpulseListener>();
            return inputAxis;
        }

        private static void BuildManagers(
            GameObject boarPrefab,
            GameObject boarCarcassPrefab,
            GameObject[] treePrefabs,
            GameObject[] rockPrefabs,
            GameObject pickupPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab,
            GameObject borderWallPrefab,
            Material farGroundMat,
            Material particleMat,
            Material towerRoofMat)
        {
            var mgr = new GameObject("GameManagers");
            mgr.AddComponent<GameState>();
            mgr.AddComponent<WorldDropManager>();

            var spawner = mgr.AddComponent<WorldSpawner>();
            spawner.boarPrefab = boarPrefab;
            spawner.boarCarcassPrefab = boarCarcassPrefab;
            spawner.treePrefab = treePrefabs[0];
            spawner.treePrefabs = treePrefabs;
            spawner.rockPrefab = rockPrefabs[0];
            spawner.rockPrefabs = rockPrefabs;
            spawner.pickupPrefab = pickupPrefab;
            spawner.woodDropPrefab = woodDropPrefab;
            spawner.stoneDropPrefab = stoneDropPrefab;
            spawner.bossFireProjectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PathBossFireProjPrefab);
            spawner.bossFireBurstPrefab      = AssetDatabase.LoadAssetAtPath<GameObject>(PathBossFireBurstPrefab);
            spawner.bossSmokeBurstPrefab     = AssetDatabase.LoadAssetAtPath<GameObject>(PathBossSmokeBurstPrefab);
            spawner.worldBossPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(PathWbT1Werewolf),
                AssetDatabase.LoadAssetAtPath<GameObject>(PathWbT2Orc),
                AssetDatabase.LoadAssetAtPath<GameObject>(PathWbT3Cyclops),
                AssetDatabase.LoadAssetAtPath<GameObject>(PathWbT4Hydra),
                AssetDatabase.LoadAssetAtPath<GameObject>(PathWbT5DemonLord)
            };
            spawner.borderWallPrefab = borderWallPrefab;
            spawner.borderWallTowerRoofMat = towerRoofMat;
            spawner.farGroundMaterial = farGroundMat;

            // AAA 2-Tier Long-Range Opaque GPU-Instanced Grass (130m draw distance, ZERO alpha overdraw, smooth GPU fade!)
            var foliage = mgr.AddComponent<AmbientFoliageRenderer>();
            var fLayers = new List<AmbientFoliageRenderer.FoliageLayer>(8);

            var grassNearMesh = SaveOrUpdateMesh($"{ArtDir}/StylizedOpaqueGrassClump.asset", AmbientFoliageRenderer.BuildStylizedOpaqueGrassMesh());
            var grassFarMesh  = SaveOrUpdateMesh($"{ArtDir}/StylizedOpaqueGrassFarLOD.asset", AmbientFoliageRenderer.BuildStylizedFarGrassMesh());

            var grassShader = Shader.Find("Incremental/StylizedGrassInstanced") ?? Shader.Find("Universal Render Pipeline/Lit");
            var grassNearMat = SaveGrassMaterial($"{MatDir}/Mat_StylizedOpaqueGrass.mat", grassShader, fadeInStart: 0f, fadeInEnd: 0f, fadeStart: 44f, fadeEnd: 58f);
            var grassFarMat  = SaveGrassMaterial($"{MatDir}/Mat_StylizedOpaqueGrassFar.mat", grassShader, fadeInStart: 38f, fadeInEnd: 52f, fadeStart: 98f, fadeEnd: 132f);

            // Near Lush Grass (0m -> 58m, 16x16 cells = ~145 clumps/cell)
            fLayers.Add(new AmbientFoliageRenderer.FoliageLayer
            {
                label = "StylizedOpaqueGrassNear",
                mesh = grassNearMesh,
                materials = new[] { grassNearMat },
                countPerCell = 145,
                minScale = 0.90f,
                maxScale = 1.45f,
                heightMultiplier = 1.0f,
                yOffset = -0.02f,
                minRadius = 0f,
                maxRadius = 58f,
                seedSalt = 101,
                useOrganicClumping = true,
                useShaderDistanceFade = true
            });

            // Far Rolling-Hill Grass (38m -> 132m, ultra-cheap 15-tri tufts so distant hillsides stay lush all the way to the trees!)
            fLayers.Add(new AmbientFoliageRenderer.FoliageLayer
            {
                label = "StylizedOpaqueGrassFar",
                mesh = grassFarMesh,
                materials = new[] { grassFarMat },
                countPerCell = 85,
                minScale = 1.15f,
                maxScale = 1.75f,
                heightMultiplier = 1.0f,
                yOffset = -0.025f,
                minRadius = 38f,
                maxRadius = 132f,
                seedSalt = 109,
                useOrganicClumping = true,
                useShaderDistanceFade = true
            });

            // Fix OniValley SM_Fern, Elephant-Ear Bush & Pampas dark canopy lighting -> vibrant sunlit URP cutout materials!
            Material fixedFernMat  = BuildSunlitFernMaterial();
            Material fixedBushMat  = SettlementBuilder.BuildSunlitCutoutMaterialFromPrefab(SettlementBuilder.PathOniElephantBush, "Assets/Art/Materials/Mat_SunlitElephantBush.mat", new Color(0.46f, 0.78f, 0.24f, 1f), 0.35f);
            Material fixedPampaMat = SettlementBuilder.BuildSunlitCutoutMaterialFromPrefab(SettlementBuilder.PathOniPampaGroup,   "Assets/Art/Materials/Mat_SunlitPampaReed.mat",   new Color(0.86f, 0.80f, 0.56f, 1f), 0.32f);

            // Ferns & Wildflowers (92m-108m) + User-selected Clovers, Mushrooms, Jade Lotus, Bushes & Pampas (feathering softly into settlement edges!)
            TryAddFoliageLayer(fLayers, "WoodlandFern", PathPaidFernStyl,     countPerCell: 5, minScale: 0.52f, maxScale: 0.88f, heightMult: 1.0f, yOffset: -0.02f, maxRadius: 92f,  seedSalt: 202, preferLodIndex: 0, materialOverride: fixedFernMat, customCampInner: 21f, customCampOuter: 30f);
            TryAddFoliageLayer(fLayers, "YellowFlower", PathPaidFlowerYellow, countPerCell: 7, minScale: 1.45f, maxScale: 2.20f, heightMult: 1.0f, yOffset: -0.08f, maxRadius: 108f, seedSalt: 303, preferLodIndex: 2, customCampInner: 18f, customCampOuter: 28f);
            TryAddFoliageLayer(fLayers, "BlueFlower",   PathPaidFlowerBlue,   countPerCell: 7, minScale: 1.45f, maxScale: 2.15f, heightMult: 1.0f, yOffset: 0.00f,  maxRadius: 108f, seedSalt: 404, preferLodIndex: 0, customCampInner: 18f, customCampOuter: 28f);
            TryAddFoliageLayer(fLayers, "PinkFlower",   PathPaidFlowerPink,   countPerCell: 5, minScale: 0.58f, maxScale: 0.92f, heightMult: 1.0f, yOffset: -0.01f, maxRadius: 102f, seedSalt: 505, preferLodIndex: 2, customCampInner: 18f, customCampOuter: 28f);
            TryAddFoliageLayer(fLayers, "WhiteDaisy",   PathPaidFlowerWhite,  countPerCell: 5, minScale: 0.60f, maxScale: 0.94f, heightMult: 1.0f, yOffset: -0.01f, maxRadius: 102f, seedSalt: 606, preferLodIndex: 1, customCampInner: 18f, customCampOuter: 28f);

            // Newly selected Wildwood & Stylized Nature ground flora interspersed throughout the world AND settlement edges!
            // Uses lightweight LOD2 meshes & balanced close/mid radii so FPS stays silky smooth (90-120+ FPS)!
            TryAddFoliageLayer(fLayers, "WildClovers",  SettlementBuilder.PathWildClovers04,   countPerCell: 3, minScale: 0.65f, maxScale: 1.15f, heightMult: 1.0f, yOffset: -0.01f, maxRadius: 62f, seedSalt: 707, preferLodIndex: 2, customCampInner: 16f, customCampOuter: 26f);
            TryAddFoliageLayer(fLayers, "MushRed",      SettlementBuilder.PathWildMushRed,     countPerCell: 2, minScale: 0.36f, maxScale: 0.62f, heightMult: 1.0f, yOffset: -0.01f, maxRadius: 56f, seedSalt: 808, preferLodIndex: 2, customCampInner: 16f, customCampOuter: 25f);
            TryAddFoliageLayer(fLayers, "MushYellow",   SettlementBuilder.PathWildMushYellow,  countPerCell: 1, minScale: 0.28f, maxScale: 0.48f, heightMult: 1.0f, yOffset: -0.01f, maxRadius: 54f, seedSalt: 818, preferLodIndex: 2, customCampInner: 16f, customCampOuter: 25f);
            TryAddFoliageLayer(fLayers, "MushBrown",    SettlementBuilder.PathWildMushBrown,   countPerCell: 1, minScale: 0.38f, maxScale: 0.65f, heightMult: 1.0f, yOffset: -0.01f, maxRadius: 54f, seedSalt: 828, preferLodIndex: 2, customCampInner: 16f, customCampOuter: 25f);
            TryAddFoliageLayer(fLayers, "OniMushroom",  SettlementBuilder.PathOniMushroom,     countPerCell: 2, minScale: 0.85f, maxScale: 1.35f, heightMult: 1.0f, yOffset: -0.01f, maxRadius: 52f, seedSalt: 838, preferLodIndex: 0, customCampInner: 16f, customCampOuter: 25f);
            TryAddFoliageLayer(fLayers, "JadeLotus",    SettlementBuilder.PathOniJadeLotus,    countPerCell: 1, minScale: 1.45f, maxScale: 2.25f, heightMult: 1.0f, yOffset:  0.00f, maxRadius: 46f, seedSalt: 848, preferLodIndex: 0, customCampInner: 18f, customCampOuter: 27f);
            TryAddFoliageLayer(fLayers, "ElephantBush", SettlementBuilder.PathOniElephantBush, countPerCell: 1, minScale: 0.22f, maxScale: 0.36f, heightMult: 1.0f, yOffset: -0.02f, maxRadius: 68f, seedSalt: 858, preferLodIndex: 0, materialOverride: fixedBushMat,  customCampInner: 21f, customCampOuter: 31f);
            TryAddFoliageLayer(fLayers, "PampaCluster", SettlementBuilder.PathOniPampaGroup,   countPerCell: 2, minScale: 0.72f, maxScale: 1.15f, heightMult: 1.0f, yOffset: -0.02f, maxRadius: 88f, seedSalt: 868, preferLodIndex: 0, materialOverride: fixedPampaMat, customCampInner: 21f, customCampOuter: 31f);
            TryAddFoliageLayer(fLayers, "PampaStem",    SettlementBuilder.PathOniPampaStem,    countPerCell: 2, minScale: 0.75f, maxScale: 1.18f, heightMult: 1.0f, yOffset: -0.02f, maxRadius: 82f, seedSalt: 878, preferLodIndex: 0, materialOverride: fixedPampaMat, customCampInner: 21f, customCampOuter: 31f);
            foliage.layers = fLayers.ToArray();

            // Periodic Living Sky Bird Flocks (4K Animated Ravens & White Pigeons!)
            var birds = mgr.AddComponent<AmbientBirdFlockManager>();
            birds.ravenPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(PathPaidSkyRaven);
            birds.pigeonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PathPaidSkyPigeon);

            var dayNight = mgr.AddComponent<DayNightController>();
            dayNight.sunLight = RenderSettings.sun;
            dayNight.globalVolume = Object.FindAnyObjectByType<Volume>();
            dayNight.campfireSanctuary = Object.FindAnyObjectByType<CampfireSanctuary>();

            var impulseSrc = mgr.AddComponent<CinemachineImpulseSource>();
            var juice = mgr.AddComponent<JuiceManager>();
            var juiceSo = new SerializedObject(juice);
            juiceSo.FindProperty("impulseSource").objectReferenceValue = impulseSrc;
            juiceSo.FindProperty("particleMaterial").objectReferenceValue = particleMat;
            juiceSo.ApplyModifiedPropertiesWithoutUndo();

            var audio = mgr.AddComponent<ProceduralAudio>();
            audio.campTavernMusicClip  = AssetDatabase.LoadAssetAtPath<AudioClip>(PathCampTavernMusic);
            audio.forestHeroMusicClip  = AssetDatabase.LoadAssetAtPath<AudioClip>(PathForestHeroMusic);
            audio.forestGloryMusicClip = AssetDatabase.LoadAssetAtPath<AudioClip>(PathForestGloryMusic);
            audio.forestHumanMusicClip = AssetDatabase.LoadAssetAtPath<AudioClip>(PathForestHumanMusic);
            audio.forestDayMusicClip   = AssetDatabase.LoadAssetAtPath<AudioClip>(PathForestDayMusic);

            // Out-of-camp back-to-back looping playlist: Medieval Market LOOP -> Forest Day Theme -> Village
            audio.outOfCampPlaylist = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Medieval Market LOOP.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>(PathForestDayMusic),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Village.wav")
            };

            // Per-boss combat themes (Final Boss overrides in-town music!)
            audio.bossTier12MusicClip  = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Epic Combat LOOP.wav");
            audio.bossTier3MusicClip   = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Boss Battle 1 Loop.wav");
            audio.bossTier4MusicClip   = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Boss LOOP.wav");
            audio.bossTier5MusicClip   = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Barren Boss LOOP.wav");
            audio.bossBattleMusicClip  = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Boss LOOP.wav")
                                      ?? AssetDatabase.LoadAssetAtPath<AudioClip>(PathForestGloryMusic);
            audio.bossGrieferMusicClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Boss Battle 2 Loop.wav")
                                      ?? audio.bossBattleMusicClip;

            audio.forestAmbienceClip   = AssetDatabase.LoadAssetAtPath<AudioClip>(PathForestAmbClip);
            audio.fistBoarHitClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(PathFistBoarClip);
            audio.clubHitClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathClubHitClip);
            audio.maceHitClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathMaceHitClip);
            audio.boarHitClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathSwordHitClip);
            audio.fistWoodHitClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(PathFistWoodClip);
            audio.woodHitClip          = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/AXE_Chop_Wood_01_RR3_mono.wav")
                                      ?? AssetDatabase.LoadAssetAtPath<AudioClip>(PathWoodChopClip);
            audio.treeDestroyClip      = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/DEMOLISH_Wood_02_mono.wav");
            audio.fistRockHitClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(PathFistRockClip);
            audio.rockHitClip          = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/PICKAXE_Impact_Ore_01_RR2_mono.wav")
                                      ?? AssetDatabase.LoadAssetAtPath<AudioClip>(PathRockMineClip);
            audio.rockDestroyClip      = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/DEMOLISH_Stone_04_mono.wav");
            audio.playerHurtClip       = AssetDatabase.LoadAssetAtPath<AudioClip>(PathPlayerHurtClip);
            audio.spellCastClip        = AssetDatabase.LoadAssetAtPath<AudioClip>(PathBackpackWarpClip);
            audio.depositChestClip     = AssetDatabase.LoadAssetAtPath<AudioClip>(PathChestOpenClip);
            audio.depositSackClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(PathDepositSackClip);
            audio.upgradeCoinBagClip   = AssetDatabase.LoadAssetAtPath<AudioClip>(PathUpgradeSackClip);
            audio.pickupItemClip       = AssetDatabase.LoadAssetAtPath<AudioClip>(PathPickupItemClip);
            audio.backpackWarpClip     = AssetDatabase.LoadAssetAtPath<AudioClip>(PathBackpackWarpClip);
            audio.tossWhooshClip       = AssetDatabase.LoadAssetAtPath<AudioClip>(PathTossWhooshClip);
            audio.equipGearClip        = AssetDatabase.LoadAssetAtPath<AudioClip>(PathEquipLeatherClip);
            audio.bagRustleClip        = AssetDatabase.LoadAssetAtPath<AudioClip>(PathBagRustleClip);
            audio.levelUpClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathLevelUpClip);
            audio.levelUpHarpClip      = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/MUSIC_EFFECT_Solo_Harp_Positive_01_stereo.wav");
            audio.deathChoirClip       = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Death CHOIR.wav");
            audio.hearthstoneClimbClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/MAGIC_SPELL_Bending_Synth_Climb_mono.wav");
            audio.chestDepositStudioClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/ACTION_Open_Chest_03_mono.wav");
            audio.victoryFanfareClip   = AssetDatabase.LoadAssetAtPath<AudioClip>(PathVictoryFanfareClip);
            audio.coinSparkleClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(PathCoinSparkleClip);
            audio.forgeAnvilClip       = AssetDatabase.LoadAssetAtPath<AudioClip>(PathAnvilClip);
            audio.recallTeleportClip   = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/MAGIC_SPELL_Bending_Synth_Climb_mono.wav")
                                      ?? AssetDatabase.LoadAssetAtPath<AudioClip>(PathTeleportClip);
            audio.uiClickClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathUiClickClip);

            // Wire all 27 cherry-picked Universal Sound FX & Ultimate Game Music studio clips (null-safe on public clones!)
            audio.boarGruntClips = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/ANIMAL_Pig_Grunt_01_mono.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/ANIMAL_Pig_Grunt_02_mono.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/ANIMAL_Pig_Grunt_03_mono.wav")
            };
            audio.boarDeepSquealClip    = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/MONSTER_Squeel_Deep_mono.wav");
            audio.monsterRoarClips = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/MONSTER_Roar_01_mono.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/MONSTER_Roar_02_mono.wav")
            };
            audio.monsterHurtClip       = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/MONSTER_Grunt_Deep_Hurt_mono.wav");
            audio.playerHurtVoiceClips = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/GRUNT_Male_B_Hurt_Short_01_mono.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/GRUNT_Male_B_Hurt_Short_02_mono.wav")
            };
            audio.playerCollapseClip    = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/GROAN_Male_Hurt_Long_Pain_mono.wav");
            audio.fireSpellCastClips = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/MAGIC_SPELL_Flame_02_mono.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/MAGIC_SPELL_Flame_04_mono.wav")
            };
            audio.aoeExplosionClip      = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/MAGIC_SPELL_Gather_Blast_mono.wav");
            audio.aoeImpactClip         = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/EXPLOSION_Short_Implosion_Bright_with_small_Kickback_mono.wav");
            audio.bossChargeWhooshClip  = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/WHOOSH_Wide_Deep_Slow_mono.wav");
            audio.swordGoreHitClip      = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/SWORD_Swing_Stab_Body_Gore_mono.wav");
            audio.armorDeflectClip      = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/SWORD_Hit_Metal_Armor_RR7_mono.wav");
            audio.footstepClips = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/FOOTSTEP_Gravel_Walk_01_RR01_mono.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/FOOTSTEP_Gravel_Walk_01_RR02_mono.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/FOOTSTEP_Gravel_Run_02_RR04_mono.wav")
            };
            audio.treasureCoinsClip     = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/TREASURE_Gold_Coins_Rattle_04_mono.wav");
            audio.chestOpenStudioClip   = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/ACTION_Open_Chest_01_mono.wav");
            audio.orchestraLevelUpClip  = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Level Up ORCHESTRA.wav");
            audio.worldWinFanfareClip   = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/Fanfare WORLD WIN.wav");
            audio.bossSiegeBrassClip    = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/New Location BRASS.wav");
            audio.worldBossBlessingClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{PaidSfxDir}/PUZZLE_Success_Brass_Fanfare_Bright_Wet_stereo.wav");
        }

        private static Mesh SaveOrUpdateMesh(string assetPath, Mesh fresh)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, assetPath);
                return fresh;
            }
            existing.Clear();
            existing.vertices = fresh.vertices;
            existing.uv = fresh.uv;
            existing.triangles = fresh.triangles;
            existing.normals = fresh.normals;
            existing.RecalculateBounds();
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static Material SaveGrassMaterial(string matPath, Shader grassShader, float fadeInStart, float fadeInEnd, float fadeStart, float fadeEnd)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(grassShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = grassShader;
            }
            mat.enableInstancing = true;
            if (mat.HasProperty("_RootColor")) mat.SetColor("_RootColor", new Color(0.09f, 0.22f, 0.05f, 1f));
            if (mat.HasProperty("_MidColor"))  mat.SetColor("_MidColor",  new Color(0.17f, 0.37f, 0.08f, 1f));
            if (mat.HasProperty("_TipColor"))  mat.SetColor("_TipColor",  new Color(0.32f, 0.50f, 0.13f, 1f));
            if (mat.HasProperty("_WindSpeed")) mat.SetFloat("_WindSpeed", 1.85f);
            if (mat.HasProperty("_WindStrength")) mat.SetFloat("_WindStrength", 0.075f);
            if (mat.HasProperty("_FadeInStart")) mat.SetFloat("_FadeInStart", fadeInStart);
            if (mat.HasProperty("_FadeInEnd"))   mat.SetFloat("_FadeInEnd", fadeInEnd);
            if (mat.HasProperty("_FadeStart"))   mat.SetFloat("_FadeStart", fadeStart);
            if (mat.HasProperty("_FadeEnd"))     mat.SetFloat("_FadeEnd", fadeEnd);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildSunlitFernMaterial()
        {
            var srcFernMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/HIVEMIND/OniValley/URP/Art/Materials/M_Overgrowth_Fern1.mat");
            if (srcFernMat == null) return null;

            Texture fernBaseTex = srcFernMat.HasProperty("_BaseMaps") ? srcFernMat.GetTexture("_BaseMaps")
                                : (srcFernMat.HasProperty("_BaseColorMap") ? srcFernMat.GetTexture("_BaseColorMap") : null);
            Texture fernNormTex = srcFernMat.HasProperty("_NormalMap") ? srcFernMat.GetTexture("_NormalMap") : null;
            if (fernBaseTex == null) return null;

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return null;

            string outPath = $"{MatDir}/Mat_StylizedSunlitFern.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(outPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, outPath);
            }
            else
            {
                mat.shader = urpLit;
            }

            mat.SetTexture("_BaseMap", fernBaseTex);
            if (fernNormTex != null)
            {
                mat.SetTexture("_BumpMap", fernNormTex);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetColor("_BaseColor", new Color(0.54f, 0.84f, 0.30f, 1f));
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.38f);
            mat.SetFloat("_Cull", 0f); // Double-sided fronds!
            mat.SetFloat("_Smoothness", 0.15f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void TryAddFoliageLayer(
            List<AmbientFoliageRenderer.FoliageLayer> list,
            string label,
            string prefabPath,
            int countPerCell,
            float minScale,
            float maxScale,
            float heightMult,
            float yOffset,
            float maxRadius,
            int seedSalt,
            int preferLodIndex,
            Material materialOverride = null,
            float customCampInner = -1f,
            float customCampOuter = -1f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return;

            MeshFilter chosenMf = null;
            MeshRenderer chosenMr = null;

            var lodGroup = prefab.GetComponentInChildren<LODGroup>(true);
            if (lodGroup != null)
            {
                var lods = lodGroup.GetLODs();
                int idx = Mathf.Clamp(preferLodIndex, 0, Mathf.Max(0, lods.Length - 1));
                if (lods.Length > 0 && lods[idx].renderers != null)
                {
                    foreach (var r in lods[idx].renderers)
                    {
                        if (r is MeshRenderer mr)
                        {
                            var mf = mr.GetComponent<MeshFilter>();
                            if (mf != null && mf.sharedMesh != null)
                            {
                                chosenMf = mf;
                                chosenMr = mr;
                                break;
                            }
                        }
                    }
                }
            }

            if (chosenMf == null)
            {
                chosenMf = prefab.GetComponentInChildren<MeshFilter>(true);
                chosenMr = chosenMf != null ? chosenMf.GetComponent<MeshRenderer>() : null;
            }

            if (chosenMf == null || chosenMf.sharedMesh == null || chosenMr == null || chosenMr.sharedMaterials == null)
                return;

            var mats = materialOverride != null ? new[] { materialOverride } : chosenMr.sharedMaterials;
            foreach (var m in mats)
            {
                if (m != null && !m.enableInstancing)
                {
                    m.enableInstancing = true;
                    EditorUtility.SetDirty(m);
                }
            }

            list.Add(new AmbientFoliageRenderer.FoliageLayer
            {
                label = label,
                mesh = chosenMf.sharedMesh,
                materials = mats,
                countPerCell = countPerCell,
                minScale = minScale,
                maxScale = maxScale,
                heightMultiplier = heightMult,
                yOffset = yOffset,
                maxRadius = maxRadius,
                seedSalt = seedSalt,
                customCampInnerRadius = customCampInner,
                customCampOuterRadius = customCampOuter
            });
        }

        private static void EnsureFbxClipLooping(string fbxPath, bool shouldLoop)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;
            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;

            bool changed = false;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i].loopTime != shouldLoop)
                {
                    clips[i].loopTime = shouldLoop;
                    changed = true;
                }
            }
            if (changed || importer.clipAnimations == null || importer.clipAnimations.Length == 0)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
        }

        private static RuntimeAnimatorController BuildPaidWarriorController(
            string controllerPath,
            (string stateName, string fbxPath, bool loop, bool isDefault)[] states)
        {
            string dir = System.IO.Path.GetDirectoryName(controllerPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(dir) || !AssetDatabase.IsValidFolder(dir))
                return null;

            foreach (var s in states)
                EnsureFbxClipLooping(s.fbxPath, s.loop);

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
                AssetDatabase.DeleteAsset(controllerPath);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var sm = ctrl.layers[0].stateMachine;
            foreach (var s in states)
            {
                var st = sm.AddState(s.stateName);
                var clip = LoadFirstAnimationClip(s.fbxPath);
                if (clip != null) st.motion = clip;
                if (s.isDefault) sm.defaultState = st;
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static void BuildTownNpcAndCinematics(Dictionary<string, Material> mats, GameObject player)
        {
            // 1. Main Town Strategist NPC (Derrick Hartman — Stylized Warrior 06) standing cleanly in front of the Frontier Inn!
            Vector3 npcPos = new Vector3(3.4f, 0f, 8.8f);
            var npcRoot = new GameObject("TownStrategistNPC");
            npcRoot.transform.position = npcPos;
            npcRoot.transform.rotation = Quaternion.Euler(0f, -168f, 0f);

            var npcCol = npcRoot.AddComponent<CapsuleCollider>();
            npcCol.center = new Vector3(0f, 0.95f, 0f);
            npcCol.radius = 0.48f;
            npcCol.height = 1.95f;

            var npcVisualWrap = new GameObject("Visual").transform;
            npcVisualWrap.SetParent(npcRoot.transform, false);

            GameObject w06Asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathPaidWarrior06Prefab)
                               ?? AssetDatabase.LoadAssetAtPath<GameObject>(PathPaidWarrior06Fbx);
            RuntimeAnimatorController w06Ctrl = null;
            if (w06Asset != null)
            {
                w06Ctrl = BuildPaidWarriorController(PathPaidW06Controller, new[]
                {
                    ("Idle",      PathPaidW06ClipIdle,  true,  true),
                    ("Walk",      PathPaidW06ClipWalk,  true,  false),
                    ("Talk",      PathPaidW06ClipTalk,  true,  false),
                    ("Celebrate", PathPaidW06ClipCeleb, false, false),
                });
            }

            GameObject npcModelAsset = w06Asset ?? AssetDatabase.LoadAssetAtPath<GameObject>(PathFallbackNpcPrefab);
            Animator npcAnimator = null;
            if (npcModelAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(npcModelAsset);
                inst.name = "Warrior06_Model";
                inst.transform.SetParent(npcVisualWrap, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * (w06Asset != null ? 0.98f : 1.0f);
                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true))
                    Object.DestroyImmediate(mb);
                UpgradeNonUrpMaterials(inst);

                npcAnimator = inst.GetComponentInChildren<Animator>(true);
                if (npcAnimator == null) npcAnimator = inst.AddComponent<Animator>();
                if (w06Ctrl != null) npcAnimator.runtimeAnimatorController = w06Ctrl;
                npcAnimator.applyRootMotion = false;
                npcAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                npcAnimator.enabled = true;
            }

            // Derrick Hartman's folded parchment sheet prop (pulled out on "Yes." -> "65,340,285.")
            var paperProp = new GameObject("HartmanPaperProp");
            paperProp.transform.SetParent(npcRoot.transform, false);
            paperProp.transform.localPosition = new Vector3(0.28f, 1.30f, 0.44f);
            paperProp.transform.localRotation = Quaternion.Euler(22f, -18f, 6f);
            Shader litSh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material paperMat = SaveLitMat("Mat_HartmanParchment", litSh, new Color(0.95f, 0.90f, 0.76f), 0.08f);
            Material inkMat   = SaveLitMat("Mat_HartmanInk", litSh, new Color(0.16f, 0.12f, 0.08f), 0.05f);
            MakePart(paperProp.transform, "PaperSheet", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.26f, 0.34f, 0.012f), paperMat);
            MakePart(paperProp.transform, "InkLine1",   PrimitiveType.Cube, new Vector3(0f,  0.07f, -0.008f), Vector3.zero, new Vector3(0.18f, 0.018f, 0.004f), inkMat);
            MakePart(paperProp.transform, "InkLine2",   PrimitiveType.Cube, new Vector3(0f,  0.00f, -0.008f), Vector3.zero, new Vector3(0.20f, 0.022f, 0.004f), inkMat);
            MakePart(paperProp.transform, "InkLine3",   PrimitiveType.Cube, new Vector3(0f, -0.07f, -0.008f), Vector3.zero, new Vector3(0.15f, 0.018f, 0.004f), inkMat);
            paperProp.SetActive(false);

            // Classic floating golden "!" Quest Strategist crest above Derrick Hartman's head (only visible on new boar tier!)
            var markerRoot = new GameObject("QuestExclamationMarker").transform;
            markerRoot.SetParent(npcRoot.transform, false);
            markerRoot.localPosition = new Vector3(0f, 2.48f, 0f);
            MakePart(markerRoot, "ExclStem", PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), Vector3.zero, new Vector3(0.11f, 0.36f, 0.11f), mats["StormwindGold"]);
            MakePart(markerRoot, "ExclDot",  PrimitiveType.Sphere, new Vector3(0f, -0.05f, 0f), Vector3.zero, new Vector3(0.13f, 0.13f, 0.13f), mats["StormwindGold"]);

            WorldStationIndicator.Attach(
                npcRoot.transform,
                new Vector3(0f, 3.15f, 0f),
                TownNpcController.NpcDisplayName,
                "[E] Talk",
                new Color(1.0f, 0.84f, 0.28f));

            const string voDir = "Assets/Audio/VO";
            var npcComp = npcRoot.AddComponent<TownNpcController>();
            npcComp.npcAnimator = npcAnimator;
            npcComp.visualRoot = npcVisualWrap;
            npcComp.questMarkerRoot = markerRoot;
            npcComp.paperPropRoot = paperProp;
            npcComp.homePosition = npcPos;
            npcComp.homeYawDeg = -168f;
            npcComp.bossIntelVoClips = new[]
            {
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_hartman_boss_t1.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_hartman_boss_t2.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_hartman_boss_t3.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_hartman_boss_t4.mp3"),
                AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_hartman_boss_t5.mp3")
            };

            // 2. Overgeared Intro Villain (Stylized Warrior 04) — towering raid-geared griefer!
            var grieferRoot = new GameObject("OvergearedGrieferRig");
            grieferRoot.transform.position = new Vector3(6.8f, 0f, -6.8f);

            GameObject w04Asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathPaidWarrior04Prefab)
                               ?? AssetDatabase.LoadAssetAtPath<GameObject>(PathPaidWarrior04Fbx);
            RuntimeAnimatorController w04Ctrl = null;
            if (w04Asset != null)
            {
                w04Ctrl = BuildPaidWarriorController(PathPaidW04Controller, new[]
                {
                    ("Idle",    PathPaidW04ClipIdle,    true,  true),
                    ("Walk",    PathPaidW04ClipWalk,    true,  false),
                    ("Run",     PathPaidW04ClipRun,     true,  false),
                    ("Attack1", PathPaidW04ClipAttack1, false, false),
                    ("Attack2", PathPaidW04ClipAttack2, false, false),
                    ("Attack3", PathPaidW04ClipAttack3, false, false),
                });
            }

            GameObject grieferModelAsset = w04Asset ?? AssetDatabase.LoadAssetAtPath<GameObject>(PathFallbackGriefer);
            Animator grieferAnimator = null;
            if (grieferModelAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(grieferModelAsset);
                inst.name = "Warrior04_GrieferModel";
                inst.transform.SetParent(grieferRoot.transform, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 1.28f; // Beefy max-level raid juggernaut!
                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true))
                    Object.DestroyImmediate(mb);
                UpgradeNonUrpMaterials(inst);

                grieferAnimator = inst.GetComponentInChildren<Animator>(true);
                if (grieferAnimator == null) grieferAnimator = inst.AddComponent<Animator>();
                if (w04Ctrl != null) grieferAnimator.runtimeAnimatorController = w04Ctrl;
                grieferAnimator.applyRootMotion = false;
                grieferAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                grieferAnimator.enabled = true;
            }

            // Insane high-level purple/crimson legendary aura around the Overgeared Griefer
            var auraLightGo = new GameObject("GrieferRaidAuraLight");
            auraLightGo.transform.SetParent(grieferRoot.transform, false);
            auraLightGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var auraLight = auraLightGo.AddComponent<Light>();
            auraLight.type = LightType.Point;
            auraLight.color = new Color(0.86f, 0.24f, 1.0f);
            auraLight.intensity = 6.5f;
            auraLight.range = 8.5f;
            auraLight.shadows = LightShadows.None;

            var auraPsGo = new GameObject("GrieferRaidEmbers");
            auraPsGo.transform.SetParent(grieferRoot.transform, false);
            auraPsGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            var auraPs = auraPsGo.AddComponent<ParticleSystem>();
            var am = auraPs.main;
            am.loop = true;
            am.playOnAwake = true;
            am.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            am.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            am.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            am.startColor = new ParticleSystem.MinMaxGradient(new Color(0.92f, 0.25f, 1.0f), new Color(1.0f, 0.22f, 0.28f));
            am.maxParticles = 40;
            var aem = auraPs.emission;
            aem.rateOverTime = 24f;
            var ash = auraPs.shape;
            ash.shapeType = ParticleSystemShapeType.Sphere;
            ash.radius = 0.72f;
            var apsr = auraPsGo.GetComponent<ParticleSystemRenderer>();
            if (mats.TryGetValue("Particle", out var pMat) && pMat != null)
                apsr.sharedMaterial = pMat;

            WorldStationIndicator.Attach(
                grieferRoot.transform,
                new Vector3(0f, 3.05f, 0f),
                GrieferFinalBoss.BossDisplayName,
                "Lv. ??? · " + GrieferFinalBoss.BossTitleSubtitle,
                new Color(0.95f, 0.25f, 0.95f));

            var grieferBossComp = grieferRoot.AddComponent<GrieferFinalBoss>();
            grieferRoot.SetActive(false);

            // 3. Wire CinematicDirector onto GameManagers with ALL 9 voiced AI dialogue clips!
            var mgrGo = GameObject.Find("GameManagers");
            if (mgrGo != null)
            {
                var director = mgrGo.GetComponent<CinematicDirector>() ?? mgrGo.AddComponent<CinematicDirector>();
                director.townNpc = npcComp;
                director.grieferRoot = grieferRoot;
                director.grieferAnimator = grieferAnimator;
                director.grieferBoss = grieferBossComp;
                director.playerTransform = player != null ? player.transform : null;
                director.introVoiceClips = new[]
                {
                    AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_intro_01_player.mp3"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_intro_02_hartman.mp3"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_intro_03_player.mp3"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_intro_04_hartman_yes.mp3"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_intro_05_hartman_num.mp3")
                };
                director.ascendVoiceClips = new[]
                {
                    AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_ascend_01_player.mp3"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_ascend_02_player_laugh.mp3")
                };
                director.outroVoiceClips = new[]
                {
                    AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_outro_01_player.mp3"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>($"{voDir}/vo_outro_02_hartman.mp3")
                };
            }
        }

        private static void BuildUI(PanelSettings panelSettings)
        {
            var uiRoot = new GameObject("UI");

            CreatePanelObject<HUDController>(
                uiRoot.transform, "UI_HUD", panelSettings,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/HUD.uxml"), 0);

            CreatePanelObject<TentMenuController>(
                uiRoot.transform, "UI_TentMenu", panelSettings,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/TentMenu.uxml"), 10);

            CreatePanelObject<WorkTableMenuController>(
                uiRoot.transform, "UI_WorkTableMenu", panelSettings,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/WorkTableMenu.uxml"), 12);

            CreatePanelObject<CharacterMenuController>(
                uiRoot.transform, "UI_CharacterMenu", panelSettings,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/CharacterMenu.uxml"), 14);

            CreatePanelObject<InventoryMenuController>(
                uiRoot.transform, "UI_InventoryMenu", panelSettings,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/InventoryMenu.uxml"), 16);

            CreatePanelObject<WorldMapController>(
                uiRoot.transform, "UI_WorldMap", panelSettings,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/WorldMap.uxml"), 18);

            CreatePanelObject<TitleMenuController>(
                uiRoot.transform, "UI_TitleMenu", panelSettings,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/TitleMenu.uxml"), 40);

            CreatePanelObject<DevToolsController>(
                uiRoot.transform, "UI_DevTools", panelSettings,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/DevTools.uxml"), 50);
        }

        private static void UpgradeNonUrpMaterials(GameObject root)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null || root == null) return;

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    string shName = m.shader != null ? m.shader.name : string.Empty;
                    if (shName.StartsWith("Universal Render Pipeline/") || shName.StartsWith("Shader Graphs/"))
                        continue;

                    Texture mainTex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap")
                                    : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
                    Texture bumpTex = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
                    Color baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor")
                                  : (m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);

                    string assetPath = AssetDatabase.GetAssetPath(m);
                    if (!string.IsNullOrEmpty(assetPath) && assetPath.EndsWith(".mat"))
                    {
                        m.shader = urpLit;
                        if (mainTex != null) m.SetTexture("_BaseMap", mainTex);
                        m.SetColor("_BaseColor", baseCol);
                        if (bumpTex != null)
                        {
                            m.SetTexture("_BumpMap", bumpTex);
                            m.EnableKeyword("_NORMALMAP");
                        }
                        EditorUtility.SetDirty(m);
                    }
                    else
                    {
                        string safeName = $"Mat_URP_{m.name.Replace(" ", "_")}";
                        string outPath = $"{MatDir}/{safeName}.mat";
                        var newMat = AssetDatabase.LoadAssetAtPath<Material>(outPath);
                        if (newMat == null)
                        {
                            newMat = new Material(urpLit);
                            AssetDatabase.CreateAsset(newMat, outPath);
                        }
                        else newMat.shader = urpLit;
                        if (mainTex != null) newMat.SetTexture("_BaseMap", mainTex);
                        newMat.SetColor("_BaseColor", baseCol);
                        if (bumpTex != null)
                        {
                            newMat.SetTexture("_BumpMap", bumpTex);
                            newMat.EnableKeyword("_NORMALMAP");
                        }
                        EditorUtility.SetDirty(newMat);
                        mats[i] = newMat;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static void CreatePanelObject<TController>(
            Transform parent,
            string name,
            PanelSettings panelSettings,
            VisualTreeAsset uxml,
            int sortingOrder) where TController : MonoBehaviour
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var pr = go.AddComponent<PanelRenderer>();
            if (panelSettings == null)
                panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);

            var so = new SerializedObject(pr);
            so.FindProperty("m_PanelSettings").objectReferenceValue = panelSettings;
            so.FindProperty("sourceAsset").objectReferenceValue = uxml;
            so.FindProperty("m_SortingOrder").intValue = sortingOrder;
            so.ApplyModifiedPropertiesWithoutUndo();

            go.AddComponent<TController>();
        }

        private static void StripCollidersAndAnimators(GameObject inst, bool disableAnimator)
        {
            foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            if (disableAnimator)
            {
                foreach (var a in inst.GetComponentsInChildren<Animator>(true))
                    a.enabled = false;
            }
        }

        private static GameObject MakePart(
            Transform parent,
            string name,
            PrimitiveType type,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material mat,
            bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;

            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }

            var rend = go.GetComponent<Renderer>();
            if (rend != null && mat != null)
                rend.sharedMaterial = mat;

            return go;
        }

        private static GameObject SaveAsPrefab(GameObject tempRoot, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, path);
            Object.DestroyImmediate(tempRoot);
            return prefab;
        }

        private static void SetBuildSettingsScene(string scenePath)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == scenePath);
            list.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
