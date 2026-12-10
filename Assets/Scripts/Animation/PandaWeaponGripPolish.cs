using System;
using System.Collections;
using System.Linq;
using NeonRoyale.Combat;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace NeonRoyale.Animation
{
    [DefaultExecutionOrder(85)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaWeaponGripPolish : MonoBehaviour
    {
        public const string RigObjectName = "Panda Weapon Grip Rig";

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AimingHash = Animator.StringToHash("Aiming");
        private static readonly int ArmedHash = Animator.StringToHash("Armed");
        private static readonly int CrouchedHash = Animator.StringToHash("Crouched");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int RollRecoveryHash = Animator.StringToHash("RollRecovery");
        private static readonly int TraversingHash = Animator.StringToHash("Traversing");

        [SerializeField] private Transform motionRoot;

        [Header("Weapon grip anchors")]
        [SerializeField] private Vector3 rightGripLocalPosition = new Vector3(0.12f, -0.07f, -0.11f);
        [SerializeField] private Vector3 leftSupportLocalPosition = new Vector3(-0.18f, 0.02f, -0.02f);
        [SerializeField] private Vector3 rightGripLocalEuler = new Vector3(4f, 2f, -8f);
        [SerializeField] private Vector3 leftSupportLocalEuler = new Vector3(2f, -5f, 7f);

        [Header("Pose weights")]
        [SerializeField, Range(0f, 1f)] private float hipFireWeight = 0.96f;
        [SerializeField, Range(0f, 1f)] private float aimingWeight = 0.98f;
        [SerializeField, Range(0f, 1f)] private float sprintWeight = 0.86f;
        [SerializeField, Range(0f, 1f)] private float crouchedWeight = 0.84f;
        [SerializeField, Range(0f, 1f)] private float crouchedAimingWeight = 0.9f;
        [SerializeField, Range(0f, 1f)] private float airborneWeight = 0.68f;
        [SerializeField, Range(0f, 1f)] private float airborneAimingWeight = 0.74f;
        [SerializeField, Range(0f, 1f)] private float leftHandSupportWeight = 0.98f;
        [SerializeField, Range(0f, 1f)] private float wristRotationWeight = 0.3f;
        [SerializeField, Range(1f, 30f)] private float poseResponseSpeed = 13f;

        [Header("Elbow clearance")]
        [SerializeField, Range(0.1f, 0.65f)] private float elbowOutwardRatio = 0.28f;
        [SerializeField, Range(-0.2f, 0.3f)] private float elbowForwardRatio = 0.04f;
        [SerializeField, Range(-0.2f, 0.2f)] private float elbowVerticalRatio = 0.02f;
        [SerializeField, Range(0.75f, 1f)] private float maximumReachRatio = 0.94f;
        [SerializeField, Range(0.75f, 1f)] private float crouchedReachRatio = 0.88f;
        [SerializeField, Range(0.75f, 1f)] private float airborneReachRatio = 0.86f;

        [Header("Tactical roll grip")]
        [SerializeField, Range(0.2f, 0.85f)] private float rollGripWeight = 0.58f;
        [SerializeField, Range(0.2f, 0.9f)] private float rollSupportWeight = 0.68f;
        [SerializeField, Range(0.7f, 1f)] private float rollReachRatio = 0.82f;

        [Header("Traversal grip")]
        [SerializeField, Range(0.05f, 0.55f)] private float traversalGripWeight = 0.2f;
        [SerializeField, Range(0.05f, 0.65f)] private float traversalSupportWeight = 0.24f;
        [SerializeField, Range(0.65f, 1f)] private float traversalReachRatio = 0.76f;

        [Header("Panda body clearance")]
        [SerializeField, Range(0.05f, 0.25f)] private float minimumElbowClearance = 0.12f;
        [SerializeField, Range(0f, 0.25f)] private float crouchedClearanceBonus = 0.035f;
        [SerializeField, Range(0f, 0.25f)] private float airborneClearanceBonus = 0.02f;

        private Animator animator;
        private RigBuilder rigBuilder;
        private Rig weaponRig;
        private ArmChain leftArm;
        private ArmChain rightArm;
        private Transform weaponRoot;
        private Transform riggedWeaponRoot;
        private Transform rightGripAnchor;
        private Transform leftSupportAnchor;
        private Transform chest;
        private CharacterBodyPhysics bodyPhysics;
        private CharacterTraversalController traversal;
        private PandaTraversalContactPolish traversalContact;
        private bool rigReady;
        private bool hasRollRecoveryParameter;
        private bool hasTraversingParameter;
        private bool actionWeaponParented;
        private Transform weaponParentBeforeAction;
        private int weaponSiblingBeforeAction;
        private Coroutine rigRebuildRoutine;

        public bool IsRollGripActive { get; private set; }
        public bool HasObservedRollGrip { get; private set; }
        public float PeakRollGripWeight { get; private set; }
        public bool IsTraversalGripActive { get; private set; }
        public bool HasObservedTraversalGrip { get; private set; }
        public float PeakTraversalGripWeight { get; private set; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveSkeleton();
            CacheAnimatorParameters();
        }

        private void OnEnable()
        {
            ResolveSkeleton();
            CacheAnimatorParameters();
            IsRollGripActive = false;
            HasObservedRollGrip = false;
            PeakRollGripWeight = 0f;
            IsTraversalGripActive = false;
            HasObservedTraversalGrip = false;
            PeakTraversalGripWeight = 0f;
            if (Application.isPlaying && EnsureRigHierarchy())
            {
                RequestRigRebuild();
            }
        }

        private void OnDisable()
        {
            RestoreWeaponParentAfterAction();
            IsRollGripActive = false;
            IsTraversalGripActive = false;
            rigRebuildRoutine = null;
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            ResolveSkeleton();
            CacheAnimatorParameters();
            EnsureRigHierarchy();
            if (Application.isPlaying)
            {
                RequestRigRebuild();
            }
        }

        private void Update()
        {
            if (!rigReady && !EnsureRigHierarchy())
            {
                return;
            }

            bool armed = animator.GetBool(ArmedHash);
            bool aiming = animator.GetBool(AimingHash);
            bool crouched = animator.GetBool(CrouchedHash);
            bool grounded = animator.GetBool(GroundedHash);
            bool rolling = hasRollRecoveryParameter && animator.GetBool(RollRecoveryHash);
            bool traversing = hasTraversingParameter && animator.GetBool(TraversingHash);
            traversalContact ??= GetComponent<PandaTraversalContactPolish>();
            bool traversalBlocksGrip = traversalContact != null
                && traversalContact.BlocksWeaponGrip;
            float speed = Mathf.Clamp01(animator.GetFloat(SpeedHash));
            bool hasWeapon = armed && ResolveWeaponAnchors();
            bool authoredBodyAction = rolling || traversing || traversalBlocksGrip;
            if (authoredBodyAction && hasWeapon)
            {
                ParentWeaponToChestForAction();
            }
            else
            {
                RestoreWeaponParentAfterAction();
            }

            float targetWeight = hasWeapon ? ResolvePoseWeight(speed, aiming, crouched, grounded) : 0f;
            if (traversalBlocksGrip)
            {
                targetWeight = 0f;
            }
            else if (traversing)
            {
                targetWeight = Mathf.Min(targetWeight, traversalGripWeight);
            }
            else if (rolling)
            {
                targetWeight = Mathf.Min(targetWeight, rollGripWeight);
            }
            float inertia = bodyPhysics != null
                ? Mathf.Max(bodyPhysics.AnimationInertiaMultiplier, bodyPhysics.UpperLimbInertiaMultiplier)
                : 1f;
            float blend = 1f - Mathf.Exp(-(poseResponseSpeed / Mathf.Max(0.8f, inertia)) * Time.deltaTime);
            weaponRig.weight = Mathf.Lerp(weaponRig.weight, targetWeight, blend);
            IsRollGripActive = rolling && hasWeapon;
            IsTraversalGripActive = traversing && hasWeapon && !traversalBlocksGrip;
            HasObservedRollGrip |= IsRollGripActive;
            HasObservedTraversalGrip |= IsTraversalGripActive;
            if (IsRollGripActive)
            {
                PeakRollGripWeight = Mathf.Max(PeakRollGripWeight, weaponRig.weight);
            }
            if (IsTraversalGripActive)
            {
                PeakTraversalGripWeight = Mathf.Max(PeakTraversalGripWeight, weaponRig.weight);
            }

            if (!hasWeapon)
            {
                FollowAnimatedHands(blend);
                return;
            }

            float reachRatio = traversing
                ? traversalReachRatio
                : rolling
                ? rollReachRatio
                : !grounded
                ? airborneReachRatio
                : crouched
                    ? crouchedReachRatio
                    : maximumReachRatio;
            float clearanceBonus = !grounded
                ? airborneClearanceBonus
                : crouched
                    ? crouchedClearanceBonus
                    : 0f;
            float supportWeight = traversalBlocksGrip
                ? 0f
                : traversing
                ? traversalSupportWeight
                : rolling
                ? rollSupportWeight
                : leftHandSupportWeight * (!grounded ? 0.78f : crouched ? 0.9f : 1f);
            UpdateArmTarget(rightArm, rightGripAnchor, 1f, 1f, reachRatio, clearanceBonus, blend);
            UpdateArmTarget(leftArm, leftSupportAnchor, -1f, supportWeight, reachRatio, clearanceBonus, blend);
        }

        private float ResolvePoseWeight(float speed, bool aiming, bool crouched, bool grounded)
        {
            float movementWeight = speed <= 0.55f
                ? hipFireWeight
                : Mathf.Lerp(hipFireWeight, sprintWeight, Mathf.InverseLerp(0.55f, 1f, speed));
            if (aiming)
            {
                movementWeight = aimingWeight;
            }

            if (crouched && grounded)
            {
                movementWeight = Mathf.Min(
                    movementWeight,
                    aiming ? crouchedAimingWeight : crouchedWeight);
            }

            if (!grounded)
            {
                movementWeight = Mathf.Min(
                    movementWeight,
                    aiming ? airborneAimingWeight : airborneWeight);
            }

            return movementWeight;
        }

        private void UpdateArmTarget(
            ArmChain arm,
            Transform anchor,
            float sideSign,
            float constraintWeight,
            float reachRatio,
            float clearanceBonus,
            float blend)
        {
            if (arm == null || !arm.IsUsable || anchor == null)
            {
                rigReady = false;
                return;
            }

            Vector3 shoulder = arm.UpperArm.position;
            Vector3 shoulderToAnchor = anchor.position - shoulder;
            float maximumReach = arm.Length * reachRatio;
            Vector3 desiredHandPosition = shoulderToAnchor.sqrMagnitude > maximumReach * maximumReach
                ? shoulder + shoulderToAnchor.normalized * maximumReach
                : anchor.position;

            Vector3 sideAxis = motionRoot.right.normalized * sideSign;
            float bodyWidth = bodyPhysics != null ? bodyPhysics.ApproximateWidthMeters : 0.85f;
            float elbowClearance = Mathf.Max(
                arm.Length * elbowOutwardRatio,
                Mathf.Max(minimumElbowClearance, bodyWidth * 0.14f)) + clearanceBonus;
            Vector3 desiredHint = shoulder
                + (desiredHandPosition - shoulder) * 0.45f
                + sideAxis * elbowClearance
                + motionRoot.forward.normalized * arm.Length * elbowForwardRatio
                + motionRoot.up.normalized * arm.Length * elbowVerticalRatio;

            arm.Target.position = Vector3.Lerp(arm.Target.position, desiredHandPosition, blend);
            arm.Target.rotation = Quaternion.Slerp(arm.Target.rotation, anchor.rotation, blend);
            arm.Hint.position = Vector3.Lerp(arm.Hint.position, desiredHint, blend);
            arm.Constraint.weight = Mathf.Lerp(arm.Constraint.weight, constraintWeight, blend);
        }

        private void FollowAnimatedHands(float blend)
        {
            FollowAnimatedHand(leftArm, blend);
            FollowAnimatedHand(rightArm, blend);
        }

        private static void FollowAnimatedHand(ArmChain arm, float blend)
        {
            if (arm == null || !arm.IsUsable)
            {
                return;
            }

            arm.Target.position = Vector3.Lerp(arm.Target.position, arm.Hand.position, blend);
            arm.Target.rotation = Quaternion.Slerp(arm.Target.rotation, arm.Hand.rotation, blend);
            arm.Constraint.weight = Mathf.Lerp(arm.Constraint.weight, 0f, blend);
        }

        private bool ResolveWeaponAnchors()
        {
            if (weaponRoot == null)
            {
                weaponRoot = FindDescendant(motionRoot, WeaponVisualController.EquippedVisualName);
            }

            if (weaponRoot == null || !weaponRoot.gameObject.activeInHierarchy)
            {
                rightGripAnchor = null;
                leftSupportAnchor = null;
                return false;
            }

            rightGripAnchor ??= GetOrCreateChild(weaponRoot, "Panda Right Hand Grip Anchor");
            leftSupportAnchor ??= GetOrCreateChild(weaponRoot, "Panda Left Hand Support Anchor");
            rightGripAnchor.localPosition = rightGripLocalPosition;
            rightGripAnchor.localRotation = Quaternion.Euler(rightGripLocalEuler);
            leftSupportAnchor.localPosition = leftSupportLocalPosition;
            leftSupportAnchor.localRotation = Quaternion.Euler(leftSupportLocalEuler);
            if (Application.isPlaying && riggedWeaponRoot != weaponRoot)
            {
                riggedWeaponRoot = weaponRoot;
                RequestRigRebuild();
            }

            return true;
        }

        private void ParentWeaponToChestForAction()
        {
            if (actionWeaponParented || weaponRoot == null || chest == null)
            {
                return;
            }

            weaponParentBeforeAction = weaponRoot.parent;
            weaponSiblingBeforeAction = weaponRoot.GetSiblingIndex();
            weaponRoot.SetParent(chest, true);
            actionWeaponParented = true;
        }

        private void RestoreWeaponParentAfterAction()
        {
            if (!actionWeaponParented)
            {
                return;
            }

            if (weaponRoot != null)
            {
                Transform targetParent = weaponParentBeforeAction != null
                    ? weaponParentBeforeAction
                    : motionRoot;
                weaponRoot.SetParent(targetParent, true);
                if (targetParent != null && targetParent.childCount > 0)
                {
                    weaponRoot.SetSiblingIndex(
                        Mathf.Clamp(weaponSiblingBeforeAction, 0, targetParent.childCount - 1));
                }
            }

            actionWeaponParented = false;
            weaponParentBeforeAction = null;
            weaponSiblingBeforeAction = 0;
        }

        private bool EnsureRigHierarchy()
        {
            if (!ResolveSkeleton())
            {
                return false;
            }

            if (weaponRig != null && leftArm?.IsUsable == true && rightArm?.IsUsable == true)
            {
                rigReady = true;
                return true;
            }

            Transform existingRig = transform.Find(RigObjectName);
            GameObject rigObject = existingRig != null ? existingRig.gameObject : new GameObject(RigObjectName);
            rigObject.transform.SetParent(transform, false);
            weaponRig = rigObject.GetComponent<Rig>() ?? rigObject.AddComponent<Rig>();
            weaponRig.weight = 0f;

            leftArm = BuildArmConstraint(rigObject.transform, leftArm, "Left Weapon");
            rightArm = BuildArmConstraint(rigObject.transform, rightArm, "Right Weapon");
            if (leftArm == null || rightArm == null)
            {
                return false;
            }

            rigBuilder = GetComponent<RigBuilder>() ?? gameObject.AddComponent<RigBuilder>();
            if (!rigBuilder.layers.Any(layer => layer.rig == weaponRig))
            {
                rigBuilder.layers.Add(new RigLayer(weaponRig));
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
            constraint.weight = 0f;

            arm.Target = target;
            arm.Hint = hint;
            arm.Constraint = constraint;
            return arm;
        }

        private bool ResolveSkeleton()
        {
            animator ??= GetComponent<Animator>();
            motionRoot ??= transform.root;
            bodyPhysics ??= motionRoot != null ? motionRoot.GetComponent<CharacterBodyPhysics>() : null;
            traversal ??= motionRoot != null
                ? motionRoot.GetComponent<CharacterTraversalController>()
                    ?? GetComponentInParent<CharacterTraversalController>()
                : GetComponentInParent<CharacterTraversalController>();
            traversalContact ??= GetComponent<PandaTraversalContactPolish>();
            chest ??= FindDescendant("Spine02") ?? FindDescendant("Chest_C");
            leftArm ??= ResolveArm("L_Upperarm", "L_Forearm", "L_Hand");
            rightArm ??= ResolveArm("R_Upperarm", "R_Forearm", "R_Hand");
            return animator != null
                && motionRoot != null
                && chest != null
                && leftArm != null
                && rightArm != null;
        }

        private void CacheAnimatorParameters()
        {
            hasRollRecoveryParameter = false;
            hasTraversingParameter = false;
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                AnimatorControllerParameter parameter = parameters[i];
                if (parameter.nameHash == RollRecoveryHash
                    && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    hasRollRecoveryParameter = true;
                }
                else if (parameter.nameHash == TraversingHash
                    && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    hasTraversingParameter = true;
                }
            }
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
            return FindDescendant(transform, targetName);
        }

        private static Transform FindDescendant(Transform root, string targetName)
        {
            if (root == null)
            {
                return null;
            }

            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (string.Equals(transforms[i].name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return transforms[i];
                }
            }

            return null;
        }

        private void RequestRigRebuild()
        {
            if (!isActiveAndEnabled || rigRebuildRoutine != null)
            {
                return;
            }

            rigRebuildRoutine = StartCoroutine(RebuildRigNextFrame());
        }

        private IEnumerator RebuildRigNextFrame()
        {
            yield return null;
            rigRebuildRoutine = null;
            if (!isActiveAndEnabled || rigBuilder == null)
            {
                yield break;
            }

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
                Length = Vector3.Distance(upperArm.position, forearm.position)
                    + Vector3.Distance(forearm.position, hand.position);
            }

            public Transform UpperArm { get; }
            public Transform Forearm { get; }
            public Transform Hand { get; }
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
