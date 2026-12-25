using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Model;
using UnityEngine;
using UnityEngine.Rendering;

namespace FloorPlanViz.Lighting
{
    /// <summary>Gives shiny surfaces a reflection of the room the viewer is standing in, captured again as they move to another room.</summary>
    [RequireComponent(typeof(ReflectionProbe))]
    public sealed class RoomReflections : MonoBehaviour
    {
        const float EyeHeight = 1.5f;
        const float Reach = 30f;

        ReflectionProbe probe;
        FloorPlanModel model;
        Transform viewer;
        List<(Rect area, List<Vector2> outline, LevelGeometry level)> rooms;
        int current = -1;

        void Awake()
        {
            probe = GetComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.hdr = true;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.enabled = false;
        }

        public void Follow(FloorPlanModel target, Transform eyes)
        {
            model = target;
            viewer = eyes;
            current = -1;
            probe.enabled = true;
            rooms = model.Levels.SelectMany(level => level.Rooms.Where(r => !r.Outdoor).Select(room =>
            {
                var outline = room.Polygon.Select(p => p.ToVector2()).ToList();
                var min = outline.Aggregate(Vector2.Min);
                return (new Rect(min, outline.Aggregate(Vector2.Max) - min), outline, level);
            })).ToList();
        }

        public void Stop()
        {
            model = null;
            probe.enabled = false;
        }

        void Update()
        {
            if (model == null)
                return;
            var eyes = model.transform.InverseTransformPoint(viewer.position);
            var flat = new Vector2(eyes.x, eyes.z);
            var index = rooms.FindIndex(r => eyes.y > r.level.Elevation && eyes.y < r.level.Elevation + r.level.Height &&
                                             PolygonTriangulator.Contains(r.outline, flat));
            if (index < 0 || index == current)
                return;
            current = index;
            Capture(rooms[index].area, rooms[index].level);
        }

        /// <summary>Fits the probe's box to the room, so reflections line up with its walls. The model stands square to the world while it is walked.</summary>
        void Capture(Rect area, LevelGeometry level)
        {
            transform.position = model.transform.TransformPoint(new Vector3(area.center.x, level.Elevation + EyeHeight, area.center.y));
            probe.center = new Vector3(0f, level.Height / 2f - EyeHeight, 0f);
            probe.size = new Vector3(area.width, level.Height, area.height);
            probe.farClipPlane = Reach;
            probe.RenderProbe();
        }
    }
}
