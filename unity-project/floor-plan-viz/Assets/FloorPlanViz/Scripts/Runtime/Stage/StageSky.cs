using FloorPlanViz.Lighting;
using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>The sky behind the model, as a strip of colours that the stage's camera and the faded parts of the model both take theirs from.</summary>
    public static class StageSky
    {
        const int Height = 128;

        static readonly int SkyId = Shader.PropertyToID("_PlanSky");
        static readonly Color32[] Pixels = new Color32[Height];

        static Texture2D live;
        static Texture2D studio;
        static bool isStudioDark;

        /// <summary>The sky of the studio, for pages to lay behind what isn't the live picture.</summary>
        public static Texture2D Studio
        {
            get
            {
                if (studio != null && isStudioDark == Appearance.IsDark)
                    return studio;
                studio = studio != null ? studio : Strip("Studio sky");
                isStudioDark = Appearance.IsDark;
                Paint(studio, SkyTone.Studio);
                return studio;
            }
        }

        /// <summary>Changes the sky on the stage.</summary>
        public static void Show(SkyTone tone)
        {
            if (live == null)
                live = Strip("Stage sky");
            Paint(live, tone);
            Shader.SetGlobalTexture(SkyId, live);
        }

        static Texture2D Strip(string name) => new(1, Height, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };

        static void Paint(Texture2D strip, SkyTone tone)
        {
            for (var i = 0; i < Height; i++)
                Pixels[i] = tone.At(i / (Height - 1f));
            strip.SetPixels32(Pixels);
            strip.Apply(false);
        }
    }
}
