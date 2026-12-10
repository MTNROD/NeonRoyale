using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class BlasterRarityVisual : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private const float RaritySurfaceAlpha = 0.14f;
        private const float RarityAccentAlpha = 0.18f;
        private const float RarityEmissionScale = 0.44f;
        private const float RarityAccentEmissionScale = 0.58f;
        private const float AuraLightIntensityScale = 0.22f;

        [SerializeField] private LootRarity rarity = LootRarity.Common;
        [SerializeField] private Color rarityColor = Color.cyan;
        [SerializeField] private float emissionIntensity = 2.3f;
        [SerializeField] private float pulseAmplitude = 0.08f;
        [SerializeField] private float pulseSpeed = 1.45f;
        [SerializeField] private float particleRate;
        [SerializeField] private Renderer[] glowRenderers = new Renderer[0];
        [SerializeField] private Renderer[] accentRenderers = new Renderer[0];
        [SerializeField] private Transform[] rotatingLayers = new Transform[0];
        [SerializeField] private Transform[] pulsingAccents = new Transform[0];
        [SerializeField] private Light auraLight;
        [SerializeField] private ParticleSystem sparkleParticles;

        private MaterialPropertyBlock propertyBlock;
        private Vector3[] accentBasePositions;
        private Vector3[] accentBaseScales;
        private float pulseSeed;

        public LootRarity Rarity => rarity;

        public void Configure(
            LootRarity visualRarity,
            Color visualColor,
            float visualIntensity,
            float visualPulseAmplitude,
            float visualPulseSpeed,
            float visualParticleRate,
            Renderer[] renderers,
            Light light,
            ParticleSystem particles)
        {
            Configure(
                visualRarity,
                visualColor,
                visualIntensity,
                visualPulseAmplitude,
                visualPulseSpeed,
                visualParticleRate,
                renderers,
                light,
                particles,
                null,
                null,
                null);
        }

        public void Configure(
            LootRarity visualRarity,
            Color visualColor,
            float visualIntensity,
            float visualPulseAmplitude,
            float visualPulseSpeed,
            float visualParticleRate,
            Renderer[] renderers,
            Light light,
            ParticleSystem particles,
            Transform[] rotatingTransforms,
            Transform[] accentTransforms,
            Renderer[] accents)
        {
            rarity = visualRarity;
            rarityColor = visualColor;
            emissionIntensity = visualIntensity;
            pulseAmplitude = visualPulseAmplitude;
            pulseSpeed = visualPulseSpeed;
            particleRate = visualParticleRate;
            glowRenderers = renderers ?? new Renderer[0];
            accentRenderers = accents ?? new Renderer[0];
            rotatingLayers = rotatingTransforms ?? new Transform[0];
            pulsingAccents = accentTransforms ?? new Transform[0];
            auraLight = light;
            sparkleParticles = particles;
            accentBasePositions = null;
            accentBaseScales = null;
            ApplyParticleSettings();
            ApplyVisualState(1f);
        }

        public void SetRarity(LootRarity visualRarity)
        {
            rarity = visualRarity;
            rarityColor = LootRarityStyle.GetColor(visualRarity);
            emissionIntensity = visualRarity == LootRarity.Legendary ? 3.1f : visualRarity == LootRarity.Epic ? 2.65f : visualRarity == LootRarity.Rare ? 2.25f : 1.85f;
            pulseAmplitude = visualRarity == LootRarity.Legendary ? 0.18f : visualRarity == LootRarity.Epic ? 0.13f : visualRarity == LootRarity.Rare ? 0.09f : 0.06f;
            pulseSpeed = visualRarity == LootRarity.Legendary ? 2.15f : visualRarity == LootRarity.Epic ? 1.85f : visualRarity == LootRarity.Rare ? 1.55f : 1.35f;
            particleRate = visualRarity == LootRarity.Legendary ? 14f : visualRarity == LootRarity.Epic ? 8f : visualRarity == LootRarity.Rare ? 3.5f : 0f;
            ApplyParticleSettings();
            ApplyVisualState(1f);
        }

        private void Awake()
        {
            pulseSeed = Random.value * 17f;
            ApplyParticleSettings();
            ApplyVisualState(1f);
        }

        private void OnEnable()
        {
            ApplyParticleSettings();
            ApplyVisualState(1f);
        }

        private void Update()
        {
            float pulse = 1f + Mathf.Sin((Time.time + pulseSeed) * pulseSpeed) * pulseAmplitude;
            ApplyVisualState(pulse);
            AnimateRarityLayers(pulse);
        }

        private void ApplyVisualState(float pulse)
        {
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            Color surfaceColor = rarityColor;
            surfaceColor.a = RaritySurfaceAlpha * GetRarityPresence();
            Color emissionColor = rarityColor * Mathf.Max(0.1f, emissionIntensity * RarityEmissionScale * pulse);
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                Renderer targetRenderer = glowRenderers[i];
                if (targetRenderer == null)
                {
                    continue;
                }

                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(ColorId, surfaceColor);
                propertyBlock.SetColor(BaseColorId, surfaceColor);
                propertyBlock.SetColor(EmissionColorId, emissionColor);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }

            Color accentSurfaceColor = Color.Lerp(rarityColor, Color.white, GetAccentWhiteMix());
            accentSurfaceColor.a = Mathf.Clamp01(RarityAccentAlpha * GetRarityPresence() * pulse);
            Color accentEmissionColor = Color.Lerp(rarityColor, Color.white, 0.22f) * Mathf.Max(0.1f, emissionIntensity * RarityAccentEmissionScale * pulse);
            for (int i = 0; i < accentRenderers.Length; i++)
            {
                Renderer targetRenderer = accentRenderers[i];
                if (targetRenderer == null)
                {
                    continue;
                }

                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(ColorId, accentSurfaceColor);
                propertyBlock.SetColor(BaseColorId, accentSurfaceColor);
                propertyBlock.SetColor(EmissionColorId, accentEmissionColor);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }

            if (auraLight != null)
            {
                auraLight.color = rarityColor;
                auraLight.intensity = Mathf.Max(0.18f, emissionIntensity * AuraLightIntensityScale * pulse);
                auraLight.range = rarity == LootRarity.Legendary ? 3.5f : rarity == LootRarity.Epic ? 3.05f : rarity == LootRarity.Rare ? 2.65f : 2.3f;
            }
        }

        private void AnimateRarityLayers(float pulse)
        {
            float layerSpeed = GetLayerSpinSpeed();
            for (int i = 0; i < rotatingLayers.Length; i++)
            {
                Transform layer = rotatingLayers[i];
                if (layer == null)
                {
                    continue;
                }

                float direction = (i & 1) == 0 ? 1f : -1f;
                float weightedSpeed = layerSpeed * (1f + (i * 0.12f)) * direction;
                layer.Rotate(0f, weightedSpeed * Time.deltaTime, 0f, Space.Self);
            }

            EnsureAccentCaches();
            for (int i = 0; i < pulsingAccents.Length; i++)
            {
                Transform accent = pulsingAccents[i];
                if (accent == null)
                {
                    continue;
                }

                float phase = Time.time * (pulseSpeed * 1.55f) + pulseSeed + (i * 0.73f);
                float shimmer = 1f + Mathf.Sin(phase) * GetAccentScalePulse();
                float lift = Mathf.Sin(phase * 0.76f) * GetAccentLift();
                accent.localScale = accentBaseScales[i] * shimmer;
                accent.localPosition = accentBasePositions[i] + new Vector3(0f, lift * pulse, 0f);
            }
        }

        private void EnsureAccentCaches()
        {
            if (pulsingAccents == null)
            {
                pulsingAccents = new Transform[0];
            }

            if (accentBasePositions != null && accentBasePositions.Length == pulsingAccents.Length
                && accentBaseScales != null && accentBaseScales.Length == pulsingAccents.Length)
            {
                return;
            }

            accentBasePositions = new Vector3[pulsingAccents.Length];
            accentBaseScales = new Vector3[pulsingAccents.Length];
            for (int i = 0; i < pulsingAccents.Length; i++)
            {
                Transform accent = pulsingAccents[i];
                if (accent == null)
                {
                    accentBasePositions[i] = Vector3.zero;
                    accentBaseScales[i] = Vector3.one;
                    continue;
                }

                accentBasePositions[i] = accent.localPosition;
                accentBaseScales[i] = accent.localScale;
            }
        }

        private void ApplyParticleSettings()
        {
            if (sparkleParticles == null)
            {
                return;
            }

            float rarityPresence = GetRarityPresence();
            ParticleSystemRenderer particleRenderer = sparkleParticles.GetComponent<ParticleSystemRenderer>();
            if (particleRenderer != null)
            {
                particleRenderer.enabled = particleRate > 0.01f;
            }

            ParticleSystem.MainModule main = sparkleParticles.main;
            main.maxParticles = rarity == LootRarity.Legendary ? 160 : rarity == LootRarity.Epic ? 112 : rarity == LootRarity.Rare ? 76 : 38;
            main.startColor = new ParticleSystem.MinMaxGradient(rarityColor, Color.Lerp(rarityColor, Color.white, 0.72f));
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f + rarityPresence * 0.08f, 0.72f + rarityPresence * 0.28f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.18f + rarityPresence * 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.010f + rarityPresence * 0.002f, 0.026f + rarityPresence * 0.010f);

            ParticleSystem.EmissionModule emission = sparkleParticles.emission;
            emission.rateOverTime = particleRate;

            ParticleSystem.ShapeModule shape = sparkleParticles.shape;
            shape.radius = rarity == LootRarity.Legendary ? 0.88f : rarity == LootRarity.Epic ? 0.78f : rarity == LootRarity.Rare ? 0.68f : 0.56f;
            shape.radiusThickness = rarity == LootRarity.Legendary ? 0.34f : 0.24f;

            ParticleSystem.NoiseModule noise = sparkleParticles.noise;
            noise.enabled = particleRate > 0.01f;
            noise.strength = 0.018f + rarityPresence * 0.055f;
            noise.frequency = 0.54f + rarityPresence * 0.22f;
            noise.scrollSpeed = 0.08f + rarityPresence * 0.12f;

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = sparkleParticles.sizeOverLifetime;
            sizeOverLifetime.enabled = particleRate > 0.01f;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(
                    new Keyframe(0f, 0.32f),
                    new Keyframe(0.28f, 1f),
                    new Keyframe(1f, 0f)));

            if (particleRate <= 0.01f)
            {
                sparkleParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            else if (!sparkleParticles.isPlaying)
            {
                sparkleParticles.Play();
            }
        }

        private float GetRarityPresence()
        {
            switch (rarity)
            {
                case LootRarity.Legendary:
                    return 1.7f;
                case LootRarity.Epic:
                    return 1.32f;
                case LootRarity.Rare:
                    return 1.05f;
                default:
                    return 0.76f;
            }
        }

        private float GetLayerSpinSpeed()
        {
            switch (rarity)
            {
                case LootRarity.Legendary:
                    return 34f;
                case LootRarity.Epic:
                    return 25f;
                case LootRarity.Rare:
                    return 16f;
                default:
                    return 7f;
            }
        }

        private float GetAccentScalePulse()
        {
            switch (rarity)
            {
                case LootRarity.Legendary:
                    return 0.18f;
                case LootRarity.Epic:
                    return 0.13f;
                case LootRarity.Rare:
                    return 0.09f;
                default:
                    return 0.045f;
            }
        }

        private float GetAccentLift()
        {
            switch (rarity)
            {
                case LootRarity.Legendary:
                    return 0.028f;
                case LootRarity.Epic:
                    return 0.020f;
                case LootRarity.Rare:
                    return 0.014f;
                default:
                    return 0.006f;
            }
        }

        private float GetAccentWhiteMix()
        {
            switch (rarity)
            {
                case LootRarity.Legendary:
                    return 0.24f;
                case LootRarity.Epic:
                    return 0.16f;
                case LootRarity.Rare:
                    return 0.10f;
                default:
                    return 0.06f;
            }
        }
    }
}
