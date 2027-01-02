using Incremental.Core;
using Incremental.Tuning;
using Incremental.World;
using Unity.Cinemachine;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incremental.Player
{
    /// <summary>
    /// 3D third-person behind-the-player movement relative to the Cinemachine camera:
    /// - Higher jumpHeight (1.95m) so you can cleanly leap over shoulder-to-shoulder boars!
    /// - Full 23.16 km world bounds (+-11,550m).
    /// - Smooth cinematic camera orbit while on the Title Screen.
    /// - Clean Pause ([ESC]) & Dev Tools (cursor unlock without freezing live lighting) support.
    /// </summary>
    [AutoStaticsCleanup]
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class ThirdPersonController : MonoBehaviour
    {
        public static float DevMoveSpeedMultiplier { get; set; } = 1.0f;

        [Header("References")]
        [SerializeField] private PlayerProceduralAnim proceduralAnim;
        [SerializeField] private Transform cameraFollowTarget;
        [SerializeField] private CinemachineInputAxisController cameraInputAxis;

        [Header("Movement")]
        [SerializeField] private float sprintMultiplier = 1.42f;
        [SerializeField] private float turnSpeed = 14f;
        [SerializeField] private float jumpHeight = 1.95f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float worldBoundaryRadius = 1428f;
        [SerializeField] private float campSpeedCapRadius = 31.0f;
        [SerializeField] private float campMaxMoveSpeed = 8.4f;

        private CharacterController _cc;
        private Camera _mainCam;
        private CinemachineCamera _vcam;
        private CinemachineOrbitalFollow _orbital;
        private float _verticalVelocity;
        private bool _wasGrounded = true;
        private bool _isJumping;
        private float _airborneTime;
        private ActiveMenu _activeMenu = ActiveMenu.Title;
        private bool _devToolsOpen;

        public Vector3 ForwardDirection => transform.forward;
        public bool IsMenuOpen => _activeMenu != ActiveMenu.None;
        public bool IsInputBlocked => _activeMenu != ActiveMenu.None || _devToolsOpen || (PlayerVitals.Instance != null && PlayerVitals.Instance.IsDead);
        public bool IsMovingOnGround { get; private set; }
        public float CurrentPlanarSpeed { get; private set; }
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
            GameEvents.OnDevToolsToggled += HandleDevToolsToggled;
        }

        private void OnDisable()
        {
            GameEvents.OnMenuStateChanged -= HandleMenuStateChanged;
            GameEvents.OnDevToolsToggled -= HandleDevToolsToggled;
        }

        private void Start()
        {
            _mainCam = Camera.main;
            if (cameraInputAxis == null)
                cameraInputAxis = FindAnyObjectByType<CinemachineInputAxisController>();
            _vcam = FindAnyObjectByType<CinemachineCamera>();
            _orbital = FindAnyObjectByType<CinemachineOrbitalFollow>();

            SyncCursorAndCameraLock();
        }

        private void Update()
        {
            if (_mainCam == null) _mainCam = Camera.main;

            // Tuning Studio Showcase Mode: keep cursor free for Monitor 2 Web Slider Studio & drive forced preview anims!
            if (TuningStudioStage.Instance != null && TuningStudioStage.Instance.IsStudioActive)
            {
                if (UnityEngine.Cursor.lockState != CursorLockMode.None)
                {
                    UnityEngine.Cursor.lockState = CursorLockMode.None;
                    UnityEngine.Cursor.visible = true;
                }
                proceduralAnim?.UpdateAnimation(0f, true, Time.deltaTime);
                return;
            }

            // Gentle cinematic orbit around the camp & endless boar sea while on the Title Screen!
            if (_activeMenu == ActiveMenu.Title)
            {
                if (_orbital != null)
                {
                    _orbital.HorizontalAxis.Value += Time.unscaledDeltaTime * 7.5f;
                    _orbital.VerticalAxis.Value = Mathf.Lerp(_orbital.VerticalAxis.Value, 22f, Time.unscaledDeltaTime * 2f);
                }
                proceduralAnim?.UpdateAnimation(0f, true, Time.deltaTime);
                return;
            }

            // Cutscene mode: CinematicDirector owns player position, pose & camera!
            if (_activeMenu == ActiveMenu.Cinematic)
            {
                IsMovingOnGround = false;
                CurrentPlanarSpeed = 0f;
                return;
            }

            // Pause & modal ESC handling is centralized exclusively in PlayerInteractor
            // so closing a modal menu on [ESC] never falls through and opens the Pause menu on the same frame!

            // Allow clicking back into gameplay to lock cursor when neither menu nor dev tools are open
            if (!IsInputBlocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                UnityEngine.Cursor.lockState != CursorLockMode.Locked)
            {
                SetGameplayCursor(true);
            }

            Vector2 moveInput = ReadMoveInput();
            bool sprint = !IsInputBlocked && Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
            bool jumpPressed = !IsInputBlocked && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

            float baseSpeed = StatCalculator.GetMoveSpeed(GameState.Instance) * Mathf.Max(0.5f, DevMoveSpeedMultiplier);
            float moveSpeed = sprint ? baseSpeed * sprintMultiplier : baseSpeed;

            // Cap blazing late-game movement speed while inside Starter Camp so walking between stations feels crisp & controllable,
            // while allowing snappy dodging during the Final Boss siege!
            Vector3 curPos = transform.position;
            if ((curPos.x * curPos.x + curPos.z * curPos.z) <= campSpeedCapRadius * campSpeedCapRadius)
            {
                bool bossFightInCamp = GrieferFinalBoss.IsFightActive ||
                    (WorldSpawner.Instance != null &&
                    (WorldSpawner.Instance.ActiveFinalBoss != null || WorldSpawner.Instance.IsSplitHordeActive));
                float cap = bossFightInCamp ? Mathf.Max(campMaxMoveSpeed, 14.5f) : campMaxMoveSpeed;
                moveSpeed = Mathf.Min(moveSpeed, cap);
            }

            Vector3 camForward = _mainCam != null ? _mainCam.transform.forward : Vector3.forward;
            Vector3 camRight = _mainCam != null ? _mainCam.transform.right : Vector3.right;
            camForward.y = 0f;
            camRight.y = 0f;
            if (camForward.sqrMagnitude > 0.001f) camForward.Normalize();
            if (camRight.sqrMagnitude > 0.001f) camRight.Normalize();

            Vector3 desiredDir = camForward * moveInput.y + camRight * moveInput.x;
            if (desiredDir.sqrMagnitude > 1f) desiredDir.Normalize();

            bool wasGrounded = _wasGrounded;
            bool jumpedThisFrame = false;

            if (wasGrounded && !_isJumping && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            if (wasGrounded && jumpPressed)
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _isJumping = true;
                jumpedThisFrame = true;
            }

            float dt = Time.deltaTime;
            _verticalVelocity += gravity * dt;

            Vector3 moveDelta = desiredDir * (moveSpeed * dt);
            moveDelta.y = _verticalVelocity * dt;

            // Smooth downhill slope-sticking: when running downhill without jumping, match the terrain drop
            // inside the same CharacterController.Move() call so the hero hugs slopes cleanly instead of bouncing/skipping!
            bool snappedToSlope = false;
            if (wasGrounded && !jumpedThisFrame && !_isJumping && desiredDir.sqrMagnitude > 0.0001f)
            {
                float curGroundY = WorldSpawner.SampleGroundHeight(transform.position.x, transform.position.z);
                float nextGroundY = WorldSpawner.SampleGroundHeight(transform.position.x + moveDelta.x, transform.position.z + moveDelta.z);
                float drop = curGroundY - nextGroundY;
                float horizStep = Mathf.Sqrt(moveDelta.x * moveDelta.x + moveDelta.z * moveDelta.z);
                float maxStickDrop = Mathf.Max(0.28f, horizStep * 1.25f);
                if (drop > 0.001f && drop <= maxStickDrop && Mathf.Abs(transform.position.y - curGroundY) <= 0.50f)
                {
                    moveDelta.y = Mathf.Min(moveDelta.y, -(drop + 0.08f));
                    snappedToSlope = true;
                }
            }

            CollisionFlags moveFlags = _cc.Move(moveDelta);
            bool grounded = _cc.isGrounded || (moveFlags & CollisionFlags.Below) != 0;

            // Secondary gentle ground-snap if still hovering inches above a steep slope crest while not jumping
            if (!grounded && wasGrounded && !jumpedThisFrame && !_isJumping)
            {
                float floorNow = WorldSpawner.SampleGroundHeight(transform.position.x, transform.position.z);
                float gap = transform.position.y - floorNow;
                if (gap > 0f && gap <= 0.48f)
                {
                    CollisionFlags snapFlags = _cc.Move(new Vector3(0f, -(gap + 0.05f), 0f));
                    grounded = _cc.isGrounded || (snapFlags & CollisionFlags.Below) != 0;
                    if (grounded) snappedToSlope = true;
                }
            }

            if (grounded && _verticalVelocity <= 0f)
            {
                if (!wasGrounded && _airborneTime > 0.22f && _verticalVelocity < -6.5f)
                    proceduralAnim?.TriggerLandSquash();
                _isJumping = false;
                _airborneTime = 0f;
                if (snappedToSlope) _verticalVelocity = -2f;
            }
            else
            {
                _airborneTime += dt;
            }
            _wasGrounded = grounded;

            // Clamp to full 23.16 km x 23.16 km world boundary
            Vector3 pos = transform.position;
            float clampedX = Mathf.Clamp(pos.x, -worldBoundaryRadius, worldBoundaryRadius);
            float clampedZ = Mathf.Clamp(pos.z, -worldBoundaryRadius, worldBoundaryRadius);
            if (!Mathf.Approximately(clampedX, pos.x) || !Mathf.Approximately(clampedZ, pos.z))
            {
                _cc.Move(new Vector3(clampedX - pos.x, 0f, clampedZ - pos.z));
            }

            // Keep feet safely above procedural ground during teleports or high-speed movement
            float floorY = WorldSpawner.SampleGroundHeight(transform.position.x, transform.position.z);
            if (transform.position.y < floorY - 0.5f)
            {
                _cc.enabled = false;
                transform.position = new Vector3(transform.position.x, floorY + 0.15f, transform.position.z);
                _cc.enabled = true;
                _verticalVelocity = 0f;
                _isJumping = false;
                _airborneTime = 0f;
                grounded = true;
                _wasGrounded = true;
            }

            if (desiredDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * dt);
            }

            bool animGrounded = grounded || (!_isJumping && _airborneTime < 0.16f);
            float normSpeed = desiredDir.magnitude * (sprint ? 1.2f : 1f);
            IsMovingOnGround = animGrounded && desiredDir.sqrMagnitude > 0.04f;
            CurrentPlanarSpeed = IsMovingOnGround ? moveSpeed * desiredDir.magnitude : 0f;
            proceduralAnim?.UpdateAnimation(normSpeed, animGrounded, dt);
        }

        public void TeleportTo(Vector3 worldPos)
        {
            if (_cc == null) _cc = GetComponent<CharacterController>();
            float groundY = WorldSpawner.SampleGroundHeight(worldPos.x, worldPos.z);
            worldPos.y = Mathf.Max(worldPos.y, groundY + 0.02f);

            Vector3 prevPos = transform.position;
            _cc.enabled = false;
            transform.position = worldPos;
            _verticalVelocity = 0f;
            _isJumping = false;
            _airborneTime = 0f;
            _wasGrounded = true;
            _cc.enabled = true;

            // Instantly warp Cinemachine so teleports & save-slot loads never fly through empty space!
            if (_vcam == null) _vcam = FindAnyObjectByType<CinemachineCamera>();
            if (_vcam != null)
            {
                Transform target = cameraFollowTarget != null ? cameraFollowTarget : transform;
                _vcam.OnTargetObjectWarped(target, worldPos - prevPos);
            }

            WorldSpawner.Instance?.ForceRefreshAtCurrentPosition();
        }

        public void FaceToward(Vector3 worldPoint)
        {
            Vector3 dir = worldPoint - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        public void SnapCameraBehindPlayer()
        {
            if (_orbital == null) _orbital = FindAnyObjectByType<CinemachineOrbitalFollow>();
            if (_vcam == null) _vcam = FindAnyObjectByType<CinemachineCamera>();
            if (_orbital != null)
            {
                _orbital.HorizontalAxis.Value = transform.eulerAngles.y;
                _orbital.VerticalAxis.Value = 18f;
                _orbital.RadialAxis.Value = 1.0f;
            }
            if (_vcam != null)
            {
                Transform target = cameraFollowTarget != null ? cameraFollowTarget : transform;
                _vcam.OnTargetObjectWarped(target, Vector3.zero);
            }
        }

        private Vector2 ReadMoveInput()
        {
            if (IsInputBlocked || Keyboard.current == null)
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
            _activeMenu = menu;
            if (menu == ActiveMenu.None && _orbital != null)
            {
                _orbital.VerticalAxis.Value = Mathf.Clamp(_orbital.VerticalAxis.Value, 12f, 38f);
            }
            SyncCursorAndCameraLock();
        }

        private void HandleDevToolsToggled(bool isOpen)
        {
            _devToolsOpen = isOpen;
            SyncCursorAndCameraLock();
        }

        private void SyncCursorAndCameraLock()
        {
            bool lockGameplay = _activeMenu == ActiveMenu.None && !_devToolsOpen;
            SetGameplayCursor(lockGameplay);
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
