using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FloorPlanViz.Editor
{
    /// <summary>Shapes the fixed parts of a room, one mesh for each material, with textures laid out in metres.</summary>
    sealed class RoomSculptor
    {
        const int Segments = 144;
        const int BevelSteps = 6;

        sealed class Part
        {
            public readonly List<Vector3> Corners = new();
            public readonly List<Vector3> Normals = new();
            public readonly List<Vector2> Uvs = new();
            public readonly List<int> Triangles = new();
        }

        readonly Dictionary<Material, Part> parts = new();

        /// <summary>A block between two opposite corners.</summary>
        public void Block(Material material, Vector3 min, Vector3 max)
        {
            var part = PartOf(material);
            foreach (var normal in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                var up = Mathf.Abs(normal.y) > 0.5f ? Vector3.forward : Vector3.up;
                var right = Vector3.Cross(up, normal);
                var first = part.Corners.Count;
                foreach (var (x, y) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) })
                {
                    var corner = (min + max) / 2f + Vector3.Scale(max - min, normal + right * x + up * y) / 2f;
                    Add(part, corner, normal, new Vector2(Vector3.Dot(corner, right), Vector3.Dot(corner, up)));
                }
                part.Triangles.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
            }
        }

        /// <summary>A round slab standing on <paramref name="foot"/>, with a softened top edge.</summary>
        public void Disc(Material material, Vector3 foot, float radius, float height, float bevel)
        {
            var part = PartOf(material);
            var profile = new List<(Vector2 point, Vector2 normal)> { (new Vector2(radius, 0f), Vector2.right) };
            for (var i = 0; i <= BevelSteps; i++)
            {
                var angle = Mathf.PI / 2f * i / BevelSteps;
                var normal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                profile.Add((new Vector2(radius - bevel, height - bevel) + normal * bevel, normal));
            }
            profile.Add((new Vector2(0f, height), Vector2.up));

            var first = part.Corners.Count;
            for (var i = 0; i <= Segments; i++)
            {
                var turn = i * 2f * Mathf.PI / Segments;
                var way = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
                foreach (var (point, normal) in profile)
                {
                    var corner = foot + way * point.x + Vector3.up * point.y;
                    var uv = normal.y > 0.5f ? new Vector2(corner.x, corner.z) : new Vector2(turn * radius, corner.y);
                    Add(part, corner, way * normal.x + Vector3.up * normal.y, uv);
                }
            }
            for (var i = 0; i < Segments; i++)
            for (var j = 0; j + 1 < profile.Count; j++)
            {
                var a = first + i * profile.Count + j;
                var b = a + profile.Count;
                part.Triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
        }

        /// <summary>Adds the parts to an object. Their meshes are kept together in one asset.</summary>
        public void Build(Transform parent, string path)
        {
            foreach (var (material, part) in parts)
            {
                var name = material.name;
                var mesh = MeshAt(path, name);
                mesh.SetVertices(part.Corners);
                mesh.SetNormals(part.Normals);
                mesh.SetUVs(0, part.Uvs);
                mesh.SetTriangles(part.Triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);

                var body = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                body.transform.SetParent(parent, false);
                body.GetComponent<MeshFilter>().sharedMesh = mesh;
                body.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
        }

        static Mesh MeshAt(string path, string name)
        {
            var mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault(m => m.name == name);
            if (mesh != null)
            {
                mesh.Clear();
                return mesh;
            }
            mesh = new Mesh { name = name };
            if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                AssetDatabase.CreateAsset(mesh, path);
            else
                AssetDatabase.AddObjectToAsset(mesh, path);
            return mesh;
        }

        Part PartOf(Material material)
        {
            if (!parts.TryGetValue(material, out var part))
                parts[material] = part = new Part();
            return part;
        }

        static void Add(Part part, Vector3 corner, Vector3 normal, Vector2 uv)
        {
            part.Corners.Add(corner);
            part.Normals.Add(normal);
            part.Uvs.Add(uv);
        }
    }
}
