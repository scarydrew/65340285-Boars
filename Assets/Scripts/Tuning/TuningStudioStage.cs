using System;
using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using Incremental.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incremental.Tuning
{
    /// <summary>
    /// Press [F2] (or toggle from the Web Slider Studio) to enter Studio Showcase Mode:
    /// - Smooth dedicated turntable orbit camera around the Hero (drag with right mouse / scroll wheel OR Web UI sliders).
    /// - Force-loop ANY Hero animation (Idle, Walk, Run, Sprint, Jump, WeaponSwing 1/2/3, Punch, Carry, Pickup, Toss).
    /// - Non-destructively preview ANY weapon, tool, helmet, backpack, or armor tier without modifying your save file.
    /// - Spawn a live Showcase Boar (T1..T5) or World Boss right beside the Hero for side-by-side scale & anim checks!
    /// - Live Slow-Mo & Pause/Freeze Frame.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class TuningStudioStage : MonoBehaviour
    {
        public static TuningStudioStage Instance { get; private set; }

        public bool IsStudioActive { get; private set; }
        public string ForcedHeroAnim { get; private set; } = "Live";
        public string ShowcaseCreatureKey { get; private set; } = "None";
        public string ShowcaseCreatureAnim { get; private set; } = "Idle";

        private Camera _studioCam;
        private Transform _heroTransform;
        private PlayerProceduralAnim _heroAnim;
        private HeroEquipmentVisuals _heroEquip;
        private GameObject _showcaseInstance;
        private Animator _showcaseAnimator;
        private int _showcaseBoarTier = 1;
        private string _showcaseBossKey = "";
        private Vector3 _showcaseBaseScale = Vector3.one;

        private float _savedTimeScale = 1f;
        private bool _hasSavedTimeScale;
        private float _camYaw = -24f;
        private float _camPitch = 14f;
        private float _camDistance = 3.8f;
        private float _camHeight = 1.15f;
        private float _showcaseDist = 2.4f;
        private float _showcaseYaw = 155f;

        private GUIStyle _badgeStyle;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            DespawnShowcaseCreature();
            if (_studioCam != null) Destroy(_studioCam.gameObject);
            if (_hasSavedTimeScale) Time.timeScale = _savedTimeScale;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f2Key.wasPressedThisFrame)
                SetStudioActive(!IsStudioActive);

            if (!IsStudioActive) return;

            ResolveHeroRefs();
            UpdateStudioTimeScale();
            HandleMouseOrbit();
            UpdateStudioCamera();
            UpdateShowcasePlacementAndTuning();
        }

        public void SetStudioActive(bool active)
        {
            if (IsStudioActive == active) return;
            IsStudioActive = active;

            ResolveHeroRefs();

            if (active)
            {
                _savedTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
                _hasSavedTimeScale = true;
                EnsureStudioCamera();
                if (_studioCam != null) _studioCam.enabled = true;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                ApplyLiveTuning(ModelAnimTuningManager.Current);
            }
            else
            {
                if (_studioCam != null) _studioCam.enabled = false;
                SetForcedHeroAnim("Live");
                ClearPreviewGear();
                DespawnShowcaseCreature();
                if (_hasSavedTimeScale)
                {
                    Time.timeScale = _savedTimeScale;
                    _hasSavedTimeScale = false;
                }
            }
        }

        public void ApplyLiveTuning(ModelAnimTuningData data)
        {
            if (data == null || data.studio == null) return;
            _camYaw = data.studio.cameraYaw;
            _camPitch = Mathf.Clamp(data.studio.cameraPitch, -25f, 75f);
            _camDistance = Mathf.Clamp(data.studio.cameraDistance, 1.2f, 18f);
            _camHeight = Mathf.Clamp(data.studio.cameraHeightOffset, 0.2f, 4.0f);
            _showcaseDist = Mathf.Clamp(data.studio.showcaseDistance, 1.0f, 8.0f);
            _showcaseYaw = data.studio.showcaseYawOffset;

            if (IsStudioActive)
                UpdateStudioTimeScale();
        }

        public void SetForcedHeroAnim(string animName)
        {
            ForcedHeroAnim = string.IsNullOrEmpty(animName) ? "Live" : animName;
            ResolveHeroRefs();
            if (_heroAnim != null)
                _heroAnim.SetStudioForcedAnim(ForcedHeroAnim);
        }

        public void TriggerHeroOneShot(string actionName)
        {
            ResolveHeroRefs();
            if (_heroAnim == null) return;
            switch (actionName)
            {
                case "Punch":
                    _heroAnim.TriggerSwing(0.32f, string.Empty);
                    break;
                case "WeaponSwing":
                    string activeWep = ModelAnimTuningManager.Instance != null ? ModelAnimTuningManager.Instance.GetActiveWeaponKey() : "";
                    string gearId = MapWeaponNodeToGearId(activeWep);
                    _heroAnim.TriggerSwing(0.45f, string.IsNullOrEmpty(gearId) ? GearCatalog.BladeOfBoars : gearId);
                    break;
                case "Pickup":
                    _heroAnim.TriggerPickupAnim();
                    break;
                case "Toss":
                    _heroAnim.TriggerTossAnim();
                    break;
                case "LandSquash":
                    _heroAnim.TriggerLandSquash();
                    break;
            }
        }

        public void SetPreviewGear(string weaponGearId, string headGearId, string armorTierStr, string backpackGearId)
        {
            ResolveHeroRefs();
            if (_heroEquip == null) return;

            int armorTier = 0;
            int.TryParse(armorTierStr, out armorTier);
            _heroEquip.SetStudioPreviewOverride(true, weaponGearId, headGearId, armorTier, backpackGearId);
            ModelAnimTuningManager.Instance?.RefreshHeroRigCache();
        }

        public void ClearPreviewGear()
        {
            ResolveHeroRefs();
            if (_heroEquip != null)
                _heroEquip.ClearStudioPreviewOverride();
        }

        public void SpawnShowcaseCreature(string creatureKey, string animName = "Idle")
        {
            ShowcaseCreatureKey = string.IsNullOrEmpty(creatureKey) ? "None" : creatureKey;
            ShowcaseCreatureAnim = string.IsNullOrEmpty(animName) ? "Idle" : animName;

            DespawnShowcaseCreature();
            if (ShowcaseCreatureKey == "None") return;

            ResolveHeroRefs();
            var spawner = WorldSpawner.Instance;
            if (spawner == null || _heroTransform == null) return;

            GameObject prefab = null;
            _showcaseBoarTier = 0;
            _showcaseBossKey = "";

            if (ShowcaseCreatureKey.StartsWith("Boar_T", StringComparison.OrdinalIgnoreCase))
            {
                if (int.TryParse(ShowcaseCreatureKey.Substring(6), out int tier))
                    _showcaseBoarTier = Mathf.Clamp(tier, 1, 5);
                else
                    _showcaseBoarTier = 1;
                prefab = spawner.boarPrefab;
            }
            else if (spawner.worldBossPrefabs != null)
            {
                int bossIdx = ShowcaseCreatureKey switch
                {
                    "Boss_Werewolf" => 0,
                    "Boss_Orc" => 1,
                    "Boss_Cyclops" => 2,
                    "Boss_Hydra" => 3,
                    "Boss_DemonLord" => 4,
                    _ => -1
                };
                if (bossIdx >= 0 && bossIdx < spawner.worldBossPrefabs.Length)
                {
                    prefab = spawner.worldBossPrefabs[bossIdx];
                    _showcaseBossKey = ShowcaseCreatureKey.Substring(5);
                }
            }

            if (prefab == null) return;

            _showcaseInstance = Instantiate(prefab);
            _showcaseInstance.name = $"TuningShowcase_{ShowcaseCreatureKey}";

            // Disable gameplay AI & colliders so showcase creature is a pure visual mannequin!
            foreach (var mb in _showcaseInstance.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb is BoarEntity || mb is WorldBossEntity || mb is FinalBossBoar || mb is HitTargetBase)
                    mb.enabled = false;
            }
            foreach (var col in _showcaseInstance.GetComponentsInChildren<Collider>(true))
                col.enabled = false;

            _showcaseBaseScale = _showcaseInstance.transform.localScale;
            _showcaseAnimator = _showcaseInstance.GetComponentInChildren<Animator>(true);
            if (_showcaseAnimator != null)
            {
                _showcaseAnimator.enabled = true;
                _showcaseAnimator.applyRootMotion = false;
                _showcaseAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            UpdateShowcasePlacementAndTuning();
            PlayShowcaseAnim(ShowcaseCreatureAnim);
        }

        public void PlayShowcaseAnim(string animName)
        {
            ShowcaseCreatureAnim = string.IsNullOrEmpty(animName) ? "Idle" : animName;
            if (_showcaseAnimator == null || !_showcaseAnimator.enabled) return;

            string[] candidates = ShowcaseCreatureAnim switch
            {
                "Walk" => new[] { "Walking", "walk", "Walk" },
                "Run" => new[] { "Run", "run", "Walking", "walk" },
                "Attack" => new[] { "Attack_Charge_Gore", "clawsAttack2HitCombo", "Attack1", "rightHandAttack", "Bite3HitCombo", "SwordAttack1" },
                "Attack2" => new[] { "Attack_Bite_Forward_Lunge_Tear", "jumpBiteAttack", "2HitComboA", "2fistsCrushAttack", "RoarSpreadToxicBreath", "WhipAttack" },
                "GetHit" => new[] { "Get_Hit", "getHit1", "GetHit", "GetHitFront1", "GetHit1" },
                "Death" => new[] { "Dying", "death", "Death" },
                _ => new[] { "Idle", "idleBreathe", "IdleCombat", "idleLookAround", "IdleBreathe", "IdleNormal" }
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                int h = Animator.StringToHash(candidates[i]);
                if (_showcaseAnimator.HasState(0, h))
                {
                    _showcaseAnimator.CrossFade(h, 0.08f, 0, 0f);
                    return;
                }
            }
        }

        public void DespawnShowcaseCreature()
        {
            if (_showcaseInstance != null)
            {
                Destroy(_showcaseInstance);
                _showcaseInstance = null;
                _showcaseAnimator = null;
            }
            _showcaseBoarTier = 0;
            _showcaseBossKey = "";
        }

        private void UpdateShowcasePlacementAndTuning()
        {
            if (_showcaseInstance == null || _heroTransform == null) return;

            Vector3 right = _heroTransform.right;
            Vector3 fwd = _heroTransform.forward;
            Vector3 targetPos = _heroTransform.position + right * _showcaseDist + fwd * 0.45f;
            targetPos = WorldSpawner.SampleGroundPosition(targetPos);
            _showcaseInstance.transform.position = targetPos;
            _showcaseInstance.transform.rotation = _heroTransform.rotation * Quaternion.Euler(0f, _showcaseYaw, 0f);

            var data = ModelAnimTuningManager.Current;
            if (_showcaseBoarTier > 0)
            {
                var tierCfg = data.GetBoarTier(_showcaseBoarTier);
                if (tierCfg != null)
                {
                    _showcaseInstance.transform.localScale = new Vector3(
                        _showcaseBaseScale.x * tierCfg.visualScale * tierCfg.widthX,
                        _showcaseBaseScale.y * tierCfg.visualScale * tierCfg.heightY,
                        _showcaseBaseScale.z * tierCfg.visualScale * tierCfg.lengthZ);

                    // Apply live tier material tint/smoothness
                    var evo = BoarEvolution.GetTierByIndex(_showcaseBoarTier);
                    var rends = _showcaseInstance.GetComponentsInChildren<Renderer>(true);
                    if (rends.Length > 0 && rends[0].sharedMaterial != null)
                    {
                        var mat = BoarEntity.GetOrCreateTierMaterial(rends[0].sharedMaterial, evo, false);
                        if (mat != null)
                        {
                            BoarEntity.UpdateCachedTierMaterialVisuals(_showcaseBoarTier, tierCfg);
                            for (int i = 0; i < rends.Length; i++)
                                if (rends[i] != null) rends[i].sharedMaterial = mat;
                        }
                    }
                }
                if (_showcaseAnimator != null)
                    _showcaseAnimator.speed = Mathf.Clamp(data.boars.globalAnimSpeed, 0.05f, 4.0f);
            }
            else if (!string.IsNullOrEmpty(_showcaseBossKey))
            {
                float s = _showcaseBossKey switch
                {
                    "Werewolf" => data.bosses.werewolfScale,
                    "Orc" => data.bosses.orcScale,
                    "Cyclops" => data.bosses.cyclopsScale,
                    "Hydra" => data.bosses.hydraScale,
                    "DemonLord" => data.bosses.demonLordScale,
                    _ => 1.2f
                };
                _showcaseInstance.transform.localScale = Vector3.one * Mathf.Clamp(s, 0.2f, 5.0f);
                if (_showcaseAnimator != null)
                    _showcaseAnimator.speed = Mathf.Clamp(data.bosses.worldBossAnimSpeed, 0.05f, 4.0f);
            }
        }

        private void ResolveHeroRefs()
        {
            if (_heroTransform != null && _heroAnim != null && _heroEquip != null) return;
            var tpc = FindFirstObjectByType<ThirdPersonController>();
            if (tpc != null)
            {
                _heroTransform = tpc.transform;
                _heroAnim = tpc.GetComponent<PlayerProceduralAnim>();
                _heroEquip = tpc.GetComponent<HeroEquipmentVisuals>();
            }
        }

        private void EnsureStudioCamera()
        {
            if (_studioCam != null) return;
            var camGo = new GameObject("TuningStudioOrbitCamera");
            DontDestroyOnLoad(camGo);
            _studioCam = camGo.AddComponent<Camera>();
            _studioCam.depth = 20f;
            _studioCam.fieldOfView = 36f;
            _studioCam.nearClipPlane = 0.08f;
            _studioCam.farClipPlane = 400f;
            _studioCam.enabled = false;
        }

        private void UpdateStudioTimeScale()
        {
            var s = ModelAnimTuningManager.Current.studio;
            Time.timeScale = s.paused ? 0f : Mathf.Clamp(s.timeScale, 0.05f, 3.0f);
        }

        private void HandleMouseOrbit()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                _camYaw += delta.x * 0.35f;
                _camPitch = Mathf.Clamp(_camPitch - delta.y * 0.25f, -20f, 70f);
                ModelAnimTuningManager.Current.studio.cameraYaw = _camYaw;
                ModelAnimTuningManager.Current.studio.cameraPitch = _camPitch;
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _camDistance = Mathf.Clamp(_camDistance - Mathf.Sign(scroll) * 0.35f, 1.4f, 14f);
                ModelAnimTuningManager.Current.studio.cameraDistance = _camDistance;
            }
        }

        private void UpdateStudioCamera()
        {
            if (_studioCam == null || _heroTransform == null) return;

            Vector3 pivot = _heroTransform.position + Vector3.up * _camHeight;
            if (_showcaseInstance != null)
                pivot = Vector3.Lerp(pivot, _showcaseInstance.transform.position + Vector3.up * _camHeight, 0.35f);

            Quaternion rot = Quaternion.Euler(_camPitch, _heroTransform.eulerAngles.y + 180f + _camYaw, 0f);
            Vector3 offset = rot * (Vector3.back * _camDistance);
            _studioCam.transform.position = pivot + offset;
            _studioCam.transform.LookAt(pivot);
        }

        private void OnGUI()
        {
            if (!IsStudioActive) return;
            if (_badgeStyle == null)
            {
                _badgeStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _badgeStyle.normal.textColor = new Color(0.75f, 0.96f, 1.0f);
            }

            string text = $"TUNING STUDIO [F2 to Exit]  |  Anim: {ForcedHeroAnim}  |  RMB Drag = Orbit, Scroll = Zoom";
            GUI.Box(new Rect(14, 14, 540, 28), text, _badgeStyle);
        }

        private static string MapWeaponNodeToGearId(string nodeName)
        {
            return nodeName switch
            {
                "Tool_StoneAxe" => GearCatalog.StoneAxe,
                "Tool_IronAxe" => GearCatalog.IronAxe,
                "Tool_IronwoodCleaver" => GearCatalog.IronwoodHatchet,
                "Tool_StormwoodWaraxe" => GearCatalog.StormwoodWaraxe,
                "Tool_WorldsplitterAxe" => GearCatalog.WorldsplitterAxe,
                "Tool_StonePickaxe" => GearCatalog.StonePickaxe,
                "Tool_StormsteelPickaxe" => GearCatalog.SteelPickaxe,
                "Weapon_BoarClub" => GearCatalog.BoarBoneClub,
                "Weapon_StormguardMace" => GearCatalog.StormguardMace,
                "Weapon_Warhammer" => GearCatalog.CrusaderHammer,
                "Weapon_ShortSword" => GearCatalog.MilitiaSword,
                "Weapon_KnightSword" => GearCatalog.KnightGreatsword,
                "Weapon_BladeOfBoars" => GearCatalog.BladeOfBoars,
                "Weapon_Dagger" => GearCatalog.FlintKnife,
                _ => string.Empty
            };
        }
    }
}
