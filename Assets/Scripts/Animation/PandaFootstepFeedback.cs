using System;
using System.Text;
using NeonRoyale.Combat;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Animation
{
    public enum FootstepSurfaceKind
    {
        Concrete,
        Metal,
        Terrain
    }

    [DefaultExecutionOrder(220)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaFootstepFeedback : MonoBehaviour
    {
        private const int AudioVoiceCount = 3;
        private const int ClipVariantCount = 3;
        private const int AudioSampleRate = 44100;
        private const string AudioObjectName = "Panda Footstep Audio";
        private const string ParticleObjectName = "Panda Footstep Particles";

        private static readonly int GroundedHash = Animator.StringToHash("Grounded");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
        private static readonly int CrouchedHash = Animator.StringToHash("Crouched");
        private static readonly AudioClip[,] StepClips = new AudioClip[3, ClipVariantCount];
        private static readonly AudioClip[] LandingClips = new AudioClip[3];
        private static Material particleMaterial;
        private static Texture2D particleTexture;

        [SerializeField] private Transform motionRoot;

        [Header("Audio")]
        [SerializeField] private bool enableAudio = true;
        [SerializeField, Range(0f, 1f)] private float stepVolume = 0.46f;
        [SerializeField, Range(0f, 1f)] private float landingVolume = 0.72f;
        [SerializeField, Range(2f, 40f)] private float maximumAudibleDistance = 22f;

        [Header("Particles")]
        [SerializeField] private bool enableParticles = true;
        [SerializeField, Range(0.002f, 0.04f)] private float stepParticleSize = 0.014f;
        [SerializeField, Range(0, 12)] private int maximumStepParticles = 6;
        [SerializeField, Range(0, 20)] private int maximumLandingParticles = 11;

        [Header("Camera")]
        [SerializeField] private bool enableLocalCameraFeedback = true;
        [SerializeField, Range(0f, 1f)] private float stepCameraInfluence = 0.56f;
        [SerializeField, Range(0f, 1f)] private float landingCameraInfluence = 0.82f;

        [Header("Landing detection")]
        [SerializeField, Range(1f, 8f)] private float minimumImpactSpeed = 2.8f;
        [SerializeField, Range(5f, 18f)] private float fullImpactSpeed = 10f;
        [SerializeField, Range(0.5f, 3f)] private float landingGroundProbeDistance = 1.8f;

        private readonly AudioSource[] audioVoices = new AudioSource[AudioVoiceCount];
        private readonly RaycastHit[] landingHits = new RaycastHit[12];
        private Animator animator;
        private ThirdPersonMotor motor;
        private CharacterBodyPhysics bodyPhysics;
        private PandaFootPlacementPolish footPlacement;
        private PandaPivotLandingPolish pivotLanding;
        private PandaVerticalLocomotionPolish verticalLanding;
        private PandaFootPlacementPolish subscribedFootPlacement;
        private PandaPivotLandingPolish subscribedPivotLanding;
        private PandaVerticalLocomotionPolish subscribedVerticalLanding;
        private ThirdPersonCameraRig cameraRig;
        private ParticleSystem particleSystem;
        private int audioVoiceIndex;
        private int clipVariantIndex;
        private bool isLocalPlayer;
        private bool hasGroundedParameter;
        private bool hasVerticalSpeedParameter;
        private bool hasCrouchedParameter;
        private bool wasGrounded = true;
        private float peakDownwardSpeed;
        private PandaFootPlantEvent lastPlantEvent;
        private bool hasLastPlantEvent;

        public bool AudioEnabled => enableAudio;
        public bool ParticlesEnabled => enableParticles;
        public bool LocalCameraFeedbackEnabled => enableLocalCameraFeedback;
        public bool IsLocalPlayerFeedback => isLocalPlayer;
        public bool IsFootPlantSubscribed => subscribedFootPlacement != null;
        public bool IsLandingSourceSubscribed => subscribedVerticalLanding != null
            || subscribedPivotLanding != null;
        public bool HasRuntimeAudioSource => audioVoices[0] != null;
        public bool HasParticlePool => particleSystem != null;
        public bool UsesSpatialAudioForRemoteCharacters => !isLocalPlayer
            && audioVoices[0] != null
            && audioVoices[0].spatialBlend >= 0.99f;
        public int ObservedFootstepCount { get; private set; }
        public int ObservedLandingCount { get; private set; }
        public bool HasObservedLeftFoot { get; private set; }
        public bool HasObservedRightFoot { get; private set; }
        public bool HasObservedRunStep { get; private set; }
        public FootstepSurfaceKind LastSurfaceKind { get; private set; }
        public float LastFootstepIntensity { get; private set; }
        public float LastLandingIntensity { get; private set; }
        public Vector2 LastLandingDirection { get; private set; }
        public bool HasObservedDirectionalLandingFeedback { get; private set; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveContext();
            CacheAnimatorParameters();
            EnsureRuntimeFeedbackObjects();
        }

        private void OnEnable()
        {
            ResolveContext();
            CacheAnimatorParameters();
            ResetDiagnostics();
            SubscribeSources();
            EnsureRuntimeFeedbackObjects();
        }

        private void Start()
        {
            ResolveContext();
            SubscribeSources();
            EnsureRuntimeFeedbackObjects();
        }

        private void OnDisable()
        {
            UnsubscribeSources();
        }

        private void Update()
        {
            RefreshOwnership();
            if (subscribedFootPlacement == null || !subscribedFootPlacement.isActiveAndEnabled)
            {
                SubscribeSources();
            }

            bool hasLandingSource = (subscribedVerticalLanding != null
                    && subscribedVerticalLanding.isActiveAndEnabled)
                || (subscribedPivotLanding != null && subscribedPivotLanding.isActiveAndEnabled);
            if (!hasLandingSource)
            {
                DetectLandingFromAnimator();
            }
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            ResolveContext();
            CacheAnimatorParameters();
            SubscribeSources();
            EnsureRuntimeFeedbackObjects();
        }

        public void PlayLandingFeedback(float normalizedImpact)
        {
            float impact = Mathf.Clamp01(normalizedImpact);
            if (impact <= 0.001f)
            {
                return;
            }

            ResolveLandingContact(out Vector3 point, out Vector3 normal, out Collider collider);
            FootstepSurfaceKind surface = ResolveSurface(collider);
            float massScale = ResolveMassScale();
            float intensity = Mathf.Clamp01(Mathf.Lerp(0.42f, 1f, impact) * massScale);
            Vector2 landingDirection = subscribedVerticalLanding != null
                ? subscribedVerticalLanding.LastLandingDirection
                : Vector2.zero;

            ObservedLandingCount++;
            LastLandingIntensity = intensity;
            LastLandingDirection = landingDirection;
            HasObservedDirectionalLandingFeedback |= landingDirection.sqrMagnitude >= 0.01f;
            LastSurfaceKind = surface;
            PlaySurfaceAudio(surface, intensity, true, PandaFootSide.Left);
            EmitSurfaceParticles(surface, point, normal, intensity, true);
            AddCameraFeedback(intensity * landingCameraInfluence, true, landingDirection);
        }

        private void HandleFootPlanted(PandaFootPlantEvent plantEvent)
        {
            float intensity = ComputeStepIntensity(plantEvent);
            FootstepSurfaceKind surface = ResolveSurface(plantEvent.Collider);
            lastPlantEvent = plantEvent;
            hasLastPlantEvent = true;

            ObservedFootstepCount++;
            HasObservedLeftFoot |= plantEvent.Side == PandaFootSide.Left;
            HasObservedRightFoot |= plantEvent.Side == PandaFootSide.Right;
            HasObservedRunStep |= plantEvent.NormalizedSpeed >= 0.55f;
            LastSurfaceKind = surface;
            LastFootstepIntensity = intensity;

            PlaySurfaceAudio(surface, intensity, false, plantEvent.Side);
            EmitSurfaceParticles(surface, plantEvent.Point, plantEvent.Normal, intensity, false);
            AddCameraFeedback(intensity * stepCameraInfluence, false, Vector2.zero);
        }

        private void HandleLanding(float normalizedImpact)
        {
            PlayLandingFeedback(normalizedImpact);
        }

        private void DetectLandingFromAnimator()
        {
            if (animator == null || !hasGroundedParameter || !hasVerticalSpeedParameter)
            {
                return;
            }

            bool grounded = animator.GetBool(GroundedHash);
            float verticalSpeed = animator.GetFloat(VerticalSpeedHash);
            if (!grounded)
            {
                peakDownwardSpeed = Mathf.Min(peakDownwardSpeed, verticalSpeed);
            }
            else if (!wasGrounded)
            {
                float impact = Mathf.InverseLerp(minimumImpactSpeed, fullImpactSpeed, -peakDownwardSpeed);
                PlayLandingFeedback(impact);
                peakDownwardSpeed = 0f;
            }

            wasGrounded = grounded;
        }

        private float ComputeStepIntensity(PandaFootPlantEvent plantEvent)
        {
            float speed = Mathf.Clamp01(plantEvent.NormalizedSpeed);
            float intensity = speed <= 0.5f
                ? Mathf.Lerp(0.32f, 0.62f, speed * 2f)
                : Mathf.Lerp(0.62f, 1f, (speed - 0.5f) * 2f);
            if (speed < 0.08f && plantEvent.TurnWeight > 0.1f)
            {
                intensity = Mathf.Lerp(0.22f, 0.4f, plantEvent.TurnWeight);
            }

            bool crouched = motor != null
                ? motor.IsCrouched
                : hasCrouchedParameter && animator.GetBool(CrouchedHash);
            if (crouched)
            {
                intensity *= 0.52f;
            }

            float contactScale = Mathf.Lerp(0.92f, 1.08f, Mathf.InverseLerp(0.1f, 2.2f, plantEvent.DownwardSpeed));
            return Mathf.Clamp01(intensity * ResolveMassScale() * contactScale);
        }

        private float ResolveMassScale()
        {
            float mass = bodyPhysics != null ? bodyPhysics.GameplayMass : 100f;
            return Mathf.Clamp(Mathf.Sqrt(mass / 80f), 0.88f, 1.18f);
        }

        private void PlaySurfaceAudio(
            FootstepSurfaceKind surface,
            float intensity,
            bool landing,
            PandaFootSide side)
        {
            if (!enableAudio || intensity <= 0.001f)
            {
                return;
            }

            EnsureAudioVoices();
            AudioSource voice = audioVoices[audioVoiceIndex++ % AudioVoiceCount];
            if (voice == null)
            {
                return;
            }

            int surfaceIndex = (int)surface;
            AudioClip clip;
            if (landing)
            {
                clip = LandingClips[surfaceIndex];
                if (clip == null)
                {
                    clip = CreateProceduralClip(surface, 0, true);
                    LandingClips[surfaceIndex] = clip;
                }
            }
            else
            {
                int variant = clipVariantIndex++ % ClipVariantCount;
                clip = StepClips[surfaceIndex, variant];
                if (clip == null)
                {
                    clip = CreateProceduralClip(surface, variant, false);
                    StepClips[surfaceIndex, variant] = clip;
                }
            }

            float surfacePitch = surface switch
            {
                FootstepSurfaceKind.Metal => 1.06f,
                FootstepSurfaceKind.Terrain => 0.88f,
                _ => 0.95f
            };
            float sideVariation = side == PandaFootSide.Left ? -0.018f : 0.018f;
            float organicVariation = Mathf.Sin((ObservedFootstepCount + ObservedLandingCount * 3) * 2.17f) * 0.025f;
            voice.pitch = Mathf.Clamp(
                surfacePitch + sideVariation + organicVariation + (landing ? -0.09f : intensity * 0.05f),
                0.72f,
                1.18f);
            float volume = (landing ? landingVolume : stepVolume) * Mathf.Lerp(0.35f, 1f, intensity);
            voice.PlayOneShot(clip, volume);
        }

        private void EmitSurfaceParticles(
            FootstepSurfaceKind surface,
            Vector3 point,
            Vector3 normal,
            float intensity,
            bool landing)
        {
            if (!enableParticles || intensity <= 0.08f)
            {
                return;
            }

            EnsureParticleSystem();
            if (particleSystem == null)
            {
                return;
            }

            Vector3 safeNormal = normal.sqrMagnitude > 0.01f ? normal.normalized : Vector3.up;
            Vector3 tangent = Vector3.Cross(safeNormal, Vector3.forward);
            if (tangent.sqrMagnitude < 0.01f)
            {
                tangent = Vector3.Cross(safeNormal, Vector3.right);
            }
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(safeNormal, tangent).normalized;
            Color color = ResolveParticleColor(surface);
            int maximum = landing ? maximumLandingParticles : maximumStepParticles;
            int count = Mathf.Clamp(Mathf.RoundToInt(maximum * intensity), landing ? 3 : 1, maximum);
            float spread = landing ? 0.24f : 0.115f;
            float upwardSpeed = landing ? 0.28f : 0.17f;

            for (int i = 0; i < count; i++)
            {
                float seed = (ObservedFootstepCount * 7 + ObservedLandingCount * 13 + i * 5) * 1.618f;
                float angle = Mathf.Repeat(seed, Mathf.PI * 2f);
                float radial = Mathf.Lerp(0.18f, 1f, Mathf.Repeat(seed * 0.731f, 1f));
                Vector3 planarDirection = tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle);
                ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
                {
                    position = point + safeNormal * 0.008f,
                    velocity = planarDirection * (spread * radial * intensity)
                        + safeNormal * (upwardSpeed * Mathf.Lerp(0.65f, 1.15f, radial) * intensity),
                    startLifetime = Mathf.Lerp(0.12f, landing ? 0.32f : 0.24f, radial),
                    startSize = stepParticleSize * Mathf.Lerp(0.72f, landing ? 1.65f : 1.2f, intensity),
                    startColor = new Color(color.r, color.g, color.b, Mathf.Lerp(0.22f, 0.58f, intensity)),
                    rotation = angle
                };
                particleSystem.Emit(emit, 1);
            }
        }

        private void AddCameraFeedback(float intensity, bool landing, Vector2 localDirection)
        {
            if (!enableLocalCameraFeedback || !isLocalPlayer || intensity <= 0.04f)
            {
                return;
            }

            cameraRig ??= FindAnyObjectByType<ThirdPersonCameraRig>(FindObjectsInactive.Exclude);
            cameraRig?.AddLocomotionImpulse(
                Mathf.Clamp01(intensity),
                landing,
                localDirection);
        }

        private void ResolveLandingContact(out Vector3 point, out Vector3 normal, out Collider collider)
        {
            if (hasLastPlantEvent && lastPlantEvent.Collider != null)
            {
                point = lastPlantEvent.Point;
                normal = lastPlantEvent.Normal;
                collider = lastPlantEvent.Collider;
                return;
            }

            Transform root = motionRoot != null ? motionRoot : transform.root;
            Vector3 origin = root.position + Vector3.up * 0.65f;
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                Vector3.down,
                landingHits,
                landingGroundProbeDistance,
                ~0,
                QueryTriggerInteraction.Ignore);
            float closestDistance = float.PositiveInfinity;
            RaycastHit closest = default;
            for (int i = 0; i < Mathf.Min(hitCount, landingHits.Length); i++)
            {
                RaycastHit hit = landingHits[i];
                if (hit.collider == null || hit.collider.transform.root == root.root || hit.distance >= closestDistance)
                {
                    continue;
                }

                closest = hit;
                closestDistance = hit.distance;
            }

            if (closest.collider != null)
            {
                point = closest.point;
                normal = closest.normal;
                collider = closest.collider;
                return;
            }

            point = root.position;
            normal = Vector3.up;
            collider = null;
        }

        private static FootstepSurfaceKind ResolveSurface(Collider collider)
        {
            if (collider is TerrainCollider)
            {
                return FootstepSurfaceKind.Terrain;
            }

            if (collider == null)
            {
                return FootstepSurfaceKind.Concrete;
            }

            StringBuilder descriptor = new StringBuilder(collider.name);
            if (collider.sharedMaterial != null)
            {
                descriptor.Append(' ').Append(collider.sharedMaterial.name);
            }

            Renderer renderer = collider.GetComponent<Renderer>() ?? collider.GetComponentInParent<Renderer>();
            if (renderer != null)
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != null)
                    {
                        descriptor.Append(' ').Append(materials[i].name);
                    }
                }
            }

            string value = descriptor.ToString();
            if (ContainsAny(value, "metal", "steel", "aluminum", "platform", "deck", "roof", "ramp", "building", "neon"))
            {
                return FootstepSurfaceKind.Metal;
            }

            if (ContainsAny(value, "terrain", "grass", "dirt", "soil", "sand", "earth", "mud", "gravel"))
            {
                return FootstepSurfaceKind.Terrain;
            }

            return FootstepSurfaceKind.Concrete;
        }

        private static bool ContainsAny(string value, params string[] terms)
        {
            for (int i = 0; i < terms.Length; i++)
            {
                if (value.IndexOf(terms[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private void ResolveContext()
        {
            animator ??= GetComponent<Animator>();
            motionRoot ??= transform.root;
            motor = motionRoot != null ? motionRoot.GetComponent<ThirdPersonMotor>() : null;
            bodyPhysics = motionRoot != null ? motionRoot.GetComponent<CharacterBodyPhysics>() : null;
            isLocalPlayer = motionRoot != null && motionRoot.GetComponent<LocalPlayerMarker>() != null;
            footPlacement = GetComponent<PandaFootPlacementPolish>();
            pivotLanding = GetComponent<PandaPivotLandingPolish>();
            verticalLanding = GetComponent<PandaVerticalLocomotionPolish>();
        }

        private void RefreshOwnership()
        {
            bool localNow = motionRoot != null && motionRoot.GetComponent<LocalPlayerMarker>() != null;
            if (localNow == isLocalPlayer)
            {
                return;
            }

            isLocalPlayer = localNow;
            for (int i = 0; i < audioVoices.Length; i++)
            {
                if (audioVoices[i] != null)
                {
                    audioVoices[i].spatialBlend = isLocalPlayer ? 0.16f : 1f;
                }
            }
        }

        private void CacheAnimatorParameters()
        {
            if (animator == null)
            {
                return;
            }

            hasGroundedParameter = HasParameter(GroundedHash, AnimatorControllerParameterType.Bool);
            hasVerticalSpeedParameter = HasParameter(VerticalSpeedHash, AnimatorControllerParameterType.Float);
            hasCrouchedParameter = HasParameter(CrouchedHash, AnimatorControllerParameterType.Bool);
            wasGrounded = !hasGroundedParameter
                || !animator.isActiveAndEnabled
                || !animator.isInitialized
                || animator.GetBool(GroundedHash);
            peakDownwardSpeed = 0f;
        }

        private bool HasParameter(int hash, AnimatorControllerParameterType type)
        {
            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash == hash && parameters[i].type == type)
                {
                    return true;
                }
            }

            return false;
        }

        private void SubscribeSources()
        {
            ResolveContext();
            if (subscribedFootPlacement != footPlacement)
            {
                if (subscribedFootPlacement != null)
                {
                    subscribedFootPlacement.FootPlanted -= HandleFootPlanted;
                }

                subscribedFootPlacement = footPlacement;
                if (subscribedFootPlacement != null)
                {
                    subscribedFootPlacement.FootPlanted += HandleFootPlanted;
                }
            }

            PandaVerticalLocomotionPolish activeVertical = verticalLanding != null
                    && verticalLanding.isActiveAndEnabled
                ? verticalLanding
                : null;
            if (subscribedVerticalLanding != activeVertical)
            {
                if (subscribedVerticalLanding != null)
                {
                    subscribedVerticalLanding.Landed -= HandleLanding;
                }

                subscribedVerticalLanding = activeVertical;
                if (subscribedVerticalLanding != null)
                {
                    subscribedVerticalLanding.Landed += HandleLanding;
                }
            }

            PandaPivotLandingPolish activePivot = activeVertical == null
                && pivotLanding != null
                && pivotLanding.isActiveAndEnabled
                ? pivotLanding
                : null;
            if (subscribedPivotLanding != activePivot)
            {
                if (subscribedPivotLanding != null)
                {
                    subscribedPivotLanding.Landed -= HandleLanding;
                }

                subscribedPivotLanding = activePivot;
                if (subscribedPivotLanding != null)
                {
                    subscribedPivotLanding.Landed += HandleLanding;
                }
            }
        }

        private void UnsubscribeSources()
        {
            if (subscribedFootPlacement != null)
            {
                subscribedFootPlacement.FootPlanted -= HandleFootPlanted;
            }
            if (subscribedPivotLanding != null)
            {
                subscribedPivotLanding.Landed -= HandleLanding;
            }
            if (subscribedVerticalLanding != null)
            {
                subscribedVerticalLanding.Landed -= HandleLanding;
            }

            subscribedFootPlacement = null;
            subscribedPivotLanding = null;
            subscribedVerticalLanding = null;
        }

        private void EnsureRuntimeFeedbackObjects()
        {
            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                return;
            }

            if (enableAudio)
            {
                EnsureAudioVoices();
            }
            if (enableParticles)
            {
                EnsureParticleSystem();
            }
        }

        private void EnsureAudioVoices()
        {
            Transform audioTransform = transform.Find(AudioObjectName);
            if (audioTransform == null)
            {
                GameObject audioObject = new GameObject(AudioObjectName);
                audioObject.transform.SetParent(transform, false);
                audioTransform = audioObject.transform;
            }

            AudioSource[] existing = audioTransform.GetComponents<AudioSource>();
            for (int i = 0; i < AudioVoiceCount; i++)
            {
                AudioSource source = i < existing.Length
                    ? existing[i]
                    : audioTransform.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.dopplerLevel = 0f;
                source.spatialBlend = isLocalPlayer ? 0.16f : 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 1.1f;
                source.maxDistance = maximumAudibleDistance;
                audioVoices[i] = source;
            }
        }

        private void EnsureParticleSystem()
        {
            if (particleSystem != null)
            {
                return;
            }

            Transform particleTransform = transform.Find(ParticleObjectName);
            if (particleTransform == null)
            {
                GameObject particleObject = new GameObject(ParticleObjectName, typeof(ParticleSystem));
                particleObject.transform.SetParent(transform, false);
                particleTransform = particleObject.transform;
            }

            particleSystem = particleTransform.GetComponent<ParticleSystem>();
            if (particleSystem == null)
            {
                particleSystem = particleTransform.gameObject.AddComponent<ParticleSystem>();
            }
            if (particleSystem == null)
            {
                return;
            }
            ParticleSystem.MainModule main = particleSystem.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;
            main.startSpeed = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(stepParticleSize * 0.75f, stepParticleSize * 1.3f);
            main.gravityModifier = 0.18f;

            ParticleSystem.EmissionModule emission = particleSystem.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = particleSystem.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient alphaGradient = new Gradient();
            alphaGradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.12f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = alphaGradient;

            ParticleSystemRenderer particleRenderer = particleTransform.GetComponent<ParticleSystemRenderer>();
            if (particleRenderer != null)
            {
                particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                particleRenderer.alignment = ParticleSystemRenderSpace.View;
                particleRenderer.material = GetParticleMaterial();
            }

            if (!particleSystem.isPlaying)
            {
                particleSystem.Play(false);
            }
        }

        private static Material GetParticleMaterial()
        {
            if (particleMaterial != null)
            {
                return particleMaterial;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Sprites/Default");
            if (shader == null)
            {
                return null;
            }

            particleMaterial = new Material(shader)
            {
                name = "NR Panda Footstep Particle Runtime",
                hideFlags = HideFlags.HideAndDontSave,
                renderQueue = 3000
            };
            particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (particleMaterial.HasProperty("_Surface"))
            {
                particleMaterial.SetFloat("_Surface", 1f);
            }

            Texture2D texture = GetParticleTexture();
            if (particleMaterial.HasProperty("_BaseMap"))
            {
                particleMaterial.SetTexture("_BaseMap", texture);
            }
            if (particleMaterial.HasProperty("_MainTex"))
            {
                particleMaterial.SetTexture("_MainTex", texture);
            }
            return particleMaterial;
        }

        private static Texture2D GetParticleTexture()
        {
            if (particleTexture != null)
            {
                return particleTexture;
            }

            const int size = 32;
            particleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = "NR Panda Footstep Soft Particle Runtime",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 uv = new Vector2(
                        (x + 0.5f) / size * 2f - 1f,
                        (y + 0.5f) / size * 2f - 1f);
                    float alpha = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(uv.magnitude));
                    alpha *= alpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            particleTexture.SetPixels(pixels);
            particleTexture.Apply(false, true);
            return particleTexture;
        }

        private static Color ResolveParticleColor(FootstepSurfaceKind surface)
        {
            return surface switch
            {
                FootstepSurfaceKind.Metal => new Color(0.34f, 0.78f, 0.9f),
                FootstepSurfaceKind.Terrain => new Color(0.56f, 0.52f, 0.36f),
                _ => new Color(0.58f, 0.64f, 0.68f)
            };
        }

        private static AudioClip CreateProceduralClip(
            FootstepSurfaceKind surface,
            int variant,
            bool landing)
        {
            float duration = landing ? 0.25f : surface == FootstepSurfaceKind.Metal ? 0.19f : 0.15f;
            int sampleCount = Mathf.CeilToInt(duration * AudioSampleRate);
            float[] samples = new float[sampleCount];
            System.Random random = new System.Random(1193 + (int)surface * 97 + variant * 31 + (landing ? 701 : 0));
            float filteredNoise = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)AudioSampleRate;
                float normalized = i / (float)Mathf.Max(1, sampleCount - 1);
                float fadeIn = Mathf.Clamp01(t / 0.0025f);
                float fadeOut = Mathf.Clamp01((1f - normalized) / 0.08f);
                float noise = (float)(random.NextDouble() * 2d - 1d);
                filteredNoise = Mathf.Lerp(filteredNoise, noise, surface == FootstepSurfaceKind.Terrain ? 0.16f : 0.42f);
                float bodyFrequency = landing ? 62f : 92f + variant * 7f;
                float body = Mathf.Sin(t * Mathf.PI * 2f * bodyFrequency) * Mathf.Exp(-t * (landing ? 18f : 29f));
                float value;
                switch (surface)
                {
                    case FootstepSurfaceKind.Metal:
                        float ring = Mathf.Sin(t * Mathf.PI * 2f * (landing ? 510f : 720f + variant * 80f))
                            * Mathf.Exp(-t * (landing ? 15f : 21f));
                        float overtone = Mathf.Sin(t * Mathf.PI * 2f * (1280f + variant * 110f))
                            * Mathf.Exp(-t * 31f);
                        value = body * 0.42f + ring * 0.38f + overtone * 0.12f + noise * Mathf.Exp(-t * 72f) * 0.2f;
                        break;
                    case FootstepSurfaceKind.Terrain:
                        float crunchEnvelope = Mathf.Exp(-t * (landing ? 12f : 20f));
                        value = body * 0.42f + filteredNoise * crunchEnvelope * 0.44f
                            + noise * Mathf.Exp(-t * 48f) * 0.08f;
                        break;
                    default:
                        float grit = filteredNoise * Mathf.Exp(-t * (landing ? 24f : 36f));
                        value = body * 0.64f + grit * 0.23f + noise * Mathf.Exp(-t * 85f) * 0.12f;
                        break;
                }

                samples[i] = Mathf.Clamp(value * fadeIn * fadeOut * 0.78f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(
                $"NR Panda {(landing ? "Landing" : "Step")} {surface} {variant + 1}",
                sampleCount,
                1,
                AudioSampleRate,
                false);
            clip.hideFlags = HideFlags.HideAndDontSave;
            clip.SetData(samples, 0);
            return clip;
        }

        private void ResetDiagnostics()
        {
            ObservedFootstepCount = 0;
            ObservedLandingCount = 0;
            HasObservedLeftFoot = false;
            HasObservedRightFoot = false;
            HasObservedRunStep = false;
            LastSurfaceKind = FootstepSurfaceKind.Concrete;
            LastFootstepIntensity = 0f;
            LastLandingIntensity = 0f;
            LastLandingDirection = Vector2.zero;
            HasObservedDirectionalLandingFeedback = false;
            hasLastPlantEvent = false;
            peakDownwardSpeed = 0f;
            wasGrounded = !hasGroundedParameter || animator.GetBool(GroundedHash);
        }
    }
}
