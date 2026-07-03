using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class CombatantStatusEffects : MonoBehaviour
    {
        [SerializeField] private Color shieldColor = new Color(0f, 0.9f, 1f, 0.42f);
        [SerializeField] private Color speedColor = new Color(1f, 0.88f, 0.05f, 0.42f);
        [SerializeField] private Color invulnerabilityColor = new Color(1f, 0.69f, 0f, 0.55f);

        private float shieldEndTime;
        private float shieldDamageMultiplier = 1f;
        private float speedEndTime;
        private float speedMultiplier = 1f;
        private float invulnerabilityEndTime;
        private GameObject shieldVisual;
        private GameObject speedVisual;
        private GameObject invulnerabilityVisual;
        private Light invulnerabilityLight;

        public float IncomingDamageMultiplier => Time.time < invulnerabilityEndTime ? 0f : Time.time < shieldEndTime ? shieldDamageMultiplier : 1f;
        public float SpeedMultiplier => Time.time < speedEndTime ? speedMultiplier : 1f;
        public bool HasShield => Time.time < shieldEndTime;
        public bool HasSpeedBoost => Time.time < speedEndTime;
        public bool HasInvulnerability => Time.time < invulnerabilityEndTime;

        private void Update()
        {
            UpdateVisual(shieldVisual, Time.time < shieldEndTime, 65f);
            UpdateVisual(speedVisual, Time.time < speedEndTime, -110f);
            UpdateVisual(invulnerabilityVisual, Time.time < invulnerabilityEndTime, 155f);
            if (invulnerabilityLight != null)
            {
                invulnerabilityLight.enabled = Time.time < invulnerabilityEndTime;
                if (invulnerabilityLight.enabled)
                {
                    invulnerabilityLight.intensity = 1.5f + Mathf.Sin(Time.time * 10f) * 0.45f;
                }
            }
        }

        public void ApplyShield(float damageMultiplier, float duration)
        {
            shieldDamageMultiplier = Mathf.Clamp(damageMultiplier, 0.1f, 1f);
            shieldEndTime = Mathf.Max(shieldEndTime, Time.time + duration);
            if (shieldVisual == null)
            {
                shieldVisual = CreateStatusRing("Shield Status Ring", shieldColor, 1.25f, 0.035f);
            }
        }

        public void ApplySpeedBoost(float multiplier, float duration)
        {
            speedMultiplier = Mathf.Max(1f, multiplier);
            speedEndTime = Mathf.Max(speedEndTime, Time.time + duration);
            if (speedVisual == null)
            {
                speedVisual = CreateStatusRing("Speed Status Ring", speedColor, 1.45f, 0.025f);
            }
        }

        public void ApplyInvulnerability(float duration, Color rarityColor)
        {
            invulnerabilityEndTime = Mathf.Max(invulnerabilityEndTime, Time.time + Mathf.Max(0f, duration));
            invulnerabilityColor = rarityColor;
            invulnerabilityColor.a = 0.58f;

            if (invulnerabilityVisual == null)
            {
                invulnerabilityVisual = CreateStatusRing("Legendary Medkit Invulnerability Ring", invulnerabilityColor, 1.68f, 0.045f);
                GameObject lightObject = new GameObject("Legendary Medkit Invulnerability Light");
                lightObject.transform.SetParent(transform, false);
                lightObject.transform.localPosition = new Vector3(0f, 1.12f, 0f);
                invulnerabilityLight = lightObject.AddComponent<Light>();
                invulnerabilityLight.type = LightType.Point;
                invulnerabilityLight.range = 3.4f;
                invulnerabilityLight.shadows = LightShadows.None;
            }

            ApplyVisualColor(invulnerabilityVisual, invulnerabilityColor, 3.1f);
            if (invulnerabilityLight != null)
            {
                invulnerabilityLight.color = rarityColor;
                invulnerabilityLight.enabled = true;
            }
        }

        private void UpdateVisual(GameObject visual, bool active, float rotationSpeed)
        {
            if (visual == null)
            {
                return;
            }

            if (visual.activeSelf != active)
            {
                visual.SetActive(active);
            }

            if (active)
            {
                visual.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.Self);
            }
        }

        private GameObject CreateStatusRing(string ringName, Color color, float radius, float thickness)
        {
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = ringName;
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 1.08f, 0f);
            ring.transform.localScale = new Vector3(radius, thickness, radius);

            Collider collider = ring.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer renderer = ring.GetComponent<Renderer>();
            if (renderer != null)
            {
                Material material = new Material(Shader.Find("Standard"));
                material.color = color;
                material.SetColor("_EmissionColor", new Color(color.r * 2.2f, color.g * 2.2f, color.b * 2.2f, 1f));
                material.EnableKeyword("_EMISSION");
                renderer.material = material;
            }

            ring.SetActive(false);
            return ring;
        }

        private static void ApplyVisualColor(GameObject visual, Color color, float emissionIntensity)
        {
            if (visual == null)
            {
                return;
            }

            Renderer renderer = visual.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            Material material = renderer.material;
            material.color = color;
            material.SetColor("_EmissionColor", new Color(color.r * emissionIntensity, color.g * emissionIntensity, color.b * emissionIntensity, 1f));
            material.EnableKeyword("_EMISSION");
        }
    }
}
