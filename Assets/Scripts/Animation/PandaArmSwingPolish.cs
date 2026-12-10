using System;
using System.Collections;
using System.Linq;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace NeonRoyale.Animation
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaArmSwingPolish : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AimingHash = Animator.StringToHash("Aiming");
        private static readonly int ArmedHash = Animator.StringToHash("Armed");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");

        [SerializeField] private Transform motionRoot;
        [Header("Bulky idle stance")]
        [SerializeField, Range(0f, 1f)] private float idleRigWeight = 0.78f;
        [SerializeField, Range(0f, 1f)] private float walkRigWeight = 0.96f;
        [SerializeField, Range(0f, 1f)] private float runRigWeight = 1f;
        [SerializeField, Range(0f, 0.5f)] private float aimingRigWeight = 0.12f;
        [SerializeField, Range(0f, 0.5f)] private float airborneRigWeight = 0.08f;

        [Header("Belly clearance")]
        [SerializeField, Range(0.05f, 0.45f)] private float walkSwingRatio = 0.16f;
        [SerializeField, Range(0.05f, 0.55f)] private float runSwingRatio = 0.24f;
        [SerializeField, Range(0.02f, 0.4f)] private float outwardReachRatio = 0.255f;
        [SerializeField, Range(0f, 0.2f)] private float dynamicOutwardRatio = 0.08f;
        [SerializeField, Range(0f, 0.2f)] private float bellyForwardClearanceRatio = 0.055f;
        [SerializeField, Range(0.5f, 1f)] private float armReachRatio = 0.82f;
        [SerializeField, Range(0.05f, 0.6f)] private float elbowOutwardRatio = 0.48f;
        [SerializeField, Range(0f, 0.4f)] private float minimumWristClearanceRatio = 0.24f;
        [SerializeField, Range(0f, 0.4f)] private float minimumElbowClearanceRatio = 0.16f;
        [SerializeField, Range(0f, 0.2f)] private float elbowRearwardRatio = 0.015f;

        [Header("Wrist motion")]
        [SerializeField, Range(0f, 1f)] private float wristRotationWeight = 0.22f;
        [SerializeField, Range(0f, 20f)] private float palmOutAngle = 7f;
        [SerializeField, Range(0f, 25f)] private float wristSwingAngle = 11f;
        [SerializeField, Range(1f, 30f)] private float targetResponseSpeed = 10f;

        private Animator animator;
        private CharacterTraversalController traversal;
        private Transform chest;
        private Transform leftFoot;
        private Transform rightFoot;
        private RigBuilder rigBuilder;
        private Rig armRig;
        private ArmChain leftArm;
        private ArmChain rightArm;
        private float smoothedStride;
        private bool rigReady;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveSkeleton();
        }

        private void OnEnable()
        {
            ResolveSkeleton();
            smoothedStride = 0f;
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            ResolveSkeleton();
            EnsureRigHierarchy();
            if (Application.isPlaying)
            {
                StartCoroutine(RebuildRigNextFrame());
            }
        }

        private void Update()
        {
            if (!rigReady && !EnsureRigHierarchy())
            {
                return;
            }

            traversal ??= GetComponentInParent<CharacterTraversalController>();
            if (traversal != null && traversal.IsTraversing)
            {
                float releaseBlend = 1f - Mathf.Exp(-targetResponseSpeed * Time.deltaTime);
                armRig.weight = Mathf.Lerp(armRig.weight, 0f, releaseBlend);
                return;
            }

            float speed = Mathf.Clamp01(animator.GetFloat(SpeedHash));
            bool aiming = HasParameter(AimingHash, AnimatorControllerParameterType.Bool) && animator.GetBool(AimingHash);
            bool armed = HasParameter(ArmedHash, AnimatorControllerParameterType.Bool) && animator.GetBool(ArmedHash);
            bool grounded = !HasParameter(GroundedHash, AnimatorControllerParameterType.Bool) || animator.GetBool(GroundedHash);
            float targetRigWeight = speed <= 0.5f
                ? Mathf.Lerp(idleRigWeight, walkRigWeight, speed * 2f)
                : Mathf.Lerp(walkRigWeight, runRigWeight, (speed - 0.5f) * 2f);
            if (aiming)
            {
                targetRigWeight = Mathf.Min(targetRigWeight, aimingRigWeight);
            }
            else if (armed)
            {
                targetRigWeight = Mathf.Min(targetRigWeight, 0.08f);
            }

            if (!grounded)
            {
                targetRigWeight = Mathf.Min(targetRigWeight, airborneRigWeight);
            }

            float blend = 1f - Mathf.Exp(-targetResponseSpeed * Time.deltaTime);
            armRig.weight = Mathf.Lerp(armRig.weight, targetRigWeight, blend);

            Vector3 bodyRight = motionRoot.right.normalized;
            Vector3 bodyUp = motionRoot.up.normalized;
            Vector3 bodyForward = motionRoot.forward.normalized;
            float rawStride = ResolveStrideSignal(bodyForward);
            smoothedStride = Mathf.Lerp(smoothedStride, rawStride, blend);
            float swingRatio = speed <= 0.5f
                ? Mathf.Lerp(walkSwingRatio * 0.65f, walkSwingRatio, speed * 2f)
                : Mathf.Lerp(walkSwingRatio, runSwingRatio, (speed - 0.5f) * 2f);

            UpdateArmTarget(leftArm, -1f, smoothedStride, swingRatio, bodyRight, bodyUp, bodyForward, blend);
            UpdateArmTarget(rightArm, 1f, -smoothedStride, swingRatio, bodyRight, bodyUp, bodyForward, blend);
        }

        private void UpdateArmTarget(
            ArmChain arm,
            float sideSign,
            float stride,
            float swingRatio,
            Vector3 bodyRight,
            Vector3 bodyUp,
            Vector3 bodyForward,
            float blend)
        {
            if (arm == null || !arm.IsUsable)
            {
                rigReady = false;
                return;
            }

            Vector3 sideAxis = bodyRight * sideSign;
            float lateralReach = arm.Length * (outwardReachRatio + Mathf.Abs(stride) * dynamicOutwardRatio);
            float forwardReach = stride * arm.Length * swingRatio;
            float bellyClearance = arm.Length * bellyForwardClearanceRatio;
            float verticalReach = Mathf.Sqrt(Mathf.Max(
                arm.Length * arm.Length * armReachRatio * armReachRatio
                - lateralReach * lateralReach
                - forwardReach * forwardReach,
                arm.Length * arm.Length * 0.25f));

            Vector3 desiredTarget = arm.UpperArm.position
                + sideAxis * lateralReach
                + bodyForward * (forwardReach + bellyClearance)
                - bodyUp * verticalReach;
            float shoulderLateral = Mathf.Abs(Vector3.Dot(arm.UpperArm.position - chest.position, bodyRight));
            desiredTarget = EnforceLateralClearance(
                desiredTarget,
                chest.position,
                sideAxis,
                shoulderLateral + arm.Length * minimumWristClearanceRatio);
            Vector3 shoulderToTarget = desiredTarget - arm.UpperArm.position;
            Vector3 desiredHint = arm.UpperArm.position
                + shoulderToTarget * 0.46f
                + sideAxis * arm.Length * elbowOutwardRatio
                - bodyForward * arm.Length * elbowRearwardRatio;
            desiredHint = EnforceLateralClearance(
                desiredHint,
                chest.position,
                sideAxis,
                shoulderLateral + arm.Length * minimumElbowClearanceRatio);

            arm.Target.position = Vector3.Lerp(arm.Target.position, desiredTarget, blend);
            arm.Hint.position = Vector3.Lerp(arm.Hint.position, desiredHint, blend);

            Quaternion animatedWristRotation = arm.Forearm.rotation * arm.RestHandLocalRotation;
            Quaternion desiredWristRotation = Quaternion.AngleAxis(sideSign * palmOutAngle, bodyForward)
                * Quaternion.AngleAxis(-stride * wristSwingAngle, bodyRight)
                * animatedWristRotation;
            arm.Target.rotation = Quaternion.Slerp(arm.Target.rotation, desiredWristRotation, blend);
        }

        private static Vector3 EnforceLateralClearance(
            Vector3 point,
            Vector3 bodyCenter,
            Vector3 sideAxis,
            float minimumClearance)
        {
            float currentClearance = Vector3.Dot(point - bodyCenter, sideAxis);
            return currentClearance >= minimumClearance
                ? point
                : point + sideAxis * (minimumClearance - currentClearance);
        }

        private float ResolveStrideSignal(Vector3 bodyForward)
        {
            float leftForward = Vector3.Dot(leftFoot.position - chest.position, bodyForward);
            float rightForward = Vector3.Dot(rightFoot.position - chest.position, bodyForward);
            float legReference = Mathf.Max(Vector3.Distance(chest.position, leftFoot.position) * 0.3f, 0.1f);
            return Mathf.Clamp((rightForward - leftForward) / legReference, -1f, 1f);
        }

        private bool EnsureRigHierarchy()
        {
            if (!ResolveSkeleton())
            {
                return false;
            }

            if (armRig != null && leftArm?.IsUsable == true && rightArm?.IsUsable == true)
            {
                rigReady = true;
                return true;
            }

            Transform existingRig = transform.Find("Panda Natural Arm Rig");
            GameObject rigObject = existingRig != null ? existingRig.gameObject : new GameObject("Panda Natural Arm Rig");
            rigObject.transform.SetParent(transform, false);
            armRig = rigObject.GetComponent<Rig>() ?? rigObject.AddComponent<Rig>();
            armRig.weight = 0f;

            leftArm = BuildArmConstraint(rigObject.transform, leftArm, "Left");
            rightArm = BuildArmConstraint(rigObject.transform, rightArm, "Right");
            if (leftArm == null || rightArm == null)
            {
                return false;
            }

            rigBuilder = GetComponent<RigBuilder>() ?? gameObject.AddComponent<RigBuilder>();
            if (!rigBuilder.layers.Any(layer => layer.rig == armRig))
            {
                rigBuilder.layers.Add(new RigLayer(armRig));
            }

            rigReady = true;
            return true;
        }

        private ArmChain BuildArmConstraint(Transform rigRoot, ArmChain arm, string label)
        {
            if (arm == null)
            {
                return null;
            }

            Transform target = GetOrCreateChild(rigRoot, label + " Hand Target");
            Transform hint = GetOrCreateChild(rigRoot, label + " Elbow Hint");
            Transform constraintTransform = GetOrCreateChild(rigRoot, label + " Arm IK");
            TwoBoneIKConstraint constraint = constraintTransform.GetComponent<TwoBoneIKConstraint>()
                ?? constraintTransform.gameObject.AddComponent<TwoBoneIKConstraint>();

            target.position = arm.Hand.position;
            target.rotation = arm.Hand.rotation;
            hint.position = arm.Forearm.position;

            TwoBoneIKConstraintData data = constraint.data;
            data.root = arm.UpperArm;
            data.mid = arm.Forearm;
            data.tip = arm.Hand;
            data.target = target;
            data.hint = hint;
            data.targetPositionWeight = 1f;
            data.targetRotationWeight = wristRotationWeight;
            data.hintWeight = 1f;
            data.maintainTargetPositionOffset = false;
            data.maintainTargetRotationOffset = false;
            constraint.data = data;
            constraint.weight = 1f;

            arm.Target = target;
            arm.Hint = hint;
            arm.Constraint = constraint;
            return arm;
        }

        private bool ResolveSkeleton()
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (motionRoot == null)
            {
                motionRoot = transform.root;
            }

            chest ??= FindDescendant("Spine02") ?? FindDescendant("Waist");
            leftFoot ??= FindDescendant("L_Foot");
            rightFoot ??= FindDescendant("R_Foot");
            leftArm ??= ResolveArm("L_Upperarm", "L_Forearm", "L_Hand");
            rightArm ??= ResolveArm("R_Upperarm", "R_Forearm", "R_Hand");
            return animator != null
                && motionRoot != null
                && chest != null
                && leftFoot != null
                && rightFoot != null
                && leftArm != null
                && rightArm != null;
        }

        private ArmChain ResolveArm(string upperArmName, string forearmName, string handName)
        {
            Transform upperArm = FindDescendant(upperArmName);
            Transform forearm = FindDescendant(forearmName);
            Transform hand = FindDescendant(handName);
            return upperArm != null && forearm != null && hand != null
                ? new ArmChain(upperArm, forearm, hand)
                : null;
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

        private bool HasParameter(int parameterHash, AnimatorControllerParameterType parameterType)
        {
            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash == parameterHash && parameters[i].type == parameterType)
                {
                    return true;
                }
            }

            return false;
        }

        private IEnumerator RebuildRigNextFrame()
        {
            yield return null;
            rigBuilder.Clear();
            rigBuilder.Build();
        }

        private static Transform GetOrCreateChild(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child != null)
            {
                return child;
            }

            GameObject childObject = new GameObject(childName);
            childObject.transform.SetParent(parent, false);
            return childObject.transform;
        }

        private sealed class ArmChain
        {
            public ArmChain(Transform upperArm, Transform forearm, Transform hand)
            {
                UpperArm = upperArm;
                Forearm = forearm;
                Hand = hand;
                RestHandLocalRotation = hand.localRotation;
                Length = Vector3.Distance(upperArm.position, forearm.position)
                    + Vector3.Distance(forearm.position, hand.position);
            }

            public Transform UpperArm { get; }
            public Transform Forearm { get; }
            public Transform Hand { get; }
            public Quaternion RestHandLocalRotation { get; }
            public float Length { get; }
            public Transform Target { get; set; }
            public Transform Hint { get; set; }
            public TwoBoneIKConstraint Constraint { get; set; }

            public bool IsUsable => UpperArm != null
                && Forearm != null
                && Hand != null
                && Target != null
                && Hint != null
                && Constraint != null;
        }
    }
}
