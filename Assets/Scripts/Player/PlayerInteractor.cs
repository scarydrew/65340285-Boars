using Incremental.Core;
using Incremental.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incremental.Player
{
    /// <summary>
    /// Handles manual [E] interaction (pick up BoarCarcass / PhysicalResourceItem, toss into Meat Processor /
    /// Storage Chest, open Tent / Work Table) AND manual [Q] / RMB free-toss anytime while carrying!
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float interactRange = 4.6f;

        private IInteractable _current;
        private string _lastPrompt = string.Empty;
        private ActiveMenu _activeMenu = ActiveMenu.Title;
        private bool _devToolsOpen;

        private void OnEnable()
        {
            GameEvents.OnMenuStateChanged += OnMenuChanged;
            GameEvents.OnDevToolsToggled += OnDevToolsToggled;
        }

        private void OnDisable()
        {
            GameEvents.OnMenuStateChanged -= OnMenuChanged;
            GameEvents.OnDevToolsToggled -= OnDevToolsToggled;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (_activeMenu != ActiveMenu.None)
            {
                if ((_activeMenu == ActiveMenu.Tent || _activeMenu == ActiveMenu.WorkTable) &&
                    kb != null && (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame))
                {
                    GameEvents.RaiseUiClick();
                    GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
                }
                UpdatePrompt(string.Empty);
                return;
            }

            if (_devToolsOpen)
            {
                UpdatePrompt(string.Empty);
                return;
            }

            // Manual free-toss with [Q] or Right Mouse Button anytime you're holding something!
            var carry = PlayerCarryInventory.Instance;
            if (carry != null && carry.IsCarryingAnything)
            {
                bool tossPressed = (kb != null && kb.qKey.wasPressedThisFrame) ||
                                   (mouse != null && mouse.rightButton.wasPressedThisFrame && UnityEngine.Cursor.lockState == CursorLockMode.Locked);
                if (tossPressed)
                {
                    carry.TryTossAny();
                    return;
                }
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
            float bestScore = float.MaxValue;
            float rangeSq = interactRange * interactRange;
            var all = FindObjectsByType<MonoBehaviour>();

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is IInteractable candidate && candidate.IsInteractAvailable)
                {
                    Vector3 diff = candidate.InteractPosition - transform.position;
                    diff.y = 0f;
                    float dSq = diff.sqrMagnitude;
                    if (dSq <= rangeSq)
                    {
                        float bias = (candidate is BoarCarcass || candidate is PhysicalResourceItem) ? -0.45f : 0f;
                        float score = Mathf.Sqrt(dSq) + bias;
                        if (score < bestScore)
                        {
                            bestScore = score;
                            best = candidate;
                        }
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

        private void OnDevToolsToggled(bool open)
        {
            _devToolsOpen = open;
            if (open)
                UpdatePrompt(string.Empty);
        }
    }
}
