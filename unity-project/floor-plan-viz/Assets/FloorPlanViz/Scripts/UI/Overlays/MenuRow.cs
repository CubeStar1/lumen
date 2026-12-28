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

        /// <param name="isApart">Whether a line sets it apart from the choices above it.</param>
        public void Bind(MenuAction action, bool isApart, Action onClick)
        {
            labelText.text = action.Label;
            iconText.text = action.Icon;
            labelText.color = iconText.color = action.Destructive ? Theme.Red : Theme.Label;
            separator.SetActive(isApart);
            button.onClick.AddListener(() => onClick());
        }
    }
}
