using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Incremental.World
{
    /// <summary>
    /// Modular 3D Tiered Armor mounted directly onto Wild Boar animated bones (Head, Chest, Spine1, Spine):
    /// - Tier 1 (Wild Boar):          Unarmored woodland boar
    /// - Tier 2 (Bristleback):        Leather & Bone barding + metal tusk caps
    /// - Tier 3 (Ironhide Razorback): Forged Steel brow helm, tusk caps, spine barding & flank plates
    /// - Tier 4 (Ancient Tusker):     Molten Obsidian full war-plate + brow horns & spine/shoulder spikes
    /// - Tier 5 (Colossal Warboar):   Custom Crimson & Radiant Gold War-Armor (1.22x plate, 1.55x war spikes!)
    ///
    /// Uses shared static meshes & URP materials (zero per-boar material leaks, GPU-instanced, shadow-off for 60 FPS herds!).
    /// </summary>
    [NoAutoStaticsCleanup]
    public sealed class BoarTierArmorVisuals : MonoBehaviour
    {
        private static Mesh _cubeMesh;
        private static Mesh _coneMesh;
        private static readonly Dictionary<int, (Material plate, Material trim)> TierMats = new Dictionary<int, (Material, Material)>();

        private bool _built;
        private int _appliedTier = -1;
        private readonly List<Transform> _armorGroups = new List<Transform>(4);
        private readonly List<MeshRenderer> _headParts = new List<MeshRenderer>(6);
        private readonly List<MeshRenderer> _tuskParts = new List<MeshRenderer>(2);
        private readonly List<MeshRenderer> _spineParts = new List<MeshRenderer>(6);
        private readonly List<MeshRenderer> _flankParts = new List<MeshRenderer>(4);
        private readonly List<(MeshRenderer mr, Transform tr, Vector3 baseScale)> _spikeParts = new List<(MeshRenderer, Transform, Vector3)>(8);
        private readonly List<MeshRenderer> _plateRenderers = new List<MeshRenderer>(16);
        private readonly List<MeshRenderer> _trimRenderers = new List<MeshRenderer>(16);

        /// <summary>Disabled until proper sculpted boar armor models are crafted.</summary>
        public static bool EnableProceduralBoarArmor = false;

        public void ApplyTierArmor(int tierIndex)
        {
            tierIndex = Mathf.Clamp(tierIndex, 1, 5);
            if (!EnableProceduralBoarArmor)
            {
                _appliedTier = 1;
                for (int i = 0; i < _armorGroups.Count; i++)
                    if (_armorGroups[i] != null && _armorGroups[i].gameObject.activeSelf)
                        _armorGroups[i].gameObject.SetActive(false);
                return;
            }
            if (!_built)
            {
                if (tierIndex <= 1)
                {
                    _appliedTier = 1;
                    return; // Tier 1 stays 100% zero-overhead unarmored!
                }
                BuildRig();
            }

            if (_appliedTier == tierIndex) return;
            _appliedTier = tierIndex;

            bool enabled = tierIndex >= 2;
            for (int i = 0; i < _armorGroups.Count; i++)
                if (_armorGroups[i] != null) _armorGroups[i].gameObject.SetActive(enabled);

            if (!enabled) return;

            bool showHead = tierIndex >= 3;
            bool showTusks = tierIndex >= 2;
            bool showSpine = tierIndex >= 2;
            bool showFlank = tierIndex >= 3;
            bool showSpikes = tierIndex >= 4;

            float armorScale = tierIndex switch { 2 => 0.96f, 3 => 1.04f, 4 => 1.12f, _ => 1.22f };
            float spikeScale = tierIndex switch { 4 => 1.25f, 5 => 1.55f, _ => 1.00f };

            for (int i = 0; i < _armorGroups.Count; i++)
                if (_armorGroups[i] != null) _armorGroups[i].localScale = Vector3.one * armorScale;

            SetListActive(_headParts, showHead);
            SetListActive(_tuskParts, showTusks);
            SetListActive(_spineParts, showSpine);
            SetListActive(_flankParts, showFlank);

            for (int i = 0; i < _spikeParts.Count; i++)
            {
                var (mr, tr, bs) = _spikeParts[i];
                if (mr != null) mr.gameObject.SetActive(showSpikes);
                if (tr != null) tr.localScale = bs * spikeScale;
            }

            var (plateMat, trimMat) = GetTierMaterials(tierIndex);
            for (int i = 0; i < _plateRenderers.Count; i++)
                if (_plateRenderers[i] != null) _plateRenderers[i].sharedMaterial = plateMat;
            for (int i = 0; i < _trimRenderers.Count; i++)
                if (_trimRenderers[i] != null) _trimRenderers[i].sharedMaterial = trimMat;
        }

        private void BuildRig()
        {
            _built = true;
            EnsureSharedMeshes();

            Transform headBone  = FindBone("Head");
            Transform chestBone = FindBone("Chest") ?? FindBone("Spine1");
            Transform spineBone = FindBone("Spine1") ?? FindBone("Spine");
            Transform hipsBone  = FindBone("Spine") ?? FindBone("Hips");

            // Note: Unity uses Left-Handed +X (mirror of glTF -X) and symmetric parts stay symmetric!
            if (headBone != null)
            {
                var g = MakeGroup(headBone, "BoarArmor_Head");
                AddBox(g, new Vector3(0f, 0.16f, 0.12f), new Vector3(18f, 0f, 0f), new Vector3(0.32f, 0.08f, 0.36f), isTrim: false, _headParts);
                AddBox(g, new Vector3(0f, 0.21f, 0.10f), new Vector3(18f, 0f, 0f), new Vector3(0.07f, 0.11f, 0.38f), isTrim: true, _headParts);
                AddBox(g, new Vector3( 0.18f, 0.06f, 0.10f), new Vector3(0f, -12f,  16f), new Vector3(0.06f, 0.18f, 0.26f), isTrim: false, _headParts);
                AddBox(g, new Vector3(-0.18f, 0.06f, 0.10f), new Vector3(0f,  12f, -16f), new Vector3(0.06f, 0.18f, 0.26f), isTrim: false, _headParts);
                AddSpike(g, new Vector3( 0.13f, 0.26f, 0.06f), new Vector3(-18f, 0f,  28f), new Vector3(0.09f, 0.22f, 0.09f));
                AddSpike(g, new Vector3(-0.13f, 0.26f, 0.06f), new Vector3(-18f, 0f, -28f), new Vector3(0.09f, 0.22f, 0.09f));
                AddCone(g, new Vector3( 0.15f, -0.02f, 0.34f), new Vector3(55f, -18f,  32f), new Vector3(0.084f, 0.26f, 0.084f), _tuskParts);
                AddCone(g, new Vector3(-0.15f, -0.02f, 0.34f), new Vector3(55f,  18f, -32f), new Vector3(0.084f, 0.26f, 0.084f), _tuskParts);
            }

            if (chestBone != null)
            {
                var g = MakeGroup(chestBone, "BoarArmor_Chest");
                AddBox(g, new Vector3(0f, 0.26f, 0.02f), new Vector3(8f, 0f, 0f), new Vector3(0.50f, 0.10f, 0.42f), isTrim: false, _spineParts);
                AddBox(g, new Vector3(0f, 0.31f, 0.02f), new Vector3(8f, 0f, 0f), new Vector3(0.10f, 0.06f, 0.44f), isTrim: true, _spineParts);
                AddBox(g, new Vector3( 0.29f, 0.06f, 0.04f), new Vector3(0f, 0f,  22f), new Vector3(0.10f, 0.30f, 0.40f), isTrim: false, _flankParts);
                AddBox(g, new Vector3(-0.29f, 0.06f, 0.04f), new Vector3(0f, 0f, -22f), new Vector3(0.10f, 0.30f, 0.40f), isTrim: false, _flankParts);
                AddSpike(g, new Vector3( 0.33f, 0.18f, 0.04f), new Vector3(0f, 0f,  58f), new Vector3(0.10f, 0.24f, 0.10f));
                AddSpike(g, new Vector3(-0.33f, 0.18f, 0.04f), new Vector3(0f, 0f, -58f), new Vector3(0.10f, 0.24f, 0.10f));
                AddSpike(g, new Vector3(0f, 0.42f, 0.08f), new Vector3(-15f, 0f, 0f), new Vector3(0.11f, 0.28f, 0.11f));
            }

            if (spineBone != null)
            {
                var g = MakeGroup(spineBone, "BoarArmor_Spine");
                AddBox(g, new Vector3(0f, 0.24f, -0.02f), new Vector3(-4f, 0f, 0f), new Vector3(0.46f, 0.09f, 0.36f), isTrim: false, _spineParts);
                AddBox(g, new Vector3( 0.27f, 0.06f, -0.02f), new Vector3(0f, 0f,  18f), new Vector3(0.08f, 0.24f, 0.34f), isTrim: false, _flankParts);
                AddBox(g, new Vector3(-0.27f, 0.06f, -0.02f), new Vector3(0f, 0f, -18f), new Vector3(0.08f, 0.24f, 0.34f), isTrim: false, _flankParts);
                AddSpike(g, new Vector3(0f, 0.38f, -0.02f), new Vector3(-22f, 0f, 0f), new Vector3(0.10f, 0.24f, 0.10f));
            }

            if (hipsBone != null && hipsBone != spineBone)
            {
                var g = MakeGroup(hipsBone, "BoarArmor_Rear");
                AddBox(g, new Vector3(0f, 0.22f, -0.05f), new Vector3(-10f, 0f, 0f), new Vector3(0.40f, 0.08f, 0.30f), isTrim: false, _spineParts);
                AddSpike(g, new Vector3(0f, 0.33f, -0.06f), new Vector3(-32f, 0f, 0f), new Vector3(0.09f, 0.20f, 0.09f));
            }
        }

        private Transform MakeGroup(Transform parentBone, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parentBone, false);
            _armorGroups.Add(go.transform);
            return go.transform;
        }

        private void AddBox(Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, bool isTrim, List<MeshRenderer> bucket)
        {
            var mr = SpawnMeshPart(parent, _cubeMesh, pos, euler, scale);
            bucket.Add(mr);
            (isTrim ? _trimRenderers : _plateRenderers).Add(mr);
        }

        private void AddCone(Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, List<MeshRenderer> bucket)
        {
            var mr = SpawnMeshPart(parent, _coneMesh, pos, euler, scale);
            bucket.Add(mr);
            _trimRenderers.Add(mr);
        }

        private void AddSpike(Transform parent, Vector3 pos, Vector3 euler, Vector3 scale)
        {
            var mr = SpawnMeshPart(parent, _coneMesh, pos, euler, scale);
            _spikeParts.Add((mr, mr.transform, scale));
            _trimRenderers.Add(mr);
        }

        private static MeshRenderer SpawnMeshPart(Transform parent, Mesh mesh, Vector3 pos, Vector3 euler, Vector3 scale)
        {
            var go = new GameObject("ArmorPart");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return mr;
        }

        private Transform FindBone(string exactName)
        {
            var all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].name == exactName)
                    return all[i];
            return null;
        }

        private static void SetListActive(List<MeshRenderer> list, bool active)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].gameObject.activeSelf != active)
                    list[i].gameObject.SetActive(active);
        }

        private static (Material plate, Material trim) GetTierMaterials(int tierIndex)
        {
            if (TierMats.TryGetValue(tierIndex, out var cached) && cached.plate != null && cached.trim != null)
                return cached;

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material MakeMat(string name, Color col, float metallic, float smoothness, Color emission)
            {
                var m = new Material(urpLit) { name = name, enableInstancing = true };
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Color")) m.SetColor("_Color", col);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
                if (emission.maxColorComponent > 0.005f)
                {
                    m.EnableKeyword("_EMISSION");
                    if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
                }
                return m;
            }

            (Material plate, Material trim) pair = tierIndex switch
            {
                2 => (
                    MakeMat("BoarArmor_T2_Plate", new Color(0.45f, 0.28f, 0.18f), 0.15f, 0.22f, Color.black),
                    MakeMat("BoarArmor_T2_Trim",  new Color(0.85f, 0.78f, 0.62f), 0.12f, 0.35f, Color.black)
                ),
                3 => (
                    MakeMat("BoarArmor_T3_Plate", new Color(0.42f, 0.48f, 0.58f), 0.78f, 0.66f, Color.black),
                    MakeMat("BoarArmor_T3_Trim",  new Color(0.78f, 0.84f, 0.92f), 0.85f, 0.76f, Color.black)
                ),
                4 => (
                    MakeMat("BoarArmor_T4_Plate", new Color(0.18f, 0.14f, 0.16f), 0.86f, 0.74f, new Color(0.06f, 0.01f, 0.005f)),
                    MakeMat("BoarArmor_T4_Trim",  new Color(0.95f, 0.32f, 0.14f), 0.82f, 0.72f, new Color(0.28f, 0.06f, 0.01f))
                ),
                _ => (
                    // Custom user-tuned T5 Crimson & Gold Colossal Warboar Armor from BoarsModelStudio!
                    MakeMat("BoarArmor_T5_Plate", new Color(0.808f, 0.231f, 0.231f), 0.92f, 0.80f, new Color(0.14f, 0.02f, 0.02f)),
                    MakeMat("BoarArmor_T5_Trim",  new Color(1.000f, 0.780f, 0.220f), 0.94f, 0.84f, new Color(0.22f, 0.14f, 0.02f))
                ),
            };

            TierMats[tierIndex] = pair;
            return pair;
        }

        private static void EnsureSharedMeshes()
        {
            if (_cubeMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
            }
            if (_coneMesh == null)
            {
                _coneMesh = BuildConeMesh(7);
            }
        }

        private static Mesh BuildConeMesh(int sides)
        {
            var mesh = new Mesh { name = "BoarArmorCone" };
            var verts = new Vector3[sides + 2];
            var tris = new int[sides * 6];
            verts[0] = new Vector3(0f, 0.5f, 0f);   // tip
            verts[1] = new Vector3(0f, -0.5f, 0f);  // base center
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                verts[i + 2] = new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f);
            }
            for (int i = 0; i < sides; i++)
            {
                int cur = i + 2;
                int nxt = ((i + 1) % sides) + 2;
                // Side face
                tris[i * 6 + 0] = 0;
                tris[i * 6 + 1] = nxt;
                tris[i * 6 + 2] = cur;
                // Base cap
                tris[i * 6 + 3] = 1;
                tris[i * 6 + 4] = cur;
                tris[i * 6 + 5] = nxt;
            }
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
