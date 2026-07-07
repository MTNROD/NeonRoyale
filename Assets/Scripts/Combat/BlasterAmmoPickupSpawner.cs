using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Combat
{
    [DisallowMultipleComponent]
    public sealed class BlasterAmmoPickupSpawner : MonoBehaviour
    {
        [SerializeField] private bool spawnOnStart = true;
        [SerializeField] private int spawnCount = 14;
        [SerializeField] private int stackAmount = BlasterAmmoDefinition.GroundStackAmount;
        [SerializeField] private Vector3 spawnCenter = Vector3.zero;
        [SerializeField] private float spawnRadius = 60f;
        [SerializeField] private float minimumSeparation = 9f;
        [SerializeField] private float maximumGroundHeight = 1.35f;
        [SerializeField] private float navMeshSampleDistance = 8f;
        [SerializeField] private int maxAttemptsPerPickup = 140;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private Vector3 clearanceHalfExtents = new Vector3(0.44f, 0.34f, 0.44f);
        [SerializeField] private float clearanceGroundLift = 0.08f;
        [SerializeField] private float groundOffset = 0.08f;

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
            ClearSpawnedPickups();

            List<Vector3> positions = new List<Vector3>();
            GenerateSpawnPositions(positions);
            for (int i = 0; i < positions.Count; i++)
            {
                GameObject pickup = CreateAmmoPickup(positions[i], i + 1);
                spawnedPickups.Add(pickup);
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
            Vector3 sampledPosition = requestedPosition;
            if (NavMesh.SamplePosition(requestedPosition, out NavMeshHit navHit, navMeshSampleDistance, NavMesh.AllAreas))
            {
                sampledPosition = navHit.position;
            }

            Vector3 rayOrigin = sampledPosition + Vector3.up * 80f;
            if (!Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit groundHit, 180f, obstacleMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            if (groundHit.point.y > maximumGroundHeight)
            {
                return false;
            }

            Vector3 candidate = groundHit.point + Vector3.up * groundOffset;
            if (!HasClearVolume(candidate))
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

                if (blocked.GetComponentInParent<BlasterAmmoPickup>() != null)
                {
                    return false;
                }

                return false;
            }

            return true;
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

        private GameObject CreateAmmoPickup(Vector3 position, int index)
        {
            GameObject pickupObject = new GameObject("Neon Blaster Ammo Stack " + index.ToString("00"));
            pickupObject.transform.SetParent(transform, false);
            pickupObject.transform.position = position;

            SphereCollider trigger = pickupObject.AddComponent<SphereCollider>();
            trigger.radius = 0.78f;
            trigger.isTrigger = true;

            GameObject visualRoot = CreateVisualRoot(pickupObject.transform);
            Light pickupLight = pickupObject.AddComponent<Light>();
            pickupLight.type = LightType.Point;
            pickupLight.color = BlasterAmmoDefinition.PrimaryColor;
            pickupLight.intensity = 1.75f;
            pickupLight.range = 3.4f;

            BlasterAmmoPickup pickup = pickupObject.AddComponent<BlasterAmmoPickup>();
            pickup.Configure(Mathf.Max(1, stackAmount), visualRoot, pickupLight);
            return pickupObject;
        }

        private static GameObject CreateVisualRoot(Transform parent)
        {
            GameObject root = new GameObject("Ammo Visual");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.up * 0.38f;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            Material darkMaterial = CreateMaterial("NR Ammo Dark", new Color(0.015f, 0.012f, 0.03f), 0f);
            Material glowMaterial = CreateMaterial("NR Ammo Glow", BlasterAmmoDefinition.PrimaryColor, 2.3f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Ammo Cell Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            body.transform.localScale = new Vector3(0.18f, 0.34f, 0.18f);
            body.GetComponent<Renderer>().sharedMaterial = darkMaterial;
            RemovePrimitiveCollider(body);

            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            core.name = "Ammo Energy Core";
            core.transform.SetParent(root.transform, false);
            core.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            core.transform.localScale = new Vector3(0.11f, 0.39f, 0.11f);
            core.GetComponent<Renderer>().sharedMaterial = glowMaterial;
            RemovePrimitiveCollider(core);

            for (int i = -1; i <= 1; i += 2)
            {
                GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cap.name = i < 0 ? "Ammo Left Cap" : "Ammo Right Cap";
                cap.transform.SetParent(root.transform, false);
                cap.transform.localPosition = Vector3.right * i * 0.36f;
                cap.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                cap.transform.localScale = new Vector3(0.2f, 0.075f, 0.2f);
                cap.GetComponent<Renderer>().sharedMaterial = darkMaterial;
                RemovePrimitiveCollider(cap);
            }

            return root;
        }

        private static Material CreateMaterial(string name, Color color, float emission)
        {
            Shader shader = Shader.Find("Standard");
            Material material = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name;
            material.color = color;
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }

            return material;
        }

        private static void RemovePrimitiveCollider(GameObject primitive)
        {
            Collider collider = primitive.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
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
            Gizmos.color = new Color(1f, 0.16f, 1f, 0.18f);
            Gizmos.DrawWireSphere(spawnCenter, spawnRadius);

            Gizmos.color = new Color(1f, 0.16f, 1f, 0.75f);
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
