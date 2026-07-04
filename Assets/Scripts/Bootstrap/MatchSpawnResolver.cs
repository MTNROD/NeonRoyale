using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace NeonRoyale.Bootstrap
{
    public static class MatchSpawnResolver
    {
        private const float CharacterHeight = 2.2f;
        private const float CharacterRadius = 0.45f;
        private const float GroundedOffset = 0.05f;
        private const float RelaxedSeparationFactor = 0.7f;
        private const int RandomSpawnAttempts = 160;

        private static readonly List<Vector3> ReservedPositions = new List<Vector3>();
        private static readonly Collider[] ClearanceBuffer = new Collider[24];
        private static readonly Vector3[] NearbySearchDirections =
        {
            Vector3.forward,
            Vector3.back,
            Vector3.right,
            Vector3.left,
            new Vector3(1f, 0f, 1f).normalized,
            new Vector3(-1f, 0f, 1f).normalized,
            new Vector3(1f, 0f, -1f).normalized,
            new Vector3(-1f, 0f, -1f).normalized
        };
        private static ulong activeSceneHandle = ulong.MaxValue;

        public static Vector3 FindRandomSpawn(Vector3 center, float radius, Vector3 fallbackPosition, float minimumSeparation, float maximumSpawnHeight)
        {
            EnsureSceneReservationScope();

            if (TryFindRandomSpawn(center, radius, minimumSeparation, maximumSpawnHeight, out Vector3 resolvedPosition))
            {
                Reserve(resolvedPosition);
                return resolvedPosition;
            }

            float relaxedSeparation = Mathf.Max(6f, minimumSeparation * RelaxedSeparationFactor);
            if (relaxedSeparation < minimumSeparation
                && TryFindRandomSpawn(center, radius, relaxedSeparation, maximumSpawnHeight, out resolvedPosition))
            {
                Reserve(resolvedPosition);
                return resolvedPosition;
            }

            Vector3 fallback = ResolveNearestValidSpawn(fallbackPosition, maximumSpawnHeight, relaxedSeparation);
            Reserve(fallback);
            return fallback;
        }

        public static Vector3 ResolveNearestValidSpawn(Vector3 requestedPosition, float maximumSpawnHeight, float minimumSeparation = 0f)
        {
            EnsureSceneReservationScope();

            if (TryResolveSpawn(requestedPosition, minimumSeparation, maximumSpawnHeight, out Vector3 resolvedPosition))
            {
                return resolvedPosition;
            }

            for (int ring = 1; ring <= 10; ring++)
            {
                float distance = ring * 4f;
                for (int i = 0; i < NearbySearchDirections.Length; i++)
                {
                    Vector3 nearbyPosition = requestedPosition + NearbySearchDirections[i] * distance;
                    if (TryResolveSpawn(nearbyPosition, minimumSeparation, maximumSpawnHeight, out resolvedPosition))
                    {
                        return resolvedPosition;
                    }
                }
            }

            if (minimumSeparation > 0f)
            {
                return ResolveNearestValidSpawn(requestedPosition, maximumSpawnHeight, 0f);
            }

            if (TryResolveSpawn(Vector3.zero, 0f, maximumSpawnHeight, out resolvedPosition))
            {
                return resolvedPosition;
            }

            return new Vector3(requestedPosition.x, GroundedOffset, requestedPosition.z);
        }

        private static bool TryFindRandomSpawn(Vector3 center, float radius, float minimumSeparation, float maximumSpawnHeight, out Vector3 resolvedPosition)
        {
            float safeRadius = Mathf.Max(1f, radius);
            for (int attempt = 0; attempt < RandomSpawnAttempts; attempt++)
            {
                Vector2 circle = Random.insideUnitCircle * safeRadius;
                Vector3 requestedPosition = center + new Vector3(circle.x, 0f, circle.y);
                if (TryResolveSpawn(requestedPosition, minimumSeparation, maximumSpawnHeight, out resolvedPosition))
                {
                    return true;
                }
            }

            resolvedPosition = Vector3.zero;
            return false;
        }

        public static void Reserve(Vector3 position)
        {
            EnsureSceneReservationScope();
            ReservedPositions.Add(position);
        }

        public static Vector3 ResolveGroundedPosition(Vector3 requestedPosition)
        {
            Vector3 rayOrigin = requestedPosition + Vector3.up * 80f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.point + Vector3.up * GroundedOffset;
            }

            return new Vector3(requestedPosition.x, GroundedOffset, requestedPosition.z);
        }

        private static bool TryResolveSpawn(Vector3 requestedPosition, float minimumSeparation, float maximumSpawnHeight, out Vector3 resolvedPosition)
        {
            resolvedPosition = Vector3.zero;

            if (!NavMesh.SamplePosition(requestedPosition, out NavMeshHit hit, 8f, NavMesh.AllAreas))
            {
                return false;
            }

            Vector3 groundedPosition = ResolveGroundedPosition(hit.position);
            if (groundedPosition.y > maximumSpawnHeight)
            {
                return false;
            }

            if (!HasCharacterClearance(groundedPosition) || !HasReservationSeparation(groundedPosition, minimumSeparation))
            {
                return false;
            }

            resolvedPosition = groundedPosition;
            return true;
        }

        private static bool HasCharacterClearance(Vector3 position)
        {
            Vector3 lowerSphere = position + Vector3.up * (CharacterRadius + 0.08f);
            Vector3 upperSphere = position + Vector3.up * (CharacterHeight - CharacterRadius);
            float radius = CharacterRadius * 0.9f;
            int overlapCount = Physics.OverlapCapsuleNonAlloc(
                lowerSphere,
                upperSphere,
                radius,
                ClearanceBuffer,
                ~0,
                QueryTriggerInteraction.Ignore);

            return overlapCount == 0;
        }

        private static bool HasReservationSeparation(Vector3 position, float minimumSeparation)
        {
            float sqrMinimum = minimumSeparation * minimumSeparation;
            for (int i = 0; i < ReservedPositions.Count; i++)
            {
                Vector3 reserved = ReservedPositions[i];
                reserved.y = position.y;
                if ((reserved - position).sqrMagnitude < sqrMinimum)
                {
                    return false;
                }
            }

            return true;
        }

        private static void EnsureSceneReservationScope()
        {
            ulong sceneHandle = SceneManager.GetActiveScene().handle.GetRawData();
            if (sceneHandle == activeSceneHandle)
            {
                return;
            }

            ReservedPositions.Clear();
            activeSceneHandle = sceneHandle;
        }
    }
}
