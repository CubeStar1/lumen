using FloorPlanViz.Geometry;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Draws parts of rings with soft edges, as an overlay canvas has no smoothing of its own.</summary>
    static class ArcShapes
    {
        const float Feather = 0.6f;
        const float DegreesPerStep = 3f;

        /// <summary>Adds a band between two radii. Angles are in degrees clockwise from up.</summary>
        public static void AddBand(VertexHelper vh, Vector2 centre, float inner, float outer, float from, float to, Color colour)
        {
            var steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - from) / DegreesPerStep));
            var clear = colour.WithAlpha(0f);
            var first = vh.currentVertCount;
            for (var i = 0; i <= steps; i++)
            {
                var way = Bearing.Towards(Mathf.Lerp(from, to, i / (float)steps));
                vh.AddVert(centre + way * (inner - Feather), clear, Vector4.zero);
                vh.AddVert(centre + way * (inner + Feather), colour, Vector4.zero);
                vh.AddVert(centre + way * (outer - Feather), colour, Vector4.zero);
                vh.AddVert(centre + way * (outer + Feather), clear, Vector4.zero);
            }
            for (var i = 0; i < steps; i++)
            for (var strip = 0; strip < 3; strip++)
            {
                var a = first + i * 4 + strip;
                vh.AddTriangle(a, a + 1, a + 5);
                vh.AddTriangle(a, a + 5, a + 4);
            }
        }

        public static void AddLine(VertexHelper vh, Vector2 from, Vector2 to, float thickness, Color colour)
        {
            var along = (to - from).normalized;
            var side = new Vector2(-along.y, along.x);
            var clear = colour.WithAlpha(0f);
            var first = vh.currentVertCount;
            foreach (var end in new[] { from, to })
            {
                vh.AddVert(end - side * (thickness / 2f + Feather), clear, Vector4.zero);
                vh.AddVert(end - side * Mathf.Max(0f, thickness / 2f - Feather), colour, Vector4.zero);
                vh.AddVert(end + side * Mathf.Max(0f, thickness / 2f - Feather), colour, Vector4.zero);
                vh.AddVert(end + side * (thickness / 2f + Feather), clear, Vector4.zero);
            }
            for (var strip = 0; strip < 3; strip++)
            {
                var a = first + strip;
                vh.AddTriangle(a, a + 1, a + 5);
                vh.AddTriangle(a, a + 5, a + 4);
            }
        }

        public static void AddTriangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color colour)
        {
            var first = vh.currentVertCount;
            vh.AddVert(a, colour, Vector4.zero);
            vh.AddVert(b, colour, Vector4.zero);
            vh.AddVert(c, colour, Vector4.zero);
            vh.AddTriangle(first, first + 1, first + 2);
        }
    }
}
