using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The chats about a plan by day, the latest first. Each remembers only what was said in it; the plan they change is the same.</summary>
    public sealed class ChatsPanel : AppScreen
    {
        [SerializeField] Button backButton;
        [SerializeField] Button newButton;
        [SerializeField] TMP_InputField searchField;
        [SerializeField] ChatGroup groupTemplate;
        [SerializeField] TMP_Text emptyText;
        [SerializeField] MomentumScroll scroll;

        IReadOnlyList<ChatSummary> chats = Array.Empty<ChatSummary>();
        string current;
        RowPool<ChatGroup> groups;

        public event Action BackRequested;
        public event Action NewRequested;
        public event Action<ChatSummary> Picked;
        public event Action<ChatSummary> DeleteRequested;

        /// <summary>Finds how to show the rooms a chat was about.</summary>
        public Func<ChatSummary, IReadOnlyList<PlaceLook>> Rooms { private get; set; }

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            newButton.onClick.AddListener(() => NewRequested?.Invoke());
            searchField.onValueChanged.AddListener(_ => List());
        }

        /// <param name="open">The id of the chat that is open, or null for one that hasn't begun.</param>
        public void Show(IReadOnlyList<ChatSummary> all, string open)
        {
            (chats, current) = (all, open);
            if (!IsVisible)
            {
                searchField.SetTextWithoutNotify("");
                scroll.JumpToTop();
            }
            List();
            SetVisible(true);
        }

        void List()
        {
            var wanted = searchField.text.Trim();
            var found = chats.Where(c => c.Title.Contains(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
            groups ??= new RowPool<ChatGroup>(groupTemplate);
            groups.Show(found.GroupBy(c => Format.Day(c.UpdatedAt)).ToList(), (group, day, _) => group.Bind(day.Key, day.ToList(),
                (row, chat) => row.Bind(chat, Rooms(chat), chat.Id == current, () => Picked?.Invoke(chat), () => DeleteRequested?.Invoke(chat))));
            emptyText.gameObject.SetActive(found.Count == 0);
            emptyText.text = chats.Count == 0 ? "Nothing has been said about this plan yet." : "No chat has these words in its title.";
        }
    }
}
