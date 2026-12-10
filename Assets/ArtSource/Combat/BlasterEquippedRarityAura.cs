using UnityEngine;

namespace NeonRoyale.Combat
{
    [DisallowMultipleComponent]
    public sealed class BlasterEquippedRarityAura : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int TintColorId = Shader.PropertyToID("_TintColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        private static readonly Vector3[] AuraPadPositions =
        {
            new Vector3(0.02f, 0.05f, 0.04f),
            new Vector3(-0.15f, -0.06f, -0.05f),
            new Vector3(0.48f, 0.08f, -0.10f),
            new Vector3(-0.30f, -0.29f, -0.04f)
        };

        private static readonly Vector3[] AuraPadScales =
        {
            new Vector3(1.10f, 0.34f, 1f),
            new Vector3(0.62f, 0.24f, 1f),
            new Vector3(0.34f, 0.34f, 1f),
            new Vector3(0.28f, 0.42f, 1f)
        };

        private static readonly Vector3[] GlintTracks =
        {
            new Vector3(-0.46f, 0.15f, 0.08f),
            new Vector3(-0.38f, -0.08f, -0.08f),
            new Vector3(-0.18f, 0.02f, 0.10f),
            new Vector3(0.08f, -0.03f, -0.10f),
            new Vector3(0.30f, 0.10f, 0.02f)
        };

        [SerializeField] private LootRarity rarity = LootRarity.Common;
        [SerializeField] private bool auraEnabled;

        private Light auraLight;
        private TrailRenderer trail;
        private MeshRenderer[] auraPadRenderers;
        private Transform[] auraPadTransforms;
        private MeshRenderer[] glintRenderers;
        private Transform[] glintTransforms;
        private ParticleSystem particles;
        private ParticleSystemRenderer particleRenderer;
        private Material effectMaterial;
        private MaterialPropertyBlock propertyBlock;
        private Texture2D glowTexture;
        private Camera cachedCamera;
        private LootRarity appliedRarity;
        private bool appliedActive;
        private bool hasAppliedState;
        private float aimBlend;
        private float pulseSeed;

        public void Configure(LootRarity visualRarity, bool active)
        {
            Configure(visualRarity, active, 0f);
        }

        public void Configure(LootRarity visualRarity, bool active, float visualAimBlend)
        {
            bool changed = !hasAppliedState || appliedRarity != visualRarity || appliedActive != active;
            rarity = visualRarity;
            auraEnabled = active;
            aimBlend = Mathf.Clamp01(visualAimBlend);
            EnsureVisuals();
            ApplyVisualState(changed);
            appliedRarity = visualRarity;
            appliedActive = active;
            hasAppliedState = true;
        }

        private void Awake()
        {
            pulseSeed = Random.value * 31f;
            EnsureVisuals();
            ApplyVisualState(true);
        }

        private void OnEnable()
        {
            EnsureVisuals();
            ApplyVisualState(true);
        }

        private void Update()
        {
            ApplyVisualState(false);
        }

        private void LateUpdate()
        {
            FaceSoftQuads();
        }

        private void OnDisable()
        {
            SetEffectsActive(false);
        }

        private void OnDestroy()
        {
            DestroyRuntimeObject(effectMaterial);
            DestroyRuntimeObject(glowTexture);
        }

        private void EnsureVisuals()
        {
            if (glowTexture == null)
            {
                glowTexture = CreateGlowTexture();
            }

            if (effectMaterial == null)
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

                effectMaterial = new Material(shader)
                {
                    name = "NR_Runtime_BlasterEquippedRarityAura"
                };
                effectMaterial.hideFlags = HideFlags.HideAndDontSave;
                effectMaterial.renderQueue = 3100;
                if (effectMaterial.HasProperty(MainTexId))
                {
                    effectMaterial.SetTexture(MainTexId, glowTexture);
                }
            }

            if (auraLight == null)
            {
                GameObject lightObject = new GameObject("Equipped Rarity Aura Light");
                lightObject.transform.SetParent(transform);
                lightObject.transform.localPosition = new Vector3(0.04f, 0.04f, 0.04f);
                lightObject.transform.localRotation = Quaternion.identity;
                lightObject.transform.localScale = Vector3.one;

                auraLight = lightObject.AddComponent<Light>();
                auraLight.type = LightType.Point;
                auraLight.shadows = LightShadows.None;
            }

            DestroyLegacyLineObjects();

            if (auraPadRenderers == null || auraPadRenderers.Length != AuraPadPositions.Length)
            {
                auraPadRenderers = new MeshRenderer[AuraPadPositions.Length];
                auraPadTransforms = new Transform[AuraPadPositions.Length];
            }

            for (int i = 0; i < AuraPadPositions.Length; i++)
            {
                if (auraPadRenderers[i] == null)
                {
                    auraPadRenderers[i] = CreateGlowQuad("Equipped Rarity Soft Halo " + (i + 1), AuraPadPositions[i], AuraPadScales[i]);
                    auraPadTransforms[i] = auraPadRenderers[i].transform;
                }
            }

            if (glintRenderers == null || glintRenderers.Length != GlintTracks.Length)
            {
                glintRenderers = new MeshRenderer[GlintTracks.Length];
                glintTransforms = new Transform[GlintTracks.Length];
            }

            for (int i = 0; i < GlintTracks.Length; i++)
            {
                if (glintRenderers[i] == null)
                {
                    glintRenderers[i] = CreateGlowQuad("Equipped Rarity Energy Glint " + (i + 1), GlintTracks[i], new Vector3(0.14f, 0.024f, 1f));
                    glintTransforms[i] = glintRenderers[i].transform;
                }
            }

            if (trail == null)
            {
                GameObject trailObject = new GameObject("Equipped Rarity Motion Trace");
                trailObject.transform.SetParent(transform);
                trailObject.transform.localPosition = new Vector3(0.48f, 0.08f, -0.10f);
                trailObject.transform.localRotation = Quaternion.identity;
                trailObject.transform.localScale = Vector3.one;

                trail = trailObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = effectMaterial;
                trail.textureMode = LineTextureMode.Stretch;
                trail.alignment = LineAlignment.View;
                trail.numCornerVertices = 2;
                trail.numCapVertices = 2;
                trail.minVertexDistance = 0.012f;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;
            }

            if (particles == null)
            {
                GameObject particleObject = new GameObject("Equipped Rarity Spark Drift");
                particleObject.transform.SetParent(transform);
                particleObject.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                particleObject.transform.localRotation = Quaternion.identity;
                particleObject.transform.localScale = Vector3.one;

                particles = particleObject.AddComponent<ParticleSystem>();
                particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
                particleRenderer.sharedMaterial = effectMaterial;
                particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                particleRenderer.receiveShadows = false;

                ParticleSystem.MainModule main = particles.main;
                main.loop = true;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                ParticleSystem.ShapeModule shape = particles.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(0.95f, 0.34f, 0.45f);

                ParticleSystem.NoiseModule noise = particles.noise;
                noise.enabled = true;
                noise.strength = 0.045f;
                noise.frequency = 0.8f;
                noise.scrollSpeed = 0.18f;
            }
            else if (particleRenderer == null)
            {
                particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
            }
        }

