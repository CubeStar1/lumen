using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>A plan's portrait on the home page. It comes up softly out of the sky, whose colour it is taken against.</summary>
    [RequireComponent(typeof(RoundedPicture))]
    public sealed class HomePicture : MonoBehaviour
    {
        const float FadeSeconds = 0.5f;

        RoundedPicture frame;

        RoundedPicture Frame => frame != null ? frame : frame = GetComponent<RoundedPicture>();

        public Texture Picture
        {
            set
            {
                if (Frame.Picture == value)
                    return;
                Frame.Picture = value;
                Frame.color = Color.white.WithAlpha(0f);
            }
        }

        /// <summary>Whether it is out of its place, while a page that has grown out of it is open.</summary>
        public bool IsAway
        {
            set => Frame.canvasRenderer.SetAlpha(value ? 0f : 1f);
        }

        public Texture Shown => Frame.Picture;

        void Update()
        {
            if (Frame.color.a < 1f)
                Frame.color = Color.white.WithAlpha(Mathf.MoveTowards(Frame.color.a, 1f, Time.unscaledDeltaTime / FadeSeconds));
        }
    }
}
