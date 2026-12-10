using System;
using NeonRoyale.Combat;
using UnityEngine;

namespace NeonRoyale.Animation
{
    [DefaultExecutionOrder(-20)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PandaWeaponActionPolish : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AimingHash = Animator.StringToHash("Aiming");
        private static readonly int CrouchedHash = Animator.StringToHash("Crouched");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");

        [SerializeField] private Transform motionRoot;

        [Header("Shot recoil")]
        [SerializeField, Range(0.5f, 6f)] private float baseBodyKickDegrees = 2.35f;
        [SerializeField, Range(0f, 2f)] private float baseYawKickDegrees = 0.42f;
        [SerializeField, Range(0f, 3f)] private float baseRollKickDegrees = 0.68f;
        [SerializeField, Range(0f, 0.05f)] private float baseBackwardKickMeters = 0.011f;
        [SerializeField, Range(3f, 30f)] private float recoilRecoverySpeed = 10.5f;
        [SerializeField, Range(2f, 12f)] private float maximumBodyKickDegrees = 7.2f;
        [SerializeField, Range(0f, 5f)] private float maximumYawKickDegrees = 2.2f;
        [SerializeField, Range(0f, 6f)] private float maximumRollKickDegrees = 3.2f;
        [SerializeField, Range(0f, 0.1f)] private float maximumBackwardKickMeters = 0.038f;

        [Header("Body bracing")]
        [SerializeField, Range(0.4f, 1f)] private float aimedRecoilMultiplier = 0.76f;
        [SerializeField, Range(0.4f, 1f)] private float crouchedRecoilMultiplier = 0.82f;
        [SerializeField, Range(0.6f, 1.4f)] private float airborneRecoilMultiplier = 1.12f;
        [SerializeField, Range(0.4f, 1f)] private float movingRecoilMultiplier = 0.9f;
        [SerializeField, Range(0f, 5f)] private float maximumChargeLeanDegrees = 2.15f;
        [SerializeField, Range(0f, 0.03f)] private float maximumChargeCompressionMeters = 0.008f;
        [SerializeField, Range(0f, 1f)] private float chargeTremorDegrees = 0.16f;
        [SerializeField, Range(1f, 20f)] private float chargeResponseSpeed = 7.5f;
        [SerializeField, Range(0f, 1f)] private float headStabilization = 0.32f;

        [Header("Reload action")]
        [SerializeField, Range(0.04f, 0.2f)] private float reloadWeaponDropMeters = 0.115f;
        [SerializeField, Range(0.01f, 0.12f)] private float reloadWeaponBackMeters = 0.055f;
        [SerializeField, Range(0f, 0.1f)] private float reloadWeaponSideMeters = 0.038f;
        [SerializeField, Range(5f, 40f)] private float reloadWeaponPitchDegrees = 21f;
        [SerializeField, Range(0f, 35f)] private float reloadWeaponYawDegrees = 16f;
        [SerializeField, Range(5f, 55f)] private float reloadWeaponRollDegrees = 31f;
        [SerializeField, Range(0f, 8f)] private float reloadBodyLeanDegrees = 3.4f;
        [SerializeField, Range(1f, 20f)] private float reloadResponseSpeed = 10f;

        private Animator animator;
        private EnergyWeapon subscribedWeapon;
        private WeaponVisualController weaponVisual;
        private CharacterBodyPhysics bodyPhysics;
        private Transform waist;
        private Transform chest;
        private Transform head;
        private Vector3 appliedWaistLocalOffset;
        private float recoilPitch;
        private float recoilYaw;
        private float recoilRoll;
        private float recoilBack;
        private float chargeBlend;
        private float frameChargeLean;
        private float framePitch;
        private float frameYaw;
        private float frameRoll;
        private float reloadBlend;
        private Vector3 frameReloadWeaponPosition;
        private Vector3 frameReloadWeaponEuler;
        private float frameReloadBodyPitch;
        private float frameReloadBodyYaw;
        private float frameReloadBodyRoll;
        private int shotSequence;

        public bool HasObservedShot { get; private set; }
        public bool HasObservedChargePose { get; private set; }
        public int ObservedShotCount { get; private set; }
        public int MaximumObservedDamageMultiplier { get; private set; } = 1;
        public float PeakBodyRecoilDegrees { get; private set; }
        public bool HasObservedReloadPose { get; private set; }
        public bool HasObservedReloadCommit { get; private set; }
        public bool HasObservedReloadComplete { get; private set; }
        public int ObservedReloadCount { get; private set; }
        public float PeakReloadWeaponOffsetMeters { get; private set; }
        public float CurrentChargeBlend => chargeBlend;
        public float CurrentReloadBlend => reloadBlend;
        public float CurrentBodyRecoilDegrees => recoilPitch;
        public bool IsWeaponSubscribed => subscribedWeapon != null;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            ResolveReferences();
        }