        private void ApplyVisualState(bool immediate)
        {
            EnsureVisuals();
            RarityAuraSettings settings = GetSettings(rarity);
            bool active = auraEnabled && settings.LightIntensity > 0f;
            SetEffectsActive(active);
            if (!active)
            {
                return;
            }

            float aimBoost = Mathf.Lerp(1f, 1.55f, aimBlend);
            float pulse = 1f + Mathf.Sin((Time.time + pulseSeed) * settings.PulseSpeed) * settings.PulseAmount;
            Color color = LootRarityStyle.GetColor(rarity);
            Color surface = color;
            surface.a = Mathf.Clamp01(settings.Alpha * aimBoost);
            Color emission = color * settings.Emission * pulse * aimBoost;

            ApplyMaterialColor(surface, emission);

            auraLight.color = color;
            auraLight.intensity = settings.LightIntensity * pulse * aimBoost;
            auraLight.range = settings.LightRange * Mathf.Lerp(1f, 1.2f, aimBlend);

            trail.time = settings.TrailTime * Mathf.Lerp(0.74f, 0.95f, aimBlend);
            trail.startWidth = settings.TrailWidth * Mathf.Lerp(0.82f, 1.05f, aimBlend);
            trail.endWidth = 0f;
            trail.emitting = settings.TrailTime > 0.01f;
            trail.colorGradient = CreateTrailGradient(color, Mathf.Clamp01(settings.TrailAlpha * aimBoost));
            ApplySoftAuras(settings, color, aimBoost, pulse);
            ApplyEnergyGlints(settings, color, aimBoost);

            ParticleSystem.MainModule main = particles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(WithAlpha(color, Mathf.Clamp01(settings.ParticleAlpha * aimBoost)), WithAlpha(Color.white, Mathf.Clamp01(settings.ParticleAlpha * 0.72f * aimBoost)));
            main.startLifetime = new ParticleSystem.MinMaxCurve(settings.ParticleLifetime * 0.65f, settings.ParticleLifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, settings.ParticleSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(settings.ParticleSize * 0.55f * aimBoost, settings.ParticleSize * aimBoost);

            ParticleSystem.EmissionModule emissionModule = particles.emission;
            emissionModule.enabled = true;
            emissionModule.rateOverTime = settings.ParticleRate * aimBoost;

            if (immediate)
            {
                trail.Clear();
                if (settings.ParticleRate > 0.01f)
                {
                    particles.Clear(true);
                    particles.Play(true);
                }
            }
        }

        private MeshRenderer CreateGlowQuad(string quadName, Vector3 localPosition, Vector3 localScale)
        {
            GameObject quadObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quadObject.name = quadName;
            quadObject.transform.SetParent(transform);
            quadObject.transform.localPosition = localPosition;
            quadObject.transform.localRotation = Quaternion.identity;
            quadObject.transform.localScale = localScale;

            Collider collider = quadObject.GetComponent<Collider>();
            if (collider != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(collider);
                }
                else
                {
                    DestroyImmediate(collider);
                }
            }

            MeshRenderer renderer = quadObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = effectMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private void ApplySoftAuras(RarityAuraSettings settings, Color color, float aimBoost, float pulse)
        {
            if (auraPadRenderers == null || auraPadTransforms == null)
            {
                return;
            }

            float breathing = Mathf.Lerp(0.92f, 1.08f, Mathf.PingPong((Time.time + pulseSeed) * settings.PulseSpeed * 0.24f, 1f));
            for (int i = 0; i < auraPadRenderers.Length; i++)
            {
                MeshRenderer renderer = auraPadRenderers[i];
                Transform pad = auraPadTransforms[i];
                if (renderer == null || pad == null)
                {
                    continue;
                }

                float padWeight = i == 0 ? 1f : i == 2 ? 1.24f : 0.72f;
                float alpha = Mathf.Clamp01(settings.PadAlpha * padWeight * aimBoost * pulse);
                float scalePulse = settings.PadScale * breathing * (1f + Mathf.Sin(Time.time * settings.PulseSpeed + i * 1.7f + pulseSeed) * 0.035f);
                pad.localPosition = AuraPadPositions[i];
                pad.localScale = AuraPadScales[i] * scalePulse;
                renderer.enabled = true;
                ApplyRendererColor(renderer, Color.Lerp(color, Color.white, i == 2 ? 0.24f : 0.08f), alpha);
            }
        }

        private void ApplyEnergyGlints(RarityAuraSettings settings, Color color, float aimBoost)
        {
            if (glintRenderers == null || glintTransforms == null)
            {
                return;
            }

            for (int i = 0; i < glintRenderers.Length; i++)
            {
                MeshRenderer renderer = glintRenderers[i];
                Transform glint = glintTransforms[i];
                if (renderer == null || glint == null)
                {
                    continue;
                }

                float travel = Mathf.Repeat((Time.time * settings.GlintSpeed * 0.22f) + (i * 0.19f) + (pulseSeed * 0.013f), 1f);
                float fade = Mathf.Sin(travel * Mathf.PI);
                Vector3 track = GlintTracks[i];
                float x = Mathf.Lerp(-0.46f, 0.52f, travel);
                float y = track.y + Mathf.Sin((travel + i) * Mathf.PI * 2f) * 0.014f;
                float z = track.z;
                glint.localPosition = new Vector3(x, y, z);
                glint.localScale = new Vector3(settings.GlintLength * Mathf.Lerp(0.84f, 1.15f, aimBlend), settings.GlintWidth, 1f);
                renderer.enabled = true;
                ApplyRendererColor(renderer, Color.Lerp(color, Color.white, 0.32f), Mathf.Clamp01(settings.GlintAlpha * fade * aimBoost));
            }
        }

        private void ApplyMaterialColor(Color surface, Color emission)
        {
            if (effectMaterial.HasProperty(ColorId))
            {
                effectMaterial.SetColor(ColorId, surface);
            }

            if (effectMaterial.HasProperty(TintColorId))
            {
                effectMaterial.SetColor(TintColorId, surface);
            }

            if (effectMaterial.HasProperty(EmissionColorId))
            {
                effectMaterial.EnableKeyword("_EMISSION");
                effectMaterial.SetColor(EmissionColorId, emission);
            }
        }

        private void ApplyRendererColor(Renderer renderer, Color color, float alpha)
        {
            if (propertyBlock == null)
            {
                propertyBlock = new MaterialPropertyBlock();
            }

            Color surface = WithAlpha(color, alpha);
            Color emission = color * Mathf.Lerp(1.35f, 2.3f, aimBlend);
            emission.a = alpha;
            propertyBlock.Clear();
            renderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(ColorId, surface);
            propertyBlock.SetColor(TintColorId, surface);
            propertyBlock.SetColor(EmissionColorId, emission);
            renderer.SetPropertyBlock(propertyBlock);
        }

        private void SetEffectsActive(bool active)
        {
            if (auraLight != null)
            {
                auraLight.enabled = active;
            }

            if (trail != null)
            {
                trail.enabled = active;
                trail.emitting = active;
                if (!active)
                {
                    trail.Clear();
                }
            }

            if (auraPadRenderers != null)
            {
                for (int i = 0; i < auraPadRenderers.Length; i++)
                {
                    if (auraPadRenderers[i] != null)
                    {
                        auraPadRenderers[i].enabled = active;
                    }
                }
            }

            if (glintRenderers != null)
            {
                for (int i = 0; i < glintRenderers.Length; i++)
                {
                    if (glintRenderers[i] != null)
                    {
                        glintRenderers[i].enabled = active;
                    }
                }
            }

            if (particleRenderer != null)
            {
                particleRenderer.enabled = active;
            }

            if (particles == null)
            {
                return;
            }

            if (active)
            {
                if (!particles.isPlaying)
                {
                    particles.Play(true);
                }
            }
            else
            {
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void FaceSoftQuads()
        {
            Camera targetCamera = ResolveCamera();
            if (targetCamera == null)
            {
                return;
            }

            FaceTransforms(auraPadTransforms, targetCamera);
            FaceTransforms(glintTransforms, targetCamera);
        }

        private static void FaceTransforms(Transform[] transforms, Camera targetCamera)
        {
            if (transforms == null)
            {
                return;
            }

            for (int i = 0; i < transforms.Length; i++)
            {
                Transform target = transforms[i];
                if (target == null)
                {
                    continue;
                }

                Vector3 direction = targetCamera.transform.position - target.position;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    target.rotation = Quaternion.LookRotation(direction.normalized, targetCamera.transform.up);
                }
            }
        }

        private Camera ResolveCamera()
        {
            if (cachedCamera != null && cachedCamera.isActiveAndEnabled)
            {
                return cachedCamera;
            }

            cachedCamera = Camera.main;
            return cachedCamera;
        }

        private void DestroyLegacyLineObjects()
        {
            DestroyChildIfPresent("Equipped Rarity Upper Sheen");
            DestroyChildIfPresent("Equipped Rarity Lower Sheen");
            DestroyChildIfPresent("Equipped Rarity Muzzle Sheen");
        }

        private void DestroyChildIfPresent(string childName)
        {
            Transform child = transform.Find(childName);
            if (child == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(child.gameObject);
            }
            else
            {
                DestroyImmediate(child.gameObject);
            }
        }

        private static Texture2D CreateGlowTexture()
        {
            const int textureSize = 64;
            Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                name = "NR_Runtime_Soft_Rarity_Glow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float u = (x + 0.5f) / textureSize * 2f - 1f;
                    float v = (y + 0.5f) / textureSize * 2f - 1f;
                    float distance = Mathf.Sqrt((u * u) + (v * v));
                    float soft = Mathf.Clamp01(1f - distance);
                    float core = Mathf.Clamp01(1f - distance * 2.4f);
                    float alpha = (soft * soft * 0.72f) + (core * 0.28f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply(false, true);
            return texture;
        }

        private static Gradient CreateTrailGradient(Color color, float alpha)
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(color, 0.32f),
                    new GradientColorKey(color, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(alpha, 0f),
                    new GradientAlphaKey(alpha * 0.72f, 0.42f),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static void DestroyRuntimeObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private static RarityAuraSettings GetSettings(LootRarity visualRarity)
        {
            switch (visualRarity)
            {
                case LootRarity.Rare:
                    return new RarityAuraSettings(0.44f, 1.55f, 0.08f, 0.022f, 0.16f, 0.28f, 1.00f, 0.42f, 0.65f, 0.16f, 0.024f, 8f, 0.48f, 0.052f, 0.52f, 0.28f, 1.85f, 0.07f);
                case LootRarity.Epic:
                    return new RarityAuraSettings(0.68f, 1.95f, 0.11f, 0.028f, 0.19f, 0.42f, 1.08f, 0.58f, 0.90f, 0.20f, 0.030f, 15f, 0.58f, 0.062f, 0.66f, 0.34f, 2.15f, 0.09f);
                case LootRarity.Legendary:
                    return new RarityAuraSettings(1.02f, 2.42f, 0.14f, 0.034f, 0.24f, 0.62f, 1.18f, 0.78f, 1.12f, 0.24f, 0.038f, 26f, 0.78f, 0.076f, 0.84f, 0.42f, 2.45f, 0.11f);
                default:
                    return new RarityAuraSettings(0.26f, 1.18f, 0.06f, 0.018f, 0.12f, 0.16f, 0.92f, 0.22f, 0.44f, 0.12f, 0.018f, 3f, 0.38f, 0.040f, 0.34f, 0.20f, 1.55f, 0.045f);
            }
        }

        private readonly struct RarityAuraSettings
        {
            public RarityAuraSettings(
                float lightIntensity,
                float lightRange,
                float trailTime,
                float trailWidth,
                float trailAlpha,
                float padAlpha,
                float padScale,
                float glintAlpha,
                float glintSpeed,
                float glintLength,
                float glintWidth,
                float particleRate,
                float particleLifetime,
                float particleSize,
                float particleSpeed,
                float particleAlpha,
                float pulseSpeed,
                float pulseAmount)
            {
                LightIntensity = lightIntensity;
                LightRange = lightRange;
                TrailTime = trailTime;
                TrailWidth = trailWidth;
                TrailAlpha = trailAlpha;
                PadAlpha = padAlpha;
                PadScale = padScale;
                GlintAlpha = glintAlpha;
                GlintSpeed = glintSpeed;
                GlintLength = glintLength;
                GlintWidth = glintWidth;
                ParticleRate = particleRate;
                ParticleLifetime = particleLifetime;
                ParticleSize = particleSize;
                ParticleSpeed = particleSpeed;
                ParticleAlpha = particleAlpha;
                PulseSpeed = pulseSpeed;
                PulseAmount = pulseAmount;
                Alpha = Mathf.Max(trailAlpha, particleAlpha);
                Emission = Mathf.Max(1f, lightIntensity * 4.2f);
            }

            public float LightIntensity { get; }
            public float LightRange { get; }
            public float TrailTime { get; }
            public float TrailWidth { get; }
            public float TrailAlpha { get; }
            public float PadAlpha { get; }
            public float PadScale { get; }
            public float GlintAlpha { get; }
            public float GlintSpeed { get; }
            public float GlintLength { get; }
            public float GlintWidth { get; }
            public float ParticleRate { get; }
            public float ParticleLifetime { get; }
            public float ParticleSize { get; }
            public float ParticleSpeed { get; }
            public float ParticleAlpha { get; }
            public float PulseSpeed { get; }
            public float PulseAmount { get; }
            public float Alpha { get; }
            public float Emission { get; }
        }
    }
}
