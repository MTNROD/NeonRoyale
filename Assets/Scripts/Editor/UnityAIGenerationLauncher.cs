using System.IO;
using UnityEditor;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    public static class UnityAIGenerationLauncher
    {
        private const string MeshMarkerPath = "Temp/RunUnityAIPandaMeshGenerator.marker";
        private const string AssistantMarkerPath = "Temp/RunUnityAIAssistant.marker";

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            EditorApplication.update -= TryRunRequestedMenu;
            EditorApplication.update += TryRunRequestedMenu;
        }

        private static void TryRunRequestedMenu()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            string meshMarker = ToProjectPath(MeshMarkerPath);
            if (File.Exists(meshMarker))
            {
                File.Delete(meshMarker);
                bool executed = EditorApplication.ExecuteMenuItem("Assets/Create/3D/Generate 3D Object");
                Debug.Log($"[Neon Royale] Unity AI mesh generator menu executed: {executed}");
                return;
            }

            string assistantMarker = ToProjectPath(AssistantMarkerPath);
            if (File.Exists(assistantMarker))
            {
                File.Delete(assistantMarker);
                bool executed = EditorApplication.ExecuteMenuItem("Window/AI/Assistant");
                Debug.Log($"[Neon Royale] Unity AI Assistant menu executed: {executed}");
            }
        }

        private static string ToProjectPath(string relativePath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath));
        }
    }
}
