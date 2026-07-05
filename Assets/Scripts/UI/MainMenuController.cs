using NeonRoyale.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRoyale.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private CharacterRoster roster;
        [SerializeField] private Text characterNameLabel;
        [SerializeField] private Text characterDescriptionLabel;
        [SerializeField] private Image primarySwatch;
        [SerializeField] private Image secondarySwatch;
        [SerializeField] private string gameSceneName = "NeonDistrict";
        [Header("Menu Focus")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button previousCharacterButton;
        [SerializeField] private Button nextCharacterButton;

        private readonly VirtualMenuCursor virtualCursor = new VirtualMenuCursor();
        private int selectedIndex;
        private int selectedActionIndex;
        private int cursorSelectionIndex;

        private void Awake()
        {
            ResolveButtons();
            ConfigureNavigation();
            ConfigureEventSystem();
            virtualCursor.Ensure(transform, "Main Menu Virtual Cursor");
        }

        private void Start()
        {
            selectedIndex = (int)CharacterSelectionState.SelectedCharacter;
            RefreshSelection();
            ConfigureEventSystem();
            SelectCurrentAction();
            cursorSelectionIndex = GetMenuButtonIndex(GetCurrentActionButton());
            virtualCursor.ResetToSelection(GetMenuButtons(), cursorSelectionIndex);
            virtualCursor.SetVisible(true);
        }

        private void Update()
        {
            UpdateVirtualCursor();
            EnsureActionSelection();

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
            CharacterDefinition selected = GetSelectedCharacter();
            if (selected == null || selected.prefab == null)
            {
                Debug.LogWarning("Cannot start match because no playable character is configured.");
                return;
            }

            CharacterSelectionState.SelectedCharacter = selected.id;
            SceneManager.LoadScene(gameSceneName);
        }

        public void Quit()
        {
            Application.Quit();
        }

        private void SelectPreviousAction()
        {
            selectedActionIndex = selectedActionIndex <= 0 ? 1 : 0;
            SelectCurrentAction();
        }

        private void SelectNextAction()
        {
            selectedActionIndex = selectedActionIndex >= 1 ? 0 : 1;
            SelectCurrentAction();
        }

        private void InvokeCurrentAction()
        {
            Button selectedButton = GetSelectedButton();
            if (selectedButton != null && selectedButton.interactable)
            {
                selectedButton.onClick.Invoke();
                return;
            }

            Button actionButton = GetCurrentActionButton();
            if (actionButton != null && actionButton.interactable)
            {
                actionButton.onClick.Invoke();
            }
        }

        private void EnsureActionSelection()
        {
            if (EventSystem.current == null)
            {
                return;
            }

            GameObject selectedObject = EventSystem.current.currentSelectedGameObject;
            if (selectedObject == playButton?.gameObject)
            {
                selectedActionIndex = 0;
                RefreshActionVisuals();
                return;
            }

            if (selectedObject == quitButton?.gameObject)
            {
                selectedActionIndex = 1;
                RefreshActionVisuals();
                return;
            }

            if (selectedObject == previousCharacterButton?.gameObject || selectedObject == nextCharacterButton?.gameObject)
            {
                RefreshActionVisuals();
                return;
            }

            SelectCurrentAction();
        }

        private void SelectCurrentAction()
        {
            if (EventSystem.current == null)
            {
                return;
            }

            Button actionButton = GetCurrentActionButton();
            if (actionButton == null || !actionButton.interactable)
            {
                return;
            }

            actionButton.Select();
            EventSystem.current.SetSelectedGameObject(actionButton.gameObject);
            cursorSelectionIndex = GetMenuButtonIndex(actionButton);
            RefreshActionVisuals();
        }

        private Button GetCurrentActionButton()
        {
            ResolveButtons();
            return selectedActionIndex == 1 ? quitButton : playButton;
        }

        private Button GetSelectedButton()
        {
            if (EventSystem.current == null)
            {
                return null;
            }

            GameObject selectedObject = EventSystem.current.currentSelectedGameObject;
            if (selectedObject == null)
            {
                return null;
            }

            return selectedObject.GetComponent<Button>();
        }

        private Button[] GetMenuButtons()
        {
            ResolveButtons();
            return new[] { playButton, quitButton, previousCharacterButton, nextCharacterButton };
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

        private void UpdateVirtualCursor()
        {
            Button[] buttons = GetMenuButtons();
            if (virtualCursor.Update(buttons, ref cursorSelectionIndex))
            {
                if (buttons[cursorSelectionIndex] == playButton)
                {
                    selectedActionIndex = 0;
                }
                else if (buttons[cursorSelectionIndex] == quitButton)
                {
                    selectedActionIndex = 1;
                }

                RefreshActionVisuals();
            }
        }

        private void ResolveButtons()
        {
            playButton ??= FindButton("JUGAR Button");
            quitButton ??= FindButton("SALIR Button");
            previousCharacterButton ??= FindButton("< Button");
            nextCharacterButton ??= FindButton("> Button");
        }

        private void ConfigureNavigation()
        {
            MenuButtonVisuals.DisableNavigation(playButton);
            MenuButtonVisuals.DisableNavigation(quitButton);
            MenuButtonVisuals.DisableNavigation(previousCharacterButton);
            MenuButtonVisuals.DisableNavigation(nextCharacterButton);
            RefreshActionVisuals();
        }

        private static void ConfigureEventSystem()
        {
            EventSystem eventSystem = EventSystem.current != null ? EventSystem.current : FindAnyObjectByType<EventSystem>();
            if (eventSystem != null)
            {
                eventSystem.sendNavigationEvents = false;
            }
        }

        private static Button FindButton(string objectName)
        {
            Button[] buttons = FindObjectsByType<Button>();
            foreach (Button button in buttons)
            {
                if (button != null && button.gameObject.name == objectName)
                {
                    return button;
                }
            }

            return null;
        }

        private void RefreshActionVisuals()
        {
            GameObject selectedObject = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            MenuButtonVisuals.Apply(playButton, selectedObject == playButton?.gameObject || (selectedObject == null && selectedActionIndex == 0));
            MenuButtonVisuals.Apply(quitButton, selectedObject == quitButton?.gameObject || (selectedObject == null && selectedActionIndex == 1));
            MenuButtonVisuals.Apply(previousCharacterButton, selectedObject == previousCharacterButton?.gameObject);
            MenuButtonVisuals.Apply(nextCharacterButton, selectedObject == nextCharacterButton?.gameObject);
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
    }
}
