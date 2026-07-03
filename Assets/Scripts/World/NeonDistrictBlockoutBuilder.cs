using UnityEngine;

namespace NeonRoyale.World
{
    public sealed class NeonDistrictBlockoutBuilder : MonoBehaviour
    {
        [SerializeField] private bool buildOnStart = true;
        [SerializeField] private int citySize = 7;
        [SerializeField] private float blockSpacing = 18f;
        [SerializeField] private float streetWidth = 9f;
        [SerializeField] private Material roadMaterial;
        [SerializeField] private Material buildingMaterial;
        [SerializeField] private Material neonCyanMaterial;
        [SerializeField] private Material neonMagentaMaterial;
        [SerializeField] private Material boundaryMaterial;

        private float MapLength => citySize * blockSpacing;
        private static readonly Vector3[] RooftopAccessCenters =
        {
            new Vector3(-54f, 0f, -54f),
            new Vector3(54f, 0f, -54f),
            new Vector3(-54f, 0f, 54f),
            new Vector3(54f, 0f, 54f)
        };

        private void Start()
        {
            if (buildOnStart)
            {
                Build();
            }
        }

        [ContextMenu("Build Neon District Blockout")]
        public void Build()
        {
            Random.InitState(1984);
            ClearChildren();
            CreateGround();
            CreateRoadNetwork();
            CreateCentralPlaza();
            CreateBuildings();
            CreateDenseCityBlocks();
            CreateAccessibleRooftops();
            CreateAlleyDetails();
            CreateStreetCover();
            CreateElevatedCombatSpaces();
            CreateLandmarks();
            CreateMapBoundary();
            CreateAtmosphereLights();
        }

        private void ClearChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }

        private void CreateGround()
        {
            GameObject ground = CreateCube(
                "Neon District Physical Ground",
                new Vector3(0f, -0.15f, 0f),
                new Vector3(MapLength * 1.35f, 0.25f, MapLength * 1.35f),
                roadMaterial,
                true);

            ground.layer = 0;
        }

        private void CreateRoadNetwork()
        {
            float[] lanes = { -2f * blockSpacing, 0f, 2f * blockSpacing };

            foreach (float lane in lanes)
            {
                CreateRoadStrip("East West Avenue", new Vector3(0f, 0.004f, lane), new Vector3(MapLength * 1.08f, 0.02f, streetWidth));
                CreateRoadStrip("North South Avenue", new Vector3(lane, 0.005f, 0f), new Vector3(streetWidth, 0.02f, MapLength * 1.08f));
                CreateLaneMarkers(lane, true);
                CreateLaneMarkers(lane, false);
            }

            CreateNeonRoadEdge(new Vector3(0f, 0.014f, -streetWidth * 0.5f), new Vector3(MapLength * 1.08f, 0.035f, 0.18f), neonCyanMaterial);
            CreateNeonRoadEdge(new Vector3(0f, 0.014f, streetWidth * 0.5f), new Vector3(MapLength * 1.08f, 0.035f, 0.18f), neonMagentaMaterial);
            CreateNeonRoadEdge(new Vector3(-streetWidth * 0.5f, 0.015f, 0f), new Vector3(0.18f, 0.035f, MapLength * 1.08f), neonCyanMaterial);
            CreateNeonRoadEdge(new Vector3(streetWidth * 0.5f, 0.015f, 0f), new Vector3(0.18f, 0.035f, MapLength * 1.08f), neonMagentaMaterial);
            CreateStreetGridTexture();
        }

        private void CreateStreetGridTexture()
        {
            float extent = MapLength * 0.54f;
            for (float x = -extent; x <= extent; x += 9f)
            {
                Material material = Mathf.RoundToInt(x) % 18 == 0 ? neonCyanMaterial : neonMagentaMaterial;
                GameObject line = CreateCube("Street Surface Grid X", new Vector3(x, 0.018f, 0f), new Vector3(0.055f, 0.018f, MapLength * 1.04f), material, false);
                RemoveCollider(line);
            }

            for (float z = -extent; z <= extent; z += 9f)
            {
                Material material = Mathf.RoundToInt(z) % 18 == 0 ? neonMagentaMaterial : neonCyanMaterial;
                GameObject line = CreateCube("Street Surface Grid Z", new Vector3(0f, 0.019f, z), new Vector3(MapLength * 1.04f, 0.018f, 0.055f), material, false);
                RemoveCollider(line);
            }
        }

