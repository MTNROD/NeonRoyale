using UnityEditor;

namespace NeonRoyale.EditorTools
{
    public sealed class MedkitInventoryIconImporter : AssetPostprocessor
    {
        private const string IconFolder = "Assets/Resources/Items/Icons/Medkit/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(IconFolder) || !assetPath.Contains("NR_Icon_Medkit_"))
            {
                return;
            }

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = false;
            importer.filterMode = UnityEngine.FilterMode.Bilinear;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        [MenuItem("Neon Royale/Items/Reimport Medkit Inventory Icons")]
        public static void ReimportMedkitInventoryIcons()
        {
            string[] paths =
            {
                IconFolder + "NR_Icon_Medkit_Common.jpg",
                IconFolder + "NR_Icon_Medkit_Rare.jpg",
                IconFolder + "NR_Icon_Medkit_Epic.jpg",
                IconFolder + "NR_Icon_Medkit_Legendary.jpg"
            };

            foreach (string path in paths)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
