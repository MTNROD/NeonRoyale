using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    public static class PandaWardrobeV2Installer
    {
        private const string PandaPrefabPath = "Assets/Prefabs/Characters/Panda.prefab";
        private const string SourceRoot = "C:/Users/mrodr/Documents/Modelos3D/Panda2";
        private const string CleanRoot = "Assets/ArtSource/Characters/Panda2Clean";
        private const string ImportedRoot = CleanRoot + "/Imported";
        private const string FittedRoot = CleanRoot + "/Fitted";
        private const string ResourceRoot = "Assets/Resources/Characters/Panda/Wardrobe";
        private const string PrefabFolder = ResourceRoot + "/Prefabs";
        private const string DefinitionFolder = ResourceRoot + "/Definitions";
        private const string MaterialFolder = ResourceRoot + "/Materials/Panda2Clean";
        private const string MeshFolder = ResourceRoot + "/Meshes/Panda2Clean";
        private const string AnimationFolder = ResourceRoot + "/Animation";
        private const string CatalogPath = DefinitionFolder + "/NR_Panda_Wardrobe_Catalog.asset";
        private const string PrototypePresetPath = DefinitionFolder + "/NR_Panda_Wardrobe_Prototype.asset";
        private const string FullOutfitPrefabPath = PrefabFolder + "/NR_Panda2Clean_Body_FullOutfit.prefab";
        private const string FullOutfitDefinitionPath = DefinitionFolder + "/NR_Panda2Clean_Body_FullOutfit.asset";
        private const string RigReferencePrefabPath = PrefabFolder + "/NR_Panda2Clean_RigReference.prefab";
        private const string AnimatorControllerPath = AnimationFolder + "/NR_Panda2Clean_Locomotion.controller";
        private const string AutoRunMarkerPath = "Temp/RunPandaWardrobeV2Installer.marker";
        private const string FitReportPath = "Temp/PandaWardrobeFitReport.txt";
        private const float BoundsEpsilon = 0.000001f;
        private const float BoundsSqrEpsilon = BoundsEpsilon * BoundsEpsilon;
        private const string VisualRootName = "Final Panda 3D Visual";
        private const string WardrobeRootName = "Wardrobe Slots";
        private const string BipedSourceFolder = "Meshy_AI_Panda_Base_Mannequin__biped";
        private const string BipedRigFileName = "Meshy_AI_Panda_Base_Mannequin__biped_Character_output.fbx";
        private const string BipedWalkFileName = "Meshy_AI_Panda_Base_Mannequin__biped_Animation_Walking_frame_rate_60.fbx";

        private static double nextAutoBuildPollTime;
        private static readonly Vector3 MeshyImageTo3DEulerOffset = new Vector3(-90f, 0f, 0f);

        private static readonly string[] LegacyGeneratedFolders =
        {
            "Assets/ArtSource/Characters/PandaBase3D",
            "Assets/ArtSource/Characters/PandaFinal3D",
            "Assets/ArtSource/Characters/PandaMeshyAnimation3D",
            "Assets/ArtSource/Characters/PandaPantsChain3D",
            "Assets/ArtSource/Characters/PandaPreviewAssembly3D",
            "Assets/ArtSource/Characters/PandaShoes3D",
            "Assets/ArtSource/Characters/PandaTorsoOutfit3D",
            "Assets/ArtSource/Characters/PandaUpperAccessories3D",
            "Assets/ArtSource/Characters/PandaWardrobe3D",
            "Assets/ArtSource/Characters/PandaWardrobeV2",
            "Assets/MeshyImports",
            "Assets/Resources/Characters/Panda/Animation",
            "Assets/Resources/Characters/Panda/Materials",
            "Assets/Resources/Characters/Panda/Visuals"
        };

        private static readonly string[] LegacyVisualNames =
        {
            "Prototype Cartoon Visuals",
            "Temporary Panda 3D Visual",
            "NR_Character_Panda_Meshy_RiggedPreview",
            "Animated Panda Meshy Rig Core",
            "Panda Skinned Full Outfit Rig",
            "Panda Modular Body Outfit Rig",
            "Panda Meshy Rigged Visual",
            "Cartoon Body",
            "Big Head",
            "Neon Visor",
            "Left Boot",
            "Right Boot"
        };

        private static readonly SourceAsset BaseSource = new SourceAsset(
            "BaseMannequin",
            "Meshy_AI_Panda_Base_Mannequin_0706170943_image-to-3d-texture_fbx",
            "Meshy_AI_Panda_Base_Mannequin_0706170943_image-to-3d-texture.fbx",
            new MaterialSpec(
                "NR_Panda2Clean_BaseMannequin_Mat",
                "Meshy_AI_Panda_Base_Mannequin_0706170943_image-to-3d-texture_fbx",
                "Meshy_AI_Panda_Base_Mannequin_0706170943_image-to-3d-texture"),
            MeshyImageTo3DEulerOffset);

        private static readonly string[] ReferenceOnlySourceFolders =
        {
            BipedSourceFolder
        };

        private static readonly PieceSpec[] CleanPieces =
        {
            new PieceSpec(
                "Torso_NeonJacketHoodie",
                "NR_Panda2Clean_Torso_NeonJacketHoodie",
                "wardrobe.panda.panda2clean.torso_neon_jacket_hoodie",
                "Chaqueta hoodie neon",
                "Chaqueta hoodie tomada directamente de la carpeta Panda2.",
                WardrobeSlot.Torso,
                "Meshy_AI_Panda_Neon_Jacket_Hoo_0706172243_image-to-3d-texture_fbx",
                "Meshy_AI_Panda_Neon_Jacket_Hoo_0706172243_image-to-3d-texture.fbx",
                new MaterialSpec(
                    "NR_Panda2Clean_Torso_NeonJacketHoodie_Mat",
                    "Meshy_AI_Panda_Neon_Jacket_Hoo_0706172243_image-to-3d-texture_fbx",
                    "Meshy_AI_Panda_Neon_Jacket_Hoo_0706172243_image-to-3d-texture"),
                new Bounds(new Vector3(0f, 0.99f, 0.04f), new Vector3(1.36f, 0.84f, 0.62f)),
                MeshyImageTo3DEulerOffset,
                Vector3.zero,
                Vector3.zero,
                Vector3.one,
                SurfaceFitProfile.None),
            new PieceSpec(
                "Legs_CargoPants",
                "NR_Panda2Clean_Legs_CargoPants",
                "wardrobe.panda.panda2clean.legs_cargo_pants",
                "Pantalon cargo neon",
                "Pantalon cargo tomado directamente de la carpeta Panda2.",
                WardrobeSlot.Legs,
                "Meshy_AI_Panda_Neon_Cargo_Pant_0706172410_image-to-3d-texture_fbx",
                "Meshy_AI_Panda_Neon_Cargo_Pant_0706172410_image-to-3d-texture.fbx",
                new MaterialSpec(
                    "NR_Panda2Clean_Legs_CargoPants_Mat",
                    "Meshy_AI_Panda_Neon_Cargo_Pant_0706172410_image-to-3d-texture_fbx",
                    "Meshy_AI_Panda_Neon_Cargo_Pant_0706172410_image-to-3d-texture"),
                new Bounds(new Vector3(0f, 0.48f, 0.03f), new Vector3(0.92f, 0.70f, 0.52f)),
                MeshyImageTo3DEulerOffset,
                Vector3.zero,
                Vector3.zero,
                Vector3.one,
                SurfaceFitProfile.None),
            new PieceSpec(
                "Feet_NeonSneakers",
                "NR_Panda2Clean_Feet_NeonSneakers",
                "wardrobe.panda.panda2clean.feet_neon_sneakers",
                "Zapatillas neon",
                "Zapatillas tomadas directamente de la carpeta Panda2.",
                WardrobeSlot.Feet,
                "Meshy_AI_Panda_Neon_Sneakers_0706172702_image-to-3d-texture_fbx",
                "Meshy_AI_Panda_Neon_Sneakers_0706172702_image-to-3d-texture.fbx",
                new MaterialSpec(
                    "NR_Panda2Clean_Feet_NeonSneakers_Mat",
                    "Meshy_AI_Panda_Neon_Sneakers_0706172702_image-to-3d-texture_fbx",
                    "Meshy_AI_Panda_Neon_Sneakers_0706172702_image-to-3d-texture"),
                new Bounds(new Vector3(0f, 0.10f, 0.09f), new Vector3(0.80f, 0.18f, 0.42f)),
                MeshyImageTo3DEulerOffset,
                Vector3.zero,
                Vector3.zero,
                Vector3.one,
                SurfaceFitProfile.None),
            new PieceSpec(
                "Hands_NeonGloves",
                "NR_Panda2Clean_Hands_NeonGloves",
                "wardrobe.panda.panda2clean.hands_neon_gloves",
                "Guantes neon",
                "Guantes tomados directamente de la carpeta Panda2.",
                WardrobeSlot.Hands,
                "Meshy_AI_Panda_Neon_Gloves_0706172801_image-to-3d-texture_fbx",
                "Meshy_AI_Panda_Neon_Gloves_0706172801_image-to-3d-texture.fbx",
                new MaterialSpec(
                    "NR_Panda2Clean_Hands_NeonGloves_Mat",
                    "Meshy_AI_Panda_Neon_Gloves_0706172801_image-to-3d-texture_fbx",
                    "Meshy_AI_Panda_Neon_Gloves_0706172801_image-to-3d-texture"),
                new Bounds(new Vector3(0f, 0.72f, 0.08f), new Vector3(1.10f, 0.24f, 0.32f)),
                MeshyImageTo3DEulerOffset,
                Vector3.zero,
                Vector3.zero,
                Vector3.one,
                SurfaceFitProfile.None),
            new PieceSpec(
                "Face_NeonGlasses",
                "NR_Panda2Clean_Face_NeonGlasses",
                "wardrobe.panda.panda2clean.face_neon_glasses",
                "Lentes neon",
                "Lentes tomados directamente de la carpeta Panda2.",
                WardrobeSlot.Face,
                "Meshy_AI_Panda_Neon_Glasses_0706172139_image-to-3d-texture_fbx",
                "Meshy_AI_Panda_Neon_Glasses_0706172139_image-to-3d-texture.fbx",
                new MaterialSpec(
                    "NR_Panda2Clean_Face_NeonGlasses_Mat",
                    "Meshy_AI_Panda_Neon_Glasses_0706172139_image-to-3d-texture_fbx",
                    "Meshy_AI_Panda_Neon_Glasses_0706172139_image-to-3d-texture"),
                new Bounds(new Vector3(0f, 1.48f, 0.3f), new Vector3(0.72f, 0.12f, 0.18f)),
                MeshyImageTo3DEulerOffset,
                new Vector3(0f, 0f, 0.015f),
                Vector3.zero,
                Vector3.one),
            new PieceSpec(
                "Neck_GoldPawNecklace",
                "NR_Panda2Clean_Neck_GoldPawNecklace",
                "wardrobe.panda.panda2clean.neck_gold_paw_necklace",
                "Collar garra dorada",
                "Collar tomado directamente de la carpeta Panda2.",
                WardrobeSlot.Neck,
                "Meshy_AI_Panda_Gold_Paw_Neckla_0706172943_image-to-3d-texture_fbx",
                "Meshy_AI_Panda_Gold_Paw_Neckla_0706172943_image-to-3d-texture.fbx",
                new MaterialSpec(
                    "NR_Panda2Clean_Neck_GoldPawNecklace_Mat",
                    "Meshy_AI_Panda_Gold_Paw_Neckla_0706172943_image-to-3d-texture_fbx",
                    "Meshy_AI_Panda_Gold_Paw_Neckla_0706172943_image-to-3d-texture"),
                new Bounds(new Vector3(0f, 1.16f, 0.20f), new Vector3(0.50f, 0.16f, 0.16f)),
                MeshyImageTo3DEulerOffset,
                new Vector3(0f, 0f, 0.015f),
                Vector3.zero,
                Vector3.one),
            new PieceSpec(
                "Waist_GoldWalletChain",
                "NR_Panda2Clean_Waist_GoldWalletChain",
                "wardrobe.panda.panda2clean.waist_gold_wallet_chain",
                "Cadena dorada",
                "Cadena de cintura tomada directamente de la carpeta Panda2.",
                WardrobeSlot.Waist,
                "Meshy_AI_Panda_Gold_Wallet_Cha_0706173022_image-to-3d-texture_fbx",
                "Meshy_AI_Panda_Gold_Wallet_Cha_0706173022_image-to-3d-texture.fbx",
                new MaterialSpec(
                    "NR_Panda2Clean_Waist_GoldWalletChain_Mat",
                    "Meshy_AI_Panda_Gold_Wallet_Cha_0706173022_image-to-3d-texture_fbx",
                    "Meshy_AI_Panda_Gold_Wallet_Cha_0706173022_image-to-3d-texture"),
                new Bounds(new Vector3(0f, 0.82f, 0.2f), new Vector3(0.92f, 0.18f, 0.16f)),
                MeshyImageTo3DEulerOffset,
                new Vector3(0f, 0f, 0.015f),
                Vector3.zero,
                Vector3.one)
        };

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
            BuildWardrobeV2();
        }

        [MenuItem("Neon Royale/Characters/Rebuild Panda From Panda2 Sources")]
        [MenuItem("Neon Royale/Characters/Build Panda Wardrobe V2")]
        public static void BuildWardrobeV2()
        {
            if (!Directory.Exists(SourceRoot))
            {
                Debug.LogError("Missing Panda2 source root: " + SourceRoot);
                return;
            }

            ResetGeneratedAssets();
            EnsureFolders();
            ResetFitReport();
            CopyAllSourceResources();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string baseSourcePath = ImportedAssetPath(BaseSource);
            ConfigureImporter(baseSourcePath);
            GameObject baseSource = AssetDatabase.LoadAssetAtPath<GameObject>(baseSourcePath);
            if (baseSource == null)
            {
                Debug.LogError("Missing clean Panda base model after import: " + baseSourcePath);
                return;
            }

            Material baseMaterial = BuildMaterial(BaseSource.Material);
            GameObject basePrefab = BuildFittedPrefab(
                baseSource,
                "NR_Panda2Clean_BaseMannequinVisual",
                PrefabFolder + "/NR_Panda2Clean_BaseMannequinVisual.prefab",
                new Bounds(new Vector3(0f, 0.875f, 0f), new Vector3(1.51f, 1.75f, 0.7f)),
                true,
                baseMaterial,
                BaseSource.ModelEulerOffset,
                null,
                SurfaceFitProfile.None,
                WardrobeSlot.Body,
                false);
            basePrefab = BuildSegmentedBaseVisualPrefab(basePrefab, baseMaterial);
            BodyPointCloud bodyPointCloud = BodyPointCloud.Build(basePrefab);

            List<WardrobePieceDefinition> pieces = new List<WardrobePieceDefinition>();
            for (int i = 0; i < CleanPieces.Length; i++)
            {
                WardrobePieceDefinition piece = BuildPiece(CleanPieces[i], bodyPointCloud);
                if (piece != null)
                {
                    pieces.Add(piece);
                }
            }

            BuildAnimationAssets();

            WardrobePieceDefinition[] separatePieces = pieces.ToArray();
            WardrobePieceDefinition fullOutfitPiece = BuildFullOutfitPiece(separatePieces);
            WardrobePieceDefinition[] catalogPieces = fullOutfitPiece != null
                ? BuildCatalogPieces(fullOutfitPiece, separatePieces)
                : separatePieces;

            WardrobeCatalogDefinition catalog = BuildCatalog(catalogPieces);
            WardrobePresetDefinition preset = BuildPrototypePreset(pieces.ToArray());
            ConfigurePandaPrefab(basePrefab, preset);

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Rebuilt Panda from Panda2 clean sources with {pieces.Count} wardrobe pieces.");
        }

        private static WardrobePieceDefinition BuildPiece(PieceSpec spec, BodyPointCloud bodyPointCloud)
        {
            string sourcePath = ImportedAssetPath(spec);
            ConfigureImporter(sourcePath);
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (source == null)
            {
                Debug.LogWarning("Missing clean Panda wardrobe source after import: " + sourcePath);
                return null;
            }

            string prefabPath = PrefabFolder + "/" + spec.PrefabName + ".prefab";
            string definitionPath = DefinitionFolder + "/" + spec.PrefabName + ".asset";
            string resourcePath = "Characters/Panda/Wardrobe/Prefabs/" + spec.PrefabName;
            Material material = BuildMaterial(spec.Material);
            bool preserveImportedMaterials = ShouldPreserveFittedMaterials(spec, sourcePath);
            Vector3 modelEulerOffset = ResolveModelEulerOffset(sourcePath, spec.Slot, spec.ModelEulerOffset);
            GameObject prefab = BuildFittedPrefab(
                source,
                spec.PrefabName,
                prefabPath,
                spec.TargetBounds,
                false,
                material,
                modelEulerOffset,
                bodyPointCloud,
                spec.SurfaceFit,
                spec.Slot,
                preserveImportedMaterials);

            WardrobePieceDefinition piece = AssetDatabase.LoadAssetAtPath<WardrobePieceDefinition>(definitionPath);
            if (piece == null)
            {
                piece = ScriptableObject.CreateInstance<WardrobePieceDefinition>();
                AssetDatabase.CreateAsset(piece, definitionPath);
            }

            ConfigureWardrobePieceAsset(
                piece,
                spec.PieceId,
                spec.DisplayName,
                spec.Description,
                CharacterId.Panda,
                spec.Slot,
                prefab,
                resourcePath,
                spec.LocalPositionOffset,
                spec.LocalEulerOffset,
                spec.LocalScale,
                HideTokensForSlot(spec.Slot),
                true);
            return piece;
        }

        private static GameObject BuildSegmentedBaseVisualPrefab(GameObject basePrefab, Material baseMaterial)
        {
            if (basePrefab == null)
            {
                return null;
            }

            string prefabPath = PrefabFolder + "/NR_Panda2Clean_BaseMannequinVisual.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
            {
                return basePrefab;
            }

            try
            {
                MeshFilter sourceFilter = root.GetComponentInChildren<MeshFilter>(true);
                SkinnedMeshRenderer sourceSkinned = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
                Renderer sourceRenderer = null;
                Transform sourceTransform = null;
                Mesh sourceMesh = null;
                bool destroySourceMesh = false;

                if (sourceFilter != null && sourceFilter.sharedMesh != null)
                {
                    sourceRenderer = sourceFilter.GetComponent<MeshRenderer>();
                    sourceTransform = sourceFilter.transform;
                    sourceMesh = sourceFilter.sharedMesh;
                }
                else if (sourceSkinned != null && sourceSkinned.sharedMesh != null)
                {
                    sourceRenderer = sourceSkinned;
                    sourceTransform = sourceSkinned.transform;
                    sourceMesh = new Mesh();
                    sourceMesh.name = sourceSkinned.sharedMesh.name + "_BakedForSegmentation";
                    sourceSkinned.BakeMesh(sourceMesh);
                    destroySourceMesh = true;
                }

                if (sourceTransform == null || sourceMesh == null)
                {
                    return basePrefab;
                }

                Material segmentMaterial = baseMaterial != null ? baseMaterial : sourceRenderer != null ? sourceRenderer.sharedMaterial : null;
                Dictionary<PandaBodyRegion, SegmentMeshBuilder> builders = CreateBodySegmentBuilders(sourceMesh, sourceTransform, root.transform);
                Vector3[] sourceVertices = sourceMesh.vertices;
                int[] triangles = sourceMesh.triangles;

                for (int triangleIndex = 0; triangleIndex + 2 < triangles.Length; triangleIndex += 3)
                {
                    int a = triangles[triangleIndex];
                    int b = triangles[triangleIndex + 1];
                    int c = triangles[triangleIndex + 2];
                    Vector3 rootA = root.transform.InverseTransformPoint(sourceTransform.TransformPoint(sourceVertices[a]));
                    Vector3 rootB = root.transform.InverseTransformPoint(sourceTransform.TransformPoint(sourceVertices[b]));
                    Vector3 rootC = root.transform.InverseTransformPoint(sourceTransform.TransformPoint(sourceVertices[c]));
                    PandaBodyRegion region = ResolveBodyRegion((rootA + rootB + rootC) / 3f);
                    builders[region].AddTriangle(a, b, c);
                }

                if (destroySourceMesh)
                {
                    UnityEngine.Object.DestroyImmediate(sourceMesh);
                }

                for (int childIndex = root.transform.childCount - 1; childIndex >= 0; childIndex--)
                {
                    UnityEngine.Object.DestroyImmediate(root.transform.GetChild(childIndex).gameObject);
                }

                foreach (KeyValuePair<PandaBodyRegion, SegmentMeshBuilder> pair in builders)
                {
                    Mesh segmentMesh = pair.Value.BuildMesh();
                    if (segmentMesh == null)
                    {
                        continue;
                    }

                    string meshPath = MeshFolder + "/" + SegmentObjectName(pair.Key) + ".asset";
                    DeleteAssetIfExists(meshPath);
                    AssetDatabase.CreateAsset(segmentMesh, meshPath);

                    GameObject segmentObject = new GameObject(SegmentObjectName(pair.Key));
                    segmentObject.transform.SetParent(root.transform, false);
                    MeshFilter meshFilter = segmentObject.AddComponent<MeshFilter>();
                    meshFilter.sharedMesh = segmentMesh;
                    MeshRenderer meshRenderer = segmentObject.AddComponent<MeshRenderer>();
                    if (segmentMaterial != null)
                    {
                        meshRenderer.sharedMaterial = segmentMaterial;
                    }
                }

                basePrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return basePrefab;
        }

        private static WardrobePieceDefinition BuildFullOutfitPiece(WardrobePieceDefinition[] separatePieces)
        {
            if (separatePieces == null || separatePieces.Length == 0)
            {
                return null;
            }

            GameObject root = new GameObject("NR_Panda2Clean_Body_FullOutfit");
            try
            {
                for (int i = 0; i < separatePieces.Length; i++)
                {
                    WardrobePieceDefinition piece = separatePieces[i];
                    GameObject sourcePrefab = piece != null ? piece.Prefab : null;
                    if (sourcePrefab == null)
                    {
                        continue;
                    }

                    GameObject instance = InstantiateDetached(sourcePrefab, root.transform);
                    if (instance == null)
                    {
                        continue;
                    }

                    instance.name = piece.PieceId;
                    instance.transform.localPosition = piece.LocalPositionOffset;
                    instance.transform.localRotation = Quaternion.Euler(piece.LocalEulerOffset);
                    instance.transform.localScale = piece.LocalScale;
                    SetHierarchyActive(instance, true);
                }

                GameObject fullOutfitPrefab = PrefabUtility.SaveAsPrefabAsset(root, FullOutfitPrefabPath);
                WardrobePieceDefinition fullOutfit = AssetDatabase.LoadAssetAtPath<WardrobePieceDefinition>(FullOutfitDefinitionPath);
                if (fullOutfit == null)
                {
                    fullOutfit = ScriptableObject.CreateInstance<WardrobePieceDefinition>();
                    AssetDatabase.CreateAsset(fullOutfit, FullOutfitDefinitionPath);
                }

                ConfigureWardrobePieceAsset(
                    fullOutfit,
                    "wardrobe.panda.panda2clean.body_full_outfit",
                    "Atuendo completo neon",
                    "Conjunto completo armado desde las piezas separadas de Panda2.",
                    CharacterId.Panda,
                    WardrobeSlot.Body,
                    fullOutfitPrefab,
                    "Characters/Panda/Wardrobe/Prefabs/NR_Panda2Clean_Body_FullOutfit",
                    Vector3.zero,
                    Vector3.zero,
                    Vector3.one,
                    HideTokensForSlot(WardrobeSlot.Body),
                    true);

                return fullOutfit;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static WardrobePieceDefinition[] BuildCatalogPieces(WardrobePieceDefinition fullOutfitPiece, WardrobePieceDefinition[] separatePieces)
        {
            WardrobePieceDefinition[] catalogPieces = new WardrobePieceDefinition[(separatePieces?.Length ?? 0) + 1];
            catalogPieces[0] = fullOutfitPiece;
            if (separatePieces != null)
            {
                Array.Copy(separatePieces, 0, catalogPieces, 1, separatePieces.Length);
            }

            return catalogPieces;
        }

        private static GameObject BuildFittedPrefab(
            GameObject source,
            string prefabName,
            string prefabPath,
            Bounds targetBounds,
            bool uniformByHeight,
            Material material,
            Vector3 modelEulerOffset,
            BodyPointCloud bodyPointCloud,
            SurfaceFitProfile surfaceFit,
            WardrobeSlot materialSlot,
            bool preserveImportedMaterials)
        {
            GameObject root = new GameObject(prefabName);
            GameObject model = InstantiateDetached(source, root.transform);
            if (model == null)
            {
                UnityEngine.Object.DestroyImmediate(root);
                return null;
            }

            model.name = "Panda2_SourceModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(modelEulerOffset);
            model.transform.localScale = Vector3.one;
            StripImportedRuntimeComponents(root);
            RemoveImportedHelpers(root.transform);
            FitToBounds(model.transform, root.transform, targetBounds, uniformByHeight);
            ApplySurfaceFit(prefabName, model.transform, root.transform, bodyPointCloud, surfaceFit);
            if (surfaceFit.Enabled)
            {
                ApplyRootSpaceBoundsFit(model.transform, root.transform, targetBounds);
            }

            if (preserveImportedMaterials)
            {
                ApplyFittedArtMaterials(root, materialSlot);
            }
            else
            {
                ApplyMaterial(root, material);
            }

            RecordFitReport(prefabName, targetBounds, model.transform, root.transform, modelEulerOffset);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void ResetFitReport()
        {
            string absolutePath = ToProjectAbsolutePath(FitReportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
            File.WriteAllText(
                absolutePath,
                "Panda wardrobe fit report\n" +
                "Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "\n\n");
        }

        private static void RecordFitReport(string prefabName, Bounds targetBounds, Transform model, Transform relativeTo, Vector3 modelEulerOffset)
        {
            if (model == null || relativeTo == null)
            {
                return;
            }

            string absolutePath = ToProjectAbsolutePath(FitReportPath);
            if (!TryCalculateLocalRendererBounds(model.gameObject, relativeTo, out Bounds finalBounds))
            {
                File.AppendAllText(absolutePath, prefabName + ": no renderer bounds\n");
                return;
            }

            Vector3 centerDelta = finalBounds.center - targetBounds.center;
            Vector3 sizeDelta = finalBounds.size - targetBounds.size;
            string line =
                prefabName +
                "\n  target center " + FormatVector(targetBounds.center) + " size " + FormatVector(targetBounds.size) +
                "\n  final  center " + FormatVector(finalBounds.center) + " size " + FormatVector(finalBounds.size) +
                "\n  delta  center " + FormatVector(centerDelta) + " size " + FormatVector(sizeDelta) +
                "\n  model  pos " + FormatVector(model.localPosition) + " rot " + FormatVector(modelEulerOffset) + " scale " + FormatVector(model.localScale) +
                "\n\n";
            File.AppendAllText(absolutePath, line);
        }

        private static string FormatVector(Vector3 value)
        {
            return "(" +
                FormatFloat(value.x) + ", " +
                FormatFloat(value.y) + ", " +
                FormatFloat(value.z) + ")";
        }

        private static string FormatFloat(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static void ApplySurfaceFit(
            string prefabName,
            Transform model,
            Transform relativeTo,
            BodyPointCloud bodyPointCloud,
            SurfaceFitProfile surfaceFit)
        {
            if (!surfaceFit.Enabled || model == null || relativeTo == null || bodyPointCloud == null || bodyPointCloud.Count == 0)
            {
                return;
            }

            MeshFilter[] meshFilters = model.GetComponentsInChildren<MeshFilter>(true);
            for (int meshIndex = 0; meshIndex < meshFilters.Length; meshIndex++)
            {
                MeshFilter meshFilter = meshFilters[meshIndex];
                if (meshFilter == null || meshFilter.sharedMesh == null)
                {
                    continue;
                }

                Mesh moldedMesh = BuildMoldedMesh(meshFilter.sharedMesh, meshFilter.transform, relativeTo, bodyPointCloud, surfaceFit);
                if (moldedMesh == null)
                {
                    continue;
                }

                string meshPath = MeshFolder + "/" + prefabName + "_" + MakeSafeFileName(meshFilter.gameObject.name) + "_Molded.asset";
                DeleteAssetIfExists(meshPath);
                AssetDatabase.CreateAsset(moldedMesh, meshPath);
                meshFilter.sharedMesh = moldedMesh;
                EditorUtility.SetDirty(meshFilter);
            }
        }

        private static Mesh BuildMoldedMesh(
            Mesh sourceMesh,
            Transform meshTransform,
            Transform relativeTo,
            BodyPointCloud bodyPointCloud,
            SurfaceFitProfile surfaceFit)
        {
            Mesh moldedMesh = UnityEngine.Object.Instantiate(sourceMesh);
            moldedMesh.name = sourceMesh.name + "_Molded";
            Vector3[] vertices = moldedMesh.vertices;
            bool changed = false;

            for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
            {
                Vector3 rootPoint = relativeTo.InverseTransformPoint(meshTransform.TransformPoint(vertices[vertexIndex]));
                if (rootPoint.y < surfaceFit.MinY || rootPoint.y > surfaceFit.MaxY)
                {
                    continue;
                }

                if (!bodyPointCloud.TryFindNearest(rootPoint, surfaceFit.MaxSearchDistance, out Vector3 nearestBodyPoint))
                {
                    continue;
                }

                Vector3 awayFromBody = rootPoint - nearestBodyPoint;
                float distance = awayFromBody.magnitude;
                if (distance <= BoundsEpsilon)
                {
                    continue;
                }

                Vector3 direction = awayFromBody / distance;
                Vector3 targetPoint = nearestBodyPoint + direction * surfaceFit.Clearance;
                float influence = ResolveSurfaceFitInfluence(distance, surfaceFit);
                if (influence <= 0f)
                {
                    continue;
                }

                rootPoint = Vector3.Lerp(rootPoint, targetPoint, influence);
                vertices[vertexIndex] = meshTransform.InverseTransformPoint(relativeTo.TransformPoint(rootPoint));
                changed = true;
            }

            if (!changed)
            {
                UnityEngine.Object.DestroyImmediate(moldedMesh);
                return null;
            }

            moldedMesh.vertices = vertices;
            moldedMesh.RecalculateBounds();
            moldedMesh.RecalculateNormals();
            return moldedMesh;
        }

        private static void ApplyRootSpaceBoundsFit(Transform model, Transform relativeTo, Bounds targetBounds)
        {
            if (model == null || relativeTo == null)
            {
                return;
            }

            if (!TryCalculateLocalRendererBounds(model.gameObject, relativeTo, out Bounds currentBounds))
            {
                return;
            }

            Vector3 currentSize = currentBounds.size;
            if (currentSize.sqrMagnitude <= BoundsSqrEpsilon)
            {
                return;
            }

            Vector3 axisScale = new Vector3(
                currentSize.x > BoundsEpsilon ? targetBounds.size.x / currentSize.x : 1f,
                currentSize.y > BoundsEpsilon ? targetBounds.size.y / currentSize.y : 1f,
                currentSize.z > BoundsEpsilon ? targetBounds.size.z / currentSize.z : 1f);

            MeshFilter[] meshFilters = model.GetComponentsInChildren<MeshFilter>(true);
            for (int meshIndex = 0; meshIndex < meshFilters.Length; meshIndex++)
            {
                MeshFilter meshFilter = meshFilters[meshIndex];
                if (meshFilter == null || meshFilter.sharedMesh == null)
                {
                    continue;
                }

                Mesh mesh = meshFilter.sharedMesh;
                Vector3[] vertices = mesh.vertices;
                for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
                {
                    Vector3 rootPoint = relativeTo.InverseTransformPoint(meshFilter.transform.TransformPoint(vertices[vertexIndex]));
                    Vector3 fittedRootPoint = targetBounds.center + Vector3.Scale(rootPoint - currentBounds.center, axisScale);
                    vertices[vertexIndex] = meshFilter.transform.InverseTransformPoint(relativeTo.TransformPoint(fittedRootPoint));
                }

                mesh.vertices = vertices;
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
                EditorUtility.SetDirty(mesh);
                EditorUtility.SetDirty(meshFilter);
            }
        }

        private static float ResolveSurfaceFitInfluence(float distance, SurfaceFitProfile surfaceFit)
        {
            if (distance > surfaceFit.Clearance)
            {
                float normalized = Mathf.InverseLerp(surfaceFit.Clearance, surfaceFit.MaxSearchDistance, distance);
                return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(normalized)) * surfaceFit.Strength;
            }

            float insideNormalized = Mathf.InverseLerp(surfaceFit.Clearance, 0f, distance);
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(insideNormalized)) * surfaceFit.Strength * 0.65f;
        }

        private static string MakeSafeFileName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "Mesh";
            }

            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < invalid.Length; i++)
            {
                value = value.Replace(invalid[i], '_');
            }

            return value.Replace(' ', '_');
        }

        private static Dictionary<PandaBodyRegion, SegmentMeshBuilder> CreateBodySegmentBuilders(Mesh sourceMesh, Transform sourceTransform, Transform relativeTo)
        {
            Dictionary<PandaBodyRegion, SegmentMeshBuilder> builders = new Dictionary<PandaBodyRegion, SegmentMeshBuilder>();
            builders[PandaBodyRegion.Head] = new SegmentMeshBuilder(SegmentObjectName(PandaBodyRegion.Head), sourceMesh, sourceTransform, relativeTo);
            builders[PandaBodyRegion.Torso] = new SegmentMeshBuilder(SegmentObjectName(PandaBodyRegion.Torso), sourceMesh, sourceTransform, relativeTo);
            builders[PandaBodyRegion.Legs] = new SegmentMeshBuilder(SegmentObjectName(PandaBodyRegion.Legs), sourceMesh, sourceTransform, relativeTo);
            builders[PandaBodyRegion.Feet] = new SegmentMeshBuilder(SegmentObjectName(PandaBodyRegion.Feet), sourceMesh, sourceTransform, relativeTo);
            builders[PandaBodyRegion.Hands] = new SegmentMeshBuilder(SegmentObjectName(PandaBodyRegion.Hands), sourceMesh, sourceTransform, relativeTo);
            return builders;
        }

        private static PandaBodyRegion ResolveBodyRegion(Vector3 rootPoint)
        {
            if (rootPoint.y >= 1.18f)
            {
                return PandaBodyRegion.Head;
            }

            if (rootPoint.y <= 0.24f)
            {
                return PandaBodyRegion.Feet;
            }

            if (Mathf.Abs(rootPoint.x) >= 0.46f && rootPoint.y >= 0.34f && rootPoint.y <= 0.9f)
            {
                return PandaBodyRegion.Hands;
            }

            if (rootPoint.y < 0.72f)
            {
                return PandaBodyRegion.Legs;
            }

            return PandaBodyRegion.Torso;
        }

        private static string SegmentObjectName(PandaBodyRegion region)
        {
            switch (region)
            {
                case PandaBodyRegion.Head:
                    return "NR_Panda_Body_Head";
                case PandaBodyRegion.Torso:
                    return "NR_Panda_Body_Torso";
                case PandaBodyRegion.Legs:
                    return "NR_Panda_Body_Legs";
                case PandaBodyRegion.Feet:
                    return "NR_Panda_Body_Feet";
                case PandaBodyRegion.Hands:
                    return "NR_Panda_Body_Hands";
                default:
                    return "NR_Panda_Body_Unknown";
            }
        }

        private static string[] HideTokensForSlot(WardrobeSlot slot)
        {
            switch (slot)
            {
                case WardrobeSlot.Body:
                    return new[]
                    {
                        SegmentObjectName(PandaBodyRegion.Torso),
                        SegmentObjectName(PandaBodyRegion.Legs),
                        SegmentObjectName(PandaBodyRegion.Feet),
                        SegmentObjectName(PandaBodyRegion.Hands)
                    };
                case WardrobeSlot.Torso:
                    return new[] { SegmentObjectName(PandaBodyRegion.Torso) };
                case WardrobeSlot.Legs:
                    return new[] { SegmentObjectName(PandaBodyRegion.Legs) };
                case WardrobeSlot.Feet:
                    return new[] { SegmentObjectName(PandaBodyRegion.Feet) };
                case WardrobeSlot.Hands:
                    return new[] { SegmentObjectName(PandaBodyRegion.Hands) };
                default:
                    return Array.Empty<string>();
            }
        }

        private static void FitToBounds(Transform model, Transform relativeTo, Bounds targetBounds, bool uniformByHeight)
        {
            if (!TryCalculateLocalRendererBounds(model.gameObject, relativeTo, out Bounds currentBounds))
            {
                return;
            }

            Vector3 currentSize = currentBounds.size;
            if (currentSize.sqrMagnitude <= BoundsSqrEpsilon)
            {
                return;
            }

            Vector3 scale;
            if (uniformByHeight)
            {
                float uniform = currentSize.y > BoundsEpsilon
                    ? targetBounds.size.y / currentSize.y
                    : ResolveFallbackScale(currentSize, targetBounds.size);
                scale = Vector3.one * uniform;
            }
            else
            {
                scale = ResolveNonUniformScale(model, relativeTo, currentSize, targetBounds.size);
            }

            model.localScale = Vector3.Scale(model.localScale, scale);
            if (TryCalculateLocalRendererBounds(model.gameObject, relativeTo, out Bounds fittedBounds))
            {
                model.localPosition += targetBounds.center - fittedBounds.center;
            }
        }

        private static Vector3 ResolveNonUniformScale(Transform model, Transform relativeTo, Vector3 currentSize, Vector3 targetSize)
        {
            float fallback = ResolveFallbackScale(currentSize, targetSize);
            int localXTargetAxis = ResolveDominantTargetAxis(model, relativeTo, Vector3.right);
            int localYTargetAxis = ResolveDominantTargetAxis(model, relativeTo, Vector3.up);
            int localZTargetAxis = ResolveDominantTargetAxis(model, relativeTo, Vector3.forward);

            return new Vector3(
                ResolveAxisScale(localXTargetAxis, currentSize, targetSize, fallback),
                ResolveAxisScale(localYTargetAxis, currentSize, targetSize, fallback),
                ResolveAxisScale(localZTargetAxis, currentSize, targetSize, fallback));
        }

        private static int ResolveDominantTargetAxis(Transform model, Transform relativeTo, Vector3 localAxis)
        {
            if (model == null)
            {
                return DominantAxis(localAxis);
            }

            Vector3 orientedAxis = model.TransformDirection(localAxis);
            if (relativeTo != null)
            {
                orientedAxis = relativeTo.InverseTransformDirection(orientedAxis);
            }

            return DominantAxis(orientedAxis);
        }

        private static int DominantAxis(Vector3 axis)
        {
            axis = new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
            if (axis.x >= axis.y && axis.x >= axis.z)
            {
                return 0;
            }

            return axis.y >= axis.z ? 1 : 2;
        }

        private static float ResolveAxisScale(int axis, Vector3 currentSize, Vector3 targetSize, float fallback)
        {
            float current = GetAxis(currentSize, axis);
            if (current <= BoundsEpsilon)
            {
                return fallback;
            }

            return GetAxis(targetSize, axis) / current;
        }

        private static float GetAxis(Vector3 value, int axis)
        {
            switch (axis)
            {
                case 0:
                    return value.x;
                case 1:
                    return value.y;
                default:
                    return value.z;
            }
        }

        private static float ResolveFallbackScale(Vector3 currentSize, Vector3 targetSize)
        {
            float total = 0f;
            int count = 0;
            AddAxisScale(currentSize.x, targetSize.x, ref total, ref count);
            AddAxisScale(currentSize.y, targetSize.y, ref total, ref count);
            AddAxisScale(currentSize.z, targetSize.z, ref total, ref count);
            return count > 0 ? total / count : 1f;
        }

        private static void AddAxisScale(float current, float target, ref float total, ref int count)
        {
            if (current <= BoundsEpsilon)
            {
                return;
            }

            total += target / current;
            count++;
        }

        private static bool TryCalculateLocalRendererBounds(GameObject root, Transform relativeTo, out Bounds bounds)
        {
            bool hasBounds = false;
            bounds = new Bounds(Vector3.zero, Vector3.zero);

            MeshFilter[] meshFilters = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < meshFilters.Length; i++)
            {
                MeshFilter meshFilter = meshFilters[i];
                if (meshFilter == null || meshFilter.sharedMesh == null)
                {
                    continue;
                }

                EncapsulateMeshBoundsOrVertices(meshFilter.sharedMesh, meshFilter.transform, relativeTo, ref bounds, ref hasBounds);
            }

            SkinnedMeshRenderer[] skinnedMeshes = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinnedMeshes.Length; i++)
            {
                SkinnedMeshRenderer skinnedMesh = skinnedMeshes[i];
                if (skinnedMesh == null || skinnedMesh.sharedMesh == null)
                {
                    continue;
                }

                EncapsulateMeshBoundsOrVertices(skinnedMesh.sharedMesh, skinnedMesh.transform, relativeTo, ref bounds, ref hasBounds);
            }

            if (hasBounds)
            {
                return true;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Bounds worldBounds = renderer.bounds;
                if (worldBounds.size.sqrMagnitude <= BoundsSqrEpsilon)
                {
                    continue;
                }

                EncapsulateWorldBounds(worldBounds, relativeTo, ref bounds, ref hasBounds);
            }

            return hasBounds;
        }

        private static void EncapsulateWorldBounds(Bounds worldBounds, Transform relativeTo, ref Bounds bounds, ref bool hasBounds)
        {
            Vector3 min = worldBounds.min;
            Vector3 max = worldBounds.max;
            Vector3[] corners =
            {
                new Vector3(min.x, min.y, min.z),
                new Vector3(min.x, min.y, max.z),
                new Vector3(min.x, max.y, min.z),
                new Vector3(min.x, max.y, max.z),
                new Vector3(max.x, min.y, min.z),
                new Vector3(max.x, min.y, max.z),
                new Vector3(max.x, max.y, min.z),
                new Vector3(max.x, max.y, max.z)
            };

            for (int cornerIndex = 0; cornerIndex < corners.Length; cornerIndex++)
            {
                EncapsulatePoint(relativeTo.InverseTransformPoint(corners[cornerIndex]), ref bounds, ref hasBounds);
            }
        }

        private static void EncapsulateMeshBounds(Bounds meshBounds, Transform meshTransform, Transform relativeTo, ref Bounds bounds, ref bool hasBounds)
        {
            if (meshTransform == null || meshBounds.size.sqrMagnitude <= BoundsSqrEpsilon)
            {
                return;
            }

            Vector3 min = meshBounds.min;
            Vector3 max = meshBounds.max;
            Vector3[] corners =
            {
                new Vector3(min.x, min.y, min.z),
                new Vector3(min.x, min.y, max.z),
                new Vector3(min.x, max.y, min.z),
                new Vector3(min.x, max.y, max.z),
                new Vector3(max.x, min.y, min.z),
                new Vector3(max.x, min.y, max.z),
                new Vector3(max.x, max.y, min.z),
                new Vector3(max.x, max.y, max.z)
            };

            for (int cornerIndex = 0; cornerIndex < corners.Length; cornerIndex++)
            {
                Vector3 worldPoint = meshTransform.TransformPoint(corners[cornerIndex]);
                EncapsulatePoint(relativeTo.InverseTransformPoint(worldPoint), ref bounds, ref hasBounds);
            }
        }

        private static void EncapsulateMeshBoundsOrVertices(Mesh mesh, Transform meshTransform, Transform relativeTo, ref Bounds bounds, ref bool hasBounds)
        {
            if (mesh == null || meshTransform == null)
            {
                return;
            }

            if (mesh.bounds.size.sqrMagnitude > BoundsSqrEpsilon)
            {
                EncapsulateMeshBounds(mesh.bounds, meshTransform, relativeTo, ref bounds, ref hasBounds);
                return;
            }

            Vector3[] vertices = mesh.vertices;
            for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
            {
                Vector3 worldPoint = meshTransform.TransformPoint(vertices[vertexIndex]);
                EncapsulatePoint(relativeTo.InverseTransformPoint(worldPoint), ref bounds, ref hasBounds);
            }
        }

        private static void EncapsulatePoint(Vector3 point, ref Bounds bounds, ref bool hasBounds)
        {
            if (!hasBounds)
            {
                bounds = new Bounds(point, Vector3.zero);
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(point);
            }
        }

        private static void ConfigurePandaPrefab(GameObject baseVisualPrefab, WardrobePresetDefinition preset)
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PandaPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogWarning("Could not configure Panda because Panda prefab is missing.");
                return;
            }

            try
            {
                RemoveVisualDescendants(prefabRoot.transform);

                GameObject visualObject = new GameObject(VisualRootName);
                Transform visual = visualObject.transform;
                visual.SetParent(prefabRoot.transform, false);
                visual.localPosition = Vector3.zero;
                visual.localRotation = Quaternion.identity;
                visual.localScale = Vector3.one;

                GameObject wardrobeRoot = new GameObject(WardrobeRootName);
                wardrobeRoot.transform.SetParent(visual, false);

                if (baseVisualPrefab != null)
                {
                    GameObject baseInstance = PrefabUtility.InstantiatePrefab(baseVisualPrefab, visual) as GameObject;
                    if (baseInstance != null && PrefabUtility.IsPartOfPrefabInstance(baseInstance))
                    {
                        PrefabUtility.UnpackPrefabInstance(baseInstance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    }

                    if (baseInstance == null)
                    {
                        baseInstance = InstantiateDetached(baseVisualPrefab, visual);
                    }

                    if (baseInstance != null)
                    {
                        baseInstance.name = "NR_Panda2Clean_BaseMannequinVisual";
                        baseInstance.transform.localPosition = Vector3.zero;
                        baseInstance.transform.localRotation = Quaternion.identity;
                        baseInstance.transform.localScale = Vector3.one;
                        StripImportedRuntimeComponents(baseInstance);
                        SetHierarchyActive(baseInstance, true);
                    }
                }

                CharacterWardrobeController wardrobe = prefabRoot.GetComponent<CharacterWardrobeController>();
                if (wardrobe == null)
                {
                    wardrobe = prefabRoot.AddComponent<CharacterWardrobeController>();
                }

                wardrobe.SetVisualRoot(visual);
                wardrobe.Configure(CharacterId.Panda, preset, true);
                wardrobe.ConfigureBaseHiddenRendererRules(Array.Empty<WardrobeRendererHideRule>());
                EditorUtility.SetDirty(wardrobe);

                CharacterProceduralLocomotion locomotion = prefabRoot.GetComponent<CharacterProceduralLocomotion>();
                if (locomotion == null)
                {
                    locomotion = prefabRoot.AddComponent<CharacterProceduralLocomotion>();
                }

                if (locomotion != null)
                {
                    locomotion.SetVisualRoot(visual);
                    locomotion.ConfigureMotionProfile(0.012f, 0.032f, 0.058f, 8.2f, 7.5f, 5.8f, 0.075f);
                    EditorUtility.SetDirty(locomotion);
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, PandaPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void RemoveVisualDescendants(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform child = root.GetChild(i);
                if (child.name == VisualRootName || IsLegacyVisual(child.name))
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                    continue;
                }

                RemoveVisualDescendants(child);
            }
        }

        private static bool IsLegacyVisual(string objectName)
        {
            for (int i = 0; i < LegacyVisualNames.Length; i++)
            {
                if (string.Equals(objectName, LegacyVisualNames[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static GameObject InstantiateDetached(GameObject source, Transform parent)
        {
            if (source == null)
            {
                return null;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(source, parent) as GameObject;
            if (instance == null)
            {
                instance = UnityEngine.Object.Instantiate(source, parent);
            }

            if (instance != null && PrefabUtility.IsPartOfPrefabInstance(instance))
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }

            return instance;
        }

        private static WardrobeCatalogDefinition BuildCatalog(WardrobePieceDefinition[] pieces)
        {
            WardrobeCatalogDefinition catalog = AssetDatabase.LoadAssetAtPath<WardrobeCatalogDefinition>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<WardrobeCatalogDefinition>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            ConfigureCatalogAsset(catalog, CharacterId.Panda, pieces);
            return catalog;
        }

        private static WardrobePresetDefinition BuildPrototypePreset(WardrobePieceDefinition[] presetPieces)
        {
            WardrobePresetDefinition preset = AssetDatabase.LoadAssetAtPath<WardrobePresetDefinition>(PrototypePresetPath);
            if (preset == null)
            {
                preset = ScriptableObject.CreateInstance<WardrobePresetDefinition>();
                AssetDatabase.CreateAsset(preset, PrototypePresetPath);
            }

            ConfigurePresetAsset(
                preset,
                "wardrobe.panda.panda2clean.modular_streetwear",
                "Panda2 Clean Modular",
                CharacterId.Panda,
                presetPieces ?? Array.Empty<WardrobePieceDefinition>(),
                null,
                null);
            AssetDatabase.SaveAssetIfDirty(preset);
            return preset;
        }

        private static void ConfigureWardrobePieceAsset(
            WardrobePieceDefinition piece,
            string id,
            string displayName,
            string description,
            CharacterId fit,
            WardrobeSlot slot,
            GameObject prefab,
            string resourcePath,
            Vector3 positionOffset,
            Vector3 eulerOffset,
            Vector3 scale,
            string[] hideRendererTokens,
            bool prototypeOnly)
        {
            piece.ConfigureRuntime(
                id,
                displayName,
                description,
                fit,
                slot,
                prefab,
                resourcePath,
                positionOffset,
                eulerOffset,
                scale == Vector3.zero ? Vector3.one : scale,
                hideRendererTokens ?? Array.Empty<string>(),
                prototypeOnly);
            EditorUtility.SetDirty(piece);
            AssetDatabase.SaveAssetIfDirty(piece);
        }

        private static void ConfigureCatalogAsset(WardrobeCatalogDefinition catalog, CharacterId fit, WardrobePieceDefinition[] pieces)
        {
            catalog.ConfigureRuntime(fit, pieces ?? Array.Empty<WardrobePieceDefinition>());
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        private static void ConfigurePresetAsset(
            WardrobePresetDefinition preset,
            string id,
            string displayName,
            CharacterId fit,
            WardrobePieceDefinition[] pieces,
            GameObject previewPrefab,
            string previewResourcePath)
        {
            preset.ConfigureRuntime(
                id,
                displayName,
                fit,
                pieces ?? Array.Empty<WardrobePieceDefinition>(),
                previewPrefab,
                previewResourcePath);
            EditorUtility.SetDirty(preset);
            AssetDatabase.SaveAssetIfDirty(preset);
        }

        private static void BuildAnimationAssets()
        {
            string walkPath = ImportedRoot + "/" + BipedSourceFolder + "/" + BipedWalkFileName;
            string rigPath = ImportedRoot + "/" + BipedSourceFolder + "/" + BipedRigFileName;
            ConfigureAnimationImporter(walkPath);
            ConfigureRigImporter(rigPath);

            AnimationClip walkClip = LoadPrimaryClip(walkPath);
            RuntimeAnimatorController controller = null;
            if (walkClip != null)
            {
                controller = BuildLocomotionController(walkClip);
            }

            BuildRigReferencePrefab(rigPath, controller);
        }

        private static void ConfigureAnimationImporter(string assetPath)
        {
            if (!File.Exists(ToProjectAbsolutePath(assetPath)))
            {
                return;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null)
            {
                return;
            }

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                changed = true;
            }

            if (!importer.importAnimation)
            {
                importer.importAnimation = true;
                changed = true;
            }

            if (importer.optimizeGameObjects)
            {
                importer.optimizeGameObjects = false;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureRigImporter(string assetPath)
        {
            if (!File.Exists(ToProjectAbsolutePath(assetPath)))
            {
                return;
            }

            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            }

            if (importer == null)
            {
                return;
            }

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                changed = true;
            }

            if (importer.importAnimation)
            {
                importer.importAnimation = false;
                changed = true;
            }

            if (importer.optimizeGameObjects)
            {
                importer.optimizeGameObjects = false;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static AnimationClip LoadPrimaryClip(string assetPath)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < assets.Length; i++)
            {
                AnimationClip clip = assets[i] as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                {
                    return clip;
                }
            }

            return null;
        }

        private static RuntimeAnimatorController BuildLocomotionController(AnimationClip walkClip)
        {
            Directory.CreateDirectory(ToProjectAbsolutePath(AnimationFolder));
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorControllerPath);
            }

            AnimatorControllerLayer layer = controller.layers[0];
            AnimatorStateMachine stateMachine = layer.stateMachine;
            for (int i = stateMachine.states.Length - 1; i >= 0; i--)
            {
                stateMachine.RemoveState(stateMachine.states[i].state);
            }

            AnimatorState walkState = stateMachine.AddState("Walk Prototype");
            walkState.motion = walkClip;
            stateMachine.defaultState = walkState;
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void BuildRigReferencePrefab(string rigPath, RuntimeAnimatorController controller)
        {
            GameObject rigSource = AssetDatabase.LoadAssetAtPath<GameObject>(rigPath);
            if (rigSource == null)
            {
                return;
            }

            GameObject prefab = BuildFittedPrefab(
                rigSource,
                "NR_Panda2Clean_RigReference",
                RigReferencePrefabPath,
                new Bounds(new Vector3(0f, 0.875f, 0f), new Vector3(1.51f, 1.75f, 0.7f)),
                true,
                null,
                Vector3.zero,
                null,
                SurfaceFitProfile.None,
                WardrobeSlot.Body,
                false);

            if (prefab == null || controller == null)
            {
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(RigReferencePrefabPath);
            if (root == null)
            {
                return;
            }

            try
            {
                Animator animator = root.GetComponentInChildren<Animator>(true);
                if (animator == null)
                {
                    animator = root.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                EditorUtility.SetDirty(animator);
                PrefabUtility.SaveAsPrefabAsset(root, RigReferencePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ResetGeneratedAssets()
        {
            for (int i = 0; i < LegacyGeneratedFolders.Length; i++)
            {
                DeleteAssetIfExists(LegacyGeneratedFolders[i]);
            }
        }

        private static void DeleteAssetIfExists(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath) || AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
        }

        private static void EnsureFolders()
        {
            Directory.CreateDirectory(ToProjectAbsolutePath(ImportedRoot));
            Directory.CreateDirectory(ToProjectAbsolutePath(FittedRoot));
            Directory.CreateDirectory(ToProjectAbsolutePath(PrefabFolder));
            Directory.CreateDirectory(ToProjectAbsolutePath(DefinitionFolder));
            Directory.CreateDirectory(ToProjectAbsolutePath(MaterialFolder));
            Directory.CreateDirectory(ToProjectAbsolutePath(MeshFolder));
            Directory.CreateDirectory(ToProjectAbsolutePath(AnimationFolder));
        }

        private static void CopyAllSourceResources()
        {
            CopySourceFolder(BaseSource.SourceFolder);
            for (int i = 0; i < ReferenceOnlySourceFolders.Length; i++)
            {
                CopySourceFolder(ReferenceOnlySourceFolders[i]);
            }

            for (int i = 0; i < CleanPieces.Length; i++)
            {
                CopySourceFolder(CleanPieces[i].SourceFolder);
            }
        }

        private static void CopySourceFolder(string sourceFolder)
        {
            string absoluteSource = Path.Combine(SourceRoot, sourceFolder);
            if (!Directory.Exists(absoluteSource))
            {
                Debug.LogWarning("Missing Panda2 source folder: " + absoluteSource);
                return;
            }

            string projectDestination = ImportedRoot + "/" + sourceFolder;
            string absoluteDestination = ToProjectAbsolutePath(projectDestination);
            Directory.CreateDirectory(absoluteDestination);

            string[] files = Directory.GetFiles(absoluteSource, "*.*", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string extension = Path.GetExtension(files[i]);
                if (!IsImportableSourceExtension(extension))
                {
                    continue;
                }

                string destination = Path.Combine(absoluteDestination, Path.GetFileName(files[i]));
                File.Copy(files[i], destination, true);
            }
        }

        private static bool IsImportableSourceExtension(string extension)
        {
            return string.Equals(extension, ".fbx", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".jpeg", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".tga", StringComparison.OrdinalIgnoreCase);
        }

        private static string ImportedAssetPath(SourceAsset source)
        {
            return ImportedRoot + "/" + source.SourceFolder + "/" + source.SourceFile;
        }

        private static string ImportedAssetPath(PieceSpec source)
        {
            string fittedPath = FittedRoot + "/" + source.PrefabName + ".fbx";
            if (File.Exists(ToProjectAbsolutePath(fittedPath)))
            {
                return fittedPath;
            }

            return ImportedRoot + "/" + source.SourceFolder + "/" + source.SourceFile;
        }

        private static bool ShouldPreserveFittedMaterials(PieceSpec spec, string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return false;
            }

            if (!IsFittedAssetPath(assetPath))
            {
                return false;
            }

            return spec.Slot == WardrobeSlot.Torso
                || spec.Slot == WardrobeSlot.Legs
                || spec.Slot == WardrobeSlot.Feet
                || spec.Slot == WardrobeSlot.Hands
                || spec.Slot == WardrobeSlot.Face
                || spec.Slot == WardrobeSlot.Neck
                || spec.Slot == WardrobeSlot.Waist;
        }

        private static Vector3 ResolveModelEulerOffset(string assetPath, WardrobeSlot slot, Vector3 configuredOffset)
        {
            if (!IsFittedAssetPath(assetPath))
            {
                return configuredOffset;
            }

            return slot == WardrobeSlot.Torso
                || slot == WardrobeSlot.Legs
                || slot == WardrobeSlot.Feet
                || slot == WardrobeSlot.Hands
                || slot == WardrobeSlot.Face
                || slot == WardrobeSlot.Neck
                || slot == WardrobeSlot.Waist
                    ? Vector3.zero
                    : configuredOffset;
        }

        private static bool IsFittedAssetPath(string assetPath)
        {
            return !string.IsNullOrEmpty(assetPath)
                && assetPath.StartsWith(FittedRoot + "/", StringComparison.OrdinalIgnoreCase);
        }

        private static Material BuildMaterial(MaterialSpec spec)
        {
            string materialPath = MaterialFolder + "/" + spec.MaterialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }

            Texture2D albedo = CopyTexture(spec, string.Empty, "_BaseMap", TextureImporterType.Default, true);
            Texture2D normal = CopyTexture(spec, "_normal", "_Normal", TextureImporterType.NormalMap, false);
            Texture2D metallic = CopyTexture(spec, "_metallic", "_Metallic", TextureImporterType.Default, false);
            Texture2D emission = CopyTexture(spec, "_emission", "_Emission", TextureImporterType.Default, true);

            SetTexture(material, "_BaseMap", albedo);
            SetTexture(material, "_MainTex", albedo);
            SetColor(material, "_BaseColor", Color.white);
            SetColor(material, "_Color", Color.white);

            if (normal != null)
            {
                SetTexture(material, "_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
            }

            if (metallic != null)
            {
                SetTexture(material, "_MetallicGlossMap", metallic);
                SetFloat(material, "_Metallic", 0.32f);
                SetFloat(material, "_Smoothness", 0.5f);
                material.EnableKeyword("_METALLICGLOSSMAP");
            }

            if (emission != null)
            {
                SetTexture(material, "_EmissionMap", emission);
                SetColor(material, "_EmissionColor", Color.white * 1.45f);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Dictionary<string, Material> BuildFittedArtMaterialSet()
        {
            return new Dictionary<string, Material>
            {
                ["leather"] = BuildSolidMaterial("NR_Panda_Fitted_BlackLeather_Mat", new Color(0.012f, 0.011f, 0.013f, 1f), 0f, 0.62f, Color.black, 0f),
                ["fabric"] = BuildSolidMaterial("NR_Panda_Fitted_BlackFabric_Mat", new Color(0.006f, 0.006f, 0.007f, 1f), 0f, 0.74f, Color.black, 0f),
                ["shirt"] = BuildSolidMaterial("NR_Panda_Fitted_CharcoalShirt_Mat", new Color(0.018f, 0.019f, 0.024f, 1f), 0f, 0.66f, Color.black, 0f),
                ["rib"] = BuildSolidMaterial("NR_Panda_Fitted_RibbedTrim_Mat", new Color(0.002f, 0.002f, 0.003f, 1f), 0f, 0.5f, Color.black, 0f),
                ["cyan"] = BuildSolidMaterial("NR_Panda_Fitted_CyanNeon_Mat", new Color(0f, 0.86f, 1f, 1f), 0f, 0.34f, new Color(0f, 0.86f, 1f, 1f), 1.7f),
                ["magenta"] = BuildSolidMaterial("NR_Panda_Fitted_MagentaNeon_Mat", new Color(1f, 0f, 0.78f, 1f), 0f, 0.34f, new Color(1f, 0f, 0.78f, 1f), 1.7f),
                ["lens"] = BuildSolidMaterial("NR_Panda_Fitted_SmokedLens_Mat", new Color(0.035f, 0.02f, 0.052f, 1f), 0f, 0.18f, new Color(0.45f, 0.05f, 0.75f, 1f), 0.18f),
                ["gold"] = BuildSolidMaterial("NR_Panda_Fitted_GoldTrim_Mat", new Color(0.92f, 0.58f, 0.10f, 1f), 0.45f, 0.32f, new Color(1f, 0.48f, 0.06f, 1f), 0.25f),
            };
        }

        private static Material BuildSolidMaterial(string materialName, Color baseColor, float metallic, float smoothness, Color emissionColor, float emissionStrength)
        {
            string materialPath = MaterialFolder + "/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                material = new Material(shader);
                Directory.CreateDirectory(ToProjectAbsolutePath(MaterialFolder));
                AssetDatabase.CreateAsset(material, materialPath);
            }

            ClearTexture(material, "_BaseMap");
            ClearTexture(material, "_MainTex");
            ClearTexture(material, "_BumpMap");
            ClearTexture(material, "_MetallicGlossMap");
            ClearTexture(material, "_EmissionMap");
            SetColor(material, "_BaseColor", baseColor);
            SetColor(material, "_Color", baseColor);
            SetFloat(material, "_Metallic", metallic);
            SetFloat(material, "_Smoothness", smoothness);

            if (emissionStrength > 0f)
            {
                SetColor(material, "_EmissionColor", emissionColor * emissionStrength);
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D CopyTexture(MaterialSpec spec, string suffix, string outputSuffix, TextureImporterType textureType, bool sRgb)
        {
            string fileName = spec.TextureStem + suffix + ".png";
            string sourcePath = Path.Combine(SourceRoot, spec.SourceFolder, fileName).Replace('\\', '/');
            if (!File.Exists(sourcePath))
            {
                return null;
            }

            string destinationPath = MaterialFolder + "/" + spec.MaterialName + outputSuffix + ".png";
            string absoluteDestination = ToProjectAbsolutePath(destinationPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteDestination));
            File.Copy(sourcePath, absoluteDestination, true);
            AssetDatabase.ImportAsset(destinationPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(destinationPath) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != textureType)
                {
                    importer.textureType = textureType;
                    changed = true;
                }

                if (importer.sRGBTexture != sRgb)
                {
                    importer.sRGBTexture = sRgb;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(destinationPath);
        }

        private static void ApplyFittedArtMaterials(GameObject root, WardrobeSlot slot)
        {
            if (root == null)
            {
                return;
            }

            Dictionary<string, Material> materialsByKey = BuildFittedArtMaterialSet();
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Renderer renderer = renderers[rendererIndex];
                if (renderer == null)
                {
                    continue;
                }

                Material material = ResolveFittedArtMaterial(renderer.gameObject.name, slot, materialsByKey);
                if (material == null)
                {
                    continue;
                }

                Material[] sharedMaterials = renderer.sharedMaterials;
                for (int materialIndex = 0; materialIndex < sharedMaterials.Length; materialIndex++)
                {
                    sharedMaterials[materialIndex] = material;
                }

                renderer.sharedMaterials = sharedMaterials;
                EditorUtility.SetDirty(renderer);
            }
        }

        private static Material ResolveFittedArtMaterial(string rendererName, WardrobeSlot slot, Dictionary<string, Material> materialsByKey)
        {
            if (HasToken(rendererName, "Cyan") || IsSunsetBarInRange(rendererName, 0, 3))
            {
                return materialsByKey["cyan"];
            }

            if (HasToken(rendererName, "Magenta") || IsSunsetBarInRange(rendererName, 4, 6))
            {
                return materialsByKey["magenta"];
            }

            if (HasToken(rendererName, "Gold") || HasToken(rendererName, "Chain") || HasToken(rendererName, "SleeveGoldDash"))
            {
                return materialsByKey["gold"];
            }

            if (HasToken(rendererName, "Lens"))
            {
                return materialsByKey["lens"];
            }

            if (HasToken(rendererName, "ZipTooth") || HasToken(rendererName, "KneeSeam") || HasToken(rendererName, "PawPadRib"))
            {
                return materialsByKey["rib"];
            }

            if (HasToken(rendererName, "Sole") || HasToken(rendererName, "Cuff") || HasToken(rendererName, "Hem") || HasToken(rendererName, "CollarRib"))
            {
                return materialsByKey["rib"];
            }

            if (HasToken(rendererName, "ShirtUnderlayer"))
            {
                return materialsByKey["shirt"];
            }

            if (HasToken(rendererName, "OpenJacketShell") || HasToken(rendererName, "Upper") || HasToken(rendererName, "ToeCap"))
            {
                return materialsByKey["leather"];
            }

            if (HasToken(rendererName, "FittedShell"))
            {
                return slot == WardrobeSlot.Legs ? materialsByKey["fabric"] : materialsByKey["leather"];
            }

            if (slot == WardrobeSlot.Waist)
            {
                return materialsByKey["gold"];
            }

            return null;
        }

        private static bool HasToken(string value, string token)
        {
            return !string.IsNullOrEmpty(value)
                && value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsSunsetBarInRange(string rendererName, int minIndex, int maxIndex)
        {
            if (string.IsNullOrEmpty(rendererName))
            {
                return false;
            }

            for (int index = minIndex; index <= maxIndex; index++)
            {
                if (rendererName.IndexOf("SunsetBar_" + index.ToString("00", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static void ApplyMaterial(GameObject root, Material material)
        {
            if (root == null || material == null)
            {
                return;
            }

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Renderer renderer = renderers[rendererIndex];
                if (renderer == null)
                {
                    continue;
                }

                Material[] materials = renderer.sharedMaterials;
                for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
                {
                    materials[materialIndex] = material;
                }

                renderer.sharedMaterials = materials;
                EditorUtility.SetDirty(renderer);
            }
        }

        private static void ConfigureImporter(string assetPath)
        {
            if (!File.Exists(ToProjectAbsolutePath(assetPath)))
            {
                return;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (importer == null)
            {
                return;
            }

            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                changed = true;
            }

            if (importer.optimizeGameObjects)
            {
                importer.optimizeGameObjects = false;
                changed = true;
            }

            if (importer.importAnimation)
            {
                importer.importAnimation = false;
                changed = true;
            }

            if (importer.addCollider)
            {
                importer.addCollider = false;
                changed = true;
            }

            if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static void RemoveImportedHelpers(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform child = root.GetChild(i);
                RemoveImportedHelpers(child);
                if (child.name.IndexOf("Icosphere", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }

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

            Rigidbody[] bodies = root.GetComponentsInChildren<Rigidbody>(true);
            for (int i = bodies.Length - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(bodies[i]);
            }
        }

        private static void SetHierarchyActive(GameObject instance, bool active)
        {
            Transform[] transforms = instance.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                transforms[i].gameObject.SetActive(active);
            }
        }

        private static void SetTexture(Material material, string property, Texture texture)
        {
            if (material != null && texture != null && material.HasProperty(property))
            {
                material.SetTexture(property, texture);
            }
        }

        private static void ClearTexture(Material material, string property)
        {
            if (material != null && material.HasProperty(property))
            {
                material.SetTexture(property, null);
            }
        }

        private static void SetColor(Material material, string property, Color color)
        {
            if (material != null && material.HasProperty(property))
            {
                material.SetColor(property, color);
            }
        }

        private static void SetFloat(Material material, string property, float value)
        {
            if (material != null && material.HasProperty(property))
            {
                material.SetFloat(property, value);
            }
        }

        private static string ToProjectAbsolutePath(string projectRelativePath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            return Path.Combine(projectRoot, projectRelativePath).Replace('/', Path.DirectorySeparatorChar);
        }

        private readonly struct SourceAsset
        {
            public SourceAsset(string key, string sourceFolder, string sourceFile, MaterialSpec material)
                : this(key, sourceFolder, sourceFile, material, Vector3.zero)
            {
            }

            public SourceAsset(string key, string sourceFolder, string sourceFile, MaterialSpec material, Vector3 modelEulerOffset)
            {
                Key = key;
                SourceFolder = sourceFolder;
                SourceFile = sourceFile;
                Material = material;
                ModelEulerOffset = modelEulerOffset;
            }

            public readonly string Key;
            public readonly string SourceFolder;
            public readonly string SourceFile;
            public readonly MaterialSpec Material;
            public readonly Vector3 ModelEulerOffset;
        }

        private readonly struct PieceSpec
        {
            public PieceSpec(
                string key,
                string prefabName,
                string pieceId,
                string displayName,
                string description,
                WardrobeSlot slot,
                string sourceFolder,
                string sourceFile,
                MaterialSpec material,
                Bounds targetBounds)
                : this(key, prefabName, pieceId, displayName, description, slot, sourceFolder, sourceFile, material, targetBounds, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.one, SurfaceFitProfile.None)
            {
            }

            public PieceSpec(
                string key,
                string prefabName,
                string pieceId,
                string displayName,
                string description,
                WardrobeSlot slot,
                string sourceFolder,
                string sourceFile,
                MaterialSpec material,
                Bounds targetBounds,
                Vector3 modelEulerOffset,
                Vector3 localPositionOffset,
                Vector3 localEulerOffset,
                Vector3 localScale)
                : this(key, prefabName, pieceId, displayName, description, slot, sourceFolder, sourceFile, material, targetBounds, modelEulerOffset, localPositionOffset, localEulerOffset, localScale, SurfaceFitProfile.None)
            {
            }

            public PieceSpec(
                string key,
                string prefabName,
                string pieceId,
                string displayName,
                string description,
                WardrobeSlot slot,
                string sourceFolder,
                string sourceFile,
                MaterialSpec material,
                Bounds targetBounds,
                Vector3 modelEulerOffset,
                Vector3 localPositionOffset,
                Vector3 localEulerOffset,
                Vector3 localScale,
                SurfaceFitProfile surfaceFit)
            {
                Key = key;
                PrefabName = prefabName;
                PieceId = pieceId;
                DisplayName = displayName;
                Description = description;
                Slot = slot;
                SourceFolder = sourceFolder;
                SourceFile = sourceFile;
                Material = material;
                TargetBounds = targetBounds;
                ModelEulerOffset = modelEulerOffset;
                LocalPositionOffset = localPositionOffset;
                LocalEulerOffset = localEulerOffset;
                LocalScale = localScale == Vector3.zero ? Vector3.one : localScale;
                SurfaceFit = surfaceFit;
            }

            public readonly string Key;
            public readonly string PrefabName;
            public readonly string PieceId;
            public readonly string DisplayName;
            public readonly string Description;
            public readonly WardrobeSlot Slot;
            public readonly string SourceFolder;
            public readonly string SourceFile;
            public readonly MaterialSpec Material;
            public readonly Bounds TargetBounds;
            public readonly Vector3 ModelEulerOffset;
            public readonly Vector3 LocalPositionOffset;
            public readonly Vector3 LocalEulerOffset;
            public readonly Vector3 LocalScale;
            public readonly SurfaceFitProfile SurfaceFit;
        }

        private readonly struct SurfaceFitProfile
        {
            public static readonly SurfaceFitProfile None = new SurfaceFitProfile(false, 0f, 0f, 0f, 0f, 0f);

            public SurfaceFitProfile(bool enabled, float minY, float maxY, float clearance, float maxSearchDistance, float strength)
            {
                Enabled = enabled;
                MinY = minY;
                MaxY = maxY;
                Clearance = Mathf.Max(BoundsEpsilon, clearance);
                MaxSearchDistance = Mathf.Max(Clearance + BoundsEpsilon, maxSearchDistance);
                Strength = Mathf.Clamp01(strength);
            }

            public readonly bool Enabled;
            public readonly float MinY;
            public readonly float MaxY;
            public readonly float Clearance;
            public readonly float MaxSearchDistance;
            public readonly float Strength;
        }

        private enum PandaBodyRegion
        {
            Head,
            Torso,
            Legs,
            Feet,
            Hands
        }

        private sealed class SegmentMeshBuilder
        {
            private readonly string meshName;
            private readonly Vector3[] sourceVertices;
            private readonly Vector3[] sourceNormals;
            private readonly Vector4[] sourceTangents;
            private readonly Vector2[] sourceUvs;
            private readonly Transform sourceTransform;
            private readonly Transform relativeTo;
            private readonly Dictionary<int, int> vertexMap = new Dictionary<int, int>();
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Vector4> tangents = new List<Vector4>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> triangles = new List<int>();

            public SegmentMeshBuilder(string meshName, Mesh sourceMesh, Transform sourceTransform, Transform relativeTo)
            {
                this.meshName = meshName;
                this.sourceVertices = sourceMesh != null ? sourceMesh.vertices : Array.Empty<Vector3>();
                this.sourceNormals = sourceMesh != null ? sourceMesh.normals : Array.Empty<Vector3>();
                this.sourceTangents = sourceMesh != null ? sourceMesh.tangents : Array.Empty<Vector4>();
                this.sourceUvs = sourceMesh != null ? sourceMesh.uv : Array.Empty<Vector2>();
                this.sourceTransform = sourceTransform;
                this.relativeTo = relativeTo;
            }

            public void AddTriangle(int a, int b, int c)
            {
                triangles.Add(MapVertex(a));
                triangles.Add(MapVertex(b));
                triangles.Add(MapVertex(c));
            }

            public Mesh BuildMesh()
            {
                if (triangles.Count == 0)
                {
                    return null;
                }

                Mesh mesh = new Mesh();
                mesh.name = meshName;
                mesh.indexFormat = vertices.Count > 65535
                    ? UnityEngine.Rendering.IndexFormat.UInt32
                    : UnityEngine.Rendering.IndexFormat.UInt16;
                mesh.SetVertices(vertices);
                if (normals.Count == vertices.Count)
                {
                    mesh.SetNormals(normals);
                }

                if (tangents.Count == vertices.Count)
                {
                    mesh.SetTangents(tangents);
                }

                if (uvs.Count == vertices.Count)
                {
                    mesh.SetUVs(0, uvs);
                }

                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                if (normals.Count != vertices.Count)
                {
                    mesh.RecalculateNormals();
                }

                if (tangents.Count != vertices.Count)
                {
                    mesh.RecalculateTangents();
                }

                return mesh;
            }

            private int MapVertex(int sourceIndex)
            {
                if (vertexMap.TryGetValue(sourceIndex, out int mappedIndex))
                {
                    return mappedIndex;
                }

                if (sourceIndex < 0 || sourceIndex >= sourceVertices.Length || sourceTransform == null || relativeTo == null)
                {
                    return 0;
                }

                Vector3 rootPoint = relativeTo.InverseTransformPoint(sourceTransform.TransformPoint(sourceVertices[sourceIndex]));
                mappedIndex = vertices.Count;
                vertexMap[sourceIndex] = mappedIndex;
                vertices.Add(rootPoint);

                if (sourceNormals != null && sourceNormals.Length == sourceVertices.Length)
                {
                    Vector3 rootNormal = relativeTo.InverseTransformDirection(sourceTransform.TransformDirection(sourceNormals[sourceIndex])).normalized;
                    normals.Add(rootNormal);
                }

                if (sourceTangents != null && sourceTangents.Length == sourceVertices.Length)
                {
                    Vector3 tangentDirection = new Vector3(
                        sourceTangents[sourceIndex].x,
                        sourceTangents[sourceIndex].y,
                        sourceTangents[sourceIndex].z);
                    Vector3 rootTangent = relativeTo.InverseTransformDirection(sourceTransform.TransformDirection(tangentDirection)).normalized;
                    tangents.Add(new Vector4(rootTangent.x, rootTangent.y, rootTangent.z, sourceTangents[sourceIndex].w));
                }

                if (sourceUvs != null && sourceUvs.Length == sourceVertices.Length)
                {
                    uvs.Add(sourceUvs[sourceIndex]);
                }

                return mappedIndex;
            }
        }

        private readonly struct MaterialSpec
        {
            public MaterialSpec(string materialName, string sourceFolder, string textureStem)
            {
                MaterialName = materialName;
                SourceFolder = sourceFolder;
                TextureStem = textureStem;
            }

            public readonly string MaterialName;
            public readonly string SourceFolder;
            public readonly string TextureStem;
        }

        private sealed class BodyPointCloud
        {
            private const float CellSize = 0.08f;
            private readonly Dictionary<Vector3Int, List<Vector3>> cells;

            private BodyPointCloud(Dictionary<Vector3Int, List<Vector3>> cells, int count)
            {
                this.cells = cells;
                Count = count;
            }

            public int Count { get; }

            public static BodyPointCloud Build(GameObject bodyPrefab)
            {
                Dictionary<Vector3Int, List<Vector3>> cells = new Dictionary<Vector3Int, List<Vector3>>();
                if (bodyPrefab == null)
                {
                    return new BodyPointCloud(cells, 0);
                }

                Transform relativeTo = bodyPrefab.transform;
                int count = 0;
                MeshFilter[] meshFilters = bodyPrefab.GetComponentsInChildren<MeshFilter>(true);
                for (int meshIndex = 0; meshIndex < meshFilters.Length; meshIndex++)
                {
                    MeshFilter meshFilter = meshFilters[meshIndex];
                    if (meshFilter == null || meshFilter.sharedMesh == null)
                    {
                        continue;
                    }

                    Vector3[] vertices = meshFilter.sharedMesh.vertices;
                    for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
                    {
                        Vector3 point = relativeTo.InverseTransformPoint(meshFilter.transform.TransformPoint(vertices[vertexIndex]));
                        AddPoint(cells, point);
                        count++;
                    }
                }

                SkinnedMeshRenderer[] skinnedMeshes = bodyPrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int meshIndex = 0; meshIndex < skinnedMeshes.Length; meshIndex++)
                {
                    SkinnedMeshRenderer skinnedMesh = skinnedMeshes[meshIndex];
                    if (skinnedMesh == null || skinnedMesh.sharedMesh == null)
                    {
                        continue;
                    }

                    Vector3[] vertices = skinnedMesh.sharedMesh.vertices;
                    for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
                    {
                        Vector3 point = relativeTo.InverseTransformPoint(skinnedMesh.transform.TransformPoint(vertices[vertexIndex]));
                        AddPoint(cells, point);
                        count++;
                    }
                }

                return new BodyPointCloud(cells, count);
            }

            public bool TryFindNearest(Vector3 point, float radius, out Vector3 nearest)
            {
                nearest = Vector3.zero;
                if (Count == 0)
                {
                    return false;
                }

                int cellRadius = Mathf.Max(1, Mathf.CeilToInt(radius / CellSize));
                Vector3Int center = ToCell(point);
                float bestSqrDistance = radius * radius;
                bool found = false;

                for (int x = -cellRadius; x <= cellRadius; x++)
                {
                    for (int y = -cellRadius; y <= cellRadius; y++)
                    {
                        for (int z = -cellRadius; z <= cellRadius; z++)
                        {
                            Vector3Int cell = new Vector3Int(center.x + x, center.y + y, center.z + z);
                            if (!cells.TryGetValue(cell, out List<Vector3> points))
                            {
                                continue;
                            }

                            for (int pointIndex = 0; pointIndex < points.Count; pointIndex++)
                            {
                                float sqrDistance = (points[pointIndex] - point).sqrMagnitude;
                                if (sqrDistance > bestSqrDistance)
                                {
                                    continue;
                                }

                                bestSqrDistance = sqrDistance;
                                nearest = points[pointIndex];
                                found = true;
                            }
                        }
                    }
                }

                return found;
            }

            private static void AddPoint(Dictionary<Vector3Int, List<Vector3>> cells, Vector3 point)
            {
                Vector3Int cell = ToCell(point);
                if (!cells.TryGetValue(cell, out List<Vector3> points))
                {
                    points = new List<Vector3>();
                    cells.Add(cell, points);
                }

                points.Add(point);
            }

            private static Vector3Int ToCell(Vector3 point)
            {
                return new Vector3Int(
                    Mathf.FloorToInt(point.x / CellSize),
                    Mathf.FloorToInt(point.y / CellSize),
                    Mathf.FloorToInt(point.z / CellSize));
            }
        }
    }
}
