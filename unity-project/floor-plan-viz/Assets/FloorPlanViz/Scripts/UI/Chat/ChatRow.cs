using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>One of a plan's chats: what it was started with, what came of it and the rooms it was about. It is deleted from behind its end.</summary>
    public sealed class ChatRow : MonoBehaviour
    {
        const int MostRooms = 3;

        [SerializeField] Button button;
        [SerializeField] Image face;
        [SerializeField] SwipeRow swipe;
        [SerializeField] Button deleteButton;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] TMP_Text timeText;
        [SerializeField] Image badgeTemplate;

        RowPool<Image> badges;

        /// <param name="rooms">The rooms the chat was about.</param>
        public void Bind(ChatSummary chat, IReadOnlyList<PlaceLook> rooms, bool isCurrent, Action onPicked, Action onDelete)
        {
            swipe.Close();
            face.color = isCurrent ? Color.Lerp(Theme.Surface, Theme.Accent, 0.08f) : Theme.Surface;
            titleText.text = chat.Title;
            titleText.fontWeight = isCurrent ? FontWeight.SemiBold : FontWeight.Medium;
            detailText.text = Outcome(chat);
            timeText.text = Format.Time(chat.UpdatedAt);
            badges ??= new RowPool<Image>(badgeTemplate);
            badges.Show(rooms.Take(MostRooms).ToList(), (badge, look, _) =>
            {
                badge.color = look.Colour;
                badge.GetComponentInChildren<TMP_Text>().text = look.Icon;
            });
            Wire(button, onPicked);
            Wire(deleteButton, onDelete);
        }

        public static string Outcome(ChatSummary chat) =>
            chat.IsWorking ? "Working on it"
            : chat.ChangeCount > 0 ? Count(chat.ChangeCount, "change")
            : Count(Mathf.Max(1, chat.QuestionCount), "question");

        static string Count(int count, string what) => count == 1 ? $"1 {what}" : $"{count} {what}s";

        static void Wire(Button target, Action run)
        {
            target.onClick.RemoveAllListeners();
            target.onClick.AddListener(() => run());
        }
    }
}
