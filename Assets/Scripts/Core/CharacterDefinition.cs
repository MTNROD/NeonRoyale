using UnityEngine;

namespace NeonRoyale.Core
{
    public enum CharacterFaunaClass
    {
        Mammal,
        Bird,
        Fish,
        Reptile
    }

    public enum CharacterAbilityRole
    {
        Leader,
        Infiltrator,
        Tank,
        Speedster,
        Attacker,
        Defender
    }

    [CreateAssetMenu(menuName = "Neon Royale/Character Definition")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        public CharacterId id;
        public string displayName;
        [TextArea] public string shortDescription;
        public CharacterFaunaClass faunaClass;
        public CharacterAbilityRole abilityRole;
        [TextArea] public string abilitySummary;
        public GameObject prefab;
        public Color primaryNeonColor = Color.cyan;
        public Color secondaryNeonColor = Color.magenta;
        public float maxHealth = 100f;
        public float moveSpeed = 6f;
        public float sprintSpeed = 9f;
    }
}
