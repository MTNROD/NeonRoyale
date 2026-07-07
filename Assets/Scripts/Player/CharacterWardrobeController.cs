using System.Collections.Generic;
using NeonRoyale.Core;
using UnityEngine;

namespace NeonRoyale.Player
{
    [DisallowMultipleComponent]
    public sealed class CharacterWardrobeController : MonoBehaviour
    {
        private const string DefaultVisualRootName = "Final Panda 3D Visual";
        private const string WardrobeRootName = "Wardrobe Slots";

        [SerializeField] private CharacterId characterId = CharacterId.Panda;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private string visualRootName = DefaultVisualRootName;
        [SerializeField] private WardrobePresetDefinition defaultPreset;
        [SerializeField] private bool applyDefaultOnAwake;
        [SerializeField] private WardrobeRendererHideRule[] baseHiddenRendererRules;

        private readonly Dictionary<WardrobeSlot, GameObject> equippedPieces = new Dictionary<WardrobeSlot, GameObject>();
        private readonly Dictionary<WardrobeSlot, WardrobePieceDefinition> equippedDefinitions = new Dictionary<WardrobeSlot, WardrobePieceDefinition>();
        private readonly Dictionary<WardrobeSlot, List<Renderer>> hiddenRenderersBySlot = new Dictionary<WardrobeSlot, List<Renderer>>();
        private readonly HashSet<Renderer> baseHiddenRenderers = new HashSet<Renderer>();
        private readonly Dictionary<string, Transform> boneLookup = new Dictionary<string, Transform>();
        private Transform wardrobeRoot;

        public CharacterId CharacterId => characterId;
        public Transform VisualRoot => visualRoot;
        public WardrobePresetDefinition DefaultPreset => defaultPreset;

        private void Awake()
        {
            ResolveVisualRoot();
            EnsureWardrobeRoot();
            RebuildBoneLookup();

            if (applyDefaultOnAwake && defaultPreset != null)
            {
                ApplyPreset(defaultPreset);
            }
        }

        public void Configure(CharacterId id, WardrobePresetDefinition preset, bool applyOnAwake = false)
        {
            characterId = id;
            defaultPreset = preset;
            applyDefaultOnAwake = applyOnAwake;
        }

        public bool TryGetEquippedPiece(WardrobeSlot slot, out WardrobePieceDefinition piece)
        {
            return equippedDefinitions.TryGetValue(slot, out piece);
        }

        public void SetVisualRoot(Transform root)
        {
            visualRoot = root;
            wardrobeRoot = null;
            boneLookup.Clear();
            EnsureWardrobeRoot();
            RebuildBoneLookup();
            ReapplyEquippedRendererHides();
        }

        public void ConfigureBaseHiddenRendererRules(WardrobeRendererHideRule[] rules)
        {
            baseHiddenRendererRules = rules;
            baseHiddenRenderers.Clear();
            ReapplyEquippedRendererHides();
        }

        public WardrobeRendererHideRule[] CreateBaseHiddenRendererRulesCopy()
        {
            if (baseHiddenRendererRules == null)
            {
                return null;
            }

            WardrobeRendererHideRule[] copy = new WardrobeRendererHideRule[baseHiddenRendererRules.Length];
            for (int i = 0; i < baseHiddenRendererRules.Length; i++)
            {
                copy[i] = baseHiddenRendererRules[i];
            }

            return copy;
        }

        public void ApplyPreset(WardrobePresetDefinition preset)
        {
            if (preset == null || preset.Pieces == null)
            {
                return;
            }

            if (preset.CharacterFit != characterId)
            {
                Debug.LogWarning($"{name} tried to apply wardrobe preset {preset.DisplayName} for {preset.CharacterFit}, but this character is {characterId}.");
                return;
            }

            ClearAll();
            foreach (WardrobePieceDefinition piece in preset.Pieces)
            {
                Equip(piece);
            }
        }

