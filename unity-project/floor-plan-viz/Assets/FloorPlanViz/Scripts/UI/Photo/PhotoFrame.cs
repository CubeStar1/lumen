using System;
using FloorPlanViz.Sharing;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A finished photo over the model. It can fade to the view of the model it was made from, to compare the two.</summary>
    public sealed class PhotoFrame : AppScreen
    {
        const float FadeSeconds = 0.35f;

        static readonly string[] Sides = { "Photo", "3D model" };

        [SerializeField] RoundedPicture source;
        [SerializeField] RoundedPicture photo;
        [SerializeField] SegmentedControl sides;
        [SerializeField] GameObject spinner;
        [SerializeField] ToolbarButton saveButton;
        [SerializeField] ToolbarButton shareButton;
        [SerializeField] ToolbarButton enlargeButton;
        [SerializeField] ToolbarButton deleteButton;

        float fade = 1f;

        public event Action SaveRequested;
        public event Action ShareRequested;
        public event Action EnlargeRequested;
        public event Action DeleteRequested;

        void Awake()
        {
            sides.SetSegments(Sides, 0);
            saveButton.Clicked += () => SaveRequested?.Invoke();
            shareButton.Clicked += () => ShareRequested?.Invoke();
            enlargeButton.Clicked += () => EnlargeRequested?.Invoke();
            deleteButton.Clicked += () => DeleteRequested?.Invoke();
            deleteButton.Set(Icons.Delete, "Delete", false);
            shareButton.gameObject.SetActive(ShareSheet.IsAvailable);
            SetPictures(null, null);
        }

        /// <summary>Opens the frame, empty until the pictures are there.</summary>
        public void Open()
        {
            SetVisible(true);
            sides.Select(0);
            fade = 1f;
            SetPictures(null, null);
        }

        public void SetPictures(Texture picture, Texture view)
        {
            (photo.Picture, source.Picture) = (picture, view);
            spinner.SetActive(picture == null);
            sides.gameObject.SetActive(view != null);
            var isReady = picture != null;
            saveButton.Set(Icons.Download, "Save", false, isReady);
            shareButton.Set(Icons.Share, "Share", false, isReady);
            enlargeButton.Set(Icons.OpenInFull, "Enlarge", false, isReady);
        }

        protected override void Update()
        {
            base.Update();
            fade = Mathf.MoveTowards(fade, sides.Selected == 0 ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
            photo.color = Color.white.WithAlpha(Mathf.SmoothStep(0f, 1f, fade));
        }
    }
}
