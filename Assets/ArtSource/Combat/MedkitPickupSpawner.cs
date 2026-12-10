using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Combat
{
    [DisallowMultipleComponent]
    public sealed class MedkitPickupSpawner : MonoBehaviour
    {
        private const string CommonResourcePath = "Items/World/Medkit/Pickups/NR_Pickup_Medkit_Common";
        private const string RareResourcePath = "Items/World/Medkit/Pickups/NR_Pickup_Medkit_Rare";
        private const string EpicResourcePath = "Items/World/Medkit/Pickups/NR_Pickup_Medkit_Epic";
        private const string LegendaryResourcePath = "Items/World/Medkit/Pickups/NR_Pickup_Medkit_Legendary";

        [Header("Prefabs")]
        [SerializeField] private GameObject commonPrefab;
        [SerializeField] private GameObject rarePrefab;
        [SerializeField] private GameObject epicPrefab;
        [SerializeField] private GameObject legendaryPrefab;

        [Header("Spawn")]
        [SerializeField] private bool spawnOnStart = true;
        [SerializeField] private int spawnCount = 12;
        [SerializeField] private Vector3 spawnCenter = Vector3.zero;
        [SerializeField] private float spawnRadius = 58f;
        [SerializeField] private float minimumSeparation = 11f;
        [SerializeField] private float maximumGroundHeight = 1.25f;
        [SerializeField] private float navMeshSampleDistance = 8f;
        [SerializeField] private int maxAttemptsPerPickup = 120;
        [SerializeField] private bool useDeterministicSeed;
        [SerializeField] private int deterministicSeed = 7319;

        [Header("Safety")]
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private Vector3 clearanceHalfExtents = new Vector3(0.58f, 0.42f, 0.48f);
        [SerializeField] private float clearanceGroundLift = 0.1f;
        [SerializeField] private float overheadClearance = 1.55f;
        [SerializeField] private float overheadRadius = 0.34f;
        [SerializeField] private float groundOffset = 0.04f;

        [Header("Rarity Weights")]
        [SerializeField] private float commonWeight = 0.55f;
        [SerializeField] private float rareWeight = 0.28f;
        [SerializeField] private float epicWeight = 0.13f;
        [SerializeField] private float legendaryWeight = 0.04f;

        private readonly List<GameObject> spawnedPickups = new List<GameObject>();
        private readonly List<Vector3> lastSpawnPositions = new List<Vector3>();
        private readonly Collider[] overlapBuffer = new Collider[48];

        public int SpawnedCount => spawnedPickups.Count;

        private void Start()
        {
            if (spawnOnStart)
            {
                SpawnPickups();
            }
        }

        public void SpawnPickups()
        {
            EnsurePrefabsLoaded();
            ClearSpawnedPickups();

            Random.State previousState = Random.state;
            if (useDeterministicSeed)
            {
                Random.InitState(deterministicSeed);
            }

            List<Vector3> positions = new List<Vector3>();
            GenerateSpawnPositions(positions);

            for (int i = 0; i < positions.Count; i++)
            {
                GameObject prefab = PickPrefab();
                if (prefab == null)
                {
                    continue;
                }

                Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                GameObject pickup = Instantiate(prefab, positions[i], rotation, transform);
                pickup.name = prefab.name + "_Spawned_" + (i + 1).ToString("00");
                spawnedPickups.Add(pickup);
            }

            if (useDeterministicSeed)
            {
                Random.state = previousState;
            }
        }

        public int GenerateSpawnPositions(List<Vector3> positions)
        {
            if (positions == null)
            {
                return 0;
            }

            positions.Clear();
            lastSpawnPositions.Clear();

            int targetCount = Mathf.Max(0, spawnCount);
            for (int i = 0; i < targetCount; i++)
            {
                if (TryFindSpawnPosition(positions, out Vector3 position))
                {
                    positions.Add(position);
                    lastSpawnPositions.Add(position);
                }
            }

            return positions.Count;
        }

        private bool TryFindSpawnPosition(List<Vector3> acceptedPositions, out Vector3 position)
        {
            float radius = Mathf.Max(1f, spawnRadius);
            int attempts = Mathf.Max(1, maxAttemptsPerPickup);

            for (int attempt = 0; attempt < attempts; attempt++)
            {
                Vector2 sample = Random.insideUnitCircle * radius;
                Vector3 requestedPosition = spawnCenter + new Vector3(sample.x, 0f, sample.y);
                if (!TryResolveSpawnPosition(requestedPosition, out position))
                {
                    continue;
                }

                if (!HasMinimumSeparation(position, acceptedPositions))
                {
                    continue;
                }

                return true;
            }

            position = Vector3.zero;
            return false;
        }

        private bool TryResolveSpawnPosition(Vector3 requestedPosition, out Vector3 position)
        {
            position = Vector3.zero;

            if (!NavMesh.SamplePosition(requestedPosition, out NavMeshHit navHit, navMeshSampleDistance, NavMesh.AllAreas))
            {
                return false;
            }

            Vector3 rayOrigin = navHit.position + Vector3.up * 80f;
            if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit groundHit, 180f, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            if (groundHit.point.y > maximumGroundHeight)
            {
                return false;
            }

            Vector2 navXZ = new Vector2(navHit.position.x, navHit.position.z);
            Vector2 groundXZ = new Vector2(groundHit.point.x, groundHit.point.z);
            if ((navXZ - groundXZ).sqrMagnitude > 1.5f * 1.5f)
            {
                return false;
            }

            Vector3 candidate = groundHit.point + Vector3.up * groundOffset;
            if (!HasClearVolume(candidate) || !HasOpenTop(candidate))
            {
                return false;
            }

            position = candidate;
            return true;
        }

        private bool HasClearVolume(Vector3 position)
        {
            Vector3 center = position + Vector3.up * (clearanceHalfExtents.y + clearanceGroundLift);
            int overlapCount = Physics.OverlapBoxNonAlloc(
                center,
                clearanceHalfExtents,
                overlapBuffer,
                Quaternion.identity,
                obstacleMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < overlapCount; i++)
            {
                Collider blocked = overlapBuffer[i];
                if (blocked == null)
                {
                    continue;
                }

                if (blocked.GetComponentInParent<UtilityPickup>() != null)
                {
                    return false;
                }

                return false;
            }

            return true;
        }

        private bool HasOpenTop(Vector3 position)
        {
            if (overheadClearance <= 0f)
            {
                return true;
            }

            Vector3 origin = position + Vector3.up * (clearanceGroundLift + 0.2f);
            return !Physics.SphereCast(
                origin,
                overheadRadius,
                Vector3.up,
                out RaycastHit _,
                overheadClearance,
                obstacleMask,
                QueryTriggerInteraction.Ignore);
        }

        private bool HasMinimumSeparation(Vector3 position, List<Vector3> acceptedPositions)
        {
            if (minimumSeparation <= 0f || acceptedPositions == null)
            {
                return true;
            }

            float minimumSqr = minimumSeparation * minimumSeparation;
            for (int i = 0; i < acceptedPositions.Count; i++)
            {
                Vector3 accepted = acceptedPositions[i];
                accepted.y = position.y;
                if ((accepted - position).sqrMagnitude < minimumSqr)
                {
                    return false;
                }
            }

            return true;
        }

        private GameObject PickPrefab()
        {
            float totalWeight = Mathf.Max(0f, commonWeight)
                + Mathf.Max(0f, rareWeight)
                + Mathf.Max(0f, epicWeight)
                + Mathf.Max(0f, legendaryWeight);

            if (totalWeight <= 0.001f)
            {
                return FirstAvailablePrefab();
            }

            float roll = Random.value * totalWeight;
            roll -= Mathf.Max(0f, commonWeight);
            if (roll <= 0f)
            {
                return commonPrefab != null ? commonPrefab : FirstAvailablePrefab();
            }

            roll -= Mathf.Max(0f, rareWeight);
            if (roll <= 0f)
            {
                return rarePrefab != null ? rarePrefab : FirstAvailablePrefab();
            }

            roll -= Mathf.Max(0f, epicWeight);
            if (roll <= 0f)
            {
                return epicPrefab != null ? epicPrefab : FirstAvailablePrefab();
            }

            return legendaryPrefab != null ? legendaryPrefab : FirstAvailablePrefab();
        }

        private GameObject FirstAvailablePrefab()
        {
            if (commonPrefab != null)
            {
                return commonPrefab;
            }

            if (rarePrefab != null)
            {
                return rarePrefab;
            }

            if (epicPrefab != null)
            {
                return epicPrefab;
            }

            return legendaryPrefab;
        }

        private void EnsurePrefabsLoaded()
        {
            if (commonPrefab == null)
            {
                commonPrefab = Resources.Load<GameObject>(CommonResourcePath);
            }

            if (rarePrefab == null)
            {
                rarePrefab = Resources.Load<GameObject>(RareResourcePath);
            }

            if (epicPrefab == null)
            {
                epicPrefab = Resources.Load<GameObject>(EpicResourcePath);
            }

            if (legendaryPrefab == null)
            {
                legendaryPrefab = Resources.Load<GameObject>(LegendaryResourcePath);
            }
        }

        private void ClearSpawnedPickups()
        {
            for (int i = spawnedPickups.Count - 1; i >= 0; i--)
            {
                GameObject pickup = spawnedPickups[i];
                if (pickup == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(pickup);
                }
                else
                {
                    DestroyImmediate(pickup);
                }
            }

            spawnedPickups.Clear();
            lastSpawnPositions.Clear();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 0.9f, 1f, 0.18f);
            Gizmos.DrawWireSphere(spawnCenter, spawnRadius);

            Gizmos.color = new Color(0.35f, 1f, 0.15f, 0.7f);
            for (int i = 0; i < lastSpawnPositions.Count; i++)
            {
                Vector3 position = lastSpawnPositions[i];
                Gizmos.DrawWireCube(
                    position + Vector3.up * (clearanceHalfExtents.y + clearanceGroundLift),
                    clearanceHalfExtents * 2f);
            }
        }
    }
}
