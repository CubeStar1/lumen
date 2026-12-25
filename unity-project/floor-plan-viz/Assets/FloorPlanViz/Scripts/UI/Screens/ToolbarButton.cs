using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A round icon button with a caption, for a toolbar over the camera view or, off glass, over a light page. An active one stands out.</summary>
    public sealed class ToolbarButton : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image disc;
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text captionText;
        [SerializeField] bool onGlass = true;

        public event Action Clicked;

        void Awake() => button.onClick.AddListener(() => Clicked?.Invoke());

        public void Set(string icon, string caption, bool active, bool interactable = true)
        {
            iconText.text = icon;
            captionText.text = caption;
            button.interactable = interactable;
            disc.color = onGlass ? (active ? Theme.GlassActive : Color.white.WithAlpha(0.18f)) : active ? Theme.AccentTint : Theme.Fill;
            iconText.color = onGlass ? (active ? Theme.Label : Theme.OnGlass) : active ? Theme.Accent : Theme.SecondaryLabel;
            var alpha = interactable ? 1f : 0.4f;
            iconText.alpha = alpha;
            captionText.alpha = alpha;
        }
    }
}
