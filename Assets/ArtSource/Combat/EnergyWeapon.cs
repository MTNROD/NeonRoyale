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
        [SerializeField] private int burstSize = 3;
        [SerializeField] private float burstShotInterval = 0.08f;
        [SerializeField] private float burstRecovery = 0.35f;
        [SerializeField] private float projectileSpeed = 70f;
        [SerializeField] private float damage = 8f;
        [SerializeField] private float hipFireSpreadDegrees = 3.8f;
        [SerializeField] private float aimedSpreadDegrees = 0.45f;
        [SerializeField] private float maxHipFireAngleFromForward = 82f;
        [SerializeField] private float maxAimedAngleFromForward = 88f;

        [Header("Reload")]
        [SerializeField, Min(0.35f)] private float reloadDuration = 1.55f;
        [SerializeField, Range(0.2f, 0.9f)] private float reloadCommitNormalizedTime = 0.68f;

        public event Action Fired;
        public event Action ReloadStarted;
        public event Action ReloadCommitted;
        public event Action ReloadFinished;
        public event Action ReloadCancelled;

        private float nextFireTime;
        private NeonBlasterStats currentStats;
        private bool hasAppliedStats;
        private bool isCharging;
        private float chargeStartTime;
        private WeaponLoadout loadout;
        private BlasterAudioFeedback audioFeedback;
        private float nextDryFireFeedbackTime;
        private int lastAnnouncedChargeMultiplier = 1;
        private int burstShotsRemaining;
        private float lastBurstShotTime;
        private float reloadStartedAt;
        private bool reloadAmmoCommitted;

        public Projectile ProjectilePrefab => projectilePrefab;
        public Transform Muzzle => muzzle;
        public float FireRate => fireRate;
        public int BurstSize => burstSize;
        public float BurstShotInterval => burstShotInterval;
        public float BurstRecovery => burstRecovery;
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
        public bool IsReloading { get; private set; }
        public float ReloadDuration => Mathf.Max(0.35f, reloadDuration);
        public float ReloadCommitNormalizedTime => Mathf.Clamp(reloadCommitNormalizedTime, 0.2f, 0.9f);
        public float ReloadProgress => IsReloading
            ? Mathf.Clamp01((Time.time - reloadStartedAt) / ReloadDuration)
            : 0f;
        public bool ReloadAmmoCommitted => reloadAmmoCommitted;
        public int LastReloadedRounds { get; private set; }
        public float LastReloadCommitTime { get; private set; } = float.NegativeInfinity;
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
            UpdateReload();

            if (GetComponent<LocalPlayerMarker>() == null)
            {
                return;
            }

            if (GameplayCursorLock.IsGameplayInputBlocked)
            {
                isCharging = false;
                CancelPendingBurst();
                StopChargeAudio();
                return;
            }

            TryAutoReloadIfEmpty();
            if (IsReloading)
            {
                isCharging = false;
                CancelPendingBurst();
                StopChargeAudio();
                return;
            }

            if (GameInput.ReloadDown && !ShouldReserveReloadInputForLoot())
            {
                TryStartReload();
                if (IsReloading)
                {
                    return;
                }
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
                return;
            }

            CancelPendingBurst();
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
            if (hasAppliedStats && AreSameStats(currentStats, stats))
            {
                return;
            }

            currentStats = stats;
            hasAppliedStats = true;
            fireRate = stats.FireRate;
            burstSize = stats.BurstSize;
            burstShotInterval = stats.BurstShotInterval;
            burstRecovery = stats.BurstRecovery;
            projectileSpeed = stats.ProjectileSpeed;
            damage = stats.Damage;
            hipFireSpreadDegrees = stats.HipFireSpreadDegrees;
            aimedSpreadDegrees = stats.AimedSpreadDegrees;
            CancelPendingBurst();
        }

        public bool TryStartReload(bool automatic = false)
        {
            if (IsReloading)
            {
                return false;
            }

            EnsureLoadout();
            if (loadout == null || !loadout.CanStartReload(!automatic))
            {
                return false;
            }

            isCharging = false;
            StopChargeAudio();
            CancelPendingBurst();
            IsReloading = true;
            reloadAmmoCommitted = false;
            LastReloadedRounds = 0;
            reloadStartedAt = Time.time;
            nextFireTime = Mathf.Max(nextFireTime, reloadStartedAt + ReloadDuration);

            EnsureAudioFeedback();
            if (audioFeedback != null)
            {
                audioFeedback.PlayReload(CurrentStats.Rarity);
            }

            ReloadStarted?.Invoke();
            return true;
        }

        public void CancelReload()
        {
            if (!IsReloading)
            {
                return;
            }

            IsReloading = false;
            reloadAmmoCommitted = false;
            LastReloadedRounds = 0;
            ReloadCancelled?.Invoke();
        }

        private static bool AreSameStats(NeonBlasterStats first, NeonBlasterStats second)
        {
            return first.Rarity == second.Rarity
                && first.MagazineSize == second.MagazineSize
                && Mathf.Approximately(first.Damage, second.Damage)
                && Mathf.Approximately(first.FireRate, second.FireRate)
                && first.BurstSize == second.BurstSize
                && Mathf.Approximately(first.BurstShotInterval, second.BurstShotInterval)
                && Mathf.Approximately(first.BurstRecovery, second.BurstRecovery)
                && Mathf.Approximately(first.ProjectileSpeed, second.ProjectileSpeed)
                && Mathf.Approximately(first.HipFireSpreadDegrees, second.HipFireSpreadDegrees)
                && Mathf.Approximately(first.AimedSpreadDegrees, second.AimedSpreadDegrees)
                && first.ChargedShotEnabled == second.ChargedShotEnabled
                && string.Equals(first.IconResourcePath, second.IconResourcePath, StringComparison.Ordinal);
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
                    if (!IsReloading && !HasMagazineAmmo(GetAmmoCost(resolvedMultiplier)))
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
                CancelPendingBurst();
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
                    if (!IsReloading && !HasMagazineAmmo(GetAmmoCost(resolvedMultiplier)))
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
            return !IsReloading
                && Time.time >= nextFireTime
                && projectilePrefab != null
                && HasMagazineAmmo(GetAmmoCost(damageMultiplier));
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

            fireDirection.Normalize();
            Quaternion fireRotation = Quaternion.LookRotation(fireDirection);
            Projectile projectile = Instantiate(projectilePrefab, firePoint.position, fireRotation);
            int visualMultiplier = Mathf.Max(1, damageMultiplier);
            LootRarity visualRarity = CurrentStats.Rarity;
            LastFireRarity = visualRarity;
            LastFireDamageMultiplier = visualMultiplier;
            LastFireAmmoCost = ammoCost;
            LastFireTime = Time.time;
            ScheduleNextFire(visualMultiplier);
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
            CancelReload();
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

        private void ScheduleNextFire(int damageMultiplier)
        {
            if (!ShouldUseBurst(damageMultiplier))
            {
                CancelPendingBurst();
                nextFireTime = Time.time + 1f / ResolveFireRate();
                return;
            }

            int resolvedBurstSize = ResolveBurstSize();
            bool burstExpired = Time.time - lastBurstShotTime > ResolveBurstRecovery() + ResolveBurstShotInterval();
            if (burstShotsRemaining <= 0 || burstExpired)
            {
                burstShotsRemaining = resolvedBurstSize - 1;
            }
            else
            {
                burstShotsRemaining--;
            }

            nextFireTime = Time.time + (burstShotsRemaining > 0 ? ResolveBurstShotInterval() : ResolveBurstRecovery());
            lastBurstShotTime = Time.time;
        }

        private bool ShouldUseBurst(int damageMultiplier)
        {
            return damageMultiplier <= 1 && !CurrentStats.ChargedShotEnabled && ResolveBurstSize() > 1;
        }

        private int ResolveBurstSize()
        {
            return Mathf.Max(1, burstSize);
        }

        private float ResolveBurstShotInterval()
        {
            return Mathf.Max(0.01f, burstShotInterval / ResolveFireRateMultiplier());
        }

        private float ResolveBurstRecovery()
        {
            return Mathf.Max(0.01f, burstRecovery / ResolveFireRateMultiplier());
        }

        private void CancelPendingBurst()
        {
            burstShotsRemaining = 0;
            lastBurstShotTime = 0f;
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

        private bool TryAutoReloadIfEmpty()
        {
            EnsureLoadout();
            if (IsReloading)
            {
                return true;
            }

            if (loadout == null
                || !loadout.HasWeapon
                || loadout.CurrentMagazineAmmo > 0
                || loadout.ReserveAmmo <= 0)
            {
                return false;
            }

            isCharging = false;
            StopChargeAudio();
            return TryStartReload(true);
        }

        private void UpdateReload()
        {
            if (!IsReloading)
            {
                return;
            }

            EnsureLoadout();
            if (loadout == null || !loadout.HasWeapon)
            {
                CancelReload();
                return;
            }

            float progress = ReloadProgress;
            if (!reloadAmmoCommitted && progress >= ReloadCommitNormalizedTime)
            {
                if (!loadout.TryCommitReload(out int loadedRounds))
                {
                    CancelReload();
                    return;
                }

                reloadAmmoCommitted = true;
                LastReloadedRounds = loadedRounds;
                LastReloadCommitTime = Time.time;
                ReloadCommitted?.Invoke();
            }

            if (progress < 1f)
            {
                return;
            }

            IsReloading = false;
            ReloadFinished?.Invoke();
        }

        private float ResolveFireRate()
        {
            return Mathf.Max(0.01f, fireRate * ResolveFireRateMultiplier());
        }

        private float ResolveFireRateMultiplier()
        {
            CharacterGameplayProfile profile = GetComponent<CharacterGameplayProfile>();
            return profile != null ? Mathf.Max(0.01f, profile.ResolveFireRateMultiplier()) : 1f;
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
