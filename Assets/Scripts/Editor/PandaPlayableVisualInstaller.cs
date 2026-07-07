using UnityEditor;

namespace NeonRoyale.EditorTools
{
    public static class PandaPlayableVisualInstaller
    {
        [MenuItem("Neon Royale/Characters/Install Panda Playable Final Visual")]
        public static void InstallPlayablePreviewVisual()
        {
            PandaWardrobeV2Installer.BuildWardrobeV2();
        }
    }
}