        private void OnEnable()
        {
            HasObservedShot = false;
            HasObservedChargePose = false;
            ObservedShotCount = 0;
            MaximumObservedDamageMultiplier = 1;
            PeakBodyRecoilDegrees = 0f;
            HasObservedReloadPose = false;
            HasObservedReloadCommit = false;
            HasObservedReloadComplete = false;
            ObservedReloadCount = 0;
            PeakReloadWeaponOffsetMeters = 0f;
            ResolveReferences();
            RefreshWeaponSubscription();
        }

        private void OnDisable()
        {
            ClearWaistOffset();
            if (subscribedWeapon != null)
            {
                UnsubscribeFromWeapon(subscribedWeapon);
                subscribedWeapon = null;
            }

            if (weaponVisual != null)
            {
                weaponVisual.SetCharacterAnimationOffset(Vector3.zero, Vector3.zero);
            }
        }

        public void Configure(Transform newMotionRoot)
        {
            motionRoot = newMotionRoot;
            ResolveReferences();
            RefreshWeaponSubscription();
        }

        private void Update()
        {
            ClearWaistOffset();
            if (!ResolveReferences())
            {
                return;
            }

            RefreshWeaponSubscription();
            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            float inertia = bodyPhysics != null
                ? Mathf.Max(bodyPhysics.AnimationInertiaMultiplier, bodyPhysics.UpperLimbInertiaMultiplier)
                : 1f;
            float recoilBlend = 1f - Mathf.Exp(-(recoilRecoverySpeed / Mathf.Max(0.8f, inertia)) * deltaTime);
            recoilPitch = Mathf.Lerp(recoilPitch, 0f, recoilBlend);
            recoilYaw = Mathf.Lerp(recoilYaw, 0f, recoilBlend * 1.18f);
            recoilRoll = Mathf.Lerp(recoilRoll, 0f, recoilBlend * 1.32f);
            recoilBack = Mathf.Lerp(recoilBack, 0f, recoilBlend * 1.08f);

            bool charging = TryResolveChargePresentation(out float chargeSeconds, out int chargeMultiplier);
            float targetChargeBlend = charging
                ? ResolveChargePoseWeight(chargeSeconds, chargeMultiplier)
                : 0f;
            float chargeResponse = 1f - Mathf.Exp(-chargeResponseSpeed * deltaTime);
            chargeBlend = Mathf.Lerp(chargeBlend, targetChargeBlend, chargeResponse);
            HasObservedChargePose |= charging && chargeBlend >= 0.18f;

            float tremor = charging
                ? (Mathf.Sin(Time.time * 29f) * 0.62f + Mathf.Sin(Time.time * 41f + 0.8f) * 0.38f)
                    * chargeTremorDegrees
                    * chargeBlend
                : 0f;
            frameChargeLean = maximumChargeLeanDegrees * chargeBlend;
            framePitch = recoilPitch;
            frameYaw = recoilYaw + tremor;
            frameRoll = recoilRoll + tremor * 0.45f;

            bool reloading = subscribedWeapon != null && subscribedWeapon.IsReloading;
            float reloadProgress = reloading ? subscribedWeapon.ReloadProgress : 1f;
            float targetReloadBlend = reloading ? ResolveReloadPoseEnvelope(reloadProgress) : 0f;
            float reloadResponse = 1f - Mathf.Exp(
                -(reloadResponseSpeed / Mathf.Max(0.9f, Mathf.Sqrt(inertia))) * deltaTime);
            reloadBlend = Mathf.Lerp(reloadBlend, targetReloadBlend, reloadResponse);
            ResolveReloadPresentation(reloadProgress);
            HasObservedReloadPose |= reloading && reloadBlend >= 0.24f;
            PeakReloadWeaponOffsetMeters = Mathf.Max(
                PeakReloadWeaponOffsetMeters,
                frameReloadWeaponPosition.magnitude);

            if (weaponVisual != null)
            {
                Vector3 positionOffset = new Vector3(
                    frameYaw * 0.00045f,
                    -maximumChargeCompressionMeters * chargeBlend * 0.35f,
                    -recoilBack);
                positionOffset += frameReloadWeaponPosition;
                Vector3 eulerOffset = new Vector3(
                    frameChargeLean * 0.42f - framePitch * 0.72f,
                    frameYaw * 0.78f,
                    frameRoll * 0.82f);
                eulerOffset += frameReloadWeaponEuler;
                weaponVisual.SetCharacterAnimationOffset(positionOffset, eulerOffset);
            }
        }

