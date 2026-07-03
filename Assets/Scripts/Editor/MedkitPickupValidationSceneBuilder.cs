using System.IO;
using NeonRoyale.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NeonRoyale.EditorTools
{
    public static class MedkitPickupValidationSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MedkitPickupValidation.unity";
        private const string PreviewPath = "Assets/ArtSource/Items/Medkit3D/Previews/NR_Medkit_UnityRarityValidation.png";
        private const string VersionMarkerPath = "Assets/ArtSource/Items/Medkit3D/Previews/NR_Medkit_UnityRarityValidation.version.txt";
        private const string BuilderVersion = "13_medkit_heal_values_and_legendary_invulnerability";
        private const string PickupsFolder = "Assets/Resources/Items/World/Medkit/Pickups";
        private const string MaterialsFolder = "Assets/Resources/Items/World/Medkit/Materials";
        private const string FloorMaterialPath = MaterialsFolder + "/NR_Medkit_ValidationFloor.mat";
        private const string ColliderMaterialPath = MaterialsFolder + "/NR_Medkit_ColliderPreview.mat";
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

        [MenuItem("Neon Royale/Items/Create Medkit Pickup Validation Scene")]
        public static void BuildValidationScene()
        {
            EnsureMedkitPrefabs();

            GameObject[] pickupPrefabs = LoadPickupPrefabs();
            for (int i = 0; i < pickupPrefabs.Length; i++)
            {
                if (pickupPrefabs[i] == null)
                {
                    Debug.LogError("Missing medkit pickup prefab. Build the rarity prefabs first.");
                    return;
                }
            }

            Material floorMaterial = CreateOrUpdateFloorMaterial();
            Material colliderMaterial = CreateOrUpdateColliderMaterial();

            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(scene);

            GameObject root = new GameObject("Medkit Pickup Validation");
            CreateFloor(root.transform, floorMaterial);
            CreateLighting(root.transform);

            string[] names = { "COMMON", "RARE", "EPIC", "LEGENDARY" };
            float[] positions = { -3.75f, -1.25f, 1.25f, 3.75f };
            for (int i = 0; i < pickupPrefabs.Length; i++)
            {
                GameObject pickup = PrefabUtility.InstantiatePrefab(pickupPrefabs[i], scene) as GameObject;
                if (pickup == null)
                {
                    pickup = Object.Instantiate(pickupPrefabs[i]);
                    SceneManager.MoveGameObjectToScene(pickup, scene);
                }

                pickup.name = "Validation " + names[i] + " Medkit";
                pickup.transform.SetParent(root.transform);
                pickup.transform.position = new Vector3(positions[i], 0f, 0f);
                pickup.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

                CreateColliderPreview(pickup.transform, colliderMaterial);
                CreateLabel(root.transform, names[i], pickup.transform.position + new Vector3(0f, 1.65f, 0f));

            }

            SetLayerRecursively(root, ValidationLayer);
            Camera camera = CreateCamera(root.transform);
            EditorSceneManager.SaveScene(scene, ScenePath);
            RenderPreview(camera);
            File.WriteAllText(ToAbsolutePath(VersionMarkerPath), BuilderVersion);
            AssetDatabase.ImportAsset(VersionMarkerPath, ImportAssetOptions.ForceUpdate);

            if (previousActiveScene.IsValid())
            {
                EditorSceneManager.SetActiveScene(previousActiveScene);
            }

            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Built medkit pickup validation scene and preview: " + ScenePath);
        }

        private static void EnsureMedkitPrefabs()
        {
            MedkitWorldPrefabBuilder.BuildMedkitRarityPrefabs();
        }

        private static GameObject[] LoadPickupPrefabs()
        {
            return new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(PickupsFolder + "/NR_Pickup_Medkit_Common.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(PickupsFolder + "/NR_Pickup_Medkit_Rare.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(PickupsFolder + "/NR_Pickup_Medkit_Epic.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(PickupsFolder + "/NR_Pickup_Medkit_Legendary.prefab")
            };
        }

        private static void CreateFloor(Transform parent, Material material)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Validation Floor";
            floor.transform.SetParent(parent);
            floor.transform.position = new Vector3(0f, -0.055f, 0f);
            floor.transform.localScale = new Vector3(10.4f, 0.1f, 3.5f);
            Object.DestroyImmediate(floor.GetComponent<BoxCollider>());
            floor.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void CreateLighting(Transform parent)
        {
            GameObject sunObject = new GameObject("Validation Directional Light");
            sunObject.transform.SetParent(parent);
            sunObject.transform.rotation = Quaternion.Euler(50f, -28f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.86f, 0.94f, 1f);
            sun.intensity = 1.15f;

            GameObject fillObject = new GameObject("Validation Neon Fill");
            fillObject.transform.SetParent(parent);
            fillObject.transform.position = new Vector3(0f, 2.2f, -2.4f);
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.15f, 0.95f, 1f);
            fill.intensity = 1.6f;
            fill.range = 8f;
            fill.shadows = LightShadows.None;
        }

        private static Camera CreateCamera(Transform parent)
        {
            GameObject cameraObject = new GameObject("Validation Camera");
            cameraObject.transform.SetParent(parent);
            cameraObject.transform.position = new Vector3(0f, 3.35f, -6.8f);
            cameraObject.transform.rotation = LookAt(cameraObject.transform.position, new Vector3(0f, 0.55f, 0f));

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.015f, 0.018f, 0.025f);
            camera.cullingMask = 1 << ValidationLayer;
            camera.fieldOfView = 48f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 70f;
            return camera;
        }

        private static void CreateColliderPreview(Transform pickupRoot, Material material)
        {
            BoxCollider collider = pickupRoot.GetComponent<BoxCollider>();
            if (collider == null)
            {
                return;
            }

            GameObject preview = GameObject.CreatePrimitive(PrimitiveType.Cube);
            preview.name = "Collider Preview";
            preview.transform.SetParent(pickupRoot);
            preview.transform.localPosition = collider.center;
            preview.transform.localRotation = Quaternion.identity;
            preview.transform.localScale = collider.size;
            Object.DestroyImmediate(preview.GetComponent<BoxCollider>());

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

        private static void RenderPreview(Camera camera)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ToAbsolutePath(PreviewPath)));

            RenderTexture renderTexture = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;

            camera.targetTexture = renderTexture;
            RenderTexture.active = renderTexture;
            camera.Render();

            Texture2D image = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0f, 0f, renderTexture.width, renderTexture.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(ToAbsolutePath(PreviewPath), image.EncodeToPNG());

            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            Object.DestroyImmediate(image);
            renderTexture.Release();
            Object.DestroyImmediate(renderTexture);
            AssetDatabase.ImportAsset(PreviewPath, ImportAssetOptions.ForceUpdate);
        }

        private static Material CreateOrUpdateFloorMaterial()
        {
            Material material = LoadOrCreateMaterial(FloorMaterialPath);
            material.SetColor("_Color", new Color(0.035f, 0.043f, 0.055f, 1f));
            material.SetColor("_EmissionColor", new Color(0.006f, 0.018f, 0.025f, 1f));
            material.EnableKeyword("_EMISSION");
            material.renderQueue = (int)RenderQueue.Geometry;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CreateOrUpdateColliderMaterial()
        {
            Material material = LoadOrCreateMaterial(ColliderMaterialPath);
            material.SetColor("_Color", new Color(0f, 0.9f, 1f, 0.045f));
            material.SetColor("_EmissionColor", new Color(0f, 0.45f, 0.58f, 0.12f));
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
