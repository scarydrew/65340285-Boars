using System.Collections.Generic;
using System.IO;
using Incremental.Core;
using Incremental.Feel;
using Incremental.Player;
using Incremental.UI;
using Incremental.World;
using Unity.Cinemachine;
using UnityEditor;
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

        // Modern Stylized 3D Free Unity Asset Store Assets
        private const string PathBoarPrefab        = "Assets/Wild Boar/Prefabs/URP/Mobile/Wild_Boar.prefab";
        private const string PathPeasantHeroPrefab = "Assets/Hodaart/StylizedCharacterCollection1/Prefabs/Man.prefab";
        private const string PathGhibliTreePrefab  = "Assets/3D set of stylized nature - GHIBLI style/Art/Prefabs/Tree_03.prefab";
        private const string PathRockPrefab        = "Assets/3D set of stylized nature - GHIBLI style/Art/Prefabs/Rock_06.prefab";
        private const string PathTentPrefab        = "Assets/MurUp Creative/Cozy Camp/Prefabs/Tent.prefab";
        private const string PathFirepitPrefab     = "Assets/MurUp Creative/Cozy Camp/Prefabs/Firepit.prefab";
        private const string PathWoodLogPrefab     = "Assets/MurUp Creative/Cozy Camp/Prefabs/Big_Log_1.prefab";
        private const string PathChestPrefab       = "Assets/Zeatrex_StylisedChest/Prefabs/GameReady_Chest_Generic.prefab";
        private const string PathProcessorPrefab   = "Assets/Polyart/PolyartStudio/Farmlands/Prefabs/Props/Interior/Furniture/PF_Farm_KitchenStove_01.prefab";
        private const string PathSkyboxMat         = "Assets/Polyart/PolyartStudio/Farmlands/Materials/Terrain/M_Farmlands_Skybox.mat";
        private const string PathWorkBenchPrefab   = "Assets/Raft Builder Kit/Prefabs/Utility/WorkBench.prefab";
        private const string PathAxePrefab         = "Assets/Raft Builder Kit/Prefabs/SmallitemsTools/Axe.prefab";
        private const string PathPickaxePrefab     = "Assets/WeaponsAndPropsAssetPack_NAS/Prefabs/Survival/RoughPickaxe.prefab";

        private const string PathGrassAlbedo       = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Grass_ground_Base_Color.png";
        private const string PathGrassNormal       = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Grass_ground_Normal.png";
        private const string PathMossAlbedo        = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Mossy_Base_Color.png";
        private const string PathMossNormal        = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Mossy_Normal.png";
        private const string PathRockAlbedo        = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Rock_001_Base_Color.png";
        private const string PathRockNormal        = "Assets/3D set of stylized nature - GHIBLI style/Art/Textures/Rock_001_Normal.png";

        private const string PathMusicClip         = "Assets/Music/Looped/Music Loops_Pablo Wunderlich - Forest Day Theme.wav";
        private const string PathForestAmbClip     = "Assets/Nature - Essentials/Ambiance_Forest_Birds_Loop_Stereo.wav";
        private const string PathFireAmbClip       = "Assets/Nature - Essentials/Ambiance_Firecamp_Small_Loop_Mono.wav";
        private const string PathPunchClip         = "Assets/RegularImpactsSFX/ImpactPunchBag01/SFX_impactpunchbag05.wav";
        private const string PathWoodClip          = "Assets/RegularImpactsSFX/ImpactWoodRaw01/SFX_impactwoodraw07.wav";
        private const string PathRockClip          = "Assets/RegularImpactsSFX/ImpactRaw01/SFX_impactraw02.wav";
        private const string PathCoinClip          = "Assets/Score and Times - Game Sound Solutions/8 bits/coin_1_c.wav";
        private const string PathVictoryClip       = "Assets/8-bit SFX & UI Sounds/Victory/3_Victory.wav";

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
            AssetDatabase.ImportAsset("Assets/UI/HUD.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/TentMenu.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/WorkTableMenu.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/TitleMenu.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/DevTools.uxml", ImportAssetOptions.ForceUpdate);

            var mats = CreatePaletteMaterials();
            var skyboxMat = AssetDatabase.LoadAssetAtPath<Material>(PathSkyboxMat) ?? CreatePaletteSkybox();
            var farGroundMat = CreateFarGroundMaterial();

            var pickupPrefab = BuildPickupPrefab(mats);
            var meatDropPrefab = BuildMeatDropPrefab(mats);
            var woodDropPrefab = BuildWoodDropPrefab(mats);
            var stoneDropPrefab = BuildStoneDropPrefab(mats);
            var boarCarcassPrefab = BuildBoarCarcassPrefab(mats);
            var boarPrefab = BuildBoarPrefab(mats, pickupPrefab, boarCarcassPrefab);
            var treePrefab = BuildTreePrefab(mats, pickupPrefab, woodDropPrefab, stoneDropPrefab);
            var rockPrefab = BuildRockPrefab(mats, pickupPrefab, woodDropPrefab, stoneDropPrefab);

            var volumeProfile = CreateVolumeProfile();
            var panelSettings = EnsurePanelSettings();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLightingAndEnvironment(skyboxMat, volumeProfile);
            Build50xStylizedTerrain();
            BuildCampfire(mats);
            BuildTent(mats);
            BuildWorkTableAndProps(mats);
            BuildMeatProcessor(mats, meatDropPrefab);
            BuildStorageChest(mats);

            var player = BuildPlayer(mats, boarCarcassPrefab, meatDropPrefab, woodDropPrefab, stoneDropPrefab);
            var camAxis = BuildCameras(player);

            var tpc = player.GetComponent<ThirdPersonController>();
            var tpcSo = new SerializedObject(tpc);
            tpcSo.FindProperty("cameraInputAxis").objectReferenceValue = camAxis;
            tpcSo.ApplyModifiedPropertiesWithoutUndo();

            BuildManagers(
                boarPrefab, boarCarcassPrefab, treePrefab, rockPrefab,
                pickupPrefab, woodDropPrefab, stoneDropPrefab, farGroundMat, mats["Particle"]);
            BuildUI(panelSettings);

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildSettingsScene(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Built 65,340,285 Boars scene at {ScenePath} with 23.16 km streaming world, Title Screen, 3 Save Slots, Settings, Day/Night Cycle, and Dev Tools.";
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
            terrainGo.name = "ElwynnForestTerrain";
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
            terrain.heightmapPixelError = 6f;
            terrain.basemapDistance = 400f;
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
            bc.size = new Vector3(0.52f, 0.24f, 0.38f);

            MakePart(root.transform, "SteakCut", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.48f, 0.18f, 0.34f), mats["MeatProp"]);
            MakePart(root.transform, "MeatBone", PrimitiveType.Cylinder, new Vector3(0.14f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.10f, 0.22f, 0.10f), mats["BoarTusk"]);
            root.AddComponent<PhysicalResourceItem>();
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

        private static GameObject BuildTreePrefab(
            Dictionary<string, Material> mats,
            GameObject pickupPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab)
        {
            var root = new GameObject("StylizedTree");
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 2.8f, 0f);
            col.radius = 0.90f;
            col.height = 5.8f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathGhibliTreePrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(visual, false);
                inst.transform.localPosition = new Vector3(0f, -0.04f, 0f);
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 1.58f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }
            else
            {
                MakePart(visual, "FallbackTrunk", PrimitiveType.Cylinder, new Vector3(0f, 1.0f, 0f), Vector3.zero, new Vector3(0.48f, 1.05f, 0.48f), mats["TreeBark"]);
            }

            var node = root.AddComponent<ResourceNode>();
            node.ConfigureRuntime(TargetKind.Tree, 80.0, 16f, visual, pickupPrefab);
            node.SetDropPrefabs(woodDropPrefab, stoneDropPrefab);
            return SaveAsPrefab(root, $"{PrefabDir}/StylizedTree.prefab");
        }

        private static GameObject BuildRockPrefab(
            Dictionary<string, Material> mats,
            GameObject pickupPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab)
        {
            var root = new GameObject("GraniteRock");
            var col = root.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.radius = 1.15f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathRockPrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(visual, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 1.65f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }
            else
            {
                MakePart(visual, "FallbackRock", PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), Vector3.zero, new Vector3(1.45f, 1.12f, 1.32f), mats["Granite"]);
            }

            var node = root.AddComponent<ResourceNode>();
            node.ConfigureRuntime(TargetKind.Stone, 80.0, 18f, visual, pickupPrefab);
            node.SetDropPrefabs(woodDropPrefab, stoneDropPrefab);
            return SaveAsPrefab(root, $"{PrefabDir}/GraniteRock.prefab");
        }

        private static void SetupLightingAndEnvironment(Material skyboxMat, VolumeProfile volumeProfile)
        {
            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.76f, 0.78f, 0.74f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.31f, 0.24f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.85f, 0.90f);
            RenderSettings.fogDensity = 0.0046f;

            var sunGo = new GameObject("SunKeyLight");
            sunGo.transform.rotation = Quaternion.Euler(40f, -32f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.94f, 0.82f);
            sun.intensity = 1.42f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.68f;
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
            root.transform.rotation = Quaternion.Euler(0f, 128f, 0f);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.2f, 0f);
            col.size = new Vector3(2.8f, 2.4f, 4.2f);

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PathTentPrefab);
            if (asset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                inst.transform.SetParent(root.transform, false);
                inst.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                inst.transform.localScale = Vector3.one * 1.42f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }
            else
            {
                MakePart(root.transform, "FallbackTent", PrimitiveType.Cube, new Vector3(0f, 1.0f, 0f), Vector3.zero, new Vector3(2.4f, 2.0f, 3.2f), mats["TentTrim"]);
            }

            root.AddComponent<CampTent>();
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
                inst.transform.localScale = Vector3.one * 1.25f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }
            var tCol = table.AddComponent<BoxCollider>();
            tCol.center = new Vector3(0f, 0.9f, 0f);
            tCol.size = new Vector3(2.2f, 1.8f, 1.1f);
            table.SetActive(false);

            var lureProp = new GameObject("GoldenBoarTotem");
            lureProp.transform.position = new Vector3(0.5f, 0f, 10.5f);
            MakePart(lureProp.transform, "TotemBase", PrimitiveType.Cylinder, new Vector3(0f, 0.95f, 0f), Vector3.zero, new Vector3(0.45f, 0.95f, 0.45f), mats["TreeBark"], keepCollider: true);
            MakePart(lureProp.transform, "GoldenEmblem", PrimitiveType.Sphere, new Vector3(0f, 2.05f, 0f), Vector3.zero, new Vector3(0.68f, 0.56f, 0.68f), mats["GoldenBoar"]);
            lureProp.SetActive(false);

            var cratesProp = new GameObject("CampSupplyCrates");
            cratesProp.transform.position = new Vector3(-7.0f, 0f, -1.6f);
            MakePart(cratesProp.transform, "CrateA", PrimitiveType.Cube, new Vector3(0f, 0.48f, 0f), new Vector3(0f, 15f, 0f), new Vector3(0.96f, 0.96f, 0.96f), mats["WorkTableWood"], keepCollider: true);
            MakePart(cratesProp.transform, "CrateB", PrimitiveType.Cube, new Vector3(1.05f, 0.42f, 0.25f), new Vector3(0f, -22f, 0f), new Vector3(0.84f, 0.84f, 0.84f), mats["TreeBark"], keepCollider: true);
            MakePart(cratesProp.transform, "CrateC", PrimitiveType.Cube, new Vector3(0.35f, 1.30f, 0.12f), new Vector3(0f, 35f, 0f), new Vector3(0.72f, 0.72f, 0.72f), mats["WorkTableWood"], keepCollider: true);
            cratesProp.SetActive(false);

            var wt = root.AddComponent<CampWorkTable>();
            wt.tableVisual = table;
            wt.buildSiteMarker = marker;
            wt.boarLureProp = lureProp;
            wt.supplyCratesProp = cratesProp;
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

            var stoveAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathProcessorPrefab);
            if (stoveAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(stoveAsset);
                inst.transform.SetParent(grinderBody, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.86f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }
            else
            {
                MakePart(grinderBody, "FallbackMill", PrimitiveType.Cube, new Vector3(0f, 1.0f, 0f), Vector3.zero, new Vector3(1.8f, 2.0f, 1.3f), mats["Granite"]);
            }

            // Spinning side crank wheel to give tactile mechanical life while grinding!
            var crank = new GameObject("CrankWheel").transform;
            crank.SetParent(grinderBody, false);
            crank.localPosition = new Vector3(-1.24f, 1.25f, 0.45f);
            crank.localRotation = Quaternion.Euler(0f, 90f, 0f);
            MakePart(crank, "WheelHub", PrimitiveType.Cylinder, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.46f, 0.10f, 0.46f), mats["TreeBark"]);
            MakePart(crank, "SpokeA", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.84f, 0.10f, 0.10f), mats["WorkTableWood"]);
            MakePart(crank, "SpokeB", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.10f, 0.84f, 0.10f), mats["WorkTableWood"]);

            var barRoot = new GameObject("ProgressBar").transform;
            barRoot.SetParent(root.transform, false);
            barRoot.localPosition = new Vector3(0f, 3.45f, 0.4f);
            MakePart(barRoot, "BarBg", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(1.66f, 0.22f, 0.12f), mats["ProgressBg"]);
            var barFill = MakePart(barRoot, "BarFill", PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.02f, 0.14f, 0.14f), mats["ProgressFill"]);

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
            proc.progressFillBar = barFill.transform;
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
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.78f;
                StripCollidersAndAnimators(inst, disableAnimator: true);

                foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Up")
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
            GameObject boarCarcassPrefab,
            GameObject meatDropPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab)
        {
            var root = new GameObject("Player");
            root.tag = "Player";
            root.transform.position = new Vector3(0f, 0.08f, -4.6f);

            var cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.height = 1.85f;
            cc.radius = 0.42f;

            var bodyRoot = new GameObject("BodyRoot").transform;
            bodyRoot.SetParent(root.transform, false);

            var anim = root.AddComponent<PlayerProceduralAnim>();
            anim.bodyRoot = bodyRoot;

            Transform handSocket = null;
            var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathPeasantHeroPrefab);
            if (heroAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(heroAsset);
                inst.transform.SetParent(bodyRoot, false);
                inst.transform.localPosition = new Vector3(0f, 0.13f, 0f);
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.85f;

                var hAnim = inst.GetComponentInChildren<Animator>(true);
                if (hAnim != null && hAnim.isHuman)
                {
                    anim.characterAnimator = hAnim;
                    hAnim.applyRootMotion = false;
                    hAnim.enabled = true;

                    anim.spine        = hAnim.GetBoneTransform(HumanBodyBones.Spine);
                    anim.chest        = hAnim.GetBoneTransform(HumanBodyBones.Chest);
                    anim.head         = hAnim.GetBoneTransform(HumanBodyBones.Head);
                    anim.leftArm      = hAnim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                    anim.leftForearm  = hAnim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                    anim.rightArm     = hAnim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    anim.rightForearm = hAnim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                    anim.leftLeg      = hAnim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                    anim.rightLeg     = hAnim.GetBoneTransform(HumanBodyBones.RightUpperLeg);

                    var rHand = hAnim.GetBoneTransform(HumanBodyBones.RightHand);
                    if (rHand != null)
                    {
                        handSocket = new GameObject("RightHandSocket").transform;
                        handSocket.SetParent(rHand, false);
                        handSocket.localPosition = new Vector3(0f, 0.08f, 0.02f);
                        handSocket.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    }
                }
                // Strip only colliders (keep the real stylized Animator enabled!)
                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            }

            if (handSocket == null)
            {
                handSocket = new GameObject("RightHandSocket").transform;
                handSocket.SetParent(bodyRoot, false);
                handSocket.localPosition = new Vector3(0.4f, 0.95f, 0.2f);
            }
            anim.rightHandSocket = handSocket;

            var axeObj = new GameObject("StoneAxeVisual");
            axeObj.transform.SetParent(handSocket, false);
            var axeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathAxePrefab);
            if (axeAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(axeAsset);
                inst.transform.SetParent(axeObj.transform, false);
                inst.transform.localScale = Vector3.one * 1.45f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }
            else
            {
                MakePart(axeObj.transform, "Handle", PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(0.06f, 0.42f, 0.06f), mats["TreeBark"]);
                MakePart(axeObj.transform, "Blade", PrimitiveType.Cube, new Vector3(0f, 0.60f, 0.12f), Vector3.zero, new Vector3(0.08f, 0.28f, 0.34f), mats["StoneToolHead"]);
            }
            axeObj.SetActive(false);
            anim.stoneAxeVisual = axeObj;

            var pickObj = new GameObject("StonePickaxeVisual");
            pickObj.transform.SetParent(handSocket, false);
            var pickAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PathPickaxePrefab);
            if (pickAsset != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(pickAsset);
                inst.transform.SetParent(pickObj.transform, false);
                inst.transform.localScale = Vector3.one * 1.45f;
                StripCollidersAndAnimators(inst, disableAnimator: true);
            }
            else
            {
                MakePart(pickObj.transform, "Handle", PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(0.06f, 0.44f, 0.06f), mats["TreeBark"]);
                MakePart(pickObj.transform, "PickHead", PrimitiveType.Cube, new Vector3(0f, 0.64f, 0f), new Vector3(12f, 0f, 0f), new Vector3(0.09f, 0.11f, 0.56f), mats["StoneToolHead"]);
            }
            pickObj.SetActive(false);
            anim.stonePickaxeVisual = pickObj;

            var clubObj = new GameObject("BoarBoneClubVisual");
            clubObj.transform.SetParent(handSocket, false);
            MakePart(clubObj.transform, "Shaft", PrimitiveType.Capsule, new Vector3(0f, 0.36f, 0f), Vector3.zero, new Vector3(0.11f, 0.44f, 0.11f), mats["BoneClub"]);
            MakePart(clubObj.transform, "SpikeA", PrimitiveType.Cube, new Vector3(0f, 0.64f, 0.10f), new Vector3(30f, 0f, 0f), new Vector3(0.07f, 0.15f, 0.07f), mats["BoarTusk"]);
            clubObj.SetActive(false);
            anim.boneClubVisual = clubObj;

            var handsAnchor = new GameObject("HandsCarryAnchor").transform;
            handsAnchor.SetParent(bodyRoot, false);
            handsAnchor.localPosition = new Vector3(0f, 1.06f, 0.56f);

            var camTarget = new GameObject("CameraTarget").transform;
            camTarget.SetParent(root.transform, false);
            camTarget.localPosition = new Vector3(0f, 1.55f, 0f);

            var carryInv = root.AddComponent<PlayerCarryInventory>();
            carryInv.handsCarryAnchor = handsAnchor;
            carryInv.proceduralAnim = anim;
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

            return root;
        }

        private static CinemachineInputAxisController BuildCameras(GameObject player)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = player.transform.position + new Vector3(0f, 3.8f, -6.5f);
            camGo.transform.LookAt(player.transform.position + Vector3.up * 1.4f);

            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 380f;

            var urpData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = true;

            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();

            var vcamGo = new GameObject("PlayerFollowCamera");
            var vcam = vcamGo.AddComponent<CinemachineCamera>();
            var target = player.transform.Find("CameraTarget") ?? player.transform;
            vcam.Target.TrackingTarget = target;
            vcam.Lens.FieldOfView = 55f;

            var orbital = vcamGo.AddComponent<CinemachineOrbitalFollow>();
            orbital.Radius = 6.4f;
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
            GameObject treePrefab,
            GameObject rockPrefab,
            GameObject pickupPrefab,
            GameObject woodDropPrefab,
            GameObject stoneDropPrefab,
            Material farGroundMat,
            Material particleMat)
        {
            var mgr = new GameObject("GameManagers");
            mgr.AddComponent<GameState>();

            var spawner = mgr.AddComponent<WorldSpawner>();
            spawner.boarPrefab = boarPrefab;
            spawner.boarCarcassPrefab = boarCarcassPrefab;
            spawner.treePrefab = treePrefab;
            spawner.rockPrefab = rockPrefab;
            spawner.pickupPrefab = pickupPrefab;
            spawner.woodDropPrefab = woodDropPrefab;
            spawner.stoneDropPrefab = stoneDropPrefab;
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
            audio.musicLoopClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(PathMusicClip);
            audio.forestAmbienceClip = AssetDatabase.LoadAssetAtPath<AudioClip>(PathForestAmbClip);
            audio.boarHitClip        = AssetDatabase.LoadAssetAtPath<AudioClip>(PathPunchClip);
            audio.woodHitClip        = AssetDatabase.LoadAssetAtPath<AudioClip>(PathWoodClip);
            audio.rockHitClip        = AssetDatabase.LoadAssetAtPath<AudioClip>(PathRockClip);
            audio.depositCoinClip    = AssetDatabase.LoadAssetAtPath<AudioClip>(PathCoinClip);
            audio.levelUpClip        = AssetDatabase.LoadAssetAtPath<AudioClip>(PathVictoryClip);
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

            CreatePanelObject<TitleMenuController>(
                uiRoot.transform, "UI_TitleMenu", panelSettings,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/TitleMenu.uxml"), 40);

            CreatePanelObject<DevToolsController>(
                uiRoot.transform, "UI_DevTools", panelSettings,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/DevTools.uxml"), 50);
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
