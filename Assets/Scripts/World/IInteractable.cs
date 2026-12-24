using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Shared interaction contract for Camp Tent, Work Table, and future Quest NPCs / Class Trainers.
    /// </summary>
    public interface IInteractable
    {
        string PromptText { get; }
        Vector3 InteractPosition { get; }
        bool IsInteractAvailable { get; }
        void Interact();
    }
}