        public bool Equip(WardrobePieceDefinition piece)
        {
            if (piece == null)
            {
                return false;
            }

            if (piece.CharacterFit != characterId)
            {
                Debug.LogWarning($"{name} tried to equip wardrobe piece {piece.DisplayName} for {piece.CharacterFit}, but this character is {characterId}.");
                return false;
            }

            GameObject prefab = piece.LoadPrefab();
            if (prefab == null)
            {
                Debug.LogWarning($"{name} cannot equip wardrobe piece {piece.DisplayName} because it has no prefab.");
                return false;
            }

            ResolveVisualRoot();
            EnsureWardrobeRoot();
            RebuildBoneLookup();
            ClearSlot(piece.Slot);
            ApplyRendererHides(piece);

            Transform slotRoot = EnsureSlotRoot(piece.Slot);
            GameObject instance = Instantiate(prefab, slotRoot);
            instance.name = piece.PieceId;
            SetHierarchyActive(instance, true);
            Vector3 prefabLocalPosition = instance.transform.localPosition;
            Quaternion prefabLocalRotation = instance.transform.localRotation;
            Vector3 prefabLocalScale = instance.transform.localScale;
            instance.transform.localPosition = prefabLocalPosition + piece.LocalPositionOffset;
            instance.transform.localRotation = prefabLocalRotation * Quaternion.Euler(piece.LocalEulerOffset);
            instance.transform.localScale = Vector3.Scale(prefabLocalScale, piece.LocalScale);

            SetRenderersEnabled(instance, true);
            RemapSkinnedMeshes(instance);
            equippedPieces[piece.Slot] = instance;
            equippedDefinitions[piece.Slot] = piece;
            return true;
        }

        public void ClearSlot(WardrobeSlot slot)
        {
            RestoreHiddenRenderers(slot);

            if (equippedPieces.TryGetValue(slot, out GameObject instance) && instance != null)
            {
                Destroy(instance);
            }

            equippedPieces.Remove(slot);
            equippedDefinitions.Remove(slot);
        }

        private void ReapplyEquippedRendererHides()
        {
            List<WardrobePieceDefinition> pieces = new List<WardrobePieceDefinition>(equippedDefinitions.Values);
            foreach (WardrobePieceDefinition piece in pieces)
            {
                if (piece != null)
                {
                    ApplyRendererHides(piece);
                }
            }
        }

        public void ClearAll()
        {
            WardrobeSlot[] slots = (WardrobeSlot[])System.Enum.GetValues(typeof(WardrobeSlot));
            foreach (WardrobeSlot slot in slots)
            {
                ClearSlot(slot);
            }
        }

        private void ResolveVisualRoot()
        {
            if (visualRoot != null)
            {
                return;
            }

            Transform preferred = transform.Find(visualRootName);
            if (preferred != null)
            {
                visualRoot = preferred;
            }
        }

        private void EnsureWardrobeRoot()
        {
            if (visualRoot == null)
            {
                return;
            }

            if (wardrobeRoot != null)
            {
                return;
            }

            Transform existing = visualRoot.Find(WardrobeRootName);
            if (existing != null)
            {
                wardrobeRoot = existing;
                return;
            }

            GameObject root = new GameObject(WardrobeRootName);
            root.transform.SetParent(visualRoot);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            wardrobeRoot = root.transform;
        }

        private Transform EnsureSlotRoot(WardrobeSlot slot)
        {
            EnsureWardrobeRoot();
            string slotName = "Slot_" + slot;
            Transform existing = wardrobeRoot.Find(slotName);
            if (existing != null)
            {
                return existing;
            }

            GameObject root = new GameObject(slotName);
            root.transform.SetParent(wardrobeRoot);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            return root.transform;
        }

        private void RebuildBoneLookup()
        {
            boneLookup.Clear();
            if (visualRoot == null)
            {
                return;
            }

            Transform[] bones = visualRoot.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < bones.Length; i++)
            {
                Transform bone = bones[i];
                if (bone != null && !boneLookup.ContainsKey(bone.name))
                {
                    boneLookup.Add(bone.name, bone);
                }
            }
        }

