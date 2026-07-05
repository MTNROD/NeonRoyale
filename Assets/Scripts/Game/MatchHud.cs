using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using NeonRoyale.Combat;
using NeonRoyale.Core;
using NeonRoyale.Player;
using NeonRoyale.UI;

namespace NeonRoyale.Game
{
    public sealed class MatchHud : MonoBehaviour
    {
        [SerializeField] private BattleRoyaleGameMode gameMode;
        [SerializeField] private Text aliveLabel;
        [SerializeField] private Text healthLabel;
        [SerializeField] private Image healthBack;
        [SerializeField] private Image healthFill;
        [SerializeField] private RectTransform healthFillRect;
        [SerializeField] private float healthBarWidth = 220f;
        [SerializeField] private Text winnerLabel;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitleLabel;
        [SerializeField] private Text resultBodyLabel;
        [SerializeField] private Button spectateButton;
        [SerializeField] private Button returnMenuButton;
        [SerializeField] private SpectatorCameraController spectatorCamera;
        [SerializeField] private string menuSceneName = "MainMenu";

        private SimpleHealth localPlayerHealth;
        private bool playerEliminationShown;
        private bool finalResultShown;
        private int resultSelectionIndex;
        private int cursorSelectionIndex;
        private readonly VirtualMenuCursor virtualCursor = new VirtualMenuCursor();
        private bool storedSendNavigationEvents;
        private bool hasStoredSendNavigationEvents;
        private int lastAliveCount = int.MinValue;
        private int lastMaxPlayers = int.MinValue;
        private int lastHealthCurrent = int.MinValue;
        private int lastHealthMax = int.MinValue;
        private float lastHealthNormalized = -1f;
        private bool lastHealthWasSpectatingOther;
        private SimpleHealth lastDisplayedHealth;
        private string lastWinnerText;

        private void Awake()
        {
            ConfigureStatusLayout();
        }

        private void Update()
        {
            if (gameMode == null)
            {
                return;
            }

            UpdateAliveLabel();
            UpdateLocalHealth();
            UpdateWinnerLabel();
            UpdateResultPanel();
            HandleResultInput();
        }

        private void ConfigureStatusLayout()
        {
            ConfigureTextRect(aliveLabel, new Vector2(0f, 1f), new Vector2(24f, -18f), new Vector2(230f, 30f), TextAnchor.MiddleLeft, 18, new Color(1f, 1f, 1f, 0.86f));
            ConfigureTextRect(healthLabel, new Vector2(0f, 0f), new Vector2(24f, 70f), new Vector2(260f, 40f), TextAnchor.UpperLeft, 17, new Color(1f, 1f, 1f, 0.9f));
            ConfigureTextRect(winnerLabel, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(440f, 38f), TextAnchor.MiddleCenter, 24, new Color(1f, 0.86f, 0.16f, 0.94f));

            EnsureTextOutline(aliveLabel, new Color(0f, 0f, 0f, 0.62f), new Vector2(1f, -1f));
            EnsureTextOutline(healthLabel, new Color(0f, 0f, 0f, 0.66f), new Vector2(1f, -1f));
            EnsureTextOutline(winnerLabel, new Color(0f, 0f, 0f, 0.7f), new Vector2(1.2f, -1.2f));

            if (healthBack == null)
            {
                healthBack = FindImageInSameCanvas("Health Back");
            }

            ConfigureImageRect(healthBack, new Vector2(0f, 0f), new Vector2(24f, 48f), new Vector2(healthBarWidth, 12f), new Vector2(0f, 0f));
            ConfigureImageRect(healthFill, new Vector2(0f, 0f), new Vector2(24f, 48f), new Vector2(healthBarWidth, 12f), new Vector2(0f, 0f));

            if (healthBack != null)
            {
                healthBack.color = new Color(0.018f, 0.023f, 0.042f, 0.78f);
            }

            if (healthFill != null)
            {
                healthFill.color = new Color(0.04f, 0.95f, 0.86f, 0.96f);
                healthFillRect = healthFill.rectTransform;
            }

            lastHealthNormalized = -1f;
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuSceneName);
        }

        public void RestartMatch()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void SpectateEliminator()
        {
            if (spectatorCamera != null && localPlayerHealth != null)
            {
                spectatorCamera.BeginSpectating(localPlayerHealth.LastDamageDealer, gameMode);
            }

            HideResultPanel();
        }

