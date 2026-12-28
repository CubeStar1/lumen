using System;
using FloorPlanViz.Data;
using FloorPlanViz.Sharing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// How the next photo should look. While a photo is on show the same choices are for another of that view, under what can be done with
    /// the photo itself.
    /// </summary>
    public sealed class PhotoPanel : AppScreen
    {
        [Header("The photo on show")]
        [SerializeField] GameObject actions;
        [SerializeField] ToolbarButton compareButton;
        [SerializeField] ToolbarButton saveButton;
        [SerializeField] ToolbarButton shareButton;
        [SerializeField] ToolbarButton enlargeButton;
        [SerializeField] ToolbarButton deleteButton;
        [SerializeField] GameObject outdated;
        [SerializeField] GameObject madeNote;

        [Header("The next one")]
        [SerializeField] TMP_Text styleTitle;
        [SerializeField] StyleTile[] tiles;
        [SerializeField] SegmentedControl lightPicker;
        [SerializeField] SegmentedControl qualityPicker;
        [SerializeField] TMP_InputField wishesField;
        [SerializeField] GameObject ideas;
        [SerializeField] Button[] ideaButtons;
        [SerializeField] PhotoStrip strip;
        [SerializeField] MomentumScroll scroll;

        public event Action CompareRequested;
        public event Action SaveRequested;
        public event Action ShareRequested;
        public event Action EnlargeRequested;
        public event Action DeleteRequested;

        public PhotoStyle Style { get; private set; }

        public PhotoLight Light => (PhotoLight)lightPicker.Selected;

        public PhotoQuality Quality => (PhotoQuality)qualityPicker.Selected;

        /// <summary>What the user asks for in their own words, or null.</summary>
        public string Wishes => string.IsNullOrWhiteSpace(wishesField.text) ? null : wishesField.text.Trim();

        /// <summary>All of the photos, for when there are more than fit under the picture.</summary>
        public PhotoStrip Strip => strip;

        void Awake()
        {
            lightPicker.SetSegments(PhotoLook.Lights, 0);
            qualityPicker.SetSegments(PhotoLook.Qualities, 0);
            wishesField.characterLimit = PhotoLook.LongestWishes;
            foreach (var tile in tiles)
                tile.Picked += Choose;
            foreach (var button in ideaButtons)
                button.onClick.AddListener(() => Add(button.GetComponentInChildren<TMP_Text>().text));
            compareButton.Clicked += () => CompareRequested?.Invoke();
            saveButton.Clicked += () => SaveRequested?.Invoke();
            shareButton.Clicked += () => ShareRequested?.Invoke();
            enlargeButton.Clicked += () => EnlargeRequested?.Invoke();
            deleteButton.Clicked += () => DeleteRequested?.Invoke();
            deleteButton.Set(Icons.Delete, "Delete", false);
            shareButton.gameObject.SetActive(ShareSheet.IsAvailable);
            Choose(PhotoStyle.AsDesigned);
        }

        public void Open()
        {
            if (IsVisible)
                return;
            SetVisible(true);
            scroll.JumpToTop();
        }

        /// <summary>
        /// Shows what can be done with a photo, and starts the next one from how it was made; or puts that away without one. The quality stays
        /// as it is, as that sets the price.
        /// </summary>
        public void Show(Photo photo)
        {
            var hasPhoto = photo != null;
            actions.SetActive(hasPhoto);
            madeNote.SetActive(hasPhoto);
            ideas.SetActive(!hasPhoto);
            outdated.SetActive(hasPhoto && !photo.IsCurrent);
            styleTitle.text = hasPhoto ? "Try it another way" : "Style";
            scroll.JumpToTop();
            if (!hasPhoto)
                return;
            Choose(photo.Style);
            lightPicker.Select((int)photo.Light);
            wishesField.text = photo.Wishes ?? "";
        }

        /// <param name="isReady">Whether the photo has been downloaded.</param>
        /// <param name="canCompare">Whether the view it was made from has been, too.</param>
        public void SetReady(bool isReady, bool canCompare, bool isComparing)
        {
            compareButton.Set(Icons.Compare, "Compare", isComparing, canCompare);
            saveButton.Set(Icons.Download, "Save", false, isReady);
            shareButton.Set(Icons.Share, "Share", false, isReady);
            enlargeButton.Set(Icons.OpenInFull, "Enlarge", false, isReady);
        }

        void Add(string idea) => wishesField.text = Wishes is { } words ? $"{words}, {idea.ToLowerInvariant()}" : idea;

        void Choose(PhotoStyle style)
        {
            Style = style;
            foreach (var tile in tiles)
                tile.Mark(style);
        }
    }
}
