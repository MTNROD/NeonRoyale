using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class CharacterAbilityTransientVisual : MonoBehaviour
    {
        private const int RingSegments = 84;

        private TransientMode mode;
        private LineRenderer line;
        private Renderer targetRenderer;
        private Light glow;
        private Color color;
        private Vector3 startPoint;
        private Vector3 endPoint;
        private float startTime;
        private float duration;
        private float startRadius;
        private float endRadius;
        private float width;
        private float spinSpeed;
        private Vector3 originalScale;
        private Material targetMaterial;

        public static void SpawnActivationBurst(Transform owner, CharacterAbilityRole role, Color color)
        {
            if (owner == null)
            {
                return;
            }

            Vector3 position = owner.position;
            switch (role)
            {
                case CharacterAbilityRole.Infiltrator:
                    SpawnGroundRing(position, color, 0.45f, 2.6f, 0.34f, 0.038f, 0.18f, -240f);
                    SpawnGroundRing(position, Color.Lerp(color, Color.white, 0.28f), 0.8f, 2.1f, 0.42f, 0.018f, 1.08f, 180f);
                    break;
                case CharacterAbilityRole.Tank:
                    SpawnGroundRing(position, color, 0.8f, 4.6f, 0.38f, 0.12f, 0f, 160f);
                    SpawnBurstParticles(position + Vector3.up * 0.35f, role, color, 34);
                    break;
                case CharacterAbilityRole.Speedster:
                    SpawnGroundRing(position, color, 0.45f, 2.2f, 0.28f, 0.04f, 0.12f, 360f);
                    break;
                case CharacterAbilityRole.Attacker:
                    SpawnGroundRing(position, color, 0.55f, 3.1f, 0.32f, 0.06f, 0.08f, 220f);
                    SpawnGroundRing(position, Color.Lerp(color, Color.white, 0.18f), 1f, 2.2f, 0.22f, 0.025f, 1.15f, -180f);
                    SpawnBurstParticles(position + Vector3.up * 1.15f, role, color, 24);
                    break;
                case CharacterAbilityRole.Defender:
                    SpawnGroundRing(position, color, 0.65f, 2.4f, 0.3f, 0.05f, 0.14f, 90f);
                    SpawnBurstParticles(position + owner.forward * 0.9f + Vector3.up * 1.05f, role, color, 18);
                    break;
                default:
                    SpawnGroundRing(position, color, 0.5f, 2.8f, 0.42f, 0.04f, 0.1f, 120f);
                    SpawnGroundRing(position, Color.Lerp(color, Color.white, 0.32f), 0.35f, 1.8f, 0.5f, 0.022f, 1.25f, -80f);
                    SpawnBurstParticles(position + Vector3.up * 1.05f, role, color, 20);
                    break;
            }
        }

        public static void SpawnGroundRing(Vector3 position, Color color, float startRadius, float endRadius, float duration, float width, float yOffset, float spinSpeed)
        {
            GameObject ringObject = new GameObject("Character Ability Transient Ring");
            ringObject.transform.position = position + Vector3.up * yOffset;
            CharacterAbilityTransientVisual visual = ringObject.AddComponent<CharacterAbilityTransientVisual>();
            visual.ConfigureRing(color, startRadius, endRadius, duration, width, spinSpeed);
        }

        public static void SpawnDashTrail(Vector3 start, Vector3 end, Color color)
        {
            if ((end - start).sqrMagnitude <= 0.18f)
            {
                return;
            }

            GameObject streakObject = new GameObject("Character Ability Dash Trail");
            CharacterAbilityTransientVisual visual = streakObject.AddComponent<CharacterAbilityTransientVisual>();
            visual.ConfigureStreak(color, start, end, 0.32f, 0.24f);
            SpawnBurstParticles(end, CharacterAbilityRole.Speedster, color, 18);
        }

        public static void EnhanceHoloDecoy(GameObject decoy, Color color, float duration)
        {
            if (decoy == null)
            {
                return;
            }

            CharacterAbilityTransientVisual visual = decoy.AddComponent<CharacterAbilityTransientVisual>();
            visual.ConfigureDecoy(color, duration);
        }

        private static void SpawnBurstParticles(Vector3 position, CharacterAbilityRole role, Color color, int count)
        {
            GameObject particleObject = new GameObject("Character Ability Burst Particles");
            particleObject.transform.position = position;
            ParticleSystem particles = particleObject.AddComponent<ParticleSystem>();
            ParticleSystemRenderer particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.material = CharacterAbilityVisualPalette.CreateAdditiveMaterial(color, 3f);

            ParticleSystem.MainModule main = particles.main;
            main.duration = 0.45f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, role == CharacterAbilityRole.Tank ? 0.72f : 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(role == CharacterAbilityRole.Speedster ? 1.2f : 0.45f, role == CharacterAbilityRole.Tank ? 2.2f : 1.55f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.028f, role == CharacterAbilityRole.Tank ? 0.075f : 0.052f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                CharacterAbilityVisualPalette.WithAlpha(color, 0.82f),
                CharacterAbilityVisualPalette.WithAlpha(Color.white, 0.68f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 6, 64)) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = role == CharacterAbilityRole.Tank ? ParticleSystemShapeType.Circle : ParticleSystemShapeType.Sphere;
            shape.radius = role == CharacterAbilityRole.Tank ? 1.1f : 0.42f;

            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.24f;
            noise.frequency = 0.78f;

            particles.Play();
            Destroy(particleObject, 1.25f);
        }

        private void ConfigureRing(Color ringColor, float fromRadius, float toRadius, float seconds, float ringWidth, float rotationSpeed)
        {
            mode = TransientMode.Ring;
            color = ringColor;
            color.a = 1f;
            startRadius = Mathf.Max(0.01f, fromRadius);
            endRadius = Mathf.Max(startRadius + 0.01f, toRadius);
            duration = Mathf.Max(0.05f, seconds);
            width = ringWidth;
            spinSpeed = rotationSpeed;
            startTime = Time.time;
            line = gameObject.AddComponent<LineRenderer>();
            ConfigureLine(line, false);
            UpdateRing(0f);
        }

        private void ConfigureStreak(Color streakColor, Vector3 from, Vector3 to, float seconds, float streakWidth)
        {
            mode = TransientMode.Streak;
            color = streakColor;
            color.a = 1f;
            startPoint = from;
            endPoint = to;
            duration = Mathf.Max(0.05f, seconds);
            width = streakWidth;
            startTime = Time.time;
            line = gameObject.AddComponent<LineRenderer>();
            ConfigureLine(line, true);
            line.positionCount = 5;
            UpdateStreak(0f);
        }

        private void ConfigureDecoy(Color decoyColor, float seconds)
        {
            mode = TransientMode.Decoy;
            color = decoyColor;
            color.a = 1f;
            duration = Mathf.Max(0.2f, seconds);
            startTime = Time.time;
            originalScale = transform.localScale;
            targetRenderer = GetComponent<Renderer>();
            targetMaterial = targetRenderer != null ? targetRenderer.material : null;

            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 2.8f;
            glow.intensity = 1.2f;
            glow.color = color;
            SpawnGroundRing(transform.position, color, 0.45f, 1.7f, 0.46f, 0.028f, 0.05f, 240f);
        }

        private void Update()
        {
            float normalized = Mathf.Clamp01((Time.time - startTime) / Mathf.Max(0.01f, duration));
            switch (mode)
            {
                case TransientMode.Ring:
                    UpdateRing(normalized);
                    break;
                case TransientMode.Streak:
                    UpdateStreak(normalized);
                    break;
                case TransientMode.Decoy:
                    UpdateDecoy(normalized);
                    break;
            }

            if (normalized >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void ConfigureLine(LineRenderer renderer, bool worldSpace)
        {
            renderer.useWorldSpace = worldSpace;
            renderer.loop = !worldSpace;
            renderer.positionCount = worldSpace ? 5 : RingSegments;
            renderer.numCapVertices = 5;
            renderer.numCornerVertices = 5;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.material = CharacterAbilityVisualPalette.CreateLineMaterial(color);
        }

        private void UpdateRing(float normalized)
        {
            if (line == null)
            {
                return;
            }

            float eased = 1f - Mathf.Pow(1f - normalized, 2f);
            float radius = Mathf.Lerp(startRadius, endRadius, eased);
            float alpha = Mathf.Lerp(0.92f, 0f, normalized);
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
            ApplyLineColor(alpha);
            line.widthMultiplier = Mathf.Lerp(width, width * 0.25f, normalized);

            for (int i = 0; i < RingSegments; i++)
            {
                float t = i / (float)RingSegments;
                float angle = t * Mathf.PI * 2f;
                float notch = Mathf.Sin(angle * 8f + Time.time * 6f) * 0.016f;
                float r = radius * (1f + notch);
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * r, 0f, Mathf.Sin(angle) * r));
            }
        }

        private void UpdateStreak(float normalized)
        {
            if (line == null)
            {
                return;
            }

            Vector3 travel = endPoint - startPoint;
            Vector3 side = Vector3.Cross(Vector3.up, travel.normalized);
            if (side.sqrMagnitude <= 0.01f)
            {
                side = Vector3.right;
            }

            Vector3 lift = Vector3.up * Mathf.Sin(normalized * Mathf.PI) * 0.18f;
            line.SetPosition(0, startPoint);
            line.SetPosition(1, Vector3.Lerp(startPoint, endPoint, 0.25f) + side * 0.08f + lift);
            line.SetPosition(2, Vector3.Lerp(startPoint, endPoint, 0.5f) - side * 0.12f + lift);
            line.SetPosition(3, Vector3.Lerp(startPoint, endPoint, 0.75f) + side * 0.07f + lift);
            line.SetPosition(4, endPoint);
            ApplyLineColor(Mathf.Lerp(0.88f, 0f, normalized));
            line.widthMultiplier = Mathf.Lerp(width, 0.01f, normalized);
        }

        private void UpdateDecoy(float normalized)
        {
            float pulse = 0.84f + Mathf.Sin(Time.time * 18f) * 0.08f;
            transform.localScale = originalScale * Mathf.Lerp(1.04f, 0.88f, normalized) * pulse;
            transform.Rotate(Vector3.up, 52f * Time.deltaTime, Space.Self);
            Color resolved = color;
            resolved.a = Mathf.Lerp(0.42f, 0f, normalized);

            if (targetMaterial != null)
            {
                targetMaterial.color = resolved;
                targetMaterial.SetColor("_EmissionColor", color * Mathf.Lerp(4f, 0.2f, normalized));
            }

            if (glow != null)
            {
                glow.intensity = Mathf.Lerp(1.4f, 0f, normalized) * (0.8f + pulse * 0.2f);
            }
        }

        private void ApplyLineColor(float alpha)
        {
            Color start = color;
            start.a = Mathf.Clamp01(alpha);
            Color end = Color.Lerp(color, Color.white, 0.32f);
            end.a = Mathf.Clamp01(alpha * 0.68f);
            line.startColor = start;
            line.endColor = end;
            if (line.material != null)
            {
                line.material.color = start;
                line.material.SetColor("_EmissionColor", color * Mathf.Lerp(2f, 5f, alpha));
            }
        }

        private enum TransientMode
        {
            Ring,
            Streak,
            Decoy
        }
    }
}
