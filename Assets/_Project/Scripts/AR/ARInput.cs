using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BeachPleaseGo.AR
{
    /// <summary>Tap detection (touch on phone, mouse in the editor) that ignores taps on UI buttons.</summary>
    public static class ARInput
    {
        private static readonly List<RaycastResult> UiHits = new List<RaycastResult>();

        public static bool TryGetTap(out Vector2 screenPosition)
        {
            screenPosition = default;

            var touchscreen = Touchscreen.current;
            if (touchscreen != null && touchscreen.primaryTouch.press.wasPressedThisFrame)
            {
                screenPosition = touchscreen.primaryTouch.position.ReadValue();
                return !IsOverUI(screenPosition);
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                screenPosition = mouse.position.ReadValue();
                return !IsOverUI(screenPosition);
            }

            return false;
        }

        public static bool IsOverUI(Vector2 screenPosition)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            var data = new PointerEventData(eventSystem) { position = screenPosition };
            UiHits.Clear();
            eventSystem.RaycastAll(data, UiHits);
            return UiHits.Count > 0;
        }
    }
}
