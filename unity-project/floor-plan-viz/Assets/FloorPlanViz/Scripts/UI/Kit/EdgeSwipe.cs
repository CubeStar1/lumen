using UnityEngine;
using UnityEngine.EventSystems;

namespace FloorPlanViz.UI
{
    /// <summary>An invisible strip down the left edge of a page that takes hold of the page to drag it away and go back.</summary>
    public sealed class EdgeSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] PageStack stack;

        Canvas canvas;
        float speed;

        void Awake() => canvas = GetComponentInParent<Canvas>().rootCanvas;

        public void OnBeginDrag(PointerEventData eventData)
        {
            speed = 0f;
            stack.Hold();
        }

        public void OnDrag(PointerEventData eventData)
        {
            var step = eventData.delta.x / canvas.scaleFactor / Mathf.Max(Time.unscaledDeltaTime, 0.001f);
            speed = Mathf.Lerp(speed, step, 0.4f);
            stack.Drag((eventData.position - eventData.pressPosition) / canvas.scaleFactor);
        }

        public void OnEndDrag(PointerEventData eventData) => stack.Release(speed);
    }
}
