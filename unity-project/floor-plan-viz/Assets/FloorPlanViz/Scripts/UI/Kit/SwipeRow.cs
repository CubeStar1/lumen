using UnityEngine;
using UnityEngine.EventSystems;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// A row of a list that can be pulled aside to uncover what is behind its end. Any other movement is left to the list, so it still scrolls.
    /// </summary>
    public sealed class SwipeRow : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        const float SlideResponse = 0.3f;

        [SerializeField] RectTransform face;
        [SerializeField] float opening = 76f;

        [Tooltip("What is behind the row's end. The row is see-through, so it only shows once there is room for it.")]
        [SerializeField] CanvasGroup behind;

        MomentumScroll list;
        bool isSwiping;
        float goal;
        float speed;

        void Awake() => list = GetComponentInParent<MomentumScroll>();

        void OnDisable() => Close();

        /// <summary>Puts the row back at once.</summary>
        public void Close()
        {
            (goal, speed, isSwiping) = (0f, 0f, false);
            Move(0f);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => list.OnInitializePotentialDrag(eventData);

        public void OnBeginDrag(PointerEventData eventData)
        {
            isSwiping = Mathf.Abs(eventData.delta.x) > Mathf.Abs(eventData.delta.y);
            if (!isSwiping)
                list.OnBeginDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (isSwiping)
                Move(Mathf.Clamp(face.anchoredPosition.x + eventData.delta.x / face.lossyScale.x, -opening, 0f));
            else
                list.OnDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!isSwiping)
            {
                list.OnEndDrag(eventData);
                return;
            }
            isSwiping = false;
            goal = face.anchoredPosition.x < -opening / 2f ? -opening : 0f;
        }

        void Update()
        {
            var at = face.anchoredPosition.x;
            if (isSwiping || at == goal)
                return;
            var next = Motion.Spring(at, goal, ref speed, SlideResponse, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f));
            Move(Motion.IsSettled(next, goal, speed) ? goal : next);
        }

        void Move(float x)
        {
            face.anchoredPosition = new Vector2(x, face.anchoredPosition.y);
            behind.alpha = Mathf.InverseLerp(opening * 0.5f, opening, -x);
            behind.blocksRaycasts = behind.alpha > 0.5f;
        }
    }
}
