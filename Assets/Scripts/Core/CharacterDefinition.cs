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
        public string bodyTypeLabel;
        public float visualHeightMeters = 1.75f;
        public float loreWeightKg = 100f;
        public float approximateWidthMeters = 0.75f;
        public float gameplayMass = 100f;
        public float colliderHeight = 1.75f;
        public float colliderRadius = 0.38f;
        public float colliderCenterY = 0.875f;

        public Vector3 ColliderCenter => new Vector3(0f, colliderCenterY, 0f);
    }
}
