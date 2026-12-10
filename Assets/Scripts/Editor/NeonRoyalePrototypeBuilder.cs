using NeonRoyale.Bootstrap;
using NeonRoyale.Combat;
using NeonRoyale.Core;
using NeonRoyale.Game;
using NeonRoyale.Player;
using NeonRoyale.UI;
using NeonRoyale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRoyale.EditorTools
{
    public static class NeonRoyalePrototypeBuilder
    {
        private const string AssetsRoot = "Assets";
        private const string ScenesFolder = "Assets/Scenes";
        private const string DataFolder = "Assets/Data";
        private const string MaterialsFolder = "Assets/Materials";
        private const string NavMeshesFolder = "Assets/NavMeshes";
        private const string PrefabsFolder = "Assets/Prefabs";
        private const string CharactersFolder = "Assets/Prefabs/Characters";
        private const string CombatFolder = "Assets/Prefabs/Combat";

        private struct CharacterBodySpec
        {
            public CharacterBodySpec(float visualHeightMeters, float loreWeightKg, float approximateWidthMeters, string bodyTypeLabel, float gameplayMass, float colliderHeight, float colliderRadius, float colliderCenterY)
            {
                VisualHeightMeters = visualHeightMeters;
                LoreWeightKg = loreWeightKg;
                ApproximateWidthMeters = approximateWidthMeters;
                BodyTypeLabel = bodyTypeLabel;
                GameplayMass = gameplayMass;
                ColliderHeight = colliderHeight;
                ColliderRadius = colliderRadius;
                ColliderCenterY = colliderCenterY;
            }

            public float VisualHeightMeters { get; }
            public float LoreWeightKg { get; }
            public float ApproximateWidthMeters { get; }
            public string BodyTypeLabel { get; }
            public float GameplayMass { get; }
            public float ColliderHeight { get; }
            public float ColliderRadius { get; }
            public float ColliderCenterY { get; }
        }

        [MenuItem("Neon Royale/Build Prototype Scenes")]
        public static void BuildPrototypeScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(
                    "Neon Royale",
                    "Stop Play Mode before rebuilding prototype scenes.",
                    "OK");
                return;
            }

            EnsureFolders();
            BlasterWorldPrefabBuilder.BuildBlasterRarityPrefabs();
            MedkitWorldPrefabBuilder.BuildMedkitRarityPrefabs();

            Material road = CreateMaterial("NR_Road_Dark", new Color(0.015f, 0.018f, 0.035f), Color.black);
            Material building = CreateMaterial("NR_Building_Night", new Color(0.04f, 0.04f, 0.08f), Color.black);
            Material cyan = CreateMaterial("NR_Neon_Cyan", new Color(0f, 0.85f, 1f), new Color(0f, 2.5f, 3f));
            Material magenta = CreateMaterial("NR_Neon_Magenta", new Color(1f, 0f, 0.8f), new Color(3f, 0f, 2.4f));
            Material safeZone = CreateTransparentMaterial("NR_SafeZone_Field", new Color(0f, 0.85f, 1f, 0.16f), new Color(0f, 1.8f, 2.2f, 0.45f));
            Material boundary = CreateTransparentMaterial("NR_Digital_Boundary", new Color(0.04f, 0.9f, 1f, 0.18f), new Color(0f, 2.6f, 3.3f, 0.55f));
            Material yellow = CreateMaterial("NR_Neon_Yellow", new Color(1f, 0.88f, 0.1f), new Color(2.5f, 2.1f, 0.2f));
            Material green = CreateMaterial("NR_Neon_Green", new Color(0.2f, 1f, 0.35f), new Color(0.3f, 2.8f, 0.6f));
            Material white = CreateMaterial("NR_Soft_White", new Color(0.86f, 0.9f, 0.95f), Color.black);
            Material gray = CreateMaterial("NR_Soft_Gray", new Color(0.25f, 0.27f, 0.32f), Color.black);
            Material violet = CreateMaterial("NR_Hippo_Violet", new Color(0.44f, 0.32f, 0.68f), new Color(0.8f, 0.2f, 1.2f));
            Material blue = CreateMaterial("NR_Shark_Blue", new Color(0.05f, 0.25f, 0.85f), new Color(0f, 0.7f, 2.2f));
            GameObject impactEffect = CreateImpactEffectPrefab(magenta);
            GameObject muzzleFlash = CreateMuzzleFlashPrefab(cyan);
            Projectile projectile = CreateProjectilePrefab(cyan, impactEffect);
            CharacterDefinition[] characters =
            {
                CreateCharacter("Panda", CharacterId.Panda, "Lider tranquilo: estrategia, calma bajo presion y lectura de combate.", CharacterFaunaClass.Mammal, CharacterAbilityRole.Leader, "Pasiva: recibe 2% menos dano y tiene 5% mejor control de disparo.\nActiva: Pulso Zen mejora defensa, precision y cadencia por 5s.", white, cyan, projectile, muzzleFlash, new CharacterBodySpec(1.75f, 110f, 0.85f, "Lider fuerte, robusto", 100f, 1.75f, 0.38f, 0.875f), 108f, 6f, 9f),
                CreateCharacter("Mapache", CharacterId.Raccoon, "Hacker urbano: sigilo, velocidad y rutas de entrada.", CharacterFaunaClass.Mammal, CharacterAbilityRole.Infiltrator, "Pasiva: recoge armas 28% mas rapido y se mueve mejor agachado.\nActiva: Interferencia Holo crea senuelo y reposiciona con velocidad.", gray, magenta, projectile, muzzleFlash, new CharacterBodySpec(1.45f, 42f, 0.5f, "Agil, delgado, infiltrador", 45f, 1.45f, 0.25f, 0.725f), 88f, 7.1f, 10.4f),
                CreateCharacter("Hipopotamo", CharacterId.Hippo, "Tanque fiestero: fuerza, resistencia y presion frontal.", CharacterFaunaClass.Mammal, CharacterAbilityRole.Tank, "Pasiva: recibe 6% menos dano de combate.\nActiva: Pisoton Neon dana, empuja enemigos cercanos y activa escudo breve.", violet, yellow, projectile, muzzleFlash, new CharacterBodySpec(2.1f, 260f, 1.2f, "Tanque pesado", 180f, 2.1f, 0.55f, 1.05f), 135f, 5.15f, 7.4f),
                CreateCharacter("Aguila", CharacterId.Eagle, "Piloto veloz: velocidad, precision y reaccion.", CharacterFaunaClass.Bird, CharacterAbilityRole.Speedster, "Pasiva: mejor precision mientras se mueve y menor penalizacion al apuntar.\nActiva: Impulso Rasante hace dash y da precision temporal.", yellow, cyan, projectile, muzzleFlash, new CharacterBodySpec(1.72f, 62f, 0.6f, "Femenina, atletica, veloz", 60f, 1.72f, 0.28f, 0.86f), 84f, 7.25f, 10.9f),
                CreateCharacter("Tiburon", CharacterId.Shark, "Surfista agresivo: presion, movilidad e impacto.", CharacterFaunaClass.Fish, CharacterAbilityRole.Attacker, "Pasiva: gana hasta 8% de dano a corta distancia.\nActiva: Frenesi de Caza aumenta velocidad y dano cercano por 4s.", blue, magenta, projectile, muzzleFlash, new CharacterBodySpec(1.92f, 125f, 0.85f, "Musculoso, agresivo", 115f, 1.92f, 0.42f, 0.96f), 110f, 6.55f, 9.7f),
                CreateCharacter("Tortuga", CharacterId.Turtle, "Defensora tactica: resistencia, estrategia y control.", CharacterFaunaClass.Reptile, CharacterAbilityRole.Defender, "Pasiva: reduce dano al defenderse apuntando o agachada.\nActiva: Caparazon Tactico reduce mucho el dano frontal pero baja movilidad.", green, magenta, projectile, muzzleFlash, new CharacterBodySpec(1.58f, 92f, 0.85f, "Femenina, compacta, defensiva", 85f, 1.58f, 0.42f, 0.79f), 128f, 5.35f, 7.8f)
            };

            CharacterRoster roster = CreateRoster(characters);
            CreateMainMenuScene(roster, cyan, magenta);
            CreateNeonDistrictScene(roster, road, building, cyan, magenta, safeZone, boundary, projectile, muzzleFlash);
            ConfigureBuildSettings();
            MedkitMapSpawnInstaller.InstallSpawner();
            BlasterVisualInstaller.InstallVisualsForPrototypeBuild();
            PandaBlenderCustomLocomotionInstaller.BuildAndInstall();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Neon Royale prototype scenes created with medkit map spawner. Open Assets/Scenes/MainMenu.unity to start.");
        }

        [MenuItem("Neon Royale/Build Prototype Scenes", true)]
        private static bool CanBuildPrototypeScenes()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private static void EnsureFolders()
        {
            EnsureFolder(ScenesFolder);
            EnsureFolder(DataFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(NavMeshesFolder);
            EnsureFolder(PrefabsFolder);
            EnsureFolder(CharactersFolder);
            EnsureFolder(CombatFolder);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
            string name = System.IO.Path.GetFileName(path);
            AssetDatabase.CreateFolder(string.IsNullOrEmpty(parent) ? AssetsRoot : parent, name);
        }

        private static Material CreateMaterial(string name, Color baseColor, Color emission)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = baseColor;
            material.SetColor("_EmissionColor", emission);
            if (emission.maxColorComponent > 0f)
            {
                material.EnableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CreateTransparentMaterial(string name, Color baseColor, Color emission)
        {
            Material material = CreateMaterial(name, baseColor, emission);
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
            material.color = baseColor;
            material.SetColor("_EmissionColor", emission);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Projectile CreateProjectilePrefab(Material material, GameObject impactEffectPrefab)
        {
            string path = $"{CombatFolder}/EnergyProjectile.prefab";
            Projectile existing = AssetDatabase.LoadAssetAtPath<Projectile>(path);

            GameObject projectileObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectileObject.name = "EnergyProjectile";
            projectileObject.transform.localScale = Vector3.one * 0.18f;
            Object.DestroyImmediate(projectileObject.GetComponent<Rigidbody>());

            SphereCollider collider = projectileObject.GetComponent<SphereCollider>();
            collider.isTrigger = true;
            Projectile projectile = projectileObject.AddComponent<Projectile>();
            TrailRenderer trail = projectileObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material;
            trail.time = 0.075f;
            trail.startWidth = 0.09f;
            trail.endWidth = 0f;
            trail.numCornerVertices = 4;
            Light light = projectileObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = material.color;
            light.intensity = 2.2f;
            light.range = 5f;
            ApplyMaterial(projectileObject, material);

            SerializedObject serializedProjectile = new SerializedObject(projectile);
            serializedProjectile.FindProperty("collisionRadius").floatValue = 0.075f;
            serializedProjectile.FindProperty("impactEffectPrefab").objectReferenceValue = impactEffectPrefab;
            serializedProjectile.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(projectileObject, path);
            Object.DestroyImmediate(projectileObject);
            return prefab.GetComponent<Projectile>();
        }

        private static GameObject CreateImpactEffectPrefab(Material material)
        {
            string path = $"{CombatFolder}/ImpactEffect.prefab";
            GameObject effectObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            effectObject.name = "ImpactEffect";
            effectObject.transform.localScale = Vector3.one * 0.075f;
            Object.DestroyImmediate(effectObject.GetComponent<SphereCollider>());
            ImpactEffect impactEffect = effectObject.AddComponent<ImpactEffect>();
            Light light = effectObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = material.color;
            light.intensity = 0.95f;
            light.range = 2.4f;
            ApplyMaterial(effectObject, material);

            SerializedObject serializedImpact = new SerializedObject(impactEffect);
            serializedImpact.FindProperty("lifetime").floatValue = 0.2f;
            serializedImpact.FindProperty("startScale").floatValue = 0.075f;
            serializedImpact.FindProperty("endScale").floatValue = 0.52f;
            serializedImpact.FindProperty("sparkCount").intValue = 8;
            serializedImpact.FindProperty("sparkDistance").floatValue = 0.32f;
            serializedImpact.FindProperty("sparkWidth").floatValue = 0.012f;
            serializedImpact.FindProperty("ringThickness").floatValue = 0.026f;
            serializedImpact.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(effectObject, path);
            Object.DestroyImmediate(effectObject);
            return prefab;
        }

        private static GameObject CreateMuzzleFlashPrefab(Material material)
        {
            string path = $"{CombatFolder}/MuzzleFlash.prefab";
            GameObject flashObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flashObject.name = "MuzzleFlash";
            flashObject.transform.localScale = new Vector3(0.55f, 0.55f, 0.18f);
            Object.DestroyImmediate(flashObject.GetComponent<SphereCollider>());
            flashObject.AddComponent<MuzzleFlash>();
            Light light = flashObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = material.color;
            light.intensity = 2.6f;
            light.range = 4f;
            ApplyMaterial(flashObject, material);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(flashObject, path);
            Object.DestroyImmediate(flashObject);
            return prefab;
        }

        private static CharacterDefinition CreateCharacter(string displayName, CharacterId id, string description, CharacterFaunaClass faunaClass, CharacterAbilityRole abilityRole, string abilitySummary, Material bodyMaterial, Material neonMaterial, Projectile projectile, GameObject muzzleFlash, CharacterBodySpec bodySpec, float health, float move, float sprint)
        {
            GameObject prefab = CreateCharacterPrefab(displayName, bodyMaterial, neonMaterial, projectile, muzzleFlash, bodySpec);
            string path = $"{DataFolder}/{id}.asset";
            CharacterDefinition definition = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<CharacterDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }

            definition.id = id;
            definition.displayName = displayName;
            definition.shortDescription = description;
            definition.faunaClass = faunaClass;
            definition.abilityRole = abilityRole;
            definition.abilitySummary = abilitySummary;
            definition.prefab = prefab;
            definition.primaryNeonColor = neonMaterial.color;
            definition.secondaryNeonColor = bodyMaterial.color;
            definition.maxHealth = health;
            definition.moveSpeed = move;
            definition.sprintSpeed = sprint;
            definition.bodyTypeLabel = bodySpec.BodyTypeLabel;
            definition.visualHeightMeters = bodySpec.VisualHeightMeters;
            definition.loreWeightKg = bodySpec.LoreWeightKg;
            definition.approximateWidthMeters = bodySpec.ApproximateWidthMeters;
            definition.gameplayMass = bodySpec.GameplayMass;
            definition.colliderHeight = bodySpec.ColliderHeight;
            definition.colliderRadius = bodySpec.ColliderRadius;
            definition.colliderCenterY = bodySpec.ColliderCenterY;
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static GameObject CreateCharacterPrefab(string displayName, Material bodyMaterial, Material neonMaterial, Projectile projectile, GameObject muzzleFlash, CharacterBodySpec bodySpec)
        {
            string path = $"{CharactersFolder}/{displayName}.prefab";
            GameObject root = new GameObject(displayName);
            CharacterController controller = root.AddComponent<CharacterController>();
            controller.height = bodySpec.ColliderHeight;
            controller.radius = bodySpec.ColliderRadius;
            controller.center = new Vector3(0f, bodySpec.ColliderCenterY, 0f);
            controller.skinWidth = 0.03f;
            controller.stepOffset = Mathf.Clamp(bodySpec.ColliderHeight * 0.2f, 0.24f, 0.45f);
            controller.slopeLimit = 45f;
            root.AddComponent<SimpleHealth>();
            root.AddComponent<CharacterGameplayProfile>();
            root.AddComponent<CharacterActiveAbility>();
            root.AddComponent<CharacterBodyPhysics>().ConfigureRaw(bodySpec.VisualHeightMeters, bodySpec.LoreWeightKg, bodySpec.ApproximateWidthMeters, bodySpec.GameplayMass, bodySpec.ColliderHeight, bodySpec.ColliderRadius, bodySpec.ColliderCenterY);
            root.AddComponent<CombatantStatusEffects>();
            root.AddComponent<CombatInventory>();
            root.AddComponent<DamageFlash>();
            root.AddComponent<WorldDamageHealthBar>();
            root.AddComponent<ThirdPersonMotor>();
            root.AddComponent<PickupInteractor>();
            root.AddComponent<InventoryHotbarHud>();
            root.AddComponent<CharacterAbilityHud>();
            root.AddComponent<FallRespawn>();
            root.AddComponent<WeaponVisualController>();
            WeaponLoadout loadout = root.AddComponent<WeaponLoadout>();

            float bodyHeight = Mathf.Max(0.8f, bodySpec.VisualHeightMeters * 0.68f);
            float bodyWidth = Mathf.Max(0.3f, bodySpec.ApproximateWidthMeters);
            float bodyDepth = Mathf.Max(0.3f, bodySpec.ColliderRadius * 1.65f);
            float headDiameter = Mathf.Clamp(bodySpec.VisualHeightMeters * 0.24f, 0.32f, 0.52f);
            float headY = Mathf.Min(bodySpec.VisualHeightMeters - headDiameter * 0.42f, bodyHeight + headDiameter * 0.52f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Cartoon Body";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0f, bodyHeight * 0.5f, 0f);
            body.transform.localScale = new Vector3(bodyWidth, bodyHeight * 0.5f, bodyDepth);
            Object.DestroyImmediate(body.GetComponent<CapsuleCollider>());
            ApplyMaterial(body, bodyMaterial);

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Big Head";
            head.transform.SetParent(root.transform);
            head.transform.localPosition = new Vector3(0f, headY, 0f);
            head.transform.localScale = Vector3.one * headDiameter;
            Object.DestroyImmediate(head.GetComponent<SphereCollider>());
            ApplyMaterial(head, bodyMaterial);

            GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visor.name = "Neon Visor";
            visor.transform.SetParent(head.transform);
            visor.transform.localPosition = new Vector3(0f, 0.03f, headDiameter * 0.5f);
            visor.transform.localScale = new Vector3(headDiameter * 0.72f, headDiameter * 0.16f, headDiameter * 0.08f);
            Object.DestroyImmediate(visor.GetComponent<BoxCollider>());
            ApplyMaterial(visor, neonMaterial);

            float bootSideOffset = Mathf.Clamp(bodyWidth * 0.24f, 0.12f, 0.34f);
            float bootWidth = Mathf.Clamp(bodyWidth * 0.33f, 0.18f, 0.34f);
            CreateBoot(root.transform, "Left Boot", new Vector3(-bootSideOffset, 0.08f, 0.08f), new Vector3(bootWidth, 0.16f, Mathf.Max(0.3f, bodyDepth * 0.66f)), bodyMaterial);
            CreateBoot(root.transform, "Right Boot", new Vector3(bootSideOffset, 0.08f, 0.08f), new Vector3(bootWidth, 0.16f, Mathf.Max(0.3f, bodyDepth * 0.66f)), bodyMaterial);

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(root.transform);
            muzzle.transform.localPosition = new Vector3(0f, Mathf.Clamp(bodySpec.VisualHeightMeters * 0.68f, 0.95f, 1.55f), bodySpec.ColliderRadius + 0.46f);
            muzzle.transform.localRotation = Quaternion.identity;

            GameObject blaster = CreateEquippedBlaster(root.transform, neonMaterial, bodySpec);
            blaster.SetActive(false);

            SerializedObject loadoutObject = new SerializedObject(loadout);
            loadoutObject.FindProperty("projectilePrefab").objectReferenceValue = projectile;
            loadoutObject.FindProperty("muzzle").objectReferenceValue = muzzle.transform;
            loadoutObject.FindProperty("muzzleFlashPrefab").objectReferenceValue = muzzleFlash;
            loadoutObject.FindProperty("equippedVisual").objectReferenceValue = blaster;
            loadoutObject.FindProperty("startsArmed").boolValue = false;
            loadoutObject.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateEquippedBlaster(Transform parent, Material material, CharacterBodySpec bodySpec)
        {
            GameObject blaster = new GameObject("Equipped Energy Blaster");
            blaster.transform.SetParent(parent);
            blaster.transform.localPosition = new Vector3(bodySpec.ColliderRadius + 0.24f, Mathf.Clamp(bodySpec.VisualHeightMeters * 0.56f, 0.78f, 1.18f), bodySpec.ColliderRadius + 0.14f);
            blaster.transform.localRotation = Quaternion.Euler(6f, -8f, -4f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Blaster Body";
            body.transform.SetParent(blaster.transform);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(0.22f, 0.18f, 0.62f);
            Object.DestroyImmediate(body.GetComponent<BoxCollider>());
            ApplyMaterial(body, material);

            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "Blaster Barrel";
            barrel.transform.SetParent(blaster.transform);
            barrel.transform.localPosition = new Vector3(0f, 0.02f, 0.36f);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            barrel.transform.localScale = new Vector3(0.08f, 0.24f, 0.08f);
            Object.DestroyImmediate(barrel.GetComponent<CapsuleCollider>());
            ApplyMaterial(barrel, material);

            CreateBlasterFin(blaster.transform, "Left Aim Fin", -1f, material);
            CreateBlasterFin(blaster.transform, "Right Aim Fin", 1f, material);
            if (TryAddEquippedBlasterVisual(blaster.transform))
            {
                HidePlaceholderRenderers(blaster);
            }

            return blaster;
        }

        private static bool TryAddEquippedBlasterVisual(Transform parent)
        {
            GameObject prefab = BlasterWorldPrefabBuilder.LoadEquippedVisualPrefab();
            if (prefab == null)
            {
                return false;
            }

            GameObject visual = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (visual == null)
            {
                visual = Object.Instantiate(prefab);
            }

            visual.name = "Physical Neon Blaster Visual";
            visual.transform.SetParent(parent);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            return true;
        }

        private static bool TryAddBlasterPickupVisual(Transform parent, LootRarity rarity, out Light visualLight)
        {
            visualLight = null;
            GameObject prefab = BlasterWorldPrefabBuilder.LoadRarityVisualPrefab(rarity);
            if (prefab == null)
            {
                return false;
            }

            GameObject visual = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (visual == null)
            {
                visual = Object.Instantiate(prefab);
            }

            visual.name = "Physical Neon Blaster Visual";
            visual.transform.SetParent(parent);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * 0.62f;
            visualLight = visual.GetComponentInChildren<Light>(true);
            return true;
        }

        private static void HidePlaceholderRenderers(GameObject blaster)
        {
            Renderer[] renderers = blaster.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || renderer.GetComponentInParent<BlasterRarityVisual>() != null)
                {
                    continue;
                }

                renderer.enabled = false;
            }
        }

        private static void CreateBlasterFin(Transform parent, string name, float side, Material material)
        {
            GameObject fin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fin.name = name;
            fin.transform.SetParent(parent);
            fin.transform.localPosition = new Vector3(side * 0.13f, 0f, 0.04f);
            fin.transform.localRotation = Quaternion.identity;
            fin.transform.localScale = new Vector3(0.035f, 0.075f, 0.28f);
            Object.DestroyImmediate(fin.GetComponent<BoxCollider>());
            ApplyMaterial(fin, material);
        }

        private static void CreateBoot(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject boot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boot.name = name;
            boot.transform.SetParent(parent);
            boot.transform.localPosition = localPosition;
            boot.transform.localScale = localScale;
            Object.DestroyImmediate(boot.GetComponent<BoxCollider>());
            ApplyMaterial(boot, material);
        }

        private static CharacterRoster CreateRoster(CharacterDefinition[] characters)
        {
            string path = $"{DataFolder}/CharacterRoster.asset";
            CharacterRoster roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(path);
            if (roster == null)
            {
                roster = ScriptableObject.CreateInstance<CharacterRoster>();
                AssetDatabase.CreateAsset(roster, path);
            }

            SerializedObject serializedRoster = new SerializedObject(roster);
            SerializedProperty array = serializedRoster.FindProperty("characters");
            array.arraySize = characters.Length;
            for (int i = 0; i < characters.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = characters[i];
            }

            serializedRoster.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(roster);
            return roster;
        }

        private static void CreateMainMenuScene(CharacterRoster roster, Material cyan, Material magenta)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "MainMenu";

            CreateCamera(new Vector3(0f, 4f, -10f), new Vector3(18f, 0f, 0f), new Color(0.02f, 0.015f, 0.05f));
            CreateDirectionalLight();
            CreateMenuBackdrop(cyan, magenta);

            Canvas canvas = CreateCanvas();
            Text title = CreateText(canvas.transform, "NEON ROYALE", 58, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.82f), new Vector2(720f, 90f));
            title.color = new Color(0f, 0.95f, 1f);
            Text nameLabel = CreateText(canvas.transform, "Panda", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.58f), new Vector2(520f, 60f));
            Text descriptionLabel = CreateText(canvas.transform, "Fuerte, tranquilo y carismatico.", 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(650f, 54f));

            Image primarySwatch = CreateSwatch(canvas.transform, new Vector2(0.46f, 0.43f), new Color(0f, 0.85f, 1f));
            Image secondarySwatch = CreateSwatch(canvas.transform, new Vector2(0.54f, 0.43f), new Color(1f, 0f, 0.8f));

            Button previous = CreateButton(canvas.transform, "<", new Vector2(0.32f, 0.58f), new Vector2(74f, 64f));
            Button next = CreateButton(canvas.transform, ">", new Vector2(0.68f, 0.58f), new Vector2(74f, 64f));
            Button play = CreateButton(canvas.transform, "JUGAR", new Vector2(0.5f, 0.32f), new Vector2(260f, 64f));
            Button appearance = CreateButton(canvas.transform, "APARIENCIAS", new Vector2(0.5f, 0.235f), new Vector2(260f, 52f));
            Button quit = CreateButton(canvas.transform, "SALIR", new Vector2(0.5f, 0.155f), new Vector2(220f, 50f));

            GameObject controllerObject = new GameObject("MainMenuController");
            MainMenuController controller = controllerObject.AddComponent<MainMenuController>();
            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("roster").objectReferenceValue = roster;
            serializedController.FindProperty("characterNameLabel").objectReferenceValue = nameLabel;
            serializedController.FindProperty("characterDescriptionLabel").objectReferenceValue = descriptionLabel;
            serializedController.FindProperty("primarySwatch").objectReferenceValue = primarySwatch;
            serializedController.FindProperty("secondarySwatch").objectReferenceValue = secondarySwatch;
            serializedController.FindProperty("gameSceneName").stringValue = "NeonDistrict";
            serializedController.FindProperty("appearanceButton").objectReferenceValue = appearance;
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(previous.onClick, controller.SelectPrevious);
            UnityEventTools.AddPersistentListener(next.onClick, controller.SelectNext);
            UnityEventTools.AddPersistentListener(play.onClick, controller.Play);
            UnityEventTools.AddPersistentListener(appearance.onClick, controller.ToggleAppearanceSection);
            UnityEventTools.AddPersistentListener(quit.onClick, controller.Quit);
            EnsureEventSystem();

            EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/MainMenu.unity");
        }

        private static void CreateNeonDistrictScene(CharacterRoster roster, Material road, Material building, Material cyan, Material magenta, Material safeZoneMaterial, Material boundaryMaterial, Projectile projectile, GameObject muzzleFlash)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "NeonDistrict";

            Camera camera = CreateCamera(new Vector3(0f, 8f, -12f), new Vector3(28f, 0f, 0f), new Color(0.01f, 0.01f, 0.035f));
            ThirdPersonCameraRig rig = camera.gameObject.AddComponent<ThirdPersonCameraRig>();
            SerializedObject serializedRig = new SerializedObject(rig);
            serializedRig.FindProperty("offset").vector3Value = new Vector3(0f, 0.7f, -4.1f);
            serializedRig.FindProperty("aimOffset").vector3Value = new Vector3(0.9f, 0.45f, -2.65f);
            serializedRig.FindProperty("followSmooth").floatValue = 12f;
            serializedRig.FindProperty("rotationSmooth").floatValue = 18f;
            serializedRig.FindProperty("normalFieldOfView").floatValue = 55f;
            serializedRig.FindProperty("aimFieldOfView").floatValue = 46f;
            serializedRig.FindProperty("normalPivotHeight").floatValue = 1.18f;
            serializedRig.FindProperty("crouchPivotHeight").floatValue = 0.83f;
            serializedRig.FindProperty("minPitch").floatValue = -68f;
            serializedRig.FindProperty("maxPitch").floatValue = 72f;
            serializedRig.FindProperty("cameraCollisionRadius").floatValue = 0.28f;
            serializedRig.FindProperty("cameraCollisionPadding").floatValue = 0.18f;
            serializedRig.FindProperty("minCameraDistance").floatValue = 1.15f;
            serializedRig.ApplyModifiedPropertiesWithoutUndo();
            new GameObject("GameplayCursorLock").AddComponent<GameplayCursorLock>();
            CreateDirectionalLight();
            CreateGameplayGround(road);

            GameObject gameMode = new GameObject("GameMode");
            BattleRoyaleGameMode battleRoyaleGameMode = gameMode.AddComponent<BattleRoyaleGameMode>();

            GameObject safeZone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            safeZone.name = "SafeZone";
            safeZone.transform.position = new Vector3(0f, 0.006f, 0f);
            Collider safeZoneCollider = safeZone.GetComponent<Collider>();
            if (safeZoneCollider != null)
            {
                Object.DestroyImmediate(safeZoneCollider);
            }
            safeZone.AddComponent<SafeZoneController>();
            ApplyMaterial(safeZone, safeZoneMaterial);

            GameObject blockout = new GameObject("BlockoutBuilder");
            NeonDistrictBlockoutBuilder builder = blockout.AddComponent<NeonDistrictBlockoutBuilder>();
            SerializedObject serializedBuilder = new SerializedObject(builder);
            serializedBuilder.FindProperty("buildOnStart").boolValue = false;
            serializedBuilder.FindProperty("roadMaterial").objectReferenceValue = road;
            serializedBuilder.FindProperty("buildingMaterial").objectReferenceValue = building;
            serializedBuilder.FindProperty("neonCyanMaterial").objectReferenceValue = cyan;
            serializedBuilder.FindProperty("neonMagentaMaterial").objectReferenceValue = magenta;
            serializedBuilder.FindProperty("boundaryMaterial").objectReferenceValue = boundaryMaterial;
            serializedBuilder.ApplyModifiedPropertiesWithoutUndo();
            builder.Build();
            CreateAndBakeNavMeshSurface();
            CreateWeaponPickups(projectile, muzzleFlash, cyan, magenta);

            GameObject spawnPoint = new GameObject("PlayerSpawnPoint");
            spawnPoint.transform.position = new Vector3(0f, 0.05f, -8f);

            GameObject bootstrap = new GameObject("SelectedCharacterSpawner");
            SelectedCharacterSpawner spawner = bootstrap.AddComponent<SelectedCharacterSpawner>();
            SerializedObject serializedSpawner = new SerializedObject(spawner);
            serializedSpawner.FindProperty("roster").objectReferenceValue = roster;
            serializedSpawner.FindProperty("spawnPoint").objectReferenceValue = spawnPoint.transform;
            serializedSpawner.FindProperty("cameraRig").objectReferenceValue = rig;
            serializedSpawner.FindProperty("gameMode").objectReferenceValue = battleRoyaleGameMode;
            serializedSpawner.FindProperty("randomizeSpawn").boolValue = true;
            serializedSpawner.FindProperty("spawnCenter").vector3Value = Vector3.zero;
            serializedSpawner.FindProperty("spawnRadius").floatValue = 62f;
            serializedSpawner.FindProperty("minimumSpawnSeparation").floatValue = 18f;
            serializedSpawner.FindProperty("maximumSpawnHeight").floatValue = 1.25f;
            serializedSpawner.ApplyModifiedPropertiesWithoutUndo();

            GameObject botSpawnerObject = new GameObject("BotMatchSpawner");
            BotMatchSpawner botSpawner = botSpawnerObject.AddComponent<BotMatchSpawner>();
            SerializedObject serializedBotSpawner = new SerializedObject(botSpawner);
            serializedBotSpawner.FindProperty("roster").objectReferenceValue = roster;
            serializedBotSpawner.FindProperty("gameMode").objectReferenceValue = battleRoyaleGameMode;
            serializedBotSpawner.FindProperty("botCount").intValue = 9;
            serializedBotSpawner.FindProperty("spawnRadius").floatValue = 62f;
            serializedBotSpawner.FindProperty("randomizeSpawn").boolValue = true;
            serializedBotSpawner.FindProperty("randomizeCharacters").boolValue = true;
            serializedBotSpawner.FindProperty("spawnCenter").vector3Value = Vector3.zero;
            serializedBotSpawner.FindProperty("minimumSpawnSeparation").floatValue = 16f;
            serializedBotSpawner.FindProperty("maximumSpawnHeight").floatValue = 1.25f;
            serializedBotSpawner.ApplyModifiedPropertiesWithoutUndo();

            CreateMatchHud(battleRoyaleGameMode, rig);

            EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/NeonDistrict.unity");
        }

        private static void CreateGameplayGround(Material road)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Gameplay Ground Collider";
            ground.transform.position = new Vector3(0f, -0.12f, 0f);
            ground.transform.localScale = new Vector3(180f, 0.2f, 180f);
            ApplyMaterial(ground, road);
        }

        private static void CreateWeaponPickups(Projectile projectile, GameObject muzzleFlash, Material cyan, Material magenta)
        {
            GameObject root = new GameObject("Weapon Pickup Spawner");
            WeaponPickupSpawner spawner = root.AddComponent<WeaponPickupSpawner>();
            SerializedObject serializedSpawner = new SerializedObject(spawner);
            serializedSpawner.FindProperty("commonPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Items/World/Blaster/Pickups/NR_Pickup_NeonBlaster_Common.prefab");
            serializedSpawner.FindProperty("rarePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Items/World/Blaster/Pickups/NR_Pickup_NeonBlaster_Rare.prefab");
            serializedSpawner.FindProperty("epicPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Items/World/Blaster/Pickups/NR_Pickup_NeonBlaster_Epic.prefab");
            serializedSpawner.FindProperty("legendaryPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Items/World/Blaster/Pickups/NR_Pickup_NeonBlaster_Legendary.prefab");
            serializedSpawner.FindProperty("projectilePrefab").objectReferenceValue = projectile;
            serializedSpawner.FindProperty("muzzleFlashPrefab").objectReferenceValue = muzzleFlash;
            serializedSpawner.FindProperty("spawnOnStart").boolValue = true;
            serializedSpawner.FindProperty("spawnCount").intValue = 30;
            serializedSpawner.FindProperty("spawnCenter").vector3Value = Vector3.zero;
            serializedSpawner.FindProperty("spawnRadius").floatValue = 62f;
            serializedSpawner.FindProperty("minimumSeparation").floatValue = 8.5f;
            serializedSpawner.FindProperty("maximumGroundHeight").floatValue = 1.35f;
            serializedSpawner.FindProperty("navMeshSampleDistance").floatValue = 8f;
            serializedSpawner.FindProperty("maxAttemptsPerPickup").intValue = 180;
            serializedSpawner.FindProperty("groundOffset").floatValue = 0.12f;
            serializedSpawner.FindProperty("commonWeight").floatValue = 0.5f;
            serializedSpawner.FindProperty("rareWeight").floatValue = 0.25f;
            serializedSpawner.FindProperty("epicWeight").floatValue = 0.17f;
            serializedSpawner.FindProperty("legendaryWeight").floatValue = 0.08f;
            serializedSpawner.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateWeaponPickup(Transform parent, string name, Vector3 requestedPosition, Projectile projectile, GameObject muzzleFlash, Material material, LootRarity rarity)
        {
            GameObject pickupObject = new GameObject(name);
            pickupObject.transform.SetParent(parent);
            pickupObject.transform.position = ResolvePickupPosition(requestedPosition);

            SphereCollider trigger = pickupObject.AddComponent<SphereCollider>();
            trigger.radius = 0.86f;
            trigger.isTrigger = true;

            GameObject visual = new GameObject("Pickup Visual");
            visual.transform.SetParent(pickupObject.transform);
            visual.transform.localPosition = Vector3.zero;
            Light visualLight = null;
            if (!TryAddBlasterPickupVisual(visual.transform, rarity, out visualLight))
            {
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = "Floating Blaster Body";
                body.transform.SetParent(visual.transform);
                body.transform.localPosition = Vector3.zero;
                body.transform.localScale = new Vector3(0.22f, 0.14f, 0.56f);
                Object.DestroyImmediate(body.GetComponent<BoxCollider>());
                ApplyMaterial(body, material);

                GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barrel.name = "Floating Blaster Barrel";
                barrel.transform.SetParent(visual.transform);
                barrel.transform.localPosition = new Vector3(0f, 0.025f, 0.36f);
                barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                barrel.transform.localScale = new Vector3(0.075f, 0.22f, 0.075f);
                Object.DestroyImmediate(barrel.GetComponent<CapsuleCollider>());
                ApplyMaterial(barrel, material);

                GameObject baseGlow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                baseGlow.name = "Pickup Neon Base";
                baseGlow.transform.SetParent(visual.transform);
                baseGlow.transform.localPosition = new Vector3(0f, -0.22f, 0f);
                baseGlow.transform.localScale = new Vector3(0.54f, 0.024f, 0.54f);
                Object.DestroyImmediate(baseGlow.GetComponent<CapsuleCollider>());
                ApplyMaterial(baseGlow, material);
            }

            Light light = pickupObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = LootRarityStyle.GetColor(rarity);
            light.intensity = 2.2f;
            light.range = 7f;
            if (visualLight != null)
            {
                light.color = visualLight.color;
                light.intensity = Mathf.Max(light.intensity, visualLight.intensity);
                light.range = Mathf.Max(light.range, visualLight.range);
            }

            WeaponPickup pickup = pickupObject.AddComponent<WeaponPickup>();
            SerializedObject serializedPickup = new SerializedObject(pickup);
            serializedPickup.FindProperty("projectilePrefab").objectReferenceValue = projectile;
            serializedPickup.FindProperty("muzzleFlashPrefab").objectReferenceValue = muzzleFlash;
            serializedPickup.FindProperty("rarity").enumValueIndex = (int)rarity;
            serializedPickup.FindProperty("visualRoot").objectReferenceValue = visual;
            serializedPickup.FindProperty("pickupLight").objectReferenceValue = light;
            serializedPickup.FindProperty("respawnDelay").floatValue = 18f;
            serializedPickup.ApplyModifiedPropertiesWithoutUndo();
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

        private static void CreateAndBakeNavMeshSurface()
        {
            GameObject surfaceObject = new GameObject("NavMeshSurface");
            NavMeshSurface surface = surfaceObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~0;
            surface.agentTypeID = 0;
            surface.defaultArea = 0;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.16f;
            surface.overrideTileSize = true;
            surface.tileSize = 128;
            surface.BuildNavMesh();

            if (surface.navMeshData == null)
            {
                Debug.LogWarning("Neon Royale could not build NavMesh data for NeonDistrict.");
                return;
            }

            string navMeshPath = $"{NavMeshesFolder}/NeonDistrictNavMesh.asset";
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(navMeshPath) != null)
            {
                AssetDatabase.DeleteAsset(navMeshPath);
            }

            AssetDatabase.CreateAsset(surface.navMeshData, navMeshPath);
            AssetDatabase.SaveAssets();

            surface.RemoveData();
            surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(navMeshPath);
            surface.AddData();
            EditorUtility.SetDirty(surface);
        }

        private static void CreateMatchHud(BattleRoyaleGameMode gameMode, ThirdPersonCameraRig cameraRig)
        {
            Canvas canvas = CreateCanvas();
            canvas.name = "Match HUD";

            Text aliveLabel = CreateText(canvas.transform, "Vivos: 10 / 10", 22, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(260f, 48f));
            aliveLabel.rectTransform.pivot = new Vector2(0f, 1f);
            aliveLabel.rectTransform.anchoredPosition = new Vector2(24f, -18f);

            Text healthLabel = CreateText(canvas.transform, "Vida: 100 / 100", 18, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(540f, 58f));
            healthLabel.rectTransform.pivot = new Vector2(0f, 0f);
            healthLabel.rectTransform.anchoredPosition = new Vector2(24f, 92f);

            Image healthBack = CreateHudImage(canvas.transform, "Health Back", new Color(0.02f, 0.025f, 0.05f, 0.9f), new Vector2(0f, 0f), new Vector2(260f, 18f), new Vector2(0f, 0f), new Vector2(24f, 48f));
            Image healthFill = CreateHudImage(canvas.transform, "Health Fill", new Color(0f, 0.95f, 1f, 0.95f), new Vector2(0f, 0f), new Vector2(260f, 18f), new Vector2(0f, 0f), new Vector2(24f, 48f));

            Text crosshair = CreateText(canvas.transform, "+", 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(42f, 42f));
            crosshair.color = new Color(0f, 0.95f, 1f, 0.85f);

            Text hitMarker = CreateText(canvas.transform, "X", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(46f, 46f));
            hitMarker.color = new Color(1f, 0.85f, 0.1f, 0.95f);
            hitMarker.enabled = false;
            GameObject hitMarkerObject = new GameObject("HitMarkerHud");
            HitMarkerHud hitMarkerHud = hitMarkerObject.AddComponent<HitMarkerHud>();
            SerializedObject serializedHitMarker = new SerializedObject(hitMarkerHud);
            serializedHitMarker.FindProperty("hitMarkerLabel").objectReferenceValue = hitMarker;
            serializedHitMarker.ApplyModifiedPropertiesWithoutUndo();

            Text winnerLabel = CreateText(canvas.transform, string.Empty, 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.72f), new Vector2(620f, 72f));
            winnerLabel.color = new Color(1f, 0.85f, 0.1f);

            GameObject resultPanel = CreatePanel(canvas.transform, "Result Panel", new Vector2(0.5f, 0.5f), new Vector2(560f, 390f));
            Text resultTitle = CreateText(resultPanel.transform, "RESULTADO", 42, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.76f), new Vector2(460f, 64f));
            resultTitle.color = new Color(1f, 0.85f, 0.1f);
            Text resultBody = CreateText(resultPanel.transform, string.Empty, 20, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.57f), new Vector2(460f, 82f));
            Button spectateButton = CreateButton(resultPanel.transform, "ESPECTAR", new Vector2(0.5f, 0.36f), new Vector2(240f, 48f));
            Button resultMenuButton = CreateButton(resultPanel.transform, "MENU PRINCIPAL", new Vector2(0.5f, 0.2f), new Vector2(300f, 48f));
            resultPanel.SetActive(false);

            Button pauseButton = CreateButton(canvas.transform, "PAUSA", new Vector2(1f, 1f), new Vector2(140f, 44f));
            RectTransform pauseRect = pauseButton.GetComponent<RectTransform>();
            pauseRect.pivot = new Vector2(1f, 1f);
            pauseRect.anchoredPosition = new Vector2(-24f, -18f);

            GameObject hudObject = new GameObject("MatchHudController");
            MatchHud hud = hudObject.AddComponent<MatchHud>();
            GameObject spectatorObject = new GameObject("SpectatorCameraController");
            SpectatorCameraController spectatorCamera = spectatorObject.AddComponent<SpectatorCameraController>();
            SerializedObject serializedSpectator = new SerializedObject(spectatorCamera);
            serializedSpectator.FindProperty("cameraRig").objectReferenceValue = cameraRig;
            serializedSpectator.FindProperty("gameMode").objectReferenceValue = gameMode;
            serializedSpectator.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject serializedHud = new SerializedObject(hud);
            serializedHud.FindProperty("gameMode").objectReferenceValue = gameMode;
            serializedHud.FindProperty("aliveLabel").objectReferenceValue = aliveLabel;
            serializedHud.FindProperty("healthLabel").objectReferenceValue = healthLabel;
            serializedHud.FindProperty("healthFill").objectReferenceValue = healthFill;
            serializedHud.FindProperty("healthFillRect").objectReferenceValue = healthFill.rectTransform;
            serializedHud.FindProperty("healthBarWidth").floatValue = 260f;
            serializedHud.FindProperty("winnerLabel").objectReferenceValue = winnerLabel;
            serializedHud.FindProperty("resultPanel").objectReferenceValue = resultPanel;
            serializedHud.FindProperty("resultTitleLabel").objectReferenceValue = resultTitle;
            serializedHud.FindProperty("resultBodyLabel").objectReferenceValue = resultBody;
            serializedHud.FindProperty("spectateButton").objectReferenceValue = spectateButton;
            serializedHud.FindProperty("spectatorCamera").objectReferenceValue = spectatorCamera;
            serializedHud.FindProperty("menuSceneName").stringValue = "MainMenu";
            serializedHud.ApplyModifiedPropertiesWithoutUndo();
            UnityEventTools.AddPersistentListener(spectateButton.onClick, hud.SpectateEliminator);
            UnityEventTools.AddPersistentListener(resultMenuButton.onClick, hud.ReturnToMenu);

            PauseMenuController pauseMenu = CreatePauseMenu(canvas.transform, crosshair.gameObject);
            UnityEventTools.AddPersistentListener(pauseButton.onClick, pauseMenu.TogglePause);
            EnsureEventSystem();
        }

        private static PauseMenuController CreatePauseMenu(Transform canvasTransform, GameObject crosshair)
        {
            GameObject pausePanel = CreatePanel(canvasTransform, "Pause Panel", new Vector2(0.5f, 0.5f), new Vector2(520f, 420f));
            CreateText(pausePanel.transform, "PAUSA", 42, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.82f), new Vector2(420f, 64f));
            Button resumeButton = CreateButton(pausePanel.transform, "CONTINUAR", new Vector2(0.5f, 0.6f), new Vector2(260f, 56f));
            Button optionsButton = CreateButton(pausePanel.transform, "OPCIONES", new Vector2(0.5f, 0.44f), new Vector2(260f, 56f));
            Button mainMenuButton = CreateButton(pausePanel.transform, "MENU PRINCIPAL", new Vector2(0.5f, 0.28f), new Vector2(300f, 56f));

            GameObject optionsPanel = CreatePanel(canvasTransform, "Options Panel", new Vector2(0.5f, 0.5f), new Vector2(640f, 560f));
            CreateText(optionsPanel.transform, "OPCIONES", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.86f), new Vector2(460f, 60f));
            Text controlsTitle = CreateText(optionsPanel.transform, "CONTROLES", 24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.71f), new Vector2(460f, 44f));
            controlsTitle.color = new Color(0f, 0.95f, 1f);

            Text controls = CreateText(
                optionsPanel.transform,
                "WASD / stick izquierdo - Mover\nMouse / stick derecho - Camara y reticula\nShift / L3 - Correr, mantener o tocar\nC / B-Circle - Agacharse\nSpace / A-Cross - Saltar\nE / X-Square - Recoger loot o recargar\nTAB / I / Y-Triangle - Abrir mochila\n1 / cruceta arriba - Usar mejor botiquin\n2 / cruceta izquierda - Usar mejor escudo\n3 / cruceta derecha - Usar mejor booster\nClick izquierdo / RT-R2 - Disparar\nClick derecho / LT-L2 - Apuntar\nESC / Menu-Options - Pausar / Continuar",
                18,
                TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.48f),
                new Vector2(540f, 320f));
            controls.color = new Color(1f, 1f, 1f, 0.9f);

            Button backButton = CreateButton(optionsPanel.transform, "VOLVER", new Vector2(0.5f, 0.11f), new Vector2(240f, 54f));

            GameObject pauseControllerObject = new GameObject("PauseMenuController");
            PauseMenuController pauseController = pauseControllerObject.AddComponent<PauseMenuController>();
            SerializedObject serializedPause = new SerializedObject(pauseController);
            serializedPause.FindProperty("pauseRoot").objectReferenceValue = pausePanel;
            serializedPause.FindProperty("optionsRoot").objectReferenceValue = optionsPanel;
            serializedPause.FindProperty("crosshair").objectReferenceValue = crosshair;
            serializedPause.FindProperty("menuSceneName").stringValue = "MainMenu";
            serializedPause.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(resumeButton.onClick, pauseController.Resume);
            UnityEventTools.AddPersistentListener(optionsButton.onClick, pauseController.ShowOptions);
            UnityEventTools.AddPersistentListener(mainMenuButton.onClick, pauseController.ReturnToMainMenu);
            UnityEventTools.AddPersistentListener(backButton.onClick, pauseController.ShowPauseHome);

            pausePanel.SetActive(false);
            optionsPanel.SetActive(false);
            return pauseController;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorPosition, Vector2 dimensions)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            Image image = panel.AddComponent<Image>();
            image.color = new Color(0.015f, 0.018f, 0.045f, 0.94f);
            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = Vector2.zero;
            return panel;
        }

        private static Image CreateHudImage(Transform parent, string name, Color color, Vector2 anchorPosition, Vector2 dimensions, Vector2 pivot, Vector2 anchoredPosition)
        {
            GameObject imageObject = new GameObject(name);
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.AddComponent<Image>();
            image.color = color;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.pivot = pivot;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = anchoredPosition;
            return image;
        }

        private static Camera CreateCamera(Vector3 position, Vector3 euler, Color background)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(position, Quaternion.Euler(euler));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            return camera;
        }

        private static void CreateDirectionalLight()
        {
            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(0.75f, 0.9f, 1f);
            lightObject.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
        }

        private static void CreateMenuBackdrop(Material cyan, Material magenta)
        {
            for (int i = -4; i <= 4; i++)
            {
                GameObject tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tower.name = "Menu Neon Tower";
                tower.transform.position = new Vector3(i * 2.2f, 1.5f + Mathf.Abs(i) * 0.25f, 2.5f + Mathf.Abs(i) * 0.2f);
                tower.transform.localScale = new Vector3(1.1f, 3f + Mathf.Abs(i) * 0.55f, 0.8f);
                ApplyMaterial(tower, i % 2 == 0 ? cyan : magenta);
            }
        }

        private static Canvas CreateCanvas()
        {
            GameObject canvasObject = new GameObject("Canvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static Text CreateText(Transform parent, string text, int size, TextAnchor anchor, Vector2 anchorPosition, Vector2 dimensions)
        {
            GameObject textObject = new GameObject(text + " Text");
            textObject.transform.SetParent(parent, false);
            Text label = textObject.AddComponent<Text>();
            label.text = text;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.alignment = anchor;
            label.color = Color.white;
            RectTransform rect = label.rectTransform;
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = Vector2.zero;
            return label;
        }

        private static Image CreateSwatch(Transform parent, Vector2 anchorPosition, Color color)
        {
            GameObject swatchObject = new GameObject("Neon Swatch");
            swatchObject.transform.SetParent(parent, false);
            Image image = swatchObject.AddComponent<Image>();
            image.color = color;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.sizeDelta = new Vector2(46f, 46f);
            rect.anchoredPosition = Vector2.zero;
            return image;
        }

        private static Button CreateButton(Transform parent, string label, Vector2 anchorPosition, Vector2 dimensions)
        {
            GameObject buttonObject = new GameObject(label + " Button");
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.03f, 0.04f, 0.09f, 0.92f);
            Button button = buttonObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0f, 0.75f, 1f, 0.9f);
            colors.pressedColor = new Color(1f, 0f, 0.75f, 0.9f);
            button.colors = colors;

            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = Vector2.zero;

            Text text = CreateText(buttonObject.transform, label, label.Length > 2 ? 24 : 34, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), dimensions);
            text.raycastTarget = false;
            return button;
        }

        private static void EnsureEventSystem()
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesFolder}/MainMenu.unity", true),
                new EditorBuildSettingsScene($"{ScenesFolder}/NeonDistrict.unity", true)
            };
        }

        private static void ApplyMaterial(GameObject target, Material material)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
