using System.Collections.Generic;
using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public static class CharacterAbilityAudioFeedback
    {
        private const int SampleRate = 44100;
        private static readonly Dictionary<int, AudioClip> ClipCache = new Dictionary<int, AudioClip>();

        public static void PlayActivation(GameObject owner, CharacterAbilityRole role)
        {
            if (owner == null)
            {
                return;
            }

            AudioClip clip = GetClip(role);
            if (clip == null)
            {
                return;
            }

            GameObject audioObject = new GameObject("Character Ability Activation Audio");
            audioObject.transform.position = owner.transform.position + Vector3.up * 1.15f;
            AudioSource source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = owner.GetComponent<LocalPlayerMarker>() != null ? 0.24f : 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4f;
            source.maxDistance = 46f;
            source.dopplerLevel = 0.08f;
            source.pitch = Random.Range(0.97f, 1.04f);
            source.PlayOneShot(clip, GetRoleVolume(role));
            Object.Destroy(audioObject, clip.length + 0.2f);
        }

        private static AudioClip GetClip(CharacterAbilityRole role)
        {
            int key = (int)role;
            if (ClipCache.TryGetValue(key, out AudioClip clip) && clip != null)
            {
                return clip;
            }

            switch (role)
            {
                case CharacterAbilityRole.Infiltrator:
                    clip = CreateGlitchClip(role);
                    break;
                case CharacterAbilityRole.Tank:
                    clip = CreateStompClip(role);
                    break;
                case CharacterAbilityRole.Speedster:
                    clip = CreateDashClip(role);
                    break;
                case CharacterAbilityRole.Attacker:
                    clip = CreateFrenzyClip(role);
                    break;
                case CharacterAbilityRole.Defender:
                    clip = CreateShieldClip(role);
                    break;
                default:
                    clip = CreateZenClip(role);
                    break;
            }

            ClipCache[key] = clip;
            return clip;
        }

        private static AudioClip CreateZenClip(CharacterAbilityRole role)
        {
            const float duration = 0.48f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * Mathf.Exp(-t * 1.15f);
                float sweep = Mathf.Lerp(360f, 620f, 1f - Mathf.Pow(1f - t, 2f));
                float tone = Mathf.Sin(sweep * Mathf.PI * 2f * i / SampleRate) * 0.28f;
                tone += Mathf.Sin(sweep * 1.5f * Mathf.PI * 2f * i / SampleRate) * 0.11f;
                data[i] = Mathf.Clamp(tone * envelope, -0.62f, 0.62f);
            }

            return CreateClip("NR_Ability_ZenPulse", data);
        }

        private static AudioClip CreateGlitchClip(CharacterAbilityRole role)
        {
            const float duration = 0.36f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float gate = Mathf.Floor(t * 32f) % 2f == 0f ? 1f : 0.38f;
                float envelope = Mathf.Exp(-t * 2.2f) * gate;
                float stepped = Mathf.Floor(Mathf.Lerp(9f, 22f, t)) / 22f;
                float frequency = Mathf.Lerp(520f, 980f, stepped);
                float tone = Mathf.Sin(frequency * Mathf.PI * 2f * i / SampleRate) * 0.24f;
                float bit = (Hash01(i * 23 + 17) * 2f - 1f) * 0.13f;
                data[i] = Mathf.Clamp((tone + bit) * envelope, -0.72f, 0.72f);
            }

            return CreateClip("NR_Ability_HoloInterference", data);
        }

        private static AudioClip CreateStompClip(CharacterAbilityRole role)
        {
            const float duration = 0.52f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float thump = Mathf.Exp(-t * 8.5f);
                float low = Mathf.Sin(Mathf.Lerp(110f, 52f, t) * Mathf.PI * 2f * i / SampleRate) * 0.46f * thump;
                float crack = (Hash01(i * 31 + 91) * 2f - 1f) * Mathf.Exp(-Mathf.Abs(t - 0.055f) * 44f) * 0.26f;
                float tail = Mathf.Sin(190f * Mathf.PI * 2f * i / SampleRate) * Mathf.Exp(-t * 3.5f) * 0.08f;
                data[i] = Mathf.Clamp(low + crack + tail, -0.85f, 0.85f);
            }

            return CreateClip("NR_Ability_NeonStomp", data);
        }

        private static AudioClip CreateDashClip(CharacterAbilityRole role)
        {
            const float duration = 0.34f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Sin(Mathf.Clamp01(t * 2.4f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 3.2f);
                float sweep = Mathf.Lerp(360f, 1380f, 1f - Mathf.Pow(1f - t, 3f));
                float tone = Mathf.Sin(sweep * Mathf.PI * 2f * i / SampleRate) * 0.24f;
                float air = (Hash01(i * 19 + 41) * 2f - 1f) * Mathf.Lerp(0.08f, 0.22f, t);
                data[i] = Mathf.Clamp((tone + air) * envelope, -0.74f, 0.74f);
            }

            return CreateClip("NR_Ability_GlideBurst", data);
        }

        private static AudioClip CreateFrenzyClip(CharacterAbilityRole role)
        {
            const float duration = 0.44f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Sin(Mathf.Clamp01(t * 3.2f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 2.8f);
                float growl = Mathf.Sin(Mathf.Lerp(180f, 340f, Mathf.PingPong(t * 2f, 1f)) * Mathf.PI * 2f * i / SampleRate) * 0.3f;
                float bite = Mathf.Sin(720f * Mathf.PI * 2f * i / SampleRate) * Mathf.Exp(-Mathf.Abs(t - 0.16f) * 24f) * 0.18f;
                float grit = (Hash01(i * 37 + 11) * 2f - 1f) * 0.12f;
                data[i] = Mathf.Clamp((growl + bite + grit) * envelope, -0.78f, 0.78f);
            }

            return CreateClip("NR_Ability_HuntFrenzy", data);
        }

        private static AudioClip CreateShieldClip(CharacterAbilityRole role)
        {
            const float duration = 0.5f;
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleCount;
                float envelope = Mathf.Sin(Mathf.Clamp01(t * 2f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 1.6f);
                float tone = Mathf.Sin(Mathf.Lerp(300f, 210f, t) * Mathf.PI * 2f * i / SampleRate) * 0.26f;
                tone += Mathf.Sin(520f * Mathf.PI * 2f * i / SampleRate) * 0.09f;
                float lockClick = (Hash01(i * 13 + 7) * 2f - 1f) * Mathf.Exp(-Mathf.Abs(t - 0.09f) * 72f) * 0.18f;
                data[i] = Mathf.Clamp((tone + lockClick) * envelope, -0.68f, 0.68f);
            }

            return CreateClip("NR_Ability_TacticalShell", data);
        }

        private static AudioClip CreateClip(string clipName, float[] data)
        {
            AudioClip clip = AudioClip.Create(clipName, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float GetRoleVolume(CharacterAbilityRole role)
        {
            switch (role)
            {
                case CharacterAbilityRole.Tank:
                    return 0.78f;
                case CharacterAbilityRole.Attacker:
                    return 0.68f;
                case CharacterAbilityRole.Speedster:
                    return 0.58f;
                default:
                    return 0.62f;
            }
        }

        private static float Hash01(int value)
        {
            float x = Mathf.Sin(value * 12.9898f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }
    }
}
