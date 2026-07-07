using NeonRoyale.Combat;
using NeonRoyale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace NeonRoyale.UI
{
    public sealed class CharacterAbilityHud : MonoBehaviour
    {
        private const string AbilityInputLabel = "Q/LB";
        private const float BarWidth = 132f;

        [SerializeField] private CharacterActiveAbility ability;

        private Canvas canvas;
        private GameObject runtimeRoot;
        private Image back;
        private Image accent;
        private Image fill;
        private Text title;
        private Text detail;
        private RectTransform fillRect;
        private LocalPlayerMarker localPlayer;

        private void Awake()
        {
            ability = ability != null ? ability : GetComponent<CharacterActiveAbility>();
            localPlayer = GetComponent<LocalPlayerMarker>();
        }

        private void Update()
        {
            if (localPlayer == null)
            {
                localPlayer = GetComponent<LocalPlayerMarker>();
            }

            if (localPlayer == null)
            {
                return;
            }

            if (ability == null)
            {
                ability = GetComponent<CharacterActiveAbility>();
            }

            if (ability == null)
            {
                return;
            }

            EnsureHud();
            UpdateHudState();
        }

        private void OnDestroy()
        {
            if (runtimeRoot != null)
            {
                Destroy(runtimeRoot);
            }
        }

        private void EnsureHud()
        {
            if (runtimeRoot != null)
            {
                return;
            }

            canvas = ResolveCanvas();
            if (canvas == null)
            {
                return;
            }

            runtimeRoot = new GameObject("Character Ability HUD");
            runtimeRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRect = runtimeRoot.AddComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(1f, 0f);
            rootRect.anchorMax = new Vector2(1f, 0f);
            rootRect.pivot = new Vector2(1f, 0f);
            rootRect.anchoredPosition = new Vector2(-22f, 92f);
            rootRect.sizeDelta = new Vector2(164f, 36f);

            back = CreateImage(runtimeRoot.transform, "Ability Back", new Color(0.012f, 0.018f, 0.038f, 0.58f), new Vector2(0.5f, 0.5f), new Vector2(164f, 31f), new Vector2(0.5f, 0.5f), Vector2.zero);
            accent = CreateImage(runtimeRoot.transform, "Ability Accent", Color.white, new Vector2(0f, 0.5f), new Vector2(3f, 31f), new Vector2(0f, 0.5f), Vector2.zero);
            title = CreateText(runtimeRoot.transform, "Ability Title", 11, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(142f, 15f));
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 8;
            title.resizeTextMaxSize = 11;
            detail = CreateText(runtimeRoot.transform, "Ability Detail", 9, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(142f, 12f));
            fill = CreateImage(runtimeRoot.transform, "Ability Cooldown Fill", Color.white, new Vector2(0.5f, 0f), new Vector2(BarWidth, 2f), new Vector2(0f, 0.5f), new Vector2(-BarWidth * 0.5f, 3f));
            fillRect = fill.rectTransform;
            AddTextOutline(title, new Color(0f, 0f, 0f, 0.68f), new Vector2(1f, -1f));
            AddTextOutline(detail, new Color(0f, 0f, 0f, 0.58f), new Vector2(1f, -1f));
        }

        private void UpdateHudState()
        {
            if (runtimeRoot == null)
            {
                return;
            }

            Color color = ability.AbilityColor;
            bool active = ability.IsActive;
            bool ready = ability.IsReady;
            float normalized = active
                ? ability.ActiveNormalized
                : ready ? 1f : 1f - ability.CooldownNormalized;
            float alpha = active ? 0.82f : ready ? 0.68f : 0.44f;

            if (back != null)
            {
                back.color = new Color(0.012f, 0.018f, 0.038f, alpha);
            }

            if (accent != null)
            {
                Color accentColor = color;
                accentColor.a = active ? 0.95f : ready ? 0.82f : 0.42f;
                accent.color = accentColor;
            }

            if (title != null)
            {
                title.text = AbilityInputLabel + "  " + ability.AbilityName.ToUpperInvariant();
                Color titleColor = Color.Lerp(color, Color.white, ready ? 0.36f : 0.08f);
                titleColor.a = ready || active ? 1f : 0.56f;
                title.color = titleColor;
            }

            if (detail != null)
            {
                detail.text = active
                    ? "ACTIVA " + ability.ActiveRemaining.ToString("0.0") + "s"
                    : ready ? "LISTA" : "RECARGA " + ability.CooldownRemaining.ToString("0.0") + "s";
                detail.color = new Color(1f, 1f, 1f, ready || active ? 0.78f : 0.46f);
            }

            if (fill != null)
            {
                Color fillColor = color;
                fillColor.a = active ? 0.92f : ready ? 0.76f : 0.42f;
                fill.color = fillColor;
            }

            if (fillRect != null)
            {
                fillRect.sizeDelta = new Vector2(Mathf.Clamp01(normalized) * BarWidth, 2f);
            }

            float pulse = active ? 1f + Mathf.Sin(Time.unscaledTime * 9f) * 0.025f : 1f;
            runtimeRoot.transform.localScale = Vector3.one * pulse;
        }

        private Canvas ResolveCanvas()
        {
            if (canvas != null)
            {
                return canvas;
            }

            Canvas[] canvases = FindObjectsByType<Canvas>();
            Canvas fallback = null;
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] == null)
                {
                    continue;
                }

                if (canvases[i].name == "Match HUD")
                {
                    return canvases[i];
                }

                if (fallback == null && canvases[i].renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    fallback = canvases[i];
                }
            }

            return fallback;
        }

        private static Image CreateImage(Transform parent, string name, Color color, Vector2 anchor, Vector2 size, Vector2 pivot, Vector2 anchoredPosition)
        {
            GameObject imageObject = new GameObject(name);
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.AddComponent<Image>();
            image.color = color;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
            return image;
        }

        private static Text CreateText(Transform parent, string name, int fontSize, TextAnchor alignment, Vector2 anchor, Vector2 anchoredPosition, Vector2 size)
        {
            GameObject textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = Color.white;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPosition;
            return text;
        }

        private static void AddTextOutline(Text text, Color effectColor, Vector2 effectDistance)
        {
            if (text == null)
            {
                return;
            }

            Outline outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = effectColor;
            outline.effectDistance = effectDistance;
        }
    }
}
