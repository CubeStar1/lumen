using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Data;
using FloorPlanViz.Model;
using FloorPlanViz.Rendering;
using FloorPlanViz.Stage;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// The live 3D model on a plan's page. One finger turns and tilts it, two fingers move closer or away, a tap picks a room and a double tap
    /// goes back to the whole model. In AR the camera's view of the room is in its place, and fingers move the model itself.
    /// </summary>
    [RequireComponent(typeof(RawImage), typeof(CanvasGroup), typeof(GlassBackdrop))]
    public sealed class PlanPreview : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler, IScrollHandler
    {
        const float DegreesPerPoint = 0.42f;
        const float TiltPerPoint = 0.24f;
        const float FadeSeconds = 0.3f;
        const float MaxPixels = 2200f;
        const float TapDistance = 12f;
        const float DoubleTapSeconds = 0.24f;
        const float WheelStep = 1.12f;

        [SerializeField] PlanStage stage;
        [SerializeField] PageStack stack;

        [Tooltip("The part of the page that nothing is in front of, which the model is framed in. The picture goes on behind the panel.")]
        [SerializeField] RectTransform clearArea;

        [Tooltip("Shows a photo in place of the model.")]
        [SerializeField] RawImage photo;
        [SerializeField] Material photoMaterial;

        readonly Dictionary<int, Vector2> fingers = new();
        RawImage image;
        GlassBackdrop glass;
        CanvasGroup group;
        Canvas canvas;
        BuildingGeometry wanted;
        BuildingGeometry prepared;
        Vector2 drawnSize;
        Rect drawnClear;
        Vector2 pressedAt;
        float speed;
        float? tapWaitsUntil;
        bool rises;
        bool keepsView;
        PhotoPrint print;
        bool isTap;
        bool isShown = true;
        float strength;

        /// <summary>A new model has been built and is about to be seen.</summary>
        public event Action Built;

        /// <summary>A room has been tapped, or somewhere outside them all.</summary>
        public event Action<(int level, RoomData room)?> Tapped;

        public event Action DoubleTapped;

        /// <summary>Whether the model is up and drawn, so whatever stands in for it can go.</summary>
        public bool IsReady => stage.HasModel && wanted == null && image.enabled;

        public FloorPlanModel Model => stage.Model;

        /// <summary>Whether it is moved in on a room.</summary>
        public bool HasRoom { get; private set; }

        /// <summary>Moves in on a room, or back to the whole model when there is none.</summary>
        public void Bring(int level, RoomData room)
        {
            HasRoom = room != null;
            stage.Camera.Drift = 0f;
            stage.ShowRoom(level, room);
        }

        /// <summary>Lays a compass around the model, or takes it away when there is no bearing.</summary>
        /// <param name="covered">How many points of the view are taken up by the controls below the model.</param>
        public void ShowCompass(float? top, Vector2 centre, float covered)
        {
            if (top is { } bearing)
                stage.ShowCompass(bearing, centre, covered / Mathf.Max(1f, clearArea.rect.height));
            else
                stage.HideCompass();
        }

        /// <summary>What takes the model in hand while it stands in the real room.</summary>
        public IModelHandling Handling { private get; set; }

        /// <summary>Has the picture drawn again after the stage has been in the room, or before it goes there.</summary>
        public void Renew() => drawnSize = Vector2.zero;

        /// <summary>Whether the glass over the picture is dark, as it is inside a room.</summary>
        public bool IsDark
        {
            set => glass.IsDark = value;
        }

        /// <summary>Whether a photo is to take the model's place, so that needn't be drawn.</summary>
        public bool IsCovered { private get; set; }

        /// <summary>Has a photo fill the picture, or takes it away when there is none.</summary>
        /// <param name="view">The view of the model it was made from, or null.</param>
        /// <param name="split">How much of it shows that view instead, from the left.</param>
        public void ShowPhoto(Texture taken, Texture view, float split)
        {
            var isShowing = taken != null;
            if (photo.enabled != isShowing)
                photo.canvasRenderer.SetAlpha(0f);
            photo.enabled = isShowing;
            if (!isShowing)
                return;
            var (width, height) = Pixels(Area.rect.size);
            photo.texture = print.Make(taken, view, split, width, height, Clear, out var isNew);
            if (isNew)
                glass.Refresh();
            photo.canvasRenderer.SetAlpha(Mathf.MoveTowards(photo.canvasRenderer.GetAlpha(), 1f, Time.unscaledDeltaTime / FadeSeconds));
        }

        /// <summary>Draws the model as in a portrait. False if it can't be done now.</summary>
        public bool Portray(RenderTexture film) => IsReady && stage.Portray(film);

        /// <summary>Has an arrow lead out of the main door, or takes it away when there is none.</summary>
        public void ShowDoor(int level, VastuEntrance door) => stage.ShowDoor(level, door);

        /// <summary>Where the front of the compass and the main door are on the screen; null for what isn't up.</summary>
        public (Vector3? ring, Vector3? door) Marks
        {
            get
            {
                Vector3? OnScreen(Vector2? spot) => spot is { } share ? Area.TransformPoint(Rect.NormalizedToPoint(Area.rect, share)) : null;
                var (ring, door) = isShown && IsReady ? stage.Marks : default;
                return (OnScreen(ring), OnScreen(door));
            }
        }

        /// <summary>Takes a picture of just what is in view, as a JPEG of about this many pixels.</summary>
        public Awaitable<byte[]> Capture(int pixels, CancellationToken cancellation) => stage.Capture(pixels, cancellation);

        /// <summary>Lights the model by the sun of a day, where it stands now.</summary>
        /// <param name="covered">How many points of the view are taken up by the controls below the model.</param>
        public void ShowSun(SunReport report, SunPoint now, float covered) =>
            stage.ShowSun(report, now, covered / Mathf.Max(1f, clearArea.rect.height));

        public void MoveSun(SunPoint now) => stage.MoveSun(now);

        public void HideSun() => stage.HideSun();

        /// <summary>Draws a room of the model as it looks with the sun at a point.</summary>
        public void PictureRoom(int level, RoomData room, SunPoint sun, RenderTexture film) => stage.PictureRoom(level, room, sun, film);

        public void ShowWhole()
        {
            if (stage.ShowsRoom)
                Handling.Straighten();
            else
                stage.ResetView();
        }

        RectTransform Area => (RectTransform)transform;

        void Awake()
        {
            image = GetComponent<RawImage>();
            glass = GetComponent<GlassBackdrop>();
            group = GetComponent<CanvasGroup>();
            canvas = GetComponentInParent<Canvas>().rootCanvas;
            print = new PhotoPrint(photoMaterial);
            photo.enabled = false;
        }

        void OnDestroy() => print?.Dispose();

        void OnDisable() => LetGo();

        void LetGo()
        {
            fingers.Clear();
            tapWaitsUntil = null;
        }

        /// <summary>
        /// Shows this plan's model once the page has stopped moving, as building it takes a few frames' time. It builds itself up if
        /// <paramref name="makesEntrance"/>; it shouldn't where a picture of it is already on the page.
        /// </summary>
        public void Show(BuildingGeometry geometry, bool makesEntrance)
        {
            (rises, keepsView) = (makesEntrance, false);
            wanted = geometry;
            image.enabled = false;
            strength = group.alpha = 0f;
        }

        /// <summary>Puts a changed version of the model in place of the one that is up, seen from the same side.</summary>
        public void Replace(BuildingGeometry geometry)
        {
            if (!IsReady)
            {
                Show(geometry, makesEntrance: false);
                return;
            }
            (rises, keepsView) = (false, true);
            wanted = geometry;
        }

        /// <summary>Puts the model on or off the page. While it is off, nothing is spent on drawing it, and glass shows the sky.</summary>
        public void SetShown(bool shown)
        {
            if (!shown)
                LetGo();
            isShown = group.blocksRaycasts = shown;
            stage.IsPaused = !shown;
        }

        void Update()
        {
            if (isShown && wanted != null && prepared != wanted && !stack.IsMoving)
                Begin();
            var isThroughRoom = stage.ShowsRoom;
            var isSeen = isShown && !IsCovered && image.enabled && !isThroughRoom;
            glass.Source = photo.enabled ? photo.texture : isSeen ? image.texture : isThroughRoom ? ViewCopy.Picture : StageSky.Studio;
            glass.IsBusy = isThroughRoom && !photo.enabled;
            glass.IsLive = (isSeen && !stack.IsMoving) || (isThroughRoom && !photo.enabled);
            if (image.enabled && !stack.IsMoving)
                strength = Mathf.MoveTowards(strength, 1f, Time.unscaledDeltaTime / FadeSeconds);
            // While the page moves, the window it is in shows the last picture of the model.
            group.alpha = isSeen && !stack.IsMoving ? strength : 0f;
            if (!image.enabled || !isShown)
                return;
            var isPaused = stack.IsMoving || IsCovered;
            stage.IsPaused = isPaused;
            if (Area.rect.size != drawnSize || Clear != drawnClear)
            {
                var (width, height) = Pixels();
                stage.SizePreview(width, height, drawnClear);
                Take();
            }
            if (tapWaitsUntil < Time.unscaledTime)
            {
                tapWaitsUntil = null;
                Tapped?.Invoke(stage.RoomAt(Rect.PointToNormalized(Area.rect, pressedAt)));
            }
        }

        /// <summary>Puts up the model that is wanted. A new one is built out of sight first; a change to the one that is up is made at once.</summary>
        async void Begin()
        {
            var subject = prepared = wanted;
            var isBuilt = keepsView || await stage.PrepareAsync(subject);
            if (prepared == subject)
                prepared = null;
            if (this == null || !isBuilt || wanted != subject || stack.IsMoving || !isShown)
                return;
            var (width, height) = Pixels();
            stage.ShowPreview(wanted, width, height, drawnClear, rises, keepsView);
            Take();
            image.enabled = true;
            wanted = null;
            HasRoom = false;
            Built?.Invoke();
        }

        void Take() => image.texture = stage.Preview;

        /// <summary>The part of the picture that is clear, as shares of its size.</summary>
        public Rect Clear
        {
            get
            {
                var clear = clearArea.rect;
                Vector2 min = Area.InverseTransformPoint(clearArea.TransformPoint(clear.min));
                Vector2 max = Area.InverseTransformPoint(clearArea.TransformPoint(clear.max));
                (min, max) = (Rect.PointToNormalized(Area.rect, min), Rect.PointToNormalized(Area.rect, max));
                return Rect.MinMaxRect(Round(min.x), Round(min.y), Round(max.x), Round(max.y));
            }
        }

        /// <summary>Steady while the page slides, whose place is never quite the same.</summary>
        static float Round(float share) => Mathf.Round(share * 1000f) / 1000f;

        (int width, int height) Pixels()
        {
            (drawnSize, drawnClear) = (Area.rect.size, Clear);
            return Pixels(drawnSize);
        }

        (int width, int height) Pixels(Vector2 points)
        {
            var size = points * canvas.scaleFactor;
            var fit = Mathf.Min(1f, MaxPixels / Mathf.Max(size.x, size.y, 1f));
            return (Mathf.Max(16, Mathf.RoundToInt(size.x * fit)), Mathf.Max(16, Mathf.RoundToInt(size.y * fit)));
        }

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            var at = Locate(eventData);
            fingers[eventData.pointerId] = at;
            isTap = fingers.Count == 1;
            speed = 0f;
            if (isTap && tapWaitsUntil != null && (at - pressedAt).magnitude < TapDistance * 3f)
            {
                tapWaitsUntil = null;
                isTap = false;
                DoubleTapped?.Invoke();
            }
            pressedAt = at;
            stage.Camera.Drift = 0f;
            if (stage.ShowsRoom && fingers.Count == 1)
                Handling.Take(stage.RoomAt(Rect.PointToNormalized(Area.rect, at)) != null);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!fingers.TryGetValue(eventData.pointerId, out var before))
                return;
            var at = Locate(eventData);
            isTap &= (at - pressedAt).magnitude < TapDistance;
            var spread = Spread();
            var slant = Slant();
            fingers[eventData.pointerId] = at;
            if (isTap)
                return;
            if (stage.ShowsRoom)
            {
                if (fingers.Count == 1)
                    Handling.Drag(Area.TransformPoint(before), Area.TransformPoint(at));
                else if (spread > 1f)
                    Handling.Pinch(Spread() / spread, Mathf.DeltaAngle(Slant(), slant));
                return;
            }
            if (fingers.Count > 1)
            {
                if (spread > 1f)
                    stage.Camera.Approach(Spread() / spread);
                return;
            }
            var moved = at - before;
            stage.Camera.Turn(moved.x * DegreesPerPoint);
            stage.Camera.Tilt(-moved.y * TiltPerPoint);
            speed = Mathf.Lerp(speed, moved.x * DegreesPerPoint / Mathf.Max(Time.unscaledDeltaTime, 0.001f), 0.4f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!fingers.Remove(eventData.pointerId) || fingers.Count > 0)
                return;
            if (stage.ShowsRoom)
                Handling.Let();
            if (isTap)
                tapWaitsUntil = Time.unscaledTime + DoubleTapSeconds;
            else
                stage.Camera.Fling(speed);
        }

        public void OnScroll(PointerEventData eventData)
        {
            var turns = Mathf.Clamp(eventData.scrollDelta.y, -1f, 1f);
            if (stage.ShowsRoom)
            {
                Handling.Scroll(turns);
                return;
            }
            stage.Camera.Drift = 0f;
            stage.Camera.Approach(Mathf.Pow(WheelStep, turns));
        }

        /// <summary>How far apart the fingers are.</summary>
        float Spread()
        {
            var centre = fingers.Values.Aggregate(Vector2.zero, (sum, finger) => sum + finger) / fingers.Count;
            return fingers.Values.Sum(finger => (finger - centre).magnitude);
        }

        /// <summary>Which way the line between two fingers lies, in degrees.</summary>
        float Slant()
        {
            if (fingers.Count != 2)
                return 0f;
            var across = fingers.OrderBy(f => f.Key).Select(f => f.Value).ToArray();
            return Mathf.Atan2(across[1].y - across[0].y, across[1].x - across[0].x) * Mathf.Rad2Deg;
        }

        Vector2 Locate(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, eventData.position, eventData.pressEventCamera, out var local);
            return local;
        }
    }
}
