using System;
using System.Collections.Generic;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using FloorPlanViz.Stage;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// Changes to the open plan by conversation: carries messages between the assistant and wherever the plan is on show, puts changed plans
    /// up, and goes back and forth between versions.
    /// </summary>
    public sealed class AssistantFlow
    {
        readonly PlanApiClient api;
        readonly RequestRunner requests;
        readonly PlanDetailScreen detail;
        readonly ArExperience ar;
        readonly PlanStage stage;
        readonly PromptDialog promptDialog;
        readonly Toast toast;
        readonly Conversation conversation;
        readonly ChangePictures pictures;

        List<ChatSummary> chats = new();
        PlanDocument document;
        int version;
        PlanResponse before;
        PlanResponse after;
        VersionLog versions;
        bool isLooking;
        CancellationTokenSource fetching;

        /// <summary>The open plan has been changed, or taken back to another version.</summary>
        public event Action PlanChanged;

        public AssistantFlow(PlanApiClient api, RequestRunner requests, PlanDetailScreen detail, ArExperience ar, PlanStage stage,
            ChangePictures pictures, PromptDialog promptDialog, Toast toast)
        {
            (this.api, this.requests, this.detail, this.ar, this.stage) = (api, requests, detail, ar, stage);
            (this.pictures, this.promptDialog, this.toast) = (pictures, promptDialog, toast);
            conversation = new Conversation(api);
            conversation.Changed += ShowConversation;
            conversation.Answered += TakeAnswer;
            conversation.Undelivered += ReturnMessage;
            foreach (var view in new[] { detail.Chat, ar.Chat.View })
            {
                view.Said += Say;
                view.StopRequested += conversation.Stop;
                view.VersionRequested += GoTo;
                view.CompareRequested += Compare;
            }
            detail.Chat.Illustrate = pictures.OfAsync;
            detail.Versions.Load = pictures.OfAsync;
            detail.ChatsRequested += ShowChats;
            detail.NewChatRequested += StartNewChat;
            detail.ChatPicked += PickChat;
            detail.ChatDeleteRequested += AskToDelete;
            ar.Chat.NewRequested += StartNewChat;
            detail.VersionsRequested += ShowVersions;
            detail.VersionPicked += LookAt;
            detail.VersionsClosed += EndLook;
            detail.VersionBar.BackRequested += ReturnToCurrent;
            detail.VersionBar.UseRequested += GoTo;
            detail.CompareBar.BeforeShown += isBefore => detail.Refresh(document.Showing(isBefore ? before : after));
            detail.CompareBar.Done += EndLook;
        }

        /// <summary>Picks up the conversation about a plan that has just been put on show, on its page or in AR.</summary>
        public void Open(PlanDocument opened)
        {
            if (document == opened)
            {
                version = opened.Version;
                ShowConversation();
                return;
            }
            Close();
            document = opened;
            version = opened.Version;
            if (opened.IsSaved)
                pictures.Open(opened.Id);
            conversation.Open(opened.Id);
        }

        public void Close()
        {
            fetching?.Cancel();
            conversation.Close();
            pictures.Close();
            document = null;
            (before, after, versions, isLooking) = (null, null, null, false);
        }

        /// <summary>Whether the plan has to be left alone because the assistant is changing it. The user is told so.</summary>
        public bool IsInTheWay()
        {
            if (conversation.IsWorking)
                toast.Show("Lumen is still working on this plan", ToastKind.Error);
            return conversation.IsWorking;
        }

        async void Say(string text)
        {
            if (conversation.IsWorking)
                return;
            EndLook();
            if (!document.IsSaved)
                await SaveSample();
            if (!document.IsSaved)
            {
                ReturnMessage(text, null);
                return;
            }
            var (level, room) = ar.IsActive ? (ar.LevelInView, null) : detail.Subject;
            conversation.Say(text, level, room);
        }

        /// <summary>The sample plan only gets a place on the server once there is something to change about it.</summary>
        public Awaitable SaveSample() => requests.Run("Saving the sample plan", token => api.SaveAsync(document.Plan, document.Name, token), saved =>
        {
            document.Adopt(saved);
            version = saved.Version;
            detail.ShowSaved();
            pictures.Open(document.Id);
            conversation.Open(document.Id);
        });

        void ShowConversation()
        {
            if (document == null)
                return;
            var messages = conversation.Messages;
            detail.ShowChat(messages, version);
            ar.Chat.Show(messages, version);
            ar.SetWorking(conversation.IsWorking);
            if (stage.HasModel)
                stage.Model.Effects.IsScanning = conversation.IsWorking;
        }

        async void TakeAnswer(ChatMessage answer)
        {
            var asked = document;
            if (asked == null)
                return;
            version = answer.Version ?? version;
            ShowConversation();
            if (answer.Version == null)
                return;
            fetching?.Cancel();
            fetching = new CancellationTokenSource();
            try
            {
                var saved = await api.GetAsync(asked.Id, fetching.Token);
                if (document != asked)
                    return;
                Take(saved);
                if (answer.Changes.Count == 1 && answer.Changes[0].Room is { } room && !ar.IsActive)
                    detail.GoToRoom(answer.Changes[0].Level, room);
            }
            catch (OperationCanceledException)
            {
            }
            catch (PlanApiException error)
            {
                toast.Show(error.Message, ToastKind.Error);
            }
        }

        void ReturnMessage(string text, string reason)
        {
            if (reason != null)
                toast.Show(reason, ToastKind.Error);
            if (text != null)
                (ar.IsActive ? ar.Chat.View : detail.Chat).Composer.Fill(text);
        }

        /// <summary>Puts up the plan as the server has it after a change.</summary>
        void Take(SavedPlan saved)
        {
            document.Take(saved);
            version = saved.Version;
            if (ar.IsActive)
                ar.Rebuild(document.Plan);
            else
                detail.Refresh(document);
            ShowConversation();
            PlanChanged?.Invoke();
        }

        /// <summary>Goes back to the version of the plan before the one on show.</summary>
        public void Undo(PlanDocument changed)
        {
            if (changed == document && document.CanUndo)
                ChangeVersion("Undoing the change", token => api.UndoAsync(changed.Id, token));
        }

        void GoTo(int version) => ChangeVersion("Changing version", token => api.RestoreAsync(document.Id, version, token));

        async void ChangeVersion(string title, Func<CancellationToken, Awaitable<SavedPlan>> call)
        {
            if (IsInTheWay())
                return;
            await requests.Run(title, call, saved =>
            {
                ForgetLook();
                Take(saved);
                if (versions == null)
                    return;
                versions.Current = saved.Version;
                detail.ShowVersions(versions, null);
            });
        }

        async void ShowChats()
        {
            if (!document.IsSaved)
                return;
            await requests.Run("Looking up chats", token => api.ChatsAsync(document.Id, token), found =>
            {
                chats = found;
                detail.ShowChats(chats, conversation.Chat);
            });
        }

        void StartNewChat()
        {
            if (IsInTheWay())
                return;
            conversation.StartNew();
            if (!ar.IsActive)
                detail.OpenChat();
        }

        void PickChat(ChatSummary chat)
        {
            if (chat.Id != conversation.Chat)
            {
                if (IsInTheWay())
                    return;
                conversation.OpenChat(chat.Id);
            }
            detail.OpenChat();
        }

        void AskToDelete(ChatSummary chat)
        {
            if (!IsInTheWay())
                promptDialog.Warn("Delete this chat?", "What was said in it will be gone. The plan and its versions stay as they are.", "Delete",
                    () => Delete(chat));
        }

        async void Delete(ChatSummary chat) => await requests.Run("Deleting", async token =>
        {
            await api.DeleteChatAsync(document.Id, chat.Id, token);
            return true;
        }, _ =>
        {
            chats.Remove(chat);
            if (chat.Id == conversation.Chat)
                conversation.StartNew();
            detail.ShowChats(chats, conversation.Chat);
        });

        async void ShowVersions()
        {
            if (!document.IsSaved)
                return;
            await requests.Run("Looking up versions", token => api.VersionsAsync(document.Id, token), log =>
            {
                versions = log;
                detail.ShowVersions(log, null);
            });
        }

        /// <summary>Shows a version without the plan going to it.</summary>
        async void LookAt(int wanted)
        {
            if (wanted == versions.Current)
            {
                ReturnToCurrent();
                return;
            }
            var id = document.Id;
            await requests.Run("Opening the version", token => api.VersionAsync(id, wanted, token), plan =>
            {
                isLooking = true;
                detail.Refresh(document.Showing(plan));
                detail.BeginLook(wanted);
                detail.ShowVersions(versions, wanted);
            });
        }

        void ReturnToCurrent()
        {
            detail.ShowVersions(versions, null);
            LeaveLook();
        }

        async void Compare(ChatMessage message)
        {
            var id = document.Id;
            await requests.Run("Comparing", async token =>
            {
                var earlier = await api.VersionAsync(id, message.Base.Value, token);
                var later = message.Version == document.Version ? document.Plan : await api.VersionAsync(id, message.Version.Value, token);
                return (earlier, later);
            }, plans =>
            {
                (before, after) = plans;
                isLooking = true;
                detail.Refresh(document.Showing(before));
                detail.BeginComparison();
                if (message.Changes.Count == 1 && message.Changes[0].Room is { } room)
                    detail.GoToRoom(message.Changes[0].Level, room);
            });
        }

        /// <summary>Done with comparing or looking at versions: the plan is shown as it is.</summary>
        void EndLook()
        {
            versions = null;
            LeaveLook();
        }

        void LeaveLook()
        {
            if (!isLooking)
                return;
            ForgetLook();
            detail.Refresh(document);
        }

        void ForgetLook()
        {
            (before, after, isLooking) = (null, null, false);
            detail.EndLook();
        }
    }
}
