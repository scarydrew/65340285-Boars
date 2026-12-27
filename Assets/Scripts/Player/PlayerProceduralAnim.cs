using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Hybrid Stylized Character Animation Controller for the Peasant Hero (Hodaart Man.prefab):
    /// - Drives the real stylized Animator clips (Idle, Walk 1, Run 1, Jump) for natural legs, knees & posture.
    /// - In LateUpdate(), smoothly overlays character-space upper-body poses ONLY when carrying in hands,
    ///   bending down to pick up, tossing forward, or punching / swinging crafted tools!
    /// - Also retains full procedural leg fallback if no Animator is present.
    /// </summary>
    public sealed class PlayerProceduralAnim : MonoBehaviour
    {
        [Header("Stylized Animator (Optional — Real Idle/Walk/Run)")]
        public Animator characterAnimator;

        [Header("Body Hierarchy (Humanoid Bones)")]
        public Transform bodyRoot;
        public Transform spine;
        public Transform chest;
        public Transform head;
        public Transform leftArm;
        public Transform leftForearm;
        public Transform rightArm;
        public Transform rightForearm;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform rightHandSocket;

        [Header("Equipped Tool Visuals")]
        public GameObject stoneAxeVisual;
        public GameObject stonePickaxeVisual;
        public GameObject boneClubVisual;

        [Header("Motion Tuning")]
        [SerializeField] private float stepFreq = 2.6f;
        [SerializeField] private float bobAmp = 0.045f;
        [SerializeField] private float limbSwingDeg = 32f;

        private Vector3 _bodyBaseLocalPos;
        private Quaternion _spineRest = Quaternion.identity;
        private Quaternion _chestRest = Quaternion.identity;
        private Quaternion _headRest = Quaternion.identity;
        private Quaternion _lArmRest = Quaternion.identity;
        private Quaternion _lForearmRest = Quaternion.identity;
        private Quaternion _rArmRest = Quaternion.identity;
        private Quaternion _rForearmRest = Quaternion.identity;
        private Quaternion _lLegRest = Quaternion.identity;
        private Quaternion _rLegRest = Quaternion.identity;
        private bool _restCaptured;

        private float _normSpeed;
        private bool _isGrounded = true;
        private float _gaitPhase;
        private float _gaitBlend;
        private float _carryBlend;
        private bool _isCarrying;
        private string _currentAnimState = string.Empty;

        private float _swingTimer;
        private float _swingDuration = 0.24f;
        private bool _swingRightHand = true;
        private bool _isToolSwing;

        private float _pickupTimer;
        private const float PickupDuration = 0.34f;

        private float _tossTimer;
        private const float TossDuration = 0.32f;

        private float _squashTimer;

        private void Awake()
        {
            CaptureRestPoses();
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
            CaptureRestPoses();
            if (characterAnimator != null)
            {
                characterAnimator.applyRootMotion = false;
                CrossFadeLocomotion("Idle", 0.05f);
            }

            if (GameState.Instance != null)
                ApplyEquippedVisual(GameState.Instance.EquippedGearId);
            else
                ApplyEquippedVisual(string.Empty);
        }

        private void CaptureRestPoses()
        {
            if (_restCaptured) return;
            _restCaptured = true;
            if (bodyRoot != null) _bodyBaseLocalPos = bodyRoot.localPosition;
            if (spine != null) _spineRest = spine.localRotation;
            if (chest != null) _chestRest = chest.localRotation;
            if (head != null) _headRest = head.localRotation;
            if (leftArm != null) _lArmRest = leftArm.localRotation;
            if (leftForearm != null) _lForearmRest = leftForearm.localRotation;
            if (rightArm != null) _rArmRest = rightArm.localRotation;
            if (rightForearm != null) _rForearmRest = rightForearm.localRotation;
            if (leftLeg != null) _lLegRest = leftLeg.localRotation;
            if (rightLeg != null) _rLegRest = rightLeg.localRotation;
        }

        public void SetCarryingState(bool carrying) => _isCarrying = carrying;

        public void TriggerPickupAnim() => _pickupTimer = PickupDuration;

        public void TriggerTossAnim() => _tossTimer = TossDuration;

        public void TriggerSwing(float cooldown, string gearId)
        {
            _swingDuration = Mathf.Clamp(cooldown * 0.85f, 0.14f, 0.32f);
            _swingTimer = _swingDuration;
            _isToolSwing = !string.IsNullOrEmpty(gearId);
            _swingRightHand = _isToolSwing || !_swingRightHand;
            ApplyEquippedVisual(gearId);
        }

        public void TriggerLandSquash() => _squashTimer = 0.14f;

        public void ApplyEquippedVisual(string gearId)
        {
            if (stoneAxeVisual != null) stoneAxeVisual.SetActive(gearId == GearCatalog.StoneAxe);
            if (stonePickaxeVisual != null) stonePickaxeVisual.SetActive(gearId == GearCatalog.StonePickaxe);
            if (boneClubVisual != null) boneClubVisual.SetActive(gearId == GearCatalog.BoarBoneClub);
        }

        public void UpdateAnimation(float normalizedSpeed, bool isGrounded, float dt)
        {
            _normSpeed = normalizedSpeed;
            _isGrounded = isGrounded;

            float targetBlend = isGrounded ? Mathf.Clamp01(normalizedSpeed) : 0.15f;
            _gaitBlend = Mathf.MoveTowards(_gaitBlend, targetBlend, dt * 6.0f);
            _carryBlend = Mathf.MoveTowards(_carryBlend, _isCarrying ? 1f : 0f, dt * 8.5f);

            if (_gaitBlend > 0.01f)
                _gaitPhase += dt * stepFreq * Mathf.PI * 2f * Mathf.Lerp(0.55f, 1.15f, normalizedSpeed);

            if (_pickupTimer > 0f) _pickupTimer = Mathf.Max(0f, _pickupTimer - dt);
            if (_tossTimer > 0f) _tossTimer = Mathf.Max(0f, _tossTimer - dt);
            if (_swingTimer > 0f) _swingTimer = Mathf.Max(0f, _swingTimer - dt);

            // Drive real Animator clips if available!
            if (characterAnimator != null && characterAnimator.isActiveAndEnabled)
            {
                if (!isGrounded)
                    CrossFadeLocomotion("Jump", 0.10f);
                else if (normalizedSpeed > 1.05f)
                    CrossFadeLocomotion("Run 1", 0.14f);
                else if (normalizedSpeed > 0.08f)
                    CrossFadeLocomotion("Walk 1", 0.14f);
                else
                    CrossFadeLocomotion("Idle", 0.16f);
            }

            // Land squash/stretch feedback
            if (bodyRoot != null)
            {
                if (_squashTimer > 0f)
                {
                    _squashTimer = Mathf.Max(0f, _squashTimer - dt);
                    float k = _squashTimer / 0.14f;
                    bodyRoot.localScale = new Vector3(1f + 0.08f * k, 1f - 0.11f * k, 1f + 0.08f * k);
                }
                else
                {
                    bodyRoot.localScale = Vector3.Lerp(bodyRoot.localScale, Vector3.one, dt * 16f);
                }
            }
        }

        private void LateUpdate()
        {
            if (bodyRoot == null) return;
            if (!_restCaptured) CaptureRestPoses();

            bool hasRealAnim = characterAnimator != null && characterAnimator.isActiveAndEnabled;

            // Compute action overlay weights
            float pickupWeight = 0f;
            if (_pickupTimer > 0f)
            {
                float p = 1f - (_pickupTimer / PickupDuration);
                pickupWeight = Mathf.Sin(p * Mathf.PI);
            }

            float tossWeight = 0f;
            float tossHeave = 0f;
            if (_tossTimer > 0f)
            {
                float p = 1f - (_tossTimer / TossDuration);
                tossHeave = p < 0.25f
                    ? Mathf.Lerp(0f, -0.45f, p / 0.25f)
                    : Mathf.Lerp(-0.45f, 1.0f, Ease.OutCubic((p - 0.25f) / 0.45f)) * (1f - Mathf.Clamp01((p - 0.65f) / 0.35f));
                tossWeight = Mathf.Clamp01(Mathf.Abs(tossHeave) * 1.35f);
            }

            float swingWeight = 0f;
            float punchCurve = 0f;
            if (_swingTimer > 0f)
            {
                float p = 1f - (_swingTimer / Mathf.Max(0.01f, _swingDuration));
                if (p < 0.25f)
                    punchCurve = Mathf.Lerp(0f, -0.45f, p / 0.25f);
                else if (p < 0.55f)
                    punchCurve = Mathf.Lerp(-0.45f, 1.0f, Ease.OutCubic((p - 0.25f) / 0.30f));
                else
                    punchCurve = Mathf.Lerp(1.0f, 0f, Ease.OutCubic((p - 0.55f) / 0.45f));
                swingWeight = Mathf.Clamp01(Mathf.Abs(punchCurve) * 1.4f);
            }

            float upperWeight = Mathf.Max(_carryBlend, Mathf.Max(pickupWeight, Mathf.Max(tossWeight, swingWeight)));

            // If we have the real Animator AND no upper-body action is active, let the Animator shine untouched!
            if (hasRealAnim && upperWeight <= 0.001f)
            {
                bodyRoot.localPosition = _bodyBaseLocalPos;
                bodyRoot.localRotation = Quaternion.identity;
                return;
            }

            // Compute desired upper-body pose in character-space
            float spinePitchExtra = 0f;
            float torsoYawExtra = 0f;
            float lArmPitch = -Mathf.Sin(_gaitPhase) * limbSwingDeg * _gaitBlend;
            float rArmPitch = Mathf.Sin(_gaitPhase) * limbSwingDeg * _gaitBlend;
            float lElbowBend = 10f;
            float rElbowBend = 10f;

            if (_carryBlend > 0.001f)
            {
                float carryBob = Mathf.Sin(_gaitPhase * 2f) * 3.0f * _gaitBlend;
                lArmPitch = Mathf.Lerp(lArmPitch, -60f + carryBob, _carryBlend);
                rArmPitch = Mathf.Lerp(rArmPitch, -60f + carryBob, _carryBlend);
                lElbowBend = Mathf.Lerp(lElbowBend, 62f, _carryBlend);
                rElbowBend = Mathf.Lerp(rElbowBend, 62f, _carryBlend);
                spinePitchExtra += Mathf.Lerp(0f, -4f, _carryBlend);
            }

            if (pickupWeight > 0.001f)
            {
                spinePitchExtra += 40f * pickupWeight;
                lArmPitch = Mathf.Lerp(lArmPitch, -95f, pickupWeight);
                rArmPitch = Mathf.Lerp(rArmPitch, -95f, pickupWeight);
                lElbowBend = Mathf.Lerp(lElbowBend, 25f, pickupWeight);
                rElbowBend = Mathf.Lerp(rElbowBend, 25f, pickupWeight);
            }

            if (tossWeight > 0.001f)
            {
                spinePitchExtra += 18f * tossHeave;
                lArmPitch = Mathf.Lerp(lArmPitch, -118f, tossWeight);
                rArmPitch = Mathf.Lerp(rArmPitch, -118f, tossWeight);
                lElbowBend = Mathf.Lerp(lElbowBend, 12f, tossWeight);
                rElbowBend = Mathf.Lerp(rElbowBend, 12f, tossWeight);
            }

            float lArmWeight = Mathf.Max(_carryBlend, Mathf.Max(pickupWeight, tossWeight));
            float rArmWeight = lArmWeight;

            if (swingWeight > 0.001f)
            {
                float angle = _isToolSwing ? -115f * punchCurve : -96f * punchCurve;
                if (_swingRightHand)
                {
                    rArmPitch = angle;
                    rElbowBend = 24f;
                    rArmWeight = Mathf.Max(rArmWeight, swingWeight);
                    torsoYawExtra = -22f * punchCurve;
                }
                else
                {
                    lArmPitch = angle;
                    lElbowBend = 24f;
                    lArmWeight = Mathf.Max(lArmWeight, swingWeight);
                    torsoYawExtra = 22f * punchCurve;
                }
            }

            Vector3 charRight = bodyRoot.right;
            Vector3 charUp = bodyRoot.up;
            Vector3 charFwd = bodyRoot.forward;

            // Body dip on pickup
            if (hasRealAnim)
            {
                bodyRoot.localPosition = _bodyBaseLocalPos + new Vector3(0f, -0.10f * pickupWeight, 0f);
                bodyRoot.localRotation = Quaternion.Euler(0f, torsoYawExtra * 0.5f, 0f);
            }
            else
            {
                float breathe = Mathf.Sin(Time.time * 3.1f) * 0.015f * (1f - _gaitBlend * 0.6f);
                float walkBob = Mathf.Abs(Mathf.Sin(_gaitPhase)) * bobAmp * _gaitBlend - 0.12f * pickupWeight;
                bodyRoot.localPosition = _bodyBaseLocalPos + new Vector3(0f, breathe + walkBob, 0f);
                bodyRoot.localRotation = Quaternion.Euler(_normSpeed * 6f, torsoYawExtra, Mathf.Sin(_gaitPhase) * 2f * _gaitBlend);

                float legAngle = Mathf.Sin(_gaitPhase) * limbSwingDeg * _gaitBlend;
                ApplyBoneDelta(leftLeg, _lLegRest, charRight, legAngle, charUp, 0f, charFwd, 0f, 1f);
                ApplyBoneDelta(rightLeg, _rLegRest, charRight, -legAngle, charUp, 0f, charFwd, 0f, 1f);
                lArmWeight = 1f;
                rArmWeight = 1f;
                upperWeight = 1f;
            }

            if (Mathf.Abs(spinePitchExtra) > 0.1f || Mathf.Abs(torsoYawExtra) > 0.1f)
            {
                float spineBlend = hasRealAnim ? Mathf.Max(pickupWeight, Mathf.Max(tossWeight, swingWeight * 0.7f)) : 1f;
                ApplyBoneDelta(spine, _spineRest, charRight, spinePitchExtra * 0.55f, charUp, torsoYawExtra * 0.35f, charFwd, 0f, spineBlend);
                ApplyBoneDelta(chest, _chestRest, charRight, spinePitchExtra * 0.45f, charUp, torsoYawExtra * 0.35f, charFwd, 0f, spineBlend);
            }

            float armDropRoll = Mathf.Lerp(72f, 52f, _carryBlend);
            float hugYaw = 22f * _carryBlend;

            if (lArmWeight > 0.001f)
            {
                ApplyBoneDelta(leftArm, _lArmRest, charRight, lArmPitch, charUp, hugYaw, charFwd, armDropRoll, lArmWeight);
                ApplyBoneDelta(leftForearm, _lForearmRest, charRight, -lElbowBend, charUp, hugYaw * 0.5f, charFwd, 0f, lArmWeight);
            }

            if (rArmWeight > 0.001f)
            {
                ApplyBoneDelta(rightArm, _rArmRest, charRight, rArmPitch, charUp, -hugYaw, charFwd, -armDropRoll, rArmWeight);
                ApplyBoneDelta(rightForearm, _rForearmRest, charRight, -rElbowBend, charUp, -hugYaw * 0.5f, charFwd, 0f, rArmWeight);
            }

            if (!hasRealAnim)
                ApplyBoneDelta(head, _headRest, charRight, -spinePitchExtra * 0.35f, charUp, -torsoYawExtra * 0.4f, charFwd, 0f, 1f);
        }

        private void CrossFadeLocomotion(string stateName, float fadeDuration)
        {
            if (_currentAnimState == stateName || characterAnimator == null) return;
            _currentAnimState = stateName;
            characterAnimator.CrossFade(stateName, fadeDuration);
        }

        private static void ApplyBoneDelta(
            Transform bone, Quaternion restLocalRot,
            Vector3 worldPitchAxis, float pitchDeg,
            Vector3 worldYawAxis, float yawDeg,
            Vector3 worldRollAxis, float rollDeg,
            float weight)
        {
            if (bone == null || bone.parent == null || weight <= 0.001f) return;
            Quaternion parentWorld = bone.parent.rotation;
            Quaternion restWorld = parentWorld * restLocalRot;
            Quaternion deltaWorld = Quaternion.AngleAxis(yawDeg, worldYawAxis)
                                  * Quaternion.AngleAxis(pitchDeg, worldPitchAxis)
                                  * Quaternion.AngleAxis(rollDeg, worldRollAxis);
            Quaternion targetLocal = Quaternion.Inverse(parentWorld) * deltaWorld * restWorld;
            bone.localRotation = weight >= 0.999f
                ? targetLocal
                : Quaternion.Slerp(bone.localRotation, targetLocal, weight);
        }
    }
}
