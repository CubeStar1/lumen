using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>A camera that orbits a point on the stage, usually its middle. It glides towards where it is asked to be, and frames the subject whatever the shape of the view.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class StageCamera : MonoBehaviour
    {
        /// <summary>How much around the middle is in view when not zoomed.</summary>
        public const float SubjectRadius = 0.62f;

        const float Glide = 2.6f;
        const float SpinFriction = 2.4f;
        const float LowestPitch = 12f;
        const float HighestPitch = 88f;
        const float NearestZoom = 0.18f;
        const float FarthestZoom = 1.9f;

        float yaw;
        float goalYaw;
        float pitch = 40f;
        float goalPitch = 40f;
        float zoom = 1f;
        float goalZoom = 1f;
        float spin;
        Vector3 pivot;
        Vector3 goalPivot;

        Camera view;

        public Camera View => view != null ? view : view = GetComponent<Camera>();

        /// <summary>Degrees per second the view drifts round when left alone.</summary>
        public float Drift { get; set; }

        /// <summary>How far above centre the subject sits, as a share of the view, to leave room for text below.</summary>
        public float Raise { get; set; }

        /// <summary>Glides to a view; <paramref name="cut"/> jumps there instead.</summary>
        /// <param name="height">How far above the stage to look, for a tall subject.</param>
        public void Frame(float toYaw, float toPitch, float toZoom, bool cut = false, float height = 0f)
        {
            spin = 0f;
            goalYaw = cut ? toYaw : yaw + Mathf.DeltaAngle(yaw, toYaw);
            goalPitch = toPitch;
            goalZoom = toZoom;
            goalPivot = Vector3.up * height;
            if (!cut)
                return;
            (yaw, pitch, zoom, pivot) = (toYaw, toPitch, toZoom, goalPivot);
            Place();
        }

        /// <summary>Glides to look down at a part of the subject, from the same side as now.</summary>
        /// <param name="radius">How far around the point has to be in view.</param>
        public void LookAt(Vector3 point, float radius, float toPitch)
        {
            spin = 0f;
            goalPivot = point;
            goalPitch = toPitch;
            goalZoom = Mathf.Clamp(radius / SubjectRadius, NearestZoom, 1f);
        }

        public void Tilt(float degrees)
        {
            goalPitch = Mathf.Clamp(goalPitch + degrees, LowestPitch, HighestPitch);
            pitch = Mathf.Clamp(pitch + degrees, LowestPitch, HighestPitch);
        }

        /// <summary>Moves closer by this factor, or away if it is less than one.</summary>
        public void Approach(float factor)
        {
            goalZoom = Mathf.Clamp(goalZoom / factor, NearestZoom, FarthestZoom);
            zoom = Mathf.Clamp(zoom / factor, NearestZoom, FarthestZoom);
        }

        public void Turn(float degrees)
        {
            goalYaw += degrees;
            yaw += degrees;
            spin = 0f;
        }

        /// <summary>Carries on turning after a flick, slowing to a stop.</summary>
        public void Fling(float degreesPerSecond) => spin = Mathf.Clamp(degreesPerSecond, -400f, 400f);

        void LateUpdate()
        {
            goalYaw += (Drift + spin) * Time.deltaTime;
            spin *= Mathf.Exp(-SpinFriction * Time.deltaTime);
            var blend = 1f - Mathf.Exp(-Glide * Time.deltaTime);
            yaw = Mathf.Lerp(yaw, goalYaw, blend);
            pitch = Mathf.Lerp(pitch, goalPitch, blend);
            zoom = Mathf.Lerp(zoom, goalZoom, blend);
            pivot = Vector3.Lerp(pivot, goalPivot, blend);
            Place();
        }

        /// <summary>Looks at a part of the subject until the end of the frame, to take a picture of it.</summary>
        public void Glance(Vector3 point, float radius, float fromYaw, float fromPitch) =>
            Place(point, fromYaw, fromPitch, radius / SubjectRadius);

        void Place() => Place(pivot, yaw, pitch, zoom);

        void Place(Vector3 at, float turn, float tilt, float reach)
        {
            var halfAngle = View.fieldOfView * 0.5f * Mathf.Deg2Rad;
            var across = Mathf.Atan(Mathf.Tan(halfAngle) * View.aspect);
            var distance = SubjectRadius / Mathf.Sin(Mathf.Min(halfAngle, across)) * reach;
            var rotation = Quaternion.Euler(tilt, turn, 0f);
            var drop = rotation * Vector3.down * (distance * Mathf.Tan(halfAngle) * 2f * Raise);
            transform.localPosition = at + rotation * Vector3.back * distance + drop;
            transform.localRotation = rotation;
        }
    }
}
