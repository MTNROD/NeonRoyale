using UnityEngine;

namespace NeonRoyale.Combat
{
    [DisallowMultipleComponent]
    public sealed class NeonBlasterModelVisual : MonoBehaviour
    {
        public const string ModelResourcePath = "Items/World/Blaster/NR_Item_NeonBlaster_Physical";
        private const string EquippedVisualResourcePath = "Items/World/Blaster/Visuals/NR_Item_NeonBlaster_EquippedVisual";
        private const string RarityVisualResourcePrefix = "Items/World/Blaster/Visuals/NR_Item_NeonBlaster_";

        [SerializeField] private bool pickupVisual;
        [SerializeField] private LootRarity rarity = LootRarity.Common;
        [SerializeField] private Vector3 equippedLocalPosition = Vector3.zero;
        [SerializeField] private Vector3 equippedLocalEuler = new Vector3(-90f, 180f, 0f);
        [SerializeField] private Vector3 equippedLocalScale = Vector3.one * 3.1f;
        [SerializeField] private Vector3 pickupLocalPosition = new Vector3(0f, 0.02f, 0f);
        [SerializeField] private Vector3 pickupLocalEuler = new Vector3(-90f, 215f, 0f);
        [SerializeField] private Vector3 pickupLocalScale = Vector3.one * 3.65f;

        private GameObject modelInstance;
        private Renderer[] modelRenderers;
        private BlasterRarityVisual prefabRarityVisual;
        private LootRarity appliedRarity;
        private bool hasAppliedRarity;
        private bool attemptedLoad;
        private bool usingPrefabVisual;

        public bool HasModel => modelInstance != null;

        private void Awake()
        {
            EnsureModelInstance();
            ApplyRarity(rarity);
        }

        private void OnEnable()
        {
            EnsureModelInstance();
            ApplyRarity(rarity);
        }

        public void Configure(LootRarity lootRarity, bool isPickupVisual)
        {
            bool visualModeChanged = modelInstance != null && usingPrefabVisual && pickupVisual != isPickupVisual;
            pickupVisual = isPickupVisual;
            rarity = lootRarity;
            if (visualModeChanged)
            {
                ResetModelInstance();
            }

            EnsureModelInstance();
            ApplyPose();
            ApplyRarity(rarity);
        }

        public void SetRarity(LootRarity lootRarity)
        {
            rarity = lootRarity;
            EnsureModelInstance();
            ApplyRarity(rarity);
        }

        private void EnsureModelInstance()
        {
            if (modelInstance != null || attemptedLoad)
            {
                return;
            }

            attemptedLoad = true;
            GameObject modelPrefab = Resources.Load<GameObject>(GetVisualResourcePath());
            usingPrefabVisual = modelPrefab != null;
            if (modelPrefab == null)
            {
                modelPrefab = Resources.Load<GameObject>(ModelResourcePath);
            }

            if (modelPrefab == null)
            {
                return;
            }

            modelInstance = Instantiate(modelPrefab, transform);
            modelInstance.name = usingPrefabVisual ? "Neon Blaster Substance Visual" : "Neon Blaster Physical Model";
            RemoveImportedColliders(modelInstance);
            SetLayerRecursively(modelInstance, gameObject.layer);
            modelRenderers = modelInstance.GetComponentsInChildren<Renderer>(true);
            prefabRarityVisual = modelInstance.GetComponentInChildren<BlasterRarityVisual>(true);
            ApplyPose();
            HidePlaceholderRenderers();
        }

        private void ApplyPose()
        {
            if (modelInstance == null)
            {
                return;
            }

            modelInstance.transform.localPosition = pickupVisual ? pickupLocalPosition : equippedLocalPosition;
            if (usingPrefabVisual)
            {
                modelInstance.transform.localPosition = Vector3.zero;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one;
                return;
            }

            modelInstance.transform.localRotation = Quaternion.Euler(pickupVisual ? pickupLocalEuler : equippedLocalEuler);
            modelInstance.transform.localScale = pickupVisual ? pickupLocalScale : equippedLocalScale;
        }

        private void ApplyRarity(LootRarity lootRarity)
        {
            if (modelInstance == null)
            {
                return;
            }

            if (hasAppliedRarity && appliedRarity == lootRarity)
            {
                return;
            }

            if (modelRenderers == null || modelRenderers.Length == 0)
            {
                modelRenderers = modelInstance.GetComponentsInChildren<Renderer>(true);
            }

            Color rarityColor = LootRarityStyle.GetColor(lootRarity);
            Color emissionColor = LootRarityStyle.GetEmission(lootRarity);
            if (prefabRarityVisual != null)
            {
                prefabRarityVisual.SetRarity(lootRarity);
            }

            if (usingPrefabVisual)
            {
                appliedRarity = lootRarity;
                hasAppliedRarity = true;
                return;
            }

            for (int i = 0; i < modelRenderers.Length; i++)
            {
                Renderer renderer = modelRenderers[i];
                if (renderer == null)
                {
                    continue;
                }

                Material[] materials = renderer.materials;
                for (int j = 0; j < materials.Length; j++)
                {
                    Material material = materials[j];
                    if (material == null || !IsNeonMaterial(material))
                    {
                        continue;
                    }

                    ApplyMaterialColor(material, rarityColor, emissionColor);
                }
            }

            appliedRarity = lootRarity;
            hasAppliedRarity = true;
        }

        private void HidePlaceholderRenderers()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || renderer.transform.IsChildOf(modelInstance.transform))
                {
                    continue;
                }

                renderer.enabled = false;
            }
        }

        private void ResetModelInstance()
        {
            if (modelInstance != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(modelInstance);
                }
                else
                {
                    DestroyImmediate(modelInstance);
                }
            }

            modelInstance = null;
            modelRenderers = null;
            prefabRarityVisual = null;
            attemptedLoad = false;
            usingPrefabVisual = false;
            hasAppliedRarity = false;
        }

        private string GetVisualResourcePath()
        {
            if (!pickupVisual)
            {
                return EquippedVisualResourcePath;
            }

            return RarityVisualResourcePrefix + GetRarityName(rarity) + "Visual";
        }

        private static string GetRarityName(LootRarity lootRarity)
        {
            switch (lootRarity)
            {
                case LootRarity.Rare:
                    return "Rare";
                case LootRarity.Epic:
                    return "Epic";
                case LootRarity.Legendary:
                    return "Legendary";
                default:
                    return "Common";
            }
        }

        private static bool IsNeonMaterial(Material material)
        {
            string materialName = material.name.ToLowerInvariant();
            return materialName.Contains("emission")
                || materialName.Contains("energy")
                || materialName.Contains("glass")
                || materialName.Contains("cyan")
                || materialName.Contains("magenta")
                || materialName.Contains("triangle");
        }

        private static void ApplyMaterialColor(Material material, Color color, Color emission)
        {
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
            }
        }

        private static void RemoveImportedColliders(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (Application.isPlaying)
                {
                    Destroy(colliders[i]);
                }
                else
                {
                    DestroyImmediate(colliders[i]);
                }
            }
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                SetLayerRecursively(root.transform.GetChild(i).gameObject, layer);
            }
        }
    }
}
