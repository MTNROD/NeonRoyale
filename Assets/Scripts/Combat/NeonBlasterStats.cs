using UnityEngine;

namespace NeonRoyale.Combat
{
    public struct NeonBlasterStats
    {
        public NeonBlasterStats(
            LootRarity rarity,
            int magazineSize,
            float damage,
            float fireRate,
            float projectileSpeed,
            float hipFireSpreadDegrees,
            float aimedSpreadDegrees,
            bool chargedShotEnabled,
            string iconResourcePath)
        {
            Rarity = rarity;
            MagazineSize = magazineSize;
            Damage = damage;
            FireRate = fireRate;
            ProjectileSpeed = projectileSpeed;
            HipFireSpreadDegrees = hipFireSpreadDegrees;
            AimedSpreadDegrees = aimedSpreadDegrees;
            ChargedShotEnabled = chargedShotEnabled;
            IconResourcePath = iconResourcePath;
        }

        public LootRarity Rarity { get; }
        public int MagazineSize { get; }
        public float Damage { get; }
        public float FireRate { get; }
        public float ProjectileSpeed { get; }
        public float HipFireSpreadDegrees { get; }
        public float AimedSpreadDegrees { get; }
        public bool ChargedShotEnabled { get; }
        public string IconResourcePath { get; }
        public string DisplayName => "Neon Blaster";
        public string IconCode => "NBL";
        public Sprite IconSprite => Resources.Load<Sprite>(IconResourcePath);

        public int GetChargedDamageMultiplier(float chargeSeconds)
        {
            if (!ChargedShotEnabled)
            {
                return 1;
            }

            if (chargeSeconds >= 3f)
            {
                return 12;
            }

            if (chargeSeconds >= 2f)
            {
                return 8;
            }

            if (chargeSeconds >= 1f)
            {
                return 4;
            }

            return 1;
        }

        public int GetAffordableChargedDamageMultiplier(float chargeSeconds, int magazineAmmo)
        {
            int desiredMultiplier = GetChargedDamageMultiplier(chargeSeconds);
            if (!ChargedShotEnabled)
            {
                return magazineAmmo >= 1 ? 1 : 0;
            }

            if (desiredMultiplier >= 12 && magazineAmmo >= 12)
            {
                return 12;
            }

            if (desiredMultiplier >= 8 && magazineAmmo >= 8)
            {
                return 8;
            }

            if (desiredMultiplier >= 4 && magazineAmmo >= 4)
            {
                return 4;
            }

            return magazineAmmo >= 1 ? 1 : 0;
        }
    }

    public static class NeonBlasterBalance
    {
        public static NeonBlasterStats GetStats(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Rare:
                    return new NeonBlasterStats(
                        rarity,
                        25,
                        16f,
                        3.85f,
                        31f,
                        3.6f,
                        0.48f,
                        false,
                        "Items/Icons/Blaster/NR_Icon_Blaster_Rare");
                case LootRarity.Epic:
                    return new NeonBlasterStats(
                        rarity,
                        30,
                        17f,
                        4f,
                        32f,
                        3.25f,
                        0.42f,
                        false,
                        "Items/Icons/Blaster/NR_Icon_Blaster_Epic");
                case LootRarity.Legendary:
                    return new NeonBlasterStats(
                        rarity,
                        35,
                        16f,
                        3.8f,
                        33f,
                        3.1f,
                        0.38f,
                        true,
                        "Items/Icons/Blaster/NR_Icon_Blaster_Legendary");
                default:
                    return new NeonBlasterStats(
                        LootRarity.Common,
                        20,
                        15f,
                        3.7f,
                        30f,
                        4f,
                        0.55f,
                        false,
                        "Items/Icons/Blaster/NR_Icon_Blaster_Common");
            }
        }

        public static string GetDescription(NeonBlasterStats stats)
        {
            string description = "Dano " + Mathf.RoundToInt(stats.Damage) +
                " / cargador " + stats.MagazineSize +
                " / cadencia " + stats.FireRate.ToString("0.0") + " disp/s.";

            if (stats.ChargedShotEnabled)
            {
                description += " Mantener disparo carga x4, x8 o x12.";
            }

            return description;
        }
    }
}
