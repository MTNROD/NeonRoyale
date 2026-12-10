using System;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Animation
{
    [DefaultExecutionOrder(140)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaPivotLandingPolish : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int TurnRateHash = Animator.StringToHash("TurnRate");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");

        [SerializeField] private Transform motionRoot;

        [Header("Large pivots")]
        [SerializeField, Range(0.05f, 0.35f)] private float maximumPivotSpeed = 0.18f;
        [SerializeField, Range(10f, 120f)] private float pivotAngularSpeedThreshold = 32f;
        [SerializeField, Range(0f, 20f)] private float maximumPivotPelvisYaw = 11.5f;
        [SerializeField, Range(0f, 12f)] private float maximumPivotCounterYaw = 6.5f;
        [SerializeField, Range(0f, 0.04f)] private float maximumPivotWeightShift = 0.014f;
        [SerializeField, Range(0f, 0.03f)] private float maximumPivotCompression = 0.009f;
        [SerializeField, Range(0f, 10f)] private float pivotArmFollowThrough = 4.2f;
        [SerializeField, Range(1f, 20f)] private float pivotResponseSpeed = 11f;
        [SerializeField, Range(1f, 12f)] private float pivotRecoverySpeed = 5f;

        [Header("Landing absorption")]
        [SerializeField, Range(1f, 8f)] private float minimumImpactSpeed = 2.8f;
        [SerializeField, Range(5f, 18f)] private float fullImpactSpeed = 10f;
        [SerializeField, Range(0.04f, 0.2f)] private float compressionDuration = 0.09f;
        [SerializeField, Range(0.2f, 0.9f)] private float landingRecoveryDuration = 0.48f;
        [SerializeField, Range(0f, 0.07f)] private float maximumLandingHipDrop = 0.028f;
        [SerializeField, Range(0f, 12f)] private float maximumLandingPelvisPitch = 6.4f;
        [SerializeField, Range(0f, 10f)] private float maximumLandingChestCounterPitch = 3.8f;
        [SerializeField, Range(0f, 10f)] private float maximumLandingArmSettle = 3.6f;

        private Animator animator;
        private CharacterTraversalController traversal;
        private Transform hips;
        private Transform waist;
        private Transform chest;
        private Transform leftClavicle;
        private Transform rightClavicle;
        private Transform leftUpperArm;
        private Transform rightUpperArm;
        private float previousYaw;
        private float pivotDirection;
        private float pivotStrength;
        private float accumulatedPivotAngle;
        private float pivotQuietTime;
        private float pivotPhase;
        private float peakDownwardSpeed;
        private float landingImpact;
        private float landingAge = float.PositiveInfinity;
        private bool wasGrounded = true;
        private Vector3 appliedHipLocalOffset;

        public event Action<float> Landed;

        public int ObservedLandingCount { get; private set; }
        public float LastLandingImpact { get; private set; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveRig();
        }

        private void OnEnable()
        {
            ResolveRig();
            previousYaw = motionRoot != null ? motionRoot.eulerAngles.y : transform.eulerAngles.y;
            pivotDirection = 0f;
            pivotStrength = 0f;
            accumulatedPivotAngle = 0f;
            pivotQuietTime = 0f;
            pivotPhase = 0f;
            peakDownwardSpeed = 0f;
            landingImpact = 0f;
            landingAge = float.PositiveInfinity;
            wasGrounded = true;
            appliedHipLocalOffset = Vector3.zero;
            ObservedLandingCount = 0;
            LastLandingImpact = 0f;
        }

        private void OnDisable()
        {
            ClearHipOffset();
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            ResolveRig();
            previousYaw = motionRoot != null ? motionRoot.eulerAngles.y : transform.eulerAngles.y;
        }

        private void Update()
        {
            // Remove the previous additive translation before animation evaluates this frame.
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
                previousYaw = motionRoot.eulerAngles.y;
                return;
            }

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            float speed = Mathf.Clamp01(animator.GetFloat(SpeedHash));
            float turnRate = Mathf.Clamp(animator.GetFloat(TurnRateHash), -1f, 1f);
            bool grounded = animator.GetBool(GroundedHash);
            float verticalSpeed = animator.GetFloat(VerticalSpeedHash);
            float currentYaw = motionRoot.eulerAngles.y;
            float yawDelta = Mathf.DeltaAngle(previousYaw, currentYaw);
            previousYaw = currentYaw;

            UpdatePivot(speed, turnRate, grounded, yawDelta, deltaTime);
            float landingPose = UpdateLanding(grounded, verticalSpeed, deltaTime);
            ApplyPose(landingPose);
        }

        private void UpdatePivot(float speed, float turnRate, bool grounded, float yawDelta, float deltaTime)
        {
            float absoluteYawDelta = Mathf.Abs(yawDelta);
            float angularSpeed = absoluteYawDelta / deltaTime;
            bool pivoting = grounded
                && speed <= maximumPivotSpeed
                && angularSpeed >= pivotAngularSpeedThreshold
                && Mathf.Abs(turnRate) > 0.02f;

            if (pivoting)
            {
                float direction = Mathf.Sign(yawDelta);
                if (Mathf.Abs(pivotDirection) > 0.1f && Mathf.Sign(pivotDirection) != direction)
                {
                    accumulatedPivotAngle = absoluteYawDelta;
                }
                else
                {
                    accumulatedPivotAngle = Mathf.Min(180f, accumulatedPivotAngle + absoluteYawDelta);
                }

                pivotQuietTime = 0f;
                pivotDirection = Mathf.MoveTowards(pivotDirection, direction, pivotResponseSpeed * deltaTime);
                float angularStrength = Mathf.InverseLerp(pivotAngularSpeedThreshold, 260f, angularSpeed);
                float ninetyDegreeTier = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(28f, 90f, accumulatedPivotAngle));
                float oneEightyDegreeTier = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(105f, 180f, accumulatedPivotAngle));
                float targetStrength = Mathf.Clamp01(
                    0.28f + angularStrength * 0.34f + ninetyDegreeTier * 0.28f + oneEightyDegreeTier * 0.22f);
                pivotStrength = Mathf.MoveTowards(pivotStrength, targetStrength, pivotResponseSpeed * deltaTime);
                pivotPhase += absoluteYawDelta * Mathf.Deg2Rad * 2.2f;
                return;
            }

            pivotQuietTime += deltaTime;
            pivotStrength = Mathf.MoveTowards(pivotStrength, 0f, pivotRecoverySpeed * deltaTime);
            pivotDirection = Mathf.MoveTowards(pivotDirection, 0f, pivotRecoverySpeed * 0.8f * deltaTime);
            if (pivotQuietTime > 0.16f || speed > maximumPivotSpeed)
            {
                accumulatedPivotAngle = Mathf.MoveTowards(accumulatedPivotAngle, 0f, 540f * deltaTime);
            }
        }

        private float UpdateLanding(bool grounded, float verticalSpeed, float deltaTime)
        {
            if (!grounded)
            {
                peakDownwardSpeed = Mathf.Min(peakDownwardSpeed, verticalSpeed);
            }
            else if (!wasGrounded)
            {
                landingImpact = Mathf.InverseLerp(minimumImpactSpeed, fullImpactSpeed, -peakDownwardSpeed);
                landingAge = 0f;
                peakDownwardSpeed = 0f;
                if (landingImpact > 0.001f)
                {
                    ObservedLandingCount++;
                    LastLandingImpact = landingImpact;
                    Landed?.Invoke(landingImpact);
                }
            }

            wasGrounded = grounded;
            if (!grounded || landingImpact <= 0.001f || float.IsPositiveInfinity(landingAge))
            {
                return 0f;
            }

            landingAge += deltaTime;
            if (landingAge >= landingRecoveryDuration)
            {
                landingImpact = 0f;
                landingAge = float.PositiveInfinity;
                return 0f;
            }

            float compression;
            if (landingAge <= compressionDuration)
            {
                compression = Mathf.SmoothStep(0f, 1f, landingAge / compressionDuration);
            }
            else
            {
                float recovery = Mathf.InverseLerp(compressionDuration, landingRecoveryDuration, landingAge);
                compression = (1f - recovery) * (1f - recovery);
                float reboundWindow = Mathf.Sin(Mathf.Clamp01(recovery) * Mathf.PI);
                compression -= reboundWindow * 0.1f;
            }

            return compression * landingImpact;
        }

        private void ApplyPose(float landingPose)
        {
            Vector3 upAxis = motionRoot.up.normalized;
            Vector3 forwardAxis = motionRoot.forward.normalized;
            Vector3 rightAxis = motionRoot.right.normalized;
            float oneEightyScale = Mathf.Lerp(1f, 1.22f, Mathf.InverseLerp(100f, 180f, accumulatedPivotAngle));
            float supportWave = Mathf.Sin(pivotPhase) * pivotStrength;
            float pivotYaw = pivotDirection * maximumPivotPelvisYaw * pivotStrength * oneEightyScale;
            float counterYaw = -pivotDirection * maximumPivotCounterYaw * pivotStrength * oneEightyScale;

            Vector3 worldOffset = rightAxis
                    * (maximumPivotWeightShift * supportWave)
                - upAxis
                    * (maximumPivotCompression * pivotStrength + maximumLandingHipDrop * landingPose);
            appliedHipLocalOffset = hips.parent != null
                ? hips.parent.InverseTransformVector(worldOffset)
                : worldOffset;
            hips.localPosition += appliedHipLocalOffset;

            hips.rotation = Quaternion.AngleAxis(pivotYaw, upAxis) * hips.rotation;
            hips.rotation = Quaternion.AngleAxis(maximumLandingPelvisPitch * landingPose, rightAxis) * hips.rotation;
            waist.rotation = Quaternion.AngleAxis(counterYaw * 0.7f, upAxis) * waist.rotation;
            waist.rotation = Quaternion.AngleAxis(maximumLandingPelvisPitch * landingPose * 0.62f, rightAxis) * waist.rotation;
            chest.rotation = Quaternion.AngleAxis(counterYaw, upAxis) * chest.rotation;
            chest.rotation = Quaternion.AngleAxis(
                -maximumLandingChestCounterPitch * landingPose,
                rightAxis) * chest.rotation;

            float shoulderTrail = pivotDirection * pivotArmFollowThrough * pivotStrength * oneEightyScale;
            leftClavicle.rotation = Quaternion.AngleAxis(shoulderTrail + landingPose * 1.2f, forwardAxis)
                * leftClavicle.rotation;
            rightClavicle.rotation = Quaternion.AngleAxis(-shoulderTrail - landingPose * 1.2f, forwardAxis)
                * rightClavicle.rotation;
            float armSettle = maximumLandingArmSettle * landingPose;
            leftUpperArm.rotation = Quaternion.AngleAxis(-shoulderTrail * 0.55f + armSettle, rightAxis)
                * leftUpperArm.rotation;
            rightUpperArm.rotation = Quaternion.AngleAxis(shoulderTrail * 0.55f + armSettle, rightAxis)
                * rightUpperArm.rotation;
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
