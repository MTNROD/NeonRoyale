using UnityEngine;

namespace NeonRoyale.Combat
{
    public enum LootRarity
    {
        Common,
        Rare,
        Epic,
        Legendary
    }

    public static class LootRarityStyle
    {
        public static Color GetColor(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Rare:
                    return new Color(0.22f, 1f, 0.08f);
                case LootRarity.Epic:
                    return new Color(0.82f, 0f, 1f);
                case LootRarity.Legendary:
                    return new Color(1f, 0.69f, 0f);
                default:
                    return new Color(0f, 0.9f, 1f);
            }
        }

        public static Color GetEmission(LootRarity rarity)
        {
            Color color = GetColor(rarity);
            float intensity = rarity == LootRarity.Legendary ? 4.2f : rarity == LootRarity.Epic ? 3.6f : rarity == LootRarity.Rare ? 3.1f : 2.3f;
            return color * intensity;
        }

        public static string GetDisplayName(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Rare:
                    return "RARO";
                case LootRarity.Epic:
                    return "EPICO";
                case LootRarity.Legendary:
                    return "LEGENDARIO";
                default:
                    return "COMUN";
            }
        }

        public static float GetValueMultiplier(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Rare:
                    return 1.15f;
                case LootRarity.Epic:
                    return 1.35f;
                case LootRarity.Legendary:
                    return 1.6f;
                default:
                    return 1f;
            }
        }
    }
}
