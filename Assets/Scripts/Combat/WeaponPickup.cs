using System.Collections;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    [RequireComponent(typeof(Collider))]
    public sealed class WeaponPickup : MonoBehaviour
    {
        [SerializeField] private Projectile projectilePrefab;
        [SerializeField] private GameObject muzzleFlashPrefab;
        [SerializeField] private LootRarity rarity = LootRarity.Common;
        [SerializeField] private int magazineAmmo = -1;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Light pickupLight;
        [SerializeField] private bool respawnAfterCollect;
        [SerializeField] private float respawnDelay = 18f;
        [SerializeField] private float rotateSpeed = 80f;
        [SerializeField] private float bobHeight = 0.18f;
        [SerializeField] private float bobSpeed = 2.4f;
        [SerializeField] private float swappedPickupLockDuration = 0.45f;
        [SerializeField] private float droppedOwnerIgnoreDuration = 0.7f;
        [SerializeField] private float droppedThrowDistance = 1.55f;
        [SerializeField] private float droppedSettleDuration = 0.28f;
        [SerializeField] private float droppedArcHeight = 0.55f;
        [SerializeField] private float droppedSpinBoostSpeed = 420f;
        [SerializeField] private float droppedSpinBoostDuration = 0.72f;

        private Collider pickupCollider;
        private NeonBlasterModelVisual modelVisual;
        private BlasterRarityVisual rarityVisual;
        private Vector3 visualStartPosition;
        private Transform ignoredCollectorRoot;
        private float ignoreCollectorUntil;
        private float pickupLockedUntil;
        private float spinBoostUntil;
        private float visualSpinDirection = 1f;
        private Coroutine dropRoutine;

        public bool IsAvailable { get; private set; } = true;
        public Vector3 PickupPosition => transform.position;
        public LootRarity Rarity => rarity;
        public NeonBlasterStats Stats => NeonBlasterBalance.GetStats(rarity);
        public string DisplayName => Stats.DisplayName;
        public string Description => NeonBlasterBalance.GetDescription(Stats);
        public Sprite IconSprite => Stats.IconSprite;
        public int MagazineAmmo => ResolveMagazineAmmo(rarity, magazineAmmo);
        public float RequiredHoldSeconds => GetRequiredHoldSeconds(rarity);

        private void Awake()
        {
            pickupCollider = GetComponent<Collider>();
            pickupCollider.isTrigger = true;

            if (visualRoot != null)
            {
                visualStartPosition = visualRoot.transform.localPosition;
            }

            EnsurePhysicalVisual();
            ApplyRarityVisual();
            SetAvailable(true);
        }

        private void Update()
        {
            if (!IsAvailable || visualRoot == null)
            {
                return;
            }

            float spinSpeed = rotateSpeed;
            if (Time.time < spinBoostUntil)
            {
                float duration = Mathf.Max(0.01f, droppedSpinBoostDuration);
                float normalized = Mathf.Clamp01((spinBoostUntil - Time.time) / duration);
                spinSpeed += droppedSpinBoostSpeed * normalized;
            }

            visualRoot.transform.Rotate(Vector3.up, spinSpeed * visualSpinDirection * Time.deltaTime, Space.World);
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            visualRoot.transform.localPosition = visualStartPosition + Vector3.up * bob;
        }

        public void Configure(Projectile projectile, GameObject flashPrefab)
        {
            if (projectile != null)
            {
                projectilePrefab = projectile;
            }

            if (flashPrefab != null)
            {
                muzzleFlashPrefab = flashPrefab;
            }

            EnsurePhysicalVisual();
            ApplyRarityVisual();
        }

        public void Configure(Projectile projectile, GameObject flashPrefab, LootRarity lootRarity)
        {
            Configure(projectile, flashPrefab, lootRarity, -1);
        }

        public void Configure(Projectile projectile, GameObject flashPrefab, LootRarity lootRarity, int loadedMagazineAmmo)
        {
            if (projectile != null)
            {
                projectilePrefab = projectile;
            }

            if (flashPrefab != null)
            {
                muzzleFlashPrefab = flashPrefab;
            }

            rarity = lootRarity;
            magazineAmmo = loadedMagazineAmmo < 0 ? NeonBlasterBalance.GetStats(rarity).MagazineSize : Mathf.Clamp(loadedMagazineAmmo, 0, NeonBlasterBalance.GetStats(rarity).MagazineSize);
            EnsurePhysicalVisual();
            ApplyRarityVisual();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!CanBeCollectedBy(other != null ? other.gameObject : null))
            {
                return;
            }

            if (other.GetComponentInParent<LocalPlayerMarker>() != null)
            {
                return;
            }

            WeaponLoadout loadout = other.GetComponentInParent<WeaponLoadout>();
            if (!ShouldAutoCollect(loadout))
            {
                return;
            }

            TryCollect(other.gameObject);
        }

        public bool TryCollect(GameObject collector)
        {
            if (!CanBeCollectedBy(collector))
            {
                return false;
            }

            SimpleHealth health = collector.GetComponentInParent<SimpleHealth>();
            if (health != null && !health.IsAlive)
            {
                return false;
            }

            WeaponLoadout loadout = collector.GetComponentInParent<WeaponLoadout>();
            if (loadout == null)
            {
                return false;
            }

            bool hadPreviousWeapon = loadout.HasWeapon;
            LootRarity droppedRarity = hadPreviousWeapon ? loadout.CurrentRarity : LootRarity.Common;
            int droppedMagazineAmmo = hadPreviousWeapon ? loadout.CurrentMagazineAmmo : 0;
            Projectile droppedProjectile = hadPreviousWeapon ? loadout.ProjectilePrefab : projectilePrefab;
            GameObject droppedMuzzleFlash = hadPreviousWeapon ? loadout.MuzzleFlashPrefab : muzzleFlashPrefab;

            if (!loadout.GrantWeapon(projectilePrefab, muzzleFlashPrefab, rarity, MagazineAmmo))
            {
                return false;
            }

            BlasterAudioFeedback.PlayPickupAt(transform.position, rarity);
            if (hadPreviousWeapon)
            {
                Configure(droppedProjectile, droppedMuzzleFlash, droppedRarity, droppedMagazineAmmo);
                PresentDroppedWeapon(collector);
                return true;
            }

            if (respawnAfterCollect)
            {
                StartCoroutine(Respawn());
            }
            else
            {
                SetAvailable(false);
            }

            return true;
        }

        private bool ShouldAutoCollect(WeaponLoadout loadout)
        {
            if (loadout == null)
            {
                return false;
            }

            if (MagazineAmmo <= 0)
            {
                return false;
            }

            if (!loadout.HasWeapon || loadout.IsOutOfAllAmmo)
            {
                return true;
            }

            return (int)rarity > (int)loadout.CurrentRarity;
        }

        private IEnumerator Respawn()
        {
            SetAvailable(false);
            yield return new WaitForSeconds(respawnDelay);
            ClearPickupLock();
            SetAvailable(true);
        }

        public bool CanBeCollectedBy(GameObject collector)
        {
            if (!IsAvailable || collector == null)
            {
                return false;
            }

            if (Time.time < pickupLockedUntil)
            {
                return false;
            }

            if (ignoredCollectorRoot != null && Time.time < ignoreCollectorUntil)
            {
                Transform collectorRoot = ResolveCollectorRoot(collector);
                if (collectorRoot == ignoredCollectorRoot || collectorRoot.IsChildOf(ignoredCollectorRoot) || ignoredCollectorRoot.IsChildOf(collectorRoot))
                {
                    return false;
                }
            }

            if (Time.time >= ignoreCollectorUntil)
            {
                ignoredCollectorRoot = null;
            }

            return true;
        }

        private void SetAvailable(bool available)
        {
            IsAvailable = available;

            if (pickupCollider != null)
            {
                pickupCollider.enabled = available;
            }

            if (visualRoot != null)
            {
                visualRoot.SetActive(available);
            }

            if (pickupLight != null)
            {
                pickupLight.enabled = available;
            }

            if (!available)
            {
                ClearPickupLock();
                if (dropRoutine != null)
                {
                    StopCoroutine(dropRoutine);
                    dropRoutine = null;
                }
            }
        }

        private void ApplyRarityVisual()
        {
            if (pickupLight == null)
            {
                return;
            }

            Color rarityColor = LootRarityStyle.GetColor(rarity);
            pickupLight.color = rarityColor;
            pickupLight.intensity = rarity == LootRarity.Legendary ? 2.35f : rarity == LootRarity.Epic ? 2.05f : rarity == LootRarity.Rare ? 1.82f : 1.62f;
            pickupLight.range = rarity == LootRarity.Legendary ? 4.8f : rarity == LootRarity.Epic ? 4.2f : rarity == LootRarity.Rare ? 3.65f : 3.25f;
            EnsurePhysicalVisual();
        }

        private void EnsurePhysicalVisual()
        {
            if (visualRoot == null)
            {
                return;
            }

            if (rarityVisual == null)
            {
                rarityVisual = visualRoot.GetComponentInChildren<BlasterRarityVisual>(true);
            }

            if (rarityVisual != null)
            {
                rarityVisual.SetRarity(rarity);
                return;
            }

            if (modelVisual == null)
            {
                modelVisual = visualRoot.GetComponent<NeonBlasterModelVisual>();
            }

            if (modelVisual == null)
            {
                modelVisual = visualRoot.AddComponent<NeonBlasterModelVisual>();
            }

            modelVisual.Configure(rarity, true);
        }

        private static int ResolveMagazineAmmo(LootRarity lootRarity, int loadedMagazineAmmo)
        {
            NeonBlasterStats stats = NeonBlasterBalance.GetStats(lootRarity);
            return loadedMagazineAmmo < 0
                ? stats.MagazineSize
                : Mathf.Clamp(loadedMagazineAmmo, 0, stats.MagazineSize);
        }

        private void PresentDroppedWeapon(GameObject collector)
        {
            Vector3 fallback = collector != null ? collector.transform.position + Vector3.up * 0.12f : transform.position;
            Vector3 startPosition = ResolveThrowStartPosition(collector, fallback);
            Vector3 endPosition = ResolveDropPosition(collector, fallback);
            Quaternion startRotation = Quaternion.Euler(Random.Range(-10f, 16f), Random.Range(0f, 360f), Random.Range(-8f, 8f));
            Quaternion endRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            ignoredCollectorRoot = ResolveCollectorRoot(collector);
            float now = Time.time;
            pickupLockedUntil = now + Mathf.Max(0.05f, swappedPickupLockDuration);
            ignoreCollectorUntil = now + Mathf.Max(swappedPickupLockDuration, droppedOwnerIgnoreDuration);
            visualSpinDirection = Random.value < 0.5f ? -1f : 1f;
            spinBoostUntil = now + Mathf.Max(0.01f, droppedSpinBoostDuration);

            if (dropRoutine != null)
            {
                StopCoroutine(dropRoutine);
            }

            transform.position = startPosition;
            transform.rotation = startRotation;
            SetAvailable(true);
            dropRoutine = StartCoroutine(PlayDroppedWeaponSettle(startPosition, endPosition, startRotation, endRotation));
        }

        private IEnumerator PlayDroppedWeaponSettle(Vector3 startPosition, Vector3 endPosition, Quaternion startRotation, Quaternion endRotation)
        {
            float duration = Mathf.Max(0.01f, droppedSettleDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                Vector3 position = Vector3.Lerp(startPosition, endPosition, eased);
                position.y += Mathf.Sin(t * Mathf.PI) * droppedArcHeight;

                transform.position = position;
                transform.rotation = Quaternion.Slerp(startRotation, endRotation, eased);
                yield return null;
            }

            transform.position = endPosition;
            transform.rotation = endRotation;
            dropRoutine = null;
        }

        private Vector3 ResolveDropPosition(GameObject collector, Vector3 fallbackPosition)
        {
            if (collector == null)
            {
                return fallbackPosition;
            }

            Vector3 forward = collector.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude <= 0.01f)
            {
                forward = Vector3.forward;
            }

            forward.Normalize();
            Vector3 requested = collector.transform.position + forward * Mathf.Max(0.65f, droppedThrowDistance);
            Vector3 origin = requested + Vector3.up * 3f;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 8f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(collector.transform))
                {
                    continue;
                }

                if (hit.collider.GetComponentInParent<SimpleHealth>() != null)
                {
                    continue;
                }

                return hit.point + Vector3.up * 0.12f;
            }

            return fallbackPosition;
        }

        private static Vector3 ResolveThrowStartPosition(GameObject collector, Vector3 fallbackPosition)
        {
            if (collector == null)
            {
                return fallbackPosition;
            }

            Vector3 right = collector.transform.right;
            right.y = 0f;
            if (right.sqrMagnitude <= 0.01f)
            {
                right = Vector3.right;
            }

            right.Normalize();
            return collector.transform.position + Vector3.up * 1.25f + right * 0.28f;
        }

        private static Transform ResolveCollectorRoot(GameObject collector)
        {
            if (collector == null)
            {
                return null;
            }

            SimpleHealth health = collector.GetComponentInParent<SimpleHealth>();
            if (health != null)
            {
                return health.transform;
            }

            WeaponLoadout loadout = collector.GetComponentInParent<WeaponLoadout>();
            return loadout != null ? loadout.transform : collector.transform.root;
        }

        private void ClearPickupLock()
        {
            ignoredCollectorRoot = null;
            ignoreCollectorUntil = 0f;
            pickupLockedUntil = 0f;
            spinBoostUntil = 0f;
            visualSpinDirection = 1f;
        }

        public static float GetRequiredHoldSeconds(LootRarity lootRarity)
        {
            switch (lootRarity)
            {
                case LootRarity.Rare:
                    return 0.5f;
                case LootRarity.Epic:
                    return 0.75f;
                case LootRarity.Legendary:
                    return 1f;
                default:
                    return 0.25f;
            }
        }
    }
}
