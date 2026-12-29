using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Incremental.Editor
{
    /// <summary>
    /// Intentional, clutter-free Living Glimvale Frontier Settlement builder:
    /// - Strictly outdoor, logically placed landmarks & props (zero indoor bookshelves, books, coat racks, or candelabras on dirt!).
    /// - Raycast-verified wall mounting helper so every wall trophy, tavern sign, and lantern sconce sits 0.00m flush on timber walls.
    /// - Graceful fallback when Assets/HIVEMIND is absent on public GitHub clones.
    /// </summary>
    public static class SettlementBuilder
    {
        // --- Core Glimvale Outdoor Architecture & Props ---
        public const string PathGlimInn          = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Mill.prefab";
        public const string PathGlimBonfire      = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Bonfire.prefab";
        public const string PathGlimFirePs       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/VFX/Fire&Smoke/Prefabs/PS_FireParticle.prefab";
        public const string PathGlimSmokePs      = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/VFX/Fire&Smoke/Prefabs/PS_SmokeParticle.prefab";
        public const string PathGlimMarketStall  = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Tent.prefab";
        public const string PathGlimWell         = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Well.prefab";
        public const string PathGlimHorseTrough  = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_HorseFountain_A.prefab";
        public const string PathGlimWagon        = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Wagon.prefab";
        public const string PathGlimWantedBoard  = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_WantedBoard.prefab";
        public const string PathGlimBoardA       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Board_A.prefab";
        public const string PathGlimMailBox      = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_MailBox.prefab";
        public const string PathGlimArch         = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Arch.prefab";
        public const string PathGlimWatchtower   = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_TowerGuard.prefab";
        public const string PathGlimFence1       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Fence_01.prefab";
        public const string PathGlimFence2       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Fence_02.prefab";
        public const string PathGlimLampPost     = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Lamp_A.prefab";
        public const string PathGlimWallSconce   = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Lamp_B.prefab";
        public const string PathGlimTableA       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Table_A.prefab";
        public const string PathGlimTableB       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Table_B.prefab";
        public const string PathGlimTableC       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Table_C.prefab";
        public const string PathGlimBench        = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Bench.prefab";
        public const string PathGlimChair        = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Chair.prefab";
        public const string PathGlimChest        = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Chest.prefab";
        public const string PathGlimBarrel       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Barrel.prefab";
        public const string PathGlimBox2         = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Box_var2.prefab";
        public const string PathGlimBucket       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Bucket.prefab";
        public const string PathGlimCrystalA     = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Crystal_01_CrystalA.prefab";
        public const string PathGlimCrystalB     = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Crystal_02_CrystalB.prefab";
        public const string PathGlimCrystalC     = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Crystal_03_CrystalC.prefab";
        public const string PathGlimCrystalE     = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Crystal_05_CrystalE.prefab";
        public const string PathGlimCrystalF     = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Crystal_06_CrystalF.prefab";
        public const string PathGlimPotionA      = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Potion_A.prefab";
        public const string PathGlimPotionC      = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Potion_C.prefab";
        public const string PathGlimParchment1   = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Parchment_Var01.prefab";
        public const string PathGlimCookingPot   = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_CookingPot.prefab";
        public const string PathGlimCuttingBoard = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_CuttingBoard.prefab";
        public const string PathGlimKnife        = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Knife.prefab";
        public const string PathGlimMeatBone     = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Food_MeatBone.prefab";
        public const string PathGlimAxe          = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Axe.prefab";
        public const string PathGlimHammer       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Hammer.prefab";
        public const string PathGlimPlanks       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_PlanksA.prefab";
        public const string PathGlimSword        = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Stylized_Sword.prefab";
        public const string PathGlimShield       = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Shield.prefab";
        public const string PathGlimWheel        = "Assets/HIVEMIND/GlimvaleStylizedFantasyOpenWorld/URP/Art/Prefabs/SM_Slylized_Wheel.prefab";

        // --- Cross-Pack Intentional Outdoor Props ---
        public const string PathHearthBoarBust   = "Assets/HIVEMIND/Hearthvale/URP/Art/Prefabs/SM_Boar_Bust.prefab";
        public const string PathHearthRackA      = "Assets/HIVEMIND/Hearthvale/URP/Art/Prefabs/SM_Rack_A.prefab";
        public const string PathHearthCoinsA     = "Assets/HIVEMIND/Hearthvale/URP/Art/Prefabs/SM_Coins_Stack_a.prefab";
        public const string PathHearthCoinsB     = "Assets/HIVEMIND/Hearthvale/URP/Art/Prefabs/SM_Coins_Stack_b.prefab";
        public const string PathHearthScrollB    = "Assets/HIVEMIND/Hearthvale/URP/Art/Prefabs/SM_Scroll_B.prefab";
        public const string PathHearthLanternA   = "Assets/HIVEMIND/Hearthvale/URP/Art/Prefabs/SM_Lantern_a.prefab";
        public const string PathHearthBrazier    = "Assets/HIVEMIND/Hearthvale/HDRP(Default)/Art/VFX/FireVFX/Commons/Props/WallBraziers/SM_Brazier.prefab";
        public const string PathDocksTavernSign  = "Assets/HIVEMIND/URP/Medieval_Docks/Art/Prefabs/SM_TavernSign_01.prefab";
        public const string PathDocksAnvil       = "Assets/HIVEMIND/URP/Medieval_Docks/Art/Prefabs/SM_Anvil.prefab";
        public const string PathDocksCart        = "Assets/HIVEMIND/URP/Medieval_Docks/Art/Prefabs/SM_Cart_01.prefab";
        public const string PathDocksApple       = "Assets/HIVEMIND/URP/Medieval_Docks/Art/Prefabs/SM_Apple.prefab";
        public const string PathDocksGoblet      = "Assets/HIVEMIND/URP/Medieval_Docks/Art/Prefabs/SM_Goblet_01.prefab";
        public const string PathDocksStoolShort  = "Assets/HIVEMIND/URP/Medieval_Docks/Art/Prefabs/SM_Stool_Short.prefab";
        public const string PathHfForge          = "Assets/HIVEMIND/HouseForge_01/URP/Art/Prefabs/Props/SM_Forge.prefab";
        public const string PathHfMarketStallB   = "Assets/HIVEMIND/HouseForge_01/URP/Art/Prefabs/PremadePrefabs/PF_StorageMarket_01b.prefab";
        public const string PathHfFoodPack       = "Assets/HIVEMIND/HouseForge_01/URP/Art/Prefabs/Props/SM_FoodBagPack_01a.prefab";
        public const string PathHfMetalPot       = "Assets/HIVEMIND/HouseForge_01/URP/Art/Prefabs/Props/SM_MetalKitPot_02d.prefab";
        public const string PathHfMeatCutB       = "Assets/HIVEMIND/HouseForge_01/URP/Art/Prefabs/Props/SM_Meat_01b.prefab";
        public const string PathFurnChestA       = "Assets/HIVEMIND/MedievalFurnitureProps/URP/Art/Prefabs/SM_Prop_Wooden_Chest_A.prefab";
        public const string PathMedDummy         = "Assets/HIVEMIND/Sherwood/URP/Art/Prefabs/SM_Dummy_01.prefab";
        public const string PathMedTentC         = "Assets/HIVEMIND/Sherwood/URP/Art/Prefabs/SM_Tent_C.prefab";

        // --- User-Picked World & Settlement Garden Flora ---
        public const string PathWildTree09       = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Tree_09.prefab";
        public const string PathWildDeadTrunk03  = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_DeadTrunk_03.prefab";
        public const string PathWildDeadTrunk04  = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_DeadTrunk_04.prefab";
        public const string PathWildClovers04    = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Clovers_04.prefab";
        public const string PathWildMushYellow   = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Mushroom_Yellow_03.prefab";
        public const string PathWildMushRed      = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Mushroom_Red_02.prefab";
        public const string PathWildMushBrown    = "Assets/HIVEMIND/WildWood/URP/Art/Prefabs/SM_Mushroom_Brown_02.prefab";
        public const string PathOniPampaGroup    = "Assets/HIVEMIND/OniValley/URP/Art/Prefabs/Foliage/SM_Pampaall_formation.prefab";
        public const string PathOniPampaStem     = "Assets/HIVEMIND/OniValley/HDRP/Art/Prefabs/SM_Pampa_stem_2.prefab";
        public const string PathOniMushroom      = "Assets/HIVEMIND/OniValley/URP/Art/Prefabs/SM_Mushroom.prefab";
        public const string PathOniJadeLotus     = "Assets/HIVEMIND/OniValley/URP/Art/Prefabs/SM_Jade_lotus_flower.prefab";
        public const string PathOniElephantBush  = "Assets/HIVEMIND/OniValley/URP/Art/Prefabs/SM_Elephant_ear_bush_LOD0.prefab";

        /// <summary>
        /// Instantiates a prefab cleanly seated flush onto targetY (auto-compensating mesh bounds.min.y!),
        /// strips imported colliders/animators, upgrades non-URP materials, and optionally adds a crisp BoxCollider.
        /// </summary>
        public static GameObject PlaceGrounded(
            Transform parent,
            string prefabPath,
            string objName,
            Vector3 pos,
            float yawDeg,
            float scale = 1f,
            bool addBoxCollider = false,
            bool stripParticles = true,
            Material materialOverride = null,
            Vector3? customEuler = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (asset == null) return null;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.name = objName;
            inst.transform.SetParent(parent, false);
            inst.transform.position = pos;
            inst.transform.rotation = customEuler.HasValue ? Quaternion.Euler(customEuler.Value) : Quaternion.Euler(0f, yawDeg, 0f);
            inst.transform.localScale = Vector3.one * scale;

            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
            foreach (var an in inst.GetComponentsInChildren<Animator>(true))
                an.enabled = false;
            if (stripParticles)
            {
                foreach (var ps in inst.GetComponentsInChildren<ParticleSystem>(true))
                    Object.DestroyImmediate(ps.gameObject);
            }

            if (materialOverride != null)
            {
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    var arr = r.sharedMaterials;
                    for (int i = 0; i < arr.Length; i++) arr[i] = materialOverride;
                    r.sharedMaterials = arr;
                }
            }
            else
            {
                UpgradeMaterialsIfNeeded(inst);
            }

            Bounds b = GetWorldRendererBounds(inst, out bool hasB);
            if (hasB)
            {
                float dy = pos.y - b.min.y;
                inst.transform.position += new Vector3(0f, dy - 0.01f, 0f);
                b.center += new Vector3(0f, dy - 0.01f, 0f);

                if (addBoxCollider && b.size.x > 0.05f && b.size.y > 0.05f)
                {
                    var box = inst.AddComponent<BoxCollider>();
                    Vector3 localCenter = inst.transform.InverseTransformPoint(b.center);
                    Vector3 localSize = new Vector3(
                        b.size.x / Mathf.Max(0.01f, Mathf.Abs(inst.transform.lossyScale.x)),
                        b.size.y / Mathf.Max(0.01f, Mathf.Abs(inst.transform.lossyScale.y)),
                        b.size.z / Mathf.Max(0.01f, Mathf.Abs(inst.transform.lossyScale.z)));
                    box.center = localCenter;
                    box.size = localSize * 0.88f;
                }
            }

            return inst;
        }

        /// <summary>
        /// Shoots a deterministic editor-time ray directly against a building's LOD0 mesh so wall-mounted
        /// trophies, tavern signs, and wall sconces snap 0.00m flush against the real wall surface!
        /// </summary>
        public static bool RaycastBuildingSurface(GameObject building, Vector3 rayOrigin, Vector3 rayDir, out Vector3 hitPoint)
        {
            hitPoint = rayOrigin;
            if (building == null) return false;

            MeshFilter bestMf = null;
            int bestTris = -1;
            foreach (var mf in building.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                int t = mf.sharedMesh.triangles.Length;
                if (t > bestTris) { bestTris = t; bestMf = mf; }
            }
            if (bestMf == null) return false;

            var tempMc = bestMf.gameObject.AddComponent<MeshCollider>();
            tempMc.sharedMesh = bestMf.sharedMesh;
            Physics.SyncTransforms();

            bool hit = tempMc.Raycast(new Ray(rayOrigin, rayDir.normalized), out RaycastHit rh, 40f);
            if (hit) hitPoint = rh.point;

            Object.DestroyImmediate(tempMc);
            return hit;
        }

        /// <summary>
        /// Computes combined world-space bounds of all non-particle Renderers under root.
        /// </summary>
        public static Bounds GetWorldRendererBounds(GameObject root, out bool valid)
        {
            Bounds b = default;
            valid = false;
            if (root == null) return b;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!valid) { b = r.bounds; valid = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>
        /// Instantiates a rich roaring stylized fire VFX using Glimvale's real flipbook PS_FireParticle
        /// (layered outer flame + glowing inner core + optional soft translucent woodsmoke).
        /// </summary>
        public static ParticleSystem BuildRoaringFireVFX(Transform parent, Vector3 localPos, float fireScale = 1.0f, bool includeSmoke = true, Material fallbackFlameMat = null)
        {
            var glimFire = AssetDatabase.LoadAssetAtPath<GameObject>(PathGlimFirePs);
            ParticleSystem primaryPs = null;

            if (glimFire != null)
            {
                // Layer 1: Roaring outer orange-amber flame
                var outer = (GameObject)PrefabUtility.InstantiatePrefab(glimFire);
                outer.name = "FireFlameOuter";
                outer.transform.SetParent(parent, false);
                outer.transform.localPosition = localPos;
                outer.transform.localScale = Vector3.one * (1.35f * fireScale);
                foreach (var ps in outer.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var m = ps.main;
                    m.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    m.startSizeMultiplier *= 1.35f;
                    m.startLifetimeMultiplier *= 0.85f;
                    var em = ps.emission;
                    em.rateOverTimeMultiplier *= 1.45f;
                    if (primaryPs == null) primaryPs = ps;
                }

                // Layer 2: Bright golden-white hot inner fire heart
                var inner = (GameObject)PrefabUtility.InstantiatePrefab(glimFire);
                inner.name = "FireFlameCore";
                inner.transform.SetParent(parent, false);
                inner.transform.localPosition = localPos + new Vector3(0f, -0.05f * fireScale, 0f);
                inner.transform.localScale = Vector3.one * (0.85f * fireScale);
                foreach (var ps in inner.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var m = ps.main;
                    m.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    m.startColor = new ParticleSystem.MinMaxGradient(
                        new Color(1.0f, 0.88f, 0.35f, 1f),
                        new Color(1.0f, 0.56f, 0.12f, 1f));
                    m.startSpeedMultiplier *= 1.15f;
                }
            }

            if (includeSmoke)
            {
                var glimSmoke = AssetDatabase.LoadAssetAtPath<GameObject>(PathGlimSmokePs);
                if (glimSmoke != null)
                {
                    var sp = (GameObject)PrefabUtility.InstantiatePrefab(glimSmoke);
                    sp.name = "FireSmokeWisps";
                    sp.transform.SetParent(parent, false);
                    sp.transform.localPosition = localPos + new Vector3(0f, 0.72f * fireScale, 0f);
                    sp.transform.localScale = Vector3.one * (0.42f * fireScale);
                    foreach (var smokePs in sp.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var sm = smokePs.main;
                        sm.scalingMode = ParticleSystemScalingMode.Hierarchy;
                        sm.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.7f);
                        sm.startSizeMultiplier *= 0.52f;
                        var col = sm.startColor.color;
                        col.a = Mathf.Min(col.a, 0.22f);
                        sm.startColor = col;
                        var em = smokePs.emission;
                        em.rateOverTimeMultiplier *= 0.28f;
                    }
                }
            }

            // Rising glowing sparks (always adds crisp animated energy to both campfire & forge!)
            var sparksGo = new GameObject("FireEmberSparks");
            sparksGo.transform.SetParent(parent, false);
            sparksGo.transform.localPosition = localPos + new Vector3(0f, 0.12f * fireScale, 0f);
            var spPs = sparksGo.AddComponent<ParticleSystem>();
            var main = spPs.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.95f * fireScale, 2.2f * fireScale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f * fireScale, 0.13f * fireScale);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.78f, 0.22f), new Color(1.0f, 0.36f, 0.06f));
            main.maxParticles = 36;
            var emission = spPs.emission;
            emission.rateOverTime = 16f;
            var shape = spPs.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.28f * fireScale;
            var sol = spPs.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var psRend = sparksGo.GetComponent<ParticleSystemRenderer>();
            if (fallbackFlameMat != null) psRend.sharedMaterial = fallbackFlameMat;

            return primaryPs != null ? primaryPs : spPs;
        }

        public static Material BuildSunlitCutoutMaterialFromPrefab(string prefabPath, string outMatPath, Color tint, float cutoff = 0.38f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return null;

            Texture baseTex = null;
            Texture normTex = null;
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    foreach (var p in new[] { "_BaseMaps", "_BaseMap", "_BaseColorMap", "_MainTex", "_Albedo" })
                        if (baseTex == null && m.HasProperty(p)) baseTex = m.GetTexture(p);
                    foreach (var p in new[] { "_NormalMap", "_BumpMap" })
                        if (normTex == null && m.HasProperty(p)) normTex = m.GetTexture(p);
                }
            }

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return null;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(outMatPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, outMatPath);
            }
            else mat.shader = urpLit;

            if (baseTex != null) mat.SetTexture("_BaseMap", baseTex);
            if (normTex != null)
            {
                mat.SetTexture("_BumpMap", normTex);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", cutoff);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_Smoothness", 0.14f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void UpgradeMaterialsIfNeeded(GameObject root)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null || root == null) return;

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    string shName = m.shader != null ? m.shader.name : string.Empty;
                    bool brokenOrHdrp = string.IsNullOrEmpty(shName)
                        || shName.Contains("Hidden/InternalErrorShader")
                        || shName.Contains("HDRP")
                        || shName.Contains("Shader_Prop")
                        || shName.Contains("S_MasterRoughness")
                        || (!shName.StartsWith("Universal Render Pipeline/") && !shName.StartsWith("Shader Graphs/"));

                    if (!brokenOrHdrp) continue;

                    Texture baseTex = null;
                    foreach (var p in new[] { "_BaseMap", "_BaseColorMap", "_BaseMaps", "_MainTex", "_Diffuse" })
                        if (baseTex == null && m.HasProperty(p)) baseTex = m.GetTexture(p);

                    Texture normTex = null;
                    foreach (var p in new[] { "_BumpMap", "_NormalMap" })
                        if (normTex == null && m.HasProperty(p)) normTex = m.GetTexture(p);

                    string safeName = $"Mat_SettleURP_{m.name.Replace(" ", "_")}";
                    string outPath = $"Assets/Art/Materials/{safeName}.mat";
                    var newMat = AssetDatabase.LoadAssetAtPath<Material>(outPath);
                    if (newMat == null)
                    {
                        newMat = new Material(urpLit);
                        AssetDatabase.CreateAsset(newMat, outPath);
                    }
                    else newMat.shader = urpLit;

                    if (baseTex != null) newMat.SetTexture("_BaseMap", baseTex);
                    if (normTex != null)
                    {
                        newMat.SetTexture("_BumpMap", normTex);
                        newMat.EnableKeyword("_NORMALMAP");
                    }
                    newMat.SetColor("_BaseColor", new Color(0.92f, 0.88f, 0.82f, 1f));
                    newMat.SetFloat("_Smoothness", 0.22f);
                    EditorUtility.SetDirty(newMat);
                    mats[i] = newMat;
                    dirty = true;
                }
                if (dirty) r.sharedMaterials = mats;
            }
        }

        /// <summary>
        /// Intentional, logically organized outdoor settlement landmarks & garden flora ONLY:
        /// - Stone Wishing Well (+ bucket beside it)
        /// - Bounty / Quest Notice Board along South entrance road
        /// - South Stone Entrance Archway & SE Lookout Watchtower
        /// - East Trade & Haulage Yard (Wagon + Horse Watering Trough beside hitch + Merchant Cart + Barrels)
        /// - Outdoor Tavern Table & Seating cleanly beside the Inn (ZERO books!)
        /// - Sparring Training Dummies right beside the Weapon Smithy
        /// - Freestanding Streetlamp Posts ONLY (SM_Stylized_Lamp_A — zero wall/ceiling lamps in dirt!)
        /// - Partial Rustic Perimeter Fence arcs (4 wide open roads N/S/E/W) + outer garden flora
        /// </summary>
        public static void BuildLivingCourtyard(Dictionary<string, Material> mats)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PathGlimWell) == null)
                return;

            var root = new GameObject("LivingFrontierSettlement").transform;

            // 1. SOUTHWEST VILLAGE WELL (with water bucket right next to it!)
            PlaceGrounded(root, PathGlimWell,    "CourtyardWishingWell", new Vector3(-6.8f, 0f, -12.4f), 25f, 1.05f, addBoxCollider: true);
            PlaceGrounded(root, PathGlimBucket,  "WellWaterBucket",      new Vector3(-5.2f, 0f, -11.7f), 35f, 1.15f);

            // 2. SOUTH ROAD ENTRANCE (Stone Archway, Bounty Board, Lookout Watchtower)
            PlaceGrounded(root, PathGlimWantedBoard, "FrontierBountyBoard", new Vector3(6.8f, 0f, -12.8f), -28f, 1.15f, addBoxCollider: true);
            var arch = PlaceGrounded(root, PathGlimArch, "SouthStoneArchway", new Vector3(0f, 0f, -24.0f), 90f, 1.15f, addBoxCollider: false);
            if (arch != null)
            {
                AddStaticPillarCollider(root, "ArchPillarL", new Vector3(-3.4f, 2.0f, -24.0f), new Vector3(1.4f, 4.0f, 1.5f));
                AddStaticPillarCollider(root, "ArchPillarR", new Vector3( 3.4f, 2.0f, -24.0f), new Vector3(1.4f, 4.0f, 1.5f));
            }
            PlaceGrounded(root, PathGlimWatchtower, "SouthEastWatchtower", new Vector3(12.2f, 0f, -16.2f), -32f, 1.05f, addBoxCollider: true);

            // 3. EAST HAULAGE & TRADE YARD (Wagon + Horse Watering Trough beside hitch + Handcart + Supply Barrels)
            PlaceGrounded(root, PathGlimWagon,       "SupplyWagon",         new Vector3(19.6f, 0f, -0.8f), -82f, 1.05f, addBoxCollider: true);
            PlaceGrounded(root, PathGlimHorseTrough, "HorseWateringTrough", new Vector3(19.2f, 0f,  3.8f), -12f, 1.15f, addBoxCollider: true);
            PlaceGrounded(root, PathDocksCart,       "MerchantHandcart",    new Vector3(17.8f, 0f, -10.2f), -135f, 0.90f, addBoxCollider: true);
            PlaceGrounded(root, PathGlimBarrel,      "TradeBarrelA",        new Vector3(17.2f, 0f,  1.2f), 15f, 1.02f, addBoxCollider: true);
            PlaceGrounded(root, PathGlimBarrel,      "TradeBarrelB",        new Vector3(18.1f, 0f,  0.6f), 65f, 0.94f);
            PlaceGrounded(root, PathGlimBox2,        "TradeSupplyBox",      new Vector3(17.0f, 0f, -2.2f), 22f, 1.12f, addBoxCollider: true);

            // 4. OUTDOOR TAVERN SEATING BESIDE THE INN (Clean bare timber table + chairs — ZERO books!)
            PlaceGrounded(root, PathGlimTableA, "InnPatioTable",  new Vector3( 6.8f, 0f, 11.4f),  90f, 0.95f, addBoxCollider: true);
            PlaceGrounded(root, PathGlimChair,  "InnPatioChair1", new Vector3( 5.3f, 0f, 11.4f),  90f, 0.95f);
            PlaceGrounded(root, PathGlimChair,  "InnPatioChair2", new Vector3( 8.3f, 0f, 11.4f), -90f, 0.95f);
            PlaceGrounded(root, PathGlimBench,  "InnPatioBench",  new Vector3( 6.8f, 0f, 10.1f),   0f, 1.15f);

            // 5. COZY CENTRAL BONFIRE SEATING (two rustic stools/benches angled neatly around the fire)
            PlaceGrounded(root, PathGlimBench, "FireBenchSW", new Vector3(-2.8f, 0f, -2.4f),  40f, 1.22f);
            PlaceGrounded(root, PathGlimBench, "FireBenchSE", new Vector3( 2.9f, 0f, -2.3f), -38f, 1.22f);

            // 6. WEAPON SMITHY SPARRING LANE (two combat training dummies cleanly aligned behind the Smithy)
            PlaceGrounded(root, PathMedDummy, "CombatTrainingDummy1", new Vector3(-16.8f, 0f,  1.2f), 85f, 1.02f, addBoxCollider: true);
            PlaceGrounded(root, PathMedDummy, "CombatTrainingDummy2", new Vector3(-16.8f, 0f, -1.6f), 78f, 1.00f, addBoxCollider: true);

            // 7. FREESTANDING WOODEN STREETLAMPS ONLY (SM_Stylized_Lamp_A — ZERO ground candelabras or wall sconces on dirt!)
            var lampPosts = new (Vector3 pos, float yaw, bool addLight)[]
            {
                (new Vector3(-4.8f, 0f, -22.2f),  15f, true),  // South Arch Left
                (new Vector3( 4.8f, 0f, -22.2f), 165f, true),  // South Arch Right
                (new Vector3(-6.2f, 0f,   8.2f), -18f, true),  // Inn Courtyard Left
                (new Vector3( 6.2f, 0f,   8.2f), 198f, true),  // Inn Courtyard Right
                (new Vector3(-9.5f, 0f,  -4.2f),  15f, false), // Blacksmith Yard
                (new Vector3(11.0f, 0f,  -7.8f), 165f, false), // South of Meat Grinder (unobstructed view!)
            };
            for (int i = 0; i < lampPosts.Length; i++)
            {
                var lp = lampPosts[i];
                PlaceGrounded(root, PathGlimLampPost, $"StreetLamp_{i}", lp.pos, lp.yaw, 1.08f, addBoxCollider: false);
                if (lp.addLight)
                {
                    var lg = new GameObject($"StreetLampGlow_{i}");
                    lg.transform.SetParent(root, false);
                    lg.transform.position = lp.pos + new Vector3(0f, 2.75f, 0f);
                    var pt = lg.AddComponent<Light>();
                    pt.type = LightType.Point;
                    pt.color = new Color(1.0f, 0.78f, 0.42f);
                    pt.intensity = 2.6f;
                    pt.range = 13f;
                    pt.shadows = LightShadows.None;
                }
            }

            // 8. PARTIAL RUSTIC PERIMETER FENCE ARCS (4 wide open roads at N, S, E, W)
            BuildFenceArc(root, radius: 24.0f, startDeg: 18f,  endDeg: 68f,  stepDeg: 6.4f); // NE arc
            BuildFenceArc(root, radius: 24.0f, startDeg: 112f, endDeg: 162f, stepDeg: 6.4f); // SE arc
            BuildFenceArc(root, radius: 24.0f, startDeg: 198f, endDeg: 248f, stepDeg: 6.4f); // SW arc
            BuildFenceArc(root, radius: 24.0f, startDeg: 292f, endDeg: 342f, stepDeg: 6.4f); // NW arc

            // 9. NATURAL OUTER-SETTLEMENT GARDEN FLORA (tucked cleanly against fences, well, and mossy logs)
            Material bushMat  = BuildSunlitCutoutMaterialFromPrefab(PathOniElephantBush, "Assets/Art/Materials/Mat_SunlitElephantBush.mat", new Color(0.46f, 0.78f, 0.24f, 1f), 0.35f);
            Material pampaMat = BuildSunlitCutoutMaterialFromPrefab(PathOniPampaGroup,   "Assets/Art/Materials/Mat_SunlitPampaReed.mat",   new Color(0.86f, 0.80f, 0.56f, 1f), 0.32f);

            var gardenRoot = new GameObject("SettlementGardenFlora").transform;
            gardenRoot.SetParent(root, false);

            var bushSpots = new (Vector3 pos, float yaw, float sc)[]
            {
                (new Vector3(-8.5f, 0f, -13.6f),  42f, 0.28f),
                (new Vector3(11.2f, 0f, -18.5f), 120f, 0.34f),
                (new Vector3(-20.2f, 0f, -12.0f), 205f, 0.36f),
                (new Vector3( 21.2f, 0f,  11.0f),  55f, 0.32f),
                (new Vector3(-20.8f, 0f,   5.5f), 160f, 0.30f),
            };
            for (int i = 0; i < bushSpots.Length; i++)
                PlaceGrounded(gardenRoot, PathOniElephantBush, $"GardenBush_{i}", bushSpots[i].pos, bushSpots[i].yaw, bushSpots[i].sc, false, true, bushMat);

            var pampaSpots = new (Vector3 pos, float yaw, float sc)[]
            {
                (new Vector3(-5.8f, 0f, -21.8f),  12f, 0.90f),
                (new Vector3( 6.0f, 0f, -21.8f),  88f, 0.98f),
                (new Vector3(-8.2f, 0f, -11.4f),  45f, 0.80f),
                (new Vector3(13.8f, 0f, -21.2f), 140f, 0.95f),
            };
            for (int i = 0; i < pampaSpots.Length; i++)
                PlaceGrounded(gardenRoot, PathOniPampaGroup, $"GardenPampa_{i}", pampaSpots[i].pos, pampaSpots[i].yaw, pampaSpots[i].sc, false, true, pampaMat);

            var mushSpots = new (string path, Vector3 pos, float yaw, float sc)[]
            {
                (PathWildMushRed,    new Vector3(-5.6f, 0f, -13.4f),  20f, 0.50f),
                (PathWildMushYellow, new Vector3(-8.2f, 0f, -13.0f),  75f, 0.38f),
                (PathOniMushroom,    new Vector3( 8.0f, 0f, -13.6f),  90f, 1.10f),
                (PathWildMushRed,    new Vector3(-19.2f, 0f, -10.8f), 15f, 0.56f),
                (PathWildMushBrown,  new Vector3( 19.2f, 0f, -14.8f),165f, 0.52f),
                (PathWildClovers04,  new Vector3(-6.4f, 0f, -10.6f),  15f, 0.85f),
                (PathWildClovers04,  new Vector3( 6.2f, 0f, -11.2f),  80f, 0.90f),
                (PathOniJadeLotus,   new Vector3(-7.8f, 0f, -13.6f),  30f, 1.75f),
            };
            for (int i = 0; i < mushSpots.Length; i++)
                PlaceGrounded(gardenRoot, mushSpots[i].path, $"GardenDetail_{i}", mushSpots[i].pos, mushSpots[i].yaw, mushSpots[i].sc);

            PlaceGrounded(gardenRoot, PathWildDeadTrunk04, "GardenMossyLogSW", new Vector3(-20.8f, 0f, -14.8f), 32f, 0.52f, addBoxCollider: true);
            PlaceGrounded(gardenRoot, PathWildDeadTrunk03, "GardenStumpNE",    new Vector3( 22.0f, 0f,  14.2f),-45f, 0.62f, addBoxCollider: true);
        }

        private static void BuildFenceArc(Transform parent, float radius, float startDeg, float endDeg, float stepDeg)
        {
            var fenceRoot = new GameObject($"FenceArc_{startDeg:F0}_{endDeg:F0}").transform;
            fenceRoot.SetParent(parent, false);
            int idx = 0;
            for (float deg = startDeg; deg <= endDeg; deg += stepDeg)
            {
                float rad = deg * Mathf.Deg2Rad;
                float x = Mathf.Sin(rad) * radius;
                float z = Mathf.Cos(rad) * radius;
                string path = (idx % 2 == 0) ? PathGlimFence1 : PathGlimFence2;
                PlaceGrounded(fenceRoot, path, $"Fence_{idx}", new Vector3(x, 0f, z), deg + 90f, 1.12f, addBoxCollider: true);
                idx++;
            }
        }

        private static void AddStaticPillarCollider(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }
    }
}
