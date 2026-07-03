using UnityEditor;

namespace NeonRoyale.EditorTools
{
    public sealed class BlasterInventoryIconImporter : AssetPostprocessor
    {
        private const string IconFolder = "Assets/Resources/Items/Icons/Blaster/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(IconFolder) || !assetPath.Contains("NR_Icon_Blaster_"))
            {
                return;
            }

            TextureImporter importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        [MenuItem("Neon Royale/Items/Reimport Blaster Inventory Icons")]
        public static void ReimportBlasterInventoryIcons()
        {
            string[] icons =
            {
                IconFolder + "NR_Icon_Blaster_Common.jpg",
                IconFolder + "NR_Icon_Blaster_Rare.jpg",
                IconFolder + "NR_Icon_Blaster_Epic.jpg",
                IconFolder + "NR_Icon_Blaster_Legendary.jpg"
            };

            foreach (string icon in icons)
            {
                AssetDatabase.ImportAsset(icon, ImportAssetOptions.ForceUpdate);
            }
        }
    }
}
