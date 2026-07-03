using UnityEngine;

namespace NeonRoyale.Combat
{
    public static class ItemVisualResourceLookup
    {
        public static Sprite LoadIcon(UtilityPickupType type)
        {
            return Resources.Load<Sprite>("Items/Icons/NR_Icon_" + GetAssetSlug(type));
        }

        public static GameObject LoadWorldVisual(UtilityPickupType type)
        {
            string slug = GetAssetSlug(type);
            GameObject importedModel = Resources.Load<GameObject>("Items/WorldModels/NR_Item_" + slug);
            if (importedModel != null)
            {
                return importedModel;
            }

            return Resources.Load<GameObject>("Items/World/NR_Item_" + slug);
        }

        public static string GetAssetSlug(UtilityPickupType type)
        {
            switch (type)
            {
                case UtilityPickupType.Medkit:
                    return "Medkit";
                case UtilityPickupType.Shield:
                    return "Shield";
                case UtilityPickupType.SpeedBoost:
                    return "SpeedBoost";
                default:
                    return "Item";
            }
        }
    }
}
