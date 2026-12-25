using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Draws a top-down 2D view of one level: room fills, furniture, walls, openings, stairs and columns.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlanOutlineGraphic : MaskableGraphic
    {
        const float Margin = 0.9f;
        const float MinWallPixels = 2.5f;
        const float WindowLine = 0.35f;
        const float OutdoorAlpha = 0.45f;

        static readonly Color WallColour = Theme.Hex(0x2C2C2E);
        static readonly Color WindowColour = Theme.Hex(0x64A8FF);
        static readonly Color StepColour = Theme.Hex(0xF4F2EE);
        static readonly Color StepLine = Theme.Hex(0x8E8E93);
        static readonly Color FurnitureColour = Color.white.WithAlpha(0.6f);
        static readonly Color FurnitureLine = Theme.Hex(0x6E6E73);
        const float StepLinePixels = 1f;
        const float FurnitureLinePixels = 1.2f;
        const float DashPixels = 5f;

        const float DrawSeconds = 1.1f;
        const float WallsDone = 0.7f;
        const float WallStagger = 0.55f;

        LevelGeometry level;
        PlanBounds bounds;
        float drawn = 1f;
        float fill = 1f;

        public void SetGeometry(LevelGeometry value, PlanBounds frame)
        {
            level = value;
            bounds = frame;
            Draw();
        }

        /// <summary>Plays the drawing from the start: walls trace themselves out one after another, then the rooms fill in.</summary>
        public void Draw()
        {
            drawn = 0f;
            SetVerticesDirty();
        }

        void Update()
        {
            if (drawn >= 1f)
                return;
            drawn = Mathf.Min(1f, drawn + Mathf.Min(Time.unscaledDeltaTime, 1f / 30f) / DrawSeconds);
            SetVerticesDirty();
        }

        /// <summary>How much of the wall at this place in the order has been traced.</summary>
        float Traced(int index)
        {
            var start = WallStagger * index / Mathf.Max(1, level.Walls.Count);
            return Motion.EaseOut((drawn / WallsDone - start) / (1f - WallStagger));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (level == null || level.Rooms.Count == 0)
                return;

            fill = Mathf.SmoothStep(0f, 1f, (drawn - 0.35f) / 0.65f);
            var rect = rectTransform.rect;
            var size = bounds.Size;
            var scale = Mathf.Min(rect.width / size.x, rect.height / size.y) * Margin;
            var centre = (bounds.Min.ToVector2() + bounds.Max.ToVector2()) / 2f;
            Vector2 ToRect(Vector2 p) => rect.center + (p - centre) * scale;

            foreach (var room in level.Rooms)
            {
                var colour = RoomStyle.Colour(room.Type);
                if (room.Outdoor)
                    colour.a *= OutdoorAlpha;
                AddPolygon(vh, room.Polygon.Select(p => ToRect(p.ToVector2())).ToList(), Faded(colour));
            }

            foreach (var stair in level.Stairs)
            {
                var shapes = stair.Steps.Select(s => s.Corners).Concat(stair.Landings.Select(l => l.Polygon)).ToList();
                if (stair.Steps.Count == 0)
                    shapes.Add(stair.Footprint);
                foreach (var shape in shapes.Where(s => s.Count >= 3))
                {
                    var points = shape.Select(p => ToRect(p.ToVector2())).ToList();
                    AddPolygon(vh, points, Faded(StepColour));
                    for (var i = 0; i < points.Count; i++)
                        AddSegment(vh, points[i], points[(i + 1) % points.Count], StepLinePixels, Faded(StepLine), extend: false);
                }
            }

            foreach (var fixture in level.Fixtures.OrderByDescending(f => f.Type == FixtureType.Rug))
            {
                var corners = fixture.Corners().Select(ToRect).ToList();
                AddPolygon(vh, corners, Faded(FurnitureColour));
                for (var i = 0; i < corners.Count; i++)
                    AddOutline(vh, corners[i], corners[(i + 1) % corners.Count], dashed: fixture.Source == FixtureSource.Suggested);
            }

            foreach (var column in level.Columns)
            {
                var half = column.Size / 2f;
                var c = column.Position.ToVector2();
                AddPolygon(vh, new List<Vector2>
                {
                    ToRect(c + new Vector2(-half, -half)), ToRect(c + new Vector2(half, -half)),
                    ToRect(c + new Vector2(half, half)), ToRect(c + new Vector2(-half, half)),
                }, Faded(WallColour));
            }

            for (var index = 0; index < level.Walls.Count; index++)
            {
                var wall = level.Walls[index];
                var traced = Traced(index);
                if (traced <= 0f)
                    continue;
                var start = wall.Start.ToVector2();
                var direction = (wall.End.ToVector2() - start).normalized;
                var thickness = Mathf.Max(wall.Thickness * scale, MinWallPixels);
                AddSegment(vh, ToRect(start), ToRect(Vector2.Lerp(start, wall.End.ToVector2(), traced)), thickness, WallColour);
                if (traced < 1f)
                    continue;

                foreach (var opening in wall.Openings)
                {
                    var from = ToRect(start + direction * (opening.Offset - opening.Width / 2f));
                    var to = ToRect(start + direction * (opening.Offset + opening.Width / 2f));
                    if (opening.Type != OpeningType.Window)
                        AddSegment(vh, from, to, thickness * 1.1f, Theme.Surface, extend: false);
                    else
                    {
                        AddSegment(vh, from, to, thickness * 1.02f, Theme.Surface, extend: false);
                        AddSegment(vh, from, to, thickness * WindowLine, WindowColour, extend: false);
                    }
                }
            }
        }

        /// <summary>One edge of a piece of furniture; suggested pieces are dashed.</summary>
        void AddOutline(VertexHelper vh, Vector2 from, Vector2 to, bool dashed)
        {
            if (!dashed)
            {
                AddSegment(vh, from, to, FurnitureLinePixels, Faded(FurnitureLine));
                return;
            }
            var dashes = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(from, to) / (DashPixels * 2f)));
            for (var i = 0; i < dashes; i++)
                AddSegment(vh, Vector2.Lerp(from, to, i / (float)dashes), Vector2.Lerp(from, to, (i + 0.5f) / dashes), FurnitureLinePixels, Faded(FurnitureLine), extend: false);
        }

        Color Faded(Color colour) => colour.WithAlpha(colour.a * fill);

        static void AddPolygon(VertexHelper vh, List<Vector2> points, Color colour)
        {
            var start = vh.currentVertCount;
            foreach (var point in points)
                vh.AddVert(point, colour, Vector4.zero);

            var triangles = PolygonTriangulator.Triangulate(points);
            for (var i = 0; i < triangles.Count; i += 3)
                vh.AddTriangle(start + triangles[i], start + triangles[i + 1], start + triangles[i + 2]);
        }

        static void AddSegment(VertexHelper vh, Vector2 from, Vector2 to, float thickness, Color colour, bool extend = true)
        {
            var along = (to - from).normalized;
            var side = new Vector2(-along.y, along.x) * (thickness / 2f);
            if (extend)
            {
                from -= along * (thickness / 2f);
                to += along * (thickness / 2f);
            }

            var start = vh.currentVertCount;
            vh.AddVert(from - side, colour, Vector4.zero);
            vh.AddVert(from + side, colour, Vector4.zero);
            vh.AddVert(to + side, colour, Vector4.zero);
            vh.AddVert(to - side, colour, Vector4.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
