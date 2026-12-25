using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A bar divided between rooms by their share of the floor, in the colours they have in the list and on the floor plan.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AreaBar : MaskableGraphic
    {
        const float Gap = 2f;

        IReadOnlyList<RoomData> rooms = new List<RoomData>();

        /// <param name="shown">The rooms to divide the bar between, in order.</param>
        public void Show(IReadOnlyList<RoomData> shown)
        {
            rooms = shown;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var total = rooms.Sum(r => r.Area);
            if (total <= 0f)
                return;
            var rect = rectTransform.rect;
            var length = rect.width - Gap * (rooms.Count - 1);
            var x = rect.xMin;
            foreach (var room in rooms)
            {
                var width = Mathf.Max(0f, length * room.Area / total);
                var corner = vh.currentVertCount;
                var colour = RoomStyle.Strong(room.Type);
                vh.AddVert(new Vector3(x, rect.yMin), colour, Vector4.zero);
                vh.AddVert(new Vector3(x, rect.yMax), colour, Vector4.zero);
                vh.AddVert(new Vector3(x + width, rect.yMax), colour, Vector4.zero);
                vh.AddVert(new Vector3(x + width, rect.yMin), colour, Vector4.zero);
                vh.AddTriangle(corner, corner + 1, corner + 2);
                vh.AddTriangle(corner, corner + 2, corner + 3);
                x += width + Gap;
            }
        }
    }
}