        private void CreateRoadStrip(string name, Vector3 position, Vector3 scale)
        {
            GameObject road = CreateCube(name, position, scale, roadMaterial, false);
            RemoveCollider(road);
        }

        private void CreateLaneMarkers(float lane, bool eastWest)
        {
            for (int i = -3; i <= 3; i++)
            {
                if (i == 0)
                {
                    continue;
                }

                Vector3 position = eastWest
                    ? new Vector3(i * blockSpacing, 0.018f, lane)
                    : new Vector3(lane, 0.018f, i * blockSpacing);
                Vector3 scale = eastWest
                    ? new Vector3(3.8f, 0.025f, 0.16f)
                    : new Vector3(0.16f, 0.025f, 3.8f);

                CreateNeonRoadEdge("Lane Marker", position, scale, i % 2 == 0 ? neonCyanMaterial : neonMagentaMaterial);
            }
        }

        private void CreateNeonRoadEdge(Vector3 position, Vector3 scale, Material material)
        {
            CreateNeonRoadEdge("Neon Road Edge", position, scale, material);
        }

        private void CreateNeonRoadEdge(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject edge = CreateCube(name, position, scale, material, false);
            RemoveCollider(edge);
        }

        private void CreateCentralPlaza()
        {
            GameObject plaza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plaza.name = "Central Neon Plaza";
            plaza.transform.SetParent(transform);
            plaza.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            plaza.transform.localScale = new Vector3(16f, 0.003f, 16f);
            RemoveCollider(plaza);
            ApplyMaterial(plaza, neonMagentaMaterial);

            CreateCube("Central Cover North", new Vector3(0f, 0.42f, 8.5f), new Vector3(9f, 0.84f, 1.2f), buildingMaterial, true);
            CreateCube("Central Cover South", new Vector3(0f, 0.42f, -8.5f), new Vector3(9f, 0.84f, 1.2f), buildingMaterial, true);
            CreateCube("Central Cover East", new Vector3(8.5f, 0.42f, 0f), new Vector3(1.2f, 0.84f, 9f), buildingMaterial, true);
            CreateCube("Central Cover West", new Vector3(-8.5f, 0.42f, 0f), new Vector3(1.2f, 0.84f, 9f), buildingMaterial, true);
        }

        private void CreateBuildings()
        {
            int half = citySize / 2;
            for (int x = -half; x <= half; x++)
            {
                for (int z = -half; z <= half; z++)
                {
                    if (IsRoadLane(x) || IsRoadLane(z) || (Mathf.Abs(x) <= 1 && Mathf.Abs(z) <= 1))
                    {
                        continue;
                    }

                    float height = Random.Range(9f, 34f);
                    float width = Random.Range(7f, 11.5f);
                    float depth = Random.Range(7f, 11.5f);
                    Vector3 basePosition = new Vector3(x * blockSpacing, 0f, z * blockSpacing);
                    if (IsReservedRooftopZone(basePosition))
                    {
                        continue;
                    }

                    Vector3 position = new Vector3(basePosition.x, height * 0.5f - 0.02f, basePosition.z);
                    GameObject building = CreateCube("Neon Building", position, new Vector3(width, height, depth), buildingMaterial, true);

                    CreateNeonSign(building.transform, x + z, width, depth, height);
                    if ((x + z) % 3 == 0)
                    {
                        CreateRoofBeacon(building.transform, height);
                    }
                }
            }
        }

