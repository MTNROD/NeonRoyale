using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonRoyale.Core
{
    [CreateAssetMenu(fileName = "WardrobeCatalog", menuName = "Neon Royale/Wardrobe Catalog")]
    public sealed class WardrobeCatalogDefinition : ScriptableObject
    {
        [SerializeField] private CharacterId characterFit = CharacterId.Panda;
        [SerializeField] private WardrobePieceDefinition[] pieces;

        public CharacterId CharacterFit => characterFit;
        public IReadOnlyList<WardrobePieceDefinition> Pieces => pieces ?? Array.Empty<WardrobePieceDefinition>();

        public int GetPieces(WardrobeSlot slot, List<WardrobePieceDefinition> results)
        {
            if (results == null)
            {
                return 0;
            }

            results.Clear();
            IReadOnlyList<WardrobePieceDefinition> allPieces = Pieces;
            for (int i = 0; i < allPieces.Count; i++)
            {
                WardrobePieceDefinition piece = allPieces[i];
                if (piece != null && piece.Slot == slot)
                {
                    results.Add(piece);
                }
            }

            return results.Count;
        }

        public bool HasAnyPieceFor(WardrobeSlot slot)
        {
            IReadOnlyList<WardrobePieceDefinition> allPieces = Pieces;
            for (int i = 0; i < allPieces.Count; i++)
            {
                WardrobePieceDefinition piece = allPieces[i];
                if (piece != null && piece.Slot == slot)
                {
                    return true;
                }
            }

            return false;
        }

        public void ConfigureRuntime(CharacterId fit, WardrobePieceDefinition[] catalogPieces)
        {
            characterFit = fit;
            pieces = catalogPieces;
        }
    }
}
