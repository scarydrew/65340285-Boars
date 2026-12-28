using Incremental.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Isolated 3D RenderTexture studio for the WoW-inspired Inventory Paperdoll!
    /// Displays the live unarmored Hero wearing every equipped piece of 3D armor, helmet,
    /// upgradable backpack, medallion, and weapon/tool — rotatable 360 degrees with zero
    /// runtime GPU overhead when the Inventory menu is closed.
    /// </summary>
    [AutoStaticsCleanup]
    public sealed partial class CharacterPreviewStudio : MonoBehaviour
    {
        public static CharacterPreviewStudio Instance { get; private set; }

        [Header("Studio References")]
        public Camera previewCamera;
        public Transform turntableRoot;
        public HeroEquipmentVisuals previewEquipment;

        private RenderTexture _rt;
        private float _yawDeg = -22f; // Heroic 3/4 front angle facing the Paperdoll camera!
        private bool _active;

        public RenderTexture Texture
        {
            get
            {
                EnsureRenderTexture();
                return _rt;
            }
        }

        private void Awake()
        {
            Instance = this;
            EnsureRenderTexture();
            SetPreviewActive(false);
        }

        private void OnDestroy()
        {
            if (previewCamera != null) previewCamera.targetTexture = null;
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
                _rt = null;
            }
        }

        private void EnsureRenderTexture()
        {
            if (_rt == null)
            {
                _rt = new RenderTexture(512, 640, 24, RenderTextureFormat.ARGB32)
                {
                    name = "PaperdollPreviewRT",
                    antiAliasing = 2
                };
                _rt.Create();
            }
            if (previewCamera != null && previewCamera.targetTexture != _rt)
                previewCamera.targetTexture = _rt;
        }

        public void SetPreviewActive(bool active)
        {
            _active = active;
            EnsureRenderTexture();
            if (previewCamera != null)
                previewCamera.enabled = active;
            if (active)
            {
                previewEquipment?.RefreshAll();
                ApplyTurntableYaw();
                if (previewCamera != null) previewCamera.Render();
            }
        }

        public void RotateBy(float deltaDeg)
        {
            _yawDeg = Mathf.Repeat(_yawDeg + deltaDeg, 360f);
            ApplyTurntableYaw();
            if (_active && previewCamera != null) previewCamera.Render();
        }

        public void ResetRotation()
        {
            _yawDeg = -22f;
            ApplyTurntableYaw();
            if (_active && previewCamera != null) previewCamera.Render();
        }

        private void Update()
        {
            if (!_active) return;
            // Gentle heroic breathing turntable idle is driven by Animator automatically!
        }

        private void ApplyTurntableYaw()
        {
            if (turntableRoot != null)
                turntableRoot.localRotation = Quaternion.Euler(0f, _yawDeg, 0f);
        }
    }
}
