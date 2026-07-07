using UnityEditor;

namespace NeonRoyale.EditorTools
{
    public static class PandaWardrobeModularInstaller
    {
        [MenuItem("Neon Royale/Characters/Build Panda Modular Wardrobe")]
        public static void BuildModularWardrobe()
        {
            PandaWardrobeV2Installer.BuildWardrobeV2();
        }
    }
}
