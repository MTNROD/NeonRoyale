using System.Collections.Generic;
using NeonRoyale.Combat;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonRoyale.UI
{
    public sealed class InventoryHotbarHud : MonoBehaviour
    {
        private static readonly UtilityPickupType[] QuickSlotTypes =
        {
            UtilityPickupType.Medkit,
            UtilityPickupType.Shield,
            UtilityPickupType.SpeedBoost
        };

        private CombatInventory inventory;
        private CombatInventory subscribedInventory;
        private WeaponLoadout loadout;
        private PickupInteractor pickupInteractor;
        private GameObject hudRoot;
        private Text hotbarLabel;
        private Image weaponIconBackground;
        private Image weaponIconArt;
        private Text weaponIconFallback;
        private Text promptTitle;
        private Text promptBody;
        private Image promptAccent;
        private GameObject promptPanel;
        private GameObject inventoryPanel;
        private Text inventoryHeader;
        private Transform itemGrid;
        private Image selectedItemAccent;
        private Text selectedItemTitle;
        private Text selectedItemBody;
        private Button selectedUseButton;
        private Text selectedUseButtonLabel;
        private readonly List<GameObject> itemCards = new List<GameObject>();
        private readonly List<InventoryItemStack> visibleUtilityStacks = new List<InventoryItemStack>();
        private readonly Button[] quickSlotButtons = new Button[3];
        private readonly Text[] quickSlotCountLabels = new Text[3];
        private readonly Text[] quickSlotNameLabels = new Text[3];
        private readonly Image[] quickSlotAccentImages = new Image[3];
        private ItemDefinition selectedItem;
        private bool inventoryOpen;
        private bool inventoryDirty = true;
        private bool cursorReleasedForInventory;

        private void Start()
        {
            if (GetComponent<LocalPlayerMarker>() == null)
            {
                enabled = false;
                return;
            }

            EnsureInventoryReference();
            loadout = GetComponent<WeaponLoadout>();
            pickupInteractor = GetComponent<PickupInteractor>();
            CreateHud();
            UpdateLabel();
            UpdateQuickSlots();
        }

        private void Update()
        {
            if (hotbarLabel == null)
            {
                return;
            }

            EnsureInventoryReference();
            EnsureLoadoutReference();
            HandleInventoryToggleInput();

            if (inventoryOpen)
            {
                GameplayCursorLock.UnlockCursor();
                cursorReleasedForInventory = true;
                HandleInventoryUseInput();
            }

            UpdateLabel();
            UpdateQuickSlots();
            UpdatePrompt();
            UpdateInventoryPanel();
        }

        private void OnDestroy()
        {
            if (subscribedInventory != null)
            {
                subscribedInventory.InventoryChanged -= OnInventoryChanged;
                subscribedInventory = null;
            }

            if (hudRoot != null)
            {
                Destroy(hudRoot);
            }
        }

        private void CreateHud()
        {
            EnsureEventSystem();
            hudRoot = new GameObject("Inventory Hotbar HUD");

            Canvas canvas = hudRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 35;

            CanvasScaler scaler = hudRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            hudRoot.AddComponent<GraphicRaycaster>();

            GameObject panel = new GameObject("Hotbar Panel");
            panel.transform.SetParent(hudRoot.transform, false);
            Image panelImage = panel.AddComponent<Image>();
            panelImage.color = new Color(0.015f, 0.02f, 0.04f, 0.82f);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 22f);
            panelRect.sizeDelta = new Vector2(820f, 78f);

            GameObject weaponIconObject = new GameObject("Weapon Icon");
            weaponIconObject.transform.SetParent(panel.transform, false);
            weaponIconBackground = weaponIconObject.AddComponent<Image>();
            weaponIconBackground.color = new Color(0f, 0.9f, 1f, 0.18f);
            RectTransform weaponIconRect = weaponIconBackground.rectTransform;
            weaponIconRect.anchorMin = new Vector2(0f, 0.5f);
            weaponIconRect.anchorMax = new Vector2(0f, 0.5f);
            weaponIconRect.pivot = new Vector2(0f, 0.5f);
            weaponIconRect.anchoredPosition = new Vector2(14f, 0f);
            weaponIconRect.sizeDelta = new Vector2(54f, 54f);

            GameObject weaponIconArtObject = new GameObject("Weapon Icon Art");
            weaponIconArtObject.transform.SetParent(weaponIconObject.transform, false);
            weaponIconArt = weaponIconArtObject.AddComponent<Image>();
            weaponIconArt.preserveAspect = true;
            weaponIconArt.raycastTarget = false;
            RectTransform weaponIconArtRect = weaponIconArt.rectTransform;
            weaponIconArtRect.anchorMin = Vector2.zero;
            weaponIconArtRect.anchorMax = Vector2.one;
            weaponIconArtRect.offsetMin = new Vector2(5f, 5f);
            weaponIconArtRect.offsetMax = new Vector2(-5f, -5f);

            weaponIconFallback = CreateText(weaponIconObject.transform, "Weapon Icon Text", 15, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 52f));
            weaponIconFallback.text = "NBL";

            GameObject labelObject = new GameObject("Hotbar Label");
            labelObject.transform.SetParent(panel.transform, false);
            hotbarLabel = labelObject.AddComponent<Text>();
            hotbarLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hotbarLabel.fontSize = 18;
            hotbarLabel.alignment = TextAnchor.MiddleLeft;
            hotbarLabel.color = Color.white;
            hotbarLabel.raycastTarget = false;

            RectTransform labelRect = hotbarLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(82f, 8f);
            labelRect.offsetMax = new Vector2(-288f, -8f);

            CreateQuickSlotPanel(panel.transform);
            CreatePromptPanel();
            CreateInventoryPanel();
        }

        private void CreateQuickSlotPanel(Transform parent)
        {
            GameObject row = new GameObject("Quick Use Slots");
            row.transform.SetParent(parent, false);
            RectTransform rowRect = row.AddComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(1f, 0.5f);
            rowRect.anchorMax = new Vector2(1f, 0.5f);
            rowRect.pivot = new Vector2(1f, 0.5f);
            rowRect.anchoredPosition = new Vector2(-14f, 0f);
            rowRect.sizeDelta = new Vector2(258f, 56f);

            GridLayoutGroup grid = row.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(80f, 56f);
            grid.spacing = new Vector2(9f, 0f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            CreateQuickSlotButton(row.transform, 0, UtilityPickupType.Medkit, "1", "BOT");
            CreateQuickSlotButton(row.transform, 1, UtilityPickupType.Shield, "2", "ESC");
            CreateQuickSlotButton(row.transform, 2, UtilityPickupType.SpeedBoost, "3", "VEL");
        }

        private void CreateQuickSlotButton(Transform parent, int index, UtilityPickupType type, string key, string label)
        {
            GameObject slot = new GameObject(label + " Quick Slot");
            slot.transform.SetParent(parent, false);
            Image background = slot.AddComponent<Image>();
            background.color = new Color(0.025f, 0.03f, 0.055f, 0.94f);

            Button button = slot.AddComponent<Button>();
            button.targetGraphic = background;
            SetButtonColors(button, background.color, new Color(0.07f, 0.09f, 0.13f, 0.98f), new Color(0.02f, 0.65f, 0.75f, 0.95f), new Color(0.02f, 0.02f, 0.03f, 0.45f));
            UtilityPickupType selectedType = type;
            button.onClick.AddListener(() => UseUtilityFromShortcut(selectedType));
            quickSlotButtons[index] = button;

            GameObject accentObject = new GameObject("Slot Accent");
            accentObject.transform.SetParent(slot.transform, false);
            Image accent = accentObject.AddComponent<Image>();
            accent.raycastTarget = false;
            quickSlotAccentImages[index] = accent;
            RectTransform accentRect = accent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(4f, 0f);

            Text keyLabel = CreateText(slot.transform, "Key Label", 13, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(10f, -6f), new Vector2(22f, 18f));
            keyLabel.text = key;
            keyLabel.color = new Color(1f, 1f, 1f, 0.72f);

            Text nameLabel = CreateText(slot.transform, "Slot Name", 13, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(54f, 22f));
            nameLabel.text = label;
            nameLabel.color = Color.white;
            quickSlotNameLabels[index] = nameLabel;

            Text countLabel = CreateText(slot.transform, "Slot Count", 13, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-8f, 6f), new Vector2(42f, 18f));
            countLabel.text = "--";
            countLabel.color = new Color(1f, 1f, 1f, 0.82f);
            quickSlotCountLabels[index] = countLabel;
        }

        private void UpdateLabel()
        {
            EnsureInventoryReference();
            EnsureLoadoutReference();

            bool hasWeapon = loadout != null && loadout.HasWeapon;
            string weapon = hasWeapon ? BuildWeaponLabel(loadout.CurrentStats) : "Sin arma";
            UpdateWeaponIcon(hasWeapon);
            int slots = GetUsedBackpackSlots();
            int maxSlots = inventory != null ? inventory.BackpackSlots : 0;
            hotbarLabel.text = weapon + "\nMochila " + slots + " / " + maxSlots + "    TAB / I";
        }

        private string BuildWeaponLabel(NeonBlasterStats stats)
        {
            string ammo = loadout != null ? loadout.CurrentMagazineAmmo + "/" + loadout.ReserveAmmo : stats.MagazineSize + "/0";
            string label = LootRarityStyle.GetDisplayName(stats.Rarity) + " " + stats.DisplayName +
                "    AMMO " + ammo +
                "    DMG " + Mathf.RoundToInt(stats.Damage);

            EnergyWeapon weapon = GetComponent<EnergyWeapon>();
            if (weapon != null && stats.ChargedShotEnabled && weapon.IsCharging)
            {
                label += "    CARGA x" + weapon.CurrentChargedDamageMultiplier;
            }

            return label;
        }

        private void UpdateWeaponIcon(bool hasWeapon)
        {
            if (weaponIconBackground == null || weaponIconArt == null || weaponIconFallback == null)
            {
                return;
            }

            if (!hasWeapon || loadout == null)
            {
                weaponIconBackground.color = new Color(1f, 1f, 1f, 0.12f);
                weaponIconArt.sprite = null;
                weaponIconFallback.text = "--";
                weaponIconFallback.color = new Color(1f, 1f, 1f, 0.55f);
                return;
            }

            NeonBlasterStats stats = loadout.CurrentStats;
            Color rarityColor = LootRarityStyle.GetColor(stats.Rarity);
            weaponIconBackground.color = new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.24f);
            weaponIconArt.sprite = loadout.CurrentIcon;
            weaponIconFallback.text = weaponIconArt.sprite == null ? stats.IconCode : string.Empty;
            weaponIconFallback.color = rarityColor;
        }

        private void CreatePromptPanel()
        {
            promptPanel = new GameObject("Loot Prompt Panel");
            promptPanel.transform.SetParent(hudRoot.transform, false);
            Image panelImage = promptPanel.AddComponent<Image>();
            panelImage.color = new Color(0.015f, 0.02f, 0.04f, 0.86f);
            RectTransform panelRect = promptPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 114f);
            panelRect.sizeDelta = new Vector2(520f, 86f);

            GameObject accentObject = new GameObject("Rarity Accent");
            accentObject.transform.SetParent(promptPanel.transform, false);
            promptAccent = accentObject.AddComponent<Image>();
            RectTransform accentRect = promptAccent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(6f, 0f);

            promptTitle = CreateText(promptPanel.transform, "Prompt Title", 23, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(34f, 17f), new Vector2(330f, 36f));
            promptBody = CreateText(promptPanel.transform, "Prompt Body", 15, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-26f, -10f), new Vector2(230f, 48f));
            promptPanel.SetActive(false);
        }

        private void CreateInventoryPanel()
        {
            inventoryPanel = new GameObject("Inventory Backpack Panel");
            inventoryPanel.transform.SetParent(hudRoot.transform, false);
            Image panelImage = inventoryPanel.AddComponent<Image>();
            panelImage.color = new Color(0.012f, 0.016f, 0.028f, 0.96f);
            RectTransform panelRect = inventoryPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = new Vector2(0f, 18f);
            panelRect.sizeDelta = new Vector2(920f, 600f);

            GameObject topAccentObject = new GameObject("Inventory Top Accent");
            topAccentObject.transform.SetParent(inventoryPanel.transform, false);
            Image topAccent = topAccentObject.AddComponent<Image>();
            topAccent.color = new Color(0f, 0.9f, 1f, 0.72f);
            RectTransform topAccentRect = topAccent.rectTransform;
            topAccentRect.anchorMin = new Vector2(0f, 1f);
            topAccentRect.anchorMax = new Vector2(1f, 1f);
            topAccentRect.pivot = new Vector2(0.5f, 1f);
            topAccentRect.anchoredPosition = Vector2.zero;
            topAccentRect.sizeDelta = new Vector2(0f, 4f);

            Text title = CreateText(inventoryPanel.transform, "Inventory Title", 34, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(36f, -38f), new Vector2(260f, 52f));
            title.text = "MOCHILA";
            title.color = new Color(0f, 0.9f, 1f);

            inventoryHeader = CreateText(inventoryPanel.transform, "Inventory Header", 18, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-82f, -38f), new Vector2(300f, 38f));
            inventoryHeader.color = new Color(1f, 1f, 1f, 0.78f);

            Text closeLabel;
            Button closeButton = CreateTextButton(inventoryPanel.transform, "Inventory Close Button", "X", new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(38f, 38f), out closeLabel);
            closeButton.onClick.AddListener(() => SetInventoryOpen(false));
            closeLabel.fontSize = 18;

            GameObject gridObject = new GameObject("Inventory Item Grid");
            gridObject.transform.SetParent(inventoryPanel.transform, false);
            RectTransform gridRect = gridObject.AddComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(0f, 1f);
            gridRect.anchorMax = new Vector2(0f, 1f);
            gridRect.pivot = new Vector2(0f, 1f);
            gridRect.anchoredPosition = new Vector2(36f, -98f);
            gridRect.sizeDelta = new Vector2(620f, 430f);
            GridLayoutGroup grid = gridObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(190f, 78f);
            grid.spacing = new Vector2(12f, 10f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            itemGrid = gridObject.transform;

            CreateSelectedItemPanel();

            Text footer = CreateText(inventoryPanel.transform, "Inventory Footer", 15, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(36f, 32f), new Vector2(780f, 30f));
            footer.text = "Click selecciona item    E / Enter / Espacio usa seleccionado    1 / 2 / 3 usan atajos";
            footer.color = new Color(1f, 1f, 1f, 0.58f);
            inventoryPanel.SetActive(false);
        }

        private void CreateSelectedItemPanel()
        {
            GameObject detail = new GameObject("Selected Item Panel");
            detail.transform.SetParent(inventoryPanel.transform, false);
            Image detailImage = detail.AddComponent<Image>();
            detailImage.color = new Color(0.02f, 0.026f, 0.045f, 0.94f);
            RectTransform detailRect = detail.GetComponent<RectTransform>();
            detailRect.anchorMin = new Vector2(1f, 1f);
            detailRect.anchorMax = new Vector2(1f, 1f);
            detailRect.pivot = new Vector2(1f, 1f);
            detailRect.anchoredPosition = new Vector2(-36f, -98f);
            detailRect.sizeDelta = new Vector2(228f, 430f);

            GameObject accentObject = new GameObject("Selected Accent");
            accentObject.transform.SetParent(detail.transform, false);
            selectedItemAccent = accentObject.AddComponent<Image>();
            selectedItemAccent.raycastTarget = false;
            selectedItemAccent.color = new Color(0f, 0.9f, 1f, 0.55f);
            RectTransform accentRect = selectedItemAccent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 1f);
            accentRect.anchorMax = new Vector2(1f, 1f);
            accentRect.pivot = new Vector2(0.5f, 1f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(0f, 4f);

            selectedItemTitle = CreateText(detail.transform, "Selected Item Title", 22, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(18f, -22f), new Vector2(192f, 64f));
            selectedItemTitle.color = Color.white;

            selectedItemBody = CreateText(detail.transform, "Selected Item Body", 15, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(18f, -100f), new Vector2(192f, 220f));
            selectedItemBody.color = new Color(1f, 1f, 1f, 0.72f);

            selectedUseButton = CreateTextButton(detail.transform, "Use Selected Button", "USAR", new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(174f, 46f), out selectedUseButtonLabel);
            selectedUseButton.onClick.AddListener(UseSelectedItem);
        }

        private void UpdatePrompt()
        {
            if (pickupInteractor == null)
            {
                pickupInteractor = GetComponent<PickupInteractor>();
            }

            bool showPrompt = pickupInteractor != null && pickupInteractor.HasFocusedLoot && !inventoryOpen && !GameplayCursorLock.IsGameplayInputBlocked;
            if (promptPanel != null)
            {
                promptPanel.SetActive(showPrompt);
            }

            if (!showPrompt)
            {
                return;
            }

            Color rarityColor = pickupInteractor.FocusedLootColor;
            if (promptAccent != null)
            {
                promptAccent.color = rarityColor;
            }

            if (promptTitle != null)
            {
                promptTitle.color = rarityColor;
                promptTitle.text = pickupInteractor.FocusedLootName.ToUpperInvariant() + "\n" + pickupInteractor.FocusedLootRarityName;
            }

            if (promptBody != null)
            {
                promptBody.color = pickupInteractor.FocusedLootPrimaryColor;
                promptBody.text = pickupInteractor.FocusedLootAction + "\n" + pickupInteractor.FocusedLootDescription;
            }
        }

        private void UpdateInventoryPanel()
        {
            if (!inventoryOpen || itemGrid == null || inventory == null)
            {
                return;
            }

            if (inventoryHeader != null)
            {
                inventoryHeader.text = "Slots " + GetUsedBackpackSlots() + " / " + inventory.BackpackSlots;
            }

            if (!inventoryDirty)
            {
                UpdateSelectedItemPanel();
                return;
            }

            inventoryDirty = false;
            visibleUtilityStacks.Clear();
            ClearItemCards();

            if (loadout != null && loadout.HasWeapon)
            {
                CreateWeaponCard(loadout.CurrentStats);
            }

            if (loadout != null && loadout.HasReserveAmmo)
            {
                CreateAmmoCard();
            }

            List<InventoryItemStack> stacks = inventory.GetUtilityStacks();
            for (int i = 0; i < stacks.Count; i++)
            {
                visibleUtilityStacks.Add(stacks[i]);
                CreateItemCard(stacks[i]);
            }

            if (itemCards.Count == 0)
            {
                CreateEmptyCard();
            }

            EnsureSelectedItemValid();
            UpdateSelectedItemPanel();
        }

        private void CreateWeaponCard(NeonBlasterStats stats)
        {
            GameObject card = CreateBaseCard(stats.DisplayName + " " + stats.Rarity + " Card", LootRarityStyle.GetColor(stats.Rarity), false);
            Transform cardTransform = card.transform;
            Color rarityColor = LootRarityStyle.GetColor(stats.Rarity);

            Image iconBackground = CreateCardIcon(cardTransform, "Weapon Icon", rarityColor);

            GameObject iconArtObject = new GameObject("Weapon Icon Art");
            iconArtObject.transform.SetParent(iconBackground.transform, false);
            Image iconArt = iconArtObject.AddComponent<Image>();
            iconArt.sprite = stats.IconSprite;
            iconArt.color = Color.white;
            iconArt.preserveAspect = true;
            iconArt.raycastTarget = false;
            RectTransform iconArtRect = iconArt.rectTransform;
            iconArtRect.anchorMin = Vector2.zero;
            iconArtRect.anchorMax = Vector2.one;
            iconArtRect.offsetMin = new Vector2(4f, 4f);
            iconArtRect.offsetMax = new Vector2(-4f, -4f);

            Text icon = CreateText(iconBackground.transform, "Icon Text", 15, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
            icon.text = iconArt.sprite == null ? stats.IconCode : string.Empty;
            icon.color = rarityColor;

            Text name = CreateText(cardTransform, "Weapon Name", 15, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(62f, -20f), new Vector2(86f, 22f));
            name.text = stats.DisplayName;
            name.color = Color.white;

            Text rarityLabel = CreateText(cardTransform, "Rarity Label", 11, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(62f, -43f), new Vector2(86f, 20f));
            rarityLabel.text = LootRarityStyle.GetDisplayName(stats.Rarity);
            rarityLabel.color = rarityColor;

            Text statLabel = CreateText(cardTransform, "Weapon Stats", 13, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(48f, 42f));
            string ammo = loadout != null ? loadout.CurrentMagazineAmmo + "/" + loadout.ReserveAmmo : stats.MagazineSize + "/0";
            statLabel.text = ammo + "\nDMG " + Mathf.RoundToInt(stats.Damage);
            statLabel.color = Color.white;
        }

        private void CreateAmmoCard()
        {
            GameObject card = CreateBaseCard("Neon Blaster Ammo Card", BlasterAmmoDefinition.PrimaryColor, false);
            Transform cardTransform = card.transform;

            Image iconBackground = CreateCardIcon(cardTransform, "Ammo Icon", BlasterAmmoDefinition.PrimaryColor);

            GameObject iconArtObject = new GameObject("Ammo Icon Art");
            iconArtObject.transform.SetParent(iconBackground.transform, false);
            Image iconArt = iconArtObject.AddComponent<Image>();
            iconArt.sprite = BlasterAmmoDefinition.IconSprite;
            iconArt.color = Color.white;
            iconArt.preserveAspect = true;
            iconArt.raycastTarget = false;
            RectTransform iconArtRect = iconArt.rectTransform;
            iconArtRect.anchorMin = Vector2.zero;
            iconArtRect.anchorMax = Vector2.one;
            iconArtRect.offsetMin = new Vector2(4f, 4f);
            iconArtRect.offsetMax = new Vector2(-4f, -4f);

            Text icon = CreateText(iconBackground.transform, "Icon Text", 15, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
            icon.text = iconArt.sprite == null ? "AM" : string.Empty;
            icon.color = BlasterAmmoDefinition.PrimaryColor;

            Text name = CreateText(cardTransform, "Ammo Name", 15, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(62f, -20f), new Vector2(86f, 22f));
            name.text = BlasterAmmoDefinition.DisplayName;
            name.color = Color.white;

            Text typeLabel = CreateText(cardTransform, "Ammo Type", 11, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(62f, -43f), new Vector2(86f, 20f));
            typeLabel.text = "MUNICION";
            typeLabel.color = BlasterAmmoDefinition.PrimaryColor;

            Text countLabel = CreateText(cardTransform, "Ammo Count", 16, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(48f, 32f));
            countLabel.text = loadout.ReserveAmmo + "/" + loadout.MaxReserveAmmo;
            countLabel.color = Color.white;
        }

        private void CreateItemCard(InventoryItemStack stack)
        {
            ItemDefinition item = stack.Item;
            if (item == null)
            {
                return;
            }

            LootRarity rarity = item.Rarity;
            Color rarityColor = LootRarityStyle.GetColor(rarity);
            bool selected = MatchesSelected(item);
            GameObject card = CreateBaseCard(item.DisplayName + " " + rarity + " Card", rarityColor, selected);
            Image cardImage = card.GetComponent<Image>();
            Button button = card.AddComponent<Button>();
            button.targetGraphic = cardImage;
            SetButtonColors(button, cardImage.color, new Color(0.055f, 0.07f, 0.1f, 0.98f), new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.42f), new Color(0.02f, 0.02f, 0.03f, 0.45f));
            ItemDefinition itemToSelect = item;
            button.onClick.AddListener(() => SelectItem(itemToSelect));

            Transform cardTransform = card.transform;
            Image iconBackground = CreateCardIcon(cardTransform, "Item Icon", rarityColor);

            GameObject iconArtObject = new GameObject("Item Icon Art");
            iconArtObject.transform.SetParent(iconBackground.transform, false);
            Image iconArt = iconArtObject.AddComponent<Image>();
            iconArt.sprite = ProceduralItemIconFactory.GetIcon(item);
            iconArt.color = Color.white;
            iconArt.preserveAspect = true;
            iconArt.raycastTarget = false;
            RectTransform iconArtRect = iconArt.rectTransform;
            iconArtRect.anchorMin = Vector2.zero;
            iconArtRect.anchorMax = Vector2.one;
            iconArtRect.offsetMin = new Vector2(4f, 4f);
            iconArtRect.offsetMax = new Vector2(-4f, -4f);

            Text icon = CreateText(iconBackground.transform, "Icon Text", 15, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
            icon.text = iconArt.sprite == null ? item.IconCode : string.Empty;
            icon.color = item.PrimaryColor;

            Text name = CreateText(cardTransform, "Item Name", 15, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(62f, -20f), new Vector2(86f, 22f));
            name.text = item.DisplayName;
            name.color = Color.white;

            Text rarityLabel = CreateText(cardTransform, "Rarity Label", 11, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(62f, -43f), new Vector2(86f, 20f));
            rarityLabel.text = LootRarityStyle.GetDisplayName(rarity);
            rarityLabel.color = rarityColor;

            Text countLabel = CreateText(cardTransform, "Count Label", 16, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-10f, 7f), new Vector2(46f, 24f));
            countLabel.text = "x" + stack.Count;
            countLabel.color = Color.white;

            Text useHint = CreateText(cardTransform, "Use Hint", 10, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-10f, -16f), new Vector2(46f, 18f));
            useHint.text = selected ? "E USAR" : "CLICK";
            useHint.color = selected ? rarityColor : new Color(1f, 1f, 1f, 0.46f);
        }

        private GameObject CreateBaseCard(string name, Color accentColor, bool selected)
        {
            GameObject card = new GameObject(name);
            card.transform.SetParent(itemGrid, false);
            itemCards.Add(card);

            Image cardImage = card.AddComponent<Image>();
            cardImage.color = selected
                ? new Color(accentColor.r, accentColor.g, accentColor.b, 0.30f)
                : new Color(0.025f, 0.032f, 0.055f, 0.94f);

            GameObject borderObject = new GameObject("Card Border");
            borderObject.transform.SetParent(card.transform, false);
            Image border = borderObject.AddComponent<Image>();
            border.raycastTarget = false;
            border.color = selected ? Color.white : accentColor;
            RectTransform borderRect = border.rectTransform;
            borderRect.anchorMin = Vector2.zero;
            borderRect.anchorMax = Vector2.one;
            borderRect.offsetMin = Vector2.zero;
            borderRect.offsetMax = Vector2.zero;

            GameObject innerObject = new GameObject("Inner Panel");
            innerObject.transform.SetParent(card.transform, false);
            Image inner = innerObject.AddComponent<Image>();
            inner.raycastTarget = false;
            inner.color = new Color(0.012f, 0.018f, 0.036f, 0.98f);
            RectTransform innerRect = inner.rectTransform;
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = selected ? new Vector2(5f, 5f) : new Vector2(3f, 3f);
            innerRect.offsetMax = selected ? new Vector2(-5f, -5f) : new Vector2(-3f, -3f);

            return card;
        }

        private Image CreateCardIcon(Transform cardTransform, string name, Color color)
        {
            GameObject iconObject = new GameObject(name);
            iconObject.transform.SetParent(cardTransform, false);
            Image iconBackground = iconObject.AddComponent<Image>();
            iconBackground.raycastTarget = false;
            iconBackground.color = new Color(color.r, color.g, color.b, 0.22f);
            RectTransform iconRect = iconBackground.rectTransform;
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(10f, 0f);
            iconRect.sizeDelta = new Vector2(44f, 44f);
            return iconBackground;
        }

        private void CreateEmptyCard()
        {
            GameObject card = new GameObject("Empty Inventory Card");
            card.transform.SetParent(itemGrid, false);
            itemCards.Add(card);

            Image image = card.AddComponent<Image>();
            image.color = new Color(0.012f, 0.018f, 0.036f, 0.55f);
            Text text = CreateText(card.transform, "Empty Text", 16, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, 58f));
            text.text = "Sin objetos";
            text.color = new Color(1f, 1f, 1f, 0.62f);
        }

        private void ClearItemCards()
        {
            for (int i = 0; i < itemCards.Count; i++)
            {
                if (itemCards[i] != null)
                {
                    itemCards[i].SetActive(false);
                    Destroy(itemCards[i]);
                }
            }

            itemCards.Clear();
        }

        private void HandleInventoryToggleInput()
        {
            if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I))
            {
                SetInventoryOpen(!inventoryOpen);
            }
        }

        private void HandleInventoryUseInput()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                UseUtilityFromShortcut(UtilityPickupType.Medkit);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                UseUtilityFromShortcut(UtilityPickupType.Shield);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            {
                UseUtilityFromShortcut(UtilityPickupType.SpeedBoost);
                return;
            }

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                UseSelectedItem();
            }
        }

        private void SetInventoryOpen(bool open)
        {
            if (inventoryOpen == open)
            {
                return;
            }

            inventoryOpen = open;
            inventoryDirty = true;
            if (inventoryPanel != null)
            {
                inventoryPanel.SetActive(inventoryOpen);
            }

            if (inventoryOpen)
            {
                SelectFirstUtilityIfNeeded();
                GameplayCursorLock.UnlockCursor();
                cursorReleasedForInventory = true;
            }
            else if (cursorReleasedForInventory)
            {
                if (Time.timeScale > 0f)
                {
                    GameplayCursorLock.LockCursor();
                }

                cursorReleasedForInventory = false;
            }
        }

        private void SelectItem(ItemDefinition item)
        {
            if (item == null)
            {
                return;
            }

            selectedItem = item;
            inventoryDirty = true;
            UpdateSelectedItemPanel();
        }

        private void UseSelectedItem()
        {
            if (inventory == null || selectedItem == null)
            {
                return;
            }

            if (inventory.UseItem(selectedItem))
            {
                inventoryDirty = true;
                EnsureSelectedItemValid();
                UpdateLabel();
                UpdateQuickSlots();
            }
        }

        private void UseUtilityFromShortcut(UtilityPickupType type)
        {
            if (inventory == null)
            {
                return;
            }

            if (inventory.UseUtility(type))
            {
                inventoryDirty = true;
                EnsureSelectedItemValid();
                UpdateLabel();
                UpdateQuickSlots();
            }
        }

        private void UpdateQuickSlots()
        {
            if (inventory == null)
            {
                return;
            }

            for (int i = 0; i < QuickSlotTypes.Length; i++)
            {
                UtilityPickupType type = QuickSlotTypes[i];
                int count = inventory.GetUtilityCount(type);
                Color color = GetUtilityColor(type);

                if (quickSlotButtons[i] != null)
                {
                    quickSlotButtons[i].interactable = count > 0;
                }

                if (quickSlotCountLabels[i] != null)
                {
                    quickSlotCountLabels[i].text = count > 0 ? "x" + count : "--";
                    quickSlotCountLabels[i].color = count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.42f);
                }

                if (quickSlotNameLabels[i] != null)
                {
                    quickSlotNameLabels[i].color = count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.48f);
                }

                if (quickSlotAccentImages[i] != null)
                {
                    quickSlotAccentImages[i].color = count > 0 ? color : new Color(1f, 1f, 1f, 0.16f);
                }
            }
        }

        private void EnsureSelectedItemValid()
        {
            if (selectedItem != null && HasUtilityStack(selectedItem))
            {
                return;
            }

            for (int i = 0; i < visibleUtilityStacks.Count; i++)
            {
                ItemDefinition item = visibleUtilityStacks[i].Item;
                if (HasUtilityStack(item))
                {
                    selectedItem = item;
                    return;
                }
            }

            if (inventory != null)
            {
                List<InventoryItemStack> stacks = inventory.GetUtilityStacks();
                for (int i = 0; i < stacks.Count; i++)
                {
                    ItemDefinition item = stacks[i].Item;
                    if (HasUtilityStack(item))
                    {
                        selectedItem = item;
                        return;
                    }
                }
            }

            selectedItem = null;
        }

        private void SelectFirstUtilityIfNeeded()
        {
            if (inventory == null)
            {
                selectedItem = null;
                return;
            }

            if (selectedItem != null && HasUtilityStack(selectedItem))
            {
                return;
            }

            List<InventoryItemStack> stacks = inventory.GetUtilityStacks();
            selectedItem = stacks.Count > 0 ? stacks[0].Item : null;
        }

        private void UpdateSelectedItemPanel()
        {
            if (selectedItemTitle == null || selectedItemBody == null || selectedUseButton == null)
            {
                return;
            }

            InventoryItemStack selectedStack;
            if (selectedItem == null || !TryGetSelectedStack(out selectedStack))
            {
                selectedItemTitle.text = "Sin item";
                selectedItemBody.text = "Selecciona un consumible de la mochila para prepararlo.";
                selectedItemBody.color = new Color(1f, 1f, 1f, 0.55f);
                selectedUseButton.interactable = false;
                if (selectedUseButtonLabel != null)
                {
                    selectedUseButtonLabel.text = "USAR";
                    selectedUseButtonLabel.color = new Color(1f, 1f, 1f, 0.48f);
                }

                if (selectedItemAccent != null)
                {
                    selectedItemAccent.color = new Color(1f, 1f, 1f, 0.16f);
                }

                return;
            }

            ItemDefinition item = selectedStack.Item;
            Color rarityColor = LootRarityStyle.GetColor(item.Rarity);
            selectedItemTitle.text = item.DisplayName;
            selectedItemTitle.color = Color.white;
            selectedItemBody.text = LootRarityStyle.GetDisplayName(item.Rarity) +
                "\n" + item.ShortDescription +
                "\n\nStack x" + selectedStack.Count + " / " + selectedStack.StackLimit +
                "\nE / Enter / Espacio";
            selectedItemBody.color = new Color(1f, 1f, 1f, 0.76f);
            selectedUseButton.interactable = selectedStack.Count > 0;

            if (selectedUseButtonLabel != null)
            {
                selectedUseButtonLabel.text = "USAR";
                selectedUseButtonLabel.color = Color.white;
            }

            if (selectedItemAccent != null)
            {
                selectedItemAccent.color = rarityColor;
            }
        }

        private bool TryGetSelectedStack(out InventoryItemStack selectedStack)
        {
            selectedStack = default;
            if (selectedItem == null)
            {
                return false;
            }

            for (int i = 0; i < visibleUtilityStacks.Count; i++)
            {
                InventoryItemStack stack = visibleUtilityStacks[i];
                if (stack.Item != null && MatchesSelected(stack.Item))
                {
                    selectedStack = stack;
                    return true;
                }
            }

            return false;
        }

        private bool HasUtilityStack(ItemDefinition item)
        {
            if (item == null)
            {
                return false;
            }

            if (inventory == null)
            {
                return false;
            }

            return inventory.GetUtilityCount(item.UtilityType, item.Rarity) > 0;
        }

        private bool MatchesSelected(ItemDefinition item)
        {
            return selectedItem != null &&
                item != null &&
                selectedItem.UtilityType == item.UtilityType &&
                selectedItem.Rarity == item.Rarity;
        }

        private void EnsureInventoryReference()
        {
            CombatInventory currentInventory = GetComponent<CombatInventory>();
            if (inventory == currentInventory && subscribedInventory == currentInventory)
            {
                return;
            }

            if (subscribedInventory != null)
            {
                subscribedInventory.InventoryChanged -= OnInventoryChanged;
            }

            inventory = currentInventory;
            subscribedInventory = inventory;
            if (subscribedInventory != null)
            {
                subscribedInventory.InventoryChanged += OnInventoryChanged;
            }

            inventoryDirty = true;
        }

        private void EnsureLoadoutReference()
        {
            if (loadout == null)
            {
                loadout = GetComponent<WeaponLoadout>();
                inventoryDirty = true;
            }
        }

        private void OnInventoryChanged()
        {
            inventoryDirty = true;
            if (selectedItem != null && !HasUtilityStack(selectedItem))
            {
                selectedItem = null;
            }
        }

        private int GetUsedBackpackSlots()
        {
            int utilitySlots = inventory != null ? inventory.UsedSlots : 0;
            int ammoSlots = loadout != null ? loadout.AmmoStackUsedSlots : 0;
            return utilitySlots + ammoSlots;
        }

        private static Color GetUtilityColor(UtilityPickupType type)
        {
            switch (type)
            {
                case UtilityPickupType.Medkit:
                    return new Color(0f, 1f, 0.28f);
                case UtilityPickupType.Shield:
                    return new Color(0f, 0.45f, 1f);
                case UtilityPickupType.SpeedBoost:
                    return new Color(1f, 0.92f, 0.05f);
                default:
                    return Color.cyan;
            }
        }

        private Button CreateTextButton(Transform parent, string name, string label, Vector2 anchorPosition, Vector2 anchoredPosition, Vector2 sizeDelta, out Text labelText)
        {
            GameObject buttonObject = new GameObject(name);
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.025f, 0.08f, 0.1f, 0.95f);
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            SetButtonColors(button, image.color, new Color(0.04f, 0.2f, 0.24f, 0.98f), new Color(0f, 0.65f, 0.78f, 0.98f), new Color(0.02f, 0.02f, 0.03f, 0.45f));

            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.pivot = anchorPosition;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;

            labelText = CreateText(buttonObject.transform, "Button Text", 15, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, sizeDelta);
            labelText.text = label;
            labelText.color = Color.white;
            return button;
        }

        private Text CreateText(Transform parent, string name, int size, TextAnchor anchor, Vector2 anchorPosition, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            GameObject textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = anchor;
            text.color = Color.white;
            text.raycastTarget = false;

            RectTransform rect = text.rectTransform;
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.pivot = anchorPosition;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            return text;
        }

        private static void SetButtonColors(Button button, Color normal, Color highlighted, Color pressed, Color disabled)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = highlighted;
            colors.pressedColor = pressed;
            colors.selectedColor = highlighted;
            colors.disabledColor = disabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }
    }
}
