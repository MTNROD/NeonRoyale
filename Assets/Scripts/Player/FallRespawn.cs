using NeonRoyale.Combat;
using UnityEngine;

namespace NeonRoyale.Player
{
    public sealed class FallRespawn : MonoBehaviour
    {
        [SerializeField] private Transform respawnPoint;
        [SerializeField] private float fallLimit = -12f;
        [SerializeField] private float damageOnFall = 0f;

        private CharacterController controller;
        private SimpleHealth health;
        private Vector3 fallbackRespawnPosition;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            health = GetComponent<SimpleHealth>();
            fallbackRespawnPosition = transform.position;
        }

        private void Update()
        {
            if (transform.position.y > fallLimit)
            {
                return;
            }

            Vector3 target = ResolveGroundedPosition(respawnPoint != null ? respawnPoint.position : fallbackRespawnPosition);
            if (controller != null)
            {
                controller.enabled = false;
            }

            transform.position = target;

            if (controller != null)
            {
                controller.enabled = true;
            }

            if (health != null && damageOnFall > 0f)
            {
                health.TakeDamage(damageOnFall);
            }
        }

        public void SetRespawnPoint(Transform point)
        {
            respawnPoint = point;
            if (point != null)
            {
                fallbackRespawnPosition = point.position;
            }
        }

        private static Vector3 ResolveGroundedPosition(Vector3 requestedPosition)
        {
            Vector3 rayOrigin = requestedPosition + Vector3.up * 80f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.point + Vector3.up * 0.02f;
            }

            return new Vector3(requestedPosition.x, 0.02f, requestedPosition.z);
        }
    }
}
