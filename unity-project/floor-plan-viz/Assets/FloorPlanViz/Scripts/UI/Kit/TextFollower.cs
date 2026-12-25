using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Keeps an icon just after the end of a line of text, however long the text is.</summary>
    [ExecuteAlways]
    public sealed class TextFollower : MonoBehaviour
    {
        const float Gap = 2f;

        [SerializeField] TMP_Text text;

        void LateUpdate()
        {
            if (text == null)
                return;
            var line = text.rectTransform;
            var rect = (RectTransform)transform;
            var end = Mathf.Min(text.preferredWidth, line.rect.width);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.position = line.TransformPoint(line.rect.xMin + end + Gap, line.rect.center.y, 0f);
        }
    }
}
