using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Lets fingers move a picture as in Photos: pinch to zoom, drag to look around, double-tap to zoom in or out, and pull down to put it
    /// away. The mouse wheel zooms too.
    /// </summary>
    public sealed class PinchZoom : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler, IScrollHandler
    {
        const float MaxZoom = 8f;
        const float DoubleTapZoom = 3f;
        const float WheelStep = 1.18f;
        const float SpringResponse = 0.36f;
        const float FlingSeconds = 0.18f;
        const float DoubleTapSeconds = 0.32f;
        const float TapDistance = 14f;
        const float DismissDistance = 110f;

        [SerializeField] RawImage picture;

        readonly Dictionary<int, Vector2> fingers = new();
        Vector2 viewSize;
        Vector2 offset;
        Vector2 offsetGoal;
        Vector2 offsetSpeed;
        float zoom = 1f;
        float zoomGoal = 1f;
        float zoomSpeed;
        Vector2 pressedAt;
        Vector2 lastTapAt;
        float lastTapTime;
        bool isTap;
        bool isDismissed;

        /// <summary>The picture has been pulled down and let go.</summary>
        public event Action Dismissed;

        /// <summary>How far the picture has been pulled towards putting it away, from 0 to 1.</summary>
        public float Pull => zoom > 1.01f || zoomGoal > 1f ? 0f : Mathf.Clamp01(-offset.y / (DismissDistance * 2f));

        RectTransform View => (RectTransform)transform;

        Vector2 Fitted => picture.texture == null ? Vector2.zero : PictureFrame.Fit(new Vector2(picture.texture.width, picture.texture.height), viewSize);

        public void Show(Texture texture)
        {
            picture.texture = texture;
            Reset();
        }

        void Reset()
        {
            fingers.Clear();
            isDismissed = false;
            viewSize = View.rect.size;
            (zoom, zoomGoal, zoomSpeed) = (1f, 1f, 0f);
            (offset, offsetGoal, offsetSpeed) = (Vector2.zero, Vector2.zero, Vector2.zero);
            lastTapTime = float.NegativeInfinity;
            Place();
        }

        void OnDisable() => fingers.Clear();

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            var at = Locate(eventData);
            fingers[eventData.pointerId] = at;
            isTap = fingers.Count == 1;
            pressedAt = at;
            zoomSpeed = 0f;
            offsetSpeed = Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (isDismissed || !fingers.ContainsKey(eventData.pointerId))
                return;
            var (centre, spread) = Grip();
            var at = Locate(eventData);
            fingers[eventData.pointerId] = at;
            isTap &= (at - pressedAt).magnitude < TapDistance;
            var (newCentre, newSpread) = Grip();

            var before = offset;
            var target = spread > 1f ? Mathf.Clamp(zoom * newSpread / spread, 0.6f, MaxZoom * 1.2f) : zoom;
            offset = PictureFrame.ZoomAbout(offset, centre, target / zoom) + newCentre - centre;
            zoom = target;
            offsetSpeed = Vector2.Lerp(offsetSpeed, (offset - before) / Mathf.Max(Time.unscaledDeltaTime, 0.001f), 0.4f);
            Place();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!fingers.Remove(eventData.pointerId) || fingers.Count > 0 || isDismissed)
                return;
            if (isTap)
                Tap(Locate(eventData));
            else if (zoom <= 1.01f && offset.y < -DismissDistance)
                Dismiss();
            else
                MoveTo(Mathf.Clamp(zoom, 1f, MaxZoom), offset + offsetSpeed * FlingSeconds);
        }

        public void OnScroll(PointerEventData eventData)
        {
            var target = Mathf.Clamp(zoomGoal * Mathf.Pow(WheelStep, Mathf.Clamp(eventData.scrollDelta.y, -1f, 1f)), 1f, MaxZoom);
            MoveTo(target, PictureFrame.ZoomAbout(offsetGoal, Locate(eventData), target / zoomGoal));
        }

        void Tap(Vector2 at)
        {
            var isDouble = Time.unscaledTime - lastTapTime < DoubleTapSeconds && (at - lastTapAt).magnitude < TapDistance * 3f;
            (lastTapTime, lastTapAt) = isDouble ? (float.NegativeInfinity, at) : (Time.unscaledTime, at);
            var target = !isDouble ? Mathf.Clamp(zoom, 1f, MaxZoom) : zoom > 1.05f ? 1f : DoubleTapZoom;
            MoveTo(target, PictureFrame.ZoomAbout(offset, at, target / zoom));
        }

        void Dismiss()
        {
            isDismissed = true;
            Dismissed?.Invoke();
        }

        void MoveTo(float targetZoom, Vector2 targetOffset)
        {
            zoomGoal = targetZoom;
            offsetGoal = PictureFrame.Contain(targetOffset, Fitted * targetZoom, viewSize);
        }

        void Update()
        {
            if (View.rect.size != viewSize)
                Reset();
            if (fingers.Count > 0 || isDismissed || (zoom == zoomGoal && offset == offsetGoal))
                return;
            var delta = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            zoom = Motion.Spring(zoom, zoomGoal, ref zoomSpeed, SpringResponse, delta);
            offset.x = Motion.Spring(offset.x, offsetGoal.x, ref offsetSpeed.x, SpringResponse, delta);
            offset.y = Motion.Spring(offset.y, offsetGoal.y, ref offsetSpeed.y, SpringResponse, delta);
            if (Motion.IsSettled(zoom, zoomGoal, zoomSpeed, 0.001f) && Motion.IsSettled(offset.x, offsetGoal.x, offsetSpeed.x)
                && Motion.IsSettled(offset.y, offsetGoal.y, offsetSpeed.y))
                (zoom, zoomSpeed, offset, offsetSpeed) = (zoomGoal, 0f, offsetGoal, Vector2.zero);
            Place();
        }

        void Place()
        {
            var rect = picture.rectTransform;
            rect.sizeDelta = Fitted;
            rect.localScale = new Vector3(zoom, zoom, 1f);
            rect.anchoredPosition = offset;
        }

        /// <summary>The middle of the fingers, and how far apart they are.</summary>
        (Vector2 centre, float spread) Grip()
        {
            var centre = Vector2.zero;
            foreach (var finger in fingers.Values)
                centre += finger / fingers.Count;
            var spread = 0f;
            foreach (var finger in fingers.Values)
                spread += (finger - centre).magnitude;
            return (centre, spread);
        }

        Vector2 Locate(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(View, eventData.position, eventData.pressEventCamera, out var local);
            return local - View.rect.center;
        }
    }
}
