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
        public HeroEquipmentVisuals equipmentVisuals;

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

        private readonly List<CarriedEntry> _items = new List<CarriedEntry>(256);
        private readonly List<GameObject> _handVisuals = new List<GameObject>(16);
        private int _boarCount;
        private int _meatCount;
        private int _woodCount;
        private int _stoneCount;
        private CampStorageChest _cachedChest;
        private CampMeatProcessor _cachedProcessor;
        private float _magnetTickTimer;
        private float _lastMagnetSfxTime = -10f;
        private ActiveMenu _activeMenu = ActiveMenu.Title;

        public int TotalCarriedCount => _items.Count;
        public int MaxCarryCapacity => StatCalculator.GetMaxCarryCapacity(GameState.Instance);
        public bool CanCarryMore => _items.Count < MaxCarryCapacity;
        public bool IsCarryingAnything => _items.Count > 0;

        public int CarriedBoarCount => _boarCount;
        public int CarriedMeatCount => _meatCount;
        public int CarriedWoodCount => _woodCount;
        public int CarriedStoneCount => _stoneCount;
        public int CarriedStorableCount => _meatCount + _woodCount + _stoneCount;

        private void AddCarriedEntry(CarriedEntry entry)
        {
            _items.Add(entry);
            AdjustKindCounter(entry.Kind, 1);

            if (GameState.Instance != null &&
                GameState.Instance.TryConsumeOnboardingHint(entry.Kind, out string hintKey, out string kicker, out string body))
            {
                GameEvents.RaiseOnboardingHint(hintKey, kicker, body);
            }
        }

        private CarriedEntry RemoveCarriedAt(int index)
        {
            var entry = _items[index];
            _items.RemoveAt(index);
            AdjustKindCounter(entry.Kind, -1);
            return entry;
        }

        private void ClearCarriedEntries()
        {
            _items.Clear();
            _boarCount = 0;
            _meatCount = 0;
            _woodCount = 0;
            _stoneCount = 0;
        }

        private void AdjustKindCounter(CarryKind kind, int delta)
        {
            switch (kind)
            {
                case CarryKind.Boar:
                case CarryKind.GoldenBoar: _boarCount = Mathf.Max(0, _boarCount + delta); break;
                case CarryKind.Meat:       _meatCount = Mathf.Max(0, _meatCount + delta); break;
                case CarryKind.Wood:       _woodCount = Mathf.Max(0, _woodCount + delta); break;
                default:                   _stoneCount = Mathf.Max(0, _stoneCount + delta); break;
            }
        }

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
            if (equipmentVisuals == null)
                equipmentVisuals = GetComponent<HeroEquipmentVisuals>();
        }

        private void OnEnable()
        {
            GameEvents.OnCharacterUpgraded += HandleUpgrade;
            GameEvents.OnCampUpgraded += HandleUpgrade;
            GameEvents.OnEquipmentChanged += HandleEquipmentChanged;
            GameEvents.OnMenuStateChanged += HandleMenuStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnCharacterUpgraded -= HandleUpgrade;
            GameEvents.OnCampUpgraded -= HandleUpgrade;
            GameEvents.OnEquipmentChanged -= HandleEquipmentChanged;
            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
        }

        private void HandleMenuStateChanged(ActiveMenu menu) => _activeMenu = menu;

        private void Update()
        {
            if (_activeMenu != ActiveMenu.None || !CanCarryMore) return;

            float magnetRadius = StatCalculator.GetAutoMagnetRadius(GameState.Instance);
            if (magnetRadius <= 0.1f) return;

            _magnetTickTimer += Time.deltaTime;
            if (_magnetTickTimer < 0.12f) return;
            _magnetTickTimer = 0f;

            RunAutoMagnetSweep(magnetRadius);
        }

        private void RunAutoMagnetSweep(float radius)
        {
            float radSq = radius * radius;
            Vector3 pPos = transform.position;
            bool useBackpack = GameState.Instance != null && GameState.Instance.HasEquippedBackpack;
            int collected = 0;
            int warpFx = 0;

            var carcasses = WorldDropManager.ActiveCarcasses;
            for (int i = carcasses.Count - 1; i >= 0 && CanCarryMore; i--)
            {
                var c = carcasses[i];
                if (c == null || c.IsConsumed || c.WasThrown || c.Age < 0.28f) continue;
                Vector3 d = c.transform.position - pPos;
                if (d.x * d.x + d.z * d.z > radSq) continue;

                bool g = c.IsGolden;
                Vector3 pos = c.transform.position;
                AddCarriedEntry(new CarriedEntry { Kind = g ? CarryKind.GoldenBoar : CarryKind.Boar, Value = 1.0 });
                if (useBackpack && warpFx < 5) { SpawnWarpVisualForBoar(pos, g); warpFx++; }
                c.MarkPickedUp();
                collected++;
            }

            var resources = WorldDropManager.ActiveResources;
            for (int i = resources.Count - 1; i >= 0 && CanCarryMore; i--)
            {
                var r = resources[i];
                if (r == null || r.IsConsumed || r.WasThrown || r.Age < 0.28f) continue;
                // Keep meat spat out by the Meat Processor in a satisfying ground pile for manual [E] Wide Scoop!
                if (r.ResourceType == ResourceType.Meat) continue;
                Vector3 d = r.transform.position - pPos;
                if (d.x * d.x + d.z * d.z > radSq) continue;

                ResourceType rt = r.ResourceType;
                double val = r.Value;
                Vector3 pos = r.transform.position;
                AddEntryForResource(rt, val);
                if (useBackpack && warpFx < 5) { SpawnWarpVisualForResource(pos, rt); warpFx++; }
                r.MarkPickedUp();
                collected++;
            }

            if (collected <= 0) return;

            if (Time.unscaledTime - _lastMagnetSfxTime >= 0.16f)
            {
                _lastMagnetSfxTime = Time.unscaledTime;
                if (useBackpack) GameEvents.RaiseBackpackWarp();
                else GameEvents.RaiseManualPickup();
            }
            RebuildHandVisuals();
            BroadcastCarry();

            if (collected >= 2)
            {
                GameEvents.RaiseFloatingText(
                    transform.position + Vector3.up * 2.25f,
                    $"MAGNET x{collected}!",
                    Palette.XpGold,
                    collected >= 8);
            }
        }

        private void Start()
        {
            BroadcastCarry();
        }

        public bool TryPickupBoar(bool isGolden)
        {
            if (!CanCarryMore) return false;
            AddCarriedEntry(new CarriedEntry { Kind = isGolden ? CarryKind.GoldenBoar : CarryKind.Boar, Value = 1.0 });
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
            AddCarriedEntry(new CarriedEntry { Kind = ck, Value = clampedVal });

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
        /// sweeps ALL nearby fallen carcasses AND resource drops directly via WorldDropManager
        /// (never clogged by live boar/tree colliders in OverlapSphere!) up to MaxCarryCapacity!
        /// </summary>
        public bool TryPickupBoarWithScoop(BoarCarcass primary)
        {
            if (primary == null || primary.IsConsumed || !CanCarryMore) return false;

            bool useBackpack = GameState.Instance != null && GameState.Instance.HasEquippedBackpack;
            Vector3 origin = primary.transform.position;
            bool primaryGolden = primary.IsGolden;
            AddCarriedEntry(new CarriedEntry { Kind = primaryGolden ? CarryKind.GoldenBoar : CarryKind.Boar, Value = 1.0 });
            if (useBackpack) SpawnWarpVisualForBoar(origin, primaryGolden);
            primary.MarkPickedUp();

            int scooped = 1 + SweepAllDropsInRadius(origin, StatCalculator.GetScoopRadius(GameState.Instance), useBackpack);

            string msg = scooped > 1
                ? (useBackpack ? $"WARPED x{scooped} Loot to Pack!" : $"SCOOPED x{scooped} Items!")
                : (useBackpack ? "Warped Boar into Pack!" : (primaryGolden ? "Picked Up Golden Boar!" : "Picked Up Boar!"));
            OnPickedUpFeedback(msg, primaryGolden || scooped > 1 ? Palette.GoldenBoar : Palette.WoodBrown, scooped > 1 || primaryGolden, warpedToBag: useBackpack);
            return true;
        }

        public bool TryPickupResourceWithScoop(PhysicalResourceItem primary)
        {
            if (primary == null || primary.IsConsumed || !CanCarryMore) return false;

            bool useBackpack = GameState.Instance != null && GameState.Instance.HasEquippedBackpack;
            Vector3 origin = primary.transform.position;
            ResourceType rType = primary.ResourceType;
            double firstVal = primary.Value;
            string dispName = primary.DisplayName;
            AddEntryForResource(rType, firstVal);
            if (useBackpack) SpawnWarpVisualForResource(origin, rType);
            primary.MarkPickedUp();

            int scooped = 1 + SweepAllDropsInRadius(origin, StatCalculator.GetScoopRadius(GameState.Instance), useBackpack);

            Color colTint = rType switch
            {
                ResourceType.Meat => Palette.MeatRed,
                ResourceType.Wood => Palette.WoodBrown,
                _ => Palette.StoneGray
            };
            string msg = scooped > 1
                ? (useBackpack ? $"WARPED x{scooped} Loot to Pack!" : $"SCOOPED x{scooped} Items!")
                : (useBackpack ? $"Warped {dispName} to Pack!" : (firstVal > 1.0 ? $"Picked Up {BigNum.Format(firstVal)} {dispName}!" : $"Picked Up {dispName}!"));
            OnPickedUpFeedback(msg, scooped > 1 ? Palette.XpGold : colTint, scooped > 1, warpedToBag: useBackpack);
            return true;
        }

        private int SweepAllDropsInRadius(Vector3 origin, float scoopRadius, bool useBackpack)
        {
            if (scoopRadius <= 0.1f || !CanCarryMore) return 0;
            float radSq = scoopRadius * scoopRadius;
            int scooped = 0;
            int warpFx = 0;

            var carcasses = WorldDropManager.ActiveCarcasses;
            for (int i = carcasses.Count - 1; i >= 0 && CanCarryMore; i--)
            {
                var other = carcasses[i];
                if (other == null || other.IsConsumed || (other.WasThrown && other.Age < 0.45f)) continue;
                Vector3 d = other.transform.position - origin;
                if (d.x * d.x + d.z * d.z > radSq) continue;

                bool g = other.IsGolden;
                Vector3 pos = other.transform.position;
                AddCarriedEntry(new CarriedEntry { Kind = g ? CarryKind.GoldenBoar : CarryKind.Boar, Value = 1.0 });
                if (useBackpack && warpFx < 6) { SpawnWarpVisualForBoar(pos, g); warpFx++; }
                other.MarkPickedUp();
                scooped++;
            }

            var resources = WorldDropManager.ActiveResources;
            for (int i = resources.Count - 1; i >= 0 && CanCarryMore; i--)
            {
                var other = resources[i];
                if (other == null || other.IsConsumed || (other.WasThrown && other.Age < 0.45f)) continue;
                Vector3 d = other.transform.position - origin;
                if (d.x * d.x + d.z * d.z > radSq) continue;

                ResourceType rt = other.ResourceType;
                double val = other.Value;
                Vector3 pos = other.transform.position;
                AddEntryForResource(rt, val);
                if (useBackpack && warpFx < 6) { SpawnWarpVisualForResource(pos, rt); warpFx++; }
                other.MarkPickedUp();
                scooped++;
            }

            return scooped;
        }

        public bool TryTossBoar(Vector3? aimTarget = null, int maxBurst = 1)
        {
            int tossed = 0;
            for (int b = 0; b < Mathf.Max(1, maxBurst); b++)
            {
                int idx = FindLastIndex(CarryKind.Boar, CarryKind.GoldenBoar);
                if (idx < 0) break;

                var entry = RemoveCarriedAt(idx);
                SpawnThrownBoar(entry.Kind == CarryKind.GoldenBoar, aimTarget, b);
                tossed++;
            }

            if (tossed == 0) return false;
            OnTossedFeedback();
            return true;
        }

        /// <summary>
        /// Bulk Dump upgrade: deposits ALL carried boars into the Meat Processor in one press!
        /// </summary>
        public bool TryDepositAllBoars(CampMeatProcessor processor)
        {
            if (processor == null) return false;
            int totalBoars = 0;
            int visualTosses = 0;

            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var k = _items[i].Kind;
                if (k != CarryKind.Boar && k != CarryKind.GoldenBoar) continue;
                bool isGolden = k == CarryKind.GoldenBoar;
                RemoveCarriedAt(i);
                totalBoars++;

                if (visualTosses < 4)
                {
                    SpawnThrownBoar(isGolden, processor.HopperCenter, visualTosses);
                    visualTosses++;
                }
                else
                {
                    processor.EnqueueBoarSilent(isGolden);
                }
            }

            if (totalBoars == 0) return false;
            OnTossedFeedback();
            if (totalBoars > 4)
            {
                GameEvents.RaiseBoarLoadedInProcessor(false);
                GameEvents.RaiseFloatingText(
                    processor.HopperCenter + Vector3.up * 1.1f,
                    $"DEPOSITED ALL x{totalBoars} BOARS!",
                    Palette.XpGold,
                    true);
            }
            return true;
        }

        /// <summary>
        /// Bulk Dump upgrade: deposits ALL carried Meat, Wood, and Stone into the Storage Chest in one press!
        /// </summary>
        public bool TryDepositAllStorables(CampStorageChest chest)
        {
            if (chest == null) return false;
            double totalMeat = 0, totalWood = 0, totalStone = 0;
            int count = 0;

            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var entry = _items[i];
                if (entry.Kind == CarryKind.Meat) { totalMeat += entry.Value; RemoveCarriedAt(i); count++; }
                else if (entry.Kind == CarryKind.Wood) { totalWood += entry.Value; RemoveCarriedAt(i); count++; }
                else if (entry.Kind == CarryKind.Stone) { totalStone += entry.Value; RemoveCarriedAt(i); count++; }
            }

            if (count == 0) return false;
            OnTossedFeedback();
            chest.DepositBulkTotals(totalMeat, totalWood, totalStone);
            return true;
        }

        public bool TryTossStorable(Vector3? aimTarget = null, int maxBurst = 1)
        {
            int tossed = 0;
            for (int b = 0; b < Mathf.Max(1, maxBurst); b++)
            {
                int idx = FindLastStorableIndex();
                if (idx < 0) break;

                var entry = RemoveCarriedAt(idx);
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

            if (_cachedChest == null) _cachedChest = FindAnyObjectByType<CampStorageChest>();
            if (CarriedStorableCount > 0 && _cachedChest != null &&
                Vector3.Distance(transform.position, _cachedChest.DepositCenter) <= 8.0f)
            {
                return TryTossStorable(_cachedChest.DepositCenter, burst);
            }

            if (_cachedProcessor == null) _cachedProcessor = FindAnyObjectByType<CampMeatProcessor>();
            if (CarriedBoarCount > 0 && _cachedProcessor != null &&
                Vector3.Distance(transform.position, _cachedProcessor.HopperCenter) <= 8.0f)
            {
                return TryTossBoar(_cachedProcessor.HopperCenter, burst);
            }

            // Otherwise toss whatever is on top of our arms!
            var top = _items[_items.Count - 1];
            if (top.Kind == CarryKind.Boar || top.Kind == CarryKind.GoldenBoar)
                return TryTossBoar(null, 1);

            return TryTossStorable(null, 1);
        }

        public void ClearAll()
        {
            ClearCarriedEntries();
            RebuildHandVisuals();
            BroadcastCarry();
        }

        /// <summary>
        /// Extracts and clears every carried item when the player collapses, returning them to spawn a DeathLootPile.
        /// </summary>
        public List<CarriedEntry> ExtractAllCarriedEntries()
        {
            var dropped = new List<CarriedEntry>(_items);
            ClearCarriedEntries();
            RebuildHandVisuals();
            BroadcastCarry();
            return dropped;
        }

        /// <summary>
        /// Restores recovered death loot into the player's carry inventory; any overflow beyond current capacity
        /// is safely auto-deposited into Camp Storage / Meat Processor so ZERO items are ever lost!
        /// </summary>
        public void RestoreCarriedEntries(List<CarriedEntry> entries)
        {
            if (entries == null || entries.Count == 0) return;
            var state = GameState.Instance;
            if (_cachedProcessor == null) _cachedProcessor = FindAnyObjectByType<CampMeatProcessor>();
            var proc = _cachedProcessor;

            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (CanCarryMore)
                {
                    AddCarriedEntry(e);
                }
                else
                {
                    // Safe overflow handling: bank resources or queue boars so nothing vanishes!
                    switch (e.Kind)
                    {
                        case CarryKind.Meat: state?.AddResource(ResourceType.Meat, e.Value); break;
                        case CarryKind.Wood: state?.AddResource(ResourceType.Wood, e.Value); break;
                        case CarryKind.Stone: state?.AddResource(ResourceType.Stone, e.Value); break;
                        case CarryKind.Boar: proc?.EnqueueBoarSilent(false); break;
                        case CarryKind.GoldenBoar: proc?.EnqueueBoarSilent(true); break;
                    }
                }
            }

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
            AddCarriedEntry(new CarriedEntry { Kind = ck, Value = System.Math.Max(1.0, value) });
        }

        private void SpawnThrownBoar(bool isGolden, Vector3? aimTarget, int burstIdx)
        {
            Vector3 launchOrigin = GetLaunchOrigin(burstIdx);
            Vector3 velocity = ComputeTossVelocity(launchOrigin, aimTarget, forwardSpeed: 7.4f, upSpeed: 4.5f, burstIdx);

            if (WorldDropManager.Instance != null)
            {
                WorldDropManager.Instance.SpawnCarcass(boarCarcassPrefab, isGolden, launchOrigin, transform.rotation, velocity, thrown: true);
                return;
            }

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

            if (WorldDropManager.Instance != null)
            {
                WorldDropManager.Instance.SpawnResource(prefab, type, value, launchOrigin, velocity, thrown: true);
                return;
            }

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

        private void OnPickedUpFeedback(string popupText, Color color, bool isLarge, bool warpedToBag = false)
        {
            if (warpedToBag)
            {
                GameEvents.RaiseBackpackWarp();
            }
            else
            {
                proceduralAnim?.TriggerPickupAnim();
                GameEvents.RaiseManualPickup();
            }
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

        private void HandleEquipmentChanged()
        {
            RebuildHandVisuals();
            BroadcastCarry();
        }

        private void BroadcastCarry()
        {
            bool usingHands = IsCarryingAnything && (GameState.Instance == null || !GameState.Instance.HasEquippedBackpack);
            proceduralAnim?.SetCarryingState(usingHands);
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

        private void SpawnWarpVisualForBoar(Vector3 startPos, bool isGolden)
        {
            if (equipmentVisuals == null) return;
            GameObject clone = boarCarcassPrefab != null
                ? Instantiate(boarCarcassPrefab, startPos, Random.rotation)
                : CreateFallbackTossBody(startPos);
            if (isGolden && boarGoldenMat != null)
                foreach (var r in clone.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = boarGoldenMat;
            BackpackWarpEffect.SpawnWarp(clone, startPos + Vector3.up * 0.25f, equipmentVisuals);
        }

        private void SpawnWarpVisualForResource(Vector3 startPos, ResourceType rType)
        {
            if (equipmentVisuals == null) return;
            GameObject prefab = rType switch
            {
                ResourceType.Meat => meatDropPrefab,
                ResourceType.Wood => woodDropPrefab,
                _ => stoneDropPrefab
            };
            GameObject clone = prefab != null
                ? Instantiate(prefab, startPos, Random.rotation)
                : CreateFallbackResourceItem(startPos, rType);
            BackpackWarpEffect.SpawnWarp(clone, startPos + Vector3.up * 0.25f, equipmentVisuals);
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

            // Once an upgradable Backpack is equipped, loot goes directly into the pack — arms stay free!
            if (handsCarryAnchor == null || (GameState.Instance != null && GameState.Instance.HasEquippedBackpack))
                return;

            float y = 0f;
            int visibleCount = Mathf.Min(5, _items.Count);
            for (int i = 0; i < visibleCount; i++)
            {
                var entry = _items[i];
                GameObject vis;
                float stepY;
                switch (entry.Kind)
                {
                    case CarryKind.Boar:
                    case CarryKind.GoldenBoar:
                        vis = CreateCarriedPrefabClone(boarCarcassPrefab, handsCarryAnchor, 0.72f, entry.Kind == CarryKind.GoldenBoar ? boarGoldenMat : null);
                        if (vis == null) vis = CreateCompactBoarVisual(handsCarryAnchor, entry.Kind == CarryKind.GoldenBoar);
                        vis.transform.localRotation = Quaternion.Euler(0f, 90f + (i % 2 == 0 ? 6f : -6f), 0f);
                        stepY = 0.36f;
                        break;
                    case CarryKind.Meat:
                        vis = CreateCarriedPrefabClone(meatDropPrefab, handsCarryAnchor, 0.92f, null);
                        if (vis == null) vis = CreateMeatCutVisual(handsCarryAnchor);
                        vis.transform.localRotation = Quaternion.Euler(0f, i * 25f, 0f);
                        stepY = 0.22f;
                        break;
                    case CarryKind.Wood:
                        vis = CreateCarriedPrefabClone(woodDropPrefab, handsCarryAnchor, 0.86f, null);
                        if (vis == null) vis = CreateWoodLogVisual(handsCarryAnchor);
                        vis.transform.localRotation = Quaternion.Euler(0f, 90f + (i % 2 == 0 ? 5f : -5f), 0f);
                        stepY = 0.22f;
                        break;
                    default:
                        vis = CreateCarriedPrefabClone(stoneDropPrefab, handsCarryAnchor, 0.85f, null);
                        if (vis == null) vis = CreateStoneChunkVisual(handsCarryAnchor);
                        vis.transform.localRotation = Quaternion.Euler(i * 15f, i * 28f, 0f);
                        stepY = 0.25f;
                        break;
                }
                vis.transform.localPosition = new Vector3(0f, y, 0f);
                _handVisuals.Add(vis);
                y += stepY;
            }
        }

        private static GameObject CreateCarriedPrefabClone(GameObject prefab, Transform parent, float scaleMult, Material overrideMat)
        {
            if (prefab == null) return null;
            var inst = Instantiate(prefab, parent, false);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true)) Destroy(rb);
            foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
            inst.transform.localScale *= scaleMult;
            if (overrideMat != null)
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = overrideMat;
            return inst;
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
