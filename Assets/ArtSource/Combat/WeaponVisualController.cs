using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonRoyale.Combat
{
    public sealed class WeaponVisualController : MonoBehaviour
    {
        private const string EquippedVisualResourcePath = "Items/World/Blaster/Visuals/NR_Item_NeonBlaster_EquippedVisual";
        private const string EquippedAuraName = "Equipped Rarity Aura";
        private const string LegendaryChargeEffectName = "Legendary Charge VFX";
        private const string LegendaryReleaseEffectName = "Legendary Release Burst VFX";

        [SerializeField] private Transform weaponRoot;
        [SerializeField] private Transform barrel;
        [SerializeField] private Transform leftFin;
        [SerializeField] private Transform rightFin;
        [SerializeField] private float poseBlendSpeed = 14f;
        [SerializeField] private float recoilKick = 0.16f;
        [SerializeField] private float recoilRecoverySpeed = 10f;
        [SerializeField] private float swayPositionAmount = 0.018f;
        [SerializeField] private float swayRotationAmount = 1.8f;
        [SerializeField] private float fireImpulseRecoverySpeed = 8.5f;
        [SerializeField] private float reloadPulseRecoverySpeed = 4.6f;
        [SerializeField] private float postureBlendSpeed = 10f;
        [SerializeField] private Vector3 crouchHipOffset = new Vector3(0f, -0.095f, -0.025f);
        [SerializeField] private Vector3 crouchAimOffset = new Vector3(0f, -0.105f, -0.045f);
        [SerializeField] private Vector3 airborneHipOffset = new Vector3(0f, -0.025f, -0.045f);
        [SerializeField] private Vector3 airborneAimOffset = new Vector3(0f, -0.035f, -0.07f);

        public const string EquippedVisualName = "Equipped Energy Blaster";
        public const float EquippedVisualLengthMeters = 0.72f;

        private static readonly Vector3 DefaultHipPosition = new Vector3(0.18f, 1.05f, 0.30f);
        private static readonly Vector3 DefaultAimPosition = new Vector3(0.16f, 1.08f, 0.35f);
        private static readonly Vector3 HipEuler = new Vector3(6f, -8f, -4f);
        private static readonly Vector3 AimEuler = new Vector3(0f, -3f, -2f);
        private static readonly Vector3 ChargeMuzzlePosition = new Vector3(0.56f, 0.08f, -0.10f);
        private static readonly Vector3 ChargeTubePosition = new Vector3(0.04f, -0.02f, -0.02f);

        private WeaponLoadout loadout;
        private ThirdPersonMotor motor;
        private EnergyWeapon subscribedWeapon;
        private LocalPlayerMarker localPlayer;
        private CharacterBodyPhysics bodyPhysics;
        private NeonBlasterModelVisual physicalModel;
        private BlasterRarityVisual rarityVisual;
        private BlasterEquippedRarityAura equippedAura;
        private Transform chargeEffectRoot;
        private MeshRenderer chargeMuzzleCoreRenderer;
        private MeshRenderer chargeMuzzleHaloRenderer;
        private MeshRenderer chargeTubeRenderer;
        private Light chargeLight;
        private ParticleSystem chargeParticles;
        private ParticleSystemRenderer chargeParticleRenderer;
        private Transform releaseEffectRoot;
        private MeshRenderer releaseCoreRenderer;
        private MeshRenderer releaseHaloRenderer;
        private MeshRenderer releaseStreakRenderer;
        private Light releaseLight;
        private Material chargeEffectMaterial;
        private MaterialPropertyBlock chargePropertyBlock;
        private Texture2D chargeTexture;
        private bool externalChargeActive;
        private float externalChargeSeconds;
        private int externalChargeMultiplier = 1;
        private float externalChargeLastUpdateTime;
        private float chargePulseSeed;
        private Vector3 barrelBasePosition;
        private Vector3 barrelBaseScale;
        private float aimBlend;
        private float recoil;
        private float fireImpulse;
        private float fireRoll;
        private float heatPulse;
        private float reloadPulse;
        private float crouchPoseBlend;
        private float airbornePoseBlend;
        private float releaseBurstStartedAt;
        private float releaseBurstUntil;
        private int releaseBurstMultiplier = 1;
        private Vector3 characterAnimationPositionOffset;
        private Vector3 characterAnimationEulerOffset;

        private void Awake()
        {
            loadout = GetComponent<WeaponLoadout>();
            motor = GetComponent<ThirdPersonMotor>();
            localPlayer = GetComponent<LocalPlayerMarker>();
            EnsureVisualReferences();
        }

        private void OnEnable()
        {
            SyncWeaponSubscription();
        }

        private void OnDisable()
        {
            if (subscribedWeapon != null)
            {
                subscribedWeapon.Fired -= OnWeaponFired;
                subscribedWeapon = null;
            }

            SetChargeEffectsActive(false);
            SetReleaseEffectsActive(false);
        }

        private void OnDestroy()
        {
            DestroyRuntimeObject(chargeEffectMaterial);
            DestroyRuntimeObject(chargeTexture);
        }

        private void Update()
        {
            RefreshRuntimeReferences();
            EnsureVisualReferences();
            SyncPhysicalModelRarity();
            SyncWeaponSubscription();

            if (weaponRoot == null || (loadout != null && !loadout.HasWeapon))
            {
                SyncLegendaryChargeVfx(false, 0f, 1);
                return;
            }

            bool isAiming = motor != null && motor.IsAiming;
            bool isGrounded = motor == null || motor.IsGrounded;
            bool isCrouched = motor != null && motor.IsCrouched && isGrounded;
            float inertia = bodyPhysics != null ? bodyPhysics.AnimationInertiaMultiplier : 1f;
            float effectivePoseSpeed = poseBlendSpeed / Mathf.Max(0.8f, inertia);
            aimBlend = Mathf.MoveTowards(aimBlend, isAiming ? 1f : 0f, effectivePoseSpeed * Time.deltaTime);
            crouchPoseBlend = Mathf.MoveTowards(
                crouchPoseBlend,
                isCrouched ? 1f : 0f,
                postureBlendSpeed / Mathf.Max(0.8f, inertia) * Time.deltaTime);
            airbornePoseBlend = Mathf.MoveTowards(
                airbornePoseBlend,
                isGrounded ? 0f : 1f,
                postureBlendSpeed / Mathf.Max(0.8f, inertia) * Time.deltaTime);
            recoil = Mathf.MoveTowards(recoil, 0f, recoilRecoverySpeed * Time.deltaTime);
            fireImpulse = Mathf.MoveTowards(fireImpulse, 0f, fireImpulseRecoverySpeed * Time.deltaTime);
            fireRoll = Mathf.MoveTowards(fireRoll, 0f, fireImpulseRecoverySpeed * 2.8f * Time.deltaTime);
            heatPulse = Mathf.MoveTowards(heatPulse, 0f, 2.2f * Time.deltaTime);
            reloadPulse = Mathf.MoveTowards(reloadPulse, 0f, reloadPulseRecoverySpeed * Time.deltaTime);
            SyncEquippedAura(true);
            SyncLegendaryChargeVfx();
            UpdateLegendaryReleaseBurst();

            Vector2 lookSway = ReadLocalLookSway();
            Vector3 targetPosition = Vector3.Lerp(ResolveHipPosition(), ResolveAimPosition(), aimBlend);
            targetPosition += Vector3.Lerp(crouchHipOffset, crouchAimOffset, aimBlend) * crouchPoseBlend;
            targetPosition += Vector3.Lerp(airborneHipOffset, airborneAimOffset, aimBlend) * airbornePoseBlend;
            targetPosition += new Vector3(-lookSway.x, -lookSway.y - reloadPulse * 0.018f, -recoil * recoilKick - fireImpulse * 0.055f);
            targetPosition += characterAnimationPositionOffset;

            Vector3 targetEuler = Vector3.Lerp(HipEuler, AimEuler, aimBlend);
            targetEuler += Vector3.Lerp(new Vector3(3f, 0f, 1.5f), new Vector3(2f, 0f, 1f), aimBlend)
                * crouchPoseBlend;
            targetEuler += Vector3.Lerp(new Vector3(3f, 0f, 0f), new Vector3(1.5f, 0f, 0f), aimBlend)
                * airbornePoseBlend;
            targetEuler += new Vector3(lookSway.y * swayRotationAmount - reloadPulse * 2.4f, -lookSway.x * swayRotationAmount + fireImpulse * 1.2f, -recoil * 5f + fireRoll);
            targetEuler += characterAnimationEulerOffset;

            float poseBlend = 1f - Mathf.Exp(-effectivePoseSpeed * Time.deltaTime);
            weaponRoot.localPosition = Vector3.Lerp(weaponRoot.localPosition, targetPosition, poseBlend);
            weaponRoot.localRotation = Quaternion.Slerp(weaponRoot.localRotation, Quaternion.Euler(targetEuler), poseBlend);

            AnimateBarrel();
            AnimateFins();
            FaceChargeQuads();
        }

        public void Configure(GameObject visual)
        {
            if (visual != null && visual.transform != weaponRoot)
            {
                weaponRoot = visual.transform;
                barrel = null;
                leftFin = null;
                rightFin = null;
                physicalModel = null;
                rarityVisual = null;
                equippedAura = null;
            }

            EnsureVisualReferences();
        }

        public void PlayEquipPulse()
        {
            recoil = Mathf.Max(recoil, 0.35f);
        }

        public void PlayFireRecoil()
        {
            PlayFireRecoil(loadout != null ? loadout.CurrentRarity : LootRarity.Common, 1);
        }

        public void PlayFireRecoil(LootRarity rarity, int damageMultiplier)
        {
            float charge = Mathf.Clamp01((Mathf.Max(1, damageMultiplier) - 1f) / 11f);
            float rarityWeight = GetRarityFeedbackWeight(rarity);
            float kick = Mathf.Lerp(0.72f + rarityWeight * 0.08f, 1.42f, charge);
            recoil = Mathf.Max(recoil, kick);
            fireImpulse = Mathf.Max(fireImpulse, Mathf.Lerp(0.45f + rarityWeight * 0.08f, 1.1f, charge));
            fireRoll = (Random.value < 0.5f ? -1f : 1f) * Mathf.Lerp(1.4f + rarityWeight * 0.45f, 4.8f, charge);
            heatPulse = Mathf.Max(heatPulse, Mathf.Lerp(0.38f + rarityWeight * 0.18f, 1f, charge));
            if (rarity == LootRarity.Legendary && damageMultiplier >= 4)
            {
                PlayLegendaryReleaseBurst(damageMultiplier);
            }
        }

        public void PlayReloadPulse(int loadedRounds)
        {
            float loadedWeight = Mathf.Clamp01(loadedRounds / 12f);
            reloadPulse = Mathf.Max(reloadPulse, Mathf.Lerp(0.42f, 0.92f, loadedWeight));
            heatPulse = Mathf.Max(heatPulse, Mathf.Lerp(0.22f, 0.48f, loadedWeight));
            recoil = Mathf.Max(recoil, 0.24f + loadedWeight * 0.18f);
        }

        public void SetExternalChargePreview(bool active, float chargeSeconds, int damageMultiplier)
        {
            externalChargeActive = active;
            externalChargeSeconds = Mathf.Clamp(chargeSeconds, 0f, 3f);
            externalChargeMultiplier = Mathf.Max(1, damageMultiplier);
            externalChargeLastUpdateTime = Time.time;
            if (!active)
            {
                SyncLegendaryChargeVfx(false, 0f, 1);
            }
        }

        public void SetCharacterAnimationOffset(Vector3 localPositionOffset, Vector3 localEulerOffset)
        {
            characterAnimationPositionOffset = localPositionOffset;
            characterAnimationEulerOffset = localEulerOffset;
        }

        public bool TryGetChargePresentation(out float chargeSeconds, out int damageMultiplier)
        {
            chargeSeconds = 0f;
            damageMultiplier = 1;
            if (subscribedWeapon != null
                && subscribedWeapon.IsCharging
                && subscribedWeapon.CurrentStats.ChargedShotEnabled)
            {
                chargeSeconds = subscribedWeapon.CurrentChargeSeconds;
                damageMultiplier = subscribedWeapon.CurrentChargedDamageMultiplier;
                return true;
            }

            bool externalChargeIsFresh = externalChargeActive
                && Time.time - externalChargeLastUpdateTime <= 0.2f
                && loadout != null
                && loadout.HasWeapon
                && loadout.CurrentStats.ChargedShotEnabled;
            if (!externalChargeIsFresh)
            {
                return false;
            }

            chargeSeconds = externalChargeSeconds;
            damageMultiplier = externalChargeMultiplier;
            return true;
        }

        public GameObject EnsureWeaponRoot()
        {
            if (weaponRoot == null)
            {
                Transform foundRoot = transform.Find(EquippedVisualName);
                if (foundRoot != null)
                {
                    weaponRoot = foundRoot;
                }
            }

            if (weaponRoot == null)
            {
                GameObject root = new GameObject(EquippedVisualName);
                weaponRoot = root.transform;
                weaponRoot.SetParent(transform);
            }

            weaponRoot.localPosition = ResolveHipPosition();
            weaponRoot.localRotation = Quaternion.Euler(HipEuler);
            weaponRoot.localScale = Vector3.one;
            return weaponRoot.gameObject;
        }

        private Vector3 ResolveHipPosition()
        {
            if (bodyPhysics == null)
            {
                bodyPhysics = GetComponent<CharacterBodyPhysics>();
            }

            if (bodyPhysics != null)
            {
                float radius = Mathf.Max(0.05f, bodyPhysics.ColliderRadius);
                float height = Mathf.Max(0.9f, bodyPhysics.VisualHeightMeters);
                float halfWidth = Mathf.Max(radius, bodyPhysics.ApproximateWidthMeters * 0.5f);
                return new Vector3(
                    halfWidth * 0.42f,
                    Mathf.Clamp(height * 0.60f, 0.82f, 1.22f),
                    Mathf.Max(0.12f, radius - 0.08f));
            }

            CharacterController controller = GetComponent<CharacterController>();
            if (controller != null)
            {
                float radius = Mathf.Max(0.05f, controller.radius);
                float height = Mathf.Max(0.9f, controller.height);
                return new Vector3(
                    radius * 0.47f,
                    Mathf.Clamp(height * 0.60f, 0.82f, 1.22f),
                    Mathf.Max(0.12f, radius - 0.08f));
            }

            return DefaultHipPosition;
        }

        private Vector3 ResolveAimPosition()
        {
            if (bodyPhysics == null)
            {
                bodyPhysics = GetComponent<CharacterBodyPhysics>();
            }

            if (bodyPhysics != null)
            {
                float radius = Mathf.Max(0.05f, bodyPhysics.ColliderRadius);
                float height = Mathf.Max(0.9f, bodyPhysics.VisualHeightMeters);
                float halfWidth = Mathf.Max(radius, bodyPhysics.ApproximateWidthMeters * 0.5f);
                return new Vector3(
                    halfWidth * 0.38f,
                    Mathf.Clamp(height * 0.62f, 0.9f, 1.3f),
                    Mathf.Max(0.15f, radius - 0.03f));
            }

            CharacterController controller = GetComponent<CharacterController>();
            if (controller != null)
            {
                float radius = Mathf.Max(0.05f, controller.radius);
                float height = Mathf.Max(0.9f, controller.height);
                return new Vector3(
                    radius * 0.42f,
                    Mathf.Clamp(height * 0.62f, 0.9f, 1.3f),
                    Mathf.Max(0.15f, radius - 0.03f));
            }

            return DefaultAimPosition;
        }

        public void ForceShow(LootRarity rarity)
        {
            EnsureWeaponRoot();
            weaponRoot.gameObject.SetActive(true);
            EnsureVisualReferences();
            if (rarityVisual != null)
            {
                rarityVisual.SetRarity(rarity);
            }

            if (physicalModel != null)
            {
                physicalModel.SetRarity(rarity);
            }

            SyncEquippedAura(true);
            ShowPhysicalRenderers();
        }

        private void EnsureVisualReferences()
        {
            if (weaponRoot == null)
            {
                Transform foundRoot = transform.Find(EquippedVisualName);
                if (foundRoot != null)
                {
                    weaponRoot = foundRoot;
                }
            }

            if (weaponRoot == null)
            {
                return;
            }

            EnsurePhysicalModel();

            if (barrel == null)
            {
                barrel = weaponRoot.Find("Blaster Barrel");
                if (barrel != null)
                {
                    barrelBasePosition = barrel.localPosition;
                    barrelBaseScale = barrel.localScale;
                }
            }

            if (leftFin == null)
            {
                leftFin = weaponRoot.Find("Left Aim Fin");
            }

            if (rightFin == null)
            {
                rightFin = weaponRoot.Find("Right Aim Fin");
            }

            if (leftFin == null || rightFin == null)
            {
                CreateMissingFins();
            }

            EnsureEquippedAura();
        }

        private void EnsurePhysicalModel()
        {
            if (weaponRoot == null)
            {
                return;
            }

            if (rarityVisual == null)
            {
                rarityVisual = weaponRoot.GetComponentInChildren<BlasterRarityVisual>(true);
            }

            if (rarityVisual == null)
            {
                TryAttachEquippedVisualPrefab();
            }

            if (rarityVisual != null)
            {
                LootRarity visualRarity = loadout != null ? loadout.CurrentRarity : LootRarity.Common;
                rarityVisual.SetRarity(visualRarity);
                HidePlaceholderRenderers();
                return;
            }

            if (physicalModel == null)
            {
                physicalModel = weaponRoot.GetComponent<NeonBlasterModelVisual>();
            }

            if (physicalModel == null)
            {
                physicalModel = weaponRoot.gameObject.AddComponent<NeonBlasterModelVisual>();
            }

            LootRarity rarity = loadout != null ? loadout.CurrentRarity : LootRarity.Common;
            physicalModel.Configure(rarity, false);
        }

        private void TryAttachEquippedVisualPrefab()
        {
            if (weaponRoot == null)
            {
                return;
            }

            GameObject prefab = Resources.Load<GameObject>(EquippedVisualResourcePath);
            if (prefab == null)
            {
                return;
            }

            GameObject visual = Instantiate(prefab, weaponRoot);
            visual.name = "Physical Neon Blaster Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            rarityVisual = visual.GetComponentInChildren<BlasterRarityVisual>(true);
            HidePlaceholderRenderers();
            ShowPhysicalRenderers();
        }

        private void HidePlaceholderRenderers()
        {
            if (weaponRoot == null)
            {
                return;
            }

            Renderer[] renderers = weaponRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null
                    || renderer.GetComponentInParent<BlasterRarityVisual>() != null
                    || renderer.GetComponentInParent<BlasterEquippedRarityAura>() != null)
                {
                    continue;
                }

                renderer.enabled = false;
            }
        }

        private void ShowPhysicalRenderers()
        {
            if (rarityVisual != null)
            {
                Renderer[] renderers = rarityVisual.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                    {
                        renderers[i].enabled = true;
                    }
                }
            }

            if (physicalModel != null)
            {
                Renderer[] renderers = physicalModel.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                    {
                        renderers[i].enabled = true;
                    }
                }
            }
        }

        private void SyncPhysicalModelRarity()
        {
            if (loadout == null || !loadout.HasWeapon)
            {
                return;
            }

            if (rarityVisual != null)
            {
                rarityVisual.SetRarity(loadout.CurrentRarity);
            }

            if (physicalModel != null)
            {
                physicalModel.SetRarity(loadout.CurrentRarity);
            }

            SyncEquippedAura(true);
        }

        private void EnsureEquippedAura()
        {
            if (weaponRoot == null)
            {
                equippedAura = null;
                return;
            }

            if (equippedAura == null)
            {
                Transform auraRoot = weaponRoot.Find(EquippedAuraName);
                if (auraRoot != null)
                {
                    equippedAura = auraRoot.GetComponent<BlasterEquippedRarityAura>();
                }
            }

            if (equippedAura == null)
            {
                GameObject auraObject = new GameObject(EquippedAuraName);
                auraObject.transform.SetParent(weaponRoot);
                auraObject.transform.localPosition = Vector3.zero;
                auraObject.transform.localRotation = Quaternion.identity;
                auraObject.transform.localScale = Vector3.one;
                equippedAura = auraObject.AddComponent<BlasterEquippedRarityAura>();
            }

            SyncEquippedAura(false);
        }

        private void SyncEquippedAura(bool forceActive)
        {
            if (weaponRoot == null)
            {
                return;
            }

            if (equippedAura == null)
            {
                Transform auraRoot = weaponRoot.Find(EquippedAuraName);
                equippedAura = auraRoot != null ? auraRoot.GetComponent<BlasterEquippedRarityAura>() : null;
                if (equippedAura == null)
                {
                    GameObject auraObject = new GameObject(EquippedAuraName);
                    auraObject.transform.SetParent(weaponRoot);
                    auraObject.transform.localPosition = Vector3.zero;
                    auraObject.transform.localRotation = Quaternion.identity;
                    auraObject.transform.localScale = Vector3.one;
                    equippedAura = auraObject.AddComponent<BlasterEquippedRarityAura>();
                }
            }

            LootRarity visualRarity = loadout != null ? loadout.CurrentRarity : LootRarity.Common;
            bool hasEquippedWeapon = forceActive || (loadout != null && loadout.HasWeapon && weaponRoot.gameObject.activeInHierarchy);
            equippedAura.Configure(visualRarity, hasEquippedWeapon, aimBlend);
        }

        private void RefreshRuntimeReferences()
        {
            if (loadout == null)
            {
                loadout = GetComponent<WeaponLoadout>();
            }

            if (motor == null)
            {
                motor = GetComponent<ThirdPersonMotor>();
            }

            if (localPlayer == null)
            {
                localPlayer = GetComponent<LocalPlayerMarker>();
            }
        }

        private void SyncWeaponSubscription()
        {
            EnergyWeapon weapon = GetComponent<EnergyWeapon>();
            if (weapon == subscribedWeapon)
            {
                return;
            }

            if (subscribedWeapon != null)
            {
                subscribedWeapon.Fired -= OnWeaponFired;
            }

            subscribedWeapon = weapon;
            if (subscribedWeapon != null)
            {
                subscribedWeapon.Fired += OnWeaponFired;
            }
        }

        private void OnWeaponFired()
        {
            if (subscribedWeapon != null)
            {
                PlayFireRecoil(subscribedWeapon.LastFireRarity, subscribedWeapon.LastFireDamageMultiplier);
                return;
            }

            PlayFireRecoil();
        }


        private void SyncLegendaryChargeVfx()
        {
            bool active = TryGetChargePresentation(out float chargeSeconds, out int chargeMultiplier);
            if (!active)
            {
                externalChargeActive = false;
            }

            SyncLegendaryChargeVfx(active, chargeSeconds, chargeMultiplier);
        }

        private void SyncLegendaryChargeVfx(bool active, float chargeSeconds, int chargeMultiplier)
        {
            if (!active || weaponRoot == null)
            {
                SetChargeEffectsActive(false);
                return;
            }

            EnsureLegendaryChargeVfx();
            ApplyLegendaryChargeVfx(chargeSeconds, Mathf.Max(1, chargeMultiplier));
        }

        private void PlayLegendaryReleaseBurst(int damageMultiplier)
        {
            releaseBurstMultiplier = Mathf.Max(4, damageMultiplier);
            releaseBurstStartedAt = Time.time;
            releaseBurstUntil = Time.time + Mathf.Lerp(0.16f, 0.32f, Mathf.Clamp01((releaseBurstMultiplier - 4f) / 8f));
            EnsureLegendaryReleaseVfx();
            SetReleaseEffectsActive(true);
        }

        private void UpdateLegendaryReleaseBurst()
        {
            if (releaseEffectRoot == null)
            {
                return;
            }

            if (Time.time >= releaseBurstUntil)
            {
                SetReleaseEffectsActive(false);
                return;
            }

            float duration = Mathf.Max(0.01f, releaseBurstUntil - releaseBurstStartedAt);
            float normalized = Mathf.Clamp01((Time.time - releaseBurstStartedAt) / duration);
            float tier = releaseBurstMultiplier >= 12 ? 1f : releaseBurstMultiplier >= 8 ? 0.72f : 0.44f;
            float fade = 1f - normalized;
            float punch = Mathf.Sin(normalized * Mathf.PI);
            Color gold = LootRarityStyle.GetColor(LootRarity.Legendary);
            Color energy = Color.Lerp(new Color(1f, 0f, 0.88f), gold, 0.45f + tier * 0.18f);
            Color hot = Color.Lerp(energy, Color.white, 0.22f + tier * 0.22f);

            ApplyChargeRenderer(releaseCoreRenderer, hot, fade * Mathf.Lerp(0.7f, 1f, tier), Mathf.Lerp(5.5f, 9.5f, tier));
            ApplyChargeRenderer(releaseHaloRenderer, gold, fade * Mathf.Lerp(0.28f, 0.62f, tier), Mathf.Lerp(4.2f, 8.2f, tier));
            ApplyChargeRenderer(releaseStreakRenderer, energy, fade * Mathf.Lerp(0.26f, 0.54f, tier), Mathf.Lerp(4.5f, 8.8f, tier));

            if (releaseCoreRenderer != null)
            {
                releaseCoreRenderer.transform.localScale = new Vector3(0.14f, 0.14f, 1f) * Mathf.Lerp(1.4f, 0.45f, normalized) * (1f + punch * 0.22f);
            }

            if (releaseHaloRenderer != null)
            {
                releaseHaloRenderer.transform.localScale = new Vector3(0.34f, 0.34f, 1f) * Mathf.Lerp(0.8f, 2.4f + tier * 0.9f, normalized);
            }

            if (releaseStreakRenderer != null)
            {
                releaseStreakRenderer.transform.localScale = new Vector3(Mathf.Lerp(0.48f, 1.15f + tier * 0.45f, normalized), Mathf.Lerp(0.08f, 0.22f, punch), 1f);
            }

            if (releaseLight != null)
            {
                releaseLight.color = Color.Lerp(energy, hot, 0.35f);
                releaseLight.intensity = Mathf.Lerp(6.8f, 0f, normalized) * Mathf.Lerp(0.72f, 1.25f, tier);
                releaseLight.range = Mathf.Lerp(3.4f, 7.2f, tier);
            }

            Camera targetCamera = Camera.main;
            if (targetCamera != null)
            {
                FaceChargeTransform(releaseCoreRenderer != null ? releaseCoreRenderer.transform : null, targetCamera);
                FaceChargeTransform(releaseHaloRenderer != null ? releaseHaloRenderer.transform : null, targetCamera);
                FaceChargeTransform(releaseStreakRenderer != null ? releaseStreakRenderer.transform : null, targetCamera);
            }
        }

        private void EnsureLegendaryReleaseVfx()
        {
            if (weaponRoot == null)
            {
                return;
            }

            EnsureLegendaryChargeVfx();
            if (releaseEffectRoot == null)
            {
                Transform found = weaponRoot.Find(LegendaryReleaseEffectName);
                if (found != null)
                {
                    releaseEffectRoot = found;
                }
            }

            if (releaseEffectRoot == null)
            {
                GameObject root = new GameObject(LegendaryReleaseEffectName);
                releaseEffectRoot = root.transform;
                releaseEffectRoot.SetParent(weaponRoot);
                releaseEffectRoot.localPosition = Vector3.zero;
                releaseEffectRoot.localRotation = Quaternion.identity;
                releaseEffectRoot.localScale = Vector3.one;
            }

            if (releaseCoreRenderer == null)
            {
                releaseCoreRenderer = CreateChargeQuad("Legendary Release Core", ChargeMuzzlePosition, new Vector3(0.18f, 0.18f, 1f), releaseEffectRoot);
            }

            if (releaseHaloRenderer == null)
            {
                releaseHaloRenderer = CreateChargeQuad("Legendary Release Halo", ChargeMuzzlePosition, new Vector3(0.38f, 0.38f, 1f), releaseEffectRoot);
            }

            if (releaseStreakRenderer == null)
            {
                releaseStreakRenderer = CreateChargeQuad("Legendary Release Streak", ChargeTubePosition, new Vector3(0.72f, 0.12f, 1f), releaseEffectRoot);
            }

            if (releaseLight == null)
            {
                GameObject lightObject = new GameObject("Legendary Release Light");
                lightObject.transform.SetParent(releaseEffectRoot);
                lightObject.transform.localPosition = ChargeMuzzlePosition;
                lightObject.transform.localRotation = Quaternion.identity;
                lightObject.transform.localScale = Vector3.one;
                releaseLight = lightObject.AddComponent<Light>();
                releaseLight.type = LightType.Point;
                releaseLight.shadows = LightShadows.None;
            }
        }

        private void EnsureLegendaryChargeVfx()
        {
            if (weaponRoot == null)
            {
                return;
            }

            if (chargePulseSeed <= 0f)
            {
                chargePulseSeed = Random.value * 23f + 0.5f;
            }

            if (chargeTexture == null)
            {
                chargeTexture = CreateChargeTexture();
            }

            if (chargeEffectMaterial == null)
            {
                Shader shader = Shader.Find("Legacy Shaders/Particles/Additive");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }

                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                chargeEffectMaterial = new Material(shader)
                {
                    name = "NR_Runtime_LegendaryChargeVFX",
                    hideFlags = HideFlags.HideAndDontSave,
                    renderQueue = 3120
                };

                if (chargeEffectMaterial.HasProperty("_MainTex"))
                {
                    chargeEffectMaterial.SetTexture("_MainTex", chargeTexture);
                }
            }

            if (chargeEffectRoot == null)
            {
                Transform found = weaponRoot.Find(LegendaryChargeEffectName);
                if (found != null)
                {
                    chargeEffectRoot = found;
                }
            }

            if (chargeEffectRoot == null)
            {
                GameObject root = new GameObject(LegendaryChargeEffectName);
                chargeEffectRoot = root.transform;
                chargeEffectRoot.SetParent(weaponRoot);
                chargeEffectRoot.localPosition = Vector3.zero;
                chargeEffectRoot.localRotation = Quaternion.identity;
                chargeEffectRoot.localScale = Vector3.one;
            }

            if (chargeMuzzleCoreRenderer == null)
            {
                chargeMuzzleCoreRenderer = CreateChargeQuad("Legendary Charge Core", ChargeMuzzlePosition, new Vector3(0.14f, 0.14f, 1f));
            }

            if (chargeMuzzleHaloRenderer == null)
            {
                chargeMuzzleHaloRenderer = CreateChargeQuad("Legendary Charge Halo", ChargeMuzzlePosition, new Vector3(0.34f, 0.34f, 1f));
            }

            if (chargeTubeRenderer == null)
            {
                chargeTubeRenderer = CreateChargeQuad("Legendary Charge Tube Pulse", ChargeTubePosition, new Vector3(0.58f, 0.16f, 1f));
            }

            if (chargeLight == null)
            {
                GameObject lightObject = new GameObject("Legendary Charge Light");
                lightObject.transform.SetParent(chargeEffectRoot);
                lightObject.transform.localPosition = ChargeMuzzlePosition;
                lightObject.transform.localRotation = Quaternion.identity;
                lightObject.transform.localScale = Vector3.one;
                chargeLight = lightObject.AddComponent<Light>();
                chargeLight.type = LightType.Point;
                chargeLight.shadows = LightShadows.None;
            }

            if (chargeParticles == null)
            {
                GameObject particleObject = new GameObject("Legendary Charge Spark Pull");
                particleObject.transform.SetParent(chargeEffectRoot);
                particleObject.transform.localPosition = ChargeMuzzlePosition;
                particleObject.transform.localRotation = Quaternion.identity;
                particleObject.transform.localScale = Vector3.one;
                chargeParticles = particleObject.AddComponent<ParticleSystem>();
                chargeParticleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
                chargeParticleRenderer.sharedMaterial = chargeEffectMaterial;
                chargeParticleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                chargeParticleRenderer.shadowCastingMode = ShadowCastingMode.Off;
                chargeParticleRenderer.receiveShadows = false;

                ParticleSystem.MainModule main = chargeParticles.main;
                main.loop = true;
                main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 96;

                ParticleSystem.ShapeModule shape = chargeParticles.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.22f;
                shape.radiusThickness = 0.35f;

                ParticleSystem.NoiseModule noise = chargeParticles.noise;
                noise.enabled = true;
                noise.strength = 0.045f;
                noise.frequency = 0.85f;
                noise.scrollSpeed = 0.22f;

                ParticleSystem.VelocityOverLifetimeModule velocity = chargeParticles.velocityOverLifetime;
                velocity.enabled = true;
                velocity.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
                velocity.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.08f);
                velocity.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.03f);
            }
            else if (chargeParticleRenderer == null)
            {
                chargeParticleRenderer = chargeParticles.GetComponent<ParticleSystemRenderer>();
            }
        }

        private MeshRenderer CreateChargeQuad(string name, Vector3 localPosition, Vector3 localScale)
        {
            return CreateChargeQuad(name, localPosition, localScale, chargeEffectRoot);
        }

        private MeshRenderer CreateChargeQuad(string name, Vector3 localPosition, Vector3 localScale, Transform parent)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            quad.transform.SetParent(parent);
            quad.transform.localPosition = localPosition;
            quad.transform.localRotation = Quaternion.identity;
            quad.transform.localScale = localScale;

            Collider collider = quad.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = chargeEffectMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private void ApplyLegendaryChargeVfx(float chargeSeconds, int chargeMultiplier)
        {
            float progress = Mathf.Clamp01(chargeSeconds / 3f);
            float tier = chargeMultiplier >= 12 ? 1f : chargeMultiplier >= 8 ? 0.74f : chargeMultiplier >= 4 ? 0.46f : progress * 0.34f;
            float pulse = 1f + Mathf.Sin((Time.time + chargePulseSeed) * Mathf.Lerp(8f, 15f, progress)) * Mathf.Lerp(0.06f, 0.14f, progress);
            Color gold = LootRarityStyle.GetColor(LootRarity.Legendary);
            Color energy = Color.Lerp(new Color(1f, 0f, 0.86f), gold, 0.42f + progress * 0.22f);
            Color hot = Color.Lerp(energy, Color.white, 0.18f + progress * 0.22f);

            SetChargeEffectsActive(true);
            ApplyChargeRenderer(chargeMuzzleCoreRenderer, hot, Mathf.Lerp(0.38f, 0.9f, progress) * pulse, Mathf.Lerp(2.8f, 7.2f, tier));
            ApplyChargeRenderer(chargeMuzzleHaloRenderer, gold, Mathf.Lerp(0.16f, 0.58f, progress) * pulse, Mathf.Lerp(2.2f, 6.5f, tier));
            ApplyChargeRenderer(chargeTubeRenderer, energy, Mathf.Lerp(0.10f, 0.44f, progress) * pulse, Mathf.Lerp(2.1f, 5.4f, tier));

            if (chargeMuzzleCoreRenderer != null)
            {
                chargeMuzzleCoreRenderer.transform.localScale = new Vector3(0.12f, 0.12f, 1f) * Mathf.Lerp(0.86f, 1.55f, progress) * pulse;
            }

            if (chargeMuzzleHaloRenderer != null)
            {
                chargeMuzzleHaloRenderer.transform.localScale = new Vector3(0.32f, 0.32f, 1f) * Mathf.Lerp(0.8f, 1.85f, progress) * pulse;
            }

            if (chargeTubeRenderer != null)
            {
                chargeTubeRenderer.transform.localScale = new Vector3(Mathf.Lerp(0.34f, 0.72f, progress), Mathf.Lerp(0.08f, 0.20f, progress), 1f) * pulse;
            }

            if (chargeLight != null)
            {
                chargeLight.color = Color.Lerp(energy, gold, 0.45f);
                chargeLight.intensity = Mathf.Lerp(0.3f, 4.8f, tier) * pulse;
                chargeLight.range = Mathf.Lerp(1.8f, 5.6f, tier);
            }

            if (chargeParticles != null)
            {
                ParticleSystem.MainModule main = chargeParticles.main;
                main.startColor = new ParticleSystem.MinMaxGradient(WithAlpha(energy, 0.72f), WithAlpha(Color.white, 0.82f));
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, Mathf.Lerp(0.34f, 0.72f, progress));
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, Mathf.Lerp(0.12f, 0.34f, progress));
                main.startSize = new ParticleSystem.MinMaxCurve(0.012f, Mathf.Lerp(0.028f, 0.064f, tier));

                ParticleSystem.EmissionModule emission = chargeParticles.emission;
                emission.enabled = true;
                emission.rateOverTime = Mathf.Lerp(8f, 44f, tier);

                if (!chargeParticles.isPlaying)
                {
                    chargeParticles.Play(true);
                }
            }
        }

        private void ApplyChargeRenderer(Renderer renderer, Color color, float alpha, float emissionIntensity)
        {
            if (renderer == null)
            {
                return;
            }

            if (chargePropertyBlock == null)
            {
                chargePropertyBlock = new MaterialPropertyBlock();
            }

            Color surface = WithAlpha(color, Mathf.Clamp01(alpha));
            Color emission = color * emissionIntensity;
            renderer.GetPropertyBlock(chargePropertyBlock);
            chargePropertyBlock.SetColor("_Color", surface);
            chargePropertyBlock.SetColor("_TintColor", surface);
            chargePropertyBlock.SetColor("_EmissionColor", emission);
            renderer.SetPropertyBlock(chargePropertyBlock);
        }

        private void SetChargeEffectsActive(bool active)
        {
            if (chargeEffectRoot != null)
            {
                chargeEffectRoot.gameObject.SetActive(active);
            }

            if (chargeLight != null)
            {
                chargeLight.enabled = active;
            }

            if (chargeParticles == null)
            {
                return;
            }

            if (active)
            {
                if (!chargeParticles.isPlaying)
                {
                    chargeParticles.Play(true);
                }
            }
            else
            {
                chargeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void SetReleaseEffectsActive(bool active)
        {
            if (releaseEffectRoot != null)
            {
                releaseEffectRoot.gameObject.SetActive(active);
            }

            if (releaseLight != null)
            {
                releaseLight.enabled = active;
            }
        }

        private void FaceChargeQuads()
        {
            if (chargeEffectRoot == null || !chargeEffectRoot.gameObject.activeInHierarchy)
            {
                return;
            }

            Camera targetCamera = Camera.main;
            if (targetCamera == null)
            {
                return;
            }

            FaceChargeTransform(chargeMuzzleCoreRenderer != null ? chargeMuzzleCoreRenderer.transform : null, targetCamera);
            FaceChargeTransform(chargeMuzzleHaloRenderer != null ? chargeMuzzleHaloRenderer.transform : null, targetCamera);
            FaceChargeTransform(chargeTubeRenderer != null ? chargeTubeRenderer.transform : null, targetCamera);
        }

        private static void FaceChargeTransform(Transform target, Camera targetCamera)
        {
            if (target == null)
            {
                return;
            }

            Vector3 direction = targetCamera.transform.position - target.position;
            if (direction.sqrMagnitude > 0.0001f)
            {
                target.rotation = Quaternion.LookRotation(direction.normalized, targetCamera.transform.up);
            }
        }

        private static Texture2D CreateChargeTexture()
        {
            const int textureSize = 64;
            Texture2D texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                name = "NR_Runtime_Legendary_Charge_Glow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float u = (x + 0.5f) / textureSize * 2f - 1f;
                    float v = (y + 0.5f) / textureSize * 2f - 1f;
                    float distance = Mathf.Sqrt((u * u) + (v * v));
                    float soft = Mathf.Clamp01(1f - distance);
                    float core = Mathf.Clamp01(1f - distance * 3.1f);
                    float alpha = Mathf.Clamp01((soft * soft * 0.66f) + (core * 0.34f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply(false, true);
            return texture;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static void DestroyRuntimeObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private Vector2 ReadLocalLookSway()
        {
            if (localPlayer == null || GameplayCursorLock.IsGameplayInputBlocked)
            {
                return Vector2.zero;
            }

            float x = Mathf.Clamp(Input.GetAxis("Mouse X"), -2f, 2f) * swayPositionAmount;
            float y = Mathf.Clamp(Input.GetAxis("Mouse Y"), -2f, 2f) * swayPositionAmount;
            return new Vector2(x, y);
        }

        private void AnimateBarrel()
        {
            if (barrel == null)
            {
                return;
            }

            float chamberPulse = Mathf.Clamp01(heatPulse + fireImpulse * 0.52f + reloadPulse * 0.36f);
            Vector3 targetPosition = barrelBasePosition
                + Vector3.forward * (0.16f * aimBlend + reloadPulse * 0.035f)
                + Vector3.back * (0.08f * recoil + fireImpulse * 0.045f);
            Vector3 aimedScale = new Vector3(barrelBaseScale.x * 1.12f, barrelBaseScale.y * 1.18f, barrelBaseScale.z * 1.12f);
            Vector3 pulseScale = new Vector3(barrelBaseScale.x * (1.04f + chamberPulse * 0.12f), barrelBaseScale.y * (1.05f + chamberPulse * 0.16f), barrelBaseScale.z * (1.02f + chamberPulse * 0.10f));
            Vector3 targetScale = Vector3.Lerp(Vector3.Lerp(barrelBaseScale, aimedScale, aimBlend), pulseScale, chamberPulse * 0.58f);
            barrel.localPosition = Vector3.Lerp(barrel.localPosition, targetPosition, poseBlendSpeed * Time.deltaTime);
            barrel.localScale = Vector3.Lerp(barrel.localScale, targetScale, poseBlendSpeed * Time.deltaTime);
        }

        private void AnimateFins()
        {
            AnimateFin(leftFin, -1f);
            AnimateFin(rightFin, 1f);
        }

        private void AnimateFin(Transform fin, float side)
        {
            if (fin == null)
            {
                return;
            }

            Vector3 closedPosition = new Vector3(side * 0.13f, 0f, 0.04f);
            Vector3 openPosition = new Vector3(side * 0.25f, 0f, 0.1f);
            Vector3 closedScale = new Vector3(0.035f, 0.075f, 0.28f);
            Vector3 openScale = new Vector3(0.045f, 0.075f, 0.48f);
            Quaternion closedRotation = Quaternion.identity;
            Quaternion openRotation = Quaternion.Euler(0f, side * 10f, side * 16f);
            float reactiveOpen = Mathf.Clamp01(aimBlend + heatPulse * 0.26f + reloadPulse * 0.42f);

            fin.localPosition = Vector3.Lerp(fin.localPosition, Vector3.Lerp(closedPosition, openPosition, reactiveOpen), poseBlendSpeed * Time.deltaTime);
            fin.localScale = Vector3.Lerp(fin.localScale, Vector3.Lerp(closedScale, openScale, reactiveOpen), poseBlendSpeed * Time.deltaTime);
            fin.localRotation = Quaternion.Slerp(fin.localRotation, Quaternion.Slerp(closedRotation, openRotation, reactiveOpen), poseBlendSpeed * Time.deltaTime);
        }

        private void CreateMissingFins()
        {
            Material material = ResolveWeaponMaterial();
            if (leftFin == null)
            {
                leftFin = CreateFin("Left Aim Fin", -1f, material);
            }

            if (rightFin == null)
            {
                rightFin = CreateFin("Right Aim Fin", 1f, material);
            }
        }

        private Transform CreateFin(string finName, float side, Material material)
        {
            GameObject finObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            finObject.name = finName;
            finObject.transform.SetParent(weaponRoot);
            finObject.transform.localPosition = new Vector3(side * 0.13f, 0f, 0.04f);
            finObject.transform.localRotation = Quaternion.identity;
            finObject.transform.localScale = new Vector3(0.035f, 0.075f, 0.28f);

            Collider collider = finObject.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer renderer = finObject.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            return finObject.transform;
        }

        private Material ResolveWeaponMaterial()
        {
            if (weaponRoot == null)
            {
                return null;
            }

            Renderer renderer = weaponRoot.GetComponentInChildren<Renderer>(true);
            return renderer != null ? renderer.sharedMaterial : null;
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
    }
}
