using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>What a sheet of glass is for, which decides how it looks.</summary>
    public enum GlassLook
    {
        /// <summary>A small control that floats on a picture.</summary>
        Control,

        /// <summary>A bar that holds several controls.</summary>
        Bar,

        /// <summary>The main thing to do: blue, and nearly solid.</summary>
        Accent,

        /// <summary>Something to read or write in, with more frost.</summary>
        Field,

        /// <summary>A small label on a picture.</summary>
        Tag,

        /// <summary>The part of a switch that slides, over the glass of its track.</summary>
        Thumb,

        /// <summary>A handle to pull, clearer than the rest.</summary>
        Lens,
    }

    /// <summary>The numbers behind a <see cref="GlassLook"/>. Lengths are in points.</summary>
    public readonly struct GlassRecipe
    {
        /// <summary>How far what is behind is blurred.</summary>
        public readonly float Frost;

        /// <summary>How wide the bent edge is, and how far it bends what is behind.</summary>
        public readonly float Bevel;
        public readonly float Bend;

        public readonly Color Tint;

        /// <summary>How much of the tint covers what is behind.</summary>
        public readonly float Wash;

        /// <summary>How solid the tint is where there is no picture behind to show.</summary>
        public readonly float Solid;

        public readonly float Shine;
        public readonly float Shadow;

        GlassRecipe(float frost, float bevel, float bend, float wash, float solid, float shadow, float shine = 1f, Color? tint = null)
        {
            (Frost, Bevel, Bend, Wash, Solid) = (frost, bevel, bend, wash, solid);
            (Shadow, Shine, Tint) = (shadow, shine, tint ?? Color.white);
        }

        static readonly GlassRecipe Control = new(5f, 13f, 26f, 0.44f, 0.94f, 0.2f);
        static readonly GlassRecipe Bar = new(4.5f, 17f, 34f, 0.42f, 0.94f, 0.2f);
        static readonly GlassRecipe Accent = new(4f, 13f, 26f, 0.86f, 1f, 0.2f, tint: Theme.Accent);
        static readonly GlassRecipe Field = new(6f, 15f, 30f, 0.62f, 0.985f, 0.16f);
        static readonly GlassRecipe Tag = new(4f, 8f, 12f, 0.5f, 0.86f, 0.1f);
        static readonly GlassRecipe Thumb = new(0f, 6f, 0f, 1f, 0.72f, 0.12f, 0.5f);
        static readonly GlassRecipe Lens = new(0.6f, 15f, 20f, 0.12f, 1f, 0.3f, 1.2f);

        public static GlassRecipe For(GlassLook look) => look switch
        {
            GlassLook.Bar => Bar,
            GlassLook.Accent => Accent,
            GlassLook.Field => Field,
            GlassLook.Tag => Tag,
            GlassLook.Thumb => Thumb,
            GlassLook.Lens => Lens,
            _ => Control,
        };
    }
}
