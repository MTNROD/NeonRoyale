using System.Collections.Generic;
using UnityEngine;

namespace NeonRoyale.Core
{
    [CreateAssetMenu(fileName = "WardrobePiece", menuName = "Neon Royale/Wardrobe Piece")]
    public sealed class WardrobePieceDefinition : ScriptableObject
    {
        [SerializeField] private string pieceId = "wardrobe.panda.torso.default";
        [SerializeField] private string displayName = "Panda torso";
        [TextArea] [SerializeField] private string shortDescription = "Modulo visual intercambiable.";
        [SerializeField] private CharacterId characterFit = CharacterId.Panda;
        [SerializeField] private WardrobeSlot slot = WardrobeSlot.Torso;
        [SerializeField] private GameObject prefab;
        [SerializeField] private string prefabResourcePath;
        [SerializeField] private Vector3 localPositionOffset;
        [SerializeField] private Vector3 localEulerOffset;
        [SerializeField] private Vector3 localScale = Vector3.one;
        [SerializeField] private string[] hideRendererNameContains;
        [SerializeField] private bool prototypeOnly = true;

        public string PieceId => pieceId;
        public string DisplayName => displayName;
        public string ShortDescription => shortDescription;
        public CharacterId CharacterFit => characterFit;
        public WardrobeSlot Slot => slot;
        public GameObject Prefab => prefab;
        public string PrefabResourcePath => prefabResourcePath;
        public Vector3 LocalPositionOffset => localPositionOffset;
        public Vector3 LocalEulerOffset => localEulerOffset;
        public Vector3 LocalScale => localScale == Vector3.zero ? Vector3.one : localScale;
        public IReadOnlyList<string> HideRendererNameContains => hideRendererNameContains;
        public bool PrototypeOnly => prototypeOnly;

        public GameObject LoadPrefab()
        {
            if (prefab != null)
            {
                return prefab;
            }

            if (!string.IsNullOrWhiteSpace(prefabResourcePath))
            {
                return Resources.Load<GameObject>(prefabResourcePath);
            }

            return null;
        }

        public void ConfigureRuntime(
            string id,
            string name,
            string description,
            CharacterId fit,
            WardrobeSlot wardrobeSlot,
            GameObject prefabAsset,
            string resourcePath,
            string[] rendererHideTokens,
            bool isPrototype)
        {
            ConfigureRuntime(
                id,
                name,
                description,
                fit,
                wardrobeSlot,
                prefabAsset,
                resourcePath,
                Vector3.zero,
                Vector3.zero,
                Vector3.one,
                rendererHideTokens,
                isPrototype);
        }

        public void ConfigureRuntime(
            string id,
            string name,
            string description,
            CharacterId fit,
            WardrobeSlot wardrobeSlot,
            GameObject prefabAsset,
            string resourcePath,
            Vector3 positionOffset,
            Vector3 eulerOffset,
            Vector3 scale,
            string[] rendererHideTokens,
            bool isPrototype)
        {
            pieceId = id;
            displayName = name;
            shortDescription = description;
            characterFit = fit;
            slot = wardrobeSlot;
            prefab = prefabAsset;
            prefabResourcePath = resourcePath;
            localPositionOffset = positionOffset;
            localEulerOffset = eulerOffset;
            localScale = scale == Vector3.zero ? Vector3.one : scale;
            hideRendererNameContains = rendererHideTokens;
            prototypeOnly = isPrototype;
        }
    }
}
