using System;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Animation
{
    public enum PandaVerticalMotionPhase
    {
        Grounded,
        Takeoff,
        Ascending,
        Apex,
        Falling,
        Landing
    }

    public enum PandaLandingIntensity
    {
        None,
        Light,
        Heavy
    }

    public enum PandaLandingDirection
    {
        Stationary,
        Forward,
        Backward,
        Left,
        Right
    }

    [DefaultExecutionOrder(135)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaVerticalLocomotionPolish : MonoBehaviour
    {
        private static readonly int ArmedHash = Animator.StringToHash("Armed");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
        private static readonly int LandingDirectionXHash = Animator.StringToHash("LandingDirectionX");
        private static readonly int LandingDirectionYHash = Animator.StringToHash("LandingDirectionY");
        private static readonly int LandingPlanarSpeedHash = Animator.StringToHash("LandingPlanarSpeed");

        [SerializeField] private Transform motionRoot;

        [Header("Vertical phases")]
        [SerializeField, Range(0.05f, 0.25f)] private float takeoffDuration = 0.14f;
        [SerializeField, Range(0.4f, 2.5f)] private float apexSpeedWindow = 1.25f;
        [SerializeField, Range(3f, 12f)] private float fullAscentSpeed = 7.5f;
        [SerializeField, Range(4f, 18f)] private float fullFallSpeed = 10f;

        [Header("Landing absorption")]
        [SerializeField, Range(1f, 8f)] private float minimumImpactSpeed = 2.6f;
        [SerializeField, Range(5f, 18f)] private float fullImpactSpeed = 10f;
        [SerializeField, Range(0.35f, 0.85f)] private float heavyLandingThreshold = 0.58f;
        [SerializeField, Range(0.04f, 0.2f)] private float compressionDuration = 0.09f;
        [SerializeField, Range(0.08f, 0.28f)] private float heavyCompressionDuration = 0.14f;
        [SerializeField, Range(0.2f, 0.9f)] private float landingRecoveryDuration = 0.48f;
        [SerializeField, Range(0.35f, 1.2f)] private float heavyLandingRecoveryDuration = 0.72f;
        [SerializeField, Range(0f, 0.06f)] private float maximumLandingHipDrop = 0.03f;

        [Header("Advanced landing recovery")]
        [SerializeField, Range(0f, 8f)] private float bracedLandingPitchBonus = 2.8f;
        [SerializeField, Range(0f, 0.025f)] private float maximumBracedHipDrop = 0.009f;
        [SerializeField, Range(0.55f, 1f)] private float rollReadyLandingThreshold = 0.76f;
        [SerializeField, Range(2f, 9f)] private float rollReadyMinimumPlanarSpeed = 4.2f;
        [SerializeField, Range(0.55f, 1.1f)] private float rollRecoveryDuration = 0.8f;

        [Header("Directional landing")]
        [SerializeField, Range(0.1f, 2f)] private float minimumDirectionalSpeed = 0.65f;
        [SerializeField, Range(2f, 12f)] private float fullDirectionalSpeed = 6.5f;
        [SerializeField, Range(0f, 8f)] private float maximumDirectionalPitch = 4.2f;
        [SerializeField, Range(0f, 8f)] private float maximumDirectionalRoll = 4.6f;
        [SerializeField, Range(0f, 0.04f)] private float maximumDirectionalHipShift = 0.016f;
        [SerializeField, Range(0.4f, 1f)] private float backwardResponseMultiplier = 0.72f;

        [Header("Body motion")]
        [SerializeField, Range(0f, 0.04f)] private float takeoffHipCompression = 0.01f;
        [SerializeField, Range(0f, 0.03f)] private float ascentHipLift = 0.006f;
        [SerializeField, Range(0f, 10f)] private float takeoffBodyPitch = 3.8f;
        [SerializeField, Range(0f, 8f)] private float ascentBodyPitch = 2.2f;
        [SerializeField, Range(0f, 8f)] private float apexBodySettle = 1.6f;
        [SerializeField, Range(0f, 10f)] private float fallBodyPitch = 3.2f;
        [SerializeField, Range(0f, 12f)] private float landingBodyPitch = 6.2f;
        [SerializeField, Range(0.2f, 1f)] private float armedBodyMotionMultiplier = 0.58f;

        [Header("Responsive jump pose")]
        [SerializeField, Range(0.35f, 1f)] private float shortHopAscentMultiplier = 0.68f;
        [SerializeField, Range(1f, 1.8f)] private float shortHopApexSettleMultiplier = 1.28f;

        [Header("Foot IK coordination")]
        [SerializeField, Range(1f, 40f)] private float footIkReleaseSpeed = 30f;
        [SerializeField, Range(1f, 30f)] private float footIkReacquireSpeed = 11f;
        [SerializeField, Range(0.04f, 0.3f)] private float landingFootReacquireDuration = 0.16f;
        [SerializeField, Range(0.4f, 0.8f)] private float rollFootReleaseFraction = 0.62f;
        [SerializeField, Range(0.75f, 1f)] private float rollFootReacquireFraction = 0.92f;
        [SerializeField, Range(0.55f, 0.9f)] private float traversalFootReacquireFraction = 0.76f;

        private Animator animator;
        private PandaMeshyAnimatorDriver animatorDriver;
        private ThirdPersonMotor motor;
        private CharacterTraversalController traversal;
        private Transform hips;
        private Transform waist;
        private Transform chest;
        private Transform head;
        private bool hasArmedParameter;
        private bool hasGroundedParameter;
        private bool hasVerticalSpeedParameter;
        private bool hasLandingDirectionXParameter;
        private bool hasLandingDirectionYParameter;
        private bool hasLandingPlanarSpeedParameter;
        private bool wasGrounded = true;
        private float airborneAge;
        private float peakDownwardSpeed;
        private float landingImpact;
        private float landingAge = float.PositiveInfinity;
        private float activeCompressionDuration;
        private float activeLandingRecoveryDuration;
        private Vector2 landingDirection;
        private float landingDirectionWeight;
        private float currentFootIkWeightMultiplier = 1f;
        private Vector3 appliedHipLocalOffset;
        private LandingRecoveryKind activeLandingRecoveryKind;

        public event Action<float> Landed;

        public bool IsRigReady => animator != null
            && motionRoot != null
            && hips != null
            && waist != null
            && chest != null
            && head != null;
        public bool IsDirectionalLandingReady => animatorDriver != null
            && hasLandingDirectionXParameter
            && hasLandingDirectionYParameter
            && hasLandingPlanarSpeedParameter;
        public PandaVerticalMotionPhase CurrentPhase { get; private set; } = PandaVerticalMotionPhase.Grounded;
        public float CurrentFootIkWeightMultiplier => currentFootIkWeightMultiplier;
        public float LastLandingImpact { get; private set; }
        public float LastLandingPlanarSpeedMetersPerSecond { get; private set; }
        public Vector2 LastLandingDirection { get; private set; }
        public PandaLandingDirection LastLandingDirectionKind { get; private set; }
        public PandaLandingIntensity CurrentLandingIntensity { get; private set; }
        public float CurrentLandingPoseWeight { get; private set; }
        public float PeakDownwardSpeed { get; private set; }
        public float PeakAbsoluteBodyAngleDegrees { get; private set; }
        public float PeakDirectionalLandingAngleDegrees { get; private set; }
        public int ObservedLandingCount { get; private set; }
        public bool HasObservedTakeoff { get; private set; }
        public bool HasObservedAscent { get; private set; }
        public bool HasObservedApex { get; private set; }
        public bool HasObservedFall { get; private set; }
        public bool HasObservedLightLanding { get; private set; }
        public bool HasObservedHeavyLanding { get; private set; }
        public bool HasObservedDirectionalLanding { get; private set; }
        public bool HasObservedForwardLanding { get; private set; }
        public bool HasObservedBackwardLanding { get; private set; }
        public bool HasObservedLateralLanding { get; private set; }
        public bool HasObservedFootIkRelease { get; private set; }
        public bool HasObservedFootIkReacquire { get; private set; }
        public bool HasObservedMotorTakeoff { get; private set; }
        public bool HasObservedJumpCut { get; private set; }
        public LandingRecoveryKind LastLandingRecoveryKind { get; private set; }
        public LandingRecoveryKind CurrentLandingRecoveryKind => CurrentPhase == PandaVerticalMotionPhase.Landing
            ? activeLandingRecoveryKind
            : LandingRecoveryKind.None;
        public bool HasObservedBracedRecovery { get; private set; }
        public bool HasObservedRollReadyRecovery { get; private set; }
        public bool HasObservedRollFootIkRelease { get; private set; }
        public bool HasObservedRollFootIkReacquire { get; private set; }
        public bool HasObservedTraversalFootIkRelease { get; private set; }
        public bool HasObservedTraversalFootIkReacquire { get; private set; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveRig();
            CacheAnimatorParameters();
        }

        private void OnEnable()
        {
            ResolveRig();
            CacheAnimatorParameters();
            wasGrounded = ResolveGrounded();
            airborneAge = 0f;
            peakDownwardSpeed = 0f;
            landingImpact = 0f;
            landingAge = float.PositiveInfinity;
            activeCompressionDuration = compressionDuration;
            activeLandingRecoveryDuration = landingRecoveryDuration;
            landingDirection = Vector2.zero;
            landingDirectionWeight = 0f;
            currentFootIkWeightMultiplier = wasGrounded ? 1f : 0f;
            appliedHipLocalOffset = Vector3.zero;
            activeLandingRecoveryKind = LandingRecoveryKind.None;
            CurrentPhase = wasGrounded
                ? PandaVerticalMotionPhase.Grounded
                : PandaVerticalMotionPhase.Falling;
            ResetObservedMetrics();
        }

        private void OnDisable()
        {
            ClearHipOffset();
            currentFootIkWeightMultiplier = 1f;
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            motor = null;
            ResolveRig();
            CacheAnimatorParameters();
            wasGrounded = ResolveGrounded();
        }

        private void Update()
        {
            // Animator evaluation replaces rotations every frame; translation needs explicit cleanup.
            ClearHipOffset();
        }

        private void LateUpdate()
        {
            if (!ResolveRig())
            {
                return;
            }

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            if (traversal != null && traversal.IsTraversing)
            {
                UpdateTraversalFootIkCoordination(deltaTime);
                CurrentPhase = PandaVerticalMotionPhase.Grounded;
                CurrentLandingIntensity = PandaLandingIntensity.None;
                CurrentLandingPoseWeight = 0f;
                wasGrounded = true;
                return;
            }

            bool grounded = ResolveGrounded();
            float verticalSpeed = ResolveVerticalSpeed();
            UpdateVerticalPhase(grounded, verticalSpeed, deltaTime);
            UpdateFootIkCoordination(grounded, deltaTime);
            ApplyBodyPose(verticalSpeed);
            wasGrounded = grounded;
        }

        private void UpdateVerticalPhase(bool grounded, float verticalSpeed, float deltaTime)
        {
            if (!grounded)
            {
                bool motorTakeoff = motor != null && motor.enabled && motor.JumpedThisFrame;
                if (wasGrounded || motorTakeoff)
                {
                    airborneAge = 0f;
                    peakDownwardSpeed = 0f;
                    landingAge = float.PositiveInfinity;
                    landingImpact = 0f;
                    landingDirection = Vector2.zero;
                    landingDirectionWeight = 0f;
                    activeLandingRecoveryKind = LandingRecoveryKind.None;
                    CurrentLandingIntensity = PandaLandingIntensity.None;
                    CurrentLandingPoseWeight = 0f;
                }

                HasObservedMotorTakeoff |= motorTakeoff;
                HasObservedJumpCut |= motor != null
                    && motor.enabled
                    && motor.JumpCutAppliedThisJump;

                airborneAge += deltaTime;
                peakDownwardSpeed = Mathf.Min(peakDownwardSpeed, verticalSpeed);
                PeakDownwardSpeed = Mathf.Max(PeakDownwardSpeed, -peakDownwardSpeed);

                if (verticalSpeed > apexSpeedWindow)
                {
                    CurrentPhase = airborneAge <= takeoffDuration
                        ? PandaVerticalMotionPhase.Takeoff
                        : PandaVerticalMotionPhase.Ascending;
                    HasObservedTakeoff |= CurrentPhase == PandaVerticalMotionPhase.Takeoff;
                    HasObservedAscent = true;
                }
                else if (verticalSpeed >= -apexSpeedWindow)
                {
                    CurrentPhase = PandaVerticalMotionPhase.Apex;
                    HasObservedApex = true;
                }
                else
                {
                    CurrentPhase = PandaVerticalMotionPhase.Falling;
                    HasObservedFall = true;
                }

                return;
            }

            if (!wasGrounded)
            {
                float impactSpeed = motor != null && motor.enabled && motor.LandedThisFrame
                    ? motor.LastLandingSpeed
                    : -peakDownwardSpeed;
                landingImpact = Mathf.Clamp01(
                    Mathf.InverseLerp(minimumImpactSpeed, fullImpactSpeed, impactSpeed));
                activeCompressionDuration = Mathf.Lerp(
                    compressionDuration,
                    heavyCompressionDuration,
                    landingImpact);
                activeLandingRecoveryDuration = Mathf.Lerp(
                    landingRecoveryDuration,
                    heavyLandingRecoveryDuration,
                    landingImpact);
                landingAge = 0f;
                LastLandingImpact = landingImpact;
                CurrentLandingIntensity = landingImpact >= heavyLandingThreshold
                    ? PandaLandingIntensity.Heavy
                    : PandaLandingIntensity.Light;
                CaptureLandingDirection();
                if (motor != null && motor.enabled && motor.LandedThisFrame)
                {
                    activeLandingRecoveryDuration = Mathf.Max(
                        activeLandingRecoveryDuration,
                        motor.LastLandingRecoveryDuration);
                    activeLandingRecoveryKind = motor.LastLandingRecoveryKind;
                }
                else if (landingImpact >= rollReadyLandingThreshold
                    && LastLandingPlanarSpeedMetersPerSecond >= rollReadyMinimumPlanarSpeed)
                {
                    activeLandingRecoveryKind = LandingRecoveryKind.RollReady;
                }
                else
                {
                    activeLandingRecoveryKind = landingImpact >= heavyLandingThreshold
                        ? LandingRecoveryKind.Braced
                        : LandingRecoveryKind.Soft;
                }

                if (activeLandingRecoveryKind == LandingRecoveryKind.RollReady)
                {
                    activeLandingRecoveryDuration = Mathf.Max(
                        activeLandingRecoveryDuration,
                        rollRecoveryDuration);
                }

                LastLandingRecoveryKind = activeLandingRecoveryKind;
                ObservedLandingCount++;
                HasObservedHeavyLanding |= CurrentLandingIntensity == PandaLandingIntensity.Heavy;
                HasObservedLightLanding |= CurrentLandingIntensity == PandaLandingIntensity.Light;
                HasObservedBracedRecovery |= activeLandingRecoveryKind == LandingRecoveryKind.Braced;
                HasObservedRollReadyRecovery |= activeLandingRecoveryKind == LandingRecoveryKind.RollReady;
                Landed?.Invoke(landingImpact);
                peakDownwardSpeed = 0f;
            }

            if (!float.IsPositiveInfinity(landingAge)
                && landingAge < activeLandingRecoveryDuration)
            {
                landingAge += deltaTime;
                CurrentPhase = PandaVerticalMotionPhase.Landing;
            }
            else
            {
                landingAge = float.PositiveInfinity;
                landingImpact = 0f;
                landingDirection = Vector2.zero;
                landingDirectionWeight = 0f;
                activeLandingRecoveryKind = LandingRecoveryKind.None;
                CurrentLandingIntensity = PandaLandingIntensity.None;
                CurrentLandingPoseWeight = 0f;
                CurrentPhase = PandaVerticalMotionPhase.Grounded;
            }
        }

        private void UpdateFootIkCoordination(bool grounded, float deltaTime)
        {
            bool authoredRoll = CurrentPhase == PandaVerticalMotionPhase.Landing
                && activeLandingRecoveryKind == LandingRecoveryKind.RollReady;
            float landingReacquire;
            if (authoredRoll)
            {
                float recoveryProgress = Mathf.Clamp01(
                    landingAge / Mathf.Max(0.01f, activeLandingRecoveryDuration));
                landingReacquire = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(
                        rollFootReleaseFraction,
                        Mathf.Max(rollFootReleaseFraction + 0.01f, rollFootReacquireFraction),
                        recoveryProgress));
            }
            else
            {
                landingReacquire = CurrentPhase == PandaVerticalMotionPhase.Landing
                    ? Mathf.SmoothStep(
                        0f,
                        1f,
                        Mathf.Clamp01(landingAge / Mathf.Max(0.01f, landingFootReacquireDuration)))
                    : 1f;
            }

            float target = grounded ? landingReacquire : 0f;
            float response = target < currentFootIkWeightMultiplier
                ? footIkReleaseSpeed
                : footIkReacquireSpeed;
            float blend = 1f - Mathf.Exp(-Mathf.Max(0.1f, response) * deltaTime);
            currentFootIkWeightMultiplier = Mathf.Lerp(currentFootIkWeightMultiplier, target, blend);

            HasObservedFootIkRelease |= !grounded && currentFootIkWeightMultiplier <= 0.15f;
            HasObservedFootIkReacquire |= grounded
                && ObservedLandingCount > 0
                && currentFootIkWeightMultiplier >= 0.8f;
            HasObservedRollFootIkRelease |= authoredRoll
                && currentFootIkWeightMultiplier <= 0.15f;
            HasObservedRollFootIkReacquire |= grounded
                && LastLandingRecoveryKind == LandingRecoveryKind.RollReady
                && currentFootIkWeightMultiplier >= 0.8f;
        }

        private void UpdateTraversalFootIkCoordination(float deltaTime)
        {
            float progress = traversal != null ? traversal.NormalizedTime : 0f;
            float target = progress < traversalFootReacquireFraction
                ? 0f
                : Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(traversalFootReacquireFraction, 0.98f, progress));
            float response = target < currentFootIkWeightMultiplier
                ? footIkReleaseSpeed
                : footIkReacquireSpeed;
            float blend = 1f - Mathf.Exp(-Mathf.Max(0.1f, response) * deltaTime);
            currentFootIkWeightMultiplier = Mathf.Lerp(currentFootIkWeightMultiplier, target, blend);
            HasObservedTraversalFootIkRelease |= currentFootIkWeightMultiplier <= 0.15f;
            HasObservedTraversalFootIkReacquire |= progress >= traversalFootReacquireFraction
                && currentFootIkWeightMultiplier >= 0.78f;
        }

        private void ApplyBodyPose(float verticalSpeed)
        {
            float takeoff = 0f;
            if (CurrentPhase == PandaVerticalMotionPhase.Takeoff)
            {
                float progress = Mathf.Clamp01(airborneAge / Mathf.Max(0.01f, takeoffDuration));
                takeoff = Mathf.Sin(progress * Mathf.PI);
            }

            float ascent = CurrentPhase == PandaVerticalMotionPhase.Ascending
                ? Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(apexSpeedWindow, fullAscentSpeed, verticalSpeed))
                : 0f;
            float apex = CurrentPhase == PandaVerticalMotionPhase.Apex
                ? 1f - Mathf.Clamp01(Mathf.Abs(verticalSpeed) / Mathf.Max(0.01f, apexSpeedWindow))
                : 0f;
            float fall = CurrentPhase == PandaVerticalMotionPhase.Falling
                ? Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(apexSpeedWindow, fullFallSpeed, -verticalSpeed))
                : 0f;
            bool authoredRoll = CurrentPhase == PandaVerticalMotionPhase.Landing
                && activeLandingRecoveryKind == LandingRecoveryKind.RollReady;
            float landing = authoredRoll ? 0f : ResolveLandingPose();
            CurrentLandingPoseWeight = landing;
            bool armed = hasArmedParameter && animator.GetBool(ArmedHash);
            float bodyScale = armed ? armedBodyMotionMultiplier : 1f;
            bool shortHop = motor != null && motor.enabled && motor.JumpCutAppliedThisJump;
            float responsiveAscent = shortHop ? shortHopAscentMultiplier : 1f;
            float responsiveApex = shortHop ? shortHopApexSettleMultiplier : 1f;
            float directionalEnvelope = landing
                * landingDirectionWeight
                * Mathf.Lerp(0.55f, 1f, landingImpact);
            float directionalPitchInput = landingDirection.y >= 0f
                ? landingDirection.y
                : landingDirection.y * backwardResponseMultiplier;
            float directionalPitch = directionalPitchInput
                * maximumDirectionalPitch
                * directionalEnvelope
                * bodyScale;
            float directionalRoll = -landingDirection.x
                * maximumDirectionalRoll
                * directionalEnvelope
                * bodyScale;
            float recoveryBrace = activeLandingRecoveryKind == LandingRecoveryKind.Braced
                ? bracedLandingPitchBonus
                : 0f;
            recoveryBrace *= landing * bodyScale;

            Vector3 upAxis = motionRoot.up.normalized;
            Vector3 rightAxis = motionRoot.right.normalized;
            Vector3 forwardAxis = motionRoot.forward.normalized;
            Vector3 travelAxis = rightAxis * landingDirection.x
                + forwardAxis * landingDirection.y;
            Vector3 worldOffset = upAxis * (ascentHipLift * ascent)
                - upAxis * (takeoffHipCompression * takeoff + maximumLandingHipDrop * landing)
                - upAxis * (maximumBracedHipDrop * landing
                    * (activeLandingRecoveryKind == LandingRecoveryKind.Braced ? 1f : 0f))
                + travelAxis * (maximumDirectionalHipShift * directionalEnvelope);
            appliedHipLocalOffset = hips.parent != null
                ? hips.parent.InverseTransformVector(worldOffset)
                : worldOffset;
            hips.localPosition += appliedHipLocalOffset;

            float forwardPitch = (takeoffBodyPitch * takeoff
                    + ascentBodyPitch * ascent * responsiveAscent
                    + fallBodyPitch * fall
                    + landingBodyPitch * landing)
                * bodyScale
                + directionalPitch
                + recoveryBrace;
            float apexSettle = apexBodySettle * apex * responsiveApex * bodyScale;
            hips.rotation = Quaternion.AngleAxis(forwardPitch * 0.55f, rightAxis) * hips.rotation;
            hips.rotation = Quaternion.AngleAxis(directionalRoll * 0.34f, forwardAxis) * hips.rotation;
            waist.rotation = Quaternion.AngleAxis(forwardPitch * 0.62f - apexSettle * 0.35f, rightAxis)
                * waist.rotation;
            waist.rotation = Quaternion.AngleAxis(directionalRoll * 0.58f, forwardAxis) * waist.rotation;
            chest.rotation = Quaternion.AngleAxis(-forwardPitch * 0.42f + apexSettle, rightAxis)
                * chest.rotation;
            chest.rotation = Quaternion.AngleAxis(-directionalRoll * 0.2f, forwardAxis) * chest.rotation;
            head.rotation = Quaternion.AngleAxis(-forwardPitch * 0.18f - apexSettle * 0.45f, rightAxis)
                * head.rotation;
            head.rotation = Quaternion.AngleAxis(-directionalRoll * 0.12f, forwardAxis) * head.rotation;

            PeakAbsoluteBodyAngleDegrees = Mathf.Max(
                PeakAbsoluteBodyAngleDegrees,
                Mathf.Abs(forwardPitch),
                Mathf.Abs(apexSettle));
            PeakDirectionalLandingAngleDegrees = Mathf.Max(
                PeakDirectionalLandingAngleDegrees,
                Mathf.Abs(directionalPitch),
                Mathf.Abs(directionalRoll));
        }

        private float ResolveLandingPose()
        {
            if (CurrentPhase != PandaVerticalMotionPhase.Landing
                || float.IsPositiveInfinity(landingAge))
            {
                return 0f;
            }

            float compression;
            if (landingAge <= activeCompressionDuration)
            {
                compression = Mathf.SmoothStep(
                    0f,
                    1f,
                    landingAge / Mathf.Max(0.01f, activeCompressionDuration));
            }
            else
            {
                float recovery = Mathf.InverseLerp(
                    activeCompressionDuration,
                    activeLandingRecoveryDuration,
                    landingAge);
                compression = (1f - recovery) * (1f - recovery);
                compression -= Mathf.Sin(Mathf.Clamp01(recovery) * Mathf.PI) * 0.08f;
            }

            // Even a short hop needs a readable but restrained contact pose.
            float readableImpact = Mathf.Lerp(0.28f, 1f, landingImpact);
            return compression * readableImpact;
        }

        private void CaptureLandingDirection()
        {
            animatorDriver ??= GetComponent<PandaMeshyAnimatorDriver>();
            Vector2 direction = Vector2.zero;
            float planarSpeed = 0f;
            if (animatorDriver != null && animatorDriver.isActiveAndEnabled)
            {
                direction = animatorDriver.CurrentLandingDirection;
                planarSpeed = animatorDriver.CurrentLandingPlanarSpeedMetersPerSecond;
            }
            else if (motor != null && motor.enabled)
            {
                Vector3 localVelocity = motionRoot.InverseTransformDirection(motor.ActualPlanarVelocity);
                planarSpeed = new Vector2(localVelocity.x, localVelocity.z).magnitude;
                if (planarSpeed > 0.001f)
                {
                    direction = new Vector2(localVelocity.x, localVelocity.z) / planarSpeed;
                }
            }
            else if (hasLandingDirectionXParameter && hasLandingDirectionYParameter)
            {
                direction = Vector2.ClampMagnitude(
                    new Vector2(
                        animator.GetFloat(LandingDirectionXHash),
                        animator.GetFloat(LandingDirectionYHash)),
                    1f);
                planarSpeed = hasLandingPlanarSpeedParameter
                    ? animator.GetFloat(LandingPlanarSpeedHash) * fullDirectionalSpeed
                    : direction.magnitude * fullDirectionalSpeed;
            }

            if (direction.sqrMagnitude > 0.0001f)
            {
                direction.Normalize();
            }

            landingDirectionWeight = Mathf.Clamp01(
                Mathf.InverseLerp(minimumDirectionalSpeed, fullDirectionalSpeed, planarSpeed));
            landingDirection = landingDirectionWeight > 0f ? direction : Vector2.zero;
            LastLandingDirection = landingDirection;
            LastLandingPlanarSpeedMetersPerSecond = planarSpeed;
            LastLandingDirectionKind = ResolveLandingDirectionKind(landingDirection);
            HasObservedDirectionalLanding |= landingDirectionWeight >= 0.08f;
            HasObservedForwardLanding |= LastLandingDirectionKind == PandaLandingDirection.Forward;
            HasObservedBackwardLanding |= LastLandingDirectionKind == PandaLandingDirection.Backward;
            HasObservedLateralLanding |= LastLandingDirectionKind == PandaLandingDirection.Left
                || LastLandingDirectionKind == PandaLandingDirection.Right;
        }

        private static PandaLandingDirection ResolveLandingDirectionKind(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0.01f)
            {
                return PandaLandingDirection.Stationary;
            }

            if (Mathf.Abs(direction.y) >= Mathf.Abs(direction.x))
            {
                return direction.y >= 0f
                    ? PandaLandingDirection.Forward
                    : PandaLandingDirection.Backward;
            }

            return direction.x >= 0f
                ? PandaLandingDirection.Right
                : PandaLandingDirection.Left;
        }

        private bool ResolveRig()
        {
            animator ??= GetComponent<Animator>();
            animatorDriver ??= GetComponent<PandaMeshyAnimatorDriver>();
            motionRoot ??= transform.root;
            if (motor == null && motionRoot != null)
            {
                motor = motionRoot.GetComponent<ThirdPersonMotor>()
                    ?? GetComponentInParent<ThirdPersonMotor>();
            }

            traversal ??= motionRoot != null
                ? motionRoot.GetComponent<CharacterTraversalController>()
                    ?? GetComponentInParent<CharacterTraversalController>()
                : GetComponentInParent<CharacterTraversalController>();

            hips ??= FindDescendant("Hip") ?? FindDescendant("Pelvis");
            waist ??= FindDescendant("Waist") ?? FindDescendant("Spine01");
            chest ??= FindDescendant("Spine02") ?? waist;
            head ??= FindDescendant("Head") ?? FindDescendant("Neck") ?? chest;
            return IsRigReady;
        }

        private bool ResolveGrounded()
        {
            if (traversal != null && traversal.IsTraversing)
            {
                return true;
            }

            if (motor != null && motor.enabled)
            {
                return motor.IsGrounded;
            }

            return !hasGroundedParameter || animator.GetBool(GroundedHash);
        }

        private float ResolveVerticalSpeed()
        {
            if (traversal != null && traversal.IsTraversing)
            {
                return 0f;
            }

            if (motor != null && motor.enabled)
            {
                return motor.VerticalVelocity;
            }

            return hasVerticalSpeedParameter ? animator.GetFloat(VerticalSpeedHash) : 0f;
        }

        private void CacheAnimatorParameters()
        {
            hasArmedParameter = false;
            hasGroundedParameter = false;
            hasVerticalSpeedParameter = false;
            hasLandingDirectionXParameter = false;
            hasLandingDirectionYParameter = false;
            hasLandingPlanarSpeedParameter = false;
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                AnimatorControllerParameter parameter = parameters[i];
                hasArmedParameter |= parameter.nameHash == ArmedHash
                    && parameter.type == AnimatorControllerParameterType.Bool;
                hasGroundedParameter |= parameter.nameHash == GroundedHash
                    && parameter.type == AnimatorControllerParameterType.Bool;
                hasVerticalSpeedParameter |= parameter.nameHash == VerticalSpeedHash
                    && parameter.type == AnimatorControllerParameterType.Float;
                hasLandingDirectionXParameter |= parameter.nameHash == LandingDirectionXHash
                    && parameter.type == AnimatorControllerParameterType.Float;
                hasLandingDirectionYParameter |= parameter.nameHash == LandingDirectionYHash
                    && parameter.type == AnimatorControllerParameterType.Float;
                hasLandingPlanarSpeedParameter |= parameter.nameHash == LandingPlanarSpeedHash
                    && parameter.type == AnimatorControllerParameterType.Float;
            }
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

        private void ClearHipOffset()
        {
            if (hips != null && appliedHipLocalOffset.sqrMagnitude > 0f)
            {
                hips.localPosition -= appliedHipLocalOffset;
            }

            appliedHipLocalOffset = Vector3.zero;
        }

        private void ResetObservedMetrics()
        {
            LastLandingImpact = 0f;
            LastLandingPlanarSpeedMetersPerSecond = 0f;
            LastLandingDirection = Vector2.zero;
            LastLandingDirectionKind = PandaLandingDirection.Stationary;
            CurrentLandingIntensity = PandaLandingIntensity.None;
            CurrentLandingPoseWeight = 0f;
            PeakDownwardSpeed = 0f;
            PeakAbsoluteBodyAngleDegrees = 0f;
            PeakDirectionalLandingAngleDegrees = 0f;
            ObservedLandingCount = 0;
            HasObservedTakeoff = false;
            HasObservedAscent = false;
            HasObservedApex = false;
            HasObservedFall = false;
            HasObservedLightLanding = false;
            HasObservedHeavyLanding = false;
            HasObservedDirectionalLanding = false;
            HasObservedForwardLanding = false;
            HasObservedBackwardLanding = false;
            HasObservedLateralLanding = false;
            HasObservedFootIkRelease = false;
            HasObservedFootIkReacquire = false;
            HasObservedMotorTakeoff = false;
            HasObservedJumpCut = false;
            LastLandingRecoveryKind = LandingRecoveryKind.None;
            HasObservedBracedRecovery = false;
            HasObservedRollReadyRecovery = false;
            HasObservedRollFootIkRelease = false;
            HasObservedRollFootIkReacquire = false;
            HasObservedTraversalFootIkRelease = false;
            HasObservedTraversalFootIkReacquire = false;
        }
    }
}
