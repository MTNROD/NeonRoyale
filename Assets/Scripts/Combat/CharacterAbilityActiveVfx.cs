using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class CharacterAbilityActiveVfx : MonoBehaviour
    {
        private const int RingSegments = 72;

        private CharacterAbilityRole role;
        private Color color = Color.cyan;
        private GameObject root;
        private LineRenderer baseRing;
        private LineRenderer upperRing;
        private LineRenderer accentRing;
        private ParticleSystem particles;
        private ParticleSystemRenderer particleRenderer;
        private GameObject shieldPanel;
        private Renderer shieldRenderer;
        private Light glowLight;
        private bool configured;

        public void Configure(CharacterAbilityRole abilityRole, Color abilityColor)
        {
            role = abilityRole;
            color = abilityColor;
            color.a = 1f;
            configured = true;
            EnsureVisuals();
        }

        public void SetActiveVisual(bool active, float activeNormalized, bool force)
        {
            if (!configured)
            {
                Configure(role, color);
            }

            EnsureVisuals();
            if (root.activeSelf != active)
            {
                root.SetActive(active);
            }

            bool shieldActive = active && role == CharacterAbilityRole.Defender;
            if (shieldPanel != null && shieldPanel.activeSelf != shieldActive)
            {
                shieldPanel.SetActive(shieldActive);
            }

            if (glowLight != null)
            {
                glowLight.enabled = active;
            }

            if (!active)
            {
                if (particles != null && particles.isPlaying)
                {
                    particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }

                return;
            }

            AbilityVfxSettings settings = AbilityVfxSettings.From(role);
            float pulse = 0.78f + Mathf.Sin(Time.time * settings.PulseSpeed) * 0.18f;
            float fade = Mathf.Clamp01(activeNormalized);
            float radius = settings.Radius * Mathf.Lerp(0.94f, 1.08f, pulse);
            root.transform.Rotate(Vector3.up, settings.RotationSpeed * Time.deltaTime, Space.Self);

            ApplyRing(baseRing, radius, 0.08f, settings.BaseAlpha * fade, settings.BaseWidth, 0f);
            ApplyRing(upperRing, radius * settings.UpperRadiusScale, settings.UpperHeight, settings.UpperAlpha * fade, settings.UpperWidth, Time.time * 0.85f);
            ApplyRing(accentRing, radius * settings.AccentRadiusScale, settings.AccentHeight, settings.AccentAlpha * fade, settings.AccentWidth, -Time.time * 0.65f);

            ApplyParticles(settings, fade);
            ApplyShield(settings, fade, pulse);

            if (glowLight != null)
            {
                glowLight.color = color;
                glowLight.range = settings.LightRange;
                glowLight.intensity = settings.LightIntensity * Mathf.Lerp(0.68f, 1.18f, pulse) * fade;
            }
        }

        private void EnsureVisuals()
        {
            if (root != null)
            {
                return;
            }

            root = new GameObject("Character Active Ability VFX");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = Vector3.zero;

            baseRing = CreateRing("Base Ability Ring", 0.06f);
            upperRing = CreateRing("Upper Ability Ring", 1.12f);
            accentRing = CreateRing("Accent Ability Ring", 0.48f);

            GameObject particleObject = new GameObject("Ability Energy Particles");
            particleObject.transform.SetParent(root.transform, false);
            particleObject.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            particles = particleObject.AddComponent<ParticleSystem>();
            particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.material = CharacterAbilityVisualPalette.CreateAdditiveMaterial(color, 2.6f);

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.72f;

            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.28f;
            noise.frequency = 0.75f;
            noise.scrollSpeed = 0.6f;

            CreateShieldPanel();

            GameObject lightObject = new GameObject("Ability Glow Light");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            glowLight = lightObject.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.shadows = LightShadows.None;
            glowLight.enabled = false;

            root.SetActive(false);
        }

        private LineRenderer CreateRing(string ringName, float y)
        {
            GameObject ringObject = new GameObject(ringName);
            ringObject.transform.SetParent(root.transform, false);
            ringObject.transform.localPosition = Vector3.zero;
            LineRenderer line = ringObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = RingSegments;
            line.numCapVertices = 4;
            line.numCornerVertices = 4;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.material = CharacterAbilityVisualPalette.CreateLineMaterial(color);
            ApplyRing(line, 1f, y, 0f, 0.03f, 0f);
            return line;
        }

        private void ApplyRing(LineRenderer line, float radius, float y, float alpha, float width, float phase)
        {
            if (line == null)
            {
                return;
            }

            Color resolved = color;
            resolved.a = Mathf.Clamp01(alpha);
            line.startColor = resolved;
            line.endColor = Color.Lerp(resolved, Color.white, 0.22f);
            line.widthMultiplier = width;

            for (int i = 0; i < RingSegments; i++)
            {
                float t = i / (float)RingSegments;
                float angle = t * Mathf.PI * 2f;
                float notch = Mathf.Sin(angle * 6f + phase) * 0.025f;
                float r = radius * (1f + notch);
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, y, Mathf.Sin(angle) * r));
            }
        }

        private void ApplyParticles(AbilityVfxSettings settings, float fade)
        {
            if (particles == null)
            {
                return;
            }

            if (!particles.isPlaying)
            {
                particles.Play();
            }

            ParticleSystem.MainModule main = particles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(
                CharacterAbilityVisualPalette.WithAlpha(color, settings.ParticleAlpha * fade),
                CharacterAbilityVisualPalette.WithAlpha(Color.white, settings.ParticleAlpha * 0.72f * fade));
            main.startLifetime = new ParticleSystem.MinMaxCurve(settings.ParticleLifetime * 0.72f, settings.ParticleLifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(settings.ParticleSpeed * 0.35f, settings.ParticleSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(settings.ParticleSize * 0.55f, settings.ParticleSize);

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = settings.ParticleRate * fade;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.radius = settings.ParticleRadius;

            if (particleRenderer != null)
            {
                particleRenderer.material.color = CharacterAbilityVisualPalette.WithAlpha(color, Mathf.Clamp01(settings.ParticleAlpha * fade));
                particleRenderer.material.SetColor("_EmissionColor", color * settings.ParticleEmission);
            }
        }

        private void CreateShieldPanel()
        {
            shieldPanel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shieldPanel.name = "Tactical Shell Shield Panel";
            shieldPanel.transform.SetParent(root.transform, false);
            shieldPanel.transform.localPosition = new Vector3(0f, 1.15f, 1.04f);
            shieldPanel.transform.localRotation = Quaternion.identity;
            shieldPanel.transform.localScale = new Vector3(1.7f, 1.22f, 1f);

            Collider collider = shieldPanel.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            shieldRenderer = shieldPanel.GetComponent<Renderer>();
            if (shieldRenderer != null)
            {
                shieldRenderer.material = CharacterAbilityVisualPalette.CreateTransparentMaterial(color, 3.6f);
            }

            shieldPanel.SetActive(false);
        }

        private void ApplyShield(AbilityVfxSettings settings, float fade, float pulse)
        {
            if (shieldRenderer == null || role != CharacterAbilityRole.Defender)
            {
                return;
            }

            Color shieldColor = Color.Lerp(color, Color.white, 0.18f);
            shieldColor.a = settings.ShieldAlpha * fade * Mathf.Lerp(0.82f, 1.08f, pulse);
            shieldRenderer.material.color = shieldColor;
            shieldRenderer.material.SetColor("_EmissionColor", color * settings.ParticleEmission * Mathf.Lerp(0.8f, 1.25f, pulse));
            shieldPanel.transform.localScale = new Vector3(
                Mathf.Lerp(1.58f, 1.78f, pulse),
                Mathf.Lerp(1.12f, 1.32f, pulse),
                1f);
        }

        private readonly struct AbilityVfxSettings
        {
            public AbilityVfxSettings(
                float radius,
                float upperHeight,
                float rotationSpeed,
                float pulseSpeed,
                float baseAlpha,
                float upperAlpha,
                float accentAlpha,
                float baseWidth,
                float upperWidth,
                float accentWidth,
                float particleRate,
                float particleSize,
                float particleSpeed,
                float particleLifetime,
                float particleRadius,
                float particleAlpha,
                float particleEmission,
                float lightRange,
                float lightIntensity,
                float shieldAlpha)
            {
                Radius = radius;
                UpperHeight = upperHeight;
                RotationSpeed = rotationSpeed;
                PulseSpeed = pulseSpeed;
                BaseAlpha = baseAlpha;
                UpperAlpha = upperAlpha;
                AccentAlpha = accentAlpha;
                BaseWidth = baseWidth;
                UpperWidth = upperWidth;
                AccentWidth = accentWidth;
                ParticleRate = particleRate;
                ParticleSize = particleSize;
                ParticleSpeed = particleSpeed;
                ParticleLifetime = particleLifetime;
                ParticleRadius = particleRadius;
                ParticleAlpha = particleAlpha;
                ParticleEmission = particleEmission;
                LightRange = lightRange;
                LightIntensity = lightIntensity;
                ShieldAlpha = shieldAlpha;
            }

            public float Radius { get; }
            public float UpperHeight { get; }
            public float RotationSpeed { get; }
            public float PulseSpeed { get; }
            public float BaseAlpha { get; }
            public float UpperAlpha { get; }
            public float AccentAlpha { get; }
            public float BaseWidth { get; }
            public float UpperWidth { get; }
            public float AccentWidth { get; }
            public float ParticleRate { get; }
            public float ParticleSize { get; }
            public float ParticleSpeed { get; }
            public float ParticleLifetime { get; }
            public float ParticleRadius { get; }
            public float ParticleAlpha { get; }
            public float ParticleEmission { get; }
            public float LightRange { get; }
            public float LightIntensity { get; }
            public float ShieldAlpha { get; }
            public float UpperRadiusScale => 0.82f;
            public float AccentRadiusScale => 1.14f;
            public float AccentHeight => 0.36f;

            public static AbilityVfxSettings From(CharacterAbilityRole role)
            {
                switch (role)
                {
                    case CharacterAbilityRole.Infiltrator:
                        return new AbilityVfxSettings(1.5f, 1.18f, -210f, 14f, 0.44f, 0.34f, 0.48f, 0.032f, 0.018f, 0.026f, 26f, 0.035f, 0.56f, 0.62f, 0.92f, 0.72f, 4.2f, 3.5f, 1.45f, 0.24f);
                    case CharacterAbilityRole.Tank:
                        return new AbilityVfxSettings(1.82f, 0.92f, 96f, 8f, 0.58f, 0.24f, 0.42f, 0.05f, 0.028f, 0.036f, 18f, 0.05f, 0.34f, 0.78f, 1.05f, 0.68f, 3.6f, 4.2f, 1.65f, 0.25f);
                    case CharacterAbilityRole.Speedster:
                        return new AbilityVfxSettings(1.42f, 1.05f, 320f, 17f, 0.42f, 0.32f, 0.54f, 0.026f, 0.016f, 0.022f, 32f, 0.03f, 0.92f, 0.42f, 0.78f, 0.7f, 4.5f, 3.3f, 1.35f, 0.2f);
                    case CharacterAbilityRole.Attacker:
                        return new AbilityVfxSettings(1.58f, 1.0f, 190f, 12f, 0.5f, 0.3f, 0.62f, 0.04f, 0.022f, 0.034f, 34f, 0.045f, 0.72f, 0.5f, 0.86f, 0.78f, 5f, 3.8f, 1.6f, 0.26f);
                    case CharacterAbilityRole.Defender:
                        return new AbilityVfxSettings(1.66f, 1.1f, 74f, 7f, 0.48f, 0.32f, 0.4f, 0.04f, 0.024f, 0.028f, 18f, 0.038f, 0.28f, 0.72f, 0.96f, 0.66f, 4.4f, 3.8f, 1.5f, 0.42f);
                    default:
                        return new AbilityVfxSettings(1.54f, 1.22f, 128f, 6f, 0.42f, 0.3f, 0.38f, 0.035f, 0.02f, 0.024f, 20f, 0.032f, 0.42f, 0.7f, 0.88f, 0.62f, 3.8f, 3.6f, 1.35f, 0.23f);
                }
            }
        }
    }
}
