using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What is known about the photo on show, in place of the plan's details.</summary>
    public sealed class PhotoDetailPanel : AppScreen
    {
        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text captionText;
        [SerializeField] GameObject outdated;
        [SerializeField] Button againButton;

        public event Action CloseRequested;

        /// <summary>Another photo is to be set up.</summary>
        public event Action AgainRequested;

        void Awake()
        {
            closeButton.onClick.AddListener(() => CloseRequested?.Invoke());
            againButton.onClick.AddListener(() => AgainRequested?.Invoke());
        }

        public void Show(Photo photo)
        {
            titleText.text = photo.Title;
            captionText.text = PhotoLook.Caption(photo);
            outdated.SetActive(!photo.IsCurrent);
            SetVisible(true);
        }
    }
}
