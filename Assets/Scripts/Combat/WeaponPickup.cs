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
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Light pickupLight;
        [SerializeField] private float respawnDelay = 18f;
        [SerializeField] private float rotateSpeed = 80f;
        [SerializeField] private float bobHeight = 0.18f;
        [SerializeField] private float bobSpeed = 2.4f;

        private Collider pickupCollider;
        private NeonBlasterModelVisual modelVisual;
        private BlasterRarityVisual rarityVisual;
        private Vector3 visualStartPosition;

        public bool IsAvailable { get; private set; } = true;
        public Vector3 PickupPosition => transform.position;
        public LootRarity Rarity => rarity;
        public NeonBlasterStats Stats => NeonBlasterBalance.GetStats(rarity);
        public string DisplayName => Stats.DisplayName;
        public string Description => NeonBlasterBalance.GetDescription(Stats);
        public Sprite IconSprite => Stats.IconSprite;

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

            visualRoot.transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            visualRoot.transform.localPosition = visualStartPosition + Vector3.up * bob;
        }

        public void Configure(Projectile projectile, GameObject flashPrefab)
        {
            projectilePrefab = projectile;
            muzzleFlashPrefab = flashPrefab;
            EnsurePhysicalVisual();
            ApplyRarityVisual();
        }

        public void Configure(Projectile projectile, GameObject flashPrefab, LootRarity lootRarity)
        {
            projectilePrefab = projectile;
            muzzleFlashPrefab = flashPrefab;
            rarity = lootRarity;
            EnsurePhysicalVisual();
            ApplyRarityVisual();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsAvailable)
            {
                return;
            }

            if (other.GetComponentInParent<LocalPlayerMarker>() != null)
            {
                return;
            }

            TryCollect(other.gameObject);
        }

        public bool TryCollect(GameObject collector)
        {
            if (!IsAvailable || collector == null)
            {
                return false;
            }

            WeaponLoadout loadout = collector.GetComponentInParent<WeaponLoadout>();
            if (loadout == null || !loadout.CanReplaceWith(rarity))
            {
                return false;
            }

            if (!loadout.GrantWeapon(projectilePrefab, muzzleFlashPrefab, rarity))
            {
                return false;
            }

            StartCoroutine(Respawn());
            return true;
        }

        private IEnumerator Respawn()
        {
            SetAvailable(false);
            yield return new WaitForSeconds(respawnDelay);
            SetAvailable(true);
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
        }

        private void ApplyRarityVisual()
        {
            if (pickupLight == null)
            {
                return;
            }

            Color rarityColor = LootRarityStyle.GetColor(rarity);
            pickupLight.color = rarityColor;
            pickupLight.intensity = rarity == LootRarity.Legendary ? 3.2f : rarity == LootRarity.Epic ? 2.8f : rarity == LootRarity.Rare ? 2.45f : 2.2f;
            pickupLight.range = rarity == LootRarity.Legendary ? 9f : rarity == LootRarity.Epic ? 8f : 7f;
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
    }
}
