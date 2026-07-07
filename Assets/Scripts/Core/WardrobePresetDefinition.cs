using System.Collections.Generic;
using UnityEngine;

namespace NeonRoyale.Core
{
    [CreateAssetMenu(fileName = "WardrobePreset", menuName = "Neon Royale/Wardrobe Preset")]
    public sealed class WardrobePresetDefinition : ScriptableObject
    {
        [SerializeField] private string presetId = "wardrobe.panda.default";
        [SerializeField] private string displayName = "Panda default";
        [SerializeField] private CharacterId characterFit = CharacterId.Panda;
        [SerializeField] private WardrobePieceDefinition[] pieces;
        [SerializeField] private GameObject previewPrefab;
        [SerializeField] private string previewPrefabResourcePath;

        public string PresetId => presetId;
        public string DisplayName => displayName;
        public CharacterId CharacterFit => characterFit;
        public IReadOnlyList<WardrobePieceDefinition> Pieces => pieces;
        public GameObject PreviewPrefab => previewPrefab;
        public string PreviewPrefabResourcePath => previewPrefabResourcePath;

        public GameObject LoadPreviewPrefab()
        {
            if (previewPrefab != null)
            {
                return previewPrefab;
            }

            if (!string.IsNullOrWhiteSpace(previewPrefabResourcePath))
            {
                return Resources.Load<GameObject>(previewPrefabResourcePath);
            }

            return null;
        }

        public void ConfigureRuntime(
            string id,
            string name,
            CharacterId fit,
            WardrobePieceDefinition[] presetPieces,
            GameObject presetPreviewPrefab = null,
            string presetPreviewPrefabResourcePath = null)
        {
            presetId = id;
            displayName = name;
            characterFit = fit;
            pieces = presetPieces;
            previewPrefab = presetPreviewPrefab;
            previewPrefabResourcePath = presetPreviewPrefabResourcePath;
        }
    }
}
