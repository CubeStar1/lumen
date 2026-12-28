using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace FloorPlanViz.AR
{
    /// <summary>Taps and two-finger gestures on the AR view, ignoring touches that land on UI.</summary>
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

        /// <summary>The mouse's stand-ins for two fingers: how far it is dragged sideways, in pixels, and turns of its wheel.</summary>
        public static bool TryGetMouse(out float drag, out float wheel)
        {
            drag = wheel = 0f;
            var mouse = Mouse.current;
            if (mouse == null)
                return false;
            ReadPress();
            var position = mouse.position.ReadValue();
            if (pressedOnView && mouse.leftButton.isPressed && Vector2.Distance(position, pressedAt) >= ClickSlack)
                drag = mouse.delta.ReadValue().x;
            wheel = IsOverUi(position) ? 0f : Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f);
            return drag != 0f || wheel != 0f;
        }

        static void ReadPress()
        {
            if (Mouse.current is not { } mouse || !mouse.leftButton.wasPressedThisFrame)
                return;
            pressedAt = mouse.position.ReadValue();
            pressedOnView = !IsOverUi(pressedAt);
        }

        public static bool TryGetTwoFingers(out Vector2 first, out Vector2 second)
        {
            if (Touch.activeTouches.Count == 2)
            {
                first = Touch.activeTouches[0].screenPosition;
                second = Touch.activeTouches[1].screenPosition;
                return true;
            }
            first = second = default;
            return false;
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
