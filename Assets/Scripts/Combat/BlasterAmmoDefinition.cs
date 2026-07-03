using UnityEngine;

namespace NeonRoyale.Combat
{
    public static class BlasterAmmoDefinition
    {
        public const int GroundStackAmount = 20;
        public const int MaxReserveAmmo = 60;
        public const string IconResourcePath = "Items/Icons/Ammo/NR_Icon_Blaster_Ammo";

        public static readonly Color PrimaryColor = new Color(1f, 0.16f, 1f);
        public static readonly Color AccentColor = new Color(0.48f, 0.13f, 1f);

        public static string DisplayName => "Municion Neon";
        public static string ShortDescription => "Energia para la Neon Blaster.";
        public static Sprite IconSprite => Resources.Load<Sprite>(IconResourcePath);
    }
}
