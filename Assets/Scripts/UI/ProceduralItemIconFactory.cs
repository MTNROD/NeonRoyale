using System.Collections.Generic;
using NeonRoyale.Combat;
using UnityEngine;

namespace NeonRoyale.UI
{
    public static class ProceduralItemIconFactory
    {
        private const int Size = 64;
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite GetIcon(ItemDefinition item)
        {
            if (item == null)
            {
                return null;
            }

            if (item.IconSprite != null)
            {
                return item.IconSprite;
            }

            string key = item.ItemId + "|" + item.PrimaryColor + "|" + item.AccentColor;
            if (Cache.TryGetValue(key, out Sprite cached))
            {
                return cached;
            }

            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.name = item.ItemId + "_Icon";
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color baseColor = WithAlpha(item.PrimaryColor, 0.94f);
            Color accent = WithAlpha(item.AccentColor, 1f);

            Fill(texture, clear);
            DrawDisc(texture, 32, 32, 29, WithAlpha(accent, 0.18f));
            DrawRoundedPanel(texture, 8, 8, 48, 48, WithAlpha(new Color(0.01f, 0.02f, 0.06f), 0.94f));

            switch (item.UtilityType)
            {
                case UtilityPickupType.Medkit:
                    DrawRect(texture, 15, 22, 34, 21, baseColor);
                    DrawRect(texture, 28, 16, 8, 34, accent);
                    DrawRect(texture, 20, 29, 24, 8, accent);
                    break;
                case UtilityPickupType.Shield:
                    DrawRect(texture, 22, 13, 20, 8, accent);
                    DrawRect(texture, 17, 21, 30, 18, baseColor);
                    DrawRect(texture, 22, 39, 20, 8, baseColor);
                    DrawRect(texture, 29, 47, 6, 5, baseColor);
                    DrawRect(texture, 30, 24, 4, 20, WithAlpha(new Color(0.01f, 0.02f, 0.06f), 0.9f));
                    break;
                case UtilityPickupType.SpeedBoost:
                    DrawBolt(texture, baseColor, accent);
                    break;
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = item.ItemId + "_IconSprite";
            Cache[key] = sprite;
            return sprite;
        }

        private static void Fill(Texture2D texture, Color color)
        {
            Color[] pixels = new Color[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            texture.SetPixels(pixels);
        }

        private static void DrawRoundedPanel(Texture2D texture, int x, int y, int width, int height, Color color)
        {
            DrawRect(texture, x + 5, y, width - 10, height, color);
            DrawRect(texture, x, y + 5, width, height - 10, color);
            DrawDisc(texture, x + 6, y + 6, 6, color);
            DrawDisc(texture, x + width - 7, y + 6, 6, color);
            DrawDisc(texture, x + 6, y + height - 7, 6, color);
            DrawDisc(texture, x + width - 7, y + height - 7, 6, color);
        }

        private static void DrawRect(Texture2D texture, int x, int y, int width, int height, Color color)
        {
            for (int px = x; px < x + width; px++)
            {
                for (int py = y; py < y + height; py++)
                {
                    SetPixel(texture, px, py, color);
                }
            }
        }

        private static void DrawDisc(Texture2D texture, int centerX, int centerY, int radius, Color color)
        {
            int radiusSq = radius * radius;
            for (int x = centerX - radius; x <= centerX + radius; x++)
            {
                for (int y = centerY - radius; y <= centerY + radius; y++)
                {
                    int dx = x - centerX;
                    int dy = y - centerY;
                    if (dx * dx + dy * dy <= radiusSq)
                    {
                        SetPixel(texture, x, y, color);
                    }
                }
            }
        }

        private static void DrawBolt(Texture2D texture, Color baseColor, Color accent)
        {
            for (int y = 12; y < 52; y++)
            {
                int x = y < 32 ? 39 - y / 2 : 19 + (52 - y) / 2;
                DrawRect(texture, x, y, 12, 3, baseColor);
            }

            DrawRect(texture, 17, 45, 22, 5, accent);
            DrawRect(texture, 30, 13, 19, 5, accent);
        }

        private static void SetPixel(Texture2D texture, int x, int y, Color color)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size)
            {
                return;
            }

            texture.SetPixel(x, y, color);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
