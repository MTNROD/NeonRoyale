using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonRoyale.UI
{
    public sealed class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private GameObject optionsRoot;
        [SerializeField] private GameObject crosshair;
        [SerializeField] private GameObject pauseHudButton;
        [SerializeField] private string menuSceneName = "MainMenu";
        [Header("Menu Focus")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button optionsBackButton;

        private readonly VirtualMenuCursor virtualCursor = new VirtualMenuCursor();
        private bool isPaused;
        private int pauseSelectionIndex;
        private int optionsSelectionIndex;
        private int cursorSelectionIndex;
        private bool storedSendNavigationEvents;
        private bool hasStoredSendNavigationEvents;

        private void Awake()
        {
            Time.timeScale = 1f;
            ResolveButtons();
            ResolvePauseHudButton();
            ConfigureNavigation();
            virtualCursor.Ensure(transform, "Pause Menu Virtual Cursor");
            SetVisible(pauseHudButton, false);
            SetVisible(pauseRoot, false);
            SetVisible(optionsRoot, false);
        }

        private void Update()
        {
            if (isPaused && GameInput.MenuCancelDown)
            {
                HandleBack();
                return;
            }

            if (!isPaused && GameplayCursorLock.IsGameplayInputBlocked)
            {
                return;
            }

            if (GameInput.PauseDown)
            {
                TogglePause();
                return;
            }

            if (isPaused)
            {
                UpdateVirtualCursor();
                HandleMenuInput();
            }
        }

        public void TogglePause()
        {
            if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        public void Pause()
        {
            isPaused = true;
            Time.timeScale = 1f;
            SetVisible(pauseRoot, true);
            SetVisible(optionsRoot, false);
            SetVisible(crosshair, false);
            GameplayCursorLock.UnlockCursor();
            SetEventNavigation(false);
            pauseSelectionIndex = 0;
            SelectPauseButton();
            cursorSelectionIndex = pauseSelectionIndex;
            virtualCursor.ResetToSelection(GetPauseButtons(), cursorSelectionIndex);
            virtualCursor.SetVisible(true);
        }

        public void Resume()
        {
            isPaused = false;
            Time.timeScale = 1f;
            SetVisible(pauseRoot, false);
            SetVisible(optionsRoot, false);
            SetVisible(crosshair, true);
            ClearSelection();
            SetEventNavigation(true);
            virtualCursor.SetVisible(false);
            GameInput.ConsumeGameplayInput();
            GameplayCursorLock.LockCursor();
        }

        public void ShowOptions()
        {
            SetVisible(pauseRoot, false);
            SetVisible(optionsRoot, true);
            SetEventNavigation(false);
            optionsSelectionIndex = 0;
            SelectOptionsButton();
            cursorSelectionIndex = optionsSelectionIndex;
            virtualCursor.ResetToSelection(GetOptionsButtons(), cursorSelectionIndex);
        }

        public void ShowPauseHome()
        {
            SetVisible(optionsRoot, false);
            SetVisible(pauseRoot, true);
            SetEventNavigation(false);
            SelectPauseButton();
            cursorSelectionIndex = pauseSelectionIndex;
            virtualCursor.ResetToSelection(GetPauseButtons(), cursorSelectionIndex);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            SetEventNavigation(true);
            virtualCursor.SetVisible(false);
            GameplayCursorLock.UnlockCursor();
            SceneManager.LoadScene(menuSceneName);
        }

        private void UpdateVirtualCursor()
        {
            if (optionsRoot != null && optionsRoot.activeInHierarchy)
            {
                Button[] optionButtons = GetOptionsButtons();
                cursorSelectionIndex = optionsSelectionIndex;
                if (virtualCursor.Update(optionButtons, ref cursorSelectionIndex))
                {
                    optionsSelectionIndex = cursorSelectionIndex;
                    SelectOptionsButton();
                }

                return;
            }

            Button[] pauseButtons = GetPauseButtons();
            cursorSelectionIndex = pauseSelectionIndex;
            if (virtualCursor.Update(pauseButtons, ref cursorSelectionIndex))
            {
                pauseSelectionIndex = cursorSelectionIndex;
                SelectPauseButton();
            }
        }

        private void HandleMenuInput()
        {
            if (optionsRoot != null && optionsRoot.activeInHierarchy)
            {
                HandleOptionsInput();
                return;
            }

            HandlePauseInput();
        }

        private void HandleBack()
        {
            if (optionsRoot != null && optionsRoot.activeInHierarchy)
            {
                ShowPauseHome();
                return;
            }

            Resume();
        }

        private void HandlePauseInput()
        {
            if (GameInput.MenuUpDown)
            {
                pauseSelectionIndex = WrapSelection(pauseSelectionIndex - 1, GetPauseButtons());
                SelectPauseButton();
            }

            if (GameInput.MenuDownDown)
            {
                pauseSelectionIndex = WrapSelection(pauseSelectionIndex + 1, GetPauseButtons());
                SelectPauseButton();
            }

            if (GameInput.MenuSubmitDown)
            {
                InvokeSelected(GetPauseButtons(), pauseSelectionIndex);
            }
        }

        private void HandleOptionsInput()
        {
            if (GameInput.MenuUpDown || GameInput.MenuDownDown)
            {
                optionsSelectionIndex = WrapSelection(optionsSelectionIndex + 1, GetOptionsButtons());
                SelectOptionsButton();
            }

            if (GameInput.MenuSubmitDown)
            {
                InvokeSelected(GetOptionsButtons(), optionsSelectionIndex);
            }
        }

        private void SelectPauseButton()
        {
            Button[] buttons = GetPauseButtons();
            pauseSelectionIndex = WrapSelection(pauseSelectionIndex, buttons);
            SelectButton(buttons, pauseSelectionIndex);
            RefreshVisuals();
        }

        private void SelectOptionsButton()
        {
            Button[] buttons = GetOptionsButtons();
            optionsSelectionIndex = WrapSelection(optionsSelectionIndex, buttons);
            SelectButton(buttons, optionsSelectionIndex);
            RefreshVisuals();
        }

        private void ResolveButtons()
        {
            resumeButton ??= FindButtonInRoot(pauseRoot, "CONTINUAR Button");
            optionsButton ??= FindButtonInRoot(pauseRoot, "OPCIONES Button");
            mainMenuButton ??= FindButtonInRoot(pauseRoot, "MENU PRINCIPAL Button");
            optionsBackButton ??= FindButtonInRoot(optionsRoot, "VOLVER Button");
        }

        private void ResolvePauseHudButton()
        {
            if (pauseHudButton != null)
            {
                return;
            }

            Button[] buttons = FindObjectsByType<Button>();
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].gameObject.name == "PAUSA Button")
                {
                    pauseHudButton = buttons[i].gameObject;
                    return;
                }
            }
        }

        private void ConfigureNavigation()
        {
            MenuButtonVisuals.DisableNavigation(resumeButton);
            MenuButtonVisuals.DisableNavigation(optionsButton);
            MenuButtonVisuals.DisableNavigation(mainMenuButton);
            MenuButtonVisuals.DisableNavigation(optionsBackButton);
            RefreshVisuals();
        }

        private Button[] GetPauseButtons()
        {
            ResolveButtons();
            return new[] { resumeButton, optionsButton, mainMenuButton };
        }

        private Button[] GetOptionsButtons()
        {
            ResolveButtons();
            return new[] { optionsBackButton };
        }

        private void RefreshVisuals()
        {
            Button[] pauseButtons = GetPauseButtons();
            for (int i = 0; i < pauseButtons.Length; i++)
            {
                MenuButtonVisuals.Apply(pauseButtons[i], pauseRoot != null && pauseRoot.activeInHierarchy && i == pauseSelectionIndex);
            }

            Button[] optionsButtons = GetOptionsButtons();
            for (int i = 0; i < optionsButtons.Length; i++)
            {
                MenuButtonVisuals.Apply(optionsButtons[i], optionsRoot != null && optionsRoot.activeInHierarchy && i == optionsSelectionIndex);
            }
        }

        private static int WrapSelection(int index, Button[] buttons)
        {
            int count = CountSelectable(buttons);
            if (count == 0)
            {
                return 0;
            }

            int wrapped = index;
            while (wrapped < 0)
            {
                wrapped += buttons.Length;
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                int candidate = (wrapped + i) % buttons.Length;
                if (MenuButtonVisuals.CanSelect(buttons[candidate]))
                {
                    return candidate;
                }
            }

            return 0;
        }

        private static int CountSelectable(Button[] buttons)
        {
            int count = 0;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (MenuButtonVisuals.CanSelect(buttons[i]))
                {
                    count++;
                }
            }

            return count;
        }

        private static void SelectButton(Button[] buttons, int index)
        {
            if (index < 0 || index >= buttons.Length || !MenuButtonVisuals.CanSelect(buttons[index]))
            {
                return;
            }

            Button button = buttons[index];
            button.Select();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(button.gameObject);
            }
        }

        private static void InvokeSelected(Button[] buttons, int index)
        {
            if (index < 0 || index >= buttons.Length || !MenuButtonVisuals.CanSelect(buttons[index]))
            {
                return;
            }

            buttons[index].onClick.Invoke();
        }

        private static Button FindButtonInRoot(GameObject root, string buttonName)
        {
            if (root == null)
            {
                return null;
            }

            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].gameObject.name == buttonName)
                {
                    return buttons[i];
                }
            }

            return null;
        }

        private static void ClearSelection()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void SetEventNavigation(bool enabled)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return;
            }

            if (!enabled && !hasStoredSendNavigationEvents)
            {
                storedSendNavigationEvents = eventSystem.sendNavigationEvents;
                hasStoredSendNavigationEvents = true;
            }

            eventSystem.sendNavigationEvents = enabled ? storedSendNavigationEvents : false;
            if (enabled)
            {
                hasStoredSendNavigationEvents = false;
            }
        }

        private static void SetVisible(GameObject target, bool visible)
        {
            if (target != null)
            {
                target.SetActive(visible);
            }
        }
    }
}
