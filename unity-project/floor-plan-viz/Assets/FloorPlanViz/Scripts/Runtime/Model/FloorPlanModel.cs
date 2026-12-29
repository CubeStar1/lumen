using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Lighting;
using UnityEngine;

namespace FloorPlanViz.Model
{
    /// <summary>The room labels of one level, at its elevation plus a height that walkthrough mode can lower.</summary>
    public readonly struct LabelGroup
    {
        public readonly Transform Root;
        public readonly float Elevation;
        public readonly float DefaultHeight;

        public LabelGroup(Transform root, float elevation, float defaultHeight)
        {
            Root = root;
            Elevation = elevation;
            DefaultHeight = defaultHeight;
        }
    }

    sealed class ModelParts
    {
        public GameObject[] Roofs;
        public Transform[] Levels;
        public GameObject[] Furniture;
        public GameObject[] Interiors;
        public GameObject[] Lids;
        public Transform Labels;
        public LabelGroup[] LabelGroups;
        public GameObject[] Base;
        public float BaseThickness;
        public DoorSet Doors;
        public PlanLight Light;
    }

    /// <summary>Root of a built plan. Owns the generated meshes and exposes display toggles.</summary>
    public sealed class FloorPlanModel : MonoBehaviour
    {
        const float ExplodeGap = 0.6f;

        static readonly int ColourId = Shader.PropertyToID("_BaseColor");
        static readonly Color DarkBoard = new(0.56f, 0.585f, 0.635f);

        ModelParts parts;
        List<Mesh> meshes;
        float? labelHeight;
        bool exploded;
        int visibleLevels;
        bool roofWanted;
        bool isOccupied;
        bool isAnnotated;
        bool isLidded;

        public BuildingGeometry Geometry { get; private set; }

        /// <summary>The levels from the lowest up; indices below refer to this order.</summary>
        public IReadOnlyList<LevelGeometry> Levels { get; private set; }

        /// <summary>Shows the levels up to and including <paramref name="level"/> and hides those above, like lifting off the upper floors of a dollhouse.</summary>
        public int VisibleUpTo
        {
            get => visibleLevels - 1;
            set
            {
                visibleLevels = Mathf.Clamp(value, 0, Levels.Count - 1) + 1;
                Apply();
            }
        }

        /// <summary>Spreads the levels apart vertically so each one can be seen from the side.</summary>
        public bool Exploded
        {
            get => exploded;
            set
            {
                exploded = value;
                Apply();
            }
        }

        /// <summary>Lets the sun in through the windows only, though the model stays open to be looked into from above.</summary>
        public bool IsLidded
        {
            set
            {
                isLidded = value;
                Apply();
            }
        }

        /// <summary>The baked light on the model.</summary>
        public PlanLight Light => parts.Light;

        public ModelEffects Effects => GetComponent<ModelEffects>();

        public RoomFocus Focus => GetComponent<RoomFocus>();

        /// <summary>The camera the room labels turn to, where that isn't the main one.</summary>
        public Camera LabelViewer
        {
            set
            {
                foreach (var label in parts.Labels.GetComponentsInChildren<RoomLabel>(true))
                    label.Viewer = value;
            }
        }

        /// <summary>From just under a level's floor to the top of its walls, as it stands now.</summary>
        public Vector2 HeightsOf(int level)
        {
            var floor = parts.Levels[level].localPosition.y;
            return new Vector2(floor - 0.05f, floor + Levels[level].Height + 0.05f);
        }

        /// <summary>The room that a spot on the model's surface belongs to. A wall belongs to the room it faces, or from outside to the room behind it.</summary>
        public (int level, RoomData room)? RoomAt(Vector3 point, Vector3 normal, Transform part)
        {
            const float faces = 0.25f;
            const float behind = -0.4f;
            for (var i = 0; i < Levels.Count; i++)
            {
                if (!part.IsChildOf(parts.Levels[i]))
                    continue;
                var spot = parts.Levels[i].InverseTransformPoint(point);
                var outwards = parts.Levels[i].InverseTransformDirection(normal);
                RoomData Beside(float distance) =>
                    RoomFacts.RoomAt(Levels[i], new Vector2(spot.x + outwards.x * distance, spot.z + outwards.z * distance));
                var room = Beside(faces) ?? Beside(behind);
                return room == null ? null : (i, room);
            }
            return null;
        }

        /// <summary>
        /// Dresses the model to be stood in by <paramref name="viewer"/>: ceilings and lamps on, and doors that open as they approach.
        /// With no viewer it goes back to a dollhouse, open from above.
        /// </summary>
        public void SetOccupant(Transform viewer)
        {
            isOccupied = viewer != null;
            Apply();
            foreach (var interior in parts.Interiors)
                interior.SetActive(isOccupied);
            parts.Doors.Viewer = viewer;
            parts.Light.Setting = isOccupied ? LightSetting.Interior : LightSetting.Dollhouse;
        }

        /// <summary>Longest side of the footprint, in metres.</summary>
        public float Footprint => Mathf.Max(Geometry.Bounds.Size.x, Geometry.Bounds.Size.y);

        /// <summary>How far the floor sits above the bottom of the base board, in model units.</summary>
        public float BaseThickness => parts.BaseThickness;

