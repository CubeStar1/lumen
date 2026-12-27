using System.Collections.Generic;
using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FloorPlanViz.UI
{
    /// <summary>One picture laid over another, with a handle to wipe between them. Dots point out what is different on the side that has it.</summary>
    public sealed class CompareSlider : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        const float RestingPlace = 0.33f;
        const float LabelRoom = 0.24f;
        const float GripRoom = 0.05f;

        [SerializeField] RoundedPicture after;
        [SerializeField] RectTransform beforeWindow;
        [SerializeField] RoundedPicture before;
        [SerializeField] RectTransform handle;
        [SerializeField] GameObject beforeLabel;
        [SerializeField] GameObject afterLabel;
        [SerializeField] ChangeSpot dotTemplate;
        [SerializeField] GameObject controls;

        readonly List<ChangeSpot> dots = new();
        RowPool<ChangeSpot> pool;
        MomentumScroll list;
        bool isSliding;
        float split = RestingPlace;
        Vector2 size;

        void Awake() => list = GetComponentInParent<MomentumScroll>();

        /// <summary>Shows a pair of pictures, or an empty frame while there is none.</summary>
        public void Show(ChangePicture pair)
        {
            after.Picture = pair?.After;
            before.Picture = pair?.Before;
            controls.SetActive(pair != null);
            beforeWindow.gameObject.SetActive(pair != null);
            dots.Clear();
            pool ??= new RowPool<ChangeSpot>(dotTemplate);
            pool.Show(pair?.Spots ?? new List<ChangePicture.Spot>(), (dot, spot, _) =>
            {
                dot.Bind(spot);
                dots.Add(dot);
            });
            size = Vector2.zero;
            Slide(RestingPlace);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => list.OnInitializePotentialDrag(eventData);

        public void OnBeginDrag(PointerEventData eventData)
        {
            isSliding = Mathf.Abs(eventData.delta.x) > Mathf.Abs(eventData.delta.y);
            if (!isSliding)
                list.OnBeginDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isSliding)
            {
                list.OnDrag(eventData);
                return;
            }
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, eventData.position, eventData.pressEventCamera, out var at))
                Slide(Mathf.InverseLerp(Area.rect.xMin, Area.rect.xMax, at.x));
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!isSliding)
                list.OnEndDrag(eventData);
            isSliding = false;
        }

        void Slide(float to)
        {
            split = to;
            beforeWindow.anchorMax = new Vector2(split, 1f);
            handle.anchorMin = new Vector2(split, 0f);
            handle.anchorMax = new Vector2(split, 1f);
            beforeLabel.SetActive(split > LabelRoom);
            afterLabel.SetActive(split < 1f - LabelRoom);
            foreach (var dot in dots)
            {
                var place = Mathf.InverseLerp(Area.rect.xMin, Area.rect.xMax, dot.transform.localPosition.x);
                dot.gameObject.SetActive(dot.Spot.Kind == ChangeKind.Removed ? place < split - GripRoom : place > split + GripRoom);
            }
        }

        RectTransform Area => (RectTransform)transform;

        /// <summary>Fits everything to the frame. The picture under the window keeps the size of the whole, however narrow the window gets.</summary>
        void LateUpdate()
        {
            if (Area.rect.size == size)
                return;
            size = Area.rect.size;
            before.rectTransform.sizeDelta = new Vector2(size.x, 0f);
            foreach (var dot in dots)
                dot.transform.localPosition = after.Locate(dot.Spot.Place);
            Slide(split);
        }
    }
}
