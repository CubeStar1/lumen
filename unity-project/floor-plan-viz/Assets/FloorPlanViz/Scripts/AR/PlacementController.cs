using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FloorPlanViz.AR
{
    /// <summary>Finds a surface to put something down on, shows the ones there are, and keeps the spot that is chosen anchored to the real room.</summary>
    public sealed class PlacementController : MonoBehaviour
    {
        static readonly List<ARRaycastHit> Hits = new();

        const float EyeHeight = 1.4f;
        const float MinDropBelowEyes = 0.8f;

        /// <summary>How wide the pad that is shown is, for what will stand on it.</summary>
        const float PadShare = 0.42f;

        [SerializeField] ARRaycastManager raycastManager;
        [SerializeField] ARPlaneManager planeManager;
        [SerializeField] ARAnchorManager anchorManager;
        [SerializeField] Transform viewer;
        [SerializeField] SurfaceScan scan;

        Camera view;
        GameObject anchor;
        ARPlane surface;

        public event Action Placed;

        /// <summary>The chosen spot. It follows the anchor, which AR can drop at any time without the spot going too.</summary>
        public Transform Spot { get; private set; }

        public bool IsPlaced { get; private set; }

        /// <summary>Whether the middle of the view is on a surface that will do.</summary>
        public bool IsAimed { get; private set; }

        static Vector2 ScreenCentre => new(Screen.width / 2f, Screen.height / 2f);

        void Awake()
        {
            ScreenInput.Enable();
            view = viewer.GetComponent<Camera>();
            Spot = new GameObject("Placement").transform;
        }

        /// <param name="size">How wide what will stand there is, in metres.</param>
        public void Begin(float size)
        {
            IsPlaced = false;
            scan.PadRadius = size * PadShare;
            enabled = true;
        }

        public bool PlaceAhead() => TryPlace(ScreenCentre);

        /// <summary>The real floor: the lowest horizontal plane well below the viewer, or eye height if none is known.</summary>
        public float EstimateFloorHeight()
        {
            var floor = viewer.position.y - EyeHeight;
            var found = false;
            foreach (var plane in planeManager.trackables)
            {
                var height = plane.center.y;
                if (plane.alignment != PlaneAlignment.HorizontalUp || viewer.position.y - height < MinDropBelowEyes)
                    continue;
                floor = found ? Mathf.Min(floor, height) : height;
                found = true;
            }
            return floor;
        }

        public void Clear()
        {
            ReleaseAnchor();
            (IsPlaced, IsAimed) = (false, false);
            scan.Hide();
            enabled = false;
        }

        /// <summary>Slides the spot over its surface as a finger goes from one place on the screen to another.</summary>
        public void Slide(Vector2 from, Vector2 to)
        {
            if (!IsPlaced || !OnSurface(from, out var start) || !OnSurface(to, out var end))
                return;
            ReleaseAnchor();
            Spot.position += end - start;
        }

        /// <summary>Anchors the spot where it has been slid to.</summary>
        public void Settle()
        {
            if (IsPlaced && anchor == null)
                Attach(new Pose(Spot.position, Spot.rotation));
        }

        /// <summary>Where on the plane of the surface, which goes on without end, a place on the screen is.</summary>
        bool OnSurface(Vector2 screenPosition, out Vector3 point)
        {
            var ray = view.ScreenPointToRay(screenPosition);
            var isOn = new Plane(Vector3.up, Spot.position).Raycast(ray, out var distance);
            point = ray.GetPoint(distance);
            return isOn;
        }

        void Update()
        {
            if (IsPlaced)
                return;
            LookForSurface();
            if (ScreenInput.TryGetTap(out var position))
                TryPlace(position);
        }

        void LateUpdate()
        {
            if (anchor != null)
                Spot.SetPositionAndRotation(anchor.transform.position, anchor.transform.rotation);
        }

        void LookForSurface()
        {
            IsAimed = Raycast(ScreenCentre, out var hit);
            var found = IsAimed ? planeManager.GetPlane(hit.trackableId) : Largest();
            if (found != null)
                scan.Show(found, IsAimed ? hit.pose.position : null);
        }

        ARPlane Largest()
        {
            ARPlane largest = null;
            foreach (var plane in planeManager.trackables)
                if (largest == null || plane.size.x * plane.size.y > largest.size.x * largest.size.y)
                    largest = plane;
            return largest;
        }

        bool TryPlace(Vector2 screenPosition)
        {
            if (!Raycast(screenPosition, out var hit))
                return false;

            var pose = new Pose(hit.pose.position, FacingViewer(hit.pose.position));
            ReleaseAnchor();
            surface = planeManager.GetPlane(hit.trackableId);
            Spot.SetPositionAndRotation(pose.position, pose.rotation);
            Attach(pose);
            (IsPlaced, IsAimed) = (true, false);
            scan.Burst(pose.position);
            Placed?.Invoke();
            return true;
        }

        bool Raycast(Vector2 screenPosition, out ARRaycastHit hit)
        {
            var found = raycastManager.Raycast(screenPosition, Hits, TrackableType.PlaneWithinPolygon);
            hit = found ? Hits[0] : default;
            return found;
        }

        Quaternion FacingViewer(Vector3 position)
        {
            var facing = Vector3.ProjectOnPlane(position - viewer.position, Vector3.up);
            return facing.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(facing) : Quaternion.identity;
        }

        void Attach(Pose pose)
        {
            var attached = surface != null ? anchorManager.AttachAnchor(surface, pose) : null;
            anchor = attached != null ? attached.gameObject : null;
        }

        void ReleaseAnchor()
        {
            if (anchor != null)
                Destroy(anchor);
            anchor = null;
        }
    }
}
