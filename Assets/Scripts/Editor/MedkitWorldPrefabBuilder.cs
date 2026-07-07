using System.Collections.Generic;
using NeonRoyale.Combat;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRoyale.EditorTools
{
    public static class MedkitWorldPrefabBuilder
    {
        private const string ModelPath = "Assets/ArtSource/Items/Medkit3D/Exports/NR_Item_Medkit_Physical.fbx";
        private const string WorldRootFolder = "Assets/Resources/Items/World";
        private const string MedkitFolder = WorldRootFolder + "/Medkit";
        private const string VisualsFolder = MedkitFolder + "/Visuals";
        private const string PickupsFolder = MedkitFolder + "/Pickups";
        private const string MaterialsFolder = MedkitFolder + "/Materials";
        private const string MeshesFolder = MedkitFolder + "/Meshes";
        private const string DefinitionsRootFolder = "Assets/Resources/Items/Definitions";
        private const string DefinitionsFolder = DefinitionsRootFolder + "/Medkit";
        private const string AuraRingMeshPath = MeshesFolder + "/NR_Medkit_AuraRing.asset";
        private const float TargetModelWidth = 1.42f;
        private const float TargetModelBottomHeight = 0.14f;
        private const float PickupVisualScale = 0.52f;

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

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PickupsFolder + "/NR_Pickup_Medkit_Legendary.prefab") != null)
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<Object>(ModelPath) == null)
            {
                return;
            }

            BuildMedkitRarityPrefabs();
        }

        [MenuItem("Neon Royale/Items/Build Medkit 3D Rarity Prefabs")]
        public static void BuildMedkitRarityPrefabs()
        {
            EnsureFolders();
            AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceUpdate);

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (modelAsset == null)
            {
                Debug.LogError("Medkit model was not found or could not be imported: " + ModelPath);
                return;
            }

            Mesh auraRingMesh = LoadOrCreateAuraRingMesh();
            CreateBaseVisualPrefab(modelAsset);

            RarityConfig[] configs = CreateRarityConfigs();
            for (int i = 0; i < configs.Length; i++)
            {
                RarityConfig config = configs[i];
                Material auraMaterial = CreateOrUpdateGlowMaterial(config, "Aura", config.AuraAlpha);
                Material particleMaterial = CreateOrUpdateGlowMaterial(config, "Particles", 0.75f);
                GameObject visualPrefab = CreateRarityVisualPrefab(config, modelAsset, auraRingMesh, auraMaterial, particleMaterial);
                ItemDefinition itemDefinition = CreateOrUpdateItemDefinition(config, visualPrefab);
                CreatePickupPrefab(config, visualPrefab, itemDefinition);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built medkit base visual, rarity visuals, pickup prefabs, materials, and item definitions.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Resources", "Items");
            EnsureFolder("Assets/Resources/Items", "World");
            EnsureFolder(WorldRootFolder, "Medkit");
            EnsureFolder(MedkitFolder, "Visuals");
            EnsureFolder(MedkitFolder, "Pickups");
            EnsureFolder(MedkitFolder, "Materials");
            EnsureFolder(MedkitFolder, "Meshes");
            EnsureFolder("Assets/Resources/Items", "Definitions");
            EnsureFolder(DefinitionsRootFolder, "Medkit");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static void CreateBaseVisualPrefab(GameObject modelAsset)
        {
            GameObject root = new GameObject("NR_Item_Medkit_BaseVisual");
            AddModelInstance(root.transform, modelAsset);
            SavePrefabAndCleanup(root, VisualsFolder + "/NR_Item_Medkit_BaseVisual.prefab");
        }

        private static GameObject CreateRarityVisualPrefab(
            RarityConfig config,
            GameObject modelAsset,
            Mesh auraRingMesh,
            Material auraMaterial,
            Material particleMaterial)
        {
            GameObject root = new GameObject("NR_Item_Medkit_" + config.Name + "Visual");
            AddModelInstance(root.transform, modelAsset);

            List<Renderer> glowRenderers = new List<Renderer>();
            Transform auraRing = CreateAuraRing(root.transform, auraRingMesh, auraMaterial, glowRenderers);
            CreateGlowBar(root.transform, "Rarity Glow Front", new Vector3(0f, 0.18f, -0.64f), new Vector3(1.34f, 0.025f, 0.045f), auraMaterial, glowRenderers);
            CreateGlowBar(root.transform, "Rarity Glow Back", new Vector3(0f, 0.18f, 0.64f), new Vector3(1.34f, 0.025f, 0.045f), auraMaterial, glowRenderers);
            CreateGlowBar(root.transform, "Rarity Glow Left", new Vector3(-0.86f, 0.18f, 0f), new Vector3(0.045f, 0.025f, 1.16f), auraMaterial, glowRenderers);
            CreateGlowBar(root.transform, "Rarity Glow Right", new Vector3(0.86f, 0.18f, 0f), new Vector3(0.045f, 0.025f, 1.16f), auraMaterial, glowRenderers);

            Light auraLight = CreateAuraLight(root.transform, config);
            ParticleSystem particles = CreateParticles(root.transform, particleMaterial, config);

            MedkitRarityVisual visual = root.AddComponent<MedkitRarityVisual>();
            visual.Configure(
                config.Rarity,
                config.Color,
                config.EmissionIntensity,
                config.PulseAmplitude,
                config.PulseSpeed,
                config.AuraAlpha,
                config.ParticleRate,
                glowRenderers.ToArray(),
                auraLight,
                particles,
                auraRing);

            string path = VisualsFolder + "/NR_Item_Medkit_" + config.Name + "Visual.prefab";
            return SavePrefabAndCleanup(root, path);
        }

        private static void AddModelInstance(Transform parent, GameObject modelAsset)
        {
            GameObject model = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
            if (model == null)
            {
                model = Object.Instantiate(modelAsset);
            }

            model.name = "Model_NR_Item_Medkit_Physical";
            model.transform.SetParent(parent);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            NormalizeModelTransform(model);
        }

        private static void NormalizeModelTransform(GameObject model)
        {
            model.transform.localScale = Vector3.one;
            model.transform.localPosition = Vector3.zero;

            if (TryCalculateRendererBounds(model, out Bounds bounds))
            {
                float width = Mathf.Max(bounds.size.x, bounds.size.z);
                if (width > 0.001f)
                {
                    float scale = TargetModelWidth / width;
                    model.transform.localScale = Vector3.one * scale;
                }
            }

            if (TryCalculateRendererBounds(model, out bounds))
            {
                Vector3 localPosition = model.transform.localPosition;
                localPosition.y += TargetModelBottomHeight - bounds.min.y;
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

        private static Transform CreateAuraRing(Transform parent, Mesh mesh, Material material, List<Renderer> renderers)
        {
            GameObject ring = new GameObject("Rarity Aura Ring");
            ring.transform.SetParent(parent);
            ring.transform.localPosition = new Vector3(0f, 0.055f, 0f);
            ring.transform.localRotation = Quaternion.identity;
            ring.transform.localScale = Vector3.one;

            MeshFilter filter = ring.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = ring.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderers.Add(renderer);
            return ring.transform;
        }

        private static void CreateGlowBar(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            List<Renderer> renderers)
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

        private static Light CreateAuraLight(Transform parent, RarityConfig config)
        {
            GameObject lightObject = new GameObject("Rarity Aura Light");
            lightObject.transform.SetParent(parent);
            lightObject.transform.localPosition = new Vector3(0f, 0.42f, 0f);

            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = config.Color;
            light.intensity = config.EmissionIntensity * 0.55f;
            light.range = config.LightRange;
            light.shadows = LightShadows.None;
            return light;
        }

        private static ParticleSystem CreateParticles(Transform parent, Material material, RarityConfig config)
        {
            GameObject particleObject = new GameObject("Rarity Spark Particles");
            particleObject.transform.SetParent(parent);
            particleObject.transform.localPosition = new Vector3(0f, 0.22f, 0f);

            ParticleSystem particles = particleObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 96;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.075f);
            main.startColor = new ParticleSystem.MinMaxGradient(config.Color, Color.white);

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = config.ParticleRate;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.85f;
            shape.radiusThickness = 0.15f;

            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;

            if (config.ParticleRate <= 0.01f)
            {
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            return particles;
        }

        private static ItemDefinition CreateOrUpdateItemDefinition(RarityConfig config, GameObject visualPrefab)
        {
            string path = DefinitionsFolder + "/NR_ItemDefinition_Medkit_" + config.Name + ".asset";
            ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(item, path);
            }

            string description = "Cura " + Mathf.RoundToInt(config.HealAmount) + " puntos de vida.";
            if (config.InvulnerabilityDuration > 0f)
            {
                description += " Te vuelve invulnerable durante 2.5 segundos.";
            }

            Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Items/Icons/Medkit/NR_Icon_Medkit_" + config.Name + ".jpg");
            item.ConfigureRuntime(
                "utility.medkit." + config.Name.ToLowerInvariant(),
                "Botiquin neon",
                description,
                UtilityPickupType.Medkit,
                config.Rarity,
                "MED",
                new Color(0f, 1f, 0.28f),
                config.Color,
                config.HealAmount,
                0f,
                1f,
                0f,
                1f,
                config.InvulnerabilityDuration);
            item.SetVisualAssets(icon, visualPrefab);
            EditorUtility.SetDirty(item);
            return item;
        }

        private static GameObject CreatePickupPrefab(RarityConfig config, GameObject visualPrefab, ItemDefinition itemDefinition)
        {
            GameObject root = new GameObject("NR_Pickup_Medkit_" + config.Name);

            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.22f, 0f);
            trigger.size = new Vector3(0.98f, 0.58f, 0.78f);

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
            UtilityPickup pickup = root.AddComponent<UtilityPickup>();
            pickup.Configure(itemDefinition, visualRoot, pickupLight);

            SerializedObject serializedPickup = new SerializedObject(pickup);
            serializedPickup.FindProperty("respawnDelay").floatValue = 22f;
            serializedPickup.FindProperty("rotateSpeed").floatValue = 68f;
            serializedPickup.FindProperty("bobHeight").floatValue = 0.08f;
            serializedPickup.FindProperty("bobSpeed").floatValue = 2.25f;
            serializedPickup.ApplyModifiedPropertiesWithoutUndo();

            return SavePrefabAndCleanup(root, PickupsFolder + "/NR_Pickup_Medkit_" + config.Name + ".prefab");
        }

        private static GameObject SavePrefabAndCleanup(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Material CreateOrUpdateGlowMaterial(RarityConfig config, string suffix, float alpha)
        {
            string path = MaterialsFolder + "/NR_Medkit_" + config.Name + "_" + suffix + ".mat";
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

            Color color = config.Color;
            color.a = alpha;
            material.SetColor("_Color", color);
            material.SetColor("_EmissionColor", config.Color * config.EmissionIntensity);
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.One);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.EnableKeyword("_EMISSION");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh LoadOrCreateAuraRingMesh()
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AuraRingMeshPath);
            if (mesh != null)
            {
                return mesh;
            }

            mesh = CreateRingMesh(0.68f, 0.94f, 72);
            mesh.name = "NR_Medkit_AuraRing";
            AssetDatabase.CreateAsset(mesh, AuraRingMeshPath);
            return mesh;
        }

        private static Mesh CreateRingMesh(float innerRadius, float outerRadius, int segments)
        {
            Vector3[] vertices = new Vector3[segments * 2];
            Vector2[] uvs = new Vector2[segments * 2];
            int[] triangles = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float angle = (float)i / segments * Mathf.PI * 2f;
                float sin = Mathf.Sin(angle);
                float cos = Mathf.Cos(angle);
                vertices[i * 2] = new Vector3(cos * innerRadius, 0f, sin * innerRadius);
                vertices[i * 2 + 1] = new Vector3(cos * outerRadius, 0f, sin * outerRadius);
                uvs[i * 2] = new Vector2(0f, (float)i / segments);
                uvs[i * 2 + 1] = new Vector2(1f, (float)i / segments);
            }

            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int triangleIndex = i * 6;
                int inner = i * 2;
                int outer = i * 2 + 1;
                int nextInner = next * 2;
                int nextOuter = next * 2 + 1;
                triangles[triangleIndex] = inner;
                triangles[triangleIndex + 1] = outer;
                triangles[triangleIndex + 2] = nextOuter;
                triangles[triangleIndex + 3] = inner;
                triangles[triangleIndex + 4] = nextOuter;
                triangles[triangleIndex + 5] = nextInner;
            }

            Mesh mesh = new Mesh();
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static RarityConfig[] CreateRarityConfigs()
        {
            return new[]
            {
                new RarityConfig(LootRarity.Common, "Common", FromHex("00E5FF"), 25f, 0f, 0.85f, 0.08f, 1.25f, 0.18f, 0f, 1.55f),
                new RarityConfig(LootRarity.Rare, "Rare", FromHex("39FF14"), 50f, 0f, 1.2f, 0.14f, 1.55f, 0.24f, 3.5f, 2.05f),
                new RarityConfig(LootRarity.Epic, "Epic", FromHex("D000FF"), 75f, 0f, 1.75f, 0.26f, 2.1f, 0.32f, 9.5f, 2.65f),
                new RarityConfig(LootRarity.Legendary, "Legendary", FromHex("FFB000"), 100f, 2.5f, 2.45f, 0.38f, 2.65f, 0.42f, 18f, 3.25f)
            };
        }

        private static Color FromHex(string hex)
        {
            Color color;
            if (ColorUtility.TryParseHtmlString("#" + hex, out color))
            {
                return color;
            }

            return Color.white;
        }

        private struct RarityConfig
        {
            public readonly LootRarity Rarity;
            public readonly string Name;
            public readonly Color Color;
            public readonly float HealAmount;
            public readonly float InvulnerabilityDuration;
            public readonly float EmissionIntensity;
            public readonly float PulseAmplitude;
            public readonly float PulseSpeed;
            public readonly float AuraAlpha;
            public readonly float ParticleRate;
            public readonly float LightRange;

            public RarityConfig(
                LootRarity rarity,
                string name,
                Color color,
                float healAmount,
                float invulnerabilityDuration,
                float emissionIntensity,
                float pulseAmplitude,
                float pulseSpeed,
                float auraAlpha,
                float particleRate,
                float lightRange)
            {
                Rarity = rarity;
                Name = name;
                Color = color;
                HealAmount = healAmount;
                InvulnerabilityDuration = invulnerabilityDuration;
                EmissionIntensity = emissionIntensity;
                PulseAmplitude = pulseAmplitude;
                PulseSpeed = pulseSpeed;
                AuraAlpha = auraAlpha;
                ParticleRate = particleRate;
                LightRange = lightRange;
            }
        }
    }
}
