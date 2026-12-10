using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public sealed class CombatInventory : MonoBehaviour
    {
        [SerializeField] private int maxUtilityStack = 3;
        [SerializeField] private int backpackSlots = 12;

        private SimpleHealth health;
        private CombatantStatusEffects statusEffects;
        private readonly int[,] utilityCounts = new int[3, 4];
        private readonly ItemDefinition[,] utilityDefinitions = new ItemDefinition[3, 4];

        public event Action InventoryChanged;

        public int MedkitCount => GetUtilityCount(UtilityPickupType.Medkit);
        public int ShieldCount => GetUtilityCount(UtilityPickupType.Shield);
        public int SpeedBoostCount => GetUtilityCount(UtilityPickupType.SpeedBoost);
        public int MaxUtilityStack => maxUtilityStack;
        public int BackpackSlots => backpackSlots;
        public int UsedSlots => CountUsedSlots();

        private void Awake()
        {
            CacheReferences();
        }

        public int GetUtilityCount(UtilityPickupType type)
        {
            int total = 0;
            int typeIndex = GetTypeIndex(type);
            if (typeIndex < 0)
            {
                return 0;
            }

            for (int rarity = 0; rarity < 4; rarity++)
            {
                total += utilityCounts[typeIndex, rarity];
            }

            return total;
        }

        public int GetUtilityCount(UtilityPickupType type, LootRarity rarity)
        {
            int typeIndex = GetTypeIndex(type);
            if (typeIndex < 0)
            {
                return 0;
            }

            return utilityCounts[typeIndex, (int)rarity];
        }

        public bool CanAddUtility(UtilityPickupType type)
        {
            return CanAddUtility(type, LootRarity.Common);
        }

        public bool CanAddUtility(UtilityPickupType type, LootRarity rarity)
        {
            int typeIndex = GetTypeIndex(type);
            if (typeIndex < 0)
            {
                return false;
            }

            if (type != UtilityPickupType.Medkit && GetUtilityCount(type) >= maxUtilityStack)
            {
                return false;
            }

            int rarityIndex = (int)rarity;
            if (utilityCounts[typeIndex, rarityIndex] >= GetUtilityStackLimit(type, rarity))
            {
                return false;
            }

            bool existingStack = utilityCounts[typeIndex, rarityIndex] > 0;
            return existingStack || UsedSlots < backpackSlots;
        }

        public bool AddUtility(UtilityPickupType type)
        {
            return AddUtility(type, LootRarity.Common);
        }

        public bool AddUtility(UtilityPickupType type, LootRarity rarity)
        {
            return AddItem(DefaultItemDefinitions.GetUtility(type, rarity));
        }

        public bool AddItem(ItemDefinition item)
        {
            if (item == null)
            {
                return false;
            }

            UtilityPickupType type = item.UtilityType;
            LootRarity rarity = item.Rarity;
            if (!CanAddUtility(type, rarity))
            {
                return false;
            }

            int typeIndex = GetTypeIndex(type);
            if (typeIndex < 0)
            {
                return false;
            }

            utilityDefinitions[typeIndex, (int)rarity] = item;
            utilityCounts[typeIndex, (int)rarity]++;
            InventoryChanged?.Invoke();
            return true;
        }

        public bool UseUtility(UtilityPickupType type)
        {
            CacheReferences();
            return UseResolvedItem(GetBestItem(type));
        }

        public bool UseUtility(UtilityPickupType type, LootRarity rarity)
        {
            CacheReferences();
            return UseResolvedItem(GetItem(type, rarity));
        }

        public bool UseItem(ItemDefinition item)
        {
            CacheReferences();
            return UseResolvedItem(item);
        }

        private bool UseResolvedItem(ItemDefinition item)
        {
            if (item == null)
            {
                return false;
            }

            UtilityPickupType type = item.UtilityType;
            switch (type)
            {
                case UtilityPickupType.Medkit:
                    ItemDefinition medkit = item;
                    if (health == null || medkit == null)
                    {
                        return false;
                    }

                    bool grantsInvulnerability = medkit.Rarity == LootRarity.Legendary && medkit.InvulnerabilityDuration > 0f;
                    if (health.CurrentHealth >= health.MaxHealth && !grantsInvulnerability)
                    {
                        return false;
                    }

                    if (!ConsumeUtility(type, medkit.Rarity))
                    {
                        return false;
                    }

                    bool healed = health.Heal(medkit.HealAmount);
                    if (!healed && !grantsInvulnerability)
                    {
                        AddItem(medkit);
                        return false;
                    }

                    if (grantsInvulnerability)
                    {
                        EnsureStatusEffects();
                        statusEffects.ApplyInvulnerability(medkit.InvulnerabilityDuration, medkit.AccentColor);
                    }

                    InventoryChanged?.Invoke();
                    return true;

                case UtilityPickupType.Shield:
                    ItemDefinition shield = item;
                    if (shield == null || !ConsumeUtility(type, shield.Rarity))
                    {
                        return false;
                    }

                    EnsureStatusEffects();
                    statusEffects.ApplyShield(shield.ShieldDamageMultiplier, shield.ShieldDuration);
                    InventoryChanged?.Invoke();
                    return true;

                case UtilityPickupType.SpeedBoost:
                    ItemDefinition speed = item;
                    if (speed == null || !ConsumeUtility(type, speed.Rarity))
                    {
                        return false;
                    }

                    EnsureStatusEffects();
                    statusEffects.ApplySpeedBoost(speed.SpeedMultiplier, speed.SpeedDuration);
                    InventoryChanged?.Invoke();
                    return true;

                default:
                    return false;
            }
        }

        private void CacheReferences()
        {
            if (health == null)
            {
                health = GetComponent<SimpleHealth>();
            }

            if (statusEffects == null)
            {
                statusEffects = GetComponent<CombatantStatusEffects>();
            }
        }

        private void EnsureStatusEffects()
        {
            if (statusEffects == null)
            {
                statusEffects = gameObject.AddComponent<CombatantStatusEffects>();
            }
        }

        private bool ConsumeUtility(UtilityPickupType type, LootRarity rarity)
        {
            int typeIndex = GetTypeIndex(type);
            if (typeIndex < 0 || utilityCounts[typeIndex, (int)rarity] <= 0)
            {
                return false;
            }

            utilityCounts[typeIndex, (int)rarity]--;
            return true;
        }

        private ItemDefinition GetBestItem(UtilityPickupType type)
        {
            int typeIndex = GetTypeIndex(type);
            if (typeIndex < 0)
            {
                return null;
            }

            for (int rarity = 3; rarity >= 0; rarity--)
            {
                if (utilityCounts[typeIndex, rarity] > 0)
                {
                    ItemDefinition item = utilityDefinitions[typeIndex, rarity];
                    return item != null ? item : DefaultItemDefinitions.GetUtility(type, (LootRarity)rarity);
                }
            }

            return null;
        }

        private ItemDefinition GetItem(UtilityPickupType type, LootRarity rarity)
        {
            int typeIndex = GetTypeIndex(type);
            if (typeIndex < 0)
            {
                return null;
            }

            int rarityIndex = (int)rarity;
            if (utilityCounts[typeIndex, rarityIndex] <= 0)
            {
                return null;
            }

            ItemDefinition item = utilityDefinitions[typeIndex, rarityIndex];
            return item != null ? item : DefaultItemDefinitions.GetUtility(type, rarity);
        }

        public List<InventoryItemStack> GetUtilityStacks()
        {
            List<InventoryItemStack> stacks = new List<InventoryItemStack>();
            for (int type = 0; type < 3; type++)
            {
                for (int rarity = 3; rarity >= 0; rarity--)
                {
                    int count = utilityCounts[type, rarity];
                    if (count <= 0)
                    {
                        continue;
                    }

                    UtilityPickupType utilityType = GetTypeFromIndex(type);
                    ItemDefinition item = utilityDefinitions[type, rarity];
                    if (item == null)
                    {
                        item = DefaultItemDefinitions.GetUtility(utilityType, (LootRarity)rarity);
                    }

                    stacks.Add(new InventoryItemStack(item, count, GetUtilityStackLimit(utilityType, (LootRarity)rarity)));
                }
            }

            return stacks;
        }

        public int GetUtilityStackLimit(UtilityPickupType type, LootRarity rarity)
        {
            if (type != UtilityPickupType.Medkit)
            {
                return Mathf.Max(1, maxUtilityStack);
            }

            switch (rarity)
            {
                case LootRarity.Rare:
                    return 3;
                case LootRarity.Epic:
                    return 2;
                case LootRarity.Legendary:
                    return 1;
                default:
                    return 4;
            }
        }

        private int CountUsedSlots()
        {
            int slots = 0;
            for (int type = 0; type < 3; type++)
            {
                for (int rarity = 0; rarity < 4; rarity++)
                {
                    if (utilityCounts[type, rarity] > 0)
                    {
                        slots++;
                    }
                }
            }

            return slots;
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

        private static UtilityPickupType GetTypeFromIndex(int index)
        {
            switch (index)
            {
                case 0:
                    return UtilityPickupType.Medkit;
                case 1:
                    return UtilityPickupType.Shield;
                case 2:
                    return UtilityPickupType.SpeedBoost;
                default:
                    return UtilityPickupType.Medkit;
            }
        }
    }
}
