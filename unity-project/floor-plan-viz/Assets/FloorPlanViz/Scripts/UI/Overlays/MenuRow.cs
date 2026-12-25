using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One choice in a <see cref="PopoverMenu"/>.</summary>
    public sealed class MenuRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text labelText;
        [SerializeField] TMP_Text iconText;
        [SerializeField] GameObject separator;

        public void Bind(MenuAction action, bool isLast, Action onClick)
        {
            labelText.text = action.Label;
            iconText.text = action.Icon;
            labelText.color = iconText.color = action.Destructive ? Theme.Red : Theme.Label;
            separator.SetActive(!isLast);
            button.onClick.AddListener(() => onClick());
        }
    }
}
