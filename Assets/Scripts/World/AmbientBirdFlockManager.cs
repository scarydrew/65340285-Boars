using System.Collections.Generic;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Periodic Living Sky Bird Flock Manager:
    /// - Periodically spawns picturesque flocks (3–6 birds) of 4K animated Ravens and White Pigeons
    ///   sweeping gracefully across the sky above Starter Camp and the Grand Frontier.
    /// - Uses a lightweight pooled set of birds with smooth banking turns, gentle soaring waves,
    ///   and alternating wing-flap / gliding animations — zero physics overhead!
    /// </summary>
    public sealed class AmbientBirdFlockManager : MonoBehaviour
    {
        [Header("Animated Bird Prefabs (Ravens & White Pigeons)")]
        public GameObject ravenPrefab;
        public GameObject pigeonPrefab;

        [Header("Flock Timing & Flight Tuning")]
        [SerializeField] private float initialDelaySeconds = 1.5f;
        [SerializeField] private float minFlockInterval = 14f;
        [SerializeField] private float maxFlockInterval = 26f;
        [SerializeField] private float spawnDistance = 78f;
        [SerializeField] private float minAltitudeAboveGround = 13f;
        [SerializeField] private float maxAltitudeAboveGround = 25f;
        [SerializeField] private float flightSpeed = 10.5f;

        private sealed class ActiveBird
        {
            public GameObject Go;
            public Animator Anim;
            public bool IsRaven;
            public Vector3 StartPos;
            public Vector3 Dir;
            public Vector3 Right;
            public Vector3 FlockOffset;
            public float BaseAlt;
            public float Speed;
            public float Elapsed;
            public float Duration;
            public float CurveAmp;
            public float CurveFreq;
            public float BobPhase;
            public float GlidePhase;
            public bool IsGliding;
        }

        private static readonly int HashFly   = Animator.StringToHash("Fly");
        private static readonly int HashGlide = Animator.StringToHash("Glide");

        private readonly List<ActiveBird> _active = new List<ActiveBird>(12);
        private readonly Stack<GameObject> _ravenPool = new Stack<GameObject>(8);
        private readonly Stack<GameObject> _pigeonPool = new Stack<GameObject>(8);
        private float _nextFlockTimer;
        private bool _spawnRavenNext = true;

        private void Start()
        {
            _nextFlockTimer = initialDelaySeconds;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_nextFlockTimer > 0f)
            {
                _nextFlockTimer -= dt;
                if (_nextFlockTimer <= 0f)
                {
                    SpawnPeriodicFlock();
                    _nextFlockTimer = Random.Range(minFlockInterval, maxFlockInterval);
                }
            }

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var b = _active[i];
                b.Elapsed += dt;
                if (b.Elapsed >= b.Duration || b.Go == null)
                {
                    ReturnToPool(b);
                    _active.RemoveAt(i);
                    continue;
                }

                float travel = b.Elapsed * b.Speed;
                float sway = Mathf.Sin(b.Elapsed * b.CurveFreq + b.BobPhase) * b.CurveAmp;
                float swayDeriv = Mathf.Cos(b.Elapsed * b.CurveFreq + b.BobPhase) * b.CurveAmp * b.CurveFreq;

                Vector3 flatPos = b.StartPos + b.Dir * travel + b.Right * sway + b.FlockOffset;
                float groundY = WorldHeightField.SampleHeight(flatPos.x, flatPos.z);
                float bobY = Mathf.Sin(b.Elapsed * 1.15f + b.BobPhase) * 1.4f;
                Vector3 pos = new Vector3(flatPos.x, groundY + b.BaseAlt + bobY, flatPos.z);

                Vector3 vel = b.Dir * b.Speed + b.Right * swayDeriv;
                vel.y = Mathf.Cos(b.Elapsed * 1.15f + b.BobPhase) * 1.4f * 1.15f;

                b.Go.transform.position = pos;
                if (vel.sqrMagnitude > 0.01f)
                {
                    Quaternion look = Quaternion.LookRotation(vel.normalized, Vector3.up);
                    float bank = Mathf.Clamp(-swayDeriv * 4.5f, -26f, 26f);
                    b.Go.transform.rotation = look * Quaternion.Euler(0f, 0f, bank);
                }

                // Alternate flapping flight & peaceful soaring glides
                if (b.Anim != null)
                {
                    float gWave = Mathf.Sin(b.Elapsed * 0.75f + b.GlidePhase);
                    bool wantGlide = gWave > 0.42f;
                    if (wantGlide != b.IsGliding)
                    {
                        b.IsGliding = wantGlide;
                        int h = wantGlide ? HashGlide : HashFly;
                        if (b.Anim.HasState(0, h))
                            b.Anim.CrossFade(h, 0.25f);
                    }
                }
            }
        }

        private void SpawnPeriodicFlock()
        {
            if (ravenPrefab == null && pigeonPrefab == null) return;
            if (_active.Count >= 10) return;

            bool useRaven = _spawnRavenNext;
            if (useRaven && ravenPrefab == null) useRaven = false;
            if (!useRaven && pigeonPrefab == null) useRaven = true;
            _spawnRavenNext = !_spawnRavenNext;

            Transform anchor = WorldSpawner.PlayerTransform;
            Vector3 center = anchor != null ? anchor.position : Vector3.zero;

            // Pick a scenic flight line passing gently across the player's sky
            float angleRad = Random.Range(0f, Mathf.PI * 2f);
            Vector3 dir = new Vector3(Mathf.Cos(angleRad), 0f, Mathf.Sin(angleRad)).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

            float lateralPass = Random.Range(-18f, 18f);
            Vector3 startCenter = center - dir * spawnDistance + right * lateralPass;
            float baseAlt = Random.Range(minAltitudeAboveGround, maxAltitudeAboveGround);
            float baseSpeed = flightSpeed * Random.Range(0.90f, 1.18f);
            float totalDist = spawnDistance * 2.15f;
            float duration = totalDist / baseSpeed;
            int flockSize = Random.Range(3, 6);

            for (int i = 0; i < flockSize; i++)
            {
                var go = RentBird(useRaven);
                if (go == null) break;

                // Loose V-formation / natural bird cluster
                int side = (i % 2 == 0) ? 1 : -1;
                int rank = (i + 1) / 2;
                Vector3 offset = (-dir * (rank * Random.Range(2.4f, 3.8f)))
                               + (right * (side * rank * Random.Range(2.2f, 3.5f)))
                               + new Vector3(0f, Random.Range(-1.4f, 1.8f), 0f);

                var anim = go.GetComponentInChildren<Animator>(true);
                if (anim != null)
                {
                    anim.enabled = true;
                    anim.speed = Random.Range(0.90f, 1.18f);
                    if (anim.HasState(0, HashFly))
                        anim.Play(HashFly, 0, Random.value);
                }

                float s = (useRaven ? 2.1f : 2.35f) * Random.Range(0.88f, 1.15f);
                go.transform.localScale = Vector3.one * s;
                go.SetActive(true);

                _active.Add(new ActiveBird
                {
                    Go = go,
                    Anim = anim,
                    IsRaven = useRaven,
                    StartPos = startCenter,
                    Dir = dir,
                    Right = right,
                    FlockOffset = offset,
                    BaseAlt = baseAlt + offset.y,
                    Speed = baseSpeed * Random.Range(0.96f, 1.04f),
                    Elapsed = 0f,
                    Duration = duration,
                    CurveAmp = Random.Range(4.5f, 11f),
                    CurveFreq = Random.Range(0.20f, 0.35f),
                    BobPhase = Random.Range(0f, Mathf.PI * 2f),
                    GlidePhase = Random.Range(0f, Mathf.PI * 2f),
                    IsGliding = false
                });
            }
        }

        private GameObject RentBird(bool isRaven)
        {
            var pool = isRaven ? _ravenPool : _pigeonPool;
            while (pool.Count > 0)
            {
                var pooled = pool.Pop();
                if (pooled != null) return pooled;
            }

            var prefab = isRaven ? ravenPrefab : pigeonPrefab;
            if (prefab == null) return null;
            var inst = Instantiate(prefab, transform);
            inst.name = isRaven ? "SkyRaven" : "SkyPigeon";
            return inst;
        }

        private void ReturnToPool(ActiveBird b)
        {
            if (b.Go == null) return;
            b.Go.SetActive(false);
            var pool = b.IsRaven ? _ravenPool : _pigeonPool;
            pool.Push(b.Go);
        }
    }
}
