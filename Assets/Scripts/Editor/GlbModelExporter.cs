using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Incremental.Editor
{
    /// <summary>
    /// Exports Unity skinned Prefabs & MainCamp's live Hero (including ALL 14 in-game Weapons/Tools
    /// mounted in RightHandSocket, ALL 5 Backpacks, ALL 3 Helmets, and all 18 Hero sub-meshes!)
    /// directly to self-contained glTF 2.0 binary (.glb) files with quaternion-continuous 30 FPS animations.
    /// </summary>
    public static class GlbModelExporter
    {
        [MenuItem("Incremental/Export Wild Boar GLB for Model Studio")]
        public static void ExportWildBoarGlb()
        {
            string prefabPath = "Assets/Wild Boar/Prefabs/URP/Mobile/Wild_Boar.prefab";
            string texPath = "Assets/Wild Boar/Animals/Wild_Boar/Textures/Mobile_Albedo.png";
            string animDir = "Assets/Wild Boar/Animals/Wild_Boar/Animations";
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Tools", "TuningStudio", "models", "Wild_Boar.glb"));

            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) { Debug.LogError($"[GlbModelExporter] Missing: {prefabPath}"); return; }

            var namedClips = new List<(string Name, AnimationClip Clip)>();
            foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { animDir }))
            {
                var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid));
                if (c != null && !c.name.StartsWith("__preview__"))
                    namedClips.Add((c.name, c));
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            inst.transform.localScale = Vector3.one;

            try
            {
                var texOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["*"] = Path.GetFullPath(Path.Combine(Application.dataPath, "..", texPath))
                };
                ExportHierarchyToGlb(inst, inst, namedClips, texOverrides, outPath, maxTexSize: 1024, fixHeroRightIndex: false);
                Debug.Log($"[GlbModelExporter] Exported {outPath} ({new FileInfo(outPath).Length} bytes, {namedClips.Count} clips)");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inst);
            }
        }

        [MenuItem("Incremental/Export Hero Warrior GLB for Model Studio")]
        public static void ExportHeroWarriorGlb()
        {
            const string scenePath = "Assets/Scenes/MainCamp.unity";
            const string animRoot = "Assets/PaidAssets/StylizedWarrior_02/Animations";
            const string texRoot = "Assets/PaidAssets/StylizedWarrior_02/Textures";
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Tools", "TuningStudio", "models", "Hero_Warrior.glb"));

            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var player = GameObject.Find("Player");
            if (player == null) { Debug.LogError("[GlbModelExporter] Could not find Player in MainCamp.unity"); return; }

            var anim = player.GetComponentInChildren<Animator>(true);
            if (anim == null) { Debug.LogError("[GlbModelExporter] Could not find Hero Animator under Player"); return; }

            // Clone ONLY the Hero visual root (SK_Warrior_02 + RightHandSocket w/ 14 weapons + BackpackMountRoot + HeadArmorRoot)
            GameObject clone = UnityEngine.Object.Instantiate(anim.gameObject);
            clone.name = "Hero_Warrior";
            clone.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            // Keep exact 0.94f in-game scale from SceneBuilder!

            var clipSpecs = new (string Label, string File)[]
            {
                ("Idle",          "AS_idle.fbx"),
                ("Walk",          "AS_walk.fbx"),
                ("Run",           "AS_run.fbx"),
                ("Sprint",        "AS_run_weapon.fbx"),
                ("Jump",          "AS_jump_loop.fbx"),
                ("Attack 1",      "AS_attack_01.fbx"),
                ("Attack 2",      "AS_attack_02.fbx"),
                ("Attack 3",      "AS_attack_03.fbx"),
                ("Idle (Weapon)", "AS_idle_weapon.fbx"),
                ("Walk (Weapon)", "AS_walk_weapon.fbx"),
                ("Thor Mode",     "AS_thormode.fbx"),
            };

            var namedClips = new List<(string Name, AnimationClip Clip)>();
            foreach (var spec in clipSpecs)
            {
                string p = $"{animRoot}/{spec.File}";
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(p))
                {
                    if (obj is AnimationClip c && !c.name.StartsWith("__preview__"))
                    {
                        namedClips.Add((spec.Label, c));
                        break;
                    }
                }
            }

            try
            {
                string bodyTex   = Path.GetFullPath(Path.Combine(Application.dataPath, "..", texRoot, "T_Warrior_02_Body_BaseColor.png"));
                string clothTex  = Path.GetFullPath(Path.Combine(Application.dataPath, "..", texRoot, "T_Warrior_02_Cloth_BaseColor.png"));
                string hammerTex = Path.GetFullPath(Path.Combine(Application.dataPath, "..", texRoot, "T_Warrior_02_hammer_BaseColor.png"));

                var texOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["SK_body"]      = bodyTex,
                    ["SK_eyes"]      = bodyTex,
                    ["SK_glass"]     = bodyTex,
                    ["SK_brows"]     = bodyTex,
                    ["SK_hair"]      = bodyTex,
                    ["SK_beard"]     = bodyTex,
                    ["SK_moustache"] = bodyTex,
                    ["SK_teeth"]     = bodyTex,
                    ["SK_tongue"]    = bodyTex,
                    ["SK_hammer"]    = hammerTex,
                    ["SK_pants"]     = clothTex,
                    ["SK_fur"]       = clothTex,
                    ["SK_gloves"]    = clothTex,
                    ["SK_boots"]     = clothTex,
                    ["SK_belt"]      = clothTex,
                    ["SK_buckle"]    = clothTex,
                    ["SK_belt_planes"] = clothTex,
                    ["SK_suspenders"]  = clothTex,
                };

                ExportHierarchyToGlb(clone, clone, namedClips, texOverrides, outPath, maxTexSize: 1024, fixHeroRightIndex: true);
                Debug.Log($"[GlbModelExporter] Exported Hero+Equipment {outPath} ({new FileInfo(outPath).Length} bytes, {namedClips.Count} clips)");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clone);
            }
        }

        private static byte[] EncodeTextureJpg(Texture srcTex, int maxSize)
        {
            if (srcTex == null) return null;
            int w = Mathf.Min(srcTex.width, maxSize);
            int h = Mathf.Min(srcTex.height, maxSize);
            if (srcTex.width > maxSize || srcTex.height > maxSize)
            {
                if (srcTex.width >= srcTex.height)
                {
                    w = maxSize;
                    h = Mathf.Max(32, Mathf.RoundToInt(maxSize * (srcTex.height / (float)srcTex.width)));
                }
                else
                {
                    h = maxSize;
                    w = Mathf.Max(32, Mathf.RoundToInt(maxSize * (srcTex.width / (float)srcTex.height)));
                }
            }

            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(srcTex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var readable = new Texture2D(w, h, TextureFormat.RGB24, false);
            readable.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            readable.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            byte[] jpg = readable.EncodeToJPG(84);
            UnityEngine.Object.DestroyImmediate(readable);
            return jpg;
        }

        private static byte[] LoadFileJpg(string filePath, int maxSize)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return null;
            byte[] raw = File.ReadAllBytes(filePath);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(raw))
            {
                UnityEngine.Object.DestroyImmediate(tex);
                return null;
            }
            try
            {
                return EncodeTextureJpg(tex, maxSize);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static void ExportHierarchyToGlb(
            GameObject root,
            GameObject animTarget,
            List<(string Name, AnimationClip Clip)> namedClips,
            Dictionary<string, string> texOverrides,
            string outPath,
            int maxTexSize,
            bool fixHeroRightIndex)
        {
            var allTransforms = new List<Transform>();
            var tToIdx = new Dictionary<Transform, int>();

            void Collect(Transform t)
            {
                tToIdx[t] = allTransforms.Count;
                allTransforms.Add(t);
                for (int i = 0; i < t.childCount; i++)
                    Collect(t.GetChild(i));
            }
            Collect(root.transform);

            int nodeCount = allTransforms.Count;
            var restPos = new Vector3[nodeCount];
            var restRot = new Quaternion[nodeCount];
            var restScl = new Vector3[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                restPos[i] = allTransforms[i].localPosition;
                restRot[i] = allTransforms[i].localRotation;
                restScl[i] = allTransforms[i].localScale;
            }

            // Locate matching Left/Right index finger bones for clean finger-curl fix on StylizedWarrior_02
            int idxIndex01L = -1, idxIndex02L = -1, idxIndex01R = -1, idxIndex02R = -1;
            if (fixHeroRightIndex)
            {
                for (int i = 0; i < nodeCount; i++)
                {
                    string n = allTransforms[i].name;
                    if (n == "index_01_l") idxIndex01L = i;
                    else if (n == "index_02_l") idxIndex02L = i;
                    else if (n == "index_01_r") idxIndex01R = i;
                    else if (n == "index_02_r") idxIndex02R = i;
                }
            }

            var bin = new MemoryStream();
            var bufferViews = new List<string>();
            var accessors = new List<string>();

            int AddBufferView(byte[] bytes, int target = 0)
            {
                while ((bin.Length % 4) != 0) bin.WriteByte(0);
                int offset = (int)bin.Length;
                bin.Write(bytes, 0, bytes.Length);
                string tPart = target > 0 ? $",\"target\":{target}" : "";
                bufferViews.Add($"{{\"buffer\":0,\"byteOffset\":{offset},\"byteLength\":{bytes.Length}{tPart}}}");
                return bufferViews.Count - 1;
            }

            int AddFloatAccessor(float[] data, string type, int count, float[] minV = null, float[] maxV = null, int target = 0)
            {
                byte[] bytes = new byte[data.Length * 4];
                Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);
                int bv = AddBufferView(bytes, target);
                string mm = (minV != null && maxV != null) ? $",\"min\":[{JoinFloats(minV)}],\"max\":[{JoinFloats(maxV)}]" : "";
                accessors.Add($"{{\"bufferView\":{bv},\"componentType\":5126,\"count\":{count},\"type\":\"{type}\"{mm}}}");
                return accessors.Count - 1;
            }

            int AddUShortAccessor(ushort[] data, string type, int count, int target = 0)
            {
                byte[] bytes = new byte[data.Length * 2];
                Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);
                int bv = AddBufferView(bytes, target);
                accessors.Add($"{{\"bufferView\":{bv},\"componentType\":5123,\"count\":{count},\"type\":\"{type}\"}}");
                return accessors.Count - 1;
            }

            int AddUIntAccessor(uint[] data, int count, int target = 34963)
            {
                byte[] bytes = new byte[data.Length * 4];
                Buffer.BlockCopy(data, 0, bytes, 0, bytes.Length);
                int bv = AddBufferView(bytes, target);
                accessors.Add($"{{\"bufferView\":{bv},\"componentType\":5125,\"count\":{count},\"type\":\"SCALAR\"}}");
                return accessors.Count - 1;
            }

            static Vector3 ToGltfPos(Vector3 v) => new Vector3(-v.x, v.y, v.z);
            static Quaternion ToGltfRot(Quaternion q) => new Quaternion(q.x, -q.y, -q.z, q.w);

            // Materials & Textures cache
            var matCache = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var imagesJson = new List<string>();
            var texturesJson = new List<string>();
            var materialsJson = new List<string>();

            int GetOrAddMaterialForRenderer(Renderer rend, string objName)
            {
                // 1. Explicit file override (for Hero 4K body/cloth/hammer or Wild Boar albedo)
                string ovPath = null;
                if (texOverrides != null)
                {
                    if (!texOverrides.TryGetValue(objName, out ovPath))
                        texOverrides.TryGetValue("*", out ovPath);
                }
                if (!string.IsNullOrEmpty(ovPath))
                {
                    if (matCache.TryGetValue("FILE:" + ovPath, out int cached)) return cached;
                    byte[] jpg = LoadFileJpg(ovPath, maxTexSize);
                    int matIdx = materialsJson.Count;
                    if (jpg != null)
                    {
                        int bv = AddBufferView(jpg, 0);
                        int imgIdx = imagesJson.Count;
                        imagesJson.Add($"{{\"bufferView\":{bv},\"mimeType\":\"image/jpeg\"}}");
                        int texIdx = texturesJson.Count;
                        texturesJson.Add($"{{\"sampler\":0,\"source\":{imgIdx}}}");
                        materialsJson.Add($"{{\"name\":\"Mat_{matIdx}\",\"pbrMetallicRoughness\":{{\"baseColorTexture\":{{\"index\":{texIdx}}},\"metallicFactor\":0.08,\"roughnessFactor\":0.70}}}}");
                    }
                    else
                    {
                        materialsJson.Add($"{{\"name\":\"Mat_{matIdx}\",\"pbrMetallicRoughness\":{{\"baseColorFactor\":[0.72,0.72,0.75,1.0],\"metallicFactor\":0.1,\"roughnessFactor\":0.7}}}}");
                    }
                    matCache["FILE:" + ovPath] = matIdx;
                    return matIdx;
                }

                // 2. Otherwise read the renderer's real Unity material (color + _BaseMap/_MainTex + metallic/smoothness)!
                Material uMat = rend != null ? rend.sharedMaterial : null;
                string mKey = uMat != null ? $"UMAT:{uMat.GetEntityId()}" : "DEFAULT";
                if (matCache.TryGetValue(mKey, out int existing)) return existing;

                Color col = Color.white;
                float metallic = 0.25f;
                float roughness = 0.55f;
                Texture mainTex = null;

                if (uMat != null)
                {
                    if (uMat.HasProperty("_BaseColor")) col = uMat.GetColor("_BaseColor");
                    else if (uMat.HasProperty("_Color")) col = uMat.GetColor("_Color");
                    if (uMat.HasProperty("_Metallic")) metallic = Mathf.Clamp01(uMat.GetFloat("_Metallic"));
                    if (uMat.HasProperty("_Smoothness")) roughness = Mathf.Clamp(1f - uMat.GetFloat("_Smoothness"), 0.08f, 0.95f);
                    if (uMat.HasProperty("_BaseMap")) mainTex = uMat.GetTexture("_BaseMap");
                    if (mainTex == null && uMat.HasProperty("_MainTex")) mainTex = uMat.GetTexture("_MainTex");
                }

                int newIdx = materialsJson.Count;
                byte[] texJpg = mainTex != null ? EncodeTextureJpg(mainTex, 512) : null;
                if (texJpg != null)
                {
                    int bv = AddBufferView(texJpg, 0);
                    int imgIdx = imagesJson.Count;
                    imagesJson.Add($"{{\"bufferView\":{bv},\"mimeType\":\"image/jpeg\"}}");
                    int texIdx = texturesJson.Count;
                    texturesJson.Add($"{{\"sampler\":0,\"source\":{imgIdx}}}");
                    materialsJson.Add(
                        $"{{\"name\":\"Mat_{newIdx}\",\"pbrMetallicRoughness\":{{" +
                        $"\"baseColorFactor\":[{F(col.r)},{F(col.g)},{F(col.b)},1.0]," +
                        $"\"baseColorTexture\":{{\"index\":{texIdx}}}," +
                        $"\"metallicFactor\":{F(metallic)},\"roughnessFactor\":{F(roughness)}}}}}");
                }
                else
                {
                    materialsJson.Add(
                        $"{{\"name\":\"Mat_{newIdx}\",\"pbrMetallicRoughness\":{{" +
                        $"\"baseColorFactor\":[{F(col.r)},{F(col.g)},{F(col.b)},1.0]," +
                        $"\"metallicFactor\":{F(metallic)},\"roughnessFactor\":{F(roughness)}}}}}");
                }
                matCache[mKey] = newIdx;
                return newIdx;
            }

            var meshesJson = new List<string>();
            var skinsJson = new List<string>();
            var extraSkinnedNodes = new List<(string Name, int MeshIdx, int SkinIdx)>();
            var staticNodeMeshMap = new Dictionary<int, int>(); // nodeIdx -> meshIdx (for weapons, packs, helmets!)
            Matrix4x4 flipX = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));

            // 1. Export all SkinnedMeshRenderers
            var smrs = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int s = 0; s < smrs.Length; s++)
            {
                var smr = smrs[s];
                if (smr == null || smr.sharedMesh == null) continue;
                Mesh mesh = smr.sharedMesh;
                int vCount = mesh.vertexCount;
                if (vCount == 0) continue;

                var verts = mesh.vertices;
                var norms = mesh.normals;
                var uvs = mesh.uv;
                var bws = mesh.boneWeights;

                float[] posData = new float[vCount * 3];
                float[] nrmData = new float[vCount * 3];
                float[] uvData = new float[vCount * 2];
                ushort[] jntData = new ushort[vCount * 4];
                float[] wgtData = new float[vCount * 4];
                float[] minP = { float.MaxValue, float.MaxValue, float.MaxValue };
                float[] maxP = { float.MinValue, float.MinValue, float.MinValue };

                for (int i = 0; i < vCount; i++)
                {
                    Vector3 p = ToGltfPos(verts[i]);
                    posData[i * 3 + 0] = p.x; posData[i * 3 + 1] = p.y; posData[i * 3 + 2] = p.z;
                    if (p.x < minP[0]) minP[0] = p.x; if (p.x > maxP[0]) maxP[0] = p.x;
                    if (p.y < minP[1]) minP[1] = p.y; if (p.y > maxP[1]) maxP[1] = p.y;
                    if (p.z < minP[2]) minP[2] = p.z; if (p.z > maxP[2]) maxP[2] = p.z;

                    Vector3 n = (norms != null && norms.Length == vCount) ? ToGltfPos(norms[i]).normalized : Vector3.up;
                    nrmData[i * 3 + 0] = n.x; nrmData[i * 3 + 1] = n.y; nrmData[i * 3 + 2] = n.z;

                    Vector2 uv = (uvs != null && uvs.Length == vCount) ? uvs[i] : Vector2.zero;
                    uvData[i * 2 + 0] = uv.x; uvData[i * 2 + 1] = 1f - uv.y;

                    if (bws != null && bws.Length == vCount)
                    {
                        var bw = bws[i];
                        jntData[i * 4 + 0] = (ushort)Mathf.Max(0, bw.boneIndex0);
                        jntData[i * 4 + 1] = (ushort)Mathf.Max(0, bw.boneIndex1);
                        jntData[i * 4 + 2] = (ushort)Mathf.Max(0, bw.boneIndex2);
                        jntData[i * 4 + 3] = (ushort)Mathf.Max(0, bw.boneIndex3);
                        float sum = bw.weight0 + bw.weight1 + bw.weight2 + bw.weight3;
                        if (sum < 0.0001f) { wgtData[i * 4 + 0] = 1f; }
                        else
                        {
                            wgtData[i * 4 + 0] = bw.weight0 / sum;
                            wgtData[i * 4 + 1] = bw.weight1 / sum;
                            wgtData[i * 4 + 2] = bw.weight2 / sum;
                            wgtData[i * 4 + 3] = bw.weight3 / sum;
                        }
                    }
                    else
                    {
                        wgtData[i * 4 + 0] = 1f;
                    }
                }

                int[] tris = mesh.triangles;
                uint[] idxData = new uint[tris.Length];
                for (int i = 0; i < tris.Length; i += 3)
                {
                    idxData[i + 0] = (uint)tris[i + 0];
                    idxData[i + 1] = (uint)tris[i + 2];
                    idxData[i + 2] = (uint)tris[i + 1];
                }

                int accPos = AddFloatAccessor(posData, "VEC3", vCount, minP, maxP, 34962);
                int accNrm = AddFloatAccessor(nrmData, "VEC3", vCount, null, null, 34962);
                int accUv  = AddFloatAccessor(uvData, "VEC2", vCount, null, null, 34962);
                int accJnt = AddUShortAccessor(jntData, "VEC4", vCount, 34962);
                int accWgt = AddFloatAccessor(wgtData, "VEC4", vCount, null, null, 34962);
                int accIdx = AddUIntAccessor(idxData, idxData.Length, 34963);

                var bones = smr.bones;
                var bindposes = mesh.bindposes;
                int jointCount = bones.Length;
                float[] ibmData = new float[jointCount * 16];
                var jointIndices = new int[jointCount];
                Matrix4x4 smrLocalToRoot = root.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;

                for (int j = 0; j < jointCount; j++)
                {
                    jointIndices[j] = (bones[j] != null && tToIdx.TryGetValue(bones[j], out int idx)) ? idx : 0;
                    Matrix4x4 m = bindposes[j] * smrLocalToRoot.inverse;
                    Matrix4x4 g = flipX * m * flipX;
                    for (int col = 0; col < 4; col++)
                        for (int row = 0; row < 4; row++)
                            ibmData[j * 16 + col * 4 + row] = g[row, col];
                }
                int accIbm = AddFloatAccessor(ibmData, "MAT4", jointCount);

                int matIdx = GetOrAddMaterialForRenderer(smr, smr.gameObject.name);
                int meshIdx = meshesJson.Count;
                meshesJson.Add(
                    $"{{\"name\":\"{EscapeJson(smr.gameObject.name)}\"," +
                    $"\"primitives\":[{{\"attributes\":{{\"POSITION\":{accPos},\"NORMAL\":{accNrm},\"TEXCOORD_0\":{accUv},\"JOINTS_0\":{accJnt},\"WEIGHTS_0\":{accWgt}}},\"indices\":{accIdx},\"material\":{matIdx}}}]}}");

                int skinIdx = skinsJson.Count;
                skinsJson.Add($"{{\"inverseBindMatrices\":{accIbm},\"joints\":[{string.Join(",", jointIndices)}]}}");
                extraSkinnedNodes.Add((smr.gameObject.name, meshIdx, skinIdx));
            }

            // 2. Export ALL static MeshFilter + MeshRenderer equipment nodes (14 Weapons/Tools, 5 Backpacks, 3 Helmets!)
            var meshFilters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int f = 0; f < meshFilters.Length; f++)
            {
                var mf = meshFilters[f];
                if (mf == null || mf.sharedMesh == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null) continue;
                if (!tToIdx.TryGetValue(mf.transform, out int nodeIdx)) continue;

                Mesh mesh = mf.sharedMesh;
                int vCount = mesh.vertexCount;
                if (vCount == 0) continue;

                var verts = mesh.vertices;
                var norms = mesh.normals;
                var uvs = mesh.uv;

                float[] posData = new float[vCount * 3];
                float[] nrmData = new float[vCount * 3];
                float[] uvData = new float[vCount * 2];
                float[] minP = { float.MaxValue, float.MaxValue, float.MaxValue };
                float[] maxP = { float.MinValue, float.MinValue, float.MinValue };

                for (int i = 0; i < vCount; i++)
                {
                    Vector3 p = ToGltfPos(verts[i]);
                    posData[i * 3 + 0] = p.x; posData[i * 3 + 1] = p.y; posData[i * 3 + 2] = p.z;
                    if (p.x < minP[0]) minP[0] = p.x; if (p.x > maxP[0]) maxP[0] = p.x;
                    if (p.y < minP[1]) minP[1] = p.y; if (p.y > maxP[1]) maxP[1] = p.y;
                    if (p.z < minP[2]) minP[2] = p.z; if (p.z > maxP[2]) maxP[2] = p.z;

                    Vector3 n = (norms != null && norms.Length == vCount) ? ToGltfPos(norms[i]).normalized : Vector3.up;
                    nrmData[i * 3 + 0] = n.x; nrmData[i * 3 + 1] = n.y; nrmData[i * 3 + 2] = n.z;

                    Vector2 uv = (uvs != null && uvs.Length == vCount) ? uvs[i] : Vector2.zero;
                    uvData[i * 2 + 0] = uv.x; uvData[i * 2 + 1] = 1f - uv.y;
                }

                int[] tris = mesh.triangles;
                uint[] idxData = new uint[tris.Length];
                for (int i = 0; i < tris.Length; i += 3)
                {
                    idxData[i + 0] = (uint)tris[i + 0];
                    idxData[i + 1] = (uint)tris[i + 2];
                    idxData[i + 2] = (uint)tris[i + 1];
                }

                int accPos = AddFloatAccessor(posData, "VEC3", vCount, minP, maxP, 34962);
                int accNrm = AddFloatAccessor(nrmData, "VEC3", vCount, null, null, 34962);
                int accUv  = AddFloatAccessor(uvData, "VEC2", vCount, null, null, 34962);
                int accIdx = AddUIntAccessor(idxData, idxData.Length, 34963);

                int matIdx = GetOrAddMaterialForRenderer(mr, mf.gameObject.name);
                int meshIdx = meshesJson.Count;
                meshesJson.Add(
                    $"{{\"name\":\"{EscapeJson(mf.gameObject.name)}\"," +
                    $"\"primitives\":[{{\"attributes\":{{\"POSITION\":{accPos},\"NORMAL\":{accNrm},\"TEXCOORD_0\":{accUv}}},\"indices\":{accIdx},\"material\":{matIdx}}}]}}");
                staticNodeMeshMap[nodeIdx] = meshIdx;
            }

            // 3. Sample all AnimationClips with quaternion continuity + right-index finger fix!
            var animJsons = new List<string>();
            const float sampleFps = 30f;

            AnimationMode.StartAnimationMode();
            try
            {
                foreach (var (clipName, clip) in namedClips)
                {
                    if (clip == null || clip.length <= 0.001f) continue;

                    for (int n = 0; n < nodeCount; n++)
                    {
                        allTransforms[n].localPosition = restPos[n];
                        allTransforms[n].localRotation = restRot[n];
                        allTransforms[n].localScale = restScl[n];
                    }

                    int frames = Mathf.Max(2, Mathf.CeilToInt(clip.length * sampleFps) + 1);
                    float[] times = new float[frames];
                    var posTrack = new float[nodeCount][];
                    var rotTrack = new float[nodeCount][];
                    var prevQuats = new Quaternion[nodeCount];
                    var posMoved = new bool[nodeCount];
                    var rotMoved = new bool[nodeCount];

                    for (int n = 0; n < nodeCount; n++)
                    {
                        posTrack[n] = new float[frames * 3];
                        rotTrack[n] = new float[frames * 4];
                    }

                    for (int f = 0; f < frames; f++)
                    {
                        float t = (f == frames - 1) ? clip.length : (f / (float)(frames - 1)) * clip.length;
                        times[f] = t;
                        AnimationMode.SampleAnimationClip(animTarget, clip, t);

                        // Fix UE5/Humanoid right-hand index finger hyperextension by matching left index natural curl!
                        if (fixHeroRightIndex && idxIndex01L >= 0 && idxIndex01R >= 0)
                            allTransforms[idxIndex01R].localRotation = allTransforms[idxIndex01L].localRotation;
                        if (fixHeroRightIndex && idxIndex02L >= 0 && idxIndex02R >= 0)
                            allTransforms[idxIndex02R].localRotation = allTransforms[idxIndex02L].localRotation;

                        for (int n = 0; n < nodeCount; n++)
                        {
                            Transform tr = allTransforms[n];
                            Vector3 lp = ToGltfPos(tr.localPosition);
                            Quaternion lr = ToGltfRot(tr.localRotation);

                            // Enforce quaternion hemisphere continuity across consecutive frames (zero slerp pops!)
                            if (f == 0)
                            {
                                if (lr.w < 0f) lr = new Quaternion(-lr.x, -lr.y, -lr.z, -lr.w);
                            }
                            else
                            {
                                if (Quaternion.Dot(prevQuats[n], lr) < 0f)
                                    lr = new Quaternion(-lr.x, -lr.y, -lr.z, -lr.w);
                            }
                            prevQuats[n] = lr;

                            posTrack[n][f * 3 + 0] = lp.x; posTrack[n][f * 3 + 1] = lp.y; posTrack[n][f * 3 + 2] = lp.z;
                            rotTrack[n][f * 4 + 0] = lr.x; rotTrack[n][f * 4 + 1] = lr.y; rotTrack[n][f * 4 + 2] = lr.z; rotTrack[n][f * 4 + 3] = lr.w;

                            if ((tr.localPosition - restPos[n]).sqrMagnitude > 1e-6f) posMoved[n] = true;
                            if (Quaternion.Angle(tr.localRotation, restRot[n]) > 0.02f) rotMoved[n] = true;
                        }
                    }

                    int accTime = AddFloatAccessor(times, "SCALAR", frames, new[] { times[0] }, new[] { times[frames - 1] });
                    var samplers = new List<string>();
                    var channels = new List<string>();

                    for (int n = 0; n < nodeCount; n++)
                    {
                        if (posMoved[n])
                        {
                            int outAcc = AddFloatAccessor(posTrack[n], "VEC3", frames);
                            int sIdx = samplers.Count;
                            samplers.Add($"{{\"input\":{accTime},\"interpolation\":\"LINEAR\",\"output\":{outAcc}}}");
                            channels.Add($"{{\"sampler\":{sIdx},\"target\":{{\"node\":{n},\"path\":\"translation\"}}}}");
                        }
                        if (rotMoved[n])
                        {
                            int outAcc = AddFloatAccessor(rotTrack[n], "VEC4", frames);
                            int sIdx = samplers.Count;
                            samplers.Add($"{{\"input\":{accTime},\"interpolation\":\"LINEAR\",\"output\":{outAcc}}}");
                            channels.Add($"{{\"sampler\":{sIdx},\"target\":{{\"node\":{n},\"path\":\"rotation\"}}}}");
                        }
                    }

                    if (channels.Count > 0)
                        animJsons.Add($"{{\"name\":\"{EscapeJson(clipName)}\",\"samplers\":[{string.Join(",", samplers)}],\"channels\":[{string.Join(",", channels)}]}}");
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();
            }

            // Restore rest pose
            for (int n = 0; n < nodeCount; n++)
            {
                allTransforms[n].localPosition = restPos[n];
                allTransforms[n].localRotation = restRot[n];
                allTransforms[n].localScale = restScl[n];
            }

            // 4. Build glTF Nodes
            var nodeJsons = new List<string>(nodeCount + extraSkinnedNodes.Count);
            for (int n = 0; n < nodeCount; n++)
            {
                Transform t = allTransforms[n];
                Vector3 p = ToGltfPos(restPos[n]);
                Quaternion r = ToGltfRot(restRot[n]);
                if (r.w < 0f) r = new Quaternion(-r.x, -r.y, -r.z, -r.w);
                Vector3 s = restScl[n];

                var childIndices = new List<int>();
                for (int c = 0; c < t.childCount; c++)
                    if (tToIdx.TryGetValue(t.GetChild(c), out int ci)) childIndices.Add(ci);
                if (n == 0)
                {
                    for (int m = 0; m < extraSkinnedNodes.Count; m++)
                        childIndices.Add(nodeCount + m);
                }

                string childrenPart = childIndices.Count > 0 ? $",\"children\":[{string.Join(",", childIndices)}]" : "";
                string meshPart = staticNodeMeshMap.TryGetValue(n, out int staticMeshIdx) ? $",\"mesh\":{staticMeshIdx}" : "";
                nodeJsons.Add(
                    $"{{\"name\":\"{EscapeJson(t.name)}\"," +
                    $"\"translation\":[{F(p.x)},{F(p.y)},{F(p.z)}]," +
                    $"\"rotation\":[{F(r.x)},{F(r.y)},{F(r.z)},{F(r.w)}]," +
                    $"\"scale\":[{F(s.x)},{F(s.y)},{F(s.z)}]{meshPart}{childrenPart}}}");
            }
            foreach (var em in extraSkinnedNodes)
            {
                nodeJsons.Add($"{{\"name\":\"{EscapeJson(em.Name)}\",\"mesh\":{em.MeshIdx},\"skin\":{em.SkinIdx}}}");
            }

            while ((bin.Length % 4) != 0) bin.WriteByte(0);
            byte[] binBytes = bin.ToArray();

            string imgSec = imagesJson.Count > 0
                ? $"\"images\":[{string.Join(",", imagesJson)}],\"samplers\":[{{\"magFilter\":9729,\"minFilter\":9987,\"wrapS\":10497,\"wrapT\":10497}}],\"textures\":[{string.Join(",", texturesJson)}],"
                : "";
            string animSec = animJsons.Count > 0 ? $",\"animations\":[{string.Join(",", animJsons)}]" : "";

            string gltfJson =
                "{" +
                "\"asset\":{\"version\":\"2.0\",\"generator\":\"65340285Boars Unity Humanoid GlbModelExporter v2\"}," +
                "\"scene\":0,\"scenes\":[{\"nodes\":[0]}]," +
                $"\"nodes\":[{string.Join(",", nodeJsons)}]," +
                $"\"skins\":[{string.Join(",", skinsJson)}]," +
                imgSec +
                $"\"materials\":[{string.Join(",", materialsJson)}]," +
                $"\"meshes\":[{string.Join(",", meshesJson)}]," +
                $"\"accessors\":[{string.Join(",", accessors)}]," +
                $"\"bufferViews\":[{string.Join(",", bufferViews)}]," +
                $"\"buffers\":[{{\"byteLength\":{binBytes.Length}}}]" +
                animSec +
                "}";

            byte[] jsonBytes = Encoding.UTF8.GetBytes(gltfJson);
            int jsonPad = (4 - (jsonBytes.Length % 4)) % 4;
            int jsonChunkLen = jsonBytes.Length + jsonPad;
            int totalLen = 12 + 8 + jsonChunkLen + 8 + binBytes.Length;

            using (var fs = new FileStream(outPath, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write(0x46546C67u);
                bw.Write(2u);
                bw.Write((uint)totalLen);

                bw.Write((uint)jsonChunkLen);
                bw.Write(0x4E4F534Au);
                bw.Write(jsonBytes);
                for (int i = 0; i < jsonPad; i++) bw.Write((byte)0x20);

                bw.Write((uint)binBytes.Length);
                bw.Write(0x004E4942u);
                bw.Write(binBytes);
            }
        }

        private static string F(float v) => v.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);

        private static string JoinFloats(float[] arr)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < arr.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(F(arr[i]));
            }
            return sb.ToString();
        }

        private static string EscapeJson(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
