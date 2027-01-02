using Incremental.Core;
using Incremental.Progression;
using Incremental.Tuning;
using UnityEngine;

namespace Incremental.Player
{
    /// <summary>
    /// Stylized Humanoid Character Animation Controller for Stylized Warrior 02 (and free fallback hero):
    /// - Continuous looping Idle / Walk / Run / Sprint / Jump via verified isLooping=True Humanoid clips.
    /// - Distinct 3-hit native Weapon & Tool Swinging (WeaponSwing1 / WeaponSwing2 / WeaponSwing3) when armed.
    /// - Skeleton-agnostic Unity Humanoid Hand IK (via HeroHandIKRelay.OnAnimatorIK) for:
    ///   * Carrying resources physically in both hands snugly against the chest (zero floating, zero crossed arms!).
    ///   * Crisp alternating Left Jab / Right Cross bare-handed boxing punches with raised guard hand & torso snap.
    ///   * Smooth stoop-pickup and heave-toss upper-body motions.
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

        [Header("Carry Anchor Reference")]
        public Transform handsCarryAnchor;

        [Header("Modular Equipment Visuals")]
        public HeroEquipmentVisuals equipmentVisuals;

        [Header("Motion Tuning")]
        [SerializeField] private float stepFreq = 2.6f;

        private Vector3 _bodyBaseLocalPos;
        private bool _restCaptured;

        private static readonly int HashIdle         = Animator.StringToHash("Idle");
        private static readonly int HashWalk         = Animator.StringToHash("Walk");
        private static readonly int HashRun          = Animator.StringToHash("Run");
        private static readonly int HashSprint       = Animator.StringToHash("Sprint");
        private static readonly int HashJump         = Animator.StringToHash("Jump");
        private static readonly int HashWeaponSwing1 = Animator.StringToHash("WeaponSwing1");
        private static readonly int HashWeaponSwing2 = Animator.StringToHash("WeaponSwing2");
        private static readonly int HashWeaponSwing3 = Animator.StringToHash("WeaponSwing3");

        private float _gaitPhase;
        private float _gaitBlend;
        private float _carryBlend;
        private bool _isCarrying;
        private int _currentAnimHash;
        private bool _checkedHasSwing3;
        private bool _hasSwing3;

        // Bare-handed jab-cross punch state
        private float _punchTimer;
        private float _punchDuration = 0.28f;
        private bool _punchRightHand = true;

        // Real Humanoid weapon-swing clip state (cycles 3-hit combo when WeaponSwing3 exists!)
        private float _weaponAnimTimer;
        private int _weaponSwingComboIndex;

        private float _pickupTimer;
        private const float PickupDuration = 0.34f;

        private float _tossTimer;
        private const float TossDuration = 0.32f;

        private float _squashTimer;
        private string _studioForcedAnim = "Live";
        private float _studioLoopTimer;

        // Cached per-frame IK blend values computed once in Update/LateUpdate and consumed in OnAnimatorIK
        private float _ikCarryWeight;
        private float _ikPickupWeight;
        private float _ikTossWeight;
        private float _ikTossHeave;
        private float _ikPunchWeight;
        private float _ikPunchExtend;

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
            if (handsCarryAnchor == null)
            {
                var carryInv = GetComponent<PlayerCarryInventory>();
                if (carryInv != null) handsCarryAnchor = carryInv.handsCarryAnchor;
            }

            if (characterAnimator != null)
            {
                characterAnimator.applyRootMotion = false;
                characterAnimator.speed = 1f;
                var relay = characterAnimator.GetComponent<HeroHandIKRelay>();
                if (relay == null) relay = characterAnimator.gameObject.AddComponent<HeroHandIKRelay>();
                relay.owner = this;
                CrossFadeLocomotion(HashIdle, 0.05f);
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
        }

