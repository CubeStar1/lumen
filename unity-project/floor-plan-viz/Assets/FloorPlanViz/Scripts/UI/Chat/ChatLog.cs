using System.Collections.Generic;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>A conversation as a scrolling list, which keeps its end in view as it grows. Before anything is said it offers some ideas.</summary>
    public sealed class ChatLog : MonoBehaviour
    {
        [SerializeField] MomentumScroll scroll;
        [SerializeField] ChatEntry entryTemplate;
        [SerializeField] GameObject welcome;
        [SerializeField] ChatOption ideaTemplate;

        RowPool<ChatEntry> entries;
        RowPool<ChatOption> ideas;
        int count = -1;

        void OnEnable() => scroll.GoToEnd(animate: false);

        public void Show(IReadOnlyList<ChatMessage> messages, int version, IChatActions actions)
        {
            entries ??= new RowPool<ChatEntry>(entryTemplate);
            var room = "";
            entries.Show(messages, (entry, message, i) =>
            {
                var isAsked = message.Role == ChatRole.User;
                entry.Bind(message, version, isAsked && message.Room != null && message.Room.Name != room, i == messages.Count - 1, actions);
                if (isAsked)
                    room = message.Room?.Name;
            });
            welcome.SetActive(messages.Count == 0);
            if (messages.Count == count)
                return;
            count = messages.Count;
            scroll.GoToEnd(animate: true);
        }

        public void ShowIdeas(IReadOnlyList<string> texts, IChatActions actions)
        {
            ideas ??= new RowPool<ChatOption>(ideaTemplate);
            ideas.Show(texts, (row, text, _) => row.Bind(text, true, actions.Say));
        }
    }
}
