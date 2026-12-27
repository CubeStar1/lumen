using TMPro;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Says why there is nothing to show about a place.</summary>
    public sealed class NotePanel : AppScreen
    {
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text noteText;

        public void Show(string title, string note)
        {
            (titleText.text, noteText.text) = (title, note);
            SetVisible(true);
        }
    }
}
