using System;
using FloorPlanViz.Data;
using FloorPlanViz.Stage;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    public enum CardView
    {
        Model,
        Drawing,
    }

    /// <summary>One saved plan in the library: a picture of its 3D model over the drawing it came from, with its name on a strip of glass.</summary>
    public sealed class PlanCard : MonoBehaviour, IPageSource
    {
        const float FadeSeconds = 0.35f;
        const float WideTitle = 15.5f;
        const float CompactTitle = 13.5f;
        const float WideDetail = 13f;
        const float CompactDetail = 12f;

        [SerializeField] Button button;
        [SerializeField] LongPress hold;
        [SerializeField] Button menuButton;
        [SerializeField] RoundedPicture drawing;
        [SerializeField] RoundedPicture cover;
        [SerializeField] GameObject placeholder;
        [SerializeField] GameObject floorsBadge;
        [SerializeField] TMP_Text floorsText;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text detailText;

        CardView view;
        float coverAlpha;
        bool? isCompact;
        bool isAway;

        public event Action<PlanSummary> Opened;
        public event Action<PlanSummary, RectTransform> MenuRequested;

        public PlanSummary Plan { get; private set; }

        public RectTransform Frame => this != null ? cover.rectTransform : null;

        /// <summary>The picture of the model, or null while there is none.</summary>
        public Texture Still => cover.Picture;

        public Color Paper => PlanStage.Paper;

        public float Radius => cover.Radius;

        public bool IsOpen => false;

        public bool IsAway
        {
            set
            {
                if (isAway == value)
                    return;
                isAway = value;
                GetComponent<CanvasGroup>().alpha = isAway ? 0f : 1f;
            }
        }

        public CardView View
        {
            set => view = value;
        }

        bool ShowsCover => cover.Picture != null && (view == CardView.Model || drawing.Picture == null);

        void Awake()
        {
            button.onClick.AddListener(() => Opened?.Invoke(Plan));
            menuButton.onClick.AddListener(OpenMenu);
            hold.Held += OpenMenu;
        }

        void OpenMenu() => MenuRequested?.Invoke(Plan, (RectTransform)menuButton.transform);

        public void Show(PlanSummary plan)
        {
            Plan = plan;
            titleText.text = plan.Name;
            detailText.text = $"{Format.Area(plan.Area)} · {Format.Day(plan.UpdatedAt)}";
            floorsBadge.SetActive(plan.LevelCount > 1);
            floorsText.text = Format.Floors(plan.LevelCount);
        }

        public void SetCover(Texture2D picture)
        {
            cover.Picture = picture;
            placeholder.SetActive(cover.Picture == null && drawing.Picture == null);
        }

        public void SetDrawing(Texture2D picture)
        {
            drawing.Picture = picture;
            placeholder.SetActive(cover.Picture == null && drawing.Picture == null);
        }

        void Update()
        {
            Fit(((RectTransform)transform).rect.width < CardGrid.CompactWidth);
            var goal = ShowsCover ? 1f : 0f;
            if (coverAlpha == goal && cover.color.a == goal)
                return;
            coverAlpha = Mathf.MoveTowards(coverAlpha, goal, Time.unscaledDeltaTime / FadeSeconds);
            cover.color = Color.white.WithAlpha(Mathf.SmoothStep(0f, 1f, coverAlpha));
        }

        /// <summary>On a phone the type is smaller.</summary>
        void Fit(bool compact)
        {
            if (isCompact == compact)
                return;
            isCompact = compact;
            titleText.fontSize = compact ? CompactTitle : WideTitle;
            detailText.fontSize = compact ? CompactDetail : WideDetail;
        }
    }
}
