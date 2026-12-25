using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Makes a text field as tall as what is typed in it, up to a number of lines, after which it scrolls.</summary>
    [RequireComponent(typeof(TMP_InputField), typeof(LayoutElement))]
    public sealed class GrowingField : MonoBehaviour
    {
        [SerializeField] int maxLines = 5;

        TMP_InputField field;
        LayoutElement element;
        float lineHeight;

        void Awake()
        {
            field = GetComponent<TMP_InputField>();
            element = GetComponent<LayoutElement>();
            lineHeight = element.preferredHeight;
            field.onValueChanged.AddListener(_ => Fit());
        }

        void OnRectTransformDimensionsChange()
        {
            if (field != null)
                Fit();
        }

        void Fit()
        {
            var text = field.textComponent;
            var width = field.textViewport.rect.width;
            var tall = width > 0f && field.text.Length > 0 ? text.GetPreferredValues(field.text, width, 0f).y : 0f;
            var height = Mathf.Clamp(Mathf.Ceil(tall), lineHeight, lineHeight * maxLines);
            if (!Mathf.Approximately(element.preferredHeight, height))
                element.minHeight = element.preferredHeight = height;
        }
    }
}
