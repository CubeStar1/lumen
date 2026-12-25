using System;
using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FloorPlanViz.UI
{
    /// <summary>The track of a slider over a day. Its ends are inside those of the sky behind it, so the knob stays on it.</summary>
    public sealed class DayTrack : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler
    {
        [SerializeField] DaySky sky;

        SunReport report;

        /// <summary>A time has been picked, in minutes.</summary>
        public event Action<float> Picked;

        public void Show(SunReport shown)
        {
            report = shown;
            sky.Show(shown);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnPointerDown(PointerEventData eventData) => Pick(eventData);

        public void OnDrag(PointerEventData eventData) => Pick(eventData);

        void Pick(PointerEventData eventData)
        {
            var area = (RectTransform)transform;
            if (report != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out var at))
                Picked?.Invoke(Mathf.Lerp(report.First, report.Last, Mathf.InverseLerp(area.rect.xMin, area.rect.xMax, at.x)));
        }
    }
}
