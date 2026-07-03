using System.Collections;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class DamageFlash : MonoBehaviour
    {
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField] private float flashDuration = 0.08f;

        private Renderer[] renderers;
        private Color[] originalColors;
        private Coroutine flashRoutine;
        private SimpleHealth health;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            originalColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                originalColors[i] = renderers[i].material.color;
            }

            health = GetComponent<SimpleHealth>();
            if (health != null)
            {
                health.Damaged += HandleDamaged;
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= HandleDamaged;
            }
        }

        private void HandleDamaged(SimpleHealth damagedHealth, float amount)
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }

            flashRoutine = StartCoroutine(Flash());
        }

        private IEnumerator Flash()
        {
            SetColor(flashColor);
            yield return new WaitForSeconds(flashDuration);
            RestoreColors();
        }

        private void SetColor(Color color)
        {
            foreach (Renderer targetRenderer in renderers)
            {
                targetRenderer.material.color = color;
            }
        }

        private void RestoreColors()
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].material.color = originalColors[i];
                }
            }
        }
    }
}

