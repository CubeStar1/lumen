using UnityEngine;

namespace FloorPlanViz.Lighting
{
    /// <summary>The light on a model with the sun at some altitude: warm and dim near the horizon, white and strong high up.</summary>
    public readonly struct SunMood
    {
        const float Fading = 4f;

        static readonly AltitudeRamp Sunlight = new((0f, new Color(1f, 0.5f, 0.24f)), (8f, new Color(1f, 0.62f, 0.36f)), (16f, new Color(1f, 0.72f, 0.46f)),
            (30f, new Color(1f, 0.86f, 0.68f)), (55f, new Color(1f, 0.93f, 0.82f)));

        /// <summary>The light of the sky, as what the model's even light is multiplied by.</summary>
        static readonly AltitudeRamp Skylight = new((-7f, new Color(0.24f, 0.28f, 0.42f)), (0f, new Color(0.56f, 0.53f, 0.62f)), (15f, new Color(0.74f, 0.71f, 0.73f)),
            (30f, new Color(0.84f, 0.83f, 0.835f)), (55f, new Color(0.88f, 0.87f, 0.87f)));

        static readonly AltitudeRamp Backdrop = new((-7f, new Color(0.36f, 0.4f, 0.52f)), (-1f, new Color(0.86f, 0.74f, 0.74f)), (6f, new Color(0.965f, 0.875f, 0.81f)),
            (18f, new Color(0.965f, 0.915f, 0.865f)), (30f, new Color(0.968f, 0.95f, 0.915f)), (50f, new Color(0.94f, 0.945f, 0.95f)));

        /// <summary>The sky overhead and the ground at the viewer's feet, on either side of that.</summary>
        static readonly AltitudeRamp Overhead = new((-7f, new Color(0.2f, 0.24f, 0.37f)), (-1f, new Color(0.72f, 0.62f, 0.7f)), (6f, new Color(0.93f, 0.72f, 0.6f)),
            (18f, new Color(0.85f, 0.81f, 0.81f)), (30f, new Color(0.72f, 0.81f, 0.92f)), (50f, SkyTone.Day.Top));

        static readonly AltitudeRamp Ground = new((-7f, new Color(0.28f, 0.31f, 0.42f)), (-1f, new Color(0.72f, 0.6f, 0.6f)), (6f, new Color(0.87f, 0.7f, 0.6f)),
            (18f, new Color(0.88f, 0.76f, 0.66f)), (50f, SkyTone.Day.Foot));

        public readonly Color Sun;
        public readonly float Power;
        public readonly Color Sky;

        /// <summary>What the model stands before.</summary>
        public readonly Color Paper;

        /// <summary>The same with the sky above and the ground below.</summary>
        public readonly SkyTone View;

        SunMood(Color sun, float power, Color sky, SkyTone view) => (Sun, Power, Sky, Paper, View) = (sun, power, sky, view.Middle, view);

        public static SunMood At(float altitude) =>
            new(Sunlight.At(altitude), 1.35f * Mathf.Clamp01(altitude / Fading), Skylight.At(altitude),
                new SkyTone(Overhead.At(altitude), Backdrop.At(altitude), Ground.At(altitude)));
    }
}
