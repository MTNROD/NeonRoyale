using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class BlasterRarityVisual : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private LootRarity rarity = LootRarity.Common;
        [SerializeField] private Color rarityColor = Color.cyan;
        [SerializeField] private float emissionIntensity = 2.3f;
        [SerializeField] private float pulseAmplitude = 0.08f;
        [SerializeField] private float pulseSpeed = 1.45f;
        [SerializeField] private float particleRate;
        [SerializeField] private Renderer[] glowRenderers = new Renderer[0];
        [SerializeField] private Light auraLight;
        [SerializeField] private ParticleSystem sparkleParticles;

        private MaterialPropertyBlock propertyBlock;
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
            rarity = visualRarity;
            rarityColor = visualColor;
            emissionIntensity = visualIntensity;
            pulseAmplitude = visualPulseAmplitude;
            pulseSpeed = visualPulseSpeed;
            particleRate = visualParticleRate;
            glowRenderers = renderers ?? new Renderer[0];
            auraLight = light;
            sparkleParticles = particles;
            ApplyParticleSettings();
            ApplyVisualState(1f);
        }

        public void SetRarity(LootRarity visualRarity)
        {
            rarity = visualRarity;
            rarityColor = LootRarityStyle.GetColor(visualRarity);
            emissionIntensity = visualRarity == LootRarity.Legendary ? 3.1f : visualRarity == LootRarity.Epic ? 2.65f : visualRarity == LootRarity.Rare ? 2.25f : 1.85f;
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
        }

        private void ApplyVisualState(float pulse)
        {
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            Color emissionColor = rarityColor * Mathf.Max(0.1f, emissionIntensity * pulse);
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                Renderer targetRenderer = glowRenderers[i];
                if (targetRenderer == null)
                {
                    continue;
                }

                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(ColorId, rarityColor);
                propertyBlock.SetColor(BaseColorId, rarityColor);
                propertyBlock.SetColor(EmissionColorId, emissionColor);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }

            if (auraLight != null)
            {
                auraLight.color = rarityColor;
                auraLight.intensity = Mathf.Max(0.25f, emissionIntensity * 0.65f * pulse);
                auraLight.range = rarity == LootRarity.Legendary ? 4.8f : rarity == LootRarity.Epic ? 4.1f : rarity == LootRarity.Rare ? 3.5f : 3f;
            }
        }

        private void ApplyParticleSettings()
        {
            if (sparkleParticles == null)
            {
                return;
            }

            ParticleSystem.MainModule main = sparkleParticles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(rarityColor, Color.white);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.26f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.05f);

            ParticleSystem.EmissionModule emission = sparkleParticles.emission;
            emission.rateOverTime = particleRate;

            if (particleRate <= 0.01f)
            {
                sparkleParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            else if (!sparkleParticles.isPlaying)
            {
                sparkleParticles.Play();
            }
        }
    }
}
