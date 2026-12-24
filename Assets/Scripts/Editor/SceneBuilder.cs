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
        private const string ScenePath = "Assets/Scenes/MainCamp.unity";
        private const string VolumeProfilePath = "Assets/Art/MainCampVolumeProfile.asset";
        private const string PanelSettingsPath = "Assets/UI/PanelSettings.asset";

        [MenuItem("Incremental/Build MainCamp Scene")]
        public static string BuildAll()
        {
            EnsureFolders();

            // Reimport USS/TSS in order so custom properties resolve cleanly
            AssetDatabase.ImportAsset("Assets/UI/Tokens.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/Theme.tss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/HUD.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/TentMenu.uss", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/HUD.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/TentMenu.uxml", ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/UI/WorkTableMenu.uxml", ImportAssetOptions.ForceUpdate);

            var mats = CreatePaletteMaterials();
            var skyboxMat = CreatePaletteSkybox();

            var pickupPrefab = BuildPickupPrefab(mats);
            var boarPrefab = BuildBoarPrefab(mats, pickupPrefab);
            var treePrefab = BuildTreePrefab(mats, pickupPrefab);
            var rockPrefab = BuildRockPrefab(mats, pickupPrefab);

            var panelSettings = EnsurePanelSettings();
            var volumeProfile = CreateVolumeProfile();

            // Create fresh MainCamp scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupLightingAndEnvironment(skyboxMat, volumeProfile);
            BuildGroundAndClearing(mats);
            BuildCampfire(mats);
            BuildTent(mats);
            BuildWorkTableAndProps(mats);

            var player = BuildPlayer(mats);
            var camAxis = BuildCameras(player);

            // Wire camera axis controller into ThirdPersonController
            var tpc = player.GetComponent<ThirdPersonController>();
            var tpcSo = new SerializedObject(tpc);
            tpcSo.FindProperty("cameraInputAxis").objectReferenceValue = camAxis;
            tpcSo.ApplyModifiedPropertiesWithoutUndo();

            BuildManagers(boarPrefab, treePrefab, rockPrefab, pickupPrefab, mats["Particle"]);
            BuildUI(panelSettings);

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildSettingsScene(ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return $"Built MainCamp scene at {ScenePath} with prefabs, lighting, Cinemachine, and UI Toolkit.";
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "Art");
            EnsureFolder(ArtDir, "Materials");
            EnsureFolder(ArtDir, "Prefabs");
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

            var dict = new Dictionary<string, Material>
            {
                ["Meadow"]          = SaveLitMat("Mat_Meadow", lit, Palette.MeadowGround, 0.12f),
                ["MeadowAccent"]    = SaveLitMat("Mat_MeadowAccent", lit, Palette.MeadowAccent, 0.12f),
                ["CampDirt"]        = SaveLitMat("Mat_CampDirt", lit, Palette.CampDirt, 0.1f),
                ["CampDirtRing"]    = SaveLitMat("Mat_CampDirtRing", lit, Palette.CampDirtRing, 0.1f),
                ["PineFoliage"]     = SaveLitMat("Mat_PineFoliage", lit, Palette.PineFoliage, 0.15f),
                ["PineFoliageDark"] = SaveLitMat("Mat_PineFoliageDark", lit, Palette.PineFoliageDark, 0.15f),
                ["TreeBark"]        = SaveLitMat("Mat_TreeBark", lit, Palette.TreeBark, 0.1f),
                ["Granite"]         = SaveLitMat("Mat_Granite", lit, Palette.GraniteStone, 0.2f),
                ["GraniteDark"]     = SaveLitMat("Mat_GraniteDark", lit, Palette.GraniteDark, 0.2f),
                ["BoarHide"]        = SaveLitMat("Mat_BoarHide", lit, Palette.BoarHide, 0.18f),
                ["BoarHideDark"]    = SaveLitMat("Mat_BoarHideDark", lit, Palette.BoarHideDark, 0.18f),
                ["BoarSnout"]       = SaveLitMat("Mat_BoarSnout", lit, Palette.BoarSnout, 0.25f),
                ["BoarTusk"]        = SaveLitMat("Mat_BoarTusk", lit, Palette.BoarTusk, 0.35f),
                ["PeasantTunic"]    = SaveLitMat("Mat_PeasantTunic", lit, Palette.PeasantTunic, 0.12f),
                ["PeasantBelt"]     = SaveLitMat("Mat_PeasantBelt", lit, Palette.PeasantBelt, 0.2f),
                ["PeasantSkin"]     = SaveLitMat("Mat_PeasantSkin", lit, Palette.PeasantSkin, 0.2f),
                ["PeasantHair"]     = SaveLitMat("Mat_PeasantHair", lit, Palette.PeasantHair, 0.18f),
                ["PeasantBoots"]    = SaveLitMat("Mat_PeasantBoots", lit, Palette.PeasantBoots, 0.22f),
                ["TentCanvas"]      = SaveLitMat("Mat_TentCanvas", lit, Palette.TentCanvas, 0.1f),
                ["TentTrim"]        = SaveLitMat("Mat_TentTrim", lit, Palette.TentTrim, 0.15f),
                ["CampfireWood"]    = SaveLitMat("Mat_CampfireWood", lit, Palette.CampfireWood, 0.1f),
                ["CampfireEmber"]   = SaveLitMat("Mat_CampfireEmber", lit, Palette.CampfireEmber, 0.2f, Palette.CampfireEmber * 2.4f),
                ["CampfireFlame"]   = SaveLitMat("Mat_CampfireFlame", lit, Palette.CampfireFlame, 0.1f, Palette.CampfireFlame * 2.8f),
                ["AuraRing"]        = SaveLitMat("Mat_CampfireAura", lit, Palette.CampfireEmber, 0.2f, Palette.CampfireEmber * 1.1f),
                ["WorkTableWood"]   = SaveLitMat("Mat_WorkTableWood", lit, Palette.WorkTableWood, 0.18f),
                ["StoneToolHead"]   = SaveLitMat("Mat_StoneToolHead", lit, Palette.StoneToolHead, 0.35f),
                ["BoneClub"]        = SaveLitMat("Mat_BoneClub", lit, Palette.BoneClub, 0.3f),
                ["MeatProp"]        = SaveLitMat("Mat_MeatProp", lit, Palette.MeatRed, 0.25f),
                ["PickupOrb"]       = SaveLitMat("Mat_PickupOrb", lit, Palette.XpGold, 0.55f, Palette.XpGold * 0.9f),
                ["Particle"]        = SaveSimpleMat("Mat_HitParticle", particle, Palette.DamageWhite)
            };

            return dict;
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
            else
            {
                mat.shader = shader;
            }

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
            else
            {
                mat.shader = shader;
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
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
            else
            {
                mat.shader = sh;
            }

            mat.SetFloat("_SunSize", 0.04f);
            mat.SetFloat("_SunSizeConvergence", 6f);
            mat.SetFloat("_AtmosphereThickness", 0.85f);
            mat.SetColor("_SkyTint", Palette.SkyTop);
            mat.SetColor("_GroundColor", Palette.CampDirtRing);
            mat.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static VolumeProfile CreateVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet(out Tonemapping tone))
                tone = profile.Add<Tonemapping>(true);
            tone.active = true;
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            if (!profile.TryGet(out Bloom bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.1f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.32f;

            if (!profile.TryGet(out Vignette vig))
                vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.22f;

            if (!profile.TryGet(out ColorAdjustments ca))
                ca = profile.Add<ColorAdjustments>(true);
            ca.active = true;
            ca.saturation.overrideState = true;
            ca.saturation.value = 10f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 6f;

            EditorUtility.SetDirty(profile);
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

            var tss = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/Theme.tss");
            ps.themeStyleSheet = tss;
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int(1920, 1080);
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            ps.match = 0.5f;
            EditorUtility.SetDirty(ps);
            return ps;
        }

        private static GameObject BuildPickupPrefab(Dictionary<string, Material> mats)
        {
            var root = new GameObject("PickupOrb");
            var orb = MakePart(root.transform, "Mesh", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, Vector3.one * 0.36f, mats["PickupOrb"], keepCollider: false);
            orb.transform.localRotation = Quaternion.Euler(20f, 45f, 15f);
            root.AddComponent<PickupItem>();
            return SaveAsPrefab(root, $"{PrefabDir}/PickupOrb.prefab");
        }

        private static GameObject BuildBoarPrefab(Dictionary<string, Material> mats, GameObject pickupPrefab)
        {
            var root = new GameObject("Boar");
            var col = root.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.58f, 0f);
            col.radius = 0.78f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Plump barrel body
            MakePart(visual, "Body", PrimitiveType.Sphere, new Vector3(0f, 0.54f, 0f), Vector3.zero, new Vector3(0.76f, 0.62f, 1.06f), mats["BoarHide"]);
            // Dark dorsal bristles ridge
            MakePart(visual, "Mane", PrimitiveType.Cube, new Vector3(0f, 0.82f, 0.08f), new Vector3(6f, 0f, 0f), new Vector3(0.20f, 0.22f, 0.74f), mats["BoarHideDark"]);
            // Head
            MakePart(visual, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.58f, 0.54f), new Vector3(8f, 0f, 0f), new Vector3(0.52f, 0.46f, 0.48f), mats["BoarHide"]);
            // Snout
            MakePart(visual, "Snout", PrimitiveType.Cylinder, new Vector3(0f, 0.48f, 0.80f), new Vector3(90f, 0f, 0f), new Vector3(0.24f, 0.14f, 0.20f), mats["BoarSnout"]);
            // Exaggerated tusks
            MakePart(visual, "TuskL", PrimitiveType.Cube, new Vector3(-0.18f, 0.50f, 0.80f), new Vector3(-28f, -18f, 22f), new Vector3(0.06f, 0.24f, 0.06f), mats["BoarTusk"]);
            MakePart(visual, "TuskR", PrimitiveType.Cube, new Vector3(0.18f, 0.50f, 0.80f), new Vector3(-28f, 18f, -22f), new Vector3(0.06f, 0.24f, 0.06f), mats["BoarTusk"]);
            // Ears
            MakePart(visual, "EarL", PrimitiveType.Cube, new Vector3(-0.22f, 0.82f, 0.50f), new Vector3(12f, 0f, 26f), new Vector3(0.14f, 0.20f, 0.06f), mats["BoarHideDark"]);
            MakePart(visual, "EarR", PrimitiveType.Cube, new Vector3(0.22f, 0.82f, 0.50f), new Vector3(12f, 0f, -26f), new Vector3(0.14f, 0.20f, 0.06f), mats["BoarHideDark"]);
            // Eyes
            MakePart(visual, "EyeL", PrimitiveType.Sphere, new Vector3(-0.16f, 0.68f, 0.72f), Vector3.zero, Vector3.one * 0.07f, mats["BoarHideDark"]);
            MakePart(visual, "EyeR", PrimitiveType.Sphere, new Vector3(0.16f, 0.68f, 0.72f), Vector3.zero, Vector3.one * 0.07f, mats["BoarHideDark"]);
            // Curly stub tail
            MakePart(visual, "Tail", PrimitiveType.Capsule, new Vector3(0f, 0.62f, -0.54f), new Vector3(-45f, 0f, 0f), new Vector3(0.08f, 0.14f, 0.08f), mats["BoarHideDark"]);
            // Four tapered legs
            MakePart(visual, "LegFL", PrimitiveType.Capsule, new Vector3(-0.22f, 0.22f, 0.30f), new Vector3(4f, 0f, 3f), new Vector3(0.15f, 0.22f, 0.15f), mats["BoarHideDark"]);
            MakePart(visual, "LegFR", PrimitiveType.Capsule, new Vector3(0.22f, 0.22f, 0.30f), new Vector3(4f, 0f, -3f), new Vector3(0.15f, 0.22f, 0.15f), mats["BoarHideDark"]);
            MakePart(visual, "LegBL", PrimitiveType.Capsule, new Vector3(-0.22f, 0.22f, -0.30f), new Vector3(-4f, 0f, 3f), new Vector3(0.15f, 0.22f, 0.15f), mats["BoarHideDark"]);
            MakePart(visual, "LegBR", PrimitiveType.Capsule, new Vector3(0.22f, 0.22f, -0.30f), new Vector3(-4f, 0f, -3f), new Vector3(0.15f, 0.22f, 0.15f), mats["BoarHideDark"]);

            var boar = root.AddComponent<BoarEntity>();
            boar.ConfigureRuntime(TargetKind.Boar, 7, 10f, visual, pickupPrefab);

            return SaveAsPrefab(root, $"{PrefabDir}/Boar.prefab");
        }

        private static GameObject BuildTreePrefab(Dictionary<string, Material> mats, GameObject pickupPrefab)
        {
            var root = new GameObject("PineTree");
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 1.8f, 0f);
            col.radius = 0.72f;
            col.height = 3.8f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Tapered trunk
            MakePart(visual, "Trunk", PrimitiveType.Cylinder, new Vector3(0f, 1.0f, 0f), new Vector3(0f, 0f, 1.5f), new Vector3(0.48f, 1.05f, 0.48f), mats["TreeBark"]);
            // Three layered stylized foliage tiers
            MakePart(visual, "Foliage1", PrimitiveType.Sphere, new Vector3(0f, 2.25f, 0f), new Vector3(4f, 15f, 0f), new Vector3(2.25f, 1.25f, 2.15f), mats["PineFoliageDark"]);
            MakePart(visual, "Foliage2", PrimitiveType.Sphere, new Vector3(0.06f, 3.20f, -0.04f), new Vector3(-3f, 45f, 3f), new Vector3(1.75f, 1.15f, 1.75f), mats["PineFoliage"]);
            MakePart(visual, "Foliage3", PrimitiveType.Sphere, new Vector3(-0.04f, 4.05f, 0.04f), new Vector3(2f, 20f, -2f), new Vector3(1.10f, 1.05f, 1.10f), mats["PineFoliage"]);

            var node = root.AddComponent<ResourceNode>();
            node.ConfigureRuntime(TargetKind.Tree, 7, 16f, visual, pickupPrefab);

            return SaveAsPrefab(root, $"{PrefabDir}/PineTree.prefab");
        }

        private static GameObject BuildRockPrefab(Dictionary<string, Material> mats, GameObject pickupPrefab)
        {
            var root = new GameObject("GraniteRock");
            var col = root.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 0.65f, 0f);
            col.radius = 1.05f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            MakePart(visual, "BoulderMain", PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), new Vector3(12f, 24f, 8f), new Vector3(1.45f, 1.12f, 1.32f), mats["Granite"]);
            MakePart(visual, "BoulderSide", PrimitiveType.Cube, new Vector3(0.68f, 0.36f, 0.25f), new Vector3(-16f, 52f, 18f), new Vector3(0.82f, 0.72f, 0.88f), mats["GraniteDark"]);
            MakePart(visual, "BoulderBack", PrimitiveType.Cube, new Vector3(-0.55f, 0.34f, -0.35f), new Vector3(22f, -34f, -12f), new Vector3(0.76f, 0.66f, 0.72f), mats["GraniteDark"]);

            var node = root.AddComponent<ResourceNode>();
            node.ConfigureRuntime(TargetKind.Stone, 8, 18f, visual, pickupPrefab);

            return SaveAsPrefab(root, $"{PrefabDir}/GraniteRock.prefab");
        }

        private static GameObject SaveAsPrefab(GameObject tempObj, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(tempObj, path);
            Object.DestroyImmediate(tempObj);
            return prefab;
        }

        private static void SetupLightingAndEnvironment(Material skyboxMat, VolumeProfile volumeProfile)
        {
            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.SkyTop;
            RenderSettings.ambientEquatorColor = Palette.SkyHorizon;
            RenderSettings.ambientGroundColor = Palette.CampDirtRing;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Palette.FogTint;
            RenderSettings.fogDensity = 0.0055f;

            // Warm golden-hour key light
            var sunGo = new GameObject("SunKeyLight");
            sunGo.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = Palette.SunWarm;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            RenderSettings.sun = sun;

            // Global Post-Processing Volume
            var volGo = new GameObject("GlobalVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;
        }

        private static void BuildGroundAndClearing(Dictionary<string, Material> mats)
        {
            var envRoot = new GameObject("Environment").transform;

            // Large meadow floor (with box collider for CharacterController)
            var meadow = MakePart(envRoot, "MeadowGround", PrimitiveType.Cube, new Vector3(0f, -0.5f, 0f), Vector3.zero, new Vector3(220f, 1f, 220f), mats["Meadow"], keepCollider: true);
            meadow.isStatic = true;

            // Camp dirt clearing disc
            MakePart(envRoot, "CampDirtClearing", PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(22f, 0.02f, 22f), mats["CampDirt"]);
            MakePart(envRoot, "CampInnerHearthDirt", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), Vector3.zero, new Vector3(13f, 0.02f, 13f), mats["CampDirtRing"]);

            // Subtle meadow patches & perimeter decorative stones so the ground never looks sterile
            var rng = new System.Random(2026);
            for (int i = 0; i < 18; i++)
            {
                float angle = (i / 18f) * Mathf.PI * 2f;
                float r = 11.2f + (float)rng.NextDouble() * 0.8f;
                MakePart(envRoot, $"CampBorderStone_{i}", PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(angle) * r, 0.16f, Mathf.Sin(angle) * r),
                    new Vector3((float)rng.NextDouble() * 25f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 20f),
                    new Vector3(0.55f, 0.34f, 0.45f), mats["GraniteDark"]);
            }

            for (int i = 0; i < 40; i++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 14f + (float)rng.NextDouble() * 64f;
                float s = 3.5f + (float)rng.NextDouble() * 5.5f;
                MakePart(envRoot, $"MeadowPatch_{i}", PrimitiveType.Cylinder,
                    new Vector3(Mathf.Cos(angle) * r, 0.008f, Mathf.Sin(angle) * r),
                    Vector3.zero, new Vector3(s, 0.012f, s), mats["MeadowAccent"]);
            }
        }

        private static void BuildCampfire(Dictionary<string, Material> mats)
        {
            var root = new GameObject("StarterCampfire");
            root.transform.position = Vector3.zero;

            // Stone fire pit ring
            for (int i = 0; i < 10; i++)
            {
                float a = (i / 10f) * Mathf.PI * 2f;
                MakePart(root.transform, $"FireStone_{i}", PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a) * 0.92f, 0.18f, Mathf.Sin(a) * 0.92f),
                    new Vector3(10f, a * Mathf.Rad2Deg, 8f),
                    new Vector3(0.42f, 0.32f, 0.36f), mats["GraniteDark"]);
            }

            // Crossed logs
            MakePart(root.transform, "LogA", PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(72f, 20f, 0f), new Vector3(0.18f, 0.68f, 0.18f), mats["CampfireWood"]);
            MakePart(root.transform, "LogB", PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(72f, 140f, 0f), new Vector3(0.18f, 0.68f, 0.18f), mats["CampfireWood"]);
            MakePart(root.transform, "LogC", PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(72f, 260f, 0f), new Vector3(0.18f, 0.68f, 0.18f), mats["CampfireWood"]);

            // Glowing ember coal core & flame
            MakePart(root.transform, "Embers", PrimitiveType.Sphere, new Vector3(0f, 0.16f, 0f), Vector3.zero, new Vector3(0.85f, 0.25f, 0.85f), mats["CampfireEmber"]);
            var flame = MakePart(root.transform, "Flame", PrimitiveType.Sphere, new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(0.42f, 0.68f, 0.42f), mats["CampfireFlame"]);

            // Warm point light
            var lightGo = new GameObject("CampfireLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Palette.CampfireEmber;
            pt.intensity = 3.8f;
            pt.range = 16f;
            pt.shadows = LightShadows.None;

            // Subtle glowing ground aura ring showing restoration zone
            var aura = MakePart(root.transform, "SanctuaryAura", PrimitiveType.Cylinder, new Vector3(0f, 0.025f, 0f), Vector3.zero, new Vector3(12.4f, 0.015f, 12.4f), mats["CampDirtRing"]);

            // Hidden Roasting Spit upgrade prop (unlocked at Tent)
            var spitRoot = new GameObject("RoastingSpitVisual");
            spitRoot.transform.SetParent(root.transform, false);
            MakePart(spitRoot.transform, "PostL", PrimitiveType.Cylinder, new Vector3(-1.15f, 0.72f, 0f), new Vector3(0f, 0f, -8f), new Vector3(0.12f, 0.75f, 0.12f), mats["TreeBark"]);
            MakePart(spitRoot.transform, "PostR", PrimitiveType.Cylinder, new Vector3(1.15f, 0.72f, 0f), new Vector3(0f, 0f, 8f), new Vector3(0.12f, 0.75f, 0.12f), mats["TreeBark"]);
            MakePart(spitRoot.transform, "Crossbar", PrimitiveType.Cylinder, new Vector3(0f, 1.25f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.08f, 1.28f, 0.08f), mats["WorkTableWood"]);
            MakePart(spitRoot.transform, "RoastBoar", PrimitiveType.Sphere, new Vector3(0f, 1.25f, 0f), Vector3.zero, new Vector3(0.85f, 0.45f, 0.48f), mats["MeatProp"]);
            spitRoot.SetActive(false);

            var sanctuary = root.AddComponent<CampfireSanctuary>();
            sanctuary.fireLight = pt;
            sanctuary.flameVisual = flame.transform;
            sanctuary.auraRing = aura.transform;
            sanctuary.roastingSpitVisual = spitRoot;
        }

        private static void BuildTent(Dictionary<string, Material> mats)
        {
            var root = new GameObject("StarterTent");
            root.transform.position = new Vector3(-4.6f, 0f, 3.8f);
            root.transform.rotation = Quaternion.Euler(0f, 132f, 0f);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.15f, 0f);
            col.size = new Vector3(3.1f, 2.3f, 3.6f);

            // Stylized A-frame canvas tent (peaked ^ shape)
            MakePart(root.transform, "RoofL", PrimitiveType.Cube, new Vector3(-0.74f, 1.15f, 0f), new Vector3(0f, 0f, -34f), new Vector3(0.16f, 2.65f, 3.5f), mats["TentCanvas"]);
            MakePart(root.transform, "RoofR", PrimitiveType.Cube, new Vector3(0.74f, 1.15f, 0f), new Vector3(0f, 0f, 34f), new Vector3(0.16f, 2.65f, 3.5f), mats["TentCanvas"]);
            MakePart(root.transform, "BackWall", PrimitiveType.Cube, new Vector3(0f, 0.62f, -1.66f), Vector3.zero, new Vector3(1.62f, 1.18f, 0.14f), mats["TentCanvas"]);
            MakePart(root.transform, "RidgePole", PrimitiveType.Cylinder, new Vector3(0f, 2.24f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.14f, 1.92f, 0.14f), mats["TreeBark"]);
            MakePart(root.transform, "BannerTrim", PrimitiveType.Cube, new Vector3(0f, 2.15f, 1.72f), Vector3.zero, new Vector3(0.62f, 0.36f, 0.12f), mats["TentTrim"]);
            MakePart(root.transform, "Bedroll", PrimitiveType.Capsule, new Vector3(-0.35f, 0.24f, -0.2f), new Vector3(90f, 0f, 0f), new Vector3(0.55f, 0.85f, 0.32f), mats["TentTrim"]);
            MakePart(root.transform, "TentPostFront", PrimitiveType.Cylinder, new Vector3(0f, 1.15f, 1.78f), Vector3.zero, new Vector3(0.12f, 1.15f, 0.12f), mats["TreeBark"]);

            root.AddComponent<CampTent>();
        }

        private static void BuildWorkTableAndProps(Dictionary<string, Material> mats)
        {
            var root = new GameObject("WorkTableStation");
            root.transform.position = new Vector3(4.6f, 0f, 3.4f);
            root.transform.rotation = Quaternion.Euler(0f, -135f, 0f);

            // Subtle build-site marker visible before the player unlocks the Work Table
            var marker = new GameObject("BuildSiteMarker");
            marker.transform.SetParent(root.transform, false);
            MakePart(marker.transform, "StakeFL", PrimitiveType.Cylinder, new Vector3(-1.0f, 0.25f, 0.6f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeFR", PrimitiveType.Cylinder, new Vector3(1.0f, 0.25f, 0.6f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBL", PrimitiveType.Cylinder, new Vector3(-1.0f, 0.25f, -0.6f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);
            MakePart(marker.transform, "StakeBR", PrimitiveType.Cylinder, new Vector3(1.0f, 0.25f, -0.6f), Vector3.zero, new Vector3(0.09f, 0.28f, 0.09f), mats["TreeBark"]);

            // Actual Work Table visual (pops in when built!)
            var table = new GameObject("WorkTableVisual");
            table.transform.SetParent(root.transform, false);
            MakePart(table.transform, "TableTop", PrimitiveType.Cube, new Vector3(0f, 0.96f, 0f), Vector3.zero, new Vector3(2.25f, 0.18f, 1.25f), mats["WorkTableWood"], keepCollider: true);
            MakePart(table.transform, "LegFL", PrimitiveType.Cube, new Vector3(-0.92f, 0.48f, 0.46f), Vector3.zero, new Vector3(0.18f, 0.96f, 0.18f), mats["TreeBark"]);
            MakePart(table.transform, "LegFR", PrimitiveType.Cube, new Vector3(0.92f, 0.48f, 0.46f), Vector3.zero, new Vector3(0.18f, 0.96f, 0.18f), mats["TreeBark"]);
            MakePart(table.transform, "LegBL", PrimitiveType.Cube, new Vector3(-0.92f, 0.48f, -0.46f), Vector3.zero, new Vector3(0.18f, 0.96f, 0.18f), mats["TreeBark"]);
            MakePart(table.transform, "LegBR", PrimitiveType.Cube, new Vector3(0.92f, 0.48f, -0.46f), Vector3.zero, new Vector3(0.18f, 0.96f, 0.18f), mats["TreeBark"]);
            MakePart(table.transform, "LowerShelf", PrimitiveType.Cube, new Vector3(0f, 0.34f, 0f), Vector3.zero, new Vector3(1.9f, 0.10f, 0.95f), mats["WorkTableWood"]);
            // Stone anvil & mallet props on top
            MakePart(table.transform, "StoneAnvil", PrimitiveType.Cube, new Vector3(-0.48f, 1.22f, 0f), new Vector3(0f, 12f, 0f), new Vector3(0.58f, 0.34f, 0.42f), mats["StoneToolHead"]);
            MakePart(table.transform, "MalletHandle", PrimitiveType.Cylinder, new Vector3(0.45f, 1.10f, 0.15f), new Vector3(0f, 35f, 90f), new Vector3(0.07f, 0.34f, 0.07f), mats["TreeBark"]);
            MakePart(table.transform, "MalletHead", PrimitiveType.Cube, new Vector3(0.68f, 1.12f, 0.32f), new Vector3(0f, 35f, 0f), new Vector3(0.24f, 0.22f, 0.32f), mats["Granite"]);
            table.SetActive(false);

            // Extra Camp Props (Boar Feeding Trough & Supply Crates)
            var lureProp = new GameObject("BoarFeedingTrough");
            lureProp.transform.position = new Vector3(0.4f, 0f, 8.8f);
            MakePart(lureProp.transform, "TroughBase", PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), Vector3.zero, new Vector3(2.2f, 0.55f, 0.9f), mats["WorkTableWood"], keepCollider: true);
            MakePart(lureProp.transform, "TroughFeed", PrimitiveType.Cube, new Vector3(0f, 0.64f, 0f), Vector3.zero, new Vector3(1.9f, 0.16f, 0.65f), mats["PickupOrb"]);
            lureProp.SetActive(false);

            var cratesProp = new GameObject("CampSupplyCrates");
            cratesProp.transform.position = new Vector3(-6.2f, 0f, -1.5f);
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

        private static GameObject BuildPlayer(Dictionary<string, Material> mats)
        {
            var root = new GameObject("Player");
            root.tag = "Player";
            root.transform.position = new Vector3(0f, 0.05f, -4.4f);

            var cc = root.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.height = 1.85f;
            cc.radius = 0.42f;

            // Body hierarchy for procedural animation
            var bodyRoot = new GameObject("BodyRoot").transform;
            bodyRoot.SetParent(root.transform, false);

            // Peasant tunic torso + loincloth/belt
            MakePart(bodyRoot, "Torso", PrimitiveType.Capsule, new Vector3(0f, 1.02f, 0f), Vector3.zero, new Vector3(0.56f, 0.46f, 0.36f), mats["PeasantTunic"]);
            MakePart(bodyRoot, "Belt", PrimitiveType.Cylinder, new Vector3(0f, 0.76f, 0f), Vector3.zero, new Vector3(0.57f, 0.09f, 0.38f), mats["PeasantBelt"]);
            MakePart(bodyRoot, "LoinclothFront", PrimitiveType.Cube, new Vector3(0f, 0.56f, 0.15f), new Vector3(-6f, 0f, 0f), new Vector3(0.34f, 0.32f, 0.08f), mats["PeasantTunic"]);

            // Head + hair + eyes
            var head = new GameObject("Head").transform;
            head.SetParent(bodyRoot, false);
            head.localPosition = new Vector3(0f, 1.56f, 0f);
            MakePart(head, "Skull", PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.42f, 0.44f, 0.42f), mats["PeasantSkin"]);
            MakePart(head, "HairCap", PrimitiveType.Sphere, new Vector3(0f, 0.09f, -0.04f), Vector3.zero, new Vector3(0.44f, 0.34f, 0.44f), mats["PeasantHair"]);
            MakePart(head, "EyeL", PrimitiveType.Sphere, new Vector3(-0.09f, 0.03f, 0.18f), Vector3.zero, Vector3.one * 0.055f, mats["BoarHideDark"]);
            MakePart(head, "EyeR", PrimitiveType.Sphere, new Vector3(0.09f, 0.03f, 0.18f), Vector3.zero, Vector3.one * 0.055f, mats["BoarHideDark"]);

            // Left arm
            var leftArm = new GameObject("LeftArm").transform;
            leftArm.SetParent(bodyRoot, false);
            leftArm.localPosition = new Vector3(-0.37f, 1.24f, 0f);
            MakePart(leftArm, "UpperArm", PrimitiveType.Capsule, new Vector3(0f, -0.26f, 0f), Vector3.zero, new Vector3(0.18f, 0.28f, 0.18f), mats["PeasantSkin"]);
            MakePart(leftArm, "Fist", PrimitiveType.Sphere, new Vector3(0f, -0.52f, 0.02f), Vector3.zero, Vector3.one * 0.16f, mats["PeasantSkin"]);

            // Right arm + hand socket for crafted gear
            var rightArm = new GameObject("RightArm").transform;
            rightArm.SetParent(bodyRoot, false);
            rightArm.localPosition = new Vector3(0.37f, 1.24f, 0f);
            MakePart(rightArm, "UpperArm", PrimitiveType.Capsule, new Vector3(0f, -0.26f, 0f), Vector3.zero, new Vector3(0.18f, 0.28f, 0.18f), mats["PeasantSkin"]);
            MakePart(rightArm, "Fist", PrimitiveType.Sphere, new Vector3(0f, -0.52f, 0.02f), Vector3.zero, Vector3.one * 0.16f, mats["PeasantSkin"]);

            var handSocket = new GameObject("RightHandSocket").transform;
            handSocket.SetParent(rightArm, false);
            handSocket.localPosition = new Vector3(0f, -0.54f, 0.08f);
            handSocket.localRotation = Quaternion.Euler(80f, 0f, 0f);

            // Crafted Tool Visual 1: Stone Axe
            var axe = new GameObject("StoneAxeVisual");
            axe.transform.SetParent(handSocket, false);
            MakePart(axe.transform, "Handle", PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(0.06f, 0.42f, 0.06f), mats["TreeBark"]);
            MakePart(axe.transform, "Blade", PrimitiveType.Cube, new Vector3(0f, 0.60f, 0.12f), new Vector3(0f, 0f, 0f), new Vector3(0.08f, 0.28f, 0.34f), mats["StoneToolHead"]);
            axe.SetActive(false);

            // Crafted Tool Visual 2: Stone Pickaxe
            var pick = new GameObject("StonePickaxeVisual");
            pick.transform.SetParent(handSocket, false);
            MakePart(pick.transform, "Handle", PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), Vector3.zero, new Vector3(0.06f, 0.44f, 0.06f), mats["TreeBark"]);
            MakePart(pick.transform, "PickHead", PrimitiveType.Cube, new Vector3(0f, 0.64f, 0f), new Vector3(12f, 0f, 0f), new Vector3(0.09f, 0.11f, 0.56f), mats["StoneToolHead"]);
            pick.SetActive(false);

            // Crafted Tool Visual 3: Boar-Bone Club
            var club = new GameObject("BoarBoneClubVisual");
            club.transform.SetParent(handSocket, false);
            MakePart(club.transform, "Shaft", PrimitiveType.Capsule, new Vector3(0f, 0.36f, 0f), Vector3.zero, new Vector3(0.12f, 0.45f, 0.12f), mats["BoneClub"]);
            MakePart(club.transform, "SpikeA", PrimitiveType.Cube, new Vector3(0f, 0.64f, 0.10f), new Vector3(30f, 0f, 0f), new Vector3(0.07f, 0.16f, 0.07f), mats["BoarTusk"]);
            MakePart(club.transform, "SpikeB", PrimitiveType.Cube, new Vector3(0.09f, 0.58f, -0.05f), new Vector3(-20f, 0f, -35f), new Vector3(0.07f, 0.15f, 0.07f), mats["BoarTusk"]);
            club.SetActive(false);

            // Legs + boots
            var leftLeg = new GameObject("LeftLeg").transform;
            leftLeg.SetParent(bodyRoot, false);
            leftLeg.localPosition = new Vector3(-0.16f, 0.58f, 0f);
            MakePart(leftLeg, "Leg", PrimitiveType.Capsule, new Vector3(0f, -0.26f, 0f), Vector3.zero, new Vector3(0.19f, 0.28f, 0.19f), mats["PeasantSkin"]);
            MakePart(leftLeg, "Boot", PrimitiveType.Cube, new Vector3(0f, -0.50f, 0.04f), Vector3.zero, new Vector3(0.20f, 0.16f, 0.28f), mats["PeasantBoots"]);

            var rightLeg = new GameObject("RightLeg").transform;
            rightLeg.SetParent(bodyRoot, false);
            rightLeg.localPosition = new Vector3(0.16f, 0.58f, 0f);
            MakePart(rightLeg, "Leg", PrimitiveType.Capsule, new Vector3(0f, -0.26f, 0f), Vector3.zero, new Vector3(0.19f, 0.28f, 0.19f), mats["PeasantSkin"]);
            MakePart(rightLeg, "Boot", PrimitiveType.Cube, new Vector3(0f, -0.50f, 0.04f), Vector3.zero, new Vector3(0.20f, 0.16f, 0.28f), mats["PeasantBoots"]);

            // Camera pivot target at shoulder height
            var camTarget = new GameObject("CameraTarget").transform;
            camTarget.SetParent(root.transform, false);
            camTarget.localPosition = new Vector3(0f, 1.55f, 0f);

            var anim = root.AddComponent<PlayerProceduralAnim>();
            anim.bodyRoot = bodyRoot;
            anim.head = head;
            anim.leftArm = leftArm;
            anim.rightArm = rightArm;
            anim.leftLeg = leftLeg;
            anim.rightLeg = rightLeg;
            anim.rightHandSocket = handSocket;
            anim.stoneAxeVisual = axe;
            anim.stonePickaxeVisual = pick;
            anim.boneClubVisual = club;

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
            // Main Camera with URP post-processing + CinemachineBrain
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = player.transform.position + new Vector3(0f, 3.8f, -6.5f);
            camGo.transform.LookAt(player.transform.position + Vector3.up * 1.4f);

            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 240f;

            var urpData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = true;

            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();

            // Cinemachine 3.x Orbital Third-Person Follow Camera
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
            GameObject treePrefab,
            GameObject rockPrefab,
            GameObject pickupPrefab,
            Material particleMat)
        {
            var mgr = new GameObject("GameManagers");
            mgr.AddComponent<GameState>();

            var spawner = mgr.AddComponent<WorldSpawner>();
            spawner.boarPrefab = boarPrefab;
            spawner.treePrefab = treePrefab;
            spawner.rockPrefab = rockPrefab;
            spawner.pickupPrefab = pickupPrefab;

            var impulseSrc = mgr.AddComponent<CinemachineImpulseSource>();
            var juice = mgr.AddComponent<JuiceManager>();
            var juiceSo = new SerializedObject(juice);
            juiceSo.FindProperty("impulseSource").objectReferenceValue = impulseSrc;
            juiceSo.FindProperty("particleMaterial").objectReferenceValue = particleMat;
            juiceSo.ApplyModifiedPropertiesWithoutUndo();

            mgr.AddComponent<ProceduralAudio>();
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

            var so = new SerializedObject(pr);
            so.FindProperty("m_PanelSettings").objectReferenceValue = panelSettings;
            so.FindProperty("sourceAsset").objectReferenceValue = uxml;
            so.FindProperty("m_SortingOrder").intValue = sortingOrder;
            so.ApplyModifiedPropertiesWithoutUndo();

            go.AddComponent<TController>();
        }

        private static GameObject MakePart(
            Transform parent,
            string name,
            PrimitiveType primitive,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material material,
            bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;

            var rend = go.GetComponent<Renderer>();
            if (rend != null && material != null)
                rend.sharedMaterial = material;

            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }

            return go;
        }

        private static void SetBuildSettingsScene(string path)
        {
            var list = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(path, true)
            };
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
