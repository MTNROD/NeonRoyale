using System.IO;
using System.Collections.Generic;
using NeonRoyale.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRoyale.EditorTools
{
    public static class BlasterWorldPrefabBuilder
    {
        private const string ModelPath = "Assets/Resources/Items/World/Blaster/NR_Item_NeonBlaster_Physical.fbx";
        private const string WorldRootFolder = "Assets/Resources/Items/World";
        private const string BlasterFolder = WorldRootFolder + "/Blaster";
        private const string VisualsFolder = BlasterFolder + "/Visuals";
        private const string PickupsFolder = BlasterFolder + "/Pickups";
        private const string MaterialsFolder = BlasterFolder + "/Materials";
        private const string SubstanceDocMapsFolder = "Assets/ArtSource/Items/NeonBlaster3D/Substance/Exports/UnityDocMaps";
        private const string SubstanceVisibleMapsFolder = "Assets/ArtSource/Items/NeonBlaster3D/Substance/Exports/UnityURP";
        private const string SubstancePolishedDocMapsFolder = "Assets/ArtSource/Items/NeonBlaster3D/Substance/Exports/UnityPolishedDocMaps";
        private const string SubstancePolishedVisibleMapsFolder = "Assets/ArtSource/Items/NeonBlaster3D/Substance/Exports/UnityPolished";
        private const string SoftParticleTexturePath = MaterialsFolder + "/NR_Blaster_SoftSpark.png";
        private const string ProjectilePrefabPath = "Assets/Prefabs/Combat/EnergyProjectile.prefab";
        private const string MuzzleFlashPrefabPath = "Assets/Prefabs/Combat/MuzzleFlash.prefab";
        private const float WorldTargetLength = 1.08f;
        private const float EquippedTargetLength = WeaponVisualController.EquippedVisualLengthMeters;
        private const float WorldBottomHeight = 0.22f;
        private const float EquippedBottomHeight = -0.08f;
        private const float PickupVisualScale = 0.62f;
        private const float PickupTriggerRadius = 0.86f;
        private static readonly Quaternion ModelUnityRotation = Quaternion.Euler(-90f, 180f, 0f);

        [InitializeOnLoadMethod]
        private static void QueueOpenEditorBuildIfMissing()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += TryOpenEditorBuildIfMissing;
        }

        private static void TryOpenEditorBuildIfMissing()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryOpenEditorBuildIfMissing;
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(GetRarityVisualPath(LootRarity.Legendary)) != null
                && HasSubstanceMaterialMaps())
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<Object>(ModelPath) == null)
            {
                return;
            }

            BuildBlasterRarityPrefabs();
        }

        [MenuItem("Neon Royale/Items/Build Blaster 3D Rarity Prefabs")]
        public static void BuildBlasterRarityPrefabs()
        {
            EnsureFolders();
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (modelAsset == null)
            {
                Debug.LogError("Neon Blaster model was not found or could not be imported: " + ModelPath);
                return;
            }

            CreateEquippedVisualPrefab(modelAsset);

            RarityConfig[] configs = CreateRarityConfigs();
            for (int i = 0; i < configs.Length; i++)
            {
                RarityConfig config = configs[i];
                GameObject visualPrefab = CreateRarityVisualPrefab(config, modelAsset);
                CreatePickupPrefab(config, visualPrefab);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built Neon Blaster equipped visual, rarity visuals, pickup prefabs, and materials.");
        }

        public static void EnsureBlasterPrefabs()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(GetRarityVisualPath(LootRarity.Legendary)) == null
                || !HasSubstanceMaterialMaps())
            {
                BuildBlasterRarityPrefabs();
            }
        }

        public static GameObject LoadEquippedVisualPrefab()
        {
            EnsureBlasterPrefabs();
            return AssetDatabase.LoadAssetAtPath<GameObject>(VisualsFolder + "/NR_Item_NeonBlaster_EquippedVisual.prefab");
        }

        public static GameObject LoadRarityVisualPrefab(LootRarity rarity)
        {
            EnsureBlasterPrefabs();
            return AssetDatabase.LoadAssetAtPath<GameObject>(GetRarityVisualPath(rarity));
        }

        public static string GetPickupPrefabPath(LootRarity rarity)
        {
            return PickupsFolder + "/NR_Pickup_NeonBlaster_" + GetRarityName(rarity) + ".prefab";
        }

        private static string GetRarityVisualPath(LootRarity rarity)
        {
            return VisualsFolder + "/NR_Item_NeonBlaster_" + GetRarityName(rarity) + "Visual.prefab";
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Resources", "Items");
            EnsureFolder("Assets/Resources/Items", "World");
            EnsureFolder(WorldRootFolder, "Blaster");
            EnsureFolder(BlasterFolder, "Visuals");
            EnsureFolder(BlasterFolder, "Pickups");
            EnsureFolder(BlasterFolder, "Materials");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static void CreateEquippedVisualPrefab(GameObject modelAsset)
        {
            GameObject root = new GameObject("NR_Item_NeonBlaster_EquippedVisual");
            List<Renderer> glowRenderers = new List<Renderer>();
            AddModelInstance(root.transform, modelAsset, EquippedTargetLength, EquippedBottomHeight, true, CreateRarityConfigs()[0], glowRenderers);
            BlasterRarityVisual rarityVisual = root.AddComponent<BlasterRarityVisual>();
            RarityConfig common = CreateRarityConfigs()[0];
            rarityVisual.Configure(common.Rarity, common.Color, common.EmissionIntensity, common.PulseAmplitude, common.PulseSpeed, 0f, glowRenderers.ToArray(), null, null);
            SavePrefabAndCleanup(root, VisualsFolder + "/NR_Item_NeonBlaster_EquippedVisual.prefab");
        }

        private static GameObject CreateRarityVisualPrefab(RarityConfig config, GameObject modelAsset)
        {
            GameObject root = new GameObject("NR_Item_NeonBlaster_" + config.Name + "Visual");
            List<Renderer> glowRenderers = new List<Renderer>();
            List<Renderer> accentRenderers = new List<Renderer>();
            List<Transform> rotatingLayers = new List<Transform>();
            List<Transform> pulsingAccents = new List<Transform>();
            AddModelInstance(root.transform, modelAsset, WorldTargetLength, WorldBottomHeight, true, config, glowRenderers);

            Material auraMaterial = CreateOrUpdateGlowMaterial(config, "Aura", GetRarityAuraAlpha(config.Rarity), true);
            Material particleMaterial = CreateOrUpdateParticleMaterial(config);
            CreateRarityHologram(root.transform, config, auraMaterial, glowRenderers, rotatingLayers, pulsingAccents, accentRenderers);
            Light auraLight = CreateAuraLight(root.transform, config);
            ParticleSystem particles = CreateParticles(root.transform, particleMaterial, config);

            BlasterRarityVisual rarityVisual = root.AddComponent<BlasterRarityVisual>();
            rarityVisual.Configure(
                config.Rarity,
                config.Color,
                config.EmissionIntensity,
                config.PulseAmplitude,
                config.PulseSpeed,
                config.ParticleRate,
                glowRenderers.ToArray(),
                auraLight,
                particles,
                rotatingLayers.ToArray(),
                pulsingAccents.ToArray(),
                accentRenderers.ToArray());

            string path = GetRarityVisualPath(config.Rarity);
            return SavePrefabAndCleanup(root, path);
        }

        private static void AddModelInstance(
            Transform parent,
            GameObject modelAsset,
            float targetLength,
            float bottomHeight,
            bool centerModel,
            RarityConfig config,
            List<Renderer> glowRenderers)
        {
            GameObject model = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
            if (model == null)
            {
                model = Object.Instantiate(modelAsset);
            }

            model.name = "Model_NR_Item_NeonBlaster_Physical";
            model.transform.SetParent(parent);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = ModelUnityRotation;
            NormalizeModelTransform(model, targetLength, bottomHeight, centerModel);
            RemoveImportedColliders(model);
            ApplyBlasterMaterials(model, config, glowRenderers);
        }

        private static void NormalizeModelTransform(GameObject model, float targetLength, float bottomHeight, bool centerModel)
        {
            model.transform.localScale = Vector3.one;
            model.transform.localPosition = Vector3.zero;

            if (TryCalculateRendererBounds(model, out Bounds bounds))
            {
                float length = Mathf.Max(bounds.size.x, bounds.size.z);
                if (length > 0.001f)
                {
                    model.transform.localScale = Vector3.one * (targetLength / length);
                }
            }

            if (TryCalculateRendererBounds(model, out bounds))
            {
                Vector3 localPosition = model.transform.localPosition;
                if (centerModel)
                {
                    localPosition.x -= bounds.center.x;
                    localPosition.z -= bounds.center.z;
                }

                localPosition.y += bottomHeight - bounds.min.y;
                model.transform.localPosition = localPosition;
            }
        }

        private static bool TryCalculateRendererBounds(GameObject root, out Bounds bounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            bounds = new Bounds(root.transform.position, Vector3.zero);
            bool hasBounds = false;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return hasBounds;
        }

        private static void ApplyBlasterMaterials(GameObject model, RarityConfig config, List<Renderer> glowRenderers)
        {
            Material dark = CreateOrUpdateOpaqueMaterial("NR_Blaster_DarkGunmetal", "NR_BLS_DarkGunmetal", new Color(0.018f, 0.018f, 0.028f), Color.black, 0.86f, 0.34f);
            Material graphite = CreateOrUpdateOpaqueMaterial("NR_Blaster_GraphitePanels", "NR_BLS_GraphitePanels", new Color(0.075f, 0.07f, 0.1f), Color.black, 0.65f, 0.42f);
            Material steel = CreateOrUpdateOpaqueMaterial("NR_Blaster_CutEdgeSteel", "NR_BLS_CutEdgeSteel", new Color(0.32f, 0.31f, 0.36f), Color.black, 0.78f, 0.3f);
            Material rubber = CreateOrUpdateOpaqueMaterial("NR_Blaster_RibbedGripRubber", "NR_BLS_RibbedGripRubber", new Color(0.018f, 0.018f, 0.024f), Color.black, 0.05f, 0.72f);
            Material glowCyan = CreateOrUpdateGlowMaterial(config, "GlowCyan", 1f, false, "NR_BLS_Emission_Cyan", new Color(0f, 0.85f, 1f), 2.55f);
            Material glowMagenta = CreateOrUpdateGlowMaterial(config, "GlowMagenta", 1f, false, "NR_BLS_Emission_Magenta", new Color(1f, 0f, 0.85f), 2.85f);
            Material glass = CreateOrUpdateGlowMaterial(config, "Glass", 0.48f, true, "NR_BLS_EnergyGlass_Magenta", new Color(1f, 0f, 0.85f), 2.25f);

            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Material[] materials = renderer.sharedMaterials;
                for (int j = 0; j < materials.Length; j++)
                {
                    string materialName = materials[j] != null ? materials[j].name.ToLowerInvariant() : string.Empty;
                    if (materialName.Contains("glass") || materialName.Contains("energy"))
                    {
                        materials[j] = glass;
                    }
                    else if (materialName.Contains("cyan"))
                    {
                        materials[j] = glowCyan;
                    }
                    else if (materialName.Contains("emission") || materialName.Contains("magenta") || materialName.Contains("triangle"))
                    {
                        materials[j] = glowMagenta;
                    }
                    else if (materialName.Contains("cutedge") || materialName.Contains("steel") || materialName.Contains("screw"))
                    {
                        materials[j] = steel;
                    }
                    else if (materialName.Contains("rubber") || materialName.Contains("grip"))
                    {
                        materials[j] = rubber;
                    }
                    else if (materialName.Contains("graphite") || materialName.Contains("panel"))
                    {
                        materials[j] = graphite;
                    }
                    else
                    {
                        materials[j] = dark;
                    }
                }

                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }

        private static void AddUnique(List<Renderer> renderers, Renderer renderer)
        {
            if (renderer != null && !renderers.Contains(renderer))
            {
                renderers.Add(renderer);
            }
        }

        private static void CreateGlowBar(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material, List<Renderer> renderers)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = name;
            bar.transform.SetParent(parent);
            bar.transform.localPosition = localPosition;
            bar.transform.localRotation = Quaternion.identity;
            bar.transform.localScale = localScale;
            Object.DestroyImmediate(bar.GetComponent<BoxCollider>());

            MeshRenderer renderer = bar.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderers.Add(renderer);
        }

        private static void CreateRarityHologram(
            Transform parent,
            RarityConfig config,
            Material material,
            List<Renderer> renderers,
            List<Transform> rotatingLayers,
            List<Transform> pulsingAccents,
            List<Renderer> accentRenderers)
        {
            float y = 0.145f;
            float radius = config.Rarity == LootRarity.Legendary ? 0.76f : config.Rarity == LootRarity.Epic ? 0.70f : config.Rarity == LootRarity.Rare ? 0.64f : 0.58f;
            float thickness = config.Rarity == LootRarity.Legendary ? 0.022f : config.Rarity == LootRarity.Epic ? 0.020f : 0.016f;

            Transform coreLayer = CreateHologramLayer(parent, "Rarity Hex Core Layer");
            CreateHexFrame(coreLayer, "Rarity Hex Core", y, radius, thickness, material, renderers);
            rotatingLayers.Add(coreLayer);

            CreateRarityPips(parent, config, material, renderers, rotatingLayers, pulsingAccents, accentRenderers, radius, y, thickness);

            if (config.Rarity == LootRarity.Rare || config.Rarity == LootRarity.Epic || config.Rarity == LootRarity.Legendary)
            {
                Transform scanLayer = CreateHologramLayer(parent, "Rarity Scan Layer");
                CreateRarityArc(scanLayer, "Rarity Scan Arc A", y + 0.012f, radius * 0.74f, -28f, 88f, 7, thickness * 0.72f, material, renderers);
                CreateRarityArc(scanLayer, "Rarity Scan Arc B", y + 0.018f, radius * 0.91f, 153f, 244f, 6, thickness * 0.62f, material, renderers);
                rotatingLayers.Add(scanLayer);
            }

            if (config.Rarity == LootRarity.Epic || config.Rarity == LootRarity.Legendary)
            {
                Transform burstLayer = CreateHologramLayer(parent, "Rarity Burst Layer");
                CreateRarityArc(burstLayer, "Rarity Energy Burst Inner", y + 0.024f, radius * 0.58f, 24f, 332f, 14, thickness * 0.5f, material, renderers);
                CreateRadialFlares(burstLayer, "Rarity Burst Ray", y + 0.036f, radius * 0.84f, radius * 1.02f, 8, thickness * 0.48f, material, renderers);
                rotatingLayers.Add(burstLayer);
            }

            if (config.Rarity == LootRarity.Legendary)
            {
                Transform legendaryLayer = CreateHologramLayer(parent, "Rarity Legendary Crown Layer");
                CreateHexFrame(legendaryLayer, "Rarity Hex Legendary Outer", y + 0.034f, radius + 0.065f, thickness * 0.7f, material, renderers);
                CreateRadialFlares(legendaryLayer, "Rarity Legendary Star", y + 0.055f, radius * 0.96f, radius * 1.14f, 12, thickness * 0.58f, material, renderers);
                rotatingLayers.Add(legendaryLayer);
            }
        }

        private static Transform CreateHologramLayer(Transform parent, string name)
        {
            GameObject layer = new GameObject(name);
            layer.transform.SetParent(parent);
            layer.transform.localPosition = Vector3.zero;
            layer.transform.localRotation = Quaternion.identity;
            layer.transform.localScale = Vector3.one;
            return layer.transform;
        }

        private static void CreateRarityPips(
            Transform parent,
            RarityConfig config,
            Material material,
            List<Renderer> renderers,
            List<Transform> rotatingLayers,
            List<Transform> pulsingAccents,
            List<Renderer> accentRenderers,
            float radius,
            float y,
            float thickness)
        {
            int count = config.Rarity == LootRarity.Legendary ? 12 : config.Rarity == LootRarity.Epic ? 8 : config.Rarity == LootRarity.Rare ? 5 : 3;
            float pipRadius = radius + (config.Rarity == LootRarity.Legendary ? 0.18f : config.Rarity == LootRarity.Epic ? 0.13f : config.Rarity == LootRarity.Rare ? 0.095f : 0.06f);
            float height = config.Rarity == LootRarity.Legendary ? 0.11f : config.Rarity == LootRarity.Epic ? 0.085f : config.Rarity == LootRarity.Rare ? 0.062f : 0.036f;
            float width = config.Rarity == LootRarity.Legendary ? thickness * 0.72f : thickness * 0.62f;
            float depth = config.Rarity == LootRarity.Legendary ? thickness * 1.55f : config.Rarity == LootRarity.Epic ? thickness * 1.38f : thickness * 1.18f;
            float angleOffset = config.Rarity == LootRarity.Legendary ? 0f : config.Rarity == LootRarity.Epic ? 11f : 24f;

            Transform pipLayer = CreateHologramLayer(parent, "Rarity Accent Pips Layer");
            rotatingLayers.Add(pipLayer);
            for (int i = 0; i < count; i++)
            {
                float angle = (360f / count) * i + angleOffset;
                float heightScale = (config.Rarity == LootRarity.Legendary && i % 3 == 0) ? 1.16f : (i & 1) == 0 ? 1f : 0.78f;
                MeshRenderer pipRenderer = CreateRarityPip(
                    pipLayer,
                    "Rarity Accent Pip " + (i + 1),
                    angle,
                    pipRadius,
                    y + 0.010f,
                    height * heightScale,
                    width,
                    depth,
                    material);

                renderers.Add(pipRenderer);
                accentRenderers.Add(pipRenderer);
                pulsingAccents.Add(pipRenderer.transform);
            }
        }

        private static MeshRenderer CreateRarityPip(
            Transform parent,
            string name,
            float angle,
            float radius,
            float baseY,
            float height,
            float width,
            float depth,
            Material material)
        {
            GameObject pip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pip.name = name;
            pip.transform.SetParent(parent);
            pip.transform.localPosition = PointOnCircle(radius, baseY + height * 0.5f, angle);
            pip.transform.localRotation = Quaternion.Euler(0f, -angle, 0f) * Quaternion.Euler(0f, 0f, 6f);
            pip.transform.localScale = new Vector3(width, height, depth);
            Object.DestroyImmediate(pip.GetComponent<BoxCollider>());

            MeshRenderer renderer = pip.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static void CreateHexFrame(Transform parent, string name, float y, float radius, float thickness, Material material, List<Renderer> renderers)
        {
            Vector3[] points = new Vector3[6];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = Mathf.Deg2Rad * (30f + 60f * i);
                points[i] = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
            }

            for (int i = 0; i < points.Length; i++)
            {
                CreateGlowSegment(parent, name + " " + (i + 1), points[i], points[(i + 1) % points.Length], thickness, material, renderers);
            }
        }

        private static void CreateRarityArc(Transform parent, string name, float y, float radius, float startDegrees, float endDegrees, int segments, float thickness, Material material, List<Renderer> renderers)
        {
            Vector3 previous = PointOnCircle(radius, y, startDegrees);
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                float angle = Mathf.Lerp(startDegrees, endDegrees, t);
                Vector3 next = PointOnCircle(radius, y, angle);
                CreateGlowSegment(parent, name + " " + i, previous, next, thickness, material, renderers);
                previous = next;
            }
        }

        private static void CreateRadialFlares(Transform parent, string name, float y, float innerRadius, float outerRadius, int count, float thickness, Material material, List<Renderer> renderers)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (360f / count) * i + 15f;
                CreateGlowSegment(parent, name + " " + (i + 1), PointOnCircle(innerRadius, y, angle), PointOnCircle(outerRadius, y, angle), thickness, material, renderers);
            }
        }

        private static Vector3 PointOnCircle(float radius, float y, float degrees)
        {
            float angle = Mathf.Deg2Rad * degrees;
            return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
        }

        private static void CreateGlowSegment(Transform parent, string name, Vector3 start, Vector3 end, float thickness, Material material, List<Renderer> renderers)
        {
            Vector3 delta = end - start;
            if (delta.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.name = name;
            segment.transform.SetParent(parent);
            segment.transform.localPosition = (start + end) * 0.5f;
            segment.transform.localRotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            segment.transform.localScale = new Vector3(thickness, thickness, delta.magnitude);
            Object.DestroyImmediate(segment.GetComponent<BoxCollider>());

            MeshRenderer renderer = segment.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderers.Add(renderer);
        }

        private static Light CreateAuraLight(Transform parent, RarityConfig config)
        {
            GameObject lightObject = new GameObject("Rarity Blaster Light");
            lightObject.transform.SetParent(parent);
            lightObject.transform.localPosition = new Vector3(0f, 0.52f, 0f);

            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = config.Color;
            light.intensity = config.EmissionIntensity * 0.32f;
            light.range = config.LightRange * 0.72f;
            light.shadows = LightShadows.None;
            return light;
        }

        private static ParticleSystem CreateParticles(Transform parent, Material material, RarityConfig config)
        {
            GameObject particleObject = new GameObject("Rarity Blaster Sparks");
            particleObject.transform.SetParent(parent);
            particleObject.transform.localPosition = new Vector3(0f, 0.28f, 0f);

            ParticleSystem particles = particleObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = config.ParticleRate > 0.01f;
            main.prewarm = config.ParticleRate > 0.01f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = config.Rarity == LootRarity.Legendary ? 160 : config.Rarity == LootRarity.Epic ? 112 : config.Rarity == LootRarity.Rare ? 76 : 38;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.36f, config.Rarity == LootRarity.Legendary ? 1.08f : config.Rarity == LootRarity.Epic ? 0.94f : config.Rarity == LootRarity.Rare ? 0.82f : 0.68f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, config.Rarity == LootRarity.Legendary ? 0.34f : config.Rarity == LootRarity.Epic ? 0.29f : config.Rarity == LootRarity.Rare ? 0.24f : 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.010f, config.Rarity == LootRarity.Legendary ? 0.040f : config.Rarity == LootRarity.Epic ? 0.034f : config.Rarity == LootRarity.Rare ? 0.028f : 0.022f);
            main.startColor = new ParticleSystem.MinMaxGradient(config.Color, Color.Lerp(config.Color, Color.white, 0.72f));

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = config.ParticleRate;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = config.Rarity == LootRarity.Legendary ? 0.88f : config.Rarity == LootRarity.Epic ? 0.78f : config.Rarity == LootRarity.Rare ? 0.68f : 0.56f;
            shape.radiusThickness = config.Rarity == LootRarity.Legendary ? 0.34f : 0.24f;

            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.04f, 0.18f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = config.ParticleRate > 0.01f;
            noise.strength = config.Rarity == LootRarity.Legendary ? 0.085f : config.Rarity == LootRarity.Epic ? 0.064f : config.Rarity == LootRarity.Rare ? 0.044f : 0.026f;
            noise.frequency = 0.72f;
            noise.scrollSpeed = 0.18f;

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particles.sizeOverLifetime;
            sizeOverLifetime.enabled = config.ParticleRate > 0.01f;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(
                    new Keyframe(0f, 0.32f),
                    new Keyframe(0.28f, 1f),
                    new Keyframe(1f, 0f)));

            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;

            if (config.ParticleRate <= 0.01f)
            {
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            return particles;
        }

        private static GameObject CreatePickupPrefab(RarityConfig config, GameObject visualPrefab)
        {
            GameObject root = new GameObject("NR_Pickup_NeonBlaster_" + config.Name);

            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = PickupTriggerRadius;

            GameObject visualRoot = PrefabUtility.InstantiatePrefab(visualPrefab) as GameObject;
            if (visualRoot == null)
            {
                visualRoot = Object.Instantiate(visualPrefab);
            }

            visualRoot.name = "Visual Root";
            visualRoot.transform.SetParent(root.transform);
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
            visualRoot.transform.localScale = Vector3.one * PickupVisualScale;

            Light pickupLight = visualRoot.GetComponentInChildren<Light>(true);
            Projectile projectilePrefab = AssetDatabase.LoadAssetAtPath<Projectile>(ProjectilePrefabPath);
            GameObject muzzleFlashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MuzzleFlashPrefabPath);
            WeaponPickup pickup = root.AddComponent<WeaponPickup>();
            SerializedObject serializedPickup = new SerializedObject(pickup);
            serializedPickup.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
            serializedPickup.FindProperty("muzzleFlashPrefab").objectReferenceValue = muzzleFlashPrefab;
            serializedPickup.FindProperty("rarity").enumValueIndex = (int)config.Rarity;
            serializedPickup.FindProperty("visualRoot").objectReferenceValue = visualRoot;
            serializedPickup.FindProperty("pickupLight").objectReferenceValue = pickupLight;
            serializedPickup.FindProperty("respawnDelay").floatValue = 18f;
            serializedPickup.FindProperty("rotateSpeed").floatValue = 80f;
            serializedPickup.FindProperty("bobHeight").floatValue = 0.1f;
            serializedPickup.FindProperty("bobSpeed").floatValue = 2.4f;
            serializedPickup.ApplyModifiedPropertiesWithoutUndo();

            return SavePrefabAndCleanup(root, GetPickupPrefabPath(config.Rarity));
        }

        private static GameObject SavePrefabAndCleanup(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Material CreateOrUpdateOpaqueMaterial(string name, string textureSet, Color baseColor, Color emission, float metallic, float roughness)
        {
            string path = MaterialsFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Standard");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.SetColor("_EmissionColor", emission);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", Mathf.Clamp01(1f - roughness));
            bool hasSubstanceColor = ApplySubstanceTextures(material, textureSet);
            material.SetColor("_Color", hasSubstanceColor ? Color.white : baseColor);
            if (emission.maxColorComponent > 0f)
            {
                material.EnableKeyword("_EMISSION");
            }
            else
            {
                material.DisableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static bool ApplySubstanceTextures(Material material, string textureSet)
        {
            if (material == null || string.IsNullOrEmpty(textureSet))
            {
                return false;
            }

            Texture2D baseColor = LoadPreferredSubstanceTexture(SubstancePolishedVisibleMapsFolder, SubstanceVisibleMapsFolder, textureSet, "2D_View", false, true);
            if (baseColor == null)
            {
                baseColor = LoadSubstanceTexture(SubstanceDocMapsFolder, textureSet, "Base_color", false, true);
            }

            Texture2D normal = LoadPreferredSubstanceTexture(SubstancePolishedDocMapsFolder, SubstanceDocMapsFolder, textureSet, "Normal_OpenGL", true, false);
            Texture2D ao = LoadPreferredSubstanceTexture(SubstancePolishedDocMapsFolder, SubstanceDocMapsFolder, textureSet, "Mixed_AO", false, false);
            Texture2D height = LoadPreferredSubstanceTexture(SubstancePolishedDocMapsFolder, SubstanceDocMapsFolder, textureSet, "Height", false, false);
            Texture2D metallicGloss = LoadSubstanceTexture(SubstancePolishedDocMapsFolder, textureSet, "MetallicGloss", false, false);
            Texture2D emissionMask = LoadSubstanceTexture(SubstancePolishedDocMapsFolder, textureSet, "EmissionMask", false, true);

            material.SetTexture("_MainTex", null);
            material.SetTexture("_OcclusionMap", null);
            material.SetTexture("_MetallicGlossMap", null);
            material.SetTexture("_EmissionMap", null);
            if (baseColor != null)
            {
                material.SetTexture("_MainTex", baseColor);
            }

            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", GetNormalScale(textureSet));
                material.EnableKeyword("_NORMALMAP");
            }
            else
            {
                material.SetTexture("_BumpMap", null);
                material.DisableKeyword("_NORMALMAP");
            }

            if (ao != null)
            {
                material.SetTexture("_OcclusionMap", ao);
                material.SetFloat("_OcclusionStrength", GetOcclusionStrength(textureSet));
            }

            if (metallicGloss != null)
            {
                material.SetTexture("_MetallicGlossMap", metallicGloss);
                material.SetFloat("_GlossMapScale", 1f);
                material.SetFloat("_SmoothnessTextureChannel", 0f);
                material.EnableKeyword("_METALLICGLOSSMAP");
            }
            else
            {
                material.DisableKeyword("_METALLICGLOSSMAP");
            }

            if (height != null)
            {
                material.SetTexture("_ParallaxMap", height);
                material.SetFloat("_Parallax", GetParallaxScale(textureSet));
                material.EnableKeyword("_PARALLAXMAP");
            }
            else
            {
                material.SetTexture("_ParallaxMap", null);
                material.DisableKeyword("_PARALLAXMAP");
            }

            if (emissionMask != null)
            {
                material.SetTexture("_EmissionMap", emissionMask);
                material.EnableKeyword("_EMISSION");
            }

            return baseColor != null;
        }

        private static float GetNormalScale(string textureSet)
        {
            if (textureSet.Contains("Emission") || textureSet.Contains("EnergyGlass"))
            {
                return 0.42f;
            }

            if (textureSet.Contains("RibbedGripRubber"))
            {
                return 0.72f;
            }

            if (textureSet.Contains("CutEdgeSteel"))
            {
                return 0.95f;
            }

            return 0.84f;
        }

        private static float GetOcclusionStrength(string textureSet)
        {
            if (textureSet.Contains("Emission") || textureSet.Contains("EnergyGlass"))
            {
                return 0.35f;
            }

            return textureSet.Contains("RibbedGripRubber") ? 0.68f : 0.78f;
        }

        private static float GetParallaxScale(string textureSet)
        {
            if (textureSet.Contains("Emission") || textureSet.Contains("EnergyGlass"))
            {
                return 0.0018f;
            }

            return textureSet.Contains("RibbedGripRubber") ? 0.0035f : 0.0048f;
        }

        private static Texture2D LoadPreferredSubstanceTexture(string primaryFolder, string fallbackFolder, string textureSet, string suffix, bool normalMap, bool srgb)
        {
            Texture2D primary = LoadSubstanceTexture(primaryFolder, textureSet, suffix, normalMap, srgb);
            if (primary != null)
            {
                return primary;
            }

            return LoadSubstanceTexture(fallbackFolder, textureSet, suffix, normalMap, srgb);
        }

        private static Texture2D LoadSubstanceTexture(string folder, string textureSet, string suffix, bool normalMap, bool srgb)
        {
            string assetPath = folder + "/" + textureSet + "_" + suffix + ".png";
            string absolutePath = ToAbsolutePath(assetPath);
            if (!File.Exists(absolutePath))
            {
                return null;
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            }

            if (importer != null)
            {
                bool changed = false;
                TextureImporterType targetType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType != targetType)
                {
                    importer.textureType = targetType;
                    changed = true;
                }

                if (!normalMap && importer.sRGBTexture != srgb)
                {
                    importer.sRGBTexture = srgb;
                    changed = true;
                }

                if (importer.maxTextureSize < 2048)
                {
                    importer.maxTextureSize = 2048;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static bool HasSubstanceMaterialMaps()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialsFolder + "/NR_Blaster_DarkGunmetal.mat");
            return material != null
                && material.GetTexture("_MainTex") != null
                && material.GetTexture("_BumpMap") != null
                && material.GetTexture("_OcclusionMap") != null;
        }

        private static Material CreateOrUpdateGlowMaterial(RarityConfig config, string suffix, float alpha, bool transparent)
        {
            return CreateOrUpdateGlowMaterial(config, suffix, alpha, transparent, null, config.Color);
        }

        private static Material CreateOrUpdateParticleMaterial(RarityConfig config)
        {
            string path = MaterialsFolder + "/NR_Blaster_" + config.Name + "_Particles.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Legacy Shaders/Particles/Additive");
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            Texture2D softSpark = CreateOrLoadSoftParticleTexture();
            if (softSpark != null)
            {
                material.SetTexture("_MainTex", softSpark);
            }

            Color tint = Color.Lerp(config.Color, Color.white, 0.22f);
            tint.a = config.Rarity == LootRarity.Legendary ? 0.62f : config.Rarity == LootRarity.Epic ? 0.54f : config.Rarity == LootRarity.Rare ? 0.46f : 0.34f;
            if (material.HasProperty("_TintColor"))
            {
                material.SetColor("_TintColor", tint);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", tint);
            }

            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", config.Color * Mathf.Max(1f, config.EmissionIntensity));
                material.EnableKeyword("_EMISSION");
            }

            material.renderQueue = (int)RenderQueue.Transparent + 25;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D CreateOrLoadSoftParticleTexture()
        {
            Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(SoftParticleTexturePath);
            if (existing != null)
            {
                return existing;
            }

            const int textureSize = 64;
            Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float u = (x + 0.5f) / textureSize * 2f - 1f;
                    float v = (y + 0.5f) / textureSize * 2f - 1f;
                    float distance = Mathf.Sqrt((u * u) + (v * v));
                    float soft = Mathf.Clamp01(1f - distance);
                    float core = Mathf.Clamp01(1f - distance * 3.2f);
                    float alpha = Mathf.Clamp01((soft * soft * soft * 0.78f) + (core * 0.22f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply(false, false);
            File.WriteAllBytes(ToAbsolutePath(SoftParticleTexturePath), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(SoftParticleTexturePath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(SoftParticleTexturePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(SoftParticleTexturePath);
        }

        private static Material CreateOrUpdateGlowMaterial(RarityConfig config, string suffix, float alpha, bool transparent, string textureSet, Color tint, float baseEmissionIntensity = -1f)
        {
            string path = MaterialsFolder + "/NR_Blaster_" + config.Name + "_" + suffix + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Standard");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            Texture2D visibleTexture = LoadPreferredSubstanceTexture(SubstancePolishedVisibleMapsFolder, SubstanceVisibleMapsFolder, textureSet, "2D_View", false, true);
            bool hasSubstanceMaps = false;
            if (!string.IsNullOrEmpty(textureSet))
            {
                hasSubstanceMaps = ApplySubstanceTextures(material, textureSet);
            }

            if (!hasSubstanceMaps)
            {
                material.SetTexture("_MainTex", visibleTexture);
            }

            Color color = hasSubstanceMaps || visibleTexture != null ? Color.white : tint;
            color.a = alpha;
            material.SetColor("_Color", color);
            float emissionIntensity = baseEmissionIntensity > 0f ? baseEmissionIntensity : config.EmissionIntensity;
            material.SetColor("_EmissionColor", tint * emissionIntensity);
            material.EnableKeyword("_EMISSION");
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Glossiness", suffix == "Glass" ? 0.88f : 0.76f);

            if (transparent)
            {
                material.SetFloat("_Mode", 3f);
                material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)BlendMode.One);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            else
            {
                material.SetFloat("_Mode", 0f);
                material.SetInt("_SrcBlend", (int)BlendMode.One);
                material.SetInt("_DstBlend", (int)BlendMode.Zero);
                material.SetInt("_ZWrite", 1);
                material.DisableKeyword("_ALPHATEST_ON");
                material.DisableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = -1;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static float GetRarityAuraAlpha(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Legendary:
                    return 0.18f;
                case LootRarity.Epic:
                    return 0.15f;
                case LootRarity.Rare:
                    return 0.12f;
                default:
                    return 0.08f;
            }
        }

        private static void RemoveImportedColliders(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Object.DestroyImmediate(colliders[i]);
            }
        }

        private static RarityConfig[] CreateRarityConfigs()
        {
            return new[]
            {
                new RarityConfig(LootRarity.Common, "Common", LootRarityStyle.GetColor(LootRarity.Common), 1.85f, 0.06f, 1.35f, 0f, 3f),
                new RarityConfig(LootRarity.Rare, "Rare", LootRarityStyle.GetColor(LootRarity.Rare), 2.25f, 0.09f, 1.55f, 6f, 3.5f),
                new RarityConfig(LootRarity.Epic, "Epic", LootRarityStyle.GetColor(LootRarity.Epic), 2.65f, 0.13f, 1.85f, 14f, 4.1f),
                new RarityConfig(LootRarity.Legendary, "Legendary", LootRarityStyle.GetColor(LootRarity.Legendary), 3.1f, 0.18f, 2.15f, 26f, 4.8f)
            };
        }

        private static string GetRarityName(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Rare:
                    return "Rare";
                case LootRarity.Epic:
                    return "Epic";
                case LootRarity.Legendary:
                    return "Legendary";
                default:
                    return "Common";
            }
        }

        private static string ToAbsolutePath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath).Replace('/', Path.DirectorySeparatorChar);
        }

        private struct RarityConfig
        {
            public readonly LootRarity Rarity;
            public readonly string Name;
            public readonly Color Color;
            public readonly float EmissionIntensity;
            public readonly float PulseAmplitude;
            public readonly float PulseSpeed;
            public readonly float ParticleRate;
            public readonly float LightRange;

            public RarityConfig(
                LootRarity rarity,
                string name,
                Color color,
                float emissionIntensity,
                float pulseAmplitude,
                float pulseSpeed,
                float particleRate,
                float lightRange)
            {
                Rarity = rarity;
                Name = name;
                Color = color;
                EmissionIntensity = emissionIntensity;
                PulseAmplitude = pulseAmplitude;
                PulseSpeed = pulseSpeed;
                ParticleRate = particleRate;
                LightRange = lightRange;
            }
        }
    }
}
