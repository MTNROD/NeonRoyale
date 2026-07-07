using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    internal static class PandaUnityAIGenerationBatchRunner
    {
        private const string MarkerPath = "Temp/RunPandaUnityAIGenerationBatch.marker";
        private const string SegmentedMarkerPath = "Temp/RunPandaUnityAISegmentedOutfit.marker";
        private const string LogPath = "Temp/NeonRoyaleUnityAIPandaGeneration.log";
        private const string SegmentedLogPath = "Temp/NeonRoyaleUnityAIPandaSegmentedOutfit.log";
        private const string OutputRoot = "Assets/ArtSource/Characters/Panda/UnityAI/Generated";
        private const string SegmentedOutputRoot = "Assets/ArtSource/Characters/Panda/UnityAI/GeneratedSegmented";
        private const string ReferenceRoot = "Assets/ArtSource/Characters/Panda/UnityAI/ReferencesTransparent";
        private static string activeLogPath = LogPath;
        private static double nextAutoRunPollTime;

        private static readonly (string Name, string Reference, string Prompt)[] Jobs =
        {
            (
                "Panda_BaseBody_UnityAI",
                "Panda_BaseBody_Reference.png",
                "Stylized anthropomorphic panda base body mannequin for a third person Unity action game, friendly strong leader proportions, 1.75 meter heroic game character, black and white panda fur, neutral A-pose or relaxed T-pose, no clothes, no accessories, clean full body 3D mesh, game-ready proportions, readable silhouette, centered pivot at feet."
            ),
            (
                "Panda_FullOutfit_UnityAI",
                "Panda_FullOutfit_Reference.png",
                "Complete modular outfit for the Neon Royale panda character: black leather neon jacket, black synthwave shirt, black cargo pants, neon cyan and magenta stripes, black tactical gloves, magenta neon sunglasses, gold paw medallion necklace, gold wallet chain, black high-top neon sneakers with cyan and magenta glowing soles. Game-ready 3D model, fitted to a robust panda body, centered and clean."
            ),
            (
                "Panda_Torso_JacketShirt_UnityAI",
                "Panda_Torso_JacketShirt_Reference.png",
                "Separate torso clothing asset only: black leather bomber jacket with hood and open front, black synthwave t-shirt underneath, cyan and magenta neon sleeve stripes, paw patches, zipper details, padded folds. No body, no head, no pants. Modular game-ready 3D clothing piece shaped to fit a robust panda torso."
            ),
            (
                "Panda_Legs_CargoPants_UnityAI",
                "Panda_Legs_CargoPants_Reference.png",
                "Separate pants asset only: black urban cargo jogger pants with elastic waistband, pockets, fabric wrinkles, cyan and magenta neon side stripes, gold wallet chain attachment. No body and no shoes. Modular game-ready 3D clothing piece shaped to fit short robust panda legs."
            ),
            (
                "Panda_Feet_NeonSneakers_UnityAI",
                "Panda_Feet_NeonSneakers_Reference.png",
                "Pair of separate high-top neon sneakers only, black leather, magenta laces, cyan glowing panda logo, cyan and magenta illuminated soles, futuristic streetwear style, game-ready 3D prop, clean symmetry, no legs or body."
            ),
            (
                "Panda_Hands_Gloves_UnityAI",
                "Panda_Hands_Gloves_Reference.png",
                "Pair of separate black tactical gloves only, leather surface, padded knuckles, subtle cyan and magenta neon trims at wrists, game-ready accessory, no arms or body."
            ),
            (
                "Panda_Face_Glasses_UnityAI",
                "Panda_Face_Glasses_Reference.png",
                "Separate neon sunglasses accessory only, magenta glowing rectangular frame, dark lenses, thick retro synthwave temples with small cyan detail, game-ready 3D prop, no face or body."
            ),
            (
                "Panda_Neck_Medallion_UnityAI",
                "Panda_Neck_Medallion_Reference.png",
                "Separate gold necklace accessory only, rounded gold beads and circular black-and-gold paw medallion, polished metal PBR, game-ready 3D accessory, no body."
            ),
            (
                "Panda_Waist_Chain_UnityAI",
                "Panda_Waist_Chain_Reference.png",
                "Separate gold wallet chain accessory only, hanging curved chain with clasp and ring ends, polished metal PBR, game-ready 3D accessory for panda pants, no body."
            )
        };

        [InitializeOnLoadMethod]
        private static void AutoRunFromMarker()
        {
            EditorApplication.update -= TryAutoRunFromMarkers;
            EditorApplication.update += TryAutoRunFromMarkers;
        }

        private static void TryAutoRunFromMarkers()
        {
            if (EditorApplication.timeSinceStartup < nextAutoRunPollTime)
            {
                return;
            }

            nextAutoRunPollTime = EditorApplication.timeSinceStartup + 1d;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (File.Exists(MarkerPath))
            {
                File.Delete(MarkerPath);
                RunBatch();
                return;
            }

            if (File.Exists(SegmentedMarkerPath))
            {
                File.Delete(SegmentedMarkerPath);
                RunSegmentedOutfitBatch();
            }
        }

        [MenuItem("Neon Royale/Characters/Unity AI/Run Panda Mesh Generation Batch")]
        private static void RunBatch()
        {
            _ = RunBatchAsync();
        }

        [MenuItem("Neon Royale/Characters/Unity AI/Run Panda Segmented Outfit Generation")]
        private static void RunSegmentedOutfitBatch()
        {
            _ = RunSegmentedOutfitBatchAsync();
        }

        private static async Task RunBatchAsync()
        {
            Directory.CreateDirectory("Temp");
            Directory.CreateDirectory(OutputRoot);
            activeLogPath = LogPath;
            File.WriteAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Starting Panda Unity AI mesh generation batch from marker or menu.{Environment.NewLine}");

            try
            {
                AssetDatabase.Refresh();
                var toolsAssembly = GetToolsAssembly();
                if (toolsAssembly == null)
                {
                    AppendLog("Unity AI generator assembly is not loaded.");
                    return;
                }

                var generatorType = toolsAssembly.GetType("Unity.AI.Generators.Tools.AssetGenerators");
                var meshModelId = await ResolveMeshModelIdAsync(generatorType);
                if (string.IsNullOrWhiteSpace(meshModelId))
                {
                    AppendLog("No Unity AI 3D mesh model id was available. Open the Unity AI 3D Object generator once or check account/model access.");
                    return;
                }

                AppendLog($"Using Unity AI mesh model id: {meshModelId}");

                foreach (var job in Jobs)
                {
                    AppendLog($"Starting {job.Name}");
                    var result = await GenerateMeshAsync(job.Name, $"{ReferenceRoot}/{job.Reference}", job.Prompt, meshModelId);
                    AppendLog($"{job.Name}: {result}");

                    if (IsQuotaOrEntitlementFailure(result))
                    {
                        AppendLog("Stopped batch because Unity AI reported quota/entitlement/account access failure.");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                AppendLog($"Fatal batch error: {ex}");
            }
            finally
            {
                AssetDatabase.Refresh();
                AppendLog("Batch finished.");
                Debug.Log($"Panda Unity AI generation batch finished. Log: {LogPath}");
            }
        }

        private static async Task RunSegmentedOutfitBatchAsync()
        {
            Directory.CreateDirectory("Temp");
            Directory.CreateDirectory(SegmentedOutputRoot);
            activeLogPath = SegmentedLogPath;
            File.WriteAllText(SegmentedLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Starting Panda Unity AI segmented outfit generation from marker or menu.{Environment.NewLine}");

            try
            {
                AssetDatabase.Refresh();
                var toolsAssembly = GetToolsAssembly();
                if (toolsAssembly == null)
                {
                    AppendLog("Unity AI generator assembly is not loaded.");
                    return;
                }

                const string meshModelId = "model3d-tripo3-1";

                AppendLog($"Using Unity AI segmented mesh model id: {meshModelId}");
                const string outputName = "Panda_ModularOutfit_Segmented_UnityAI";
                const string referenceName = "Panda_FullOutfit_Reference.png";
                const string prompt =
                    "Rig-ready full-body Neon Royale panda, 1.75m, A-pose, feet at ground. " +
                    "Keep modular separated child meshes: BaseBody, JacketShirt, CargoPants, NeonSneakers, TacticalGloves, NeonGlasses, PawMedallionNecklace, WalletChain. " +
                    "All parts share one origin, scale, orientation, and body fit. No floating oversized props. PBR neon streetwear textures.";

                AppendLog($"Starting {outputName}");
                string result = await GenerateMeshAsync(outputName, $"{ReferenceRoot}/{referenceName}", prompt, meshModelId, SegmentedOutputRoot);
                AppendLog($"{outputName}: {result}");
            }
            catch (Exception ex)
            {
                AppendLog($"Fatal segmented outfit error: {ex}");
            }
            finally
            {
                AssetDatabase.Refresh();
                AppendLog("Segmented outfit batch finished.");
                activeLogPath = LogPath;
                Debug.Log($"Panda Unity AI segmented outfit generation finished. Log: {SegmentedLogPath}");
            }
        }

        private static async Task<string> GenerateMeshAsync(string outputName, string referencePath, string prompt, string modelId, string outputRoot = OutputRoot)
        {
            var reference = AssetDatabase.LoadAssetAtPath<Texture2D>(referencePath);
            if (reference == null)
                return $"Missing reference image at {referencePath}";

            var toolsAssembly = GetToolsAssembly();

            if (toolsAssembly == null)
                return "Unity AI generator assembly is not loaded.";

            var generatorType = toolsAssembly.GetType("Unity.AI.Generators.Tools.AssetGenerators");
            var meshSettingsType = toolsAssembly.GetType("Unity.AI.Generators.Tools.MeshSettings");
            var objectReferenceType = toolsAssembly.GetType("Unity.AI.Generators.Tools.ObjectReference");
            var parametersType = toolsAssembly.GetType("Unity.AI.Generators.Tools.GenerationParameters`1")?.MakeGenericType(meshSettingsType);

            if (generatorType == null || meshSettingsType == null || objectReferenceType == null || parametersType == null)
                return "Unity AI generator reflection types were not found.";

            var objectRef = Activator.CreateInstance(objectReferenceType);
            SetField(objectReferenceType, objectRef, "Image", reference);
            SetField(objectReferenceType, objectRef, "Label", "front");

            var references = Array.CreateInstance(objectReferenceType, 1);
            references.SetValue(objectRef, 0);

            var meshSettings = Activator.CreateInstance(meshSettingsType, true);
            SetField(meshSettingsType, meshSettings, "ImageReferences", references);

            var parameters = Activator.CreateInstance(parametersType, true);
            SetField(parametersType, parameters, "AssetType", typeof(GameObject));
            SetField(parametersType, parameters, "Prompt", prompt);
            SetField(parametersType, parameters, "SavePath", $"{outputRoot}/{outputName}.prefab");
            SetField(parametersType, parameters, "ModelId", modelId);
            SetField(parametersType, parameters, "TargetAsset", null);
            SetField(parametersType, parameters, "Settings", meshSettings);
            SetField(parametersType, parameters, "PermissionCheckAsync", null);

            var generateMethod = generatorType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .FirstOrDefault(method => method.Name == "GenerateAsync" && method.IsGenericMethodDefinition);

            if (generateMethod == null)
                return "Unity AI GenerateAsync method was not found.";

            var closedMethod = generateMethod.MakeGenericMethod(meshSettingsType);
            var handle = closedMethod.Invoke(null, new object[] { parameters, CancellationToken.None });
            if (handle == null)
                return "Unity AI returned no generation handle.";

            var handleType = handle.GetType();
            var validationTask = (Task)handleType.GetProperty("ValidationTask")?.GetValue(handle);
            if (validationTask != null)
                await validationTask;

            var generationTask = (Task)handleType.GetProperty("GenerationTask")?.GetValue(handle);
            if (generationTask != null)
                await generationTask;

            var downloadTask = (Task)handleType.GetProperty("DownloadTask")?.GetValue(handle);
            if (downloadTask != null)
                await downloadTask;

            var messages = GetMessages(handleType, handle);
            var placeholder = handleType.GetProperty("Placeholder")?.GetValue(handle) as UnityEngine.Object;
            var assetPath = placeholder != null ? AssetDatabase.GetAssetPath(placeholder) : $"{outputRoot}/{outputName}.prefab";

            if (messages.Count > 0)
                return $"{assetPath} | {string.Join(" | ", messages)}";

            return File.Exists(assetPath) ? $"Generated {assetPath}" : $"Generation finished, but no asset found at {assetPath}";
        }

        private static Assembly GetToolsAssembly()
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(assembly => assembly.GetType("Unity.AI.Generators.Tools.AssetGenerators") != null);
        }

        private static async Task<string> ResolveMeshModelIdAsync(Type generatorType, bool preferSegmentedParts = false)
        {
            if (generatorType == null)
                return null;

            var modelMethod = generatorType.GetMethod("GetAvailableModelsAsync", BindingFlags.Public | BindingFlags.Static);
            if (modelMethod == null)
                return "model_rodin-hyper3d";

            try
            {
                var taskObject = modelMethod.Invoke(null, new object[] { true, CancellationToken.None });
                if (taskObject is not Task task)
                    return "model_rodin-hyper3d";

                await task;

                var result = taskObject.GetType().GetProperty("Result")?.GetValue(taskObject);
                if (result is not IEnumerable enumerable)
                    return "model_rodin-hyper3d";

                var models = enumerable.Cast<object>()
                    .Select(model => (
                        Id: GetStringField(model, "ModelId"),
                        Description: GetStringField(model, "Description")))
                    .Where(model => !string.IsNullOrWhiteSpace(model.Id))
                    .ToList();

                foreach (var model in models.Where(IsMeshModelCandidate).Take(12))
                    AppendLog($"Unity AI mesh model candidate: {model.Id} | {model.Description}");

                var meshModels = models.Where(IsMeshModelCandidate).ToList();
                if (preferSegmentedParts)
                {
                    var segmented = meshModels.FirstOrDefault(model =>
                        Contains(model.Id, "tripo3-1")
                        && !Contains(model.Id, "multiview")
                        && !Contains(model.Id, "retopo")
                        && !Contains(model.Id, "rigging"));

                    if (!string.IsNullOrWhiteSpace(segmented.Id))
                        return segmented.Id;

                    segmented = meshModels.FirstOrDefault(model => Contains(model.Description, "segmented part"));
                    if (!string.IsNullOrWhiteSpace(segmented.Id))
                        return segmented.Id;
                }

                var selected = meshModels.FirstOrDefault(model => Contains(model.Description, "Hunyuan") || Contains(model.Id, "hunyuan"));
                if (!string.IsNullOrWhiteSpace(selected.Id))
                    return selected.Id;

                selected = meshModels.FirstOrDefault(model => Contains(model.Description, "SupportsImageReference"));
                if (!string.IsNullOrWhiteSpace(selected.Id))
                    return selected.Id;

                selected = meshModels.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(selected.Id))
                    return selected.Id;
            }
            catch (Exception ex)
            {
                AppendLog($"Could not discover Unity AI models automatically: {ex.Message}");
            }

            return "model_rodin-hyper3d";
        }

        private static string GetStringField(object instance, string fieldName)
        {
            if (instance == null)
                return null;

            var type = instance.GetType();
            return type.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(instance) as string;
        }

        private static bool IsMeshModelCandidate((string Id, string Description) model)
        {
            return Contains(model.Description, "Model3D")
                || Contains(model.Description, "Modalities: Mesh")
                || Contains(model.Description, "Modalities: 3D")
                || Contains(model.Description, "3D model")
                || Contains(model.Id, "hunyuan")
                || Contains(model.Id, "rodin")
                || Contains(model.Id, "tripo")
                || Contains(model.Id, "trellis");
        }

        private static bool Contains(string text, string value)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void SetField(Type type, object instance, string fieldName, object value)
        {
            var field = type.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            field?.SetValue(instance, value);
        }

        private static List<string> GetMessages(Type handleType, object handle)
        {
            var messagesObject = handleType.GetProperty("Messages")?.GetValue(handle);
            if (messagesObject is not IEnumerable enumerable)
                return new List<string>();

            return enumerable.Cast<object>().Select(item => item?.ToString()).Where(text => !string.IsNullOrWhiteSpace(text)).ToList();
        }

        private static bool IsQuotaOrEntitlementFailure(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return false;

            return message.IndexOf("quota", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("entitlement", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("credits", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("billing", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("Code 404", StringComparison.OrdinalIgnoreCase) >= 0
                || message.IndexOf("401", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void AppendLog(string line)
        {
            var formatted = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {line}";
            File.AppendAllText(activeLogPath, formatted + Environment.NewLine);
            Debug.Log(formatted);
        }
    }
}