        private void LateUpdate()
        {
            if (!ResolveReferences())
            {
                return;
            }

            Vector3 rightAxis = motionRoot.right.normalized;
            Vector3 upAxis = motionRoot.up.normalized;
            Vector3 forwardAxis = motionRoot.forward.normalized;
            float signedPitch = frameChargeLean - framePitch + frameReloadBodyPitch;
            Quaternion waistDelta = Quaternion.AngleAxis(signedPitch * 0.36f, rightAxis)
                * Quaternion.AngleAxis(frameYaw * 0.22f + frameReloadBodyYaw * 0.38f, upAxis)
                * Quaternion.AngleAxis(frameRoll * 0.18f + frameReloadBodyRoll * 0.32f, forwardAxis);
            Quaternion chestDelta = Quaternion.AngleAxis(signedPitch * 0.64f, rightAxis)
                * Quaternion.AngleAxis(frameYaw * 0.78f + frameReloadBodyYaw * 0.62f, upAxis)
                * Quaternion.AngleAxis(frameRoll * 0.82f + frameReloadBodyRoll * 0.68f, forwardAxis);
            waist.rotation = waistDelta * waist.rotation;
            chest.rotation = chestDelta * chest.rotation;

            float recoilCompression = Mathf.InverseLerp(0f, maximumBodyKickDegrees, framePitch) * 0.0035f;
            Vector3 worldOffset = -upAxis * (
                maximumChargeCompressionMeters * chargeBlend + recoilCompression);
            appliedWaistLocalOffset = waist.parent != null
                ? waist.parent.InverseTransformVector(worldOffset)
                : worldOffset;
            waist.localPosition += appliedWaistLocalOffset;

            if (head != null && headStabilization > 0f)
            {
                Quaternion bodyDelta = chestDelta * waistDelta;
                Quaternion correction = Quaternion.Slerp(
                    Quaternion.identity,
                    Quaternion.Inverse(bodyDelta),
                    headStabilization);
                head.rotation = correction * head.rotation;
            }
        }

