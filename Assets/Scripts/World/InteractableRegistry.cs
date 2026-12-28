using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace Incremental.World
{
    /// <summary>
    /// Fast O(1) registry of static camp interactables (Tent, Work Table, Weapon Smithy,
    /// Armor Forge, Jeweler's Bench, Meat Processor, Storage Chest).
    /// Eliminates per-frame FindObjectsByType&lt;MonoBehaviour&gt;() scene scans in PlayerInteractor!
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class InteractableRegistry
    {
        private static readonly List<IInteractable> _staticInteractables = new List<IInteractable>(16);

        public static IReadOnlyList<IInteractable> StaticInteractables => _staticInteractables;

        public static void Register(IInteractable item)
        {
            if (item != null && !_staticInteractables.Contains(item))
                _staticInteractables.Add(item);
        }

        public static void Unregister(IInteractable item)
        {
            if (item != null)
                _staticInteractables.Remove(item);
        }
    }
}
