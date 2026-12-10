using System.IO;
using NeonRoyale.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRoyale.EditorTools
{
    public static class BlasterVisualInstaller
    {
        private const string ScenePath = "Assets/Scenes/NeonDistrict.unity";
        private const string CharacterFolder = "Assets/Prefabs/Characters";
        private const string VersionMarkerPath = "Assets/Resources/Items/World/Blaster/BlasterVisualInstaller.version.txt";
        private const string InstallerVersion = "10_substance_docmaps_prototype_build";
        private static readonly Vector3 EquippedHipPosition = new Vector3(0.78f, 1.24f, 0.54f);
        private static readonly Quaternion EquippedHipRotation = Quaternion.Euler(6f, -8f, -4f);

        [InitializeOnLoadMethod]
        private static void QueueInstallIfNeeded()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.playModeStateChanged -= GuardInstallDuringPlayModeTransition;
            EditorApplication.playModeStateChanged += GuardInstallDuringPlayModeTransition;
            EditorApplication.delayCall += TryInstallIfNeeded;
        }

        private static void GuardInstallDuringPlayModeTransition(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredPlayMode)
            {
                EditorApplication.delayCall -= TryInstallIfNeeded;
                return;
            }

            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall -= TryInstallIfNeeded;
                EditorApplication.delayCall += TryInstallIfNeeded;
            }
        }

        private static void TryInstallIfNeeded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.playModeStateChanged -= RetryInstallAfterPlayMode;
                EditorApplication.playModeStateChanged += RetryInstallAfterPlayMode;
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryInstallIfNeeded;
                return;
            }

            if (HasCurrentInstall())
            {
                return;
            }

            InstallVisuals();
        }

        private static void RetryInstallAfterPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            EditorApplication.playModeStateChanged -= RetryInstallAfterPlayMode;
            EditorApplication.delayCall += TryInstallIfNeeded;
        }

        [MenuItem("Neon Royale/Items/Install Blaster 3D Visuals")]
        public static void InstallVisuals()
        {
            InstallVisuals(true);
        }

        public static void InstallVisualsForPrototypeBuild()
        {
            InstallVisuals(false);
        }

        private static void InstallVisuals(bool rebuildBlasterPrefabs)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Skipping Neon Blaster visual install while Play Mode is active.");
                return;
            }

            if (rebuildBlasterPrefabs)
            {
                BlasterWorldPrefabBuilder.BuildBlasterRarityPrefabs();
            }

            int updatedCharacters = InstallCharacterVisuals();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.playModeStateChanged -= RetryInstallAfterPlayMode;
                EditorApplication.playModeStateChanged += RetryInstallAfterPlayMode;
                return;
            }

            int updatedPickups = InstallScenePickupVisuals();

            WriteVersionMarker();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Installed Neon Blaster 3D visuals. Updated characters: " + updatedCharacters + ", scene pickups: " + updatedPickups + ".");
        }

        private static int InstallCharacterVisuals()
        {
            GameObject equippedVisualPrefab = BlasterWorldPrefabBuilder.LoadEquippedVisualPrefab();
            if (equippedVisualPrefab == null)
            {
                Debug.LogError("Cannot install blaster equipped visuals because equipped visual prefab is missing.");
                return 0;
            }

            int updatedCount = 0;
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { CharacterFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (path.Contains("/Validation/"))
                {
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null)
                {
                    continue;
                }

                bool changed = false;
                Transform blaster = root.transform.Find("Equipped Energy Blaster");
                if (blaster == null)
                {
                    blaster = new GameObject("Equipped Energy Blaster").transform;
                    blaster.SetParent(root.transform);
                    blaster.localScale = Vector3.one;
                    changed = true;
                }

                if (blaster != null)
                {
                    blaster.localPosition = EquippedHipPosition;
                    blaster.localRotation = EquippedHipRotation;
                    changed = InstallVisualChild(blaster, equippedVisualPrefab) || changed;
                    if (changed)
                    {
                        HidePlaceholderRenderers(blaster);
                    }
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    updatedCount++;
                }

                PrefabUtility.UnloadPrefabContents(root);
            }

            return updatedCount;
        }

        private static int InstallScenePickupVisuals()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return 0;
            }

            Scene previousActiveScene = SceneManager.GetActiveScene();
            bool closeSceneAfterInstall;
            Scene scene = GetOrOpenScene(out closeSceneAfterInstall);
            if (!scene.IsValid())
            {
                Debug.LogError("Cannot open target scene for blaster visuals: " + ScenePath);
                return 0;
            }

            EditorSceneManager.SetActiveScene(scene);

            int updatedCount = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                WeaponPickup[] pickups = roots[i].GetComponentsInChildren<WeaponPickup>(true);
                for (int j = 0; j < pickups.Length; j++)
                {
                    if (InstallPickupVisual(pickups[j]))
                    {
                        updatedCount++;
                    }
                }
            }

            if (updatedCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            if (previousActiveScene.IsValid())
            {
                EditorSceneManager.SetActiveScene(previousActiveScene);
            }

            if (closeSceneAfterInstall)
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            return updatedCount;
        }

        private static bool InstallPickupVisual(WeaponPickup pickup)
        {
            if (pickup == null)
            {
                return false;
            }

            GameObject visualRoot = GetSerializedGameObject(pickup, "visualRoot");
            if (visualRoot == null)
            {
                return false;
            }

            GameObject rarityVisualPrefab = BlasterWorldPrefabBuilder.LoadRarityVisualPrefab(pickup.Rarity);
            if (rarityVisualPrefab == null)
            {
                return false;
            }

            bool changed = InstallVisualChild(visualRoot.transform, rarityVisualPrefab);
            if (changed)
            {
                HidePlaceholderRenderers(visualRoot.transform);
                Light visualLight = visualRoot.GetComponentInChildren<Light>(true);
                Light pickupLight = GetSerializedObject<Light>(pickup, "pickupLight");
                if (pickupLight != null && visualLight != null)
                {
                    pickupLight.color = visualLight.color;
                    pickupLight.intensity = Mathf.Max(pickupLight.intensity, visualLight.intensity);
                    pickupLight.range = Mathf.Max(pickupLight.range, visualLight.range);
                }

                EditorUtility.SetDirty(pickup.gameObject);
            }

            return changed;
        }

        private static bool InstallVisualChild(Transform parent, GameObject visualPrefab)
        {
            if (parent == null || visualPrefab == null)
            {
                return false;
            }

            RemoveExistingPhysicalVisual(parent);

            GameObject visual = PrefabUtility.InstantiatePrefab(visualPrefab) as GameObject;
            if (visual == null)
            {
                visual = UnityEngine.Object.Instantiate(visualPrefab);
            }

            visual.name = "Physical Neon Blaster Visual";
            visual.transform.SetParent(parent);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            return true;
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

        private static GameObject GetSerializedGameObject(UnityEngine.Object target, string propertyName)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            return property != null ? property.objectReferenceValue as GameObject : null;
        }

        private static T GetSerializedObject<T>(UnityEngine.Object target, string propertyName) where T : UnityEngine.Object
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            return property != null ? property.objectReferenceValue as T : null;
        }

        private static Scene GetOrOpenScene(out bool closeSceneAfterInstall)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loadedScene = SceneManager.GetSceneAt(i);
                if (loadedScene.path == ScenePath)
                {
                    closeSceneAfterInstall = false;
                    return loadedScene;
                }
            }

            closeSceneAfterInstall = true;
            return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        private static void WriteVersionMarker()
        {
            string absolutePath = ToAbsolutePath(VersionMarkerPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
            File.WriteAllText(absolutePath, InstallerVersion);
            AssetDatabase.ImportAsset(VersionMarkerPath, ImportAssetOptions.ForceUpdate);
        }

        private static bool HasCurrentInstall()
        {
            string markerPath = ToAbsolutePath(VersionMarkerPath);
            if (!File.Exists(markerPath) || File.ReadAllText(markerPath) != InstallerVersion)
            {
                return false;
            }

            string scenePath = ToAbsolutePath(ScenePath);
            if (!File.Exists(scenePath) || BlasterWorldPrefabBuilder.LoadEquippedVisualPrefab() == null)
            {
                return false;
            }

            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { CharacterFolder });
            return guids.Length > 0;
        }

        private static string ToAbsolutePath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath).Replace('/', Path.DirectorySeparatorChar);
        }
    }
}
