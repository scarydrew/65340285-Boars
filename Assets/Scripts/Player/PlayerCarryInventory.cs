using System.Collections.Generic;
using Incremental.Core;
using Incremental.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Player
{
    public enum CarryKind
    {
        Boar,
        GoldenBoar,
        Meat,
        Wood,
        Stone
    }

    public struct CarriedEntry
    {
        public CarryKind Kind;
        public double Value;
    }

    /// <summary>
    /// Unified hands-on carrying inventory (Shred a Billion Dollars / Can 'Em All style):
    /// - Single unified carry capacity starting at 1 item total (Boar, Meat, Wood, OR Stone)!
    /// - Manually pick up ground items with [E] (plus Wide Scoop multi-pickup once upgraded!).
    /// - Character physically cradles carried items IN BOTH HANDS in front of them.
    /// - Manually toss carried items ([E] at Processor/Storage Chest, or [Q]/RMB anywhere).
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class PlayerCarryInventory : MonoBehaviour
    {
        public static PlayerCarryInventory Instance { get; private set; }

        [Header("Hands Carry Anchor")]
        public Transform handsCarryAnchor;
        public PlayerProceduralAnim proceduralAnim;

        [Header("Spawn Prefabs for Tossing")]
        public GameObject boarCarcassPrefab;
        public GameObject meatDropPrefab;
        public GameObject woodDropPrefab;
        public GameObject stoneDropPrefab;

        [Header("In-Hand Visual Materials")]
        public Material boarHideMat;
        public Material boarGoldenMat;
        public Material meatCutMat;
        public Material woodLogMat;
        public Material stoneChunkMat;
        public Material boneMat;

        private readonly List<CarriedEntry> _items = new List<CarriedEntry>(64);
        private readonly List<GameObject> _handVisuals = new List<GameObject>(16);
        private readonly Collider[] _scoopBuffer = new Collider[96];

        public int TotalCarriedCount => _items.Count;
        public int MaxCarryCapacity => StatCalculator.GetMaxCarryCapacity(GameState.Instance);
        public bool CanCarryMore => _items.Count < MaxCarryCapacity;
        public bool IsCarryingAnything => _items.Count > 0;

        public int CarriedBoarCount => CountKinds(CarryKind.Boar, CarryKind.GoldenBoar);
        public int CarriedMeatCount => CountKind(CarryKind.Meat);
        public int CarriedWoodCount => CountKind(CarryKind.Wood);
        public int CarriedStoneCount => CountKind(CarryKind.Stone);
        public int CarriedStorableCount => CarriedMeatCount + CarriedWoodCount + CarriedStoneCount;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (proceduralAnim == null)
                proceduralAnim = GetComponent<PlayerProceduralAnim>();
        }

        private void OnEnable()
        {
            GameEvents.OnCharacterUpgraded += HandleUpgrade;
            GameEvents.OnCampUpgraded += HandleUpgrade;
        }

        private void OnDisable()
        {
            GameEvents.OnCharacterUpgraded -= HandleUpgrade;
            GameEvents.OnCampUpgraded -= HandleUpgrade;
        }

        private void Start()
        {
            BroadcastCarry();
        }

        public bool TryPickupBoar(bool isGolden)
        {
            if (!CanCarryMore) return false;
            _items.Add(new CarriedEntry { Kind = isGolden ? CarryKind.GoldenBoar : CarryKind.Boar, Value = 1.0 });
            OnPickedUpFeedback(isGolden ? "Picked Up Golden Boar!" : "Picked Up Boar!", isGolden ? Palette.GoldenBoar : Palette.WoodBrown, isGolden);
            return true;
        }

        public bool TryPickupResource(ResourceType type, double value)
        {
            if (!CanCarryMore) return false;
            CarryKind ck = type switch
            {
                ResourceType.Meat => CarryKind.Meat,
                ResourceType.Wood => CarryKind.Wood,
                _ => CarryKind.Stone
            };
            double clampedVal = System.Math.Max(1.0, value);
            _items.Add(new CarriedEntry { Kind = ck, Value = clampedVal });

            string label = type switch
            {
                ResourceType.Meat => clampedVal > 1.0 ? $"Picked Up {BigNum.Format(clampedVal)} Meat!" : "Picked Up Meat!",
                ResourceType.Wood => clampedVal > 1.0 ? $"Picked Up {BigNum.Format(clampedVal)} Wood!" : "Picked Up Wood!",
                _ => clampedVal > 1.0 ? $"Picked Up {BigNum.Format(clampedVal)} Stone!" : "Picked Up Stone!"
            };
            Color col = type switch
            {
                ResourceType.Meat => Palette.MeatRed,
                ResourceType.Wood => Palette.WoodBrown,
                _ => Palette.StoneGray
            };
            OnPickedUpFeedback(label, col, false);
            return true;
        }

        /// <summary>
        /// Picks up the primary fallen BoarCarcass and, if Wide Scoop is unlocked,
        /// sweeps additional nearby BoarCarcasses up to MaxCarryCapacity!
        /// </summary>
        public bool TryPickupBoarWithScoop(BoarCarcass primary)
        {
            if (primary == null || primary.IsConsumed || !CanCarryMore) return false;

            Vector3 origin = primary.transform.position;
            bool primaryGolden = primary.IsGolden;
            _items.Add(new CarriedEntry { Kind = primaryGolden ? CarryKind.GoldenBoar : CarryKind.Boar, Value = 1.0 });
            primary.MarkPickedUp();
            int scooped = 1;

            float scoopRadius = StatCalculator.GetScoopRadius(GameState.Instance);
            if (scoopRadius > 0.1f && CanCarryMore)
            {
                int hits = Physics.OverlapSphereNonAlloc(origin, scoopRadius, _scoopBuffer);
                for (int i = 0; i < hits && CanCarryMore; i++)
                {
                    var col = _scoopBuffer[i];
                    if (col == null) continue;
                    var other = col.GetComponentInParent<BoarCarcass>();
                    if (other != null && !other.IsConsumed && other.IsInteractAvailable)
                    {
                        _items.Add(new CarriedEntry { Kind = other.IsGolden ? CarryKind.GoldenBoar : CarryKind.Boar, Value = 1.0 });
                        other.MarkPickedUp();
                        scooped++;
                    }
                }
            }

            string msg = scooped > 1
                ? $"SCOOPED x{scooped} Boars!"
                : (primaryGolden ? "Picked Up Golden Boar!" : "Picked Up Boar!");
            OnPickedUpFeedback(msg, primaryGolden || scooped > 1 ? Palette.GoldenBoar : Palette.WoodBrown, scooped > 1 || primaryGolden);
            return true;
        }

        /// <summary>
        /// Picks up the primary ground PhysicalResourceItem (Meat/Wood/Stone) and, if Wide Scoop is unlocked,
        /// sweeps additional nearby ground resources up to MaxCarryCapacity!
        /// </summary>
        public bool TryPickupResourceWithScoop(PhysicalResourceItem primary)
        {
            if (primary == null || primary.IsConsumed || !CanCarryMore) return false;

            Vector3 origin = primary.transform.position;
            ResourceType rType = primary.ResourceType;
            double firstVal = primary.Value;
            AddEntryForResource(rType, firstVal);
            primary.MarkPickedUp();
            int scooped = 1;

            float scoopRadius = StatCalculator.GetScoopRadius(GameState.Instance);
            if (scoopRadius > 0.1f && CanCarryMore)
            {
                int hits = Physics.OverlapSphereNonAlloc(origin, scoopRadius, _scoopBuffer);
                for (int i = 0; i < hits && CanCarryMore; i++)
                {
                    var col = _scoopBuffer[i];
                    if (col == null) continue;
                    var other = col.GetComponentInParent<PhysicalResourceItem>();
                    if (other != null && !other.IsConsumed && other.IsInteractAvailable)
                    {
                        AddEntryForResource(other.ResourceType, other.Value);
                        other.MarkPickedUp();
                        scooped++;
                    }
                }
            }

            Color colTint = rType switch
            {
                ResourceType.Meat => Palette.MeatRed,
                ResourceType.Wood => Palette.WoodBrown,
                _ => Palette.StoneGray
            };
            string msg = scooped > 1
                ? $"SCOOPED x{scooped} Items!"
                : (firstVal > 1.0 ? $"Picked Up {BigNum.Format(firstVal)} {primary.DisplayName}!" : $"Picked Up {primary.DisplayName}!");
            OnPickedUpFeedback(msg, scooped > 1 ? Palette.XpGold : colTint, scooped > 1);
            return true;
        }

        public bool TryTossBoar(Vector3? aimTarget = null, int maxBurst = 1)
        {
            int tossed = 0;
            for (int b = 0; b < Mathf.Max(1, maxBurst); b++)
            {
                int idx = FindLastIndex(CarryKind.Boar, CarryKind.GoldenBoar);
                if (idx < 0) break;

                var entry = _items[idx];
                _items.RemoveAt(idx);
                SpawnThrownBoar(entry.Kind == CarryKind.GoldenBoar, aimTarget, b);
                tossed++;
            }

            if (tossed == 0) return false;
            OnTossedFeedback();
            return true;
        }

        public bool TryTossStorable(Vector3? aimTarget = null, int maxBurst = 1)
        {
            int tossed = 0;
            for (int b = 0; b < Mathf.Max(1, maxBurst); b++)
            {
                int idx = FindLastStorableIndex();
                if (idx < 0) break;

                var entry = _items[idx];
                _items.RemoveAt(idx);
                ResourceType rt = entry.Kind switch
                {
                    CarryKind.Meat => ResourceType.Meat,
                    CarryKind.Wood => ResourceType.Wood,
                    _ => ResourceType.Stone
                };
                SpawnThrownResource(rt, entry.Value, aimTarget, b);
                tossed++;
            }

            if (tossed == 0) return false;
            OnTossedFeedback();
            return true;
        }

        /// <summary>
        /// Free-throw with [Q] or RMB: smartly aims at Storage Chest if carrying storable resources nearby,
        /// or Meat Processor if carrying boars nearby, else throws the top item forward!
        /// </summary>
        public bool TryTossAny()
        {
            if (_items.Count == 0) return false;
            int burst = StatCalculator.GetTossBurstCount(GameState.Instance);

            var chest = FindAnyObjectByType<CampStorageChest>();
            if (CarriedStorableCount > 0 && chest != null &&
                Vector3.Distance(transform.position, chest.DepositCenter) <= 8.0f)
            {
                return TryTossStorable(chest.DepositCenter, burst);
            }

            var proc = FindAnyObjectByType<CampMeatProcessor>();
            if (CarriedBoarCount > 0 && proc != null &&
                Vector3.Distance(transform.position, proc.HopperCenter) <= 8.0f)
            {
                return TryTossBoar(proc.HopperCenter, burst);
            }

            // Otherwise toss whatever is on top of our arms!
            var top = _items[_items.Count - 1];
            if (top.Kind == CarryKind.Boar || top.Kind == CarryKind.GoldenBoar)
                return TryTossBoar(null, 1);

            return TryTossStorable(null, 1);
        }

        public void ClearAll()
        {
            _items.Clear();
            RebuildHandVisuals();
            BroadcastCarry();
        }

        private void AddEntryForResource(ResourceType type, double value)
        {
            CarryKind ck = type switch
            {
                ResourceType.Meat => CarryKind.Meat,
                ResourceType.Wood => CarryKind.Wood,
                _ => CarryKind.Stone
            };
            _items.Add(new CarriedEntry { Kind = ck, Value = System.Math.Max(1.0, value) });
        }

        private void SpawnThrownBoar(bool isGolden, Vector3? aimTarget, int burstIdx)
        {
            Vector3 launchOrigin = GetLaunchOrigin(burstIdx);
            Vector3 velocity = ComputeTossVelocity(launchOrigin, aimTarget, forwardSpeed: 7.4f, upSpeed: 4.5f, burstIdx);

            GameObject go = boarCarcassPrefab != null
                ? Instantiate(boarCarcassPrefab, launchOrigin, transform.rotation)
                : CreateFallbackTossBody(launchOrigin);

            var carcass = go.GetComponent<BoarCarcass>() ?? go.AddComponent<BoarCarcass>();
            carcass.Initialize(isGolden, launchOrigin, velocity, thrown: true);
        }

        private void SpawnThrownResource(ResourceType type, double value, Vector3? aimTarget, int burstIdx)
        {
            Vector3 launchOrigin = GetLaunchOrigin(burstIdx);
            Vector3 velocity = ComputeTossVelocity(launchOrigin, aimTarget, forwardSpeed: 7.8f, upSpeed: 4.2f, burstIdx);

            GameObject prefab = type switch
            {
                ResourceType.Meat => meatDropPrefab,
                ResourceType.Wood => woodDropPrefab,
                _ => stoneDropPrefab
            };

            GameObject go = prefab != null
                ? Instantiate(prefab, launchOrigin, transform.rotation)
                : CreateFallbackResourceItem(launchOrigin, type);

            var item = go.GetComponent<PhysicalResourceItem>() ?? go.AddComponent<PhysicalResourceItem>();
            item.Initialize(type, value, launchOrigin, velocity, thrown: true);
        }

        private Vector3 GetLaunchOrigin(int burstIdx)
        {
            Vector3 basePos = handsCarryAnchor != null
                ? handsCarryAnchor.position + transform.forward * 0.35f + Vector3.up * 0.25f
                : transform.position + Vector3.up * 1.25f + transform.forward * 0.7f;

            if (burstIdx > 0)
                basePos += transform.right * Random.Range(-0.28f, 0.28f) + Vector3.up * (burstIdx * 0.08f);
            return basePos;
        }

        private Vector3 ComputeTossVelocity(Vector3 origin, Vector3? targetPos, float forwardSpeed, float upSpeed, int burstIdx)
        {
            if (targetPos.HasValue)
            {
                float flightTime = 0.45f + Mathf.Min(0.18f, burstIdx * 0.03f);
                Vector3 disp = targetPos.Value - origin;
                Vector3 planar = new Vector3(disp.x, 0f, disp.z) / flightTime;
                float vy = (disp.y - 0.5f * Physics.gravity.y * flightTime * flightTime) / flightTime;
                return new Vector3(planar.x, Mathf.Clamp(vy, 2.8f, 9.8f), planar.z);
            }

            return transform.forward * forwardSpeed + Vector3.up * upSpeed;
        }

        private void OnPickedUpFeedback(string popupText, Color color, bool isLarge)
        {
            proceduralAnim?.TriggerPickupAnim();
            GameEvents.RaiseManualPickup();
            RebuildHandVisuals();
            BroadcastCarry();
            GameEvents.RaiseFloatingText(transform.position + Vector3.up * 2.15f, popupText, color, isLarge);
        }

        private void OnTossedFeedback()
        {
            proceduralAnim?.TriggerTossAnim();
            GameEvents.RaiseManualToss();
            RebuildHandVisuals();
            BroadcastCarry();
        }

        private void HandleUpgrade(string _)
        {
            BroadcastCarry();
        }

        private void BroadcastCarry()
        {
            proceduralAnim?.SetCarryingState(IsCarryingAnything);
            GameEvents.RaiseCarryChanged(new CarrySummary
            {
                Total = _items.Count,
                MaxCapacity = MaxCarryCapacity,
                Boars = CarriedBoarCount,
                Meat = CarriedMeatCount,
                Wood = CarriedWoodCount,
                Stone = CarriedStoneCount
            });
        }

        private int CountKind(CarryKind k)
        {
            int n = 0;
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].Kind == k) n++;
            return n;
        }

        private int CountKinds(CarryKind a, CarryKind b)
        {
            int n = 0;
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].Kind == a || _items[i].Kind == b) n++;
            return n;
        }

        private int FindLastIndex(CarryKind a, CarryKind b)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
                if (_items[i].Kind == a || _items[i].Kind == b) return i;
            return -1;
        }

        private int FindLastStorableIndex()
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var k = _items[i].Kind;
                if (k == CarryKind.Meat || k == CarryKind.Wood || k == CarryKind.Stone)
                    return i;
            }
            return -1;
        }

        private void RebuildHandVisuals()
        {
            for (int i = 0; i < _handVisuals.Count; i++)
                if (_handVisuals[i] != null) Destroy(_handVisuals[i]);
            _handVisuals.Clear();

            if (handsCarryAnchor == null) return;

            float y = 0f;
            int visibleCount = Mathf.Min(6, _items.Count);
            for (int i = 0; i < visibleCount; i++)
            {
                var entry = _items[i];
                GameObject vis;
                float stepY;
                switch (entry.Kind)
                {
                    case CarryKind.Boar:
                    case CarryKind.GoldenBoar:
                        vis = CreateCompactBoarVisual(handsCarryAnchor, entry.Kind == CarryKind.GoldenBoar);
                        vis.transform.localRotation = Quaternion.Euler(0f, 90f + (i % 2 == 0 ? 6f : -6f), 0f);
                        stepY = 0.34f;
                        break;
                    case CarryKind.Meat:
                        vis = CreateMeatCutVisual(handsCarryAnchor);
                        vis.transform.localRotation = Quaternion.Euler(0f, i * 18f, 0f);
                        stepY = 0.16f;
                        break;
                    case CarryKind.Wood:
                        vis = CreateWoodLogVisual(handsCarryAnchor);
                        vis.transform.localRotation = Quaternion.Euler(0f, 90f + (i % 2 == 0 ? 5f : -5f), 0f);
                        stepY = 0.20f;
                        break;
                    default:
                        vis = CreateStoneChunkVisual(handsCarryAnchor);
                        vis.transform.localRotation = Quaternion.Euler(i * 15f, i * 28f, 0f);
                        stepY = 0.24f;
                        break;
                }
                vis.transform.localPosition = new Vector3(0f, y, 0f);
                _handVisuals.Add(vis);
                y += stepY;
            }
        }

        private GameObject CreateCompactBoarVisual(Transform parent, bool isGolden)
        {
            var root = new GameObject("HandBoar");
            root.transform.SetParent(parent, false);
            Material bodyMat = isGolden && boarGoldenMat != null ? boarGoldenMat : boarHideMat;
            CreateNoColliderPart(root.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.40f, 0.32f, 0.56f), bodyMat);
            CreateNoColliderPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.04f, 0.30f), Vector3.zero, new Vector3(0.26f, 0.22f, 0.24f), bodyMat);
            CreateNoColliderPart(root.transform, PrimitiveType.Cube, new Vector3(-0.09f, 0.04f, 0.42f), new Vector3(-20f, 0f, 18f), new Vector3(0.04f, 0.12f, 0.04f), boneMat);
            CreateNoColliderPart(root.transform, PrimitiveType.Cube, new Vector3(0.09f, 0.04f, 0.42f), new Vector3(-20f, 0f, -18f), new Vector3(0.04f, 0.12f, 0.04f), boneMat);
            return root;
        }

        private GameObject CreateMeatCutVisual(Transform parent)
        {
            var root = new GameObject("HandMeat");
            root.transform.SetParent(parent, false);
            CreateNoColliderPart(root.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.40f, 0.14f, 0.28f), meatCutMat);
            CreateNoColliderPart(root.transform, PrimitiveType.Cylinder, new Vector3(0.10f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.07f, 0.14f, 0.07f), boneMat);
            return root;
        }

        private GameObject CreateWoodLogVisual(Transform parent)
        {
            var root = new GameObject("HandWood");
            root.transform.SetParent(parent, false);
            CreateNoColliderPart(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(0.20f, 0.32f, 0.20f), woodLogMat);
            return root;
        }

        private GameObject CreateStoneChunkVisual(Transform parent)
        {
            var root = new GameObject("HandStone");
            root.transform.SetParent(parent, false);
            CreateNoColliderPart(root.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.zero, new Vector3(0.32f, 0.24f, 0.28f), stoneChunkMat);
            return root;
        }

        private GameObject CreateFallbackTossBody(Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.7f, 0.5f, 0.9f);
            return go;
        }

        private GameObject CreateFallbackResourceItem(Vector3 pos, ResourceType type)
        {
            var go = GameObject.CreatePrimitive(type == ResourceType.Wood ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            go.transform.position = pos;
            go.transform.localScale = type == ResourceType.Wood
                ? new Vector3(0.26f, 0.35f, 0.26f)
                : new Vector3(0.44f, 0.24f, 0.34f);
            return go;
        }

        private static GameObject CreateNoColliderPart(Transform parent, PrimitiveType type, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var rend = go.GetComponent<Renderer>();
            if (rend != null && mat != null) rend.sharedMaterial = mat;
            return go;
        }
    }
}
