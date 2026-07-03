using UnityEngine;

namespace NeonRoyale.Combat
{
    public static class DefaultItemDefinitions
    {
        private static readonly ItemDefinition[,] UtilityItems = new ItemDefinition[3, 4];

        public static ItemDefinition GetUtility(UtilityPickupType type, LootRarity rarity)
        {
            int typeIndex = GetTypeIndex(type);
            if (typeIndex < 0)
            {
                return null;
            }

            int rarityIndex = (int)rarity;
            if (UtilityItems[typeIndex, rarityIndex] == null)
            {
                UtilityItems[typeIndex, rarityIndex] = CreateUtility(type, rarity);
            }

            return UtilityItems[typeIndex, rarityIndex];
        }

        private static ItemDefinition CreateUtility(UtilityPickupType type, LootRarity rarity)
        {
            ItemDefinition item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.name = GetName(type) + " " + LootRarityStyle.GetDisplayName(rarity);
            float rarityMultiplier = LootRarityStyle.GetValueMultiplier(rarity);
            float healAmount = type == UtilityPickupType.Medkit ? GetMedkitHealAmount(rarity) : 38f * rarityMultiplier;
            float invulnerabilityDuration = type == UtilityPickupType.Medkit ? GetMedkitInvulnerabilityDuration(rarity) : 0f;
            item.ConfigureRuntime(
                "utility." + type.ToString().ToLowerInvariant() + "." + rarity.ToString().ToLowerInvariant(),
                GetName(type),
                GetDescription(type, rarity, rarityMultiplier),
                type,
                rarity,
                GetIcon(type),
                GetPrimaryColor(type),
                LootRarityStyle.GetColor(rarity),
                healAmount,
                9f * rarityMultiplier,
                Mathf.Clamp(0.55f / rarityMultiplier, 0.25f, 1f),
                8f * rarityMultiplier,
                1.35f + (rarityMultiplier - 1f) * 0.35f,
                invulnerabilityDuration);
            return item;
        }

        private static string GetName(UtilityPickupType type)
        {
            switch (type)
            {
                case UtilityPickupType.Medkit:
                    return "Botiquin neon";
                case UtilityPickupType.Shield:
                    return "Escudo temporal";
                case UtilityPickupType.SpeedBoost:
                    return "Booster de velocidad";
                default:
                    return "Objeto";
            }
        }

        private static string GetDescription(UtilityPickupType type, LootRarity rarity, float multiplier)
        {
            switch (type)
            {
                case UtilityPickupType.Medkit:
                    string description = "Cura " + Mathf.RoundToInt(GetMedkitHealAmount(rarity)) + " puntos de vida.";
                    if (GetMedkitInvulnerabilityDuration(rarity) > 0f)
                    {
                        description += " Te vuelve invulnerable durante 2.5 segundos.";
                    }

                    return description;
                case UtilityPickupType.Shield:
                    return "Reduce dano recibido durante " + Mathf.RoundToInt(9f * multiplier) + " segundos.";
                case UtilityPickupType.SpeedBoost:
                    return "Aumenta velocidad durante " + Mathf.RoundToInt(8f * multiplier) + " segundos.";
                default:
                    return "Objeto de utilidad.";
            }
        }

        private static float GetMedkitHealAmount(LootRarity rarity)
        {
            switch (rarity)
            {
                case LootRarity.Rare:
                    return 50f;
                case LootRarity.Epic:
                    return 75f;
                case LootRarity.Legendary:
                    return 100f;
                default:
                    return 25f;
            }
        }

        private static float GetMedkitInvulnerabilityDuration(LootRarity rarity)
        {
            return rarity == LootRarity.Legendary ? 2.5f : 0f;
        }

        private static string GetIcon(UtilityPickupType type)
        {
            switch (type)
            {
                case UtilityPickupType.Medkit:
                    return "MED";
                case UtilityPickupType.Shield:
                    return "SHD";
                case UtilityPickupType.SpeedBoost:
                    return "SPD";
                default:
                    return "ITM";
            }
        }

        private static Color GetPrimaryColor(UtilityPickupType type)
        {
            switch (type)
            {
                case UtilityPickupType.Medkit:
                    return new Color(0f, 1f, 0.28f);
                case UtilityPickupType.Shield:
                    return new Color(0f, 0.45f, 1f);
                case UtilityPickupType.SpeedBoost:
                    return new Color(1f, 0.92f, 0.05f);
                default:
                    return Color.cyan;
            }
        }

        private static int GetTypeIndex(UtilityPickupType type)
        {
            switch (type)
            {
                case UtilityPickupType.Medkit:
                    return 0;
                case UtilityPickupType.Shield:
                    return 1;
                case UtilityPickupType.SpeedBoost:
                    return 2;
                default:
                    return -1;
            }
        }
    }
}
