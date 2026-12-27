using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Zeatrex.Tools
{
    /// <summary>
    /// Automatically generates a Preview UI for checking Animator states.
    /// Supports Triggers, Booleans (with Radio/Solo mode), and Floats (Sliders).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Zeatrex/Tools/Animation Preview Controller")]
    public class AnimationController : MonoBehaviour
    {
        #region Inspector Setup
        [Header("UI Configuration")]
        [Tooltip("The parent container (Canvas/Panel) where UI elements will be spawned.")]
        [SerializeField] private Transform uiContainer;
        
        [Tooltip("Prefab for Boolean/Trigger params. Must contain a Button and a Text/TMP_Text.")]
        [SerializeField] private GameObject buttonPrefab;

        [Tooltip("Prefab for Float params. Must contain a Slider.")]
        [SerializeField] private GameObject sliderPrefab;

        [Header("Settings")]
        [Tooltip("If true, activating one Boolean will automatically deactivate all others (Radio Button behavior).")]
        [SerializeField] private bool resetOtherBools = true;
        #endregion

        private Animator _animator;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            InitializeRuntimeUI();
        }

        /// <summary>
        /// Wires up the existing UI buttons to the Animator at runtime.
        /// Uses GameObject names to map to Animator Parameters.
        /// </summary>
        private void InitializeRuntimeUI()
        {
            if (uiContainer == null || _animator == null) return;

            foreach (Transform child in uiContainer)
            {
                string paramName = child.name;

                // 1. Link Buttons (Bool / Trigger)
                Button btn = child.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => HandleButtonInput(paramName));
                    continue; // Skip rest if it's a button
                }

                // 2. Link Sliders (Float)
                Slider sld = child.GetComponent<Slider>();
                if (sld != null)
                {
                    sld.onValueChanged.RemoveAllListeners();
                    sld.onValueChanged.AddListener((val) => HandleSliderInput(paramName, val));
                    
                    // Sync Slider value with current Animator value
                    float currentVal = _animator.GetFloat(paramName);
                    if (Mathf.Abs(sld.value - currentVal) > 0.01f)
                    {
                        sld.value = currentVal;
                    }
                }
            }
        }

        #region Input Handling
        private void HandleButtonInput(string paramName)
        {
            if (_animator == null) return;

            foreach (AnimatorControllerParameter param in _animator.parameters)
            {
                if (param.name != paramName) continue;

                if (param.type == AnimatorControllerParameterType.Trigger)
                {
                    _animator.SetTrigger(paramName);
                }
                else if (param.type == AnimatorControllerParameterType.Bool)
                {
                    HandleBoolLogic(paramName);
                }
                return;
            }
        }

        private void HandleSliderInput(string paramName, float value)
        {
            if (_animator == null) return;
            _animator.SetFloat(paramName, value);
        }

        private void HandleBoolLogic(string activeParam)
        {
            bool currentState = _animator.GetBool(activeParam);
            
            if (resetOtherBools)
            {
                // Solo Mode: Turn off everyone else first
                foreach (AnimatorControllerParameter p in _animator.parameters)
                {
                    if (p.type == AnimatorControllerParameterType.Bool)
                    {
                        _animator.SetBool(p.name, false);
                    }
                }

                // If it was already ON, it's now OFF (because we reset all).
                // If it was OFF, turn it ON.
                if (!currentState)
                {
                    _animator.SetBool(activeParam, true);
                }
            }
            else
            {
                // Standard Toggle Mode
                _animator.SetBool(activeParam, !currentState);
            }
        }
        #endregion

        #region Editor Tooling
#if UNITY_EDITOR
        [ContextMenu("Generate Preview UI")]
        public void GeneratePreviewUI()
        {
            if (Application.isPlaying)
            {
                Debug.LogError("Click logic is runtime only. Cannot generate UI while playing.");
                return;
            }

            if (uiContainer == null)
            {
                Debug.LogError("<b>AnimationController:</b> Please assign the 'UI Container' field.");
                return;
            }

            Animator anim = GetComponent<Animator>();
            if (anim == null)
            {
                Debug.LogError("<b>AnimationController:</b> No Animator component found.");
                return;
            }

            Undo.RecordObject(uiContainer.gameObject, "Generate Animation UI");

            // 1. Clear existing UI
            // We loop backwards to destroy safely
            int childCount = uiContainer.childCount;
            for (int i = childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(uiContainer.GetChild(i).gameObject);
            }

            // 2. Generate new UI
            int generatedCount = 0;
            foreach (AnimatorControllerParameter param in anim.parameters)
            {
                // Bool / Trigger -> Button
                if (param.type == AnimatorControllerParameterType.Bool || 
                    param.type == AnimatorControllerParameterType.Trigger)
                {
                    if (buttonPrefab != null)
                    {
                        CreateUIElement(buttonPrefab, param.name);
                        generatedCount++;
                    }
                    else
                    {
                        Debug.LogWarning($"Skipped '{param.name}': Button Prefab is missing.");
                    }
                }
                // Float -> Slider
                else if (param.type == AnimatorControllerParameterType.Float)
                {
                    if (sliderPrefab != null)
                    {
                        CreateUIElement(sliderPrefab, param.name);
                        generatedCount++;
                    }
                    else
                    {
                        Debug.LogWarning($"Skipped '{param.name}': Slider Prefab is missing.");
                    }
                }
            }
            
            Debug.Log($"<color=#4CAF50><b>[AnimationController]</b> UI Generation Complete!</color> Created elements: {generatedCount}");
        }

        private void CreateUIElement(GameObject prefab, string paramName)
        {
            GameObject newObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, uiContainer);
            newObj.name = paramName; // Runtime logic depends on this name matching the parameter!

            // Attempt to set text on standard Unity UI or TextMeshPro
            var textComp = newObj.GetComponentInChildren<Text>();
            if (textComp != null)
            {
                textComp.text = paramName;
            }
            else
            {
                // Use reflection to support TextMeshPro without hard dependency
                var tmpro = newObj.GetComponentInChildren(System.Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro"));
                if (tmpro != null)
                {
                    var textProp = tmpro.GetType().GetProperty("text");
                    if (textProp != null)
                    {
                        textProp.SetValue(tmpro, paramName);
                    }
                }
            }
            
            Undo.RegisterCreatedObjectUndo(newObj, "Create UI Element " + paramName);
        }
#endif
        #endregion
    }
}
