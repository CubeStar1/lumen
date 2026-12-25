using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>A camera that orbits the middle of the stage. It glides towards where it is asked to be, and frames the subject whatever the shape of the view.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class StageCamera : MonoBehaviour
    {
        const float SubjectRadius = 0.62f;
        const float Glide = 2.6f;
        const float SpinFriction = 2.4f;

        float yaw;
        float goalYaw;
        float pitch = 40f;
        float goalPitch = 40f;
        float zoom = 1f;
        float goalZoom = 1f;
        float spin;

        Camera view;

        public Camera View => view != null ? view : view = GetComponent<Camera>();

        /// <summary>Degrees per second the view drifts round when left alone.</summary>
        public float Drift { get; set; }

        /// <summary>How far above centre the subject sits, as a share of the view, to leave room for text below.</summary>
        public float Raise { get; set; }

        /// <summary>Glides to a view; <paramref name="cut"/> jumps there instead.</summary>
        public void Frame(float toYaw, float toPitch, float toZoom, bool cut = false)
        {
            spin = 0f;
            goalYaw = toYaw;
            goalPitch = toPitch;
            goalZoom = toZoom;
            if (!cut)
                return;
            (yaw, pitch, zoom) = (toYaw, toPitch, toZoom);
            Place();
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
            Place();
        }

        void Place()
        {
            var halfAngle = View.fieldOfView * 0.5f * Mathf.Deg2Rad;
            var across = Mathf.Atan(Mathf.Tan(halfAngle) * View.aspect);
            var distance = SubjectRadius / Mathf.Sin(Mathf.Min(halfAngle, across)) * zoom;
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            var drop = rotation * Vector3.down * (distance * Mathf.Tan(halfAngle) * 2f * Raise);
            transform.localPosition = rotation * Vector3.back * distance + drop;
            transform.localRotation = rotation;
        }
    }
}
