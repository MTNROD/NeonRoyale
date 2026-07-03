using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NeonRoyale.Combat
{
    public static class DefaultUtilityPickupSpawner
    {
        private const string PickupRootName = "Utility Pickup Points";
        private const int MedkitPickupCount = 8;
        private const int RandomSpawnAttempts = 360;
        private const float SpawnRadius = 64f;
        private const float MinimumPickupSeparation = 14f;
        private const float RelaxedPickupSeparation = 9f;
        private const float MaximumPickupSpawnHeight = 1.55f;
        private const float OpenHeadroom = 4.5f;

        private static readonly Collider[] ClearanceBuffer = new Collider[32];
        private static readonly float[] StreetLanes = { -36f, 0f, 36f };
        private static readonly Vector3[] FallbackMedkitPositions =
        {
            new Vector3(-52f, 0f, -36f),
            new Vector3(52f, 0f, 36f),
            new Vector3(-36f, 0f, 52f),
            new Vector3(36f, 0f, -52f),
            new Vector3(-52f, 0f, 0f),
            new Vector3(52f, 0f, 0f),
            new Vector3(0f, 0f, -52f),
            new Vector3(0f, 0f, 52f)
        };

        public static void EnsureDefaultPickups()
        {
            if (Object.FindObjectsOfType<UtilityPickup>().Length > 0)
            {
                return;
            }

            GameObject existingRoot = GameObject.Find(PickupRootName);
            if (existingRoot != null)
            {
                DestroyObject(existingRoot);
            }

            GameObject root = new GameObject(PickupRootName);
            Material medkitMaterial = CreateMaterial("Runtime Utility Medkit", new Color(0f, 1f, 0.28f), new Color(0f, 3.2f, 0.9f));
            Material casingMaterial = CreateMaterial("Runtime Utility Dark Casing", new Color(0.015f, 0.025f, 0.06f), new Color(0.02f, 0.04f, 0.08f));

            List<Vector3> medkitPositions = BuildRandomPickupPositions(MedkitPickupCount);
            CreatePickups(root.transform, UtilityPickupType.Medkit, medkitPositions, medkitMaterial, medkitMaterial, casingMaterial);
            Debug.Log("Neon Royale spawned " + medkitPositions.Count + " medkit utility pickups.");
        }

        private static void CreatePickups(Transform parent, UtilityPickupType pickupType, IReadOnlyList<Vector3> positions, Material primaryMaterial, Material secondaryMaterial, Material casingMaterial)
        {
            for (int i = 0; i < positions.Count; i++)
            {
                CreatePickup(parent, pickupType, positions[i], GetRarityForIndex(i), primaryMaterial, secondaryMaterial, casingMaterial);
            }
        }

        private static void CreatePickup(Transform parent, UtilityPickupType pickupType, Vector3 requestedPosition, LootRarity rarity, Material primaryMaterial, Material secondaryMaterial, Material casingMaterial)
        {
            GameObject pickupObject = new GameObject(pickupType + " Pickup");
            pickupObject.transform.SetParent(parent);
            pickupObject.transform.position = ResolvePickupPosition(requestedPosition);

            SphereCollider trigger = pickupObject.AddComponent<SphereCollider>();
            trigger.radius = 1.2f;
            trigger.isTrigger = true;

            GameObject visual = new GameObject("Pickup Visual");
            visual.transform.SetParent(pickupObject.transform);
            visual.transform.localPosition = Vector3.zero;

            ItemDefinition item = DefaultItemDefinitions.GetUtility(pickupType, rarity);
            Material rarityMaterial = CreateMaterial("Runtime " + rarity + " Rarity Ring", LootRarityStyle.GetColor(rarity), LootRarityStyle.GetEmission(rarity));
            if (!TryCreateImportedWorldVisual(visual.transform, item, rarityMaterial))
            {
                if (pickupType == UtilityPickupType.Medkit)
                {
                    CreatePhysicalMedkitVisual(visual.transform, primaryMaterial, rarityMaterial, casingMaterial);
                }
                else
                {
                    CreateUtilityVisual(visual.transform, pickupType, rarity, primaryMaterial, secondaryMaterial, rarityMaterial, casingMaterial);
                }
            }

            Light light = pickupObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = LootRarityStyle.GetColor(rarity);
            light.intensity = rarity == LootRarity.Legendary ? 4f : rarity == LootRarity.Epic ? 3.4f : rarity == LootRarity.Rare ? 2.8f : 2.2f;
            light.range = rarity == LootRarity.Legendary ? 10f : 7f;

            UtilityPickup pickup = pickupObject.AddComponent<UtilityPickup>();
            pickup.Configure(item, visual, light);
        }

        private static bool TryCreateImportedWorldVisual(Transform parent, ItemDefinition item, Material rarityMaterial)
        {
            if (item == null || item.WorldVisualPrefab == null)
            {
                return false;
            }

            GameObject customVisual = Object.Instantiate(item.WorldVisualPrefab, parent);
            customVisual.name = item.DisplayName + " World Visual";
            customVisual.transform.localPosition = Vector3.zero;
            customVisual.transform.localRotation = Quaternion.identity;
            customVisual.transform.localScale = Vector3.one;

            Renderer[] renderers = customVisual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                DestroyObject(customVisual);
                return false;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = true;
            }

            FitImportedVisualToPickup(parent, customVisual.transform, renderers);
            CreateRarityBase(parent, rarityMaterial);
            return true;
        }

        private static void FitImportedVisualToPickup(Transform parent, Transform visual, Renderer[] renderers)
        {
            if (!TryGetLocalBounds(parent, renderers, out Bounds bounds))
            {
                return;
            }

            float footprint = Mathf.Max(bounds.size.x, bounds.size.z);
            if (footprint > 0.01f)
            {
                float scale = Mathf.Clamp(1.35f / footprint, 0.35f, 1.4f);
                visual.localScale *= scale;
                TryGetLocalBounds(parent, renderers, out bounds);
            }

            Vector3 offset = new Vector3(-bounds.center.x, 0.12f - bounds.min.y, -bounds.center.z);
            visual.localPosition += offset;
        }

        private static bool TryGetLocalBounds(Transform parent, Renderer[] renderers, out Bounds bounds)
        {
            bounds = new Bounds();
            bool hasBounds = false;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Bounds worldBounds = renderer.bounds;
                Vector3 min = worldBounds.min;
                Vector3 max = worldBounds.max;
                Vector3[] corners =
                {
                    new Vector3(min.x, min.y, min.z),
                    new Vector3(min.x, min.y, max.z),
                    new Vector3(min.x, max.y, min.z),
                    new Vector3(min.x, max.y, max.z),
                    new Vector3(max.x, min.y, min.z),
                    new Vector3(max.x, min.y, max.z),
                    new Vector3(max.x, max.y, min.z),
                    new Vector3(max.x, max.y, max.z)
                };

                for (int corner = 0; corner < corners.Length; corner++)
                {
                    Vector3 localPoint = parent.InverseTransformPoint(corners[corner]);
                    if (!hasBounds)
                    {
                        bounds = new Bounds(localPoint, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        bounds.Encapsulate(localPoint);
                    }
                }
            }

            return hasBounds;
        }

        private static void CreatePhysicalMedkitVisual(Transform parent, Material medkitMaterial, Material rarityMaterial, Material casingMaterial)
        {
            Material darkPanel = CreateMaterial("Runtime Medkit Dark Panel", new Color(0.002f, 0.012f, 0.018f), new Color(0.01f, 0.03f, 0.04f));
            Material gunmetal = CreateMaterial("Runtime Medkit Gunmetal", new Color(0.18f, 0.19f, 0.18f), new Color(0.05f, 0.07f, 0.07f));

            CreateBox(parent, "Medkit Physical Core Case", new Vector3(0f, 0.18f, 0f), new Vector3(1.35f, 0.42f, 0.58f), casingMaterial);
            CreateBox(parent, "Medkit Physical Top Lid", new Vector3(0f, 0.46f, 0f), new Vector3(1.12f, 0.12f, 0.48f), gunmetal);
            CreateBox(parent, "Medkit Physical Front Panel", new Vector3(0f, 0.18f, -0.33f), new Vector3(0.78f, 0.32f, 0.08f), darkPanel);
            CreateBox(parent, "Medkit Physical Front Bezel", new Vector3(0f, 0.18f, -0.38f), new Vector3(0.92f, 0.42f, 0.055f), gunmetal);
            CreateBox(parent, "Medkit Physical Cross Vertical", new Vector3(0f, 0.18f, -0.43f), new Vector3(0.16f, 0.38f, 0.07f), medkitMaterial);
            CreateBox(parent, "Medkit Physical Cross Horizontal", new Vector3(0f, 0.18f, -0.445f), new Vector3(0.46f, 0.15f, 0.07f), medkitMaterial);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.84f;
                CreateBox(parent, side < 0 ? "Medkit Left Armored End" : "Medkit Right Armored End", new Vector3(x, 0.18f, 0f), new Vector3(0.26f, 0.56f, 0.68f), gunmetal);
                CreateBox(parent, side < 0 ? "Medkit Left Neon Tube" : "Medkit Right Neon Tube", new Vector3(x * 0.92f, 0.34f, -0.37f), new Vector3(0.07f, 0.33f, 0.06f), medkitMaterial);
                for (int rib = 0; rib < 3; rib++)
                {
                    float z = -0.2f + rib * 0.2f;
                    CreateBox(parent, "Medkit Side Armor Rib", new Vector3(x, 0.18f, z), new Vector3(0.29f, 0.08f, 0.07f), casingMaterial);
                }
            }

            CreateBox(parent, "Medkit Handle Left Support", new Vector3(-0.44f, 0.76f, 0f), new Vector3(0.12f, 0.46f, 0.12f), gunmetal);
            CreateBox(parent, "Medkit Handle Right Support", new Vector3(0.44f, 0.76f, 0f), new Vector3(0.12f, 0.46f, 0.12f), gunmetal);
            CreateBox(parent, "Medkit Ribbed Handle Base", new Vector3(0f, 0.98f, 0f), new Vector3(0.94f, 0.14f, 0.18f), casingMaterial);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.36f + i * 0.144f;
                CreateBox(parent, "Medkit Handle Rib", new Vector3(x, 1.02f, 0f), new Vector3(0.07f, 0.18f, 0.22f), gunmetal);
            }

            CreateBox(parent, "Medkit Top Green Strip", new Vector3(0f, 0.55f, -0.28f), new Vector3(0.86f, 0.045f, 0.05f), medkitMaterial);
            CreateBox(parent, "Medkit Lower Green Bar", new Vector3(0f, -0.04f, -0.34f), new Vector3(0.68f, 0.06f, 0.05f), medkitMaterial);
            CreateRarityBase(parent, rarityMaterial);
        }

        private static void CreateRarityBase(Transform parent, Material rarityMaterial)
        {
            CreateCylinder(parent, "Utility Rarity Base", new Vector3(0f, -0.42f, 0f), Quaternion.identity, new Vector3(0.84f, 0.035f, 0.84f), rarityMaterial);
        }

        private static void CreateUtilityVisual(Transform parent, UtilityPickupType pickupType, LootRarity rarity, Material primaryMaterial, Material secondaryMaterial, Material rarityMaterial, Material casingMaterial)
        {
            switch (pickupType)
            {
                case UtilityPickupType.Medkit:
                    CreateBox(parent, "Medkit Dark Case", Vector3.zero, new Vector3(0.82f, 0.28f, 0.72f), casingMaterial);
                    CreateBox(parent, "Medkit Neon Face", new Vector3(0f, 0.16f, 0f), new Vector3(0.66f, 0.05f, 0.56f), primaryMaterial);
                    CreateBox(parent, "Medkit Cross Horizontal", new Vector3(0f, 0.21f, 0f), new Vector3(0.5f, 0.06f, 0.12f), secondaryMaterial);
                    CreateBox(parent, "Medkit Cross Vertical", new Vector3(0f, 0.21f, 0f), new Vector3(0.12f, 0.06f, 0.46f), secondaryMaterial);
                    CreateBox(parent, "Medkit Left Grip", new Vector3(-0.5f, 0f, 0f), new Vector3(0.08f, 0.18f, 0.5f), primaryMaterial);
                    CreateBox(parent, "Medkit Right Grip", new Vector3(0.5f, 0f, 0f), new Vector3(0.08f, 0.18f, 0.5f), primaryMaterial);
                    break;
                case UtilityPickupType.Shield:
                    CreateCylinder(parent, "Shield Dark Projector", new Vector3(0f, -0.04f, 0f), Quaternion.identity, new Vector3(0.42f, 0.12f, 0.42f), casingMaterial);
                    CreateCylinder(parent, "Shield Neon Halo", Vector3.zero, Quaternion.identity, new Vector3(0.74f, 0.035f, 0.74f), primaryMaterial);
                    CreateBox(parent, "Shield Plate Core", new Vector3(0f, 0.26f, 0f), new Vector3(0.44f, 0.54f, 0.08f), primaryMaterial);
                    CreateBox(parent, "Shield Plate Cut", new Vector3(0f, 0.1f, 0.02f), new Vector3(0.28f, 0.12f, 0.1f), casingMaterial);
                    CreateBox(parent, "Shield Center Stripe", new Vector3(0f, 0.28f, 0.08f), new Vector3(0.08f, 0.38f, 0.04f), casingMaterial);
                    break;
                case UtilityPickupType.SpeedBoost:
                    CreateBox(parent, "Boost Dark Backplate", new Vector3(0f, 0.08f, 0f), new Vector3(0.58f, 0.08f, 0.94f), casingMaterial, Quaternion.Euler(0f, 18f, 0f));
                    CreateBox(parent, "Boost Bolt Upper", new Vector3(-0.14f, 0.18f, -0.18f), new Vector3(0.2f, 0.14f, 0.55f), primaryMaterial, Quaternion.Euler(0f, -28f, 0f));
                    CreateBox(parent, "Boost Bolt Lower", new Vector3(0.16f, 0.18f, 0.16f), new Vector3(0.2f, 0.14f, 0.55f), primaryMaterial, Quaternion.Euler(0f, 28f, 0f));
                    CreateBox(parent, "Boost Bolt Core", new Vector3(0f, 0.18f, 0f), new Vector3(0.18f, 0.14f, 0.34f), primaryMaterial, Quaternion.Euler(0f, 18f, 0f));
                    CreateBox(parent, "Boost Front Arrow Left", new Vector3(-0.18f, 0.16f, 0.48f), new Vector3(0.14f, 0.14f, 0.34f), secondaryMaterial, Quaternion.Euler(0f, 42f, 0f));
                    CreateBox(parent, "Boost Front Arrow Right", new Vector3(0.28f, 0.16f, 0.48f), new Vector3(0.14f, 0.14f, 0.34f), secondaryMaterial, Quaternion.Euler(0f, -42f, 0f));
                    CreateBox(parent, "Boost Tail Arrow Left", new Vector3(-0.28f, 0.08f, -0.5f), new Vector3(0.14f, 0.14f, 0.3f), secondaryMaterial, Quaternion.Euler(0f, -42f, 0f));
                    CreateBox(parent, "Boost Tail Arrow Right", new Vector3(0.18f, 0.08f, -0.5f), new Vector3(0.14f, 0.14f, 0.3f), secondaryMaterial, Quaternion.Euler(0f, 42f, 0f));
                    break;
            }

            CreateRarityBase(parent, rarityMaterial);
            if (rarity == LootRarity.Epic || rarity == LootRarity.Legendary)
            {
                CreateCylinder(parent, "Utility Rarity Halo", new Vector3(0f, 0.52f, 0f), Quaternion.identity, new Vector3(0.62f, 0.025f, 0.62f), rarityMaterial);
            }
        }

        private static LootRarity GetRarityForIndex(int index)
        {
            switch (index % 4)
            {
                case 1:
                    return LootRarity.Rare;
                case 2:
                    return LootRarity.Epic;
                case 3:
                    return LootRarity.Legendary;
                default:
                    return LootRarity.Common;
            }
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material, Quaternion? localRotation = null)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.localPosition = localPosition;
            box.transform.localRotation = localRotation ?? Quaternion.identity;
            box.transform.localScale = localScale;
            RemoveCollider(box);
            ApplyMaterial(box, material);
            return box;
        }

        private static GameObject CreateCylinder(Transform parent, string name, Vector3 localPosition, Quaternion localRotation, Vector3 localScale, Material material)
        {
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.SetParent(parent);
            cylinder.transform.localPosition = localPosition;
            cylinder.transform.localRotation = localRotation;
            cylinder.transform.localScale = localScale;
            RemoveCollider(cylinder);
            ApplyMaterial(cylinder, material);
            return cylinder;
        }

        private static Vector3 ResolvePickupPosition(Vector3 requestedPosition)
        {
            Vector3 rayOrigin = new Vector3(requestedPosition.x, 90f, requestedPosition.z);
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 180f, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.point + Vector3.up * 1.05f;
            }

            return new Vector3(requestedPosition.x, 1.05f, requestedPosition.z);
        }

        private static List<Vector3> BuildRandomPickupPositions(int targetCount)
        {
            List<Vector3> positions = new List<Vector3>(targetCount);
            System.Random random = new System.Random(unchecked(System.Environment.TickCount * 397 ^ Time.frameCount));

            FillRandomPickupPositions(positions, targetCount, MinimumPickupSeparation, random);
            FillFallbackPickupPositions(positions, targetCount, MinimumPickupSeparation);

            if (positions.Count < targetCount)
            {
                FillRandomPickupPositions(positions, targetCount, RelaxedPickupSeparation, random);
                FillFallbackPickupPositions(positions, targetCount, RelaxedPickupSeparation);
            }

            int fallbackIndex = 0;
            while (positions.Count < targetCount && fallbackIndex < FallbackMedkitPositions.Length)
            {
                Vector3 fallback = FallbackMedkitPositions[fallbackIndex];
                if (TryResolvePickupPosition(fallback, positions, 0f, out Vector3 resolvedPosition))
                {
                    positions.Add(resolvedPosition);
                }

                fallbackIndex++;
            }

            while (positions.Count < targetCount)
            {
                Vector3 fallback = FallbackMedkitPositions[positions.Count % FallbackMedkitPositions.Length];
                positions.Add(ResolvePickupPosition(fallback));
            }

            return positions;
        }

        private static void FillRandomPickupPositions(List<Vector3> positions, int targetCount, float minimumSeparation, System.Random random)
        {
            for (int attempt = 0; attempt < RandomSpawnAttempts && positions.Count < targetCount; attempt++)
            {
                Vector3 requestedPosition = GetRandomPickupCandidate(random);
                if (TryResolvePickupPosition(requestedPosition, positions, minimumSeparation, out Vector3 resolvedPosition))
                {
                    positions.Add(resolvedPosition);
                }
            }
        }

        private static void FillFallbackPickupPositions(List<Vector3> positions, int targetCount, float minimumSeparation)
        {
            for (int i = 0; i < FallbackMedkitPositions.Length && positions.Count < targetCount; i++)
            {
                if (TryResolvePickupPosition(FallbackMedkitPositions[i], positions, minimumSeparation, out Vector3 resolvedPosition))
                {
                    positions.Add(resolvedPosition);
                }
            }
        }

        private static Vector3 GetRandomPickupCandidate(System.Random random)
        {
            if (random.NextDouble() < 0.78)
            {
                float lane = StreetLanes[random.Next(StreetLanes.Length)] + NextRange(random, -2.2f, 2.2f);
                float freeAxis = NextRange(random, -SpawnRadius, SpawnRadius);
                return random.Next(2) == 0
                    ? new Vector3(lane, 0f, freeAxis)
                    : new Vector3(freeAxis, 0f, lane);
            }

            double angle = random.NextDouble() * Mathf.PI * 2.0;
            float radius = Mathf.Sqrt((float)random.NextDouble()) * SpawnRadius;
            return new Vector3(Mathf.Cos((float)angle) * radius, 0f, Mathf.Sin((float)angle) * radius);
        }

        private static bool TryResolvePickupPosition(Vector3 requestedPosition, List<Vector3> existingPositions, float minimumSeparation, out Vector3 resolvedPosition)
        {
            resolvedPosition = Vector3.zero;
            Vector3 sampledPosition = requestedPosition;

            if (NavMesh.SamplePosition(requestedPosition, out NavMeshHit navHit, 8f, NavMesh.AllAreas))
            {
                sampledPosition = navHit.position;
            }

            Vector3 groundedPosition = ResolvePickupPosition(sampledPosition);
            if (groundedPosition.y > MaximumPickupSpawnHeight)
            {
                return false;
            }

            if (!HasPickupClearance(groundedPosition) || !HasOpenHeadroom(groundedPosition) || !HasPickupSeparation(groundedPosition, existingPositions, minimumSeparation))
            {
                return false;
            }

            resolvedPosition = groundedPosition;
            return true;
        }

        private static bool HasPickupClearance(Vector3 position)
        {
            Vector3 center = position + Vector3.up * 0.9f;
            int overlapCount = Physics.OverlapBoxNonAlloc(
                center,
                new Vector3(1.15f, 0.62f, 1.15f),
                ClearanceBuffer,
                Quaternion.identity,
                ~0,
                QueryTriggerInteraction.Ignore);

            return overlapCount == 0;
        }

        private static bool HasOpenHeadroom(Vector3 position)
        {
            Vector3 origin = position + Vector3.up * 0.55f;
            return !Physics.Raycast(origin, Vector3.up, OpenHeadroom, ~0, QueryTriggerInteraction.Ignore);
        }

        private static bool HasPickupSeparation(Vector3 position, List<Vector3> existingPositions, float minimumSeparation)
        {
            float minimumSqr = minimumSeparation * minimumSeparation;
            for (int i = 0; i < existingPositions.Count; i++)
            {
                Vector3 existing = existingPositions[i];
                existing.y = position.y;
                if ((existing - position).sqrMagnitude < minimumSqr)
                {
                    return false;
                }
            }

            return true;
        }

        private static float NextRange(System.Random random, float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }

        private static Material CreateMaterial(string name, Color baseColor, Color emission)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.name = name;
            material.color = baseColor;
            material.SetColor("_EmissionColor", emission);
            material.EnableKeyword("_EMISSION");
            return material;
        }

        private static void ApplyMaterial(GameObject target, Material material)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static void RemoveCollider(GameObject target)
        {
            Collider collider = target.GetComponent<Collider>();
            if (collider != null)
            {
                DestroyObject(collider);
            }
        }

        private static void DestroyObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
