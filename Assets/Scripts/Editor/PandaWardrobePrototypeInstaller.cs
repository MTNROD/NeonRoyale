using UnityEditor;

namespace NeonRoyale.EditorTools
{
    public static class PandaWardrobePrototypeInstaller
    {
        [MenuItem("Neon Royale/Characters/Build Panda Wardrobe Prototype")]
        public static void BuildPrototype()
        {
            PandaWardrobeV2Installer.BuildWardrobeV2();
        }
    }
}
