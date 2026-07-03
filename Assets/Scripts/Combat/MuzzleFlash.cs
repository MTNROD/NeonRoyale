using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class MuzzleFlash : MonoBehaviour
    {
        [SerializeField] private float lifetime = 0.08f;
        [SerializeField] private float spinSpeed = 540f;

        private void Awake()
        {
            Destroy(gameObject, lifetime);
        }

        private void Update()
        {
            transform.Rotate(Vector3.forward, spinSpeed * Time.deltaTime, Space.Self);
        }
    }
}

