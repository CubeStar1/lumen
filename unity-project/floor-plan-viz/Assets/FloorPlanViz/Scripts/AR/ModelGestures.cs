using UnityEngine;

namespace FloorPlanViz.AR
{
    /// <summary>Pinch to scale and twist to rotate the target around its vertical axis, or scroll and drag with a mouse.</summary>
    public sealed class ModelGestures : MonoBehaviour
    {
        [SerializeField] float minScale = 0.005f;
        [SerializeField] float maxScale = 1f;

        const float DegreesPerPixel = 0.3f;
        const float ScalePerTurn = 1.08f;

        Transform target;
        float lift;
        bool tracking;
        float startDistance;
        float startAngle;
        float startScale;
        Quaternion startRotation;

        /// <summary>Sets the model to manipulate; <paramref name="baseLift"/> keeps its base resting on the surface as it scales.</summary>
        public void SetTarget(Transform value, float baseLift)
        {
            target = value;
            lift = baseLift;
            tracking = false;
        }

        void Update()
        {
            if (target == null || !ScreenInput.TryGetTwoFingers(out var first, out var second))
            {
                tracking = false;
                if (target != null && ScreenInput.TryGetMouse(out var drag, out var wheel))
                    Apply(target.localScale.x * Mathf.Pow(ScalePerTurn, wheel), target.localRotation * Quaternion.Euler(0f, -drag * DegreesPerPixel, 0f));
                return;
            }

            var span = second - first;
            var angle = Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg;
            if (!tracking)
            {
                tracking = true;
                startDistance = Mathf.Max(span.magnitude, 1f);
                startAngle = angle;
                startScale = target.localScale.x;
                startRotation = target.localRotation;
                return;
            }

            Apply(startScale * span.magnitude / startDistance, startRotation * Quaternion.Euler(0f, startAngle - angle, 0f));
        }

        void Apply(float size, Quaternion rotation)
        {
            var scale = Mathf.Clamp(size, minScale, maxScale);
            target.localScale = Vector3.one * scale;
            target.localPosition = Vector3.up * (lift * scale);
            target.localRotation = rotation;
        }
    }
}
