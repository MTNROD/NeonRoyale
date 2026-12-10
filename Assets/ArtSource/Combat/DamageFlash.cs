using System.Collections;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class DamageFlash : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int TintColorId = Shader.PropertyToID("_TintColor");

        [SerializeField] private Color flashColor = Color.white;
        [SerializeField] private float flashDuration = 0.08f;

        private Renderer[] renderers;
        private Material[] flashMaterials;
        private int[] colorPropertyIds;
        private Color[] originalColors;
        private Coroutine flashRoutine;
        private SimpleHealth health;

        private void Awake()
        {
            RefreshRenderers();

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
                RestoreColors();
            }

            RefreshRenderers();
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
            for (int i = 0; i < flashMaterials.Length; i++)
            {
                Material material = flashMaterials[i];
                if (material != null && colorPropertyIds[i] >= 0)
                    material.SetColor(colorPropertyIds[i], color);
            }
        }

        private void RestoreColors()
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = flashMaterials[i];
                if (material != null && colorPropertyIds[i] >= 0)
                    material.SetColor(colorPropertyIds[i], originalColors[i]);
            }
        }

        private void RefreshRenderers()
        {
            renderers = GetComponentsInChildren<Renderer>();
            flashMaterials = new Material[renderers.Length];
            colorPropertyIds = new int[renderers.Length];
            originalColors = new Color[renderers.Length];

            for (int i = 0; i < renderers.Length; i++)
            {
                colorPropertyIds[i] = -1;
                if (renderers[i] == null)
                    continue;

                Material material = renderers[i].material;
                int colorPropertyId = ResolveColorProperty(material);
                flashMaterials[i] = material;
                colorPropertyIds[i] = colorPropertyId;
                if (colorPropertyId >= 0)
                    originalColors[i] = material.GetColor(colorPropertyId);
            }
        }

        private static int ResolveColorProperty(Material material)
        {
            if (material == null)
                return -1;
            if (material.HasProperty(BaseColorId))
                return BaseColorId;
            if (material.HasProperty(ColorId))
                return ColorId;
            return material.HasProperty(TintColorId) ? TintColorId : -1;
        }
    }
}
