using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// A sheet of glass with rounded corners. Over a <see cref="GlassBackdrop"/> it frosts and bends the picture there; anywhere else it is a
    /// plain, slightly see-through sheet with the same rim and shadow.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GlassPanel : MaskableGraphic
    {
        /// <summary>Room around the sheet for its shadow.</summary>
        const float Margin = 30f;

        /// <summary>How far a single level of the softened picture spreads, in its texels, for each doubling of its size.</summary>
        const float LevelSpread = 0.645f;

        [SerializeField] GlassLook look;
        [SerializeField] float radius = 22f;
        [SerializeField] GlassBackdrop backdrop;

        Color? tint;
        Texture behind;
        Vector4 spot;

        public override Texture mainTexture => behind != null ? behind : s_WhiteTexture;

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
            if (!isOver || place == spot)
                return;
            spot = place;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var recipe = GlassRecipe.For(look);
            var rect = rectTransform.rect;
            var half = rect.size / 2f;
            var corner = Mathf.Min(radius, half.x, half.y);
            var bend = new Vector4(corner, recipe.Bevel, recipe.Bend, behind != null ? BlurLevel(recipe.Frost) : -recipe.Solid);
            var finish = new Vector4(recipe.Wash, recipe.Shine, recipe.Shadow, Pack(tint ?? recipe.Tint));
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

        /// <summary>A colour as one number, for want of room in a vertex.</summary>
        static float Pack(Color colour)
        {
            Color32 bytes = colour;
            return bytes.r + bytes.g * 256f + bytes.b * 65536f;
        }
    }
}
