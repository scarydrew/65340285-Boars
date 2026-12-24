using Incremental.Core;
using Incremental.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incremental.Player
{
    /// <summary>
    /// Finds the nearest IInteractable (Tent, Work Table, future NPCs) and triggers it with [E].
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float interactRange = 4.2f;

        private IInteractable _current;
        private string _lastPrompt = string.Empty;
        private ActiveMenu _activeMenu = ActiveMenu.None;

        private void OnEnable()
        {
            GameEvents.OnMenuStateChanged += OnMenuChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnMenuStateChanged -= OnMenuChanged;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (_activeMenu != ActiveMenu.None)
            {
                if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame))
                {
                    GameEvents.RaiseUiClick();
                    GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
                }
                UpdatePrompt(string.Empty);
                return;
            }

            _current = FindNearestInteractable();
            UpdatePrompt(_current != null ? _current.PromptText : string.Empty);

            if (_current != null && kb != null && kb.eKey.wasPressedThisFrame)
            {
                GameEvents.RaiseUiClick();
                _current.Interact();
            }
        }

        private IInteractable FindNearestInteractable()
        {
            IInteractable best = null;
            float bestDistSq = interactRange * interactRange;
            var all = FindObjectsByType<MonoBehaviour>();

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is IInteractable candidate && candidate.IsInteractAvailable)
                {
                    float dSq = (candidate.InteractPosition - transform.position).sqrMagnitude;
                    if (dSq <= bestDistSq)
                    {
                        bestDistSq = dSq;
                        best = candidate;
                    }
                }
            }

            return best;
        }

        private void UpdatePrompt(string prompt)
        {
            if (prompt == _lastPrompt) return;
            _lastPrompt = prompt;
            GameEvents.RaiseInteractPromptChanged(prompt);
        }

        private void OnMenuChanged(ActiveMenu menu)
        {
            _activeMenu = menu;
            if (menu != ActiveMenu.None)
                UpdatePrompt(string.Empty);
        }
    }
}