        private void CreateDenseCityBlocks()
        {
            float[] blockCenters = { -27f, 27f };
            int districtIndex = 0;

            foreach (float centerX in blockCenters)
            {
                foreach (float centerZ in blockCenters)
                {
                    CreateCityBlock(centerX, centerZ, districtIndex);
                    districtIndex++;
                }
            }

            CreateCityBlock(-54f, 0f, districtIndex++);
            CreateCityBlock(54f, 0f, districtIndex++);
            CreateCityBlock(0f, -54f, districtIndex++);
            CreateCityBlock(0f, 54f, districtIndex);
        }

        private void CreateCityBlock(float centerX, float centerZ, int districtIndex)
        {
            float lotSpacing = 8.2f;
            for (int ix = -1; ix <= 1; ix++)
            {
                for (int iz = -1; iz <= 1; iz++)
                {
                    if (ix == 0 && iz == 0)
                    {
                        CreatePocketCourtyard(centerX, centerZ, districtIndex);
                        continue;
                    }

                    Vector3 position = new Vector3(centerX + ix * lotSpacing, 0f, centerZ + iz * lotSpacing);
                    if (IsInsideMainStreet(position) || IsInsideCentralPlaza(position) || IsReservedRooftopZone(position))
                    {
                        continue;
                    }

                    float height = 7f + Mathf.Abs(ix - iz) * 3.5f + (districtIndex % 4) * 2.2f + Random.Range(0f, 7f);
                    float width = Random.Range(4.6f, 6.8f);
                    float depth = Random.Range(4.6f, 6.8f);
                    GameObject building = CreateCube(
                        "Dense Block Building",
                        new Vector3(position.x, height * 0.5f - 0.02f, position.z),
                        new Vector3(width, height, depth),
                        buildingMaterial,
                        true);

                    CreateFacadeStrips(building.transform, width, depth, height, districtIndex + ix + iz);
                }
            }
        }

        private void CreatePocketCourtyard(float centerX, float centerZ, int districtIndex)
        {
            Material material = districtIndex % 2 == 0 ? neonCyanMaterial : neonMagentaMaterial;
            GameObject courtyard = CreateCube(
                "Pocket Courtyard Neon Tile",
                new Vector3(centerX, 0.012f, centerZ),
                new Vector3(8.5f, 0.025f, 8.5f),
                material,
                false);
            RemoveCollider(courtyard);
        }

        private void CreateFacadeStrips(Transform building, float width, float depth, float height, int seed)
        {
            Material material = seed % 2 == 0 ? neonCyanMaterial : neonMagentaMaterial;
            float rowCount = Mathf.Clamp(Mathf.Floor(height / 4f), 2f, 7f);
            for (int i = 1; i <= rowCount; i++)
            {
                float y = (height / (rowCount + 1f)) * i;
                Vector3 front = new Vector3(building.localPosition.x, y, building.localPosition.z - depth * 0.5f - 0.055f);
                Vector3 side = new Vector3(building.localPosition.x + width * 0.5f + 0.055f, y, building.localPosition.z);

                CreateCube("Window Strip Front", front, new Vector3(width * 0.68f, 0.18f, 0.08f), material, false);
                CreateCube("Window Strip Side", side, new Vector3(0.08f, 0.18f, depth * 0.68f), material, false);
            }
        }

        private void CreateAccessibleRooftops()
        {
            CreateAccessibleRooftop("Accessible Rooftop NW", RooftopAccessCenters[0], Quaternion.Euler(0f, 0f, 0f), 5.2f, neonCyanMaterial);
            CreateAccessibleRooftop("Accessible Rooftop NE", RooftopAccessCenters[1], Quaternion.Euler(0f, 90f, 0f), 6.4f, neonMagentaMaterial);
            CreateAccessibleRooftop("Accessible Rooftop SW", RooftopAccessCenters[2], Quaternion.Euler(0f, -90f, 0f), 5.8f, neonMagentaMaterial);
            CreateAccessibleRooftop("Accessible Rooftop SE", RooftopAccessCenters[3], Quaternion.Euler(0f, 180f, 0f), 7.0f, neonCyanMaterial);
        }

