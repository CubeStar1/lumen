using System.Collections.Generic;
using FloorPlanViz.Geometry;
using UnityEngine;

namespace FloorPlanViz.Model
{
    /// <summary>Swings a model's doors: all open for a model on a table, or opening ahead of someone walking through it.</summary>
    public sealed class DoorSet : MonoBehaviour
    {
        const float OpenDistance = 1.7f;
        const float CloseDistance = 2.3f;
        const float SwingSeconds = 0.38f;
        const float Settled = 0.0005f;

        sealed class Door
        {
            public Transform Leaf;
            public DoorLeaf Plan;
            public float Open = 1f;
            public float Target = 1f;
            public float Speed;
        }

        readonly List<Door> doors = new();
        Transform viewer;

        internal void Add(Transform leaf, DoorLeaf plan)
        {
            var door = new Door { Leaf = leaf, Plan = plan };
            doors.Add(door);
            Place(door);
        }

        /// <summary>Doors open for this viewer and close behind them; with none, they all stand open.</summary>
        public Transform Viewer
        {
            set
            {
                viewer = value;
                foreach (var door in doors)
                {
                    door.Open = door.Target = value == null || IsNear(door, OpenDistance) ? 1f : 0f;
                    door.Speed = 0f;
                    Place(door);
                }
            }
        }

        void Update()
        {
            if (viewer == null)
                return;
            foreach (var door in doors)
            {
                door.Target = IsNear(door, door.Target > 0f ? CloseDistance : OpenDistance) ? 1f : 0f;
                if (Mathf.Abs(door.Open - door.Target) < Settled)
                    continue;
                door.Open = Mathf.SmoothDamp(door.Open, door.Target, ref door.Speed, SwingSeconds);
                Place(door);
            }
        }

        /// <summary>Distances are in the model's own metres, whatever size it is shown at.</summary>
        bool IsNear(Door door, float reach)
        {
            var middle = door.Plan.Hinge + door.Plan.Closed * (Vector3.right * (door.Plan.Size.x / 2f));
            var offset = door.Leaf.parent.InverseTransformPoint(viewer.position) - middle;
            return new Vector2(offset.x, offset.z).magnitude < reach && offset.y > -0.5f && offset.y < 3f;
        }

        static void Place(Door door)
        {
            var plan = door.Plan;
            var slide = plan.Closed * (Vector3.right * (plan.Slide * door.Open));
            door.Leaf.SetLocalPositionAndRotation(plan.Hinge + slide, plan.Closed * Quaternion.Euler(0f, plan.Swing * door.Open, 0f));
        }
    }
}
