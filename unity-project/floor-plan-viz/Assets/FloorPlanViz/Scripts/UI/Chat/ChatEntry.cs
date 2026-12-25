using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What a conversation's entries can ask for.</summary>
    public interface IChatActions
    {
        void Say(string text);

        void Compare(ChatMessage message);

        /// <summary>Puts another version of the plan on show.</summary>
        void GoTo(int version);

        void Retry();
    }

    /// <summary>
    /// One message. The user's is a bubble. The assistant's has the steps it took, which fold away once it is done, its words, answers to
    /// choose from and a card with what changed.
    /// </summary>
    public sealed class ChatEntry : MonoBehaviour
    {
        const float LeastPerSecond = 40f;
        const float CatchUpRate = 4f;
        const string Thinking = "Thinking";
        const string Stopped = "Stopped. Your plan is unchanged.";

        [Header("User")]
        [SerializeField] GameObject userPart;
        [SerializeField] GameObject roomLine;
        [SerializeField] TMP_Text roomText;
        [SerializeField] TMP_Text userText;

        [Header("Assistant")]
        [SerializeField] GameObject assistantPart;
        [SerializeField] Button foldButton;
        [SerializeField] TMP_Text foldText;
        [SerializeField] RectTransform foldChevron;
        [SerializeField] GameObject steps;
        [SerializeField] ChatStepRow stepTemplate;
        [SerializeField] TMP_Text answerText;
        [SerializeField] GameObject options;
        [SerializeField] ChatOption optionTemplate;
        [SerializeField] GameObject card;
        [SerializeField] ChangeGroup groupTemplate;
        [SerializeField] Button compareButton;
        [SerializeField] Button versionButton;
        [SerializeField] TMP_Text versionLabel;
        [SerializeField] Button retryButton;

        RowPool<ChatStepRow> stepRows;
        RowPool<ChatOption> optionRows;
        RowPool<ChangeGroup> groups;
        ChatMessage message;
        IChatActions actions;
        int planVersion;
        bool isUnfolded;
        bool isTyping;
        float typed;

        void Awake()
        {
            foldButton.onClick.AddListener(() =>
            {
                isUnfolded = !isUnfolded;
                ShowSteps();
            });
            compareButton.onClick.AddListener(() => actions.Compare(message));
            versionButton.onClick.AddListener(() => actions.GoTo(IsOnShow ? message.Base.Value : message.Version.Value));
            retryButton.onClick.AddListener(() => actions.Retry());
        }

        /// <summary>Whether the plan on show is the one this answer made.</summary>
        bool IsOnShow => message.Version == planVersion;

        /// <param name="version">The version of the plan that is on show.</param>
        /// <param name="namesRoom">Whether to say which room the message is about.</param>
        /// <param name="isLast">Whether nothing has been said since, so its question can still be answered.</param>
        public void Bind(ChatMessage shown, int version, bool namesRoom, bool isLast, IChatActions handler)
        {
            var isSame = message != null && message.Id == shown.Id && message.Role == shown.Role;
            if (!isSame)
                isUnfolded = false;
            var wasRunning = isSame && message.State == MessageState.Running;
            (message, planVersion, actions) = (shown, version, handler);

            var isUser = shown.Role == ChatRole.User;
            userPart.SetActive(isUser);
            assistantPart.SetActive(!isUser);
            if (isUser)
                ShowQuestion(namesRoom);
            else
                ShowAnswer(wasRunning, isLast);
        }

        void ShowQuestion(bool namesRoom)
        {
            userText.text = message.Text;
            roomLine.SetActive(namesRoom);
            if (namesRoom)
                roomText.text = message.Room.Name;
        }

        void ShowAnswer(bool wasRunning, bool isLast)
        {
            var isRunning = message.State == MessageState.Running;
            ShowSteps();
            Type(message.State == MessageState.Stopped ? Stopped : message.Text, isRunning || wasRunning);
            answerText.alpha = message.State is MessageState.Stopped or MessageState.Failed ? 0.6f : 1f;

            options.SetActive(message.Options.Count > 0 && isLast);
            optionRows ??= new RowPool<ChatOption>(optionTemplate);
            optionRows.Show(message.Options, (row, option, _) => row.Bind(option, isLast, actions.Say));

            card.SetActive(message.Changes.Count > 0);
            groups ??= new RowPool<ChangeGroup>(groupTemplate);
            groups.Show(message.Changes, (group, changes, _) => group.Bind(changes));
            versionLabel.text = IsOnShow ? "Undo" : "Go to this version";
            retryButton.gameObject.SetActive(isLast && message.State is (MessageState.Failed or MessageState.Stopped));
        }

        void ShowSteps()
        {
            var isRunning = message.State == MessageState.Running;
            var taken = message.Steps.Select(step => (step.Title, step.State)).ToList();
            foldButton.gameObject.SetActive(!isRunning && taken.Count > 0);
            foldText.text = taken.Count == 1 ? "1 step" : $"{taken.Count} steps";
            foldChevron.localRotation = Quaternion.Euler(0f, 0f, isUnfolded ? 180f : 0f);
            if (isRunning && taken.All(step => step.State != StepState.Running) && message.Text.Length == 0)
                taken.Add((Thinking, StepState.Running));
            steps.SetActive(taken.Count > 0 && (isRunning || isUnfolded));
            stepRows ??= new RowPool<ChatStepRow>(stepTemplate);
            stepRows.Show(taken, (row, step, _) => row.Bind(step.Title, step.State));
        }

        /// <summary>Shows the words at once, or lets them run on from where they had got to.</summary>
        void Type(string text, bool isLive)
        {
            answerText.gameObject.SetActive(text.Length > 0);
            if (!isLive)
                typed = text.Length;
            else if (!text.StartsWith(answerText.text) || answerText.text.Length == 0)
                typed = 0f;
            answerText.text = text;
            isTyping = typed < text.Length;
            answerText.maxVisibleCharacters = isTyping ? (int)typed : int.MaxValue;
        }

        void Update()
        {
            if (!isTyping)
                return;
            var length = answerText.text.Length;
            typed += Mathf.Max(LeastPerSecond, (length - typed) * CatchUpRate) * Time.unscaledDeltaTime;
            isTyping = typed < length;
            answerText.maxVisibleCharacters = isTyping ? (int)typed : int.MaxValue;
        }
    }
}