        private void CreateAccessibleRooftop(string name, Vector3 center, Quaternion rotation, float roofHeight, Material accent)
        {
            GameObject tower = CreateCube(name + " Building", new Vector3(center.x, roofHeight * 0.5f, center.z), new Vector3(12f, roofHeight, 12f), buildingMaterial, true);
            tower.transform.localRotation = rotation;

            CreateCube(name + " Roof Neon Tile", center + Vector3.up * (roofHeight + 0.035f), new Vector3(12.4f, 0.07f, 12.4f), accent, true);
            CreateRooftopRails(name, center, rotation, roofHeight, accent);
            CreateStairCore(name, center, rotation, roofHeight, accent);
            CreateRooftopCover(name, center, rotation, roofHeight, accent);
            CreatePointLight(name + " Rooftop Glow", center + Vector3.up * (roofHeight + 2.2f), accent == neonCyanMaterial ? new Color(0f, 0.85f, 1f) : new Color(1f, 0f, 0.85f), 1.4f, 18f);
        }

        private void CreateRooftopRails(string name, Vector3 center, Quaternion rotation, float roofHeight, Material accent)
        {
            float y = roofHeight + 0.55f;

            // Rooftop rails are visual guides for now. Collidable rails made ramp entries feel blocked.
            CreateCube(name + " Roof Rail North", center + rotation * new Vector3(0f, y, 6.2f), new Vector3(12.4f, 0.75f, 0.28f), accent, false).transform.localRotation = rotation;
            CreateCube(name + " Roof Rail East", center + rotation * new Vector3(6.2f, y, 0f), new Vector3(0.28f, 0.75f, 12.4f), accent, false).transform.localRotation = rotation;

            CreateCube(name + " Roof Rail South Open Right", center + rotation * new Vector3(2.7f, y, -6.2f), new Vector3(6.8f, 0.75f, 0.28f), accent, false).transform.localRotation = rotation;
            CreateCube(name + " Roof Rail West Open Top", center + rotation * new Vector3(-6.2f, y, 2.8f), new Vector3(0.28f, 0.75f, 6.6f), accent, false).transform.localRotation = rotation;
        }

        private void CreateStairCore(string name, Vector3 center, Quaternion rotation, float roofHeight, Material accent)
        {
            // Keep the playable access outside the building volume, then bridge onto the roof.
            const float sideX = -12.8f;
            const float entryZ = -11.5f;
            const float rampLength = 12f;
            const float rampWidth = 4.2f;

            float firstHeight = roofHeight * 0.34f;
            float secondHeight = roofHeight * 0.68f;

            CreateExternalLanding(name + " Ground Landing", center, rotation, new Vector3(sideX, 0.12f, entryZ - 6f), rampWidth + 1.2f, 3.8f, buildingMaterial);

            GameObject rampA = CreateCube(name + " Exterior Ramp Lower", center + rotation * new Vector3(sideX, firstHeight * 0.5f, entryZ), new Vector3(rampWidth, 0.38f, rampLength), buildingMaterial, true);
            rampA.transform.localRotation = rotation * Quaternion.Euler(-Mathf.Atan2(firstHeight, rampLength) * Mathf.Rad2Deg, 0f, 0f);

            CreateExternalLanding(name + " Mid Landing A", center, rotation, new Vector3(sideX, firstHeight, entryZ + 6f), rampWidth + 1.2f, 3.8f, buildingMaterial);
            CreateExternalLanding(name + " Switchback Landing", center, rotation, new Vector3(sideX + 4.4f, firstHeight, entryZ + 6f), 4.8f, 3.8f, buildingMaterial);

            GameObject rampB = CreateCube(name + " Exterior Ramp Upper", center + rotation * new Vector3(sideX + 4.4f, (firstHeight + secondHeight) * 0.5f, entryZ), new Vector3(rampWidth, 0.38f, rampLength), buildingMaterial, true);
            rampB.transform.localRotation = rotation * Quaternion.Euler(Mathf.Atan2(secondHeight - firstHeight, rampLength) * Mathf.Rad2Deg, 0f, 0f);

            CreateExternalLanding(name + " High Landing", center, rotation, new Vector3(sideX + 4.4f, secondHeight, entryZ - 6f), rampWidth + 1.2f, 3.8f, buildingMaterial);

            GameObject rampC = CreateCube(name + " Roof Entry Ramp", center + rotation * new Vector3(-10.2f, (secondHeight + roofHeight) * 0.5f, entryZ), new Vector3(4.2f, 0.34f, rampLength), buildingMaterial, true);
            rampC.transform.localRotation = rotation * Quaternion.Euler(-Mathf.Atan2(roofHeight - secondHeight, rampLength) * Mathf.Rad2Deg, 0f, 0f);

            GameObject bridge = CreateCube(name + " Roof Access Bridge", center + rotation * new Vector3(-6.4f, roofHeight + 0.08f, -4.2f), new Vector3(7.4f, 0.3f, 3.2f), buildingMaterial, true);
            bridge.transform.localRotation = rotation;

            CreateExternalRampRails(name, center, rotation, roofHeight, accent);
            CreateCube(name + " Stairwell Neon Strip", center + rotation * new Vector3(sideX, roofHeight + 0.35f, entryZ - 7.4f), new Vector3(5f, 0.22f, 0.18f), accent, false).transform.localRotation = rotation;
        }

