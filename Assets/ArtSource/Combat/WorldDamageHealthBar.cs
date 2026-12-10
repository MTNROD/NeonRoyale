using UnityEngine;
using NeonRoyale.Player;

namespace NeonRoyale.Combat
{
    public sealed class WorldDamageHealthBar : MonoBehaviour
    {
        [SerializeField] private Vector3 offset = new Vector3(0f, 3.15f, 0f);
        [SerializeField] private float visibleDuration = 1.4f;
        [SerializeField] private float width = 1.35f;
        [SerializeField] private float height = 0.11f;

        private SimpleHealth health;
        private GameObject barRoot;
        private Transform fill;
        private float hideTime;

        private void Awake()
        {
            health = GetComponent<SimpleHealth>();
            CreateBar();
            Hide();

            if (health != null)
            {
                health.Damaged += HandleDamaged;
                health.HealthChanged += HandleHealthChanged;
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= HandleDamaged;
                health.HealthChanged -= HandleHealthChanged;
            }
        }

        private void LateUpdate()
        {
            if (barRoot == null || !barRoot.activeSelf)
            {
                return;
            }

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                Vector3 lookDirection = barRoot.transform.position - mainCamera.transform.position;
                if (lookDirection.sqrMagnitude > 0.001f)
                {
                    barRoot.transform.rotation = Quaternion.LookRotation(lookDirection);
                }
            }

            if (Time.time >= hideTime)
            {
                Hide();
            }
        }

        private void HandleDamaged(SimpleHealth damagedHealth, float amount)
        {
            if (GetComponent<LocalPlayerMarker>() != null)
            {
                Hide();
                return;
            }

            Show();
            RefreshFill();
        }

        private void HandleHealthChanged(SimpleHealth changedHealth)
        {
            RefreshFill();
        }

        private void CreateBar()
        {
            barRoot = new GameObject("World Damage Health Bar");
            barRoot.transform.SetParent(transform, false);
            barRoot.transform.localPosition = offset;

            GameObject back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "Health Back";
            back.transform.SetParent(barRoot.transform, false);
            back.transform.localScale = new Vector3(width, height, 0.04f);
            RemoveCollider(back);
            ApplyMaterial(back, new Color(0.02f, 0.02f, 0.05f, 1f), Color.black);

            GameObject fillObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fillObject.name = "Health Fill";
            fillObject.transform.SetParent(barRoot.transform, false);
            fillObject.transform.localPosition = new Vector3(0f, 0f, -0.03f);
            fill = fillObject.transform;
            RemoveCollider(fillObject);
            ApplyMaterial(fillObject, new Color(0f, 0.9f, 1f, 1f), new Color(0f, 1.6f, 2f));
        }

        private void Show()
        {
            if (barRoot != null)
            {
                barRoot.SetActive(true);
                hideTime = Time.time + visibleDuration;
            }
        }

        private void Hide()
        {
            if (barRoot != null)
            {
                barRoot.SetActive(false);
            }
        }

        private void RefreshFill()
        {
            if (health == null || fill == null)
            {
                return;
            }

            float normalized = Mathf.Clamp01(health.NormalizedHealth);
            float fillWidth = width * normalized;
            fill.localScale = new Vector3(fillWidth, height * 0.72f, 0.05f);
            fill.localPosition = new Vector3((fillWidth - width) * 0.5f, 0f, -0.035f);
        }

        private static void RemoveCollider(GameObject target)
        {
            Collider collider = target.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }
        }

        private static void ApplyMaterial(GameObject target, Color baseColor, Color emissionColor)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            Material material = new Material(Shader.Find("Standard"));
            material.color = baseColor;
            if (emissionColor.maxColorComponent > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emissionColor);
            }

            renderer.sharedMaterial = material;
        }
    }
}
