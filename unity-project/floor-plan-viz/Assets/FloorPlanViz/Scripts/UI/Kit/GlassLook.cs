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

        /// <summary>Something to write in, on a panel.</summary>
        Field,

        /// <summary>A small label on a picture.</summary>
        Tag,

        /// <summary>The part of a switch that slides, over the glass of its track.</summary>
        Thumb,

        /// <summary>A handle to pull, clearer than the rest.</summary>
        Lens,

        /// <summary>A large sheet with lists on it.</summary>
        Panel,

        /// <summary>A menu over a picture, or a dialog.</summary>
        Popup,

        /// <summary>A menu or a message that can come up over words, which it hides more of.</summary>
        Menu,

        /// <summary>A control over something that glass can't show, such as the camera's view: dark, and plainly see-through.</summary>
        Smoke,

        /// <summary>The same with more to read on it.</summary>
        SmokePanel,
    }

    /// <summary>The numbers behind a <see cref="GlassLook"/>. Lengths are in points.</summary>
    public readonly struct GlassRecipe
    {
        static readonly Color SmokeTint = new(0.13f, 0.13f, 0.15f);
        static readonly Color Grey = new(0.45f, 0.43f, 0.42f);

        /// <summary>How soft the picture behind is.</summary>
        public readonly float Frost;

        /// <summary>How much of that picture's contrast is evened out, the same all over, so words on it stay readable.</summary>
        public readonly float Calm;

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

        /// <summary>How much of a grey tint covers a dark picture instead, or none if the look is the same over any picture.</summary>
        public readonly float DuskWash;

        /// <summary>The colour of that tint.</summary>
        public readonly Color DuskTint;

        GlassRecipe(float frost, float calm, float bevel, float bend, float wash, float solid, float shadow, float shine = 1.1f, float duskWash = 0f, Color? tint = null, Color? duskTint = null)
        {
            (Frost, Calm, Bevel, Bend, Wash, Solid) = (frost, calm, bevel, bend, wash, solid);
            (Shadow, Shine, Tint) = (shadow, shine, tint ?? Color.white);
            (DuskWash, DuskTint) = (duskWash, duskTint ?? Grey);
        }

        static readonly GlassRecipe Control = new(0.7f, 0.4f, 20f, 48f, 0.46f, 0.94f, 0.18f, duskWash: 0.42f);
        static readonly GlassRecipe Bar = new(0.7f, 0.4f, 28f, 72f, 0.46f, 0.94f, 0.2f, duskWash: 0.42f);
        static readonly GlassRecipe Accent = new(0.5f, 0.3f, 18f, 44f, 0.8f, 1f, 0.18f, tint: Theme.Accent);
        static readonly GlassRecipe Field = new(2f, 0.7f, 22f, 44f, 0.86f, 0.94f, 0.14f);
        static readonly GlassRecipe Tag = new(1f, 0.5f, 14f, 30f, 0.6f, 0.86f, 0.1f);
        static readonly GlassRecipe Thumb = new(0.5f, 0.3f, 8f, 5f, 0.72f, 0.94f, 0.1f, 0.5f, 0.62f, duskTint: new Color(0.6f, 0.57f, 0.55f));
        static readonly GlassRecipe Lens = new(0.4f, 0f, 20f, 26f, 0.12f, 1f, 0.28f, 1.2f);
        static readonly GlassRecipe Panel = new(1.6f, 0.62f, 34f, 84f, 0.58f, 0.94f, 0.18f);
        static readonly GlassRecipe Popup = new(1.4f, 0.6f, 30f, 80f, 0.62f, 0.97f, 0.28f, 1.15f);
        static readonly GlassRecipe Menu = new(3.4f, 0.84f, 30f, 80f, 0.72f, 0.97f, 0.28f, 1.15f);
        static readonly GlassRecipe Smoke = new(0f, 0f, 20f, 0f, 1f, 0.56f, 0.16f, tint: SmokeTint);
        static readonly GlassRecipe SmokePanel = new(0f, 0f, 30f, 0f, 1f, 0.84f, 0.2f, tint: SmokeTint);

        public static GlassRecipe For(GlassLook look) => look switch
        {
            GlassLook.Bar => Bar,
            GlassLook.Accent => Accent,
            GlassLook.Field => Field,
            GlassLook.Tag => Tag,
            GlassLook.Thumb => Thumb,
            GlassLook.Lens => Lens,
            GlassLook.Panel => Panel,
            GlassLook.Popup => Popup,
            GlassLook.Menu => Menu,
            GlassLook.Smoke => Smoke,
            GlassLook.SmokePanel => SmokePanel,
            _ => Control,
        };
    }
}
