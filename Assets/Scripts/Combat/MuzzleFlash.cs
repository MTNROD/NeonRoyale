using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRoyale.Combat
{
    public sealed class MuzzleFlash : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private float lifetime = 0.08f;
        [SerializeField] private float spinSpeed = 540f;

        private LootRarity rarity = LootRarity.Common;
        private int damageMultiplier = 1;
        private MeshRenderer flashRenderer;
        private Light flashLight;
        private MaterialPropertyBlock propertyBlock;
        private Vector3 baseScale;
        private Vector3 resolvedScale;
        private float startTime;
        private float resolvedLifetime;
        private float resolvedLightIntensity;

        public void Configure(LootRarity visualRarity, int visualDamageMultiplier)
        {
            rarity = visualRarity;
            damageMultiplier = Mathf.Max(1, visualDamageMultiplier);
            ApplyVisuals();
        }

        private void Awake()
        {
            startTime = Time.time;
            resolvedLifetime = lifetime;
            baseScale = transform.localScale;
            CacheVisuals();
            ApplyVisuals();
        }

        private void Update()
        {
            transform.Rotate(Vector3.forward, spinSpeed * Time.deltaTime, Space.Self);
            float t = resolvedLifetime > 0.001f ? Mathf.Clamp01((Time.time - startTime) / resolvedLifetime) : 1f;
            float fade = 1f - t;
            float punch = 1f + Mathf.Sin(t * Mathf.PI) * 0.18f;
            transform.localScale = resolvedScale * Mathf.Lerp(1.08f, 0.24f, t) * punch;
            if (flashLight != null)
            {
                flashLight.intensity = resolvedLightIntensity * fade;
            }

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void CacheVisuals()
        {
            if (flashRenderer == null)
            {
                flashRenderer = GetComponentInChildren<MeshRenderer>();
            }

            if (flashLight == null)
            {
                flashLight = GetComponent<Light>();
            }
        }

        private void ApplyVisuals()
        {
            CacheVisuals();
            MuzzleFlashSettings settings = MuzzleFlashSettings.From(rarity, damageMultiplier, lifetime);
            Color color = LootRarityStyle.GetColor(rarity);
            Color hotColor = Color.Lerp(color, Color.white, settings.WhiteMix);
            resolvedLifetime = settings.Lifetime;
            resolvedScale = baseScale * settings.Scale;
            transform.localScale = resolvedScale;

            if (flashRenderer != null)
            {
                if (propertyBlock == null)
                {
                    propertyBlock = new MaterialPropertyBlock();
                }

                Color surface = hotColor;
                surface.a = 0.92f;
                flashRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(ColorId, surface);
                propertyBlock.SetColor(BaseColorId, surface);
                propertyBlock.SetColor(EmissionColorId, color * settings.Emission);
                flashRenderer.SetPropertyBlock(propertyBlock);
                flashRenderer.shadowCastingMode = ShadowCastingMode.Off;
                flashRenderer.receiveShadows = false;
            }

            if (flashLight != null)
            {
                flashLight.color = color;
                resolvedLightIntensity = settings.LightIntensity;
                flashLight.intensity = resolvedLightIntensity;
                flashLight.range = settings.LightRange;
                flashLight.shadows = LightShadows.None;
            }
        }

        private readonly struct MuzzleFlashSettings
        {
            public MuzzleFlashSettings(float scale, float lifetime, float lightIntensity, float lightRange, float emission, float whiteMix)
            {
                Scale = scale;
                Lifetime = lifetime;
                LightIntensity = lightIntensity;
                LightRange = lightRange;
                Emission = emission;
                WhiteMix = whiteMix;
            }

            public float Scale { get; }
            public float Lifetime { get; }
            public float LightIntensity { get; }
            public float LightRange { get; }
            public float Emission { get; }
            public float WhiteMix { get; }

            public static MuzzleFlashSettings From(LootRarity rarity, int damageMultiplier, float baseLifetime)
            {
                float charge = Mathf.Clamp01((Mathf.Max(1, damageMultiplier) - 1f) / 11f);
                float rarityWeight = rarity == LootRarity.Legendary ? 1f : rarity == LootRarity.Epic ? 0.72f : rarity == LootRarity.Rare ? 0.48f : 0.28f;
                return new MuzzleFlashSettings(
                    Mathf.Lerp(0.9f + rarityWeight * 0.16f, 1.72f, charge),
                    Mathf.Lerp(baseLifetime + rarityWeight * 0.018f, baseLifetime + 0.075f, charge),
                    Mathf.Lerp(2.2f + rarityWeight * 1.2f, 6.4f, charge),
                    Mathf.Lerp(3.4f + rarityWeight * 0.9f, 6.6f, charge),
                    Mathf.Lerp(2.8f + rarityWeight * 1.35f, 7.2f, charge),
                    Mathf.Lerp(0.2f, 0.55f, charge));
            }
        }
    }
}
