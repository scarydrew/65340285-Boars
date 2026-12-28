using Incremental.Core;
using UnityEngine;

namespace Incremental.World
{
    public sealed class CampTent : MonoBehaviour, IInteractable
    {
        public string PromptText => "[E] Camp Tent — Camp Upgrades";
        public Vector3 InteractPosition => transform.position;
        public bool IsInteractAvailable => true;

        private void OnEnable() => InteractableRegistry.Register(this);
        private void OnDisable() => InteractableRegistry.Unregister(this);

        public void Interact()
        {
            GameEvents.RaiseMenuStateChanged(ActiveMenu.Tent);
        }
    }
}
