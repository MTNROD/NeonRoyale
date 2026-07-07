using UnityEngine;

namespace NeonRoyale.Core
{
    [System.Serializable]
    public struct WardrobeRendererHideRule
    {
        [SerializeField] private WardrobeSlot slot;
        [SerializeField] private string[] rendererNameContains;

        public WardrobeRendererHideRule(WardrobeSlot slot, string[] rendererNameContains)
        {
            this.slot = slot;
            this.rendererNameContains = rendererNameContains;
        }

        public WardrobeSlot Slot => slot;
        public string[] RendererNameContains => rendererNameContains;
    }
}
