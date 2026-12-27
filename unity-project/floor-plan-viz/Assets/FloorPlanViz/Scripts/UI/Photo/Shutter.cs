using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Under the picture while a view of the model is chosen: where to look from, and the button that has it rendered.</summary>
    public sealed class Shutter : MonoBehaviour
    {
        static readonly string[] Modes = { "From above", "Stand inside" };

        [SerializeField] SegmentedControl modePicker;
        [SerializeField] Button renderButton;
        [SerializeField] GameObject progress;
        [SerializeField] RectTransform progressBar;
        [SerializeField] TMP_Text progressText;

        float? workingSince;
        PhotoQuality workingQuality;

        public event Action ModeChanged;
        public event Action RenderRequested;

        public bool IsInside => modePicker.Selected == 1;

        void Awake()
        {
            modePicker.SetSegments(Modes, 0);
            modePicker.Changed += _ => ModeChanged?.Invoke();
            renderButton.onClick.AddListener(() => RenderRequested?.Invoke());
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
