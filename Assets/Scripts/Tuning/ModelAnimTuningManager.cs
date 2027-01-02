using System.Collections.Generic;
using Incremental.Player;
using Incremental.Progression;
using Incremental.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Tuning
{
    /// <summary>
    /// Auto-bootstrapped live model, proportion, equipment grip, and animation tuning manager.
    /// - Loads saved defaults from Resources/Tuning/ModelAnimTuning.json on startup.
    /// - Receives real-time updates from TuningLiveBridge (Web Slider Studio + Antigravity MCP).
    /// - Applies bone proportions cleanly in LateUpdate() AFTER Animator evaluation so animations never stomp scales.
    /// - Syncs both the live Hero and the Inventory Paperdoll Hero, plus live Boars, World Bosses, and Final Boss Boar.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class ModelAnimTuningManager : MonoBehaviour
    {
        public static ModelAnimTuningManager Instance { get; private set; }

        private static ModelAnimTuningData _current;
        public static ModelAnimTuningData Current
        {
            get
            {
                if (_current == null)
                    _current = ModelAnimTuningData.CreateDefault();
                return _current;
            }
        }

        private struct BaseTransformSnapshot
        {
            public Vector3 Pos;
            public Quaternion Rot;
            public Vector3 Scale;
        }

        private sealed class HeroRigCache
        {
            public Transform RootVisual;
            public Animator Animator;
            public HeroEquipmentVisuals Equipment;
            public Transform BackpackRoot;
            public Transform HeadArmorRoot;
            public Transform[] WeaponNodes;
            public Dictionary<HumanBodyBones, Transform> Bones = new Dictionary<HumanBodyBones, Transform>(24);
            public Dictionary<Transform, BaseTransformSnapshot> BaseTransforms = new Dictionary<Transform, BaseTransformSnapshot>(48);
        }

        private readonly List<HeroRigCache> _heroRigs = new List<HeroRigCache>(2);
        private float _rigRescanTimer;
        private int _appliedRevision = -1;
        private int _currentRevision = 0;

        public int AppliedRevision => _appliedRevision;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("BoarsTuningStudioRuntime");
            DontDestroyOnLoad(go);
            go.AddComponent<ModelAnimTuningManager>();
            go.AddComponent<TuningStudioStage>();
            go.AddComponent<TuningLiveBridge>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.runInBackground = true;
            LoadInitialFromResources();
        }

        private void Start()
        {
            ScanHeroRigs();
            ApplyNonBoneTuningNow();
        }

        public void LoadInitialFromResources()
        {
            var asset = Resources.Load<TextAsset>("Tuning/ModelAnimTuning");
            if (asset != null && !string.IsNullOrEmpty(asset.text))
            {
                try
                {
                    var parsed = JsonUtility.FromJson<ModelAnimTuningData>(asset.text);
                    if (parsed != null)
                    {
                        parsed.EnsureValid();
                        _current = parsed;
                        _currentRevision++;
                        return;
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[TuningStudio] Failed to parse Resources/Tuning/ModelAnimTuning.json: {ex.Message}");
                }
            }
            _current = ModelAnimTuningData.CreateDefault();
            _currentRevision++;
        }

        public void ApplyTuningJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var parsed = JsonUtility.FromJson<ModelAnimTuningData>(json);
                if (parsed == null) return;
                parsed.EnsureValid();
                ApplyTuning(parsed);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[TuningStudio] Invalid tuning JSON: {ex.Message}");
            }
        }

        public void ApplyTuning(ModelAnimTuningData data)
        {
            if (data == null) return;
            data.EnsureValid();
            _current = data;
            _currentRevision++;
            ApplyNonBoneTuningNow();
        }

        public void RefreshHeroRigCache()
        {
            ScanHeroRigs();
            ApplyNonBoneTuningNow();
        }

        private void Update()
        {
            _rigRescanTimer -= Time.unscaledDeltaTime;
            if (_rigRescanTimer <= 0f)
            {
                _rigRescanTimer = 1.5f;
                if (_heroRigs.Count == 0 || _heroRigs[0].Animator == null)
                    ScanHeroRigs();
            }

            if (_appliedRevision != _currentRevision)
                ApplyNonBoneTuningNow();
        }

        private void LateUpdate()
        {
            var data = Current;
            if (data == null) return;

            for (int i = 0; i < _heroRigs.Count; i++)
            {
                var rig = _heroRigs[i];
                if (rig == null || rig.Animator == null) continue;
                ApplyHeroProportionsAndEquipment(rig, data);
            }
        }

        private void ScanHeroRigs()
        {
            _heroRigs.Clear();

            var equips = FindObjectsByType<HeroEquipmentVisuals>(FindObjectsSortMode.None);
            for (int i = 0; i < equips.Length; i++)
            {
                var eq = equips[i];
                if (eq == null) continue;
                var anim = eq.GetComponentInChildren<Animator>(true);
                if (anim == null || !anim.isHuman) continue;

                var rig = new HeroRigCache
                {
                    RootVisual = anim.transform,
                    Animator = anim,
                    Equipment = eq,
                    BackpackRoot = eq.backpackRoot
                };

                CaptureBase(rig, rig.RootVisual);
                CaptureBase(rig, rig.BackpackRoot);

                // Find HeadArmorRoot if mounted under Head bone
                Transform headBone = anim.GetBoneTransform(HumanBodyBones.Head);
                if (headBone != null)
                {
                    Transform hr = headBone.Find("HeadArmorRoot");
                    if (hr != null)
                    {
                        rig.HeadArmorRoot = hr;
                        CaptureBase(rig, hr);
                    }
                }

                // Cache Humanoid bones we expose proportion sliders for
                HumanBodyBones[] trackedBones =
                {
                    HumanBodyBones.Hips,
                    HumanBodyBones.Spine,
                    HumanBodyBones.Chest,
                    HumanBodyBones.UpperChest,
                    HumanBodyBones.Neck,
                    HumanBodyBones.Head,
                    HumanBodyBones.LeftShoulder,
                    HumanBodyBones.RightShoulder,
                    HumanBodyBones.LeftUpperArm,
                    HumanBodyBones.RightUpperArm,
                    HumanBodyBones.LeftLowerArm,
                    HumanBodyBones.RightLowerArm,
                    HumanBodyBones.LeftHand,
                    HumanBodyBones.RightHand,
                    HumanBodyBones.LeftUpperLeg,
                    HumanBodyBones.RightUpperLeg,
                    HumanBodyBones.LeftLowerLeg,
                    HumanBodyBones.RightLowerLeg,
                    HumanBodyBones.LeftFoot,
                    HumanBodyBones.RightFoot
                };

                for (int b = 0; b < trackedBones.Length; b++)
                {
                    var bone = anim.GetBoneTransform(trackedBones[b]);
                    if (bone != null)
                    {
                        rig.Bones[trackedBones[b]] = bone;
                        CaptureBase(rig, bone);
                    }
                }

                // Cache all 14 hand weapon/tool GameObjects
                var weapons = new List<Transform>(16);
                void AddWeapon(GameObject go)
                {
                    if (go == null) return;
                    weapons.Add(go.transform);
                    CaptureBase(rig, go.transform);
                }

                AddWeapon(eq.toolStoneAxe);
                AddWeapon(eq.toolIronAxe);
                AddWeapon(eq.toolIronwoodCleaver);
                AddWeapon(eq.toolStormwoodWaraxe);
                AddWeapon(eq.toolWorldsplitterAxe);
                AddWeapon(eq.toolStonePickaxe);
                AddWeapon(eq.toolStormsteelPickaxe);
                AddWeapon(eq.weaponBoarClub);
                AddWeapon(eq.weaponStormguardMace);
                AddWeapon(eq.weaponWarhammer);
                AddWeapon(eq.weaponShortSword);
                AddWeapon(eq.weaponKnightSword);
                AddWeapon(eq.weaponBladeOfBoars);
                AddWeapon(eq.weaponDagger);
                AddWeapon(eq.weaponTorch);
                rig.WeaponNodes = weapons.ToArray();

                _heroRigs.Add(rig);
            }
        }

        private static void CaptureBase(HeroRigCache rig, Transform t)
        {
            if (t == null || rig.BaseTransforms.ContainsKey(t)) return;
            rig.BaseTransforms[t] = new BaseTransformSnapshot
            {
                Pos = t.localPosition,
                Rot = t.localRotation,
                Scale = t.localScale
            };
        }

        private static void ApplyHeroProportionsAndEquipment(HeroRigCache rig, ModelAnimTuningData data)
        {
            var p = data.heroProportions;
            var eq = data.equipment;

            // 1. Whole-hero root visual scale (Width X, Height Y, Depth Z * Overall)
            if (rig.RootVisual != null && rig.BaseTransforms.TryGetValue(rig.RootVisual, out var rootBase))
            {
                rig.RootVisual.localScale = new Vector3(
                    rootBase.Scale.x * p.overallScale * p.widthScale,
                    rootBase.Scale.y * p.overallScale * p.heightScale,
                    rootBase.Scale.z * p.overallScale * p.depthScale);
            }

            // 2. Bone proportion multipliers applied AFTER Animator evaluation!
            void SetBoneScale(HumanBodyBones boneId, Vector3 mult)
            {
                if (!rig.Bones.TryGetValue(boneId, out var bone) || bone == null) return;
                if (!rig.BaseTransforms.TryGetValue(bone, out var bSnap)) return;
                bone.localScale = Vector3.Scale(bSnap.Scale, mult);
            }

            SetBoneScale(HumanBodyBones.Hips, Vector3.one * p.hipsScale);
            SetBoneScale(HumanBodyBones.Chest, new Vector3(p.chestWidth, p.chestHeight, p.chestDepth));
            SetBoneScale(HumanBodyBones.Neck, Vector3.one * p.neckScale);
            SetBoneScale(HumanBodyBones.Head, Vector3.one * p.headScale);

            SetBoneScale(HumanBodyBones.LeftShoulder, new Vector3(p.shoulderWidth, 1f, 1f));
            SetBoneScale(HumanBodyBones.RightShoulder, new Vector3(p.shoulderWidth, 1f, 1f));
            SetBoneScale(HumanBodyBones.LeftUpperArm, Vector3.one * p.upperArmScale);
            SetBoneScale(HumanBodyBones.RightUpperArm, Vector3.one * p.upperArmScale);
            SetBoneScale(HumanBodyBones.LeftLowerArm, Vector3.one * p.forearmScale);
            SetBoneScale(HumanBodyBones.RightLowerArm, Vector3.one * p.forearmScale);
            SetBoneScale(HumanBodyBones.LeftHand, Vector3.one * p.handScale);
            SetBoneScale(HumanBodyBones.RightHand, Vector3.one * p.handScale);

            SetBoneScale(HumanBodyBones.LeftUpperLeg, Vector3.one * p.thighScale);
            SetBoneScale(HumanBodyBones.RightUpperLeg, Vector3.one * p.thighScale);
            SetBoneScale(HumanBodyBones.LeftLowerLeg, Vector3.one * p.calfScale);
            SetBoneScale(HumanBodyBones.RightLowerLeg, Vector3.one * p.calfScale);
            SetBoneScale(HumanBodyBones.LeftFoot, Vector3.one * p.footScale);
            SetBoneScale(HumanBodyBones.RightFoot, Vector3.one * p.footScale);

            // 3. Backpack transform offsets
            if (rig.BackpackRoot != null && rig.BaseTransforms.TryGetValue(rig.BackpackRoot, out var bpBase))
            {
                rig.BackpackRoot.localPosition = bpBase.Pos + new Vector3(eq.backpackPosX, eq.backpackPosY, eq.backpackPosZ);
                rig.BackpackRoot.localRotation = bpBase.Rot * Quaternion.Euler(eq.backpackRotX, eq.backpackRotY, eq.backpackRotZ);
                rig.BackpackRoot.localScale = bpBase.Scale * Mathf.Max(0.1f, eq.backpackScale);
            }

            // 4. Helmet / HeadArmorRoot transform offsets
            if (rig.HeadArmorRoot != null && rig.BaseTransforms.TryGetValue(rig.HeadArmorRoot, out var hmBase))
            {
                rig.HeadArmorRoot.localPosition = hmBase.Pos + new Vector3(eq.helmetPosX, eq.helmetPosY, eq.helmetPosZ);
                rig.HeadArmorRoot.localRotation = hmBase.Rot * Quaternion.Euler(eq.helmetRotX, eq.helmetRotY, eq.helmetRotZ);
                rig.HeadArmorRoot.localScale = hmBase.Scale * Mathf.Max(0.1f, eq.helmetScale);
            }

            // 5. Hand Weapons & Tools grip offsets (active global offset + saved per-weapon override)
            if (rig.WeaponNodes != null)
            {
                Vector3 globalPos = new Vector3(eq.weaponPosX, eq.weaponPosY, eq.weaponPosZ);
                Quaternion globalRot = Quaternion.Euler(eq.weaponRotX, eq.weaponRotY, eq.weaponRotZ);
                float globalScale = Mathf.Max(0.1f, eq.weaponScale);

                for (int w = 0; w < rig.WeaponNodes.Length; w++)
                {
                    var wt = rig.WeaponNodes[w];
                    if (wt == null || !rig.BaseTransforms.TryGetValue(wt, out var wBase)) continue;

                    var ov = data.FindWeaponOverride(wt.name);
                    Vector3 posOff = globalPos;
                    Quaternion rotOff = globalRot;
                    float scaleMult = globalScale;

                    if (ov != null)
                    {
                        posOff += new Vector3(ov.posX, ov.posY, ov.posZ);
                        rotOff *= Quaternion.Euler(ov.rotX, ov.rotY, ov.rotZ);
                        scaleMult *= Mathf.Max(0.1f, ov.scale);
                    }

                    wt.localPosition = wBase.Pos + posOff;
                    wt.localRotation = wBase.Rot * rotOff;
                    wt.localScale = wBase.Scale * scaleMult;
                }
            }
        }

        private void ApplyNonBoneTuningNow()
        {
            _appliedRevision = _currentRevision;
            var data = Current;
            if (data == null) return;

            // 1. Apply BoarEvolution tier scales/colors & refresh live Boars
            if (data.boars != null && data.boars.tiers != null)
            {
                int count = Mathf.Min(BoarEvolution.Tiers.Length, data.boars.tiers.Count);
                for (int i = 0; i < count; i++)
                {
                    var t = data.boars.tiers[i];
                    if (t == null) continue;
                    var evo = BoarEvolution.Tiers[i];
                    evo.VisualScale = Mathf.Clamp(t.visualScale, 0.2f, 5.0f);
                    evo.Tint = new Color(t.tintR, t.tintG, t.tintB, 1f);
                    evo.Smoothness = Mathf.Clamp01(t.smoothness);
                    BoarEvolution.Tiers[i] = evo;
                }
            }

            BoarEntity.ApplyLiveTuningToAllBoars(data.boars);

            // 2. Apply World Boss & Final Boss Boar live tuning
            WorldBossEntity.ApplyLiveTuningToAllWorldBosses(data.bosses);
            FinalBossBoar.ApplyLiveTuningToActiveBoss(data.bosses);

            // 3. Notify Studio Stage so showcase boar/boss & camera update immediately
            TuningStudioStage.Instance?.ApplyLiveTuning(data);
        }

        public string GetActiveWeaponKey()
        {
            for (int i = 0; i < _heroRigs.Count; i++)
            {
                var rig = _heroRigs[i];
                if (rig == null || rig.Equipment == null || rig.Equipment.isPaperdollPreview) continue;
                if (rig.WeaponNodes == null) continue;
                for (int w = 0; w < rig.WeaponNodes.Length; w++)
                {
                    var wt = rig.WeaponNodes[w];
                    if (wt != null && wt.gameObject.activeSelf)
                        return wt.name;
                }
            }
            return "Unarmed";
        }
    }
}
