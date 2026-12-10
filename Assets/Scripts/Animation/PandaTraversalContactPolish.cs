using System;
using System.Collections;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace NeonRoyale.Animation
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaTraversalContactPolish : MonoBehaviour
    {
        public const string RigObjectName = "Panda Traversal Contact Rig";

        [SerializeField] private Transform motionRoot;

        [Header("Surface hand contact")]
        [SerializeField, Range(0f, 1f)] private float vaultHandWeight = 0.78f;
        [SerializeField, Range(0f, 1f)] private float mantleHandWeight = 0.9f;
        [SerializeField, Range(0.08f, 0.3f)] private float handSideSpacing = 0.17f;
        [SerializeField, Range(0f, 0.16f)] private float handForwardInset = 0.045f;
        [SerializeField, Range(0f, 0.06f)] private float handSurfaceOffset = 0.018f;
        [SerializeField, Range(0.75f, 1f)] private float maximumArmReachRatio = 0.94f;
        [SerializeField, Range(0.08f, 0.35f)] private float elbowOutwardDistance = 0.16f;
        [SerializeField, Range(0f, 1f)] private float handRotationWeight = 0.16f;

        [Header("Mantle foot support")]
        [SerializeField, Range(0f, 1f)] private float mantleFootWeight = 0.74f;
        [SerializeField, Range(0.08f, 0.45f)] private float mantleFootForwardDistance = 0.22f;
        [SerializeField, Range(0.05f, 0.25f)] private float footSideSpacing = 0.12f;
        [SerializeField, Range(0f, 0.06f)] private float soleSurfaceOffset = 0.016f;
        [SerializeField, Range(0.75f, 1f)] private float maximumLegReachRatio = 0.95f;
        [SerializeField, Range(0f, 1f)] private float footRotationWeight = 0.28f;

        [Header("Obstacle-adaptive posture")]
        [SerializeField, Range(0f, 6f)] private float stepLeanDegrees = 1.8f;
        [SerializeField, Range(0f, 10f)] private float vaultLeanDegrees = 4.8f;
        [SerializeField, Range(0f, 14f)] private float mantleLeanDegrees = 7.2f;
        [SerializeField, Range(0f, 1f)] private float waistLeanShare = 0.72f;
        [SerializeField, Range(0f, 1f)] private float chestLeanShare = 0.48f;
        [SerializeField, Range(0f, 1f)] private float headCounterLeanShare = 0.2f;

        [Header("Blending")]
        [SerializeField, Range(1f, 40f)] private float contactResponseSpeed = 22f;
        [SerializeField, Range(1f, 40f)] private float contactReleaseSpeed = 18f;
        [SerializeField, Range(0.08f, 0.4f)] private float landingRecoveryDuration = 0.2f;

        private Animator animator;
        private CharacterTraversalController traversal;
        private RigBuilder rigBuilder;
        private Rig traversalRig;
        private BodyConstraint waistBody;
        private BodyConstraint chestBody;
        private BodyConstraint headBody;
        private ArmChain leftArm;
        private ArmChain rightArm;
        private LegChain leftLeg;
        private Coroutine rigRebuildRoutine;
        private bool rigReady;
        private bool wasTraversing;
        private float recoveryAge = float.PositiveInfinity;

        public bool IsRigReady => rigReady
            && traversalRig != null
            && waistBody?.IsUsable == true
            && chestBody?.IsUsable == true
            && headBody?.IsUsable == true
            && leftArm?.IsUsable == true
            && rightArm?.IsUsable == true
            && leftLeg?.IsUsable == true;
        public bool RequiresFreeHands => traversal != null
            && traversal.IsTraversing
            && RequiresFreeHandsAt(traversal.ActiveKind, traversal.NormalizedTime);
        public bool BlocksWeaponGrip => RequiresFreeHands
            || (traversal != null
                && !traversal.IsTraversing
                && !float.IsPositiveInfinity(recoveryAge)
                && recoveryAge <= landingRecoveryDuration);
        public bool IsLandingRecoveryActive { get; private set; }
        public float CurrentHandContactWeight { get; private set; }
        public float CurrentFootSupportWeight { get; private set; }
        public float CurrentAdaptiveLeanDegrees { get; private set; }
        public float CurrentMaximumHandContactErrorMeters { get; private set; }
        public bool HasObservedVaultHandContact { get; private set; }
        public bool HasObservedMantleHandContact { get; private set; }
        public bool HasObservedMantleFootSupport { get; private set; }
        public bool HasObservedAdaptiveBodyLean { get; private set; }
        public bool HasObservedLandingRecovery { get; private set; }
        public float PeakHandContactWeight { get; private set; }
        public float PeakFootSupportWeight { get; private set; }
        public float PeakAdaptiveLeanDegrees { get; private set; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveSkeleton();
        }

        private void OnEnable()
        {
            ResolveSkeleton();
            ResetObservedMetrics();
            recoveryAge = float.PositiveInfinity;
            wasTraversing = false;
            if (Application.isPlaying && EnsureRigHierarchy())
            {
                RequestRigRebuild();
            }
        }

        private void OnDisable()
        {
            rigRebuildRoutine = null;
            wasTraversing = false;
            recoveryAge = float.PositiveInfinity;
            IsLandingRecoveryActive = false;
            if (traversalRig != null)
            {
                traversalRig.weight = 0f;
            }

            SetAllConstraintWeights(0f);
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            traversal = null;
            ResolveSkeleton();
            EnsureRigHierarchy();
            if (Application.isPlaying)
            {
                RequestRigRebuild();
            }
        }

        private void Update()
        {
            if (!IsRigReady && !EnsureRigHierarchy())
            {
                return;
            }

            traversal ??= motionRoot != null
                ? motionRoot.GetComponent<CharacterTraversalController>()
                    ?? GetComponentInParent<CharacterTraversalController>()
                : GetComponentInParent<CharacterTraversalController>();

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            if (traversal != null && traversal.IsTraversing)
            {
                wasTraversing = true;
                recoveryAge = 0f;
                IsLandingRecoveryActive = false;
                traversalRig.weight = 1f;
                UpdateActiveTraversal(deltaTime);
                return;
            }

            if (wasTraversing)
            {
                wasTraversing = false;
                recoveryAge = 0f;
                HasObservedLandingRecovery = true;
            }

            UpdateLandingRecovery(deltaTime);
        }

        private void LateUpdate()
        {
            CurrentMaximumHandContactErrorMeters = 0f;
            if (CurrentHandContactWeight <= 0.05f)
            {
                return;
            }

            if (leftArm?.Constraint != null && leftArm.Constraint.weight > 0.05f)
            {
                CurrentMaximumHandContactErrorMeters = Mathf.Max(
                    CurrentMaximumHandContactErrorMeters,
                    Vector3.Distance(leftArm.Hand.position, leftArm.Target.position));
            }

            if (rightArm?.Constraint != null && rightArm.Constraint.weight > 0.05f)
            {
                CurrentMaximumHandContactErrorMeters = Mathf.Max(
                    CurrentMaximumHandContactErrorMeters,
                    Vector3.Distance(rightArm.Hand.position, rightArm.Target.position));
            }
        }

        private void UpdateActiveTraversal(float deltaTime)
        {
            float progress = traversal.NormalizedTime;
            CharacterTraversalKind kind = traversal.ActiveKind;
            Vector3 up = motionRoot.up.normalized;
            Vector3 direction = Vector3.ProjectOnPlane(traversal.TraversalDirection, up);
            if (direction.sqrMagnitude <= 0.0001f)
            {
                direction = Vector3.ProjectOnPlane(motionRoot.forward, up);
            }

            direction.Normalize();
            Vector3 right = Vector3.Cross(up, direction).normalized;
            float blend = ExponentialBlend(contactResponseSpeed, deltaTime);

            UpdateAdaptiveBodyPose(kind, progress, right, blend);
            UpdateSurfaceHandContacts(kind, progress, direction, right, up, blend);
            UpdateMantleFootSupport(kind, progress, direction, right, up, blend);

            CurrentHandContactWeight = Mathf.Max(
                leftArm.Constraint.weight,
                rightArm.Constraint.weight);
            CurrentFootSupportWeight = leftLeg.Constraint.weight;
            PeakHandContactWeight = Mathf.Max(PeakHandContactWeight, CurrentHandContactWeight);
            PeakFootSupportWeight = Mathf.Max(PeakFootSupportWeight, CurrentFootSupportWeight);
            PeakAdaptiveLeanDegrees = Mathf.Max(PeakAdaptiveLeanDegrees, Mathf.Abs(CurrentAdaptiveLeanDegrees));
            HasObservedVaultHandContact |= kind == CharacterTraversalKind.Vault
                && CurrentHandContactWeight >= 0.42f;
            HasObservedMantleHandContact |= kind == CharacterTraversalKind.Mantle
                && CurrentHandContactWeight >= 0.52f;
            HasObservedMantleFootSupport |= kind == CharacterTraversalKind.Mantle
                && CurrentFootSupportWeight >= 0.36f;
            HasObservedAdaptiveBodyLean |= Mathf.Abs(CurrentAdaptiveLeanDegrees) >= 0.75f;
        }

        private void UpdateSurfaceHandContacts(
            CharacterTraversalKind kind,
            float progress,
            Vector3 direction,
            Vector3 right,
            Vector3 up,
            float blend)
        {
            float vaultEnvelope = kind == CharacterTraversalKind.Vault
                ? SmoothWindow(progress, 0.08f, 0.18f, 0.66f, 0.82f)
                : 0f;
            float mantleEnvelope = kind == CharacterTraversalKind.Mantle
                ? SmoothWindow(progress, 0.04f, 0.14f, 0.66f, 0.82f)
                : 0f;
            Vector3 top = traversal.ObstacleTopPoint;
            float depthInset = Mathf.Clamp(
                traversal.LastObstacleDepth * 0.14f,
                handForwardInset * 0.5f,
                handForwardInset * 1.8f);
            Vector3 contactCenter = top
                - direction * depthInset
                + up * handSurfaceOffset;

            if (kind == CharacterTraversalKind.Vault)
            {
                Vector3 leftTarget = contactCenter - right * handSideSpacing * 0.72f;
                UpdateArmContact(leftArm, leftTarget, -1f, direction, right, up,
                    vaultEnvelope * vaultHandWeight, blend);
                ReleaseArmContact(rightArm, blend);
                return;
            }

            if (kind == CharacterTraversalKind.Mantle)
            {
                UpdateArmContact(
                    leftArm,
                    contactCenter - right * handSideSpacing,
                    -1f,
                    direction,
                    right,
                    up,
                    mantleEnvelope * mantleHandWeight,
                    blend);
                UpdateArmContact(
                    rightArm,
                    contactCenter + right * handSideSpacing,
                    1f,
                    direction,
                    right,
                    up,
                    mantleEnvelope * mantleHandWeight,
                    blend);
                return;
            }

            ReleaseArmContact(leftArm, blend);
            ReleaseArmContact(rightArm, blend);
        }

        private void UpdateArmContact(
            ArmChain arm,
            Vector3 desiredTarget,
            float sideSign,
            Vector3 direction,
            Vector3 right,
            Vector3 up,
            float desiredWeight,
            float blend)
        {
            Vector3 shoulder = arm.UpperArm.position;
            float maximumReach = arm.Length * maximumArmReachRatio;
            Vector3 shoulderToTarget = desiredTarget - shoulder;
            float reachAttenuation = Mathf.Lerp(
                0.58f,
                1f,
                Mathf.InverseLerp(
                    arm.Length * 1.03f,
                    arm.Length * 0.86f,
                    shoulderToTarget.magnitude));
            if (shoulderToTarget.sqrMagnitude > maximumReach * maximumReach)
            {
                desiredTarget = shoulder + shoulderToTarget.normalized * maximumReach;
            }

            Vector3 hint = shoulder
                + (desiredTarget - shoulder) * 0.46f
                + right * sideSign * elbowOutwardDistance
                + direction * arm.Length * 0.05f
                + up * arm.Length * 0.02f;
            arm.Target.position = Vector3.Lerp(arm.Target.position, desiredTarget, blend);
            arm.Target.rotation = Quaternion.Slerp(arm.Target.rotation, arm.Hand.rotation, blend);
            arm.Hint.position = Vector3.Lerp(arm.Hint.position, hint, blend);
            arm.Constraint.weight = Mathf.Lerp(
                arm.Constraint.weight,
                desiredWeight * reachAttenuation,
                blend);
        }

        private void ReleaseArmContact(ArmChain arm, float blend)
        {
            arm.Target.position = Vector3.Lerp(arm.Target.position, arm.Hand.position, blend);
            arm.Target.rotation = Quaternion.Slerp(arm.Target.rotation, arm.Hand.rotation, blend);
            arm.Hint.position = Vector3.Lerp(arm.Hint.position, arm.Forearm.position, blend);
            arm.Constraint.weight = Mathf.Lerp(arm.Constraint.weight, 0f, blend);
        }

        private void UpdateMantleFootSupport(
            CharacterTraversalKind kind,
            float progress,
            Vector3 direction,
            Vector3 right,
            Vector3 up,
            float blend)
        {
            if (kind != CharacterTraversalKind.Mantle)
            {
                ReleaseLegSupport(leftLeg, blend);
                return;
            }

            float envelope = SmoothWindow(progress, 0.38f, 0.5f, 0.72f, 0.86f);
            Vector3 desiredTarget = traversal.ObstacleTopPoint
                + direction * Mathf.Clamp(
                    mantleFootForwardDistance + traversal.LastObstacleDepth * 0.08f,
                    mantleFootForwardDistance,
                    mantleFootForwardDistance * 1.7f)
                - right * footSideSpacing
                + up * soleSurfaceOffset;
            Vector3 hip = leftLeg.Thigh.position;
            Vector3 hipToTarget = desiredTarget - hip;
            float maximumReach = leftLeg.Length * maximumLegReachRatio;
            float reachAttenuation = Mathf.Lerp(
                0.5f,
                1f,
                Mathf.InverseLerp(
                    leftLeg.Length * 1.04f,
                    leftLeg.Length * 0.87f,
                    hipToTarget.magnitude));
            if (hipToTarget.sqrMagnitude > maximumReach * maximumReach)
            {
                desiredTarget = hip + hipToTarget.normalized * maximumReach;
            }

            Vector3 kneeHint = hip
                + (desiredTarget - hip) * 0.45f
                + direction * leftLeg.Length * 0.22f
                - right * leftLeg.Length * 0.08f;
            leftLeg.Target.position = Vector3.Lerp(leftLeg.Target.position, desiredTarget, blend);
            leftLeg.Target.rotation = Quaternion.Slerp(leftLeg.Target.rotation, leftLeg.Foot.rotation, blend);
            leftLeg.Hint.position = Vector3.Lerp(leftLeg.Hint.position, kneeHint, blend);
            leftLeg.Constraint.weight = Mathf.Lerp(
                leftLeg.Constraint.weight,
                envelope * mantleFootWeight * reachAttenuation,
                blend);
        }

        private void ReleaseLegSupport(LegChain leg, float blend)
        {
            leg.Target.position = Vector3.Lerp(leg.Target.position, leg.Foot.position, blend);
            leg.Target.rotation = Quaternion.Slerp(leg.Target.rotation, leg.Foot.rotation, blend);
            leg.Hint.position = Vector3.Lerp(leg.Hint.position, leg.Calf.position, blend);
            leg.Constraint.weight = Mathf.Lerp(leg.Constraint.weight, 0f, blend);
        }

        private void UpdateAdaptiveBodyPose(
            CharacterTraversalKind kind,
            float progress,
            Vector3 right,
            float blend)
        {
            float envelope;
            float baseLean;
            switch (kind)
            {
                case CharacterTraversalKind.StepOver:
                    envelope = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI);
                    baseLean = stepLeanDegrees;
                    break;

                case CharacterTraversalKind.Vault:
                    envelope = SmoothWindow(progress, 0.03f, 0.18f, 0.62f, 0.88f);
                    baseLean = vaultLeanDegrees;
                    break;

                case CharacterTraversalKind.Mantle:
                    envelope = SmoothWindow(progress, 0.02f, 0.14f, 0.58f, 0.9f);
                    baseLean = mantleLeanDegrees;
                    break;

                default:
                    envelope = 0f;
                    baseLean = 0f;
                    break;
            }

            float heightScale = ResolveObstacleHeightScale(kind, traversal.LastObstacleHeight);
            CurrentAdaptiveLeanDegrees = baseLean * Mathf.Lerp(0.72f, 1f, heightScale) * envelope;
            UpdateBodyConstraint(
                waistBody,
                Quaternion.AngleAxis(CurrentAdaptiveLeanDegrees * waistLeanShare, right) * waistBody.Bone.rotation,
                envelope,
                blend);
            UpdateBodyConstraint(
                chestBody,
                Quaternion.AngleAxis(CurrentAdaptiveLeanDegrees * chestLeanShare, right) * chestBody.Bone.rotation,
                envelope,
                blend);
            UpdateBodyConstraint(
                headBody,
                Quaternion.AngleAxis(-CurrentAdaptiveLeanDegrees * headCounterLeanShare, right) * headBody.Bone.rotation,
                envelope * 0.72f,
                blend);
        }

        private static float ResolveObstacleHeightScale(CharacterTraversalKind kind, float height)
        {
            return kind switch
            {
                CharacterTraversalKind.StepOver => Mathf.InverseLerp(0.18f, 0.48f, height),
                CharacterTraversalKind.Vault => Mathf.InverseLerp(0.48f, 0.96f, height),
                CharacterTraversalKind.Mantle => Mathf.InverseLerp(0.96f, 1.42f, height),
                _ => 0f
            };
        }

        private static void UpdateBodyConstraint(
            BodyConstraint body,
            Quaternion targetRotation,
            float targetWeight,
            float blend)
        {
            body.Target.position = body.Bone.position;
            body.Target.rotation = Quaternion.Slerp(body.Target.rotation, targetRotation, blend);
            body.Constraint.weight = Mathf.Lerp(body.Constraint.weight, targetWeight, blend);
        }

        private void UpdateLandingRecovery(float deltaTime)
        {
            float blend = ExponentialBlend(contactReleaseSpeed, deltaTime);
            ReleaseArmContact(leftArm, blend);
            ReleaseArmContact(rightArm, blend);
            ReleaseLegSupport(leftLeg, blend);
            ReleaseBodyConstraint(waistBody, blend);
            ReleaseBodyConstraint(chestBody, blend);
            ReleaseBodyConstraint(headBody, blend);

            if (!float.IsPositiveInfinity(recoveryAge))
            {
                recoveryAge += deltaTime;
            }

            CurrentHandContactWeight = Mathf.Max(
                leftArm.Constraint.weight,
                rightArm.Constraint.weight);
            CurrentFootSupportWeight = leftLeg.Constraint.weight;
            CurrentAdaptiveLeanDegrees = Mathf.Lerp(CurrentAdaptiveLeanDegrees, 0f, blend);
            IsLandingRecoveryActive = recoveryAge < landingRecoveryDuration
                || CurrentHandContactWeight > 0.015f
                || CurrentFootSupportWeight > 0.015f
                || waistBody.Constraint.weight > 0.015f;
            traversalRig.weight = IsLandingRecoveryActive ? 1f : 0f;
        }

        private static void ReleaseBodyConstraint(BodyConstraint body, float blend)
        {
            body.Target.position = body.Bone.position;
            body.Target.rotation = Quaternion.Slerp(body.Target.rotation, body.Bone.rotation, blend);
            body.Constraint.weight = Mathf.Lerp(body.Constraint.weight, 0f, blend);
        }

        private bool EnsureRigHierarchy()
        {
            if (!ResolveSkeleton())
            {
                return false;
            }

            if (traversalRig == null)
            {
                Transform existingRig = transform.Find(RigObjectName);
                GameObject rigObject = existingRig != null
                    ? existingRig.gameObject
                    : new GameObject(RigObjectName);
                rigObject.transform.SetParent(transform, false);
                traversalRig = rigObject.GetComponent<Rig>() ?? rigObject.AddComponent<Rig>();
                traversalRig.weight = 0f;
            }

            waistBody = BuildBodyConstraint(traversalRig.transform, waistBody, "Waist", 0);
            chestBody = BuildBodyConstraint(traversalRig.transform, chestBody, "Chest", 1);
            headBody = BuildBodyConstraint(traversalRig.transform, headBody, "Head", 2);
            leftArm = BuildArmConstraint(traversalRig.transform, leftArm, "Left Surface");
            rightArm = BuildArmConstraint(traversalRig.transform, rightArm, "Right Surface");
            leftLeg = BuildLegConstraint(traversalRig.transform, leftLeg, "Left Mantle");
            if (waistBody == null
                || chestBody == null
                || headBody == null
                || leftArm == null
                || rightArm == null
                || leftLeg == null)
            {
                rigReady = false;
                return false;
            }

            rigBuilder = GetComponent<RigBuilder>() ?? gameObject.AddComponent<RigBuilder>();
            int existingLayerIndex = rigBuilder.layers.FindIndex(layer => layer.rig == traversalRig);
            if (existingLayerIndex >= 0)
            {
                rigBuilder.layers.RemoveAt(existingLayerIndex);
            }

            rigBuilder.layers.Add(new RigLayer(traversalRig));
            rigReady = true;
            return true;
        }

        private BodyConstraint BuildBodyConstraint(
            Transform rigRoot,
            BodyConstraint body,
            string label,
            int siblingIndex)
        {
            if (body == null)
            {
                return null;
            }

            Transform target = GetOrCreateChild(rigRoot, label + " Lean Target");
            Transform constraintTransform = GetOrCreateChild(rigRoot, label + " Lean Override");
            constraintTransform.SetSiblingIndex(siblingIndex);
            OverrideTransform constraint = constraintTransform.GetComponent<OverrideTransform>()
                ?? constraintTransform.gameObject.AddComponent<OverrideTransform>();
            target.position = body.Bone.position;
            target.rotation = body.Bone.rotation;

            OverrideTransformData data = constraint.data;
            data.constrainedObject = body.Bone;
            data.sourceObject = target;
            data.space = OverrideTransformData.Space.World;
            data.position = Vector3.zero;
            data.rotation = Vector3.zero;
            data.positionWeight = 0f;
            data.rotationWeight = 1f;
            constraint.data = data;
            constraint.weight = 0f;

            body.Target = target;
            body.Constraint = constraint;
            return body;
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
            data.targetRotationWeight = handRotationWeight;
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

        private LegChain BuildLegConstraint(Transform rigRoot, LegChain leg, string label)
        {
            if (leg == null)
            {
                return null;
            }

            Transform target = GetOrCreateChild(rigRoot, label + " Foot Target");
            Transform hint = GetOrCreateChild(rigRoot, label + " Knee Hint");
            Transform constraintTransform = GetOrCreateChild(rigRoot, label + " Leg IK");
            TwoBoneIKConstraint constraint = constraintTransform.GetComponent<TwoBoneIKConstraint>()
                ?? constraintTransform.gameObject.AddComponent<TwoBoneIKConstraint>();
            target.position = leg.Foot.position;
            target.rotation = leg.Foot.rotation;
            hint.position = leg.Calf.position;

            TwoBoneIKConstraintData data = constraint.data;
            data.root = leg.Thigh;
            data.mid = leg.Calf;
            data.tip = leg.Foot;
            data.target = target;
            data.hint = hint;
            data.targetPositionWeight = 1f;
            data.targetRotationWeight = footRotationWeight;
            data.hintWeight = 0.82f;
            data.maintainTargetPositionOffset = false;
            data.maintainTargetRotationOffset = false;
            constraint.data = data;
            constraint.weight = 0f;

            leg.Target = target;
            leg.Hint = hint;
            leg.Constraint = constraint;
            return leg;
        }

        private bool ResolveSkeleton()
        {
            animator ??= GetComponent<Animator>();
            motionRoot ??= transform.root;
            traversal ??= motionRoot != null
                ? motionRoot.GetComponent<CharacterTraversalController>()
                    ?? GetComponentInParent<CharacterTraversalController>()
                : GetComponentInParent<CharacterTraversalController>();

            waistBody ??= ResolveBody("Waist", "Spine01");
            chestBody ??= ResolveBody("Spine02", "Chest_C");
            headBody ??= ResolveBody("Head", "NeckTwist01");
            leftArm ??= ResolveArm("L_Upperarm", "L_Forearm", "L_Hand");
            rightArm ??= ResolveArm("R_Upperarm", "R_Forearm", "R_Hand");
            leftLeg ??= ResolveLeg("L_Thigh", "L_Calf", "L_Foot");
            return animator != null
                && motionRoot != null
                && traversal != null
                && waistBody != null
                && chestBody != null
                && headBody != null
                && leftArm != null
                && rightArm != null
                && leftLeg != null;
        }

        private BodyConstraint ResolveBody(string primaryName, string fallbackName)
        {
            Transform bone = FindDescendant(primaryName) ?? FindDescendant(fallbackName);
            return bone != null ? new BodyConstraint(bone) : null;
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

        private LegChain ResolveLeg(string thighName, string calfName, string footName)
        {
            Transform thigh = FindDescendant(thighName);
            Transform calf = FindDescendant(calfName);
            Transform foot = FindDescendant(footName);
            return thigh != null && calf != null && foot != null
                ? new LegChain(thigh, calf, foot)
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

        private void SetAllConstraintWeights(float weight)
        {
            if (leftArm?.Constraint != null)
                leftArm.Constraint.weight = weight;
            if (rightArm?.Constraint != null)
                rightArm.Constraint.weight = weight;
            if (leftLeg?.Constraint != null)
                leftLeg.Constraint.weight = weight;
            if (waistBody?.Constraint != null)
                waistBody.Constraint.weight = weight;
            if (chestBody?.Constraint != null)
                chestBody.Constraint.weight = weight;
            if (headBody?.Constraint != null)
                headBody.Constraint.weight = weight;
        }

        private void ResetObservedMetrics()
        {
            IsLandingRecoveryActive = false;
            CurrentHandContactWeight = 0f;
            CurrentFootSupportWeight = 0f;
            CurrentAdaptiveLeanDegrees = 0f;
            CurrentMaximumHandContactErrorMeters = 0f;
            HasObservedVaultHandContact = false;
            HasObservedMantleHandContact = false;
            HasObservedMantleFootSupport = false;
            HasObservedAdaptiveBodyLean = false;
            HasObservedLandingRecovery = false;
            PeakHandContactWeight = 0f;
            PeakFootSupportWeight = 0f;
            PeakAdaptiveLeanDegrees = 0f;
        }

        private static bool RequiresFreeHandsAt(CharacterTraversalKind kind, float progress)
        {
            return kind == CharacterTraversalKind.Vault
                ? progress >= 0.06f && progress <= 0.76f
                : kind == CharacterTraversalKind.Mantle
                    && progress >= 0.03f
                    && progress <= 0.78f;
        }

        private static float SmoothWindow(
            float value,
            float start,
            float fullStart,
            float fullEnd,
            float end)
        {
            if (value <= start || value >= end)
            {
                return 0f;
            }

            if (value < fullStart)
            {
                return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, fullStart, value));
            }

            if (value <= fullEnd)
            {
                return 1f;
            }

            return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(fullEnd, end, value));
        }

        private static float ExponentialBlend(float response, float deltaTime)
        {
            return 1f - Mathf.Exp(-Mathf.Max(0.01f, response) * deltaTime);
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

        private sealed class BodyConstraint
        {
            public BodyConstraint(Transform bone)
            {
                Bone = bone;
            }

            public Transform Bone { get; }
            public Transform Target { get; set; }
            public OverrideTransform Constraint { get; set; }
            public bool IsUsable => Bone != null && Target != null && Constraint != null;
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

        private sealed class LegChain
        {
            public LegChain(Transform thigh, Transform calf, Transform foot)
            {
                Thigh = thigh;
                Calf = calf;
                Foot = foot;
                Length = Vector3.Distance(thigh.position, calf.position)
                    + Vector3.Distance(calf.position, foot.position);
            }

            public Transform Thigh { get; }
            public Transform Calf { get; }
            public Transform Foot { get; }
            public float Length { get; }
            public Transform Target { get; set; }
            public Transform Hint { get; set; }
            public TwoBoneIKConstraint Constraint { get; set; }
            public bool IsUsable => Thigh != null
                && Calf != null
                && Foot != null
                && Target != null
                && Hint != null
                && Constraint != null;
        }
    }
}
