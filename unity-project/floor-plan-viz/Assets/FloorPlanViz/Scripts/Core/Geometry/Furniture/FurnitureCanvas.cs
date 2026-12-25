using System.Collections.Generic;
using UnityEngine;

namespace FloorPlanViz.Geometry
{
    /// <summary>
    /// Collects the parts of many pieces into one mesh per material. Recipes draw in a piece's own space: x along its
    /// width, y up from the floor and z towards its front, with the origin at the centre of its footprint.
    /// </summary>
    public sealed class FurnitureCanvas
    {
        const float FineRadius = 0.02f;
        const int FineSegments = 8;
        const int RoundSegments = 18;

        readonly Dictionary<FurnitureSlot, MeshData> meshes = new();
        Vector3 origin;
        Quaternion facing = Quaternion.identity;

        public IReadOnlyDictionary<FurnitureSlot, MeshData> Meshes => meshes;

        /// <summary>Moves to the next piece.</summary>
        public void MoveTo(Vector3 position, Quaternion rotation)
        {
            origin = position;
            facing = rotation;
        }

        public void Box(FurnitureSlot slot, Vector3 centre, Vector3 size, float radius = 0f, Vector3 puff = default, Quaternion? tilt = null)
        {
            var rotation = facing * (tilt ?? Quaternion.identity);
            if (radius > 0f)
                Mesh(slot).AddRoundedBox(At(centre), rotation, size, radius, puff, segments: radius > FineRadius ? 2 : 1);
            else
                Mesh(slot).AddBox(At(centre), rotation, size);
        }

        /// <summary>A rectangle facing <paramref name="normal"/>, for the inside of basins.</summary>
        public void Face(FurnitureSlot slot, Vector3 centre, Vector3 normal, Vector3 up, float width, float height) =>
            Mesh(slot).AddFace(At(centre), facing * normal, facing * up, width, height);

        /// <summary>A turned shape from (radius, height) points, bottom to top.</summary>
        public void Lathe(FurnitureSlot slot, Vector3 centre, Vector2[] profile, Vector2? stretch = null, Quaternion? tilt = null, int segments = 24) =>
            Mesh(slot).AddLathe(At(centre), facing * (tilt ?? Quaternion.identity), profile, segments, stretch ?? Vector2.one);

        public void Cylinder(FurnitureSlot slot, Vector3 foot, float radius, float height, float? topRadius = null, Quaternion? tilt = null)
        {
            var top = topRadius ?? radius;
            Lathe(slot, foot, new[] { new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(top, height), new Vector2(0f, height) },
                tilt: tilt, segments: Mathf.Max(radius, top) > FineRadius ? RoundSegments : FineSegments);
        }

        /// <summary>A round bar between two points, for legs, taps and handles.</summary>
        public void Rod(FurnitureSlot slot, Vector3 from, Vector3 to, float radius, float? endRadius = null) =>
            Cylinder(slot, from, radius, Vector3.Distance(from, to), endRadius, Quaternion.FromToRotation(Vector3.up, to - from));

        /// <summary>A rounded rectangle carried up a profile of (offset outwards, height).</summary>
        public void Loft(FurnitureSlot slot, Vector3 centre, Vector2 size, float corner, Vector2[] profile, bool lid = true) =>
            Mesh(slot).AddLoft(At(centre), facing, size, corner, profile, lid);

        public void Leaf(FurnitureSlot slot, Vector3 root, Quaternion direction, float length, float width, float droop) =>
            Mesh(slot).AddLeaf(At(root), facing * direction, length, width, droop);

        Vector3 At(Vector3 local) => origin + facing * local;

        MeshData Mesh(FurnitureSlot slot)
        {
            if (!meshes.TryGetValue(slot, out var mesh))
                meshes[slot] = mesh = new MeshData();
            return mesh;
        }
    }
}
