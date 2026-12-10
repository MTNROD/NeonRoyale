using System;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Animation
{
    [DefaultExecutionOrder(155)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaSlopeLocomotionPolish : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AimingHash = Animator.StringToHash("Aiming");
        private static readonly int ArmedHash = Animator.StringToHash("Armed");
        private static readonly int CrouchedHash = Animator.StringToHash("Crouched");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");

        [SerializeField] private Transform motionRoot;

        [Header("Slope response")]
        [SerializeField, Range(0f, 10f)] private float slopeDeadZoneDegrees = 3f;
        [SerializeField, Range(8f, 35f)] private float fullPostureSlopeDegrees = 18f;
        [SerializeField, Range(0f, 12f)] private float maximumUphillWaistPitch = 6.5f;
        [SerializeField, Range(0f, 10f)] private float maximumDownhillWaistPitch = 4.2f;
        [SerializeField, Range(0f, 10f)] private float maximumCrossSlopeWaistRoll = 5.2f;
        [SerializeField, Range(0f, 1f)] private float chestCounterPitch = 0.34f;
        [SerializeField, Range(0f, 1f)] private float chestCounterRoll = 0.42f;

        [Header("Combat stability")]
        [SerializeField, Range(0f, 1f)] private float idlePostureWeight = 0.66f;
        [SerializeField, Range(0f, 1f)] private float armedPostureWeight = 0.78f;
        [SerializeField, Range(0f, 1f)] private float aimingPostureWeight = 0.58f;
        [SerializeField, Range(0f, 1f)] private float crouchedPostureWeight = 0.72f;
        [SerializeField, Range(1f, 30f)] private float postureResponseSpeed = 8.5f;
        [SerializeField, Range(1f, 35f)] private float flatRecoverySpeed = 13f;

        private Animator animator;
        private CharacterTraversalController traversal;
        private PandaFootPlacementPolish footPlacement;
        private Transform waist;
        private Transform chest;
        private float waistPitch;
        private float waistRoll;
        private float chestPitch;
        private float chestRoll;
        private Quaternion appliedWaistDelta = Quaternion.identity;
        private Quaternion appliedChestDelta = Quaternion.identity;

        public bool IsGroundingSourceReady => footPlacement != null
            && footPlacement.isActiveAndEnabled
            && footPlacement.IsRigReady;
        public bool HasObservedSlopeSupport { get; private set; }
        public bool HasObservedUphillPosture { get; private set; }
        public bool HasObservedCrossSlopePosture { get; private set; }
        public bool HasRecoveredToFlat { get; private set; }
        public float CurrentSurfacePitchDegrees { get; private set; }
        public float CurrentSurfaceRollDegrees { get; private set; }
        public float CurrentPostureWeight { get; private set; }
        public float PeakObservedSlopeDegrees { get; private set; }
        public float PeakAbsoluteWaistPitchDegrees { get; private set; }
        public float PeakAbsoluteWaistRollDegrees { get; private set; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveRig();
        }

        private void OnEnable()
        {
            ResolveRig();
            ResetRuntimeState();
        }

        private void Update()
        {
            ClearAppliedPose();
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
            bool grounded = !HasParameter(GroundedHash, AnimatorControllerParameterType.Bool)
                || animator.GetBool(GroundedHash);
            bool hasSupport = grounded
                && footPlacement.HasSlopeSupport
                && footPlacement.CurrentSupportNormal.sqrMagnitude > 0.0001f;

            Vector3 up = motionRoot.up.normalized;
            Vector3 normal = hasSupport
                ? footPlacement.CurrentSupportNormal.normalized
                : up;
            float upDot = Mathf.Max(0.001f, Vector3.Dot(normal, up));
            float surfacePitch = Mathf.Atan2(-Vector3.Dot(normal, motionRoot.forward), upDot)
                * Mathf.Rad2Deg;
            float surfaceRoll = Mathf.Atan2(-Vector3.Dot(normal, motionRoot.right), upDot)
                * Mathf.Rad2Deg;
            float slopeAngle = Vector3.Angle(up, normal);

            CurrentSurfacePitchDegrees = hasSupport ? surfacePitch : 0f;
            CurrentSurfaceRollDegrees = hasSupport ? surfaceRoll : 0f;
            float pitchWeight = Mathf.InverseLerp(
                slopeDeadZoneDegrees,
                Mathf.Max(slopeDeadZoneDegrees + 0.1f, fullPostureSlopeDegrees),
                Mathf.Abs(surfacePitch));
            float rollWeight = Mathf.InverseLerp(
                slopeDeadZoneDegrees,
                Mathf.Max(slopeDeadZoneDegrees + 0.1f, fullPostureSlopeDegrees),
                Mathf.Abs(surfaceRoll));

            float speed = HasParameter(SpeedHash, AnimatorControllerParameterType.Float)
                ? Mathf.Clamp01(animator.GetFloat(SpeedHash))
                : 0f;
            float stateWeight = Mathf.Lerp(idlePostureWeight, 1f, speed);
            if (HasParameter(ArmedHash, AnimatorControllerParameterType.Bool) && animator.GetBool(ArmedHash))
            {
                stateWeight *= armedPostureWeight;
            }

            if (HasParameter(AimingHash, AnimatorControllerParameterType.Bool) && animator.GetBool(AimingHash))
            {
                stateWeight *= aimingPostureWeight;
            }

            if (HasParameter(CrouchedHash, AnimatorControllerParameterType.Bool) && animator.GetBool(CrouchedHash))
            {
                stateWeight *= crouchedPostureWeight;
            }

            float targetWaistPitch = 0f;
            float targetWaistRoll = 0f;
            if (hasSupport)
            {
                float pitchLimit = surfacePitch >= 0f
                    ? maximumUphillWaistPitch
                    : maximumDownhillWaistPitch;
                targetWaistPitch = Mathf.Sign(surfacePitch) * pitchLimit * pitchWeight * stateWeight;
                targetWaistRoll = Mathf.Sign(surfaceRoll)
                    * maximumCrossSlopeWaistRoll
                    * rollWeight
                    * stateWeight;
            }

            float targetChestPitch = -targetWaistPitch * chestCounterPitch;
            float targetChestRoll = -targetWaistRoll * chestCounterRoll;
            float response = hasSupport ? postureResponseSpeed : flatRecoverySpeed;
            float blend = 1f - Mathf.Exp(-Mathf.Max(0.1f, response) * deltaTime);
            waistPitch = Mathf.Lerp(waistPitch, targetWaistPitch, blend);
            waistRoll = Mathf.Lerp(waistRoll, targetWaistRoll, blend);
            chestPitch = Mathf.Lerp(chestPitch, targetChestPitch, blend);
            chestRoll = Mathf.Lerp(chestRoll, targetChestRoll, blend);
            CurrentPostureWeight = Mathf.Max(
                maximumUphillWaistPitch > 0.001f ? Mathf.Abs(waistPitch) / maximumUphillWaistPitch : 0f,
                maximumCrossSlopeWaistRoll > 0.001f ? Mathf.Abs(waistRoll) / maximumCrossSlopeWaistRoll : 0f);

            if (hasSupport && slopeAngle >= slopeDeadZoneDegrees + 0.5f)
            {
                HasObservedSlopeSupport = true;
                HasObservedUphillPosture |= surfacePitch >= slopeDeadZoneDegrees + 0.5f;
                HasObservedCrossSlopePosture |= Mathf.Abs(surfaceRoll) >= slopeDeadZoneDegrees + 0.5f;
                PeakObservedSlopeDegrees = Mathf.Max(PeakObservedSlopeDegrees, slopeAngle);
            }
            else if (HasObservedSlopeSupport
                && slopeAngle <= 1f
                && Mathf.Abs(waistPitch) <= 0.65f
                && Mathf.Abs(waistRoll) <= 0.65f)
            {
                HasRecoveredToFlat = true;
            }

            PeakAbsoluteWaistPitchDegrees = Mathf.Max(
                PeakAbsoluteWaistPitchDegrees,
                Mathf.Abs(waistPitch));
            PeakAbsoluteWaistRollDegrees = Mathf.Max(
                PeakAbsoluteWaistRollDegrees,
                Mathf.Abs(waistRoll));

            appliedWaistDelta = Quaternion.AngleAxis(waistRoll, motionRoot.forward)
                * Quaternion.AngleAxis(waistPitch, motionRoot.right);
            appliedChestDelta = Quaternion.AngleAxis(chestRoll, motionRoot.forward)
                * Quaternion.AngleAxis(chestPitch, motionRoot.right);
            if (chest == waist)
            {
                appliedWaistDelta = appliedChestDelta * appliedWaistDelta;
                appliedChestDelta = Quaternion.identity;
                waist.rotation = appliedWaistDelta * waist.rotation;
            }
            else
            {
                waist.rotation = appliedWaistDelta * waist.rotation;
                chest.rotation = appliedChestDelta * chest.rotation;
            }
        }

        private void OnDisable()
        {
            ClearAppliedPose();
            waistPitch = 0f;
            waistRoll = 0f;
            chestPitch = 0f;
            chestRoll = 0f;
            CurrentSurfacePitchDegrees = 0f;
            CurrentSurfaceRollDegrees = 0f;
            CurrentPostureWeight = 0f;
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            ResolveRig();
        }

        private void ResetRuntimeState()
        {
            appliedWaistDelta = Quaternion.identity;
            appliedChestDelta = Quaternion.identity;
            waistPitch = 0f;
            waistRoll = 0f;
            chestPitch = 0f;
            chestRoll = 0f;
            HasObservedSlopeSupport = false;
            HasObservedUphillPosture = false;
            HasObservedCrossSlopePosture = false;
            HasRecoveredToFlat = false;
            CurrentSurfacePitchDegrees = 0f;
            CurrentSurfaceRollDegrees = 0f;
            CurrentPostureWeight = 0f;
            PeakObservedSlopeDegrees = 0f;
            PeakAbsoluteWaistPitchDegrees = 0f;
            PeakAbsoluteWaistRollDegrees = 0f;
        }

        private void ClearAppliedPose()
        {
            if (waist != null && Quaternion.Angle(appliedWaistDelta, Quaternion.identity) > 0.0001f)
            {
                waist.rotation = Quaternion.Inverse(appliedWaistDelta) * waist.rotation;
            }

            if (chest != null && Quaternion.Angle(appliedChestDelta, Quaternion.identity) > 0.0001f)
            {
                chest.rotation = Quaternion.Inverse(appliedChestDelta) * chest.rotation;
            }

            appliedWaistDelta = Quaternion.identity;
            appliedChestDelta = Quaternion.identity;
        }

        private bool ResolveRig()
        {
            animator ??= GetComponent<Animator>();
            motionRoot ??= transform.root;
            footPlacement ??= GetComponent<PandaFootPlacementPolish>();
            waist ??= FindDescendant("Waist") ?? FindDescendant("Spine01");
            chest ??= FindDescendant("Spine02") ?? waist;
            return animator != null
                && motionRoot != null
                && footPlacement != null
                && waist != null
                && chest != null;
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
            if (animator == null)
            {
                return false;
            }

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
    }
}
