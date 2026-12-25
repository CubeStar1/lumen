using System;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Divides a plan's page between the model and its details: side by side on a wide screen, one above the other on an upright tablet, and
    /// on a phone with the details on a sheet that can be pulled up over the model.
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
        const float MinPanel = 320f;
        const float MaxPanel = 400f;
        const float StackedStage = 0.54f;
        const float SheetStage = 0.5f;
        const float ChatStage = 0.37f;
        const float SheetOverlap = 22f;
        const float RaisedTop = 58f;
        const float HeaderHeight = 84f;
        const float ActionsHeight = 62f;
        const float SheetResponse = 0.4f;
        const float FlickSpeed = 500f;
        const float PhoneControls = 0.84f;

        /// <summary>How far the panel's surface runs past the safe area, to the screen's edges.</summary>
        const float Overhang = 200f;

        [SerializeField] RectTransform stage;
        [SerializeField] RectTransform panel;
        [SerializeField] RectTransform[] bodies;
        [SerializeField] RectTransform overviewBody;
        [SerializeField] RectTransform dock;
        [SerializeField] GameObject[] grabbers;
        [SerializeField] RectTransform[] backings;
        [SerializeField] RectTransform[] stageControls;

        Canvas canvas;
        Vector2 size;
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
            size = ((RectTransform)transform).rect.size;
            shape = size.x >= WideScreen || size.x > size.y ? Shape.Side : Format.IsPhoneWidth(size.x) ? Shape.Sheet : Shape.Stacked;
            var isSheet = shape == Shape.Sheet;
            foreach (var grabber in grabbers)
                grabber.SetActive(isSheet);
            foreach (var control in stageControls)
                control.localScale = Vector3.one * (isSheet ? PhoneControls : 1f);
            foreach (var backing in backings)
            {
                backing.offsetMin = new Vector2(shape == Shape.Stacked ? -Overhang : 0f, -Overhang);
                backing.offsetMax = shape switch
                {
                    Shape.Side => new Vector2(Overhang, Overhang),
                    Shape.Stacked => new Vector2(Overhang, 0f),
                    _ => Vector2.zero,
                };
            }
            overviewBody.offsetMax = new Vector2(0f, -HeaderHeight - ActionsHeight);

            if (shape == Shape.Side)
            {
                var width = Mathf.Clamp(size.x * PanelShare, MinPanel, MaxPanel);
                Divide(stage, 0f, 0f, width, 0f);
                Divide(panel, size.x - width, 0f, 0f, 0f);
                Arranged?.Invoke();
                return;
            }
            var height = size.y * (isSheet ? StageShare : StackedStage);
            Divide(stage, 0f, 0f, 0f, size.y - height);
            Divide(panel, 0f, height, 0f, 0f);
            if (isSheet)
                PlaceSheet();
            Arranged?.Invoke();
        }

        /// <summary>Ends the scrolling lists where the message box begins. It grows with what is typed.</summary>
        void MakeRoomForDock()
        {
            if (Mathf.Approximately(dockHeight, dock.rect.height))
                return;
            dockHeight = dock.rect.height;
            foreach (var body in bodies)
                body.offsetMin = new Vector2(0f, dockHeight);
        }

        void PlaceSheet() => Divide(panel, 0f, Mathf.Lerp(LoweredTop, RaisedTop, raised), 0f, 0f);

        static void Divide(RectTransform part, float left, float top, float right, float bottom)
        {
            part.offsetMin = new Vector2(left, bottom);
            part.offsetMax = new Vector2(-right, -top);
        }
    }
}