        public void SetCarryingState(bool carrying) => _isCarrying = carrying;
        public void TriggerPickupAnim() => _pickupTimer = PickupDuration;
        public void TriggerTossAnim() => _tossTimer = TossDuration;
        public void TriggerLandSquash() => _squashTimer = Mathf.Max(0.02f, ModelAnimTuningManager.Current.heroAnim.landSquashDuration);

        public void SetStudioForcedAnim(string animName)
        {
            _studioForcedAnim = string.IsNullOrEmpty(animName) ? "Live" : animName;
            _studioLoopTimer = 0f;
            if (_studioForcedAnim == "Live")
            {
                _currentAnimHash = 0;
                if (characterAnimator != null) characterAnimator.speed = 1f;
            }
        }

        public void TriggerSwing(float cooldown, string gearId)
        {
            var ha = ModelAnimTuningManager.Current.heroAnim;
            ApplyEquippedVisual(gearId);
            bool holdingWeapon = !string.IsNullOrEmpty(gearId);

            if (holdingWeapon && characterAnimator != null && characterAnimator.isActiveAndEnabled &&
                characterAnimator.runtimeAnimatorController != null)
            {
                _punchTimer = 0f;
                if (!_checkedHasSwing3)
                {
                    _checkedHasSwing3 = true;
                    _hasSwing3 = characterAnimator.HasState(0, HashWeaponSwing3);
                }
                int swingCount = _hasSwing3 ? 3 : 2;
                _weaponSwingComboIndex = (_weaponSwingComboIndex + 1) % swingCount;
                int hash = _weaponSwingComboIndex == 0 ? HashWeaponSwing1
                         : (_weaponSwingComboIndex == 1 ? HashWeaponSwing2 : HashWeaponSwing3);
                if (characterAnimator.HasState(0, hash))
                {
                    float baseClipLen = _weaponSwingComboIndex == 2 ? 0.87f : 0.83f;
                    float targetDur = Mathf.Clamp(cooldown * 0.92f, Mathf.Max(0.08f, ha.weaponSwingMinDur), Mathf.Max(ha.weaponSwingMinDur + 0.02f, ha.weaponSwingMaxDur));
                    float spdMult = Mathf.Clamp(ha.weaponSwingSpeedMult * ha.globalAnimSpeed, 0.1f, 5.0f);
                    characterAnimator.speed = Mathf.Clamp((baseClipLen / targetDur) * spdMult, 0.1f, 5.0f);
                    characterAnimator.CrossFade(hash, 0.05f, 0, 0f);
                    _currentAnimHash = hash;
                    _weaponAnimTimer = targetDur / Mathf.Max(0.1f, spdMult);
                    return;
                }
            }

            // Unarmed boxing jab-cross punch (alternating left/right!)
            _weaponAnimTimer = 0f;
            _punchDuration = Mathf.Clamp(cooldown * 0.88f, 0.20f, 0.36f) * Mathf.Clamp(ha.punchDurationScale, 0.2f, 3.0f);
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
            var ha = ModelAnimTuningManager.Current.heroAnim;
            float liveStepFreq = Mathf.Max(0.2f, ha.stepFreq);
            float locoSpd = Mathf.Clamp(ha.locomotionSpeedMult * ha.globalAnimSpeed, 0.05f, 5.0f);

            // Studio Showcase Mode forced animation preview loop!
            if (_studioForcedAnim != "Live")
            {
                ApplyStudioForcedAnimation(dt, ha, locoSpd, ref normalizedSpeed, ref isGrounded);
            }

            float targetBlend = isGrounded ? Mathf.Clamp01(normalizedSpeed) : 0.15f;
            _gaitBlend = Mathf.MoveTowards(_gaitBlend, targetBlend, dt * 6.0f);
            bool effectiveCarrying = _isCarrying || _studioForcedAnim == "CarryIdle" || _studioForcedAnim == "CarryWalk";
            _carryBlend = Mathf.MoveTowards(_carryBlend, effectiveCarrying ? 1f : 0f, dt * 8.5f);

            if (_gaitBlend > 0.01f)
                _gaitPhase += dt * liveStepFreq * Mathf.PI * 2f * Mathf.Lerp(0.55f, 1.15f, normalizedSpeed);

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
                    if (characterAnimator != null) characterAnimator.speed = locoSpd;
                    _currentAnimHash = 0;
                    // If player was carrying the Frontier Torch and auto-swapped to an Axe/Pickaxe for a chop/mine swing,
                    // smoothly bring the Torch right back up in hand so night illumination resumes immediately!
                    var st = GameState.Instance;
                    if (st != null && st.EquippedGearId == GearCatalog.FrontierTorch)
                        ApplyEquippedVisual(GearCatalog.FrontierTorch);
                }
            }

            // Drive continuous looping Humanoid locomotion (Idle / Walk / Run / Sprint / Jump)
            if (!playingWeaponAnim && characterAnimator != null && characterAnimator.isActiveAndEnabled &&
                characterAnimator.runtimeAnimatorController != null)
            {
                characterAnimator.speed = locoSpd;
                if (!isGrounded)
                    CrossFadeLocomotion(HashJump, 0.08f);
                else if (normalizedSpeed > 1.08f)
                    CrossFadeLocomotion(HashSprint, 0.12f);
                else if (normalizedSpeed > 0.55f)
                    CrossFadeLocomotion(HashRun, 0.12f);
                else if (normalizedSpeed > 0.06f)
                    CrossFadeLocomotion(HashWalk, 0.12f);
                else
                    CrossFadeLocomotion(HashIdle, 0.15f);
            }

            // Precompute clean IK weights for OnAnimatorIK
            ComputeOverlayWeights();

            // Subtle whole-body punch torso twist + pickup crouch + land squash
            if (bodyRoot != null)
            {
                if (_squashTimer > 0f)
                {
                    _squashTimer = Mathf.Max(0f, _squashTimer - dt);
                    float sqDur = Mathf.Max(0.02f, ha.landSquashDuration);
                    float k = Mathf.Clamp01(_squashTimer / sqDur);
                    bodyRoot.localScale = new Vector3(1f + ha.landSquashWidth * k, 1f - ha.landSquashHeight * k, 1f + ha.landSquashWidth * k);
                }
                else
                {
                    bodyRoot.localScale = Vector3.Lerp(bodyRoot.localScale, Vector3.one, dt * 16f);
                }

                if (_weaponAnimTimer > 0f)
                {
                    bodyRoot.localPosition = _bodyBaseLocalPos;
                    bodyRoot.localRotation = Quaternion.identity;
                }
                else
                {
                    float torsoYaw = 0f;
                    if (_ikPunchWeight > 0.01f)
                    {
                        float sign = _punchRightHand ? -1f : 1f;
                        torsoYaw = sign * _ikPunchExtend * ha.punchTorsoYawDeg * _ikPunchWeight;
                    }
                    float crouchY = ha.pickupCrouchY * _ikPickupWeight;
                    float pitchFwd = ha.pickupPitchDeg * _ikPickupWeight + Mathf.Max(0f, _ikPunchExtend) * ha.punchForwardPitchDeg * _ikPunchWeight;
                    bodyRoot.localPosition = _bodyBaseLocalPos + new Vector3(0f, crouchY, 0f);
                    bodyRoot.localRotation = Quaternion.Euler(pitchFwd, torsoYaw, 0f);
                }
            }
        }

        private void ApplyStudioForcedAnimation(float dt, HeroAnimTuning ha, float locoSpd, ref float normalizedSpeed, ref bool isGrounded)
        {
            isGrounded = true;
            normalizedSpeed = 0f;
            _studioLoopTimer -= dt;

            switch (_studioForcedAnim)
            {
                case "Idle":
                case "CarryIdle":
                    normalizedSpeed = 0f;
                    break;
                case "Walk":
                case "CarryWalk":
                    normalizedSpeed = 0.35f;
                    break;
                case "Run":
                    normalizedSpeed = 0.85f;
                    break;
                case "Sprint":
                    normalizedSpeed = 1.25f;
                    break;
                case "Jump":
                    isGrounded = false;
                    break;
                case "PunchLoop":
                    if (_punchTimer <= 0.01f && _studioLoopTimer <= 0f)
                    {
                        _weaponAnimTimer = 0f;
                        _punchDuration = 0.30f * Mathf.Clamp(ha.punchDurationScale, 0.2f, 3.0f);
                        _punchTimer = _punchDuration;
                        _punchRightHand = !_punchRightHand;
                        _studioLoopTimer = _punchDuration + 0.14f;
                    }
                    break;
                case "PickupLoop":
                    if (_pickupTimer <= 0.01f && _studioLoopTimer <= 0f)
                    {
                        _pickupTimer = PickupDuration;
                        _studioLoopTimer = PickupDuration + 0.35f;
                    }
                    break;
                case "TossLoop":
                    if (_tossTimer <= 0.01f && _studioLoopTimer <= 0f)
                    {
                        _tossTimer = TossDuration;
                        _studioLoopTimer = TossDuration + 0.35f;
                    }
                    break;
                case "WeaponSwing1":
                case "WeaponSwing2":
                case "WeaponSwing3":
                case "WeaponCombo":
                    if (_weaponAnimTimer <= 0.01f && _studioLoopTimer <= 0f && characterAnimator != null)
                    {
                        int hash = _studioForcedAnim == "WeaponSwing1" ? HashWeaponSwing1
                                 : (_studioForcedAnim == "WeaponSwing2" ? HashWeaponSwing2
                                 : (_studioForcedAnim == "WeaponSwing3" ? HashWeaponSwing3 : HashWeaponSwing1));
                        if (_studioForcedAnim == "WeaponCombo")
                        {
                            _weaponSwingComboIndex = (_weaponSwingComboIndex + 1) % 3;
                            hash = _weaponSwingComboIndex == 0 ? HashWeaponSwing1
                                 : (_weaponSwingComboIndex == 1 ? HashWeaponSwing2 : HashWeaponSwing3);
                        }
                        if (!characterAnimator.HasState(0, hash)) hash = HashWeaponSwing1;
                        float spdMult = Mathf.Clamp(ha.weaponSwingSpeedMult * ha.globalAnimSpeed, 0.1f, 5.0f);
                        float dur = 0.85f / Mathf.Max(0.1f, spdMult);
                        characterAnimator.speed = spdMult;
                        characterAnimator.CrossFade(hash, 0.06f, 0, 0f);
                        _currentAnimHash = hash;
                        _weaponAnimTimer = dur;
                        _studioLoopTimer = dur + 0.12f;
                    }
                    break;
            }
        }

        private void ComputeOverlayWeights()
        {
            _ikCarryWeight = _weaponAnimTimer > 0f ? 0f : _carryBlend;

            _ikPickupWeight = 0f;
            if (_pickupTimer > 0f && _weaponAnimTimer <= 0f)
            {
                float p = 1f - (_pickupTimer / PickupDuration);
                _ikPickupWeight = Mathf.Sin(p * Mathf.PI);
            }

            _ikTossWeight = 0f;
            _ikTossHeave = 0f;
            if (_tossTimer > 0f && _weaponAnimTimer <= 0f)
            {
                float p = 1f - (_tossTimer / TossDuration);
                _ikTossHeave = p < 0.25f
                    ? Mathf.Lerp(0f, -0.45f, p / 0.25f)
                    : Mathf.Lerp(-0.45f, 1.0f, Ease.OutCubic((p - 0.25f) / 0.45f)) * (1f - Mathf.Clamp01((p - 0.65f) / 0.35f));
                _ikTossWeight = Mathf.Clamp01(Mathf.Abs(_ikTossHeave) * 1.35f);
            }

            _ikPunchWeight = 0f;
            _ikPunchExtend = 0f;
            if (_punchTimer > 0f && _weaponAnimTimer <= 0f)
            {
                float p = 1f - (_punchTimer / Mathf.Max(0.01f, _punchDuration));
                if (p < 0.18f)
                {
                    float k = p / 0.18f;
                    _ikPunchExtend = Mathf.Lerp(0f, -0.45f, Ease.OutCubic(k));
                    _ikPunchWeight = Mathf.Lerp(0f, 0.90f, k);
                }
                else if (p < 0.48f)
                {
                    float k = (p - 0.18f) / 0.30f;
                    _ikPunchExtend = Mathf.Lerp(-0.45f, 1.0f, Ease.OutCubic(k));
                    _ikPunchWeight = 1.0f;
                }
                else
                {
                    float k = (p - 0.48f) / 0.52f;
                    float e = Ease.OutCubic(k);
                    _ikPunchExtend = Mathf.Lerp(1.0f, 0f, e);
                    _ikPunchWeight = 1f - e;
                }
            }
        }

        /// <summary>
        /// Skeleton-agnostic Unity Humanoid Hand IK driven cleanly in world space!
        /// Works identically on Stylized Warrior 02 and the free fallback hero with ZERO crossed arms!
        /// </summary>
        public void ApplyHumanoidHandIK(Animator anim)
        {
            if (anim == null || bodyRoot == null) return;

            // Never override native weapon swing animations!
            if (_weaponAnimTimer > 0f)
            {
                ClearHandIK(anim);
                return;
            }

            var ha = ModelAnimTuningManager.Current.heroAnim;

            // Priority 1: Crisp Single-Arm Alternating Punch!
            // ONLY the striking arm drives forward via IK; the off-arm stays relaxed at his side (weight 0)
            // while the torso twists into the punch — completely eliminating any double-arm lunge!
            if (_ikPunchWeight > 0.01f)
            {
                Transform frame = transform;
                float ext = Mathf.Clamp01((_ikPunchExtend + 0.45f) / 1.45f); // 0 = pulled back by rib, 1 = full straight punch

                Vector3 strikeLocal = Vector3.Lerp(
                    new Vector3(_punchRightHand ? ha.punchStartX : -ha.punchStartX, ha.punchStartY, ha.punchStartZ),
                    new Vector3(_punchRightHand ? ha.punchSpreadX : -ha.punchSpreadX, ha.punchHeightY, ha.punchReachZ),
                    ext);
                Vector3 strikeElbowLocal = Vector3.Lerp(
                    new Vector3(_punchRightHand ? (ha.punchElbowFlareX + 0.20f) : -(ha.punchElbowFlareX + 0.20f), ha.punchElbowHeightY - 0.24f, -0.28f),
                    new Vector3(_punchRightHand ? ha.punchElbowFlareX : -ha.punchElbowFlareX, ha.punchElbowHeightY, 0.34f),
                    ext);

                AvatarIKGoal strikeGoal = _punchRightHand ? AvatarIKGoal.RightHand : AvatarIKGoal.LeftHand;
                AvatarIKHint strikeHint = _punchRightHand ? AvatarIKHint.RightElbow : AvatarIKHint.LeftElbow;
                AvatarIKGoal offGoal    = _punchRightHand ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
                AvatarIKHint offHint    = _punchRightHand ? AvatarIKHint.LeftElbow : AvatarIKHint.RightElbow;

                anim.SetIKPositionWeight(strikeGoal, _ikPunchWeight);
                anim.SetIKPosition(strikeGoal, frame.TransformPoint(strikeLocal));
                anim.SetIKHintPositionWeight(strikeHint, _ikPunchWeight);
                anim.SetIKHintPosition(strikeHint, frame.TransformPoint(strikeElbowLocal));
                anim.SetIKRotationWeight(strikeGoal, 0f);

                // Leave the non-punching arm completely natural (zero forward IK!)
                anim.SetIKPositionWeight(offGoal, 0f);
                anim.SetIKHintPositionWeight(offHint, 0f);
                anim.SetIKRotationWeight(offGoal, 0f);
                return;
            }

            // Priority 2: Carry, Pickup, and Toss in BOTH HANDS!
            float carryOverlay = Mathf.Max(_ikCarryWeight, Mathf.Max(_ikPickupWeight, _ikTossWeight));
            if (carryOverlay > 0.01f)
            {
                Transform frame = bodyRoot;
                float walkBob = Mathf.Sin(_gaitPhase * 2f) * ha.carryWalkBobAmp * _gaitBlend;
                Vector3 userAnchorOff = frame.TransformVector(new Vector3(ha.carryAnchorOffsetX, ha.carryAnchorOffsetY, ha.carryAnchorOffsetZ));

                // Cradle carried log/stone/meat/boar snugly right against handsCarryAnchor!
                Vector3 anchorWorld = (handsCarryAnchor != null
                    ? handsCarryAnchor.position + Vector3.up * walkBob
                    : frame.TransformPoint(new Vector3(0f, 1.04f + walkBob, 0.42f))) + userAnchorOff;

                Vector3 lPos = anchorWorld - frame.right * ha.carryHandSpreadX + frame.up * ha.carryHandOffsetY;
                Vector3 rPos = anchorWorld + frame.right * ha.carryHandSpreadX + frame.up * ha.carryHandOffsetY;
                Vector3 lElbow = frame.TransformPoint(new Vector3(-0.44f, 0.96f, 0.04f));
                Vector3 rElbow = frame.TransformPoint(new Vector3( 0.44f, 0.96f, 0.04f));

                if (_ikPickupWeight > 0.01f)
                {
                    Vector3 lPick = frame.TransformPoint(new Vector3(-0.18f, 0.46f, 0.48f));
                    Vector3 rPick = frame.TransformPoint(new Vector3( 0.18f, 0.46f, 0.48f));
                    lPos = Vector3.Lerp(lPos, lPick, _ikPickupWeight);
                    rPos = Vector3.Lerp(rPos, rPick, _ikPickupWeight);
                }

                if (_ikTossWeight > 0.01f)
                {
                    float h = _ikTossHeave;
                    Vector3 lToss = frame.TransformPoint(new Vector3(-ha.carryHandSpreadX, 1.06f + h * ha.tossHeaveHeight, 0.44f + h * ha.tossHeaveForward));
                    Vector3 rToss = frame.TransformPoint(new Vector3( ha.carryHandSpreadX, 1.06f + h * ha.tossHeaveHeight, 0.44f + h * ha.tossHeaveForward));
                    lPos = Vector3.Lerp(lPos, lToss, _ikTossWeight);
                    rPos = Vector3.Lerp(rPos, rToss, _ikTossWeight);
                }

                anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, carryOverlay);
                anim.SetIKPosition(AvatarIKGoal.LeftHand, lPos);
                anim.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, carryOverlay);
                anim.SetIKHintPosition(AvatarIKHint.LeftElbow, lElbow);
                anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);

                anim.SetIKPositionWeight(AvatarIKGoal.RightHand, carryOverlay);
                anim.SetIKPosition(AvatarIKGoal.RightHand, rPos);
                anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, carryOverlay);
                anim.SetIKHintPosition(AvatarIKHint.RightElbow, rElbow);
                anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                return;
            }

            ClearHandIK(anim);
        }

        private static void ClearHandIK(Animator anim)
        {
            anim.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
            anim.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
            anim.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
            anim.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            anim.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
            anim.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
        }

        private void CrossFadeLocomotion(int stateHash, float fadeDuration)
        {
            if (_currentAnimHash == stateHash || characterAnimator == null) return;
            if (!characterAnimator.HasState(0, stateHash)) return;
            _currentAnimHash = stateHash;
            characterAnimator.CrossFade(stateHash, fadeDuration);
        }
    }
}
