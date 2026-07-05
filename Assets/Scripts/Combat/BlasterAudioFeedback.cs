using System.Collections.Generic;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class BlasterAudioFeedback : MonoBehaviour
    {
        private const int SampleRate = 44100;
        private const float ImpactLifetimePadding = 0.18f;
        private static readonly Dictionary<int, AudioClip> ClipCache = new Dictionary<int, AudioClip>();

        private AudioSource oneShotSource;
        private AudioSource chargeSource;
        private bool chargeTargetActive;
        private float chargeSeconds;
        private int chargeMultiplier = 1;
        private LootRarity chargeRarity = LootRarity.Legendary;
        private float chargeVolume;

        public static BlasterAudioFeedback Ensure(GameObject target)
        {
            if (target == null)
            {
                return null;
            }

            BlasterAudioFeedback feedback = target.GetComponent<BlasterAudioFeedback>();
            if (feedback == null)
            {
                feedback = target.AddComponent<BlasterAudioFeedback>();
            }

            feedback.EnsureSources();
            return feedback;
        }

        public static void PlayImpactAt(Vector3 position, LootRarity rarity, int damageMultiplier)
        {
            AudioClip clip = GetClip(BlasterAudioKind.Impact, rarity, damageMultiplier);
            if (clip == null)
            {
                return;
            }

            GameObject audioObject = new GameObject("Neon Blaster Impact Audio");
            audioObject.transform.position = position;
            AudioSource source = audioObject.AddComponent<AudioSource>();
            ConfigureSpatialSource(source, 0.85f, 4f, 48f);
            source.pitch = Random.Range(0.94f, 1.06f);
            source.PlayOneShot(clip, GetImpactVolume(rarity, damageMultiplier));
            Destroy(audioObject, clip.length + ImpactLifetimePadding);
        }

        public static void PlayPickupAt(Vector3 position, LootRarity rarity)
        {
            AudioClip clip = GetClip(BlasterAudioKind.Pickup, rarity, 1);
            if (clip == null)
            {
                return;
            }

            GameObject audioObject = new GameObject("Neon Blaster Pickup Audio");
            audioObject.transform.position = position;
            AudioSource source = audioObject.AddComponent<AudioSource>();
            ConfigureSpatialSource(source, 0.72f, 5f, 42f);
            source.pitch = Random.Range(0.97f, 1.06f);
            source.PlayOneShot(clip, GetPickupVolume(rarity));
            Destroy(audioObject, clip.length + ImpactLifetimePadding);
        }

        public static void PlayAmmoPickupAt(Vector3 position)
        {
            AudioClip clip = GetClip(BlasterAudioKind.AmmoPickup, LootRarity.Common, 1);
            if (clip == null)
            {
                return;
            }

            GameObject audioObject = new GameObject("Neon Blaster Ammo Pickup Audio");
            audioObject.transform.position = position;
            AudioSource source = audioObject.AddComponent<AudioSource>();
            ConfigureSpatialSource(source, 0.62f, 4f, 36f);
            source.pitch = Random.Range(0.98f, 1.07f);
            source.PlayOneShot(clip, 0.52f);
            Destroy(audioObject, clip.length + ImpactLifetimePadding);
        }

        public void PlayFire(LootRarity rarity, int damageMultiplier)
        {
            EnsureSources();
            AudioClip clip = GetClip(BlasterAudioKind.Fire, rarity, damageMultiplier);
            if (clip == null || oneShotSource == null)
            {
                return;
            }

            float charge = Mathf.Clamp01((Mathf.Max(1, damageMultiplier) - 1f) / 11f);
            oneShotSource.pitch = Random.Range(0.97f, 1.04f) - charge * 0.04f;
            oneShotSource.PlayOneShot(clip, Mathf.Lerp(0.72f, 1f, charge) * GetRarityVolume(rarity));
        }

        public void PlayReload(LootRarity rarity)
        {
            EnsureSources();
            AudioClip clip = GetClip(BlasterAudioKind.Reload, rarity, 1);
            if (clip == null || oneShotSource == null)
            {
                return;
            }

            oneShotSource.pitch = Random.Range(0.96f, 1.08f);
            oneShotSource.PlayOneShot(clip, 0.62f * GetRarityVolume(rarity));
        }

        public void PlayChargeTierReady(LootRarity rarity, int damageMultiplier)
        {
            EnsureSources();
            AudioClip clip = GetClip(BlasterAudioKind.ChargeTierReady, rarity, damageMultiplier);
            if (clip == null || oneShotSource == null)
            {
                return;
            }

            float charge = Mathf.Clamp01((Mathf.Max(1, damageMultiplier) - 1f) / 11f);
            oneShotSource.pitch = Mathf.Lerp(0.98f, 1.12f, charge);
            oneShotSource.PlayOneShot(clip, Mathf.Lerp(0.36f, 0.62f, charge) * GetRarityVolume(rarity));
        }

        public void PlayDryFire(LootRarity rarity)
        {
            EnsureSources();
            AudioClip clip = GetClip(BlasterAudioKind.DryFire, rarity, 1);
            if (clip == null || oneShotSource == null)
            {
                return;
            }

            oneShotSource.pitch = Random.Range(0.94f, 1.03f);
            oneShotSource.PlayOneShot(clip, 0.42f * GetRarityVolume(rarity));
        }

        public void PlayPickup(LootRarity rarity)
        {
            EnsureSources();
            AudioClip clip = GetClip(BlasterAudioKind.Pickup, rarity, 1);
            if (clip == null || oneShotSource == null)
            {
                return;
            }

            oneShotSource.pitch = Random.Range(0.98f, 1.05f);
            oneShotSource.PlayOneShot(clip, GetPickupVolume(rarity));
        }

        public void SetChargeState(bool active, LootRarity rarity, float seconds, int damageMultiplier)
        {
            EnsureSources();
            chargeTargetActive = active;
            chargeRarity = rarity;
            chargeSeconds = Mathf.Clamp(seconds, 0f, 3f);
            chargeMultiplier = Mathf.Max(1, damageMultiplier);

            if (active && chargeSource != null)
            {
                AudioClip clip = GetClip(BlasterAudioKind.ChargeLoop, rarity, 1);
                if (chargeSource.clip != clip)
                {
                    chargeSource.clip = clip;
                }

                chargeSource.loop = true;
                if (!chargeSource.isPlaying)
                {
                    chargeSource.Play();
                }
            }
        }

        private void Awake()
        {
            EnsureSources();
        }

        private void OnDisable()
        {
            chargeTargetActive = false;
            chargeVolume = 0f;
            if (chargeSource != null)
            {
                chargeSource.Stop();
            }
        }

        private void Update()
        {
            if (chargeSource == null)
            {
                return;
            }

            float progress = Mathf.Clamp01(chargeSeconds / 3f);
            float tier = chargeMultiplier >= 12 ? 1f : chargeMultiplier >= 8 ? 0.74f : chargeMultiplier >= 4 ? 0.46f : progress * 0.34f;
            float targetVolume = chargeTargetActive ? Mathf.Lerp(0.12f, 0.56f, tier) * GetRarityVolume(chargeRarity) : 0f;
            chargeVolume = Mathf.MoveTowards(chargeVolume, targetVolume, Time.deltaTime * 1.9f);
            chargeSource.volume = chargeVolume;
            chargeSource.pitch = Mathf.Lerp(0.78f, 1.45f, progress) + tier * 0.18f;

            if (!chargeTargetActive && chargeVolume <= 0.01f && chargeSource.isPlaying)
            {
                chargeSource.Stop();
            }
        }

        private void EnsureSources()
        {
            if (oneShotSource == null)
            {
                oneShotSource = gameObject.AddComponent<AudioSource>();
                ConfigureAttachedSource(oneShotSource, 0.8f);
            }

            if (chargeSource == null)
            {
                chargeSource = gameObject.AddComponent<AudioSource>();
                ConfigureAttachedSource(chargeSource, 0.55f);
                chargeSource.loop = true;
            }
        }

        private void ConfigureAttachedSource(AudioSource source, float baseVolume)
        {
            source.playOnAwake = false;
            source.volume = baseVolume;
            source.spatialBlend = GetComponent<LocalPlayerMarker>() != null ? 0.35f : 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = 56f;
            source.dopplerLevel = 0.15f;
        }

        private static void ConfigureSpatialSource(AudioSource source, float baseVolume, float minDistance, float maxDistance)
        {
            source.playOnAwake = false;
            source.volume = baseVolume;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0.08f;
        }

        private static AudioClip GetClip(BlasterAudioKind kind, LootRarity rarity, int damageMultiplier)
        {
            int chargeTier = damageMultiplier >= 12 ? 12 : damageMultiplier >= 8 ? 8 : damageMultiplier >= 4 ? 4 : 1;
            int key = ((int)kind * 1000) + ((int)rarity * 100) + chargeTier;
            if (ClipCache.TryGetValue(key, out AudioClip clip) && clip != null)
            {
                return clip;
            }

            switch (kind)
            {
                case BlasterAudioKind.Fire:
                    clip = CreateFireClip(rarity, chargeTier);
                    break;
                case BlasterAudioKind.ChargeLoop:
                    clip = CreateChargeLoopClip(rarity);
                    break;
                case BlasterAudioKind.Impact:
                    clip = CreateImpactClip(rarity, chargeTier);
                    break;
                case BlasterAudioKind.Reload:
                    clip = CreateReloadClip(rarity);
                    break;
                case BlasterAudioKind.ChargeTierReady:
                    clip = CreateChargeTierReadyClip(rarity, chargeTier);
                    break;
                case BlasterAudioKind.DryFire:
                    clip = CreateDryFireClip(rarity);
                    break;
                case BlasterAudioKind.Pickup:
                    clip = CreatePickupClip(rarity);
                    break;
                case BlasterAudioKind.AmmoPickup:
                    clip = CreateAmmoPickupClip();
                    break;
            }

            ClipCache[key] = clip;
            return clip;
        }

        private static AudioClip CreateFireClip(LootRarity rarity, int damageMultiplier)
        {
            float charge = Mathf.Clamp01((damageMultiplier - 1f) / 11f);
            float duration = Mathf.Lerp(0.105f, 0.235f, charge);
            float baseTone = GetRarityTone(rarity);
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            float phase = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Exp(-t * Mathf.Lerp(10.5f, 6.3f, charge)) * Mathf.Sin(Mathf.Clamp01(t * 12f) * Mathf.PI * 0.5f);
                float frequency = Mathf.Lerp(baseTone * Mathf.Lerp(3.2f, 2.2f, charge), baseTone * Mathf.Lerp(0.62f, 0.38f, charge), t);
                phase += frequency / SampleRate;
                float tone = Mathf.Sin(phase * Mathf.PI * 2f) + Mathf.Sin(phase * Mathf.PI * 4.06f) * 0.36f;
                float noise = (Hash01(i * 17 + (int)rarity * 73) * 2f - 1f) * Mathf.Lerp(0.08f, 0.18f, charge);
                data[i] = Mathf.Clamp((tone * 0.36f + noise) * envelope, -1f, 1f);
            }

            return CreateClip("NR_Blaster_Fire_" + rarity + "_" + damageMultiplier, data);
        }

        private static AudioClip CreateChargeLoopClip(LootRarity rarity)
        {
            const float duration = 0.72f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            float baseTone = GetRarityTone(rarity) * 0.26f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float loop = Mathf.Sin(t * Mathf.PI * 2f) * 0.08f;
                float tone = Mathf.Sin((baseTone + loop * 22f) * Mathf.PI * 2f * i / SampleRate) * 0.22f;
                tone += Mathf.Sin((baseTone * 1.51f) * Mathf.PI * 2f * i / SampleRate) * 0.12f;
                float shimmer = Mathf.Sin(t * Mathf.PI * 8f) * 0.025f;
                data[i] = Mathf.Clamp(tone + shimmer, -0.42f, 0.42f);
            }

            return CreateClip("NR_Blaster_ChargeLoop_" + rarity, data);
        }

        private static AudioClip CreateImpactClip(LootRarity rarity, int damageMultiplier)
        {
            float charge = Mathf.Clamp01((damageMultiplier - 1f) / 11f);
            float duration = Mathf.Lerp(0.15f, 0.31f, charge);
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            float baseTone = GetRarityTone(rarity);
            float phase = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Exp(-t * Mathf.Lerp(12f, 7f, charge));
                phase += Mathf.Lerp(baseTone * 1.2f, baseTone * 0.26f, t) / SampleRate;
                float pop = Mathf.Sin(phase * Mathf.PI * 2f) * 0.28f;
                float grit = (Hash01(i * 31 + (int)rarity * 97) * 2f - 1f) * Mathf.Lerp(0.14f, 0.26f, charge);
                data[i] = Mathf.Clamp((pop + grit) * envelope, -1f, 1f);
            }

            return CreateClip("NR_Blaster_Impact_" + rarity + "_" + damageMultiplier, data);
        }

        private static AudioClip CreateReloadClip(LootRarity rarity)
        {
            const float duration = 0.34f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            float baseTone = GetRarityTone(rarity);
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float clickA = Mathf.Exp(-Mathf.Abs(t - 0.08f) * 95f) * 0.34f;
                float clickB = Mathf.Exp(-Mathf.Abs(t - 0.24f) * 110f) * 0.28f;
                float humEnvelope = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.12f;
                float hum = Mathf.Sin(baseTone * 0.45f * Mathf.PI * 2f * i / SampleRate) * humEnvelope;
                float click = (clickA + clickB) * (Hash01(i * 13) * 2f - 1f);
                data[i] = Mathf.Clamp(hum + click, -0.75f, 0.75f);
            }

            return CreateClip("NR_Blaster_Reload_" + rarity, data);
        }

        private static AudioClip CreateChargeTierReadyClip(LootRarity rarity, int damageMultiplier)
        {
            float charge = Mathf.Clamp01((damageMultiplier - 1f) / 11f);
            float duration = Mathf.Lerp(0.16f, 0.28f, charge);
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            float baseTone = GetRarityTone(rarity) * Mathf.Lerp(1.25f, 1.65f, charge);
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Sin(Mathf.Clamp01(t * 2.8f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * Mathf.Lerp(7.2f, 4.8f, charge));
                float sweep = Mathf.Lerp(baseTone * 0.72f, baseTone * 1.48f, 1f - Mathf.Pow(1f - t, 2f));
                float tone = Mathf.Sin(sweep * Mathf.PI * 2f * i / SampleRate) * 0.28f;
                tone += Mathf.Sin(sweep * 1.5f * Mathf.PI * 2f * i / SampleRate) * 0.1f;
                float shimmer = (Hash01(i * 29 + damageMultiplier * 53) * 2f - 1f) * Mathf.Lerp(0.025f, 0.07f, charge);
                data[i] = Mathf.Clamp((tone + shimmer) * envelope, -0.68f, 0.68f);
            }

            return CreateClip("NR_Blaster_ChargeReady_" + rarity + "_" + damageMultiplier, data);
        }

        private static AudioClip CreateDryFireClip(LootRarity rarity)
        {
            const float duration = 0.12f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            float baseTone = GetRarityTone(rarity) * 0.18f;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float clickA = Mathf.Exp(-Mathf.Abs(t - 0.04f) * 135f) * 0.34f;
                float clickB = Mathf.Exp(-Mathf.Abs(t - 0.085f) * 165f) * 0.18f;
                float tick = (Hash01(i * 23 + (int)rarity * 41) * 2f - 1f) * (clickA + clickB);
                float hum = Mathf.Sin(baseTone * Mathf.PI * 2f * i / SampleRate) * Mathf.Exp(-t * 18f) * 0.05f;
                data[i] = Mathf.Clamp(tick + hum, -0.54f, 0.54f);
            }

            return CreateClip("NR_Blaster_DryFire_" + rarity, data);
        }

        private static AudioClip CreatePickupClip(LootRarity rarity)
        {
            const float duration = 0.42f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            float baseTone = GetRarityTone(rarity);
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * Mathf.Exp(-t * 1.5f);
                float toneA = Mathf.Sin(baseTone * 1.18f * Mathf.PI * 2f * i / SampleRate);
                float toneB = Mathf.Sin(baseTone * 1.72f * Mathf.PI * 2f * i / SampleRate) * 0.42f;
                data[i] = Mathf.Clamp((toneA + toneB) * envelope * 0.24f, -0.7f, 0.7f);
            }

            return CreateClip("NR_Blaster_Pickup_" + rarity, data);
        }

        private static AudioClip CreateAmmoPickupClip()
        {
            const float duration = 0.28f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float clickEnvelope = Mathf.Exp(-Mathf.Abs(t - 0.07f) * 120f) * 0.26f;
                float cellEnvelope = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * Mathf.Exp(-t * 3f);
                float tone = Mathf.Sin(880f * Mathf.PI * 2f * i / SampleRate) * 0.18f;
                tone += Mathf.Sin(1320f * Mathf.PI * 2f * i / SampleRate) * 0.08f;
                float click = (Hash01(i * 19) * 2f - 1f) * clickEnvelope;
                data[i] = Mathf.Clamp(tone * cellEnvelope + click, -0.6f, 0.6f);
            }

            return CreateClip("NR_Blaster_AmmoPickup", data);
        }

        private static AudioClip CreateClip(string clipName, float[] data)
        {
            AudioClip clip = AudioClip.Create(clipName, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float GetRarityTone(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Rare:
                    return 620f;
                case LootRarity.Epic:
                    return 735f;
                case LootRarity.Legendary:
                    return 840f;
                default:
                    return 540f;
            }
        }

        private static float GetRarityVolume(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Legendary:
                    return 0.92f;
                case LootRarity.Epic:
                    return 0.84f;
                case LootRarity.Rare:
                    return 0.78f;
                default:
                    return 0.72f;
            }
        }

        private static float GetImpactVolume(LootRarity rarity, int damageMultiplier)
        {
            float charge = Mathf.Clamp01((Mathf.Max(1, damageMultiplier) - 1f) / 11f);
            return Mathf.Lerp(0.52f, 0.92f, charge) * GetRarityVolume(rarity);
        }

        private static float GetPickupVolume(LootRarity rarity)
        {
            return 0.58f * GetRarityVolume(rarity);
        }

        private static float Hash01(int value)
        {
            float x = Mathf.Sin(value * 12.9898f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        private enum BlasterAudioKind
        {
            Fire,
            ChargeLoop,
            Impact,
            Reload,
            ChargeTierReady,
            DryFire,
            Pickup,
            AmmoPickup
        }
    }
}
