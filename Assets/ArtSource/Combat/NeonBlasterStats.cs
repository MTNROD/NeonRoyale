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
            int burstSize,
            float burstShotInterval,
            float burstRecovery,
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
            BurstSize = Mathf.Max(1, burstSize);
            BurstShotInterval = Mathf.Max(0.01f, burstShotInterval);
            BurstRecovery = Mathf.Max(0.01f, burstRecovery);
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
        public int BurstSize { get; }
        public float BurstShotInterval { get; }
        public float BurstRecovery { get; }
        public float ProjectileSpeed { get; }
        public float HipFireSpreadDegrees { get; }
        public float AimedSpreadDegrees { get; }
        public bool ChargedShotEnabled { get; }
        public string IconResourcePath { get; }
        public string DisplayName => "Neon Blaster";
        public string IconCode => "NBL";
        public Sprite IconSprite => Resources.Load<Sprite>(IconResourcePath);
        public float SustainedShotsPerSecond
        {
            get
            {
                if (BurstSize <= 1)
                {
                    return FireRate;
                }

                float cycle = BurstShotInterval * (BurstSize - 1) + BurstRecovery;
                return cycle > 0.01f ? BurstSize / cycle : FireRate;
            }
        }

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
                        8.5f,
                        4.3f,
                        3,
                        0.078f,
                        0.35f,
                        72f,
                        3.6f,
                        0.48f,
                        false,
                        "Items/Icons/Blaster/NR_Icon_Blaster_Rare");
                case LootRarity.Epic:
                    return new NeonBlasterStats(
                        rarity,
                        30,
                        9f,
                        4.5f,
                        3,
                        0.072f,
                        0.32f,
                        76f,
                        3.25f,
                        0.42f,
                        false,
                        "Items/Icons/Blaster/NR_Icon_Blaster_Epic");
                case LootRarity.Legendary:
                    return new NeonBlasterStats(
                        rarity,
                        35,
                        9f,
                        3.8f,
                        1,
                        0.07f,
                        0.28f,
                        80f,
                        3.1f,
                        0.38f,
                        true,
                        "Items/Icons/Blaster/NR_Icon_Blaster_Legendary");
                default:
                    return new NeonBlasterStats(
                        LootRarity.Common,
                        20,
                        8f,
                        4.1f,
                        3,
                        0.085f,
                        0.38f,
                        68f,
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
                " / cadencia " + stats.SustainedShotsPerSecond.ToString("0.0") + " disp/s.";

            if (stats.BurstSize > 1)
            {
                description += " Rafaga x" + stats.BurstSize + ".";
            }

            if (stats.ChargedShotEnabled)
            {
                description += " Mantener disparo carga x4, x8 o x12.";
            }

            return description;
        }
    }
}
