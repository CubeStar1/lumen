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

        /// <summary>Pictures what the changes of a message did. Without it, none are shown.</summary>
        public Func<ChatMessage, Awaitable<ChangePicture>> Illustrate { private get; set; }

        /// <summary>Finds the room that some changes belong to, or null.</summary>
        public Func<RoomChanges, RoomData> Find { private get; set; }

        public bool HasPictures => Illustrate != null;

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

        public Awaitable<ChangePicture> PictureAsync(ChatMessage message) => Illustrate(message);

        public PlaceLook Look(RoomChanges changes) => Find?.Invoke(changes) is { } room ? PlaceLook.Of(room) : PlaceLook.Home(changes.Title);

        public void Retry()
        {
            if (messages.LastOrDefault(m => m.Role == ChatRole.User) is { } last)
                Say(last.Text);
        }
    }
}
