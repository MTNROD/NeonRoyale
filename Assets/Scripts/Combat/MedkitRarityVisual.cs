using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class MedkitRarityVisual : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private LootRarity rarity = LootRarity.Common;
        [SerializeField] private Color rarityColor = Color.cyan;
        [SerializeField] private float emissionIntensity = 1f;
        [SerializeField] private float pulseAmplitude = 0.1f;
        [SerializeField] private float pulseSpeed = 1.4f;
        [SerializeField] private float auraAlpha = 0.26f;
        [SerializeField] private float auraSpinSpeed = 24f;
        [SerializeField] private float particleRate = 0f;
        [SerializeField] private Renderer[] glowRenderers = new Renderer[0];
        [SerializeField] private Light auraLight;
        [SerializeField] private ParticleSystem sparkleParticles;
        [SerializeField] private Transform auraRing;

        private MaterialPropertyBlock propertyBlock;
        private float pulseSeed;

        public LootRarity Rarity => rarity;

        public void Configure(
            LootRarity visualRarity,
            Color visualColor,
            float visualIntensity,
            float visualPulseAmplitude,
            float visualPulseSpeed,
            float visualAuraAlpha,
            float visualParticleRate,
            Renderer[] renderers,
            Light light,
            ParticleSystem particles,
            Transform ring)
        {
            rarity = visualRarity;
            rarityColor = visualColor;
            emissionIntensity = visualIntensity;
            pulseAmplitude = visualPulseAmplitude;
            pulseSpeed = visualPulseSpeed;
            auraAlpha = visualAuraAlpha;
            particleRate = visualParticleRate;
            glowRenderers = renderers ?? new Renderer[0];
            auraLight = light;
            sparkleParticles = particles;
            auraRing = ring;
            ApplyParticleSettings();
            ApplyVisualState(1f);
        }

        private void Awake()
        {
            pulseSeed = UnityEngine.Random.value * 12.5f;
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

            if (auraRing != null)
            {
                auraRing.Rotate(Vector3.up, auraSpinSpeed * Time.deltaTime, Space.Self);
            }
        }

        private void ApplyVisualState(float pulse)
        {
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            Color displayColor = rarityColor;
            displayColor.a = auraAlpha;
            Color emissionColor = rarityColor * Mathf.Max(0.1f, emissionIntensity * pulse);

            for (int i = 0; i < glowRenderers.Length; i++)
            {
                Renderer targetRenderer = glowRenderers[i];
                if (targetRenderer == null)
                {
                    continue;
                }

                targetRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor(ColorId, displayColor);
                propertyBlock.SetColor(BaseColorId, displayColor);
                propertyBlock.SetColor(EmissionColorId, emissionColor);
                targetRenderer.SetPropertyBlock(propertyBlock);
            }

            if (auraLight != null)
            {
                auraLight.color = rarityColor;
                auraLight.intensity = Mathf.Max(0.15f, emissionIntensity * 0.55f * pulse);
                auraLight.range = Mathf.Lerp(1.45f, 3.35f, Mathf.InverseLerp(0.7f, 2.7f, emissionIntensity));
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
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.075f);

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