        private static void SetRenderersEnabled(GameObject instance, bool enabled)
        {
            if (instance == null)
            {
                return;
            }

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer != null)
                {
                    if (enabled && !renderer.gameObject.activeSelf)
                    {
                        renderer.gameObject.SetActive(true);
                    }

                    renderer.enabled = enabled;
                }
            }
        }

        private static void SetHierarchyActive(GameObject instance, bool active)
        {
            if (instance == null)
            {
                return;
            }

            Transform[] transforms = instance.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform child = transforms[i];
                if (child != null)
                {
                    child.gameObject.SetActive(active);
                }
            }
        }

        private void RemapSkinnedMeshes(GameObject instance)
        {
            SkinnedMeshRenderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer renderer = renderers[i];
                Transform[] originalBones = renderer.bones;
                if (originalBones == null || originalBones.Length == 0)
                {
                    continue;
                }

                Transform[] remappedBones = new Transform[originalBones.Length];
                bool hasAnyRemap = false;
                for (int boneIndex = 0; boneIndex < originalBones.Length; boneIndex++)
                {
                    Transform original = originalBones[boneIndex];
                    if (original != null && boneLookup.TryGetValue(original.name, out Transform replacement))
                    {
                        remappedBones[boneIndex] = replacement;
                        hasAnyRemap = true;
                    }
                    else
                    {
                        remappedBones[boneIndex] = original;
                    }
                }

                if (hasAnyRemap)
                {
                    renderer.bones = remappedBones;
                    if (renderer.rootBone != null && boneLookup.TryGetValue(renderer.rootBone.name, out Transform rootBone))
                    {
                        renderer.rootBone = rootBone;
                    }
                }
            }
        }

        private void ApplyBaseHiddenRendererRules()
        {
            if (baseHiddenRendererRules == null)
            {
                return;
            }

            for (int i = 0; i < baseHiddenRendererRules.Length; i++)
            {
                ApplyBaseHiddenRendererRule(baseHiddenRendererRules[i].Slot);
            }
        }

        private void ApplyBaseHiddenRendererRule(WardrobeSlot slot)
        {
            if (visualRoot == null || baseHiddenRendererRules == null)
            {
                return;
            }

            string[] tokens = GetBaseHiddenRendererTokens(slot);
            if (tokens == null || tokens.Length == 0)
            {
                return;
            }

            Renderer[] renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || wardrobeRoot != null && renderer.transform.IsChildOf(wardrobeRoot))
                {
                    continue;
                }

                if (ShouldHideRenderer(renderer, tokens))
                {
                    renderer.enabled = false;
                    baseHiddenRenderers.Add(renderer);
                }
            }
        }

        private string[] GetBaseHiddenRendererTokens(WardrobeSlot slot)
        {
            for (int i = 0; i < baseHiddenRendererRules.Length; i++)
            {
                WardrobeRendererHideRule rule = baseHiddenRendererRules[i];
                if (rule.Slot == slot)
                {
                    return rule.RendererNameContains;
                }
            }

            return null;
        }

        private void ApplyRendererHides(WardrobePieceDefinition piece)
        {
            RestoreHiddenRenderers(piece.Slot);
            if (visualRoot == null || piece.HideRendererNameContains == null)
            {
                return;
            }

            List<Renderer> hidden = new List<Renderer>();
            Renderer[] renderers = visualRoot.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || wardrobeRoot != null && renderer.transform.IsChildOf(wardrobeRoot))
                {
                    continue;
                }

                if (ShouldHideRenderer(renderer, piece.HideRendererNameContains))
                {
                    renderer.enabled = false;
                    hidden.Add(renderer);
                }
            }

            if (hidden.Count > 0)
            {
                hiddenRenderersBySlot[piece.Slot] = hidden;
            }
        }

        private static bool ShouldHideRenderer(Renderer renderer, IReadOnlyList<string> tokens)
        {
            for (int i = 0; i < tokens.Count; i++)
            {
                string token = tokens[i];
                if (!string.IsNullOrWhiteSpace(token) && renderer.name.Contains(token))
                {
                    return true;
                }
            }

            return false;
        }

        private void RestoreHiddenRenderers(WardrobeSlot slot)
        {
            if (!hiddenRenderersBySlot.TryGetValue(slot, out List<Renderer> hidden))
            {
                return;
            }

            for (int i = 0; i < hidden.Count; i++)
            {
                if (hidden[i] != null && !baseHiddenRenderers.Contains(hidden[i]))
                {
                    hidden[i].enabled = true;
                }
            }

            hiddenRenderersBySlot.Remove(slot);
        }
    }
}
