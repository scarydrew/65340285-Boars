using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Core
{
    public enum ResourceType
    {
        Meat,
        Wood,
        Stone
    }

    public enum TargetKind
    {
        Boar,
        Tree,
        Stone
    }

    public enum ActiveMenu
    {
        None,
        Title,
        Pause,
        Tent,
        WorkTable,
        WeaponSmithy,
        ArmorForge,
        JewelerBench,
        Character,      // [U] Everywhere 2-Tab: Player Upgrades + Class Ability Trees
        Inventory,      // [I] Inventory, Live Stats & Paperdoll Equipment
        WorldMap,       // [M] World Map + Camp Recall
        EvolutionModal  // Herd Evolution Milestone modal (requires clicking OK!)
    }

    public struct HitEventData
    {
        public Vector3 Position;
        public TargetKind Kind;
        public double Damage;
        public bool IsCrit;
        public bool IsKill;
        public bool IsGolden;
        public string UsedGearId;
    }

    public struct FloatingTextRequest
    {
        public Vector3 WorldPosition;
        public string Text;
        public Color Color;
        public bool IsLarge;
    }

    public struct CarrySummary
    {
        public int Total;
        public int MaxCapacity;
        public int Boars;
        public int Meat;
        public int Wood;
        public int Stone;
    }

    /// <summary>
    /// Central event bus decoupling gameplay, UI, juice/audio, save slots, talents, map, and dev tools.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class GameEvents
    {
        public static event Action<ResourceType, double, double> OnResourceChanged;
        public static event Action<double, double, int> OnXpChanged;
        public static event Action<int> OnLevelUp;
        public static event Action<float, float> OnStaminaChanged;
        public static event Action<bool> OnCampfireRestChanged;
        public static event Action<HitEventData> OnTargetHit;
        public static event Action<bool> OnBoarKilled;
        public static event Action<long, long> OnBoarPopulationChanged;
        public static event Action<int, string, long> OnHerdEvolved;
        public static event Action<ResourceType, double> OnResourceGathered;
        public static event Action<string> OnCharacterUpgraded;
        public static event Action<string> OnCampUpgraded;
        public static event Action<string> OnAbilityChanged;
        public static event Action<string> OnItemCrafted;
        public static event Action<string> OnToolEquipped;
        public static event Action OnEquipmentChanged;
        public static event Action<string> OnInteractPromptChanged;
        public static event Action<ActiveMenu> OnMenuStateChanged;
        public static event Action<bool> OnDevToolsToggled;
        public static event Action<FloatingTextRequest> OnFloatingTextRequested;
        public static event Action OnExhaustedSwing;
        public static event Action OnUiClick;
        public static event Action<CarrySummary> OnCarryChanged;
        public static event Action<int, int, float, float> OnProcessorChanged;
        public static event Action<bool> OnBoarLoadedInProcessor;
        public static event Action<ResourceType, double> OnResourceDeposited;
        public static event Action OnManualPickup;
        public static event Action OnBackpackWarp;
        public static event Action OnManualToss;
        public static event Action OnCampRecallTriggered;
        public static event Action<bool, float, float> OnCampRecallCastChanged;
        public static event Action<bool, Vector3, float> OnBoarTrackerChanged;
        public static event Action OnSettingsChanged;

        public static void RaiseResourceChanged(ResourceType type, double newAmount, double delta) =>
            OnResourceChanged?.Invoke(type, newAmount, delta);

        public static void RaiseXpChanged(double currentXp, double xpToNext, int level) =>
            OnXpChanged?.Invoke(currentXp, xpToNext, level);

        public static void RaiseLevelUp(int newLevel) =>
            OnLevelUp?.Invoke(newLevel);

        public static void RaiseStaminaChanged(float current, float max) =>
            OnStaminaChanged?.Invoke(current, max);

        public static void RaiseCampfireRestChanged(bool isResting) =>
            OnCampfireRestChanged?.Invoke(isResting);

        public static void RaiseTargetHit(HitEventData data) =>
            OnTargetHit?.Invoke(data);

        public static void RaiseBoarKilled(bool isGolden) =>
            OnBoarKilled?.Invoke(isGolden);

        public static void RaiseBoarPopulationChanged(long remaining, long total) =>
            OnBoarPopulationChanged?.Invoke(remaining, total);

        public static void RaiseHerdEvolved(int tierIndex, string tierName, long creditPerKill) =>
            OnHerdEvolved?.Invoke(tierIndex, tierName, creditPerKill);

        public static void RaiseResourceGathered(ResourceType type, double amount) =>
            OnResourceGathered?.Invoke(type, amount);

        public static void RaiseCharacterUpgraded(string id) =>
            OnCharacterUpgraded?.Invoke(id);

        public static void RaiseCampUpgraded(string id) =>
            OnCampUpgraded?.Invoke(id);

        public static void RaiseAbilityChanged(string id) =>
            OnAbilityChanged?.Invoke(id);

        public static void RaiseItemCrafted(string id) =>
            OnItemCrafted?.Invoke(id);

        public static void RaiseToolEquipped(string id) =>
            OnToolEquipped?.Invoke(id);

        public static void RaiseEquipmentChanged() =>
            OnEquipmentChanged?.Invoke();

        public static void RaiseInteractPromptChanged(string prompt) =>
            OnInteractPromptChanged?.Invoke(prompt);

        public static void RaiseMenuStateChanged(ActiveMenu menu) =>
            OnMenuStateChanged?.Invoke(menu);

        public static void RaiseDevToolsToggled(bool isOpen) =>
            OnDevToolsToggled?.Invoke(isOpen);

        public static void RaiseFloatingText(Vector3 worldPos, string text, Color color, bool isLarge = false) =>
            OnFloatingTextRequested?.Invoke(new FloatingTextRequest
            {
                WorldPosition = worldPos,
                Text = text,
                Color = color,
                IsLarge = isLarge
            });

        public static void RaiseExhaustedSwing() => OnExhaustedSwing?.Invoke();
        public static void RaiseUiClick() => OnUiClick?.Invoke();
        public static void RaiseCarryChanged(CarrySummary summary) => OnCarryChanged?.Invoke(summary);
        public static void RaiseProcessorChanged(int queuedBoars, int readyMeat, float progress01, float remainingSec) =>
            OnProcessorChanged?.Invoke(queuedBoars, readyMeat, progress01, remainingSec);
        public static void RaiseBoarLoadedInProcessor(bool isGolden) => OnBoarLoadedInProcessor?.Invoke(isGolden);
        public static void RaiseResourceDeposited(ResourceType type, double amount) => OnResourceDeposited?.Invoke(type, amount);
        public static void RaiseManualPickup() => OnManualPickup?.Invoke();
        public static void RaiseBackpackWarp() => OnBackpackWarp?.Invoke();
        public static void RaiseManualToss() => OnManualToss?.Invoke();
        public static void RaiseCampRecallTriggered() => OnCampRecallTriggered?.Invoke();
        public static void RaiseCampRecallCastChanged(bool active, float progress01, float remainingSec) =>
            OnCampRecallCastChanged?.Invoke(active, progress01, remainingSec);
        public static void RaiseBoarTrackerChanged(bool active, Vector3 worldPos, float distanceMeters) =>
            OnBoarTrackerChanged?.Invoke(active, worldPos, distanceMeters);
        public static void RaiseSettingsChanged() => OnSettingsChanged?.Invoke();
    }
}
