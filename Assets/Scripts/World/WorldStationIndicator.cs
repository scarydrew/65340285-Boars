using Incremental.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Incremental.World
{
    /// <summary>
    /// Crisp WoW-style world-space floating settlement signpost hovering cleanly above interactive
    /// hub buildings & crafting stations. Billboards toward the camera, updates automatically when
    /// a build site is constructed, fades out cleanly beyond 28-38m, and hides during menus.
    /// </summary>
    public sealed class WorldStationIndicator : MonoBehaviour
    {
        [Header("Display")]
        public string builtTitle = "WORK TABLE";
        public string builtSubtitle = "Craft Tools & Packs";
        public string unbuiltSubtitle = "Build Site — Unlock at Inn";
        public Color accentColor = new Color(0.96f, 0.78f, 0.28f, 1f);
        public GameObject builtVisualGate; // Optional: if assigned & inactive, shows muted Build Site subtitle

        [Header("Motion & Visibility")]
        public float bobAmplitude = 0.055f;
        public float bobSpeed = 1.8f;
        public float fadeStartDist = 26f;
        public float fadeEndDist = 38f;

        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private Text _titleText;
        private Text _subText;
        private Image _accentBar;
        private Camera _cam;
        private Vector3 _baseLocalPos;
        private bool _lastBuiltState;
        private bool _initialized;
        private bool _menuHidden;
        private float _lastAlpha = -1f;

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            BuildVisualIfNeeded();
        }

        private void OnEnable()
        {
            GameEvents.OnMenuStateChanged += HandleMenuChanged;
            GameEvents.OnCampUpgraded += HandleCampUpgraded;
        }

        private void OnDisable()
        {
            GameEvents.OnMenuStateChanged -= HandleMenuChanged;
            GameEvents.OnCampUpgraded -= HandleCampUpgraded;
        }

        private void HandleCampUpgraded(string _) => RefreshLabels(force: false);

        private void HandleMenuChanged(ActiveMenu menu)
        {
            _menuHidden = menu != ActiveMenu.None;
            if (_menuHidden && _canvas != null && _canvas.enabled)
                _canvas.enabled = false;
        }

        private void BuildVisualIfNeeded()
        {
            if (_initialized) return;
            _initialized = true;

            var canvasGo = new GameObject("SignCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = Vector3.zero;
            canvasGo.transform.localScale = Vector3.one * 0.0085f;

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 10;

            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(340f, 70f);

            _canvasGroup = canvasGo.AddComponent<CanvasGroup>();
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            // Dark medieval wood-charcoal pill backdrop
            var bgGo = new GameObject("Backdrop");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.07f, 0.06f, 0.84f);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            // Crisp top gold/color accent trim bar
            var barGo = new GameObject("AccentBar");
            barGo.transform.SetParent(bgGo.transform, false);
            _accentBar = barGo.AddComponent<Image>();
            _accentBar.color = accentColor;
            var barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.sizeDelta = new Vector2(0f, 5f);

            Font font = Resources.Load<Font>("Fonts/Inter-SemiBold");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Bold Station Title
            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(bgGo.transform, false);
            _titleText = titleGo.AddComponent<Text>();
            _titleText.font = font;
            _titleText.fontSize = 26;
            _titleText.fontStyle = FontStyle.Bold;
            _titleText.alignment = TextAnchor.MiddleCenter;
            _titleText.color = new Color(0.99f, 0.94f, 0.76f, 1f);
            _titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var titleOutline = titleGo.AddComponent<Outline>();
            titleOutline.effectColor = new Color(0f, 0f, 0f, 0.92f);
            titleOutline.effectDistance = new Vector2(1.4f, -1.4f);
            var tRt = titleGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0.42f);
            tRt.anchorMax = new Vector2(1f, 0.92f);
            tRt.offsetMin = new Vector2(8f, 0f);
            tRt.offsetMax = new Vector2(-8f, -2f);

            // Subtitle (Action / Build Site status)
            var subGo = new GameObject("Subtitle");
            subGo.transform.SetParent(bgGo.transform, false);
            _subText = subGo.AddComponent<Text>();
            _subText.font = font;
            _subText.fontSize = 17;
            _subText.alignment = TextAnchor.MiddleCenter;
            _subText.color = new Color(0.88f, 0.88f, 0.84f, 0.98f);
            _subText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var subOutline = subGo.AddComponent<Outline>();
            subOutline.effectColor = new Color(0f, 0f, 0f, 0.90f);
            subOutline.effectDistance = new Vector2(1.1f, -1.1f);
            var sRt = subGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.06f);
            sRt.anchorMax = new Vector2(1f, 0.44f);
            sRt.offsetMin = new Vector2(8f, 0f);
            sRt.offsetMax = new Vector2(-8f, 0f);

            RefreshLabels(force: true);
        }

        private void RefreshLabels(bool force)
        {
            bool isBuilt = builtVisualGate == null || builtVisualGate.activeSelf;
            if (!force && isBuilt == _lastBuiltState) return;
            _lastBuiltState = isBuilt;

            if (_titleText != null)
            {
                _titleText.text = builtTitle;
                _titleText.color = isBuilt
                    ? new Color(1.0f, 0.92f, 0.66f, 1f)
                    : new Color(0.72f, 0.72f, 0.70f, 0.88f);
            }
            if (_subText != null)
                _subText.text = isBuilt ? builtSubtitle : unbuiltSubtitle;
            if (_accentBar != null)
                _accentBar.color = isBuilt ? accentColor : new Color(0.55f, 0.52f, 0.46f, 0.75f);
        }

        private void LateUpdate()
        {
            if (_canvasGroup == null || _menuHidden) return;

            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Vector3 diff = _cam.transform.position - transform.position;
            float distSq = diff.sqrMagnitude;
            if (distSq >= fadeEndDist * fadeEndDist)
            {
                if (_canvas != null && _canvas.enabled) _canvas.enabled = false;
                return;
            }

            float alpha = distSq <= fadeStartDist * fadeStartDist
                ? 1f
                : 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sqrt(distSq) - fadeStartDist) / Mathf.Max(1f, fadeEndDist - fadeStartDist)));

            bool visible = alpha > 0.01f;
            if (_canvas != null && _canvas.enabled != visible)
                _canvas.enabled = visible;
            if (!visible) return;

            if (Mathf.Abs(_lastAlpha - alpha) > 0.004f)
            {
                _lastAlpha = alpha;
                _canvasGroup.alpha = alpha;
            }

            // Gentle hover bob + billboard facing the camera
            float bob = Mathf.Sin(Time.time * bobSpeed + _baseLocalPos.x * 0.7f) * bobAmplitude;
            transform.localPosition = _baseLocalPos + Vector3.up * bob;
            transform.rotation = Quaternion.LookRotation(-diff, Vector3.up);
        }

        public static WorldStationIndicator Attach(
            Transform parent,
            Vector3 localOffset,
            string title,
            string subtitle,
            Color accent,
            GameObject builtGate = null,
            string unbuiltSub = "Build Site — Unlock at Inn")
        {
            var go = new GameObject("StationSignpost");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localOffset;
            var ind = go.AddComponent<WorldStationIndicator>();
            ind.builtTitle = title;
            ind.builtSubtitle = subtitle;
            ind.unbuiltSubtitle = unbuiltSub;
            ind.accentColor = accent;
            ind.builtVisualGate = builtGate;
            return ind;
        }
    }
}
