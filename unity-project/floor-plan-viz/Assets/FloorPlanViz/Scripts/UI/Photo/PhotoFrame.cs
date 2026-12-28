using UnityEngine;
using UnityEngine.EventSystems;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// What lies over a photo while it fills the picture. To compare it with the view of the model it was made from, a line is pulled across
    /// that parts the two.
    /// </summary>
    public sealed class PhotoFrame : AppScreen, IBeginDragHandler, IDragHandler
    {
        const float Response = 0.42f;
        const float Edge = 0.04f;

        [SerializeField] GameObject spinner;
        [SerializeField] GameObject comparison;
        [SerializeField] RectTransform line;

        float goal;
        float speed;

        /// <summary>The photo, or null while it is on its way or none is on show.</summary>
        public Texture Picture { get; private set; }

        /// <summary>The view it was made from, or null.</summary>
        public Texture View { get; private set; }

        /// <summary>How much of the picture shows the view, from the left.</summary>
        public float Split { get; private set; }

        public bool IsComparing { get; private set; }

        /// <summary>Opens the frame, empty until the pictures are there.</summary>
        public void Open()
        {
            SetVisible(true);
            Clear();
        }

        public void Clear()
        {
            (Split, goal, speed, IsComparing) = (0f, 0f, 0f, false);
            SetPictures(null, null);
        }

        public void SetPictures(Texture picture, Texture view)
        {
            (Picture, View) = (picture, view);
            spinner.SetActive(picture == null);
        }

        public void ToggleComparison()
        {
            IsComparing = !IsComparing && View != null;
            goal = IsComparing ? 0.5f : 0f;
        }

        public void OnBeginDrag(PointerEventData eventData) => speed = 0f;

        public void OnDrag(PointerEventData eventData)
        {
            var area = (RectTransform)transform;
            if (!IsComparing || !RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out var point))
                return;
            Split = goal = Mathf.Clamp(Rect.PointToNormalized(area.rect, point).x, Edge, 1f - Edge);
        }

        protected override void Update()
        {
            base.Update();
            if (Split != goal)
                Split = Motion.Spring(Split, goal, ref speed, Response, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f));
            if (Motion.IsSettled(Split, goal, speed, 0.0005f))
                (Split, speed) = (goal, 0f);
            comparison.SetActive(Split > 0f);
            line.anchorMin = new Vector2(Split, 0f);
            line.anchorMax = new Vector2(Split, 1f);
        }
    }
}
