using System.IO;
using NeonRoyale.Combat;
using NeonRoyale.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NeonRoyale.EditorTools
{
    public static class BlasterPickupValidationSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/BlasterPickupValidation.unity";
        private const string PreviewPath = "Assets/ArtSource/Items/NeonBlaster3D/Previews/NR_Blaster_UnityPickupValidation.png";
        private const string CloseupPreviewPath = "Assets/ArtSource/Items/NeonBlaster3D/Previews/NR_Blaster_UnityMaterialCloseup.png";
        private const string VersionMarkerPath = "Assets/ArtSource/Items/NeonBlaster3D/Previews/NR_Blaster_UnityPickupValidation.version.txt";
        private const string BuilderVersion = "11_substance_polished_pbr_closeup";
        private const string PickupsFolder = "Assets/Resources/Items/World/Blaster/Pickups";
        private const string MaterialsFolder = "Assets/Resources/Items/World/Blaster/Materials";
        private const string FloorMaterialPath = MaterialsFolder + "/NR_Blaster_ValidationFloor.mat";
        private const string ColliderMaterialPath = MaterialsFolder + "/NR_Blaster_ColliderPreview.mat";
        private const string CharacterRosterPath = "Assets/Data/CharacterRoster.asset";
        private const string CharacterFolder = "Assets/Prefabs/Characters";
        private const string ProjectilePrefabPath = "Assets/Prefabs/Combat/EnergyProjectile.prefab";
        private const string MuzzleFlashPrefabPath = "Assets/Prefabs/Combat/MuzzleFlash.prefab";
        private const int ValidationLayer = 31;

        [InitializeOnLoadMethod]
        private static void QueueBuildIfMissing()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += TryBuildIfMissing;
        }

        private static void TryBuildIfMissing()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryBuildIfMissing;
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null
                && File.Exists(ToAbsolutePath(PreviewPath))
                && File.Exists(ToAbsolutePath(VersionMarkerPath))
                && File.ReadAllText(ToAbsolutePath(VersionMarkerPath)) == BuilderVersion)
            {
                return;
            }

            BuildValidationScene();
        }

        [MenuItem("Neon Royale/Items/Create Blaster Pickup Validation Scene")]
        public static void BuildValidationScene()
        {
            BlasterWorldPrefabBuilder.BuildBlasterRarityPrefabs();

            GameObject[] pickupPrefabs = LoadPickupPrefabs();
            for (int i = 0; i < pickupPrefabs.Length; i++)
            {
                if (pickupPrefabs[i] == null)
                {
                    Debug.LogError("Missing Neon Blaster pickup prefab. Build the rarity prefabs first.");
                    return;
                }
            }

            Material floorMaterial = CreateOrUpdateFloorMaterial();
            Material colliderMaterial = CreateOrUpdateColliderMaterial();
            Projectile projectilePrefab = AssetDatabase.LoadAssetAtPath<Projectile>(ProjectilePrefabPath);
            GameObject muzzleFlashPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MuzzleFlashPrefabPath);

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);

            GameObject root = new GameObject("Blaster Pickup Validation");
            CreateFloor(root.transform, floorMaterial);
            CreateLighting(root.transform);

            string[] names = { "COMMON", "RARE", "EPIC", "LEGENDARY" };
            float[] positions = { -4.5f, -1.5f, 1.5f, 4.5f };
            for (int i = 0; i < pickupPrefabs.Length; i++)
            {
                GameObject pickup = PrefabUtility.InstantiatePrefab(pickupPrefabs[i], scene) as GameObject;
                if (pickup == null)
                {
                    pickup = UnityEngine.Object.Instantiate(pickupPrefabs[i]);
                    SceneManager.MoveGameObjectToScene(pickup, scene);
                }

                pickup.name = "Validation " + names[i] + " Neon Blaster";
                pickup.transform.SetParent(root.transform);
                pickup.transform.position = new Vector3(positions[i], 0f, -0.9f);
                pickup.transform.rotation = Quaternion.Euler(0f, 135f, 0f);

                WeaponPickup weaponPickup = pickup.GetComponent<WeaponPickup>();
                if (weaponPickup != null)
                {
                    weaponPickup.Configure(projectilePrefab, muzzleFlashPrefab, weaponPickup.Rarity);
                }

                CreateLabel(root.transform, names[i], pickup.transform.position + new Vector3(0f, 1.72f, 0f));
            }

            CreateEquippedCharacterPreview(root.transform, scene, projectilePrefab, muzzleFlashPrefab);
            SetLayerRecursively(root, ValidationLayer);
            Camera camera = CreateCamera(root.transform);
            Camera closeupCamera = CreateCloseupCamera(root.transform);
            EditorSceneManager.SaveScene(scene, ScenePath);
            RenderPreview(camera, PreviewPath);
            RenderPreview(closeupCamera, CloseupPreviewPath);
            File.WriteAllText(ToAbsolutePath(VersionMarkerPath), BuilderVersion);
            AssetDatabase.ImportAsset(VersionMarkerPath, ImportAssetOptions.ForceUpdate);

            if (previousActiveScene.IsValid())
            {
                EditorSceneManager.SetActiveScene(previousActiveScene);
            }

            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built Neon Blaster pickup validation scene and preview: " + ScenePath);
        }

        private static GameObject[] LoadPickupPrefabs()
        {
            return new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(PickupsFolder + "/NR_Pickup_NeonBlaster_Common.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(PickupsFolder + "/NR_Pickup_NeonBlaster_Rare.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(PickupsFolder + "/NR_Pickup_NeonBlaster_Epic.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(PickupsFolder + "/NR_Pickup_NeonBlaster_Legendary.prefab")
            };
        }

        private static void CreateEquippedCharacterPreview(
            Transform parent,
            Scene scene,
            Projectile projectilePrefab,
            GameObject muzzleFlashPrefab)
        {
            GameObject characterPrefab = LoadPreviewCharacterPrefab();
            GameObject character = characterPrefab != null
                ? PrefabUtility.InstantiatePrefab(characterPrefab, scene) as GameObject
                : null;
            if (character == null)
            {
                character = characterPrefab != null
                    ? UnityEngine.Object.Instantiate(characterPrefab)
                    : CreateFallbackCharacter();
                SceneManager.MoveGameObjectToScene(character, scene);
            }

            character.name = "Validation Equipped Character";
            character.transform.SetParent(parent);
            character.transform.position = new Vector3(0f, 0f, 2.55f);
            character.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            Transform blasterRoot = character.transform.Find("Equipped Energy Blaster");
            if (blasterRoot == null)
            {
                blasterRoot = new GameObject("Equipped Energy Blaster").transform;
                blasterRoot.SetParent(character.transform);
                blasterRoot.localPosition = new Vector3(0.78f, 1.24f, 0.54f);
                blasterRoot.localRotation = Quaternion.Euler(6f, -8f, -4f);
                blasterRoot.localScale = Vector3.one;
            }

            blasterRoot.gameObject.SetActive(true);
            blasterRoot.localPosition = new Vector3(0.78f, 1.24f, 0.54f);
            blasterRoot.localRotation = Quaternion.Euler(6f, -8f, -4f);
            InstallEquippedVisual(blasterRoot);
            HidePlaceholderRenderers(blasterRoot);
            ConfigureArmedLoadout(character, blasterRoot.gameObject, projectilePrefab, muzzleFlashPrefab);
            CreateLabel(parent, "EQUIPPED", character.transform.position + new Vector3(0f, 3.35f, 0f));
        }

        private static GameObject LoadPreviewCharacterPrefab()
        {
            CharacterRoster roster = AssetDatabase.LoadAssetAtPath<CharacterRoster>(CharacterRosterPath);
            if (roster != null && roster.Characters != null)
            {
                for (int i = 0; i < roster.Characters.Count; i++)
                {
                    CharacterDefinition definition = roster.Characters[i];
                    if (definition != null && definition.prefab != null)
                    {
                        return definition.prefab;
                    }
                }
            }

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { CharacterFolder });
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private static GameObject CreateFallbackCharacter()
        {
            GameObject root = new GameObject("Validation Character Stand-In");
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            body.transform.localScale = new Vector3(0.85f, 1.05f, 0.85f);
            UnityEngine.Object.DestroyImmediate(body.GetComponent<CapsuleCollider>());
            return root;
        }

        private static void InstallEquippedVisual(Transform blasterRoot)
        {
            RemoveExistingPhysicalVisual(blasterRoot);

            GameObject equippedVisualPrefab = BlasterWorldPrefabBuilder.LoadEquippedVisualPrefab();
            if (equippedVisualPrefab == null)
            {
                return;
            }

            GameObject visual = PrefabUtility.InstantiatePrefab(equippedVisualPrefab) as GameObject;
            if (visual == null)
            {
                visual = UnityEngine.Object.Instantiate(equippedVisualPrefab);
            }

            visual.name = "Physical Neon Blaster Visual";
            visual.transform.SetParent(blasterRoot);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            BlasterRarityVisual rarityVisual = visual.GetComponentInChildren<BlasterRarityVisual>(true);
            if (rarityVisual != null)
            {
                rarityVisual.SetRarity(LootRarity.Legendary);
            }
        }

        private static void ConfigureArmedLoadout(
            GameObject character,
            GameObject blasterRoot,
            Projectile projectilePrefab,
            GameObject muzzleFlashPrefab)
        {
            WeaponLoadout loadout = character.GetComponent<WeaponLoadout>();
            if (loadout == null)
            {
                loadout = character.AddComponent<WeaponLoadout>();
            }

            Transform muzzle = character.transform.Find("Muzzle");
            if (muzzle == null)
            {
                muzzle = new GameObject("Muzzle").transform;
                muzzle.SetParent(character.transform);
                muzzle.localPosition = new Vector3(0f, 1.45f, 0.85f);
                muzzle.localRotation = Quaternion.identity;
            }

            SerializedObject serializedLoadout = new SerializedObject(loadout);
            serializedLoadout.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
            serializedLoadout.FindProperty("muzzle").objectReferenceValue = muzzle;
            serializedLoadout.FindProperty("muzzleFlashPrefab").objectReferenceValue = muzzleFlashPrefab;
            serializedLoadout.FindProperty("equippedVisual").objectReferenceValue = blasterRoot;
            serializedLoadout.FindProperty("startsArmed").boolValue = true;
            serializedLoadout.FindProperty("startingRarity").enumValueIndex = (int)LootRarity.Legendary;
            serializedLoadout.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RemoveExistingPhysicalVisual(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name == "Physical Neon Blaster Visual" || child.GetComponent<BlasterRarityVisual>() != null)
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static void HidePlaceholderRenderers(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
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

        private static void CreateFloor(Transform parent, Material material)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Validation Floor";
            floor.transform.SetParent(parent);
            floor.transform.position = new Vector3(0f, -0.055f, 0.75f);
            floor.transform.localScale = new Vector3(11.5f, 0.1f, 5.8f);
            UnityEngine.Object.DestroyImmediate(floor.GetComponent<BoxCollider>());
            floor.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void CreateLighting(Transform parent)
        {
            GameObject sunObject = new GameObject("Validation Directional Light");
            sunObject.transform.SetParent(parent);
            sunObject.transform.rotation = Quaternion.Euler(48f, -26f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.86f, 0.94f, 1f);
            sun.intensity = 1.1f;

            GameObject cyanFillObject = new GameObject("Validation Cyan Fill");
            cyanFillObject.transform.SetParent(parent);
            cyanFillObject.transform.position = new Vector3(-3.2f, 2.2f, -2.4f);
            Light cyanFill = cyanFillObject.AddComponent<Light>();
            cyanFill.type = LightType.Point;
            cyanFill.color = new Color(0f, 0.9f, 1f);
            cyanFill.intensity = 1.55f;
            cyanFill.range = 8f;
            cyanFill.shadows = LightShadows.None;

            GameObject magentaFillObject = new GameObject("Validation Magenta Fill");
            magentaFillObject.transform.SetParent(parent);
            magentaFillObject.transform.position = new Vector3(3.2f, 2.2f, 3.2f);
            Light magentaFill = magentaFillObject.AddComponent<Light>();
            magentaFill.type = LightType.Point;
            magentaFill.color = new Color(1f, 0.08f, 0.9f);
            magentaFill.intensity = 1.25f;
            magentaFill.range = 7.5f;
            magentaFill.shadows = LightShadows.None;
        }

        private static Camera CreateCamera(Transform parent)
        {
            GameObject cameraObject = new GameObject("Validation Camera");
            cameraObject.transform.SetParent(parent);
            cameraObject.transform.position = new Vector3(0f, 3.35f, -7.45f);
            cameraObject.transform.rotation = LookAt(cameraObject.transform.position, new Vector3(0f, 1.05f, 0.55f));

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.015f, 0.018f, 0.025f);
            camera.cullingMask = 1 << ValidationLayer;
            camera.fieldOfView = 47f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 80f;
            return camera;
        }

        private static Camera CreateCloseupCamera(Transform parent)
        {
            GameObject cameraObject = new GameObject("Validation Material Closeup Camera");
            cameraObject.transform.SetParent(parent);
            cameraObject.transform.position = new Vector3(3.36f, 1.12f, -2.58f);
            cameraObject.transform.rotation = LookAt(cameraObject.transform.position, new Vector3(4.42f, 0.63f, -0.86f));

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.015f, 0.018f, 0.025f);
            camera.cullingMask = 1 << ValidationLayer;
            camera.fieldOfView = 25f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 40f;
            return camera;
        }

        private static void CreateColliderPreview(Transform pickupRoot, Material material)
        {
            SphereCollider collider = pickupRoot.GetComponent<SphereCollider>();
            if (collider == null)
            {
                return;
            }

            GameObject preview = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            preview.name = "Collider Preview";
            preview.transform.SetParent(pickupRoot);
            preview.transform.localPosition = collider.center;
            preview.transform.localRotation = Quaternion.identity;
            preview.transform.localScale = Vector3.one * (collider.radius * 2f);
            UnityEngine.Object.DestroyImmediate(preview.GetComponent<SphereCollider>());

            MeshRenderer renderer = preview.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void CreateLabel(Transform parent, string label, Vector3 position)
        {
            GameObject labelObject = new GameObject("Label " + label);
            labelObject.transform.SetParent(parent);
            labelObject.transform.position = position;
            labelObject.transform.rotation = Quaternion.Euler(64f, 0f, 0f);

            TextMesh text = labelObject.AddComponent<TextMesh>();
            text.text = label;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.fontSize = 54;
            text.characterSize = 0.035f;
            text.color = Color.white;
        }

        private static void RenderPreview(Camera camera, string previewPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ToAbsolutePath(previewPath)));

            RenderTexture renderTexture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;

            camera.targetTexture = renderTexture;
            RenderTexture.active = renderTexture;
            camera.Render();

            Texture2D image = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0f, 0f, renderTexture.width, renderTexture.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(ToAbsolutePath(previewPath), image.EncodeToPNG());

            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            UnityEngine.Object.DestroyImmediate(image);
            renderTexture.Release();
            UnityEngine.Object.DestroyImmediate(renderTexture);
            AssetDatabase.ImportAsset(previewPath, ImportAssetOptions.ForceUpdate);
        }

        private static Material CreateOrUpdateFloorMaterial()
        {
            Material material = LoadOrCreateMaterial(FloorMaterialPath);
            material.SetColor("_Color", new Color(0.03f, 0.034f, 0.052f, 1f));
            material.SetColor("_EmissionColor", new Color(0.008f, 0.015f, 0.027f, 1f));
            material.EnableKeyword("_EMISSION");
            material.renderQueue = (int)RenderQueue.Geometry;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CreateOrUpdateColliderMaterial()
        {
            Material material = LoadOrCreateMaterial(ColliderMaterialPath);
            material.SetColor("_Color", new Color(0f, 0.9f, 1f, 0.035f));
            material.SetColor("_EmissionColor", new Color(0f, 0.45f, 0.58f, 0.1f));
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_ALPHABLEND_ON");
            material.EnableKeyword("_EMISSION");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LoadOrCreateMaterial(string path)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Quaternion LookAt(Vector3 from, Vector3 to)
        {
            return Quaternion.LookRotation(to - from, Vector3.up);
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                SetLayerRecursively(root.transform.GetChild(i).gameObject, layer);
            }
        }

        private static string ToAbsolutePath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath).Replace('/', Path.DirectorySeparatorChar);
        }
    }
}
