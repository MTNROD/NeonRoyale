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
            foreach (CharacterDefinition character in characters)
            {
                if (character != null && character.id == id)
                {
                    return character;
                }
            }

            return characters != null && characters.Length > 0 ? characters[0] : null;
        }
    }
}

