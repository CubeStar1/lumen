using System.Collections.Generic;
using FloorPlanViz.Geometry;
using FloorPlanViz.Model;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>A compass lying on the ground around the model, in the model's metres.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class CompassRing : MonoBehaviour
    {
        const float Clearance = 0.9f;
        const float WidthShare = 0.15f;
        const float ArrowShare = 0.1f;
        const float Gap = 0.45f;
        const float LetterShare = 1.05f;
        const float SpokeShare = 0.006f;
        const float Lift = 0.004f;
        const int Steps = 14;

        /// <summary>The ring in the app's dark look.</summary>
        static readonly Color DarkMajor = new(0.34f, 0.375f, 0.45f);
        static readonly Color DarkMinor = new(0.3f, 0.332f, 0.4f);
        static readonly Color DarkSpoke = new(0.4f, 0.435f, 0.51f);

        [SerializeField] TextMeshPro[] letters;
        [SerializeField] Color major;
        [SerializeField] Color minor;
        [SerializeField] Color north;
        [SerializeField] Color spoke;
        [SerializeField] Transform viewer;

        readonly List<Vector3> vertices = new();
        readonly List<Color> colours = new();
        readonly List<int> triangles = new();
        Mesh mesh;
        CompassInk ink;
        float middle;

        public bool IsShown => gameObject.activeSelf;

        /// <summary>Whoever looks at it, whom the letters turn to.</summary>
        public Transform Viewer
        {
            set => viewer = value;
        }

        /// <summary>How far from the middle of the stage it reaches.</summary>
        public float Reach { get; private set; }

        /// <summary>The spot on the ring that is closest to the viewer.</summary>
        public Vector3 Front
        {
            get
            {
                var way = Vector3.ProjectOnPlane(viewer.position - transform.position, Vector3.up);
                return transform.position + way.normalized * middle * transform.lossyScale.x;
            }
        }

        /// <summary>Lays the compass around a model.</summary>
        /// <param name="top">The bearing of the plan's top.</param>
        /// <param name="centre">The point of the plan that directions are seen from.</param>
        public void Show(FloorPlanModel model, float top, Vector2 centre)
        {
            var place = model.transform;
            var scale = place.localScale.x;
            transform.localScale = Vector3.one * scale;
            transform.localPosition = place.localPosition + new Vector3(centre.x * scale, -model.BaseThickness * scale + Lift, centre.y * scale);

            var inner = Radius(model.Geometry.Bounds.Min.ToVector2(), model.Geometry.Bounds.Max.ToVector2(), centre) + Clearance;
            var outer = inner * (1f + WidthShare);
            Reach = outer * (1f + ArrowShare) * scale + new Vector2(transform.localPosition.x, transform.localPosition.z).magnitude;
            middle = (inner + outer) / 2f;
            Draw(top, inner, outer);
            (ink ??= new CompassInk(letters)).Paint();
            for (var i = 0; i < letters.Length; i++)
            {
                var way = Bearing.OnPlan(i * Bearing.Sector, top) * (inner + outer) / 2f;
                letters[i].transform.localPosition = new Vector3(way.x, 0.03f, way.y);
                letters[i].fontSize = (outer - inner) * LetterShare * 5f;
            }
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>From a point to the farthest corner of a box.</summary>
        public static float Radius(Vector2 min, Vector2 max, Vector2 centre) => Vector2.Max(max - centre, centre - min).magnitude;

        void Draw(float top, float inner, float outer)
        {
            vertices.Clear();
            colours.Clear();
            triangles.Clear();
            var (even, odd, line) = Appearance.IsDark ? (DarkMajor, DarkMinor, DarkSpoke) : (major, minor, spoke);
            for (var i = 0; i < Bearing.Sectors; i++)
            {
                var from = (i - 0.5f) * Bearing.Sector + Gap;
                var to = (i + 0.5f) * Bearing.Sector - Gap;
                var colour = i % 2 == 0 ? even : odd;
                for (var step = 0; step < Steps; step++)
                {
                    var a = Bearing.OnPlan(Mathf.Lerp(from, to, step / (float)Steps), top);
                    var b = Bearing.OnPlan(Mathf.Lerp(from, to, (step + 1f) / Steps), top);
                    AddQuad(a * inner, a * outer, b * outer, b * inner, colour);
                }
                var edge = Bearing.OnPlan((i + 0.5f) * Bearing.Sector, top);
                var side = new Vector2(edge.y, -edge.x) * (inner * SpokeShare / 2f);
                AddQuad(-side, edge * inner - side, edge * inner + side, side, line);
            }
            var tip = Bearing.OnPlan(0f, top);
            var across = new Vector2(tip.y, -tip.x) * (outer * ArrowShare * 0.55f);
            var foot = tip * (outer * 1.02f);
            AddQuad(foot - across, tip * (outer * (1.02f + ArrowShare)), foot + across, foot, north);

            if (mesh == null)
                GetComponent<MeshFilter>().sharedMesh = mesh = new Mesh { name = "Compass ring" };
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
        }

        void AddQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour)
        {
            var first = vertices.Count;
            foreach (var corner in new[] { a, b, c, d })
            {
                vertices.Add(new Vector3(corner.x, 0f, corner.y));
                colours.Add(colour.linear);
            }
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        /// <summary>Keeps the letters the right way up for whoever is looking.</summary>
        void LateUpdate()
        {
            var turn = Quaternion.Euler(90f, viewer.eulerAngles.y, 0f);
            foreach (var letter in letters)
                letter.transform.rotation = turn;
        }

        void OnDestroy() => Destroy(mesh);
    }
}
