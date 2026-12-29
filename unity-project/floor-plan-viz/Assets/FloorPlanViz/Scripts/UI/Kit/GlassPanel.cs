using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// A sheet of glass with rounded corners. Over a <see cref="GlassBackdrop"/> it bends the picture there, and some looks turn smoky where that
    /// is dark, for white ink; all but a few do while the app is in its dark look. Anywhere else it is a plain, slightly see-through sheet with the same rim and shadow.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlassPanel : MaskableGraphic
    {
        /// <summary>Room around the sheet for its shadow.</summary>
        const float Margin = 30f;

        /// <summary>How far a single level of the softened picture spreads, in its texels, for each doubling of its size.</summary>
        const float LevelSpread = 0.645f;

        /// <summary>How far the picture is blurred, in points, to even out its contrast.</summary>
        const float Haze = 18f;

        /// <summary>A picture darker than the first turns the glass smoky, and one lighter than the second clears it again.</summary>
        const float DarkBelow = 0.46f;
        const float LightAbove = 0.55f;
        const float DuskSeconds = 0.25f;

        /// <summary>What the second of two blur levels is multiplied by to go in one number with the first.</summary>
        const float LevelStep = 16f;

        /// <summary>The least that a panel is washed out over a busy picture.</summary>
        const float BusyWash = 0.72f;

        [SerializeField] GlassLook look;
        [SerializeField] float radius = 22f;
        [SerializeField] GlassBackdrop backdrop;

        Color? tint;
        Texture behind;
        Vector4 spot;
        bool isDark;
        bool isNight;
        bool hasLooked;

        public override Texture mainTexture => behind != null ? behind : s_WhiteTexture;

        /// <summary>How far the glass has turned smoky for a dark picture, from 0 to 1.</summary>
        public float Dusk { get; private set; }

        /// <summary>The colour of the glass, instead of the one that goes with its look.</summary>
        public Color Tint
        {
            set
            {
                if (tint == value)
                    return;
                tint = value;
                SetVerticesDirty();
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            AskForChannels();
            hasLooked = false;
            Canvas.preWillRenderCanvases += Follow;
        }

        protected override void OnDisable()
        {
            Canvas.preWillRenderCanvases -= Follow;
            base.OnDisable();
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            AskForChannels();
        }

        void AskForChannels()
        {
            if (canvas != null)
                canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2 |
                                                   AdditionalCanvasShaderChannels.TexCoord3;
        }

        /// <summary>Keeps to what is behind the sheet as either of them moves.</summary>
        void Follow()
        {
            var place = Vector4.zero;
            var isOver = backdrop != null && backdrop.Softened != null && backdrop.Locate(rectTransform, out place);
            var texture = isOver ? backdrop.Softened : null;
            if (texture != behind)
            {
                behind = texture;
                SetMaterialDirty();
                SetVerticesDirty();
            }
            if (Appearance.IsDark)
                Darken(true);
            else if (isOver && backdrop.IsDark is { } dark)
                Darken(dark);
            else
                Darken(isOver ? backdrop.Brightness(place, rectTransform.rect.size) : null);
            if (!isOver || place == spot)
                return;
            spot = place;
            SetVerticesDirty();
        }

        /// <summary>Turns smoky over a dark picture, and clear over a light one or none. A sheet that has just come up is right at once.</summary>
        void Darken(float? brightness)
        {
            Darken(brightness is { } light && (isDark ? light < LightAbove : light < DarkBelow), isKnown: brightness != null);
        }

        void Darken(bool dark, bool isKnown = true)
        {
            var recipe = GlassRecipe.For(look);
            if (recipe.DuskWash <= 0f && recipe.NightWash <= 0f)
                return;
            isDark = dark && (Appearance.IsDark || recipe.DuskWash > 0f);
            if (isDark && isNight != Appearance.IsDark)
            {
                isNight = Appearance.IsDark;
                SetVerticesDirty();
            }
            var goal = isDark ? 1f : 0f;
            if (Dusk == goal)
            {
                hasLooked |= isKnown;
                return;
            }
            Dusk = hasLooked ? Mathf.MoveTowards(Dusk, goal, Time.unscaledDeltaTime / DuskSeconds) : goal;
            hasLooked = true;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var recipe = GlassRecipe.For(look);
            var rect = rectTransform.rect;
            var half = rect.size / 2f;
            var corner = Mathf.Min(radius, half.x, half.y);
            var bend = new Vector4(corner, recipe.Bevel, recipe.Bend, behind != null ? BlurLevel(recipe.Frost) + LevelStep * BlurLevel(Haze) : -recipe.Solid);
            var clear = look == GlassLook.Panel && backdrop != null && backdrop.IsBusy ? Mathf.Max(recipe.Wash, BusyWash) : recipe.Wash;
            var (darkWash, darkTint) = isNight ? (recipe.NightWash, recipe.NightTint) : (recipe.DuskWash, recipe.DuskTint);
            if (isNight && clear > recipe.Wash)
                darkWash = Mathf.Max(darkWash, BusyWash);
            var wash = Mathf.Lerp(clear, darkWash, Dusk);
            var finish = new Vector4(Pack(wash, recipe.Calm), recipe.ShineAt(Dusk), recipe.Shadow, Pack(Color.Lerp(tint ?? recipe.Tint, darkTint, Dusk)));
            var reach = half + Vector2.one * Margin;
            for (var i = 0; i < 4; i++)
            {
                var from = Vector2.Scale(reach, new Vector2(i is 0 or 1 ? -1f : 1f, i is 0 or 3 ? -1f : 1f));
                vh.AddVert(new UIVertex
                {
                    position = rect.center + from,
                    color = color,
                    uv0 = new Vector4(from.x, from.y, half.x, half.y),
                    uv1 = spot,
                    uv2 = bend,
                    uv3 = finish,
                });
            }
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        /// <summary>The level of the softened picture that is blurred by this many points.</summary>
        float BlurLevel(float frost)
        {
            var texels = frost * Mathf.Abs(spot.z) * behind.width;
            return Mathf.Clamp(Mathf.Round(Mathf.Log(Mathf.Max(texels / LevelSpread, 1f), 2f)), 0f, behind.mipmapCount - 1);
        }

        /// <summary>Two shares as one number, for want of room in a vertex.</summary>
        static float Pack(float first, float second) => Mathf.Round(first * 255f) + Mathf.Round(second * 255f) * 256f;

        /// <summary>A colour as one number, for the same reason.</summary>
        static float Pack(Color colour)
        {
            Color32 bytes = colour;
            return bytes.r + bytes.g * 256f + bytes.b * 65536f;
        }
    }
}
