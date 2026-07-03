using UnityEngine;

namespace NeonRoyale.Player
{
    public sealed class GameplayCursorLock : MonoBehaviour
    {
        public static bool IsGameplayInputBlocked => Cursor.visible || Cursor.lockState != CursorLockMode.Locked;

        private void Start()
        {
            LockCursor();
        }

        public static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
