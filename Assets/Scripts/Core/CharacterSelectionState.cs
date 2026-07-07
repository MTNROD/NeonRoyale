using UnityEngine;

namespace NeonRoyale.Core
{
    public enum MatchMode
    {
        Training = 0,
        MiniRoyaleWithBots = 1
    }

    public static class CharacterSelectionState
    {
        private const string SelectedCharacterKey = "NeonRoyale.SelectedCharacter";
        private const string SelectedMatchModeKey = "NeonRoyale.SelectedMatchMode";
        private const string WardrobePieceKeyPrefix = "NeonRoyale.WardrobePiece.";
        private const string EmptyWardrobePieceValue = "__none__";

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

        public static MatchMode SelectedMatchMode
        {
            get
            {
                int storedValue = PlayerPrefs.GetInt(SelectedMatchModeKey, (int)MatchMode.MiniRoyaleWithBots);
                return storedValue == (int)MatchMode.Training ? MatchMode.Training : MatchMode.MiniRoyaleWithBots;
            }
            set
            {
                PlayerPrefs.SetInt(SelectedMatchModeKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static bool IsTrainingMode => SelectedMatchMode == MatchMode.Training;

        public static bool ShouldSpawnBots => SelectedMatchMode == MatchMode.MiniRoyaleWithBots;

        public static int ResolveBotCount(int defaultBotCount)
        {
            return ShouldSpawnBots ? Mathf.Max(0, defaultBotCount) : 0;
        }

        public static int ResolveMaxPlayers(int configuredMaxPlayers)
        {
            return IsTrainingMode ? 1 : Mathf.Max(1, configuredMaxPlayers);
        }

        public static string GetMatchModeLabel(MatchMode mode)
        {
            return mode == MatchMode.Training ? "Entrenamiento" : "Mini Royale con Bots";
        }

        public static void SetWardrobePiece(CharacterId character, WardrobeSlot slot, string pieceId)
        {
            PlayerPrefs.SetString(GetWardrobePieceKey(character, slot), string.IsNullOrWhiteSpace(pieceId) ? EmptyWardrobePieceValue : pieceId);
            PlayerPrefs.Save();
        }

        public static bool TryGetWardrobePiece(CharacterId character, WardrobeSlot slot, out string pieceId)
        {
            string key = GetWardrobePieceKey(character, slot);
            if (!PlayerPrefs.HasKey(key))
            {
                pieceId = null;
                return false;
            }

            pieceId = PlayerPrefs.GetString(key, EmptyWardrobePieceValue);
            return true;
        }

        public static bool IsWardrobeSlotCleared(string pieceId)
        {
            return string.IsNullOrWhiteSpace(pieceId) || pieceId == EmptyWardrobePieceValue;
        }

        public static void ClearWardrobeSelection(CharacterId character, WardrobeSlot slot)
        {
            PlayerPrefs.DeleteKey(GetWardrobePieceKey(character, slot));
            PlayerPrefs.Save();
        }

        private static string GetWardrobePieceKey(CharacterId character, WardrobeSlot slot)
        {
            return WardrobePieceKeyPrefix + character + "." + slot;
        }
    }
}

