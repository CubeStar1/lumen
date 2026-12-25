using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Where a picture sits in the view it is shown in. Offsets run from the middle of the view to the middle of the picture.</summary>
    public static class PictureFrame
    {
        /// <summary>The largest size at which the whole picture fits in the view.</summary>
        public static Vector2 Fit(Vector2 picture, Vector2 view) => picture * Mathf.Min(view.x / picture.x, view.y / picture.y);

        /// <summary>The offset after zooming by a factor with the given point held still.</summary>
        public static Vector2 ZoomAbout(Vector2 offset, Vector2 point, float factor) => point + (offset - point) * factor;

        /// <summary>The nearest offset that leaves no gap beside a picture larger than the view, and centres one that is smaller.</summary>
        public static Vector2 Contain(Vector2 offset, Vector2 shown, Vector2 view)
        {
            var room = Vector2.Max(Vector2.zero, (shown - view) / 2f);
            return new Vector2(Mathf.Clamp(offset.x, -room.x, room.x), Mathf.Clamp(offset.y, -room.y, room.y));
        }
    }
}
