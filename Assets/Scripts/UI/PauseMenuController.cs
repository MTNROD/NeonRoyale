using NeonRoyale.Core;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRoyale.UI
{
    public sealed class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private GameObject optionsRoot;
        [SerializeField] private GameObject crosshair;
        [SerializeField] private string menuSceneName = "MainMenu";

        private bool isPaused;

        private void Awake()
        {
            Time.timeScale = 1f;
            SetVisible(pauseRoot, false);
            SetVisible(optionsRoot, false);
        }

        private void Update()
        {
            if (GameInput.PauseDown)
            {
                TogglePause();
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
            Time.timeScale = 0f;
            SetVisible(pauseRoot, true);
            SetVisible(optionsRoot, false);
            SetVisible(crosshair, false);
            GameplayCursorLock.UnlockCursor();
        }

        public void Resume()
        {
            isPaused = false;
            Time.timeScale = 1f;
            SetVisible(pauseRoot, false);
            SetVisible(optionsRoot, false);
            SetVisible(crosshair, true);
            GameplayCursorLock.LockCursor();
        }

        public void ShowOptions()
        {
            SetVisible(pauseRoot, false);
            SetVisible(optionsRoot, true);
        }

        public void ShowPauseHome()
        {
            SetVisible(optionsRoot, false);
            SetVisible(pauseRoot, true);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            GameplayCursorLock.UnlockCursor();
            SceneManager.LoadScene(menuSceneName);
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
