using UnityEngine;

namespace FloorPlanViz.Geometry
{
    public readonly struct DoorMeshes
    {
        public readonly MeshData Body;
        public readonly MeshData Handles;
        public readonly MeshData Glass;

        public DoorMeshes(MeshData body, MeshData handles, MeshData glass)
        {
            Body = body;
            Handles = handles;
            Glass = glass;
        }
    }

    /// <summary>Models a door leaf in its own space: the hinge edge at the origin, x across the leaf, y up and z through it.</summary>
    public static class DoorMeshBuilder
    {
        const float Thickness = DoorPlanner.LeafThickness;
        const float Stile = 0.11f;
        const float GlazedStile = 0.07f;
        const float BottomRail = 0.2f;
        const float LockRailHeight = 0.95f;
        const float PanelThickness = 0.018f;
        const float HandleHeight = 1.02f;

        public static DoorMeshes Build(Vector2 size, bool glazed)
        {
            var meshes = new DoorMeshes(new MeshData(), new MeshData(), new MeshData());
            var stile = Mathf.Min(glazed ? GlazedStile : Stile, size.x * 0.2f);
            var foot = glazed ? stile : BottomRail;
            var inner = size.x - stile * 2f;

            Board(meshes.Body, stile / 2f, size.y / 2f, stile, size.y);
            Board(meshes.Body, size.x - stile / 2f, size.y / 2f, stile, size.y);
            Rail(meshes.Body, size.x / 2f, foot / 2f, inner, foot);
            Rail(meshes.Body, size.x / 2f, size.y - stile / 2f, inner, stile);
            if (glazed)
            {
                Slab(meshes.Glass, size.x / 2f, (foot + size.y - stile) / 2f, inner, size.y - stile - foot, 0.01f);
                AddPull(meshes.Handles, size.x - stile / 2f);
                return meshes;
            }

            Rail(meshes.Body, size.x / 2f, LockRailHeight, inner, stile);
            Panel(meshes.Body, size.x / 2f, foot, LockRailHeight - stile / 2f, inner);
            Panel(meshes.Body, size.x / 2f, LockRailHeight + stile / 2f, size.y - stile, inner);
            AddLever(meshes.Handles, size.x - stile * 0.5f);
            return meshes;
        }

        static void Board(MeshData mesh, float x, float y, float width, float height) =>
            mesh.AddRoundedBox(new Vector3(x, y, 0f), Quaternion.identity, new Vector3(width, height, Thickness), 0.003f, Vector3.zero, segments: 1);

        static void Rail(MeshData mesh, float x, float y, float width, float height) =>
            mesh.AddBox(new Vector3(x, y, 0f), Quaternion.identity, new Vector3(width + 0.006f, height, Thickness - 0.002f));

        static void Panel(MeshData mesh, float x, float bottom, float top, float width) => Slab(mesh, x, (bottom + top) / 2f, width, top - bottom, PanelThickness);

        static void Slab(MeshData mesh, float x, float y, float width, float height, float thickness) =>
            mesh.AddBox(new Vector3(x, y, 0f), Quaternion.identity, new Vector3(width + 0.004f, height + 0.004f, thickness));

        static void AddLever(MeshData mesh, float x)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                var outwards = Quaternion.Euler(side * 90f, 0f, 0f);
                var rose = new Vector3(x, HandleHeight, side * Thickness / 2f);
                mesh.AddLathe(rose, outwards, new[] { new Vector2(0.026f, 0f), new Vector2(0.026f, 0.007f), new Vector2(0f, 0.009f) }, 20, Vector2.one);
                mesh.AddLathe(rose, outwards, new[] { new Vector2(0.009f, 0f), new Vector2(0.009f, 0.048f), new Vector2(0f, 0.048f) }, 12, Vector2.one);
                mesh.AddRoundedBox(rose + new Vector3(-0.052f, 0f, side * 0.046f), Quaternion.identity, new Vector3(0.125f, 0.018f, 0.012f), 0.005f);
            }
        }

        static void AddPull(MeshData mesh, float x)
        {
            foreach (var side in new[] { -1f, 1f })
                mesh.AddRoundedBox(new Vector3(x, HandleHeight, side * (Thickness / 2f + 0.012f)), Quaternion.identity, new Vector3(0.018f, 0.3f, 0.024f), 0.006f);
        }
    }
}
