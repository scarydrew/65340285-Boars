using Incremental.Core;
using Incremental.UI;
using Incremental.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incremental.Player
{
    /// <summary>
    /// Handles manual [E] interaction, [Q]/RMB tossing, centralized [ESC] modal/pause priority,
    /// AND global gameplay hotkeys:
    /// - [ESC]      : Closes DevTools -> closes ANY open modal/crafting/map/inventory menu -> toggles Pause ONLY when no modal was open!
    /// - [U] or [K] : Open 2-Tab Character Upgrades & Class Ability Trees anywhere!
    /// - [I] or [B] : Open Inventory, Stats & Equipment Paperdoll anywhere!
    /// - [M]        : Open World Map anywhere!
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private float interactRange = 4.6f;

        private IInteractable _current;
        private string _lastPrompt = string.Empty;
        private ActiveMenu _activeMenu = ActiveMenu.Title;
        private bool _devToolsOpen;
        private float _scanTimer;
        private DevToolsController _cachedDevTools;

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

            // Milestone, Boss Reward, Boss Siege, Victory & Cutscenes manage their own buttons/skip inputs!
            if (_activeMenu == ActiveMenu.EvolutionModal ||
                _activeMenu == ActiveMenu.BossRewardModal ||
                _activeMenu == ActiveMenu.BossSiegeModal ||
                _activeMenu == ActiveMenu.VictoryModal ||
                _activeMenu == ActiveMenu.Cinematic ||
                _activeMenu == ActiveMenu.NpcDialogue)
            {
                UpdatePrompt(string.Empty);
                return;
            }

            // Centralized [ESC] handling (single authority — never opens Pause when closing a modal!)
            if (kb != null && kb.escapeKey.wasPressedThisFrame && _activeMenu != ActiveMenu.Title)
            {
                if (_devToolsOpen)
                {
                    if (_cachedDevTools == null) _cachedDevTools = FindAnyObjectByType<DevToolsController>();
                    _cachedDevTools?.SetOpen(false);
                    return;
                }

                if (_activeMenu != ActiveMenu.None)
                {
                    // Closes Tent, WorkTable, WeaponSmithy, ArmorForge, JewelerBench, Character, Inventory, WorldMap, OR Pause!
                    GameEvents.RaiseUiClick();
                    GameEvents.RaiseMenuStateChanged(ActiveMenu.None);
                    UpdatePrompt(string.Empty);
                    return;
                }

                // Nothing was open -> open Pause Menu!
                GameEvents.RaiseUiClick();
                GameEvents.RaiseMenuStateChanged(ActiveMenu.Pause);
                UpdatePrompt(string.Empty);
                return;
            }

            // Global everywhere hotkeys (available whenever not on Title or Pause screen)
            if (kb != null && _activeMenu != ActiveMenu.Title && _activeMenu != ActiveMenu.Pause)
            {
                if (kb.uKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame)
                {
                    GameEvents.RaiseUiClick();
                    GameEvents.RaiseMenuStateChanged(_activeMenu == ActiveMenu.Character ? ActiveMenu.None : ActiveMenu.Character);
                    return;
                }
                if (kb.iKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame)
                {
                    GameEvents.RaiseUiClick();
                    GameEvents.RaiseMenuStateChanged(_activeMenu == ActiveMenu.Inventory ? ActiveMenu.None : ActiveMenu.Inventory);
                    return;
                }
                if (kb.mKey.wasPressedThisFrame)
                {
                    GameEvents.RaiseUiClick();
                    GameEvents.RaiseMenuStateChanged(_activeMenu == ActiveMenu.WorldMap ? ActiveMenu.None : ActiveMenu.WorldMap);
                    return;
                }
            }

            if (_activeMenu != ActiveMenu.None)
            {
                bool isClosableModal = _activeMenu == ActiveMenu.Tent ||
                                       _activeMenu == ActiveMenu.WorkTable ||
                                       _activeMenu == ActiveMenu.WeaponSmithy ||
                                       _activeMenu == ActiveMenu.ArmorForge ||
                                       _activeMenu == ActiveMenu.JewelerBench ||
                                       _activeMenu == ActiveMenu.Character ||
                                       _activeMenu == ActiveMenu.Inventory ||
                                       _activeMenu == ActiveMenu.WorldMap;
                if (isClosableModal && kb != null && kb.tabKey.wasPressedThisFrame)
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

            bool ePressed = kb != null && kb.eKey.wasPressedThisFrame;
            _scanTimer += Time.deltaTime;
            if (ePressed || _scanTimer >= 0.06f)
            {
                _scanTimer = 0f;
                _current = FindNearestInteractable();
                UpdatePrompt(_current != null ? _current.PromptText : string.Empty);
            }

            if (_current != null && ePressed)
            {
                GameEvents.RaiseUiClick();
                _current.Interact();
                _scanTimer = 0.06f; // Refresh prompt immediately on next frame after interaction
            }
        }

        private IInteractable FindNearestInteractable()
        {
            IInteractable best = null;
            float bestScore = float.MaxValue;
            float rangeSq = interactRange * interactRange;
            Vector3 pPos = transform.position;

            var carry = PlayerCarryInventory.Instance;
            bool carryingBoars = carry != null && carry.CarriedBoarCount > 0;
            bool carryingStorables = carry != null && carry.CarriedStorableCount > 0;
            bool handsFull = carry != null && !carry.CanCarryMore;

            // Check if a Meat Processor is in range while carrying boars:
            // depositing boars ALWAYS takes strict priority over picking up spat-out meat!
            if (carryingBoars)
            {
                float procRange = interactRange + 0.8f;
                float procRangeSq = procRange * procRange;
                var staticsCheck = InteractableRegistry.StaticInteractables;
                for (int i = 0; i < staticsCheck.Count; i++)
                {
                    if (staticsCheck[i] is CampMeatProcessor proc && proc.IsInteractAvailable)
                    {
                        Vector3 diff = proc.InteractPosition - pPos;
                        diff.y = 0f;
                        if (diff.sqrMagnitude <= procRangeSq)
                            return proc;
                    }
                }
            }

            void Evaluate(IInteractable candidate, float bias)
            {
                if (candidate == null || !candidate.IsInteractAvailable) return;
                Vector3 diff = candidate.InteractPosition - pPos;
                diff.y = 0f;
                float dSq = diff.sqrMagnitude;
                if (dSq <= rangeSq)
                {
                    float score = Mathf.Sqrt(dSq) + bias;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = candidate;
                    }
                }
            }

            // 1. O(1) scan of ~7 static camp interactables (ZERO FindObjectsByType<MonoBehaviour>() per frame!)
            var statics = InteractableRegistry.StaticInteractables;
            for (int i = 0; i < statics.Count; i++)
            {
                float staticBias = 0f;
                if (statics[i] is CampStorageChest && carryingStorables)
                    staticBias = handsFull ? -50f : -2.2f;
                Evaluate(statics[i], staticBias);
            }

            // 2. Direct scan of active pooled ground carcasses & resources
            // If hands are already full, push ground drops behind any usable static station.
            float dropBias = handsFull ? 40f : -0.45f;

            var carcasses = WorldDropManager.ActiveCarcasses;
            for (int i = 0; i < carcasses.Count; i++)
                Evaluate(carcasses[i], dropBias);

            var resources = WorldDropManager.ActiveResources;
            for (int i = 0; i < resources.Count; i++)
                Evaluate(resources[i], dropBias);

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
