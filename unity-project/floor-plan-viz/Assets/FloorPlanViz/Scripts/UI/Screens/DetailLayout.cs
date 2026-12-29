using System;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Lays a plan's details over its picture, which fills the screen: beside the model on a wide screen, below it on an upright tablet, and on
    /// a phone on a sheet that can be pulled up over it. The tabs, the panel and the message box are sheets of glass of their own, one under the
    /// other. On a phone the tabs are at the foot, in place of the message box, which comes up for a conversation. In AR they are there on any
    /// screen, within reach of the thumbs that hold it, and the panel is folded up to its header to leave the room in view.
    /// </summary>
    public sealed class DetailLayout : MonoBehaviour
    {
        readonly struct Margins
        {
            public readonly float Left;
            public readonly float Right;
            public readonly float Top;
            public readonly float Bottom;

            public Margins(float left, float right, float top, float bottom) => (Left, Right, Top, Bottom) = (left, right, top, bottom);
        }

        enum Shape
        {
            Side,
            Stacked,
            Sheet,

            /// <summary>A card in the corner that folds open, in AR.</summary>
            Card,
        }

        const float WideScreen = 900f;
        const float PanelShare = 0.32f;
        const float MinPanel = 340f;
        public const float MaxPanel = 400f;
        const float StackedStage = 0.54f;
        const float SheetStage = 0.485f;
        const float ChatStage = 0.37f;
        const float SheetOverlap = 14f;
        const float RaisedTop = 58f;
        const float SheetResponse = 0.4f;
        const float FlickSpeed = 500f;
        const float PhoneControls = 0.84f;

        /// <summary>Between the panel and the edges of the screen.</summary>
        const float Margin = 12f;
        const float SheetMargin = 8f;

        const float FootMargin = 14f;

        /// <summary>How far what is at the foot of a phone keeps from the edge of a screen with round corners.</summary>
        const float FootClearance = 20f;

        /// <summary>Between one sheet of glass and the next.</summary>
        const float Gap = 8f;

        public const float TabsHeight = 60f;

        /// <summary>The margins of a card, the same as those of the controls beside it.</summary>
        const float CardMargin = 16f;
        const float CardTabs = 380f;

        /// <summary>How tall a bar at the foot of the picture is, and how far it is above that foot.</summary>
        const float FootBar = 60f;
        const float FootBarOffset = 34f;

        [Tooltip("The part of the picture that the panel leaves clear, with the controls around it.")]
        [SerializeField] RectTransform stage;

        [Tooltip("What stands in for the live picture in that part, under it.")]
        [SerializeField] RectTransform standIn;

        [Tooltip("The live picture, which fills the screen.")]
        [SerializeField] RectTransform picture;

        [SerializeField] RectTransform panel;
        [SerializeField] RectTransform tabs;

        [Tooltip("The message box.")]
        [SerializeField] RectTransform dock;

        [Tooltip("What opens a conversation on a phone, beside the tabs.")]
        [SerializeField] RectTransform talkButton;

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
        bool isInAr;
        bool isAsking;
        float dockHeight;

        /// <summary>The margins around the tabs, the panel and the message box.</summary>
        Margins column;

        /// <summary>The parts have been arranged anew, for another shape of screen or for a conversation.</summary>
        public event Action Arranged;

        /// <summary>Whether the panel is a sheet over the model, as on a phone.</summary>
        public bool IsSheet => shape == Shape.Sheet;

        /// <summary>Whether the panel is a card that folds.</summary>
        public bool IsCard => shape == Shape.Card;

        /// <summary>How far a sheet is pulled up or a card is open, from 0 to 1.</summary>
        public float Raised => raised;

        /// <summary>Whether the page lies over the camera's view of the room.</summary>
        public bool IsInAr
        {
            set
            {
                if (isInAr == value)
                    return;
                isInAr = value;
                raised = goal = speed = 0f;
                Apply();
            }
        }

        /// <summary>Whether the panel has a question that is to be seen, along with the model.</summary>
        public bool IsAsking
        {
            set
            {
                if (isAsking == value)
                    return;
                isAsking = value;
                if (IsCard)
                    goal = value ? 1f : 0f;
                Apply();
            }
        }

        /// <summary>Gives the panel more of a phone's screen, for a conversation.</summary>
        public bool IsChatting
        {
            set
            {
                if (isChatting == value)
                    return;
                isChatting = value;
                if (IsCard)
                    raised = goal = speed = 0f;
                Apply();
            }
        }

        float StageShare => isChatting ? ChatStage : SheetStage;

        /// <summary>Whether a phone's sheet shows only its header while it is down, as the room matters more.</summary>
        bool IsPeeking => isInAr && !isChatting && !isAsking;

        float LoweredTop => IsPeeking ? size.y - column.Bottom - TabsHeight - Gap - PlanHeader.Height : size.y * StageShare - SheetOverlap;

        /// <summary>Whether the tabs are at the foot of the page.</summary>
        bool HasTabsBelow => shape is Shape.Sheet or Shape.Card;

        /// <summary>Whether the panel can be pulled or folded. A card stays open for a conversation, which takes room to read.</summary>
        bool CanFold => HasTabsBelow && !(IsCard && isChatting);

        /// <summary>How far the panel's edge goes from its lowest to its highest, up being positive.</summary>
        float Travel => shape == Shape.Sheet ? LoweredTop - RaisedTop : PlanHeader.Height - CardHeight(1f);

        void Awake() => canvas = GetComponentInParent<Canvas>().rootCanvas;

        /// <summary>Puts a phone's sheet back down, so the model can be seen.</summary>
        public void LowerSheet() => goal = 0f;

        /// <summary>Pulls a phone's sheet all the way up, to make room for the keyboard.</summary>
        public void RaiseSheet()
        {
            if (!IsCard || CanFold)
                goal = 1f;
        }

        public void HoldSheet() => isHeld = CanFold;

        public void DragSheet(float pixels)
        {
            if (!isHeld)
                return;
            var travel = Travel;
            var points = pixels / canvas.scaleFactor * Mathf.Sign(travel);
            dragSpeed = Mathf.Lerp(dragSpeed, points / Mathf.Max(Time.unscaledDeltaTime, 0.001f), 0.4f);
            raised = Mathf.Clamp01(raised + points / Mathf.Max(Mathf.Abs(travel), 1f));
            PlacePanel();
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
            if (CanFold)
                goal = 1f - goal;
        }

        void Update()
        {
            if (((RectTransform)transform).rect.size != size)
                Apply();
            if (!Mathf.Approximately(dockHeight, dock.rect.height))
                PlacePanel();
            if (isHeld || raised == goal)
                return;
            raised = Motion.Spring(raised, goal, ref speed, SheetResponse, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f));
            if (Motion.IsSettled(raised, goal, speed, 0.001f))
                (raised, speed) = (goal, 0f);
            if (HasTabsBelow)
                PlacePanel();
        }

        void Apply()
        {
            Fill();
            size = ((RectTransform)transform).rect.size;
            var isPhone = Format.IsPhoneWidth(size.x);
            shape = isInAr ? isPhone ? Shape.Sheet : Shape.Card : size.x >= WideScreen || size.x > size.y ? Shape.Side : isPhone ? Shape.Sheet : Shape.Stacked;
            var isSheet = shape == Shape.Sheet;
            foreach (var grabber in grabbers)
                grabber.SetActive(isSheet);
            foreach (var control in stageControls)
                control.localScale = Vector3.one * (isSheet ? PhoneControls : 1f);
            tabs.gameObject.SetActive(!isSheet || !isChatting);
            talkButton.gameObject.SetActive(HasTabsBelow && !isChatting);
            dock.gameObject.SetActive(!HasTabsBelow || isChatting);
            if (IsCard)
                PlaceCard();
            else if (shape == Shape.Side)
            {
                var width = Mathf.Clamp(size.x * PanelShare, MinPanel, MaxPanel);
                var right = Clear(Margin, inset.right);
                var top = Clear(Margin, inset.top);
                PlaceStage(top, width + right, 0f);
                column = new Margins(size.x - width - right, right, top, Clear(Margin, inset.bottom));
            }
            else
            {
                column = isSheet
                    ? new Margins(SheetMargin, SheetMargin, 0f, Mathf.Max(SheetMargin, Mathf.Min(inset.bottom, FootClearance)) - inset.bottom)
                    : new Margins(Clear(Margin, inset.left), Clear(Margin, inset.right), size.y * StackedStage, Clear(Margin, inset.bottom));
                PlaceStage(0f, 0f, size.y - (isSheet ? LoweredTop + SheetOverlap : size.y * StackedStage));
            }
            PlaceBars();
            PlacePanel();
            Arranged?.Invoke();
        }

        /// <summary>
        /// Leaves the whole picture clear but for the bars at its foot, with the panel in its top corner. A conversation has all of that side, with the
        /// message box under it.
        /// </summary>
        void PlaceCard()
        {
            var (top, foot) = (Clear(Margin, inset.top), Clear(CardMargin, inset.bottom));
            var width = Mathf.Clamp(size.x * PanelShare, MinPanel, MaxPanel);
            var right = Clear(CardMargin, inset.right);
            column = new Margins(size.x - width - right, right, top, foot);
            PlaceStage(top, isChatting ? width + right : 0f, foot + TabsHeight + Gap - FootBarOffset);
        }

        /// <summary>How tall a card is when it is open this far.</summary>
        float CardHeight(float open)
        {
            var under = column.Bottom + TabsHeight + Gap + FootBar + Gap;
            return Mathf.Lerp(PlanHeader.Height, size.y - column.Top - TabsHeight - Gap - under, open);
        }

        void PlaceBars()
        {
            if (IsCard)
            {
                var clear = isChatting ? column.Left : size.x;
                var side = (clear - CardTabs - (isChatting ? 0f : Gap + TabsHeight)) / 2f;
                Span(tabs, side, size.x - side - CardTabs, 0f, column.Bottom, TabsHeight);
                Span(dock, column.Left, column.Right, 0f, column.Bottom, dock.sizeDelta.y);
                talkButton.anchoredPosition = new Vector2(-side, column.Bottom);
                return;
            }
            if (shape != Shape.Sheet)
            {
                Span(tabs, column.Left, column.Right, 1f, -column.Top, TabsHeight);
                Span(dock, column.Left, column.Right, 0f, column.Bottom, dock.sizeDelta.y);
                return;
            }
            Span(tabs, FootMargin, FootMargin + TabsHeight + Gap, 0f, column.Bottom, TabsHeight);
            Span(dock, FootMargin, FootMargin, 0f, column.Bottom, dock.sizeDelta.y);
            talkButton.anchoredPosition = new Vector2(-FootMargin, column.Bottom);
        }

        /// <summary>Fits the panel in between the tabs and the message box, which grows with what is typed.</summary>
        void PlacePanel()
        {
            dockHeight = dock.rect.height;
            if (IsCard && isChatting)
            {
                Divide(panel, column.Left, column.Top, column.Right, column.Bottom + dockHeight + Gap);
                return;
            }
            if (IsCard)
            {
                var height = CardHeight(raised);
                var over = column.Top + TabsHeight + Gap;
                Divide(panel, column.Left, over, column.Right, size.y - over - height);
                return;
            }
            var isSheet = shape == Shape.Sheet;
            var top = isSheet ? Mathf.Lerp(LoweredTop, RaisedTop, raised) : column.Top + TabsHeight + Gap;
            Divide(panel, column.Left, top, column.Right, column.Bottom + (dock.gameObject.activeSelf ? dockHeight : TabsHeight) + Gap);
        }

        /// <summary>Has the picture fill the screen, past the safe area that the page keeps to.</summary>
        void Fill()
        {
            var safe = (RectTransform)transform.parent;
            var screen = (RectTransform)canvas.transform;
            Vector2 min = safe.InverseTransformPoint(screen.TransformPoint(screen.rect.min));
            Vector2 max = safe.InverseTransformPoint(screen.TransformPoint(screen.rect.max));
            inset = (safe.rect.xMin - min.x, max.x - safe.rect.xMax, max.y - safe.rect.yMax, safe.rect.yMin - min.y);
            Divide(picture, -inset.left, -inset.top, -inset.right, -inset.bottom);
        }

        /// <summary>How far into the page a margin from the screen's edge comes. On a phone the sheet goes past the safe area.</summary>
        static float Clear(float margin, float inset) => Mathf.Max(margin - inset, 0f);

        void PlaceStage(float top, float right, float bottom)
        {
            Divide(stage, 0f, top, right, bottom);
            Divide(standIn, 0f, top, right, bottom);
        }

        /// <summary>Stretches a bar between two margins, at the top of the page or at its foot.</summary>
        /// <param name="edge">1 for the top and 0 for the foot.</param>
        static void Span(RectTransform bar, float left, float right, float edge, float offset, float height)
        {
            (bar.anchorMin, bar.anchorMax, bar.pivot) = (new Vector2(0f, edge), new Vector2(1f, edge), new Vector2(0.5f, edge));
            bar.sizeDelta = new Vector2(-left - right, height);
            bar.anchoredPosition = new Vector2((left - right) / 2f, offset);
        }

        static void Divide(RectTransform part, float left, float top, float right, float bottom)
        {
            part.offsetMin = new Vector2(left, bottom);
            part.offsetMax = new Vector2(-right, -top);
        }
    }
}