        public void HideResultPanel()
        {
            if (resultPanel != null)
            {
                resultPanel.SetActive(false);
            }

            virtualCursor.SetVisible(false);
            ClearSelection();
            SetEventNavigation(true);
            RefreshResultVisuals();
        }

        private void UpdateAliveLabel()
        {
            if (aliveLabel == null)
            {
                return;
            }

            int aliveCount = gameMode.AliveCount;
            int maxPlayers = gameMode.MaxPlayers;
            if (aliveCount == lastAliveCount && maxPlayers == lastMaxPlayers)
            {
                return;
            }

            lastAliveCount = aliveCount;
            lastMaxPlayers = maxPlayers;
            aliveLabel.text = "Vivos: " + aliveCount + " / " + maxPlayers;
        }

        private void UpdateLocalHealth()
        {
            if (localPlayerHealth == null)
            {
                LocalPlayerMarker marker = FindAnyObjectByType<LocalPlayerMarker>();
                if (marker != null)
                {
                    localPlayerHealth = marker.GetComponent<SimpleHealth>();
                }
            }

            SimpleHealth displayedHealth = GetDisplayedHealth();
            if (displayedHealth == null)
            {
                return;
            }

            int current = Mathf.CeilToInt(displayedHealth.CurrentHealth);
            int max = Mathf.CeilToInt(displayedHealth.MaxHealth);
            bool spectatingOther = spectatorCamera != null && spectatorCamera.IsSpectating && displayedHealth != localPlayerHealth;
            if (healthLabel != null)
            {
                bool textChanged = displayedHealth != lastDisplayedHealth ||
                    current != lastHealthCurrent ||
                    max != lastHealthMax ||
                    spectatingOther != lastHealthWasSpectatingOther;
                if (textChanged)
                {
                    string prefix = spectatingOther
                        ? "Espectando: " + displayedHealth.name + "\nVida: "
                        : "Vida: ";
                    healthLabel.text = prefix + current + " / " + max;
                }
            }

            if (healthFillRect == null && healthFill != null)
            {
                healthFillRect = healthFill.rectTransform;
            }

            if (healthFillRect != null)
            {
                float normalized = Mathf.Clamp01(displayedHealth.NormalizedHealth);
                if (displayedHealth != lastDisplayedHealth || Mathf.Abs(normalized - lastHealthNormalized) > 0.001f)
                {
                    healthFillRect.sizeDelta = new Vector2(healthBarWidth * normalized, healthFillRect.sizeDelta.y);
                    lastHealthNormalized = normalized;
                }
            }

            lastDisplayedHealth = displayedHealth;
            lastHealthCurrent = current;
            lastHealthMax = max;
            lastHealthWasSpectatingOther = spectatingOther;
        }

        private SimpleHealth GetDisplayedHealth()
        {
            if (spectatorCamera == null)
            {
                spectatorCamera = FindAnyObjectByType<SpectatorCameraController>();
            }

            if (spectatorCamera != null && spectatorCamera.IsSpectating && spectatorCamera.CurrentTarget != null)
            {
                return spectatorCamera.CurrentTarget;
            }

            return localPlayerHealth;
        }

        private void UpdateWinnerLabel()
        {
            if (winnerLabel == null)
            {
                return;
            }

            string text;
            if (gameMode.HasWinner)
            {
                text = "Ganador: " + gameMode.WinnerName;
            }
            else if (spectatorCamera != null && spectatorCamera.IsSpectating)
            {
                text = string.Empty;
            }
            else if (localPlayerHealth != null && !localPlayerHealth.IsAlive)
            {
                text = "ELIMINADO";
            }
            else
            {
                text = string.Empty;
            }

            if (text == lastWinnerText)
            {
                return;
            }

            lastWinnerText = text;
            winnerLabel.text = text;
        }

        private void UpdateResultPanel()
        {
            if (gameMode.HasWinner && !finalResultShown)
            {
                bool playerWon = gameMode.WinnerName.StartsWith("Player_");
                ShowResult(
                    playerWon ? "VICTORIA" : "DERROTA",
                    "Ganador: " + gameMode.WinnerName,
                    false,
                    true);
                finalResultShown = true;
                return;
            }

            if (!playerEliminationShown && localPlayerHealth != null && !localPlayerHealth.IsAlive && !gameMode.HasWinner)
            {
                ShowResult(
                    "ELIMINADO",
                    "La partida continua. Puedes espectar al eliminador o volver al menu.",
                    true,
                    false);
                playerEliminationShown = true;
            }
        }

