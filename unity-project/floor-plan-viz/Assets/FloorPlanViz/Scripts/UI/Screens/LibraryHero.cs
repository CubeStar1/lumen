using System;
using FloorPlanViz.Data;
using FloorPlanViz.Stage;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The top of the home page: the plan that was worked on last, in warm sunlight, with the way back into it.</summary>
    public sealed class LibraryHero : MonoBehaviour, IPageSource
    {
        const float TabletHeight = 462f;
        const float PhoneHeight = 456f;
        const float BareHeight = 76f;

        /// <summary>A portrait's width for each unit of its height.</summary>
        const float PortraitAspect = PortraitStore.Width / (float)PortraitStore.Height;

        const float TabletPortrait = 540f;
        const float TabletMiddle = 0.68f;
        const float PhonePortrait = 334f;
        const float PhoneTop = 40f;

        [SerializeField] Graphic sky;
        [SerializeField] HomePicture picture;
        [SerializeField] GameObject fade;
        [SerializeField] LayoutElement space;
        [SerializeField] TMP_Text title;
        [SerializeField] RectTransform copy;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] Button openButton;
        [SerializeField] TMP_Text openText;
        [SerializeField] Button arButton;

        PlanSummary plan;
        float width;

        public event Action<PlanSummary> Opened;
        public event Action<PlanSummary> ArRequested;

        public Texture Picture
        {
            set => picture.Picture = value;
        }

        public RectTransform Frame => this != null ? (RectTransform)picture.transform : null;

        public Texture Still => picture.Shown;

        public Color Paper => PlanStage.PortraitSky;

        public float Radius => 0f;

        public bool IsOpen => true;

        public bool IsAway
        {
            set => picture.IsAway = value;
        }

        void Awake()
        {
            openButton.onClick.AddListener(() => Opened?.Invoke(plan));
            arButton.onClick.AddListener(() => ArRequested?.Invoke(plan));
        }

        /// <summary>Shows a plan, or with none just the app's name.</summary>
        public void Show(PlanSummary shown)
        {
            if (shown?.Id != plan?.Id)
                Picture = null;
            plan = shown;
            var hasPlan = plan != null;
            sky.color = hasPlan ? PlanStage.PortraitSky : Theme.Background;
            foreach (var part in new[] { picture.gameObject, fade, copy.gameObject, openButton.gameObject })
                part.SetActive(hasPlan);
            if (hasPlan)
            {
                nameText.text = plan.Name;
                detailText.text = $"{Format.Summary(plan.RoomCount, plan.Area)} · {Format.Day(plan.UpdatedAt)}";
            }
            Arrange();
        }

        void Update()
        {
            if (!Mathf.Approximately(width, ((RectTransform)transform).rect.width))
                Arrange();
        }

        void Arrange()
        {
            var area = (RectTransform)transform;
            width = area.rect.width;
            var isPhone = Format.IsPhoneWidth(width);
            var side = isPhone ? LibraryLayout.PhoneSide : LibraryLayout.TabletSide;
            var height = plan == null ? BareHeight : isPhone ? PhoneHeight : TabletHeight;
            area.sizeDelta = new Vector2(0f, height);
            space.minHeight = space.preferredHeight = height;

            title.fontSize = isPhone ? 42f : 50f;
            title.rectTransform.anchoredPosition = new Vector2(side, isPhone ? 0f : -14f);

            var portrait = isPhone ? PhonePortrait : TabletPortrait;
            var frame = (RectTransform)picture.transform;
            frame.sizeDelta = new Vector2(portrait * PortraitAspect, portrait);
            frame.anchorMin = frame.anchorMax = new Vector2(isPhone ? 0.5f : TabletMiddle, 1f);
            frame.anchoredPosition = new Vector2(0f, isPhone ? -PhoneTop : 26f);

            // A phone has the name along the bottom with one button beside it, a tablet has them all down the left.
            nameText.fontSize = isPhone ? 31f : 54f;
            detailText.fontSize = isPhone ? 13.5f : 16f;
            openText.text = isPhone ? "Continue" : "Open";
            arButton.gameObject.SetActive(plan != null && !isPhone);
            var open = (RectTransform)openButton.transform;
            if (isPhone)
            {
                Pin(copy, Vector2.zero, new Vector2(side, 42f), new Vector2(width - 2f * side - 124f, 62f));
                Pin(open, Vector2.right, new Vector2(-side, 50f), new Vector2(114f, 48f));
                return;
            }
            Pin(copy, Vector2.zero, new Vector2(side, 160f), new Vector2(Mathf.Min(430f, width * 0.5f), 100f));
            Pin(open, Vector2.zero, new Vector2(side, 82f), new Vector2(112f, 48f));
            Pin((RectTransform)arButton.transform, Vector2.zero, new Vector2(side + 124f, 82f), new Vector2(146f, 48f));
        }

        static void Pin(RectTransform rect, Vector2 corner, Vector2 offset, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            (rect.anchoredPosition, rect.sizeDelta) = (offset, size);
        }
    }
}
