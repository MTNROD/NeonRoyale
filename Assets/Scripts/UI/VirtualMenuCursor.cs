using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NeonRoyale.Core;

namespace NeonRoyale.UI
{
    internal sealed class VirtualMenuCursor
    {
        private const float DeadZone = 0.12f;
        private const float Speed = 1550f;
        private const float MouseSuppressAfterGamepadSeconds = 0.35f;

        private RectTransform cursorRect;
        private Vector2 screenPosition;
        private Vector2 lastMouseScreenPosition;
        private bool initialized;
        private bool mouseInitialized;
        private bool hidingNativeCursor;
        private bool usingGamepadCursor;
        private float suppressMouseUntil;

        public void Ensure(Transform owner, string cursorName)
        {
            if (cursorRect != null)
            {
                return;
            }

            Transform parent = ResolveCanvasTransform(owner);
            GameObject cursor = new GameObject(cursorName);
            cursor.transform.SetParent(parent, false);

            Image image = cursor.AddComponent<Image>();
            image.color = new Color(0f, 0.95f, 1f, 0.86f);
            image.raycastTarget = false;
            NativeCursorReleaseHook releaseHook = cursor.AddComponent<NativeCursorReleaseHook>();
            releaseHook.Initialize(this);

            cursorRect = image.rectTransform;
            cursorRect.anchorMin = Vector2.zero;
            cursorRect.anchorMax = Vector2.zero;
            cursorRect.pivot = new Vector2(0.5f, 0.5f);
            cursorRect.sizeDelta = new Vector2(18f, 18f);
            cursorRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

            GameObject core = new GameObject("Cursor Core");
            core.transform.SetParent(cursor.transform, false);
            Image coreImage = core.AddComponent<Image>();
            coreImage.color = new Color(0.02f, 0.025f, 0.04f, 0.92f);
            coreImage.raycastTarget = false;

            RectTransform coreRect = coreImage.rectTransform;
            coreRect.anchorMin = new Vector2(0.5f, 0.5f);
            coreRect.anchorMax = new Vector2(0.5f, 0.5f);
            coreRect.pivot = new Vector2(0.5f, 0.5f);
            coreRect.anchoredPosition = Vector2.zero;
            coreRect.sizeDelta = new Vector2(8f, 8f);

            cursor.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            if (cursorRect == null)
            {
                return;
            }

            cursorRect.gameObject.SetActive(visible);
            if (visible)
            {
                cursorRect.SetAsLastSibling();
                UpdateNativeCursorVisibility();
            }
            else
            {
                ReleaseNativeCursor();
            }
        }

        public void ResetToSelection(Button[] buttons, int selectedIndex)
        {
            if (cursorRect == null)
            {
                return;
            }

            initialized = false;
            mouseInitialized = false;
            usingGamepadCursor = false;
            UpdateNativeCursorVisibility();
            InitializePosition(buttons, selectedIndex);
        }

        public bool Update(Button[] buttons, ref int selectedIndex)
        {
            if (cursorRect == null)
            {
                return false;
            }

            SetVisible(true);
            if (!initialized)
            {
                InitializePosition(buttons, selectedIndex);
            }

            bool pointerMoved = ApplyStickMovement();
            if (TrySyncToMouse())
            {
                pointerMoved = true;
            }

            if (!pointerMoved)
            {
                return false;
            }

            int hoveredIndex;
            if (!TryGetHoveredButtonIndex(buttons, out hoveredIndex) || hoveredIndex == selectedIndex)
            {
                return false;
            }

            Button button = buttons[hoveredIndex];
            if (!MenuButtonVisuals.CanSelect(button))
            {
                return false;
            }

            selectedIndex = hoveredIndex;
            button.Select();
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(button.gameObject);
            }

            return true;
        }

        private bool ApplyStickMovement()
        {
            Vector2 pointerMove = GameInput.ReadMenuPointer();
            if (pointerMove.sqrMagnitude <= DeadZone * DeadZone)
            {
                return false;
            }

            screenPosition += pointerMove * Speed * Time.unscaledDeltaTime;
            ClampScreenPosition();
            cursorRect.position = screenPosition;
            usingGamepadCursor = true;
            suppressMouseUntil = Time.unscaledTime + MouseSuppressAfterGamepadSeconds;
            UpdateNativeCursorVisibility();
            return true;
        }

