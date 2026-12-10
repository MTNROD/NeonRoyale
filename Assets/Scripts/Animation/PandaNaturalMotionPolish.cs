using System;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Animation
{
    [DefaultExecutionOrder(120)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaNaturalMotionPolish : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int TurnRateHash = Animator.StringToHash("TurnRate");
        private static readonly int AimingHash = Animator.StringToHash("Aiming");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");

        [SerializeField] private Transform motionRoot;

        [Header("Idle life")]
        [SerializeField, Range(0.08f, 0.5f)] private float breathingCyclesPerSecond = 0.19f;
        [SerializeField, Range(0f, 2f)] private float breathingChestAngle = 0.72f;
        [SerializeField, Range(0f, 0.02f)] private float breathingHipLift = 0.0045f;
        [SerializeField, Range(0f, 0.03f)] private float idleWeightShift = 0.007f;
        [SerializeField, Range(0f, 4f)] private float idleHeadYaw = 1.15f;
        [SerializeField, Range(0f, 2f)] private float idleHeadPitch = 0.42f;
        [SerializeField, Range(0f, 4f)] private float idleArmSway = 1.25f;
        [SerializeField, Range(0f, 4f)] private float idleWristSway = 0.7f;

        [Header("Locomotion follow through")]
        [SerializeField, Range(0f, 12f)] private float walkArmSwing = 3.2f;
        [SerializeField, Range(0f, 18f)] private float runArmSwing = 6.4f;
        [SerializeField, Range(0f, 8f)] private float walkElbowFollow = 1.8f;
        [SerializeField, Range(0f, 12f)] private float runElbowFollow = 3.8f;
        [SerializeField, Range(0f, 6f)] private float torsoCounterTwist = 1.55f;
        [SerializeField, Range(0f, 5f)] private float shoulderVerticalFollow = 1.25f;
        [SerializeField, Range(0f, 5f)] private float bellyClearanceAngle = 1.15f;
        [SerializeField, Range(1f, 20f)] private float responseSpeed = 8f;

        private Animator animator;
        private CharacterTraversalController traversal;
        private Transform hips;
        private Transform waist;
        private Transform chest;
        private Transform head;
        private Transform leftClavicle;
        private Transform rightClavicle;
        private Transform leftUpperArm;
        private Transform rightUpperArm;
        private Transform leftForearm;
        private Transform rightForearm;
        private Transform leftHand;
        private Transform rightHand;
        private float idleBlend;
        private Vector3 appliedHipLocalOffset;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveRig();
        }

        private void OnEnable()
        {
            ResolveRig();
            idleBlend = 0f;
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

        private void LateUpdate()
        {
            if (!ResolveRig())
            {
                return;
            }

            ClearHipOffset();
            traversal ??= GetComponentInParent<CharacterTraversalController>();
            if (traversal != null && traversal.IsTraversing)
            {
                return;
            }

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            float speed = Mathf.Clamp01(animator.GetFloat(SpeedHash));
            float moveY = Mathf.Clamp(animator.GetFloat(MoveYHash), -1f, 1f);
            float turnRate = Mathf.Clamp(animator.GetFloat(TurnRateHash), -1f, 1f);
            bool aiming = animator.GetBool(AimingHash);
            bool grounded = animator.GetBool(GroundedHash);
            float targetIdleBlend = grounded
                ? Mathf.InverseLerp(0.12f, 0.025f, speed)
                    * (1f - Mathf.InverseLerp(0.05f, 0.22f, Mathf.Abs(turnRate)))
                    * (aiming ? 0.2f : 1f)
                : 0f;
            float blend = 1f - Mathf.Exp(-responseSpeed * deltaTime);
            idleBlend = Mathf.Lerp(idleBlend, targetIdleBlend, blend);

            Vector3 upAxis = motionRoot.up.normalized;
            Vector3 forwardAxis = motionRoot.forward.normalized;
            Vector3 rightAxis = motionRoot.right.normalized;
            float time = Time.time;
            float breathPhase = time * breathingCyclesPerSecond * Mathf.PI * 2f;
            float breath = Mathf.Sin(breathPhase);
            float slowSway = Mathf.Sin(time * 0.47f + 0.65f);
            float headLook = Mathf.Sin(time * 0.31f + Mathf.Sin(time * 0.11f) * 0.8f);

            AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
            float gaitPhase = (stateInfo.normalizedTime % 1f) * Mathf.PI * 2f;
            float travelSign = moveY < -0.05f ? -1f : 1f;
            float stride = Mathf.Sin(gaitPhase) * travelSign;
            float delayedStride = Mathf.Sin(gaitPhase - 0.48f) * travelSign;
            float locomotionBlend = grounded ? Mathf.SmoothStep(0f, 1f, speed) * (aiming ? 0.42f : 1f) : 0f;
            float runBlend = Mathf.InverseLerp(0.5f, 1f, speed);
            float armSwing = Mathf.Lerp(walkArmSwing, runArmSwing, runBlend) * locomotionBlend;
            float elbowFollow = Mathf.Lerp(walkElbowFollow, runElbowFollow, runBlend) * locomotionBlend;

            ClearHipOffset();
            Vector3 idleWorldOffset = upAxis * (breath * breathingHipLift * idleBlend)
                + rightAxis * (slowSway * idleWeightShift * idleBlend);
            appliedHipLocalOffset = hips.parent != null
                ? hips.parent.InverseTransformVector(idleWorldOffset)
                : idleWorldOffset;
            hips.localPosition += appliedHipLocalOffset;

            float breathingAngle = breath * breathingChestAngle * idleBlend;
            float idleTorsoSway = slowSway * 0.48f * idleBlend;
            chest.rotation = Quaternion.AngleAxis(-breathingAngle, rightAxis) * chest.rotation;
            chest.rotation = Quaternion.AngleAxis(idleTorsoSway - stride * torsoCounterTwist * locomotionBlend, upAxis) * chest.rotation;
            waist.rotation = Quaternion.AngleAxis(-idleTorsoSway * 0.55f + stride * torsoCounterTwist * 0.42f * locomotionBlend, upAxis) * waist.rotation;

            float idleShoulderLift = breath * 0.38f * idleBlend;
            float shoulderFollow = delayedStride * shoulderVerticalFollow * locomotionBlend;
            leftClavicle.rotation = Quaternion.AngleAxis(idleShoulderLift + shoulderFollow, forwardAxis) * leftClavicle.rotation;
            rightClavicle.rotation = Quaternion.AngleAxis(-idleShoulderLift - shoulderFollow, forwardAxis) * rightClavicle.rotation;

            float idleArm = Mathf.Sin(time * 0.64f + 0.4f) * idleArmSway * idleBlend;
            float clearance = bellyClearanceAngle * locomotionBlend;
            leftUpperArm.rotation = Quaternion.AngleAxis(stride * armSwing + idleArm, rightAxis) * leftUpperArm.rotation;
            rightUpperArm.rotation = Quaternion.AngleAxis(-stride * armSwing - idleArm, rightAxis) * rightUpperArm.rotation;
            leftUpperArm.rotation = Quaternion.AngleAxis(-clearance, forwardAxis) * leftUpperArm.rotation;
            rightUpperArm.rotation = Quaternion.AngleAxis(clearance, forwardAxis) * rightUpperArm.rotation;

            float idleForearm = Mathf.Sin(time * 0.53f + 1.2f) * idleArmSway * 0.42f * idleBlend;
            leftForearm.rotation = Quaternion.AngleAxis(-delayedStride * elbowFollow + idleForearm, rightAxis) * leftForearm.rotation;
            rightForearm.rotation = Quaternion.AngleAxis(delayedStride * elbowFollow - idleForearm, rightAxis) * rightForearm.rotation;

            float idleWrist = Mathf.Sin(time * 0.41f + 2.1f) * idleWristSway * idleBlend;
            float locomotionWrist = delayedStride * Mathf.Lerp(0.45f, 1.1f, runBlend) * locomotionBlend;
            leftHand.rotation = Quaternion.AngleAxis(idleWrist + locomotionWrist, forwardAxis) * leftHand.rotation;
            rightHand.rotation = Quaternion.AngleAxis(-idleWrist - locomotionWrist, forwardAxis) * rightHand.rotation;

            float controlledHeadYaw = headLook * idleHeadYaw * idleBlend;
            float controlledHeadPitch = (
                Mathf.Sin(time * 0.23f + 1.7f) * idleHeadPitch
                - breath * idleHeadPitch * 0.18f) * idleBlend;
            head.rotation = Quaternion.AngleAxis(controlledHeadYaw, upAxis) * head.rotation;
            head.rotation = Quaternion.AngleAxis(controlledHeadPitch, rightAxis) * head.rotation;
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
            head ??= FindDescendant("Head");
            leftClavicle ??= FindDescendant("L_Clavicle") ?? chest;
            rightClavicle ??= FindDescendant("R_Clavicle") ?? chest;
            leftUpperArm ??= FindDescendant("L_Upperarm");
            rightUpperArm ??= FindDescendant("R_Upperarm");
            leftForearm ??= FindDescendant("L_Forearm");
            rightForearm ??= FindDescendant("R_Forearm");
            leftHand ??= FindDescendant("L_Hand");
            rightHand ??= FindDescendant("R_Hand");
            return animator != null
                && motionRoot != null
                && hips != null
                && waist != null
                && chest != null
                && head != null
                && leftClavicle != null
                && rightClavicle != null
                && leftUpperArm != null
                && rightUpperArm != null
                && leftForearm != null
                && rightForearm != null
                && leftHand != null
                && rightHand != null;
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
