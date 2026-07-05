using System;
using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class EnergyWeapon : MonoBehaviour
    {
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private Transform muzzle;
        [SerializeField] private GameObject muzzleFlashPrefab;
        [SerializeField] private float fireRate = 4f;
        [SerializeField] private float projectileSpeed = 30f;
        [SerializeField] private float damage = 18f;
        [SerializeField] private float hipFireSpreadDegrees = 3.8f;
        [SerializeField] private float aimedSpreadDegrees = 0.45f;
        [SerializeField] private float maxHipFireAngleFromForward = 82f;
        [SerializeField] private float maxAimedAngleFromForward = 88f;

        public event Action Fired;

        private float nextFireTime;
        private NeonBlasterStats currentStats;
        private bool hasAppliedStats;
        private bool isCharging;
        private float chargeStartTime;
        private WeaponLoadout loadout;
        private BlasterAudioFeedback audioFeedback;
        private float nextDryFireFeedbackTime;
        private int lastAnnouncedChargeMultiplier = 1;

        public Projectile ProjectilePrefab => projectilePrefab;
        public Transform Muzzle => muzzle;
        public float FireRate => fireRate;
        public float ProjectileSpeed => projectileSpeed;
        public float Damage => damage;
        public NeonBlasterStats CurrentStats => hasAppliedStats ? currentStats : NeonBlasterBalance.GetStats(LootRarity.Common);
        public bool IsCharging => isCharging;
        public float CurrentChargeSeconds => isCharging ? Mathf.Clamp(Time.time - chargeStartTime, 0f, 3f) : 0f;
        public int CurrentChargedDamageMultiplier => CurrentStats.GetAffordableChargedDamageMultiplier(CurrentChargeSeconds, CurrentMagazineAmmo);
        public LootRarity LastFireRarity { get; private set; } = LootRarity.Common;
        public int LastFireDamageMultiplier { get; private set; } = 1;
        public int LastFireAmmoCost { get; private set; } = 1;
        public float LastFireTime { get; private set; }
        public int CurrentMagazineAmmo
        {
            get
            {
                EnsureLoadout();
                return loadout != null && loadout.HasWeapon ? loadout.CurrentMagazineAmmo : int.MaxValue;
            }
        }

        private void Update()
        {
            if (GetComponent<LocalPlayerMarker>() == null)
            {
                return;
            }

            if (GameplayCursorLock.IsGameplayInputBlocked)
            {
                isCharging = false;
                StopChargeAudio();
                return;
            }

            TryAutoReloadIfEmpty();

            if (GameInput.ReloadDown && !ShouldReserveReloadInputForLoot())
            {
                TryReload();
            }

            NeonBlasterStats stats = CurrentStats;
            if (stats.ChargedShotEnabled)
            {
                UpdateChargedInput(stats);
                return;
            }

            if (GameInput.FireHeld)
            {
                TryFireFromCamera(1);
            }
        }

        public void Configure(Projectile projectile, Transform muzzleTransform, GameObject flashPrefab)
        {
            projectilePrefab = projectile;
            muzzle = muzzleTransform;
            muzzleFlashPrefab = flashPrefab;
            EnsureLoadout();
        }

        public void ApplyStats(NeonBlasterStats stats)
        {
            currentStats = stats;
            hasAppliedStats = true;
            fireRate = stats.FireRate;
            projectileSpeed = stats.ProjectileSpeed;
            damage = stats.Damage;
            hipFireSpreadDegrees = stats.HipFireSpreadDegrees;
            aimedSpreadDegrees = stats.AimedSpreadDegrees;
        }

        public bool TryFireAt(Vector3 targetPoint, float spreadDegrees)
        {
            return TryFireAt(targetPoint, spreadDegrees, 1);
        }

        public bool TryFireAt(Vector3 targetPoint, float spreadDegrees, int damageMultiplier)
        {
            int resolvedMultiplier = ResolveAffordableDamageMultiplier(damageMultiplier);
            if (!CanFire(resolvedMultiplier))
            {
                if (TryAutoReloadIfEmpty())
                {
                    resolvedMultiplier = ResolveAffordableDamageMultiplier(damageMultiplier);
                }

                if (!CanFire(resolvedMultiplier))
                {
                    if (!HasMagazineAmmo(GetAmmoCost(resolvedMultiplier)))
                    {
                        PlayDryFireFeedback();
                    }

                    return false;
                }
            }

            Transform firePoint = muzzle != null ? muzzle : transform;
            Vector3 fireDirection = targetPoint - firePoint.position;
            if (fireDirection.sqrMagnitude <= 0.01f)
            {
                return false;
            }

            fireDirection.Normalize();
            fireDirection = ApplySpread(fireDirection, spreadDegrees);
            return Fire(firePoint, fireDirection, resolvedMultiplier);
        }

        private void UpdateChargedInput(NeonBlasterStats stats)
        {
            if (GameInput.FireDown)
            {
                if (!HasMagazineAmmo())
                {
                    if (!TryAutoReloadIfEmpty())
                    {
                        PlayDryFireFeedback();
                        StopChargeAudio();
                        return;
                    }
                }

                isCharging = true;
                chargeStartTime = Time.time;
                lastAnnouncedChargeMultiplier = 1;
            }

            if (isCharging)
            {
                int currentMultiplier = CurrentChargedDamageMultiplier;
                EnsureAudioFeedback();
                if (audioFeedback != null)
                {
                    audioFeedback.SetChargeState(true, CurrentStats.Rarity, CurrentChargeSeconds, currentMultiplier);
                    if (currentMultiplier >= 4 && currentMultiplier != lastAnnouncedChargeMultiplier)
                    {
                        lastAnnouncedChargeMultiplier = currentMultiplier;
                        audioFeedback.PlayChargeTierReady(CurrentStats.Rarity, currentMultiplier);
                        PlayLocalChargeTierImpulse(currentMultiplier);
                    }
                }
            }

            if (!isCharging || !GameInput.FireUp)
            {
                return;
            }

            float chargeSeconds = Time.time - chargeStartTime;
            int damageMultiplier = ResolveAffordableDamageMultiplier(stats.GetChargedDamageMultiplier(chargeSeconds));
            isCharging = false;
            lastAnnouncedChargeMultiplier = 1;
            StopChargeAudio();
            TryFireFromCamera(damageMultiplier);
        }

        private bool TryFireFromCamera(int damageMultiplier)
        {
            int resolvedMultiplier = ResolveAffordableDamageMultiplier(damageMultiplier);
            if (!CanFire(resolvedMultiplier))
            {
                if (TryAutoReloadIfEmpty())
                {
                    resolvedMultiplier = ResolveAffordableDamageMultiplier(damageMultiplier);
                }

                if (!CanFire(resolvedMultiplier))
                {
                    if (!HasMagazineAmmo(GetAmmoCost(resolvedMultiplier)))
                    {
                        PlayDryFireFeedback();
                    }

                    return false;
                }
            }

            Transform firePoint = muzzle != null ? muzzle : transform;
            Vector3 fireDirection = ResolveFireDirection(firePoint);
            return Fire(firePoint, fireDirection, resolvedMultiplier);
        }

        private bool CanFire(int damageMultiplier)
        {
            return Time.time >= nextFireTime && projectilePrefab != null && HasMagazineAmmo(GetAmmoCost(damageMultiplier));
        }

        private bool Fire(Transform firePoint, Vector3 fireDirection, int damageMultiplier)
        {
            if (fireDirection.sqrMagnitude <= 0.01f)
            {
                return false;
            }

            int ammoCost = GetAmmoCost(damageMultiplier);
            if (!TryConsumeAmmo(ammoCost))
            {
                PlayDryFireFeedback();
                return false;
            }

            nextFireTime = Time.time + 1f / Mathf.Max(0.01f, fireRate);
            fireDirection.Normalize();
            Quaternion fireRotation = Quaternion.LookRotation(fireDirection);
            Projectile projectile = Instantiate(projectilePrefab, firePoint.position, fireRotation);
            int visualMultiplier = Mathf.Max(1, damageMultiplier);
            LootRarity visualRarity = CurrentStats.Rarity;
            LastFireRarity = visualRarity;
            LastFireDamageMultiplier = visualMultiplier;
            LastFireAmmoCost = ammoCost;
            LastFireTime = Time.time;
            projectile.ConfigureVisuals(visualRarity, visualMultiplier);
            projectile.Launch(fireDirection, projectileSpeed, damage * visualMultiplier, gameObject);
            EnsureAudioFeedback();
            if (audioFeedback != null)
            {
                audioFeedback.PlayFire(visualRarity, visualMultiplier);
            }

            PlayLocalCameraFireImpulse(visualRarity, visualMultiplier);

            if (muzzleFlashPrefab != null)
            {
                GameObject muzzleFlash = Instantiate(muzzleFlashPrefab, firePoint.position, fireRotation);
                MuzzleFlash flashVisual = muzzleFlash.GetComponent<MuzzleFlash>();
                if (flashVisual != null)
                {
                    flashVisual.Configure(visualRarity, visualMultiplier);
                }
            }

            Fired?.Invoke();
            TryAutoReloadIfEmpty();
            return true;
        }

        private void PlayDryFireFeedback()
        {
            if (GetComponent<LocalPlayerMarker>() == null || Time.time < nextDryFireFeedbackTime)
            {
                return;
            }

            nextDryFireFeedbackTime = Time.time + 0.24f;
            EnsureAudioFeedback();
            if (audioFeedback != null)
            {
                audioFeedback.PlayDryFire(CurrentStats.Rarity);
            }

            ThirdPersonCameraRig cameraRig = ResolveLocalCameraRig();
            if (cameraRig != null)
            {
                cameraRig.AddWeaponImpulse(0.16f, 0.08f);
            }
        }

        private void OnDisable()
        {
            StopChargeAudio();
        }

        private void EnsureLoadout()
        {
            if (loadout == null)
            {
                loadout = GetComponent<WeaponLoadout>();
            }
        }

        private void EnsureAudioFeedback()
        {
            if (audioFeedback == null)
            {
                audioFeedback = BlasterAudioFeedback.Ensure(gameObject);
            }
        }

        private void StopChargeAudio()
        {
            lastAnnouncedChargeMultiplier = 1;
            if (audioFeedback == null)
            {
                audioFeedback = GetComponent<BlasterAudioFeedback>();
            }

            if (audioFeedback != null)
            {
                audioFeedback.SetChargeState(false, CurrentStats.Rarity, 0f, 1);
            }
        }

        private int ResolveAffordableDamageMultiplier(int requestedMultiplier)
        {
            int desiredMultiplier = Mathf.Max(1, requestedMultiplier);
            NeonBlasterStats stats = CurrentStats;
            if (!stats.ChargedShotEnabled)
            {
                return 1;
            }

            if (desiredMultiplier >= 12 && CurrentMagazineAmmo >= 12)
            {
                return 12;
            }

            if (desiredMultiplier >= 8 && CurrentMagazineAmmo >= 8)
            {
                return 8;
            }

            if (desiredMultiplier >= 4 && CurrentMagazineAmmo >= 4)
            {
                return 4;
            }

            return CurrentMagazineAmmo >= 1 ? 1 : 0;
        }

        private static int GetAmmoCost(int damageMultiplier)
        {
            return Mathf.Max(1, damageMultiplier);
        }

        private bool HasMagazineAmmo()
        {
            return HasMagazineAmmo(1);
        }

        private bool HasMagazineAmmo(int ammoCost)
        {
            EnsureLoadout();
            if (loadout == null || !loadout.HasWeapon)
            {
                return true;
            }

            return loadout.CanConsumeRounds(ammoCost);
        }

        private bool TryConsumeAmmo(int ammoCost)
        {
            EnsureLoadout();
            if (loadout == null || !loadout.HasWeapon)
            {
                return true;
            }

            return loadout.TryConsumeRounds(ammoCost);
        }

        private void TryReload()
        {
            EnsureLoadout();
            if (loadout != null)
            {
                loadout.TryReload();
            }
        }

        private bool TryAutoReloadIfEmpty()
        {
            EnsureLoadout();
            if (loadout == null
                || !loadout.HasWeapon
                || loadout.CurrentMagazineAmmo > 0
                || loadout.ReserveAmmo <= 0)
            {
                return false;
            }

            isCharging = false;
            StopChargeAudio();
            return loadout.TryReload();
        }

        private void PlayLocalCameraFireImpulse(LootRarity rarity, int damageMultiplier)
        {
            if (GetComponent<LocalPlayerMarker>() == null)
            {
                return;
            }

            ThirdPersonCameraRig cameraRig = ResolveLocalCameraRig();
            if (cameraRig == null)
            {
                return;
            }

            float charge = Mathf.Clamp01((Mathf.Max(1, damageMultiplier) - 1f) / 11f);
            float rarityWeight = GetRarityFeedbackWeight(rarity);
            cameraRig.AddWeaponImpulse(Mathf.Lerp(0.18f + rarityWeight * 0.05f, 0.62f, charge), Mathf.Lerp(0.08f, 0.16f, charge));
        }

        private void PlayLocalChargeTierImpulse(int damageMultiplier)
        {
            if (GetComponent<LocalPlayerMarker>() == null)
            {
                return;
            }

            ThirdPersonCameraRig cameraRig = ResolveLocalCameraRig();
            if (cameraRig == null)
            {
                return;
            }

            float charge = Mathf.Clamp01((Mathf.Max(1, damageMultiplier) - 1f) / 11f);
            cameraRig.AddWeaponImpulse(Mathf.Lerp(0.08f, 0.22f, charge), 0.075f);
        }

        private static ThirdPersonCameraRig ResolveLocalCameraRig()
        {
            Camera mainCamera = Camera.main;
            return mainCamera != null ? mainCamera.GetComponent<ThirdPersonCameraRig>() : null;
        }

        private static float GetRarityFeedbackWeight(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Legendary:
                    return 1f;
                case LootRarity.Epic:
                    return 0.72f;
                case LootRarity.Rare:
                    return 0.46f;
                default:
                    return 0.24f;
            }
        }

        private bool ShouldReserveReloadInputForLoot()
        {
            PickupInteractor pickupInteractor = GetComponent<PickupInteractor>();
            return pickupInteractor != null && pickupInteractor.HasFocusedLoot && GameInput.InteractDown;
        }

        private Vector3 ResolveFireDirection(Transform firePoint)
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return firePoint.forward;
            }

            Ray aimRay = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Vector3 aimPoint = aimRay.origin + aimRay.direction * 80f;
            RaycastHit[] hits = Physics.RaycastAll(aimRay, 120f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                aimPoint = hit.point;
                break;
            }

            Vector3 direction = (aimPoint - firePoint.position).normalized;
            ThirdPersonMotor motor = GetComponent<ThirdPersonMotor>();
            bool isAiming = motor != null && motor.IsAiming;
            direction = ClampDirectionToWeaponArc(direction, isAiming ? maxAimedAngleFromForward : maxHipFireAngleFromForward);
            float spread = isAiming ? aimedSpreadDegrees : hipFireSpreadDegrees;
            CharacterGameplayProfile profile = GetComponent<CharacterGameplayProfile>();
            if (profile != null)
            {
                CharacterController controller = GetComponent<CharacterController>();
                bool isMoving = controller != null && controller.velocity.sqrMagnitude > 0.18f;
                spread *= profile.ResolveAimSpreadMultiplier(isAiming, isMoving);
            }

            return ApplySpread(direction, spread);
        }

        private Vector3 ClampDirectionToWeaponArc(Vector3 direction, float maxAngleFromForward)
        {
            Vector3 forward = transform.forward;
            forward.y = 0f;
            Vector3 horizontalDirection = direction;
            horizontalDirection.y = 0f;
            if (forward.sqrMagnitude <= 0.01f || horizontalDirection.sqrMagnitude <= 0.01f)
            {
                return direction;
            }

            forward.Normalize();
            horizontalDirection.Normalize();
            float angle = Vector3.Angle(forward, horizontalDirection);
            if (angle <= maxAngleFromForward)
            {
                return direction;
            }

            Vector3 clampedHorizontal = Vector3.RotateTowards(
                forward,
                horizontalDirection,
                maxAngleFromForward * Mathf.Deg2Rad,
                0f).normalized;
            float horizontalMagnitude = new Vector2(direction.x, direction.z).magnitude;
            return (clampedHorizontal * horizontalMagnitude + Vector3.up * direction.y).normalized;
        }

        private static Vector3 ApplySpread(Vector3 direction, float spreadDegrees)
        {
            if (spreadDegrees <= 0.01f)
            {
                return direction;
            }

            Quaternion aimRotation = Quaternion.LookRotation(direction);
            Quaternion spreadRotation = Quaternion.Euler(
                UnityEngine.Random.Range(-spreadDegrees, spreadDegrees),
                UnityEngine.Random.Range(-spreadDegrees, spreadDegrees),
                0f);
            return aimRotation * spreadRotation * Vector3.forward;
        }
    }
}