        private bool TrySyncToMouse()
        {
            Vector2 mousePosition = Input.mousePosition;
            if (!mouseInitialized)
            {
                lastMouseScreenPosition = mousePosition;
                mouseInitialized = true;
                return false;
            }

            bool mouseMoved = (mousePosition - lastMouseScreenPosition).sqrMagnitude > 0.25f;
            bool mouseClicked = Input.GetMouseButtonDown(0);
            lastMouseScreenPosition = mousePosition;
            if (!mouseClicked && Time.unscaledTime < suppressMouseUntil)
            {
                return false;
            }

            if (!mouseMoved && !mouseClicked)
            {
                return false;
            }

            usingGamepadCursor = false;
            UpdateNativeCursorVisibility();

            screenPosition = mousePosition;
            ClampScreenPosition();
            cursorRect.position = screenPosition;
            return true;
        }

        private void InitializePosition(Button[] buttons, int selectedIndex)
        {
            Button selectedButton = GetSelectableButton(buttons, selectedIndex);
            if (selectedButton == null)
            {
                selectedButton = GetFirstSelectableButton(buttons);
            }

            RectTransform selectedRect = selectedButton != null ? selectedButton.transform as RectTransform : null;
            screenPosition = selectedRect != null
                ? GetRectScreenCenter(selectedRect)
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            ClampScreenPosition();
            cursorRect.position = screenPosition;
            initialized = true;
        }

        private bool TryGetHoveredButtonIndex(Button[] buttons, out int index)
        {
            index = -1;
            if (buttons == null)
            {
                return false;
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (!MenuButtonVisuals.CanSelect(button))
                {
                    continue;
                }

                RectTransform buttonRect = button.transform as RectTransform;
                if (buttonRect != null && RectTransformUtility.RectangleContainsScreenPoint(buttonRect, screenPosition, null))
                {
                    index = i;
                    return true;
                }
            }

            return false;
        }

        private static Button GetSelectableButton(Button[] buttons, int index)
        {
            if (buttons == null || index < 0 || index >= buttons.Length)
            {
                return null;
            }

            return MenuButtonVisuals.CanSelect(buttons[index]) ? buttons[index] : null;
        }

        private static Button GetFirstSelectableButton(Button[] buttons)
        {
            if (buttons == null)
            {
                return null;
            }

            for (int i = 0; i < buttons.Length; i++)
            {
                if (MenuButtonVisuals.CanSelect(buttons[i]))
                {
                    return buttons[i];
                }
            }

            return null;
        }

        private static Transform ResolveCanvasTransform(Transform owner)
        {
            Canvas canvas = owner != null ? owner.GetComponentInParent<Canvas>() : null;
            if (canvas == null)
            {
                canvas = Object.FindAnyObjectByType<Canvas>();
            }

            return canvas != null ? canvas.transform : owner;
        }

        private static Vector2 GetRectScreenCenter(RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return (corners[0] + corners[2]) * 0.5f;
        }

        private void ClampScreenPosition()
        {
            const float margin = 10f;
            screenPosition.x = Mathf.Clamp(screenPosition.x, margin, Screen.width - margin);
            screenPosition.y = Mathf.Clamp(screenPosition.y, margin, Screen.height - margin);
        }

        private void UpdateNativeCursorVisibility()
        {
            VirtualCursorNativeCursor.SetHidden(ref hidingNativeCursor, usingGamepadCursor && cursorRect != null && cursorRect.gameObject.activeInHierarchy);
        }

        private void ReleaseNativeCursor()
        {
            VirtualCursorNativeCursor.SetHidden(ref hidingNativeCursor, false);
        }

        private sealed class NativeCursorReleaseHook : MonoBehaviour
        {
            private VirtualMenuCursor owner;

            public void Initialize(VirtualMenuCursor cursor)
            {
                owner = cursor;
            }

            private void OnDisable()
            {
                owner?.ReleaseNativeCursor();
            }

            private void OnDestroy()
            {
                owner?.ReleaseNativeCursor();
            }
        }
    }

    internal static class VirtualCursorNativeCursor
    {
        private static int activeHideRequests;

        public static void SetHidden(ref bool ownerHiding, bool hidden)
        {
            if (ownerHiding == hidden)
            {
                return;
            }

            ownerHiding = hidden;
            activeHideRequests = hidden
                ? activeHideRequests + 1
                : Mathf.Max(0, activeHideRequests - 1);

            if (activeHideRequests > 0)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                }

                Cursor.visible = false;
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.visible = true;
            }
        }
    }
}
