using System.Collections;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    [RequireComponent(typeof(Collider))]
    public sealed class UtilityPickup : MonoBehaviour
    {
        [SerializeField] private UtilityPickupType pickupType = UtilityPickupType.Medkit;
        [SerializeField] private LootRarity rarity = LootRarity.Common;
        [SerializeField] private ItemDefinition itemDefinition;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Light pickupLight;
        [SerializeField] private float respawnDelay = 22f;
        [SerializeField] private float rotateSpeed = 92f;
        [SerializeField] private float bobHeight = 0.16f;
        [SerializeField] private float bobSpeed = 2.7f;
        private Collider pickupCollider;
        private Vector3 visualStartPosition;

        public bool IsAvailable { get; private set; } = true;
        public ItemDefinition Item => itemDefinition != null ? itemDefinition : DefaultItemDefinitions.GetUtility(pickupType, rarity);
        public UtilityPickupType PickupType => Item != null ? Item.UtilityType : pickupType;
        public LootRarity Rarity => Item != null ? Item.Rarity : rarity;
        public Vector3 PickupPosition => transform.position;
        public string DisplayName => Item != null ? Item.DisplayName : GetDisplayName();

        private void Awake()
        {
            pickupCollider = GetComponent<Collider>();
            pickupCollider.isTrigger = true;
            if (visualRoot != null)
            {
                visualStartPosition = visualRoot.transform.localPosition;
            }

            SetAvailable(true);
        }

        public void Configure(UtilityPickupType type, GameObject visual, Light light)
        {
            Configure(type, LootRarity.Common, visual, light);
        }

        public void Configure(UtilityPickupType type, LootRarity lootRarity, GameObject visual, Light light)
        {
            Configure(DefaultItemDefinitions.GetUtility(type, lootRarity), visual, light);
        }

        public void Configure(ItemDefinition item, GameObject visual, Light light)
        {
            itemDefinition = item;
            if (itemDefinition != null)
            {
                pickupType = itemDefinition.UtilityType;
                rarity = itemDefinition.Rarity;
            }

            visualRoot = visual;
            pickupLight = light;
            if (visualRoot != null)
            {
                visualStartPosition = visualRoot.transform.localPosition;
            }

            if (pickupCollider == null)
            {
                pickupCollider = GetComponent<Collider>();
            }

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

            SimpleHealth health = collector.GetComponentInParent<SimpleHealth>();
            if (health == null || !health.IsAlive)
            {
                return false;
            }

            CombatInventory inventory = health.GetComponent<CombatInventory>();
            if (inventory == null)
            {
                inventory = health.gameObject.AddComponent<CombatInventory>();
            }

            if (!inventory.AddItem(Item))
            {
                return false;
            }

            StartCoroutine(Respawn());
            return true;
        }

        private string GetDisplayName()
        {
            switch (pickupType)
            {
                case UtilityPickupType.Medkit:
                    return "Botiquin neon";
                case UtilityPickupType.Shield:
                    return "Escudo temporal";
                case UtilityPickupType.SpeedBoost:
                    return "Booster de velocidad";
                default:
                    return "Objeto";
            }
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
    }
}
