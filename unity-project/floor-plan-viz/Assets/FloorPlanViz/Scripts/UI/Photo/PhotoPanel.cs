using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>How a photo should look, with those made so far.</summary>
    public sealed class PhotoPanel : AppScreen
    {
        const int LongestExcerpt = 24;

        [SerializeField] StyleTile[] tiles;
        [SerializeField] SegmentedControl lightPicker;
        [SerializeField] SegmentedControl qualityPicker;
        [SerializeField] Button wishesButton;
        [SerializeField] TMP_Text wishesValue;
        [SerializeField] TMP_InputField wishesField;
        [SerializeField] PhotoStrip strip;
        [SerializeField] MomentumScroll scroll;

        public PhotoStyle Style { get; private set; }

        public PhotoLight Light => (PhotoLight)lightPicker.Selected;

        public PhotoQuality Quality => (PhotoQuality)qualityPicker.Selected;

        /// <summary>What the user asks for in their own words, or null.</summary>
        public string Wishes => string.IsNullOrWhiteSpace(wishesField.text) ? null : wishesField.text.Trim();

        public PhotoStrip Strip => strip;

        void Awake()
        {
            lightPicker.SetSegments(PhotoLook.Lights, 0);
            qualityPicker.SetSegments(PhotoLook.Qualities, 0);
            wishesField.characterLimit = PhotoLook.LongestWishes;
            wishesField.gameObject.SetActive(false);
            wishesButton.onClick.AddListener(() => OpenWishes(!wishesField.gameObject.activeSelf));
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

        void OpenWishes(bool isOpen)
        {
            wishesField.gameObject.SetActive(isOpen);
            wishesValue.text = isOpen ? "Done" : Wishes is not { } words ? "Add" : words.Length > LongestExcerpt ? $"{words[..LongestExcerpt]}…" : words;
            if (isOpen)
                wishesField.ActivateInputField();
        }

        void Choose(PhotoStyle style)
        {
            Style = style;
            foreach (var tile in tiles)
                tile.Mark(style);
        }
    }
}
