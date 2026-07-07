using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NeonRoyale.EditorTools
{
    public static class PandaUnityAIBaseInstaller
    {
        private const string GeneratedRoot = "Assets/ArtSource/Characters/Panda/UnityAI/Generated";
        private const string GeneratedSegmentedRoot = "Assets/ArtSource/Characters/Panda/UnityAI/GeneratedSegmented";
        private const string SourceModelPath = GeneratedRoot + "/Panda_BaseBody_UnityAI.prefab";
        private const string FullOutfitSourcePath = GeneratedRoot + "/Panda_FullOutfit_UnityAI.prefab";
        private const string SegmentedOutfitSourcePath = GeneratedSegmentedRoot + "/Panda_ModularOutfit_Segmented_UnityAI.prefab";
        private const string PrefabFolder = "Assets/Prefabs/Characters/Validation";
        private const string PiecePrefabFolder = PrefabFolder + "/PandaUnityAIWardrobePieces";
        private const string BasePrefabPath = PrefabFolder + "/NR_Character_Panda_UnityAI_BaseValidation.prefab";
        private const string FullOutfitPrefabPath = PrefabFolder + "/NR_Character_Panda_UnityAI_FullOutfitValidation.prefab";
        private const string ModularAssemblyPrefabPath = PrefabFolder + "/NR_Character_Panda_UnityAI_ModularAssemblyValidation.prefab";
        private const string SegmentedOutfitPrefabPath = PrefabFolder + "/NR_Character_Panda_UnityAI_SegmentedOutfitValidation.prefab";
        private const string ScenePath = "Assets/Scenes/PandaUnityAIBaseValidation.unity";
        private const string AutoRunMarkerPath = "Temp/RunPandaUnityAIBaseInstaller.marker";
        private const float TargetHeightMeters = 1.75f;

        private static readonly WardrobePreviewPiece[] WardrobePieces =
        {
            new WardrobePreviewPiece("Torso", "Chaqueta + playera", GeneratedRoot + "/Panda_Torso_JacketShirt_UnityAI.prefab", Vector3.zero),
            new WardrobePreviewPiece("Legs", "Pantalon cargo", GeneratedRoot + "/Panda_Legs_CargoPants_UnityAI.prefab", Vector3.zero),
            new WardrobePreviewPiece("Feet", "Zapatillas neon", GeneratedRoot + "/Panda_Feet_NeonSneakers_UnityAI.prefab", Vector3.zero),
            new WardrobePreviewPiece("Hands", "Guantes tacticos", GeneratedRoot + "/Panda_Hands_Gloves_UnityAI.prefab", Vector3.zero),
            new WardrobePreviewPiece("Face", "Lentes neon", GeneratedRoot + "/Panda_Face_Glasses_UnityAI.prefab", Vector3.zero),
            new WardrobePreviewPiece("Neck", "Collar dorado", GeneratedRoot + "/Panda_Neck_Medallion_UnityAI.prefab", Vector3.zero),
            new WardrobePreviewPiece("Waist", "Cadena de cintura", GeneratedRoot + "/Panda_Waist_Chain_UnityAI.prefab", Vector3.zero)
        };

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

            string markerPath = ToProjectAbsolutePath(AutoRunMarkerPath);
            if (!File.Exists(markerPath))
            {
                return;
            }

            File.Delete(markerPath);
            InstallPreview();
        }

        [MenuItem("Neon Royale/Characters/Install Unity AI Panda Base Preview")]
        public static void InstallPreview()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SourceModelPath);
            if (modelAsset == null)
            {
                Debug.LogError("Missing Unity AI Panda source model at " + SourceModelPath);
                return;
            }

            GameObject fullOutfitAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FullOutfitSourcePath);
            if (fullOutfitAsset == null)
            {
                Debug.LogError("Missing Unity AI Panda full outfit model at " + FullOutfitSourcePath);
                return;
            }

            EnsureFolders();
            GameObject basePrefabRoot = BuildBasePrefab(modelAsset, "NR_Character_Panda_UnityAI_BaseValidation", "Panda Unity AI Base Body");
            SavePrefab(basePrefabRoot, BasePrefabPath);

            GameObject fullOutfitRoot = BuildFullOutfitPrefab(fullOutfitAsset);
            SavePrefab(fullOutfitRoot, FullOutfitPrefabPath);

            GameObject modularAssemblyRoot = BuildModularAssemblyPrefab(modelAsset);
            SavePrefab(modularAssemblyRoot, ModularAssemblyPrefabPath);

            GameObject segmentedOutfitAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SegmentedOutfitSourcePath);
            if (segmentedOutfitAsset != null)
            {
                GameObject segmentedOutfitRoot = BuildBasePrefab(segmentedOutfitAsset, "NR_Character_Panda_UnityAI_SegmentedOutfitValidation", "Panda Unity AI Segmented Outfit");
                SavePrefab(segmentedOutfitRoot, SegmentedOutfitPrefabPath);
            }
            else
            {
                Debug.LogWarning("Unity AI segmented outfit source was not found yet: " + SegmentedOutfitSourcePath);
            }

            BuildSeparatePiecePrefabs();
            BuildValidationScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Installed Unity AI Panda base, full outfit, and modular wardrobe previews.");
        }

        private static GameObject BuildBasePrefab(GameObject modelAsset, string rootName, string modelInstanceName)
        {
            GameObject root = new GameObject(rootName);
            GameObject visualRoot = new GameObject("Final Panda 3D Visual");
            visualRoot.transform.SetParent(root.transform, false);

            GameObject modelInstance = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
            if (modelInstance == null)
            {
                UnityEngine.Object.DestroyImmediate(root);
                return null;
            }

            modelInstance.name = modelInstanceName;
            modelInstance.transform.SetParent(visualRoot.transform, false);
            modelInstance.transform.localPosition = Vector3.zero;
            modelInstance.transform.localRotation = Quaternion.identity;
            modelInstance.transform.localScale = Vector3.one;

            StripImportedRuntimeComponents(modelInstance);
            RemoveImportedHelpers(modelInstance.transform);
            ChooseMostVerticalOrientation(modelInstance.transform);
            NormalizeToPlayableScale(visualRoot.transform);
            PolishRenderers(visualRoot);
            return root;
        }

        private static GameObject BuildFullOutfitPrefab(GameObject modelAsset)
        {
            GameObject root = BuildBasePrefab(modelAsset, "NR_Character_Panda_UnityAI_FullOutfitValidation", "Panda Unity AI Full Outfit");
            if (root == null)
            {
                return null;
            }

            PolishRenderers(root);
            return root;
        }

        private static GameObject BuildModularAssemblyPrefab(GameObject modelAsset)
        {
            GameObject root = BuildBasePrefab(modelAsset, "NR_Character_Panda_UnityAI_ModularAssemblyValidation", "Panda Unity AI Base Body");
            if (root == null)
            {
                return null;
            }

            Transform visualRoot = root.transform.Find("Final Panda 3D Visual");
            GameObject wardrobeRoot = new GameObject("Wardrobe Slots - Unity AI Modular Fit");
            wardrobeRoot.transform.SetParent(visualRoot != null ? visualRoot : root.transform, false);
            for (int i = 0; i < WardrobePieces.Length; i++)
            {
                GameObject piece = InstantiatePieceUnder(WardrobePieces[i], wardrobeRoot.transform, true);
                if (piece != null && visualRoot != null)
                {
                    FitPieceToBasePreview(piece, visualRoot, WardrobePieces[i].SlotKey);
                }
            }

            PolishRenderers(root);
            return root;
        }

        private static void BuildSeparatePiecePrefabs()
        {
            for (int i = 0; i < WardrobePieces.Length; i++)
            {
                WardrobePreviewPiece piece = WardrobePieces[i];
                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(piece.SourcePrefabPath);
                if (source == null)
                {
                    Debug.LogWarning("Missing Panda wardrobe piece source: " + piece.SourcePrefabPath);
                    continue;
                }

                GameObject root = new GameObject("NR_Panda_UnityAI_" + piece.SlotKey + "_PreviewPiece");
                InstantiatePieceUnder(piece, root.transform, false);
                NormalizePreviewPiece(root);
                PolishRenderers(root);

                string prefabPath = PiecePrefabFolder + "/NR_Panda_UnityAI_" + piece.SlotKey + "_PreviewPiece.prefab";
                SavePrefab(root, prefabPath);
            }
        }

        private static GameObject InstantiatePieceUnder(WardrobePreviewPiece piece, Transform parent, bool keepPlayablePlacement)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(piece.SourcePrefabPath);
            if (source == null)
            {
                return null;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
            if (instance == null)
            {
                return null;
            }

            instance.name = piece.SlotKey + " - " + piece.DisplayName;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = keepPlayablePlacement ? piece.LocalOffset : Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            StripImportedRuntimeComponents(instance);
            RemoveImportedHelpers(instance.transform);
            return instance;
        }

        private static void NormalizePreviewPiece(GameObject root)
        {
            Bounds bounds = CalculateRendererBounds(root);
            if (bounds.size.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            float maxAxis = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (maxAxis > 1.35f)
            {
                root.transform.localScale = Vector3.one * (1.35f / maxAxis);
            }

            bounds = CalculateRendererBounds(root);
            root.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        }

        private static void BuildValidationScene()
        {
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePrefabPath);
            GameObject fullOutfitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FullOutfitPrefabPath);
            GameObject modularPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModularAssemblyPrefabPath);
            GameObject segmentedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SegmentedOutfitPrefabPath);
            if (basePrefab == null || fullOutfitPrefab == null || modularPrefab == null)
            {
                Debug.LogError("Missing Unity AI Panda preview prefabs before scene build.");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreatePreviewInstance(basePrefab, "Panda IA - cuerpo base", new Vector3(-2.1f, 0f, 0f), 160f);
            CreatePreviewInstance(fullOutfitPrefab, "Panda IA - atuendo completo", new Vector3(0f, 0f, 0f), 200f);
            CreatePreviewInstance(modularPrefab, "Panda IA - modular por piezas", new Vector3(2.1f, 0f, 0f), 200f);
            if (segmentedPrefab != null)
            {
                CreatePreviewInstance(segmentedPrefab, "Panda IA - outfit segmentado", new Vector3(4.2f, 0f, 0f), 200f);
            }

            for (int i = 0; i < WardrobePieces.Length; i++)
            {
                string prefabPath = PiecePrefabFolder + "/NR_Panda_UnityAI_" + WardrobePieces[i].SlotKey + "_PreviewPiece.prefab";
                GameObject piecePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (piecePrefab == null)
                {
                    continue;
                }

                float x = -3.0f + (i % 4) * 0.85f;
                float z = 2.25f + (i / 4) * 0.85f;
                CreatePreviewInstance(piecePrefab, WardrobePieces[i].DisplayName, new Vector3(x, 0f, z), 180f);
            }

            CreateLights();
            CreateCamera();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void CreatePreviewInstance(GameObject prefab, string label, Vector3 position, float yaw)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null)
            {
                return;
            }

            instance.name = label;
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject labelObject = new GameObject(label + " Label");
            labelObject.transform.position = position + new Vector3(0f, 2.05f, 0f);
            labelObject.transform.rotation = Quaternion.Euler(68f, 180f, 0f);
            TextMesh text = labelObject.AddComponent<TextMesh>();
            text.text = label;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.characterSize = 0.08f;
            text.color = new Color(0f, 0.9f, 1f, 1f);
        }

        private static void CreateLights()
        {
            GameObject keyLight = new GameObject("Key Light");
            Light key = keyLight.AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.25f;
            keyLight.transform.rotation = Quaternion.Euler(48f, -38f, 0f);

            GameObject cyanRim = new GameObject("Cyan Rim Light");
            Light cyan = cyanRim.AddComponent<Light>();
            cyan.type = LightType.Point;
            cyan.color = new Color(0f, 0.85f, 1f, 1f);
            cyan.intensity = 2.3f;
            cyan.range = 4.4f;
            cyanRim.transform.position = new Vector3(-2.4f, 1.1f, -1.1f);

            GameObject magentaRim = new GameObject("Magenta Rim Light");
            Light magenta = magentaRim.AddComponent<Light>();
            magenta.type = LightType.Point;
            magenta.color = new Color(1f, 0f, 0.76f, 1f);
            magenta.intensity = 1.75f;
            magenta.range = 4.2f;
            magentaRim.transform.position = new Vector3(2.4f, 0.95f, -0.8f);
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Validation Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.transform.position = new Vector3(0.65f, 1.8f, -7.45f);
            camera.transform.LookAt(new Vector3(0.95f, 0.95f, 0.75f));
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
        }

        private static void FitPieceToBasePreview(GameObject piece, Transform visualRoot, string slotKey)
        {
            Bounds baseBounds = CalculateRendererBounds(visualRoot.gameObject);
            Bounds pieceBounds = CalculateRendererBounds(piece);
            if (baseBounds.size.sqrMagnitude <= 0.0001f || pieceBounds.size.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            SlotFit slotFit = GetSlotFit(slotKey, baseBounds);
            float scale = GetUniformScaleToFit(pieceBounds.size, slotFit.TargetSize);
            piece.transform.localScale = piece.transform.localScale * scale;

            pieceBounds = CalculateRendererBounds(piece);
            Vector3 targetCenter = slotFit.TargetCenter;
            piece.transform.position += targetCenter - pieceBounds.center;
        }

        private static SlotFit GetSlotFit(string slotKey, Bounds baseBounds)
        {
            float height = baseBounds.size.y;
            float width = Mathf.Max(baseBounds.size.x, 0.001f);
            float depth = Mathf.Max(baseBounds.size.z, 0.001f);
            float minY = baseBounds.min.y;
            Vector3 center = baseBounds.center;

            switch (slotKey)
            {
                case "Torso":
                    return new SlotFit(
                        new Vector3(width * 1.05f, height * 0.48f, depth * 1.05f),
                        new Vector3(center.x, minY + height * 0.64f, center.z));
                case "Legs":
                    return new SlotFit(
                        new Vector3(width * 0.9f, height * 0.44f, depth * 0.9f),
                        new Vector3(center.x, minY + height * 0.34f, center.z));
                case "Feet":
                    return new SlotFit(
                        new Vector3(width * 0.95f, height * 0.17f, depth * 1.05f),
                        new Vector3(center.x, minY + height * 0.065f, center.z));
                case "Hands":
                    return new SlotFit(
                        new Vector3(width * 0.82f, height * 0.24f, depth * 0.62f),
                        new Vector3(center.x, minY + height * 0.49f, center.z));
                case "Face":
                    return new SlotFit(
                        new Vector3(width * 0.58f, height * 0.11f, depth * 0.18f),
                        new Vector3(center.x, minY + height * 0.83f, center.z));
                case "Neck":
                    return new SlotFit(
                        new Vector3(width * 0.58f, height * 0.19f, depth * 0.32f),
                        new Vector3(center.x, minY + height * 0.69f, center.z));
                case "Waist":
                    return new SlotFit(
                        new Vector3(width * 0.72f, height * 0.17f, depth * 0.28f),
                        new Vector3(center.x, minY + height * 0.47f, center.z));
                default:
                    return new SlotFit(baseBounds.size * 0.45f, center);
            }
        }

        private static float GetUniformScaleToFit(Vector3 sourceSize, Vector3 targetSize)
        {
            float sourceX = Mathf.Max(sourceSize.x, 0.001f);
            float sourceY = Mathf.Max(sourceSize.y, 0.001f);
            float sourceZ = Mathf.Max(sourceSize.z, 0.001f);
            float scaleX = targetSize.x / sourceX;
            float scaleY = targetSize.y / sourceY;
            float scaleZ = targetSize.z / sourceZ;
            return Mathf.Min(scaleX, scaleY, scaleZ);
        }

        private static void SavePrefab(GameObject root, string path)
        {
            if (root == null)
            {
                return;
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void ChooseMostVerticalOrientation(Transform modelRoot)
        {
            Quaternion[] candidates =
            {
                Quaternion.identity,
                Quaternion.Euler(90f, 0f, 0f),
                Quaternion.Euler(-90f, 0f, 0f),
                Quaternion.Euler(0f, 0f, 90f),
                Quaternion.Euler(0f, 0f, -90f)
            };

            Quaternion bestRotation = modelRoot.localRotation;
            float bestHeight = -1f;
            for (int i = 0; i < candidates.Length; i++)
            {
                modelRoot.localRotation = candidates[i];
                Bounds bounds = CalculateRendererBounds(modelRoot.gameObject);
                if (bounds.size.y > bestHeight)
                {
                    bestHeight = bounds.size.y;
                    bestRotation = candidates[i];
                }
            }

            modelRoot.localRotation = bestRotation;
        }

        private static void NormalizeToPlayableScale(Transform visualRoot)
        {
            Bounds bounds = CalculateRendererBounds(visualRoot.gameObject);
            if (bounds.size.y <= 0.0001f)
            {
                return;
            }

            float scale = TargetHeightMeters / bounds.size.y;
            visualRoot.localScale = Vector3.one * scale;

            bounds = CalculateRendererBounds(visualRoot.gameObject);
            Vector3 offset = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            visualRoot.position += offset;
        }

        private static Bounds CalculateRendererBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(root.transform.position, Vector3.zero);
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        private static void PolishRenderers(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = ShadowCastingMode.On;
                renderers[i].receiveShadows = true;
            }
        }

        private static void RemoveImportedHelpers(Transform root)
        {
            Camera[] cameras = root.GetComponentsInChildren<Camera>(true);
            for (int i = cameras.Length - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(cameras[i].gameObject);
            }

            Light[] lights = root.GetComponentsInChildren<Light>(true);
            for (int i = lights.Length - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(lights[i].gameObject);
            }
        }

        private static void StripImportedRuntimeComponents(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = colliders.Length - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(colliders[i]);
            }

            Rigidbody[] rigidbodies = root.GetComponentsInChildren<Rigidbody>(true);
            for (int i = rigidbodies.Length - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(rigidbodies[i]);
            }
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder("Assets/Prefabs/Characters");
            EnsureFolder(PrefabFolder);
            EnsureFolder(PiecePrefabFolder);
            EnsureFolder("Assets/Scenes");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folder = Path.GetFileName(path);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(folder))
            {
                return;
            }

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }

        private static string ToProjectAbsolutePath(string projectRelativePath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, projectRelativePath).Replace('/', Path.DirectorySeparatorChar);
        }

        private readonly struct WardrobePreviewPiece
        {
            public WardrobePreviewPiece(string slotKey, string displayName, string sourcePrefabPath, Vector3 localOffset)
            {
                SlotKey = slotKey;
                DisplayName = displayName;
                SourcePrefabPath = sourcePrefabPath;
                LocalOffset = localOffset;
            }

            public readonly string SlotKey;
            public readonly string DisplayName;
            public readonly string SourcePrefabPath;
            public readonly Vector3 LocalOffset;
        }

        private readonly struct SlotFit
        {
            public SlotFit(Vector3 targetSize, Vector3 targetCenter)
            {
                TargetSize = targetSize;
                TargetCenter = targetCenter;
            }

            public readonly Vector3 TargetSize;
            public readonly Vector3 TargetCenter;
        }
    }
}
