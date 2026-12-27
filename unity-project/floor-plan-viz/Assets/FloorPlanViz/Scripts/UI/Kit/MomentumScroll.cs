using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// A vertical scroll view that moves like UIScrollView: it keeps the finger's speed on release, slows at the system rate, stretches past
    /// its ends with growing resistance and springs back. All motion is worked out from time, so it is the same at any frame rate.
    /// </summary>
    public sealed class MomentumScroll : ScrollRect
    {
        const float DecelerationPerMillisecond = 0.998f;
        const float RubberBand = 0.55f;
        const float SpringResponse = 0.42f;
        const float VelocityWindow = 0.09f;
        const float StopSpeed = 6f;
        const float MaxSpeed = 7000f;
        const float WheelSpeed = 420f;
        const float FollowRate = 14f;
        const float NearEnd = 40f;

        readonly Queue<(float time, float position)> samples = new();
        float position;
        float speed;
        float dragStart;
        float pointerStart;
        bool isDragging;
        bool followsEnd;

        [Tooltip("Stays at the end as the content grows, like a conversation, unless the user has scrolled away from it.")]
        [SerializeField] bool keepsEnd;

        /// <summary>The finger has let go, with the content pulled this far below its top.</summary>
        public event Action<float> Released;

        /// <summary>Whether the content is moving, by finger or by momentum.</summary>
        public bool IsMoving => isDragging || speed != 0f;

        /// <summary>How far below the top the content comes to rest, to leave room for something above it.</summary>
        public float TopInset { get; set; }

        /// <summary>How much of the view, from the bottom, has something in front of it that the end of the content has to clear.</summary>
        public float EndInset { get; set; }

        float Limit => Mathf.Max(0f, content.rect.height + EndInset - viewport.rect.height);

        float Within(float place) => Mathf.Clamp(place, -TopInset, Limit);

        /// <summary>Goes to the end of the content, and stays there as it grows.</summary>
        public void GoToEnd(bool animate)
        {
            followsEnd = true;
            speed = 0f;
            if (animate)
                return;
            position = Limit;
            Place();
        }

        public void JumpToTop()
        {
            position = speed = 0f;
            Place();
        }

        public override void OnInitializePotentialDrag(PointerEventData eventData)
        {
            speed = 0f;
            position = content.anchoredPosition.y;
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !TryLocate(eventData, out pointerStart))
                return;
            isDragging = true;
            followsEnd = false;
            speed = 0f;
            dragStart = Unstretch(content.anchoredPosition.y);
            samples.Clear();
        }

        public override void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || !TryLocate(eventData, out var pointer))
                return;
            position = Stretch(dragStart + pointer - pointerStart);
            Place();
        }

        public override void OnEndDrag(PointerEventData eventData)
        {
            if (!isDragging)
                return;
            isDragging = false;
            Record();
            var oldest = samples.Peek();
            var elapsed = Time.unscaledTime - oldest.time;
            speed = elapsed > 0.001f ? Mathf.Clamp((position - oldest.position) / elapsed, -MaxSpeed, MaxSpeed) : 0f;
            followsEnd = keepsEnd && speed >= 0f && position > Limit - NearEnd;
            Released?.Invoke(-position);
        }

        public override void OnScroll(PointerEventData eventData)
        {
            position = content.anchoredPosition.y;
            speed -= eventData.scrollDelta.y * WheelSpeed;
            followsEnd = false;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            isDragging = false;
            speed = 0f;
        }

        protected override void LateUpdate()
        {
            if (!Application.isPlaying || content == null)
                return;
            if (isDragging)
            {
                Record();
                return;
            }

            if (followsEnd)
            {
                FollowEnd();
                return;
            }

            var edge = Within(position);
            if (speed == 0f && Mathf.Approximately(position, edge))
                return;
            var delta = Time.unscaledDeltaTime;
            if (position != edge)
            {
                position = Motion.Spring(position, edge, ref speed, SpringResponse, delta);
                if (Motion.IsSettled(position, edge, speed, 0.3f))
                    (position, speed) = (edge, 0f);
            }
            else
            {
                var rate = Mathf.Log(DecelerationPerMillisecond) * 1000f;
                var kept = Mathf.Exp(rate * delta);
                position += speed * (kept - 1f) / rate;
                speed *= kept;
                if (Mathf.Abs(speed) < StopSpeed)
                    speed = 0f;
            }
            Place();
        }

        void FollowEnd()
        {
            if (Mathf.Approximately(position, Limit))
                return;
            position = Mathf.Lerp(position, Limit, 1f - Mathf.Exp(-FollowRate * Time.unscaledDeltaTime));
            if (Mathf.Abs(position - Limit) < 0.5f)
                position = Limit;
            Place();
        }

        void Record()
        {
            var now = Time.unscaledTime;
            samples.Enqueue((now, position));
            while (samples.Count > 1 && now - samples.Peek().time > VelocityWindow)
                samples.Dequeue();
        }

        void Place()
        {
            var shown = speed == 0f && !isDragging ? Mathf.Round(position * PixelsPerPoint) / PixelsPerPoint : position;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, shown);
        }

        float PixelsPerPoint
        {
            get
            {
                var canvas = GetComponentInParent<Canvas>();
                return canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
            }
        }

        /// <summary>Where the content shows when it has been pulled this far: past an end it follows the finger less and less.</summary>
        float Stretch(float pulled)
        {
            var edge = Within(pulled);
            var size = Mathf.Max(1f, viewport.rect.height);
            var over = Mathf.Abs(pulled - edge);
            return edge + Mathf.Sign(pulled - edge) * (1f - 1f / (over * RubberBand / size + 1f)) * size;
        }

        float Unstretch(float shown)
        {
            var edge = Within(shown);
            var size = Mathf.Max(1f, viewport.rect.height);
            var over = Mathf.Min(Mathf.Abs(shown - edge), size * 0.95f);
            return edge + Mathf.Sign(shown - edge) * (1f / (1f - over / size) - 1f) * size / RubberBand;
        }

        bool TryLocate(PointerEventData eventData, out float pointer)
        {
            var found = RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, eventData.position, eventData.pressEventCamera, out var local);
            pointer = local.y;
            return found;
        }
    }
}
