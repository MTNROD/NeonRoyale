using NeonRoyale.Combat;
using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Player
{
    public enum LandingRecoveryKind
    {
        None,
        Soft,
        Braced,
        RollReady
    }

    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonMotor : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float sprintSpeed = 9f;
        [SerializeField] private float crouchSpeedMultiplier = 0.55f;
        [SerializeField] private float aimSpeedMultiplier = 0.72f;
        [SerializeField] private float jumpHeight = 1.4f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float turnSmoothTime = 0.08f;
        [SerializeField] private float aimTurnSpeed = 18f;
        [SerializeField] private float crouchHeightMultiplier = 0.62f;
        [SerializeField] private float crouchBlendSpeed = 12f;
        [SerializeField, Range(0.005f, 0.1f)] private float movementInputDeadZone = 0.02f;
        [Header("Jump response")]
        [SerializeField, Range(0.05f, 0.25f)] private float coyoteTime = 0.14f;
        [SerializeField, Range(0.05f, 0.25f)] private float jumpBufferTime = 0.16f;
        [SerializeField, Range(0.02f, 0.18f)] private float minimumJumpHoldTime = 0.08f;
        [SerializeField, Range(0.25f, 0.8f)] private float jumpReleaseVelocityMultiplier = 0.48f;
        [SerializeField, Range(0.4f, 1f)] private float apexGravityMultiplier = 0.72f;
        [SerializeField, Range(1f, 4f)] private float earlyReleaseGravityMultiplier = 2.25f;
        [SerializeField, Range(1f, 3f)] private float fallGravityMultiplier = 1.48f;
        [SerializeField, Range(0.2f, 2.5f)] private float apexVelocityWindow = 1.15f;
        [SerializeField, Range(10f, 80f)] private float terminalFallSpeed = 42f;
        [Header("Planar response")]
        [SerializeField, Min(1f)] private float groundAcceleration = 34f;
        [SerializeField, Min(1f)] private float groundDeceleration = 42f;
        [SerializeField, Min(1f)] private float reversalAcceleration = 48f;
        [SerializeField, Range(0f, 1f)] private float airControlMultiplier = 0.42f;

        [Header("Airborne steering")]
        [SerializeField, Range(0.5f, 1.5f)] private float ascentAirControlMultiplier = 1.08f;
        [SerializeField, Range(0.5f, 1.75f)] private float apexAirControlMultiplier = 1.32f;
        [SerializeField, Range(0.35f, 1.25f)] private float fallAirControlMultiplier = 0.82f;
        [SerializeField, Range(0.2f, 1f)] private float airReversalControlMultiplier = 0.58f;
        [SerializeField, Range(0.2f, 1f)] private float airBrakingControlMultiplier = 0.72f;

        [Header("Landing recovery")]
        [SerializeField, Range(4f, 12f)] private float minimumRecoveryImpactSpeed = 8.5f;
        [SerializeField, Range(10f, 30f)] private float fullRecoveryImpactSpeed = 16f;
        [SerializeField, Range(0.5f, 3f)] private float minimumRecoveryDropHeight = 1.6f;
        [SerializeField, Range(2f, 10f)] private float fullRecoveryDropHeight = 5f;
        [SerializeField, Range(0.02f, 0.15f)] private float softLandingRecoveryDuration = 0.05f;
        [SerializeField, Range(0.2f, 0.75f)] private float heavyLandingRecoveryDuration = 0.42f;
        [SerializeField, Range(0.55f, 1.1f)] private float rollLandingRecoveryDuration = 0.8f;
        [SerializeField, Range(0.1f, 0.65f)] private float bracedLandingThreshold = 0.28f;
        [SerializeField, Range(0.55f, 1f)] private float rollReadyLandingThreshold = 0.76f;
        [SerializeField, Range(2f, 9f)] private float rollReadyMinimumPlanarSpeed = 4.2f;
        [SerializeField, Range(0.15f, 1f)] private float landingAccelerationMultiplier = 0.56f;
        [SerializeField, Range(0.15f, 1f)] private float landingBrakingMultiplier = 0.72f;
        [SerializeField, Range(0.1f, 1f)] private float landingReversalMultiplier = 0.32f;

        private CharacterController controller;
        private Transform bodyVisual;
        private Transform headVisual;
        private Transform muzzle;
        private Transform weaponVisual;
        private CombatantStatusEffects statusEffects;
        private CharacterGameplayProfile gameplayProfile;
        private CharacterBodyPhysics bodyPhysics;
        private LocalPlayerMarker localPlayer;
        private CharacterTraversalController traversal;
        private Vector3 standingCenter;
        private float standingHeight;
        private Vector3 bodyStandingPosition;
        private Vector3 bodyStandingScale;
        private Vector3 headStandingPosition;
        private Vector3 muzzleStandingPosition;
        private Vector3 weaponStandingPosition;
        private float verticalVelocity;
        private float turnSmoothVelocity;
        private bool isCrouched;
        private bool sprintToggleActive;
        private float crouchBlend;
        private Vector3 planarVelocity;
        private Vector3 actualPlanarVelocity;
        private Vector3 desiredPlanarVelocity;
        private Vector3 planarAcceleration;
        private bool wasGrounded = true;
        private float coyoteTimeRemaining;
        private float jumpBufferTimeRemaining;
        private float activeJumpAge;
        private float activeJumpStartHeight;
        private float activeJumpPeakHeight;
        private bool jumpConsumedSinceGrounded;
        private bool jumpRequestWasAirborne;
        private bool jumpHeld;
        private bool externalJumpHeld;
        private bool jumpCutAppliedThisJump;
        private bool activeJump;
        private bool jumpPressedThisFrame;
        private bool airborneTracking;
        private float airbornePeakHeight;
        private float landingRecoveryRemaining;
        private float landingRecoveryDuration;

        public bool IsCrouched => isCrouched;
        public bool IsAiming { get; private set; }
        public bool HasMovementInput { get; private set; }
        public bool IsFreeOrbitActive => !HasMovementInput && !IsAiming;
        public bool IsGrounded => controller != null && controller.enabled && controller.isGrounded;
        public float VerticalVelocity => verticalVelocity;
        public Vector3 PlanarVelocity => planarVelocity;
        public Vector3 ActualPlanarVelocity => actualPlanarVelocity;
        public Vector3 DesiredPlanarVelocity => desiredPlanarVelocity;
        public Vector3 PlanarAcceleration => planarAcceleration;
        public float PlanarSpeed => actualPlanarVelocity.magnitude;
        public bool JumpedThisFrame { get; private set; }
        public bool LandedThisFrame { get; private set; }
        public float LastLandingSpeed { get; private set; }
        public float AirborneTime { get; private set; }
        public float CoyoteTimeRemaining => coyoteTimeRemaining;
        public float JumpBufferTimeRemaining => jumpBufferTimeRemaining;
        public bool IsWithinCoyoteTime => !IsGrounded && coyoteTimeRemaining > 0f;
        public bool HasBufferedJump => jumpBufferTimeRemaining > 0f;
        public bool JumpHeld => jumpHeld;
        public bool JumpCutAppliedThisJump => jumpCutAppliedThisJump;
        public bool LastJumpUsedCoyoteTime { get; private set; }
        public bool LastJumpUsedBufferedInput { get; private set; }
        public float LastJumpPeakHeight { get; private set; }
        public float LastJumpAirtime { get; private set; }
        public int StartedJumpCount { get; private set; }
        public int CompletedJumpCount { get; private set; }
        public int CoyoteJumpCount { get; private set; }
        public int BufferedJumpCount { get; private set; }
        public float CurrentAirControlMultiplier { get; private set; } = 1f;
        public bool HasObservedAscentAirControl { get; private set; }
        public bool HasObservedApexAirControl { get; private set; }
        public bool HasObservedFallAirControl { get; private set; }
        public float LastLandingDropHeight { get; private set; }
        public float LastLandingPlanarSpeed { get; private set; }
        public float LastLandingRecoverySeverity { get; private set; }
        public float LastLandingRecoveryDuration { get; private set; }
        public LandingRecoveryKind LastLandingRecoveryKind { get; private set; }
        public LandingRecoveryKind CurrentLandingRecoveryKind => IsInLandingRecovery
            ? LastLandingRecoveryKind
            : LandingRecoveryKind.None;
        public bool IsInLandingRecovery => landingRecoveryRemaining > 0f;
        public float LandingRecoveryRemaining => landingRecoveryRemaining;
        public float LandingRecoveryNormalized => landingRecoveryDuration > 0.0001f
            ? Mathf.Clamp01(landingRecoveryRemaining / landingRecoveryDuration)
            : 0f;
        public bool LastLandingWasRollReady => LastLandingRecoveryKind == LandingRecoveryKind.RollReady;
        public int BracedLandingCount { get; private set; }
        public int RollReadyLandingCount { get; private set; }
        public bool IsTraversing => traversal != null && traversal.IsTraversing;
        public CharacterTraversalKind ActiveTraversalKind => traversal != null
            ? traversal.ActiveKind
            : CharacterTraversalKind.None;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            statusEffects = GetComponent<CombatantStatusEffects>();
            gameplayProfile = GetComponent<CharacterGameplayProfile>();
            bodyPhysics = GetComponent<CharacterBodyPhysics>();
            localPlayer = GetComponent<LocalPlayerMarker>();
            traversal = GetComponent<CharacterTraversalController>();
            if (traversal == null)
            {
                traversal = gameObject.AddComponent<CharacterTraversalController>();
            }
            standingHeight = controller.height;
            standingCenter = controller.center;
            wasGrounded = controller.isGrounded;
            coyoteTimeRemaining = wasGrounded ? coyoteTime : 0f;
            airborneTracking = !wasGrounded;
            airbornePeakHeight = transform.position.y;

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            RefreshStandingShape();
        }

        public void RefreshStandingShape()
        {
            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }

            if (controller == null)
            {
                return;
            }

            standingHeight = controller.height;
            standingCenter = controller.center;
            bodyVisual = transform.Find("Cartoon Body");
            headVisual = transform.Find("Big Head");
            muzzle = transform.Find("Muzzle");
            weaponVisual = transform.Find("Equipped Energy Blaster");

            if (bodyVisual != null)
            {
                bodyStandingPosition = bodyVisual.localPosition;
                bodyStandingScale = bodyVisual.localScale;
            }

            if (headVisual != null)
            {
                headStandingPosition = headVisual.localPosition;
            }

            if (muzzle != null)
            {
                muzzleStandingPosition = muzzle.localPosition;
            }

            if (weaponVisual != null)
            {
                weaponStandingPosition = weaponVisual.localPosition;
            }
        }

        private void Update()
        {
            BeginVerticalFrame();
            if (traversal != null && traversal.IsTraversing)
            {
                ApplyTraversalMotion();
                return;
            }

            if (localPlayer == null)
            {
                localPlayer = GetComponent<LocalPlayerMarker>();
            }

            if (localPlayer != null && GameplayCursorLock.IsGameplayInputBlocked)
            {
                IsAiming = false;
                sprintToggleActive = false;
                ApplyBlockedInputMotion();
                return;
            }

            UpdateAimAndCrouchState();

            Vector2 input = GameInput.ReadMove();
            HasMovementInput = input.sqrMagnitude > movementInputDeadZone * movementInputDeadZone;
            float inputMagnitude = Mathf.Clamp01(input.magnitude);
            Vector3 inputDirection = new Vector3(input.x, 0f, input.y).normalized;
            bool isGrounded = controller.isGrounded;
            float landingSpeedCandidate = verticalVelocity;
            UpdateGroundGrace(isGrounded, Time.deltaTime);
            CaptureJumpInput(isGrounded);

            Vector3 move = ResolveMoveDirection(inputDirection);
            float speed = ResolveMoveSpeed(input);
            bool traversalRequested = jumpPressedThisFrame
                || (externalJumpHeld && jumpBufferTimeRemaining > 0f);
            if (!isCrouched
                && HasMovementInput
                && traversal != null
                && traversal.TryStart(move, speed * inputMagnitude, traversalRequested))
            {
                verticalVelocity = 0f;
                jumpBufferTimeRemaining = 0f;
                jumpRequestWasAirborne = false;
                desiredPlanarVelocity = move.normalized * speed * inputMagnitude;
                planarVelocity = desiredPlanarVelocity;
                actualPlanarVelocity = desiredPlanarVelocity;
                planarAcceleration = Vector3.zero;
                landingRecoveryRemaining = 0f;
                landingRecoveryDuration = 0f;
                return;
            }

            if (isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            TryStartQueuedJump(isGrounded);
            ApplyResponsiveGravity(Time.deltaTime);

            if (!HasMovementInput && IsAiming)
            {
                RotateTowardCamera(false);
            }

            Vector3 targetPlanarVelocity = move.sqrMagnitude > 0.01f
                ? move.normalized * speed * inputMagnitude
                : Vector3.zero;
            UpdatePlanarVelocity(targetPlanarVelocity, isGrounded, Time.deltaTime);

            Vector3 velocity = planarVelocity;
            velocity.y = verticalVelocity;
            CollisionFlags collisionFlags = controller.Move(velocity * Time.deltaTime);
            UpdateActualPlanarVelocity();
            UpdateVerticalTelemetry(
                controller.isGrounded || (collisionFlags & CollisionFlags.Below) != 0,
                Mathf.Min(landingSpeedCandidate, verticalVelocity),
                Time.deltaTime);
            AdvanceJumpTimers(Time.deltaTime);

            ApplyCrouchShape();
        }

        private void ApplyBlockedInputMotion()
        {
            HasMovementInput = false;
            bool isGrounded = controller.isGrounded;
            float landingSpeedCandidate = verticalVelocity;
            jumpHeld = false;
            jumpBufferTimeRemaining = 0f;
            UpdateGroundGrace(isGrounded, Time.deltaTime);
            if (isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            ApplyResponsiveGravity(Time.deltaTime);
            UpdatePlanarVelocity(Vector3.zero, isGrounded, Time.deltaTime);
            Vector3 velocity = planarVelocity;
            velocity.y = verticalVelocity;
            CollisionFlags collisionFlags = controller.Move(velocity * Time.deltaTime);
            UpdateActualPlanarVelocity();
            UpdateVerticalTelemetry(
                controller.isGrounded || (collisionFlags & CollisionFlags.Below) != 0,
                Mathf.Min(landingSpeedCandidate, verticalVelocity),
                Time.deltaTime);
            AdvanceJumpTimers(Time.deltaTime);
            ApplyCrouchShape();
        }

        private void OnDisable()
        {
            planarVelocity = Vector3.zero;
            actualPlanarVelocity = Vector3.zero;
            desiredPlanarVelocity = Vector3.zero;
            planarAcceleration = Vector3.zero;
            JumpedThisFrame = false;
            LandedThisFrame = false;
            AirborneTime = 0f;
            coyoteTimeRemaining = 0f;
            jumpBufferTimeRemaining = 0f;
            activeJumpAge = 0f;
            jumpConsumedSinceGrounded = false;
            jumpRequestWasAirborne = false;
            jumpHeld = false;
            externalJumpHeld = false;
            jumpCutAppliedThisJump = false;
            activeJump = false;
            airborneTracking = false;
            airbornePeakHeight = transform.position.y;
            landingRecoveryRemaining = 0f;
            landingRecoveryDuration = 0f;
            CurrentAirControlMultiplier = 1f;
            HasObservedAscentAirControl = false;
            HasObservedApexAirControl = false;
            HasObservedFallAirControl = false;
            jumpPressedThisFrame = false;
        }

        private void BeginVerticalFrame()
        {
            JumpedThisFrame = false;
            LandedThisFrame = false;
            jumpPressedThisFrame = false;
            landingRecoveryRemaining = Mathf.Max(
                0f,
                landingRecoveryRemaining - Mathf.Max(0f, Time.deltaTime));
        }

        private void UpdateVerticalTelemetry(bool grounded, float landingSpeedCandidate, float deltaTime)
        {
            if (grounded)
            {
                if (!wasGrounded && !JumpedThisFrame)
                {
                    LandedThisFrame = true;
                    LastLandingSpeed = Mathf.Max(0f, -landingSpeedCandidate);
                    CaptureLandingRecovery();
                    if (activeJump)
                    {
                        LastJumpPeakHeight = Mathf.Max(0f, activeJumpPeakHeight - activeJumpStartHeight);
                        LastJumpAirtime = AirborneTime;
                        CompletedJumpCount++;
                        activeJump = false;
                    }
                }

                AirborneTime = 0f;
                airborneTracking = false;
            }
            else
            {
                if (!airborneTracking)
                {
                    airborneTracking = true;
                    airbornePeakHeight = transform.position.y;
                }
                else
                {
                    airbornePeakHeight = Mathf.Max(airbornePeakHeight, transform.position.y);
                }

                AirborneTime += Mathf.Max(0f, deltaTime);
                if (activeJump)
                {
                    activeJumpAge += Mathf.Max(0f, deltaTime);
                    activeJumpPeakHeight = Mathf.Max(activeJumpPeakHeight, transform.position.y);
                }
            }

            wasGrounded = grounded && !JumpedThisFrame;
        }

        public void RequestJump()
        {
            externalJumpHeld = true;
            QueueJumpRequest(IsGrounded);
        }

        public void ReleaseJump()
        {
            externalJumpHeld = false;
        }

        private void CaptureJumpInput(bool grounded)
        {
            bool inputDown = GameInput.JumpDown;
            bool inputHeld = GameInput.JumpHeld;
            jumpPressedThisFrame = inputDown;
            jumpHeld = inputHeld || externalJumpHeld;
            if (inputDown)
            {
                QueueJumpRequest(grounded);
            }
        }

        private void ApplyTraversalMotion()
        {
            HasMovementInput = true;
            verticalVelocity = 0f;
            jumpBufferTimeRemaining = 0f;
            jumpRequestWasAirborne = false;
            Vector3 currentVelocity = traversal.TraversalVelocity;
            planarVelocity = Vector3.ProjectOnPlane(currentVelocity, Vector3.up);
            actualPlanarVelocity = planarVelocity;
            desiredPlanarVelocity = planarVelocity;
            planarAcceleration = Vector3.zero;
        }

        private void QueueJumpRequest(bool grounded)
        {
            jumpBufferTimeRemaining = Mathf.Max(0.01f, jumpBufferTime);
            jumpRequestWasAirborne = !grounded;
        }

        private void UpdateGroundGrace(bool grounded, float deltaTime)
        {
            if (grounded && verticalVelocity <= 0f && !JumpedThisFrame)
            {
                coyoteTimeRemaining = coyoteTime;
                jumpConsumedSinceGrounded = false;
                return;
            }

            if (!grounded)
            {
                coyoteTimeRemaining = Mathf.Max(0f, coyoteTimeRemaining - Mathf.Max(0f, deltaTime));
            }
        }

        private void TryStartQueuedJump(bool grounded)
        {
            if (jumpBufferTimeRemaining <= 0f
                || jumpConsumedSinceGrounded
                || isCrouched
                || (!grounded && coyoteTimeRemaining <= 0f))
            {
                return;
            }

            bool usedCoyoteTime = !grounded;
            bool usedBufferedInput = grounded && jumpRequestWasAirborne;
            verticalVelocity = Mathf.Sqrt(Mathf.Max(0.01f, jumpHeight) * -2f * Mathf.Min(-0.01f, gravity));
            JumpedThisFrame = true;
            jumpConsumedSinceGrounded = true;
            jumpCutAppliedThisJump = false;
            coyoteTimeRemaining = 0f;
            jumpBufferTimeRemaining = 0f;
            jumpRequestWasAirborne = false;
            activeJump = true;
            activeJumpAge = 0f;
            activeJumpStartHeight = transform.position.y;
            activeJumpPeakHeight = activeJumpStartHeight;
            LastJumpUsedCoyoteTime = usedCoyoteTime;
            LastJumpUsedBufferedInput = usedBufferedInput;
            StartedJumpCount++;
            CoyoteJumpCount += usedCoyoteTime ? 1 : 0;
            BufferedJumpCount += usedBufferedInput ? 1 : 0;
            landingRecoveryRemaining = 0f;
            landingRecoveryDuration = 0f;
        }

        private void CaptureLandingRecovery()
        {
            LastLandingDropHeight = airborneTracking
                ? Mathf.Max(0f, airbornePeakHeight - transform.position.y)
                : 0f;
            LastLandingPlanarSpeed = Mathf.Max(planarVelocity.magnitude, actualPlanarVelocity.magnitude);

            float impactSeverity = Mathf.InverseLerp(
                minimumRecoveryImpactSpeed,
                Mathf.Max(minimumRecoveryImpactSpeed + 0.01f, fullRecoveryImpactSpeed),
                LastLandingSpeed);
            float heightSeverity = Mathf.InverseLerp(
                minimumRecoveryDropHeight,
                Mathf.Max(minimumRecoveryDropHeight + 0.01f, fullRecoveryDropHeight),
                LastLandingDropHeight);
            LastLandingRecoverySeverity = Mathf.Clamp01(Mathf.Max(impactSeverity, heightSeverity));
            bool rollReady = LastLandingRecoverySeverity >= rollReadyLandingThreshold
                && LastLandingPlanarSpeed >= rollReadyMinimumPlanarSpeed;
            if (rollReady)
            {
                LastLandingRecoveryKind = LandingRecoveryKind.RollReady;
                RollReadyLandingCount++;
            }
            else if (LastLandingRecoverySeverity >= bracedLandingThreshold)
            {
                LastLandingRecoveryKind = LandingRecoveryKind.Braced;
                BracedLandingCount++;
            }
            else
            {
                LastLandingRecoveryKind = LandingRecoveryKind.Soft;
            }

            LastLandingRecoveryDuration = Mathf.Lerp(
                softLandingRecoveryDuration,
                heavyLandingRecoveryDuration,
                LastLandingRecoverySeverity);
            if (rollReady)
            {
                LastLandingRecoveryDuration = Mathf.Max(
                    LastLandingRecoveryDuration,
                    rollLandingRecoveryDuration);
            }

            landingRecoveryDuration = LastLandingRecoveryDuration;
            landingRecoveryRemaining = landingRecoveryDuration;
        }

        private void ApplyResponsiveGravity(float deltaTime)
        {
            float safeDeltaTime = Mathf.Max(0f, deltaTime);
            if (verticalVelocity > 0f
                && activeJump
                && !jumpHeld
                && !jumpCutAppliedThisJump
                && activeJumpAge >= minimumJumpHoldTime)
            {
                verticalVelocity *= jumpReleaseVelocityMultiplier;
                jumpCutAppliedThisJump = true;
            }

            float gravityMultiplier;
            if (Mathf.Abs(verticalVelocity) <= apexVelocityWindow)
            {
                gravityMultiplier = apexGravityMultiplier;
            }
            else if (verticalVelocity > 0f)
            {
                gravityMultiplier = jumpHeld || activeJumpAge < minimumJumpHoldTime
                    ? 1f
                    : earlyReleaseGravityMultiplier;
            }
            else
            {
                gravityMultiplier = fallGravityMultiplier;
            }

            verticalVelocity += gravity * gravityMultiplier * safeDeltaTime;
            verticalVelocity = Mathf.Max(verticalVelocity, -Mathf.Abs(terminalFallSpeed));
        }

        private void AdvanceJumpTimers(float deltaTime)
        {
            jumpBufferTimeRemaining = Mathf.Max(
                0f,
                jumpBufferTimeRemaining - Mathf.Max(0f, deltaTime));
        }

        public void ApplyStats(float newMoveSpeed, float newSprintSpeed)
        {
            moveSpeed = newMoveSpeed;
            sprintSpeed = newSprintSpeed;
        }

        private void UpdateAimAndCrouchState()
        {
            IsAiming = GameInput.AimHeld;

            if (GameInput.CrouchDown)
            {
                if (isCrouched)
                {
                    if (CanStand())
                    {
                        isCrouched = false;
                    }
                }
                else
                {
                    isCrouched = true;
                }
            }
        }

        private Vector3 ResolveMoveDirection(Vector3 inputDirection)
        {
            if (inputDirection.sqrMagnitude <= 0.01f)
            {
                return Vector3.zero;
            }

            float targetAngle = Mathf.Atan2(inputDirection.x, inputDirection.z) * Mathf.Rad2Deg;
            if (cameraTransform != null)
            {
                targetAngle += cameraTransform.eulerAngles.y;
            }

            // Movement remains camera-relative, but the body faces the camera heading.
            // This keeps forward, backward and lateral input as true strafing directions.
            if (!RotateTowardCamera(true))
            {
                float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref turnSmoothVelocity, turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, angle, 0f);
            }

            return Quaternion.Euler(0f, targetAngle, 0f) * Vector3.forward;
        }

        private float ResolveMoveSpeed(Vector2 moveInput)
        {
            if (moveInput.y <= 0.2f)
            {
                sprintToggleActive = false;
            }

            bool canSprint = !isCrouched
                && !IsAiming
                && moveInput.y > 0.2f
                && ResolveSprintIntent(moveInput);
            float speed = canSprint ? sprintSpeed : moveSpeed;

            if (isCrouched)
            {
                speed *= crouchSpeedMultiplier;
            }

            if (IsAiming)
            {
                speed *= aimSpeedMultiplier;
            }

            if (statusEffects == null)
            {
                statusEffects = GetComponent<CombatantStatusEffects>();
            }

            if (statusEffects != null)
            {
                speed *= statusEffects.SpeedMultiplier;
            }

            if (gameplayProfile == null)
            {
                gameplayProfile = GetComponent<CharacterGameplayProfile>();
            }

            if (gameplayProfile != null)
            {
                speed *= gameplayProfile.ResolveMoveSpeedMultiplier(IsAiming, isCrouched);
            }

            return speed;
        }

        private bool ResolveSprintIntent(Vector2 moveInput)
        {
            bool sprintPressed = GameInput.SprintDown;
            bool sprintHeld = GameInput.SprintHeld;
            bool hasMoveInput = moveInput.sqrMagnitude > movementInputDeadZone * movementInputDeadZone;
            if (!hasMoveInput || isCrouched || IsAiming)
            {
                sprintToggleActive = false;
                return false;
            }

            if (sprintPressed)
            {
                sprintToggleActive = !sprintToggleActive;
            }

            return sprintHeld || sprintToggleActive;
        }

        private void UpdatePlanarVelocity(Vector3 targetVelocity, bool grounded, float deltaTime)
        {
            float safeDeltaTime = Mathf.Max(deltaTime, 0.0001f);
            Vector3 previousVelocity = planarVelocity;
            desiredPlanarVelocity = targetVelocity;

            float response = groundAcceleration;
            bool braking = targetVelocity.sqrMagnitude <= 0.0001f;
            bool reversing = !braking
                && planarVelocity.sqrMagnitude > 0.0001f
                && Vector3.Dot(planarVelocity.normalized, targetVelocity.normalized) < 0.1f;
            if (braking)
            {
                response = groundDeceleration;
            }
            else if (reversing)
            {
                response = reversalAcceleration;
            }

            if (bodyPhysics == null)
            {
                bodyPhysics = GetComponent<CharacterBodyPhysics>();
            }

            float inertia = bodyPhysics != null ? bodyPhysics.LocomotionInertiaMultiplier : 1f;
            response /= Mathf.Max(0.1f, inertia);
            if (!grounded)
            {
                response *= ResolveAirControlResponse(braking, reversing);
            }
            else
            {
                CurrentAirControlMultiplier = 1f;
                response *= ResolveLandingRecoveryResponse(braking, reversing);
            }

            planarVelocity = Vector3.MoveTowards(
                planarVelocity,
                targetVelocity,
                Mathf.Max(0f, response) * safeDeltaTime);
            planarAcceleration = (planarVelocity - previousVelocity) / safeDeltaTime;
        }

        private float ResolveAirControlResponse(bool braking, bool reversing)
        {
            float phaseMultiplier;
            if (Mathf.Abs(verticalVelocity) <= apexVelocityWindow)
            {
                phaseMultiplier = apexAirControlMultiplier;
                HasObservedApexAirControl = true;
            }
            else if (verticalVelocity > 0f)
            {
                phaseMultiplier = ascentAirControlMultiplier;
                HasObservedAscentAirControl = true;
            }
            else
            {
                phaseMultiplier = fallAirControlMultiplier;
                HasObservedFallAirControl = true;
            }

            if (reversing)
            {
                phaseMultiplier *= airReversalControlMultiplier;
            }
            else if (braking)
            {
                phaseMultiplier *= airBrakingControlMultiplier;
            }

            CurrentAirControlMultiplier = Mathf.Clamp01(airControlMultiplier * phaseMultiplier);
            return CurrentAirControlMultiplier;
        }

        private float ResolveLandingRecoveryResponse(bool braking, bool reversing)
        {
            if (!IsInLandingRecovery || LastLandingRecoverySeverity <= 0f)
            {
                return 1f;
            }

            float restrictedResponse = braking
                ? landingBrakingMultiplier
                : reversing
                    ? landingReversalMultiplier
                    : landingAccelerationMultiplier;
            float restrictionWeight = LastLandingRecoverySeverity * LandingRecoveryNormalized;
            return Mathf.Lerp(1f, restrictedResponse, restrictionWeight);
        }

        private void UpdateActualPlanarVelocity()
        {
            actualPlanarVelocity = controller != null && controller.enabled
                ? controller.velocity
                : planarVelocity;
            actualPlanarVelocity.y = 0f;
        }

        private bool RotateTowardCamera(bool movementCoupled)
        {
            if (cameraTransform == null)
            {
                return false;
            }

            Vector3 forward = cameraTransform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude <= 0.01f)
            {
                return false;
            }

            Quaternion targetRotation = Quaternion.LookRotation(forward.normalized);
            if (movementCoupled)
            {
                float targetYaw = targetRotation.eulerAngles.y;
                float angle = Mathf.SmoothDampAngle(
                    transform.eulerAngles.y,
                    targetYaw,
                    ref turnSmoothVelocity,
                    turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, angle, 0f);
            }
            else
            {
                float blend = 1f - Mathf.Exp(-aimTurnSpeed * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, blend);
            }

            return true;
        }

        private void ApplyCrouchShape()
        {
            float targetBlend = isCrouched ? 1f : 0f;
            crouchBlend = Mathf.MoveTowards(crouchBlend, targetBlend, crouchBlendSpeed * Time.deltaTime);

            float crouchHeight = standingHeight * crouchHeightMultiplier;
            controller.height = Mathf.Lerp(standingHeight, crouchHeight, crouchBlend);
            controller.center = Vector3.Lerp(standingCenter, new Vector3(standingCenter.x, crouchHeight * 0.5f, standingCenter.z), crouchBlend);

            if (bodyVisual != null)
            {
                Vector3 crouchedScale = new Vector3(bodyStandingScale.x * 1.08f, bodyStandingScale.y * 0.72f, bodyStandingScale.z * 1.08f);
                bodyVisual.localScale = Vector3.Lerp(bodyStandingScale, crouchedScale, crouchBlend);
                bodyVisual.localPosition = Vector3.Lerp(bodyStandingPosition, new Vector3(bodyStandingPosition.x, bodyStandingPosition.y * 0.72f, bodyStandingPosition.z), crouchBlend);
            }

            if (headVisual != null)
            {
                headVisual.localPosition = Vector3.Lerp(headStandingPosition, new Vector3(headStandingPosition.x, headStandingPosition.y * 0.76f, headStandingPosition.z), crouchBlend);
            }

            if (muzzle != null)
            {
                muzzle.localPosition = Vector3.Lerp(muzzleStandingPosition, new Vector3(muzzleStandingPosition.x, muzzleStandingPosition.y * 0.74f, muzzleStandingPosition.z), crouchBlend);
            }

            if (weaponVisual != null)
            {
                WeaponVisualController visualController = GetComponent<WeaponVisualController>();
                if (visualController == null)
                {
                    weaponVisual.localPosition = Vector3.Lerp(weaponStandingPosition, new Vector3(weaponStandingPosition.x, weaponStandingPosition.y * 0.76f, weaponStandingPosition.z), crouchBlend);
                }
            }
        }

        private bool CanStand()
        {
            Vector3 origin = transform.position + Vector3.up * (standingHeight * crouchHeightMultiplier);
            float distance = standingHeight * (1f - crouchHeightMultiplier) + 0.15f;
            RaycastHit[] hits = Physics.SphereCastAll(origin, controller.radius * 0.88f, Vector3.up, distance, ~0, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                return false;
            }

            return true;
        }
    }
}
