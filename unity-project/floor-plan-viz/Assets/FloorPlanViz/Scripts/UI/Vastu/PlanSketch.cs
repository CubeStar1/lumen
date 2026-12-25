using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The outlines of a floor's rooms and its main door, small and in one colour.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlanSketch : MaskableGraphic
    {
        const float Line = 1.6f;
        const float DoorLine = 6f;
        const float DoorMetres = 1f;

        IReadOnlyList<RoomData> rooms = new List<RoomData>();
        VastuEntrance door;

        public void Show(IReadOnlyList<RoomData> shown, VastuEntrance entrance)
        {
            (rooms, door) = (shown, entrance);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var corners = rooms.SelectMany(r => r.Polygon).Select(p => p.ToVector2()).ToList();
            if (corners.Count == 0)
                return;
            var (min, max) = (corners.Aggregate(Vector2.Min), corners.Aggregate(Vector2.Max));
            var scale = rectTransform.rect.width / (max - min).magnitude;
            Vector2 Locate(Vector2 point) => rectTransform.rect.center + (point - (min + max) / 2f) * scale;
            foreach (var room in rooms)
            for (var i = 0; i < room.Polygon.Count; i++)
                ArcShapes.AddLine(vh, Locate(room.Polygon[i].ToVector2()), Locate(room.Polygon[(i + 1) % room.Polygon.Count].ToVector2()), Line, color);
            if (door == null)
                return;
            var outwards = Geometry.Bearing.Towards(door.Facing);
            var half = new Vector2(outwards.y, -outwards.x) * (DoorMetres / 2f);
            var at = door.Position.ToVector2();
            ArcShapes.AddLine(vh, Locate(at - half), Locate(at + half), DoorLine, Theme.Hologram);
        }
    }
}
