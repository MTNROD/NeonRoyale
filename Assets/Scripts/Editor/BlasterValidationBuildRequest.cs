using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    [InitializeOnLoad]
    public static class BlasterValidationBuildRequest
    {
        private const string RequestPath = "Temp/NeonRoyaleBuildBlasterValidation.request";
        private const string ResultPath = "Temp/NeonRoyaleBuildBlasterValidation.result.json";
        private static bool queued;

        static BlasterValidationBuildRequest()
        {
            EditorApplication.update += PollForRequest;
            QueueRequestCheck();
        }

        private static void PollForRequest()
        {
            if (File.Exists(RequestPath))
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

            if (!File.Exists(RequestPath))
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
                File.Delete(RequestPath);
                BlasterPickupValidationSceneBuilder.BuildValidationScene();
                WriteResult("success", "Blaster validation scene rebuilt.");
            }
            catch (Exception exception)
            {
                WriteResult("error", exception.ToString());
                throw;
            }
        }

        private static void WriteResult(string status, string message)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            string escapedMessage = message.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
            File.WriteAllText(
                ResultPath,
                "{\n"
                + "  \"status\": \"" + status + "\",\n"
                + "  \"message\": \"" + escapedMessage + "\",\n"
                + "  \"utc\": \"" + DateTime.UtcNow.ToString("o") + "\"\n"
                + "}\n");
            Debug.Log("Neon Royale blaster validation result: " + status + " - " + message);
        }
    }
}
