using System.Collections.Generic;
using Incremental.Core;
using Incremental.Player;
using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Stylized Camp Meat Processor:
    /// - Catches tossed BoarCarcass Rigidbodies flying into the hopper (or press [E] near it to toss!).
    /// - Supports simultaneous Batch Processing via Heavy Crank & Batch Hopper upgrade.
    /// - Spits finished PhysicalResourceItem (Meat) Rigidbodies physically out onto the ground from the chute!
    /// </summary>
    public sealed class CampMeatProcessor : MonoBehaviour, IInteractable
    {
        [Header("Hopper & Chute")]
        public Transform hopperCenter;
        public Transform outputChutePoint;
        [SerializeField] private float hopperCatchRadius = 2.35f;

        [Header("Prefabs & Visuals")]
        public GameObject meatDropPrefab;
        public Transform grinderBody;
        public Transform crankWheel;
        public Transform progressFillBar;

        private readonly Queue<bool> _boarQueue = new Queue<bool>(128); // isGolden
        private readonly List<bool> _activeBatch = new List<bool>(32);
        private bool _isProcessing;
        private float _processElapsed;
        private float _currentDuration = 3.8f;
        private float _hudBroadcastTimer;
        private bool _grinderAtRest = true;
        private Vector3 _grinderBaseLocalPos;

        public Vector3 HopperCenter => hopperCenter != null ? hopperCenter.position : transform.position + Vector3.up * 1.4f;
        public int QueuedBoarCount => _boarQueue.Count + _activeBatch.Count;
        public bool IsProcessing => _isProcessing;
        public int OutputGroundSpitCount { get; private set; }
        public float Progress01 => _isProcessing && _currentDuration > 0.01f
            ? Mathf.Clamp01(_processElapsed / _currentDuration)
            : 0f;

        public string PromptText
        {
            get
            {
                var carry = PlayerCarryInventory.Instance;
                if (carry == null || carry.CarriedBoarCount == 0)
                    return "[E] Meat Processor";
                if (StatCalculator.HasBulkDepositUnlocked(GameState.Instance) && carry.CarriedBoarCount > 1)
                    return $"[E] Deposit ALL Boars into Processor (x{carry.CarriedBoarCount})";
                int burst = StatCalculator.GetTossBurstCount(GameState.Instance);
                return burst > 1 && carry.CarriedBoarCount > 1
                    ? $"[E] Toss Boars into Processor (x{Mathf.Min(burst, carry.CarriedBoarCount)})"
                    : "[E] Toss Boar into Meat Processor";
            }
        }

        public Vector3 InteractPosition => transform.position;
        public bool IsInteractAvailable =>
            PlayerCarryInventory.Instance != null && PlayerCarryInventory.Instance.CarriedBoarCount > 0;

        public void Interact()
        {
            var carry = PlayerCarryInventory.Instance;
            if (carry != null && carry.CarriedBoarCount > 0)
            {
                var ctrl = carry.GetComponent<ThirdPersonController>();
                ctrl?.FaceToward(HopperCenter);
                if (StatCalculator.HasBulkDepositUnlocked(GameState.Instance))
                    carry.TryDepositAllBoars(this);
                else
                    carry.TryTossBoar(HopperCenter, StatCalculator.GetTossBurstCount(GameState.Instance));
            }
        }

        private void OnEnable() => InteractableRegistry.Register(this);
        private void OnDisable() => InteractableRegistry.Unregister(this);

        private void Awake()
        {
            if (grinderBody != null)
                _grinderBaseLocalPos = grinderBody.localPosition;
        }

        private void Start()
        {
            UpdateProgressBar(0f);
            BroadcastState();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (WorldDropManager.ActiveThrownCarcassCount > 0)
                CatchThrownBoars();

            if (!_isProcessing && _boarQueue.Count > 0)
            {
                _activeBatch.Clear();
                int batchCap = StatCalculator.GetProcessorBatchSize(GameState.Instance);
                while (_activeBatch.Count < batchCap && _boarQueue.Count > 0)
                    _activeBatch.Add(_boarQueue.Dequeue());

                _isProcessing = true;
                _grinderAtRest = false;
                _processElapsed = 0f;
                _hudBroadcastTimer = 0f;
                _currentDuration = StatCalculator.GetMeatProcessDuration(GameState.Instance);
                BroadcastState();
            }

            if (_isProcessing)
            {
                _processElapsed += dt;
                float p = Mathf.Clamp01(_processElapsed / Mathf.Max(0.1f, _currentDuration));
                UpdateProgressBar(p);
                AnimateMachine(dt);

                _hudBroadcastTimer += dt;
                if (_hudBroadcastTimer >= 0.10f)
                {
                    _hudBroadcastTimer = 0f;
                    BroadcastState();
                }

                if (_processElapsed >= _currentDuration)
                    FinishBatchAndSpitMeat();
            }
            else if (!_grinderAtRest)
            {
                if (grinderBody != null)
                {
                    grinderBody.localPosition = Vector3.Lerp(grinderBody.localPosition, _grinderBaseLocalPos, dt * 10f);
                    if ((grinderBody.localPosition - _grinderBaseLocalPos).sqrMagnitude < 0.00001f)
                    {
                        grinderBody.localPosition = _grinderBaseLocalPos;
                        _grinderAtRest = true;
                    }
                }
                else
                {
                    _grinderAtRest = true;
                }
                UpdateProgressBar(0f);
            }
        }

        public void EnqueueBoarSilent(bool isGolden)
        {
            _boarQueue.Enqueue(isGolden);
            BroadcastState();
        }

        public void EnqueueBoar(bool isGolden)
        {
            _boarQueue.Enqueue(isGolden);
            GameEvents.RaiseBoarLoadedInProcessor(isGolden);
            GameEvents.RaiseFloatingText(
                HopperCenter + Vector3.up * 0.85f,
                isGolden ? "Grinding Golden Boar!" : "Grinding Boar...",
                isGolden ? Palette.GoldenBoar : Palette.CampfireFlame,
                isGolden);
            BroadcastState();
        }

        public void ClearAll()
        {
            _boarQueue.Clear();
            _activeBatch.Clear();
            _isProcessing = false;
            _processElapsed = 0f;
            OutputGroundSpitCount = 0;
            UpdateProgressBar(0f);
            BroadcastState();
        }

        private void CatchThrownBoars()
        {
            float rSq = hopperCatchRadius * hopperCatchRadius;
            Vector3 center = HopperCenter;
            var list = WorldDropManager.ActiveCarcasses;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var carcass = list[i];
                if (carcass == null || carcass.IsConsumed || !carcass.WasThrown) continue;
                if ((carcass.transform.position - center).sqrMagnitude <= rSq)
                {
                    bool golden = carcass.IsGolden;
                    carcass.ConsumeByProcessor();
                    EnqueueBoar(golden);
                }
            }
        }

        private void FinishBatchAndSpitMeat()
        {
            _isProcessing = false;
            _processElapsed = 0f;

            var state = GameState.Instance;
            double totalMeat = 0.0;
            for (int i = 0; i < _activeBatch.Count; i++)
                totalMeat += StatCalculator.RollDropAmount(state, TargetKind.Boar, _activeBatch[i]);
            _activeBatch.Clear();

            int chunks = totalMeat < 3.0 ? (int)System.Math.Max(1.0, System.Math.Round(totalMeat)) : 3;
            double baseVal = System.Math.Floor(totalMeat / chunks);
            double rem = totalMeat - baseVal * chunks;

            Vector3 chuteOrigin = outputChutePoint != null
                ? outputChutePoint.position
                : transform.position + transform.right * 1.4f + Vector3.up * 1.15f;

            Vector3 spitDir = outputChutePoint != null ? outputChutePoint.forward : transform.right;
            spitDir.y = 0f;
            if (spitDir.sqrMagnitude < 0.001f) spitDir = transform.forward;
            spitDir.Normalize();
            Vector3 spitRight = Vector3.Cross(Vector3.up, spitDir).normalized;

            for (int i = 0; i < chunks; i++)
            {
                double val = baseVal + (i == 0 ? rem : 0.0);
                if (val <= 0) continue;

                // Arc meat noticeably farther out into a clean collection pile well clear of the loading zone!
                float lateral = Random.Range(-0.95f, 0.95f);
                float forwardSpeed = Random.Range(5.1f, 6.7f);
                float upwardSpeed = Random.Range(3.2f, 4.2f);
                Vector3 vel = spitDir * forwardSpeed + spitRight * lateral + Vector3.up * upwardSpeed;

                if (WorldDropManager.Instance != null)
                {
                    // allowMerge: false so every processed batch physically adds to a huge, satisfying pile of meat on the ground!
                    WorldDropManager.Instance.SpawnResource(meatDropPrefab, ResourceType.Meat, val, chuteOrigin, vel, thrown: false, allowMerge: false);
                }
                else
                {
                    GameObject obj = meatDropPrefab != null
                        ? Instantiate(meatDropPrefab, chuteOrigin, Random.rotation)
                        : CreateFallbackMeat(chuteOrigin);
                    var meat = obj.GetComponent<PhysicalResourceItem>() ?? obj.AddComponent<PhysicalResourceItem>();
                    meat.Initialize(ResourceType.Meat, val, chuteOrigin, vel, thrown: false);
                }
                OutputGroundSpitCount++;
            }

            GameEvents.RaiseFloatingText(
                chuteOrigin + Vector3.up * 0.7f,
                $"+{BigNum.Format(totalMeat)} Meat Spat Out!",
                Palette.MeatRed,
                totalMeat >= 5.0);

            BroadcastState();
        }

        private void AnimateMachine(float dt)
        {
            if (crankWheel != null)
                crankWheel.Rotate(0f, 0f, -290f * dt, Space.Self);

            if (grinderBody != null)
            {
                float shakeX = Mathf.Sin(Time.time * 44f) * 0.03f;
                float shakeY = Mathf.Abs(Mathf.Sin(Time.time * 26f)) * 0.04f;
                grinderBody.localPosition = _grinderBaseLocalPos + new Vector3(shakeX, shakeY, 0f);
            }
        }

        private void UpdateProgressBar(float p)
        {
            if (progressFillBar == null) return;
            bool visible = p > 0.001f;
            if (progressFillBar.parent != null && progressFillBar.parent.name == "ProgressBar")
                progressFillBar.parent.gameObject.SetActive(visible);
            progressFillBar.gameObject.SetActive(visible);
            progressFillBar.localScale = new Vector3(Mathf.Max(0.02f, p * 1.56f), 0.14f, 0.14f);
            progressFillBar.localPosition = new Vector3(-0.78f + (p * 1.56f) * 0.5f, 0f, -0.02f);
        }

        private void BroadcastState()
        {
            float rem = _isProcessing ? Mathf.Max(0f, _currentDuration - _processElapsed) : 0f;
            GameEvents.RaiseProcessorChanged(QueuedBoarCount, 0, Progress01, rem);
        }

        private static GameObject CreateFallbackMeat(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.46f, 0.20f, 0.32f);
            return go;
        }
    }
}
