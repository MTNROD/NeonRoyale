using NeonRoyale.Combat;
using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Player
{
    public sealed class PickupInteractor : MonoBehaviour
    {
        [SerializeField] private float pickupRadius = 3f;

        private LocalPlayerMarker marker;
        private CombatInventory inventory;
        private SimpleHealth health;
        private WeaponLoadout loadout;
        private CharacterGameplayProfile gameplayProfile;
        private WeaponPickup heldWeaponPickup;
        private float weaponHoldStartTime;

        public bool HasFocusedLoot { get; private set; }
        public string FocusedLootName { get; private set; }
        public string FocusedLootRarityName { get; private set; }
        public string FocusedLootDescription { get; private set; }
        public string FocusedLootAction { get; private set; }
        public Color FocusedLootColor { get; private set; } = Color.cyan;
        public Color FocusedLootPrimaryColor { get; private set; } = Color.cyan;

        private void Awake()
        {
            marker = GetComponent<LocalPlayerMarker>();
            inventory = GetComponent<CombatInventory>();
            health = GetComponent<SimpleHealth>();
            loadout = GetComponent<WeaponLoadout>();
            gameplayProfile = GetComponent<CharacterGameplayProfile>();
        }

        private void Start()
        {
            marker = GetComponent<LocalPlayerMarker>();
            if (marker == null)
            {
                enabled = false;
            }
        }

        private void Update()
        {
            if (marker == null)
            {
                marker = GetComponent<LocalPlayerMarker>();
            }

            if (marker == null || Time.timeScale <= 0f)
            {
                return;
            }

            if (GameplayCursorLock.IsGameplayInputBlocked)
            {
                HasFocusedLoot = false;
                CancelWeaponHold();
                return;
            }

            EnsureInventory();
            UpdateFocusedLoot();

            UpdatePickupInput();

            if (GameInput.MedkitDown)
            {
                inventory.UseUtility(UtilityPickupType.Medkit);
            }

            if (GameInput.ShieldDown)
            {
                inventory.UseUtility(UtilityPickupType.Shield);
            }

            if (GameInput.SpeedBoostDown)
            {
                inventory.UseUtility(UtilityPickupType.SpeedBoost);
            }
        }

        private void TryPickupClosest()
        {
            if (health != null && !health.IsAlive)
            {
                return;
            }

            UnityEngine.Object closestPickup = FindClosestPickup(false);

            if (closestPickup is WeaponPickup weaponPickup)
            {
                TryStartOrCollectWeapon(weaponPickup);
                return;
            }

            if (closestPickup is BlasterAmmoPickup ammoPickup)
            {
                ammoPickup.TryCollect(gameObject);
                return;
            }

            if (closestPickup is UtilityPickup utilityPickup)
            {
                utilityPickup.TryCollect(gameObject);
            }
        }

        private void UpdateFocusedLoot()
        {
            UnityEngine.Object focused = FindClosestPickup(false);
            HasFocusedLoot = focused != null;
            FocusedLootName = string.Empty;
            FocusedLootRarityName = string.Empty;
            FocusedLootDescription = string.Empty;
            FocusedLootAction = string.Empty;
            FocusedLootColor = Color.cyan;
            FocusedLootPrimaryColor = Color.cyan;

            if (focused is WeaponPickup weaponPickup)
            {
                bool canCollect = CanCollectWeapon(weaponPickup);
                FocusedLootName = weaponPickup.DisplayName;
                FocusedLootRarityName = LootRarityStyle.GetDisplayName(weaponPickup.Rarity);
                FocusedLootColor = LootRarityStyle.GetColor(weaponPickup.Rarity);
                FocusedLootPrimaryColor = FocusedLootColor;
                FocusedLootDescription = weaponPickup.Description + " | Cargador " + weaponPickup.MagazineAmmo + "/" + weaponPickup.Stats.MagazineSize;
                FocusedLootAction = GetWeaponPickupAction(weaponPickup, canCollect);
                return;
            }

            if (focused is BlasterAmmoPickup ammoPickup)
            {
                EnsureLoadout();
                bool canCollect = loadout != null && loadout.CanAddReserveAmmo;
                FocusedLootName = ammoPickup.DisplayName;
                FocusedLootRarityName = "MUNICION";
                FocusedLootColor = BlasterAmmoDefinition.PrimaryColor;
                FocusedLootPrimaryColor = BlasterAmmoDefinition.AccentColor;
                FocusedLootDescription = "Stack +" + ammoPickup.Amount + " | Reserva " +
                    (loadout != null ? loadout.ReserveAmmo + "/" + loadout.MaxReserveAmmo : "0/" + BlasterAmmoDefinition.MaxReserveAmmo);
                FocusedLootAction = canCollect ? "E / X Recoger" : "Reserva llena";
                return;
            }

            if (focused is UtilityPickup utilityPickup)
            {
                bool canCollect = inventory != null && inventory.CanAddUtility(utilityPickup.PickupType, utilityPickup.Rarity);
                ItemDefinition item = utilityPickup.Item;
                FocusedLootName = item != null ? item.DisplayName : utilityPickup.DisplayName;
                FocusedLootRarityName = LootRarityStyle.GetDisplayName(utilityPickup.Rarity);
                FocusedLootColor = LootRarityStyle.GetColor(utilityPickup.Rarity);
                FocusedLootPrimaryColor = item != null ? item.PrimaryColor : FocusedLootColor;
                FocusedLootDescription = item != null ? item.ShortDescription : string.Empty;
                FocusedLootAction = canCollect ? "E / X Recoger" : "Inventario lleno";
            }
        }

        private UnityEngine.Object FindClosestPickup(bool requireCanCollect)
        {
            UnityEngine.Object closestPickup = null;
            float bestDistance = pickupRadius;

            if (loadout == null)
            {
                loadout = GetComponent<WeaponLoadout>();
            }

            WeaponPickup[] weaponPickups = FindObjectsByType<WeaponPickup>();
            foreach (WeaponPickup pickup in weaponPickups)
            {
                if (pickup == null || !pickup.CanBeCollectedBy(gameObject))
                {
                    continue;
                }

                bool canCollect = CanCollectWeapon(pickup);
                if (requireCanCollect && !canCollect)
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, pickup.PickupPosition);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    closestPickup = pickup;
                }
            }

            BlasterAmmoPickup[] ammoPickups = FindObjectsByType<BlasterAmmoPickup>();
            foreach (BlasterAmmoPickup pickup in ammoPickups)
            {
                if (pickup == null || !pickup.IsAvailable)
                {
                    continue;
                }

                EnsureLoadout();
                bool canCollect = loadout != null && loadout.CanAddReserveAmmo;
                if (requireCanCollect && !canCollect)
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, pickup.PickupPosition);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    closestPickup = pickup;
                }
            }

            UtilityPickup[] utilityPickups = FindObjectsByType<UtilityPickup>();
            foreach (UtilityPickup pickup in utilityPickups)
            {
                if (pickup == null || !pickup.IsAvailable)
                {
                    continue;
                }

                bool canCollect = inventory != null && inventory.CanAddUtility(pickup.PickupType, pickup.Rarity);
                if (requireCanCollect && !canCollect)
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, pickup.PickupPosition);
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    closestPickup = pickup;
                }
            }

            return closestPickup;
        }

        private void EnsureInventory()
        {
            if (inventory == null)
            {
                inventory = GetComponent<CombatInventory>();
            }

            if (inventory == null)
            {
                inventory = gameObject.AddComponent<CombatInventory>();
            }
        }

        private void EnsureLoadout()
        {
            if (loadout == null)
            {
                loadout = GetComponent<WeaponLoadout>();
            }
        }

        private void UpdatePickupInput()
        {
            if (heldWeaponPickup != null)
            {
                UpdateWeaponHold();
            }

            if (GameInput.InteractDown)
            {
                TryPickupClosest();
            }
        }

        private void TryStartOrCollectWeapon(WeaponPickup weaponPickup)
        {
            if (weaponPickup == null || !weaponPickup.IsAvailable || !CanCollectWeapon(weaponPickup))
            {
                CancelWeaponHold();
                return;
            }

            float requiredHoldSeconds = GetWeaponHoldSeconds(weaponPickup);
            if (requiredHoldSeconds <= 0f)
            {
                weaponPickup.TryCollect(gameObject);
                CancelWeaponHold();
                return;
            }

            heldWeaponPickup = weaponPickup;
            weaponHoldStartTime = Time.time;
        }

        private void UpdateWeaponHold()
        {
            if (!GameInput.InteractHeld)
            {
                CancelWeaponHold();
                return;
            }

            if (heldWeaponPickup == null || !heldWeaponPickup.IsAvailable || !CanCollectWeapon(heldWeaponPickup))
            {
                CancelWeaponHold();
                return;
            }

            UnityEngine.Object focused = FindClosestPickup(false);
            if (focused != heldWeaponPickup)
            {
                CancelWeaponHold();
                return;
            }

            if (Time.time - weaponHoldStartTime < GetWeaponHoldSeconds(heldWeaponPickup))
            {
                return;
            }

            heldWeaponPickup.TryCollect(gameObject);
            CancelWeaponHold();
        }

        private void CancelWeaponHold()
        {
            heldWeaponPickup = null;
            weaponHoldStartTime = 0f;
        }

        private bool CanCollectWeapon(WeaponPickup weaponPickup)
        {
            if (weaponPickup == null)
            {
                return false;
            }

            EnsureLoadout();
            return loadout != null && weaponPickup.CanBeCollectedBy(gameObject);
        }

        private string GetWeaponPickupAction(WeaponPickup weaponPickup, bool canCollect)
        {
            EnsureLoadout();
            if (!canCollect || loadout == null)
            {
                return "No disponible";
            }

            if (!loadout.HasWeapon)
            {
                return "E / X Recoger";
            }

            float requiredHoldSeconds = GetWeaponHoldSeconds(weaponPickup);
            if (heldWeaponPickup == weaponPickup)
            {
                float progress = Mathf.Clamp01((Time.time - weaponHoldStartTime) / Mathf.Max(0.01f, requiredHoldSeconds));
                return "Recogiendo " + Mathf.RoundToInt(progress * 100f) + "%";
            }

            string verb = loadout.HasWeapon ? "Cambiar" : "Recoger";
            return "Manten E / X " + requiredHoldSeconds.ToString("0.00") + "s " + verb;
        }

        private float GetWeaponHoldSeconds(WeaponPickup weaponPickup)
        {
            EnsureLoadout();
            if (loadout == null || !loadout.HasWeapon)
            {
                return 0f;
            }

            if (gameplayProfile == null)
            {
                gameplayProfile = GetComponent<CharacterGameplayProfile>();
            }

            float multiplier = gameplayProfile != null ? gameplayProfile.ResolveWeaponHoldMultiplier() : 1f;
            float baseSeconds = weaponPickup != null ? weaponPickup.RequiredHoldSeconds : 0.25f;
            return Mathf.Max(0.12f, baseSeconds * multiplier);
        }
    }
}
