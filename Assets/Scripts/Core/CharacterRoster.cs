using System.Collections.Generic;
using UnityEngine;

namespace NeonRoyale.Core
{
    [CreateAssetMenu(menuName = "Neon Royale/Character Roster")]
    public sealed class CharacterRoster : ScriptableObject
    {
        [SerializeField] private CharacterDefinition[] characters;

        public IReadOnlyList<CharacterDefinition> Characters => characters;

        public CharacterDefinition Get(CharacterId id)
        {
            if (characters == null || characters.Length == 0)
            {
                return null;
            }

            foreach (CharacterDefinition character in characters)
            {
                if (character != null && character.id == id && character.prefab != null)
                {
                    return character;
                }
            }

            return GetFirstPlayable();
        }

        public CharacterDefinition GetFirstPlayable()
        {
            if (characters == null)
            {
                return null;
            }

            foreach (CharacterDefinition character in characters)
            {
                if (character != null && character.prefab != null)
                {
                    return character;
                }
            }

            return null;
        }
    }
}