        private void OnWeaponFired()
        {
            if (subscribedWeapon == null)
            {
                return;
            }

            int damageMultiplier = Mathf.Max(1, subscribedWeapon.LastFireDamageMultiplier);
            float shotScale = ResolveShotScale(damageMultiplier, subscribedWeapon.LastFireRarity);
            float stanceScale = ResolveStanceScale();
            float inertia = bodyPhysics != null
                ? Mathf.Max(bodyPhysics.AnimationInertiaMultiplier, bodyPhysics.UpperLimbInertiaMultiplier)
                : 1f;
            float impulseScale = shotScale * stanceScale / Mathf.Max(0.8f, inertia);
            float sideSign = (++shotSequence & 1) == 0 ? -1f : 1f;

            recoilPitch = Mathf.Min(
                maximumBodyKickDegrees,
                recoilPitch + baseBodyKickDegrees * impulseScale);
            recoilYaw = Mathf.Clamp(
                recoilYaw + baseYawKickDegrees * impulseScale * sideSign,
                -maximumYawKickDegrees,
                maximumYawKickDegrees);
            recoilRoll = Mathf.Clamp(
                recoilRoll + baseRollKickDegrees * impulseScale * -sideSign,
                -maximumRollKickDegrees,
                maximumRollKickDegrees);
            recoilBack = Mathf.Min(
                maximumBackwardKickMeters,
                recoilBack + baseBackwardKickMeters * impulseScale);

            HasObservedShot = true;
            ObservedShotCount++;
            MaximumObservedDamageMultiplier = Mathf.Max(MaximumObservedDamageMultiplier, damageMultiplier);
            PeakBodyRecoilDegrees = Mathf.Max(PeakBodyRecoilDegrees, recoilPitch);
        }

        private void OnReloadStarted()
        {
            ObservedReloadCount++;
        }

        private void OnReloadCommitted()
        {
            HasObservedReloadCommit = true;
        }

        private void OnReloadFinished()
        {
            HasObservedReloadComplete = true;
        }

        private void ResolveReloadPresentation(float progress)
        {
            float pullPhase = SmoothPulse(progress, 0.1f, 0.34f, 0.6f);
            float commitTime = subscribedWeapon != null
                ? subscribedWeapon.ReloadCommitNormalizedTime
                : 0.68f;
            float commitPulse = 1f - Mathf.Clamp01(Mathf.Abs(progress - commitTime) / 0.075f);
            commitPulse = Mathf.SmoothStep(0f, 1f, commitPulse);
            float rackPhase = SmoothPulse(
                progress,
                Mathf.Min(0.84f, commitTime + 0.03f),
                Mathf.Min(0.91f, commitTime + 0.13f),
                0.96f);

            frameReloadWeaponPosition = new Vector3(
                -reloadWeaponSideMeters * reloadBlend * (0.72f + pullPhase * 0.28f),
                -reloadWeaponDropMeters * reloadBlend + commitPulse * 0.014f,
                -reloadWeaponBackMeters * reloadBlend + rackPhase * 0.012f);
            frameReloadWeaponEuler = new Vector3(
                reloadWeaponPitchDegrees * reloadBlend - rackPhase * 7f,
                -reloadWeaponYawDegrees * reloadBlend + commitPulse * 2.4f,
                reloadWeaponRollDegrees * reloadBlend - rackPhase * 10f);

            frameReloadBodyPitch = reloadBodyLeanDegrees * reloadBlend + commitPulse * 0.45f;
            frameReloadBodyYaw = -reloadWeaponYawDegrees * 0.14f * reloadBlend;
            frameReloadBodyRoll = reloadWeaponRollDegrees * 0.045f * reloadBlend - rackPhase * 0.5f;
        }

        private static float ResolveReloadPoseEnvelope(float progress)
        {
            float enter = SmoothRange(progress, 0f, 0.18f);
            float exit = 1f - SmoothRange(progress, 0.82f, 1f);
            return enter * exit;
        }

        private static float SmoothPulse(float value, float start, float peak, float end)
        {
            float rise = SmoothRange(value, start, peak);
            float fall = 1f - SmoothRange(value, peak, end);
            return rise * fall;
        }

