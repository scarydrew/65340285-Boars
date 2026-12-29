using Incremental.Core;
using UnityEngine;

namespace Incremental.World
{
    public sealed class CampTent : MonoBehaviour, IInteractable
    {
        public string promptLabel = "[E] Frontier Inn — Settlement Upgrades";
        public Transform interactAnchor;

        public string PromptText => string.IsNullOrEmpty(promptLabel) ? "[E] Frontier Inn — Settlement Upgrades" : promptLabel;
        public Vector3 InteractPosition => interactAnchor != null ? interactAnchor.position : transform.position;
        public bool IsInteractAvailable => true;

        private void OnEnable() => InteractableRegistry.Register(this);
        private void OnDisable() => InteractableRegistry.Unregister(this);

        public void Interact()
        {
            GameEvents.RaiseMenuStateChanged(ActiveMenu.Tent);
        }
    }
}
