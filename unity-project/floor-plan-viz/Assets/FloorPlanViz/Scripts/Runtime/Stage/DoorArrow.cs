using System.Collections.Generic;
using FloorPlanViz.Geometry;
using FloorPlanViz.Model;
using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>An arrow that leads out of the main door of a model, level with the top of its walls, in the model's metres.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class DoorArrow : MonoBehaviour
    {
        const float Lift = 0.12f;
        const float Dot = 0.36f;
        const float Rim = 0.5f;
        const float Shaft = 0.09f;
        const float Length = 2.1f;
        const float Head = 0.6f;
        const int DotSteps = 28;

        [SerializeField] Color colour;

        readonly List<Vector3> vertices = new();
        readonly List<Color> colours = new();
        readonly List<int> triangles = new();
        Mesh mesh;

        public bool IsShown => gameObject.activeSelf;

        /// <summary>Where it starts, at the door.</summary>
        public Vector3 Foot => transform.position;

        /// <param name="level">The place of the door's level in the building.</param>
        /// <param name="door">Where the door is on the plan.</param>
        /// <param name="facing">The way out, in degrees clockwise from the top of the plan.</param>
        public void Show(FloorPlanModel model, int level, Vector2 door, float facing)
        {
            if (mesh == null)
                Draw();
            var place = model.transform;
            transform.localScale = place.localScale;
            transform.localPosition = place.localPosition + place.localScale.x * new Vector3(door.x, model.HeightsOf(level).y + Lift, door.y);
            transform.localRotation = Quaternion.Euler(0f, facing, 0f);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        void Draw()
        {
            AddQuad(new Vector2(-Shaft, 0f), new Vector2(-Shaft, Length), new Vector2(Shaft, Length), new Vector2(Shaft, 0f));
            AddQuad(new Vector2(-Head * 0.75f, Length), new Vector2(0f, Length + Head), new Vector2(Head * 0.75f, Length), new Vector2(0f, Length));
            AddDisc(Rim, Color.white, 0.01f);
            AddDisc(Dot, colour, 0.02f);
            mesh = new Mesh { name = "Door arrow" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            var first = vertices.Count;
            foreach (var corner in new[] { a, b, c, d })
                Add(corner, 0f, colour);
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        void AddDisc(float radius, Color ink, float height)
        {
            var middle = vertices.Count;
            Add(Vector2.zero, height, ink);
            for (var i = 0; i <= DotSteps; i++)
                Add(Bearing.Towards(360f * i / DotSteps) * radius, height, ink);
            for (var i = 1; i <= DotSteps; i++)
                triangles.AddRange(new[] { middle, middle + i, middle + i + 1 });
        }

        void Add(Vector2 point, float height, Color ink)
        {
            vertices.Add(new Vector3(point.x, height, point.y));
            colours.Add(ink.linear);
        }

        void OnDestroy() => Destroy(mesh);
    }
}
