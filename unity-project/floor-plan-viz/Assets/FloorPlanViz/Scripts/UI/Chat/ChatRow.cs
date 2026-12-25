using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One of a plan's chats: what it was started with, when it was last used and how long it is.</summary>
    public sealed class ChatRow : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Button deleteButton;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] GameObject separator;

        public void Bind(ChatSummary chat, bool isCurrent, bool isLast, Action onPicked, Action onDelete)
        {
            titleText.text = chat.Title;
            titleText.fontWeight = isCurrent ? FontWeight.SemiBold : FontWeight.Regular;
            var length = chat.MessageCount == 1 ? "1 message" : $"{chat.MessageCount} messages";
            detailText.text = $"{(chat.IsWorking ? "Working on it" : Format.Relative(chat.UpdatedAt))} · {length}{(isCurrent ? " · Open" : "")}";
            separator.SetActive(!isLast);
            Wire(button, onPicked);
            Wire(deleteButton, onDelete);
        }

        static void Wire(Button target, Action run)
        {
            target.onClick.RemoveAllListeners();
            target.onClick.AddListener(() => run());
        }
    }
}