        private void CreateExternalLanding(string name, Vector3 center, Quaternion rotation, Vector3 localPosition, float width, float depth, Material material)
        {
            GameObject landing = CreateCube(name, center + rotation * localPosition, new Vector3(width, 0.32f, depth), material, true);
            landing.transform.localRotation = rotation;
        }

        private void CreateExternalRampRails(string name, Vector3 center, Quaternion rotation, float roofHeight, Material accent)
        {
            CreateCube(name + " Ramp Rail Outer A", center + rotation * new Vector3(-15.1f, roofHeight * 0.34f, -5.5f), new Vector3(0.24f, 0.75f, 16f), accent, false).transform.localRotation = rotation;
            CreateCube(name + " Ramp Rail Inner A", center + rotation * new Vector3(-10.5f, roofHeight * 0.34f, -5.5f), new Vector3(0.24f, 0.75f, 16f), accent, false).transform.localRotation = rotation;
            CreateCube(name + " Ramp Rail Outer B", center + rotation * new Vector3(-10.6f, roofHeight * 0.68f, -5.5f), new Vector3(0.24f, 0.75f, 16f), accent, false).transform.localRotation = rotation;
            CreateCube(name + " Ramp Rail Inner B", center + rotation * new Vector3(-6.2f, roofHeight * 0.68f, -5.5f), new Vector3(0.24f, 0.75f, 16f), accent, false).transform.localRotation = rotation;
        }

        private void CreateRooftopCover(string name, Vector3 center, Quaternion rotation, float roofHeight, Material accent)
        {
            CreateCube(name + " Roof AC Unit", center + rotation * new Vector3(2.8f, roofHeight + 0.45f, 2.2f), new Vector3(2.6f, 0.9f, 1.8f), buildingMaterial, true).transform.localRotation = rotation;
            CreateCube(name + " Roof Cover Box", center + rotation * new Vector3(-2.5f, roofHeight + 0.5f, 3f), new Vector3(3.4f, 1f, 1.2f), accent, true).transform.localRotation = rotation;
            CreateCube(name + " Roof Half Wall", center + rotation * new Vector3(2f, roofHeight + 0.55f, -3.4f), new Vector3(5f, 1.1f, 0.7f), buildingMaterial, true).transform.localRotation = rotation;
        }

