using NeonRoyale.Core;
using UnityEngine;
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

        private int selectedIndex;

        private void Start()
        {
            selectedIndex = (int)CharacterSelectionState.SelectedCharacter;
            RefreshSelection();
        }

        private void Update()
        {
            if (GameInput.MenuPreviousDown)
            {
                SelectPrevious();
            }

            if (GameInput.MenuNextDown)
            {
                SelectNext();
            }

            if (GameInput.MenuSubmitDown)
            {
                Play();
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
                characterDescriptionLabel.text = selected.shortDescription;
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
    }
}
