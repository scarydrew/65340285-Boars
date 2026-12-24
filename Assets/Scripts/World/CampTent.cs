using Incremental.Core;
using UnityEngine;

namespace Incremental.World
{
    public sealed class CampTent : MonoBehaviour, IInteractable
    {
        public string PromptText => "[E] Camp Tent — Character & Camp Upgrades";
        public Vector3 InteractPosition => transform.position;
        public bool IsInteractAvailable => true;

        public void Interact()
        {
            GameEvents.RaiseMenuStateChanged(ActiveMenu.Tent);
        }
    }
}
