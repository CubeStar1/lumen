using UnityEngine;
using UnityEngine.EventSystems;

namespace FloorPlanViz.UI
{
    /// <summary>The part of a sheet a finger can pull it up or down by. A tap sends it to its other height.</summary>
    public sealed class SheetHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        [SerializeField] DetailLayout layout;

        public void OnBeginDrag(PointerEventData _) => layout.HoldSheet();

        public void OnDrag(PointerEventData eventData) => layout.DragSheet(eventData.delta.y);

        public void OnEndDrag(PointerEventData _) => layout.ReleaseSheet();

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging)
                layout.ToggleSheet();
        }
    }
}
