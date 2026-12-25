using System;
using System.Collections.Generic;
using FloorPlanViz.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The chats about a plan, the latest first. Each remembers only what was said in it; the plan they change is the same.</summary>
    public sealed class ChatsPanel : AppScreen
    {
        [SerializeField] Button backButton;
        [SerializeField] Button newButton;
        [SerializeField] ChatRow rowTemplate;
        [SerializeField] GameObject empty;

        RowPool<ChatRow> rows;

        public event Action BackRequested;
        public event Action NewRequested;
        public event Action<ChatSummary> Picked;
        public event Action<ChatSummary> DeleteRequested;

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            newButton.onClick.AddListener(() => NewRequested?.Invoke());
        }

        /// <param name="current">The id of the chat that is open, or null for one that hasn't begun.</param>
        public void Show(IReadOnlyList<ChatSummary> chats, string current)
        {
            rows ??= new RowPool<ChatRow>(rowTemplate);
            rows.Show(chats, (row, chat, i) => row.Bind(chat, chat.Id == current, i == chats.Count - 1,
                () => Picked?.Invoke(chat), () => DeleteRequested?.Invoke(chat)));
            empty.SetActive(chats.Count == 0);
            SetVisible(true);
        }
    }
}