        private void CreateAlleyDetails()
        {
            CreateAlleyWall(new Vector3(-27f, 0.8f, 0f), new Vector3(1f, 1.6f, 13f), neonCyanMaterial);
            CreateAlleyWall(new Vector3(27f, 0.8f, 0f), new Vector3(1f, 1.6f, 13f), neonMagentaMaterial);
            CreateAlleyWall(new Vector3(0f, 0.8f, -27f), new Vector3(13f, 1.6f, 1f), neonMagentaMaterial);
            CreateAlleyWall(new Vector3(0f, 0.8f, 27f), new Vector3(13f, 1.6f, 1f), neonCyanMaterial);

            CreateAlleyWall(new Vector3(-54f, 0.8f, -18f), new Vector3(1f, 1.6f, 12f), buildingMaterial);
            CreateAlleyWall(new Vector3(54f, 0.8f, 18f), new Vector3(1f, 1.6f, 12f), buildingMaterial);
            CreateAlleyWall(new Vector3(-18f, 0.8f, 54f), new Vector3(12f, 1.6f, 1f), buildingMaterial);
            CreateAlleyWall(new Vector3(18f, 0.8f, -54f), new Vector3(12f, 1.6f, 1f), buildingMaterial);
        }

        private void CreateAlleyWall(Vector3 position, Vector3 scale, Material material)
        {
            CreateCube("Alley Cover Wall", position, scale, material, true);
        }

        private bool IsInsideMainStreet(Vector3 position)
        {
            return Mathf.Abs(position.x) < streetWidth * 0.72f ||
                   Mathf.Abs(position.z) < streetWidth * 0.72f ||
                   Mathf.Abs(Mathf.Abs(position.x) - 2f * blockSpacing) < streetWidth * 0.72f ||
                   Mathf.Abs(Mathf.Abs(position.z) - 2f * blockSpacing) < streetWidth * 0.72f;
        }

        private static bool IsInsideCentralPlaza(Vector3 position)
        {
            return Mathf.Abs(position.x) < 18f && Mathf.Abs(position.z) < 18f;
        }

