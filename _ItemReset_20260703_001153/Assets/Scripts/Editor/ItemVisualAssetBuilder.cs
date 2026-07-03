using System.IO;
using NeonRoyale.Combat;
using UnityEditor;
using UnityEngine;

namespace NeonRoyale.EditorTools
{
    public static class ItemVisualAssetBuilder
    {
        private const string IconFolder = "Assets/Resources/Items/Icons";
        private const string WorldFolder = "Assets/Resources/Items/World";
        private const string WorldModelFolder = "Assets/Resources/Items/WorldModels";
        private const string MaterialFolder = "Assets/Resources/Items/Materials";
        private const int IconSize = 256;

        [MenuItem("Neon Royale/Build Item Visual Assets")]
        public static void BuildItemVisualAssets()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/Items");
            EnsureFolder(IconFolder);
            EnsureFolder(WorldFolder);
            EnsureFolder(WorldModelFolder);
            EnsureFolder(MaterialFolder);

            Material casing = CreateMaterial("NR_Item_Casing", new Color(0.01f, 0.018f, 0.045f), new Color(0.02f, 0.04f, 0.08f));
            Material medkit = CreateMaterial("NR_Item_Medkit_Green", new Color(0f, 1f, 0.28f), new Color(0f, 3.2f, 0.9f));

            CreateIcon(UtilityPickupType.Medkit, new Color(0f, 1f, 0.28f), new Color(0f, 0.9f, 1f));

            CreateWorldPrefab(UtilityPickupType.Medkit, casing, medkit, medkit);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            LinkItemDefinitions();
            Debug.Log("Neon Royale medkit visual asset refreshed in Assets/Resources/Items.");
        }

        private static void CreateIcon(UtilityPickupType type, Color primary, Color accent)
        {
            string path = IconFolder + "/NR_Icon_" + GetAssetSlug(type) + ".png";
            if (File.Exists(path))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                ConfigureSpriteImporter(path);
                return;
            }

            Texture2D texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            Fill(texture, new Color(0f, 0f, 0f, 0f));
            DrawDisc(texture, 128, 128, 116, WithAlpha(accent, 0.18f));
            DrawRoundedPanel(texture, 28, 28, 200, 200, WithAlpha(new Color(0.01f, 0.02f, 0.06f), 0.96f));
            DrawDisc(texture, 128, 128, 88, WithAlpha(primary, 0.18f));

