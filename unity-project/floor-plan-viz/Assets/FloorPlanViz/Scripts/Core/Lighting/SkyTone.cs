using UnityEngine;

namespace FloorPlanViz.Lighting
{
    /// <summary>The colours behind a model, from the sky at the top of the picture to the ground at its foot.</summary>
    public readonly struct SkyTone
    {
        const float MiddleAt = 0.55f;

        /// <summary>A clear day over warm ground, for the light of the studio.</summary>
        public static readonly SkyTone Day = new(new Color(0.663f, 0.788f, 0.925f), new Color(0.863f, 0.902f, 0.937f), new Color(0.851f, 0.78f, 0.686f));

        /// <summary>A calm slate blue, lightest behind the model, for the app's dark look.</summary>
        public static readonly SkyTone Slate = new(new Color(0.4f, 0.459f, 0.561f), new Color(0.435f, 0.48f, 0.56f), new Color(0.255f, 0.271f, 0.31f));

        /// <summary>The one of the two that goes with the look the app has now.</summary>
        public static SkyTone Studio => Appearance.IsDark ? Slate : Day;

        const float Dimness = 0.62f;

        public readonly Color Top;
        public readonly Color Middle;
        public readonly Color Foot;

        public SkyTone(Color top, Color middle, Color foot) => (Top, Middle, Foot) = (top, middle, foot);

        /// <summary>The same sky, turned down for the dark look.</summary>
        public SkyTone Dimmed => new(Color.Lerp(Top, Slate.Top, Dimness), Color.Lerp(Middle, Slate.Middle, Dimness), Color.Lerp(Foot, Slate.Foot, Dimness));

        /// <summary>One colour all over.</summary>
        public static SkyTone Plain(Color colour) => new(colour, colour, colour);

        /// <param name="height">How far up the picture, from 0 to 1.</param>
        public Color At(float height) => height > MiddleAt
            ? Color.Lerp(Middle, Top, Mathf.SmoothStep(0f, 1f, (height - MiddleAt) / (1f - MiddleAt)))
            : Color.Lerp(Foot, Middle, Mathf.SmoothStep(0f, 1f, height / MiddleAt));
    }
}
