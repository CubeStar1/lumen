using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A dot on a picture, over something that is different.</summary>
    public sealed class ChangeSpot : MonoBehaviour
    {
        [SerializeField] Image core;

        public ChangePicture.Spot Spot { get; private set; }

        public void Bind(ChangePicture.Spot spot)
        {
            Spot = spot;
            core.color = ChangeStyle.Colour(spot.Kind);
        }
    }
}
