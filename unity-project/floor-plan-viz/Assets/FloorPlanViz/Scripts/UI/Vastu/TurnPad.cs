using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FloorPlanViz.UI
{
    /// <summary>Lets a finger turn something round the middle of this area.</summary>
    public sealed class TurnPad : MonoBehaviour, IDragHandler, IInitializePotentialDragHandler
    {
        /// <summary>The finger has gone round by this many degrees, clockwise.</summary>
        public event Action<float> Turned;

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnDrag(PointerEventData eventData)
        {
            var area = (RectTransform)transform;
            var middle = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, area.TransformPoint(area.rect.center));
            Turned?.Invoke(-Vector2.SignedAngle(eventData.position - eventData.delta - middle, eventData.position - middle));
        }
    }
}
