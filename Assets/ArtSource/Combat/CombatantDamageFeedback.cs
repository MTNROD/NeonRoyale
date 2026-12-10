using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SimpleHealth))]
    public sealed class CombatantDamageFeedback : MonoBehaviour
    {
        private const int SampleRate = 44100;

        [SerializeField] private bool enableBodyImpactAudio = true;
        [SerializeField] private bool enableLocalCameraImpulse = true;
        [SerializeField, Range(0f, 1f)] private float lightImpactVolume = 0.34f;
        [SerializeField, Range(0f, 1f)] private float heavyImpactVolume = 0.52f;
        [SerializeField, Range(0f, 1f)] private float eliminationImpactVolume = 0.68f;
        [SerializeField] private float audioMinDistance = 1.2f;
        [SerializeField] private float audioMaxDistance = 22f;

        private static AudioClip lightImpactClip;
        private static AudioClip heavyImpactClip;
        private static AudioClip eliminationImpactClip;

        private SimpleHealth health;
        private CharacterBodyPhysics bodyPhysics;
        private AudioSource impactAudioSource;

        public bool BodyImpactAudioEnabled => enableBodyImpactAudio;
        public bool LocalCameraImpulseEnabled => enableLocalCameraImpulse;
        public int ObservedFeedbackCount { get; private set; }
        public bool HasObservedHeavyFeedback { get; private set; }
        public bool HasObservedEliminationFeedback { get; private set; }
        public float LastFeedbackSeverity { get; private set; }
        public string LastDirectionLabel { get; private set; } = "NONE";
        public bool HasRuntimeAudioSource => impactAudioSource != null;
        public bool LastLocalCameraImpulseApplied { get; private set; }

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            ResetDiagnostics();
            if (health != null)
            {
                health.DamagedWithContext -= HandleDamaged;
                health.DamagedWithContext += HandleDamaged;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.DamagedWithContext -= HandleDamaged;
            }
        }

        public void Configure(bool useBodyImpactAudio = true, bool useLocalCameraImpulse = true)
        {
            enableBodyImpactAudio = useBodyImpactAudio;
            enableLocalCameraImpulse = useLocalCameraImpulse;
            ResolveReferences();
        }

        private void HandleDamaged(SimpleHealth damagedHealth, DamageEvent damageEvent)
        {
            if (damagedHealth == null || damagedHealth != health || damageEvent.AppliedDamage <= 0f)
            {
                return;
            }

            bool eliminated = !damagedHealth.IsAlive;
            float severity = ResolveSeverity(damageEvent, eliminated);
            bool heavy = eliminated
                || damageEvent.IsCriticalHit
                || damageEvent.DamageMultiplier >= 4
                || damageEvent.AppliedDamage >= damagedHealth.MaxHealth * 0.18f;

            ObservedFeedbackCount++;
            HasObservedHeavyFeedback |= heavy;
            HasObservedEliminationFeedback |= eliminated;
            LastFeedbackSeverity = severity;
            LastDirectionLabel = ResolveDirectionLabel(damageEvent);
            LastLocalCameraImpulseApplied = false;

            if (enableBodyImpactAudio)
            {
                PlayBodyImpact(heavy, eliminated, severity);
            }

            if (enableLocalCameraImpulse && GetComponent<LocalPlayerMarker>() != null)
            {
                ThirdPersonCameraRig cameraRig = ResolveLocalCameraRig();
                if (cameraRig != null)
                {
                    cameraRig.AddDamageImpulse(damageEvent.ImpactDirection, severity, eliminated);
                    LastLocalCameraImpulseApplied = true;
                }
            }
        }

        private float ResolveSeverity(DamageEvent damageEvent, bool eliminated)
        {
            if (eliminated)
            {
                return 1f;
            }

            float healthWeight = health != null && health.MaxHealth > 0f
                ? Mathf.Clamp01(damageEvent.AppliedDamage / health.MaxHealth * 3.2f)
                : 0f;
            float chargeWeight = Mathf.Clamp01((Mathf.Max(1, damageEvent.DamageMultiplier) - 1f) / 11f);
            float criticalWeight = damageEvent.IsCriticalHit ? 0.72f : 0f;
            float massResponse = bodyPhysics != null
                ? Mathf.Clamp(Mathf.Sqrt(100f / bodyPhysics.GameplayMass), 0.82f, 1.12f)
                : 1f;
            return Mathf.Clamp01(Mathf.Max(0.16f, healthWeight, chargeWeight * 0.92f, criticalWeight) * massResponse);
        }

        private void PlayBodyImpact(bool heavy, bool eliminated, float severity)
        {
            EnsureAudioSource();
            if (impactAudioSource == null)
            {
                return;
            }

            AudioClip clip = eliminated
                ? GetEliminationImpactClip()
                : heavy ? GetHeavyImpactClip() : GetLightImpactClip();
            float volume = eliminated
                ? eliminationImpactVolume
                : heavy ? heavyImpactVolume : lightImpactVolume;
            float massPitch = bodyPhysics != null
                ? Mathf.Clamp(Mathf.Sqrt(100f / bodyPhysics.GameplayMass), 0.86f, 1.08f)
                : 1f;
            impactAudioSource.pitch = Mathf.Lerp(1.04f, 0.91f, severity) * massPitch;
            impactAudioSource.PlayOneShot(clip, volume * Mathf.Lerp(0.78f, 1f, severity));
        }

        private void EnsureAudioSource()
        {
            if (impactAudioSource == null)
            {
                impactAudioSource = gameObject.AddComponent<AudioSource>();
                impactAudioSource.playOnAwake = false;
                impactAudioSource.loop = false;
                impactAudioSource.dopplerLevel = 0f;
                impactAudioSource.rolloffMode = AudioRolloffMode.Linear;
            }

            bool isLocalPlayer = GetComponent<LocalPlayerMarker>() != null;
            impactAudioSource.spatialBlend = isLocalPlayer ? 0.18f : 1f;
            impactAudioSource.minDistance = Mathf.Max(0.1f, audioMinDistance);
            impactAudioSource.maxDistance = Mathf.Max(impactAudioSource.minDistance + 0.1f, audioMaxDistance);
        }

        private ThirdPersonCameraRig ResolveLocalCameraRig()
        {
            Camera mainCamera = Camera.main;
            ThirdPersonCameraRig cameraRig = mainCamera != null
                ? mainCamera.GetComponent<ThirdPersonCameraRig>()
                : null;
            return cameraRig != null ? cameraRig : FindAnyObjectByType<ThirdPersonCameraRig>();
        }

        private string ResolveDirectionLabel(DamageEvent damageEvent)
        {
            Vector3 sourceDirection = damageEvent.HasImpactDirection
                ? -damageEvent.ImpactDirection
                : damageEvent.Source != null
                    ? damageEvent.Source.transform.position - transform.position
                    : transform.forward;
            sourceDirection.y = 0f;
            if (sourceDirection.sqrMagnitude <= 0.0001f)
            {
                return "FRONT";
            }

            Vector3 local = transform.InverseTransformDirection(sourceDirection.normalized);
            if (Mathf.Abs(local.x) > Mathf.Abs(local.z))
            {
                return local.x >= 0f ? "RIGHT" : "LEFT";
            }

            return local.z >= 0f ? "FRONT" : "BACK";
        }

        private void ResolveReferences()
        {
            health ??= GetComponent<SimpleHealth>();
            bodyPhysics ??= GetComponent<CharacterBodyPhysics>();
        }

        private void ResetDiagnostics()
        {
            ObservedFeedbackCount = 0;
            HasObservedHeavyFeedback = false;
            HasObservedEliminationFeedback = false;
            LastFeedbackSeverity = 0f;
            LastDirectionLabel = "NONE";
            LastLocalCameraImpulseApplied = false;
        }

        private static AudioClip GetLightImpactClip()
        {
            lightImpactClip ??= CreateImpactClip("NR_BodyImpact_Light", 0.14f, 118f, 62f, 0.12f);
            return lightImpactClip;
        }

        private static AudioClip GetHeavyImpactClip()
        {
            heavyImpactClip ??= CreateImpactClip("NR_BodyImpact_Heavy", 0.23f, 96f, 42f, 0.20f);
            return heavyImpactClip;
        }

        private static AudioClip GetEliminationImpactClip()
        {
            eliminationImpactClip ??= CreateImpactClip("NR_BodyImpact_Elimination", 0.38f, 82f, 31f, 0.24f);
            return eliminationImpactClip;
        }

        private static AudioClip CreateImpactClip(string clipName, float duration, float startFrequency, float endFrequency, float noiseAmount)
        {
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            float phase = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Exp(-t * 8.5f) * Mathf.Sin(Mathf.Clamp01(t * 8f) * Mathf.PI * 0.5f);
                float frequency = Mathf.Lerp(startFrequency, endFrequency, 1f - Mathf.Pow(1f - t, 2f));
                phase += frequency / SampleRate;
                float body = Mathf.Sin(phase * Mathf.PI * 2f) * 0.58f;
                float snapEnvelope = Mathf.Exp(-t * 34f);
                float noise = (Hash01(i * 37 + clipName.Length * 53) * 2f - 1f) * noiseAmount * snapEnvelope;
                data[i] = Mathf.Clamp((body * envelope) + noise, -0.9f, 0.9f);
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Hash01(int value)
        {
            float x = Mathf.Sin(value * 12.9898f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }
    }
}
