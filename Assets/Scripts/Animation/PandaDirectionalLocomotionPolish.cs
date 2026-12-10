using System;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Animation
{
    [DefaultExecutionOrder(110)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaDirectionalLocomotionPolish : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int TurnRateHash = Animator.StringToHash("TurnRate");
        private static readonly int AimingHash = Animator.StringToHash("Aiming");
        private static readonly int ArmedHash = Animator.StringToHash("Armed");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");

        [SerializeField] private Transform motionRoot;
        [SerializeField, Range(0f, 75f)] private float maximumAimLowerBodyYaw = 62f;
        [SerializeField, Range(0f, 60f)] private float maximumArmedLowerBodyYaw = 46f;
        [SerializeField, Range(0f, 50f)] private float maximumUnarmedLowerBodyYaw = 32f;
        [SerializeField, Range(0f, 12f)] private float maximumLateralLean = 5.5f;
        [SerializeField, Range(0f, 12f)] private float maximumForwardLean = 4.5f;
        [SerializeField, Range(0f, 8f)] private float maximumTurnLean = 3f;
        [SerializeField, Range(0f, 8f)] private float maximumAccelerationLean = 3.5f;
        [SerializeField, Range(0f, 0.04f)] private float maximumPelvisBob = 0.014f;
        [SerializeField, Range(0f, 0.03f)] private float maximumPelvisShift = 0.009f;
        [SerializeField, Range(0f, 8f)] private float maximumLandingCompression = 5.5f;
        [SerializeField, Range(0f, 8f)] private float maximumClavicleResponse = 3.2f;
        [SerializeField, Range(0f, 18f)] private float maximumTurnInPlacePelvisYaw = 10f;
        [SerializeField, Range(0f, 0.04f)] private float maximumTurnInPlacePelvisShift = 0.012f;
        [SerializeField, Range(1f, 30f)] private float responseSpeed = 12f;

        private Animator animator;
        private CharacterTraversalController traversal;
        private Transform hips;
        private Transform waist;
        private Transform chest;
        private Transform leftClavicle;
        private Transform rightClavicle;
        private float lowerBodyYaw;
        private float lateralLean;
        private float forwardLean;
        private float smoothedAcceleration;
        private float previousSpeed;
        private float lastAirborneVerticalSpeed;
        private float landingImpulse;
        private float turnInPlaceBlend;
        private float turnInPlacePhase;
        private bool wasGrounded = true;
        private Vector3 appliedHipLocalOffset;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveRig();
        }

        private void OnEnable()
        {
            ResolveRig();
            lowerBodyYaw = 0f;
            lateralLean = 0f;
            forwardLean = 0f;
            smoothedAcceleration = 0f;
            previousSpeed = animator != null ? Mathf.Clamp01(animator.GetFloat(SpeedHash)) : 0f;
            lastAirborneVerticalSpeed = 0f;
            landingImpulse = 0f;
            turnInPlaceBlend = 0f;
            turnInPlacePhase = 0f;
            wasGrounded = true;
            appliedHipLocalOffset = Vector3.zero;
        }

        private void OnDisable()
        {
            ClearHipOffset();
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            ResolveRig();
        }

        private void Update()
        {
            ClearHipOffset();
        }

        private void LateUpdate()
        {
            if (!ResolveRig())
            {
                return;
            }

            traversal ??= GetComponentInParent<CharacterTraversalController>();
            if (traversal != null && traversal.IsTraversing)
            {
                return;
            }

            float speed = Mathf.Clamp01(animator.GetFloat(SpeedHash));
            float moveX = Mathf.Clamp(animator.GetFloat(MoveXHash), -1f, 1f);
            float moveY = Mathf.Clamp(animator.GetFloat(MoveYHash), -1f, 1f);
            Vector2 moveVector = new Vector2(moveX, moveY);
            Vector2 moveDirection = moveVector.sqrMagnitude > 0.0001f
                ? moveVector.normalized
                : Vector2.zero;
            float turnRate = Mathf.Clamp(animator.GetFloat(TurnRateHash), -1f, 1f);
            bool aiming = animator.GetBool(AimingHash);
            bool armed = animator.GetBool(ArmedHash);
            bool grounded = animator.GetBool(GroundedHash);
            float verticalSpeed = animator.GetFloat(VerticalSpeedHash);

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            float acceleration = Mathf.Clamp((speed - previousSpeed) / deltaTime / 4f, -1f, 1f);
            float accelerationBlend = 1f - Mathf.Exp(-8f * deltaTime);
            smoothedAcceleration = Mathf.Lerp(smoothedAcceleration, acceleration, accelerationBlend);
            previousSpeed = speed;

            if (!grounded)
            {
                lastAirborneVerticalSpeed = verticalSpeed;
            }
            else if (!wasGrounded)
            {
                landingImpulse = Mathf.InverseLerp(2.5f, 10f, Mathf.Abs(lastAirborneVerticalSpeed));
            }

            wasGrounded = grounded;
            landingImpulse = Mathf.MoveTowards(landingImpulse, 0f, deltaTime * 3.4f);

            float targetLowerBodyYaw = 0f;
            if (speed > 0.03f)
            {
                float directionalYaw = Mathf.Atan2(moveDirection.x, Mathf.Abs(moveDirection.y) + 0.2f) * Mathf.Rad2Deg;
                float yawLimit = aiming
                    ? maximumAimLowerBodyYaw
                    : armed
                        ? maximumArmedLowerBodyYaw
                        : maximumUnarmedLowerBodyYaw;
                targetLowerBodyYaw = Mathf.Clamp(directionalYaw, -yawLimit, yawLimit);
            }

            float upperBodyStability = aiming ? 0.68f : armed ? 0.82f : 1f;
            float targetLateralLean = (-moveDirection.x * maximumLateralLean + turnRate * maximumTurnLean)
                * speed
                * upperBodyStability;
            float runBlend = Mathf.SmoothStep(0f, 1f, speed);
            float directionalForward = Mathf.Abs(moveDirection.y) > 0.05f ? Mathf.Sign(moveDirection.y) : 1f;
            float targetForwardLean = maximumForwardLean * runBlend * directionalForward
                + maximumAccelerationLean * smoothedAcceleration
                + maximumLandingCompression * landingImpulse * 0.45f;
            if (!grounded)
            {
                targetForwardLean += Mathf.Clamp(-verticalSpeed / 8f, -1f, 1f) * 2.2f;
            }

            float blend = 1f - Mathf.Exp(-responseSpeed * deltaTime);
            lowerBodyYaw = Mathf.Lerp(lowerBodyYaw, targetLowerBodyYaw, blend);
            lateralLean = Mathf.Lerp(lateralLean, targetLateralLean, blend);
            forwardLean = Mathf.Lerp(forwardLean, targetForwardLean, blend);

            float turnIntent = Mathf.Sign(turnRate) * Mathf.InverseLerp(0.02f, 0.18f, Mathf.Abs(turnRate));
            float targetTurnInPlaceBlend = grounded
                ? Mathf.InverseLerp(0.16f, 0.02f, speed) * Mathf.Abs(turnIntent)
                : 0f;
            turnInPlaceBlend = Mathf.Lerp(turnInPlaceBlend, targetTurnInPlaceBlend, blend);
            if (turnInPlaceBlend > 0.001f)
            {
                turnInPlacePhase += turnIntent * deltaTime * 7f;
            }

            Vector3 upAxis = motionRoot.up;
            Vector3 forwardAxis = motionRoot.forward;
            Vector3 rightAxis = motionRoot.right;

            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            float gaitPhase = (stateInfo.normalizedTime % 1f) * Mathf.PI * 2f;
            float gaitWeight = grounded ? speed * (aiming ? 0.48f : armed ? 0.72f : 1f) : 0f;
            float gaitCounterYaw = Mathf.Sin(gaitPhase) * 1.8f * gaitWeight;
            float clavicleSwing = Mathf.Sin(gaitPhase) * maximumClavicleResponse * gaitWeight;
            float clavicleImpact = landingImpulse * maximumClavicleResponse * 0.7f;

            float pelvisBob = -Mathf.Abs(Mathf.Sin(gaitPhase)) * maximumPelvisBob * gaitWeight;
            float pelvisShift = Mathf.Sin(gaitPhase) * maximumPelvisShift * gaitWeight;
            float turnStepWave = Mathf.Sin(turnInPlacePhase);
            float turnPelvisShift = turnStepWave * maximumTurnInPlacePelvisShift * turnInPlaceBlend;
            float turnPelvisYaw = turnIntent * maximumTurnInPlacePelvisYaw * turnInPlaceBlend;
            pelvisBob -= landingImpulse * maximumPelvisBob * 1.6f;
            Vector3 worldHipOffset = upAxis * pelvisBob + rightAxis * (pelvisShift + turnPelvisShift);
            appliedHipLocalOffset = hips.parent != null
                ? hips.parent.InverseTransformVector(worldHipOffset)
                : worldHipOffset;
            hips.localPosition += appliedHipLocalOffset;

            hips.rotation = Quaternion.AngleAxis(lowerBodyYaw + gaitCounterYaw + turnPelvisYaw, upAxis) * hips.rotation;
            waist.rotation = Quaternion.AngleAxis(
                -lowerBodyYaw * 0.58f - gaitCounterYaw * 0.7f - turnPelvisYaw * 0.48f,
                upAxis) * waist.rotation;
            chest.rotation = Quaternion.AngleAxis(
                -lowerBodyYaw * 0.22f + gaitCounterYaw * 0.3f - turnPelvisYaw * 0.18f,
                upAxis) * chest.rotation;
            waist.rotation = Quaternion.AngleAxis(lateralLean, forwardAxis) * waist.rotation;
            waist.rotation = Quaternion.AngleAxis(forwardLean, rightAxis) * waist.rotation;
            chest.rotation = Quaternion.AngleAxis(-lateralLean * 0.34f, forwardAxis) * chest.rotation;
            chest.rotation = Quaternion.AngleAxis(-forwardLean * 0.24f - landingImpulse * maximumLandingCompression * 0.25f, rightAxis) * chest.rotation;

            leftClavicle.rotation = Quaternion.AngleAxis(clavicleSwing + clavicleImpact, forwardAxis) * leftClavicle.rotation;
            rightClavicle.rotation = Quaternion.AngleAxis(-clavicleSwing - clavicleImpact, forwardAxis) * rightClavicle.rotation;

        }

        private void ClearHipOffset()
        {
            if (hips != null && appliedHipLocalOffset.sqrMagnitude > 0f)
            {
                hips.localPosition -= appliedHipLocalOffset;
            }

            appliedHipLocalOffset = Vector3.zero;
        }

        private bool ResolveRig()
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (motionRoot == null)
            {
                motionRoot = transform.root;
            }

            hips ??= FindDescendant("Hip") ?? FindDescendant("Pelvis");
            waist ??= FindDescendant("Waist") ?? FindDescendant("Spine01");
            chest ??= FindDescendant("Spine02") ?? waist;
            leftClavicle ??= FindDescendant("L_Clavicle") ?? chest;
            rightClavicle ??= FindDescendant("R_Clavicle") ?? chest;
            return animator != null
                && motionRoot != null
                && hips != null
                && waist != null
                && chest != null
                && leftClavicle != null
                && rightClavicle != null;
        }

        private Transform FindDescendant(string targetName)
        {
            Transform[] transforms = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (string.Equals(transforms[i].name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return transforms[i];
                }
            }

            return null;
        }
    }
}
