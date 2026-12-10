using System;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Animation
{
    [DefaultExecutionOrder(130)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaMovementTransitionPolish : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int CrouchedHash = Animator.StringToHash("Crouched");

        [SerializeField] private Transform motionRoot;
        [Header("Start and stop")]
        [SerializeField, Range(0f, 10f)] private float maximumForwardTransitionLean = 4.8f;
        [SerializeField, Range(0f, 10f)] private float maximumLateralTransitionLean = 5.4f;
        [SerializeField, Range(0f, 8f)] private float maximumPelvisCounterYaw = 3.2f;
        [SerializeField, Range(0f, 0.05f)] private float maximumHipCompression = 0.018f;
        [SerializeField, Range(0f, 8f)] private float armFollowThrough = 3.4f;
        [SerializeField, Range(0f, 1f)] private float crouchedAdditiveWeight = 0.28f;

        [Header("Timing")]
        [SerializeField, Range(1f, 15f)] private float accelerationReference = 6.5f;
        [SerializeField, Range(1f, 20f)] private float accelerationResponse = 9f;
        [SerializeField, Range(1f, 12f)] private float startRecoverySpeed = 5.6f;
        [SerializeField, Range(1f, 12f)] private float stopRecoverySpeed = 3.8f;
        [SerializeField, Range(1f, 12f)] private float directionRecoverySpeed = 4.6f;

        private Animator animator;
        private CharacterTraversalController traversal;
        private Transform hips;
        private Transform waist;
        private Transform chest;
        private Transform leftClavicle;
        private Transform rightClavicle;
        private Transform leftUpperArm;
        private Transform rightUpperArm;
        private Vector2 previousCommand;
        private Vector2 previousDirection;
        private Vector2 lastTravelDirection = Vector2.up;
        private Vector2 startDirection = Vector2.up;
        private Vector2 stopDirection = Vector2.up;
        private Vector2 directionReaction;
        private Vector2 smoothedAcceleration;
        private float previousSpeed;
        private float startImpulse;
        private float stopImpulse;
        private float directionImpulse;
        private Vector3 appliedHipLocalOffset;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveRig();
        }

        private void OnEnable()
        {
            ResolveRig();
            previousCommand = Vector2.zero;
            previousDirection = Vector2.zero;
            smoothedAcceleration = Vector2.zero;
            previousSpeed = animator != null ? Mathf.Clamp01(animator.GetFloat(SpeedHash)) : 0f;
            startImpulse = 0f;
            stopImpulse = 0f;
            directionImpulse = 0f;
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
            // Remove last frame's additive translation before the Animator evaluates its next pose.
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

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            float speed = Mathf.Clamp01(animator.GetFloat(SpeedHash));
            Vector2 command = new Vector2(
                Mathf.Clamp(animator.GetFloat(MoveXHash), -1f, 1f),
                Mathf.Clamp(animator.GetFloat(MoveYHash), -1f, 1f));
            Vector2 direction = command.sqrMagnitude > 0.0004f ? command.normalized : Vector2.zero;
            bool grounded = animator.GetBool(GroundedHash);
            bool crouchedPose = animator.GetBool(CrouchedHash)
                || animator.GetCurrentAnimatorStateInfo(0).IsTag("Crouch");

            if (grounded && previousSpeed <= 0.035f && speed > 0.045f)
            {
                startDirection = direction.sqrMagnitude > 0f ? direction : lastTravelDirection;
                startImpulse = 1f;
            }

            if (grounded && previousSpeed >= 0.12f && speed < 0.075f)
            {
                stopDirection = lastTravelDirection;
                stopImpulse = Mathf.Max(stopImpulse, Mathf.InverseLerp(0.12f, 0.65f, previousSpeed));
            }

            if (grounded && direction.sqrMagnitude > 0f && previousDirection.sqrMagnitude > 0f && speed > 0.1f)
            {
                float directionDot = Vector2.Dot(previousDirection, direction);
                float severity = Mathf.InverseLerp(0.82f, -0.25f, directionDot) * Mathf.InverseLerp(0.1f, 0.55f, speed);
                if (severity > 0.08f)
                {
                    directionReaction = Vector2.ClampMagnitude(direction - previousDirection, 1f);
                    directionImpulse = Mathf.Max(directionImpulse, severity);
                }
            }

            Vector2 rawAcceleration = (command - previousCommand) / deltaTime;
            Vector2 targetAcceleration = grounded
                ? Vector2.ClampMagnitude(rawAcceleration / accelerationReference, 1f)
                : Vector2.zero;
            float accelerationBlend = 1f - Mathf.Exp(-accelerationResponse * deltaTime);
            smoothedAcceleration = Vector2.Lerp(smoothedAcceleration, targetAcceleration, accelerationBlend);

            startImpulse = Mathf.MoveTowards(startImpulse, 0f, startRecoverySpeed * deltaTime);
            stopImpulse = Mathf.MoveTowards(stopImpulse, 0f, stopRecoverySpeed * deltaTime);
            directionImpulse = Mathf.MoveTowards(directionImpulse, 0f, directionRecoverySpeed * deltaTime);

            Vector2 transition = smoothedAcceleration * 0.42f
                + startDirection * startImpulse
                - stopDirection * stopImpulse
                + directionReaction * directionImpulse;
            transition = Vector2.ClampMagnitude(transition, 1f);
            float additivePoseWeight = crouchedPose ? crouchedAdditiveWeight : 1f;
            transition *= additivePoseWeight;
            float transitionEnergy = Mathf.Clamp01(
                transition.magnitude * 0.72f
                + startImpulse * 0.3f
                + stopImpulse * 0.35f
                + directionImpulse * 0.28f) * additivePoseWeight;

            Vector3 upAxis = motionRoot.up.normalized;
            Vector3 forwardAxis = motionRoot.forward.normalized;
            Vector3 rightAxis = motionRoot.right.normalized;
            float forwardLean = transition.y * maximumForwardTransitionLean;
            float lateralLean = -transition.x * maximumLateralTransitionLean;
            float pelvisYaw = -transition.x * maximumPelvisCounterYaw;

            Vector3 worldCompression = -upAxis * (maximumHipCompression * transitionEnergy);
            appliedHipLocalOffset = hips.parent != null
                ? hips.parent.InverseTransformVector(worldCompression)
                : worldCompression;
            hips.localPosition += appliedHipLocalOffset;

            hips.rotation = Quaternion.AngleAxis(forwardLean * 0.38f, rightAxis) * hips.rotation;
            hips.rotation = Quaternion.AngleAxis(lateralLean * 0.32f, forwardAxis) * hips.rotation;
            hips.rotation = Quaternion.AngleAxis(pelvisYaw, upAxis) * hips.rotation;
            waist.rotation = Quaternion.AngleAxis(forwardLean * 0.44f, rightAxis) * waist.rotation;
            waist.rotation = Quaternion.AngleAxis(lateralLean * 0.5f, forwardAxis) * waist.rotation;
            chest.rotation = Quaternion.AngleAxis(forwardLean * 0.34f, rightAxis) * chest.rotation;
            chest.rotation = Quaternion.AngleAxis(lateralLean * 0.62f, forwardAxis) * chest.rotation;
            chest.rotation = Quaternion.AngleAxis(-pelvisYaw * 0.46f, upAxis) * chest.rotation;

            float shoulderReaction = transition.x * armFollowThrough;
            leftClavicle.rotation = Quaternion.AngleAxis(shoulderReaction, forwardAxis) * leftClavicle.rotation;
            rightClavicle.rotation = Quaternion.AngleAxis(-shoulderReaction, forwardAxis) * rightClavicle.rotation;
            float armLag = -transition.y * armFollowThrough;
            leftUpperArm.rotation = Quaternion.AngleAxis(armLag + shoulderReaction * 0.35f, rightAxis) * leftUpperArm.rotation;
            rightUpperArm.rotation = Quaternion.AngleAxis(armLag - shoulderReaction * 0.35f, rightAxis) * rightUpperArm.rotation;

            previousCommand = command;
            previousSpeed = speed;
            if (direction.sqrMagnitude > 0f)
            {
                previousDirection = direction;
                lastTravelDirection = direction;
            }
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
            animator ??= GetComponent<Animator>();
            motionRoot ??= transform.root;
            hips ??= FindDescendant("Hip") ?? FindDescendant("Pelvis");
            waist ??= FindDescendant("Waist") ?? FindDescendant("Spine01");
            chest ??= FindDescendant("Spine02") ?? waist;
            leftClavicle ??= FindDescendant("L_Clavicle") ?? chest;
            rightClavicle ??= FindDescendant("R_Clavicle") ?? chest;
            leftUpperArm ??= FindDescendant("L_Upperarm");
            rightUpperArm ??= FindDescendant("R_Upperarm");
            return animator != null
                && motionRoot != null
                && hips != null
                && waist != null
                && chest != null
                && leftClavicle != null
                && rightClavicle != null
                && leftUpperArm != null
                && rightUpperArm != null;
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
