using System.Collections.Generic;
using System.IO;
using NeonRoyale.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRoyale.EditorTools
{
    public static class MedkitMapSpawnInstaller
    {
        private const string ScenePath = "Assets/Scenes/NeonDistrict.unity";
        private const string SpawnerName = "Medkit Pickup Spawner";
        private const string VersionMarkerPath = "Assets/Resources/Items/World/Medkit/MedkitMapSpawner.version.txt";
        private const string InstallerVersion = "2_auto_reinstall_after_prototype_build";
        private const int DesiredSpawnCount = 12;

        private const string CommonPrefabPath = "Assets/Resources/Items/World/Medkit/Pickups/NR_Pickup_Medkit_Common.prefab";
        private const string RarePrefabPath = "Assets/Resources/Items/World/Medkit/Pickups/NR_Pickup_Medkit_Rare.prefab";
        private const string EpicPrefabPath = "Assets/Resources/Items/World/Medkit/Pickups/NR_Pickup_Medkit_Epic.prefab";
        private const string LegendaryPrefabPath = "Assets/Resources/Items/World/Medkit/Pickups/NR_Pickup_Medkit_Legendary.prefab";

        [InitializeOnLoadMethod]
        private static void QueueInstallIfNeeded()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += TryInstallIfNeeded;
        }

        private static void TryInstallIfNeeded()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryInstallIfNeeded;
                return;
            }

            if (HasCurrentInstall())
            {
                return;
            }

            InstallSpawner();
        }

        [MenuItem("Neon Royale/Items/Install Medkit Map Spawner")]
        public static void InstallSpawner()
        {
            EnsureMedkitPrefabs();

            GameObject commonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CommonPrefabPath);
            GameObject rarePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RarePrefabPath);
            GameObject epicPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EpicPrefabPath);
            GameObject legendaryPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LegendaryPrefabPath);
            if (commonPrefab == null || rarePrefab == null || epicPrefab == null || legendaryPrefab == null)
            {
                Debug.LogError("Cannot install medkit map spawner because one or more medkit pickup prefabs are missing.");
                return;
            }

            Scene previousActiveScene = SceneManager.GetActiveScene();
            bool closeSceneAfterInstall;
            Scene scene = GetOrOpenScene(out closeSceneAfterInstall);
            if (!scene.IsValid())
            {
                Debug.LogError("Cannot open target scene for medkit spawner: " + ScenePath);
                return;
            }

            EditorSceneManager.SetActiveScene(scene);

            GameObject spawnerObject = FindSpawnerObject(scene);
            if (spawnerObject == null)
            {
                spawnerObject = new GameObject(SpawnerName);
                SceneManager.MoveGameObjectToScene(spawnerObject, scene);
            }

            spawnerObject.name = SpawnerName;
            spawnerObject.transform.position = Vector3.zero;
            spawnerObject.transform.rotation = Quaternion.identity;
            spawnerObject.transform.localScale = Vector3.one;

            MedkitPickupSpawner spawner = spawnerObject.GetComponent<MedkitPickupSpawner>();
            if (spawner == null)
            {
                spawner = spawnerObject.AddComponent<MedkitPickupSpawner>();
            }

            SerializedObject serializedSpawner = new SerializedObject(spawner);
            serializedSpawner.FindProperty("commonPrefab").objectReferenceValue = commonPrefab;
            serializedSpawner.FindProperty("rarePrefab").objectReferenceValue = rarePrefab;
            serializedSpawner.FindProperty("epicPrefab").objectReferenceValue = epicPrefab;
            serializedSpawner.FindProperty("legendaryPrefab").objectReferenceValue = legendaryPrefab;
            serializedSpawner.FindProperty("spawnOnStart").boolValue = true;
            serializedSpawner.FindProperty("spawnCount").intValue = DesiredSpawnCount;
            serializedSpawner.FindProperty("spawnCenter").vector3Value = Vector3.zero;
            serializedSpawner.FindProperty("spawnRadius").floatValue = 58f;
            serializedSpawner.FindProperty("minimumSeparation").floatValue = 11f;
            serializedSpawner.FindProperty("maximumGroundHeight").floatValue = 1.25f;
            serializedSpawner.FindProperty("navMeshSampleDistance").floatValue = 8f;
            serializedSpawner.FindProperty("maxAttemptsPerPickup").intValue = 140;
            serializedSpawner.FindProperty("useDeterministicSeed").boolValue = false;
            serializedSpawner.FindProperty("deterministicSeed").intValue = 7319;
            serializedSpawner.FindProperty("obstacleMask").intValue = ~0;
            serializedSpawner.FindProperty("clearanceHalfExtents").vector3Value = new Vector3(0.95f, 0.65f, 0.78f);
            serializedSpawner.FindProperty("clearanceGroundLift").floatValue = 0.1f;
            serializedSpawner.FindProperty("overheadClearance").floatValue = 2.4f;
            serializedSpawner.FindProperty("overheadRadius").floatValue = 0.45f;
            serializedSpawner.FindProperty("groundOffset").floatValue = 0.04f;
            serializedSpawner.FindProperty("commonWeight").floatValue = 0.55f;
            serializedSpawner.FindProperty("rareWeight").floatValue = 0.28f;
            serializedSpawner.FindProperty("epicWeight").floatValue = 0.13f;
            serializedSpawner.FindProperty("legendaryWeight").floatValue = 0.04f;
            serializedSpawner.ApplyModifiedPropertiesWithoutUndo();

            List<Vector3> validationPositions = new List<Vector3>();
            int validPositions = spawner.GenerateSpawnPositions(validationPositions);

            EditorUtility.SetDirty(spawnerObject);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            WriteVersionMarker();

            if (previousActiveScene.IsValid())
            {
                EditorSceneManager.SetActiveScene(previousActiveScene);
            }

            if (closeSceneAfterInstall)
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Installed medkit map spawner in " + ScenePath + ". Validated spawn candidates: " + validPositions + "/" + DesiredSpawnCount + ".");
        }

        private static void EnsureMedkitPrefabs()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(LegendaryPrefabPath) == null)
            {
                MedkitWorldPrefabBuilder.BuildMedkitRarityPrefabs();
            }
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

        private static GameObject FindSpawnerObject(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root.name == SpawnerName)
                {
                    return root;
                }

                MedkitPickupSpawner spawner = root.GetComponentInChildren<MedkitPickupSpawner>(true);
                if (spawner != null)
                {
                    return spawner.gameObject;
                }
            }

            return null;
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

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene loadedScene = SceneManager.GetSceneAt(i);
                if (loadedScene.path == ScenePath)
                {
                    return FindSpawnerObject(loadedScene) != null;
                }
            }

            string scenePath = ToAbsolutePath(ScenePath);
            return File.Exists(scenePath) && File.ReadAllText(scenePath).Contains("m_Name: " + SpawnerName);
        }

        private static string ToAbsolutePath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath).Replace('/', Path.DirectorySeparatorChar);
        }
    }
}
