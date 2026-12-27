using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Lays equal cards out in as many columns as fit, each a picture with a caption under it. When a card is added, removed or moved, the
    /// others slide to their new places.
    /// </summary>
    public sealed class CardGrid : LayoutGroup
    {
        const int MinColumns = 2;
        const float SlideResponse = 0.45f;

        /// <summary>Cards narrower than this use the smaller caption.</summary>
        public const float CompactWidth = 200f;

        [SerializeField] float minCardWidth = 230f;
        [SerializeField] float gap = 20f;
        [SerializeField] float compactGap = 12f;
        [SerializeField] float captionHeight = 84f;
        [SerializeField] float compactCaptionHeight = 76f;
        [SerializeField] float aspect = PictureAspect;

        sealed class Slot
        {
            public Vector2 Goal;
            public Vector2 Speed;
        }

        /// <summary>A picture's width for each unit of its height, unless a grid has its own.</summary>
        public const float PictureAspect = 4f / 3f;

        Dictionary<RectTransform, Slot> slots = new();
        float arrangedWidth;

        public static int Columns(float width, float minCard, float gap) =>
            Mathf.Max(MinColumns, Mathf.FloorToInt((width + gap) / (minCard + gap)));

        (int columns, float gap, Vector2 card) Measure()
        {
            var width = rectTransform.rect.width;
            var columns = Columns(width, minCardWidth, gap);
            var space = CardWidth(width, columns, gap) < CompactWidth ? compactGap : gap;
            var card = CardWidth(width, columns, space);
            return (columns, space, new Vector2(card, card / aspect + (card < CompactWidth ? compactCaptionHeight : captionHeight)));
        }

        static float CardWidth(float width, int columns, float space) => (width - space * (columns - 1)) / columns;

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(0f, LayoutUtility.DefaultMaxSize, 0f, 1f, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            var (columns, space, card) = Measure();
            var rows = Mathf.CeilToInt(rectChildren.Count / (float)columns);
            var height = Mathf.Max(0f, rows * (card.y + space) - space);
            SetLayoutInputForAxis(height, height, height, -1f, 1);
        }

        public override void SetLayoutHorizontal()
        {
        }

        public override void SetLayoutVertical()
        {
            var (columns, space, card) = Measure();
            var width = rectTransform.rect.width;
            var isResized = !Mathf.Approximately(width, arrangedWidth);
            arrangedWidth = width;
            var kept = new Dictionary<RectTransform, Slot>();
            for (var i = 0; i < rectChildren.Count; i++)
            {
                var child = rectChildren[i];
                m_Tracker.Add(this, child, DrivenTransformProperties.Anchors | DrivenTransformProperties.AnchoredPosition |
                                           DrivenTransformProperties.SizeDelta | DrivenTransformProperties.Pivot);
                child.anchorMin = child.anchorMax = Vector2.up;
                child.pivot = Vector2.one * 0.5f;
                child.sizeDelta = card;
                var isNew = !slots.TryGetValue(child, out var slot);
                slot ??= new Slot();
                slot.Goal = new Vector2((i % columns) * (card.x + space) + card.x / 2f, -(i / columns) * (card.y + space) - card.y / 2f);
                if (isNew || isResized || !Application.isPlaying)
                    (child.anchoredPosition, slot.Speed) = (slot.Goal, Vector2.zero);
                kept[child] = slot;
            }
            slots = kept;
        }

        void Update()
        {
            var delta = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            foreach (var (card, slot) in slots)
            {
                if (card == null || card.anchoredPosition == slot.Goal)
                    continue;
                var place = card.anchoredPosition;
                place.x = Motion.Spring(place.x, slot.Goal.x, ref slot.Speed.x, SlideResponse, delta);
                place.y = Motion.Spring(place.y, slot.Goal.y, ref slot.Speed.y, SlideResponse, delta);
                card.anchoredPosition = (place - slot.Goal).sqrMagnitude < 0.01f ? slot.Goal : place;
            }
        }
    }
}
