using System.IO;
using NeonRoyale.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRoyale.EditorTools
{
    public static class PandaCharacterValidationSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/PandaCharacterValidation.unity";
        private const string PandaPrefabPath = "Assets/Prefabs/Characters/Panda.prefab";
        private const string AutoRunMarkerPath = "Temp/RunPandaCharacterValidationScene.marker";

        private static double nextAutoBuildPollTime;

        [InitializeOnLoadMethod]
        private static void QueueAutoBuildIfRequested()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.update -= TryAutoBuildIfRequested;
            EditorApplication.update += TryAutoBuildIfRequested;
        }

        private static void TryAutoBuildIfRequested()
        {
            if (EditorApplication.timeSinceStartup < nextAutoBuildPollTime)
            {
                return;
            }

            nextAutoBuildPollTime = EditorApplication.timeSinceStartup + 1d;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            string markerPath = Path.GetFullPath(AutoRunMarkerPath);
            if (!File.Exists(markerPath))
            {
                return;
            }

            File.Delete(markerPath);
            BuildValidationScene();
        }

        [MenuItem("Neon Royale/Characters/Create Panda Character Validation Scene")]
        public static void BuildValidationScene()
        {
            // Validation should use the already-generated Panda visual; full rebuilds belong to the wardrobe installer.
            GameObject pandaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PandaPrefabPath);
            if (pandaPrefab == null)
            {
                Debug.LogError("Missing Panda prefab at " + PandaPrefabPath);
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject panda = PrefabUtility.InstantiatePrefab(pandaPrefab) as GameObject;
            if (panda != null)
            {
                panda.name = "Panda2Clean Validation Preview";
                panda.transform.position = Vector3.zero;
                panda.transform.rotation = Quaternion.Euler(0f, 160f, 0f);

                CharacterWardrobeController wardrobe = panda.GetComponent<CharacterWardrobeController>();
                if (wardrobe != null && wardrobe.DefaultPreset != null)
                {
                    wardrobe.ApplyPreset(wardrobe.DefaultPreset);
                    EditorUtility.SetDirty(panda);
                }
            }

            GameObject keyLight = new GameObject("Key Light");
            Light light = keyLight.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            keyLight.transform.rotation = Quaternion.Euler(45f, -35f, 0f);

            GameObject cyanRim = new GameObject("Cyan Rim Light");
            Light cyanLight = cyanRim.AddComponent<Light>();
            cyanLight.type = LightType.Point;
            cyanLight.color = new Color(0f, 0.85f, 1f, 1f);
            cyanLight.intensity = 2.2f;
            cyanLight.range = 3.2f;
            cyanRim.transform.position = new Vector3(-1.8f, 1.1f, -1.1f);

            GameObject magentaRim = new GameObject("Magenta Rim Light");
            Light magentaLight = magentaRim.AddComponent<Light>();
            magentaLight.type = LightType.Point;
            magentaLight.color = new Color(1f, 0f, 0.75f, 1f);
            magentaLight.intensity = 1.55f;
            magentaLight.range = 2.8f;
            magentaRim.transform.position = new Vector3(1.7f, 0.85f, -0.8f);

            GameObject cameraObject = new GameObject("Validation Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.transform.position = new Vector3(0.35f, 1.02f, -3.45f);
            camera.transform.LookAt(new Vector3(0f, 0.92f, 0f));
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 40f;
            scene.GetRootGameObjects();

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Created Panda2 clean validation scene at " + ScenePath);
        }
    }
}
