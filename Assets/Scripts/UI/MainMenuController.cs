using System.Collections.Generic;
using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRoyale.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string PandaWardrobeCatalogPath =
            "Characters/Panda/Wardrobe/Definitions/NR_Panda_Wardrobe_Catalog";
        private const float PandaPreviewTargetHeight = 6.9f;

        [SerializeField] private CharacterRoster roster;
        [SerializeField] private Text characterNameLabel;
        [SerializeField] private Text characterDescriptionLabel;
        [SerializeField] private Image primarySwatch;
        [SerializeField] private Image secondarySwatch;
        [SerializeField] private string gameSceneName = "NeonDistrict";
        [Header("Menu Focus")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button appearanceButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button previousCharacterButton;
        [SerializeField] private Button nextCharacterButton;
        [Header("Game Mode Section")]
        [SerializeField] private GameObject gameModePanel;
        [SerializeField] private Text gameModeTitleLabel;
        [SerializeField] private Text gameModeDescriptionLabel;
        [SerializeField] private Button trainingModeButton;
        [SerializeField] private Button miniRoyaleWithBotsButton;
        [SerializeField] private Button gameModeBackButton;
        [Header("Appearance Section")]
        [SerializeField] private GameObject appearancePanel;
        [SerializeField] private Text appearanceTitleLabel;
        [SerializeField] private Text appearanceOutfitLabel;
        [SerializeField] private Text appearanceHintLabel;
        [SerializeField] private Text appearanceSlotLabel;
        [SerializeField] private Text appearancePieceLabel;
        [SerializeField] private Button appearancePreviousSlotButton;
        [SerializeField] private Button appearanceNextSlotButton;
        [SerializeField] private Button appearancePreviousPieceButton;
        [SerializeField] private Button appearanceNextPieceButton;
        [SerializeField] private Button appearanceTogglePieceButton;
        [SerializeField] private WardrobeCatalogDefinition pandaWardrobeCatalog;
        [SerializeField] private Transform appearancePreviewRoot;
        [SerializeField] private Vector3 appearancePreviewPosition = new Vector3(-3.25f, -0.65f, 1.05f);
        [SerializeField] private Vector3 appearancePreviewRotation = new Vector3(0f, 145f, 0f);
        [SerializeField] private float appearancePreviewScale = 2.65f;
        [SerializeField] private float appearancePreviewSpinSpeed = 18f;
        [SerializeField] private float appearancePreviewTargetHeight = 5.8f;

        private readonly VirtualMenuCursor virtualCursor = new VirtualMenuCursor();
        private readonly List<WardrobePieceDefinition> appearanceSlotPieces = new List<WardrobePieceDefinition>();
        private readonly WardrobeSlot[] appearanceEditableSlots =
        {
            WardrobeSlot.Body,
            WardrobeSlot.Torso,
            WardrobeSlot.Legs,
            WardrobeSlot.Feet,
            WardrobeSlot.Hands,
            WardrobeSlot.Face,
            WardrobeSlot.Neck,
            WardrobeSlot.Waist
        };

        private int selectedIndex;
        private int selectedActionIndex;
        private int selectedGameModeIndex;
        private int cursorSelectionIndex;
        private bool gameModeSectionOpen;
        private bool appearanceSectionOpen;
        private GameObject currentAppearancePreview;
        private CharacterId previewCharacterId;
        private bool hasPreviewCharacter;
        private int selectedAppearanceSlotIndex;
        private int selectedAppearancePieceIndex = -1;
        private CharacterWardrobeController appearancePreviewWardrobe;
        private GameObject appearancePreviewLightRig;
        private WardrobePresetDefinition activeAppearancePreset;
        private WardrobeCatalogDefinition activeAppearanceCatalog;
        private int lastPointerActionFrame = -1;
        private int lastGameModeToggleFrame = -1;
        private int lastAppearanceToggleFrame = -1;

        private void Awake()
        {
            ResolveButtons();
            EnsureGameModeUi();
            EnsureAppearanceUi();
            ResolveButtons();
            ConfigureReadOnlyUi();
            ConfigureMainActionLayout();
            ConfigureNavigation();
            ConfigureEventSystem();
            EnsureVirtualCursor();
        }

        private void Start()
        {
            selectedIndex = (int)CharacterSelectionState.SelectedCharacter;
            RefreshSelection();
            ConfigureEventSystem();
            SelectCurrentAction();
            cursorSelectionIndex = GetMenuButtonIndex(GetCurrentActionButton());
            EnsureVirtualCursor();
            virtualCursor.ResetToSelection(GetMenuButtons(), cursorSelectionIndex);
            virtualCursor.SetVisible(true);
        }

        private void Update()
        {
            if (gameModeSectionOpen)
            {
                UpdateGameModeVirtualCursor();
                UpdateGameModeInput();
                return;
            }

            if (appearanceSectionOpen)
            {
                UpdateAppearanceVirtualCursor();
                UpdateAppearanceInput();
                UpdateAppearancePreviewMotion();
                return;
            }

            UpdateVirtualCursor();
            EnsureActionSelection();
            HandleMainPointerHover();

            if (GameInput.MenuPreviousDown)
            {
                SelectPrevious();
            }

            if (GameInput.MenuNextDown)
            {
                SelectNext();
            }

            if (GameInput.MenuUpDown)
            {
                SelectPreviousAction();
            }

            if (GameInput.MenuDownDown)
            {
                SelectNextAction();
            }

            if (GameInput.MenuSubmitDown)
            {
                InvokeCurrentAction();
            }
        }

        public void SelectNext()
        {
            if (roster == null || roster.Characters.Count == 0)
            {
                return;
            }

            selectedIndex = (selectedIndex + 1) % roster.Characters.Count;
            RefreshSelection();
        }

        public void SelectPrevious()
        {
            if (roster == null || roster.Characters.Count == 0)
            {
                return;
            }

            selectedIndex--;
            if (selectedIndex < 0)
            {
                selectedIndex = roster.Characters.Count - 1;
            }

            RefreshSelection();
        }

        public void Play()
        {
            if (lastGameModeToggleFrame == Time.frameCount)
            {
                return;
            }

            lastGameModeToggleFrame = Time.frameCount;
            SetGameModeSectionOpen(true);
        }

        public void StartTrainingMode()
        {
            StartMatch(MatchMode.Training);
        }

        public void StartMiniRoyaleWithBotsMode()
        {
            StartMatch(MatchMode.MiniRoyaleWithBots);
        }

        private void StartMatch(MatchMode mode)
        {
            CharacterDefinition selected = GetSelectedCharacter();
            if (selected == null || selected.prefab == null)
            {
                Debug.LogWarning("Cannot start match because no playable character is configured.");
                return;
            }

            CharacterSelectionState.SelectedCharacter = selected.id;
            CharacterSelectionState.SelectedMatchMode = mode;
            SceneManager.LoadScene(gameSceneName);
        }

        public void Quit()
        {
            Application.Quit();
        }

        public void ToggleAppearanceSection()
        {
            if (lastAppearanceToggleFrame == Time.frameCount)
            {
                return;
            }

            lastAppearanceToggleFrame = Time.frameCount;
            SetAppearanceSectionOpen(!appearanceSectionOpen);
        }

        private void UpdateGameModeInput()
        {
            if (GameInput.MenuCancelDown)
            {
                SetGameModeSectionOpen(false);
                return;
            }

            if (GameInput.MenuUpDown)
            {
                SelectPreviousGameModeAction();
            }

            if (GameInput.MenuDownDown)
            {
                SelectNextGameModeAction();
            }

            if (GameInput.MenuSubmitDown)
            {
                InvokeCurrentGameModeAction();
            }
        }

        private void UpdateAppearanceInput()
        {
            if (GameInput.MenuCancelDown)
            {
                SetAppearanceSectionOpen(false);
                return;
            }

            if (GameInput.MenuPreviousDown)
            {
                SelectPreviousAppearancePiece();
            }

            if (GameInput.MenuNextDown)
            {
                SelectNextAppearancePiece();
            }

            if (GameInput.MenuUpDown)
            {
                SelectPreviousAppearanceSlot();
            }

            if (GameInput.MenuDownDown)
            {
                SelectNextAppearanceSlot();
            }

            if (GameInput.MenuSubmitDown)
            {
                if (!TryInvokeAppearanceCursorButton())
                {
                    ToggleSelectedAppearancePiece();
                }
            }
        }

        private void HandleMainPointerHover()
        {
            if (!TryGetPointerButton(GetMenuButtons(), out Button hoveredButton, out int hoveredIndex))
            {
                return;
            }

            if (selectedActionIndex != hoveredIndex)
            {
                selectedActionIndex = hoveredIndex;
                SelectCurrentAction();
            }
        }

        private void InvokePointerButton(Button button)
        {
            if (!MenuButtonVisuals.CanSelect(button))
            {
                return;
            }

            InvokePointerAction(button.onClick.Invoke);
        }

        private void InvokePointerAction(UnityEngine.Events.UnityAction action)
        {
            if (lastPointerActionFrame == Time.frameCount || action == null)
            {
                return;
            }

            lastPointerActionFrame = Time.frameCount;
            action.Invoke();
        }

        private void SelectPreviousAction()
        {
            selectedActionIndex = selectedActionIndex <= 0 ? 2 : selectedActionIndex - 1;
            SelectCurrentAction();
        }

        private void SelectNextAction()
        {
            selectedActionIndex = selectedActionIndex >= 2 ? 0 : selectedActionIndex + 1;
            SelectCurrentAction();
        }

        private void InvokeCurrentAction()
        {
            Button selectedButton = GetSelectedButton();
            if (selectedButton != null && selectedButton.interactable)
            {
                selectedButton.onClick.Invoke();
            }
        }

        private void SelectCurrentAction()
        {
            Button selectedButton = GetSelectedButton();
            if (selectedButton == null)
            {
                return;
            }

            selectedButton.Select();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(selectedButton.gameObject);
            }

            cursorSelectionIndex = GetMenuButtonIndex(selectedButton);
            EnsureVirtualCursor();
            virtualCursor.ResetToSelection(GetMenuButtons(), cursorSelectionIndex);
            RefreshActionVisuals();
        }

        private void EnsureActionSelection()
        {
            GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (current == null || current.GetComponent<Button>() == null)
            {
                SelectCurrentAction();
            }
        }

        private Button GetSelectedButton()
        {
            switch (selectedActionIndex)
            {
                case 1:
                    return appearanceButton;
                case 2:
                    return quitButton;
                default:
                    return playButton;
            }
        }

        private Button GetCurrentActionButton()
        {
            return GetSelectedButton();
        }

        private Button[] GetMenuButtons()
        {
            return new[] { playButton, appearanceButton, quitButton };
        }

        private Button[] GetAppearanceButtons()
        {
            return new[] { appearanceButton, appearancePreviousSlotButton, appearanceNextSlotButton, appearancePreviousPieceButton, appearanceNextPieceButton, appearanceTogglePieceButton };
        }

        private Button[] GetGameModeButtons()
        {
            return new[] { trainingModeButton, miniRoyaleWithBotsButton, gameModeBackButton };
        }

        private int GetMenuButtonIndex(Button button)
        {
            Button[] buttons = GetMenuButtons();
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == button)
                {
                    return i;
                }
            }

            return 0;
        }

        private static bool TryGetPointerButton(Button[] buttons, out Button hoveredButton, out int hoveredIndex)
        {
            hoveredButton = null;
            hoveredIndex = -1;
            if (buttons == null)
            {
                return false;
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (IsPointerOverButton(button))
                {
                    hoveredButton = button;
                    hoveredIndex = i;
                    return true;
                }
            }

            return false;
        }

        private static bool IsPointerOverButton(Button button)
        {
            if (!MenuButtonVisuals.CanSelect(button))
            {
                return false;
            }

            RectTransform rect = button.transform as RectTransform;
            return rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition, null);
        }

        private void UpdateAppearanceVirtualCursor()
        {
            EnsureVirtualCursor();
            Button[] buttons = GetAppearanceButtons();
            if (virtualCursor.Update(buttons, ref cursorSelectionIndex))
            {
                RefreshAppearanceCursorVisuals();
            }
        }

        private void UpdateGameModeVirtualCursor()
        {
            EnsureVirtualCursor();
            Button[] buttons = GetGameModeButtons();
            if (virtualCursor.Update(buttons, ref cursorSelectionIndex))
            {
                selectedGameModeIndex = Mathf.Clamp(cursorSelectionIndex, 0, buttons.Length - 1);
                RefreshGameModeCursorVisuals();
                RefreshGameModeDescription();
            }

            if (TryGetPointerButton(buttons, out Button hoveredButton, out int hoveredIndex))
            {
                if (selectedGameModeIndex != hoveredIndex)
                {
                    selectedGameModeIndex = hoveredIndex;
                    SelectCurrentGameModeAction();
                }
            }
        }

        private void SelectPreviousGameModeAction()
        {
            selectedGameModeIndex = selectedGameModeIndex <= 0 ? 2 : selectedGameModeIndex - 1;
            SelectCurrentGameModeAction();
        }

        private void SelectNextGameModeAction()
        {
            selectedGameModeIndex = selectedGameModeIndex >= 2 ? 0 : selectedGameModeIndex + 1;
            SelectCurrentGameModeAction();
        }

        private void InvokeCurrentGameModeAction()
        {
            Button button = GetSelectedGameModeButton();
            if (button != null && button.interactable)
            {
                InvokePointerButton(button);
            }
        }

        private void SelectCurrentGameModeAction()
        {
            Button selectedButton = GetSelectedGameModeButton();
            if (selectedButton == null)
            {
                return;
            }

            selectedButton.Select();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(selectedButton.gameObject);
            }

            Button[] buttons = GetGameModeButtons();
            cursorSelectionIndex = GetButtonIndex(buttons, selectedButton);
            EnsureVirtualCursor();
            virtualCursor.ResetToSelection(buttons, cursorSelectionIndex);
            RefreshGameModeCursorVisuals();
            RefreshGameModeDescription();
        }

        private Button GetSelectedGameModeButton()
        {
            switch (selectedGameModeIndex)
            {
                case 1:
                    return miniRoyaleWithBotsButton;
                case 2:
                    return gameModeBackButton;
                default:
                    return trainingModeButton;
            }
        }

        private bool TryInvokeAppearanceCursorButton()
        {
            Button[] buttons = GetAppearanceButtons();
            if (buttons == null || cursorSelectionIndex < 0 || cursorSelectionIndex >= buttons.Length)
            {
                return false;
            }

            Button button = buttons[cursorSelectionIndex];
            if (!MenuButtonVisuals.CanSelect(button))
            {
                return false;
            }

            InvokePointerButton(button);
            return true;
        }

        private void SelectAppearanceCursorButton(Button button)
        {
            Button[] buttons = GetAppearanceButtons();
            cursorSelectionIndex = GetButtonIndex(buttons, button);
            EnsureVirtualCursor();
            virtualCursor.ResetToSelection(buttons, cursorSelectionIndex);

            if (MenuButtonVisuals.CanSelect(button))
            {
                button.Select();
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(button.gameObject);
                }
            }

            RefreshAppearanceCursorVisuals();
        }

        private void RefreshAppearanceCursorVisuals()
        {
            Button[] buttons = GetAppearanceButtons();
            for (int i = 0; i < buttons.Length; i++)
            {
                MenuButtonVisuals.Apply(buttons[i], i == cursorSelectionIndex);
            }
        }

        private void RefreshGameModeCursorVisuals()
        {
            Button[] buttons = GetGameModeButtons();
            for (int i = 0; i < buttons.Length; i++)
            {
                MenuButtonVisuals.Apply(buttons[i], gameModeSectionOpen && i == selectedGameModeIndex);
            }
        }

        private void UpdateVirtualCursor()
        {
            EnsureVirtualCursor();
            Button[] buttons = GetMenuButtons();
            if (virtualCursor.Update(buttons, ref cursorSelectionIndex))
            {
                selectedActionIndex = Mathf.Clamp(cursorSelectionIndex, 0, 2);
                RefreshActionVisuals();
            }
        }

        private void EnsureVirtualCursor()
        {
            virtualCursor.Ensure(transform, "Main Menu Virtual Cursor");
        }

        private void RefreshActionVisuals()
        {
            MenuButtonVisuals.Apply(playButton, selectedActionIndex == 0);
            MenuButtonVisuals.Apply(appearanceButton, selectedActionIndex == 1);
            MenuButtonVisuals.Apply(quitButton, selectedActionIndex == 2);
        }

        private void ResolveButtons()
        {
            playButton ??= FindButton("JUGAR Button");
            appearanceButton ??= FindButton("APARIENCIAS Button");
            quitButton ??= FindButton("SALIR Button");
            previousCharacterButton ??= FindButton("< Button");
            nextCharacterButton ??= FindButton("> Button");
        }

        private void ConfigureNavigation()
        {
            MenuButtonVisuals.DisableNavigation(playButton);
            MenuButtonVisuals.DisableNavigation(appearanceButton);
            MenuButtonVisuals.DisableNavigation(quitButton);
            MenuButtonVisuals.DisableNavigation(previousCharacterButton);
            MenuButtonVisuals.DisableNavigation(nextCharacterButton);
            MenuButtonVisuals.DisableNavigation(trainingModeButton);
            MenuButtonVisuals.DisableNavigation(miniRoyaleWithBotsButton);
            MenuButtonVisuals.DisableNavigation(gameModeBackButton);
            MenuButtonVisuals.DisableNavigation(appearancePreviousSlotButton);
            MenuButtonVisuals.DisableNavigation(appearanceNextSlotButton);
            MenuButtonVisuals.DisableNavigation(appearancePreviousPieceButton);
            MenuButtonVisuals.DisableNavigation(appearanceNextPieceButton);
            MenuButtonVisuals.DisableNavigation(appearanceTogglePieceButton);
            RefreshActionVisuals();
        }

        private void ConfigureMainActionLayout()
        {
            SetButtonLayout(playButton, new Vector2(0.5f, 0.35f), new Vector2(250f, 56f));
            SetButtonLayout(appearanceButton, new Vector2(0.5f, 0.25f), new Vector2(250f, 48f));
            SetButtonLayout(quitButton, new Vector2(0.5f, 0.16f), new Vector2(210f, 46f));
        }

        private void ConfigureGameModeActionLayout(bool open)
        {
            if (playButton != null)
            {
                playButton.gameObject.SetActive(!open);
            }

            if (appearanceButton != null)
            {
                appearanceButton.gameObject.SetActive(!open);
            }

            if (quitButton != null)
            {
                quitButton.gameObject.SetActive(!open);
            }

            if (!open)
            {
                ConfigureMainActionLayout();
                RefreshActionVisuals();
            }
        }

        private void ConfigureAppearanceActionLayout(bool open)
        {
            if (playButton != null)
            {
                playButton.gameObject.SetActive(!open);
            }

            if (quitButton != null)
            {
                quitButton.gameObject.SetActive(!open);
            }

            SetButtonLayout(appearanceButton,
                open ? new Vector2(0.20f, 0.12f) : new Vector2(0.5f, 0.25f),
                open ? new Vector2(180f, 44f) : new Vector2(250f, 48f));

            SetButtonText(appearanceButton, open ? "VOLVER" : "APARIENCIAS");
        }

        private static void SetButtonLayout(Button button, Vector2 anchorPosition, Vector2 dimensions)
        {
            if (button == null)
            {
                return;
            }

            RectTransform rect = button.transform as RectTransform;
            if (rect == null)
            {
                return;
            }

            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = Vector2.zero;
        }

        private void ConfigureReadOnlyUi()
        {
            SetReadOnlyGraphic(characterNameLabel);
            SetReadOnlyGraphic(characterDescriptionLabel);
            SetReadOnlyGraphic(primarySwatch);
            SetReadOnlyGraphic(secondarySwatch);
            SetReadOnlyGraphic(appearanceTitleLabel);
            SetReadOnlyGraphic(appearanceOutfitLabel);
            SetReadOnlyGraphic(appearanceHintLabel);
            SetReadOnlyGraphic(appearanceSlotLabel);
            SetReadOnlyGraphic(appearancePieceLabel);
            SetReadOnlyGraphic(gameModeTitleLabel);
            SetReadOnlyGraphic(gameModeDescriptionLabel);
        }

        private static void SetReadOnlyGraphic(Graphic graphic)
        {
            if (graphic != null)
            {
                graphic.raycastTarget = false;
            }
        }

        private void ConfigureEventSystem()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                GameObject eventSystemObject = new GameObject("EventSystem");
                eventSystem = eventSystemObject.AddComponent<EventSystem>();
                eventSystemObject.AddComponent<StandaloneInputModule>();
            }

            eventSystem.sendNavigationEvents = false;
        }

        private static Button FindButton(string objectName)
        {
            GameObject found = GameObject.Find(objectName);
            return found != null ? found.GetComponent<Button>() : null;
        }

        private void RefreshSelection()
        {
            CharacterDefinition selected = GetSelectedCharacter();
            if (selected == null)
            {
                return;
            }

            CharacterSelectionState.SelectedCharacter = selected.id;
            if (characterNameLabel != null)
            {
                characterNameLabel.text = selected.displayName;
            }

            if (characterDescriptionLabel != null)
            {
                characterDescriptionLabel.text = FormatCharacterDescription(selected);
            }

            if (primarySwatch != null)
            {
                primarySwatch.color = selected.primaryNeonColor;
            }

            if (secondarySwatch != null)
            {
                secondarySwatch.color = selected.secondaryNeonColor;
            }

            RefreshAppearanceSection(selected);
        }

        private CharacterDefinition GetSelectedCharacter()
        {
            if (roster == null || roster.Characters.Count == 0)
            {
                return null;
            }

            selectedIndex = Mathf.Clamp(selectedIndex, 0, roster.Characters.Count - 1);
            return roster.Characters[selectedIndex];
        }

        private static string FormatCharacterDescription(CharacterDefinition character)
        {
            string description = character.shortDescription;
            description += "\nFauna: " + GetFaunaLabel(character.faunaClass);
            description += "  |  Perfil: " + GetRoleLabel(character.abilityRole);

            if (!string.IsNullOrWhiteSpace(character.abilitySummary))
            {
                description += "\n" + character.abilitySummary;
            }

            description += "\nVida " + Mathf.RoundToInt(character.maxHealth) +
                "  |  Movimiento " + character.moveSpeed.ToString("0.0") +
                "  |  Sprint " + character.sprintSpeed.ToString("0.0");
            return description;
        }

        private static string GetFaunaLabel(CharacterFaunaClass faunaClass)
        {
            switch (faunaClass)
            {
                case CharacterFaunaClass.Bird:
                    return "Ave";
                case CharacterFaunaClass.Fish:
                    return "Pez cartilaginoso";
                case CharacterFaunaClass.Reptile:
                    return "Reptil";
                default:
                    return "Mamifero";
            }
        }

        private static string GetRoleLabel(CharacterAbilityRole role)
        {
            switch (role)
            {
                case CharacterAbilityRole.Infiltrator:
                    return "Infiltrador";
                case CharacterAbilityRole.Tank:
                    return "Tanque";
                case CharacterAbilityRole.Speedster:
                    return "Velocista";
                case CharacterAbilityRole.Attacker:
                    return "Atacante";
                case CharacterAbilityRole.Defender:
                    return "Defensor";
                default:
                    return "Lider";
            }
        }

        private void SetAppearanceSectionOpen(bool open)
        {
            if (open && gameModeSectionOpen)
            {
                SetGameModeSectionOpen(false);
            }

            appearanceSectionOpen = open;
            if (appearancePanel != null)
            {
                appearancePanel.SetActive(open);
            }

            selectedActionIndex = open ? 1 : Mathf.Clamp(selectedActionIndex, 0, 2);
            ConfigureAppearanceActionLayout(open);
            SetSelectionDetailsVisible(!open);
            SetMainTitleVisible(!open);
            SetAppearancePreviewLighting(open);
            if (open)
            {
                selectedAppearanceSlotIndex = FindFirstAvailableAppearanceSlotIndex(GetSelectedCharacter());
                selectedAppearancePieceIndex = -1;
            }

            RefreshAppearanceSection(GetSelectedCharacter());
            if (open)
            {
                SelectAppearanceCursorButton(appearanceTogglePieceButton);
            }
            else
            {
                SelectCurrentAction();
            }
        }

        private void SetGameModeSectionOpen(bool open)
        {
            if (open && appearanceSectionOpen)
            {
                SetAppearanceSectionOpen(false);
            }

            gameModeSectionOpen = open;
            if (gameModePanel != null)
            {
                gameModePanel.SetActive(open);
            }

            ConfigureGameModeActionLayout(open);
            SetSelectionDetailsVisible(!open);
            SetMainTitleVisible(!open);
            if (open)
            {
                selectedGameModeIndex = 0;
                SelectCurrentGameModeAction();
            }
            else
            {
                selectedActionIndex = 0;
                SelectCurrentAction();
            }
        }

        private void RefreshGameModeDescription()
        {
            if (gameModeTitleLabel != null)
            {
                gameModeTitleLabel.text = "MODO DE JUEGO";
            }

            if (gameModeDescriptionLabel == null)
            {
                return;
            }

            switch (selectedGameModeIndex)
            {
                case 1:
                    gameModeDescriptionLabel.text = "Mini Royale con Bots\nPartida actual de 1 jugador contra 9 bots.";
                    break;
                case 2:
                    gameModeDescriptionLabel.text = "Volver\nRegresa al menu principal.";
                    break;
                default:
                    gameModeDescriptionLabel.text = "Entrenamiento\nEntra solo para practicar, revisar el atuendo equipado y probar controles sin bots.";
                    break;
            }
        }

        private void SetSelectionDetailsVisible(bool visible)
        {
            SetGraphicVisible(characterNameLabel, visible);
            SetGraphicVisible(characterDescriptionLabel, visible);
            SetGraphicVisible(primarySwatch, visible);
            SetGraphicVisible(secondarySwatch, visible);
            if (previousCharacterButton != null)
            {
                previousCharacterButton.gameObject.SetActive(visible);
            }

            if (nextCharacterButton != null)
            {
                nextCharacterButton.gameObject.SetActive(visible);
            }
        }

        private static void SetGraphicVisible(Graphic graphic, bool visible)
        {
            if (graphic != null)
            {
                graphic.gameObject.SetActive(visible);
            }
        }

        private static void SetMainTitleVisible(bool visible)
        {
            Text[] labels = FindObjectsByType<Text>(FindObjectsInactive.Exclude);
            for (int i = 0; i < labels.Length; i++)
            {
                Text label = labels[i];
                if (label != null && label.text == "NEON ROYALE")
                {
                    label.gameObject.SetActive(visible);
                }
            }
        }

        private void RefreshAppearanceSection(CharacterDefinition selected)
        {
            if (appearancePanel != null)
            {
                appearancePanel.SetActive(appearanceSectionOpen);
            }

            if (selected == null)
            {
                ClearAppearancePreview();
                return;
            }

            if (appearanceTitleLabel != null)
            {
                appearanceTitleLabel.text = "APARIENCIAS - " + selected.displayName;
            }

            activeAppearancePreset = GetAppearancePreset(selected);
            activeAppearanceCatalog = GetAppearanceCatalog(selected);

            if (appearanceHintLabel != null)
            {
                appearanceHintLabel.text = CatalogHasAnyPiece(activeAppearanceCatalog)
                    ? "Slot arriba/abajo, pieza izquierda/derecha, confirmar para equipar o quitar."
                    : selected.id == CharacterId.Panda && selected.prefab.GetComponent<PandaUnityAIPlayableVisual>() != null
                        ? "Panda base listo. Atuendo nuevo completo y por piezas pendiente."
                        : "Este personaje aun usa apariencia base.";
            }

            if (appearanceSectionOpen)
            {
                RefreshAppearancePreview(selected, activeAppearancePreset);
                SyncSelectedAppearancePieceFromPreview();
            }
            else
            {
                ClearAppearancePreview();
            }

            RefreshAppearanceControls();
            RefreshAppearanceOutfitLabel();
        }

        private WardrobePresetDefinition GetAppearancePreset(CharacterDefinition selected)
        {
            if (selected == null || selected.prefab == null)
            {
                return null;
            }

            CharacterWardrobeController wardrobe = selected.prefab.GetComponent<CharacterWardrobeController>();
            return wardrobe != null ? wardrobe.DefaultPreset : null;
        }

        private WardrobeCatalogDefinition GetAppearanceCatalog(CharacterDefinition selected)
        {
            if (selected == null)
            {
                return null;
            }

            if (selected.id == CharacterId.Panda)
            {
                if (pandaWardrobeCatalog == null)
                {
                    pandaWardrobeCatalog = Resources.Load<WardrobeCatalogDefinition>(PandaWardrobeCatalogPath);
                }

                return pandaWardrobeCatalog;
            }

            return null;
        }

        private static bool CatalogHasAnyPiece(WardrobeCatalogDefinition catalog)
        {
            return catalog != null && catalog.Pieces != null && catalog.Pieces.Count > 0;
        }

        private static string FormatOutfitSummary(WardrobePresetDefinition preset)
        {
            if (preset == null || preset.Pieces == null || preset.Pieces.Count == 0)
            {
                return "Atuendo equipado\nBase del personaje";
            }

            string summary = "Atuendo equipado\n" + preset.DisplayName;
            for (int i = 0; i < preset.Pieces.Count; i++)
            {
                WardrobePieceDefinition piece = preset.Pieces[i];
                if (piece != null)
                {
                    summary += "\n" + GetSlotLabel(piece.Slot) + ": " + piece.DisplayName;
                }
            }

            return summary;
        }

        private static string GetSlotLabel(WardrobeSlot slot)
        {
            switch (slot)
            {
                case WardrobeSlot.Body:
                    return "Cuerpo";
                case WardrobeSlot.Torso:
                    return "Torso";
                case WardrobeSlot.Legs:
                    return "Piernas";
                case WardrobeSlot.Feet:
                    return "Calzado";
                case WardrobeSlot.Hands:
                    return "Guantes";
                case WardrobeSlot.Face:
                    return "Rostro";
                case WardrobeSlot.Neck:
                    return "Cuello";
                case WardrobeSlot.Back:
                    return "Espalda";
                case WardrobeSlot.Waist:
                    return "Cintura";
                default:
                    return slot.ToString();
            }
        }

        private WardrobeSlot GetSelectedAppearanceSlot()
        {
            selectedAppearanceSlotIndex = Mathf.Clamp(selectedAppearanceSlotIndex, 0, appearanceEditableSlots.Length - 1);
            return appearanceEditableSlots[selectedAppearanceSlotIndex];
        }

        private int FindFirstAvailableAppearanceSlotIndex(CharacterDefinition selected)
        {
            WardrobeCatalogDefinition catalog = GetAppearanceCatalog(selected);
            if (catalog == null)
            {
                return Mathf.Clamp(selectedAppearanceSlotIndex, 0, appearanceEditableSlots.Length - 1);
            }

            int currentIndex = Mathf.Clamp(selectedAppearanceSlotIndex, 0, appearanceEditableSlots.Length - 1);
            if (catalog.HasAnyPieceFor(appearanceEditableSlots[currentIndex]))
            {
                return currentIndex;
            }

            for (int i = 0; i < appearanceEditableSlots.Length; i++)
            {
                if (catalog.HasAnyPieceFor(appearanceEditableSlots[i]))
                {
                    return i;
                }
            }

            return currentIndex;
        }

        private int PopulateAppearanceSlotPieces(WardrobeSlot slot)
        {
            appearanceSlotPieces.Clear();
            if (activeAppearanceCatalog == null || activeAppearanceCatalog.CharacterFit != CharacterId.Panda)
            {
                return 0;
            }

            return activeAppearanceCatalog.GetPieces(slot, appearanceSlotPieces);
        }

        private void SelectPreviousAppearanceSlot()
        {
            selectedAppearanceSlotIndex = (selectedAppearanceSlotIndex - 1 + appearanceEditableSlots.Length) % appearanceEditableSlots.Length;
            SyncSelectedAppearancePieceFromPreview();
            RefreshAppearanceControls();
        }

        private void SelectNextAppearanceSlot()
        {
            selectedAppearanceSlotIndex = (selectedAppearanceSlotIndex + 1) % appearanceEditableSlots.Length;
            SyncSelectedAppearancePieceFromPreview();
            RefreshAppearanceControls();
        }

        private void SelectPreviousAppearancePiece()
        {
            CycleAppearancePiece(-1);
        }

        private void SelectNextAppearancePiece()
        {
            CycleAppearancePiece(1);
        }

        private void CycleAppearancePiece(int direction)
        {
            WardrobeSlot slot = GetSelectedAppearanceSlot();
            int pieceCount = PopulateAppearanceSlotPieces(slot);
            if (pieceCount == 0)
            {
                selectedAppearancePieceIndex = -1;
                RefreshAppearanceControls();
                return;
            }

            int optionCount = pieceCount + 1;
            int currentOption = selectedAppearancePieceIndex + 1;
            currentOption = (currentOption + direction + optionCount) % optionCount;
            selectedAppearancePieceIndex = currentOption - 1;
            RefreshAppearanceControls();
        }

        private void ToggleSelectedAppearancePiece()
        {
            if (appearancePreviewWardrobe == null)
            {
                return;
            }

            WardrobePieceDefinition failedPiece = null;
            WardrobeSlot slot = GetSelectedAppearanceSlot();
            int pieceCount = PopulateAppearanceSlotPieces(slot);
            if (selectedAppearancePieceIndex < 0 || selectedAppearancePieceIndex >= pieceCount)
            {
                appearancePreviewWardrobe.ClearSlot(slot);
                SaveAppearanceSelection(slot, null);
            }
            else
            {
                WardrobePieceDefinition selectedPiece = appearanceSlotPieces[selectedAppearancePieceIndex];
                if (appearancePreviewWardrobe.TryGetEquippedPiece(slot, out WardrobePieceDefinition equipped) && equipped == selectedPiece)
                {
                    appearancePreviewWardrobe.ClearSlot(slot);
                    selectedAppearancePieceIndex = -1;
                    SaveAppearanceSelection(slot, null);
                }
                else
                {
                    PrepareAppearanceSlotForEquip(selectedPiece.Slot);
                    if (appearancePreviewWardrobe.Equip(selectedPiece))
                    {
                        SaveAppearanceSelection(slot, selectedPiece);
                    }
                    else
                    {
                        failedPiece = selectedPiece;
                    }
                }
            }

            RefreshAppearanceControls();
            RefreshAppearanceOutfitLabel();
            if (failedPiece != null && appearancePieceLabel != null)
            {
                appearancePieceLabel.text = failedPiece.DisplayName + "\nNo se pudo equipar";
            }
        }

        private void PrepareAppearanceSlotForEquip(WardrobeSlot slot)
        {
            if (appearancePreviewWardrobe == null)
            {
                return;
            }

            if (slot == WardrobeSlot.Body)
            {
                for (int i = 0; i < appearanceEditableSlots.Length; i++)
                {
                    WardrobeSlot otherSlot = appearanceEditableSlots[i];
                    if (otherSlot == WardrobeSlot.Body)
                    {
                        continue;
                    }

                    appearancePreviewWardrobe.ClearSlot(otherSlot);
                    SaveAppearanceSelection(otherSlot, null);
                }

                return;
            }

            appearancePreviewWardrobe.ClearSlot(WardrobeSlot.Body);
            SaveAppearanceSelection(WardrobeSlot.Body, null);
        }

        private void SaveAppearanceSelection(WardrobeSlot slot, WardrobePieceDefinition piece)
        {
            CharacterDefinition selected = GetSelectedCharacter();
            if (selected == null)
            {
                return;
            }

            CharacterSelectionState.SetWardrobePiece(selected.id, slot, piece != null ? piece.PieceId : null);
        }

        private void SyncSelectedAppearancePieceFromPreview()
        {
            WardrobeSlot slot = GetSelectedAppearanceSlot();
            int pieceCount = PopulateAppearanceSlotPieces(slot);
            selectedAppearancePieceIndex = -1;
            if (appearancePreviewWardrobe == null || pieceCount == 0)
            {
                return;
            }

            if (!appearancePreviewWardrobe.TryGetEquippedPiece(slot, out WardrobePieceDefinition equipped))
            {
                return;
            }

            for (int i = 0; i < pieceCount; i++)
            {
                if (appearanceSlotPieces[i] == equipped)
                {
                    selectedAppearancePieceIndex = i;
                    return;
                }
            }
        }

        private void RefreshAppearanceControls()
        {
            WardrobeSlot slot = GetSelectedAppearanceSlot();
            int pieceCount = PopulateAppearanceSlotPieces(slot);
            selectedAppearancePieceIndex = Mathf.Clamp(selectedAppearancePieceIndex, -1, pieceCount - 1);
            WardrobePieceDefinition selectedPiece = selectedAppearancePieceIndex >= 0 && selectedAppearancePieceIndex < pieceCount
                ? appearanceSlotPieces[selectedAppearancePieceIndex]
                : null;
            bool hasWardrobeOptions = pieceCount > 0;
            bool isEquipped = selectedPiece != null
                && appearancePreviewWardrobe != null
                && appearancePreviewWardrobe.TryGetEquippedPiece(slot, out WardrobePieceDefinition equipped)
                && equipped == selectedPiece;

            if (appearanceSlotLabel != null)
            {
                appearanceSlotLabel.text = hasWardrobeOptions ? "Slot\n" + GetSlotLabel(slot) : "Panda\nBase";
            }

            if (appearancePieceLabel != null)
            {
                if (!hasWardrobeOptions)
                {
                    appearancePieceLabel.text = "Atuendo nuevo\nEn construccion";
                }
                else
                {
                    string pieceName = selectedPiece != null ? selectedPiece.DisplayName : "Sin pieza";
                    string state = selectedPiece == null ? "Quitar este slot" : isEquipped ? "Equipada" : "Disponible";
                    appearancePieceLabel.text = pieceName + "\n" + state;
                }
            }

            SetButtonText(appearanceTogglePieceButton, selectedPiece != null && !isEquipped ? "EQUIPAR" : "QUITAR");
            if (appearancePreviousSlotButton != null)
            {
                appearancePreviousSlotButton.gameObject.SetActive(hasWardrobeOptions);
                appearancePreviousSlotButton.interactable = hasWardrobeOptions;
            }

            if (appearanceNextSlotButton != null)
            {
                appearanceNextSlotButton.gameObject.SetActive(hasWardrobeOptions);
                appearanceNextSlotButton.interactable = hasWardrobeOptions;
            }

            if (appearancePreviousPieceButton != null)
            {
                appearancePreviousPieceButton.gameObject.SetActive(hasWardrobeOptions);
                appearancePreviousPieceButton.interactable = hasWardrobeOptions;
            }

            if (appearanceNextPieceButton != null)
            {
                appearanceNextPieceButton.gameObject.SetActive(hasWardrobeOptions);
                appearanceNextPieceButton.interactable = hasWardrobeOptions;
            }

            if (appearanceTogglePieceButton != null)
            {
                appearanceTogglePieceButton.gameObject.SetActive(hasWardrobeOptions);
                appearanceTogglePieceButton.interactable = hasWardrobeOptions;
            }
            if (appearanceSectionOpen)
            {
                RefreshAppearanceCursorVisuals();
            }
        }

        private void RefreshAppearanceOutfitLabel()
        {
            if (appearanceOutfitLabel == null)
            {
                return;
            }

            if (appearancePreviewWardrobe == null)
            {
                appearanceOutfitLabel.text = FormatOutfitSummary(activeAppearancePreset);
                return;
            }

            string summary = "Atuendo equipado\n" + (activeAppearancePreset != null ? activeAppearancePreset.DisplayName : "Personalizado");
            bool hasAnyPiece = false;
            for (int i = 0; i < appearanceEditableSlots.Length; i++)
            {
                WardrobeSlot slot = appearanceEditableSlots[i];
                if (appearancePreviewWardrobe.TryGetEquippedPiece(slot, out WardrobePieceDefinition piece) && piece != null)
                {
                    summary += "\n" + GetSlotLabel(slot) + ": " + piece.DisplayName;
                    hasAnyPiece = true;
                }
            }

            appearanceOutfitLabel.text = hasAnyPiece ? summary : "Atuendo equipado\nBase del personaje";
        }

        private void RefreshAppearancePreview(CharacterDefinition selected, WardrobePresetDefinition preset)
        {
            if (selected == null || selected.prefab == null)
            {
                ClearAppearancePreview();
                return;
            }

            if (currentAppearancePreview != null
                && hasPreviewCharacter
                && previewCharacterId == selected.id
                && HasVisibleRenderers(currentAppearancePreview))
            {
                return;
            }

            ClearAppearancePreview();
            EnsureAppearancePreviewRoot();
            if (appearancePreviewRoot == null)
            {
                return;
            }

            bool usesPresetPreview;
            GameObject source = ResolvePreviewSource(selected, preset, out usesPresetPreview);
            if (source == null)
            {
                return;
            }

            currentAppearancePreview = Instantiate(source, appearancePreviewRoot);
            currentAppearancePreview.name = selected.displayName + " Appearance Preview";
            currentAppearancePreview.transform.localPosition = Vector3.zero;
            currentAppearancePreview.transform.localRotation = Quaternion.identity;
            currentAppearancePreview.transform.localScale = Vector3.one;
            PreparePreviewObject(currentAppearancePreview);
            ActivatePreviewRenderers(currentAppearancePreview);
            ApplyPreviewWardrobe(selected, preset, currentAppearancePreview.transform, usesPresetPreview);
            float previewTargetHeight = selected.id == CharacterId.Panda
                && selected.prefab.GetComponent<PandaUnityAIPlayableVisual>() != null
                ? PandaPreviewTargetHeight
                : appearancePreviewTargetHeight;
            FitPreviewToGround(currentAppearancePreview, previewTargetHeight);

            previewCharacterId = selected.id;
            hasPreviewCharacter = true;
        }

        private GameObject ResolvePreviewSource(CharacterDefinition selected, WardrobePresetDefinition preset, out bool usesPresetPreview)
        {
            usesPresetPreview = false;
            PandaUnityAIPlayableVisual playableVisual = selected != null && selected.prefab != null
                ? selected.prefab.GetComponent<PandaUnityAIPlayableVisual>()
                : null;
            if (playableVisual != null && playableVisual.AppearancePreviewPrefab != null)
            {
                return GetPreviewSource(playableVisual.AppearancePreviewPrefab);
            }

            WardrobeCatalogDefinition catalog = activeAppearanceCatalog ?? GetAppearanceCatalog(selected);
            if (!CatalogHasAnyPiece(catalog) && preset != null)
            {
                GameObject presetPreview = preset.LoadPreviewPrefab();
                if (presetPreview != null)
                {
                    usesPresetPreview = true;
                    return presetPreview;
                }
            }

            return GetPreviewSource(selected != null ? selected.prefab : null);
        }

        private static GameObject GetPreviewSource(GameObject prefab)
        {
            if (prefab == null)
            {
                return null;
            }

            Transform finalVisual = prefab.transform.Find("Final Panda 3D Visual");
            return finalVisual != null ? finalVisual.gameObject : prefab;
        }

        private void ApplyPreviewWardrobe(CharacterDefinition selected, WardrobePresetDefinition preset, Transform previewVisual, bool usesPresetPreview)
        {
            if (selected == null || previewVisual == null)
            {
                return;
            }

            CharacterWardrobeController wardrobe = appearancePreviewRoot.GetComponent<CharacterWardrobeController>();
            if (wardrobe == null)
            {
                wardrobe = appearancePreviewRoot.gameObject.AddComponent<CharacterWardrobeController>();
            }

            wardrobe.Configure(selected.id, preset, false);
            CharacterWardrobeController sourceWardrobe = selected.prefab != null ? selected.prefab.GetComponent<CharacterWardrobeController>() : null;
            if (sourceWardrobe != null)
            {
                wardrobe.ConfigureBaseHiddenRendererRules(sourceWardrobe.CreateBaseHiddenRendererRulesCopy());
            }

            wardrobe.SetVisualRoot(previewVisual);
            wardrobe.ClearAll();
            if (!usesPresetPreview && preset != null)
            {
                wardrobe.ApplyPreset(preset);
            }

            appearancePreviewWardrobe = wardrobe;
            ApplySavedAppearance(selected, wardrobe);
        }

        private void ApplySavedAppearance(CharacterDefinition selected, CharacterWardrobeController wardrobe)
        {
            if (selected == null || wardrobe == null)
            {
                return;
            }

            WardrobeCatalogDefinition catalog = activeAppearanceCatalog ?? GetAppearanceCatalog(selected);
            if (catalog == null)
            {
                return;
            }

            for (int i = 0; i < appearanceEditableSlots.Length; i++)
            {
                WardrobeSlot slot = appearanceEditableSlots[i];
                if (!CharacterSelectionState.TryGetWardrobePiece(selected.id, slot, out string pieceId))
                {
                    continue;
                }

                if (CharacterSelectionState.IsWardrobeSlotCleared(pieceId))
                {
                    wardrobe.ClearSlot(slot);
                    continue;
                }

                WardrobePieceDefinition piece = FindAppearancePiece(catalog, slot, pieceId);
                if (piece != null)
                {
                    wardrobe.Equip(piece);
                }
            }
        }

        private static WardrobePieceDefinition FindAppearancePiece(WardrobeCatalogDefinition catalog, WardrobeSlot slot, string pieceId)
        {
            IReadOnlyList<WardrobePieceDefinition> pieces = catalog.Pieces;
            for (int i = 0; i < pieces.Count; i++)
            {
                WardrobePieceDefinition piece = pieces[i];
                if (piece != null && piece.Slot == slot && piece.PieceId == pieceId)
                {
                    return piece;
                }
            }

            return null;
        }

        private static void PreparePreviewObject(GameObject preview)
        {
            if (preview == null)
            {
                return;
            }

            MonoBehaviour[] behaviours = preview.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null)
                {
                    behaviours[i].enabled = false;
                }
            }

            Collider[] colliders = preview.GetComponentsInChildren<Collider>(true);
            for (int i = colliders.Length - 1; i >= 0; i--)
            {
                Destroy(colliders[i]);
            }

            Rigidbody[] bodies = preview.GetComponentsInChildren<Rigidbody>(true);
            for (int i = bodies.Length - 1; i >= 0; i--)
            {
                Destroy(bodies[i]);
            }

            CharacterController[] controllers = preview.GetComponentsInChildren<CharacterController>(true);
            for (int i = controllers.Length - 1; i >= 0; i--)
            {
                Destroy(controllers[i]);
            }
        }

        private static bool HasVisibleRenderers(GameObject preview)
        {
            if (preview == null)
            {
                return false;
            }

            Renderer[] renderers = preview.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                {
                    return true;
                }
            }

            return false;
        }

        private static void ActivatePreviewRenderers(GameObject preview)
        {
            if (preview == null)
            {
                return;
            }

            Renderer[] renderers = preview.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                renderer.gameObject.SetActive(true);
                renderer.enabled = true;
                renderer.forceRenderingOff = false;
            }
        }

        private void FitPreviewToGround(GameObject preview, float targetHeight)
        {
            if (preview == null || appearancePreviewRoot == null)
            {
                return;
            }

            if (!TryCalculateRendererBounds(preview, out Bounds bounds))
            {
                return;
            }

            if (bounds.size.y > 0.001f && targetHeight > 0.001f)
            {
                float scaleFactor = Mathf.Clamp(targetHeight / bounds.size.y, 0.2f, 100f);
                preview.transform.localScale *= scaleFactor;
                TryCalculateRendererBounds(preview, out bounds);
            }

            Vector3 target = appearancePreviewRoot.position;
            Vector3 offset = new Vector3(
                target.x - bounds.center.x,
                target.y - bounds.min.y,
                target.z - bounds.center.z);
            preview.transform.position += offset;
        }

        private static bool TryCalculateRendererBounds(GameObject preview, out Bounds bounds)
        {
            bounds = default;
            if (preview == null)
            {
                return false;
            }

            Renderer[] renderers = preview.GetComponentsInChildren<Renderer>(true);
            bool hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return hasBounds;
        }
        private void UpdateAppearancePreviewMotion()
        {
            if (!appearanceSectionOpen || appearancePreviewRoot == null)
            {
                return;
            }

            appearancePreviewRoot.Rotate(Vector3.up, appearancePreviewSpinSpeed * Time.unscaledDeltaTime, Space.World);
        }

        private void ClearAppearancePreview()
        {
            if (currentAppearancePreview != null)
            {
                Destroy(currentAppearancePreview);
            }

            currentAppearancePreview = null;
            hasPreviewCharacter = false;
            appearancePreviewWardrobe = null;

            if (appearancePreviewRoot != null)
            {
                CharacterWardrobeController wardrobe = appearancePreviewRoot.GetComponent<CharacterWardrobeController>();
                if (wardrobe != null)
                {
                    Destroy(wardrobe);
                }
            }
        }

        private void EnsureGameModeUi()
        {
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }

            if (gameModePanel == null)
            {
                gameModePanel = CreateGameModePanel(canvas.transform);
            }

            gameModePanel.SetActive(false);
            ConfigureGameModeButtons();
        }

        private GameObject CreateGameModePanel(Transform parent)
        {
            GameObject panel = new GameObject("Game Mode Panel");
            panel.transform.SetParent(parent, false);

            Image background = panel.AddComponent<Image>();
            background.color = new Color(0.015f, 0.02f, 0.05f, 0.82f);
            background.raycastTarget = false;

            RectTransform rect = background.rectTransform;
            rect.anchorMin = new Vector2(0.31f, 0.20f);
            rect.anchorMax = new Vector2(0.69f, 0.80f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            gameModeTitleLabel = CreateMenuText(panel.transform, "MODO DE JUEGO", 24, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.82f), new Vector2(420f, 42f));
            gameModeTitleLabel.color = new Color(0f, 0.95f, 1f, 1f);

            gameModeDescriptionLabel = CreateMenuText(panel.transform, "Entrenamiento", 15, TextAnchor.UpperCenter, new Vector2(0.5f, 0.66f), new Vector2(420f, 76f));
            gameModeDescriptionLabel.color = new Color(1f, 1f, 1f, 0.9f);
            gameModeDescriptionLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            gameModeDescriptionLabel.verticalOverflow = VerticalWrapMode.Truncate;

            trainingModeButton = CreateGameModeButton(panel.transform, "ENTRENAMIENTO", new Vector2(0.5f, 0.48f), new Vector2(330f, 52f));
            miniRoyaleWithBotsButton = CreateGameModeButton(panel.transform, "MINI ROYALE CON BOTS", new Vector2(0.5f, 0.33f), new Vector2(330f, 52f));
            gameModeBackButton = CreateGameModeButton(panel.transform, "VOLVER", new Vector2(0.5f, 0.15f), new Vector2(190f, 42f));

            return panel;
        }

        private void ConfigureGameModeButtons()
        {
            ConfigureButton(trainingModeButton, StartTrainingMode);
            ConfigureButton(miniRoyaleWithBotsButton, StartMiniRoyaleWithBotsMode);
            ConfigureButton(gameModeBackButton, CloseGameModeSection);
        }

        private void CloseGameModeSection()
        {
            SetGameModeSectionOpen(false);
        }

        private void EnsureAppearanceUi()
        {
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }

            appearanceButton ??= FindButton("APARIENCIAS Button");
            if (appearanceButton == null)
            {
                appearanceButton = CreateMenuButton(canvas.transform, "APARIENCIAS", new Vector2(0.5f, 0.25f), new Vector2(250f, 48f));
            }

            appearanceButton.onClick.RemoveListener(ToggleAppearanceSection);
            appearanceButton.onClick.AddListener(ToggleAppearanceSection);

            if (appearancePanel == null)
            {
                appearancePanel = CreateAppearancePanel(canvas.transform);
            }

            appearancePanel.SetActive(false);
            EnsureAppearancePreviewRoot();
            ConfigureAppearanceControlButtons();
        }

        private GameObject CreateAppearancePanel(Transform parent)
        {
            GameObject panel = new GameObject("Apariencias Panel");
            panel.transform.SetParent(parent, false);

            Image background = panel.AddComponent<Image>();
            background.color = new Color(0.015f, 0.02f, 0.05f, 0.78f);
            background.raycastTarget = false;

            RectTransform rect = background.rectTransform;
            rect.anchorMin = new Vector2(0.56f, 0.10f);
            rect.anchorMax = new Vector2(0.97f, 0.86f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            appearanceTitleLabel = CreateMenuText(panel.transform, "APARIENCIAS", 22, TextAnchor.MiddleLeft, new Vector2(0.50f, 0.90f), new Vector2(380f, 38f));
            appearanceTitleLabel.color = new Color(0f, 0.95f, 1f, 1f);

            appearanceOutfitLabel = CreateMenuText(panel.transform, "Atuendo equipado", 13, TextAnchor.UpperLeft, new Vector2(0.50f, 0.72f), new Vector2(390f, 128f));
            appearanceOutfitLabel.color = new Color(1f, 1f, 1f, 0.9f);
            appearanceOutfitLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            appearanceOutfitLabel.verticalOverflow = VerticalWrapMode.Truncate;

            appearanceSlotLabel = CreateMenuText(panel.transform, "Slot", 15, TextAnchor.MiddleCenter, new Vector2(0.50f, 0.46f), new Vector2(260f, 42f));
            appearanceSlotLabel.color = new Color(0f, 0.95f, 1f, 0.95f);

            appearancePreviousSlotButton = CreateAppearanceControlButton(panel.transform, "<", new Vector2(0.16f, 0.46f), new Vector2(46f, 34f));
            appearanceNextSlotButton = CreateAppearanceControlButton(panel.transform, ">", new Vector2(0.84f, 0.46f), new Vector2(46f, 34f));

            appearancePieceLabel = CreateMenuText(panel.transform, "Pieza", 13, TextAnchor.MiddleCenter, new Vector2(0.50f, 0.31f), new Vector2(290f, 58f));
            appearancePieceLabel.color = new Color(1f, 1f, 1f, 0.95f);
            appearancePieceLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            appearancePieceLabel.verticalOverflow = VerticalWrapMode.Truncate;

            appearancePreviousPieceButton = CreateAppearanceControlButton(panel.transform, "<", new Vector2(0.16f, 0.31f), new Vector2(46f, 34f));
            appearanceNextPieceButton = CreateAppearanceControlButton(panel.transform, ">", new Vector2(0.84f, 0.31f), new Vector2(46f, 34f));
            appearanceTogglePieceButton = CreateAppearanceControlButton(panel.transform, "EQUIPAR", new Vector2(0.50f, 0.17f), new Vector2(210f, 38f));

            appearanceHintLabel = CreateMenuText(panel.transform, "Cambia slot, elige pieza y confirma.", 11, TextAnchor.UpperLeft, new Vector2(0.50f, 0.055f), new Vector2(380f, 38f));
            appearanceHintLabel.color = new Color(1f, 0f, 0.82f, 0.9f);
            return panel;
        }

        private void ConfigureAppearanceControlButtons()
        {
            ConfigureButton(appearancePreviousSlotButton, SelectPreviousAppearanceSlot);
            ConfigureButton(appearanceNextSlotButton, SelectNextAppearanceSlot);
            ConfigureButton(appearancePreviousPieceButton, SelectPreviousAppearancePiece);
            ConfigureButton(appearanceNextPieceButton, SelectNextAppearancePiece);
            ConfigureButton(appearanceTogglePieceButton, ToggleSelectedAppearancePiece);
        }

        private static void ConfigureButton(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null || action == null)
            {
                return;
            }

            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        private void EnsureAppearancePreviewRoot()
        {
            if (appearancePreviewRoot != null)
            {
                return;
            }

            GameObject root = new GameObject("Appearance Preview Root");
            root.transform.position = appearancePreviewPosition;
            root.transform.rotation = Quaternion.Euler(appearancePreviewRotation);
            root.transform.localScale = Vector3.one * appearancePreviewScale;
            appearancePreviewRoot = root.transform;
            EnsureAppearancePreviewLighting();
            SetAppearancePreviewLighting(appearanceSectionOpen);
        }

        private void EnsureAppearancePreviewLighting()
        {
            if (appearancePreviewLightRig != null || appearancePreviewRoot == null)
            {
                return;
            }

            appearancePreviewLightRig = new GameObject("Appearance Preview Light Rig");
            appearancePreviewLightRig.transform.position = appearancePreviewRoot.position;
            appearancePreviewLightRig.transform.rotation = Quaternion.identity;

            Light key = CreatePreviewLight(
                appearancePreviewLightRig.transform,
                "Appearance Preview Key Light",
                new Vector3(-1.25f, 2.8f, -2.25f),
                new Color(0.92f, 1f, 1f, 1f),
                4.2f,
                8.5f);
            key.type = LightType.Point;

            Light rim = CreatePreviewLight(
                appearancePreviewLightRig.transform,
                "Appearance Preview Rim Light",
                new Vector3(1.65f, 1.65f, 1.85f),
                new Color(1f, 0.12f, 0.88f, 1f),
                2.4f,
                6f);
            rim.type = LightType.Point;
        }

        private static Light CreatePreviewLight(Transform parent, string name, Vector3 localPosition, Color color, float intensity, float range)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = localPosition;
            lightObject.transform.localRotation = Quaternion.identity;

            Light light = lightObject.AddComponent<Light>();
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.renderMode = LightRenderMode.ForcePixel;
            return light;
        }

        private void SetAppearancePreviewLighting(bool visible)
        {
            if (appearancePreviewLightRig == null)
            {
                if (visible)
                {
                    EnsureAppearancePreviewRoot();
                    EnsureAppearancePreviewLighting();
                }

                return;
            }

            appearancePreviewLightRig.transform.position = appearancePreviewRoot != null ? appearancePreviewRoot.position : appearancePreviewPosition;
            appearancePreviewLightRig.SetActive(visible);
        }

        private static Button CreateAppearanceControlButton(Transform parent, string label, Vector2 anchorPosition, Vector2 dimensions)
        {
            Button button = CreateMenuButton(parent, label, anchorPosition, dimensions);
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = new Color(0.02f, 0.025f, 0.055f, 0.94f);
            }

            Text text = button.GetComponentInChildren<Text>(true);
            if (text != null)
            {
                text.fontSize = dimensions.x > 80f ? 16 : 20;
                text.color = new Color(0f, 0.95f, 1f, 1f);
            }

            return button;
        }

        private static Button CreateGameModeButton(Transform parent, string label, Vector2 anchorPosition, Vector2 dimensions)
        {
            Button button = CreateMenuButton(parent, label, anchorPosition, dimensions);
            Text text = button.GetComponentInChildren<Text>(true);
            if (text != null)
            {
                text.fontSize = dimensions.x > 220f ? 17 : 16;
            }

            return button;
        }

        private static Button CreateMenuButton(Transform parent, string label, Vector2 anchorPosition, Vector2 dimensions)
        {
            GameObject buttonObject = new GameObject(label + " Button");
            buttonObject.transform.SetParent(parent, false);

            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.03f, 0.04f, 0.09f, 0.92f);

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;

            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = Vector2.zero;

            Text text = CreateMenuText(buttonObject.transform, label, 22, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), dimensions);
            text.raycastTarget = false;
            return button;
        }

        private static Text CreateMenuText(Transform parent, string text, int size, TextAnchor anchor, Vector2 anchorPosition, Vector2 dimensions)
        {
            GameObject textObject = new GameObject(text + " Text");
            textObject.transform.SetParent(parent, false);

            Text label = textObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = text;
            label.fontSize = size;
            label.alignment = anchor;
            label.color = Color.white;

            RectTransform rect = label.rectTransform;
            rect.anchorMin = anchorPosition;
            rect.anchorMax = anchorPosition;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = Vector2.zero;
            return label;
        }

        private static void SetButtonText(Button button, string label)
        {
            if (button == null)
            {
                return;
            }

            Text text = button.GetComponentInChildren<Text>(true);
            if (text != null)
            {
                text.text = label;
            }
        }

        private static int GetButtonIndex(Button[] buttons, Button button)
        {
            if (buttons == null || button == null)
            {
                return 0;
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == button)
                {
                    return i;
                }
            }

            return 0;
        }
    }
}
