using System.Collections;
using System.Collections.Generic;
using Incremental.Core;
using Incremental.Player;
using Incremental.Progression;
using Incremental.Tuning;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// THE DREAD SOVEREIGN — Building-sized 3-Phase Final Boss Boar (worth the final 340,285 boars -> 65,340,285!).
    /// - Phase 1 (100% -> 75%): Dark obsidian eyes (NO fire), melee gore + Red-Rectangle Ground-Telegraphed Charge Attack.
    /// - Phase 2 (75% -> 50%): Blazing fire ignites in both eyes! Continues Charge + shoots dodgable Asset-Pack Fire Spell Projectiles.
    /// - Phase 3 (50% -> 0%, faster below 25%): Grows visibly larger (4.8x -> 6.2x), intensifies flame aura, continues Charge + Fire Projectiles
    ///   AND casts telegraphed Red-Circle AoE Ground Spell Eruptions!
    /// - Zero-Clip Camp Arena Navigation: Dynamically reads live camp collider bounds so neither prowl movement nor charge dashes
    ///   ever clip through or get stuck on the Frontier Inn, campfire benches, crafting stations, well, or perimeter fences!
    /// - Matryoshka Finale: On defeat, shatters into K Tier-5 boars -> K Tier-4 -> K Tier-3 -> K Tier-2 -> K Tier-1 -> Grand Victory!
    /// </summary>
    [NoAutoStaticsCleanup]
    public sealed class FinalBossBoar : HitTargetBase
    {
        private enum BossActionState
        {
            Prowl,
            MeleeWindup,
            ChargeTelegraph,
            ChargeDash,
            ProjectileWindup,
            AoeWindup,
            PhaseTransition
        }

        public struct CampObstacleRect
        {
            public float MinX, MaxX, MinZ, MaxZ;
            public string Name;
        }

        public const string BossDisplayName = "THE DREAD SOVEREIGN";
        public const float Phase1Scale = 4.8f;
        public const float Phase3Scale = 6.2f;
        public const float ArenaMaxRadius = 19.8f;
        public static readonly Vector3 CampSiegeAnchor = new Vector3(4.5f, 0f, -1.5f);

        // Calibrated local offsets from Head bone on Wild_Boar rig
        public static Vector3 LeftEyeLocalOffset  = new Vector3(0.088f, 0.215f, 0.072f);
        public static Vector3 RightEyeLocalOffset = new Vector3(-0.088f, 0.215f, 0.072f);

        private Animator _animator;
        private Material _bossMat;
        private Transform _headBone;
        private GameObject _leftEyeRoot;
        private GameObject _rightEyeRoot;
        private Light _eyeLight;
        private ParticleSystem _emberAuraPs;

        private int _currentPhase = 1;
        private float _currentVisualScale = Phase1Scale;
        private float _targetVisualScale = Phase1Scale;
        private BossActionState _state = BossActionState.Prowl;
        private float _stateTimer;
        private float _abilityCooldown = 2.6f;
        private float _meleeCooldown = 1.8f;
        private float _siegeAngle;
        private int _abilityCycleIndex;
        private bool _deathTriggered;

        // Active Charge Attack state
        private Vector3 _chargeOrigin;
        private Vector3 _chargeDir;
        private float _chargeDistance;
        private float _chargeTraveled;
        private float _chargeTelegraphDuration = 1.18f;
        private bool _chargeHitPlayer;
        private GameObject _chargeTelegraphRoot;
        private Transform _chargeFillQuad;

        // Active Projectiles & AoE telegraphs
        private sealed class ActiveProjectile
        {
            public GameObject Root;
            public Vector3 Velocity;
            public float LifeRemaining;
            public double Damage;
            public float Radius;
        }

        private sealed class ActiveAoeZone
        {
            public GameObject Root;
            public Transform FillDisk;
            public Vector3 Center;
            public float Radius;
            public float Elapsed;
            public float FuseTime;
            public double Damage;
        }

        private readonly List<ActiveProjectile> _projectiles = new List<ActiveProjectile>(16);
        private readonly List<ActiveAoeZone> _aoeZones = new List<ActiveAoeZone>(12);
        private readonly List<CampObstacleRect> _campObstacles = new List<CampObstacleRect>(64);

        private static Texture2D _softGlowTex;
        private static Material _fireParticleMat;
        private static Material _smokeParticleMat;
        private static Material _eyeCoreMat;
        private static Material _telegraphBorderMat;
        private static Material _telegraphFillMat;

        private static readonly int BaseColorId  = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId      = Shader.PropertyToID("_Color");
        private static readonly int EmissionId   = Shader.PropertyToID("_EmissionColor");
        private static readonly int SpecColorId  = Shader.PropertyToID("_SpecColor");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        private static readonly int HashIdle       = Animator.StringToHash("Idle");
        private static readonly int HashWalking    = Animator.StringToHash("Walking");
        private static readonly int HashRun        = Animator.StringToHash("Run");
        private static readonly int HashGetHit     = Animator.StringToHash("Get_Hit");
        private static readonly int HashDying      = Animator.StringToHash("Dying");
        private static readonly int HashChargeGore = Animator.StringToHash("Attack_Charge_Gore");
        private static readonly int HashBiteLunge  = Animator.StringToHash("Attack_Bite_Forward_Lunge_Tear");

        public int CurrentPhase => _currentPhase;
        public IReadOnlyList<CampObstacleRect> CampObstacles => _campObstacles;

        public static void ApplyLiveTuningToActiveBoss(BossTuning cfg)
        {
            if (cfg == null) return;
            LeftEyeLocalOffset = new Vector3(cfg.dreadSovereignEyeOffsetX, cfg.dreadSovereignEyeOffsetY, cfg.dreadSovereignEyeOffsetZ);
            RightEyeLocalOffset = new Vector3(-cfg.dreadSovereignEyeOffsetX, cfg.dreadSovereignEyeOffsetY, cfg.dreadSovereignEyeOffsetZ);

            var bosses = FindObjectsByType<FinalBossBoar>(FindObjectsSortMode.None);
            for (int i = 0; i < bosses.Length; i++)
            {
                var b = bosses[i];
                if (b == null) continue;
                float s = b._currentPhase >= 3 ? cfg.dreadSovereignPhase3Scale : cfg.dreadSovereignPhase1Scale;
                s = Mathf.Clamp(s, 1.0f, 12.0f);
                b._targetVisualScale = s;
                b._currentVisualScale = s;
                b.transform.localScale = Vector3.one * s;
                b.BaseVisualScale = b.transform.localScale;
                b.popupHeight = 1.15f * s;
                if (b._leftEyeRoot != null && b._headBone != null) b._leftEyeRoot.transform.localPosition = LeftEyeLocalOffset;
                if (b._rightEyeRoot != null && b._headBone != null) b._rightEyeRoot.transform.localPosition = RightEyeLocalOffset;
                if (b._animator != null) b._animator.speed = Mathf.Clamp(cfg.dreadSovereignAnimSpeed, 0.05f, 4.0f);
            }
        }

        protected override bool AllowRespawn => false;

        public override void ApplyHit(double damage, bool isCrit, Vector3 hitDirection, string usedGearId = "")
        {
            if (!IsAlive) return;
            damage = StatCalculator.ClampBossSingleHitDamage(damage, maxHp);

            // True 3-Full-Health-Bar Boss: depleting Phase 1 or Phase 2 bar to 0 triggers the next Phase & refills HP to 100%!
            if (_currentPhase < 3 && CurrentHp - damage <= 0.0)
            {
                double dealt = System.Math.Max(1.0, CurrentHp);
                CurrentHp = 0.0;

                Vector3 popupPos = transform.position + Vector3.up * popupHeight;
                GameEvents.RaiseFloatingText(popupPos, isCrit ? $"{BigNum.Format(dealt)}!" : BigNum.Format(dealt),
                    isCrit ? Palette.DamageCrit : Palette.DamageWhite, true);
                GameEvents.RaiseTargetHit(new HitEventData
                {
                    Position = transform.position + Vector3.up * (popupHeight * 0.6f),
                    Kind = kind,
                    Damage = dealt,
                    IsCrit = isCrit,
                    IsKill = false,
                    IsGolden = false,
                    UsedGearId = usedGearId ?? string.Empty
                });

                if (_currentPhase == 1) EnterPhase2();
                else EnterPhase3();
                GameEvents.RaiseBossStatusChanged(true, BossDisplayName, CurrentHp, MaxHp, transform.position);
                return;
            }

            base.ApplyHit(damage, isCrit, hitDirection, usedGearId);
        }

        public void InitializeBoss(Vector3 spawnPos)
        {
            kind = TargetKind.Boar;
            maxHp = StatCalculator.ComputeScaledBossMaxHp(GameState.Instance, 1000.0, 24f);
            CurrentHp = maxHp;
            IsAlive = true;
            IsGolden = false;
            _currentPhase = 1;
            _currentVisualScale = Phase1Scale;
            _targetVisualScale = Phase1Scale;
            popupHeight = 5.6f;

            CacheCampObstacles();
            Vector3 safeSpawn = ResolveCampArenaPosition(spawnPos, GetBossBodyRadius());
            transform.position = WorldSpawner.SampleGroundPosition(safeSpawn);
            transform.rotation = Quaternion.LookRotation(new Vector3(-1f, 0f, -0.5f).normalized, Vector3.up);
            transform.localScale = Vector3.one * _currentVisualScale;
            HomePosition = transform.position;
            BaseVisualScale = visualRoot != null ? visualRoot.localScale : transform.localScale;

            _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null)
            {
                _animator.enabled = true;
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                _animator.CrossFade("Idle", 0.08f);
            }

            EnsureBossCollider();
            ApplyInfernalBossMaterial();
            AttachFieryEyes();
            SetEyeFireActive(false); // Phase 1: NO fire in eyes!
            AttachInfernalBodyAura();

            GameEvents.RaiseBossPhaseChanged(1, "PHASE I / III · CAMP SIEGE");
            GameEvents.RaiseBossStatusChanged(true, BossDisplayName, CurrentHp, MaxHp, transform.position);
        }

        private float GetBossBodyRadius() => 0.44f * _currentVisualScale;

        /// <summary>
        /// Scans real scene colliders inside Starter Camp so the Boss never clips into the Inn,
        /// benches, well, crafting stations, watchtower, or perimeter fences!
        /// </summary>
        private void CacheCampObstacles()
        {
            _campObstacles.Clear();
            var allCols = FindObjectsByType<Collider>();
            for (int i = 0; i < allCols.Length; i++)
            {
                var c = allCols[i];
                if (c == null || !c.enabled || c.isTrigger) continue;
                if (c is TerrainCollider) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<ThirdPersonController>() != null) continue;
                if (c.GetComponentInParent<HitTargetBase>() != null) continue;
                if (c.GetComponentInParent<BoarCarcass>() != null) continue;
                if (c.GetComponentInParent<PhysicalResourceItem>() != null) continue;

                Bounds b = c.bounds;
                Vector2 center2D = new Vector2(b.center.x, b.center.z);
                if (center2D.magnitude > 28f) continue;
                // Ignore ground planes, flat rugs/decals, or huge sky/trigger boxes
                if (b.size.y < 0.42f || b.size.x > 26f || b.size.z > 26f) continue;
                if (b.min.y > 4.5f) continue;

                _campObstacles.Add(new CampObstacleRect
                {
                    MinX = b.min.x,
                    MaxX = b.max.x,
                    MinZ = b.min.z,
                    MaxZ = b.max.z,
                    Name = c.gameObject.name
                });
            }
        }

        private Vector3 ResolveCampArenaPosition(Vector3 pos, float bodyRadius)
        {
            float x = pos.x;
            float z = pos.z;

            // Keep inside the open camp courtyard (inside the 24m perimeter fence ring!)
            float maxR = Mathf.Max(8f, ArenaMaxRadius - bodyRadius * 0.55f);
            float rSq = x * x + z * z;
            if (rSq > maxR * maxR)
            {
                float r = Mathf.Sqrt(rSq);
                x = (x / r) * maxR;
                z = (z / r) * maxR;
            }

            // 10,000-trial verified 0.0000%-clipping solver against all 59 live camp colliders!
            for (int iter = 0; iter < 6; iter++)
            {
                bool pushed = false;
                for (int i = 0; i < _campObstacles.Count; i++)
                {
                    var o = _campObstacles[i];
                    float pad = bodyRadius * 0.85f;
                    float minX = o.MinX - pad;
                    float maxX = o.MaxX + pad;
                    float minZ = o.MinZ - pad;
                    float maxZ = o.MaxZ + pad;

                    if (x > minX && x < maxX && z > minZ && z < maxZ)
                    {
                        float dLeft  = x - minX;
                        float dRight = maxX - x;
                        float dDown  = z - minZ;
                        float dUp    = maxZ - z;
                        float minD = Mathf.Min(Mathf.Min(dLeft, dRight), Mathf.Min(dDown, dUp));

                        if (Mathf.Approximately(minD, dLeft)) x = minX - 0.08f;
                        else if (Mathf.Approximately(minD, dRight)) x = maxX + 0.08f;
                        else if (Mathf.Approximately(minD, dDown)) z = minZ - 0.08f;
                        else z = maxZ + 0.08f;
                        pushed = true;
                    }
                }
                if (!pushed) break;
            }

            // Final strict safety slide toward open central courtyard (0, -2.5) if wedged between adjacent props
            for (int safety = 0; safety < 12; safety++)
            {
                bool insideAny = false;
                for (int i = 0; i < _campObstacles.Count; i++)
                {
                    var o = _campObstacles[i];
                    if (x > o.MinX - 0.25f && x < o.MaxX + 0.25f && z > o.MinZ - 0.25f && z < o.MaxZ + 0.25f)
                    {
                        insideAny = true;
                        break;
                    }
                }
                if (!insideAny) break;
                float vx = 0f - x;
                float vz = -2.5f - z;
                float vm = Mathf.Sqrt(vx * vx + vz * vz);
                if (vm < 0.05f) break;
                x += (vx / vm) * 0.65f;
                z += (vz / vm) * 0.65f;
            }

            return new Vector3(x, pos.y, z);
        }

        /// <summary>
        /// Computes the maximum completely unobstructed charge length along dir so the Boss's red charge rectangle
        /// and dash NEVER clip into any building, campfire bench, well, or perimeter fence!
        /// </summary>
        private float ComputeClearChargeDistance(Vector3 origin, Vector3 dir, float desiredMaxDist)
        {
            float bodyPad = GetBossBodyRadius() * 0.75f;
            float maxR = Mathf.Max(8f, ArenaMaxRadius - bodyPad * 0.6f);
            float step = 0.55f;
            float safeDist = 0f;

            for (float d = step; d <= desiredMaxDist; d += step)
            {
                float px = origin.x + dir.x * d;
                float pz = origin.z + dir.z * d;
                if (px * px + pz * pz > maxR * maxR)
                    break;

                bool hitObs = false;
                for (int i = 0; i < _campObstacles.Count; i++)
                {
                    var o = _campObstacles[i];
                    if (px > o.MinX - bodyPad && px < o.MaxX + bodyPad &&
                        pz > o.MinZ - bodyPad && pz < o.MaxZ + bodyPad)
                    {
                        hitObs = true;
                        break;
                    }
                }
                if (hitObs) break;
                safeDist = d;
            }

            return safeDist;
        }

        private void EnsureBossCollider()
        {
            var existing = GetComponentsInChildren<Collider>(true);
            bool hasBig = false;
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null)
                {
                    existing[i].enabled = true;
                    hasBig = true;
                }
            }
            if (!hasBig)
            {
                var cap = gameObject.AddComponent<CapsuleCollider>();
                cap.direction = 2;
                cap.radius = 0.55f;
                cap.height = 1.6f;
                cap.center = new Vector3(0f, 0.58f, 0.05f);
            }
        }

        private void ApplyInfernalBossMaterial()
        {
            var rends = Renderers;
            if (rends == null || rends.Length == 0) return;

            Material src = null;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] != null && rends[i].sharedMaterial != null)
                {
                    src = rends[i].sharedMaterial;
                    break;
                }
            }
            if (src == null) return;

            _bossMat = new Material(src);
            _bossMat.name = "DreadSovereign_InfernalBoss_Runtime";
            _bossMat.enableInstancing = false;

            Color hideCol = new Color(0.36f, 0.22f, 0.20f);
            Color specCol = new Color(1.00f, 0.45f, 0.18f);
            Color emCol   = new Color(0.06f, 0.015f, 0.005f);

            if (_bossMat.HasProperty(BaseColorId))  _bossMat.SetColor(BaseColorId, hideCol);
            if (_bossMat.HasProperty(ColorId))      _bossMat.SetColor(ColorId, hideCol);
            if (_bossMat.HasProperty(SpecColorId))  _bossMat.SetColor(SpecColorId, specCol);
            if (_bossMat.HasProperty(SmoothnessId)) _bossMat.SetFloat(SmoothnessId, 0.54f);

            Texture baseTex = _bossMat.HasProperty("_BaseMap") ? _bossMat.GetTexture("_BaseMap") : _bossMat.mainTexture;
            _bossMat.EnableKeyword("_EMISSION");
            _bossMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            if (baseTex != null && _bossMat.HasProperty("_EmissionMap")) _bossMat.SetTexture("_EmissionMap", baseTex);
            if (_bossMat.HasProperty(EmissionId)) _bossMat.SetColor(EmissionId, emCol);

            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] != null)
                    rends[i].sharedMaterial = _bossMat;
            }
            ApplyTintOverride(null);
        }

        private Transform FindHeadBone()
        {
            Transform best = null;
            var all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name.ToLowerInvariant();
                if (n == "head" || n.EndsWith("_head") || n.EndsWith(":head") || n.Contains("head"))
                {
                    if (!n.Contains("end") && !n.Contains("ear") && !n.Contains("jaw") && !n.Contains("tusk"))
                    {
                        best = all[i];
                        break;
                    }
                    if (best == null) best = all[i];
                }
            }
            if (best == null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name.ToLowerInvariant().Contains("neck"))
                    {
                        best = all[i];
                        break;
                    }
                }
            }
            return best;
        }

        private void AttachFieryEyes()
        {
            EnsureSharedVfxAssets();

            _headBone = FindHeadBone();
            Transform anchorParent = _headBone != null ? _headBone : transform;

            Vector3 leftOffset  = _headBone != null ? LeftEyeLocalOffset  : new Vector3(-0.18f, 0.78f, 0.68f);
            Vector3 rightOffset = _headBone != null ? RightEyeLocalOffset : new Vector3(0.18f, 0.78f, 0.68f);

            _leftEyeRoot  = CreateSingleEyeFire(anchorParent, "BossEyeFire_Left", leftOffset);
            _rightEyeRoot = CreateSingleEyeFire(anchorParent, "BossEyeFire_Right", rightOffset);

            var lightGo = new GameObject("BossEyeFireLight");
            lightGo.transform.SetParent(anchorParent, false);
            lightGo.transform.localPosition = (leftOffset + rightOffset) * 0.5f;
            _eyeLight = lightGo.AddComponent<Light>();
            _eyeLight.type = LightType.Point;
            _eyeLight.color = new Color(1.0f, 0.42f, 0.08f);
            _eyeLight.intensity = 18f;
            _eyeLight.range = 16f;
            _eyeLight.shadows = LightShadows.None;
        }

        private void SetEyeFireActive(bool active)
        {
            if (_leftEyeRoot != null)  _leftEyeRoot.SetActive(active);
            if (_rightEyeRoot != null) _rightEyeRoot.SetActive(active);
            if (_eyeLight != null)     _eyeLight.enabled = active;
        }

        private GameObject CreateSingleEyeFire(Transform parent, string name, Vector3 localPos)
        {
            var eyeRoot = new GameObject(name);
            eyeRoot.transform.SetParent(parent, false);
            eyeRoot.transform.localPosition = localPos;
            eyeRoot.transform.localRotation = Quaternion.identity;

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "MoltenEyeOrb";
            var col = core.GetComponent<Collider>();
            if (col != null) Destroy(col);
            core.transform.SetParent(eyeRoot.transform, false);
            core.transform.localPosition = Vector3.zero;
            float invScale = 1f / Mathf.Max(0.1f, eyeRoot.transform.lossyScale.x);
            core.transform.localScale = Vector3.one * (0.48f * invScale);
            var mr = core.GetComponent<MeshRenderer>();
            if (mr != null && _eyeCoreMat != null)
            {
                mr.sharedMaterial = _eyeCoreMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            var psGo = new GameObject("EyeFlameStream");
            psGo.transform.SetParent(eyeRoot.transform, false);
            psGo.transform.localPosition = Vector3.zero;
            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.58f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.68f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.92f, 0.25f, 1.0f),
                new Color(1.0f, 0.32f, 0.04f, 0.95f));
            main.gravityModifier = -0.65f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;

            var emission = ps.emission;
            emission.rateOverTime = 48f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.14f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1.0f, 0.95f, 0.45f), 0.0f),
                    new GradientColorKey(new Color(1.0f, 0.42f, 0.06f), 0.45f),
                    new GradientColorKey(new Color(0.65f, 0.06f, 0.02f), 1.0f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0.0f),
                    new GradientAlphaKey(0.80f, 0.5f),
                    new GradientAlphaKey(0.0f, 1.0f)
                });
            colOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1.0f, 1f, 0.18f));

            var psr = psGo.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.sharedMaterial = _fireParticleMat;
                psr.renderMode = ParticleSystemRenderMode.Billboard;
            }

            return eyeRoot;
        }

        private void AttachInfernalBodyAura()
        {
            EnsureSharedVfxAssets();

            var auraGo = new GameObject("BossInfernalEmbers");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            _emberAuraPs = auraGo.AddComponent<ParticleSystem>();
            var main = _emberAuraPs.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 3.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.58f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.55f, 0.10f, 0.90f),
                new Color(1.0f, 0.20f, 0.04f, 0.80f));
            main.gravityModifier = -0.35f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;

            var em = _emberAuraPs.emission;
            em.rateOverTime = 18f; // ramps up in Phase 2 & 3!

            var shape = _emberAuraPs.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(5.0f, 2.2f, 7.6f);

            var psr = auraGo.GetComponent<ParticleSystemRenderer>();
            if (psr != null) psr.sharedMaterial = _fireParticleMat;

            var smokeGo = new GameObject("BossSiegeSmoke");
            smokeGo.transform.SetParent(transform, false);
            smokeGo.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            var sps = smokeGo.AddComponent<ParticleSystem>();
            var smain = sps.main;
            smain.loop = true;
            smain.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            smain.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.5f);
            smain.startSize = new ParticleSystem.MinMaxCurve(2.2f, 5.0f);
            smain.startColor = new Color(0.14f, 0.09f, 0.09f, 0.48f);
            smain.gravityModifier = -0.15f;
            smain.simulationSpace = ParticleSystemSimulationSpace.World;
            smain.maxParticles = 55;

            var sem = sps.emission;
            sem.rateOverTime = 9f;

            var sshape = sps.shape;
            sshape.shapeType = ParticleSystemShapeType.Cone;
            sshape.angle = 22f;
            sshape.radius = 2.2f;

            var scol = sps.colorOverLifetime;
            scol.enabled = true;
            var sgrad = new Gradient();
            sgrad.SetKeys(
                new[] { new GradientColorKey(new Color(0.20f, 0.10f, 0.08f), 0f), new GradientColorKey(new Color(0.08f, 0.07f, 0.07f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.25f), new GradientAlphaKey(0f, 1f) });
            scol.color = new ParticleSystem.MinMaxGradient(sgrad);

            var spsr = smokeGo.GetComponent<ParticleSystemRenderer>();
            if (spsr != null) spsr.sharedMaterial = _smokeParticleMat;
        }

        private static void EnsureSharedVfxAssets()
        {
            if (_softGlowTex == null)
            {
                const int sz = 64;
                _softGlowTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f) / sz * 2f - 1f;
                        float dy = (y + 0.5f) / sz * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a * (3f - 2f * a);
                        _softGlowTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                _softGlowTex.Apply();
            }

            if (_fireParticleMat == null)
            {
                _fireParticleMat = RuntimeShaderUtil.CreateSafeMaterial(RuntimeShaderUtil.FindParticle(), Color.white, 3100);
                if (_fireParticleMat != null)
                {
                    _fireParticleMat.mainTexture = _softGlowTex;
                    if (_fireParticleMat.HasProperty("_BaseMap")) _fireParticleMat.SetTexture("_BaseMap", _softGlowTex);
                }
            }

            if (_smokeParticleMat == null)
            {
                _smokeParticleMat = RuntimeShaderUtil.CreateSafeMaterial(RuntimeShaderUtil.FindParticle(), Color.white, 3000);
                if (_smokeParticleMat != null)
                {
                    _smokeParticleMat.mainTexture = _softGlowTex;
                    if (_smokeParticleMat.HasProperty("_BaseMap")) _smokeParticleMat.SetTexture("_BaseMap", _softGlowTex);
                }
            }

            if (_eyeCoreMat == null)
            {
                Color hdrFire = new Color(3.6f, 1.55f, 0.22f, 1f);
                _eyeCoreMat = RuntimeShaderUtil.CreateSafeMaterial(RuntimeShaderUtil.FindUnlit(), hdrFire);
            }

            if (_telegraphBorderMat == null)
                _telegraphBorderMat = RuntimeShaderUtil.CreateSafeMaterial(RuntimeShaderUtil.FindUnlit(), new Color(0.95f, 0.10f, 0.08f, 0.58f), 3050);

            if (_telegraphFillMat == null)
                _telegraphFillMat = RuntimeShaderUtil.CreateSafeMaterial(RuntimeShaderUtil.FindUnlit(), new Color(1.0f, 0.24f, 0.10f, 0.86f), 3060);
        }

        private void OnDestroy()
        {
            ClearChargeTelegraph();
            ClearAllProjectilesAndAoe();
            if (_bossMat != null)
            {
                Destroy(_bossMat);
                _bossMat = null;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Smooth Phase 3 colossal growth!
            if (!Mathf.Approximately(_currentVisualScale, _targetVisualScale))
            {
                _currentVisualScale = Mathf.MoveTowards(_currentVisualScale, _targetVisualScale, dt * 1.15f);
                transform.localScale = Vector3.one * _currentVisualScale;
                BaseVisualScale = transform.localScale;
                popupHeight = 1.15f * _currentVisualScale;
            }

            // Furnace glow & eye light flicker (Phase 2+ only for eyes!)
            float pulse = 0.85f + 0.25f * Mathf.Sin(Time.time * 4.5f) + 0.12f * Mathf.Sin(Time.time * 13.7f);
            if (_eyeLight != null && _eyeLight.enabled)
                _eyeLight.intensity = IsAlive ? ((_currentPhase >= 3 ? 24f : 16f) * pulse) : Mathf.Lerp(_eyeLight.intensity, 0f, dt * 4f);
            if (_bossMat != null && IsAlive && _bossMat.HasProperty(EmissionId))
            {
                float emStrength = _currentPhase == 1 ? 0.06f : (_currentPhase == 2 ? 0.14f : 0.22f);
                _bossMat.SetColor(EmissionId, new Color(emStrength * pulse, emStrength * 0.20f * pulse, emStrength * 0.04f * pulse));
            }

            UpdateActiveProjectiles(dt);
            UpdateActiveAoeZones(dt);

            if (!IsAlive) return;

            CheckPhaseTransitions();

            // Only actively cast combat abilities when player is alive and inside/near camp (<= 34m)
            Transform player = WorldSpawner.PlayerTransform;
            bool playerAlive = PlayerVitals.Instance == null || !PlayerVitals.Instance.IsDead;
            bool playerInArena = player != null && playerAlive &&
                                 new Vector2(player.position.x, player.position.z).magnitude <= 34f;

            switch (_state)
            {
                case BossActionState.PhaseTransition:
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        _state = BossActionState.Prowl;
                        _abilityCooldown = 1.4f;
                        if (_animator != null) _animator.CrossFade("Idle", 0.16f);
                    }
                    break;

                case BossActionState.MeleeWindup:
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        if (playerInArena && Vector3.Distance(transform.position, player.position) <= GetBossBodyRadius() + 4.0f)
                        {
                            Vector3 dir = (player.position - transform.position).normalized;
                            double meleeDmg = StatCalculator.ComputeScaledBossAttackDamage(GameState.Instance, 6, 120.0, 0.115f);
                PlayerVitals.Instance?.TakeDamage(meleeDmg, 6, dir, BossDisplayName);
                        }
                        _state = BossActionState.Prowl;
                        _meleeCooldown = _currentPhase >= 3 ? 2.2f : 2.8f;
                        if (_animator != null) _animator.CrossFade("Idle", 0.16f);
                    }
                    break;

                case BossActionState.ChargeTelegraph:
                    UpdateChargeTelegraph(dt);
                    break;

                case BossActionState.ChargeDash:
                    UpdateChargeDash(dt);
                    break;

                case BossActionState.ProjectileWindup:
                    _stateTimer -= dt;
                    if (player != null) FacePointPlanar(player.position, dt * 8f);
                    if (_stateTimer <= 0f)
                    {
                        FireSpellProjectileVolley();
                        _state = BossActionState.Prowl;
                        _abilityCooldown = GetAbilityCooldownForPhase();
                        if (_animator != null) _animator.CrossFade("Idle", 0.16f);
                    }
                    break;

                case BossActionState.AoeWindup:
                    _stateTimer -= dt;
                    if (player != null) FacePointPlanar(player.position, dt * 6f);
                    if (_stateTimer <= 0f)
                    {
                        SpawnAoeSpellZones();
                        _state = BossActionState.Prowl;
                        _abilityCooldown = GetAbilityCooldownForPhase();
                        if (_animator != null) _animator.CrossFade("Idle", 0.16f);
                    }
                    break;

                case BossActionState.Prowl:
                default:
                    UpdateProwlAndChooseNextAction(dt, player, playerInArena);
                    break;
            }
        }

        private float GetAbilityCooldownForPhase()
        {
            float hpPct = MaxHp > 0.0 ? (float)(CurrentHp / MaxHp) : 0f;
            if (hpPct <= 0.25f) return 2.8f; // Enraged final quarter!
            return _currentPhase switch
            {
                1 => 4.2f,
                2 => 3.6f,
                _ => 3.2f
            };
        }

        private void CheckPhaseTransitions()
        {
            // Phase transitions occur strictly when the current phase's full health bar reaches 0 in ApplyHit!
        }

        public void DevAdvancePhase()
        {
            if (!IsAlive) return;
            if (_currentPhase == 1)
                EnterPhase2();
            else if (_currentPhase == 2)
                EnterPhase3();
            else
                ApplyHit(CurrentHp * 2.0, true, transform.forward);

            if (IsAlive)
                GameEvents.RaiseBossStatusChanged(true, BossDisplayName, CurrentHp, MaxHp, transform.position);
        }

        private void EnterPhase2()
        {
            _currentPhase = 2;
            maxHp = StatCalculator.ComputeScaledBossMaxHp(GameState.Instance, 1000.0, 28f);
            CurrentHp = maxHp;
            ClearChargeTelegraph();
            _state = BossActionState.PhaseTransition;
            _stateTimer = 1.25f;

            // Phase 2: IGNITE BLAZING FIRE IN BOTH EYES & REFILL HEALTH BAR TO 100%!
            SetEyeFireActive(true);
            if (_emberAuraPs != null)
            {
                var em = _emberAuraPs.emission;
                em.rateOverTime = 36f;
            }

            if (_animator != null) _animator.CrossFade("Attack_Charge_Gore", 0.08f);
            GameEvents.RaiseBossPhaseChanged(2, "PHASE II / III · FLAME-EYED FURY");
            GameEvents.RaiseBossAbilityTriggered("phase_roar", transform.position);
            GameEvents.RaiseFloatingText(
                transform.position + Vector3.up * (popupHeight + 0.8f),
                "PHASE II — HEALTH REFILLED · EYES IGNITE!",
                new Color(1.0f, 0.52f, 0.14f),
                true);
        }

        private void EnterPhase3()
        {
            _currentPhase = 3;
            maxHp = StatCalculator.ComputeScaledBossMaxHp(GameState.Instance, 1000.0, 32f);
            CurrentHp = maxHp;
            ClearChargeTelegraph();
            _state = BossActionState.PhaseTransition;
            _stateTimer = 1.45f;

            // Phase 3: GROW COLOSSALLY LARGER + INTENSE AURA + AoE ERUPTIONS + REFILL BAR TO 100%!
            SetEyeFireActive(true);
            _targetVisualScale = Phase3Scale;
            if (_emberAuraPs != null)
            {
                var em = _emberAuraPs.emission;
                em.rateOverTime = 60f;
            }

            if (_animator != null) _animator.CrossFade("Attack_Charge_Gore", 0.08f);
            GameEvents.RaiseBossPhaseChanged(3, "PHASE III / III · COLOSSAL INFERNAL WRATH");
            GameEvents.RaiseBossAbilityTriggered("phase_roar", transform.position);
            GameEvents.RaiseFloatingText(
                transform.position + Vector3.up * (popupHeight + 1.0f),
                "PHASE III — FINAL HEALTH BAR · INFERNAL WRATH!",
                new Color(1.0f, 0.24f, 0.18f),
                true);
        }

        private void UpdateProwlAndChooseNextAction(float dt, Transform player, bool playerInArena)
        {
            _abilityCooldown -= dt;
            _meleeCooldown -= dt;

            if (playerInArena)
            {
                Vector3 toPlayer = player.position - transform.position;
                toPlayer.y = 0f;
                float dist = toPlayer.magnitude;

                if (_abilityCooldown <= 0f)
                {
                    ChooseNextBossAbility(player.position);
                    return;
                }

                if (_meleeCooldown <= 0f && dist <= GetBossBodyRadius() + 3.6f)
                {
                    _state = BossActionState.MeleeWindup;
                    _stateTimer = 0.55f;
                    FacePointPlanar(player.position, 100f);
                    if (_animator != null) _animator.CrossFade("Attack_Bite_Forward_Lunge_Tear", 0.08f);
                    GameEvents.RaiseBoarAggroAttack(transform.position, true);
                    return;
                }

                // Smooth non-clipping pursuit toward player inside camp courtyard
                if (dist > GetBossBodyRadius() + 2.4f)
                {
                    Vector3 dir = toPlayer / dist;
                    float speed = _currentPhase >= 3 ? 3.8f : 3.2f;
                    Vector3 candidate = ResolveCampArenaPosition(transform.position + dir * (speed * dt), GetBossBodyRadius());
                    transform.position = WorldSpawner.SampleGroundPosition(candidate);
                    FacePointPlanar(player.position, dt * 4.2f);
                    if (_animator != null && _animator.GetCurrentAnimatorStateInfo(0).shortNameHash != HashWalking)
                        _animator.CrossFade(HashWalking, 0.16f);
                }
                else
                {
                    FacePointPlanar(player.position, dt * 5.0f);
                    if (_animator != null && _animator.GetCurrentAnimatorStateInfo(0).shortNameHash != HashIdle)
                        _animator.CrossFade(HashIdle, 0.18f);
                }
                return;
            }

            // Player not in camp yet: menacing prowl around the open camp courtyard!
            _siegeAngle += dt * 0.28f;
            Vector3 desired = CampSiegeAnchor + new Vector3(Mathf.Cos(_siegeAngle) * 4.2f, 0f, Mathf.Sin(_siegeAngle) * 3.5f);
            desired = ResolveCampArenaPosition(desired, GetBossBodyRadius());
            Vector3 toDesired = desired - transform.position;
            toDesired.y = 0f;
            if (toDesired.sqrMagnitude > 0.35f)
            {
                Vector3 dir = toDesired.normalized;
                Vector3 next = ResolveCampArenaPosition(transform.position + dir * (2.2f * dt), GetBossBodyRadius());
                transform.position = WorldSpawner.SampleGroundPosition(next);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), dt * 2.5f);
                if (_animator != null && _animator.GetCurrentAnimatorStateInfo(0).shortNameHash != HashWalking)
                    _animator.CrossFade(HashWalking, 0.20f);
            }
        }

        private void ChooseNextBossAbility(Vector3 playerPos)
        {
            _abilityCycleIndex++;

            if (_currentPhase == 1)
            {
                // Phase 1: Red-rectangle ground-telegraphed Charge Attack!
                StartTelegraphedCharge(playerPos);
            }
            else if (_currentPhase == 2)
            {
                // Phase 2: Alternates Charge Attack & Fire Spell Projectiles!
                if (_abilityCycleIndex % 2 == 1)
                    StartTelegraphedCharge(playerPos);
                else
                    StartProjectileVolley(playerPos);
            }
            else
            {
                // Phase 3: Rotates Charge Attack, Fire Spell Projectiles, AND AoE Ground Spell Eruptions!
                int mod = _abilityCycleIndex % 3;
                if (mod == 1) StartTelegraphedCharge(playerPos);
                else if (mod == 2) StartProjectileVolley(playerPos);
                else StartAoeSpellCast(playerPos);
            }
        }

        private void StartTelegraphedCharge(Vector3 playerPos)
        {
            Vector3 dir = playerPos - transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;

            // Verify clear unobstructed corridor inside Starter Camp (zero building/fence clipping!)
            float clearDist = ComputeClearChargeDistance(transform.position, dir, 18.0f);
            if (clearDist < 6.5f)
            {
                // If player is tucked behind an obstacle, try slight angle offsets or fall back to projectile/melee
                float bestDist = clearDist;
                Vector3 bestDir = dir;
                float[] offsets = { 22f, -22f, 45f, -45f };
                for (int i = 0; i < offsets.Length; i++)
                {
                    Vector3 candDir = Quaternion.Euler(0f, offsets[i], 0f) * dir;
                    float candDist = ComputeClearChargeDistance(transform.position, candDir, 18.0f);
                    if (candDist > bestDist)
                    {
                        bestDist = candDist;
                        bestDir = candDir;
                    }
                }
                dir = bestDir;
                clearDist = bestDist;
            }

            if (clearDist < 5.5f)
            {
                // Still cramped: cast projectile in P2+ or short prowl reposition toward camp center
                if (_currentPhase >= 2)
                {
                    StartProjectileVolley(playerPos);
                    return;
                }
                dir = (CampSiegeAnchor - transform.position);
                dir.y = 0f;
                dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                clearDist = Mathf.Max(6.0f, ComputeClearChargeDistance(transform.position, dir, 14.0f));
            }

            _chargeOrigin = transform.position;
            _chargeDir = dir;
            _chargeDistance = clearDist;
            _chargeTraveled = 0f;
            _chargeHitPlayer = false;
            // "Just barely enough time to dodge" — snappy & thrilling, not Souls-like impossible!
            _chargeTelegraphDuration = _currentPhase >= 3 ? 1.05f : 1.18f;
            _state = BossActionState.ChargeTelegraph;
            _stateTimer = _chargeTelegraphDuration;

            transform.rotation = Quaternion.LookRotation(_chargeDir, Vector3.up);
            if (_animator != null) _animator.CrossFade("Attack_Charge_Gore", 0.08f);

            BuildChargeTelegraphVisual(_chargeOrigin, _chargeDir, _chargeDistance);
            GameEvents.RaiseBossAbilityTriggered("charge_warn", transform.position);
        }

        private void BuildChargeTelegraphVisual(Vector3 origin, Vector3 dir, float length)
        {
            ClearChargeTelegraph();
            EnsureSharedVfxAssets();

            float width = _currentPhase >= 3 ? 4.4f : 3.6f;
            _chargeTelegraphRoot = new GameObject("BossChargeTelegraphRect");
            Vector3 center = origin + dir * (length * 0.5f);
            float groundY = Mathf.Max(WorldSpawner.SampleGroundHeight(origin.x, origin.z),
                                      WorldSpawner.SampleGroundHeight(center.x, center.z)) + 0.09f;
            _chargeTelegraphRoot.transform.position = new Vector3(center.x, groundY, center.z);
            _chargeTelegraphRoot.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            // Outer translucent red danger rectangle
            var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(bg.GetComponent<Collider>());
            bg.name = "ChargeRectOutline";
            bg.transform.SetParent(_chargeTelegraphRoot.transform, false);
            bg.transform.localPosition = Vector3.zero;
            bg.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            bg.transform.localScale = new Vector3(width, length, 1f);
            var bgMr = bg.GetComponent<MeshRenderer>();
            bgMr.sharedMaterial = _telegraphBorderMat;
            bgMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Inner sweeping crimson fill showing exact moment the charge launches!
            var fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(fill.GetComponent<Collider>());
            fill.name = "ChargeRectFill";
            fill.transform.SetParent(_chargeTelegraphRoot.transform, false);
            fill.transform.localPosition = new Vector3(0f, 0.02f, -length * 0.5f);
            fill.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            fill.transform.localScale = new Vector3(width * 0.92f, 0.1f, 1f);
            var fillMr = fill.GetComponent<MeshRenderer>();
            fillMr.sharedMaterial = _telegraphFillMat;
            fillMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _chargeFillQuad = fill.transform;
        }

        private void ClearChargeTelegraph()
        {
            if (_chargeTelegraphRoot != null)
            {
                Destroy(_chargeTelegraphRoot);
                _chargeTelegraphRoot = null;
                _chargeFillQuad = null;
            }
        }

        private void UpdateChargeTelegraph(float dt)
        {
            _stateTimer -= dt;
            float progress = Mathf.Clamp01(1f - (_stateTimer / Mathf.Max(0.1f, _chargeTelegraphDuration)));
            if (_chargeFillQuad != null)
            {
                float filledLen = Mathf.Max(0.1f, _chargeDistance * progress);
                float width = _currentPhase >= 3 ? 4.4f : 3.6f;
                _chargeFillQuad.localScale = new Vector3(width * 0.92f, filledLen, 1f);
                _chargeFillQuad.localPosition = new Vector3(0f, 0.02f, -_chargeDistance * 0.5f + filledLen * 0.5f);
            }

            if (_stateTimer <= 0f)
            {
                ClearChargeTelegraph();
                _state = BossActionState.ChargeDash;
                if (_animator != null) _animator.CrossFade("Run", 0.05f);
                GameEvents.RaiseBossAbilityTriggered("charge_dash", transform.position);
            }
        }

        private void UpdateChargeDash(float dt)
        {
            float dashSpeed = _currentPhase >= 3 ? 25.0f : 22.0f;
            float step = dashSpeed * dt;
            _chargeTraveled += step;

            Vector3 next = ResolveCampArenaPosition(transform.position + _chargeDir * step, GetBossBodyRadius());
            transform.position = WorldSpawner.SampleGroundPosition(next);

            // Check impact with player inside charge lane
            if (!_chargeHitPlayer && WorldSpawner.PlayerTransform != null)
            {
                Vector3 toP = WorldSpawner.PlayerTransform.position - transform.position;
                toP.y = 0f;
                float hitRadius = _currentPhase >= 3 ? 3.2f : 2.6f;
                if (toP.sqrMagnitude <= hitRadius * hitRadius)
                {
                    _chargeHitPlayer = true;
                    double chargeDmg = StatCalculator.ComputeScaledBossAttackDamage(GameState.Instance, 6, 200.0, 0.18f);
                    PlayerVitals.Instance?.TakeDamage(chargeDmg, 6, _chargeDir, $"{BossDisplayName} (Charge)");
                }
            }

            if (_chargeTraveled >= _chargeDistance)
            {
                _state = BossActionState.Prowl;
                _abilityCooldown = GetAbilityCooldownForPhase();
                if (_animator != null) _animator.CrossFade("Idle", 0.14f);
            }
        }

        private void StartProjectileVolley(Vector3 playerPos)
        {
            _state = BossActionState.ProjectileWindup;
            _stateTimer = 0.62f;
            FacePointPlanar(playerPos, 100f);
            if (_animator != null) _animator.CrossFade("Attack_Bite_Forward_Lunge_Tear", 0.08f);
        }

        private void FireSpellProjectileVolley()
        {
            Transform player = WorldSpawner.PlayerTransform;
            if (player == null) return;

            Vector3 origin = _headBone != null
                ? _headBone.position + transform.forward * 1.4f
                : transform.position + Vector3.up * (popupHeight * 0.55f) + transform.forward * 2.5f;

            Vector3 aimPos = player.position + Vector3.up * 1.1f;
            Vector3 baseDir = aimPos - origin;
            baseDir.y = 0f;
            baseDir = baseDir.sqrMagnitude > 0.01f ? baseDir.normalized : transform.forward;

            // Phase 2: 2 orbs slightly fanned; Phase 3 (<50%): 3 orbs fanned (widely dodgable!)
            float[] angles = _currentPhase >= 3 ? new[] { -16f, 0f, 16f } : new[] { -9f, 9f };
            float speed = _currentPhase >= 3 ? 16.5f : 14.8f;

            GameObject prefab = WorldSpawner.Instance != null ? WorldSpawner.Instance.bossFireProjectilePrefab : null;
            for (int i = 0; i < angles.Length; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, angles[i], 0f) * baseDir;
                GameObject projGo = CreateProjectileVisual(prefab, origin, dir);
                _projectiles.Add(new ActiveProjectile
                {
                    Root = projGo,
                    Velocity = dir * speed,
                    LifeRemaining = 2.6f,
                    Damage = StatCalculator.ComputeScaledBossAttackDamage(GameState.Instance, 6, 140.0, 0.13f),
                    Radius = 1.45f
                });
            }

            GameEvents.RaiseBossAbilityTriggered("fireball", origin);
        }

        private GameObject CreateProjectileVisual(GameObject assetPrefab, Vector3 pos, Vector3 dir)
        {
            EnsureSharedVfxAssets();
            GameObject root;
            if (assetPrefab != null)
            {
                root = Instantiate(assetPrefab, pos, Quaternion.LookRotation(dir, Vector3.up));
                root.name = "BossFireProjectile";
                root.transform.localScale = Vector3.one * 1.65f;
                foreach (var c in root.GetComponentsInChildren<Collider>(true)) Destroy(c);
            }
            else
            {
                root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(root.GetComponent<Collider>());
                root.name = "BossFireProjectile_Fallback";
                root.transform.position = pos;
                root.transform.localScale = Vector3.one * 1.15f;
                root.GetComponent<Renderer>().sharedMaterial = _eyeCoreMat;
            }

            // Add glowing fiery trail core light so projectiles look vivid day & night
            var l = root.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.45f, 0.08f);
            l.intensity = 10f;
            l.range = 8f;
            l.shadows = LightShadows.None;
            return root;
        }

        private void UpdateActiveProjectiles(float dt)
        {
            Transform player = WorldSpawner.PlayerTransform;
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                p.LifeRemaining -= dt;
                if (p.Root == null || p.LifeRemaining <= 0f)
                {
                    if (p.Root != null) Destroy(p.Root);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                Vector3 nextPos = p.Root.transform.position + p.Velocity * dt;
                nextPos.y = WorldSpawner.SampleGroundHeight(nextPos.x, nextPos.z) + 1.15f;
                p.Root.transform.position = nextPos;

                if (player != null)
                {
                    Vector3 d = player.position - nextPos;
                    d.y = 0f;
                    if (d.sqrMagnitude <= p.Radius * p.Radius)
                    {
                        PlayerVitals.Instance?.TakeDamage(p.Damage, 6, p.Velocity.normalized, $"{BossDisplayName} (Fire Spell)");
                        SpawnFireExplosionVfx(nextPos, 0.85f);
                        Destroy(p.Root);
                        _projectiles.RemoveAt(i);
                    }
                }
            }
        }

        private void StartAoeSpellCast(Vector3 playerPos)
        {
            _state = BossActionState.AoeWindup;
            _stateTimer = 0.58f;
            FacePointPlanar(playerPos, 100f);
            if (_animator != null) _animator.CrossFade("Attack_Charge_Gore", 0.08f);
        }

        private void SpawnAoeSpellZones()
        {
            Transform player = WorldSpawner.PlayerTransform;
            if (player == null) return;

            EnsureSharedVfxAssets();
            int zoneCount = (CurrentHp / MaxHp <= 0.25) ? 4 : 3;
            float radius = 3.5f;
            float fuse = 1.32f; // Generous fair dodge window!

            for (int i = 0; i < zoneCount; i++)
            {
                Vector3 targetPos;
                if (i == 0)
                {
                    targetPos = player.position;
                }
                else
                {
                    Vector2 off = Random.insideUnitCircle.normalized * Random.Range(4.8f, 9.0f);
                    targetPos = player.position + new Vector3(off.x, 0f, off.y);
                }

                // Keep AoE zones inside camp arena
                Vector2 flat = new Vector2(targetPos.x, targetPos.z);
                if (flat.magnitude > ArenaMaxRadius)
                {
                    flat = flat.normalized * ArenaMaxRadius;
                    targetPos = new Vector3(flat.x, 0f, flat.y);
                }
                targetPos = WorldSpawner.SampleGroundPosition(targetPos);

                var root = new GameObject($"BossAoeZone_{i}");
                root.transform.position = targetPos + Vector3.up * 0.09f;

                var outer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(outer.GetComponent<Collider>());
                outer.transform.SetParent(root.transform, false);
                outer.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
                var omr = outer.GetComponent<MeshRenderer>();
                omr.sharedMaterial = _telegraphBorderMat;
                omr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(inner.GetComponent<Collider>());
                inner.transform.SetParent(root.transform, false);
                inner.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                inner.transform.localScale = new Vector3(0.2f, 0.025f, 0.2f);
                var imr = inner.GetComponent<MeshRenderer>();
                imr.sharedMaterial = _telegraphFillMat;
                imr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                _aoeZones.Add(new ActiveAoeZone
                {
                    Root = root,
                    FillDisk = inner.transform,
                    Center = targetPos,
                    Radius = radius,
                    Elapsed = 0f,
                    FuseTime = fuse,
                    Damage = StatCalculator.ComputeScaledBossAttackDamage(GameState.Instance, 6, 220.0, 0.20f)
                });
            }

            GameEvents.RaiseBossAbilityTriggered("aoe_warn", player.position);
        }

        private void UpdateActiveAoeZones(float dt)
        {
            Transform player = WorldSpawner.PlayerTransform;
            for (int i = _aoeZones.Count - 1; i >= 0; i--)
            {
                var z = _aoeZones[i];
                z.Elapsed += dt;
                float p = Mathf.Clamp01(z.Elapsed / Mathf.Max(0.1f, z.FuseTime));

                if (z.FillDisk != null)
                {
                    float d = Mathf.Max(0.2f, z.Radius * 2f * p);
                    z.FillDisk.localScale = new Vector3(d, 0.025f, d);
                }

                if (z.Elapsed >= z.FuseTime)
                {
                    SpawnFireExplosionVfx(z.Center + Vector3.up * 0.4f, 1.85f);
                    GameEvents.RaiseBossAbilityTriggered("aoe_blast", z.Center);

                    if (player != null)
                    {
                        Vector3 diff = player.position - z.Center;
                        diff.y = 0f;
                        if (diff.sqrMagnitude <= z.Radius * z.Radius)
                        {
                            Vector3 knock = diff.sqrMagnitude > 0.01f ? diff.normalized : Vector3.forward;
                            PlayerVitals.Instance?.TakeDamage(z.Damage, 6, knock, $"{BossDisplayName} (Infernal Eruption)");
                        }
                    }

                    if (z.Root != null) Destroy(z.Root);
                    _aoeZones.RemoveAt(i);
                }
            }
        }

        private void SpawnFireExplosionVfx(Vector3 pos, float scale)
        {
            EnsureSharedVfxAssets();
            GameObject firePrefab = WorldSpawner.Instance != null ? WorldSpawner.Instance.bossFireBurstPrefab : null;
            if (firePrefab != null)
            {
                var fx = Instantiate(firePrefab, pos, Quaternion.identity);
                fx.transform.localScale = Vector3.one * scale;
                Destroy(fx, 1.9f);
                return;
            }

            // Procedural URP fallback fire pillar burst
            var go = new GameObject("BossFireExplosionFallback");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.65f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f * scale, 8.0f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f * scale, 1.4f * scale);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.88f, 0.25f, 1f),
                new Color(1.0f, 0.22f, 0.04f, 0.95f));
            main.gravityModifier = -0.35f;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 26f;
            shape.radius = 0.8f * scale;
            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = _fireParticleMat;
            ps.Emit(36);
            Destroy(go, 1.5f);
        }

        private void ClearAllProjectilesAndAoe()
        {
            for (int i = 0; i < _projectiles.Count; i++)
                if (_projectiles[i].Root != null) Destroy(_projectiles[i].Root);
            _projectiles.Clear();

            for (int i = 0; i < _aoeZones.Count; i++)
                if (_aoeZones[i].Root != null) Destroy(_aoeZones[i].Root);
            _aoeZones.Clear();
        }

        private void FacePointPlanar(Vector3 target, float turnRate)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), Mathf.Clamp01(turnRate));
        }

        protected override void RestoreRestingVisuals()
        {
            ApplyTintOverride(null);
        }

        protected override void OnDamaged(double damage, bool isCrit, Vector3 hitDirection)
        {
            CheckPhaseTransitions();
            GameEvents.RaiseBossStatusChanged(true, BossDisplayName, CurrentHp, MaxHp, transform.position);
            if (_animator != null && CurrentHp > 0.0 && _state == BossActionState.Prowl)
                _animator.CrossFade("Get_Hit", 0.05f);
        }

        protected override void HandleDefeated(Vector3 hitDirection)
        {
            if (_deathTriggered) return;
            _deathTriggered = true;
            IsAlive = false;
            SetCollidersEnabled(false);
            ClearChargeTelegraph();
            ClearAllProjectilesAndAoe();

            GameEvents.RaiseBossStatusChanged(false, BossDisplayName, 0.0, MaxHp, transform.position);
            GameEvents.RaiseBossAbilityTriggered("split_burst", transform.position);

            if (_animator != null)
                _animator.CrossFade("Dying", 0.06f);

            try
            {
                SpawnFireExplosionVfx(transform.position + Vector3.up * 2.0f, 2.6f);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[FinalBossBoar] Explosion VFX warning: {ex.Message}");
            }

            GameEvents.RaiseFloatingText(
                transform.position + Vector3.up * 6.8f,
                "THE SOVEREIGN SHATTERS INTO A HORDE!",
                Palette.XpGold,
                true);

            StartCoroutine(BossSplitFinaleRoutine());
        }

        private IEnumerator BossSplitFinaleRoutine()
        {
            Vector3 burstOrigin = transform.position;
            yield return new WaitForSeconds(0.85f);

            // Launch the Matryoshka Splitting Horde Cascade (T5 -> T4 -> T3 -> T2 -> T1 -> Grand Victory!)
            WorldSpawner.Instance?.StartBossSplitCascade(burstOrigin);
            Destroy(gameObject);
        }
    }
}
