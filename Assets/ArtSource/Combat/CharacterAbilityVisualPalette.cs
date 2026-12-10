using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Combat
{
    public static class CharacterAbilityVisualPalette
    {
        public static Color GetRoleColor(CharacterAbilityRole role)
        {
            switch (role)
            {
                case CharacterAbilityRole.Infiltrator:
                    return new Color(0.2f, 1f, 0.35f);
                case CharacterAbilityRole.Tank:
                    return new Color(1f, 0.85f, 0.1f);
                case CharacterAbilityRole.Speedster:
                    return new Color(0f, 0.9f, 1f);
                case CharacterAbilityRole.Attacker:
                    return new Color(1f, 0.05f, 0.78f);
                case CharacterAbilityRole.Defender:
                    return new Color(0.3f, 1f, 0.2f);
                default:
                    return new Color(0f, 0.9f, 1f);
            }
        }

        public static Material CreateLineMaterial(Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            Material material = new Material(shader != null ? shader : Shader.Find("Unlit/Color"));
            material.color = color;
            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", color * 3f);
                material.EnableKeyword("_EMISSION");
            }

            return material;
        }

        public static Material CreateTransparentMaterial(Color color, float emission)
        {
            Material material = new Material(Shader.Find("Standard"));
            color.a = Mathf.Clamp01(color.a);
            material.color = color;
            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", color * emission);
                material.EnableKeyword("_EMISSION");
            }

            ConfigureTransparentMaterial(material);
            return material;
        }

        public static Material CreateAdditiveMaterial(Color color, float emission)
        {
            Material material = CreateTransparentMaterial(color, emission);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            material.renderQueue = 3000;
            return material;
        }

        public static void ConfigureTransparentMaterial(Material material)
        {
            if (material == null)
            {
                return;
            }

            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
        }

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }
    }
}