        private static float SmoothRange(float value, float start, float end)
        {
            if (end <= start)
            {
                return value >= end ? 1f : 0f;
            }

            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));
        }

        private float ResolveStanceScale()
        {
            if (animator == null)
            {
                return 1f;
            }

            float scale = 1f;
            if (animator.GetBool(AimingHash))
            {
                scale *= aimedRecoilMultiplier;
            }

            if (animator.GetBool(CrouchedHash) && animator.GetBool(GroundedHash))
            {
                scale *= crouchedRecoilMultiplier;
            }
            else if (!animator.GetBool(GroundedHash))
            {
                scale *= airborneRecoilMultiplier;
            }

            float speed = Mathf.Clamp01(animator.GetFloat(SpeedHash));
            scale *= Mathf.Lerp(1f, movingRecoilMultiplier, Mathf.InverseLerp(0.25f, 1f, speed));
            return scale;
        }

        private bool TryResolveChargePresentation(out float seconds, out int multiplier)
        {
            seconds = 0f;
            multiplier = 1;
            if (subscribedWeapon != null
                && subscribedWeapon.IsCharging
                && subscribedWeapon.CurrentStats.ChargedShotEnabled)
            {
                seconds = subscribedWeapon.CurrentChargeSeconds;
                multiplier = subscribedWeapon.CurrentChargedDamageMultiplier;
                return true;
            }

            return weaponVisual != null
                && weaponVisual.TryGetChargePresentation(out seconds, out multiplier);
        }

        private static float ResolveChargePoseWeight(float seconds, int multiplier)
        {
            float timeWeight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(seconds / 3f));
            float tierWeight = multiplier >= 12
                ? 1f
                : multiplier >= 8
                    ? 0.74f
                    : multiplier >= 4
                        ? 0.46f
                        : 0.2f;
            return Mathf.Max(timeWeight, tierWeight);
        }

        private static float ResolveShotScale(int multiplier, LootRarity rarity)
        {
            float chargeScale = multiplier >= 12
                ? 2.15f
                : multiplier >= 8
                    ? 1.82f
                    : multiplier >= 4
                        ? 1.46f
                        : 1f;
            float rarityScale = rarity == LootRarity.Legendary
                ? 1.08f
                : rarity == LootRarity.Epic
                    ? 1.055f
                    : rarity == LootRarity.Rare
                        ? 1.03f
                        : 1f;
            return chargeScale * rarityScale;
        }

        private void RefreshWeaponSubscription()
        {
            EnergyWeapon currentWeapon = motionRoot != null
                ? motionRoot.GetComponent<EnergyWeapon>()
                : null;
            if (currentWeapon == subscribedWeapon)
            {
                return;
            }

            if (subscribedWeapon != null)
            {
                UnsubscribeFromWeapon(subscribedWeapon);
            }

            subscribedWeapon = currentWeapon;
            if (subscribedWeapon != null)
            {
                SubscribeToWeapon(subscribedWeapon);
            }
        }

        private void SubscribeToWeapon(EnergyWeapon weapon)
        {
            weapon.Fired += OnWeaponFired;
            weapon.ReloadStarted += OnReloadStarted;
            weapon.ReloadCommitted += OnReloadCommitted;
            weapon.ReloadFinished += OnReloadFinished;
        }

        private void UnsubscribeFromWeapon(EnergyWeapon weapon)
        {
            weapon.Fired -= OnWeaponFired;
            weapon.ReloadStarted -= OnReloadStarted;
            weapon.ReloadCommitted -= OnReloadCommitted;
            weapon.ReloadFinished -= OnReloadFinished;
        }

        private bool ResolveReferences()
        {
            animator ??= GetComponent<Animator>();
            motionRoot ??= transform.root;
            if (motionRoot != null)
            {
                weaponVisual ??= motionRoot.GetComponent<WeaponVisualController>();
                bodyPhysics ??= motionRoot.GetComponent<CharacterBodyPhysics>();
            }

            waist ??= FindDescendant("Waist") ?? FindDescendant("Spine01");
            chest ??= FindDescendant("Spine02") ?? waist;
            head ??= FindDescendant("Head");
            return animator != null
                && motionRoot != null
                && waist != null
                && chest != null;
        }

        private Transform FindDescendant(string targetName)
        {
            Transform[] transforms = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (string.Equals(transforms[i].name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return transforms[i];
                }
            }

            return null;
        }

        private void ClearWaistOffset()
        {
            if (waist != null && appliedWaistLocalOffset.sqrMagnitude > 0f)
            {
                waist.localPosition -= appliedWaistLocalOffset;
            }

            appliedWaistLocalOffset = Vector3.zero;
        }
    }
}
