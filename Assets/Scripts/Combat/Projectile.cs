using UnityEngine;
using NeonRoyale.Player;

namespace NeonRoyale.Combat
{
    [RequireComponent(typeof(Collider))]
    public sealed class Projectile : MonoBehaviour
    {
        [SerializeField] private float lifeTime = 3f;
        [SerializeField] private GameObject impactEffectPrefab;

        private Vector3 velocity;
        private float damage;
        private GameObject owner;

        public Vector3 Velocity => velocity;
        public GameObject Owner => owner;

        public void Launch(Vector3 direction, float speed, float damageAmount, GameObject projectileOwner)
        {
            velocity = direction.normalized * speed;
            damage = damageAmount;
            owner = projectileOwner;
            if (velocity.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(velocity.normalized);
            }

            Destroy(gameObject, lifeTime);
        }

        private void Update()
        {
            transform.position += velocity * Time.deltaTime;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (owner != null && (other.gameObject == owner || other.transform.IsChildOf(owner.transform)))
            {
                return;
            }

            SimpleHealth health = other.GetComponentInParent<SimpleHealth>();
            if (health != null)
            {
                health.TakeDamage(damage, owner);
                if (owner != null && owner.GetComponent<LocalPlayerMarker>() != null)
                {
                    CombatFeedbackEvents.RaiseHitConfirmed();
                }
            }

            if (impactEffectPrefab != null)
            {
                Instantiate(impactEffectPrefab, transform.position, Quaternion.identity);
            }

            Destroy(gameObject);
        }
    }
}
