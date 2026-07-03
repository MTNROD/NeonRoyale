using UnityEngine;

namespace NeonRoyale.Combat
{
    [CreateAssetMenu(fileName = "ItemDefinition", menuName = "Neon Royale/Item Definition")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private string itemId = "item.utility.medkit.common";
        [SerializeField] private string displayName = "Botiquin neon";
        [SerializeField] private string shortDescription = "Cura vida al usarse.";
        [SerializeField] private UtilityPickupType utilityType = UtilityPickupType.Medkit;
        [SerializeField] private LootRarity rarity = LootRarity.Common;
        [SerializeField] private string iconCode = "MED";
        [SerializeField] private Sprite iconSprite;
        [SerializeField] private GameObject worldVisualPrefab;
        [SerializeField] private Color primaryColor = Color.cyan;
        [SerializeField] private Color accentColor = Color.white;
        [SerializeField] private float healAmount = 38f;
        [SerializeField] private float shieldDuration = 9f;
        [SerializeField] private float shieldDamageMultiplier = 0.55f;
        [SerializeField] private float speedDuration = 8f;
        [SerializeField] private float speedMultiplier = 1.35f;
        [SerializeField] private float invulnerabilityDuration;

        public string ItemId => itemId;
        public string DisplayName => displayName;
        public string ShortDescription => shortDescription;
        public UtilityPickupType UtilityType => utilityType;
        public LootRarity Rarity => rarity;
        public string IconCode => iconCode;
        public Sprite IconSprite => iconSprite;
        public GameObject WorldVisualPrefab => worldVisualPrefab;
        public Color PrimaryColor => primaryColor;
        public Color AccentColor => accentColor;
        public float HealAmount => healAmount;
        public float ShieldDuration => shieldDuration;
        public float ShieldDamageMultiplier => shieldDamageMultiplier;
        public float SpeedDuration => speedDuration;
        public float SpeedMultiplier => speedMultiplier;
        public float InvulnerabilityDuration => invulnerabilityDuration;

        public void ConfigureRuntime(
            string id,
            string name,
            string description,
            UtilityPickupType type,
            LootRarity itemRarity,
            string icon,
            Color primary,
            Color accent,
            float heal,
            float shieldTime,
            float shieldMultiplierValue,
            float speedTime,
            float speedMultiplierValue,
            float invulnerabilityTime = 0f)
        {
            itemId = id;
            displayName = name;
            shortDescription = description;
            utilityType = type;
            rarity = itemRarity;
            iconCode = icon;
            primaryColor = primary;
            accentColor = accent;
            healAmount = heal;
            shieldDuration = shieldTime;
            shieldDamageMultiplier = shieldMultiplierValue;
            speedDuration = speedTime;
            speedMultiplier = speedMultiplierValue;
            invulnerabilityDuration = Mathf.Max(0f, invulnerabilityTime);
        }

        public void SetVisualAssets(Sprite sprite, GameObject worldPrefab)
        {
            iconSprite = sprite;
            worldVisualPrefab = worldPrefab;
        }
    }
}
