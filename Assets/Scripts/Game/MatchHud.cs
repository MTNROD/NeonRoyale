using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using NeonRoyale.Combat;
using NeonRoyale.Player;

namespace NeonRoyale.Game
{
    public sealed class MatchHud : MonoBehaviour
    {
        [SerializeField] private BattleRoyaleGameMode gameMode;
        [SerializeField] private Text aliveLabel;
        [SerializeField] private Text healthLabel;
        [SerializeField] private Image healthFill;
        [SerializeField] private RectTransform healthFillRect;
        [SerializeField] private float healthBarWidth = 260f;
        [SerializeField] private Text winnerLabel;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitleLabel;
        [SerializeField] private Text resultBodyLabel;
        [SerializeField] private Button spectateButton;
        [SerializeField] private SpectatorCameraController spectatorCamera;
        [SerializeField] private string menuSceneName = "MainMenu";

        private SimpleHealth localPlayerHealth;
        private bool playerEliminationShown;
        private bool finalResultShown;

        private void Update()
        {
            if (gameMode == null)
            {
                return;
            }

            if (aliveLabel != null)
            {
                aliveLabel.text = "Vivos: " + gameMode.AliveCount + " / " + gameMode.MaxPlayers;
            }

            UpdateLocalHealth();

            if (winnerLabel != null)
            {
                if (gameMode.HasWinner)
                {
                    winnerLabel.text = "Ganador: " + gameMode.WinnerName;
                }
                else if (spectatorCamera != null && spectatorCamera.IsSpectating)
                {
                    winnerLabel.text = string.Empty;
                }
                else if (localPlayerHealth != null && !localPlayerHealth.IsAlive)
                {
                    winnerLabel.text = "ELIMINADO";
                }
                else
                {
                    winnerLabel.text = string.Empty;
                }
            }

            UpdateResultPanel();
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
        }

        private void UpdateLocalHealth()
        {
            if (localPlayerHealth == null)
            {
                LocalPlayerMarker marker = FindObjectOfType<LocalPlayerMarker>();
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

            if (healthLabel != null)
            {
                int current = Mathf.CeilToInt(displayedHealth.CurrentHealth);
                int max = Mathf.CeilToInt(displayedHealth.MaxHealth);
                string prefix = spectatorCamera != null && spectatorCamera.IsSpectating && displayedHealth != localPlayerHealth
                    ? "Espectando: " + displayedHealth.name + "\nVida: "
                    : "Vida: ";
                healthLabel.text = prefix + current + " / " + max;
            }

            if (healthFillRect == null && healthFill != null)
            {
                healthFillRect = healthFill.rectTransform;
            }

            if (healthFillRect != null)
            {
                float normalized = Mathf.Clamp01(displayedHealth.NormalizedHealth);
                healthFillRect.sizeDelta = new Vector2(healthBarWidth * normalized, healthFillRect.sizeDelta.y);
            }
        }

        private SimpleHealth GetDisplayedHealth()
        {
            if (spectatorCamera == null)
            {
                spectatorCamera = FindObjectOfType<SpectatorCameraController>();
            }

            if (spectatorCamera != null && spectatorCamera.IsSpectating && spectatorCamera.CurrentTarget != null)
            {
                return spectatorCamera.CurrentTarget;
            }

            return localPlayerHealth;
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
        }
    }
}
