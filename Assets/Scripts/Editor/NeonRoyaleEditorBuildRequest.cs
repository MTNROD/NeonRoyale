using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    [InitializeOnLoad]
    public static class NeonRoyaleEditorBuildRequest
    {
        private const string PrototypeRequestPath = "Temp/NeonRoyaleBuildPrototypeScenes.request";
        private const string PrototypeResultPath = "Temp/NeonRoyaleBuildPrototypeScenes.result.json";
        private static bool queued;

        static NeonRoyaleEditorBuildRequest()
        {
            EditorApplication.update += PollForRequest;
            QueueRequestCheck();
        }

        private static void PollForRequest()
        {
            if (File.Exists(PrototypeRequestPath))
            {
                QueueRequestCheck();
            }
        }

        private static void QueueRequestCheck()
        {
            if (queued)
            {
                return;
            }

            queued = true;
            EditorApplication.delayCall += ProcessRequest;
        }

        private static void ProcessRequest()
        {
            queued = false;

            if (!File.Exists(PrototypeRequestPath))
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                QueueRequestCheck();
                return;
            }

            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                QueueRequestCheck();
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                QueueRequestCheck();
                return;
            }

            try
            {
                File.Delete(PrototypeRequestPath);
                NeonRoyalePrototypeBuilder.BuildPrototypeScenes();
                WriteResult("success", "Prototype scenes rebuilt.");
            }
            catch (Exception exception)
            {
                WriteResult("error", exception.ToString());
                throw;
            }
        }

        private static void WriteResult(string status, string message)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrototypeResultPath));
            string escapedMessage = message.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
            File.WriteAllText(
                PrototypeResultPath,
                "{\n"
                + "  \"status\": \"" + status + "\",\n"
                + "  \"message\": \"" + escapedMessage + "\",\n"
                + "  \"utc\": \"" + DateTime.UtcNow.ToString("o") + "\"\n"
                + "}\n");
            Debug.Log("Neon Royale editor build request result: " + status + " - " + message);
        }
    }
}
