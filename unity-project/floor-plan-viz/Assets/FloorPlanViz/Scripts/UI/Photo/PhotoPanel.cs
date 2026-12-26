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
        [SerializeField] SegmentedControl lightPicker;
        [SerializeField] Button renderButton;
        [SerializeField] GameObject progress;
        [SerializeField] RectTransform progressBar;
        [SerializeField] TMP_Text progressText;
        [SerializeField] PhotoStrip strip;
        [SerializeField] MomentumScroll scroll;

        float? workingSince;

        public event Action CloseRequested;
        public event Action RenderRequested;

        public PhotoStyle Style { get; private set; }

        public PhotoLight Light => (PhotoLight)lightPicker.Selected;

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

        /// <summary>When the photo in the making was begun, by the clock that never stops, or null when there is none.</summary>
        public float? WorkingSince
        {
            set
            {
                workingSince = value;
                renderButton.gameObject.SetActive(value == null);
                progress.SetActive(value != null);
            }
        }

        void Awake()
        {
            closeButton.onClick.AddListener(() => CloseRequested?.Invoke());
            renderButton.onClick.AddListener(() => RenderRequested?.Invoke());
            lightPicker.SetSegments(PhotoLook.Lights, 0);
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
            var (share, text) = PhotoLook.Progress(Time.realtimeSinceStartup - start);
            progressBar.anchorMax = new Vector2(share, 1f);
            if (progressText.text != text)
                progressText.text = text;
        }
    }
}