        private static bool IsReservedRooftopZone(Vector3 position)
        {
            foreach (Vector3 center in RooftopAccessCenters)
            {
                if (Mathf.Abs(position.x - center.x) < 12f && Mathf.Abs(position.z - center.z) < 12f)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsRoadLane(int index)
        {
            return index == -2 || index == 0 || index == 2;
        }

        private void CreateNeonSign(Transform building, int colorSeed, float width, float depth, float height)
        {
            Material material = colorSeed % 2 == 0 ? neonCyanMaterial : neonMagentaMaterial;
            float frontZ = building.localPosition.z - depth * 0.5f - 0.08f;
            Vector3 position = new Vector3(building.localPosition.x, height * 0.62f, frontZ);
            Vector3 scale = new Vector3(width * 0.7f, 0.75f, 0.12f);
            CreateCube("Neon Sign", position, scale, material, false);
        }

        private void CreateRoofBeacon(Transform building, float height)
        {
            Vector3 position = building.localPosition + new Vector3(0f, height * 0.5f + 0.35f, 0f);
            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beacon.name = "Roof Beacon";
            beacon.transform.SetParent(transform);
            beacon.transform.localPosition = position;
            beacon.transform.localScale = new Vector3(0.8f, 0.28f, 0.8f);
            RemoveCollider(beacon);
            ApplyMaterial(beacon, neonCyanMaterial);
        }

        private void CreateStreetCover()
        {
            Vector3[] coverPositions =
            {
                new Vector3(-25f, 0.5f, 0f),
                new Vector3(25f, 0.5f, 0f),
                new Vector3(0f, 0.5f, -25f),
                new Vector3(0f, 0.5f, 25f),
                new Vector3(-36f, 0.5f, -8f),
                new Vector3(36f, 0.5f, 8f),
                new Vector3(-8f, 0.5f, 36f),
                new Vector3(8f, 0.5f, -36f)
            };

            for (int i = 0; i < coverPositions.Length; i++)
            {
                Vector3 scale = i % 2 == 0 ? new Vector3(5.6f, 1f, 1.2f) : new Vector3(1.2f, 1f, 5.6f);
                CreateCube("Street Cover Barrier", coverPositions[i], scale, i % 2 == 0 ? neonCyanMaterial : neonMagentaMaterial, true);
            }

            CreateCarBlockout(new Vector3(-17f, 0.45f, -36f), Quaternion.Euler(0f, 90f, 0f), neonMagentaMaterial);
            CreateCarBlockout(new Vector3(19f, 0.45f, 36f), Quaternion.Euler(0f, -90f, 0f), neonCyanMaterial);
            CreateCarBlockout(new Vector3(36f, 0.45f, -18f), Quaternion.identity, neonCyanMaterial);
            CreateCarBlockout(new Vector3(-36f, 0.45f, 18f), Quaternion.identity, neonMagentaMaterial);
        }

        private void CreateCarBlockout(Vector3 position, Quaternion rotation, Material accentMaterial)
        {
            GameObject car = CreateCube("Parked Hover Car", position, new Vector3(4.2f, 0.9f, 2.1f), buildingMaterial, true);
            car.transform.localRotation = rotation;

            GameObject stripe = CreateCube("Car Neon Stripe", position + Vector3.up * 0.52f, new Vector3(4.4f, 0.12f, 0.18f), accentMaterial, false);
            stripe.transform.localRotation = rotation;
            RemoveCollider(stripe);
        }

        private void CreateElevatedCombatSpaces()
        {
            CreateCombatDeck(new Vector3(23f, 1.2f, -23f), Quaternion.Euler(0f, 0f, 0f), neonCyanMaterial);
            CreateCombatDeck(new Vector3(-23f, 1.2f, 23f), Quaternion.Euler(0f, 180f, 0f), neonMagentaMaterial);
        }

        private void CreateCombatDeck(Vector3 position, Quaternion rotation, Material accent)
        {
            GameObject deck = CreateCube("Low Rooftop Combat Deck", position, new Vector3(13f, 0.35f, 9f), buildingMaterial, true);
            deck.transform.localRotation = rotation;

            GameObject ramp = CreateCube("Rooftop Ramp", position + rotation * new Vector3(0f, -0.45f, -7.2f), new Vector3(4f, 0.28f, 11f), buildingMaterial, true);
            ramp.transform.localRotation = rotation * Quaternion.Euler(-8f, 0f, 0f);

            CreateCube("Deck Neon Rail Left", position + rotation * new Vector3(-6.1f, 0.45f, 0f), new Vector3(0.25f, 0.55f, 8.8f), accent, true);
            CreateCube("Deck Neon Rail Right", position + rotation * new Vector3(6.1f, 0.45f, 0f), new Vector3(0.25f, 0.55f, 8.8f), accent, true);
        }

        private void CreateLandmarks()
        {
            CreateArcadeGate(new Vector3(-36f, 2.8f, 0f), Quaternion.Euler(0f, 90f, 0f), neonMagentaMaterial);
            CreateArcadeGate(new Vector3(36f, 2.8f, 0f), Quaternion.Euler(0f, -90f, 0f), neonCyanMaterial);

            CreateCube("Metro Platform North", new Vector3(0f, 0.35f, 47f), new Vector3(24f, 0.7f, 3.2f), buildingMaterial, true);
            CreateCube("Metro Platform South", new Vector3(0f, 0.35f, -47f), new Vector3(24f, 0.7f, 3.2f), buildingMaterial, true);
            CreateCube("Metro Neon Strip North", new Vector3(0f, 0.82f, 47f), new Vector3(24.4f, 0.14f, 0.18f), neonCyanMaterial, false);
            CreateCube("Metro Neon Strip South", new Vector3(0f, 0.82f, -47f), new Vector3(24.4f, 0.14f, 0.18f), neonMagentaMaterial, false);
        }

        private void CreateMapBoundary()
        {
            float half = MapLength * 0.66f;
            float wallHeight = 7f;
            float thickness = 1.2f;
            Material material = boundaryMaterial != null ? boundaryMaterial : neonCyanMaterial;

            CreateCube("Digital Boundary North", new Vector3(0f, wallHeight * 0.5f, half), new Vector3(half * 2f, wallHeight, thickness), material, true);
            CreateCube("Digital Boundary South", new Vector3(0f, wallHeight * 0.5f, -half), new Vector3(half * 2f, wallHeight, thickness), material, true);
            CreateCube("Digital Boundary East", new Vector3(half, wallHeight * 0.5f, 0f), new Vector3(thickness, wallHeight, half * 2f), material, true);
            CreateCube("Digital Boundary West", new Vector3(-half, wallHeight * 0.5f, 0f), new Vector3(thickness, wallHeight, half * 2f), material, true);

            for (int i = -5; i <= 5; i++)
            {
                float offset = i * 14f;
                CreateCube("Boundary Pulse North", new Vector3(offset, wallHeight + 0.35f, half - 0.65f), new Vector3(5f, 0.22f, 0.2f), i % 2 == 0 ? neonCyanMaterial : neonMagentaMaterial, false);
                CreateCube("Boundary Pulse South", new Vector3(offset, wallHeight + 0.35f, -half + 0.65f), new Vector3(5f, 0.22f, 0.2f), i % 2 == 0 ? neonMagentaMaterial : neonCyanMaterial, false);
                CreateCube("Boundary Pulse East", new Vector3(half - 0.65f, wallHeight + 0.35f, offset), new Vector3(0.2f, 0.22f, 5f), i % 2 == 0 ? neonCyanMaterial : neonMagentaMaterial, false);
                CreateCube("Boundary Pulse West", new Vector3(-half + 0.65f, wallHeight + 0.35f, offset), new Vector3(0.2f, 0.22f, 5f), i % 2 == 0 ? neonMagentaMaterial : neonCyanMaterial, false);
            }
        }

        private void CreateAtmosphereLights()
        {
            CreatePointLight("Central Cyan Glow", new Vector3(0f, 7f, 0f), new Color(0f, 0.9f, 1f), 2.8f, 34f);
            CreatePointLight("Arcade Magenta Glow", new Vector3(-36f, 5f, 0f), new Color(1f, 0f, 0.85f), 2.1f, 24f);
            CreatePointLight("Arcade Cyan Glow", new Vector3(36f, 5f, 0f), new Color(0f, 0.85f, 1f), 2.1f, 24f);
            CreatePointLight("Metro North Glow", new Vector3(0f, 4f, 47f), new Color(0f, 0.85f, 1f), 1.8f, 22f);
            CreatePointLight("Metro South Glow", new Vector3(0f, 4f, -47f), new Color(1f, 0f, 0.85f), 1.8f, 22f);
        }

        private void CreatePointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.SetParent(transform);
            lightObject.transform.localPosition = position;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
        }

        private void CreateArcadeGate(Vector3 position, Quaternion rotation, Material material)
        {
            GameObject left = CreateCube("Arcade Gate Pillar", position + rotation * new Vector3(-3.2f, 0f, 0f), new Vector3(0.8f, 5.6f, 0.8f), material, true);
            GameObject right = CreateCube("Arcade Gate Pillar", position + rotation * new Vector3(3.2f, 0f, 0f), new Vector3(0.8f, 5.6f, 0.8f), material, true);
            GameObject top = CreateCube("Arcade Gate Header", position + Vector3.up * 2.5f, new Vector3(7.2f, 0.8f, 0.8f), material, true);
            left.transform.localRotation = rotation;
            right.transform.localRotation = rotation;
            top.transform.localRotation = rotation;
        }

        private GameObject CreateCube(string name, Vector3 position, Vector3 scale, Material material, bool keepCollider)
        {
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.name = name;
            target.transform.SetParent(transform);
            target.transform.localPosition = position;
            target.transform.localScale = scale;
            ApplyMaterial(target, material);

            if (!keepCollider)
            {
                RemoveCollider(target);
            }

            return target;
        }

        private static void RemoveCollider(GameObject target)
        {
            Collider collider = target.GetComponent<Collider>();
            if (collider == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(collider);
            }
            else
            {
                DestroyImmediate(collider);
            }
        }

        private static void ApplyMaterial(GameObject target, Material material)
        {
            if (material == null)
            {
                return;
            }

            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
