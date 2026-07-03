using UnityEditor;

namespace NeonRoyale.EditorTools
{
    public sealed class AmmoInventoryIconImporter : AssetPostprocessor
    {
        private const string IconPath = "Assets/Resources/Items/Icons/Ammo/NR_Icon_Blaster_Ammo.png";

        private void OnPreprocessTexture()
        {
            if (assetPath != IconPath)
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

        [MenuItem("Neon Royale/Items/Reimport Blaster Ammo Icon")]
        public static void ReimportBlasterAmmoIcon()
        {
            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
        }
    }
}