            switch (type)
            {
                case UtilityPickupType.Medkit:
                    DrawRect(texture, 66, 90, 124, 78, WithAlpha(primary, 0.96f));
                    DrawRect(texture, 111, 64, 34, 130, WithAlpha(accent, 1f));
                    DrawRect(texture, 78, 112, 100, 34, WithAlpha(accent, 1f));
                    DrawRect(texture, 48, 110, 22, 48, WithAlpha(primary, 1f));
                    DrawRect(texture, 186, 110, 22, 48, WithAlpha(primary, 1f));
                    break;
                case UtilityPickupType.Shield:
                    DrawRect(texture, 84, 58, 88, 26, WithAlpha(accent, 1f));
                    DrawRect(texture, 66, 84, 124, 76, WithAlpha(primary, 0.96f));
                    DrawRect(texture, 86, 160, 84, 28, WithAlpha(primary, 0.96f));
                    DrawRect(texture, 118, 188, 20, 22, WithAlpha(primary, 0.96f));
                    DrawRect(texture, 121, 94, 14, 82, WithAlpha(new Color(0.01f, 0.02f, 0.06f), 0.88f));
                    break;
                case UtilityPickupType.SpeedBoost:
                    DrawBolt(texture, WithAlpha(primary, 1f), WithAlpha(accent, 1f));
                    break;
            }

            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            ConfigureSpriteImporter(path);
        }

        private static void ConfigureSpriteImporter(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        private static void CreateWorldPrefab(UtilityPickupType type, Material casing, Material primary, Material secondary)
        {
            string importedModelPath = WorldModelFolder + "/NR_Item_" + GetAssetSlug(type) + ".fbx";
            if (File.Exists(importedModelPath))
            {
                AssetDatabase.ImportAsset(importedModelPath, ImportAssetOptions.ForceUpdate);
                return;
            }

            GameObject root = new GameObject("NR_Item_" + GetAssetSlug(type));

            switch (type)
            {
                case UtilityPickupType.Medkit:
                    CreateBox(root.transform, "Dark Case", Vector3.zero, new Vector3(0.82f, 0.28f, 0.72f), casing);
                    CreateBox(root.transform, "Neon Face", new Vector3(0f, 0.16f, 0f), new Vector3(0.66f, 0.05f, 0.56f), primary);
                    CreateBox(root.transform, "Cross Horizontal", new Vector3(0f, 0.22f, 0f), new Vector3(0.5f, 0.07f, 0.12f), secondary);
                    CreateBox(root.transform, "Cross Vertical", new Vector3(0f, 0.22f, 0f), new Vector3(0.12f, 0.07f, 0.46f), secondary);
                    CreateBox(root.transform, "Left Grip", new Vector3(-0.5f, 0f, 0f), new Vector3(0.08f, 0.18f, 0.5f), primary);
                    CreateBox(root.transform, "Right Grip", new Vector3(0.5f, 0f, 0f), new Vector3(0.08f, 0.18f, 0.5f), primary);
                    break;
                case UtilityPickupType.Shield:
                    CreateCylinder(root.transform, "Dark Projector", new Vector3(0f, -0.04f, 0f), new Vector3(0.42f, 0.12f, 0.42f), casing);
                    CreateCylinder(root.transform, "Neon Halo", Vector3.zero, new Vector3(0.74f, 0.035f, 0.74f), primary);
                    CreateBox(root.transform, "Shield Plate Core", new Vector3(0f, 0.26f, 0f), new Vector3(0.44f, 0.54f, 0.08f), primary);
                    CreateBox(root.transform, "Shield Plate Cut", new Vector3(0f, 0.1f, 0.02f), new Vector3(0.28f, 0.12f, 0.1f), casing);
                    CreateBox(root.transform, "Center Stripe", new Vector3(0f, 0.28f, 0.08f), new Vector3(0.08f, 0.38f, 0.04f), casing);
                    break;
                case UtilityPickupType.SpeedBoost:
                    CreateBox(root.transform, "Dark Backplate", new Vector3(0f, 0.08f, 0f), new Vector3(0.58f, 0.08f, 0.94f), casing, Quaternion.Euler(0f, 18f, 0f));
                    CreateBox(root.transform, "Bolt Upper", new Vector3(-0.14f, 0.18f, -0.18f), new Vector3(0.2f, 0.14f, 0.55f), primary, Quaternion.Euler(0f, -28f, 0f));
                    CreateBox(root.transform, "Bolt Lower", new Vector3(0.16f, 0.18f, 0.16f), new Vector3(0.2f, 0.14f, 0.55f), primary, Quaternion.Euler(0f, 28f, 0f));
                    CreateBox(root.transform, "Bolt Core", new Vector3(0f, 0.18f, 0f), new Vector3(0.18f, 0.14f, 0.34f), primary, Quaternion.Euler(0f, 18f, 0f));
                    CreateBox(root.transform, "Front Arrow Left", new Vector3(-0.18f, 0.16f, 0.48f), new Vector3(0.14f, 0.14f, 0.34f), secondary, Quaternion.Euler(0f, 42f, 0f));
                    CreateBox(root.transform, "Front Arrow Right", new Vector3(0.28f, 0.16f, 0.48f), new Vector3(0.14f, 0.14f, 0.34f), secondary, Quaternion.Euler(0f, -42f, 0f));
                    break;
            }

            CreateCylinder(root.transform, "Floating Rarity Base", new Vector3(0f, -0.42f, 0f), new Vector3(0.84f, 0.035f, 0.84f), secondary);
            string path = WorldFolder + "/NR_Item_" + GetAssetSlug(type) + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void LinkItemDefinitions()
        {
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/Data/Items" });
            for (int i = 0; i < itemGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(itemGuids[i]);
                ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (item == null)
                {
                    continue;
                }

                if (item.UtilityType != UtilityPickupType.Medkit)
                {
                    item.SetVisualAssets(null, null);
                    EditorUtility.SetDirty(item);
                    continue;
                }

                string slug = GetAssetSlug(item.UtilityType);
                Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/NR_Icon_" + slug + ".png");
                GameObject world = AssetDatabase.LoadAssetAtPath<GameObject>(WorldModelFolder + "/NR_Item_" + slug + ".fbx");
                if (world == null)
                {
                    world = AssetDatabase.LoadAssetAtPath<GameObject>(WorldFolder + "/NR_Item_" + slug + ".prefab");
                }
                item.SetVisualAssets(icon, world);
                EditorUtility.SetDirty(item);
            }

            AssetDatabase.SaveAssets();
        }

        private static Material CreateMaterial(string name, Color baseColor, Color emission)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.name = name;
            material.color = baseColor;
            material.SetColor("_EmissionColor", emission);
            material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material, Quaternion? localRotation = null)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.localPosition = localPosition;
            box.transform.localRotation = localRotation ?? Quaternion.identity;
            box.transform.localScale = localScale;
            RemoveCollider(box);
            ApplyMaterial(box, material);
            return box;
        }

        private static GameObject CreateCylinder(Transform parent, string name, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.SetParent(parent);
            cylinder.transform.localPosition = localPosition;
            cylinder.transform.localRotation = Quaternion.identity;
            cylinder.transform.localScale = localScale;
            RemoveCollider(cylinder);
            ApplyMaterial(cylinder, material);
            return cylinder;
        }

        private static void ApplyMaterial(GameObject target, Material material)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static void RemoveCollider(GameObject target)
        {
            Collider collider = target.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
        }

        private static void Fill(Texture2D texture, Color color)
        {
            Color[] pixels = new Color[IconSize * IconSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = color;
            }

            texture.SetPixels(pixels);
        }

        private static void DrawRoundedPanel(Texture2D texture, int x, int y, int width, int height, Color color)
        {
            DrawRect(texture, x + 22, y, width - 44, height, color);
            DrawRect(texture, x, y + 22, width, height - 44, color);
            DrawDisc(texture, x + 24, y + 24, 24, color);
            DrawDisc(texture, x + width - 25, y + 24, 24, color);
            DrawDisc(texture, x + 24, y + height - 25, 24, color);
            DrawDisc(texture, x + width - 25, y + height - 25, 24, color);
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

        private static void DrawBolt(Texture2D texture, Color primary, Color accent)
        {
            for (int y = 48; y < 208; y++)
            {
                int x = y < 128 ? 154 - y / 2 : 66 + (208 - y) / 2;
                DrawRect(texture, x, y, 46, 10, primary);
            }

            DrawRect(texture, 62, 180, 90, 18, accent);
            DrawRect(texture, 118, 58, 78, 18, accent);
        }

        private static void SetPixel(Texture2D texture, int x, int y, Color color)
        {
            if (x < 0 || y < 0 || x >= IconSize || y >= IconSize)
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

        private static string GetAssetSlug(UtilityPickupType type)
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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string child = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}
