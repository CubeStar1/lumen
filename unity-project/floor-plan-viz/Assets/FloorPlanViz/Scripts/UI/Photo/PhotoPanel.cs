using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>How a photo should look, in place of the plan's details, with the button that has it made.</summary>
    public sealed class PhotoPanel : AppScreen
    {
        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text placeText;
        [SerializeField] StyleTile[] tiles;
        [SerializeField] TMP_InputField wishesField;
        [SerializeField] SegmentedControl lightPicker;
        [SerializeField] SegmentedControl qualityPicker;
        [SerializeField] Button renderButton;
        [SerializeField] GameObject progress;
        [SerializeField] RectTransform progressBar;
        [SerializeField] TMP_Text progressText;
        [SerializeField] PhotoStrip strip;
        [SerializeField] MomentumScroll scroll;

        float? workingSince;
        PhotoQuality workingQuality;

        public event Action CloseRequested;
        public event Action RenderRequested;

        public PhotoStyle Style { get; private set; }

        public PhotoLight Light => (PhotoLight)lightPicker.Selected;

        public PhotoQuality Quality => (PhotoQuality)qualityPicker.Selected;

        /// <summary>What the user asks for in their own words, or null.</summary>
        public string Wishes => string.IsNullOrWhiteSpace(wishesField.text) ? null : wishesField.text.Trim();

        public PhotoStrip Strip => strip;

        /// <summary>What the photo would be of.</summary>
        public string Place
        {
            set
            {
                if (placeText.text != value)
                    placeText.text = value;
            }
        }

        /// <summary>Shows how a photo is coming along that was begun at this time, by the clock that never stops, or that there is none.</summary>
        public void ShowWork(float? since, PhotoQuality quality)
        {
            (workingSince, workingQuality) = (since, quality);
            renderButton.gameObject.SetActive(since == null);
            progress.SetActive(since != null);
        }

        void Awake()
        {
            closeButton.onClick.AddListener(() => CloseRequested?.Invoke());
            renderButton.onClick.AddListener(() => RenderRequested?.Invoke());
            lightPicker.SetSegments(PhotoLook.Lights, 0);
            qualityPicker.SetSegments(PhotoLook.Qualities, 0);
            wishesField.characterLimit = PhotoLook.LongestWishes;
            foreach (var tile in tiles)
                tile.Picked += Choose;
            Choose(PhotoStyle.AsDesigned);
        }

        public void Open()
        {
            if (IsVisible)
                return;
            SetVisible(true);
            scroll.JumpToTop();
        }

        void Choose(PhotoStyle style)
        {
            Style = style;
            foreach (var tile in tiles)
                tile.Mark(style);
        }

        protected override void Update()
        {
            base.Update();
            if (workingSince is not { } start)
                return;
            var (share, text) = PhotoLook.Progress(Time.realtimeSinceStartup - start, workingQuality);
            progressBar.anchorMax = new Vector2(share, 1f);
            if (progressText.text != text)
                progressText.text = text;
        }
    }
}
