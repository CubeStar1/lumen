using System.Collections.Generic;
using FloorPlanViz.Geometry;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;

namespace FloorPlanViz.AR
{
    /// <summary>
    /// Shows the surface that has been found as a field of hexagonal columns that rise where it is known, roll like terrain, lie down into a
    /// landing pad where the model will stand, and are swept away when it is placed. Terraform.shader draws them.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SurfaceScan : MonoBehaviour
    {
        /// <summary>Cells each way. Even, as every other row is shifted by half a cell.</summary>
        const int Across = 48;
        const float Pitch = 0.05f;
        const float RowPitch = Pitch * 0.8660254f;
        const float Radius = Across / 2 * RowPitch;

        const float GrowSeconds = 0.75f;
        const float SpreadSpeed = 1.1f;
        const float FollowSpeed = 7f;
        const float FlattenSpeed = 3.5f;
        const float BurstSpeed = 1.7f;

        static readonly int CellsId = Shader.PropertyToID("_Cells");
        static readonly int WindowId = Shader.PropertyToID("_Window");
        static readonly int FocusId = Shader.PropertyToID("_Focus");
        static readonly int PadId = Shader.PropertyToID("_Pad");
        static readonly int BurstId = Shader.PropertyToID("_Burst");

        readonly float[] grown = new float[Across * Across];
        readonly bool[] known = new bool[Across * Across];
        readonly Vector2Int[] cells = new Vector2Int[Across * Across];
        readonly List<Vector2> outline = new();

        MeshRenderer view;
        MaterialPropertyBlock block;
        Texture2D texture;
        ARPlane plane;
        Vector2 seed;
        Vector2 focus;
        Vector2 pad;
        Vector2 burst;
        Vector2? aim;
        float flatness;
        float spread;
        float age;
        float burstAt = -1f;

        /// <summary>How far from its middle the landing pad reaches, in metres.</summary>
        public float PadRadius { get; set; } = 0.25f;

        bool IsBursting => burstAt >= 0f;

        void Awake()
        {
            view = GetComponent<MeshRenderer>();
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            GetComponent<MeshFilter>().sharedMesh = Field();
            block = new MaterialPropertyBlock();
            texture = new Texture2D(Across, Across, TextureFormat.RFloat, false) { name = "Scanned cells", filterMode = FilterMode.Point };
            Hide();
        }

        void OnDestroy()
        {
            Destroy(texture);
            Destroy(GetComponent<MeshFilter>().sharedMesh);
        }

        /// <summary>Shows a surface, starting the field afresh when it is another one than before.</summary>
        /// <param name="target">Where on it the model would land, or null while the viewer looks elsewhere.</param>
        public void Show(ARPlane surface, Vector3? target)
        {
            if (IsBursting)
                return;
            if (plane != surface)
                Begin(surface, target ?? surface.center);
            aim = target is { } point ? OnSurface(point) : null;
        }

        /// <summary>Sweeps the field away from where the model was placed.</summary>
        public void Burst(Vector3 from)
        {
            if (plane == null)
                return;
            burst = OnSurface(from);
            burstAt = 0f;
            plane = null;
        }

        public void Hide()
        {
            plane = null;
            burstAt = -1f;
            view.enabled = false;
        }

        void Begin(ARPlane surface, Vector3 from)
        {
            plane = surface;
            transform.SetPositionAndRotation(surface.center, Quaternion.identity);
            seed = focus = pad = OnSurface(from);
            flatness = spread = age = 0f;
            System.Array.Clear(grown, 0, grown.Length);
            view.enabled = true;
        }

        void LateUpdate()
        {
            if (!view.enabled)
                return;
            var step = Time.deltaTime;
            age += step;
            if (IsBursting)
                burstAt += step * BurstSpeed;
            else if (plane == null)
                Hide();
            if (burstAt > Radius * 2f)
                Hide();
            if (!view.enabled)
                return;

            if (aim is { } point)
            {
                var follow = 1f - Mathf.Exp(-FollowSpeed * step);
                focus = Vector2.Lerp(focus, point, follow);
                pad = Vector2.Lerp(pad, point, flatness > 0.05f ? follow : 1f);
            }
            flatness = Mathf.MoveTowards(flatness, aim.HasValue && spread > PadRadius * 1.6f ? 1f : 0f, step * FlattenSpeed);
            spread += step * SpreadSpeed;
            var first = FirstCell();
            Grow(first, step);
            Apply(first);
        }

        /// <summary>Raises the cells that lie on the known part of the surface, spreading out from where it was first seen.</summary>
        void Grow(Vector2Int first, float step)
        {
            if (plane != null)
                ReadOutline();
            for (var y = 0; y < Across; y++)
            for (var x = 0; x < Across; x++)
            {
                var cell = new Vector2Int(first.x + x, first.y + y);
                var index = Wrap(cell.y) * Across + Wrap(cell.x);
                if (cells[index] != cell)
                {
                    cells[index] = cell;
                    grown[index] = 0f;
                }
                var middle = Middle(cell);
                if (plane != null)
                    known[index] = PolygonTriangulator.Contains(outline, middle) && Vector2.Distance(middle, seed) < spread;
                grown[index] = Mathf.MoveTowards(grown[index], known[index] ? 1f : 0f, step / GrowSeconds);
            }
        }

        void Apply(Vector2Int first)
        {
            texture.SetPixelData(grown, 0);
            texture.Apply(false);
            block.SetTexture(CellsId, texture);
            block.SetVector(WindowId, new Vector4(first.x, first.y, Across, Pitch));
            block.SetVector(FocusId, new Vector4(focus.x, focus.y, Radius, age));
            block.SetVector(PadId, new Vector4(pad.x, pad.y, PadRadius, Mathf.SmoothStep(0f, 1f, flatness)));
            block.SetVector(BurstId, new Vector4(burst.x, burst.y, burstAt, IsBursting ? 1f : 0f));
            view.SetPropertyBlock(block);
        }

        void ReadOutline()
        {
            outline.Clear();
            var height = plane.center.y;
            transform.position = new Vector3(transform.position.x, height, transform.position.z);
            foreach (var corner in plane.boundary)
                outline.Add(OnSurface(plane.transform.TransformPoint(new Vector3(corner.x, 0f, corner.y))));
        }

        Vector2 OnSurface(Vector3 point) => new(point.x - transform.position.x, point.z - transform.position.z);

        Vector2Int FirstCell()
        {
            var row = Mathf.RoundToInt(focus.y / RowPitch) - Across / 2;
            return new Vector2Int(Mathf.RoundToInt(focus.x / Pitch) - Across / 2, row);
        }

        static Vector2 Middle(Vector2Int cell) => new((cell.x + 0.5f * (cell.y & 1)) * Pitch, cell.y * RowPitch);

        static int Wrap(int value) => (value % Across + Across) % Across;

        /// <summary>Every column of the field, each with a top and six sides that the shader puts in place.</summary>
        static Mesh Field()
        {
            const float CellRadius = Pitch * 0.5773503f * 0.93f;
            var corners = new List<Vector3>();
            var normals = new List<Vector3>();
            var ids = new List<Vector2>();
            var rims = new List<Vector2>();
            var triangles = new List<int>();

            void Add(Vector3 corner, Vector3 normal, Vector2 id, Vector2 rim)
            {
                corners.Add(corner);
                normals.Add(normal);
                ids.Add(id);
                rims.Add(rim);
            }

            static Vector3 Out(float sixth) => new(Mathf.Sin(sixth * Mathf.PI / 3f), 0f, Mathf.Cos(sixth * Mathf.PI / 3f));

            for (var y = 0; y < Across; y++)
            for (var x = 0; x < Across; x++)
            {
                var id = new Vector2(x, y);
                var top = corners.Count;
                Add(Vector3.up, Vector3.up, id, Vector2.zero);
                for (var i = 0; i < 6; i++)
                    Add(Out(i) * CellRadius + Vector3.up, Vector3.up, id, Vector2.right);
                for (var i = 0; i < 6; i++)
                    triangles.AddRange(new[] { top, top + 1 + i, top + 1 + (i + 1) % 6 });

                for (var i = 0; i < 6; i++)
                {
                    var side = corners.Count;
                    foreach (var corner in new[] { i, i + 1 })
                    {
                        Add(Out(corner) * CellRadius, Out(i + 0.5f), id, Vector2.up);
                        Add(Out(corner) * CellRadius + Vector3.up, Out(i + 0.5f), id, Vector2.up);
                    }
                    triangles.AddRange(new[] { side, side + 2, side + 1, side + 1, side + 2, side + 3 });
                }
            }

            var mesh = new Mesh { name = "Scan field", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(corners);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, ids);
            mesh.SetUVs(1, rims);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
