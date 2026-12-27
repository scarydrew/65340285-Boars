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
        WorkTable
    }

    public struct HitEventData
    {
        public Vector3 Position;
        public TargetKind Kind;
        public double Damage;
        public bool IsCrit;
        public bool IsKill;
        public bool IsGolden;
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
    /// Central event bus decoupling gameplay, UI, juice/audio, save slots, and dev tools.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class GameEvents
    {
        public static event Action<ResourceType, double, double> OnResourceChanged; // type, newAmount, delta
        public static event Action<double, double, int> OnXpChanged;                // currentXp, xpToNext, level
        public static event Action<int> OnLevelUp;                                  // newLevel
        public static event Action<float, float> OnStaminaChanged;                  // current, max
        public static event Action<bool> OnCampfireRestChanged;                     // isResting
        public static event Action<HitEventData> OnTargetHit;
        public static event Action<bool> OnBoarKilled;                              // isGolden
        public static event Action<long, long> OnBoarPopulationChanged;             // remaining, total
        public static event Action<ResourceType, double> OnResourceGathered;
        public static event Action<string> OnCharacterUpgraded;                     // upgradeId
        public static event Action<string> OnCampUpgraded;                          // campUpgradeId
        public static event Action<string> OnItemCrafted;                           // gearId
        public static event Action<string> OnToolEquipped;                          // gearId (empty = bare fists)
        public static event Action<string> OnInteractPromptChanged;                 // prompt text or null/empty
        public static event Action<ActiveMenu> OnMenuStateChanged;
        public static event Action<bool> OnDevToolsToggled;                         // isOpen
        public static event Action<FloatingTextRequest> OnFloatingTextRequested;
        public static event Action OnExhaustedSwing;
        public static event Action OnUiClick;
        public static event Action<CarrySummary> OnCarryChanged;
        public static event Action<int, int, float, float> OnProcessorChanged;      // queuedBoars, readyMeat, progress01, remainingSec
        public static event Action<bool> OnBoarLoadedInProcessor;                   // isGolden
        public static event Action<ResourceType, double> OnResourceDeposited;       // type, amount
        public static event Action OnManualPickup;
        public static event Action OnManualToss;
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

        public static void RaiseResourceGathered(ResourceType type, double amount) =>
            OnResourceGathered?.Invoke(type, amount);

        public static void RaiseCharacterUpgraded(string id) =>
            OnCharacterUpgraded?.Invoke(id);

        public static void RaiseCampUpgraded(string id) =>
            OnCampUpgraded?.Invoke(id);

        public static void RaiseItemCrafted(string id) =>
            OnItemCrafted?.Invoke(id);

        public static void RaiseToolEquipped(string id) =>
            OnToolEquipped?.Invoke(id);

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

        public static void RaiseExhaustedSwing() =>
            OnExhaustedSwing?.Invoke();

        public static void RaiseUiClick() =>
            OnUiClick?.Invoke();

        public static void RaiseCarryChanged(CarrySummary summary) =>
            OnCarryChanged?.Invoke(summary);

        public static void RaiseProcessorChanged(int queuedBoars, int readyMeat, float progress01, float remainingSec) =>
            OnProcessorChanged?.Invoke(queuedBoars, readyMeat, progress01, remainingSec);

        public static void RaiseBoarLoadedInProcessor(bool isGolden) =>
            OnBoarLoadedInProcessor?.Invoke(isGolden);

        public static void RaiseResourceDeposited(ResourceType type, double amount) =>
            OnResourceDeposited?.Invoke(type, amount);

        public static void RaiseManualPickup() =>
            OnManualPickup?.Invoke();

        public static void RaiseManualToss() =>
            OnManualToss?.Invoke();

        public static void RaiseSettingsChanged() =>
            OnSettingsChanged?.Invoke();
    }
}
