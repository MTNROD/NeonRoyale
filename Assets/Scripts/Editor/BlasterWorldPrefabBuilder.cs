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
        private const string ProjectilePrefabPath = "Assets/Prefabs/Combat/EnergyProjectile.prefab";
        private const string MuzzleFlashPrefabPath = "Assets/Prefabs/Combat/MuzzleFlash.prefab";
        private const float WorldTargetLength = 1.08f;
        private const float EquippedTargetLength = 1.22f;
        private const float WorldBottomHeight = 0.22f;
        private const float EquippedBottomHeight = -0.08f;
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
            AddModelInstance(root.transform, modelAsset, WorldTargetLength, WorldBottomHeight, true, config, glowRenderers);

            Material glowMaterial = CreateOrUpdateGlowMaterial(config, "Glow", 1f, false);
            Material auraMaterial = CreateOrUpdateGlowMaterial(config, "Aura", 0.42f, true);
            Material particleMaterial = CreateOrUpdateGlowMaterial(config, "Particles", 0.75f, true);
            CreateGlowBar(root.transform, "Rarity Beam Left", new Vector3(-0.62f, 0.18f, 0f), new Vector3(0.04f, 0.025f, 1.05f), auraMaterial, glowRenderers);
            CreateGlowBar(root.transform, "Rarity Beam Right", new Vector3(0.62f, 0.18f, 0f), new Vector3(0.04f, 0.025f, 1.05f), auraMaterial, glowRenderers);
            CreateGlowBar(root.transform, "Rarity Beam Front", new Vector3(0f, 0.18f, 0.56f), new Vector3(1.05f, 0.025f, 0.04f), auraMaterial, glowRenderers);
            CreateGlowBar(root.transform, "Rarity Beam Back", new Vector3(0f, 0.18f, -0.56f), new Vector3(1.05f, 0.025f, 0.04f), auraMaterial, glowRenderers);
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
                particles);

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
            Material glow = CreateOrUpdateGlowMaterial(config, "Glow", 1f, false);
            Material glass = CreateOrUpdateGlowMaterial(config, "Glass", 0.48f, true);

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
                        AddUnique(glowRenderers, renderer);
                    }
                    else if (materialName.Contains("emission") || materialName.Contains("cyan") || materialName.Contains("magenta") || materialName.Contains("triangle"))
                    {
                        materials[j] = glow;
                        AddUnique(glowRenderers, renderer);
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

        private static Light CreateAuraLight(Transform parent, RarityConfig config)
        {
            GameObject lightObject = new GameObject("Rarity Blaster Light");
            lightObject.transform.SetParent(parent);
            lightObject.transform.localPosition = new Vector3(0f, 0.52f, 0f);

            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = config.Color;
            light.intensity = config.EmissionIntensity * 0.65f;
            light.range = config.LightRange;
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
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 72;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.26f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.05f);
            main.startColor = new ParticleSystem.MinMaxGradient(config.Color, Color.white);

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = config.ParticleRate;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.72f;
            shape.radiusThickness = 0.22f;

            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.04f, 0.18f);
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

        private static GameObject CreatePickupPrefab(RarityConfig config, GameObject visualPrefab)
        {
            GameObject root = new GameObject("NR_Pickup_NeonBlaster_" + config.Name);

            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.35f;

            GameObject visualRoot = PrefabUtility.InstantiatePrefab(visualPrefab) as GameObject;
            if (visualRoot == null)
            {
                visualRoot = Object.Instantiate(visualPrefab);
            }

            visualRoot.name = "Visual Root";
            visualRoot.transform.SetParent(root.transform);
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
            visualRoot.transform.localScale = Vector3.one;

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
            serializedPickup.FindProperty("bobHeight").floatValue = 0.18f;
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

            material.SetColor("_Color", baseColor);
            material.SetColor("_EmissionColor", emission);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", Mathf.Clamp01(1f - roughness));
            ApplySubstanceTextures(material, textureSet);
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

        private static void ApplySubstanceTextures(Material material, string textureSet)
        {
            if (material == null || string.IsNullOrEmpty(textureSet))
            {
                return;
            }

            Texture2D baseColor = LoadSubstanceTexture(textureSet, "Base_color", false, true);
            Texture2D normal = LoadSubstanceTexture(textureSet, "Normal_OpenGL", true, false);
            Texture2D ao = LoadSubstanceTexture(textureSet, "Mixed_AO", false, false);
            Texture2D height = LoadSubstanceTexture(textureSet, "Height", false, false);

            material.SetTexture("_MainTex", null);
            material.SetTexture("_OcclusionMap", null);
            if (baseColor != null)
            {
                material.SetTexture("_MainTex", baseColor);
            }

            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", 1f);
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
                material.SetFloat("_OcclusionStrength", 0.72f);
            }

            if (height != null)
            {
                material.SetTexture("_ParallaxMap", height);
                material.SetFloat("_Parallax", 0.006f);
                material.EnableKeyword("_PARALLAXMAP");
            }
            else
            {
                material.SetTexture("_ParallaxMap", null);
                material.DisableKeyword("_PARALLAXMAP");
            }
        }

        private static Texture2D LoadSubstanceTexture(string textureSet, string suffix, bool normalMap, bool srgb)
        {
            string assetPath = SubstanceDocMapsFolder + "/" + textureSet + "_" + suffix + ".png";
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

            Color color = config.Color;
            color.a = alpha;
            material.SetColor("_Color", color);
            material.SetColor("_EmissionColor", config.Color * config.EmissionIntensity);
            material.EnableKeyword("_EMISSION");
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Glossiness", 0.68f);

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
                new RarityConfig(LootRarity.Rare, "Rare", LootRarityStyle.GetColor(LootRarity.Rare), 2.25f, 0.09f, 1.55f, 3.5f, 3.5f),
                new RarityConfig(LootRarity.Epic, "Epic", LootRarityStyle.GetColor(LootRarity.Epic), 2.65f, 0.13f, 1.85f, 8f, 4.1f),
                new RarityConfig(LootRarity.Legendary, "Legendary", LootRarityStyle.GetColor(LootRarity.Legendary), 3.1f, 0.18f, 2.15f, 14f, 4.8f)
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
