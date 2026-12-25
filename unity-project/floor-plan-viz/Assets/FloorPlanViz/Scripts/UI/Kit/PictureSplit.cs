using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Divides a card between a picture of a fixed shape across its top and a caption in what is left below.</summary>
    [ExecuteAlways]
    public sealed class PictureSplit : MonoBehaviour
    {
        [SerializeField] RectTransform picture;
        [SerializeField] RectTransform caption;

        void OnEnable() => Apply();

        void OnRectTransformDimensionsChange() => Apply();

        void Apply()
        {
            if (picture == null || caption == null)
                return;
            var height = ((RectTransform)transform).rect.width / CardGrid.PictureAspect;
            picture.anchorMin = Vector2.up;
            picture.anchorMax = Vector2.one;
            picture.offsetMin = new Vector2(0f, -height);
            picture.offsetMax = Vector2.zero;
            caption.offsetMax = new Vector2(caption.offsetMax.x, -height);
        }
    }
}
