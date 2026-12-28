using System;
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

    /// <summary>The top of a plan's page: what is being looked at, the whole home or one place in it, and tabs for how.</summary>
    public sealed class PlanHeader : MonoBehaviour
    {
        static readonly string[] Tabs = { "Overview", "Sunlight", "Vastu", "Renders" };
        static readonly string[] TabIcons = { Icons.Home, Icons.Sun, Icons.Explore, Icons.Camera };

        [Header("The whole home")]
        [SerializeField] GameObject home;
        [SerializeField] TMP_Text homeName;
        [SerializeField] TMP_Text homeSize;
        [SerializeField] Button moreButton;
        [SerializeField] Button versionButton;
        [SerializeField] TMP_Text versionText;

        [Header("One place in it")]
        [SerializeField] GameObject place;
        [SerializeField] Button backButton;
        [SerializeField] TMP_Text backText;
        [SerializeField] Image badge;
        [SerializeField] TMP_Text badgeIcon;
        [SerializeField] TMP_Text placeName;
        [SerializeField] TMP_Text placeDetail;
        [SerializeField] GameObject steps;
        [SerializeField] Button previousButton;
        [SerializeField] Button nextButton;

        [SerializeField] SegmentedControl tabs;

        public event Action<PlanTab> TabPicked;
        public event Action<RectTransform> MoreRequested;
        public event Action VersionsRequested;

        /// <summary>Back from a place to the whole home.</summary>
        public event Action BackRequested;

        /// <summary>The next room is wanted, or the one before.</summary>
        public event Action<int> StepRequested;

        void Awake()
        {
            tabs.SetSegments(Tabs, 0, TabIcons);
            tabs.Changed += tab => TabPicked?.Invoke((PlanTab)tab);
            moreButton.onClick.AddListener(() => MoreRequested?.Invoke((RectTransform)moreButton.transform));
            versionButton.onClick.AddListener(() => VersionsRequested?.Invoke());
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            previousButton.onClick.AddListener(() => StepRequested?.Invoke(-1));
            nextButton.onClick.AddListener(() => StepRequested?.Invoke(1));
        }

        public void SetName(string name) => homeName.text = backText.text = name;

        /// <param name="version">The version of the plan on show, or null while it isn't kept anywhere.</param>
        public void SetHome(string name, string size, int? version)
        {
            SetName(name);
            homeSize.text = size;
            moreButton.gameObject.SetActive(version != null);
            versionButton.gameObject.SetActive(version != null);
            versionText.text = $"Version {version}";
        }

        public void MarkTab(PlanTab tab) => tabs.Select((int)tab);

        public void ShowHome()
        {
            home.SetActive(true);
            place.SetActive(false);
        }

        /// <param name="canStep">Whether there are others to go on to.</param>
        public void ShowPlace(string icon, Color colour, string name, string detail, bool canStep)
        {
            home.SetActive(false);
            place.SetActive(true);
            badge.color = colour;
            badgeIcon.text = icon;
            placeName.text = name;
            placeDetail.text = detail;
            steps.SetActive(canStep);
        }
    }
}
