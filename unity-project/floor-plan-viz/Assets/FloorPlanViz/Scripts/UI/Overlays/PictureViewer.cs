using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A picture on its own over the whole screen, to zoom into and look around.</summary>
    public sealed class PictureViewer : AppScreen
    {
        const float PulledAlpha = 0.35f;

        [SerializeField] PinchZoom zoom;
        [SerializeField] Graphic backdrop;
        [SerializeField] CanvasGroup controls;
        [SerializeField] TMP_Text titleText;
        [SerializeField] Button closeButton;

        void Awake()
        {
            closeButton.onClick.AddListener(() => SetVisible(false));
            zoom.Dismissed += () => SetVisible(false);
        }

        public void Show(Texture picture, string title)
        {
            titleText.text = title;
            SetVisible(true);
            zoom.Show(picture);
        }

        protected override void Update()
        {
            base.Update();
            backdrop.color = Color.black.WithAlpha(Mathf.Lerp(1f, PulledAlpha, zoom.Pull));
            controls.alpha = 1f - zoom.Pull * 2f;
        }
    }
}