        private void ShowResult(string title, string body, bool showSpectate, bool freezeMatch)
        {
            if (resultPanel != null)
            {
                resultPanel.SetActive(true);
            }

            ResolveResultButtons();

            if (spectateButton != null)
            {
                spectateButton.gameObject.SetActive(showSpectate);
            }

            if (resultTitleLabel != null)
            {
                resultTitleLabel.text = title;
            }

            if (resultBodyLabel != null)
            {
                resultBodyLabel.text = body;
            }

            if (freezeMatch)
            {
                Time.timeScale = 0f;
            }

            GameplayCursorLock.UnlockCursor();
            SetEventNavigation(false);
            resultSelectionIndex = showSpectate ? 0 : 1;
            SelectResultButton();
            virtualCursor.Ensure(resultPanel != null ? resultPanel.transform : transform, "Result Menu Virtual Cursor");
            cursorSelectionIndex = resultSelectionIndex;
            virtualCursor.ResetToSelection(GetResultButtons(), cursorSelectionIndex);
            virtualCursor.SetVisible(true);
        }

        private void HandleResultInput()
        {
            if (resultPanel == null || !resultPanel.activeInHierarchy)
            {
                return;
            }

            UpdateVirtualCursor();

            if (GameInput.MenuUpDown)
            {
                resultSelectionIndex = WrapSelection(resultSelectionIndex - 1, GetResultButtons());
                SelectResultButton();
            }

            if (GameInput.MenuDownDown)
            {
                resultSelectionIndex = WrapSelection(resultSelectionIndex + 1, GetResultButtons());
                SelectResultButton();
            }

            if (GameInput.MenuSubmitDown)
            {
                InvokeSelected(GetResultButtons(), resultSelectionIndex);
            }
        }

        private void UpdateVirtualCursor()
        {
            Button[] buttons = GetResultButtons();
            cursorSelectionIndex = resultSelectionIndex;
            if (virtualCursor.Update(buttons, ref cursorSelectionIndex))
            {
                resultSelectionIndex = cursorSelectionIndex;
                SelectResultButton();
            }
        }

        private void SelectResultButton()
        {
            Button[] buttons = GetResultButtons();
            resultSelectionIndex = WrapSelection(resultSelectionIndex, buttons);
            if (resultSelectionIndex >= 0 && resultSelectionIndex < buttons.Length && MenuButtonVisuals.CanSelect(buttons[resultSelectionIndex]))
            {
                Button button = buttons[resultSelectionIndex];
                button.Select();
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(button.gameObject);
                }
            }

            RefreshResultVisuals();
        }

        private Button[] GetResultButtons()
        {
            ResolveResultButtons();
            return new[] { spectateButton, returnMenuButton };
        }

        private void ResolveResultButtons()
        {
            if (returnMenuButton == null)
            {
                returnMenuButton = FindButtonInRoot(resultPanel, "MENU PRINCIPAL Button");
            }

            MenuButtonVisuals.DisableNavigation(spectateButton);
            MenuButtonVisuals.DisableNavigation(returnMenuButton);
        }

        private void RefreshResultVisuals()
        {
            Button[] buttons = GetResultButtons();
            for (int i = 0; i < buttons.Length; i++)
            {
                bool selected = resultPanel != null && resultPanel.activeInHierarchy && i == resultSelectionIndex;
                MenuButtonVisuals.Apply(buttons[i], selected);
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

        private static void ConfigureTextRect(Text text, Vector2 anchor, Vector2 anchoredPosition, Vector2 size, TextAnchor alignment, int fontSize, Color color)
        {
            if (text == null)
            {
                return;
            }

            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        private static void ConfigureImageRect(Image image, Vector2 anchor, Vector2 anchoredPosition, Vector2 size, Vector2 pivot)
        {
            if (image == null)
            {
                return;
            }

            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        private Image FindImageInSameCanvas(string objectName)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null && healthFill != null)
            {
                canvas = healthFill.GetComponentInParent<Canvas>();
            }

            if (canvas == null)
            {
                return null;
            }

            Image[] images = canvas.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] != null && images[i].gameObject.name == objectName)
                {
                    return images[i];
                }
            }

            return null;
        }

        private static void EnsureTextOutline(Text text, Color color, Vector2 distance)
        {
            if (text == null)
            {
                return;
            }

            Outline outline = text.GetComponent<Outline>();
            if (outline == null)
            {
                outline = text.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = color;
            outline.effectDistance = distance;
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
    }
}
