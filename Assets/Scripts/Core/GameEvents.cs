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
        Tent,
        WorkTable
    }

    public struct HitEventData
    {
        public Vector3 Position;
        public TargetKind Kind;
        public int Damage;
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

    /// <summary>
    /// Central event bus decoupling gameplay, UI, juice/audio, and future Quest/Class systems.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class GameEvents
    {
        public static event Action<ResourceType, int, int> OnResourceChanged; // type, newAmount, delta
        public static event Action<int, int, int> OnXpChanged;                // currentXp, xpToNext, level
        public static event Action<int> OnLevelUp;                            // newLevel
        public static event Action<float, float> OnStaminaChanged;            // current, max
        public static event Action<bool> OnCampfireRestChanged;               // isResting
        public static event Action<HitEventData> OnTargetHit;
        public static event Action<bool> OnBoarKilled;                        // isGolden
        public static event Action<ResourceType, int> OnResourceGathered;
        public static event Action<string> OnCharacterUpgraded;               // upgradeId
        public static event Action<string> OnCampUpgraded;                    // campUpgradeId
        public static event Action<string> OnItemCrafted;                     // gearId
        public static event Action<string> OnToolEquipped;                    // gearId (empty = bare fists)
        public static event Action<string> OnInteractPromptChanged;           // prompt text or null/empty
        public static event Action<ActiveMenu> OnMenuStateChanged;
        public static event Action<FloatingTextRequest> OnFloatingTextRequested;
        public static event Action OnExhaustedSwing;
        public static event Action OnUiClick;

        public static void RaiseResourceChanged(ResourceType type, int newAmount, int delta) =>
            OnResourceChanged?.Invoke(type, newAmount, delta);

        public static void RaiseXpChanged(int currentXp, int xpToNext, int level) =>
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

        public static void RaiseResourceGathered(ResourceType type, int amount) =>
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
    }
}
