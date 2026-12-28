using Incremental.Core;
using Incremental.Progression;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Stylized Humanoid Character Animation Controller for our Modular RPG Hero (GanzSe + RPGHero Clips):
    /// - Continuous looping Idle / Walk / Run / Sprint / Jump via verified isLooping=True Humanoid clips
    ///   (zero gliding after a few steps!).
    /// - Distinct Weapon & Tool Swinging: when holding any Axe, Pickaxe, Club, Mace, or Sword, plays the
    ///   real Humanoid weapon slash/cleave animations (WeaponSwing1 / WeaponSwing2) scaled to attack speed!
    /// - Crisp Bare-Handed Boxing Jab-Cross: when fighting unarmed, overlays an alternating left/right
    ///   shoulder-driven straight punch with raised guard hand, torso coil/snap, and elbow extension!
    /// - Smooth upper-body carry, pickup, and toss overlays when hauling items in hands.
    /// </summary>
    public sealed class PlayerProceduralAnim : MonoBehaviour
    {
        [Header("Stylized Humanoid Animator (ModularHeroController)")]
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

        [Header("Modular Equipment Visuals")]
        public HeroEquipmentVisuals equipmentVisuals;

        [Header("Motion Tuning")]
        [SerializeField] private float stepFreq = 2.6f;

        private Vector3 _bodyBaseLocalPos;
        private Quaternion _spineRest = Quaternion.identity;
        private Quaternion _chestRest = Quaternion.identity;
        private Quaternion _lArmRest = Quaternion.identity;
        private Quaternion _lForearmRest = Quaternion.identity;
        private Quaternion _rArmRest = Quaternion.identity;
        private Quaternion _rForearmRest = Quaternion.identity;
        private bool _restCaptured;

        private float _gaitPhase;
        private float _gaitBlend;
        private float _carryBlend;
        private bool _isCarrying;
        private string _currentAnimState = string.Empty;

        // Bare-handed jab-cross punch state
        private float _punchTimer;
        private float _punchDuration = 0.28f;
        private bool _punchRightHand = true;

        // Real Humanoid weapon-swing clip state
        private float _weaponAnimTimer;
        private bool _alternateWeaponSwing;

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
                characterAnimator.speed = 1f;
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
            if (leftArm != null) _lArmRest = leftArm.localRotation;
            if (leftForearm != null) _lForearmRest = leftForearm.localRotation;
            if (rightArm != null) _rArmRest = rightArm.localRotation;
            if (rightForearm != null) _rForearmRest = rightForearm.localRotation;
        }

        public void SetCarryingState(bool carrying) => _isCarrying = carrying;
        public void TriggerPickupAnim() => _pickupTimer = PickupDuration;
        public void TriggerTossAnim() => _tossTimer = TossDuration;
        public void TriggerLandSquash() => _squashTimer = 0.14f;

        public void TriggerSwing(float cooldown, string gearId)
        {
            ApplyEquippedVisual(gearId);
            bool holdingWeapon = !string.IsNullOrEmpty(gearId);

            if (holdingWeapon && characterAnimator != null && characterAnimator.isActiveAndEnabled &&
                characterAnimator.runtimeAnimatorController != null)
            {
                // Play real Humanoid weapon swing animation (alternating cleave 1 & heavy slash 2!)
                _punchTimer = 0f;
                _alternateWeaponSwing = !_alternateWeaponSwing;
                string stateName = _alternateWeaponSwing ? "WeaponSwing1" : "WeaponSwing2";
                int hash = Animator.StringToHash(stateName);
                if (characterAnimator.HasState(0, hash))
                {
                    float baseClipLen = _alternateWeaponSwing ? 0.67f : 0.95f;
                    float targetDur = Mathf.Clamp(cooldown * 0.92f, 0.22f, 0.58f);
                    characterAnimator.speed = Mathf.Clamp(baseClipLen / targetDur, 1.0f, 3.2f);
                    characterAnimator.CrossFade(hash, 0.05f, 0, 0f);
                    _currentAnimState = stateName;
                    _weaponAnimTimer = targetDur;
                    return;
                }
            }

            // Unarmed boxing jab-cross punch (alternating left/right!)
            _weaponAnimTimer = 0f;
            _punchDuration = Mathf.Clamp(cooldown * 0.88f, 0.18f, 0.34f);
            _punchTimer = _punchDuration;
            _punchRightHand = !_punchRightHand;
        }

        public void ApplyEquippedVisual(string gearId)
        {
            if (equipmentVisuals != null)
                equipmentVisuals.ApplyHandWeaponVisual(gearId);
        }

        public void UpdateAnimation(float normalizedSpeed, bool isGrounded, float dt)
        {
            float targetBlend = isGrounded ? Mathf.Clamp01(normalizedSpeed) : 0.15f;
            _gaitBlend = Mathf.MoveTowards(_gaitBlend, targetBlend, dt * 6.0f);
            _carryBlend = Mathf.MoveTowards(_carryBlend, _isCarrying ? 1f : 0f, dt * 8.5f);

            if (_gaitBlend > 0.01f)
                _gaitPhase += dt * stepFreq * Mathf.PI * 2f * Mathf.Lerp(0.55f, 1.15f, normalizedSpeed);

            if (_pickupTimer > 0f) _pickupTimer = Mathf.Max(0f, _pickupTimer - dt);
            if (_tossTimer > 0f) _tossTimer = Mathf.Max(0f, _tossTimer - dt);
            if (_punchTimer > 0f) _punchTimer = Mathf.Max(0f, _punchTimer - dt);

            bool playingWeaponAnim = false;
            if (_weaponAnimTimer > 0f)
            {
                _weaponAnimTimer = Mathf.Max(0f, _weaponAnimTimer - dt);
                if (_weaponAnimTimer > 0f)
                    playingWeaponAnim = true;
                else
                {
                    if (characterAnimator != null) characterAnimator.speed = 1f;
                    _currentAnimState = string.Empty; // Force clean cross-fade back to locomotion!
                }
            }

            // Drive continuous looping Humanoid locomotion (Idle / Walk / Run / Sprint / Jump)
            if (!playingWeaponAnim && characterAnimator != null && characterAnimator.isActiveAndEnabled &&
                characterAnimator.runtimeAnimatorController != null)
            {
                characterAnimator.speed = 1f;
                if (!isGrounded)
                    CrossFadeLocomotion("Jump", 0.08f);
                else if (normalizedSpeed > 1.08f)
                    CrossFadeLocomotion("Sprint", 0.12f);
                else if (normalizedSpeed > 0.55f)
                    CrossFadeLocomotion("Run", 0.12f);
                else if (normalizedSpeed > 0.06f)
                    CrossFadeLocomotion("Walk", 0.12f);
                else
                    CrossFadeLocomotion("Idle", 0.15f);
            }

            // Land squash/stretch feedback
            if (bodyRoot != null)
            {
                if (_squashTimer > 0f)
                {
                    _squashTimer = Mathf.Max(0f, _squashTimer - dt);
                    float k = _squashTimer / 0.14f;
                    bodyRoot.localScale = new Vector3(1f + 0.07f * k, 1f - 0.10f * k, 1f + 0.07f * k);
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

            // Do not override bones during real Humanoid weapon swing animation!
            if (_weaponAnimTimer > 0f)
            {
                bodyRoot.localPosition = _bodyBaseLocalPos;
                bodyRoot.localRotation = Quaternion.identity;
                return;
            }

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

            // Crisp Boxing Jab-Cross Curve (Chamber -> Explosive Extension -> Snap Retract)
            float punchWeight = 0f;
            float punchExtend = 0f;   // -0.45 chamber -> +1.0 full straight punch -> 0.0 retract
            float punchElbowDeg = 60f;
            if (_punchTimer > 0f)
            {
                float p = 1f - (_punchTimer / Mathf.Max(0.01f, _punchDuration));
                if (p < 0.20f)
                {
                    float k = p / 0.20f;
                    punchExtend = Mathf.Lerp(0f, -0.42f, Ease.OutCubic(k));
                    punchElbowDeg = Mathf.Lerp(45f, 102f, k);
                    punchWeight = Mathf.Lerp(0f, 0.85f, k);
                }
                else if (p < 0.50f)
                {
                    float k = (p - 0.20f) / 0.30f;
                    float e = Ease.OutCubic(k);
                    punchExtend = Mathf.Lerp(-0.42f, 1.0f, e);
                    punchElbowDeg = Mathf.Lerp(102f, 8f, e); // Straight crisp extension!
                    punchWeight = 1.0f;
                }
                else
                {
                    float k = (p - 0.50f) / 0.50f;
                    float e = Ease.OutCubic(k);
                    punchExtend = Mathf.Lerp(1.0f, 0f, e);
                    punchElbowDeg = Mathf.Lerp(8f, 68f, e);
                    punchWeight = 1f - e;
                }
            }

            float upperWeight = Mathf.Max(_carryBlend, Mathf.Max(pickupWeight, Mathf.Max(tossWeight, punchWeight)));
            if (upperWeight <= 0.001f)
            {
                bodyRoot.localPosition = _bodyBaseLocalPos;
                bodyRoot.localRotation = Quaternion.identity;
                return;
            }

            float spinePitchExtra = 0f;
            float torsoYawExtra = 0f;
            float lArmPitch = 0f, rArmPitch = 0f;
            float lArmYaw = 0f, rArmYaw = 0f;
            float lArmRoll = 62f, rArmRoll = -62f;
            float lElbowBend = 18f, rElbowBend = 18f;

            float lArmWeight = Mathf.Max(_carryBlend, Mathf.Max(pickupWeight, tossWeight));
            float rArmWeight = lArmWeight;

            if (_carryBlend > 0.001f)
            {
                float carryBob = Mathf.Sin(_gaitPhase * 2f) * 3.0f * _gaitBlend;
                lArmPitch = -58f + carryBob;
                rArmPitch = -58f + carryBob;
                lArmYaw = 22f * _carryBlend;
                rArmYaw = -22f * _carryBlend;
                lArmRoll = Mathf.Lerp(64f, 48f, _carryBlend);
                rArmRoll = -lArmRoll;
                lElbowBend = 64f;
                rElbowBend = 64f;
                spinePitchExtra += -4f * _carryBlend;
            }

            if (pickupWeight > 0.001f)
            {
                spinePitchExtra += 38f * pickupWeight;
                lArmPitch = Mathf.Lerp(lArmPitch, -92f, pickupWeight);
                rArmPitch = Mathf.Lerp(rArmPitch, -92f, pickupWeight);
                lElbowBend = Mathf.Lerp(lElbowBend, 22f, pickupWeight);
                rElbowBend = Mathf.Lerp(rElbowBend, 22f, pickupWeight);
            }

            if (tossWeight > 0.001f)
            {
                spinePitchExtra += 18f * tossHeave;
                lArmPitch = Mathf.Lerp(lArmPitch, -118f, tossWeight);
                rArmPitch = Mathf.Lerp(rArmPitch, -118f, tossWeight);
                lElbowBend = Mathf.Lerp(lElbowBend, 12f, tossWeight);
                rElbowBend = Mathf.Lerp(rElbowBend, 12f, tossWeight);
            }

            // Boxing jab-cross: striking arm drives straight forward, off-hand snaps into cheek guard!
            if (punchWeight > 0.001f)
            {
                float strikePitch = Mathf.Lerp(-24f, -92f, Mathf.Clamp01((punchExtend + 0.42f) / 1.42f));
                float guardPitch = -64f;
                float guardElbow = 108f;

                spinePitchExtra += Mathf.Max(0f, punchExtend) * 14f;
                if (_punchRightHand)
                {
                    torsoYawExtra = -36f * punchExtend;
                    rArmPitch = strikePitch;
                    rArmYaw = -12f * Mathf.Max(0f, punchExtend);
                    rArmRoll = Mathf.Lerp(-68f, -18f, Mathf.Clamp01(punchExtend));
                    rElbowBend = punchElbowDeg;
                    rArmWeight = Mathf.Max(rArmWeight, punchWeight);

                    lArmPitch = guardPitch;
                    lArmYaw = 26f;
                    lArmRoll = 42f;
                    lElbowBend = guardElbow;
                    lArmWeight = Mathf.Max(lArmWeight, punchWeight * 0.85f);
                }
                else
                {
                    torsoYawExtra = 36f * punchExtend;
                    lArmPitch = strikePitch;
                    lArmYaw = 12f * Mathf.Max(0f, punchExtend);
                    lArmRoll = Mathf.Lerp(68f, 18f, Mathf.Clamp01(punchExtend));
                    lElbowBend = punchElbowDeg;
                    lArmWeight = Mathf.Max(lArmWeight, punchWeight);

                    rArmPitch = guardPitch;
                    rArmYaw = -26f;
                    rArmRoll = -42f;
                    rElbowBend = guardElbow;
                    rArmWeight = Mathf.Max(rArmWeight, punchWeight * 0.85f);
                }
            }

            Vector3 charRight = bodyRoot.right;
            Vector3 charUp = bodyRoot.up;
            Vector3 charFwd = bodyRoot.forward;

            bodyRoot.localPosition = _bodyBaseLocalPos + new Vector3(0f, -0.10f * pickupWeight, 0f);
            bodyRoot.localRotation = Quaternion.Euler(0f, torsoYawExtra * 0.40f, 0f);

            if (Mathf.Abs(spinePitchExtra) > 0.1f || Mathf.Abs(torsoYawExtra) > 0.1f)
            {
                float spineBlend = Mathf.Max(pickupWeight, Mathf.Max(tossWeight, punchWeight * 0.85f));
                ApplyBoneDelta(spine, _spineRest, charRight, spinePitchExtra * 0.50f, charUp, torsoYawExtra * 0.45f, charFwd, 0f, spineBlend);
                ApplyBoneDelta(chest, _chestRest, charRight, spinePitchExtra * 0.50f, charUp, torsoYawExtra * 0.55f, charFwd, 0f, spineBlend);
            }

            if (lArmWeight > 0.001f)
            {
                ApplyBoneDelta(leftArm, _lArmRest, charRight, lArmPitch, charUp, lArmYaw, charFwd, lArmRoll, lArmWeight);
                ApplyBoneDelta(leftForearm, _lForearmRest, charRight, -lElbowBend, charUp, lArmYaw * 0.4f, charFwd, 0f, lArmWeight);
            }

            if (rArmWeight > 0.001f)
            {
                ApplyBoneDelta(rightArm, _rArmRest, charRight, rArmPitch, charUp, rArmYaw, charFwd, rArmRoll, rArmWeight);
                ApplyBoneDelta(rightForearm, _rForearmRest, charRight, -rElbowBend, charUp, rArmYaw * 0.4f, charFwd, 0f, rArmWeight);
            }
        }

        private void CrossFadeLocomotion(string stateName, float fadeDuration)
        {
            if (_currentAnimState == stateName || characterAnimator == null) return;
            int hash = Animator.StringToHash(stateName);
            if (!characterAnimator.HasState(0, hash)) return;
            _currentAnimState = stateName;
            characterAnimator.CrossFade(hash, fadeDuration);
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
