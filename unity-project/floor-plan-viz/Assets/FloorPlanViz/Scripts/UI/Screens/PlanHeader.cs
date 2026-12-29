using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The ways a plan, or one of its rooms, can be looked at.</summary>
    public enum PlanTab
    {
        Overview,
        Sunlight,
        Vastu,
        Renders,
    }

    /// <summary>
    /// The top of the panel on a plan's page: the open tab's name with a few facts, or a place in the home with the way back to the tab. On a
    /// phone, which has no room for it above the picture, the plan's own name takes the place of the tab's.
    /// </summary>
    public sealed class PlanHeader : MonoBehaviour
    {
        const float TitleTop = 15f;
        const float FactsTop = 65f;

        /// <summary>From the foot of a cover up to the title on it, and down to the facts under it.</summary>
        const float TitleOverCover = 48f;
        const float FactsUnderCover = 6f;

        /// <summary>How much of a panel the title and the facts take up, and what they add to a cover.</summary>
        public const float Height = 116f;
        public const float UnderCover = FactsUnderCover + Height - FactsTop;

        const float MoveResponse = 0.38f;

        static readonly string[] Tabs = { "Overview", "Sunlight", "Vastu", "Renders" };
        static readonly string[] TabIcons = { Icons.Home, Icons.Sun, Icons.Explore, Icons.Camera };

        [Header("The whole home")]
        [SerializeField] GameObject home;
        [SerializeField] RectTransform titleLine;
        [SerializeField] Button titleButton;
        [SerializeField] TMP_Text titleText;
        [SerializeField] GameObject titleArrow;
        [SerializeField] FactStrip homeFacts;
        [SerializeField] Button coverButton;
        [SerializeField] TMP_Text coverText;

        [Tooltip("Shows that the panel can be opened up, or folded.")]
        [SerializeField] RectTransform foldMark;

        [Header("One place in it")]
        [SerializeField] GameObject place;
        [SerializeField] Button backButton;
        [SerializeField] Image badge;
        [SerializeField] TMP_Text badgeIcon;
        [SerializeField] TMP_Text placeName;
        [SerializeField] FactStrip placeFacts;
        [SerializeField] GameObject steps;
        [SerializeField] Button previousButton;
        [SerializeField] Button nextButton;

        [SerializeField] SegmentedControl tabs;

        PlanTab tab;
        string planName;
        bool hasMenu;
        bool isSheet;
        float cover;
        float raised;
        float speed;
        float placed = -1f;

        public event Action<PlanTab> TabPicked;

        /// <summary>What can be done with the plan is wanted, beside its name.</summary>
        public event Action<RectTransform> MenuRequested;

        /// <summary>The picture on the cover has been followed.</summary>
        public event Action CoverFollowed;

        /// <summary>Back from a place to the whole home.</summary>
        public event Action BackRequested;

        /// <summary>The next room is wanted, or the one before.</summary>
        public event Action<int> StepRequested;

        void Awake()
        {
            tabs.SetSegments(Tabs, 0, TabIcons);
            tabs.Changed += picked => TabPicked?.Invoke((PlanTab)picked);
            titleButton.onClick.AddListener(() => MenuRequested?.Invoke((RectTransform)titleArrow.transform));
            coverButton.onClick.AddListener(() => CoverFollowed?.Invoke());
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            previousButton.onClick.AddListener(() => StepRequested?.Invoke(-1));
            nextButton.onClick.AddListener(() => StepRequested?.Invoke(1));
        }

        /// <param name="menu">Whether there is anything to be done with the plan yet.</param>
        public void SetPlan(string name, bool menu)
        {
            (planName, hasMenu) = (name, menu);
            Title();
        }

        /// <param name="sheet">Whether the panel is a phone's sheet.</param>
        /// <param name="coverHeight">How tall the picture at the top of the first tab is, or 0 for none.</param>
        /// <param name="folds">Whether the panel is a card that folds up to just this header.</param>
        public void Arrange(bool sheet, float coverHeight, bool folds)
        {
            foldMark.gameObject.SetActive(folds);
            (isSheet, cover) = (sheet, coverHeight);
            placed = -1f;
            Title();
        }

        /// <summary>How far a panel that folds is open, from 0 to 1.</summary>
        public float Unfolded
        {
            set => foldMark.localRotation = Quaternion.Euler(0f, 0f, 180f * value);
        }

        public void MarkTab(PlanTab open)
        {
            tab = open;
            tabs.Select((int)open);
            Title();
        }

        /// <summary>What the button on the cover leads on to.</summary>
        public string CoverLink
        {
            set => coverText.text = value;
        }

        void Title()
        {
            titleText.text = isSheet ? planName : Tabs[(int)tab];
            var opens = isSheet && hasMenu;
            titleArrow.SetActive(opens);
            // Without anything to open, a tap goes on to the sheet's handle beneath.
            titleButton.enabled = opens;
        }

        public void ShowHome(IReadOnlyList<Fact> facts)
        {
            home.SetActive(true);
            place.SetActive(false);
            homeFacts.Show(facts);
        }

        /// <param name="canStep">Whether there are others to go on to.</param>
        public void ShowPlace(PlaceLook look, IReadOnlyList<Fact> facts, bool canStep)
        {
            home.SetActive(false);
            place.SetActive(true);
            badge.color = look.Colour;
            badgeIcon.text = look.Icon;
            placeName.text = look.Name;
            placeFacts.Show(facts);
            steps.SetActive(canStep);
        }

        /// <summary>Has the title glide between the foot of the cover and the top of the panel as tabs change.</summary>
        void Update()
        {
            var goal = tab == PlanTab.Overview && cover > 0f ? 1f : 0f;
            coverButton.gameObject.SetActive(goal > 0f);
            if (placed < 0f || !home.activeInHierarchy)
                (raised, speed) = (goal, 0f);
            else if (raised != goal)
                raised = Motion.Spring(raised, goal, ref speed, MoveResponse, Mathf.Min(Time.unscaledDeltaTime, 1f / 30f));
            if (Motion.IsSettled(raised, goal, speed, 0.001f))
                (raised, speed) = (goal, 0f);
            if (placed == raised)
                return;
            placed = raised;
            titleLine.anchoredPosition = Vector2.down * Mathf.LerpUnclamped(TitleTop, cover - TitleOverCover, raised);
            ((RectTransform)homeFacts.transform).anchoredPosition = Vector2.down * Mathf.LerpUnclamped(FactsTop, cover + FactsUnderCover, raised);
        }
    }
}
