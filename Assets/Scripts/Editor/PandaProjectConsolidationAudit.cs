using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    [InitializeOnLoad]
    internal static class PandaProjectConsolidationAudit
    {
        private const string MarkerPath = "Temp/AuditPandaConsolidation.request";
        private const string LogPath = "Temp/NeonRoyalePandaConsolidationAudit.log";

        private static readonly string[] ActiveRoots =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/NeonDistrict.unity",
            "Assets/Data/CharacterRoster.asset",
            "Assets/Data/Panda.asset",
            "Assets/Prefabs/Characters/Panda.prefab",
            "Assets/Prefabs/Characters/Validation/NR_Character_Panda_BlenderCustomV1.prefab",
            "Assets/ArtSource/Characters/Panda/BlenderCustom/NR_Panda_CustomLocomotion_V1.glb",
            "Assets/ArtSource/Characters/Panda/BlenderCustom/Unity/NR_Panda_BlenderCustom_V1_Locomotion.controller",
            "Assets/Resources/Characters/Panda/Wardrobe/Definitions/NR_Panda_Wardrobe_Catalog.asset"
        };

        static PandaProjectConsolidationAudit()
        {
            EditorApplication.update -= PollMarker;
            EditorApplication.update += PollMarker;
        }

        [MenuItem("Neon Royale/Characters/Audit Panda Current Pipeline")]
        private static void RunFromMenu()
        {
            Run();
        }

        private static void PollMarker()
        {
            if (!File.Exists(MarkerPath)
                || EditorApplication.isCompiling
                || EditorApplication.isUpdating
                || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            File.Delete(MarkerPath);
            Run();
        }

        private static void Run()
        {
            Directory.CreateDirectory("Temp");
            var lines = new List<string>
            {
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Panda current-pipeline dependency audit"
            };

            string[] existingRoots = ActiveRoots.Where(path => AssetDatabase.LoadMainAssetAtPath(path) != null).ToArray();
            string[] missingRoots = ActiveRoots.Except(existingRoots, StringComparer.Ordinal).ToArray();
            var dependencies = new HashSet<string>(
                AssetDatabase.GetDependencies(existingRoots, true),
                StringComparer.Ordinal);
            string[] pandaAssets = AssetDatabase.GetAllAssetPaths()
                .Where(path => path.StartsWith("Assets/", StringComparison.Ordinal)
                    && path.IndexOf("Panda", StringComparison.OrdinalIgnoreCase) >= 0
                    && !AssetDatabase.IsValidFolder(path))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            string[] activePandaAssets = pandaAssets.Where(dependencies.Contains).ToArray();
            string[] inactivePandaAssets = pandaAssets.Where(path => !dependencies.Contains(path)).ToArray();

            lines.Add($"Active roots: {existingRoots.Length}; missing roots: {missingRoots.Length}");
            foreach (string missing in missingRoots)
            {
                lines.Add("MISSING ROOT: " + missing);
            }

            lines.Add($"Recursive dependencies: {dependencies.Count}");
            lines.Add($"Panda-named assets: {pandaAssets.Length}");
            lines.Add($"ACTIVE PANDA ASSETS: {activePandaAssets.Length}");
            foreach (string path in activePandaAssets)
            {
                lines.Add("ACTIVE: " + path);
            }

            lines.Add($"INACTIVE PANDA ASSETS: {inactivePandaAssets.Length}");
            foreach (string path in inactivePandaAssets)
            {
                lines.Add("INACTIVE: " + path);
            }

            File.WriteAllLines(LogPath, lines);
            Debug.Log($"Panda consolidation audit complete. Active={activePandaAssets.Length}, inactive={inactivePandaAssets.Length}. Log: {LogPath}");
        }
    }
}
