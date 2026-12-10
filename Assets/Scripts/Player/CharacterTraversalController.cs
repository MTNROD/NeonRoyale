using System;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Player
{
    public enum CharacterTraversalKind
    {
        None = 0,
        StepOver = 1,
        Vault = 2,
        Mantle = 3
    }

    [DefaultExecutionOrder(-90)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterTraversalController : MonoBehaviour
    {
        private const int CastBufferSize = 24;
        private const int PathValidationSteps = 24;

        [Header("Detection")]
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField, Range(0.45f, 1.8f)] private float probeDistance = 1.05f;
        [SerializeField, Range(0.04f, 0.2f)] private float probeRadius = 0.09f;
        [SerializeField, Range(0.1f, 0.4f)] private float minimumObstacleHeight = 0.18f;
        [SerializeField, Range(0.25f, 0.75f)] private float maximumStepOverHeight = 0.48f;
        [SerializeField, Range(0.55f, 1.2f)] private float maximumVaultHeight = 0.96f;
        [SerializeField, Range(0.9f, 1.7f)] private float maximumMantleHeight = 1.42f;
        [SerializeField, Range(0.45f, 1.8f)] private float maximumObstacleDepth = 1.28f;
        [SerializeField, Range(0.2f, 1.2f)] private float maximumLandingDrop = 0.8f;
        [SerializeField, Range(0.02f, 0.16f)] private float traversalClearance = 0.065f;
        [SerializeField, Range(0.05f, 0.35f)] private float landingForwardClearance = 0.18f;
        [SerializeField, Range(0f, 0.04f)] private float landingHeightOffset = 0.012f;

        [Header("Intent")]
        [SerializeField, Range(0.1f, 3f)] private float minimumAutomaticStepSpeed = 0.75f;
        [SerializeField, Range(2f, 9f)] private float automaticVaultSpeed = 5.25f;
        [SerializeField, Range(0.05f, 0.5f)] private float retryCooldown = 0.16f;

        [Header("Timing")]
        [SerializeField, Range(0.3f, 0.8f)] private float stepOverDuration = 0.52f;
        [SerializeField, Range(0.45f, 1f)] private float vaultDuration = 0.74f;
        [SerializeField, Range(0.65f, 1.25f)] private float mantleDuration = 0.96f;
        [SerializeField, Range(180f, 1080f)] private float rotationSpeedDegrees = 720f;
        [SerializeField, Range(0.04f, 0.35f)] private float maximumTrackingError = 0.16f;

        private readonly RaycastHit[] castHits = new RaycastHit[CastBufferSize];
        private readonly Collider[] overlapHits = new Collider[CastBufferSize];
        private CharacterController controller;
        private NavMeshAgent agent;
        private TraversalPlan activePlan;
        private float traversalElapsed;
        private float nextProbeTime;
        private bool restoreAgentAfterTraversal;
        private bool agentWasStopped;
        private Vector3 previousPosition;
        private Vector3 traversalVelocity;

        public bool IsTraversing => ActiveKind != CharacterTraversalKind.None;
        public CharacterTraversalKind ActiveKind { get; private set; }
        public float NormalizedTime => IsTraversing && activePlan.Duration > 0.0001f
            ? Mathf.Clamp01(traversalElapsed / activePlan.Duration)
            : 0f;
        public Vector3 TraversalVelocity => traversalVelocity;
        public Vector3 TraversalDirection => activePlan.Direction;
        public Vector3 StartPosition => activePlan.Start;
        public Vector3 EndPosition => activePlan.End;
        public Vector3 ObstacleFrontPoint => activePlan.FrontPoint;
        public Vector3 ObstacleTopPoint => activePlan.TopPoint;
        public Vector3 LandingSurfacePoint => activePlan.LandingSurface;
        public float LastObstacleHeight { get; private set; }
        public float LastObstacleDepth { get; private set; }
        public string LastFailureReason { get; private set; } = string.Empty;
        public string LastBlockingColliderName { get; private set; } = string.Empty;
        public int StepOverCount { get; private set; }
        public int VaultCount { get; private set; }
        public int MantleCount { get; private set; }

        public float MaximumStepOverHeight => maximumStepOverHeight;
        public float MaximumVaultHeight => maximumVaultHeight;
        public float MaximumMantleHeight => maximumMantleHeight;
        public float StepOverDuration => stepOverDuration;
        public float VaultDuration => vaultDuration;
        public float MantleDuration => mantleDuration;

        public event Action<CharacterTraversalKind> TraversalStarted;
        public event Action<CharacterTraversalKind> TraversalCompleted;

        private struct TraversalPlan
        {
            public CharacterTraversalKind Kind;
            public Vector3 Direction;
            public Vector3 FrontPoint;
            public Vector3 TopPoint;
            public Vector3 LandingSurface;
            public Vector3 Start;
            public Vector3 Lift;
            public Vector3 Cross;
            public Vector3 End;
            public float Duration;
            public float ObstacleHeight;
            public float ObstacleDepth;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            agent = GetComponent<NavMeshAgent>();
        }

        private void Update()
        {
            if (!IsTraversing)
            {
                traversalVelocity = Vector3.zero;
                return;
            }

            AdvanceTraversal(Mathf.Max(0f, Time.deltaTime));
        }

        private void OnDisable()
        {
            if (IsTraversing)
            {
                FinishTraversal(false, "Traversal component was disabled.");
            }
        }

        public bool TryStart(
            Vector3 desiredDirection,
            float approachSpeed,
            bool traversalRequested,
            bool allowAutomaticTraversal = true)
        {
            if (IsTraversing)
            {
                LastFailureReason = "A traversal is already active.";
                return false;
            }

            if (Time.time < nextProbeTime)
            {
                LastFailureReason = "Traversal probe is cooling down.";
                return false;
            }

            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }

            bool grounded = controller != null
                && controller.enabled
                && (controller.isGrounded
                    || (agent != null
                        && agent.enabled
                        && agent.isOnNavMesh
                        && Mathf.Abs(agent.nextPosition.y - transform.position.y) <= 0.18f));
            if (!grounded)
            {
                LastFailureReason = "The character must be grounded with an enabled CharacterController.";
                return false;
            }

            desiredDirection.y = 0f;
            if (desiredDirection.sqrMagnitude < 0.01f)
            {
                LastFailureReason = "Traversal needs a planar approach direction.";
                return false;
            }

            desiredDirection.Normalize();
            if (!TryBuildPlan(desiredDirection, out TraversalPlan plan))
            {
                nextProbeTime = Time.time + retryCooldown * 0.35f;
                return false;
            }

            bool hasIntent = traversalRequested;
            if (plan.Kind == CharacterTraversalKind.StepOver)
            {
                hasIntent |= allowAutomaticTraversal && approachSpeed >= minimumAutomaticStepSpeed;
            }
            else if (plan.Kind == CharacterTraversalKind.Vault)
            {
                hasIntent |= allowAutomaticTraversal && approachSpeed >= automaticVaultSpeed;
            }

            if (!hasIntent)
            {
                LastFailureReason = plan.Kind == CharacterTraversalKind.Mantle
                    ? "Mantle requires an explicit traversal request."
                    : "Approach speed is below the automatic traversal threshold.";
                return false;
            }

            if (!ValidatePlan(plan))
            {
                nextProbeTime = Time.time + retryCooldown;
                return false;
            }

            BeginTraversal(plan);
            return true;
        }

        public void CancelTraversal()
        {
            if (IsTraversing)
            {
                FinishTraversal(false, "Traversal was cancelled.");
            }
        }

        private bool TryBuildPlan(Vector3 direction, out TraversalPlan plan)
        {
            plan = default;
            GetWorldCapsule(transform.position, out _, out _, out float capsuleRadius, out float footY);
            Vector3 castOrigin = new Vector3(transform.position.x, footY, transform.position.z)
                + Vector3.up * Mathf.Max(minimumObstacleHeight * 0.75f, capsuleRadius * 0.52f)
                + direction * (capsuleRadius + probeRadius + 0.025f);

            if (!TrySphereCastNearest(castOrigin, probeRadius, direction, probeDistance, out RaycastHit frontHit))
            {
                LastFailureReason = "No traversable obstacle was found ahead.";
                return false;
            }

            Vector3 topProbe = frontHit.point + direction * Mathf.Max(0.1f, capsuleRadius * 0.32f);
            topProbe.y = footY + maximumMantleHeight + 0.45f;
            if (!TryFindSurfaceBelow(topProbe, maximumMantleHeight + 0.75f, out RaycastHit topHit))
            {
                LastFailureReason = "The obstacle has no usable top surface.";
                return false;
            }

            float obstacleHeight = topHit.point.y - footY;
            if (obstacleHeight < minimumObstacleHeight || obstacleHeight > maximumMantleHeight)
            {
                LastFailureReason = $"Obstacle height {obstacleHeight:0.00}m is outside traversal limits.";
                return false;
            }

            CharacterTraversalKind kind = obstacleHeight <= maximumStepOverHeight
                ? CharacterTraversalKind.StepOver
                : obstacleHeight <= maximumVaultHeight
                    ? CharacterTraversalKind.Vault
                    : CharacterTraversalKind.Mantle;

            Vector3 destinationSurface;
            float obstacleDepth;
            if (kind == CharacterTraversalKind.Mantle)
            {
                if (!TryFindMantleDestination(frontHit.point, topHit.point.y, direction, capsuleRadius, out destinationSurface, out obstacleDepth))
                {
                    return false;
                }
            }
            else if (!TryFindLandingBeyondObstacle(
                         frontHit.point,
                         topHit.point.y,
                         footY,
                         direction,
                         capsuleRadius,
                         out destinationSurface,
                         out obstacleDepth))
            {
                return false;
            }

            float rootToFoot = transform.position.y - footY;
            Vector3 start = transform.position;
            Vector3 end = new Vector3(
                destinationSurface.x,
                destinationSurface.y + rootToFoot + landingHeightOffset,
                destinationSurface.z);
            float planarDistance = Vector3.ProjectOnPlane(end - start, Vector3.up).magnitude;
            float apexRootY = topHit.point.y + rootToFoot + traversalClearance;
            if (kind == CharacterTraversalKind.Vault)
            {
                apexRootY += 0.09f;
            }
            else if (kind == CharacterTraversalKind.Mantle)
            {
                apexRootY += 0.035f;
            }

            float liftAdvance = kind == CharacterTraversalKind.Mantle
                ? Mathf.Min(0.055f, planarDistance * 0.08f)
                : Mathf.Min(0.1f, planarDistance * 0.12f);
            float crossRetreat = kind == CharacterTraversalKind.Mantle
                ? Mathf.Min(0.12f, planarDistance * 0.12f)
                : Mathf.Min(0.18f, planarDistance * 0.16f);

            plan = new TraversalPlan
            {
                Kind = kind,
                Direction = direction,
                FrontPoint = frontHit.point,
                TopPoint = topHit.point,
                LandingSurface = destinationSurface,
                Start = start,
                Lift = new Vector3(
                    start.x + direction.x * liftAdvance,
                    Mathf.Max(start.y, apexRootY),
                    start.z + direction.z * liftAdvance),
                Cross = new Vector3(
                    end.x - direction.x * crossRetreat,
                    Mathf.Max(end.y, apexRootY),
                    end.z - direction.z * crossRetreat),
                End = end,
                Duration = ResolveDuration(kind),
                ObstacleHeight = obstacleHeight,
                ObstacleDepth = obstacleDepth
            };
            return true;
        }

        private bool TryFindLandingBeyondObstacle(
            Vector3 frontPoint,
            float topY,
            float startingFootY,
            Vector3 direction,
            float capsuleRadius,
            out Vector3 destination,
            out float obstacleDepth)
        {
            destination = default;
            obstacleDepth = 0f;
            float sampleStep = Mathf.Clamp(capsuleRadius * 0.42f, 0.12f, 0.22f);
            float farEdgeDistance = -1f;

            for (float distance = sampleStep; distance <= maximumObstacleDepth + sampleStep * 0.5f; distance += sampleStep)
            {
                Vector3 sampleOrigin = frontPoint + direction * distance;
                sampleOrigin.y = topY + 0.42f;
                bool hasSurface = TryFindSurfaceBelow(sampleOrigin, maximumMantleHeight + maximumLandingDrop + 1f, out RaycastHit surfaceHit);
                bool stillOnObstacle = hasSurface && Mathf.Abs(surfaceHit.point.y - topY) <= 0.16f;
                if (!stillOnObstacle)
                {
                    farEdgeDistance = distance;
                    break;
                }
            }

            if (farEdgeDistance < 0f)
            {
                LastFailureReason = "The obstacle is too deep to vault safely.";
                return false;
            }

            obstacleDepth = farEdgeDistance;
            Vector3 landingOrigin = frontPoint
                + direction * (farEdgeDistance + capsuleRadius + landingForwardClearance);
            landingOrigin.y = Mathf.Max(topY, startingFootY) + maximumMantleHeight + 0.45f;
            if (!TryFindSurfaceBelow(landingOrigin, maximumMantleHeight * 2f + maximumLandingDrop + 1f, out RaycastHit landingHit))
            {
                LastFailureReason = "No landing surface was found beyond the obstacle.";
                return false;
            }

            float landingDifference = landingHit.point.y - startingFootY;
            if (landingDifference < -maximumLandingDrop || landingDifference > maximumStepOverHeight)
            {
                LastFailureReason = $"Landing height delta {landingDifference:0.00}m is unsafe.";
                return false;
            }

            destination = landingHit.point;
            return true;
        }

        private bool TryFindMantleDestination(
            Vector3 frontPoint,
            float topY,
            Vector3 direction,
            float capsuleRadius,
            out Vector3 destination,
            out float obstacleDepth)
        {
            destination = default;
            obstacleDepth = 0f;
            float requiredDepth = capsuleRadius + landingForwardClearance + 0.08f;
            float sampleStep = Mathf.Clamp(capsuleRadius * 0.4f, 0.12f, 0.2f);
            RaycastHit latestTopHit = default;
            bool foundRequiredDepth = false;

            for (float distance = sampleStep; distance <= maximumObstacleDepth; distance += sampleStep)
            {
                Vector3 sampleOrigin = frontPoint + direction * distance;
                sampleOrigin.y = topY + 0.42f;
                if (!TryFindSurfaceBelow(sampleOrigin, maximumMantleHeight + 0.8f, out RaycastHit surfaceHit)
                    || Mathf.Abs(surfaceHit.point.y - topY) > 0.14f)
                {
                    break;
                }

                latestTopHit = surfaceHit;
                obstacleDepth = distance;
                if (distance >= requiredDepth)
                {
                    foundRequiredDepth = true;
                    break;
                }
            }

            if (!foundRequiredDepth)
            {
                LastFailureReason = "The ledge is not deep enough for a stable mantle landing.";
                return false;
            }

            destination = latestTopHit.point;
            return true;
        }

        private bool ValidatePlan(TraversalPlan plan)
        {
            LastBlockingColliderName = string.Empty;
            for (int i = 1; i <= PathValidationSteps; i++)
            {
                float normalized = i / (float)PathValidationSteps;
                Vector3 sample = EvaluatePlan(plan, normalized);
                if (!IsCapsuleClear(sample))
                {
                    LastFailureReason =
                        $"Traversal path is blocked by '{LastBlockingColliderName}' at " +
                        $"{normalized * 100f:0}% progress ({sample.x:0.00}, {sample.y:0.00}, {sample.z:0.00}).";
                    return false;
                }
            }

            return true;
        }

        private void BeginTraversal(TraversalPlan plan)
        {
            activePlan = plan;
            ActiveKind = plan.Kind;
            traversalElapsed = 0f;
            previousPosition = transform.position;
            traversalVelocity = Vector3.zero;
            LastObstacleHeight = plan.ObstacleHeight;
            LastObstacleDepth = plan.ObstacleDepth;
            LastFailureReason = string.Empty;
            transform.rotation = Quaternion.LookRotation(plan.Direction, Vector3.up);

            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }

            restoreAgentAfterTraversal = agent != null && agent.enabled;
            if (restoreAgentAfterTraversal)
            {
                agentWasStopped = agent.isStopped;
                if (agent.isOnNavMesh)
                {
                    agent.ResetPath();
                }

                agent.enabled = false;
            }

            switch (ActiveKind)
            {
                case CharacterTraversalKind.StepOver:
                    StepOverCount++;
                    break;
                case CharacterTraversalKind.Vault:
                    VaultCount++;
                    break;
                case CharacterTraversalKind.Mantle:
                    MantleCount++;
                    break;
            }

            TraversalStarted?.Invoke(ActiveKind);
        }

        private void AdvanceTraversal(float deltaTime)
        {
            if (controller == null || !controller.enabled)
            {
                FinishTraversal(false, "CharacterController became unavailable during traversal.");
                return;
            }

            traversalElapsed = Mathf.Min(activePlan.Duration, traversalElapsed + deltaTime);
            float normalized = activePlan.Duration > 0.0001f
                ? traversalElapsed / activePlan.Duration
                : 1f;
            Vector3 targetPosition = EvaluatePlan(activePlan, normalized);
            Vector3 delta = targetPosition - transform.position;
            CollisionFlags flags = controller.Move(delta);
            float safeDeltaTime = Mathf.Max(0.0001f, deltaTime);
            traversalVelocity = (transform.position - previousPosition) / safeDeltaTime;
            previousPosition = transform.position;

            Quaternion targetRotation = Quaternion.LookRotation(activePlan.Direction, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeedDegrees * deltaTime);

            float trackingError = Vector3.Distance(transform.position, targetPosition);
            bool blockedSideways = (flags & CollisionFlags.Sides) != 0 && delta.sqrMagnitude > 0.0001f;
            if (trackingError > maximumTrackingError || blockedSideways)
            {
                FinishTraversal(false, $"Traversal was interrupted by collision (error {trackingError:0.000}m).", true);
                return;
            }

            if (normalized >= 1f - 0.0001f)
            {
                FinishTraversal(true, string.Empty);
            }
        }

        private void FinishTraversal(bool completed, string reason, bool deferProbe = false)
        {
            CharacterTraversalKind finishedKind = ActiveKind;
            ActiveKind = CharacterTraversalKind.None;
            traversalElapsed = 0f;
            traversalVelocity = Vector3.zero;
            nextProbeTime = Time.time + (deferProbe ? retryCooldown * 2f : retryCooldown);
            LastFailureReason = reason;
            RestoreAgent();

            if (completed)
            {
                TraversalCompleted?.Invoke(finishedKind);
            }
        }

        private void RestoreAgent()
        {
            if (!restoreAgentAfterTraversal || agent == null)
            {
                restoreAgentAfterTraversal = false;
                return;
            }

            restoreAgentAfterTraversal = false;
            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, 2.25f, NavMesh.AllAreas))
            {
                return;
            }

            agent.enabled = true;
            agent.Warp(navHit.position);
            agent.isStopped = agentWasStopped;
            agent.ResetPath();
        }

        private Vector3 EvaluatePlan(TraversalPlan plan, float normalized)
        {
            normalized = Mathf.Clamp01(normalized);
            float liftEnd = plan.Kind == CharacterTraversalKind.Mantle ? 0.43f : 0.31f;
            float crossEnd = plan.Kind == CharacterTraversalKind.Mantle ? 0.78f : 0.69f;
            if (normalized <= liftEnd)
            {
                float phase = Smooth01(normalized / liftEnd);
                return Vector3.LerpUnclamped(plan.Start, plan.Lift, phase);
            }

            if (normalized <= crossEnd)
            {
                float phase = Smooth01((normalized - liftEnd) / Mathf.Max(0.0001f, crossEnd - liftEnd));
                return Vector3.LerpUnclamped(plan.Lift, plan.Cross, phase);
            }

            float landingPhase = Smooth01((normalized - crossEnd) / Mathf.Max(0.0001f, 1f - crossEnd));
            return Vector3.LerpUnclamped(plan.Cross, plan.End, landingPhase);
        }

        private bool TrySphereCastNearest(
            Vector3 origin,
            float radius,
            Vector3 direction,
            float distance,
            out RaycastHit nearest)
        {
            nearest = default;
            int count = Physics.SphereCastNonAlloc(
                origin,
                radius,
                direction,
                castHits,
                distance,
                obstacleMask,
                QueryTriggerInteraction.Ignore);
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = castHits[i];
                if (!IsBlockingCollider(candidate.collider) || candidate.distance >= nearestDistance)
                {
                    continue;
                }

                nearest = candidate;
                nearestDistance = candidate.distance;
            }

            return nearest.collider != null;
        }

        private bool TryFindSurfaceBelow(Vector3 origin, float distance, out RaycastHit surface)
        {
            surface = default;
            int count = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                castHits,
                distance,
                obstacleMask,
                QueryTriggerInteraction.Ignore);
            float highestY = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = castHits[i];
                if (!IsBlockingCollider(candidate.collider)
                    || candidate.normal.y < 0.55f
                    || candidate.point.y <= highestY)
                {
                    continue;
                }

                highestY = candidate.point.y;
                surface = candidate;
            }

            return surface.collider != null;
        }

        private bool IsCapsuleClear(Vector3 rootPosition)
        {
            GetWorldCapsule(rootPosition, out Vector3 bottom, out Vector3 top, out float radius, out _);
            float reducedRadius = Mathf.Max(0.04f, radius - Mathf.Max(controller.skinWidth, 0.025f));
            Vector3 inset = Vector3.up * Mathf.Max(0.025f, controller.skinWidth);
            bottom += inset;
            top -= inset;
            if (top.y < bottom.y)
            {
                top = bottom;
            }

            int count = Physics.OverlapCapsuleNonAlloc(
                bottom,
                top,
                reducedRadius,
                overlapHits,
                obstacleMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (IsBlockingCollider(overlapHits[i]))
                {
                    LastBlockingColliderName = overlapHits[i].name;
                    return false;
                }
            }

            return true;
        }

        private void GetWorldCapsule(
            Vector3 rootPosition,
            out Vector3 bottom,
            out Vector3 top,
            out float radius,
            out float footY)
        {
            Vector3 lossyScale = transform.lossyScale;
            float horizontalScale = Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.z));
            float verticalScale = Mathf.Abs(lossyScale.y);
            radius = Mathf.Max(0.01f, controller.radius * horizontalScale);
            float height = Mathf.Max(radius * 2f, controller.height * verticalScale);
            Vector3 worldCenter = rootPosition + transform.rotation * Vector3.Scale(controller.center, lossyScale);
            footY = worldCenter.y - height * 0.5f;
            float segmentHalf = Mathf.Max(0f, height * 0.5f - radius);
            bottom = worldCenter - Vector3.up * segmentHalf;
            top = worldCenter + Vector3.up * segmentHalf;
        }

        private bool IsBlockingCollider(Collider candidate)
        {
            if (candidate == null || candidate.isTrigger || !candidate.enabled)
            {
                return false;
            }

            Transform candidateTransform = candidate.transform;
            return candidateTransform != transform
                && !candidateTransform.IsChildOf(transform)
                && !transform.IsChildOf(candidateTransform);
        }

        private float ResolveDuration(CharacterTraversalKind kind)
        {
            switch (kind)
            {
                case CharacterTraversalKind.StepOver:
                    return stepOverDuration;
                case CharacterTraversalKind.Vault:
                    return vaultDuration;
                case CharacterTraversalKind.Mantle:
                    return mantleDuration;
                default:
                    return stepOverDuration;
            }
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
