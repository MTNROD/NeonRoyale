using System;

namespace NeonRoyale.Combat
{
    public static class CombatFeedbackEvents
    {
        public readonly struct HitFeedback
        {
            public HitFeedback(float damage, LootRarity rarity, int damageMultiplier)
                : this(damage, rarity, damageMultiplier, string.Empty, false)
            {
            }

            public HitFeedback(float damage, LootRarity rarity, int damageMultiplier, string hitZoneLabel, bool isCriticalHit)
            {
                Damage = damage;
                Rarity = rarity;
                DamageMultiplier = damageMultiplier;
                HitZoneLabel = hitZoneLabel ?? string.Empty;
                IsCriticalHit = isCriticalHit;
            }

            public float Damage { get; }
            public LootRarity Rarity { get; }
            public int DamageMultiplier { get; }
            public string HitZoneLabel { get; }
            public bool IsCriticalHit { get; }
        }

        public readonly struct EliminationFeedback
        {
            public EliminationFeedback(string targetName, float damage, LootRarity rarity, int damageMultiplier)
                : this(targetName, damage, rarity, damageMultiplier, string.Empty, false)
            {
            }

            public EliminationFeedback(string targetName, float damage, LootRarity rarity, int damageMultiplier, string hitZoneLabel, bool isCriticalHit)
            {
                TargetName = targetName;
                Damage = damage;
                Rarity = rarity;
                DamageMultiplier = damageMultiplier;
                HitZoneLabel = hitZoneLabel ?? string.Empty;
                IsCriticalHit = isCriticalHit;
            }

            public string TargetName { get; }
            public float Damage { get; }
            public LootRarity Rarity { get; }
            public int DamageMultiplier { get; }
            public string HitZoneLabel { get; }
            public bool IsCriticalHit { get; }
        }

        public readonly struct WeaponEquipFeedback
        {
            public WeaponEquipFeedback(
                LootRarity rarity,
                LootRarity previousRarity,
                bool hadPreviousWeapon,
                int magazineAmmo,
                int reserveAmmo)
            {
                Rarity = rarity;
                PreviousRarity = previousRarity;
                HadPreviousWeapon = hadPreviousWeapon;
                MagazineAmmo = magazineAmmo;
                ReserveAmmo = reserveAmmo;
            }

            public LootRarity Rarity { get; }
            public LootRarity PreviousRarity { get; }
            public bool HadPreviousWeapon { get; }
            public int MagazineAmmo { get; }
            public int ReserveAmmo { get; }
            public bool IsUpgrade => HadPreviousWeapon && (int)Rarity > (int)PreviousRarity;
            public bool IsEmergencyDowngrade => HadPreviousWeapon && (int)Rarity < (int)PreviousRarity;
        }

        public readonly struct ReloadFeedback
        {
            public ReloadFeedback(
                bool success,
                string message,
                LootRarity rarity,
                int loaded,
                int magazineAmmo,
                int maxMagazineAmmo,
                int reserveAmmo)
            {
                Success = success;
                Message = message;
                Rarity = rarity;
                Loaded = loaded;
                MagazineAmmo = magazineAmmo;
                MaxMagazineAmmo = maxMagazineAmmo;
                ReserveAmmo = reserveAmmo;
            }

            public bool Success { get; }
            public string Message { get; }
            public LootRarity Rarity { get; }
            public int Loaded { get; }
            public int MagazineAmmo { get; }
            public int MaxMagazineAmmo { get; }
            public int ReserveAmmo { get; }
        }

        public readonly struct AmmoPickupFeedback
        {
            public AmmoPickupFeedback(
                bool success,
                string message,
                int accepted,
                int stackRemaining,
                int reserveAmmo,
                int maxReserveAmmo)
            {
                Success = success;
                Message = message;
                Accepted = accepted;
                StackRemaining = stackRemaining;
                ReserveAmmo = reserveAmmo;
                MaxReserveAmmo = maxReserveAmmo;
            }

            public bool Success { get; }
            public string Message { get; }
            public int Accepted { get; }
            public int StackRemaining { get; }
            public int ReserveAmmo { get; }
            public int MaxReserveAmmo { get; }
        }

        public static event Action HitConfirmed;
        public static event Action<HitFeedback> HitConfirmedDetailed;
        public static event Action<EliminationFeedback> EliminationConfirmed;
        public static event Action<WeaponEquipFeedback> WeaponEquipped;
        public static event Action<ReloadFeedback> Reloaded;
        public static event Action<AmmoPickupFeedback> AmmoPickedUp;

        public static void RaiseHitConfirmed()
        {
            HitConfirmed?.Invoke();
        }

        public static void RaiseHitConfirmed(float damage, LootRarity rarity, int damageMultiplier)
        {
            HitConfirmedDetailed?.Invoke(new HitFeedback(damage, rarity, damageMultiplier));
            HitConfirmed?.Invoke();
        }

        public static void RaiseHitConfirmed(float damage, LootRarity rarity, int damageMultiplier, string hitZoneLabel, bool isCriticalHit)
        {
            HitConfirmedDetailed?.Invoke(new HitFeedback(damage, rarity, damageMultiplier, hitZoneLabel, isCriticalHit));
            HitConfirmed?.Invoke();
        }

        public static void RaiseEliminationConfirmed(string targetName, float damage, LootRarity rarity, int damageMultiplier)
        {
            EliminationConfirmed?.Invoke(new EliminationFeedback(targetName, damage, rarity, damageMultiplier));
        }

        public static void RaiseEliminationConfirmed(string targetName, float damage, LootRarity rarity, int damageMultiplier, string hitZoneLabel, bool isCriticalHit)
        {
            EliminationConfirmed?.Invoke(new EliminationFeedback(targetName, damage, rarity, damageMultiplier, hitZoneLabel, isCriticalHit));
        }

        public static void RaiseWeaponEquipped(
            LootRarity rarity,
            LootRarity previousRarity,
            bool hadPreviousWeapon,
            int magazineAmmo,
            int reserveAmmo)
        {
            WeaponEquipped?.Invoke(new WeaponEquipFeedback(rarity, previousRarity, hadPreviousWeapon, magazineAmmo, reserveAmmo));
        }

        public static void RaiseReloaded(
            bool success,
            string message,
            LootRarity rarity,
            int loaded,
            int magazineAmmo,
            int maxMagazineAmmo,
            int reserveAmmo)
        {
            Reloaded?.Invoke(new ReloadFeedback(success, message, rarity, loaded, magazineAmmo, maxMagazineAmmo, reserveAmmo));
        }

        public static void RaiseAmmoPickedUp(
            bool success,
            string message,
            int accepted,
            int stackRemaining,
            int reserveAmmo,
            int maxReserveAmmo)
        {
            AmmoPickedUp?.Invoke(new AmmoPickupFeedback(success, message, accepted, stackRemaining, reserveAmmo, maxReserveAmmo));
        }
    }
}
