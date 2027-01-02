using System.Collections.Generic;
using Incremental.Core;
using Incremental.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Incremental.Feel
{
    /// <summary>
    /// Pooled, zero-GC, asset-pack-backed Spell & Class Ability VFX Manager:
    /// - Warrior Cleave / Titan Sweep: steel-gold crescent slash arcs
    /// - Thief Double-Strike: twin crimson-violet phantom X-slash glint + Nora Squad star sparks
    /// - Mage Frost Nova: icy-cyan expanding shock ring + Nora Squad star crystal burst
    /// - Mage Pyroblast Overdrive: Glimvale fire burst + warm golden-orange shock ring
    /// - T4/T5 Boar Tier Aura Wisps: single shared world-space emitter (zero per-boar GameObjects!)
    ///
    /// Every material uses natively alpha-blended Sprites/Default or Nora Squad additive particles
    /// so standalone builds NEVER suffer from opaque quad artifacts, and all effects respect Low-VFX Mode.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class SpellVfxManager : MonoBehaviour
    {
        public static SpellVfxManager Instance { get; private set; }

        private sealed class ActiveQuadEffect
        {
            public GameObject Go;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock Mpb;
            public float Age;
            public float Duration;
            public Vector3 StartPos;
            public Vector3 EndPos;
            public Quaternion StartRot;
            public Quaternion EndRot;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public Color BaseColor;
            public bool PeakEarly;
        }

        private static readonly int ColorPropId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorPropId = Shader.PropertyToID("_BaseColor");

        private Mesh _quadMesh;
        private Material _ringMat;
        private Material _slashMat;
        private Material _sigilMat;

        private ParticleSystem _starBurstPs;
        private ParticleSystem _glowWispPs;
        private readonly List<GameObject> _pyroFirePool = new List<GameObject>(4);
        private int _pyroFireCursor;

        private readonly List<ActiveQuadEffect> _activeQuads = new List<ActiveQuadEffect>(24);
        private readonly Stack<ActiveQuadEffect> _quadPool = new Stack<ActiveQuadEffect>(24);

        private float _lastSlashTime = -10f;
        private float _lastDoubleTime = -10f;
        private float _lastFrostTime = -10f;
        private float _lastPyroTime = -10f;

        public static SpellVfxManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("SpellVfxManager");
            Instance = go.AddComponent<SpellVfxManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeAssets();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_ringMat != null) Destroy(_ringMat);
            if (_slashMat != null) Destroy(_slashMat);
            if (_sigilMat != null) Destroy(_sigilMat);
        }

        private void InitializeAssets()
        {
            // Grab clean Unity Quad mesh once
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var mf = tmp.GetComponent<MeshFilter>();
            if (mf != null) _quadMesh = mf.sharedMesh;
            Destroy(tmp);

            Shader sh = RuntimeShaderUtil.FindUnlit();
            _ringMat  = BuildTexturedMat(sh, Resources.Load<Texture2D>("VFX/T_Vfx_ShockRing"), 3050);
            _slashMat = BuildTexturedMat(sh, Resources.Load<Texture2D>("VFX/T_Vfx_SlashArc"),  3055);
            _sigilMat = BuildTexturedMat(sh, Resources.Load<Texture2D>("VFX/T_Vfx_HolySigil"), 3045);

            var ult = PlayerUltimateController.Instance ?? FindAnyObjectByType<PlayerUltimateController>();
            Material starMat = ult != null ? ult.starAdditiveMat : null;
            Material glowMat = ult != null ? ult.glowAdditiveMat : null;

            _starBurstPs = BuildSharedBurstPs("SpellStarBurstPS", starMat, 140, 0.22f, 0.44f, 0.20f, 0.42f);
            _glowWispPs  = BuildSharedBurstPs("BoarAuraWispPS",   glowMat, 120, 0.55f, 0.95f, 0.16f, 0.34f);

            // Pool 4 lightweight Glimvale PS_FireParticle instances for Pyroblast Overdrive bursts
            GameObject firePrefab = ult != null ? ult.fireParticlePrefab : null;
            if (firePrefab != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var inst = Instantiate(firePrefab, transform);
                    inst.name = $"PyroblastFireBurst_{i}";
                    inst.transform.localScale = Vector3.one * 0.72f;
                    foreach (var ps in inst.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var main = ps.main;
                        main.loop = false;
                        main.playOnAwake = false;
                        main.maxParticles = 18;
                        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
                        var em = ps.emission;
                        em.rateOverTime = 0f;
                    }
                    inst.SetActive(false);
                    _pyroFirePool.Add(inst);
                }
            }
        }

        private static Material BuildTexturedMat(Shader sh, Texture2D tex, int queue)
        {
            var mat = RuntimeShaderUtil.CreateSafeMaterial(sh, Color.white, queue, transparent: true);
            if (mat != null && tex != null)
            {
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            }
            return mat;
        }

        private ParticleSystem BuildSharedBurstPs(string goName, Material mat, int maxP, float lifeMin, float lifeMax, float sizeMin, float sizeMax)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxP;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.gravityModifier = -0.15f;

            var em = ps.emission;
            em.enabled = false;

            var colOver = ps.colorOverLifetime;
            colOver.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.2f), new GradientAlphaKey(0f, 1f) });
            colOver.color = grad;

            var sizeOver = ps.sizeOverLifetime;
            sizeOver.enabled = true;
            sizeOver.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.55f), new Keyframe(0.3f, 1.0f), new Keyframe(1f, 0.1f)));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                if (mat != null) psr.sharedMaterial = mat;
                else psr.sharedMaterial = RuntimeShaderUtil.CreateSafeMaterial(RuntimeShaderUtil.FindParticle(), Color.white, 3060);
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
            return ps;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _activeQuads.Count == 0) return;

            for (int i = _activeQuads.Count - 1; i >= 0; i--)
            {
                var q = _activeQuads[i];
                q.Age += dt;
                if (q.Age >= q.Duration)
                {
                    q.Go.SetActive(false);
                    _activeQuads.RemoveAt(i);
                    _quadPool.Push(q);
                    continue;
                }

                float u = Mathf.Clamp01(q.Age / q.Duration);
                float eased = 1f - (1f - u) * (1f - u);
                q.Go.transform.SetPositionAndRotation(
                    Vector3.LerpUnclamped(q.StartPos, q.EndPos, eased),
                    Quaternion.SlerpUnclamped(q.StartRot, q.EndRot, eased));
                q.Go.transform.localScale = Vector3.LerpUnclamped(q.StartScale, q.EndScale, eased);

                float alpha = q.PeakEarly
                    ? Mathf.Sin(Mathf.Min(1f, u * 3.5f) * Mathf.PI * 0.5f) * (1f - u)
                    : Mathf.Sin(u * Mathf.PI);

                Color c = q.BaseColor;
                c.a = q.BaseColor.a * Mathf.Clamp01(alpha);
                q.Mpb.SetColor(ColorPropId, c);
                q.Mpb.SetColor(BaseColorPropId, c);
                q.Renderer.SetPropertyBlock(q.Mpb);
            }
        }

        /// <summary>Warrior Sweeping Cleave / Titan Sweep crescent slash arc along the swing plane.</summary>
        public void PlayCleaveSlash(Vector3 heroPos, Vector3 forward, float reachRadius, bool isTitanSweep, bool isCrit)
        {
            if (GameSettings.LowVfxEnabled || _slashMat == null) return;
            float now = Time.unscaledTime;
            if (now - _lastSlashTime < 0.14f) return;
            _lastSlashTime = now;

            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            float visDiam = Mathf.Clamp(2.6f + (reachRadius - 2.6f) * 0.35f, 2.8f, 7.2f);
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            float roll = Random.Range(-14f, 14f);
            float swingDir = Random.value > 0.5f ? 1f : -1f;

            Quaternion startRot = Quaternion.Euler(90f, yaw - 36f * swingDir, roll);
            Quaternion endRot   = Quaternion.Euler(90f, yaw + 44f * swingDir, roll);
            Vector3 pos = heroPos + Vector3.up * 0.98f + forward * 0.55f;

            Color col = isCrit
                ? new Color(1.00f, 0.86f, 0.32f, 0.82f)
                : (isTitanSweep ? new Color(1.00f, 0.78f, 0.42f, 0.74f) : new Color(0.84f, 0.92f, 1.00f, 0.66f));

            SpawnQuad(_slashMat, pos, pos + forward * 0.35f, startRot, endRot,
                new Vector3(visDiam * 0.72f, visDiam * 0.72f, 1f),
                new Vector3(visDiam, visDiam, 1f),
                col, 0.19f, peakEarly: true);
        }

        /// <summary>Thief Double-Strike twin crimson-violet phantom X-slash glint on the target.</summary>
        public void PlayDoubleStrikeGlint(Vector3 targetPos)
        {
            if (GameSettings.LowVfxEnabled || _slashMat == null) return;
            float now = Time.unscaledTime;
            if (now - _lastDoubleTime < 0.16f) return;
            _lastDoubleTime = now;

            Camera cam = Camera.main;
            Vector3 look = cam != null ? (cam.transform.position - targetPos) : Vector3.back;
            look.y = 0f;
            if (look.sqrMagnitude < 0.001f) look = Vector3.back;
            Quaternion faceCam = Quaternion.LookRotation(-look.normalized, Vector3.up);

            Vector3 p = targetPos + Vector3.up * 0.95f;
            Color c1 = new Color(1.00f, 0.30f, 0.52f, 0.88f);
            Color c2 = new Color(0.76f, 0.36f, 1.00f, 0.82f);

            SpawnQuad(_slashMat, p, p, faceCam * Quaternion.Euler(0f, 0f, 38f), faceCam * Quaternion.Euler(0f, 0f, 52f),
                new Vector3(1.1f, 1.1f, 1f), new Vector3(2.2f, 2.2f, 1f), c1, 0.20f, peakEarly: true);
            SpawnQuad(_slashMat, p, p, faceCam * Quaternion.Euler(0f, 0f, -38f), faceCam * Quaternion.Euler(0f, 0f, -52f),
                new Vector3(1.1f, 1.1f, 1f), new Vector3(2.2f, 2.2f, 1f), c2, 0.22f, peakEarly: true);

            EmitStarBurst(p, new Color(1.00f, 0.42f, 0.62f, 0.9f), 5, 2.8f);
        }

        /// <summary>Mage Frost Nova icy-cyan expanding ground ring + Nora Squad crystal star burst.</summary>
        public void PlayFrostNova(Vector3 center, float radius)
        {
            float now = Time.unscaledTime;
            if (now - _lastFrostTime < 0.22f) return;
            _lastFrostTime = now;

            bool low = GameSettings.LowVfxEnabled;
            float visDiam = Mathf.Clamp(radius * 1.15f, 4.5f, low ? 8.5f : 14.5f);
            Vector3 p = center + Vector3.up * 0.16f;
            Quaternion flat = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            Quaternion flatEnd = flat * Quaternion.Euler(0f, 0f, 28f);

            if (_ringMat != null)
            {
                SpawnQuad(_ringMat, p, p, flat, flatEnd,
                    new Vector3(1.4f, 1.4f, 1f),
                    new Vector3(visDiam, visDiam, 1f),
                    new Color(0.45f, 0.88f, 1.00f, low ? 0.52f : 0.78f),
                    0.36f, peakEarly: true);
            }

            EmitStarBurst(center + Vector3.up * 0.75f, new Color(0.58f, 0.94f, 1.00f, 0.92f), low ? 4 : 14, 4.6f);
        }

        /// <summary>Mage Pyroblast Overdrive fiery blast (Glimvale PS_FireParticle + warm shockwave ring).</summary>
        public void PlayPyroblastOverdrive(Vector3 center, float radius)
        {
            float now = Time.unscaledTime;
            float minGap = GameSettings.LowVfxEnabled ? 0.42f : 0.24f;
            if (now - _lastPyroTime < minGap) return;
            _lastPyroTime = now;

            bool low = GameSettings.LowVfxEnabled;
            float visDiam = Mathf.Clamp(radius * 0.75f, 5.5f, low ? 9.5f : 16.5f);
            Vector3 p = center + Vector3.up * 0.18f;
            Quaternion flat = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);

            if (_ringMat != null)
            {
                SpawnQuad(_ringMat, p, p, flat, flat * Quaternion.Euler(0f, 0f, -22f),
                    new Vector3(1.8f, 1.8f, 1f),
                    new Vector3(visDiam, visDiam, 1f),
                    new Color(1.00f, 0.52f, 0.14f, low ? 0.45f : 0.76f),
                    0.34f, peakEarly: true);
            }

            EmitStarBurst(center + Vector3.up * 0.9f, new Color(1.00f, 0.68f, 0.22f, 0.90f), low ? 3 : 12, 5.2f);

            if (!low && _pyroFirePool.Count > 0)
            {
                var inst = _pyroFirePool[_pyroFireCursor];
                _pyroFireCursor = (_pyroFireCursor + 1) % _pyroFirePool.Count;
                if (inst != null)
                {
                    inst.transform.position = center + Vector3.up * 0.25f;
                    inst.SetActive(true);
                    foreach (var ps in inst.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        ps.Clear(false);
                        ps.Emit(8);
                    }
                }
            }
        }

        /// <summary>Shared zero-GC emitter for subtle T4 volcanic ember / T5 mythic gold wisps on nearby boars.</summary>
        public void EmitBoarTierWisp(Vector3 boarPos, int tierIndex)
        {
            if (GameSettings.LowVfxEnabled || _glowWispPs == null || tierIndex < 4) return;

            var emit = new ParticleSystem.EmitParams
            {
                position = boarPos + new Vector3(Random.Range(-0.55f, 0.55f), Random.Range(0.45f, 1.15f), Random.Range(-0.55f, 0.55f)),
                velocity = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.85f, 1.55f), Random.Range(-0.25f, 0.25f)),
                startSize = tierIndex >= 5 ? Random.Range(0.20f, 0.36f) : Random.Range(0.16f, 0.28f),
                startLifetime = Random.Range(0.55f, 0.95f),
                startColor = tierIndex >= 5
                    ? Color.Lerp(new Color(1.00f, 0.78f, 0.18f, 0.85f), new Color(1.00f, 0.26f, 0.16f, 0.85f), Random.value)
                    : new Color(1.00f, 0.44f, 0.08f, 0.80f)
            };
            _glowWispPs.Emit(emit, 1);
        }

        private void EmitStarBurst(Vector3 pos, Color col, int count, float speed)
        {
            if (_starBurstPs == null || count <= 0) return;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                float spd = speed * Random.Range(0.55f, 1.15f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + new Vector3(Mathf.Cos(ang) * 0.35f, Random.Range(-0.15f, 0.35f), Mathf.Sin(ang) * 0.35f),
                    velocity = new Vector3(Mathf.Cos(ang) * spd, Random.Range(0.6f, 2.2f), Mathf.Sin(ang) * spd),
                    startColor = col,
                    startSize = Random.Range(0.20f, 0.42f),
                    startLifetime = Random.Range(0.22f, 0.42f)
                };
                _starBurstPs.Emit(ep, 1);
            }
        }

        private void SpawnQuad(Material mat, Vector3 startPos, Vector3 endPos, Quaternion startRot, Quaternion endRot,
            Vector3 startScale, Vector3 endScale, Color col, float duration, bool peakEarly)
        {
            if (_quadMesh == null || mat == null) return;
            ActiveQuadEffect q;
            if (_quadPool.Count > 0)
            {
                q = _quadPool.Pop();
            }
            else
            {
                if (_activeQuads.Count >= 24) return;
                var go = new GameObject("SpellQuadVfx");
                go.transform.SetParent(transform, false);
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _quadMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                q = new ActiveQuadEffect
                {
                    Go = go,
                    Renderer = mr,
                    Mpb = new MaterialPropertyBlock()
                };
            }

            q.Renderer.sharedMaterial = mat;
            q.Age = 0f;
            q.Duration = duration;
            q.StartPos = startPos;
            q.EndPos = endPos;
            q.StartRot = startRot;
            q.EndRot = endRot;
            q.StartScale = startScale;
            q.EndScale = endScale;
            q.BaseColor = col;
            q.PeakEarly = peakEarly;

            q.Go.transform.SetPositionAndRotation(startPos, startRot);
            q.Go.transform.localScale = startScale;
            q.Mpb.SetColor(ColorPropId, col);
            q.Mpb.SetColor(BaseColorPropId, col);
            q.Renderer.SetPropertyBlock(q.Mpb);
            q.Go.SetActive(true);
            _activeQuads.Add(q);
        }
    }
}
