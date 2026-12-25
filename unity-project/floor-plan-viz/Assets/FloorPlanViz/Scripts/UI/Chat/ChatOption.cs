using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Something ready to be said with a tap: an answer to a question, or an idea to start from.</summary>
    public sealed class ChatOption : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text labelText;

        public void Bind(string text, bool isOpen, Action<string> onChosen)
        {
            labelText.text = text;
            button.interactable = isOpen;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onChosen(text));
        }
    }
}
