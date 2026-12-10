using NeonRoyale.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Player
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaMeshyAnimatorDriver : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int TurnRateHash = Animator.StringToHash("TurnRate");
        private static readonly int AimingHash = Animator.StringToHash("Aiming");
        private static readonly int ArmedHash = Animator.StringToHash("Armed");
        private static readonly int CrouchedHash = Animator.StringToHash("Crouched");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
        private static readonly int VerticalPhaseHash = Animator.StringToHash("VerticalPhase");
        private static readonly int LandingImpactHash = Animator.StringToHash("LandingImpact");
        private static readonly int LandingDirectionXHash = Animator.StringToHash("LandingDirectionX");
        private static readonly int LandingDirectionYHash = Animator.StringToHash("LandingDirectionY");
        private static readonly int LandingPlanarSpeedHash = Animator.StringToHash("LandingPlanarSpeed");
        private static readonly int RollRecoveryHash = Animator.StringToHash("RollRecovery");
        private static readonly int TraversingHash = Animator.StringToHash("Traversing");
        private static readonly int TraversalKindHash = Animator.StringToHash("TraversalKind");
        private static readonly int TransitionXHash = Animator.StringToHash("TransitionX");
        private static readonly int TransitionYHash = Animator.StringToHash("TransitionY");
        private static readonly int PivotAmountHash = Animator.StringToHash("PivotAmount");
        private static readonly int GaitPlaybackRateHash = Animator.StringToHash("GaitPlaybackRate");
        private static readonly int AccelerationHash = Animator.StringToHash("Acceleration");
        private static readonly int DirectionChangeHash = Animator.StringToHash("DirectionChange");
        private static readonly int StartMovementHash = Animator.StringToHash("StartMovement");
        private static readonly int StopMovementHash = Animator.StringToHash("StopMovement");
        private static readonly int PivotHash = Animator.StringToHash("Pivot");

        [SerializeField] private Transform motionRoot;
        [SerializeField] private float walkReferenceSpeed = 6f;
        [SerializeField] private float sprintReferenceSpeed = 9f;
        [SerializeField] private float speedDampTime = 0.12f;
        [SerializeField] private float speedDecelerationDampTime = 0.18f;
        [SerializeField] private float directionDampTime = 0.1f;
        [SerializeField] private float verticalSpeedDampTime = 0.06f;
        [SerializeField] private float fullAscentReferenceSpeed = 7.5f;
        [SerializeField] private float fullFallReferenceSpeed = 10f;
        [SerializeField] private float landingImpactDecaySeconds = 0.48f;
        [SerializeField, Range(0.35f, 0.85f)] private float heavyLandingThreshold = 0.58f;
        [SerializeField, Range(0.55f, 1f)] private float rollReadyLandingThreshold = 0.76f;
        [SerializeField, Range(2f, 9f)] private float rollReadyMinimumPlanarSpeed = 4.2f;
        [SerializeField, Range(0.55f, 1.1f)] private float rollRecoveryHoldSeconds = 0.8f;
        [Header("Low-speed response")]
        [SerializeField, Range(0.35f, 0.9f)] private float lowSpeedBlendExponent = 0.58f;
        [SerializeField, Range(0.005f, 0.05f)] private float motionDirectionThreshold = 0.015f;
        [Header("Gait synchronization")]
        [SerializeField] private float cadenceResponse = 10f;
        [SerializeField] private float accelerationReference = 36f;
        [SerializeField] private float minimumGaitPlaybackRate = 0.38f;
        [SerializeField] private float maximumGaitPlaybackRate = 1.25f;
        [Header("Authored transitions")]
        [SerializeField] private float startEventSpeed = 0.04f;
        [SerializeField] private float stopEventSpeed = 0.015f;
        [SerializeField, Range(-1f, 0.5f)] private float directionChangeDot = -0.2f;
        [SerializeField] private float stationaryPivotSpeed = 0.16f;
        [SerializeField] private float pivotTriggerAngle = 26f;
        [SerializeField] private float pivot180Angle = 125f;
        [SerializeField] private float pivotCooldownSeconds = 0.42f;

        private Animator animator;
        private ThirdPersonMotor motor;
        private WeaponLoadout loadout;
        private CharacterBodyPhysics bodyPhysics;
        private CharacterController characterController;
        private NavMeshAgent navMeshAgent;
        private CharacterTraversalController traversal;
        private Vector3 previousPosition;
        private float previousYaw;
        private float previousWorldSpeed;
        private float accumulatedStationaryYaw;
        private float pivotCooldown;
        private float smoothedNormalizedSpeed;
        private float normalizedSpeedVelocity;
        private float smoothedAnimationBlendSpeed;
        private float animationBlendSpeedVelocity;
        private float smoothedGaitPlaybackRate = 1f;
        private Vector3 previousPlanarVelocity;
        private Vector2 lastTravelDirection = Vector2.up;
        private bool hasPreviousPosition;
        private bool hasSpeedParameter;
        private bool hasMoveXParameter;
        private bool hasMoveYParameter;
        private bool hasTurnRateParameter;
        private bool hasAimingParameter;
        private bool hasArmedParameter;
        private bool hasCrouchedParameter;
        private bool hasGroundedParameter;
        private bool hasVerticalSpeedParameter;
        private bool hasVerticalPhaseParameter;
        private bool hasLandingImpactParameter;
        private bool hasLandingDirectionXParameter;
        private bool hasLandingDirectionYParameter;
        private bool hasLandingPlanarSpeedParameter;
        private bool hasRollRecoveryParameter;
        private bool hasTraversingParameter;
        private bool hasTraversalKindParameter;
        private bool hasTransitionXParameter;
        private bool hasTransitionYParameter;
        private bool hasPivotAmountParameter;
        private bool hasGaitPlaybackRateParameter;
        private bool hasAccelerationParameter;
        private bool hasDirectionChangeParameter;
        private bool hasStartMovementParameter;
        private bool hasStopMovementParameter;
        private bool hasPivotParameter;
        private bool wasGrounded = true;
        private float peakDownwardSpeed;
        private float currentVerticalPhase;
        private float currentLandingImpact;
        private Vector2 lastAirborneLandingDirection;
        private Vector2 currentLandingDirection;
        private float lastAirbornePlanarSpeed;
        private float currentLandingPlanarSpeed;
        private float rollRecoveryRemaining;
        private CharacterTraversalKind previousTraversalKind;

        public float CurrentGaitPlaybackRate => smoothedGaitPlaybackRate;
        public float CurrentPhysicalNormalizedSpeed => smoothedNormalizedSpeed;
        public float CurrentAnimationBlendSpeed => smoothedAnimationBlendSpeed;
        public float CurrentVerticalPhase => currentVerticalPhase;
        public float CurrentLandingImpact => currentLandingImpact;
        public Vector2 CurrentLandingDirection => currentLandingDirection;
        public float CurrentLandingPlanarSpeedMetersPerSecond => currentLandingPlanarSpeed;
        public int ObservedLandingCount { get; private set; }
        public int ObservedLightLandingCount { get; private set; }
        public int ObservedHeavyLandingCount { get; private set; }
        public int ObservedRollRecoveryCount { get; private set; }
        public bool IsRollRecoveryActive { get; private set; }
        public bool HasObservedRollRecovery => ObservedRollRecoveryCount > 0;
        public bool HasObservedDirectionalLanding { get; private set; }
        public bool HasObservedResponsiveSlowGait { get; private set; }
        public float PeakSlowGaitBlendAdvantage { get; private set; }
        public float MinimumObservedSlowGaitPlaybackRate { get; private set; } = 1f;
        public CharacterTraversalKind CurrentTraversalKind { get; private set; }
        public int ObservedTraversalCount { get; private set; }
        public bool HasObservedTraversal => ObservedTraversalCount > 0;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveReferences();
            CacheAnimatorParameters();
        }

        private void OnEnable()
        {
            ResolveReferences();
            CacheAnimatorParameters();
            previousPosition = motionRoot != null ? motionRoot.position : transform.position;
            previousYaw = motionRoot != null ? motionRoot.eulerAngles.y : transform.eulerAngles.y;
            previousWorldSpeed = 0f;
            accumulatedStationaryYaw = 0f;
            pivotCooldown = 0f;
            smoothedNormalizedSpeed = animator != null ? Mathf.Clamp01(animator.GetFloat(SpeedHash)) : 0f;
            normalizedSpeedVelocity = 0f;
            smoothedAnimationBlendSpeed = ResolveAnimationBlendSpeed(smoothedNormalizedSpeed);
            animationBlendSpeedVelocity = 0f;
            smoothedGaitPlaybackRate = 1f;
            HasObservedResponsiveSlowGait = false;
            PeakSlowGaitBlendAdvantage = 0f;
            MinimumObservedSlowGaitPlaybackRate = 1f;
            previousPlanarVelocity = Vector3.zero;
            lastTravelDirection = Vector2.up;
            wasGrounded = ResolveGrounded();
            peakDownwardSpeed = 0f;
            currentVerticalPhase = 0f;
            currentLandingImpact = 0f;
            lastAirborneLandingDirection = Vector2.zero;
            currentLandingDirection = Vector2.zero;
            lastAirbornePlanarSpeed = 0f;
            currentLandingPlanarSpeed = 0f;
            rollRecoveryRemaining = 0f;
            IsRollRecoveryActive = false;
            ObservedLandingCount = 0;
            ObservedLightLandingCount = 0;
            ObservedHeavyLandingCount = 0;
            ObservedRollRecoveryCount = 0;
            HasObservedDirectionalLanding = false;
            CurrentTraversalKind = CharacterTraversalKind.None;
            previousTraversalKind = CharacterTraversalKind.None;
            ObservedTraversalCount = 0;
            hasPreviousPosition = true;
        }

        private void Update()
        {
            ResolveReferences();
            if (animator == null || motionRoot == null)
            {
                return;
            }

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            if (!hasPreviousPosition)
            {
                previousPosition = motionRoot.position;
                hasPreviousPosition = true;
            }

            Vector3 delta = motionRoot.position - previousPosition;
            float verticalSpeed = motor != null && motor.enabled
                ? motor.VerticalVelocity
                : delta.y / deltaTime;
            delta.y = 0f;
            ResolvePlanarMotion(
                delta,
                deltaTime,
                out Vector3 planarVelocity,
                out Vector3 desiredPlanarVelocity,
                out Vector3 planarAcceleration);

            float worldSpeed = planarVelocity.magnitude;
            Vector3 localVelocity = motionRoot.InverseTransformDirection(planarVelocity);
            float directionDivisor = Mathf.Max(worldSpeed, motionDirectionThreshold);
            float directionX = worldSpeed > motionDirectionThreshold
                ? Mathf.Clamp(localVelocity.x / directionDivisor, -1f, 1f)
                : 0f;
            float directionY = worldSpeed > motionDirectionThreshold
                ? Mathf.Clamp(localVelocity.z / directionDivisor, -1f, 1f)
                : 0f;
            Vector3 localIntentVelocity = motionRoot.InverseTransformDirection(desiredPlanarVelocity);
            float intentSpeed = desiredPlanarVelocity.magnitude;
            float intentDirectionX = intentSpeed > motionDirectionThreshold
                ? Mathf.Clamp(localIntentVelocity.x / intentSpeed, -1f, 1f)
                : 0f;
            float intentDirectionY = intentSpeed > motionDirectionThreshold
                ? Mathf.Clamp(localIntentVelocity.z / intentSpeed, -1f, 1f)
                : 0f;
            float currentYaw = motionRoot.eulerAngles.y;
            float angularVelocity = Mathf.DeltaAngle(previousYaw, currentYaw) / deltaTime;
            float normalizedTurnRate = Mathf.Clamp(angularVelocity / 360f, -1f, 1f);
            float targetNormalizedSpeed = worldSpeed <= walkReferenceSpeed
                ? Mathf.InverseLerp(0f, Mathf.Max(0.1f, walkReferenceSpeed), worldSpeed) * 0.5f
                : 0.5f + Mathf.InverseLerp(walkReferenceSpeed, Mathf.Max(walkReferenceSpeed + 0.1f, sprintReferenceSpeed), worldSpeed) * 0.5f;
            targetNormalizedSpeed = Mathf.Clamp01(targetNormalizedSpeed);
            float targetAnimationBlendSpeed = ResolveAnimationBlendSpeed(targetNormalizedSpeed);
            float animationInertia = bodyPhysics != null ? bodyPhysics.LocomotionInertiaMultiplier : 1f;
            float gaitDampTime = targetNormalizedSpeed >= smoothedNormalizedSpeed
                ? speedDampTime
                : speedDecelerationDampTime;
            smoothedNormalizedSpeed = Mathf.SmoothDamp(
                smoothedNormalizedSpeed,
                targetNormalizedSpeed,
                ref normalizedSpeedVelocity,
                Mathf.Max(0.01f, gaitDampTime * animationInertia),
                Mathf.Infinity,
                deltaTime);
            if (targetNormalizedSpeed <= 0.0001f && smoothedNormalizedSpeed <= 0.002f)
            {
                smoothedNormalizedSpeed = 0f;
                normalizedSpeedVelocity = 0f;
            }

            float animationBlendDampTime = targetAnimationBlendSpeed >= smoothedAnimationBlendSpeed
                ? Mathf.Min(speedDampTime, 0.08f)
                : speedDecelerationDampTime;
            smoothedAnimationBlendSpeed = Mathf.SmoothDamp(
                smoothedAnimationBlendSpeed,
                targetAnimationBlendSpeed,
                ref animationBlendSpeedVelocity,
                Mathf.Max(0.01f, animationBlendDampTime * animationInertia),
                Mathf.Infinity,
                deltaTime);
            if (targetAnimationBlendSpeed <= 0.0001f && smoothedAnimationBlendSpeed <= 0.002f)
            {
                smoothedAnimationBlendSpeed = 0f;
                animationBlendSpeedVelocity = 0f;
            }

            float normalizedSpeed = Mathf.Clamp01(smoothedNormalizedSpeed);
            float animationBlendSpeed = Mathf.Clamp01(smoothedAnimationBlendSpeed);
            float moveX = directionX * animationBlendSpeed;
            float moveY = directionY * animationBlendSpeed;
            bool grounded = ResolveGrounded();
            UpdateVerticalSignals(
                grounded,
                verticalSpeed,
                new Vector2(directionX, directionY),
                worldSpeed,
                deltaTime);
            bool crouched = motor != null && motor.IsCrouched;
            bool aiming = motor != null && motor.IsAiming;
            CurrentTraversalKind = traversal != null && traversal.IsTraversing
                ? traversal.ActiveKind
                : CharacterTraversalKind.None;
            bool traversing = CurrentTraversalKind != CharacterTraversalKind.None;
            if (traversing && previousTraversalKind == CharacterTraversalKind.None)
            {
                ObservedTraversalCount++;
            }
            previousTraversalKind = CurrentTraversalKind;
            Vector2 travelDirection = new Vector2(directionX, directionY);
            Vector2 intentDirection = new Vector2(intentDirectionX, intentDirectionY);

            Vector2 cadenceDirection = travelDirection.sqrMagnitude > 0.01f
                ? travelDirection
                : intentDirection;
            float targetGaitPlaybackRate = ResolveTargetGaitPlaybackRate(
                targetNormalizedSpeed,
                cadenceDirection,
                aiming,
                crouched);
            float cadenceBlend = 1f - Mathf.Exp(-Mathf.Max(0.1f, cadenceResponse) * deltaTime);
            smoothedGaitPlaybackRate = Mathf.Lerp(
                smoothedGaitPlaybackRate,
                targetGaitPlaybackRate,
                cadenceBlend);
            float normalizedMotionThreshold = motionDirectionThreshold
                / Mathf.Max(0.1f, walkReferenceSpeed * 2f);
            if (targetNormalizedSpeed > normalizedMotionThreshold
                && targetNormalizedSpeed <= 0.12f)
            {
                PeakSlowGaitBlendAdvantage = Mathf.Max(
                    PeakSlowGaitBlendAdvantage,
                    animationBlendSpeed - normalizedSpeed);
                MinimumObservedSlowGaitPlaybackRate = Mathf.Min(
                    MinimumObservedSlowGaitPlaybackRate,
                    smoothedGaitPlaybackRate);
                HasObservedResponsiveSlowGait |= animationBlendSpeed >= normalizedSpeed + 0.015f
                    && smoothedGaitPlaybackRate <= 0.78f;
            }

            float directionThresholdSqr = motionDirectionThreshold * motionDirectionThreshold;
            Vector3 accelerationDirection = desiredPlanarVelocity.sqrMagnitude > directionThresholdSqr
                ? desiredPlanarVelocity.normalized
                : planarVelocity.sqrMagnitude > directionThresholdSqr
                    ? planarVelocity.normalized
                    : previousPlanarVelocity.sqrMagnitude > directionThresholdSqr
                        ? previousPlanarVelocity.normalized
                        : Vector3.zero;
            float normalizedAcceleration = accelerationDirection.sqrMagnitude > 0f
                ? Mathf.Clamp(
                    Vector3.Dot(planarAcceleration, accelerationDirection)
                        / Mathf.Max(1f, accelerationReference),
                    -1f,
                    1f)
                : 0f;
            float directionChange = 0f;
            if (planarVelocity.sqrMagnitude > directionThresholdSqr
                && desiredPlanarVelocity.sqrMagnitude > directionThresholdSqr)
            {
                float alignment = Vector3.Dot(planarVelocity.normalized, desiredPlanarVelocity.normalized);
                directionChange = Mathf.Clamp01((0.7f - alignment) / 1.7f);
            }

            if (!traversing)
            {
                UpdateAuthoredTransitionEvents(
                    worldSpeed,
                    travelDirection,
                    intentDirection,
                    currentYaw,
                    grounded,
                    crouched,
                    deltaTime);
            }

            if (hasSpeedParameter)
            {
                animator.SetFloat(SpeedHash, normalizedSpeed);
            }

            if (hasMoveXParameter)
            {
                animator.SetFloat(MoveXHash, moveX, directionDampTime * animationInertia, Time.deltaTime);
            }

            if (hasMoveYParameter)
            {
                animator.SetFloat(MoveYHash, moveY, directionDampTime * animationInertia, Time.deltaTime);
            }

            if (hasTurnRateParameter)
            {
                animator.SetFloat(TurnRateHash, normalizedTurnRate, directionDampTime * animationInertia, Time.deltaTime);
            }

            if (hasAimingParameter)
            {
                animator.SetBool(AimingHash, aiming);
            }

            if (hasGaitPlaybackRateParameter)
            {
                animator.SetFloat(GaitPlaybackRateHash, smoothedGaitPlaybackRate);
            }

            if (hasAccelerationParameter)
            {
                animator.SetFloat(AccelerationHash, normalizedAcceleration, directionDampTime, deltaTime);
            }

            if (hasDirectionChangeParameter)
            {
                animator.SetFloat(DirectionChangeHash, directionChange, directionDampTime, deltaTime);
            }

            if (hasArmedParameter)
            {
                animator.SetBool(ArmedHash, loadout != null && loadout.HasWeapon);
            }

            if (hasCrouchedParameter)
            {
                animator.SetBool(CrouchedHash, crouched);
            }

            if (grounded && verticalSpeed < 0f)
            {
                verticalSpeed = 0f;
            }

            if (hasGroundedParameter)
            {
                animator.SetBool(GroundedHash, grounded);
            }

            if (hasVerticalSpeedParameter)
            {
                animator.SetFloat(VerticalSpeedHash, verticalSpeed, verticalSpeedDampTime, Time.deltaTime);
            }

            if (hasVerticalPhaseParameter)
            {
                animator.SetFloat(VerticalPhaseHash, currentVerticalPhase, verticalSpeedDampTime, Time.deltaTime);
            }

            if (hasLandingImpactParameter)
            {
                animator.SetFloat(LandingImpactHash, currentLandingImpact);
            }

            if (hasLandingDirectionXParameter)
            {
                animator.SetFloat(LandingDirectionXHash, currentLandingDirection.x);
            }

            if (hasLandingDirectionYParameter)
            {
                animator.SetFloat(LandingDirectionYHash, currentLandingDirection.y);
            }

            if (hasLandingPlanarSpeedParameter)
            {
                animator.SetFloat(
                    LandingPlanarSpeedHash,
                    Mathf.Clamp01(currentLandingPlanarSpeed / Mathf.Max(0.1f, sprintReferenceSpeed)));
            }

            if (hasRollRecoveryParameter)
            {
                animator.SetBool(RollRecoveryHash, IsRollRecoveryActive);
            }

            if (hasTraversingParameter)
            {
                animator.SetBool(TraversingHash, traversing);
            }

            if (hasTraversalKindParameter)
            {
                animator.SetInteger(TraversalKindHash, (int)CurrentTraversalKind);
            }

            previousPosition = motionRoot.position;
            previousYaw = currentYaw;
            previousWorldSpeed = worldSpeed;
            previousPlanarVelocity = planarVelocity;
        }

        private void UpdateVerticalSignals(
            bool grounded,
            float verticalSpeed,
            Vector2 planarDirection,
            float planarSpeed,
            float deltaTime)
        {
            bool wasRollRecoveryActive = IsRollRecoveryActive;
            if (!grounded)
            {
                if (wasGrounded)
                {
                    lastAirborneLandingDirection = Vector2.zero;
                    lastAirbornePlanarSpeed = 0f;
                }

                peakDownwardSpeed = Mathf.Min(peakDownwardSpeed, verticalSpeed);
                currentVerticalPhase = verticalSpeed >= 0f
                    ? Mathf.InverseLerp(0f, Mathf.Max(0.1f, fullAscentReferenceSpeed), verticalSpeed)
                    : -Mathf.InverseLerp(0f, Mathf.Max(0.1f, fullFallReferenceSpeed), -verticalSpeed);
                if (planarSpeed > motionDirectionThreshold && planarDirection.sqrMagnitude > 0.01f)
                {
                    lastAirborneLandingDirection = planarDirection.normalized;
                    lastAirbornePlanarSpeed = planarSpeed;
                }

                currentLandingDirection = lastAirborneLandingDirection;
                currentLandingPlanarSpeed = lastAirbornePlanarSpeed;
                rollRecoveryRemaining = 0f;
                IsRollRecoveryActive = false;
            }
            else
            {
                currentVerticalPhase = 0f;
                if (!wasGrounded)
                {
                    float landingSpeed = motor != null && motor.enabled && motor.LandedThisFrame
                        ? motor.LastLandingSpeed
                        : -peakDownwardSpeed;
                    currentLandingImpact = Mathf.Clamp01(Mathf.InverseLerp(2.6f, 10f, landingSpeed));
                    currentLandingDirection = lastAirborneLandingDirection;
                    currentLandingPlanarSpeed = lastAirbornePlanarSpeed;
                    peakDownwardSpeed = 0f;
                    ObservedLandingCount++;
                    bool heavy = currentLandingImpact >= heavyLandingThreshold;
                    ObservedHeavyLandingCount += heavy ? 1 : 0;
                    ObservedLightLandingCount += heavy ? 0 : 1;
                    HasObservedDirectionalLanding |= currentLandingDirection.sqrMagnitude > 0.01f
                        && currentLandingPlanarSpeed > motionDirectionThreshold;
                    bool motorRollReady = motor != null
                        && motor.enabled
                        && motor.LandedThisFrame
                        && motor.LastLandingRecoveryKind == LandingRecoveryKind.RollReady;
                    bool inferredRollReady = currentLandingImpact >= rollReadyLandingThreshold
                        && currentLandingPlanarSpeed >= rollReadyMinimumPlanarSpeed;
                    if (motorRollReady || inferredRollReady)
                    {
                        rollRecoveryRemaining = Mathf.Max(
                            rollRecoveryHoldSeconds,
                            motorRollReady ? motor.LastLandingRecoveryDuration : 0f);
                    }
                }
                else if (currentLandingImpact > 0f)
                {
                    currentLandingImpact = Mathf.MoveTowards(
                        currentLandingImpact,
                        0f,
                        deltaTime / Mathf.Max(0.05f, landingImpactDecaySeconds));
                }
                else
                {
                    currentLandingDirection = Vector2.MoveTowards(
                        currentLandingDirection,
                        Vector2.zero,
                        deltaTime * 5f);
                    currentLandingPlanarSpeed = Mathf.MoveTowards(
                        currentLandingPlanarSpeed,
                        0f,
                        deltaTime * sprintReferenceSpeed * 5f);
                }

                bool motorRollActive = motor != null
                    && motor.enabled
                    && motor.IsInLandingRecovery
                    && motor.CurrentLandingRecoveryKind == LandingRecoveryKind.RollReady;
                if (motorRollActive)
                {
                    rollRecoveryRemaining = Mathf.Max(
                        rollRecoveryRemaining,
                        motor.LandingRecoveryRemaining);
                }
                else
                {
                    rollRecoveryRemaining = Mathf.Max(0f, rollRecoveryRemaining - deltaTime);
                }

                IsRollRecoveryActive = rollRecoveryRemaining > 0f;
            }

            if (IsRollRecoveryActive && !wasRollRecoveryActive)
            {
                ObservedRollRecoveryCount++;
            }

            wasGrounded = grounded;
        }

        public void Configure(Transform newMotionRoot, float newWalkReferenceSpeed, float newSprintReferenceSpeed)
        {
            walkReferenceSpeed = Mathf.Max(0.1f, newWalkReferenceSpeed);
            sprintReferenceSpeed = Mathf.Max(walkReferenceSpeed + 0.1f, newSprintReferenceSpeed);
            SetMotionRoot(newMotionRoot);
            ResolveReferences();
            CacheAnimatorParameters();
        }

        public void SetMotionRoot(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            previousPosition = motionRoot != null ? motionRoot.position : transform.position;
            previousYaw = motionRoot != null ? motionRoot.eulerAngles.y : transform.eulerAngles.y;
            hasPreviousPosition = motionRoot != null;
        }

        private void ResolveReferences()
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (motionRoot == null)
            {
                motionRoot = transform.root;
            }

            if (motor == null)
            {
                motor = GetComponentInParent<ThirdPersonMotor>();
            }

            if (loadout == null)
            {
                loadout = GetComponentInParent<WeaponLoadout>();
            }

            if (bodyPhysics == null)
            {
                bodyPhysics = GetComponentInParent<CharacterBodyPhysics>();
            }

            if (characterController == null)
            {
                characterController = GetComponentInParent<CharacterController>();
            }

            if (navMeshAgent == null)
            {
                navMeshAgent = GetComponentInParent<NavMeshAgent>();
            }

            if (traversal == null)
            {
                traversal = GetComponentInParent<CharacterTraversalController>();
            }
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

            if (characterController != null && characterController.enabled)
            {
                return characterController.isGrounded;
            }

            if (navMeshAgent != null && navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
            {
                return true;
            }

            return Physics.Raycast(
                motionRoot.position + Vector3.up * 0.12f,
                Vector3.down,
                0.28f,
                ~0,
                QueryTriggerInteraction.Ignore);
        }

        private void ResolvePlanarMotion(
            Vector3 planarDelta,
            float deltaTime,
            out Vector3 planarVelocity,
            out Vector3 desiredPlanarVelocity,
            out Vector3 planarAcceleration)
        {
            Vector3 measuredVelocity = planarDelta / Mathf.Max(deltaTime, 0.0001f);
            measuredVelocity.y = 0f;

            if (motor != null && motor.enabled)
            {
                Vector3 controllerVelocity = motor.ActualPlanarVelocity;
                controllerVelocity.y = 0f;
                bool externallyDisplaced = measuredVelocity.sqrMagnitude
                    > controllerVelocity.sqrMagnitude + 0.01f;
                planarVelocity = externallyDisplaced ? measuredVelocity : controllerVelocity;
                desiredPlanarVelocity = motor.DesiredPlanarVelocity;
                desiredPlanarVelocity.y = 0f;
                planarAcceleration = externallyDisplaced
                    ? (planarVelocity - previousPlanarVelocity) / Mathf.Max(deltaTime, 0.0001f)
                    : motor.PlanarAcceleration;
                planarAcceleration.y = 0f;
                return;
            }

            if (navMeshAgent != null && navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
            {
                Vector3 agentVelocity = navMeshAgent.velocity;
                agentVelocity.y = 0f;
                planarVelocity = measuredVelocity.sqrMagnitude > agentVelocity.sqrMagnitude + 0.01f
                    ? measuredVelocity
                    : agentVelocity;
                desiredPlanarVelocity = navMeshAgent.desiredVelocity;
                desiredPlanarVelocity.y = 0f;
                planarAcceleration = (planarVelocity - previousPlanarVelocity)
                    / Mathf.Max(deltaTime, 0.0001f);
                return;
            }

            planarVelocity = measuredVelocity;
            desiredPlanarVelocity = measuredVelocity;
            planarAcceleration = (planarVelocity - previousPlanarVelocity)
                / Mathf.Max(deltaTime, 0.0001f);
        }

        private float ResolveTargetGaitPlaybackRate(
            float normalizedSpeed,
            Vector2 direction,
            bool aiming,
            bool crouched)
        {
            float normalizedMotionThreshold = motionDirectionThreshold
                / Mathf.Max(0.1f, walkReferenceSpeed * 2f);
            if (normalizedSpeed <= normalizedMotionThreshold)
            {
                return 1f;
            }

            float playbackRate = normalizedSpeed <= 0.5f
                ? Mathf.Lerp(
                    minimumGaitPlaybackRate,
                    1.04f,
                    Mathf.Pow(
                        Mathf.InverseLerp(normalizedMotionThreshold, 0.5f, normalizedSpeed),
                        0.62f))
                : Mathf.Lerp(1.04f, 1.2f, Mathf.InverseLerp(0.5f, 1f, normalizedSpeed));
            if (direction.y < -0.25f)
            {
                playbackRate *= 0.96f;
            }

            playbackRate *= Mathf.Lerp(1f, 0.98f, Mathf.Clamp01(Mathf.Abs(direction.x)));
            if (crouched)
            {
                playbackRate *= 0.92f;
            }
            else if (aiming)
            {
                playbackRate *= 0.95f;
            }

            return Mathf.Clamp(playbackRate, minimumGaitPlaybackRate, maximumGaitPlaybackRate);
        }

        private float ResolveAnimationBlendSpeed(float normalizedSpeed)
        {
            if (normalizedSpeed <= 0f || normalizedSpeed >= 0.5f)
            {
                return Mathf.Clamp01(normalizedSpeed);
            }

            float walkProgress = Mathf.Clamp01(normalizedSpeed / 0.5f);
            return 0.5f * Mathf.Pow(walkProgress, lowSpeedBlendExponent);
        }

        private void CacheAnimatorParameters()
        {
            hasSpeedParameter = false;
            hasMoveXParameter = false;
            hasMoveYParameter = false;
            hasTurnRateParameter = false;
            hasAimingParameter = false;
            hasArmedParameter = false;
            hasCrouchedParameter = false;
            hasGroundedParameter = false;
            hasVerticalSpeedParameter = false;
            hasVerticalPhaseParameter = false;
            hasLandingImpactParameter = false;
            hasLandingDirectionXParameter = false;
            hasLandingDirectionYParameter = false;
            hasLandingPlanarSpeedParameter = false;
            hasRollRecoveryParameter = false;
            hasTraversingParameter = false;
            hasTraversalKindParameter = false;
            hasTransitionXParameter = false;
            hasTransitionYParameter = false;
            hasPivotAmountParameter = false;
            hasGaitPlaybackRateParameter = false;
            hasAccelerationParameter = false;
            hasDirectionChangeParameter = false;
            hasStartMovementParameter = false;
            hasStopMovementParameter = false;
            hasPivotParameter = false;
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                AnimatorControllerParameter parameter = parameters[i];
                if (parameter.nameHash == SpeedHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasSpeedParameter = true;
                }
                else if (parameter.nameHash == MoveXHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasMoveXParameter = true;
                }
                else if (parameter.nameHash == MoveYHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasMoveYParameter = true;
                }
                else if (parameter.nameHash == TurnRateHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasTurnRateParameter = true;
                }
                else if (parameter.nameHash == AimingHash && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    hasAimingParameter = true;
                }
                else if (parameter.nameHash == ArmedHash && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    hasArmedParameter = true;
                }
                else if (parameter.nameHash == CrouchedHash && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    hasCrouchedParameter = true;
                }
                else if (parameter.nameHash == GroundedHash && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    hasGroundedParameter = true;
                }
                else if (parameter.nameHash == VerticalSpeedHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasVerticalSpeedParameter = true;
                }
                else if (parameter.nameHash == VerticalPhaseHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasVerticalPhaseParameter = true;
                }
                else if (parameter.nameHash == LandingImpactHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasLandingImpactParameter = true;
                }
                else if (parameter.nameHash == LandingDirectionXHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasLandingDirectionXParameter = true;
                }
                else if (parameter.nameHash == LandingDirectionYHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasLandingDirectionYParameter = true;
                }
                else if (parameter.nameHash == LandingPlanarSpeedHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasLandingPlanarSpeedParameter = true;
                }
                else if (parameter.nameHash == RollRecoveryHash && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    hasRollRecoveryParameter = true;
                }
                else if (parameter.nameHash == TraversingHash && parameter.type == AnimatorControllerParameterType.Bool)
                {
                    hasTraversingParameter = true;
                }
                else if (parameter.nameHash == TraversalKindHash && parameter.type == AnimatorControllerParameterType.Int)
                {
                    hasTraversalKindParameter = true;
                }
                else if (parameter.nameHash == TransitionXHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasTransitionXParameter = true;
                }
                else if (parameter.nameHash == TransitionYHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasTransitionYParameter = true;
                }
                else if (parameter.nameHash == PivotAmountHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasPivotAmountParameter = true;
                }
                else if (parameter.nameHash == GaitPlaybackRateHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasGaitPlaybackRateParameter = true;
                }
                else if (parameter.nameHash == AccelerationHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasAccelerationParameter = true;
                }
                else if (parameter.nameHash == DirectionChangeHash && parameter.type == AnimatorControllerParameterType.Float)
                {
                    hasDirectionChangeParameter = true;
                }
                else if (parameter.nameHash == StartMovementHash && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    hasStartMovementParameter = true;
                }
                else if (parameter.nameHash == StopMovementHash && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    hasStopMovementParameter = true;
                }
                else if (parameter.nameHash == PivotHash && parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    hasPivotParameter = true;
                }
            }
        }

        private void UpdateAuthoredTransitionEvents(
            float worldSpeed,
            Vector2 travelDirection,
            Vector2 intentDirection,
            float currentYaw,
            bool grounded,
            bool crouched,
            float deltaTime)
        {
            if (animator == null)
            {
                return;
            }

            pivotCooldown = Mathf.Max(0f, pivotCooldown - deltaTime);
            bool hasTravelDirection = travelDirection.sqrMagnitude > 0.25f;
            if (hasTravelDirection)
            {
                travelDirection.Normalize();
            }

            bool hasIntentDirection = intentDirection.sqrMagnitude > 0.25f;
            if (hasIntentDirection)
            {
                intentDirection.Normalize();
            }

            Vector2 eventDirection = hasIntentDirection ? intentDirection : travelDirection;
            bool hasEventDirection = hasIntentDirection || hasTravelDirection;

            if (crouched)
            {
                if (hasStartMovementParameter)
                {
                    animator.ResetTrigger(StartMovementHash);
                }

                if (hasStopMovementParameter)
                {
                    animator.ResetTrigger(StopMovementHash);
                }

                if (hasPivotParameter)
                {
                    animator.ResetTrigger(PivotHash);
                }

                accumulatedStationaryYaw = 0f;
                if (hasEventDirection)
                {
                    lastTravelDirection = eventDirection;
                }

                return;
            }

            bool started = grounded
                && previousWorldSpeed <= stopEventSpeed
                && worldSpeed >= startEventSpeed
                && hasEventDirection;
            bool stopped = grounded
                && previousWorldSpeed >= startEventSpeed
                && worldSpeed <= stopEventSpeed;
            bool changedDirection = grounded
                && previousWorldSpeed >= startEventSpeed
                && (worldSpeed >= startEventSpeed || hasIntentDirection)
                && hasEventDirection
                && Vector2.Dot(lastTravelDirection, eventDirection) <= directionChangeDot;

            if (started || changedDirection)
            {
                SetTransitionDirection(eventDirection);
                if (hasStopMovementParameter)
                {
                    animator.ResetTrigger(StopMovementHash);
                }

                if (hasStartMovementParameter)
                {
                    animator.SetTrigger(StartMovementHash);
                }
            }
            else if (stopped)
            {
                SetTransitionDirection(lastTravelDirection);
                if (hasStartMovementParameter)
                {
                    animator.ResetTrigger(StartMovementHash);
                }

                if (hasStopMovementParameter)
                {
                    animator.SetTrigger(StopMovementHash);
                }
            }

            if (hasEventDirection)
            {
                lastTravelDirection = eventDirection;
            }

            float yawDelta = Mathf.DeltaAngle(previousYaw, currentYaw);
            if (grounded && worldSpeed <= stationaryPivotSpeed && pivotCooldown <= 0f)
            {
                accumulatedStationaryYaw += yawDelta;
                if (Mathf.Abs(accumulatedStationaryYaw) >= pivotTriggerAngle)
                {
                    float magnitude = Mathf.Abs(accumulatedStationaryYaw) >= pivot180Angle ? 1f : 0.5f;
                    // Positive Unity yaw turns right; negative yaw turns left.
                    float pivotAmount = Mathf.Sign(accumulatedStationaryYaw) * magnitude;
                    if (hasPivotAmountParameter)
                    {
                        animator.SetFloat(PivotAmountHash, pivotAmount);
                    }

                    if (hasPivotParameter)
                    {
                        animator.SetTrigger(PivotHash);
                    }

                    accumulatedStationaryYaw = 0f;
                    pivotCooldown = pivotCooldownSeconds;
                }
            }
            else
            {
                accumulatedStationaryYaw = 0f;
            }
        }

        private void SetTransitionDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0.0001f)
            {
                direction = Vector2.up;
            }
            else
            {
                direction.Normalize();
            }

            if (hasTransitionXParameter)
            {
                animator.SetFloat(TransitionXHash, direction.x);
            }

            if (hasTransitionYParameter)
            {
                animator.SetFloat(TransitionYHash, direction.y);
            }
        }
    }
}
