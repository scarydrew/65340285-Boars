using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Incremental.Editor
{
    /// <summary>
    /// Renders a genuine 3D in-engine 512x512 Windows App Icon directly from the real Wild_Boar.prefab
    /// styled as the Tier 5 Colossal Warboar (crimson-gold glowing eyes & gilded tusks) framed in a
    /// bold dark-gold emblem badge, and assigns it to Standalone Windows PlayerSettings!
    /// 100% real Unity engine render — zero AI art.
    /// </summary>
    public static class AppIconGenerator
    {
        private const string BoarPrefabPath   = "Assets/Wild Boar/Prefabs/URP/Mobile/Wild_Boar.prefab";
        private const string T5AlbedoPath     = "Assets/Resources/BoarTiers/Boar_T5_Albedo.png";
        private const string T5EmissionPath   = "Assets/Resources/BoarTiers/Boar_T5_Emission.png";
        private const string OutputIconPath   = "Assets/Art/Icons/AppIcon_512.png";

        [MenuItem("Incremental/Generate & Assign Windows App Icon")]
        public static void GenerateAndAssignAppIcon()
        {
            const int size = 512;
            string absOut = Path.GetFullPath(OutputIconPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absOut));

            // Render in an isolated Unity PreviewScene so open scenes are untouched
            Scene tempScene = EditorSceneManager.NewPreviewScene();
            GameObject boarInst = null;
            GameObject camGo = null;
            GameObject keyLightGo = null;
            GameObject rimLightGo = null;
            Material customMat = null;
            RenderTexture rt = null;

            try
            {
                var boarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BoarPrefabPath);
                if (boarPrefab == null)
                    throw new FileNotFoundException("Wild_Boar.prefab not found at " + BoarPrefabPath);

                boarInst = (GameObject)PrefabUtility.InstantiatePrefab(boarPrefab);
                SceneManager.MoveGameObjectToScene(boarInst, tempScene);
                boarInst.transform.position = Vector3.zero;
                // Heroic 3/4 front portrait filling the badge cleanly even at small taskbar sizes!
                boarInst.transform.rotation = Quaternion.Euler(5f, 152f, 0f);
                boarInst.transform.localScale = Vector3.one * 1.25f;

                var alb = AssetDatabase.LoadAssetAtPath<Texture2D>(T5AlbedoPath);
                var em  = AssetDatabase.LoadAssetAtPath<Texture2D>(T5EmissionPath);
                var rends = boarInst.GetComponentsInChildren<Renderer>(true);
                foreach (var r in rends)
                {
                    if (r.sharedMaterial == null) continue;
                    if (customMat == null)
                    {
                        customMat = new Material(r.sharedMaterial);
                        if (alb != null)
                        {
                            customMat.mainTexture = alb;
                            if (customMat.HasProperty("_BaseMap")) customMat.SetTexture("_BaseMap", alb);
                        }
                        if (customMat.HasProperty("_BaseColor")) customMat.SetColor("_BaseColor", Color.white);
                        if (customMat.HasProperty("_Color")) customMat.SetColor("_Color", Color.white);
                        if (customMat.HasProperty("_Smoothness")) customMat.SetFloat("_Smoothness", 0.62f);
                        if (em != null)
                        {
                            customMat.EnableKeyword("_EMISSION");
                            if (customMat.HasProperty("_EmissionMap")) customMat.SetTexture("_EmissionMap", em);
                            if (customMat.HasProperty("_EmissionColor")) customMat.SetColor("_EmissionColor", new Color(2.2f, 2.0f, 1.8f, 1f));
                        }
                    }
                    r.sharedMaterial = customMat;
                }

                // Compute exact tight bounds of the boar head & front chest for a bold icon silhouette!
                Bounds bounds = new Bounds(Vector3.zero, Vector3.one);
                bool hasBounds = false;
                foreach (var r in rends)
                {
                    if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                    else bounds.Encapsulate(r.bounds);
                }

                // Warm heroic key light + dramatic golden rim light
                keyLightGo = new GameObject("IconKeyLight");
                SceneManager.MoveGameObjectToScene(keyLightGo, tempScene);
                var keyLight = keyLightGo.AddComponent<Light>();
                keyLight.type = LightType.Directional;
                keyLight.color = new Color(1.00f, 0.90f, 0.74f);
                keyLight.intensity = 2.6f;
                keyLightGo.transform.rotation = Quaternion.Euler(26f, -34f, 0f);

                rimLightGo = new GameObject("IconRimLight");
                SceneManager.MoveGameObjectToScene(rimLightGo, tempScene);
                var rimLight = rimLightGo.AddComponent<Light>();
                rimLight.type = LightType.Directional;
                rimLight.color = new Color(1.00f, 0.54f, 0.16f);
                rimLight.intensity = 2.2f;
                rimLightGo.transform.rotation = Quaternion.Euler(14f, 145f, 0f);

                camGo = new GameObject("IconCamera");
                SceneManager.MoveGameObjectToScene(camGo, tempScene);
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
                cam.fieldOfView = 30f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 30f;
                cam.scene = tempScene;

                // Center & zoom tightly on the boar's fierce glowing-eyed head, tusks & gilded shoulders
                Vector3 focus = bounds.center + new Vector3(bounds.extents.x * 0.14f, bounds.extents.y * 0.04f, -bounds.extents.z * 0.12f);
                float dist = Mathf.Max(bounds.size.x, bounds.size.y) * 1.02f;
                cam.transform.position = focus + new Vector3(0f, 0.06f, -dist);
                cam.transform.LookAt(focus);

                rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
                rt.antiAliasing = 4;
                cam.targetTexture = rt;
                cam.Render();

                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;

                // Composite onto a rich rounded-square ember-obsidian heraldic badge with crisp gold bevel border!
                Color32[] pixels = tex.GetPixels32();
                for (int y = 0; y < size; y++)
                {
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float nx = (x / (float)(size - 1)) * 2f - 1f;
                        // Rounded square SDF (radius 0.24)
                        float qx = Mathf.Max(Mathf.Abs(nx) - 0.72f, 0f);
                        float qy = Mathf.Max(Mathf.Abs(ny) - 0.72f, 0f);
                        float sdf = Mathf.Sqrt(qx * qx + qy * qy) - 0.24f;

                        int idx = y * size + x;
                        if (sdf > 0.012f)
                        {
                            pixels[idx] = new Color32(0, 0, 0, 0);
                            continue;
                        }

                        float edgeAlpha = Mathf.Clamp01(1f - Mathf.InverseLerp(-0.008f, 0.012f, sdf));

                        // Rich radial obsidian-to-ember studio backdrop
                        float rad = Mathf.Sqrt(nx * nx + ny * ny);
                        float glow = Mathf.Clamp01(1f - rad * 0.85f);
                        Color bg = Color.Lerp(new Color(0.08f, 0.04f, 0.04f, 1f), new Color(0.46f, 0.14f, 0.05f, 1f), glow * glow);

                        // Blend rendered 3D boar over backdrop
                        Color src = pixels[idx];
                        Color composed = Color.Lerp(bg, new Color(src.r, src.g, src.b, 1f), src.a);

                        // Crisp metallic gold heraldic frame border
                        if (sdf > -0.055f && sdf <= 0.012f)
                        {
                            float borderMix = 1f - Mathf.Clamp01(Mathf.Abs(sdf + 0.022f) / 0.032f);
                            float shine = 0.75f + 0.25f * Mathf.Clamp01((nx * 0.5f + ny * 0.7f) + 0.5f);
                            Color gold = new Color(0.98f * shine, 0.76f * shine, 0.24f * shine, 1f);
                            composed = Color.Lerp(composed, gold, borderMix * 0.96f);
                        }

                        composed.a = edgeAlpha;
                        pixels[idx] = composed;
                    }
                }

                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(absOut, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                if (rt != null) rt.Release();
                if (customMat != null) Object.DestroyImmediate(customMat);
                EditorSceneManager.ClosePreviewScene(tempScene);
            }

            AssetDatabase.ImportAsset(OutputIconPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(OutputIconPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }

            var iconAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(OutputIconPath);
            if (iconAsset != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconAsset }, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new[] { iconAsset }, IconKind.Any);
                PlayerSettings.bundleVersion = "0.7.5";
                AssetDatabase.SaveAssets();
                Debug.Log($"[AppIconGenerator] Generated & assigned custom Windows App Icon: {OutputIconPath}");
            }
        }
    }
}
