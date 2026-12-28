using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>
    /// Has a camera draw a picture larger than the part that is clear to see, as the rest is behind a panel. The clear part looks as if it
    /// were the whole picture, and the view just goes on around it.
    /// </summary>
    public static class ClearView
    {
        public static readonly Rect Whole = new(0f, 0f, 1f, 1f);

        /// <summary>The width of the clear part for each unit of its height.</summary>
        /// <param name="clear">The clear part, as shares of the picture's width and height from the bottom left.</param>
        public static float Aspect(Camera camera, Rect clear)
        {
            camera.ResetAspect();
            return camera.aspect * clear.width / clear.height;
        }

        public static void Apply(Camera camera, Rect clear)
        {
            camera.ResetProjectionMatrix();
            if (clear == Whole)
                return;
            var seen = Matrix4x4.Perspective(camera.fieldOfView, Aspect(camera, clear), camera.nearClipPlane, camera.farClipPlane);
            camera.projectionMatrix = Placement(clear) * seen;
        }

        /// <summary>Takes the edges of a view to those of the clear part.</summary>
        public static Matrix4x4 Placement(Rect clear)
        {
            var place = Matrix4x4.identity;
            (place.m00, place.m11) = (clear.width, clear.height);
            (place.m03, place.m13) = (2f * clear.center.x - 1f, 2f * clear.center.y - 1f);
            return place;
        }
    }
}
