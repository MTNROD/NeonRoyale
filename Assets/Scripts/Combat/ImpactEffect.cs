using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class ImpactEffect : MonoBehaviour
    {
        [SerializeField] private float lifetime = 0.28f;
        [SerializeField] private float startScale = 0.2f;
        [SerializeField] private float endScale = 1.7f;

        private float startTime;

        private void Awake()
        {
            startTime = Time.time;
            transform.localScale = Vector3.one * startScale;
            Destroy(gameObject, lifetime);
        }

        private void Update()
        {
            float t = Mathf.Clamp01((Time.time - startTime) / lifetime);
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
        }
    }
}

