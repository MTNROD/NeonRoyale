using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace NeonRoyale.Animation
{
    public enum PandaFootSide
    {
        Left,
        Right
    }

    public readonly struct PandaFootPlantEvent
    {
        public PandaFootPlantEvent(
            PandaFootSide side,
            Transform foot,
            Vector3 point,
            Vector3 normal,
            Collider collider,
            float normalizedSpeed,
            float turnWeight,
            float downwardSpeed)
        {
            Side = side;
            Foot = foot;
            Point = point;
            Normal = normal;
            Collider = collider;
            NormalizedSpeed = normalizedSpeed;
            TurnWeight = turnWeight;
            DownwardSpeed = downwardSpeed;
        }

        public PandaFootSide Side { get; }
        public Transform Foot { get; }
        public Vector3 Point { get; }
        public Vector3 Normal { get; }
        public Collider Collider { get; }
        public float NormalizedSpeed { get; }
        public float TurnWeight { get; }
        public float DownwardSpeed { get; }
    }

    [DefaultExecutionOrder(90)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaFootPlacementPolish : MonoBehaviour
    {
        public const string RigObjectName = "Panda Foot Placement Rig";

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int TurnRateHash = Animator.StringToHash("TurnRate");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int GaitPlaybackRateHash = Animator.StringToHash("GaitPlaybackRate");
        private static readonly int AccelerationHash = Animator.StringToHash("Acceleration");
        private static readonly int DirectionChangeHash = Animator.StringToHash("DirectionChange");

        [SerializeField] private Transform motionRoot;

        [Header("Ground detection")]
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField, Range(0.1f, 0.6f)] private float castHeight = 0.34f;
        [SerializeField, Range(0.25f, 1.2f)] private float castDistance = 0.74f;
        [SerializeField, Range(0.01f, 0.08f)] private float fallbackSphereRadius = 0.04f;
        [SerializeField, Range(15f, 70f)] private float maximumGroundSlope = 52f;
        [SerializeField, Range(0f, 0.03f)] private float soleOffset = 0.004f;
        [SerializeField, Range(0.05f, 0.35f)] private float maximumStepUp = 0.22f;
        [SerializeField, Range(0.08f, 0.45f)] private float maximumStepDown = 0.3f;
        [SerializeField, Range(0.05f, 0.35f)] private float plantReleaseHeight = 0.2f;

        [Header("Foot placement")]
        [SerializeField, Range(0f, 1f)] private float runPlacementWeight = 0.42f;
        [SerializeField, Range(0f, 1f)] private float footRotationWeight = 0.55f;
        [SerializeField, Range(0f, 0.05f)] private float flatGroundPositionDeadZone = 0.012f;
        [SerializeField, Range(0.02f, 0.15f)] private float fullPositionCorrectionHeight = 0.065f;
        [SerializeField, Range(0f, 10f)] private float flatGroundSlopeDeadZone = 3f;
        [SerializeField, Range(5f, 35f)] private float fullSlopeCorrectionAngle = 16f;
        [SerializeField, Range(0f, 45f)] private float maximumFootTilt = 28f;
        [SerializeField, Range(0f, 1f)] private float kneeHintWeight = 0.42f;
        [SerializeField, Range(0.1f, 0.6f)] private float kneeHintDistance = 0.28f;
        [SerializeField, Range(1f, 30f)] private float positionResponseSpeed = 18f;
        [SerializeField, Range(1f, 30f)] private float rotationResponseSpeed = 14f;

        [Header("Adaptive planting")]
        [SerializeField, Range(0f, 1f)] private float footLockStrength = 0.88f;
        [SerializeField, Range(0f, 1f)] private float runningFootLockStrength = 0.68f;
        [SerializeField, Range(0.01f, 0.08f)] private float footLockEnterHeight = 0.035f;
        [SerializeField, Range(0.04f, 0.2f)] private float footLockReleaseHeight = 0.105f;
        [SerializeField, Range(0.2f, 4f)] private float maximumPlantVelocity = 2.2f;
        [SerializeField, Range(0.05f, 1.5f)] private float plantLiftReleaseVelocity = 0.48f;
        [SerializeField, Range(0.08f, 0.35f)] private float maximumPlantDistance = 0.19f;
        [SerializeField, Range(0.15f, 0.8f)] private float walkingPlantDuration = 0.48f;
        [SerializeField, Range(0.12f, 0.6f)] private float runningPlantDuration = 0.3f;
        [SerializeField, Range(1f, 40f)] private float plantResponseSpeed = 22f;
        [SerializeField, Range(1f, 40f)] private float releaseResponseSpeed = 16f;
        [SerializeField, Range(0f, 0.08f)] private float adaptiveStrideReach = 0.036f;
        [SerializeField, Range(0.2f, 1f)] private float directionChangeReleaseThreshold = 0.58f;
        [SerializeField, Range(0.1f, 1f)] private float pivotReleaseThreshold = 0.38f;

        [Header("Pelvis adaptation")]
        [SerializeField, Range(0f, 0.2f)] private float maximumPelvisDrop = 0.11f;
        [SerializeField, Range(0f, 0.12f)] private float maximumPelvisRise = 0.055f;
        [SerializeField, Range(0f, 1f)] private float pelvisInfluence = 0.9f;
        [SerializeField, Range(0f, 1f)] private float runningPelvisInfluence = 0.58f;
        [SerializeField, Range(1f, 30f)] private float pelvisResponseSpeed = 10f;
        [SerializeField, Range(0f, 1f)] private float minimumPelvisSupportWeight = 0.18f;

        [Header("Slope locomotion support")]
        [SerializeField, Range(1f, 30f)] private float supportNormalResponseSpeed = 11f;
        [SerializeField, Range(0.5f, 1f)] private float minimumSlopeStrideScale = 0.78f;
        [SerializeField, Range(0f, 0.06f)] private float maximumSlopeSwingClearance = 0.018f;
        [SerializeField, Range(0f, 0.06f)] private float maximumSlopePelvisCompression = 0.022f;

        [Header("Turn in place")]
        [SerializeField, Range(0f, 0.15f)] private float turnStepHeight = 0.055f;
        [SerializeField, Range(0f, 30f)] private float turnStepYaw = 13f;
        [SerializeField, Range(1f, 14f)] private float turnStepFrequency = 7f;
        [SerializeField, Range(1f, 2f)] private float largePivotStepScale = 1.45f;
        [SerializeField, Range(1f, 2.5f)] private float largePivotYawScale = 1.75f;

        private readonly RaycastHit[] groundHits = new RaycastHit[16];
        private Animator animator;
        private PandaVerticalLocomotionPolish verticalLocomotion;
        private RigBuilder rigBuilder;
        private Rig footRig;
        private OverrideTransform pelvisConstraint;
        private Transform hips;
        private FootChain leftFoot;
        private FootChain rightFoot;
        private Coroutine rigRebuildRoutine;
        private float turnPhase;
        private float currentPelvisOffset;
        private int groundedFootCount;
        private int lockedFootCount;
        private bool rigReady;
        private Vector3 currentSupportNormal = Vector3.up;
        private float currentSlopeAngleDegrees;
        private float currentSlopeStrideScale = 1f;
        private float currentSlopeCompressionMeters;

        public event Action<PandaFootPlantEvent> FootPlanted;

        public bool IsRigReady => rigReady
            && footRig != null
            && pelvisConstraint != null
            && leftFoot?.IsUsable == true
            && rightFoot?.IsUsable == true;
        public bool HasResolvedGroundContact { get; private set; }
        public float CurrentRigWeight => footRig != null ? footRig.weight : 0f;
        public float CurrentPelvisOffsetMeters => currentPelvisOffset * CurrentRigWeight;
        public float PeakAbsolutePelvisAdjustmentMeters { get; private set; }
        public float PeakAbsoluteTerrainElevationMeters { get; private set; }
        public float PeakFootConstraintWeight { get; private set; }
        public float PeakFlatGroundFootConstraintWeight { get; private set; }
        public bool HasObservedFlatGround { get; private set; }
        public int GroundedFootCount => groundedFootCount;
        public int LockedFootCount => lockedFootCount;
        public bool HasObservedFootLock { get; private set; }
        public float PeakFootLockWeight { get; private set; }
        public float PeakPreventedFootSlipMeters { get; private set; }
        public float PeakAdaptiveStrideCorrectionMeters { get; private set; }
        public float PeakLockedFootDriftMeters { get; private set; }
        public bool AdaptivePlantingEnabled => footLockStrength > 0.01f
            && runningFootLockStrength > 0.01f
            && footLockReleaseHeight > footLockEnterHeight
            && maximumPlantDistance > 0.01f;
        public Rig PlacementRig => footRig;
        public bool IsVerticalCoordinationReady => verticalLocomotion != null
            && verticalLocomotion.isActiveAndEnabled;
        public int ObservedFootPlantCount { get; private set; }
        public bool HasObservedLeftFootPlant { get; private set; }
        public bool HasObservedRightFootPlant { get; private set; }
        public PandaFootSide LastObservedFootSide { get; private set; }
        public bool HasSlopeSupport { get; private set; }
        public bool HasObservedSlope { get; private set; }
        public Vector3 CurrentSupportNormal => currentSupportNormal;
        public float CurrentSlopeAngleDegrees => currentSlopeAngleDegrees;
        public float CurrentSlopeStrideScale => currentSlopeStrideScale;
        public float CurrentSlopeCompressionMeters => currentSlopeCompressionMeters;
        public float PeakObservedSlopeAngleDegrees { get; private set; }
        public float PeakSlopeSwingClearanceMeters { get; private set; }
        public float MinimumObservedSlopeStrideScale { get; private set; } = 1f;
        public float PeakSlopeCompressionMeters { get; private set; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            verticalLocomotion = GetComponent<PandaVerticalLocomotionPolish>();
            ResolveSkeleton();
        }

        private void OnEnable()
        {
            verticalLocomotion = GetComponent<PandaVerticalLocomotionPolish>();
            ResolveSkeleton();
            turnPhase = 0f;
            currentPelvisOffset = 0f;
            groundedFootCount = 0;
            lockedFootCount = 0;
            HasResolvedGroundContact = false;
            PeakAbsolutePelvisAdjustmentMeters = 0f;
            PeakAbsoluteTerrainElevationMeters = 0f;
            PeakFootConstraintWeight = 0f;
            PeakFlatGroundFootConstraintWeight = 0f;
            HasObservedFlatGround = false;
            HasObservedFootLock = false;
            PeakFootLockWeight = 0f;
            PeakPreventedFootSlipMeters = 0f;
            PeakAdaptiveStrideCorrectionMeters = 0f;
            PeakLockedFootDriftMeters = 0f;
            ObservedFootPlantCount = 0;
            HasObservedLeftFootPlant = false;
            HasObservedRightFootPlant = false;
            LastObservedFootSide = PandaFootSide.Left;
            HasSlopeSupport = false;
            HasObservedSlope = false;
            currentSupportNormal = motionRoot != null ? motionRoot.up.normalized : Vector3.up;
            currentSlopeAngleDegrees = 0f;
            currentSlopeStrideScale = 1f;
            currentSlopeCompressionMeters = 0f;
            PeakObservedSlopeAngleDegrees = 0f;
            PeakSlopeSwingClearanceMeters = 0f;
            MinimumObservedSlopeStrideScale = 1f;
            PeakSlopeCompressionMeters = 0f;
            leftFoot?.ResetRuntimeState();
            rightFoot?.ResetRuntimeState();

            if (Application.isPlaying && EnsureRigHierarchy())
            {
                RequestRigRebuild();
            }
        }

        private void OnDisable()
        {
            rigRebuildRoutine = null;
            currentPelvisOffset = 0f;
            lockedFootCount = 0;
            HasSlopeSupport = false;
            currentSupportNormal = motionRoot != null ? motionRoot.up.normalized : Vector3.up;
            currentSlopeAngleDegrees = 0f;
            currentSlopeStrideScale = 1f;
            currentSlopeCompressionMeters = 0f;
            leftFoot?.ResetRuntimeState();
            rightFoot?.ResetRuntimeState();
            ApplyPelvisOffset(0f);
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            verticalLocomotion = GetComponent<PandaVerticalLocomotionPolish>();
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

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            float speed = HasParameter(SpeedHash, AnimatorControllerParameterType.Float)
                ? Mathf.Clamp01(animator.GetFloat(SpeedHash))
                : 0f;
            float turnRate = HasParameter(TurnRateHash, AnimatorControllerParameterType.Float)
                ? Mathf.Clamp(animator.GetFloat(TurnRateHash), -1f, 1f)
                : 0f;
            float moveX = HasParameter(MoveXHash, AnimatorControllerParameterType.Float)
                ? Mathf.Clamp(animator.GetFloat(MoveXHash), -1f, 1f)
                : 0f;
            float moveY = HasParameter(MoveYHash, AnimatorControllerParameterType.Float)
                ? Mathf.Clamp(animator.GetFloat(MoveYHash), -1f, 1f)
                : 0f;
            float gaitPlaybackRate = HasParameter(GaitPlaybackRateHash, AnimatorControllerParameterType.Float)
                ? Mathf.Clamp(animator.GetFloat(GaitPlaybackRateHash), 0.7f, 1.3f)
                : 1f;
            float acceleration = HasParameter(AccelerationHash, AnimatorControllerParameterType.Float)
                ? Mathf.Clamp(animator.GetFloat(AccelerationHash), -1f, 1f)
                : 0f;
            float directionChange = HasParameter(DirectionChangeHash, AnimatorControllerParameterType.Float)
                ? Mathf.Clamp01(animator.GetFloat(DirectionChangeHash))
                : 0f;
            bool grounded = !HasParameter(GroundedHash, AnimatorControllerParameterType.Bool)
                || animator.GetBool(GroundedHash);
            float verticalIkMultiplier = verticalLocomotion != null
                    && verticalLocomotion.isActiveAndEnabled
                ? verticalLocomotion.CurrentFootIkWeightMultiplier
                : 1f;

            Vector3 movementDirection = motionRoot.right * moveX + motionRoot.forward * moveY;
            movementDirection = Vector3.ProjectOnPlane(movementDirection, motionRoot.up);
            if (movementDirection.sqrMagnitude > 0.0001f)
            {
                movementDirection.Normalize();
            }

            float turnWeight = grounded
                ? Mathf.InverseLerp(0.16f, 0.02f, speed)
                    * Mathf.InverseLerp(0.025f, 0.2f, Mathf.Abs(turnRate))
                : 0f;
            if (turnWeight > 0.001f)
            {
                turnPhase += Mathf.Sign(turnRate)
                    * turnStepFrequency
                    * Mathf.Lerp(0.35f, 1f, Mathf.Abs(turnRate))
                    * deltaTime;
            }

            float speedWeight = speed <= 0.5f
                ? Mathf.Lerp(1f, 0.74f, speed * 2f)
                : Mathf.Lerp(0.74f, runPlacementWeight, (speed - 0.5f) * 2f);
            float baseWeight = grounded ? speedWeight * verticalIkMultiplier : 0f;
            float largePivotWeight = grounded
                ? Mathf.InverseLerp(0.08f, 0.5f, Mathf.Abs(turnRate)) * turnWeight
                : 0f;
            float positionBlend = ExponentialBlend(positionResponseSpeed, deltaTime);
            float rotationBlend = ExponentialBlend(rotationResponseSpeed, deltaTime);
            FootPlacementFrame frame = new FootPlacementFrame(
                deltaTime,
                grounded,
                speed,
                turnRate,
                gaitPlaybackRate,
                acceleration,
                directionChange,
                movementDirection,
                baseWeight,
                turnWeight,
                largePivotWeight,
                positionBlend,
                rotationBlend);

            GroundContact leftContact = UpdateFoot(
                leftFoot,
                -1f,
                turnPhase,
                frame);
            GroundContact rightContact = UpdateFoot(
                rightFoot,
                1f,
                turnPhase + Mathf.PI,
                frame);

            groundedFootCount = (leftContact.IsSupporting ? 1 : 0)
                + (rightContact.IsSupporting ? 1 : 0);
            lockedFootCount = (leftFoot.IsLocked ? 1 : 0) + (rightFoot.IsLocked ? 1 : 0);
            HasObservedFootLock |= lockedFootCount > 0;
            PeakFootLockWeight = Mathf.Max(
                PeakFootLockWeight,
                leftFoot.LockWeight,
                rightFoot.LockWeight);
            HasResolvedGroundContact |= leftContact.Valid || rightContact.Valid;
            PeakAbsoluteTerrainElevationMeters = Mathf.Max(
                PeakAbsoluteTerrainElevationMeters,
                Mathf.Abs(leftContact.TerrainElevation),
                Mathf.Abs(rightContact.TerrainElevation));
            PeakFootConstraintWeight = Mathf.Max(
                PeakFootConstraintWeight,
                leftFoot.Constraint.weight,
                rightFoot.Constraint.weight);
            float correctionDemand = Mathf.Max(
                leftContact.TerrainCorrectionWeight,
                rightContact.TerrainCorrectionWeight);
            if (correctionDemand <= 0.01f && leftContact.Valid && rightContact.Valid)
            {
                HasObservedFlatGround = true;
                PeakFlatGroundFootConstraintWeight = Mathf.Max(
                    PeakFlatGroundFootConstraintWeight,
                    leftFoot.Constraint.weight,
                    rightFoot.Constraint.weight);
            }

            UpdateSupportPlane(leftContact, rightContact, grounded, speed, deltaTime);

            float targetRigWeight = grounded && (leftContact.Valid || rightContact.Valid)
                ? verticalIkMultiplier
                : 0f;
            footRig.weight = Mathf.Lerp(footRig.weight, targetRigWeight, positionBlend);
            UpdatePelvis(leftContact, rightContact, grounded, speed, deltaTime);
        }

        private GroundContact UpdateFoot(
            FootChain foot,
            float sideSign,
            float phase,
            FootPlacementFrame frame)
        {
            if (foot == null || !foot.IsUsable)
            {
                rigReady = false;
                return default;
            }

            Vector3 up = motionRoot.up.normalized;
            Vector3 authoredPosition = foot.Foot.position;
            Vector3 authoredDelta = foot.HasPreviousAnimatedPosition
                ? authoredPosition - foot.PreviousAnimatedPosition
                : Vector3.zero;
            float verticalFootVelocity = Vector3.Dot(authoredDelta, up) / frame.DeltaTime;
            float planarFootVelocity = Vector3.ProjectOnPlane(authoredDelta, up).magnitude
                / frame.DeltaTime;
            foot.PreviousAnimatedPosition = authoredPosition;
            foot.HasPreviousAnimatedPosition = true;

            if (!TryResolveGround(foot.Foot.position, up, out RaycastHit hit))
            {
                foot.IsLocked = false;
                foot.LockWeight = Mathf.Lerp(
                    foot.LockWeight,
                    0f,
                    ExponentialBlend(releaseResponseSpeed, frame.DeltaTime));
                foot.Constraint.weight = Mathf.Lerp(foot.Constraint.weight, 0f, frame.PositionBlend);
                return default;
            }

            float footHeight = Vector3.Dot(foot.Foot.position, up);
            float groundHeight = Vector3.Dot(hit.point, up);
            if (!foot.GroundClearanceCalibrated)
            {
                foot.GroundClearance = Mathf.Clamp(footHeight - groundHeight, 0.01f, 0.24f);
                foot.GroundReferenceOffset = groundHeight - Vector3.Dot(motionRoot.position, up);
                foot.GroundClearanceCalibrated = true;
            }

            float surfaceHeight = groundHeight + foot.GroundClearance + soleOffset;
            float verticalCorrection = surfaceHeight - footHeight;
            if (verticalCorrection > maximumStepUp || verticalCorrection < -maximumStepDown)
            {
                foot.IsLocked = false;
                foot.LockWeight = Mathf.Lerp(
                    foot.LockWeight,
                    0f,
                    ExponentialBlend(releaseResponseSpeed, frame.DeltaTime));
                foot.Constraint.weight = Mathf.Lerp(foot.Constraint.weight, 0f, frame.PositionBlend);
                return default;
            }

            float downwardGap = Mathf.Max(0f, -verticalCorrection);
            float plantWeight = 1f - Mathf.InverseLerp(
                Mathf.Min(0.05f, plantReleaseHeight * 0.35f),
                plantReleaseHeight,
                downwardGap);
            float terrainElevation = groundHeight
                - Vector3.Dot(motionRoot.position, up)
                - foot.GroundReferenceOffset;
            float elevationWeight = Mathf.InverseLerp(
                flatGroundPositionDeadZone,
                Mathf.Max(flatGroundPositionDeadZone + 0.001f, fullPositionCorrectionHeight),
                Mathf.Abs(terrainElevation));
            float slopeAngle = Vector3.Angle(up, hit.normal);
            float slopeWeight = Mathf.InverseLerp(
                flatGroundSlopeDeadZone,
                Mathf.Max(flatGroundSlopeDeadZone + 0.1f, fullSlopeCorrectionAngle),
                slopeAngle);
            float terrainCorrectionWeight = Mathf.Max(elevationWeight, slopeWeight);
            float stepWave = Mathf.SmoothStep(0f, 1f, Mathf.Max(0f, Mathf.Sin(phase)))
                * frame.TurnWeight;

            float pivotStepScale = Mathf.Lerp(1f, largePivotStepScale, frame.LargePivotWeight);
            float pivotYawScale = Mathf.Lerp(1f, largePivotYawScale, frame.LargePivotWeight);
            Vector3 desiredPosition = authoredPosition
                + up * verticalCorrection
                + up * (turnStepHeight * pivotStepScale * stepWave);
            Vector3 limitedNormal = LimitSurfaceNormal(up, hit.normal);
            float swingWeight = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.InverseLerp(footLockEnterHeight, plantReleaseHeight, downwardGap));
            float cadenceScale = Mathf.Lerp(
                0.86f,
                1.14f,
                Mathf.InverseLerp(0.75f, 1.25f, frame.GaitPlaybackRate));
            float accelerationScale = Mathf.Lerp(1f, 1.18f, Mathf.Max(0f, frame.Acceleration));
            float directionStability = 1f - Mathf.Clamp01(frame.DirectionChange * 0.75f);
            Vector3 strideDirection = Vector3.ProjectOnPlane(frame.MovementDirection, limitedNormal);
            if (strideDirection.sqrMagnitude > 0.0001f)
            {
                strideDirection.Normalize();
            }

            Vector3 strideOffset = strideDirection
                * (adaptiveStrideReach
                    * currentSlopeStrideScale
                    * frame.Speed
                    * swingWeight
                    * cadenceScale
                    * accelerationScale
                    * directionStability
                    * (1f - foot.LockWeight));
            desiredPosition += strideOffset;
            float slopeSwingWeight = Mathf.InverseLerp(
                flatGroundSlopeDeadZone,
                Mathf.Max(flatGroundSlopeDeadZone + 0.1f, fullSlopeCorrectionAngle),
                currentSlopeAngleDegrees);
            float slopeSwingClearance = maximumSlopeSwingClearance
                * slopeSwingWeight
                * frame.Speed
                * swingWeight
                * (1f - foot.LockWeight);
            desiredPosition += up * slopeSwingClearance;
            PeakAdaptiveStrideCorrectionMeters = Mathf.Max(
                PeakAdaptiveStrideCorrectionMeters,
                strideOffset.magnitude);
            PeakSlopeSwingClearanceMeters = Mathf.Max(
                PeakSlopeSwingClearanceMeters,
                slopeSwingClearance);

            Quaternion slopeRotation = Quaternion.FromToRotation(up, limitedNormal) * foot.Foot.rotation;
            Quaternion desiredRotation = Quaternion.AngleAxis(
                sideSign * frame.TurnRate * turnStepYaw * pivotYawScale * stepWave,
                limitedNormal) * slopeRotation;

            bool releasedThisFrame = false;
            if (foot.IsLocked)
            {
                foot.LockAge += frame.DeltaTime;
                Vector3 lockedPosition = ResolveLockedPosition(foot);
                float authoredSlip = Vector3.ProjectOnPlane(desiredPosition - lockedPosition, up).magnitude;
                float maximumDuration = Mathf.Lerp(
                    walkingPlantDuration,
                    runningPlantDuration,
                    Mathf.InverseLerp(0.5f, 1f, frame.Speed))
                    / Mathf.Max(0.75f, frame.GaitPlaybackRate);
                float allowedDistance = maximumPlantDistance
                    * Mathf.Lerp(0.82f, 1.12f, frame.Speed);
                bool lifting = downwardGap >= footLockReleaseHeight
                    || verticalFootVelocity >= plantLiftReleaseVelocity;
                bool changingDirection = frame.DirectionChange >= directionChangeReleaseThreshold;
                bool pivoting = Mathf.Abs(frame.TurnRate) >= pivotReleaseThreshold
                    && (frame.Speed <= 0.22f || frame.DirectionChange >= 0.25f);
                bool timedOut = frame.Speed > 0.06f && foot.LockAge >= maximumDuration;
                bool overExtended = authoredSlip >= allowedDistance;
                if (!frame.Grounded || lifting || changingDirection || pivoting || timedOut || overExtended)
                {
                    foot.IsLocked = false;
                    foot.LockAge = 0f;
                    releasedThisFrame = true;
                }
            }

            float maximumEntryVelocity = maximumPlantVelocity * Mathf.Lerp(0.86f, 1.18f, frame.Speed);
            bool nearGround = downwardGap <= footLockEnterHeight;
            bool footSettling = verticalFootVelocity <= plantLiftReleaseVelocity * 0.55f;
            bool stableTravel = frame.DirectionChange < directionChangeReleaseThreshold
                && !(Mathf.Abs(frame.TurnRate) >= pivotReleaseThreshold && frame.Speed <= 0.22f);
            bool stableFoot = planarFootVelocity <= maximumEntryVelocity || frame.Speed <= 0.04f;
            if (!foot.IsLocked
                && !releasedThisFrame
                && frame.Grounded
                && nearGround
                && footSettling
                && stableTravel
                && stableFoot)
            {
                BeginFootLock(foot, hit.transform, desiredPosition, desiredRotation);
                if (frame.Speed >= 0.03f || frame.TurnWeight >= 0.12f)
                {
                    PandaFootSide footSide = sideSign < 0f
                        ? PandaFootSide.Left
                        : PandaFootSide.Right;
                    PandaFootPlantEvent plantEvent = new PandaFootPlantEvent(
                        footSide,
                        foot.Foot,
                        hit.point,
                        hit.normal,
                        hit.collider,
                        Mathf.Clamp01(frame.Speed),
                        Mathf.Clamp01(frame.TurnWeight),
                        Mathf.Max(0f, -verticalFootVelocity));
                    ObservedFootPlantCount++;
                    HasObservedLeftFootPlant |= footSide == PandaFootSide.Left;
                    HasObservedRightFootPlant |= footSide == PandaFootSide.Right;
                    LastObservedFootSide = footSide;
                    FootPlanted?.Invoke(plantEvent);
                }
            }

            float lockResponse = foot.IsLocked ? plantResponseSpeed : releaseResponseSpeed;
            foot.LockWeight = Mathf.Lerp(
                foot.LockWeight,
                foot.IsLocked ? 1f : 0f,
                ExponentialBlend(lockResponse, frame.DeltaTime));
            if (!foot.IsLocked && foot.LockWeight < 0.001f)
            {
                foot.LockWeight = 0f;
            }

            if (foot.LockWeight > 0.001f)
            {
                Vector3 lockedPosition = ResolveLockedPosition(foot);
                Quaternion lockedRotation = ResolveLockedRotation(foot);
                float preventedSlip = Vector3.ProjectOnPlane(desiredPosition - lockedPosition, up).magnitude
                    * foot.LockWeight;
                PeakPreventedFootSlipMeters = Mathf.Max(
                    PeakPreventedFootSlipMeters,
                    preventedSlip);
                if (foot.IsLocked && foot.HasPreviousResolvedLockPosition)
                {
                    float lockDrift = Vector3.ProjectOnPlane(
                        lockedPosition - foot.PreviousResolvedLockPosition,
                        up).magnitude;
                    PeakLockedFootDriftMeters = Mathf.Max(PeakLockedFootDriftMeters, lockDrift);
                }

                foot.PreviousResolvedLockPosition = lockedPosition;
                foot.HasPreviousResolvedLockPosition = true;
                desiredPosition = Vector3.Lerp(desiredPosition, lockedPosition, foot.LockWeight);
                desiredRotation = Quaternion.Slerp(desiredRotation, lockedRotation, foot.LockWeight);
            }

            float movementLockStrength = Mathf.Lerp(
                footLockStrength,
                runningFootLockStrength,
                Mathf.InverseLerp(0.5f, 1f, frame.Speed));
            float terrainSupport = plantWeight * terrainCorrectionWeight;
            float lockedSupport = foot.LockWeight * movementLockStrength;
            float targetWeight = frame.BaseWeight
                * Mathf.Max(terrainSupport, lockedSupport)
                * Mathf.Lerp(1f, 0.18f, stepWave);

            foot.Target.position = Vector3.Lerp(foot.Target.position, desiredPosition, frame.PositionBlend);
            foot.Target.rotation = Quaternion.Slerp(foot.Target.rotation, desiredRotation, frame.RotationBlend);

            Vector3 limbAxis = foot.Foot.position - foot.Thigh.position;
            Vector3 thighToKnee = foot.Calf.position - foot.Thigh.position;
            Vector3 authoredBendDirection = Vector3.ProjectOnPlane(thighToKnee, limbAxis);
            if (authoredBendDirection.sqrMagnitude < 0.000001f)
            {
                authoredBendDirection = Vector3.ProjectOnPlane(motionRoot.forward, limbAxis);
            }

            if (authoredBendDirection.sqrMagnitude < 0.000001f)
            {
                authoredBendDirection = motionRoot.right * sideSign;
            }

            Vector3 desiredHint = foot.Calf.position
                + authoredBendDirection.normalized * (foot.Length * kneeHintDistance);
            foot.Hint.position = Vector3.Lerp(foot.Hint.position, desiredHint, frame.PositionBlend);
            foot.Constraint.weight = Mathf.Lerp(foot.Constraint.weight, targetWeight, frame.PositionBlend);

            return new GroundContact(
                true,
                targetWeight,
                verticalCorrection,
                terrainElevation,
                terrainCorrectionWeight,
                hit.normal);
        }

        private static void BeginFootLock(
            FootChain foot,
            Transform supportTransform,
            Vector3 worldPosition,
            Quaternion worldRotation)
        {
            foot.IsLocked = true;
            foot.LockAge = 0f;
            foot.SupportTransform = supportTransform;
            foot.LockedWorldPosition = worldPosition;
            foot.LockedWorldRotation = worldRotation;
            if (supportTransform != null)
            {
                foot.LockedLocalPosition = supportTransform.InverseTransformPoint(worldPosition);
                foot.LockedLocalRotation = Quaternion.Inverse(supportTransform.rotation) * worldRotation;
            }

            foot.PreviousResolvedLockPosition = worldPosition;
            foot.HasPreviousResolvedLockPosition = true;
        }

        private static Vector3 ResolveLockedPosition(FootChain foot)
        {
            return foot.SupportTransform != null
                ? foot.SupportTransform.TransformPoint(foot.LockedLocalPosition)
                : foot.LockedWorldPosition;
        }

        private static Quaternion ResolveLockedRotation(FootChain foot)
        {
            return foot.SupportTransform != null
                ? foot.SupportTransform.rotation * foot.LockedLocalRotation
                : foot.LockedWorldRotation;
        }

        private void UpdatePelvis(
            GroundContact leftContact,
            GroundContact rightContact,
            bool grounded,
            float speed,
            float deltaTime)
        {
            float targetOffset = 0f;
            float supportWeight = 0f;
            bool leftSupports = leftContact.SupportWeight >= minimumPelvisSupportWeight;
            bool rightSupports = rightContact.SupportWeight >= minimumPelvisSupportWeight;

            if (grounded && (leftSupports || rightSupports))
            {
                float leftOffset = leftContact.TerrainElevation;
                float rightOffset = rightContact.TerrainElevation;
                if (leftSupports && rightSupports)
                {
                    targetOffset = Mathf.Min(leftOffset, rightOffset);
                    supportWeight = Mathf.Max(leftContact.SupportWeight, rightContact.SupportWeight);
                }
                else if (leftSupports)
                {
                    targetOffset = leftOffset;
                    supportWeight = leftContact.SupportWeight;
                }
                else
                {
                    targetOffset = rightOffset;
                    supportWeight = rightContact.SupportWeight;
                }

                float motionInfluence = Mathf.Lerp(
                    pelvisInfluence,
                    runningPelvisInfluence,
                    Mathf.InverseLerp(0.55f, 1f, speed));
                targetOffset *= motionInfluence * Mathf.Clamp01(supportWeight);
            }

            if (grounded)
            {
                targetOffset -= currentSlopeCompressionMeters;
            }

            targetOffset = Mathf.Clamp(targetOffset, -maximumPelvisDrop, maximumPelvisRise);

            float response = grounded ? pelvisResponseSpeed : pelvisResponseSpeed * 1.65f;
            currentPelvisOffset = Mathf.Lerp(
                currentPelvisOffset,
                targetOffset,
                ExponentialBlend(response, deltaTime));
            if (Mathf.Abs(currentPelvisOffset) < 0.0001f && Mathf.Abs(targetOffset) < 0.0001f)
            {
                currentPelvisOffset = 0f;
            }

            ApplyPelvisOffset(currentPelvisOffset);
            PeakAbsolutePelvisAdjustmentMeters = Mathf.Max(
                PeakAbsolutePelvisAdjustmentMeters,
                Mathf.Abs(CurrentPelvisOffsetMeters));
        }

        private void UpdateSupportPlane(
            GroundContact leftContact,
            GroundContact rightContact,
            bool grounded,
            float speed,
            float deltaTime)
        {
            Vector3 up = motionRoot != null ? motionRoot.up.normalized : Vector3.up;
            Vector3 weightedNormal = Vector3.zero;
            float totalWeight = 0f;

            if (grounded && leftContact.Valid)
            {
                float weight = Mathf.Max(0.1f, leftContact.SupportWeight);
                weightedNormal += leftContact.Normal.normalized * weight;
                totalWeight += weight;
            }

            if (grounded && rightContact.Valid)
            {
                float weight = Mathf.Max(0.1f, rightContact.SupportWeight);
                weightedNormal += rightContact.Normal.normalized * weight;
                totalWeight += weight;
            }

            HasSlopeSupport = grounded && totalWeight > 0.001f;
            Vector3 targetNormal = HasSlopeSupport && weightedNormal.sqrMagnitude > 0.0001f
                ? LimitSurfaceNormal(up, weightedNormal.normalized)
                : up;
            float normalBlend = ExponentialBlend(
                HasSlopeSupport ? supportNormalResponseSpeed : supportNormalResponseSpeed * 1.45f,
                deltaTime);
            currentSupportNormal = Vector3.Slerp(
                currentSupportNormal.sqrMagnitude > 0.0001f ? currentSupportNormal : up,
                targetNormal,
                normalBlend).normalized;
            currentSlopeAngleDegrees = Vector3.Angle(up, currentSupportNormal);

            float slopeWeight = Mathf.InverseLerp(
                flatGroundSlopeDeadZone,
                Mathf.Max(flatGroundSlopeDeadZone + 0.1f, fullSlopeCorrectionAngle),
                currentSlopeAngleDegrees);
            float targetStrideScale = Mathf.Lerp(
                1f,
                minimumSlopeStrideScale,
                slopeWeight * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(speed)));
            float targetCompression = HasSlopeSupport
                ? maximumSlopePelvisCompression
                    * slopeWeight
                    * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(speed))
                : 0f;
            float postureBlend = ExponentialBlend(supportNormalResponseSpeed, deltaTime);
            currentSlopeStrideScale = Mathf.Lerp(
                currentSlopeStrideScale,
                targetStrideScale,
                postureBlend);
            currentSlopeCompressionMeters = Mathf.Lerp(
                currentSlopeCompressionMeters,
                targetCompression,
                postureBlend);

            if (HasSlopeSupport && currentSlopeAngleDegrees >= flatGroundSlopeDeadZone + 0.5f)
            {
                HasObservedSlope = true;
                PeakObservedSlopeAngleDegrees = Mathf.Max(
                    PeakObservedSlopeAngleDegrees,
                    currentSlopeAngleDegrees);
                MinimumObservedSlopeStrideScale = Mathf.Min(
                    MinimumObservedSlopeStrideScale,
                    currentSlopeStrideScale);
                PeakSlopeCompressionMeters = Mathf.Max(
                    PeakSlopeCompressionMeters,
                    currentSlopeCompressionMeters);
            }
        }

        private void ApplyPelvisOffset(float offsetMeters)
        {
            if (pelvisConstraint == null || hips == null || motionRoot == null)
            {
                return;
            }

            Vector3 worldOffset = motionRoot.up.normalized * offsetMeters;
            Vector3 parentLocalOffset = hips.parent != null
                ? hips.parent.InverseTransformVector(worldOffset)
                : worldOffset;
            Vector3 pivotLocalOffset = Quaternion.Inverse(hips.localRotation) * parentLocalOffset;

            OverrideTransformData data = pelvisConstraint.data;
            data.position = pivotLocalOffset;
            data.rotation = Vector3.zero;
            pelvisConstraint.data = data;
            pelvisConstraint.weight = 1f;
        }

        private Vector3 LimitSurfaceNormal(Vector3 up, Vector3 surfaceNormal)
        {
            float angle = Vector3.Angle(up, surfaceNormal);
            if (angle <= maximumFootTilt || angle <= 0.001f)
            {
                return surfaceNormal;
            }

            return Vector3.Slerp(up, surfaceNormal, maximumFootTilt / angle).normalized;
        }

        private bool TryResolveGround(Vector3 footPosition, Vector3 up, out RaycastHit closestHit)
        {
            Vector3 origin = footPosition + up * castHeight;
            float distance = castHeight + castDistance;
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                -up,
                groundHits,
                distance,
                groundLayers,
                QueryTriggerInteraction.Ignore);
            if (TryChooseGroundHit(hitCount, up, out closestHit))
            {
                return true;
            }

            hitCount = Physics.SphereCastNonAlloc(
                origin,
                fallbackSphereRadius,
                -up,
                groundHits,
                distance,
                groundLayers,
                QueryTriggerInteraction.Ignore);
            return TryChooseGroundHit(hitCount, up, out closestHit);
        }

        private bool TryChooseGroundHit(int hitCount, Vector3 up, out RaycastHit closestHit)
        {
            float closestDistance = float.PositiveInfinity;
            float minimumSurfaceDot = Mathf.Cos(maximumGroundSlope * Mathf.Deg2Rad);
            closestHit = default;
            bool found = false;
            Transform characterRoot = motionRoot != null ? motionRoot.root : transform.root;
            int safeHitCount = Mathf.Min(hitCount, groundHits.Length);
            for (int i = 0; i < safeHitCount; i++)
            {
                RaycastHit hit = groundHits[i];
                if (hit.collider == null
                    || hit.collider.transform.root == characterRoot
                    || Vector3.Dot(hit.normal, up) < minimumSurfaceDot)
                {
                    continue;
                }

                if (hit.distance < closestDistance)
                {
                    closestDistance = hit.distance;
                    closestHit = hit;
                    found = true;
                }
            }

            return found;
        }

        private bool EnsureRigHierarchy()
        {
            if (!ResolveSkeleton())
            {
                return false;
            }

            if (footRig == null)
            {
                Transform existingRig = transform.Find(RigObjectName);
                GameObject rigObject = existingRig != null
                    ? existingRig.gameObject
                    : new GameObject(RigObjectName);
                rigObject.transform.SetParent(transform, false);
                footRig = rigObject.GetComponent<Rig>() ?? rigObject.AddComponent<Rig>();
                footRig.weight = 0f;
            }

            pelvisConstraint ??= BuildPelvisConstraint(footRig.transform);
            leftFoot = BuildFootConstraint(footRig.transform, leftFoot, "Left");
            rightFoot = BuildFootConstraint(footRig.transform, rightFoot, "Right");
            if (pelvisConstraint == null || leftFoot == null || rightFoot == null)
            {
                rigReady = false;
                return false;
            }

            rigBuilder = GetComponent<RigBuilder>() ?? gameObject.AddComponent<RigBuilder>();
            int existingLayerIndex = rigBuilder.layers.FindIndex(layer => layer.rig == footRig);
            if (existingLayerIndex < 0)
            {
                rigBuilder.layers.Insert(0, new RigLayer(footRig));
            }
            else if (existingLayerIndex > 0)
            {
                RigLayer groundingLayer = rigBuilder.layers[existingLayerIndex];
                rigBuilder.layers.RemoveAt(existingLayerIndex);
                rigBuilder.layers.Insert(0, groundingLayer);
            }

            rigReady = true;
            return true;
        }

        private OverrideTransform BuildPelvisConstraint(Transform rigRoot)
        {
            Transform constraintTransform = GetOrCreateChild(rigRoot, "Pelvis Ground Offset");
            constraintTransform.SetSiblingIndex(0);
            OverrideTransform constraint = constraintTransform.GetComponent<OverrideTransform>()
                ?? constraintTransform.gameObject.AddComponent<OverrideTransform>();

            OverrideTransformData data = constraint.data;
            data.constrainedObject = hips;
            data.sourceObject = null;
            data.space = OverrideTransformData.Space.Pivot;
            data.position = Vector3.zero;
            data.rotation = Vector3.zero;
            data.positionWeight = 1f;
            data.rotationWeight = 0f;
            constraint.data = data;
            constraint.weight = 1f;
            return constraint;
        }

        private FootChain BuildFootConstraint(Transform rigRoot, FootChain foot, string label)
        {
            if (foot == null)
            {
                return null;
            }

            Transform target = GetOrCreateChild(rigRoot, label + " Foot Target");
            Transform hint = GetOrCreateChild(rigRoot, label + " Knee Hint");
            Transform constraintTransform = GetOrCreateChild(rigRoot, label + " Leg IK");
            TwoBoneIKConstraint constraint = constraintTransform.GetComponent<TwoBoneIKConstraint>()
                ?? constraintTransform.gameObject.AddComponent<TwoBoneIKConstraint>();

            target.position = foot.Foot.position;
            target.rotation = foot.Foot.rotation;
            hint.position = foot.Calf.position;

            TwoBoneIKConstraintData data = constraint.data;
            data.root = foot.Thigh;
            data.mid = foot.Calf;
            data.tip = foot.Foot;
            data.target = target;
            data.hint = hint;
            data.targetPositionWeight = 1f;
            data.targetRotationWeight = footRotationWeight;
            data.hintWeight = kneeHintWeight;
            data.maintainTargetPositionOffset = false;
            data.maintainTargetRotationOffset = false;
            constraint.data = data;
            constraint.weight = 0f;

            foot.Target = target;
            foot.Hint = hint;
            foot.Constraint = constraint;
            return foot;
        }

        private bool ResolveSkeleton()
        {
            animator ??= GetComponent<Animator>();
            motionRoot ??= transform.root;
            hips ??= transform.Find("Root/Hip") ?? FindDescendant("Hip");
            leftFoot ??= ResolveFoot("L_Thigh", "L_Calf", "L_Foot");
            rightFoot ??= ResolveFoot("R_Thigh", "R_Calf", "R_Foot");
            return animator != null
                && motionRoot != null
                && hips != null
                && leftFoot != null
                && rightFoot != null;
        }

        private FootChain ResolveFoot(string thighName, string calfName, string footName)
        {
            Transform thigh = FindDescendant(thighName);
            Transform calf = FindDescendant(calfName);
            Transform foot = FindDescendant(footName);
            return thigh != null && calf != null && foot != null
                ? new FootChain(thigh, calf, foot)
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

        private readonly struct GroundContact
        {
            public GroundContact(
                bool valid,
                float supportWeight,
                float verticalCorrection,
                float terrainElevation,
                float terrainCorrectionWeight,
                Vector3 normal)
            {
                Valid = valid;
                SupportWeight = supportWeight;
                VerticalCorrection = verticalCorrection;
                TerrainElevation = terrainElevation;
                TerrainCorrectionWeight = terrainCorrectionWeight;
                Normal = normal;
            }

            public bool Valid { get; }
            public float SupportWeight { get; }
            public float VerticalCorrection { get; }
            public float TerrainElevation { get; }
            public float TerrainCorrectionWeight { get; }
            public Vector3 Normal { get; }
            public bool IsSupporting => Valid && SupportWeight > 0.1f;
        }

        private readonly struct FootPlacementFrame
        {
            public FootPlacementFrame(
                float deltaTime,
                bool grounded,
                float speed,
                float turnRate,
                float gaitPlaybackRate,
                float acceleration,
                float directionChange,
                Vector3 movementDirection,
                float baseWeight,
                float turnWeight,
                float largePivotWeight,
                float positionBlend,
                float rotationBlend)
            {
                DeltaTime = deltaTime;
                Grounded = grounded;
                Speed = speed;
                TurnRate = turnRate;
                GaitPlaybackRate = gaitPlaybackRate;
                Acceleration = acceleration;
                DirectionChange = directionChange;
                MovementDirection = movementDirection;
                BaseWeight = baseWeight;
                TurnWeight = turnWeight;
                LargePivotWeight = largePivotWeight;
                PositionBlend = positionBlend;
                RotationBlend = rotationBlend;
            }

            public float DeltaTime { get; }
            public bool Grounded { get; }
            public float Speed { get; }
            public float TurnRate { get; }
            public float GaitPlaybackRate { get; }
            public float Acceleration { get; }
            public float DirectionChange { get; }
            public Vector3 MovementDirection { get; }
            public float BaseWeight { get; }
            public float TurnWeight { get; }
            public float LargePivotWeight { get; }
            public float PositionBlend { get; }
            public float RotationBlend { get; }
        }

        private sealed class FootChain
        {
            public FootChain(Transform thigh, Transform calf, Transform foot)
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
            public float GroundClearance { get; set; }
            public float GroundReferenceOffset { get; set; }
            public bool GroundClearanceCalibrated { get; set; }
            public bool IsLocked { get; set; }
            public float LockWeight { get; set; }
            public float LockAge { get; set; }
            public Transform SupportTransform { get; set; }
            public Vector3 LockedWorldPosition { get; set; }
            public Quaternion LockedWorldRotation { get; set; }
            public Vector3 LockedLocalPosition { get; set; }
            public Quaternion LockedLocalRotation { get; set; }
            public Vector3 PreviousAnimatedPosition { get; set; }
            public bool HasPreviousAnimatedPosition { get; set; }
            public Vector3 PreviousResolvedLockPosition { get; set; }
            public bool HasPreviousResolvedLockPosition { get; set; }

            public void ResetRuntimeState()
            {
                IsLocked = false;
                LockWeight = 0f;
                LockAge = 0f;
                SupportTransform = null;
                HasPreviousAnimatedPosition = false;
                HasPreviousResolvedLockPosition = false;
            }

            public bool IsUsable => Thigh != null
                && Calf != null
                && Foot != null
                && Target != null
                && Hint != null
                && Constraint != null;
        }
    }
}
