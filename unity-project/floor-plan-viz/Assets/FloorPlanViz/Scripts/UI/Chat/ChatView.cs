using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>A place where the conversation about a plan can be read and carried on: on the plan's page, or in AR.</summary>
    public sealed class ChatView : MonoBehaviour, IChatActions
    {
        [SerializeField] ChatLog log;
        [SerializeField] ChatComposer composer;

        IReadOnlyList<ChatMessage> messages = Array.Empty<ChatMessage>();

        public event Action<string> Said;
        public event Action StopRequested;
        public event Action<ChatMessage> CompareRequested;
        public event Action<int> VersionRequested;

        public ChatComposer Composer => composer;

        void Awake()
        {
            composer.Sent += Say;
            composer.StopRequested += () => StopRequested?.Invoke();
        }

        public void Show(IReadOnlyList<ChatMessage> shown, int version)
        {
            messages = shown;
            log.Show(shown, version, this);
            composer.SetState(shown.Count > 0 && shown[^1].State == MessageState.Running, shown.Count > 0);
        }

        public void ShowIdeas(IReadOnlyList<string> ideas) => log.ShowIdeas(ideas, this);

        public void Say(string text) => Said?.Invoke(text);

        public void Compare(ChatMessage message) => CompareRequested?.Invoke(message);

        public void GoTo(int version) => VersionRequested?.Invoke(version);

        public void Retry()
        {
            if (messages.LastOrDefault(m => m.Role == ChatRole.User) is { } last)
                Say(last.Text);
        }
    }
}
