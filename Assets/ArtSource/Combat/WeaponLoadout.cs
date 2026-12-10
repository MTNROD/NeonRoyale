using System;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class WeaponLoadout : MonoBehaviour
    {
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Transform muzzle;
        [SerializeField] private GameObject muzzleFlashPrefab;
        [SerializeField] private GameObject equippedVisual;
        [SerializeField] private bool startsArmed;
        [SerializeField] private LootRarity startingRarity = LootRarity.Common;
        [SerializeField] private int maxReserveAmmo = BlasterAmmoDefinition.MaxReserveAmmo;

        private EnergyWeapon weapon;
        private WeaponVisualController visualController;
        private int currentMagazineAmmo;
        private int reserveAmmo;

        public event Action AmmoChanged;

        public bool HasWeapon { get; private set; }
        public Projectile ProjectilePrefab => projectilePrefab;
        public Transform Muzzle => muzzle;
        public GameObject MuzzleFlashPrefab => muzzleFlashPrefab;
        public LootRarity CurrentRarity => CurrentStats.Rarity;
        public NeonBlasterStats CurrentStats { get; private set; }
        public Sprite CurrentIcon => HasWeapon ? CurrentStats.IconSprite : null;
        public string CurrentDisplayName => CurrentStats.DisplayName;
        public string CurrentDescription => NeonBlasterBalance.GetDescription(CurrentStats);
        public int CurrentMagazineAmmo => currentMagazineAmmo;
        public int ReserveAmmo => reserveAmmo;
        public int MaxMagazineAmmo => CurrentStats.MagazineSize;
        public int MaxReserveAmmo => Mathf.Max(1, maxReserveAmmo);
        public bool HasAmmoInMagazine => HasWeapon && currentMagazineAmmo > 0;
        public bool HasReserveAmmo => reserveAmmo > 0;
        public bool CanAddReserveAmmo => reserveAmmo < MaxReserveAmmo;
        public int AmmoStackUsedSlots => reserveAmmo > 0 ? 1 : 0;
        public bool IsOutOfAllAmmo => HasWeapon && currentMagazineAmmo <= 0 && reserveAmmo <= 0;

        private void Awake()
        {
            CurrentStats = NeonBlasterBalance.GetStats(startingRarity);
            weapon = GetComponent<EnergyWeapon>();
            visualController = GetComponent<WeaponVisualController>();
            if (visualController == null)
            {
                visualController = gameObject.AddComponent<WeaponVisualController>();
            }

            ResolveEquippedVisualReference();
            visualController.Configure(equippedVisual);

            if (startsArmed)
            {
                GrantWeapon(projectilePrefab, muzzleFlashPrefab, startingRarity);
                return;
            }

            if (weapon != null)
            {
                weapon.enabled = false;
            }

            SetVisualActive(false);
        }

        public void Configure(Projectile projectile, Transform muzzleTransform, GameObject flashPrefab, GameObject visual)
        {
            projectilePrefab = projectile;
            muzzle = muzzleTransform;
            muzzleFlashPrefab = flashPrefab;
            equippedVisual = visual;
            if (visualController != null)
            {
                visualController.Configure(equippedVisual);
            }

            SetVisualActive(HasWeapon);
        }

        public void ClearWeapon(bool clearReserveAmmo = false)
        {
            if (weapon == null)
            {
                weapon = GetComponent<EnergyWeapon>();
            }

            if (weapon != null)
            {
                weapon.CancelReload();
            }

            HasWeapon = false;
            currentMagazineAmmo = 0;
            CurrentStats = NeonBlasterBalance.GetStats(startingRarity);
            if (clearReserveAmmo)
            {
                reserveAmmo = 0;
            }

            if (weapon == null)
            {
                weapon = GetComponent<EnergyWeapon>();
            }

            if (weapon != null)
            {
                weapon.enabled = false;
            }

            SetVisualActive(false);
            AmmoChanged?.Invoke();
        }

        public bool GrantWeapon(Projectile projectileOverride, GameObject flashOverride)
        {
            return GrantWeapon(projectileOverride, flashOverride, LootRarity.Common);
        }

        public bool GrantWeapon(Projectile projectileOverride, GameObject flashOverride, LootRarity rarity)
        {
            NeonBlasterStats stats = NeonBlasterBalance.GetStats(rarity);
            return GrantWeapon(projectileOverride, flashOverride, rarity, stats.MagazineSize);
        }

        public bool GrantWeapon(Projectile projectileOverride, GameObject flashOverride, LootRarity rarity, int magazineAmmo)
        {
            bool hadPreviousWeapon = HasWeapon;
            LootRarity previousRarity = hadPreviousWeapon ? CurrentRarity : rarity;
            if (projectileOverride != null)
            {
                projectilePrefab = projectileOverride;
            }

            if (flashOverride != null)
            {
                muzzleFlashPrefab = flashOverride;
            }

            if (projectilePrefab == null)
            {
                return false;
            }

            CurrentStats = NeonBlasterBalance.GetStats(rarity);
            currentMagazineAmmo = Mathf.Clamp(magazineAmmo, 0, CurrentStats.MagazineSize);
            HasWeapon = true;
            ResolveEquippedVisualReference(true);
            weapon = GetComponent<EnergyWeapon>();
            if (weapon == null)
            {
                weapon = gameObject.AddComponent<EnergyWeapon>();
            }

            weapon.CancelReload();
            weapon.Configure(projectilePrefab, muzzle, muzzleFlashPrefab);
            weapon.ApplyStats(CurrentStats);
            weapon.enabled = true;
            SetVisualActive(true);
            if (visualController != null)
            {
                visualController.Configure(equippedVisual);
                visualController.ForceShow(CurrentStats.Rarity);
                visualController.PlayEquipPulse();
            }

            AmmoChanged?.Invoke();
            if (IsLocalPlayerLoadout())
            {
                CombatFeedbackEvents.RaiseWeaponEquipped(
                    CurrentStats.Rarity,
                    previousRarity,
                    hadPreviousWeapon,
                    currentMagazineAmmo,
                    reserveAmmo);
            }

            return true;
        }

        public bool TryConsumeRound()
        {
            return TryConsumeRounds(1);
        }

        public bool CanConsumeRounds(int amount)
        {
            int rounds = Mathf.Max(1, amount);
            return HasWeapon && currentMagazineAmmo >= rounds;
        }

        public bool TryConsumeRounds(int amount)
        {
            int rounds = Mathf.Max(1, amount);
            if (!CanConsumeRounds(rounds))
            {
                return false;
            }

            currentMagazineAmmo -= rounds;
            AmmoChanged?.Invoke();
            return true;
        }

        public int AddReserveAmmo(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            int accepted = Mathf.Min(amount, MaxReserveAmmo - reserveAmmo);
            if (accepted <= 0)
            {
                return 0;
            }

            reserveAmmo += accepted;
            AmmoChanged?.Invoke();
            return accepted;
        }

        public bool TryReload()
        {
            if (weapon == null)
            {
                weapon = GetComponent<EnergyWeapon>();
            }

            if (weapon != null && weapon.isActiveAndEnabled)
            {
                return weapon.TryStartReload();
            }

            CanStartReload(true);
            return false;
        }

        internal bool CanStartReload(bool raiseFailureFeedback)
        {
            if (!HasWeapon)
            {
                if (raiseFailureFeedback)
                {
                    RaiseReloadFeedback(false, "SIN ARMA", 0);
                }

                return false;
            }

            if (currentMagazineAmmo >= MaxMagazineAmmo)
            {
                if (raiseFailureFeedback)
                {
                    RaiseReloadFeedback(false, "CARGADOR LLENO", 0);
                }

                return false;
            }

            if (reserveAmmo <= 0)
            {
                if (raiseFailureFeedback)
                {
                    RaiseReloadFeedback(false, "RESERVA VACIA", 0);
                }

                return false;
            }

            return true;
        }

        internal bool TryCommitReload(out int loaded)
        {
            loaded = 0;
            if (!CanStartReload(false))
            {
                return false;
            }

            int needed = MaxMagazineAmmo - currentMagazineAmmo;
            loaded = Mathf.Min(needed, reserveAmmo);
            currentMagazineAmmo += loaded;
            reserveAmmo -= loaded;
            AmmoChanged?.Invoke();
            RaiseReloadFeedback(true, "RECARGADA", loaded);
            if (visualController != null)
            {
                visualController.PlayReloadPulse(loaded);
            }

            PlayLocalReloadCameraImpulse(loaded);

            return loaded > 0;
        }

        public bool CanReplaceWith(LootRarity pickupRarity)
        {
            return true;
        }

        private void RaiseReloadFeedback(bool success, string message, int loaded)
        {
            if (!IsLocalPlayerLoadout())
            {
                return;
            }

            CombatFeedbackEvents.RaiseReloaded(
                success,
                message,
                CurrentRarity,
                loaded,
                currentMagazineAmmo,
                MaxMagazineAmmo,
                reserveAmmo);
        }

        private bool IsLocalPlayerLoadout()
        {
            return GetComponent<LocalPlayerMarker>() != null;
        }

        private void PlayLocalReloadCameraImpulse(int loadedRounds)
        {
            if (!IsLocalPlayerLoadout())
            {
                return;
            }

            Camera mainCamera = Camera.main;
            ThirdPersonCameraRig cameraRig = mainCamera != null ? mainCamera.GetComponent<ThirdPersonCameraRig>() : null;
            if (cameraRig == null)
            {
                return;
            }

            float loadedWeight = Mathf.Clamp01(loadedRounds / 12f);
            cameraRig.AddWeaponImpulse(Mathf.Lerp(0.12f, 0.28f, loadedWeight), 0.12f);
        }

        private void SetVisualActive(bool active)
        {
            ResolveEquippedVisualReference(active);
            if (equippedVisual != null)
            {
                equippedVisual.SetActive(active);
            }
        }

        private void ResolveEquippedVisualReference()
        {
            ResolveEquippedVisualReference(false);
        }

        private void ResolveEquippedVisualReference(bool createIfMissing)
        {
            if (equippedVisual != null)
            {
                return;
            }

            Transform foundVisual = transform.Find(WeaponVisualController.EquippedVisualName);
            if (foundVisual == null)
            {
                if (!createIfMissing)
                {
                    return;
                }

                if (visualController == null)
                {
                    visualController = GetComponent<WeaponVisualController>();
                    if (visualController == null)
                    {
                        visualController = gameObject.AddComponent<WeaponVisualController>();
                    }
                }

                equippedVisual = visualController.EnsureWeaponRoot();
            }
            else
            {
                equippedVisual = foundVisual.gameObject;
            }

            if (visualController != null)
            {
                visualController.Configure(equippedVisual);
            }
        }
    }
}
