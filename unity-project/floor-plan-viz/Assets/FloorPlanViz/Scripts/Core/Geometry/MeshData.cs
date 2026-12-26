using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FloorPlanViz.Geometry
{
    public readonly struct SurfacePoint
    {
        public readonly Vector3 Position;
        public readonly Vector3 Normal;
        public readonly Vector2 Uv;

        public SurfacePoint(Vector3 position, Vector3 normal, Vector2 uv)
        {
            Position = position;
            Normal = normal;
            Uv = uv;
        }
    }

    /// <summary>Accumulates faces and turns them into a single mesh. UVs are in metres, and flat faces take theirs from their position so neighbouring faces line up.</summary>
    public sealed class MeshData
    {
        readonly List<Vector3> vertices = new();
        readonly List<Vector3> normals = new();
        readonly List<Vector2> uvs = new();
        readonly List<int> triangles = new();

        public bool IsEmpty => vertices.Count == 0;
        public int TriangleCount => triangles.Count / 3;

        public void AddBox(Vector3 center, Quaternion rotation, Vector3 size, bool includeTop = true)
        {
            var x = rotation * Vector3.right;
            var y = rotation * Vector3.up;
            var z = rotation * Vector3.forward;
            var half = size / 2f;

            AddFace(center + x * half.x, x, y, size.z, size.y);
            AddFace(center - x * half.x, -x, y, size.z, size.y);
            if (includeTop)
                AddFace(center + y * half.y, y, z, size.x, size.z);
            AddFace(center - y * half.y, -y, z, size.x, size.z);
            AddFace(center + z * half.z, z, y, size.x, size.y);
            AddFace(center - z * half.z, -z, y, size.x, size.y);
        }

        /// <summary>Adds a rectangle centred on <paramref name="center"/>, visible from the side its normal points to.</summary>
        public void AddFace(Vector3 center, Vector3 normal, Vector3 up, float width, float height)
        {
            var across = Vector3.Cross(normal, up);
            var right = across * (width / 2f);
            var top = up * (height / 2f);
            var start = vertices.Count;

            void Corner(Vector3 position) => AddVertex(position, normal, new Vector2(Vector3.Dot(position, across), Vector3.Dot(position, up)));
            Corner(center - right + top);
            Corner(center + right + top);
            Corner(center + right - top);
            Corner(center - right - top);
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        /// <summary>Adds a smooth patch of <paramref name="columns"/> by <paramref name="rows"/> points, columns running to the viewer's right and rows up.</summary>
        public void AddPatch(int columns, int rows, System.Func<int, int, SurfacePoint> point)
        {
            var start = vertices.Count;
            for (var row = 0; row < rows; row++)
            for (var column = 0; column < columns; column++)
            {
                var p = point(column, row);
                AddVertex(p.Position, p.Normal, p.Uv);
            }
            for (var row = 0; row + 1 < rows; row++)
            for (var column = 0; column + 1 < columns; column++)
            {
                var corner = start + row * columns + column;
                triangles.AddRange(new[] { corner, corner + columns, corner + columns + 1, corner, corner + columns + 1, corner + 1 });
            }
        }

        /// <summary>Adds a horizontal polygon given in plan coordinates (plan y maps to world z).</summary>
        public void AddPolygon(IReadOnlyList<Vector2> polygon, float height, bool faceUp, bool turnUv = false) =>
            AddTriangulated(polygon, PolygonTriangulator.Triangulate(polygon), height, faceUp, turnUv);

        void AddTriangulated(IReadOnlyList<Vector2> polygon, List<int> indices, float height, bool faceUp, bool turnUv)
        {
            var normal = faceUp ? Vector3.up : Vector3.down;
            var start = vertices.Count;
            foreach (var p in polygon)
                AddVertex(new Vector3(p.x, height, p.y), normal, turnUv ? new Vector2(p.y, -p.x) : p);

            for (var i = 0; i < indices.Count; i += 3)
            {
                if (faceUp)
                    triangles.AddRange(new[] { start + indices[i], start + indices[i + 2], start + indices[i + 1] });
                else
                    triangles.AddRange(new[] { start + indices[i], start + indices[i + 1], start + indices[i + 2] });
            }
        }

        /// <summary>Adds a horizontal polygon with holes, in plan coordinates.</summary>
        public void AddPolygon(IReadOnlyList<Vector2> outer, IReadOnlyList<IReadOnlyList<Vector2>> holes, float height, bool faceUp, bool turnUv = false)
        {
            if (holes.Count == 0)
            {
                AddPolygon(outer, height, faceUp, turnUv);
                return;
            }
            var indices = PolygonTriangulator.Triangulate(outer, holes, out var ring);
            AddTriangulated(ring, indices, height, faceUp, turnUv);
        }

        /// <summary>A vertical quad from plan point a to b, facing right of a to b: outward for a counter-clockwise ring, into a clockwise one.</summary>
        public void AddSide(Vector2 a, Vector2 b, float bottom, float top)
        {
            var along = b - a;
            if (along.sqrMagnitude < 1e-8f || top - bottom < 1e-5f)
                return;
            var normal = new Vector3(along.y, 0f, -along.x).normalized;
            var mid = (a + b) / 2f;
            AddFace(new Vector3(mid.x, (bottom + top) / 2f, mid.y), normal, Vector3.up, along.magnitude, top - bottom);
        }

        /// <summary>A solid whose top is the polygon at <paramref name="top"/>, with vertical sides down to <paramref name="bottom"/>.</summary>
        public void AddPrism(IReadOnlyList<Vector2> polygon, float bottom, float top)
        {
            var ring = PolygonTriangulator.Oriented(polygon, counterClockwise: true);
            AddPolygon(ring, top, faceUp: true);
            for (var i = 0; i < ring.Count; i++)
                AddSide(ring[i], ring[(i + 1) % ring.Count], bottom, top);
        }

        /// <summary>A prism on four corners whose underside slopes from its first edge to the opposite one.</summary>
        public void AddWedge(IReadOnlyList<Vector2> corners, float bottom, float bottomBack, float top)
        {
            var bottoms = new[] { bottom, bottom, bottomBack, bottomBack };
            Vector3 At(int i, float height) => new(corners[i % 4].x, height, corners[i % 4].y);

            AddPolygon(corners, top, faceUp: true);
            for (var i = 0; i < 4; i++)
                AddQuad(At(i, top), At(i + 1, top), At(i + 1, bottoms[(i + 1) % 4]), At(i, bottoms[i]));
            AddQuad(At(0, bottom), At(1, bottom), At(2, bottomBack), At(3, bottomBack));
        }

        /// <summary>A sloping polygon whose corners run counter-clockwise from above, its texture laid up the slope.</summary>
        public void AddSlope(IReadOnlyList<Vector3> corners, bool faceUp)
        {
            var normal = Vector3.zero;
            for (var i = 0; i < corners.Count; i++)
                normal -= Vector3.Cross(corners[i], corners[(i + 1) % corners.Count]);
            normal = normal.sqrMagnitude < 1e-10f ? Vector3.up : normal.normalized;
            var across = Vector3.Cross(Vector3.up, normal);
            across = across.sqrMagnitude < 1e-8f ? Vector3.right : across.normalized;
            var upSlope = Vector3.Cross(normal, across);

            var plan = new List<Vector2>(corners.Count);
            foreach (var corner in corners)
                plan.Add(new Vector2(corner.x, corner.z));
            var indices = PolygonTriangulator.Triangulate(plan);
            var start = vertices.Count;
            foreach (var corner in corners)
                AddVertex(corner, faceUp ? normal : -normal, new Vector2(Vector3.Dot(corner, across), Vector3.Dot(corner, upSlope)));
            for (var i = 0; i < indices.Count; i += 3)
            {
                var (second, third) = faceUp ? (indices[i + 2], indices[i + 1]) : (indices[i + 1], indices[i + 2]);
                triangles.AddRange(new[] { start + indices[i], start + second, start + third });
            }
        }

        /// <summary>A flat quad given clockwise as seen from its visible side, its second edge running down.</summary>
        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var normal = Vector3.Cross(b - a, c - a).normalized;
            if (normal == Vector3.zero)
                return;
            var across = (b - a).normalized;
            var up = Vector3.Cross(across, normal);
            var start = vertices.Count;
            foreach (var corner in new[] { a, b, c, d })
                AddVertex(corner, normal, new Vector2(Vector3.Dot(corner, across), Vector3.Dot(corner, up)));
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        /// <summary>A bar of square section from <paramref name="a"/> to <paramref name="b"/>.</summary>
        public void AddBar(Vector3 a, Vector3 b, float size)
        {
            var along = b - a;
            if (along.sqrMagnitude < 1e-8f)
                return;
            var up = Mathf.Abs(Vector3.Dot(along.normalized, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;
            AddBox((a + b) / 2f, Quaternion.LookRotation(along, up), new Vector3(size, size, along.magnitude));
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > ushort.MaxValue)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        void AddVertex(Vector3 position, Vector3 normal, Vector2 uv)
        {
            vertices.Add(position);
            normals.Add(normal);
            uvs.Add(uv);
        }
    }
}
