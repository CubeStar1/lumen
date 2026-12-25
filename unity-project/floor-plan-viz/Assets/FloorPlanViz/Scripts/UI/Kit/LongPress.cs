using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FloorPlanViz.UI
{
    /// <summary>Notices a finger held still on a control. The control isn't tapped as well when the finger lifts.</summary>
    public sealed class LongPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        const float HoldSeconds = 0.45f;

        PointerEventData press;
        float pressedAt;

        public event Action Held;

        public void OnPointerDown(PointerEventData eventData)
        {
            press = eventData;
            pressedAt = Time.unscaledTime;
        }

        public void OnPointerUp(PointerEventData _) => press = null;

        public void OnPointerExit(PointerEventData _) => press = null;

        void OnDisable() => press = null;

        void Update()
        {
            if (press == null || Time.unscaledTime - pressedAt < HoldSeconds)
                return;
            press.eligibleForClick = false;
            press = null;
            Held?.Invoke();
        }
    }
}
