using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRoyale.Combat
{
    public sealed class ImpactEffect : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private float lifetime = 0.2f;
        [SerializeField] private float startScale = 0.075f;
        [SerializeField] private float endScale = 0.52f;
        [SerializeField] private int sparkCount = 8;
        [SerializeField] private float sparkDistance = 0.32f;
        [SerializeField] private float sparkWidth = 0.012f;
        [SerializeField] private float ringThickness = 0.026f;

        private LootRarity rarity = LootRarity.Common;
        private int damageMultiplier = 1;
        private bool confirmedHit;
        private Renderer effectRenderer;
        private Light impactLight;
        private Transform ringRoot;
        private readonly Transform[] sparks = new Transform[18];
        private readonly Renderer[] sparkRenderers = new Renderer[18];
        private readonly Vector3[] sparkDirections = new Vector3[18];
        private Renderer ringRenderer;
        private Renderer ringCrossRenderer;
        private Material runtimeMaterial;
        private MaterialPropertyBlock propertyBlock;
        private float startTime;
        private float resolvedLifetime;
        private float resolvedStartScale;
        private float resolvedEndScale;
        private float resolvedLightIntensity;
        private float resolvedSparkDistance;
        private float resolvedSparkWidth;
        private float resolvedRingThickness;
        private Color resolvedColor = Color.white;
        private Color resolvedHotColor = Color.white;

        public void Configure(LootRarity visualRarity, int visualDamageMultiplier)
        {
            Configure(visualRarity, visualDamageMultiplier, false);
        }

        public void Configure(LootRarity visualRarity, int visualDamageMultiplier, bool isConfirmedHit)
        {
            rarity = visualRarity;
            damageMultiplier = Mathf.Max(1, visualDamageMultiplier);
            confirmedHit = isConfirmedHit;
            ApplyVisuals();
        }

        private void Awake()
        {
            startTime = Time.time;
            resolvedLifetime = lifetime;
            resolvedStartScale = startScale;
            resolvedEndScale = endScale;
            CacheVisuals();
            EnsureRuntimeVisuals();
            ApplyVisuals();
        }

        private void Update()
        {
            float t = resolvedLifetime > 0.001f ? Mathf.Clamp01((Time.time - startTime) / resolvedLifetime) : 1f;
            float easeOut = 1f - ((1f - t) * (1f - t));
            transform.localScale = Vector3.one * Mathf.Lerp(resolvedStartScale, resolvedEndScale, easeOut);
            UpdateRuntimeVisuals(t);

            if (impactLight != null)
            {
                impactLight.intensity = Mathf.Lerp(resolvedLightIntensity, 0f, t);
            }

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (runtimeMaterial == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(runtimeMaterial);
            }
            else
            {
                DestroyImmediate(runtimeMaterial);
            }
        }

        private void CacheVisuals()
        {
            if (effectRenderer == null)
            {
                effectRenderer = GetComponentInChildren<Renderer>();
            }

            if (impactLight == null)
            {
                impactLight = GetComponent<Light>();
            }
        }

        private void ApplyVisuals()
        {
            CacheVisuals();
            EnsureRuntimeVisuals();
            ImpactSettings settings = ImpactSettings.From(
                rarity,
                damageMultiplier,
                confirmedHit,
                lifetime,
                startScale,
                endScale,
                sparkDistance,
                sparkWidth,
                ringThickness);
            Color color = LootRarityStyle.GetColor(rarity);
            Color hotColor = Color.Lerp(color, Color.white, settings.WhiteMix);
            resolvedColor = color;
            resolvedHotColor = hotColor;
            resolvedLifetime = settings.Lifetime;
            resolvedStartScale = settings.StartScale;
            resolvedEndScale = settings.EndScale;
            resolvedSparkDistance = settings.SparkDistance;
            resolvedSparkWidth = settings.SparkWidth;
            resolvedRingThickness = settings.RingThickness;
            transform.localScale = Vector3.one * resolvedStartScale;

            if (effectRenderer != null)
            {
                if (propertyBlock == null)
                {
                    propertyBlock = new MaterialPropertyBlock();
                }

                Color surface = hotColor;
                surface.a = settings.Alpha;
                effectRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(ColorId, surface);
                propertyBlock.SetColor(BaseColorId, surface);
                propertyBlock.SetColor(EmissionColorId, color * settings.Emission);
                effectRenderer.SetPropertyBlock(propertyBlock);
                effectRenderer.shadowCastingMode = ShadowCastingMode.Off;
                effectRenderer.receiveShadows = false;
            }

            ApplyRendererColor(ringRenderer, hotColor, color * settings.Emission, settings.Alpha * 0.76f);
            for (int i = 0; i < sparkRenderers.Length; i++)
            {
                ApplyRendererColor(sparkRenderers[i], Color.Lerp(color, Color.white, 0.28f), color * (settings.Emission + 1.4f), settings.Alpha);
            }

            if (impactLight != null)
            {
                resolvedLightIntensity = settings.LightIntensity;
                impactLight.color = color;
                impactLight.intensity = resolvedLightIntensity;
                impactLight.range = settings.LightRange;
                impactLight.shadows = LightShadows.None;
            }
        }

        private void EnsureRuntimeVisuals()
        {
            if (runtimeMaterial == null)
            {
                Shader shader = Shader.Find("Legacy Shaders/Particles/Additive");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }

                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                runtimeMaterial = new Material(shader)
                {
                    name = "NR_Runtime_Impact_Sparks",
                    hideFlags = HideFlags.HideAndDontSave,
                    renderQueue = 3150
                };
            }

            if (ringRoot == null)
            {
                GameObject root = new GameObject("Impact Energy Details");
                ringRoot = root.transform;
                ringRoot.SetParent(transform);
                ringRoot.localPosition = Vector3.zero;
                ringRoot.localRotation = Quaternion.identity;
                ringRoot.localScale = Vector3.one;
            }

            if (ringRenderer == null)
            {
                ringRenderer = CreateRuntimeQuad("Impact Energy Ring", ringRoot, Vector3.zero, Quaternion.identity, new Vector3(1f, 1f, 1f));
            }

            if (ringCrossRenderer == null)
            {
                ringCrossRenderer = CreateRuntimeQuad("Impact Energy Ring Cross", ringRoot, Vector3.zero, Quaternion.Euler(0f, 0f, 90f), new Vector3(1f, 1f, 1f));
            }

            int count = Mathf.Min(sparks.Length, Mathf.Max(4, sparkCount));
            for (int i = 0; i < count; i++)
            {
                if (sparks[i] != null)
                {
                    continue;
                }

                float angle = (Mathf.PI * 2f * i / count) + Hash01(i * 47 + (int)rarity * 19) * 0.32f;
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f).normalized;
                sparkDirections[i] = direction;
                MeshRenderer renderer = CreateRuntimeQuad(
                    "Impact Spark " + (i + 1).ToString("00"),
                    ringRoot,
                    direction * 0.12f,
                    Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg),
                    new Vector3(0.12f, sparkWidth, 1f));
                sparks[i] = renderer.transform;
                sparkRenderers[i] = renderer;
            }
        }

        private MeshRenderer CreateRuntimeQuad(string quadName, Transform parent, Vector3 localPosition, Quaternion localRotation, Vector3 localScale)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = quadName;
            quad.transform.SetParent(parent);
            quad.transform.localPosition = localPosition;
            quad.transform.localRotation = localRotation;
            quad.transform.localScale = localScale;
            Collider collider = quad.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = runtimeMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private void UpdateRuntimeVisuals(float normalized)
        {
            if (ringRoot == null)
            {
                return;
            }

            float fade = Mathf.Clamp01(1f - normalized);
            float ringScale = Mathf.Lerp(0.32f, 1.18f, 1f - Mathf.Pow(1f - normalized, 3f));
            if (ringRenderer != null)
            {
                ringRenderer.transform.localScale = new Vector3(ringScale, resolvedRingThickness, 1f);
                ringRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 160f);
                ApplyRendererColor(ringRenderer, resolvedHotColor, resolvedColor * 5f, fade * 0.72f);
            }

            if (ringCrossRenderer != null)
            {
                ringCrossRenderer.transform.localScale = new Vector3(ringScale * 0.82f, resolvedRingThickness * 0.8f, 1f);
                ringCrossRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * -130f + 90f);
                ApplyRendererColor(ringCrossRenderer, Color.Lerp(resolvedColor, Color.white, 0.18f), resolvedColor * 4.4f, fade * 0.5f);
            }

            int count = Mathf.Min(sparks.Length, Mathf.Max(4, sparkCount));
            for (int i = 0; i < count; i++)
            {
                Transform spark = sparks[i];
                if (spark == null)
                {
                    continue;
                }

                Vector3 direction = sparkDirections[i];
                if (direction.sqrMagnitude <= 0.001f)
                {
                    direction = Vector3.right;
                }

                float offset = Mathf.Lerp(0.12f, resolvedSparkDistance, Mathf.Sqrt(normalized));
                float length = Mathf.Lerp(0.2f, 0.04f, normalized);
                spark.localPosition = direction * offset;
                spark.localScale = new Vector3(length, resolvedSparkWidth * Mathf.Lerp(1.2f, 0.35f, normalized), 1f);
                ApplyRendererColor(sparkRenderers[i], Color.Lerp(resolvedColor, Color.white, 0.35f), resolvedColor * 5.8f, fade);
            }
        }

        private void ApplyRendererColor(Renderer renderer, Color color, Color emission, float alpha)
        {
            if (renderer == null)
            {
                return;
            }

            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            Color surface = color;
            surface.a = Mathf.Clamp01(alpha);
            renderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(ColorId, surface);
            propertyBlock.SetColor(BaseColorId, surface);
            propertyBlock.SetColor(EmissionColorId, emission);
            renderer.SetPropertyBlock(propertyBlock);
        }

        private readonly struct ImpactSettings
        {
            public ImpactSettings(float lifetime, float startScale, float endScale, float lightIntensity, float lightRange, float emission, float alpha, float whiteMix, float sparkDistance, float sparkWidth, float ringThickness)
            {
                Lifetime = lifetime;
                StartScale = startScale;
                EndScale = endScale;
                LightIntensity = lightIntensity;
                LightRange = lightRange;
                Emission = emission;
                Alpha = alpha;
                WhiteMix = whiteMix;
                SparkDistance = sparkDistance;
                SparkWidth = sparkWidth;
                RingThickness = ringThickness;
            }

            public float Lifetime { get; }
            public float StartScale { get; }
            public float EndScale { get; }
            public float LightIntensity { get; }
            public float LightRange { get; }
            public float Emission { get; }
            public float Alpha { get; }
            public float WhiteMix { get; }
            public float SparkDistance { get; }
            public float SparkWidth { get; }
            public float RingThickness { get; }

            public static ImpactSettings From(
                LootRarity rarity,
                int damageMultiplier,
                bool confirmedHit,
                float baseLifetime,
                float baseStartScale,
                float baseEndScale,
                float baseSparkDistance,
                float baseSparkWidth,
                float baseRingThickness)
            {
                float charge = Mathf.Clamp01((Mathf.Max(1, damageMultiplier) - 1f) / 11f);
                float rarityWeight = rarity == LootRarity.Legendary ? 1f : rarity == LootRarity.Epic ? 0.72f : rarity == LootRarity.Rare ? 0.48f : 0.28f;
                float hitBoost = confirmedHit ? 1.08f : 1f;
                float sparkBase = Mathf.Max(0.08f, baseSparkDistance);
                float widthBase = Mathf.Max(0.006f, baseSparkWidth);
                float ringBase = Mathf.Max(0.01f, baseRingThickness);
                return new ImpactSettings(
                    Mathf.Lerp(baseLifetime + rarityWeight * 0.012f, baseLifetime + 0.06f, charge) * hitBoost,
                    Mathf.Lerp(baseStartScale, baseStartScale * 1.22f, charge),
                    Mathf.Lerp(baseEndScale + rarityWeight * 0.08f, baseEndScale * 1.48f, charge) * hitBoost,
                    Mathf.Lerp(0.9f + rarityWeight * 0.65f, 3.2f, charge) * hitBoost,
                    Mathf.Lerp(2.1f + rarityWeight * 0.55f, 4.1f, charge) * hitBoost,
                    Mathf.Lerp(1.8f + rarityWeight * 0.75f, 4.2f, charge) * hitBoost,
                    Mathf.Lerp(0.74f, 0.9f, charge),
                    Mathf.Lerp(0.14f, 0.32f, charge),
                    Mathf.Lerp(sparkBase + rarityWeight * 0.055f, sparkBase * 1.35f, charge) * hitBoost,
                    Mathf.Lerp(widthBase + rarityWeight * 0.003f, widthBase * 1.55f, charge),
                    Mathf.Lerp(ringBase + rarityWeight * 0.004f, ringBase * 1.35f, charge));
            }
        }

        private static float Hash01(int value)
        {
            float x = Mathf.Sin(value * 12.9898f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }
    }
}
