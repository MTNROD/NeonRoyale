using UnityEngine;
using UnityEngine.UI;

namespace NeonRoyale.UI
{
    internal static class MenuButtonVisuals
    {
        private static readonly Color NormalBackground = new Color(0.03f, 0.04f, 0.09f, 0.92f);
        private static readonly Color SelectedBackground = new Color(0f, 0.75f, 1f, 0.96f);
        private static readonly Color NormalText = new Color(1f, 1f, 1f, 0.88f);
        private static readonly Color SelectedText = new Color(0.02f, 0.03f, 0.08f, 1f);

        public static void Apply(Button button, bool selected)
        {
            if (button == null)
            {
                return;
            }

            Graphic target = button.targetGraphic != null ? button.targetGraphic : button.GetComponent<Graphic>();
            if (target != null)
            {
                target.color = selected ? SelectedBackground : NormalBackground;
            }

            Text[] labels = button.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].color = selected ? SelectedText : NormalText;
                labels[i].fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
            }

            RectTransform rectTransform = button.transform as RectTransform;
            if (rectTransform != null)
            {
                rectTransform.localScale = selected ? Vector3.one * 1.04f : Vector3.one;
            }
        }

        public static void DisableNavigation(Button button)
        {
            if (button == null)
            {
                return;
            }

            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.transition = Selectable.Transition.None;
        }

        public static bool CanSelect(Button button)
        {
            return button != null && button.gameObject.activeInHierarchy && button.interactable;
        }
    }
}
