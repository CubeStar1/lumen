using System;
using System.Collections.Generic;
using FloorPlanViz.Model;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FloorPlanViz.AR
{
    /// <summary>Places a model on a detected plane, shows the surfaces it could land on, and keeps it anchored.</summary>
    public sealed class PlacementController : MonoBehaviour
    {
        static readonly List<ARRaycastHit> Hits = new();

        const float EyeHeight = 1.4f;
        const float MinDropBelowEyes = 0.8f;

        [SerializeField] ARRaycastManager raycastManager;
        [SerializeField] ARPlaneManager planeManager;
        [SerializeField] ARAnchorManager anchorManager;
        [SerializeField] Transform viewer;
        [SerializeField] SurfaceScan scan;

        FloorPlanModel model;
        GameObject anchor;

        /// <summary>Holds the model and follows the anchor. AR can drop an anchor at any time, and the model must not go with it.</summary>
        Transform spot;

        public event Action Placed;

        public bool IsPlaced => model != null && model.gameObject.activeSelf;

        /// <summary>Whether the middle of the view is on a surface the model could stand on.</summary>
        public bool IsAimed { get; private set; }

        /// <summary>Whether a tap on the camera view moves the placed model.</summary>
        public bool TapToMove { get; set; } = true;

        static Vector2 ScreenCentre => new(Screen.width / 2f, Screen.height / 2f);

        void Awake()
        {
            ScreenInput.Enable();
            spot = new GameObject("Placement").transform;
        }

        /// <param name="size">How wide the model will stand, in metres.</param>
        public void Begin(FloorPlanModel target, float size)
        {
            model = target;
            model.gameObject.SetActive(false);
            TapToMove = true;
            scan.PadRadius = size * 0.42f;
            enabled = true;
        }

        /// <summary>Carries on with a changed model in the place of the last one.</summary>
        public void Replace(FloorPlanModel changed) => model = changed;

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
            model = null;
            IsAimed = false;
            scan.Hide();
            enabled = false;
        }

        void Update()
        {
            LookForSurface();
            if (model != null && (TapToMove || !IsPlaced) && ScreenInput.TryGetTap(out var position))
                TryPlace(position);
        }

        void LateUpdate()
        {
            if (anchor != null)
                spot.SetPositionAndRotation(anchor.transform.position, anchor.transform.rotation);
        }

        void LookForSurface()
        {
            IsAimed = false;
            if (model == null || IsPlaced)
                return;
            IsAimed = Raycast(ScreenCentre, out var hit);
            var surface = IsAimed ? planeManager.GetPlane(hit.trackableId) : Largest();
            if (surface != null)
                scan.Show(surface, IsAimed ? hit.pose.position : null);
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
            if (model == null || !Raycast(screenPosition, out var hit))
                return false;

            var pose = new Pose(hit.pose.position, FacingViewer(hit.pose.position));
            ReleaseAnchor();
            anchor = CreateAnchor(hit, pose);
            spot.SetPositionAndRotation(pose.position, pose.rotation);

            model.transform.SetParent(spot, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.gameObject.SetActive(true);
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

        GameObject CreateAnchor(ARRaycastHit hit, Pose pose)
        {
            var plane = planeManager.GetPlane(hit.trackableId);
            var attached = plane != null ? anchorManager.AttachAnchor(plane, pose) : null;
            return attached != null ? attached.gameObject : null;
        }

        void ReleaseAnchor()
        {
            if (anchor != null)
                Destroy(anchor);
            anchor = null;
        }
    }
}
