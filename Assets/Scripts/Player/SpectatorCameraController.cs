using NeonRoyale.Combat;
using NeonRoyale.Game;
using UnityEngine;

namespace NeonRoyale.Player
{
    public sealed class SpectatorCameraController : MonoBehaviour
    {
        [SerializeField] private ThirdPersonCameraRig cameraRig;
        [SerializeField] private BattleRoyaleGameMode gameMode;

        private SimpleHealth currentTarget;
        private bool isSpectating;

        public SimpleHealth CurrentTarget => currentTarget;
        public bool IsSpectating => isSpectating;

        private void LateUpdate()
        {
            if (!isSpectating)
            {
                return;
            }

            if (currentTarget == null || !currentTarget.IsAlive)
            {
                currentTarget = ResolveNextTarget(currentTarget);
                ApplyTarget();
            }
        }

        public void BeginSpectating(SimpleHealth preferredTarget, BattleRoyaleGameMode mode)
        {
            gameMode = mode;
            isSpectating = true;
            currentTarget = ResolveNextTarget(preferredTarget);
            ApplyTarget();
            GameplayCursorLock.LockCursor();
        }

        private SimpleHealth ResolveNextTarget(SimpleHealth preferredTarget)
        {
            if (preferredTarget != null && preferredTarget.IsAlive)
            {
                return preferredTarget;
            }

            if (preferredTarget != null && preferredTarget.LastDamageDealer != null && preferredTarget.LastDamageDealer.IsAlive)
            {
                return preferredTarget.LastDamageDealer;
            }

            return gameMode != null ? gameMode.GetFirstAlivePlayer() : null;
        }

        private void ApplyTarget()
        {
            if (cameraRig == null)
            {
                cameraRig = FindAnyObjectByType<ThirdPersonCameraRig>();
            }

            if (cameraRig != null && currentTarget != null)
            {
                cameraRig.SetTarget(currentTarget.transform);
            }
        }
    }
}
