using Incremental.Core;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incremental.Player
{
    /// <summary>
    /// 3D third-person behind-the-player movement relative to the Cinemachine camera,
    /// plus clean cursor & camera lock handling when UI menus open.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerProceduralAnim proceduralAnim;
        [SerializeField] private Transform cameraFollowTarget;
        [SerializeField] private CinemachineInputAxisController cameraInputAxis;

        [Header("Movement")]
        [SerializeField] private float sprintMultiplier = 1.42f;
        [SerializeField] private float turnSpeed = 14f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float worldBoundaryRadius = 545f;

        private CharacterController _cc;
        private Camera _mainCam;
        private float _verticalVelocity;
        private bool _wasGrounded = true;
        private bool _menuOpen;
        private Vector3 _lastMoveDir;

        public Vector3 ForwardDirection => transform.forward;
        public bool IsMenuOpen => _menuOpen;
        public Transform CameraFollowTarget => cameraFollowTarget;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (proceduralAnim == null)
                proceduralAnim = GetComponent<PlayerProceduralAnim>();
        }

        private void OnEnable()
        {
            GameEvents.OnMenuStateChanged += HandleMenuStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
        }

        private void Start()
        {
            _mainCam = Camera.main;
            if (cameraInputAxis == null)
                cameraInputAxis = FindAnyObjectByType<CinemachineInputAxisController>();

            SetGameplayCursor(true);
        }

        private void Update()
        {
            if (_mainCam == null) _mainCam = Camera.main;

            // Allow clicking back into the game view to lock cursor when no menu is open
            if (!_menuOpen && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                UnityEngine.Cursor.lockState != CursorLockMode.Locked)
            {
                SetGameplayCursor(true);
            }

            // Pressing Escape with no menu releases cursor for quick window switching
            if (!_menuOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SetGameplayCursor(false);
            }

            Vector2 moveInput = ReadMoveInput();
            bool sprint = !_menuOpen && Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
            bool jumpPressed = !_menuOpen && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

            float baseSpeed = StatCalculator.GetMoveSpeed(GameState.Instance);
            float moveSpeed = sprint ? baseSpeed * sprintMultiplier : baseSpeed;

            Vector3 camForward = _mainCam != null ? _mainCam.transform.forward : Vector3.forward;
            Vector3 camRight = _mainCam != null ? _mainCam.transform.right : Vector3.right;
            camForward.y = 0f;
            camRight.y = 0f;
            if (camForward.sqrMagnitude > 0.001f) camForward.Normalize();
            if (camRight.sqrMagnitude > 0.001f) camRight.Normalize();

            Vector3 desiredDir = camForward * moveInput.y + camRight * moveInput.x;
            if (desiredDir.sqrMagnitude > 1f) desiredDir.Normalize();

            bool grounded = _cc.isGrounded;
            if (grounded && !_wasGrounded && _verticalVelocity < -4f)
                proceduralAnim?.TriggerLandSquash();
            _wasGrounded = grounded;

            if (grounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            if (grounded && jumpPressed)
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = desiredDir * moveSpeed;
            velocity.y = _verticalVelocity;
            _cc.Move(velocity * Time.deltaTime);

            // Soft clamp to playable forest bounds
            Vector3 flatPos = new Vector3(transform.position.x, 0f, transform.position.z);
            if (flatPos.magnitude > worldBoundaryRadius)
            {
                Vector3 clamped = flatPos.normalized * worldBoundaryRadius;
                Vector3 delta = new Vector3(clamped.x - transform.position.x, 0f, clamped.z - transform.position.z);
                _cc.Move(delta);
            }

            if (desiredDir.sqrMagnitude > 0.01f)
            {
                _lastMoveDir = desiredDir;
                Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }

            float normSpeed = desiredDir.magnitude * (sprint ? 1.2f : 1f);
            proceduralAnim?.UpdateAnimation(normSpeed, grounded, Time.deltaTime);
        }

        public void FaceToward(Vector3 worldPoint)
        {
            Vector3 dir = worldPoint - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        private Vector2 ReadMoveInput()
        {
            if (_menuOpen || Keyboard.current == null)
                return Vector2.zero;

            float x = 0f;
            float y = 0f;
            var kb = Keyboard.current;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;
            return new Vector2(x, y);
        }

        private void HandleMenuStateChanged(ActiveMenu menu)
        {
            _menuOpen = menu != ActiveMenu.None;
            SetGameplayCursor(!_menuOpen);
        }

        private void SetGameplayCursor(bool locked)
        {
            UnityEngine.Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            UnityEngine.Cursor.visible = !locked;
            if (cameraInputAxis != null)
                cameraInputAxis.enabled = locked;
        }
    }
}
