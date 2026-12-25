using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// The chat that is open about a plan, out of any number of them. The server does the talking and keeps every word, so an answer carries on while the app is
    /// elsewhere; this follows it for as long as the plan is open.
    /// </summary>
    public sealed class Conversation
    {
        const float PollSeconds = 0.35f;
        const float RetrySeconds = 1.5f;
        const int MaxFailures = 8;

        readonly PlanApiClient api;
        readonly List<ChatMessage> messages = new();
        CancellationTokenSource following;
        string plan;

        public Conversation(PlanApiClient api) => this.api = api;

        public IReadOnlyList<ChatMessage> Messages => messages;

        /// <summary>Whether an answer is being worked on.</summary>
        public bool IsWorking => messages.Count > 0 && messages[^1].State == MessageState.Running;

        /// <summary>Something was said, or an answer has got further.</summary>
        public event Action Changed;

        /// <summary>An answer has come to its end, one way or another.</summary>
        public event Action<ChatMessage> Answered;

        /// <summary>A message could not be delivered; this is what it said.</summary>
        public event Action<string, string> Undelivered;

        /// <summary>The id of the chat that is open, or null while a new one has not begun.</summary>
        public string Chat { get; private set; }

        /// <summary>The words the open chat was started with, or null.</summary>
        public string Title => messages.Count > 0 ? messages[0].Text : null;

        /// <summary>Picks up the plan's latest chat where it was left, following an answer that is still under way.</summary>
        public void Open(string id)
        {
            Close();
            plan = id;
            Changed?.Invoke();
            if (id != null)
                Load(async token =>
                {
                    var chats = await api.ChatsAsync(plan, token);
                    return (chats.FirstOrDefault(c => c.IsWorking) ?? chats.FirstOrDefault())?.Id;
                });
        }

        public void OpenChat(string chat) => Load(async token =>
        {
            await Awaitable.NextFrameAsync(token);
            return chat;
        });

        /// <summary>Begins a chat that knows nothing of the others. It is kept from its first message on.</summary>
        public void StartNew()
        {
            Follow();
            Chat = null;
            Take(new Data.Chat());
        }

        async void Load(Func<CancellationToken, Awaitable<string>> choose)
        {
            var token = Follow();
            try
            {
                if (await choose(token) is not { } chosen)
                    return;
                var loaded = await api.ChatAsync(plan, chosen, token);
                Chat = chosen;
                Take(loaded);
                if (IsWorking)
                    await Listen(token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (PlanApiException)
            {
                // The page works without its chat; sending a message will say what is wrong.
            }
        }

        public void Close()
        {
            following?.Cancel();
            following = null;
            (plan, Chat) = (null, null);
            messages.Clear();
        }

        public async void Say(string text, int? level, RoomRef room)
        {
            if (IsWorking)
                return;
            var token = Follow();
            var before = messages.ToList();
            messages.Add(new ChatMessage { Role = ChatRole.User, Text = text, Room = room });
            messages.Add(new ChatMessage { Role = ChatRole.Assistant, State = MessageState.Running });
            Changed?.Invoke();
            try
            {
                var started = await api.SayAsync(plan, Chat, text, level, room?.Id, token);
                Chat = started.Id;
                Take(new Data.Chat { Messages = before.Concat(started.Messages).ToList() });
                await Listen(token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (PlanApiException error)
            {
                Take(new Data.Chat { Messages = before });
                Undelivered?.Invoke(text, error.Message);
            }
        }

        /// <summary>Ends the answer that is being worked on. The plan stays as it was.</summary>
        public async void Stop()
        {
            if (!IsWorking)
                return;
            var token = Follow();
            try
            {
                Take(await api.StopAsync(plan, Chat, token));
                Answered?.Invoke(messages[^1]);
            }
            catch (OperationCanceledException)
            {
            }
            catch (PlanApiException error)
            {
                Break(error.Message);
            }
        }

        /// <summary>Asks after the last message until it is finished. A lost connection is given some time to come back.</summary>
        async Awaitable Listen(CancellationToken token)
        {
            var id = messages[^1].Id;
            var failures = 0;
            while (IsWorking)
            {
                await Awaitable.WaitForSecondsAsync(failures > 0 ? RetrySeconds : PollSeconds, token);
                try
                {
                    messages[^1] = await api.AnswerAsync(plan, Chat, id, token);
                    failures = 0;
                    Changed?.Invoke();
                }
                catch (PlanApiException error)
                {
                    if (++failures < MaxFailures)
                        continue;
                    Break(error.Message);
                    return;
                }
            }
            Answered?.Invoke(messages[^1]);
        }

        /// <summary>Gives up on the answer, as the server can't be reached.</summary>
        void Break(string reason)
        {
            messages[^1] = new ChatMessage { Id = messages[^1].Id, Role = ChatRole.Assistant, State = MessageState.Failed, Text = reason };
            Changed?.Invoke();
            Answered?.Invoke(messages[^1]);
        }

        void Take(Data.Chat chat)
        {
            messages.Clear();
            messages.AddRange(chat.Messages);
            Changed?.Invoke();
        }

        /// <summary>Lets go of whatever was being waited for.</summary>
        CancellationToken Follow()
        {
            following?.Cancel();
            following = new CancellationTokenSource();
            return following.Token;
        }
    }
}
