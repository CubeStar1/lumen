using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Under the picture on the tab for photos: the live view and the photos made so far, and the button that has another made. Where the live
    /// view is seen from is picked at the top of the picture.
    /// </summary>
    public sealed class Shutter : MonoBehaviour
    {
        static readonly string[] Modes = { "From above", "Stand inside" };
        static readonly string[] ArModes = { "Table", "Walk in" };

        [SerializeField] SegmentedControl modePicker;
        [SerializeField] PhotoReel reel;
        [SerializeField] Button renderButton;
        [SerializeField] TMP_Text renderText;
        [SerializeField] GameObject progress;
        [SerializeField] RectTransform progressBar;
        [SerializeField] TMP_Text progressText;

        float? workingSince;
        PhotoQuality workingQuality;
        bool isInAr;

        public event Action ModeChanged;
        public event Action RenderRequested;

        public PhotoReel Reel => reel;

        public bool IsInside => modePicker.Selected == 1;

        /// <summary>Whether the page is in AR, where the switch between outside and inside is there on every tab.</summary>
        public bool IsInAr
        {
            set
            {
                isInAr = value;
                modePicker.SetSegments(value ? ArModes : Modes, modePicker.Selected);
            }
        }

        /// <summary>Has to be called before anything else, as the bar is switched off until it is first needed.</summary>
        public void Prepare()
        {
            modePicker.SetSegments(Modes, 0);
            modePicker.Changed += _ => ModeChanged?.Invoke();
            renderButton.onClick.AddListener(() => RenderRequested?.Invoke());
        }

        /// <param name="isShown">Whether the tab for photos is open.</param>
        /// <param name="photo">The photo over the live view, or null.</param>
        public void Show(bool isShown, Photo photo)
        {
            gameObject.SetActive(isShown);
            modePicker.gameObject.SetActive((isShown || isInAr) && photo == null);
            renderText.text = photo == null ? "Render" : photo.IsCurrent ? "Render again" : "New render";
        }

        /// <summary>Puts the switch in a position without telling anyone.</summary>
        public void SetInside(bool isInside) => modePicker.Select(isInside ? 1 : 0);

        /// <summary>Shows how a photo is coming along that was begun at this time, by the clock that never stops, or that there is none.</summary>
        public void ShowWork(float? since, PhotoQuality quality)
        {
            (workingSince, workingQuality) = (since, quality);
            renderButton.gameObject.SetActive(since == null);
            progress.SetActive(since != null);
        }

        void Update()
        {
            if (workingSince is not { } start)
                return;
            var (share, text) = PhotoLook.Progress(Time.realtimeSinceStartup - start, workingQuality);
            progressBar.anchorMax = new Vector2(share, 1f);
            if (progressText.text != text)
                progressText.text = text;
        }
    }
}
