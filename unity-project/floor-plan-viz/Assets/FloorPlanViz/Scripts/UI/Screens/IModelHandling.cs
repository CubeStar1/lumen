using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>What fingers can do to a model that stands in the real room. Places are in pixels of the screen.</summary>
    public interface IModelHandling
    {
        /// <summary>A finger has come down, on the model or beside it.</summary>
        void Take(bool isOnTheModel);

        void Drag(Vector2 from, Vector2 to);

        /// <param name="ratio">How much farther apart the fingers are than before.</param>
        /// <param name="degrees">How far they have turned, clockwise.</param>
        void Pinch(float ratio, float degrees);

        /// <param name="turns">How far a mouse's wheel has gone.</param>
        void Scroll(float turns);

        /// <summary>The last finger has gone up.</summary>
        void Let();

        /// <summary>The model is to have its first size again, and to face as it did.</summary>
        void Straighten();
    }
}
