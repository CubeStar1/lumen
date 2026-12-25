using FloorPlanViz.Data;
using FloorPlanViz.Stage;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The live 3D model on a plan's page. A sideways drag turns it; an up or down drag scrolls the page as usual.</summary>
    [RequireComponent(typeof(RawImage), typeof(CanvasGroup))]
    public sealed class PlanPreview : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        const float DegreesPerPoint = 0.42f;
        const float FadeSeconds = 0.5f;
        const float MaxPixels = 1600f;

        [SerializeField] PlanStage stage;
        [SerializeField] MomentumScroll scroll;
        [SerializeField] PageStack stack;

        RawImage image;
        CanvasGroup group;
        Canvas canvas;
        BuildingGeometry wanted;
        bool rises;
        bool isTurning;
        float speed;

        /// <summary>Whether the model is up and drawn, so whatever stands in for it can go.</summary>
        public bool IsReady => stage.HasModel && wanted == null && image.enabled;

        void Awake()
        {
            image = GetComponent<RawImage>();
            group = GetComponent<CanvasGroup>();
            canvas = GetComponentInParent<Canvas>().rootCanvas;
        }

        /// <summary>
        /// Shows this plan's model once the page has stopped moving, as building it takes a few frames' time. It builds itself up if
        /// <paramref name="makesEntrance"/>; it shouldn't where a picture of it is already on the page.
        /// </summary>
        public void Show(BuildingGeometry geometry, bool makesEntrance)
        {
            rises = makesEntrance;
            wanted = geometry;
            image.enabled = false;
            group.alpha = 0f;
        }

        /// <summary>Puts the model on or off the page. While it is off, nothing is spent on drawing it.</summary>
        public void SetShown(bool shown)
        {
            gameObject.SetActive(shown);
            stage.IsPaused = !shown;
        }

        void Update()
        {
            if (wanted != null && !stack.IsMoving)
                Begin();
            if (!image.enabled)
                return;
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime / FadeSeconds);
            stage.IsPaused = (scroll.IsMoving && !isTurning) || stack.IsMoving;
        }

        void Begin()
        {
            var size = ((RectTransform)transform).rect.size * canvas.scaleFactor;
            var fit = Mathf.Min(1f, MaxPixels / Mathf.Max(size.x, size.y));
            stage.ShowPreview(wanted, Mathf.Max(16, Mathf.RoundToInt(size.x * fit)), Mathf.Max(16, Mathf.RoundToInt(size.y * fit)),
                rises);
            image.texture = stage.Preview;
            image.enabled = true;
            wanted = null;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => scroll.OnInitializePotentialDrag(eventData);

        public void OnBeginDrag(PointerEventData eventData)
        {
            isTurning = Mathf.Abs(eventData.delta.x) > Mathf.Abs(eventData.delta.y);
            speed = 0f;
            if (!isTurning)
                scroll.OnBeginDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isTurning)
            {
                scroll.OnDrag(eventData);
                return;
            }
            var degrees = eventData.delta.x / canvas.scaleFactor * DegreesPerPoint;
            speed = Mathf.Lerp(speed, degrees / Mathf.Max(Time.unscaledDeltaTime, 0.001f), 0.4f);
            stage.Camera.Turn(degrees);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (isTurning)
                stage.Camera.Fling(speed);
            else
                scroll.OnEndDrag(eventData);
            isTurning = false;
        }
    }
}
