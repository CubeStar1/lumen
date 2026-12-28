using System;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Lays a plan's details over its picture, which fills the screen: on a panel beside the model on a wide screen, below it on an upright
    /// tablet, and on a phone on a sheet that can be pulled up over it.
    /// </summary>
    public sealed class DetailLayout : MonoBehaviour
    {
        enum Shape
        {
            Side,
            Stacked,
            Sheet,
        }

        const float WideScreen = 900f;
        const float PanelShare = 0.32f;
        const float MinPanel = 340f;
        const float MaxPanel = 400f;
        const float StackedStage = 0.54f;
        const float SheetStage = 0.5f;
        const float ChatStage = 0.37f;
        const float SheetOverlap = 14f;
        const float RaisedTop = 58f;
        const float SheetResponse = 0.4f;
        const float FlickSpeed = 500f;
        const float PhoneControls = 0.84f;

        /// <summary>Between the panel and the edges of the screen.</summary>
        const float Margin = 12f;
        const float SheetMargin = 8f;

        /// <summary>How far above the message box lists start to fade.</summary>
        const float DockFade = 6f;

        [Tooltip("The part of the picture that the panel leaves clear, with the controls around it.")]
        [SerializeField] RectTransform stage;

        [Tooltip("What stands in for the live picture in that part, under it.")]
        [SerializeField] RectTransform standIn;

        [Tooltip("The live picture, which fills the screen.")]
        [SerializeField] RectTransform picture;

        [SerializeField] RectTransform panel;
        [SerializeField] MomentumScroll[] lists;
        [SerializeField] RectTransform dock;
        [SerializeField] GameObject[] grabbers;
        [SerializeField] RectTransform[] stageControls;

        Canvas canvas;
        Vector2 size;

        /// <summary>How far the page is from the screen's edges, to keep to the safe area.</summary>
        (float left, float right, float top, float bottom) inset;

        Shape shape;
        float raised;
        float goal;
        float speed;
        float dragSpeed;
        bool isHeld;
        bool isChatting;
        float dockHeight;

        /// <summary>The parts have been arranged anew, for another shape of screen or for a conversation.</summary>
        public event Action Arranged;

        /// <summary>Whether the panel is a sheet over the model, as on a phone.</summary>
        public bool IsSheet => shape == Shape.Sheet;

        /// <summary>Gives the panel more of a phone's screen, for a conversation.</summary>
        public bool IsChatting
        {
            set
            {
                if (isChatting == value)
                    return;
                isChatting = value;
                Apply();
            }
        }

        float StageShare => isChatting ? ChatStage : SheetStage;

        float LoweredTop => size.y * StageShare - SheetOverlap;

        void Awake() => canvas = GetComponentInParent<Canvas>().rootCanvas;

        /// <summary>Puts a phone's sheet back down, so the model can be seen.</summary>
        public void LowerSheet() => goal = 0f;

        /// <summary>Pulls a phone's sheet all the way up, to make room for the keyboard.</summary>
        public void RaiseSheet() => goal = 1f;

        public void HoldSheet() => isHeld = shape == Shape.Sheet;

        public void DragSheet(float pixels)
        {
            if (!isHeld)
                return;
            var points = pixels / canvas.scaleFactor;
            dragSpeed = Mathf.Lerp(dragSpeed, points / Mathf.Max(Time.unscaledDeltaTime, 0.001f), 0.4f);
            raised = Mathf.Clamp01(raised + points / (LoweredTop - RaisedTop));
            PlaceSheet();
        }

        public void ReleaseSheet()
        {
            if (!isHeld)
                return;
            isHeld = false;
            goal = Mathf.Abs(dragSpeed) > FlickSpeed ? (dragSpeed > 0f ? 1f : 0f) : Mathf.Round(raised);
            speed = dragSpeed = 0f;
        }

        public void ToggleSheet()
        {
            if (shape == Shape.Sheet)
                goal = 1f - goal;
        }

        void Update()
        {
            if (((RectTransform)transform).rect.size != size)
                Apply();
            MakeRoomForDock();
            if (isHeld || raised == goal)
                return;
            raised = Motion.Spring(raised, goal, ref speed, SheetResponse, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f));
            if (Motion.IsSettled(raised, goal, speed, 0.001f))
                (raised, speed) = (goal, 0f);
            if (shape == Shape.Sheet)
                PlaceSheet();
        }

        void Apply()
        {
            Fill();
            size = ((RectTransform)transform).rect.size;
            shape = size.x >= WideScreen || size.x > size.y ? Shape.Side : Format.IsPhoneWidth(size.x) ? Shape.Sheet : Shape.Stacked;
            var isSheet = shape == Shape.Sheet;
            foreach (var grabber in grabbers)
                grabber.SetActive(isSheet);
            foreach (var control in stageControls)
                control.localScale = Vector3.one * (isSheet ? PhoneControls : 1f);
            if (shape == Shape.Side)
            {
                var width = Mathf.Clamp(size.x * PanelShare, MinPanel, MaxPanel);
                var right = Clear(Margin, inset.right);
                Place(0f, 0f, width + right, 0f);
                Divide(panel, size.x - width - right, Clear(Margin, inset.top), right, Clear(Margin, inset.bottom));
                Arranged?.Invoke();
                return;
            }
            var height = size.y * (isSheet ? StageShare : StackedStage);
            Place(0f, 0f, 0f, size.y - height);
            Divide(panel, Clear(Margin, inset.left), height, Clear(Margin, inset.right), Clear(Margin, inset.bottom));
            if (isSheet)
                PlaceSheet();
            Arranged?.Invoke();
        }

        /// <summary>Has the picture fill the screen, past the safe area that the page keeps to.</summary>
        void Fill()
        {
            var safe = (RectTransform)transform.parent;
            var screen = (RectTransform)canvas.transform;
            Vector2 min = safe.InverseTransformPoint(screen.TransformPoint(screen.rect.min));
            Vector2 max = safe.InverseTransformPoint(screen.TransformPoint(screen.rect.max));
            inset = (safe.rect.xMin - min.x, max.x - safe.rect.xMax, max.y - safe.rect.yMax, safe.rect.yMin - min.y);
            picture.offsetMin = new Vector2(-inset.left, -inset.bottom);
            picture.offsetMax = new Vector2(inset.right, inset.top);
        }

        /// <summary>How far into the page a margin from the screen's edge comes. On a phone the sheet goes past the safe area.</summary>
        static float Clear(float margin, float inset) => Mathf.Max(margin - inset, 0f);

        /// <summary>Lets the scrolling lists end clear of the message box, which they run under. It grows with what is typed.</summary>
        void MakeRoomForDock()
        {
            if (Mathf.Approximately(dockHeight, dock.rect.height))
                return;
            dockHeight = dock.rect.height;
            foreach (var list in lists)
            {
                list.EndInset = dockHeight;
                list.viewport.GetComponent<RectMask2D>().padding = new Vector4(0f, dockHeight - DockFade, 0f, 0f);
            }
        }

        void PlaceSheet() => Divide(panel, SheetMargin, Mathf.Lerp(LoweredTop, RaisedTop, raised), SheetMargin, SheetMargin - inset.bottom);

        void Place(float left, float top, float right, float bottom)
        {
            Divide(stage, left, top, right, bottom);
            Divide(standIn, left, top, right, bottom);
        }

        static void Divide(RectTransform part, float left, float top, float right, float bottom)
        {
            part.offsetMin = new Vector2(left, bottom);
            part.offsetMax = new Vector2(-right, -top);
        }
    }
}
