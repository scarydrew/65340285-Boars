using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Procedural animation for the primitive peasant character:
    /// idle breathing, walking gait & limb swing, acceleration lean, punch/tool swings,
    /// and visible equipped tool swapping in the right hand.
    /// </summary>
    public sealed class PlayerProceduralAnim : MonoBehaviour
    {
        [Header("Body Hierarchy")]
        public Transform bodyRoot;
        public Transform head;
        public Transform leftArm;
        public Transform rightArm;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform rightHandSocket;

        [Header("Equipped Tool Visuals")]
        public GameObject stoneAxeVisual;
        public GameObject stonePickaxeVisual;
        public GameObject boneClubVisual;

        [Header("Motion Tuning")]
        [SerializeField] private float stepFreq = 2.6f;
        [SerializeField] private float bobAmp = 0.065f;
        [SerializeField] private float limbSwingDeg = 36f;
        [SerializeField] private float leanDeg = 8f;

        private Vector3 _bodyBaseLocalPos;
        private float _gaitPhase;
        private float _gaitBlend;
        private float _swingTimer;
        private float _swingDuration = 0.24f;
        private bool _swingRightHand = true;
        private float _squashTimer;
        private bool _isToolSwing;

        private void Awake()
        {
            if (bodyRoot != null)
                _bodyBaseLocalPos = bodyRoot.localPosition;
        }

        private void OnEnable()
        {
            GameEvents.OnToolEquipped += ApplyEquippedVisual;
        }

        private void OnDisable()
        {
            GameEvents.OnToolEquipped -= ApplyEquippedVisual;
        }

        private void Start()
        {
            if (GameState.Instance != null)
                ApplyEquippedVisual(GameState.Instance.EquippedGearId);
            else
                ApplyEquippedVisual(string.Empty);
        }

        public void TriggerSwing(float cooldown, string gearId)
        {
            _swingDuration = Mathf.Clamp(cooldown * 0.85f, 0.14f, 0.30f);
            _swingTimer = _swingDuration;
            _isToolSwing = !string.IsNullOrEmpty(gearId);
            _swingRightHand = _isToolSwing || !_swingRightHand;
            ApplyEquippedVisual(gearId);
        }

        public void TriggerLandSquash()
        {
            _squashTimer = 0.14f;
        }

        public void ApplyEquippedVisual(string gearId)
        {
            if (stoneAxeVisual != null) stoneAxeVisual.SetActive(gearId == GearCatalog.StoneAxe);
            if (stonePickaxeVisual != null) stonePickaxeVisual.SetActive(gearId == GearCatalog.StonePickaxe);
            if (boneClubVisual != null) boneClubVisual.SetActive(gearId == GearCatalog.BoarBoneClub);
        }

        public void UpdateAnimation(float normalizedSpeed, bool isGrounded, float dt)
        {
            if (bodyRoot == null) return;

            float targetBlend = isGrounded ? Mathf.Clamp01(normalizedSpeed) : 0.15f;
            _gaitBlend = Mathf.MoveTowards(_gaitBlend, targetBlend, dt * 5f);

            if (_gaitBlend > 0.01f)
                _gaitPhase += dt * stepFreq * Mathf.PI * 2f * Mathf.Lerp(0.55f, 1.15f, normalizedSpeed);

            // Idle breathing + walking bob
            float breathe = Mathf.Sin(Time.time * 3.2f) * 0.018f * (1f - _gaitBlend * 0.6f);
            float walkBob = Mathf.Abs(Mathf.Sin(_gaitPhase)) * bobAmp * _gaitBlend;
            bodyRoot.localPosition = _bodyBaseLocalPos + new Vector3(0f, breathe + walkBob, 0f);

            // Body lean & hip sway
            float lean = normalizedSpeed * leanDeg;
            float sway = Mathf.Sin(_gaitPhase) * 2.5f * _gaitBlend;

            // Swing twist
            float swingYaw = 0f;
            float leftArmPitch = -Mathf.Sin(_gaitPhase) * limbSwingDeg * _gaitBlend;
            float rightArmPitch = Mathf.Sin(_gaitPhase) * limbSwingDeg * _gaitBlend;

            if (_swingTimer > 0f)
            {
                _swingTimer = Mathf.Max(0f, _swingTimer - dt);
                float p = 1f - (_swingTimer / Mathf.Max(0.01f, _swingDuration));

                // Snappy windup (0..0.25) -> strike (0.25..0.55) -> recover (0.55..1)
                float punchCurve;
                if (p < 0.25f)
                    punchCurve = Mathf.Lerp(0f, -0.45f, p / 0.25f);
                else if (p < 0.55f)
                    punchCurve = Mathf.Lerp(-0.45f, 1.0f, Ease.OutCubic((p - 0.25f) / 0.30f));
                else
                    punchCurve = Mathf.Lerp(1.0f, 0f, Ease.OutCubic((p - 0.55f) / 0.45f));

                float angle = _isToolSwing ? -110f * punchCurve : -95f * punchCurve;
                if (_swingRightHand)
                {
                    rightArmPitch = angle;
                    swingYaw = -22f * punchCurve;
                }
                else
                {
                    leftArmPitch = angle;
                    swingYaw = 22f * punchCurve;
                }
            }

            bodyRoot.localRotation = Quaternion.Euler(lean, swingYaw, sway);

            // Squash & stretch on land
            if (_squashTimer > 0f)
            {
                _squashTimer = Mathf.Max(0f, _squashTimer - dt);
                float k = _squashTimer / 0.14f;
                bodyRoot.localScale = new Vector3(1f + 0.12f * k, 1f - 0.15f * k, 1f + 0.12f * k);
            }
            else
            {
                bodyRoot.localScale = Vector3.Lerp(bodyRoot.localScale, Vector3.one, dt * 16f);
            }

            // Limbs
            float legAngle = Mathf.Sin(_gaitPhase) * limbSwingDeg * _gaitBlend;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(legAngle, 0f, 0f);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-legAngle, 0f, 0f);
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(leftArmPitch, 0f, 6f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(rightArmPitch, 0f, -6f);

            if (head != null)
                head.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.9f) * 2f, -swingYaw * 0.45f, 0f);
        }
    }
}
