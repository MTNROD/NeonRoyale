using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Combat
{
    [DisallowMultipleComponent]
    public sealed class WeaponPickupSpawner : MonoBehaviour
    {
        private const string CommonResourcePath = "Items/World/Blaster/Pickups/NR_Pickup_NeonBlaster_Common";
        private const string RareResourcePath = "Items/World/Blaster/Pickups/NR_Pickup_NeonBlaster_Rare";
        private const string EpicResourcePath = "Items/World/Blaster/Pickups/NR_Pickup_NeonBlaster_Epic";
        private const string LegendaryResourcePath = "Items/World/Blaster/Pickups/NR_Pickup_NeonBlaster_Legendary";

        [Header("Prefabs")]
        [SerializeField] private GameObject commonPrefab;
        [SerializeField] private GameObject rarePrefab;
        [SerializeField] private GameObject epicPrefab;
        [SerializeField] private GameObject legendaryPrefab;
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private GameObject muzzleFlashPrefab;

        [Header("Spawn")]
        [SerializeField] private bool spawnOnStart = true;
        [SerializeField] private int spawnCount = 30;
        [SerializeField] private Vector3 spawnCenter = Vector3.zero;
        [SerializeField] private float spawnRadius = 62f;
        [SerializeField] private float minimumSeparation = 8.5f;
        [SerializeField] private float maximumGroundHeight = 1.35f;
        [SerializeField] private float navMeshSampleDistance = 8f;
        [SerializeField] private int maxAttemptsPerPickup = 180;
        [SerializeField] private bool useDeterministicSeed;
        [SerializeField] private int deterministicSeed = 9317;

        [Header("Safety")]
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private Vector3 clearanceHalfExtents = new Vector3(0.72f, 0.46f, 0.72f);
        [SerializeField] private float clearanceGroundLift = 0.08f;
        [SerializeField] private float overheadClearance = 1.55f;
        [SerializeField] private float overheadRadius = 0.36f;
        [SerializeField] private float groundOffset = 0.12f;

        [Header("Rarity Weights")]
        [SerializeField] private float commonWeight = 0.5f;
        [SerializeField] private float rareWeight = 0.25f;
        [SerializeField] private float epicWeight = 0.17f;
        [SerializeField] private float legendaryWeight = 0.08f;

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

        public void Configure(Projectile projectile, GameObject flashPrefab)
        {
            projectilePrefab = projectile;
            muzzleFlashPrefab = flashPrefab;
        }

        public static WeaponPickup SpawnDroppedWeapon(
            GameObject formerOwner,
            Projectile projectile,
            GameObject flashPrefab,
            LootRarity rarity,
            int magazineAmmo)
        {
            string resourcePath = GetResourcePath(rarity);
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogWarning($"Could not load dropped Neon Blaster prefab at Resources/{resourcePath}.");
                return null;
            }

            Vector3 spawnPosition = formerOwner != null
                ? formerOwner.transform.position + Vector3.up * 0.12f
                : Vector3.up * 0.12f;
            GameObject pickupObject = Instantiate(prefab, spawnPosition, Quaternion.identity);
            pickupObject.name = $"Dropped Neon Blaster {rarity}";
            WeaponPickup pickup = pickupObject.GetComponent<WeaponPickup>();
            if (pickup == null)
            {
                Destroy(pickupObject);
                return null;
            }

            pickup.Configure(projectile, flashPrefab, rarity, magazineAmmo);
            pickup.PresentDroppedWeapon(formerOwner);
            return pickup;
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
                LootRarity rarity = PickRarity();
                GameObject prefab = GetPrefab(rarity);
                if (prefab == null)
                {
                    continue;
                }

                Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                GameObject pickupObject = Instantiate(prefab, positions[i], rotation, transform);
                pickupObject.name = prefab.name + "_Spawned_" + (i + 1).ToString("00");
                WeaponPickup pickup = pickupObject.GetComponent<WeaponPickup>();
                if (pickup != null)
                {
                    pickup.Configure(projectilePrefab, muzzleFlashPrefab, rarity);
                }

                spawnedPickups.Add(pickupObject);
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

                if (blocked.GetComponentInParent<WeaponPickup>() != null)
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

        private LootRarity PickRarity()
        {
            float totalWeight = Mathf.Max(0f, commonWeight)
                + Mathf.Max(0f, rareWeight)
                + Mathf.Max(0f, epicWeight)
                + Mathf.Max(0f, legendaryWeight);

            if (totalWeight <= 0.001f)
            {
                return LootRarity.Common;
            }

            float roll = Random.value * totalWeight;
            roll -= Mathf.Max(0f, commonWeight);
            if (roll <= 0f)
            {
                return LootRarity.Common;
            }

            roll -= Mathf.Max(0f, rareWeight);
            if (roll <= 0f)
            {
                return LootRarity.Rare;
            }

            roll -= Mathf.Max(0f, epicWeight);
            if (roll <= 0f)
            {
                return LootRarity.Epic;
            }

            return LootRarity.Legendary;
        }

        private GameObject GetPrefab(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Rare:
                    return rarePrefab != null ? rarePrefab : FirstAvailablePrefab();
                case LootRarity.Epic:
                    return epicPrefab != null ? epicPrefab : FirstAvailablePrefab();
                case LootRarity.Legendary:
                    return legendaryPrefab != null ? legendaryPrefab : FirstAvailablePrefab();
                default:
                    return commonPrefab != null ? commonPrefab : FirstAvailablePrefab();
            }
        }

        private static string GetResourcePath(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Rare:
                    return RareResourcePath;
                case LootRarity.Epic:
                    return EpicResourcePath;
                case LootRarity.Legendary:
                    return LegendaryResourcePath;
                default:
                    return CommonResourcePath;
            }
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

            Gizmos.color = new Color(1f, 0.16f, 1f, 0.68f);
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
