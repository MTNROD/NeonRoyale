using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class WeaponVisualController : MonoBehaviour
    {
        private const string EquippedVisualResourcePath = "Items/World/Blaster/Visuals/NR_Item_NeonBlaster_EquippedVisual";

        [SerializeField] private Transform weaponRoot;
        [SerializeField] private Transform barrel;
        [SerializeField] private Transform leftFin;
        [SerializeField] private Transform rightFin;
        [SerializeField] private float poseBlendSpeed = 14f;
        [SerializeField] private float recoilKick = 0.16f;
        [SerializeField] private float recoilRecoverySpeed = 10f;
        [SerializeField] private float swayPositionAmount = 0.018f;
        [SerializeField] private float swayRotationAmount = 1.8f;

        public const string EquippedVisualName = "Equipped Energy Blaster";

        private static readonly Vector3 HipPosition = new Vector3(0.78f, 1.24f, 0.54f);
        private static readonly Vector3 AimPosition = new Vector3(0.72f, 1.34f, 0.78f);
        private static readonly Vector3 HipEuler = new Vector3(6f, -8f, -4f);
        private static readonly Vector3 AimEuler = new Vector3(0f, -3f, -2f);

        private WeaponLoadout loadout;
        private ThirdPersonMotor motor;
        private EnergyWeapon subscribedWeapon;
        private LocalPlayerMarker localPlayer;
        private NeonBlasterModelVisual physicalModel;
        private BlasterRarityVisual rarityVisual;
        private Vector3 barrelBasePosition;
        private Vector3 barrelBaseScale;
        private float aimBlend;
        private float recoil;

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
        }

        private void Update()
        {
            RefreshRuntimeReferences();
            EnsureVisualReferences();
            SyncPhysicalModelRarity();
            SyncWeaponSubscription();

            if (weaponRoot == null || (loadout != null && !loadout.HasWeapon))
            {
                return;
            }

            bool isAiming = motor != null && motor.IsAiming;
            aimBlend = Mathf.MoveTowards(aimBlend, isAiming ? 1f : 0f, poseBlendSpeed * Time.deltaTime);
            recoil = Mathf.MoveTowards(recoil, 0f, recoilRecoverySpeed * Time.deltaTime);

            Vector2 lookSway = ReadLocalLookSway();
            Vector3 targetPosition = Vector3.Lerp(HipPosition, AimPosition, aimBlend);
            targetPosition += new Vector3(-lookSway.x, -lookSway.y, -recoil * recoilKick);

            Vector3 targetEuler = Vector3.Lerp(HipEuler, AimEuler, aimBlend);
            targetEuler += new Vector3(lookSway.y * swayRotationAmount, -lookSway.x * swayRotationAmount, -recoil * 5f);

            weaponRoot.localPosition = Vector3.Lerp(weaponRoot.localPosition, targetPosition, poseBlendSpeed * Time.deltaTime);
            weaponRoot.localRotation = Quaternion.Slerp(weaponRoot.localRotation, Quaternion.Euler(targetEuler), poseBlendSpeed * Time.deltaTime);

            AnimateBarrel();
            AnimateFins();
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
            }

            EnsureVisualReferences();
        }

        public void PlayEquipPulse()
        {
            recoil = Mathf.Max(recoil, 0.35f);
        }

        public void PlayFireRecoil()
        {
            recoil = 1f;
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

            weaponRoot.localPosition = HipPosition;
            weaponRoot.localRotation = Quaternion.Euler(HipEuler);
            weaponRoot.localScale = Vector3.one;
            return weaponRoot.gameObject;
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
                if (renderer == null || renderer.GetComponentInParent<BlasterRarityVisual>() != null)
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
            PlayFireRecoil();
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

            Vector3 targetPosition = barrelBasePosition + Vector3.forward * (0.16f * aimBlend) + Vector3.back * (0.08f * recoil);
            Vector3 targetScale = Vector3.Lerp(barrelBaseScale, new Vector3(barrelBaseScale.x * 1.12f, barrelBaseScale.y * 1.18f, barrelBaseScale.z * 1.12f), aimBlend);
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

            fin.localPosition = Vector3.Lerp(fin.localPosition, Vector3.Lerp(closedPosition, openPosition, aimBlend), poseBlendSpeed * Time.deltaTime);
            fin.localScale = Vector3.Lerp(fin.localScale, Vector3.Lerp(closedScale, openScale, aimBlend), poseBlendSpeed * Time.deltaTime);
            fin.localRotation = Quaternion.Slerp(fin.localRotation, Quaternion.Slerp(closedRotation, openRotation, aimBlend), poseBlendSpeed * Time.deltaTime);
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
    }
}
