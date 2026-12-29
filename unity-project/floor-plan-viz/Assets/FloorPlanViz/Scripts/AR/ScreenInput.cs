using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace FloorPlanViz.AR
{
    /// <summary>Taps on the AR view, but for those that land on UI.</summary>
    public static class ScreenInput
    {
        /// <summary>How far the mouse may move during a click, in pixels.</summary>
        const float ClickSlack = 8f;

        static readonly List<RaycastResult> UiHits = new();
        static Vector2 pressedAt;
        static bool pressedOnView;

        public static void Enable() => EnhancedTouchSupport.Enable();

        public static bool TryGetTap(out Vector2 position)
        {
            foreach (var touch in Touch.activeTouches)
            {
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended && touch.isTap && !IsOverUi(touch.screenPosition))
                {
                    position = touch.screenPosition;
                    return true;
                }
            }

            position = Mouse.current?.position.ReadValue() ?? default;
            ReadPress();
            return pressedOnView && Mouse.current.leftButton.wasReleasedThisFrame && Vector2.Distance(position, pressedAt) < ClickSlack;
        }

        static void ReadPress()
        {
            if (Mouse.current is not { } mouse || !mouse.leftButton.wasPressedThisFrame)
                return;
            pressedAt = mouse.position.ReadValue();
            pressedOnView = !IsOverUi(pressedAt);
        }

        static bool IsOverUi(Vector2 screenPosition)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
                return false;
            UiHits.Clear();
            eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = screenPosition }, UiHits);
            return UiHits.Count > 0;
        }
    }
}