        /// <summary>The level that a point in the world is on, by its place in the building, and the room it is in, if any.</summary>
        public (int level, RoomData room) Whereabouts(Vector3 point)
        {
            var spot = transform.InverseTransformPoint(point);
            var level = 0;
            while (level + 1 < Levels.Count && spot.y >= Levels[level + 1].Elevation)
                level++;
            return (level, RoomFacts.RoomAt(Levels[level], new Vector2(spot.x, spot.z)));
        }

        /// <summary>Centre of the largest indoor room on the ground level, a natural place to stand in walkthrough mode.</summary>
        public Vector3 MainRoomCentre => RoomCentre(0);

        /// <summary>A clear spot near the centre of a room on a level, or else of its largest indoor room, at that level's floor.</summary>
        public Vector3 RoomCentre(int level, RoomData wanted = null)
        {
            var (target, room) = RoomToStandIn(level, wanted);
            var spot = StandingSpot.In(room, target.Fixtures);
            return new Vector3(spot.x, target.Elevation, spot.y);
        }

        /// <summary>The heading from <see cref="RoomCentre"/> that takes in the most of the room, in degrees about the model's up axis.</summary>
        public float RoomOutlook(int level, RoomData wanted = null)
        {
            var (target, room) = RoomToStandIn(level, wanted);
            return StandingSpot.Outlook(room, StandingSpot.In(room, target.Fixtures), target.Fixtures);
        }

        (LevelGeometry level, RoomData room) RoomToStandIn(int index, RoomData wanted)
        {
            var level = Levels[Mathf.Clamp(index, 0, Levels.Count - 1)];
            if (wanted != null)
                return (level, wanted);
            var indoor = level.Rooms.Where(r => !r.Outdoor).ToList();
            return (level, (indoor.Count > 0 ? indoor : level.Rooms).OrderByDescending(r => r.Area).First());
        }

        /// <summary>The roofs show only while every level is visible, and always to someone standing in the model.</summary>
        public bool RoofVisible
        {
            get => roofWanted;
            set
            {
                roofWanted = value;
                Apply();
            }
        }

        public bool HasFurniture => Levels.Any(l => l.Fixtures.Count > 0);

        public bool FurnitureVisible
        {
            get => parts.Furniture.Any(f => f.activeSelf);
            set
            {
                foreach (var furniture in parts.Furniture)
                    furniture.SetActive(value);
            }
        }

        public bool LabelsVisible
        {
            get => parts.Labels.gameObject.activeSelf;
            set => parts.Labels.gameObject.SetActive(value);
        }

        /// <summary>
        /// Writes something else on the labels of the highest level in view, and leaves out rooms with nothing to say. Null puts the names back.
        /// </summary>
        public void Annotate(Func<LevelGeometry, RoomData, RoomNote> words)
        {
            isAnnotated = words != null;
            for (var i = 0; i < Levels.Count; i++)
            foreach (var label in parts.LabelGroups[i].Root.GetComponentsInChildren<RoomLabel>(true))
            {
                var note = words?.Invoke(Levels[i], label.Room);
                label.gameObject.SetActive(!isAnnotated || note != null);
                if (label.gameObject.activeSelf)
                    label.Write(note);
            }
            Apply();
        }

        /// <summary>Whether the board under the plan is grey, as its own white would glare in the app's dark look.</summary>
        public bool IsBoardDark
        {
            set
            {
                var board = parts.Base[0].GetComponent<Renderer>();
                if (!value)
                {
                    board.SetPropertyBlock(null);
                    return;
                }
                var paint = new MaterialPropertyBlock();
                paint.SetColor(ColourId, DarkBoard);
                board.SetPropertyBlock(paint);
            }
        }

        public bool BaseVisible
        {
            set
            {
                foreach (var part in parts.Base)
                    part.SetActive(value);
            }
        }

        /// <summary>Height of the room labels above each level's floor; null puts them back above the walls.</summary>
        public float? LabelHeight
        {
            set
            {
                labelHeight = value;
                Apply();
            }
        }

        internal void Initialize(BuildingGeometry geometry, IReadOnlyList<LevelGeometry> levels, ModelParts modelParts, List<Mesh> ownedMeshes)
        {
            Geometry = geometry;
            Levels = levels;
            parts = modelParts;
            meshes = ownedMeshes;
            visibleLevels = Levels.Count;
            Apply();
        }

        void Apply()
        {
            var heights = new float[Levels.Count];
            for (var i = 0; i < Levels.Count; i++)
            {
                var lift = exploded ? i * ExplodeGap * Levels[i].Height : 0f;
                var shown = i < visibleLevels;
                heights[i] = Levels[i].Elevation + lift;
                parts.Levels[i].localPosition = Vector3.up * heights[i];
                parts.Levels[i].gameObject.SetActive(shown);
                parts.Lids[i].SetActive(isLidded && (exploded || i == visibleLevels - 1));
                var group = parts.LabelGroups[i];
                group.Root.localPosition = Vector3.up * (group.Elevation + lift + (labelHeight ?? group.DefaultHeight));
                group.Root.gameObject.SetActive(shown && (!isAnnotated || i == visibleLevels - 1));
            }
            foreach (var roof in parts.Roofs)
                roof.SetActive((roofWanted || isOccupied) && visibleLevels == Levels.Count);
            parts.Light.SetLevelHeights(heights);
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes)
                Destroy(mesh);
        }
    }
}
