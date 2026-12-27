using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using UnityEngine;

namespace FloorPlanViz.Model
{
    /// <summary>
    /// Picks one room out of the model by fading the rest towards the background. The model's surfaces read a small map of the plan: the
    /// room shown before in red and the one shown now in green, so that one can fade into the other.
    /// </summary>
    [RequireComponent(typeof(FloorPlanModel))]
    public sealed class RoomFocus : MonoBehaviour
    {
        const int Resolution = 192;
        const float FadeSeconds = 0.35f;

        /// <summary>How much of a wall shared with another room stays with this one, in metres from its middle.</summary>
        const float SharedWall = 0.07f;

        /// <summary>The same for an outside wall, which has nobody else to belong to.</summary>
        const float OutsideWall = 0.32f;

        const float Margin = 1f;
        const float Everywhere = 1000f;

        static readonly int MapId = Shader.PropertyToID("_PlanFocusMap");
        static readonly int AreaId = Shader.PropertyToID("_PlanFocusArea");
        static readonly int BandId = Shader.PropertyToID("_PlanFocusBand");
        static readonly int FocusId = Shader.PropertyToID("_PlanFocus");
        static readonly int PaperId = Shader.PropertyToID("_PlanFocusPaper");
        static readonly Vector2 AllHeights = new(-Everywhere, Everywhere);

        readonly Color32[] pixels = new Color32[Resolution * Resolution];
        FloorPlanModel model;
        Texture2D map;
        Vector2 min;
        Vector2 extent;
        Vector2 bandBefore = AllHeights;
        Vector2 bandNow = AllHeights;
        RoomData shown;
        float blend = 1f;

        void Awake() => model = GetComponent<FloorPlanModel>();

        /// <summary>What the rest of the model fades towards.</summary>
        public static Color Paper
        {
            set => Shader.SetGlobalColor(PaperId, value);
        }

        /// <summary>Shows only this room of the level clearly, or all of the model again if there is none.</summary>
        public void Show(int level, RoomData room)
        {
            if (ReferenceEquals(room, shown))
                return;
            if (map == null)
                Prepare();
            if (room == null)
                Fill(byte.MaxValue);
            else
                Draw(level, room);
            map.SetPixels32(pixels);
            map.Apply(false);
            bandBefore = bandNow;
            bandNow = room == null ? AllHeights : model.HeightsOf(level);
            shown = room;
            blend = 0f;
            Apply();
        }

        void Prepare()
        {
            map = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false, true) { name = "Room focus", wrapMode = TextureWrapMode.Clamp };
            min = model.Geometry.Bounds.Min.ToVector2() - Vector2.one * Margin;
            extent = model.Geometry.Bounds.Size + Vector2.one * (Margin * 2f);
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(0, byte.MaxValue, 0, 0);
        }

        /// <summary>Moves the room shown until now into red, and starts green afresh.</summary>
        void Fill(byte now)
        {
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(pixels[i].g, now, 0, 0);
        }

        void Draw(int level, RoomData room)
        {
            Fill(0);
            var outline = RoomFacts.Outline(room);
            var others = model.Levels[level].Rooms.Where(r => r != room).Select(RoomFacts.Outline).ToList();
            var reach = Vector2.one * OutsideWall;
            var from = Cell(outline.Aggregate(Vector2.Min) - reach);
            var to = Cell(outline.Aggregate(Vector2.Max) + reach);
            for (var y = from.y; y <= to.y; y++)
            for (var x = from.x; x <= to.x; x++)
            {
                var point = min + new Vector2((x + 0.5f) / Resolution * extent.x, (y + 0.5f) / Resolution * extent.y);
                if (Belongs(outline, others, point))
                    pixels[y * Resolution + x].g = byte.MaxValue;
            }
        }

        Vector2Int Cell(Vector2 point)
        {
            var share = (point - min) / extent * Resolution;
            return new Vector2Int(Mathf.Clamp((int)share.x, 0, Resolution - 1), Mathf.Clamp((int)share.y, 0, Resolution - 1));
        }

        static bool Belongs(IReadOnlyList<Vector2> outline, IEnumerable<List<Vector2>> others, Vector2 point)
        {
            if (PolygonTriangulator.Contains(outline, point))
                return true;
            var distance = Distance(outline, point);
            return distance < SharedWall || (distance < OutsideWall && !others.Any(other => PolygonTriangulator.Contains(other, point)));
        }

        static float Distance(IReadOnlyList<Vector2> outline, Vector2 point)
        {
            var nearest = float.MaxValue;
            for (var i = 0; i < outline.Count; i++)
            {
                var (a, along) = (outline[i], outline[(i + 1) % outline.Count] - outline[i]);
                var on = a + along * Mathf.Clamp01(Vector2.Dot(point - a, along) / Mathf.Max(along.sqrMagnitude, 1e-6f));
                nearest = Mathf.Min(nearest, (point - on).sqrMagnitude);
            }
            return Mathf.Sqrt(nearest);
        }

        void Update()
        {
            if (blend >= 1f)
                return;
            blend = Mathf.Min(1f, blend + Time.deltaTime / FadeSeconds);
            Apply();
        }

        void Apply()
        {
            var isOn = shown != null || blend < 1f;
            Shader.SetGlobalTexture(MapId, map);
            Shader.SetGlobalVector(AreaId, new Vector4(min.x, min.y, extent.x, extent.y));
            Shader.SetGlobalVector(BandId, new Vector4(bandBefore.x, bandBefore.y, bandNow.x, bandNow.y));
            Shader.SetGlobalVector(FocusId, new Vector4(isOn ? 1f : 0f, Mathf.SmoothStep(0f, 1f, blend), 0f, 0f));
        }

        /// <summary>Takes the shaders back from another model that was up meanwhile.</summary>
        void OnEnable()
        {
            if (map != null)
                Apply();
        }

        void OnDisable() => Shader.SetGlobalVector(FocusId, Vector4.zero);

        void OnDestroy() => Destroy(map);
    }
}
