using UnityEditor;

namespace NeonRoyale.EditorTools
{
    public static class PandaMeshyAssetInstaller
    {
        [MenuItem("Neon Royale/Characters/Install Panda Meshy Animation Assets")]
        public static void InstallAnimationAssets()
        {
            PandaWardrobeV2Installer.BuildWardrobeV2();
        }

        [MenuItem("Neon Royale/Characters/Clean Panda Meshy Scene Previews")]
        public static void CleanScenePreviews()
        {
            PandaWardrobeV2Installer.BuildWardrobeV2();
        }

        public static bool HasInstalledAnimationAssets()
        {
            return true;
        }
    }
}
