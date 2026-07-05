using System.Collections.Generic;
using NeonRoyale.Combat;
using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonRoyale.UI
{
    public sealed class InventoryHotbarHud : MonoBehaviour
    {
        private const int InventoryGridColumns = 3;
        private const float VirtualCursorDeadZone = 0.12f;
        private const float VirtualCursorSpeed = 1550f;
        private const float HoldToUseSeconds = 0.2f;

        private static readonly UtilityPickupType[] QuickSlotTypes =
        {
            UtilityPickupType.Medkit,
            UtilityPickupType.Shield,
            UtilityPickupType.SpeedBoost
        };

        private CombatInventory inventory;
        private CombatInventory subscribedInventory;
        private SimpleHealth health;
        private SimpleHealth subscribedHealth;
        private WeaponLoadout loadout;
        private EnergyWeapon energyWeapon;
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
        private RectTransform virtualCursorRect;
        private Image virtualCursorImage;
        private readonly List<GameObject> itemCards = new List<GameObject>();
        private readonly List<InventoryItemStack> visibleUtilityStacks = new List<InventoryItemStack>();
        private readonly List<Button> utilityCardButtons = new List<Button>();
        private readonly Button[] quickSlotButtons = new Button[3];
        private readonly Text[] quickSlotCountLabels = new Text[3];
        private readonly Text[] quickSlotNameLabels = new Text[3];
        private readonly Image[] quickSlotAccentImages = new Image[3];
        private readonly ItemDefinition[] preparedUtilityItems = new ItemDefinition[3];
        private readonly bool[] manuallyPreparedUtilityItems = new bool[3];
        private readonly int[,] previousUtilityCounts = new int[3, 4];
        private ItemDefinition selectedItem;
        private int selectedUtilityStackIndex = -1;
        private Vector2 virtualCursorScreenPosition;
        private Vector2 lastMouseScreenPosition;
        private bool inventoryOpen;
        private bool inventoryDirty = true;
        private bool cursorReleasedForInventory;
        private bool virtualCursorInitialized;
        private bool mouseCursorInitialized;
        private bool hidingNativeCursorForInventory;
        private bool selectedItemUsePressActive;
        private bool selectedItemUseConsumed;
        private float selectedItemUseHeldSeconds;
        private string lastHotbarText;

        private void Start()
        {
            if (GetComponent<LocalPlayerMarker>() == null)
            {
                enabled = false;
                return;
            }

            EnsureInventoryReference();
            EnsureHealthReference();
            loadout = GetComponent<WeaponLoadout>();
            energyWeapon = GetComponent<EnergyWeapon>();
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
            EnsureHealthReference();
            EnsureLoadoutReference();
            EnsureEnergyWeaponReference();
            if (health != null && !health.IsAlive && inventoryOpen)
            {
                SetInventoryOpen(false);
            }

            HandleInventoryToggleInput();

            if (inventoryOpen)
            {
                GameplayCursorLock.UnlockCursor();
                cursorReleasedForInventory = true;
            }

            UpdateLabel();
            UpdateQuickSlots();
            UpdatePrompt();
            UpdateInventoryPanel();

            if (inventoryOpen)
            {
                UpdateVirtualCursor();
                HandleInventoryUseInput();
            }
        }

        private void OnDestroy()
        {
            VirtualCursorNativeCursor.SetHidden(ref hidingNativeCursorForInventory, false);

            if (subscribedInventory != null)
            {
                subscribedInventory.InventoryChanged -= OnInventoryChanged;
                subscribedInventory = null;
            }

            if (subscribedHealth != null)
            {
                subscribedHealth.Eliminated -= OnPlayerEliminated;
                subscribedHealth = null;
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
            panelImage.color = new Color(0f, 0f, 0f, 0f);
            panelImage.raycastTarget = false;
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 0f);
            panelRect.anchorMax = new Vector2(1f, 0f);
            panelRect.pivot = new Vector2(1f, 0f);
            panelRect.anchoredPosition = new Vector2(-24f, 16f);
            panelRect.sizeDelta = new Vector2(776f, 66f);

            GameObject weaponCard = new GameObject("Weapon Status Card");
            weaponCard.transform.SetParent(panel.transform, false);
            Image weaponCardImage = weaponCard.AddComponent<Image>();
            weaponCardImage.color = new Color(0.012f, 0.018f, 0.036f, 0.38f);
            weaponCardImage.raycastTarget = false;
            RectTransform weaponCardRect = weaponCardImage.rectTransform;
            weaponCardRect.anchorMin = new Vector2(0f, 0.5f);
            weaponCardRect.anchorMax = new Vector2(0f, 0.5f);
            weaponCardRect.pivot = new Vector2(0f, 0.5f);
            weaponCardRect.anchoredPosition = Vector2.zero;
            weaponCardRect.sizeDelta = new Vector2(512f, 56f);

            GameObject weaponIconObject = new GameObject("Weapon Icon");
            weaponIconObject.transform.SetParent(panel.transform, false);
            weaponIconBackground = weaponIconObject.AddComponent<Image>();
            weaponIconBackground.color = new Color(0f, 0.9f, 1f, 0.18f);
            RectTransform weaponIconRect = weaponIconBackground.rectTransform;
            weaponIconRect.anchorMin = new Vector2(0f, 0.5f);
            weaponIconRect.anchorMax = new Vector2(0f, 0.5f);
            weaponIconRect.pivot = new Vector2(0f, 0.5f);
            weaponIconRect.anchoredPosition = new Vector2(12f, 0f);
            weaponIconRect.sizeDelta = new Vector2(46f, 46f);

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

            weaponIconFallback = CreateText(weaponIconObject.transform, "Weapon Icon Text", 13, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 46f));
            weaponIconFallback.text = "NBL";

            GameObject labelObject = new GameObject("Hotbar Label");
            labelObject.transform.SetParent(panel.transform, false);
            hotbarLabel = labelObject.AddComponent<Text>();
            hotbarLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hotbarLabel.fontSize = 15;
            hotbarLabel.alignment = TextAnchor.MiddleLeft;
            hotbarLabel.color = Color.white;
            hotbarLabel.raycastTarget = false;
            hotbarLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            hotbarLabel.verticalOverflow = VerticalWrapMode.Truncate;

            RectTransform labelRect = hotbarLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(68f, 7f);
            labelRect.offsetMax = new Vector2(-276f, -7f);

            CreateQuickSlotPanel(panel.transform);
            CreatePromptPanel();
            CreateInventoryPanel();
            CreateVirtualCursor();
        }

        private void CreateQuickSlotPanel(Transform parent)
        {
            GameObject row = new GameObject("Quick Use Slots");
            row.transform.SetParent(parent, false);
            RectTransform rowRect = row.AddComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(1f, 0.5f);
            rowRect.anchorMax = new Vector2(1f, 0.5f);
            rowRect.pivot = new Vector2(1f, 0.5f);
            rowRect.anchoredPosition = Vector2.zero;
            rowRect.sizeDelta = new Vector2(240f, 48f);

            GridLayoutGroup grid = row.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(74f, 48f);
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
            background.color = new Color(0.025f, 0.03f, 0.055f, 0.76f);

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

            Text keyLabel = CreateText(slot.transform, "Key Label", 11, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(8f, -5f), new Vector2(20f, 16f));
            keyLabel.text = key;
            keyLabel.color = new Color(1f, 1f, 1f, 0.72f);

            Text nameLabel = CreateText(slot.transform, "Slot Name", 11, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(56f, 20f));
            nameLabel.text = label;
            nameLabel.color = Color.white;
            quickSlotNameLabels[index] = nameLabel;

            Text countLabel = CreateText(slot.transform, "Slot Count", 12, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-7f, 5f), new Vector2(38f, 17f));
            countLabel.text = "--";
            countLabel.color = new Color(1f, 1f, 1f, 0.82f);
            quickSlotCountLabels[index] = countLabel;
        }

        private void UpdateLabel()
        {
            EnsureInventoryReference();
            EnsureLoadoutReference();

            int slots = GetUsedBackpackSlots();
            int maxSlots = inventory != null ? inventory.BackpackSlots : 0;
            bool hasWeapon = loadout != null && loadout.HasWeapon;
            string label = hasWeapon
                ? BuildWeaponLabel(loadout.CurrentStats, slots, maxSlots)
                : "Sin arma\nMochila " + slots + "/" + maxSlots + "   TAB/I/Y";
            UpdateWeaponIcon(hasWeapon);
            if (label != lastHotbarText)
            {
                lastHotbarText = label;
                SetTextIfChanged(hotbarLabel, label);
            }
        }

        private string BuildWeaponLabel(NeonBlasterStats stats, int slots, int maxSlots)
        {
            string ammo = loadout != null ? loadout.CurrentMagazineAmmo + "/" + loadout.ReserveAmmo : stats.MagazineSize + "/0";
            string title = LootRarityStyle.GetDisplayName(stats.Rarity) + " " + stats.DisplayName;
            string detail = ammo + "   DMG " + Mathf.RoundToInt(stats.Damage) + "   Mochila " + slots + "/" + maxSlots;

            EnsureEnergyWeaponReference();
            if (energyWeapon != null && stats.ChargedShotEnabled && energyWeapon.IsCharging)
            {
                detail += "   CARGA x" + energyWeapon.CurrentChargedDamageMultiplier;
            }

            return title + "\n" + detail + "   TAB/I/Y";
        }

        private void UpdateWeaponIcon(bool hasWeapon)
        {
            if (weaponIconBackground == null || weaponIconArt == null || weaponIconFallback == null)
            {
                return;
            }

            if (!hasWeapon || loadout == null)
            {
                SetColorIfChanged(weaponIconBackground, new Color(1f, 1f, 1f, 0.12f));
                if (weaponIconArt.sprite != null)
                {
                    weaponIconArt.sprite = null;
                }

                SetTextIfChanged(weaponIconFallback, "--");
                SetColorIfChanged(weaponIconFallback, new Color(1f, 1f, 1f, 0.55f));
                return;
            }

            NeonBlasterStats stats = loadout.CurrentStats;
            Color rarityColor = LootRarityStyle.GetColor(stats.Rarity);
            SetColorIfChanged(weaponIconBackground, new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.24f));
            if (weaponIconArt.sprite != loadout.CurrentIcon)
            {
                weaponIconArt.sprite = loadout.CurrentIcon;
            }

            SetTextIfChanged(weaponIconFallback, weaponIconArt.sprite == null ? stats.IconCode : string.Empty);
            SetColorIfChanged(weaponIconFallback, rarityColor);
        }

        private void CreatePromptPanel()
        {
            promptPanel = new GameObject("Loot Prompt Panel");
            promptPanel.transform.SetParent(hudRoot.transform, false);
            Image panelImage = promptPanel.AddComponent<Image>();
            panelImage.color = new Color(0.015f, 0.02f, 0.04f, 0.68f);
            RectTransform panelRect = promptPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 0f);
            panelRect.anchorMax = new Vector2(1f, 0f);
            panelRect.pivot = new Vector2(1f, 0f);
            panelRect.anchoredPosition = new Vector2(-22f, 86f);
            panelRect.sizeDelta = new Vector2(320f, 46f);

            GameObject accentObject = new GameObject("Rarity Accent");
            accentObject.transform.SetParent(promptPanel.transform, false);
            promptAccent = accentObject.AddComponent<Image>();
            RectTransform accentRect = promptAccent.rectTransform;
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = Vector2.zero;
            accentRect.sizeDelta = new Vector2(3f, 0f);

            promptTitle = CreateText(promptPanel.transform, "Prompt Title", 13, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(18f, 6f), new Vector2(176f, 30f));
            promptBody = CreateText(promptPanel.transform, "Prompt Body", 10, TextAnchor.MiddleRight, new Vector2(1f, 0.5f), new Vector2(-16f, -4f), new Vector2(128f, 30f));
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
            panelRect.anchoredPosition = new Vector2(0f, 12f);
            panelRect.sizeDelta = new Vector2(860f, 540f);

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

            Text title = CreateText(inventoryPanel.transform, "Inventory Title", 30, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(30f, -34f), new Vector2(240f, 46f));
            title.text = "MOCHILA";
            title.color = new Color(0f, 0.9f, 1f);

            inventoryHeader = CreateText(inventoryPanel.transform, "Inventory Header", 16, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-72f, -34f), new Vector2(260f, 34f));
            inventoryHeader.color = new Color(1f, 1f, 1f, 0.78f);

            Text closeLabel;
            Button closeButton = CreateTextButton(inventoryPanel.transform, "Inventory Close Button", "X", new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(34f, 34f), out closeLabel);
            closeButton.onClick.AddListener(() => SetInventoryOpen(false));
            closeLabel.fontSize = 18;

            GameObject gridObject = new GameObject("Inventory Item Grid");
            gridObject.transform.SetParent(inventoryPanel.transform, false);
            RectTransform gridRect = gridObject.AddComponent<RectTransform>();
            gridRect.anchorMin = new Vector2(0f, 1f);
            gridRect.anchorMax = new Vector2(0f, 1f);
            gridRect.pivot = new Vector2(0f, 1f);
            gridRect.anchoredPosition = new Vector2(30f, -88f);
            gridRect.sizeDelta = new Vector2(566f, 382f);
            GridLayoutGroup grid = gridObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(174f, 70f);
            grid.spacing = new Vector2(10f, 8f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            itemGrid = gridObject.transform;

            CreateSelectedItemPanel();

            Text footer = CreateText(inventoryPanel.transform, "Inventory Footer", 13, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(30f, 28f), new Vector2(720f, 26f));
            footer.text = "Stick izq puntero   Mouse/pad selecciona   D-pad cambia slot   Mantener A/E usa";
            footer.color = new Color(1f, 1f, 1f, 0.58f);
            inventoryPanel.SetActive(false);
        }

        private void CreateVirtualCursor()
        {
            GameObject cursor = new GameObject("Inventory Virtual Cursor");
            cursor.transform.SetParent(hudRoot.transform, false);
            virtualCursorImage = cursor.AddComponent<Image>();
            virtualCursorImage.color = new Color(0f, 0.95f, 1f, 0.86f);
            virtualCursorImage.raycastTarget = false;

            virtualCursorRect = virtualCursorImage.rectTransform;
            virtualCursorRect.anchorMin = Vector2.zero;
            virtualCursorRect.anchorMax = Vector2.zero;
            virtualCursorRect.pivot = new Vector2(0.5f, 0.5f);
            virtualCursorRect.sizeDelta = new Vector2(18f, 18f);
            virtualCursorRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

            GameObject core = new GameObject("Cursor Core");
            core.transform.SetParent(cursor.transform, false);
            Image coreImage = core.AddComponent<Image>();
            coreImage.color = new Color(0.02f, 0.025f, 0.04f, 0.92f);
            coreImage.raycastTarget = false;
            RectTransform coreRect = coreImage.rectTransform;
            coreRect.anchorMin = new Vector2(0.5f, 0.5f);
            coreRect.anchorMax = new Vector2(0.5f, 0.5f);
            coreRect.pivot = new Vector2(0.5f, 0.5f);
            coreRect.anchoredPosition = Vector2.zero;
            coreRect.sizeDelta = new Vector2(8f, 8f);

            cursor.SetActive(false);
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
            detailRect.anchoredPosition = new Vector2(-30f, -88f);
            detailRect.sizeDelta = new Vector2(218f, 382f);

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

            selectedItemTitle = CreateText(detail.transform, "Selected Item Title", 20, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(16f, -18f), new Vector2(186f, 58f));
            selectedItemTitle.color = Color.white;

            selectedItemBody = CreateText(detail.transform, "Selected Item Body", 14, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(16f, -88f), new Vector2(186f, 190f));
            selectedItemBody.color = new Color(1f, 1f, 1f, 0.72f);

            selectedUseButton = CreateTextButton(detail.transform, "Use Selected Button", "USAR", new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(166f, 42f), out selectedUseButtonLabel);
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
                SetActiveIfChanged(promptPanel, showPrompt);
            }

            if (!showPrompt)
            {
                return;
            }

            Color rarityColor = pickupInteractor.FocusedLootColor;
            if (promptAccent != null)
            {
                SetColorIfChanged(promptAccent, rarityColor);
            }

            if (promptTitle != null)
            {
                SetColorIfChanged(promptTitle, rarityColor);
                SetTextIfChanged(promptTitle, pickupInteractor.FocusedLootName.ToUpperInvariant() + "\n" + pickupInteractor.FocusedLootRarityName);
            }

            if (promptBody != null)
            {
                SetColorIfChanged(promptBody, pickupInteractor.FocusedLootPrimaryColor);
                SetTextIfChanged(promptBody, pickupInteractor.FocusedLootAction);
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
                SyncSelectedUtilityStackIndex();
                FocusSelectedUtilityButton();
                UpdateSelectedItemPanel();
                return;
            }

            inventoryDirty = false;
            visibleUtilityStacks.Clear();
            utilityCardButtons.Clear();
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
            SyncSelectedUtilityStackIndex();
            FocusSelectedUtilityButton();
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
            utilityCardButtons.Add(button);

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
            utilityCardButtons.Clear();
        }

        private void HandleInventoryToggleInput()
        {
            if (inventoryOpen && GameInput.MenuCancelDown)
            {
                SetInventoryOpen(false);
                return;
            }

            if (GameInput.InventoryToggleDown)
            {
                SetInventoryOpen(!inventoryOpen);
            }
        }

        private void HandleInventoryUseInput()
        {
            if (HandleInventorySelectionHoldInput())
            {
                return;
            }

            if (HandleInventoryNavigationInput())
            {
                return;
            }

            if (GameInput.MedkitDown)
            {
                UseUtilityFromShortcut(UtilityPickupType.Medkit);
                return;
            }

            if (GameInput.ShieldDown)
            {
                UseUtilityFromShortcut(UtilityPickupType.Shield);
                return;
            }

            if (GameInput.SpeedBoostDown)
            {
                UseUtilityFromShortcut(UtilityPickupType.SpeedBoost);
                return;
            }

            if (GameInput.SelectedItemUseDown)
            {
                SelectUtilityAtVirtualCursor();
            }
        }

        private bool HandleInventorySelectionHoldInput()
        {
            bool down = GameInput.SelectedItemUseDown;
            bool held = GameInput.SelectedItemUseHeld;
            bool up = GameInput.SelectedItemUseUp;

            if (down)
            {
                selectedItemUsePressActive = true;
                selectedItemUseConsumed = false;
                selectedItemUseHeldSeconds = 0f;
                return true;
            }

            if (selectedItemUsePressActive && held)
            {
                selectedItemUseHeldSeconds += Time.unscaledDeltaTime;
                if (!selectedItemUseConsumed && selectedItemUseHeldSeconds >= HoldToUseSeconds)
                {
                    UseSelectedItem();
                    selectedItemUseConsumed = true;
                }

                return true;
            }

            if (selectedItemUsePressActive && up)
            {
                ResetSelectedItemUseHold();
                return true;
            }

            if (selectedItemUsePressActive && !held)
            {
                ResetSelectedItemUseHold();
            }

            return false;
        }

        private bool HandleInventoryNavigationInput()
        {
            int delta = 0;
            if (GameInput.InventorySlotUpDown)
            {
                delta = -InventoryGridColumns;
            }
            else if (GameInput.InventorySlotDownDown)
            {
                delta = InventoryGridColumns;
            }
            else if (GameInput.InventorySlotPreviousDown)
            {
                delta = -1;
            }
            else if (GameInput.InventorySlotNextDown)
            {
                delta = 1;
            }

            if (delta == 0)
            {
                return false;
            }

            if (visibleUtilityStacks.Count == 0 || selectedUtilityStackIndex < 0)
            {
                return true;
            }

            MoveSelectedUtility(delta);
            return true;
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
                ClearInventorySelection();
                GameplayCursorLock.UnlockCursor();
                cursorReleasedForInventory = true;
                virtualCursorInitialized = false;
                mouseCursorInitialized = false;
                SetVirtualCursorVisible(true);
            }
            else if (cursorReleasedForInventory)
            {
                if (Time.timeScale > 0f)
                {
                    GameplayCursorLock.LockCursor();
                }

                cursorReleasedForInventory = false;
            }

            if (!inventoryOpen)
            {
                ResetSelectedItemUseHold();
                SetVirtualCursorVisible(false);
                GameInput.ConsumeGameplayInput();
                GameInput.ConsumeMenuInput();
            }
        }

        private void SelectItem(ItemDefinition item)
        {
            if (item == null)
            {
                return;
            }

            bool changed = !MatchesSelected(item);
            selectedItem = item;
            SyncSelectedUtilityStackIndex();
            PrepareUtilityItem(item, true);
            inventoryDirty = changed;
            UpdateSelectedItemPanel();
            UpdateQuickSlots();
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
                EnsurePreparedUtilityItemsValid();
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

            ItemDefinition preparedItem = GetPreparedUtilityItem(type);
            bool used = preparedItem != null
                ? inventory.UseUtility(type, preparedItem.Rarity)
                : inventory.UseUtility(type);

            if (used)
            {
                inventoryDirty = true;
                EnsureSelectedItemValid();
                EnsurePreparedUtilityItemsValid();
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

            EnsurePreparedUtilityItemsValid();
            for (int i = 0; i < QuickSlotTypes.Length; i++)
            {
                UtilityPickupType type = QuickSlotTypes[i];
                ItemDefinition preparedItem = GetPreparedUtilityItem(type);
                int count = preparedItem != null
                    ? inventory.GetUtilityCount(type, preparedItem.Rarity)
                    : inventory.GetUtilityCount(type);
                Color color = preparedItem != null
                    ? LootRarityStyle.GetColor(preparedItem.Rarity)
                    : GetUtilityColor(type);

                if (quickSlotButtons[i] != null)
                {
                    SetInteractableIfChanged(quickSlotButtons[i], count > 0);
                }

                if (quickSlotCountLabels[i] != null)
                {
                    SetTextIfChanged(quickSlotCountLabels[i], count > 0 ? "x" + count : "--");
                    SetColorIfChanged(quickSlotCountLabels[i], count > 0 ? color : new Color(1f, 1f, 1f, 0.42f));
                }

                if (quickSlotNameLabels[i] != null)
                {
                    string slotName = preparedItem != null
                        ? GetQuickSlotLabel(type) + " " + GetRarityShort(preparedItem.Rarity)
                        : GetQuickSlotLabel(type);
                    SetTextIfChanged(quickSlotNameLabels[i], slotName);
                    SetColorIfChanged(quickSlotNameLabels[i], count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.48f));
                }

                if (quickSlotAccentImages[i] != null)
                {
                    SetColorIfChanged(quickSlotAccentImages[i], count > 0 ? color : new Color(1f, 1f, 1f, 0.16f));
                }
            }
        }

        private void EnsureSelectedItemValid()
        {
            if (selectedItem != null && !HasUtilityStack(selectedItem))
            {
                selectedItem = null;
            }
        }

        private void ClearInventorySelection()
        {
            selectedItem = null;
            selectedUtilityStackIndex = -1;
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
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
                "\nToca A/E selecciona\nMantener 0.2s usa";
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

        private void MoveSelectedUtility(int delta)
        {
            if (visibleUtilityStacks.Count == 0)
            {
                return;
            }

            if (selectedUtilityStackIndex < 0 || selectedUtilityStackIndex >= visibleUtilityStacks.Count)
            {
                SyncSelectedUtilityStackIndex();
            }

            int startIndex = selectedUtilityStackIndex >= 0 ? selectedUtilityStackIndex : 0;
            int nextIndex = WrapIndex(startIndex + delta, visibleUtilityStacks.Count);
            SelectUtilityStack(nextIndex, false);
        }

        private void SelectUtilityStack(int index, bool snapVirtualCursor)
        {
            if (index < 0 || index >= visibleUtilityStacks.Count)
            {
                return;
            }

            selectedUtilityStackIndex = index;
            InventoryItemStack stack = visibleUtilityStacks[index];
            SelectItem(stack.Item);
            if (snapVirtualCursor)
            {
                MoveVirtualCursorToSelectedUtility();
            }

            FocusSelectedUtilityButton();
        }

        private void SyncSelectedUtilityStackIndex()
        {
            selectedUtilityStackIndex = -1;
            if (selectedItem == null)
            {
                return;
            }

            for (int i = 0; i < visibleUtilityStacks.Count; i++)
            {
                ItemDefinition item = visibleUtilityStacks[i].Item;
                if (item != null &&
                    item.UtilityType == selectedItem.UtilityType &&
                    item.Rarity == selectedItem.Rarity)
                {
                    selectedUtilityStackIndex = i;
                    return;
                }
            }
        }

        private void FocusSelectedUtilityButton()
        {
            if (selectedUtilityStackIndex < 0 || selectedUtilityStackIndex >= utilityCardButtons.Count)
            {
                return;
            }

            Button button = utilityCardButtons[selectedUtilityStackIndex];
            if (button == null || !button.gameObject.activeInHierarchy)
            {
                return;
            }

            button.Select();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(button.gameObject);
            }
        }

        private void UpdateVirtualCursor()
        {
            if (virtualCursorRect == null)
            {
                return;
            }

            SetVirtualCursorVisible(true);
            if (!virtualCursorInitialized)
            {
                InitializeVirtualCursorPosition();
            }

            Vector2 pointerMove = GameInput.ReadMenuPointer();
            bool pointerMoved = false;
            if (pointerMove.sqrMagnitude > VirtualCursorDeadZone * VirtualCursorDeadZone)
            {
                virtualCursorScreenPosition += pointerMove * VirtualCursorSpeed * Time.unscaledDeltaTime;
                ClampVirtualCursorPosition();
                virtualCursorRect.position = virtualCursorScreenPosition;
                pointerMoved = true;
            }

            if (TrySyncVirtualCursorToMouse())
            {
                pointerMoved = true;
            }

            int hoveredIndex;
            if (pointerMoved && TryGetUtilityIndexAtVirtualCursor(out hoveredIndex) && hoveredIndex != selectedUtilityStackIndex)
            {
                SelectUtilityStack(hoveredIndex, false);
            }
        }

        private void InitializeVirtualCursorPosition()
        {
            if (!MoveVirtualCursorToSelectedUtility())
            {
                RectTransform inventoryRect = inventoryPanel != null ? inventoryPanel.GetComponent<RectTransform>() : null;
                virtualCursorScreenPosition = inventoryRect != null
                    ? GetRectScreenCenter(inventoryRect)
                    : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            }

            ClampVirtualCursorPosition();
            virtualCursorRect.position = virtualCursorScreenPosition;
            virtualCursorInitialized = true;
        }

        private bool TrySyncVirtualCursorToMouse()
        {
            Vector2 mousePosition = Input.mousePosition;
            if (!mouseCursorInitialized)
            {
                lastMouseScreenPosition = mousePosition;
                mouseCursorInitialized = true;
                return false;
            }

            bool mouseMoved = (mousePosition - lastMouseScreenPosition).sqrMagnitude > 0.25f;
            bool mouseClicked = Input.GetMouseButtonDown(0);
            lastMouseScreenPosition = mousePosition;
            if (!mouseMoved && !mouseClicked)
            {
                return false;
            }

            virtualCursorScreenPosition = mousePosition;
            ClampVirtualCursorPosition();
            virtualCursorRect.position = virtualCursorScreenPosition;
            return true;
        }

        private bool MoveVirtualCursorToSelectedUtility()
        {
            if (virtualCursorRect == null || selectedUtilityStackIndex < 0 || selectedUtilityStackIndex >= utilityCardButtons.Count)
            {
                return false;
            }

            Button button = utilityCardButtons[selectedUtilityStackIndex];
            if (button == null)
            {
                return false;
            }

            RectTransform buttonRect = button.transform as RectTransform;
            if (buttonRect == null)
            {
                return false;
            }

            virtualCursorScreenPosition = GetRectScreenCenter(buttonRect);
            ClampVirtualCursorPosition();
            virtualCursorRect.position = virtualCursorScreenPosition;
            virtualCursorInitialized = true;
            return true;
        }

        private bool SelectUtilityAtVirtualCursor()
        {
            int hoveredIndex;
            if (!TryGetUtilityIndexAtVirtualCursor(out hoveredIndex))
            {
                return false;
            }

            SelectUtilityStack(hoveredIndex, false);
            return true;
        }

        private bool TryGetUtilityIndexAtVirtualCursor(out int index)
        {
            index = -1;
            for (int i = 0; i < utilityCardButtons.Count; i++)
            {
                Button button = utilityCardButtons[i];
                if (button == null)
                {
                    continue;
                }

                RectTransform buttonRect = button.transform as RectTransform;
                if (buttonRect != null && RectTransformUtility.RectangleContainsScreenPoint(buttonRect, virtualCursorScreenPosition, null))
                {
                    index = i;
                    return true;
                }
            }

            return false;
        }

        private void SetVirtualCursorVisible(bool visible)
        {
            VirtualCursorNativeCursor.SetHidden(ref hidingNativeCursorForInventory, visible && virtualCursorRect != null);

            if (virtualCursorRect != null)
            {
                virtualCursorRect.gameObject.SetActive(visible);
            }
        }

        private void ResetSelectedItemUseHold()
        {
            selectedItemUsePressActive = false;
            selectedItemUseConsumed = false;
            selectedItemUseHeldSeconds = 0f;
        }

        private void PrepareUtilityItem(ItemDefinition item, bool manualSelection)
        {
            if (item == null)
            {
                return;
            }

            int index = GetQuickSlotIndex(item.UtilityType);
            if (index >= 0)
            {
                preparedUtilityItems[index] = item;
                manuallyPreparedUtilityItems[index] = manualSelection;
            }
        }

        private ItemDefinition GetPreparedUtilityItem(UtilityPickupType type)
        {
            if (inventory == null)
            {
                return null;
            }

            int index = GetQuickSlotIndex(type);
            if (index < 0)
            {
                return null;
            }

            ItemDefinition preparedItem = preparedUtilityItems[index];
            if (preparedItem != null && preparedItem.UtilityType == type && HasUtilityStack(preparedItem))
            {
                return preparedItem;
            }

            preparedUtilityItems[index] = null;
            manuallyPreparedUtilityItems[index] = false;
            preparedUtilityItems[index] = FindDefaultPreparedUtilityItem(type);
            return preparedUtilityItems[index];
        }

        private ItemDefinition FindDefaultPreparedUtilityItem(UtilityPickupType type)
        {
            for (int rarity = (int)LootRarity.Common; rarity <= (int)LootRarity.Legendary; rarity++)
            {
                LootRarity lootRarity = (LootRarity)rarity;
                if (inventory.GetUtilityCount(type, lootRarity) <= 0)
                {
                    continue;
                }

                ItemDefinition item = FindUtilityStackItem(type, lootRarity);
                return item != null ? item : DefaultItemDefinitions.GetUtility(type, lootRarity);
            }

            return null;
        }

        private ItemDefinition FindUtilityStackItem(UtilityPickupType type, LootRarity rarity)
        {
            List<InventoryItemStack> stacks = inventory.GetUtilityStacks();
            for (int i = 0; i < stacks.Count; i++)
            {
                ItemDefinition item = stacks[i].Item;
                if (item != null && item.UtilityType == type && item.Rarity == rarity && stacks[i].Count > 0)
                {
                    return item;
                }
            }

            return null;
        }

        private void EnsurePreparedUtilityItemsValid()
        {
            for (int i = 0; i < preparedUtilityItems.Length; i++)
            {
                if (preparedUtilityItems[i] != null && HasUtilityStack(preparedUtilityItems[i]))
                {
                    continue;
                }

                preparedUtilityItems[i] = FindDefaultPreparedUtilityItem(QuickSlotTypes[i]);
                manuallyPreparedUtilityItems[i] = false;
            }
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

            SnapshotUtilityCounts();
            inventoryDirty = true;
        }

        private void EnsureHealthReference()
        {
            SimpleHealth currentHealth = GetComponent<SimpleHealth>();
            if (health == currentHealth && subscribedHealth == currentHealth)
            {
                return;
            }

            if (subscribedHealth != null)
            {
                subscribedHealth.Eliminated -= OnPlayerEliminated;
            }

            health = currentHealth;
            subscribedHealth = health;
            if (subscribedHealth != null)
            {
                subscribedHealth.Eliminated += OnPlayerEliminated;
            }
        }

        private void EnsureLoadoutReference()
        {
            if (loadout == null)
            {
                loadout = GetComponent<WeaponLoadout>();
                inventoryDirty = true;
            }
        }

        private void EnsureEnergyWeaponReference()
        {
            if (energyWeapon == null)
            {
                energyWeapon = GetComponent<EnergyWeapon>();
            }
        }

        private void OnInventoryChanged()
        {
            PrepareFirstCollectedUtilities();
            inventoryDirty = true;
            if (selectedItem != null && !HasUtilityStack(selectedItem))
            {
                selectedItem = null;
            }

            EnsurePreparedUtilityItemsValid();
            SnapshotUtilityCounts();
        }

        private void OnPlayerEliminated(SimpleHealth eliminatedHealth)
        {
            if (inventoryOpen)
            {
                SetInventoryOpen(false);
            }
        }

        private void PrepareFirstCollectedUtilities()
        {
            if (inventory == null)
            {
                return;
            }

            for (int i = 0; i < QuickSlotTypes.Length; i++)
            {
                UtilityPickupType type = QuickSlotTypes[i];
                int previousTotal = GetPreviousUtilityCount(i);
                int currentTotal = inventory.GetUtilityCount(type);
                if (previousTotal > 0 || currentTotal <= 0)
                {
                    continue;
                }

                if (preparedUtilityItems[i] != null && HasUtilityStack(preparedUtilityItems[i]))
                {
                    continue;
                }

                ItemDefinition firstCollectedItem = FindFirstCollectedUtilityItem(i, type);
                if (firstCollectedItem != null)
                {
                    preparedUtilityItems[i] = firstCollectedItem;
                    manuallyPreparedUtilityItems[i] = false;
                }
            }
        }

        private ItemDefinition FindFirstCollectedUtilityItem(int typeIndex, UtilityPickupType type)
        {
            for (int rarity = 0; rarity < 4; rarity++)
            {
                LootRarity lootRarity = (LootRarity)rarity;
                int previousCount = previousUtilityCounts[typeIndex, rarity];
                int currentCount = inventory.GetUtilityCount(type, lootRarity);
                if (currentCount <= previousCount)
                {
                    continue;
                }

                ItemDefinition item = FindUtilityStackItem(type, lootRarity);
                return item != null ? item : DefaultItemDefinitions.GetUtility(type, lootRarity);
            }

            return FindDefaultPreparedUtilityItem(type);
        }

        private void SnapshotUtilityCounts()
        {
            for (int typeIndex = 0; typeIndex < QuickSlotTypes.Length; typeIndex++)
            {
                UtilityPickupType type = QuickSlotTypes[typeIndex];
                for (int rarity = 0; rarity < 4; rarity++)
                {
                    previousUtilityCounts[typeIndex, rarity] = inventory != null
                        ? inventory.GetUtilityCount(type, (LootRarity)rarity)
                        : 0;
                }
            }
        }

        private int GetPreviousUtilityCount(int typeIndex)
        {
            int total = 0;
            for (int rarity = 0; rarity < 4; rarity++)
            {
                total += previousUtilityCounts[typeIndex, rarity];
            }

            return total;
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

        private static int GetQuickSlotIndex(UtilityPickupType type)
        {
            for (int i = 0; i < QuickSlotTypes.Length; i++)
            {
                if (QuickSlotTypes[i] == type)
                {
                    return i;
                }
            }

            return -1;
        }

        private static int WrapIndex(int index, int count)
        {
            if (count <= 0)
            {
                return 0;
            }

            int wrapped = index % count;
            return wrapped < 0 ? wrapped + count : wrapped;
        }

        private static Vector2 GetRectScreenCenter(RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return (corners[0] + corners[2]) * 0.5f;
        }

        private void ClampVirtualCursorPosition()
        {
            const float margin = 10f;
            virtualCursorScreenPosition.x = Mathf.Clamp(virtualCursorScreenPosition.x, margin, Screen.width - margin);
            virtualCursorScreenPosition.y = Mathf.Clamp(virtualCursorScreenPosition.y, margin, Screen.height - margin);
        }

        private static string GetQuickSlotLabel(UtilityPickupType type)
        {
            switch (type)
            {
                case UtilityPickupType.Medkit:
                    return "BOT";
                case UtilityPickupType.Shield:
                    return "ESC";
                case UtilityPickupType.SpeedBoost:
                    return "VEL";
                default:
                    return "ITEM";
            }
        }

        private static string GetRarityShort(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Rare:
                    return "RAR";
                case LootRarity.Epic:
                    return "EPI";
                case LootRarity.Legendary:
                    return "LEG";
                default:
                    return "COM";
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

        private static void SetTextIfChanged(Text text, string value)
        {
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }

        private static void SetColorIfChanged(Graphic graphic, Color color)
        {
            if (graphic != null && graphic.color != color)
            {
                graphic.color = color;
            }
        }

        private static void SetInteractableIfChanged(Selectable selectable, bool interactable)
        {
            if (selectable != null && selectable.interactable != interactable)
            {
                selectable.interactable = interactable;
            }
        }

        private static void SetActiveIfChanged(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }
    }
}
