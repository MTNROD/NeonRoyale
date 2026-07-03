using UnityEngine;

namespace NeonRoyale.Core
{
    public static class CharacterSelectionState
    {
        private const string SelectedCharacterKey = "NeonRoyale.SelectedCharacter";

        public static CharacterId SelectedCharacter
        {
            get
            {
                int storedValue = PlayerPrefs.GetInt(SelectedCharacterKey, 0);
                return (CharacterId)Mathf.Clamp(storedValue, 0, 5);
            }
            set
            {
                PlayerPrefs.SetInt(SelectedCharacterKey, (int)value);
                PlayerPrefs.Save();
            }
        }
    }
}

