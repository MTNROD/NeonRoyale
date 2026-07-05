using System.Collections;
using NeonRoyale.Player;
using UnityEngine;

namespace NeonRoyale.Combat
{
    [RequireComponent(typeof(Collider))]
    public sealed class BlasterAmmoPickup : MonoBehaviour
    {
        [SerializeField] private int stackAmount = BlasterAmmoDefinition.GroundStackAmount;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Light pickupLight;
        [SerializeField] private float respawnDelay = 20f;
        [SerializeField] private float rotateSpeed = 96f;
        [SerializeField] private float bobHeight = 0.15f;
        [SerializeField] private float bobSpeed = 2.8f;

        private Collider pickupCollider;
        private Vector3 visualStartPosition;
        private int currentAmount;

        public bool IsAvailable { get; private set; } = true;
        public Vector3 PickupPosition => transform.position;
        public int Amount => currentAmount > 0 ? currentAmount : stackAmount;
        public string DisplayName => BlasterAmmoDefinition.DisplayName;
        public string Description => "+" + Amount + " balas de reserva";
        public Sprite IconSprite => BlasterAmmoDefinition.IconSprite;

        private void Awake()
        {
            pickupCollider = GetComponent<Collider>();
            pickupCollider.isTrigger = true;
            currentAmount = Mathf.Max(1, stackAmount);

            if (visualRoot != null)
            {
                visualStartPosition = visualRoot.transform.localPosition;
            }

            ApplyVisualStyle();
            SetAvailable(true, false);
        }

        public void Configure(int amount, GameObject visual, Light light)
        {
            stackAmount = Mathf.Max(1, amount);
            currentAmount = stackAmount;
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

            ApplyVisualStyle();
            SetAvailable(true, false);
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

            bool isLocalCollector = collector.GetComponentInParent<LocalPlayerMarker>() != null;
            SimpleHealth health = collector.GetComponentInParent<SimpleHealth>();
            if (health == null || !health.IsAlive)
            {
                return false;
            }

            WeaponLoadout loadout = health.GetComponent<WeaponLoadout>();
            if (loadout == null)
            {
                RaiseAmmoFeedback(isLocalCollector, false, "SIN MOCHILA", 0, Amount, 0, BlasterAmmoDefinition.MaxReserveAmmo);
                return false;
            }

            if (!loadout.CanAddReserveAmmo)
            {
                RaiseAmmoFeedback(isLocalCollector, false, "MOCHILA LLENA", 0, Amount, loadout.ReserveAmmo, loadout.MaxReserveAmmo);
                return false;
            }

            int accepted = loadout.AddReserveAmmo(Amount);
            if (accepted <= 0)
            {
                RaiseAmmoFeedback(isLocalCollector, false, "MOCHILA LLENA", 0, Amount, loadout.ReserveAmmo, loadout.MaxReserveAmmo);
                return false;
            }

            currentAmount -= accepted;
            RaiseAmmoFeedback(isLocalCollector, true, "MUNICION +" + accepted, accepted, Mathf.Max(0, currentAmount), loadout.ReserveAmmo, loadout.MaxReserveAmmo);
            BlasterAudioFeedback.PlayAmmoPickupAt(transform.position);
            if (currentAmount <= 0)
            {
                StartCoroutine(Respawn());
            }

            return true;
        }

        private static void RaiseAmmoFeedback(
            bool isLocalCollector,
            bool success,
            string message,
            int accepted,
            int stackRemaining,
            int reserveAmmo,
            int maxReserveAmmo)
        {
            if (!isLocalCollector)
            {
                return;
            }

            CombatFeedbackEvents.RaiseAmmoPickedUp(success, message, accepted, stackRemaining, reserveAmmo, maxReserveAmmo);
        }

        private IEnumerator Respawn()
        {
            SetAvailable(false, false);
            yield return new WaitForSeconds(respawnDelay);
            SetAvailable(true, true);
        }

        private void SetAvailable(bool available, bool refill)
        {
            IsAvailable = available;
            if (refill)
            {
                currentAmount = Mathf.Max(1, stackAmount);
            }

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

        private void ApplyVisualStyle()
        {
            if (pickupLight == null)
            {
                return;
            }

            pickupLight.color = BlasterAmmoDefinition.PrimaryColor;
            pickupLight.intensity = 2.65f;
            pickupLight.range = 7.5f;
        }
    }
}
