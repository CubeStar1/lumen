using FloorPlanViz.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A picture that a <see cref="PagePortal"/> shows, and where.</summary>
    public struct PortalStill
    {
        public Texture Picture;
        public Rect Place;

        /// <summary>The plain colour it stands on, which turns into the sky, or null for a picture with a sky of its own.</summary>
        public Color? Paper;

        public float Strength;
    }

    /// <summary>What lies behind a plan's page: the sky, with a still of the model until the live one is there. While the page opens or closes it is a rounded window.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PagePortal : MaskableGraphic
    {
        /// <summary>Room around the window for its shadow.</summary>
        const float Margin = 90f;

        static readonly int UnderId = Shader.PropertyToID("_Under");
        static readonly int OverId = Shader.PropertyToID("_Over");
        static readonly int SkyId = Shader.PropertyToID("_Sky");
        static readonly int UnderPlaceId = Shader.PropertyToID("_UnderPlace");
        static readonly int OverPlaceId = Shader.PropertyToID("_OverPlace");
        static readonly int UnderPaperId = Shader.PropertyToID("_UnderPaper");
        static readonly int OverPaperId = Shader.PropertyToID("_OverPaper");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int WindowId = Shader.PropertyToID("_Window");
        static readonly int ScreenId = Shader.PropertyToID("_Screen");
        static readonly int LookId = Shader.PropertyToID("_Look");

        Material own;
        Rect window;

        public override Material material
        {
            get => own != null ? own : base.material;
            set => base.material = value;
        }

        /// <param name="radius">Of the window's corners.</param>
        /// <param name="screen">What the sky goes across.</param>
        /// <param name="sky">How far the plain colour of the stills has turned into the sky, from 0 to 1.</param>
        public void Draw(Rect shown, float radius, float shadow, Rect screen, float sky, PortalStill under, PortalStill over)
        {
            if (own == null)
            {
                own = new Material(base.material) { name = "Portal of its own" };
                own.SetTexture(SkyId, StageSky.Day);
                SetMaterialDirty();
            }
            Set(UnderId, UnderPlaceId, UnderPaperId, under);
            Set(OverId, OverPlaceId, OverPaperId, over);
            own.SetVector(StrengthId, new Vector4(Strength(under), Strength(over)));
            own.SetVector(WindowId, new Vector4(shown.center.x, shown.center.y, shown.width / 2f, shown.height / 2f));
            own.SetVector(ScreenId, new Vector4(screen.yMin, screen.height));
            own.SetVector(LookId, new Vector4(Mathf.Min(radius, shown.width / 2f, shown.height / 2f), sky, shadow));
            if (window == shown)
                return;
            window = shown;
            SetVerticesDirty();
        }

        static float Strength(PortalStill still) => still.Picture != null ? still.Strength : 0f;

        void Set(int picture, int place, int paper, PortalStill still)
        {
            own.SetTexture(picture, still.Picture != null ? still.Picture : Texture2D.whiteTexture);
            own.SetVector(place, new Vector4(still.Place.xMin, still.Place.yMin, Mathf.Max(still.Place.width, 1f), Mathf.Max(still.Place.height, 1f)));
            var colour = still.Paper ?? Color.clear;
            own.SetVector(paper, new Vector4(colour.r, colour.g, colour.b, still.Paper == null ? 0f : 1f));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 min = window.min - Vector2.one * Margin, max = window.max + Vector2.one * Margin;
            vh.AddVert(new Vector3(min.x, min.y), color, Vector4.zero);
            vh.AddVert(new Vector3(min.x, max.y), color, Vector4.zero);
            vh.AddVert(new Vector3(max.x, max.y), color, Vector4.zero);
            vh.AddVert(new Vector3(max.x, min.y), color, Vector4.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (own != null)
                Destroy(own);
        }
    }
}
