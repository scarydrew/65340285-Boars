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

        // Modern Stylized 3D Free Unity Asset Store Assets (Alderwood Forest & Classic Fantasy RPG)
        private const string PathBoarPrefab          = "Assets/Wild Boar/Prefabs/URP/Mobile/Wild_Boar.prefab";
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
        private const string PathAxeT2Prefab         = "Assets/Fantasy Weapon Pack - Wings of Victory/Prefabs/Axe_V1/Axe_V1_Green.prefab";
        private const string PathAxeT3Prefab         = "Assets/Fantasy Weapon Pack - Wings of Victory/Prefabs/Axe_V2/Axe_V2_Green.prefab";
        private const string PathPickT1Prefab        = "Assets/WeaponsAndPropsAssetPack_NAS/Prefabs/Survival/RoughPickaxe.prefab";
        private const string PathPickT2Mesh          = "Assets/VoxelNest/cozy_Fantasy_Weapons_And_Tools_FREE/Meshes/steelPickaxe.fbx";
        private const string PathPickT2Mat           = "Assets/VoxelNest/cozy_Fantasy_Weapons_And_Tools_FREE/Materials/steelPickaxe.mat";
        private const string PathClubT1Prefab        = "Assets/LowPolyWeaponsPack/Prefabs/Clubs/Diamond/ClubSpiked3.prefab";
        private const string PathMaceT2Prefab        = "Assets/LowPolySkeleton/LowPolySkeleton_PropsPrefabs/LowPolySkeleton_Mace.prefab";
        private const string PathGreatswordPrefab    = "Assets/EmbersStorm-Magic Weapons & Shields Pack/Prefabs/Greatsword (Forest).prefab";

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
        private const string PathForestAmbClip       = "Assets/Nature - Essentials/Ambiance_Forest_Birds_Loop_Stereo.wav";
        private const string PathFireAmbClip         = "Assets/Nature - Essentials/Ambiance_Firecamp_Small_Loop_Mono.wav";
        private const string PathFistBoarClip        = "Assets/Leohpaz/RPG_Essentials_Free/10_Battle_SFX/15_Impact_flesh_02.wav";
        private const string PathClubHitClip         = "Assets/IdiaSoftware/Blades&Bludgeonings-Free/BluntImpact-Wooden2-Free-1.ogg";
        private const string PathMaceHitClip         = "Assets/FREE SOUND PACK_TM(355)/Retro(52)/Blunt6.wav";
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

        [MenuItem("Incremental/Build MainCamp Scene")]
        public static string BuildAll()
        {
            PlayerSettings.productName = "65,340,285 Boars";
            EnsureFolders();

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
            BuildUI(panelSettings);

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildSettingsScene(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Built 65,340,285 Boars scene at {ScenePath} with 2.84 km Grand Frontier (1M physical boars + Herd Evolution), WorldDropManager no-clip pooling, Title Screen, 3 Save Slots, Settings, Day/Night Cycle, and Expanded Dev Tools.";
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

            // 4 Stylized PBR Terrain Layers: Ghibli Grass, Ghibli Moss, Ghibli Rock, Painted Warm Camp Dirt
            var grassLayer = SaveTerrainLayer("TL_Grass", PathGrassAlbedo, PathGrassNormal, new Vector2(14f, 14f));
            var mossLayer  = SaveTerrainLayer("TL_Moss", PathMossAlbedo, PathMossNormal, new Vector2(18f, 18f));
            var rockLayer  = SaveTerrainLayer("TL_Rock", PathRockAlbedo, PathRockNormal, new Vector2(12f, 12f));
            var dirtLayer  = SaveTerrainLayer("TL_CampDirt", dirtPath, PathRockNormal, new Vector2(10f, 10f));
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

                    // Organic painted camp clearing right on the Terrain (zero flat cylinders!)
                    float dirtFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((dist + edgeNoise - 10.5f) / 6.2f));
                    float wDirt = (1f - dirtFade) * 0.92f;
                    // Subtle footpaths radiating from camp center toward Tent, Chest, Processor, WorkTable
                    float pathNoise = Mathf.PerlinNoise((wx + 120f) * 0.045f, (wz + 120f) * 0.045f);
                    if (dist < 22f && pathNoise > 0.62f)
                        wDirt = Mathf.Max(wDirt, (pathNoise - 0.62f) * 1.4f * (1f - dist / 22f));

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

            return new[]
            {
                BuildTreeVariantPrefab("StylizedTree_DeepForest", PathTreeT2DeepForest, new Vector3(0f, 0.55f, 0f), 0.40f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab),
                BuildTreeVariantPrefab("StylizedTree_HandpaintedPine", PathTreeT7Handpainted, new Vector3(0f, -0.04f, 0f), 1.28f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab),
                BuildTreeVariantPrefab("StylizedTree_MeadowOak", PathTreeT10MeadowOak, new Vector3(0f, 0.85f, 0f), 0.72f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab)
            };
        }

        private static GameObject BuildTreeVariantPrefab(
            string prefabName,
            string assetPath,
            Vector3 localOffset,
            float scale,
            Dictionary<string, Material> mats,
            GameObject pickupPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab)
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
            return SaveAsPrefab(root, $"{PrefabDir}/{prefabName}.prefab");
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

            return new[]
            {
                BuildRockVariantPrefab("GraniteRock", PathRockPrefab, Vector3.zero, 1.65f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab),
                BuildRockVariantPrefab("GraniteRock_Cluster", PathRockR1Cluster, new Vector3(0f, 0.08f, 0f), 0.44f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab),
                BuildRockVariantPrefab("GraniteRock_Crag", PathRockR2Cliff, new Vector3(0f, 0.82f, 0f), 0.30f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab),
                BuildRockVariantPrefab("GraniteRock_MossBoulder", PathRockR4Boulder, new Vector3(0f, 0.24f, 0f), 0.34f, mats, pickupPrefab, woodDropPrefab, stoneDropPrefab)
            };
        }

        private static GameObject BuildRockVariantPrefab(
            string prefabName,
            string assetPath,
            Vector3 localOffset,
            float scale,
            Dictionary<string, Material> mats,
            GameObject pickupPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab)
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
                inst.transform.localRotation = Quaternion.identity;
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
            return SaveAsPrefab(root, $"{PrefabDir}/{prefabName}.prefab");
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

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathFirepitPrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(root.transform, false);
                inst.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                inst.transform.localScale = Vector3.one * 0.95f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }

            // Stylized particle fire & warm embers nestled right inside the Firepit stones beneath the pot!
            var firePsGo = new GameObject("CampfireParticles");
            firePsGo.transform.SetParent(root.transform, false);
            firePsGo.transform.localPosition = new Vector3(-0.22f, 0.24f, 0.05f);
            var ps = firePsGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.CampfireEmber, Palette.CampfireFlame);
            main.maxParticles = 48;
            var emission = ps.emission;
            emission.rateOverTime = 24f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 16f;
            shape.radius = 0.22f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var psRend = firePsGo.GetComponent<ParticleSystemRenderer>();
            psRend.sharedMaterial = mats["CampfireFlame"];

            var lightGo = new GameObject("CampfireLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(-0.18f, 1.35f, 0.05f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Palette.CampfireEmber;
            pt.intensity = 4.6f;
            pt.range = 18f;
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
                fireSrc.maxDistance = 24f;
                fireSrc.volume = 0.55f;
            }

            // Cozy decorative seating log beside the campfire (using Cozy Camp Big_Log_1!)
            var logAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathWoodLogPrefab);
            if (logAsset != null)
            {
                var seatLog = (GameObject)PrefabUtility.InstantiatePrefab(logAsset);
                seatLog.name = "CampfireBenchLog";
                seatLog.transform.SetParent(root.transform, false);
                seatLog.transform.localPosition = new Vector3(-2.65f, 0.06f, -1.65f);
                seatLog.transform.localRotation = Quaternion.Euler(0f, 34f, 0f);
                seatLog.transform.localScale = Vector3.one * 0.68f;
                StripCollidersAndAnimators(seatLog, disableAnimator: true);
            }

            var spitRoot = new GameObject("RoastingSpitVisual");
            spitRoot.transform.SetParent(root.transform, false);
            MakePart(spitRoot.transform, "PostL", PrimitiveType.Cylinder, new Vector3(-1.35f, 0.78f, 0f), new Vector3(0f, 0f, -8f), new Vector3(0.12f, 0.80f, 0.12f), mats["TreeBark"]);
            MakePart(spitRoot.transform, "PostR", PrimitiveType.Cylinder, new Vector3(1.35f, 0.78f, 0f), new Vector3(0f, 0f, 8f), new Vector3(0.12f, 0.80f, 0.12f), mats["TreeBark"]);
            MakePart(spitRoot.transform, "Crossbar", PrimitiveType.Cylinder, new Vector3(0f, 1.32f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.08f, 1.48f, 0.08f), mats["WorkTableWood"]);
            MakePart(spitRoot.transform, "RoastBoar", PrimitiveType.Sphere, new Vector3(0f, 1.32f, 0f), Vector3.zero, new Vector3(0.88f, 0.46f, 0.50f), mats["MeatProp"]);
            spitRoot.SetActive(false);

            var sanctuary = root.AddComponent<CampfireSanctuary>();
            sanctuary.fireLight = pt;
            sanctuary.emberParticles = ps;
            sanctuary.roastingSpitVisual = spitRoot;
        }

        private static void BuildTent(Dictionary<string, Material> mats)
        {
            var root = new GameObject("StarterTent");
            root.transform.position = new Vector3(-5.8f, 0f, 4.0f);
            // Tent_03 upright doorway faces +Z -> point +Z directly toward Starter Campfire (0, 0, 0)!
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
                // Tent_03 was authored Z-up in Blender: rotate -90 X to stand upright with awning doorway facing +Z!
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

            // Classic medieval camp barrels stacked beside the upright tent
            var barrelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathBarrelsPrefab);
            if (barrelAsset != null)
            {
                var bInst = (GameObject)PrefabUtility.InstantiatePrefab(barrelAsset);
                bInst.name = "CampBarrels";
                bInst.transform.SetParent(root.transform, false);
                bInst.transform.localPosition = new Vector3(-2.65f, 0f, 0.95f);
                bInst.transform.localScale = Vector3.one * 0.92f;
                StripCollidersAndAnimators(bInst, disableAnimator: true);
                UpgradeNonUrpMaterials(bInst);
            }

            root.AddComponent<CampTent>();

            // Royal blue & gold Elwynn Outpost banner beside the Starter Tent entrance!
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

                // Gilded crest ornament centered on the draped war banner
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
            root.transform.position = new Vector3(5.8f, 0f, 3.8f);
            root.transform.rotation = Quaternion.Euler(0f, -130f, 0f);

            var marker = new GameObject("BuildSiteMarker");
            marker.transform.SetParent(root.transform, false);
            MakePart(marker.transform, "StakeFL", PrimitiveType.Cylinder, new Vector3(-1.0f, 0.25f, 0.6f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeFR", PrimitiveType.Cylinder, new Vector3(1.0f, 0.25f, 0.6f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBL", PrimitiveType.Cylinder, new Vector3(-1.0f, 0.25f, -0.6f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBR", PrimitiveType.Cylinder, new Vector3(1.0f, 0.25f, -0.6f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);

            var table = new GameObject("WorkTableVisual");
            table.transform.SetParent(root.transform, false);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathWorkBenchPrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(table.transform, false);
                inst.transform.localPosition = Vector3.zero;
                // 3DForge medieval wooden workbench (no electric lamp!): rotate 90 Y so broad 1.91m edge faces campfire
                inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                inst.transform.localScale = Vector3.one * 1.18f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
                UpgradeNonUrpMaterials(inst);
            }
            var tCol = table.AddComponent<BoxCollider>();
            tCol.center = new Vector3(0f, 0.65f, 0f);
            tCol.size = new Vector3(2.3f, 1.3f, 1.2f);
            table.SetActive(false);

            // Golden Boar Shrine: Carved medieval stone altar topped with a gleaming gilded 3D Boar statue!
            var shrineProp = new GameObject("GoldenBoarShrine");
            shrineProp.transform.position = new Vector3(0.5f, 0f, 10.5f);
            shrineProp.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Golden boar statue faces proudly toward camp!

            var altarAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathShrineAltarPrefab);
            if (altarAsset != null)
            {
                var altar = (GameObject)PrefabUtility.InstantiatePrefab(altarAsset);
                altar.name = "ShrineStoneAltar";
                altar.transform.SetParent(shrineProp.transform, false);
                altar.transform.localPosition = Vector3.zero;
                altar.transform.localRotation = Quaternion.identity;
                // Altar native prefab scale is 100 -> multiply by 1.35 so it becomes a grand 2.0m x 0.68m x 2.0m stone plinth!
                altar.transform.localScale *= 1.35f;
                StripCollidersAndAnimators(altar, disableAnimator: true);
                UpgradeNonUrpMaterials(altar);
            }
            else
            {
                MakePart(shrineProp.transform, "AltarFallback", PrimitiveType.Cube, new Vector3(0f, 0.4f, 0f), Vector3.zero, new Vector3(2.0f, 0.8f, 1.8f), mats["GraniteDark"]);
            }

            // Second gilded plinth step & gleaming Golden Boar statue perched atop the stone altar!
            MakePart(shrineProp.transform, "GildedPlinth", PrimitiveType.Cube, new Vector3(0f, 0.74f, 0f), Vector3.zero, new Vector3(1.45f, 0.14f, 1.45f), mats["StormwindGold"]);
            var boarAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathBoarPrefab);
            if (boarAsset != null)
            {
                var goldenStatue = (GameObject)PrefabUtility.InstantiatePrefab(boarAsset);
                goldenStatue.name = "GoldenBoarStatue";
                goldenStatue.transform.SetParent(shrineProp.transform, false);
                goldenStatue.transform.localPosition = new Vector3(0f, 0.82f, 0f);
                goldenStatue.transform.localRotation = Quaternion.identity;
                goldenStatue.transform.localScale = Vector3.one * 1.15f;
                StripCollidersAndAnimators(goldenStatue, disableAnimator: true);
                foreach (var r in goldenStatue.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = mats["GoldenBoar"];
            }
            var shrineLightGo = new GameObject("GoldenShrineGlow");
            shrineLightGo.transform.SetParent(shrineProp.transform, false);
            shrineLightGo.transform.localPosition = new Vector3(0f, 2.35f, 0.35f);
            var sl = shrineLightGo.AddComponent<Light>();
            sl.type = LightType.Point;
            sl.color = Palette.GoldenBoar;
            sl.intensity = 4.2f;
            sl.range = 10f;
            sl.shadows = LightShadows.None;

            var shrineCol = shrineProp.AddComponent<BoxCollider>();
            shrineCol.center = new Vector3(0f, 1.1f, 0f);
            shrineCol.size = new Vector3(2.1f, 2.2f, 2.1f);
            shrineProp.SetActive(false);

            // Real medieval wooden supply crates & barrels cluster on the left side of the Starter Tent (ZERO plain brown cubes!)
            var cratesProp = new GameObject("CampSupplyCrates");
            cratesProp.transform.position = new Vector3(-8.6f, 0f, 1.2f);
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

                var c2 = (GameObject)PrefabUtility.InstantiatePrefab(crateAsset);
                c2.transform.SetParent(cratesProp.transform, false);
                c2.transform.localPosition = new Vector3(0.95f, 0f, -0.45f);
                c2.transform.localRotation = Quaternion.Euler(0f, -48f, 0f);
                c2.transform.localScale = Vector3.one * 1.05f;
                StripCollidersAndAnimators(c2, disableAnimator: true);
                UpgradeNonUrpMaterials(c2);
            }
            var cratesCol = cratesProp.AddComponent<BoxCollider>();
            cratesCol.center = new Vector3(0.35f, 0.75f, -0.15f);
            cratesCol.size = new Vector3(2.2f, 1.5f, 1.6f);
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
            root.transform.position = new Vector3(6.8f, 0f, 0.5f);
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

            var rackAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathWeaponRackPrefab);
            if (rackAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(rackAsset);
                inst.transform.SetParent(visual.transform, false);
                inst.transform.localPosition = new Vector3(0f, -0.55f, -0.15f);
                // Weapon rack broad face is along Z in prefab -> rotate 90 Y so broad display faces +Z toward campfire!
                inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                inst.transform.localScale = Vector3.one * 0.92f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
                UpgradeNonUrpMaterials(inst);
            }
            else
            {
                MakePart(visual.transform, "FallbackRack", PrimitiveType.Cube, new Vector3(0f, 1.0f, 0f), Vector3.zero, new Vector3(1.8f, 2.0f, 0.6f), mats["WorkTableWood"]);
            }

            // Sturdy freestanding timber A-frame posts supporting the medieval weapon rack + sharpening wheel
            MakePart(visual.transform, "RackPostL", PrimitiveType.Cylinder, new Vector3(-0.88f, 1.02f, -0.15f), Vector3.zero, new Vector3(0.14f, 1.02f, 0.14f), mats["TreeBark"]);
            MakePart(visual.transform, "RackPostR", PrimitiveType.Cylinder, new Vector3(0.88f, 1.02f, -0.15f), Vector3.zero, new Vector3(0.14f, 1.02f, 0.14f), mats["TreeBark"]);
            MakePart(visual.transform, "RackFootL", PrimitiveType.Cube, new Vector3(-0.88f, 0.08f, -0.15f), Vector3.zero, new Vector3(0.24f, 0.16f, 0.85f), mats["TreeBark"]);
            MakePart(visual.transform, "RackFootR", PrimitiveType.Cube, new Vector3(0.88f, 0.08f, -0.15f), Vector3.zero, new Vector3(0.24f, 0.16f, 0.85f), mats["TreeBark"]);
            MakePart(visual.transform, "RackTopBeam", PrimitiveType.Cube, new Vector3(0f, 2.04f, -0.15f), Vector3.zero, new Vector3(2.05f, 0.16f, 0.22f), mats["WorkTableWood"]);
            MakePart(visual.transform, "WeaponsmithBench", PrimitiveType.Cube, new Vector3(0f, 0.36f, 0.42f), Vector3.zero, new Vector3(1.65f, 0.72f, 0.56f), mats["WorkTableWood"]);
            MakePart(visual.transform, "GrindstoneWheel", PrimitiveType.Cylinder, new Vector3(-1.12f, 0.50f, 0.28f), new Vector3(0f, 0f, 90f), new Vector3(0.56f, 0.14f, 0.56f), mats["Granite"]);

            var col = visual.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.1f, 0.1f);
            col.size = new Vector3(2.4f, 2.2f, 1.4f);
            visual.SetActive(false);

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
            root.transform.position = new Vector3(-6.4f, 0f, -2.8f);
            root.transform.rotation = Quaternion.Euler(0f, 58f, 0f);

            var marker = new GameObject("BuildSiteMarker");
            marker.transform.SetParent(root.transform, false);
            MakePart(marker.transform, "StakeFL", PrimitiveType.Cylinder, new Vector3(-1.1f, 0.25f, 0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeFR", PrimitiveType.Cylinder, new Vector3(1.1f, 0.25f, 0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBL", PrimitiveType.Cylinder, new Vector3(-1.1f, 0.25f, -0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBR", PrimitiveType.Cylinder, new Vector3(1.1f, 0.25f, -0.7f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);

            var visual = new GameObject("ArmorForgeVisual");
            visual.transform.SetParent(root.transform, false);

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
            else
            {
                MakePart(visual.transform, "FallbackAnvil", PrimitiveType.Cube, new Vector3(-0.35f, 0.6f, 0f), Vector3.zero, new Vector3(1.1f, 0.9f, 0.65f), mats["GraniteDark"]);
            }

            // Glowing stone forge brazier beside the anvil
            MakePart(visual.transform, "ForgeBase", PrimitiveType.Cube, new Vector3(1.05f, 0.55f, -0.15f), Vector3.zero, new Vector3(1.25f, 1.1f, 1.1f), mats["GraniteDark"]);
            MakePart(visual.transform, "ForgeCoals", PrimitiveType.Cube, new Vector3(1.05f, 1.12f, -0.15f), Vector3.zero, new Vector3(0.88f, 0.16f, 0.78f), mats["CampfireEmber"]);
            var forgeLightGo = new GameObject("ForgeGlowLight");
            forgeLightGo.transform.SetParent(visual.transform, false);
            forgeLightGo.transform.localPosition = new Vector3(1.05f, 1.55f, -0.15f);
            var fl = forgeLightGo.AddComponent<Light>();
            fl.type = LightType.Point;
            fl.color = Palette.CampfireEmber;
            fl.intensity = 2.6f;
            fl.range = 8f;
            fl.shadows = LightShadows.None;

            var col = visual.AddComponent<BoxCollider>();
            col.center = new Vector3(0.3f, 0.95f, 0f);
            col.size = new Vector3(2.8f, 1.9f, 1.6f);
            visual.SetActive(false);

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
            root.transform.position = new Vector3(4.8f, 0f, 8.2f);
            root.transform.rotation = Quaternion.Euler(0f, -155f, 0f);

            var marker = new GameObject("BuildSiteMarker");
            marker.transform.SetParent(root.transform, false);
            MakePart(marker.transform, "StakeFL", PrimitiveType.Cylinder, new Vector3(-0.95f, 0.25f, 0.55f), Vector3.zero, new Vector3(0.08f, 0.26f, 0.08f), mats["StormwindGold"]);
            MakePart(marker.transform, "StakeFR", PrimitiveType.Cylinder, new Vector3(0.95f, 0.25f, 0.55f), Vector3.zero, new Vector3(0.08f, 0.26f, 0.08f), mats["StormwindGold"]);
            MakePart(marker.transform, "StakeBL", PrimitiveType.Cylinder, new Vector3(-0.95f, 0.25f, -0.55f), Vector3.zero, new Vector3(0.08f, 0.26f, 0.08f), mats["StormwindGold"]);
            MakePart(marker.transform, "StakeBR", PrimitiveType.Cylinder, new Vector3(0.95f, 0.25f, -0.55f), Vector3.zero, new Vector3(0.08f, 0.26f, 0.08f), mats["StormwindGold"]);

            var visual = new GameObject("JewelerBenchVisual");
            visual.transform.SetParent(root.transform, false);
            var benchAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathJewelerBenchPrefab);
            if (benchAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(benchAsset);
                inst.transform.SetParent(visual.transform, false);
                inst.transform.localPosition = Vector3.zero;
                // 3DForge medieval wooden desk (no electric lamp!): rotate 90 Y so broad edge faces campfire
                inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                inst.transform.localScale = Vector3.one * 1.18f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
                UpgradeNonUrpMaterials(inst);
            }
            else
            {
                MakePart(visual.transform, "FallbackBench", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(1.8f, 1.1f, 0.9f), mats["WorkTableWood"]);
            }

            // Radiant cut gems & royal velvet cloth seated flush atop the medieval timber bench (top ~1.10m)!
            MakePart(visual.transform, "VelvetRunner", PrimitiveType.Cube, new Vector3(0f, 1.12f, 0f), Vector3.zero, new Vector3(1.22f, 0.04f, 0.62f), mats["StormwindBlue"]);
            MakePart(visual.transform, "RubyCrystal", PrimitiveType.Cube, new Vector3(-0.34f, 1.24f, 0.08f), new Vector3(32f, 45f, 18f), new Vector3(0.20f, 0.20f, 0.20f), mats["GemRuby"]);
            MakePart(visual.transform, "EmeraldCrystal", PrimitiveType.Cube, new Vector3(0.04f, 1.28f, -0.05f), new Vector3(20f, 15f, 38f), new Vector3(0.24f, 0.24f, 0.24f), mats["GemEmerald"]);
            MakePart(visual.transform, "GoldSignet", PrimitiveType.Cylinder, new Vector3(0.38f, 1.18f, 0.06f), new Vector3(18f, 0f, 0f), new Vector3(0.22f, 0.06f, 0.22f), mats["StormwindGold"]);

            var col = visual.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(2.2f, 1.8f, 1.2f);
            visual.SetActive(false);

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
            root.transform.position = new Vector3(5.8f, 0f, -2.8f);
            root.transform.rotation = Quaternion.Euler(0f, -125f, 0f);

            var bodyCol = root.AddComponent<BoxCollider>();
            bodyCol.center = new Vector3(0f, 1.15f, 0.35f);
            bodyCol.size = new Vector3(2.3f, 2.3f, 1.35f);

            var grinderBody = new GameObject("GrinderBody").transform;
            grinderBody.SetParent(root.transform, false);
            grinderBody.localPosition = Vector3.zero;

            // Medieval Fantasy Butcher's Mill & Meat Grinder (replaces modern stove & eliminates Tiling shader warning!)
            var stallAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathButcherStallPrefab);
            if (stallAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(stallAsset);
                inst.transform.SetParent(grinderBody, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 1.65f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
                UpgradeNonUrpMaterials(inst);
            }
            // Timber-and-iron meat hopper & grinding chute seated solidly atop the medieval butcher's bench
            MakePart(grinderBody, "WoodBaseFrame", PrimitiveType.Cube, new Vector3(0f, 0.56f, 0.15f), Vector3.zero, new Vector3(1.42f, 1.12f, 1.05f), mats["TreeBark"]);
            MakePart(grinderBody, "IronHopperBase", PrimitiveType.Cube, new Vector3(0f, 1.32f, 0.15f), Vector3.zero, new Vector3(1.18f, 0.52f, 0.86f), mats["GraniteDark"]);
            MakePart(grinderBody, "HopperRim", PrimitiveType.Cylinder, new Vector3(0f, 1.72f, 0.15f), Vector3.zero, new Vector3(0.92f, 0.22f, 0.92f), mats["ArmorSteel"]);
            MakePart(grinderBody, "OutputSpout", PrimitiveType.Cylinder, new Vector3(0f, 1.18f, 0.78f), new Vector3(90f, 0f, 0f), new Vector3(0.38f, 0.34f, 0.38f), mats["GraniteDark"]);
            MakePart(grinderBody, "TrimBand", PrimitiveType.Cube, new Vector3(0f, 1.56f, 0.15f), Vector3.zero, new Vector3(1.24f, 0.08f, 0.92f), mats["StormwindGold"]);

            // Spinning side crank wheel mounted flush on the grinder side!
            var crank = new GameObject("CrankWheel").transform;
            crank.SetParent(grinderBody, false);
            crank.localPosition = new Vector3(-0.68f, 1.32f, 0.15f);
            crank.localRotation = Quaternion.Euler(0f, 90f, 0f);
            MakePart(crank, "WheelHub", PrimitiveType.Cylinder, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.46f, 0.10f, 0.46f), mats["TreeBark"]);
            MakePart(crank, "SpokeA", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.84f, 0.10f, 0.10f), mats["WorkTableWood"]);
            MakePart(crank, "SpokeB", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.10f, 0.84f, 0.10f), mats["WorkTableWood"]);

            var hopperCenter = new GameObject("HopperCenter").transform;
            hopperCenter.SetParent(root.transform, false);
            hopperCenter.localPosition = new Vector3(0f, 1.55f, 0.85f);

            var chuteOut = new GameObject("OutputChutePoint").transform;
            chuteOut.SetParent(root.transform, false);
            chuteOut.localPosition = new Vector3(0f, 1.18f, 1.45f);
            chuteOut.localRotation = Quaternion.identity; // +Z spits meat cleanly toward the camp center!

            var proc = root.AddComponent<CampMeatProcessor>();
            proc.hopperCenter = hopperCenter;
            proc.outputChutePoint = chuteOut;
            proc.meatDropPrefab = meatDropPrefab;
            proc.grinderBody = grinderBody;
            proc.crankWheel = crank;
            proc.progressFillBar = null; // Clean medieval silhouette — no floating 3D bar above grinder!
        }

        private static void BuildStorageChest(Dictionary<string, Material> mats)
        {
            var root = new GameObject("CampStorageChest");
            root.transform.position = new Vector3(0.2f, 0f, 6.2f);
            root.transform.rotation = Quaternion.identity; // Ornate front lock & iron clasp face right toward the campfire & player!

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.88f, 0f);
            col.size = new Vector3(2.15f, 1.75f, 1.55f);

            var visualRoot = new GameObject("ChestVisual").transform;
            visualRoot.SetParent(root.transform, false);
            Transform lidBone = null;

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
            root.transform.position = new Vector3(0f, 0.0f, -4.6f);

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

            BuildModularHeroBody(bodyRoot, mats, heroController, anim, equip);

            var handsAnchor = new GameObject("HandsCarryAnchor").transform;
            handsAnchor.SetParent(bodyRoot, false);
            handsAnchor.localPosition = new Vector3(0f, 1.06f, 0.56f);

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
            camGo.transform.localPosition = new Vector3(0f, 1.12f, 3.35f);
            camGo.transform.LookAt(studioGo.transform.position + new Vector3(0f, 0.95f, 0f));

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

        private static RuntimeAnimatorController EnsureModularHeroAnimatorController()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(PathHeroController) != null)
                AssetDatabase.DeleteAsset(PathHeroController);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(PathHeroController);
            var sm = ctrl.layers[0].stateMachine;

            void AddClipState(string stateName, string clipPath, bool isDefault = false)
            {
                var st = sm.AddState(stateName);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip != null) st.motion = clip;
                if (isDefault) sm.defaultState = st;
            }

            AddClipState("Idle",         PathClipIdle,    isDefault: true);
            AddClipState("Walk",         PathClipWalk);
            AddClipState("Run",          PathClipRun);
            AddClipState("Sprint",       PathClipSprint);
            AddClipState("Jump",         PathClipJump);
            AddClipState("WeaponSwing1", PathClipAttack1);
            AddClipState("WeaponSwing2", PathClipAttack2);

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static void BuildModularHeroBody(
            Transform parent,
            Dictionary<string, Material> mats,
            RuntimeAnimatorController heroController,
            PlayerProceduralAnim anim,
            HeroEquipmentVisuals equip)
        {
            Transform chestBone = null, upperChestBone = null, spineBone = null;
            Transform lArm = null, rArm = null, lLeg = null, rLeg = null, rHand = null;

            var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathModularHeroPrefab);
            if (heroAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(heroAsset);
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

                    spineBone      = hAnim.GetBoneTransform(HumanBodyBones.Spine);
                    chestBone      = hAnim.GetBoneTransform(HumanBodyBones.Chest) ?? spineBone;
                    upperChestBone = hAnim.GetBoneTransform(HumanBodyBones.UpperChest) ?? chestBone;
                    lArm           = hAnim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                    rArm           = hAnim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    lLeg           = hAnim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                    rLeg           = hAnim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                    rHand          = hAnim.GetBoneTransform(HumanBodyBones.RightHand);

                    if (anim != null)
                    {
                        anim.characterAnimator = hAnim;
                        anim.spine        = spineBone;
                        anim.chest        = chestBone;
                        anim.head         = hAnim.GetBoneTransform(HumanBodyBones.Head);
                        anim.leftArm      = lArm;
                        anim.leftForearm  = hAnim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                        anim.rightArm     = rArm;
                        anim.rightForearm = hAnim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                        anim.leftLeg      = lLeg;
                        anim.rightLeg     = rLeg;
                    }
                }

                // Wire 100% REAL SCULPTED GanzSe Modular SkinnedMeshRenderers (ZERO primitive cubes or spheres!)
                var byName = new Dictionary<string, GameObject>(256);
                foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    string n = smr.gameObject.name;
                    byName[n] = smr.gameObject;

                    // Starter unarmored peasant base: Base body + stylized face + dark hair!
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

                // Head Armor (Wayfarer's Linen Hood <-> Footman's Iron Helm swapped per feedback!)
                equip.headLinenHood     = FindSmr("Head Armor Type 1 Color 3");
                equip.headIronHelm      = FindSmr("Head Armor Type 4 Color 2");
                equip.headLioncrestHelm = FindSmr("Head Armor Type 2 Color 3");

                // Chest Armor (3-way rotation: Quilted <- Type2, Chain <- Type4, Marshal <- Type1!)
                equip.chestQuiltedParts = FindSet("Chest Armor Type 2 Color 3", "Arm Armor Type 2 Color 3", "Belt Armor Type 2 Color 3");
                equip.chestChainParts   = FindSet("Chest Armor Type 4 Color 2", "Arm Armor Type 4 Color 2", "Belt Armor Type 4 Color 2");
                equip.chestMarshalParts = FindSet("Chest Armor Type 1 Color 3", "Arm Armor Type 1 Color 3", "Belt Armor Type 1 Color 3");

                // Legs Armor (Riveted Steel Greaves <-> Champion's Warplates swapped per feedback!)
                equip.legsLeatherParts  = FindSet("Legs Armor Type 4 Color 2", "Feet Armor Type 4 Color 2");
                equip.legsSteelParts    = FindSet("Legs Armor Type 2 Color 3", "Feet Armor Type 2 Color 3");
                equip.legsChampionParts = FindSet("Legs Armor Type 1 Color 3", "Feet Armor Type 1 Color 3");

                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }

            Transform handSocket = new GameObject("RightHandSocket").transform;
            if (rHand != null)
            {
                handSocket.SetParent(rHand, false);
                handSocket.localPosition = new Vector3(0f, 0.06f, 0.02f);
                handSocket.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
            else
            {
                handSocket.SetParent(parent, false);
                handSocket.localPosition = new Vector3(0.4f, 0.95f, 0.2f);
            }
            if (anim != null) anim.rightHandSocket = handSocket;

            // ===== UPGRADABLE 3D BACKPACKS (4 Real Medieval RPG Packs, Oriented Facing Outward at 0°!) =====
            Transform packParent = upperChestBone != null ? upperChestBone : (chestBone != null ? chestBone : parent);
            var packRoot = new GameObject("BackpackMountRoot").transform;
            packRoot.SetParent(packParent, false);
            packRoot.localPosition = new Vector3(0f, 0.05f, -0.22f);
            packRoot.localRotation = Quaternion.identity;
            equip.backpackRoot = packRoot;

            equip.packWovenVisual = MountEquipPrefab(packRoot, "Pack_Woven", PathPackWovenPrefab,
                new Vector3(0f, 0.02f, -0.02f), Vector3.zero, Vector3.one * 0.78f, mats["LinenCloth"]);
            equip.packLeatherVisual = MountEquipPrefab(packRoot, "Pack_Leather", PathPackLeatherPrefab,
                new Vector3(0f, 0.00f, -0.02f), Vector3.zero, Vector3.one * 0.84f, mats["ArmorLeather"]);
            equip.packStormguardVisual = MountEquipPrefab(packRoot, "Pack_Stormguard", PathPackCampaignPrefab,
                new Vector3(0f, 0.00f, -0.03f), Vector3.zero, Vector3.one * 0.96f, mats["StormwindBlue"]);
            equip.packTitanVisual = MountEquipPrefab(packRoot, "Pack_Titan", PathPackCampaignPrefab,
                new Vector3(0f, 0.01f, -0.04f), Vector3.zero, Vector3.one * 1.03f, mats["StormwindGold"]);
            ApplyGoldenTintClone(equip.packTitanVisual, "Mat_PackTitan_Gilded");

            // ===== ALL 8 UNIQUE 3D WEAPONS & TOOLS (Measured exact grip pivots & upright axes!) =====
            Quaternion rotUprightY = Quaternion.Euler(0f, 0f, 90f);
            Quaternion rotUprightYBladeZ = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(0f, 90f, 0f);
            Quaternion rotUprightZBladeX = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(-90f, 0f, 0f);

            equip.toolStoneAxe = MountEquipPrefab(handSocket, "Tool_StoneAxe", PathAxeT1Prefab,
                new Vector3(-0.30f, 0.04f, 0f), Quaternion.identity, Vector3.one * 1.25f, mats["StoneToolHead"]);
            equip.toolIronwoodCleaver = MountEquipPrefab(handSocket, "Tool_IronwoodCleaver", PathAxeT2Prefab,
                new Vector3(-0.34f, 0.04f, 0f), rotUprightYBladeZ, Vector3.one * 0.85f, mats["GemEmerald"]);
            equip.toolStormwoodWaraxe = MountEquipPrefab(handSocket, "Tool_StormwoodWaraxe", PathAxeT3Prefab,
                new Vector3(-0.42f, 0.04f, 0f), rotUprightYBladeZ, Vector3.one * 0.90f, mats["GemEmerald"]);
            equip.toolStonePickaxe = MountEquipPrefab(handSocket, "Tool_StonePickaxe", PathPickT1Prefab,
                new Vector3(0f, 0.04f, 0f), rotUprightY, Vector3.one * 1.15f, mats["TreeBark"]);
            equip.toolStormsteelPickaxe = MountEquipPrefab(handSocket, "Tool_StormsteelPickaxe", PathPickT2Mesh,
                new Vector3(-0.04f, 0.04f, 0f), rotUprightZBladeX, Vector3.one * 1.30f, mats["ArmorSteel"],
                overrideMatPath: PathPickT2Mat);
            // Swapped models: Spiked Boar-Club uses Mace model; Stormguard War Mace uses the badass Spiked Club model!
            equip.weaponBoarClub = MountEquipPrefab(handSocket, "Weapon_BoarClub", PathMaceT2Prefab,
                new Vector3(0f, 0.04f, 0f), rotUprightY, Vector3.one * 1.25f, mats["BoneClub"]);
            equip.weaponStormguardMace = MountEquipPrefab(handSocket, "Weapon_StormguardMace", PathClubT1Prefab,
                new Vector3(0f, 0.03f, 0f), rotUprightY, Vector3.one * 0.19f, mats["ArmorSteel"]);
            equip.weaponBladeOfBoars = MountEquipPrefab(handSocket, "Weapon_BladeOfBoars", PathGreatswordPrefab,
                new Vector3(0.02f, 0.04f, 0f), rotUprightYBladeZ, Vector3.one * 0.56f, mats["StormwindGold"]);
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
            spawner.borderWallPrefab = borderWallPrefab;
            spawner.borderWallTowerRoofMat = towerRoofMat;
            spawner.farGroundMaterial = farGroundMat;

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
            audio.forestAmbienceClip   = AssetDatabase.LoadAssetAtPath<AudioClip>(PathForestAmbClip);
            audio.fistBoarHitClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(PathFistBoarClip);
            audio.clubHitClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathClubHitClip);
            audio.maceHitClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathMaceHitClip);
            audio.boarHitClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathSwordHitClip);
            audio.fistWoodHitClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(PathFistWoodClip);
            audio.woodHitClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathWoodChopClip);
            audio.fistRockHitClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(PathFistRockClip);
            audio.rockHitClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathRockMineClip);
            audio.depositChestClip     = AssetDatabase.LoadAssetAtPath<AudioClip>(PathChestOpenClip);
            audio.depositSackClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(PathDepositSackClip);
            audio.upgradeCoinBagClip   = AssetDatabase.LoadAssetAtPath<AudioClip>(PathUpgradeSackClip);
            audio.pickupItemClip       = AssetDatabase.LoadAssetAtPath<AudioClip>(PathPickupItemClip);
            audio.backpackWarpClip     = AssetDatabase.LoadAssetAtPath<AudioClip>(PathBackpackWarpClip);
            audio.tossWhooshClip       = AssetDatabase.LoadAssetAtPath<AudioClip>(PathTossWhooshClip);
            audio.equipGearClip        = AssetDatabase.LoadAssetAtPath<AudioClip>(PathEquipLeatherClip);
            audio.bagRustleClip        = AssetDatabase.LoadAssetAtPath<AudioClip>(PathBagRustleClip);
            audio.levelUpClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathLevelUpClip);
            audio.forgeAnvilClip       = AssetDatabase.LoadAssetAtPath<AudioClip>(PathAnvilClip);
            audio.recallTeleportClip   = AssetDatabase.LoadAssetAtPath<AudioClip>(PathTeleportClip);
            audio.uiClickClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(PathUiClickClip);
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
