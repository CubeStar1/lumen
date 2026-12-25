using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// The conversation in AR: a message box low over the camera view with the latest answer above it, so the model stays in sight. The answer
    /// opens up into everything that was said.
    /// </summary>
    public sealed class ArChat : AppScreen
    {
        const float TallestLog = 440f;
        const float FreeAbove = 130f;

        [SerializeField] ChatView view;
        [SerializeField] Button closeButton;
        [SerializeField] RectTransform composerRow;

        [Header("Latest answer")]
        [SerializeField] GameObject latest;
        [SerializeField] Button openButton;
        [SerializeField] GameObject spinner;
        [SerializeField] TMP_Text questionText;
        [SerializeField] TMP_Text answerText;
        [SerializeField] Button undoButton;

        [Header("Whole conversation")]
        [SerializeField] LayoutElement whole;
        [SerializeField] Button foldButton;
        [SerializeField] Button newButton;

        ChatMessage answer;
        bool isOpen;

        public ChatView View => view;

        public event Action Closed;
        public event Action NewRequested;

        void Awake()
        {
            closeButton.onClick.AddListener(() => Closed?.Invoke());
            openButton.onClick.AddListener(() => Open(true));
            foldButton.onClick.AddListener(() => Open(false));
            newButton.onClick.AddListener(() => NewRequested?.Invoke());
            undoButton.onClick.AddListener(() => view.GoTo(answer.Base.Value));
        }

        public void Show(IReadOnlyList<ChatMessage> messages, int version)
        {
            view.Show(messages, version);
            answer = messages.LastOrDefault(m => m.Role == ChatRole.Assistant);
            var question = messages.LastOrDefault(m => m.Role == ChatRole.User);
            var isRunning = answer?.State == MessageState.Running;
            spinner.SetActive(isRunning);
            var isUndone = answer?.Version > version;
            questionText.text = isUndone ? $"{question?.Text} · Undone" : question?.Text;
            answerText.text = answer == null ? "" : isRunning && answer.Text.Length == 0 ? Doing(answer) : Outcome(answer);
            newButton.gameObject.SetActive(messages.Count > 0);
            undoButton.gameObject.SetActive(answer?.Version != null && answer.Version == version);
            Open(isOpen);
        }

        static string Doing(ChatMessage message) => message.Steps.LastOrDefault()?.Title ?? "Thinking";

        static string Outcome(ChatMessage message) => message.State == MessageState.Stopped ? "Stopped. Your plan is unchanged." : message.Text;

        /// <summary>With nothing said yet, or a question to answer, only the whole conversation will do.</summary>
        void Open(bool open)
        {
            isOpen = open;
            var needsRoom = answer == null || answer.Options.Count > 0;
            whole.gameObject.SetActive(open || needsRoom);
            latest.SetActive(!open && !needsRoom);
            foldButton.gameObject.SetActive(!needsRoom);
        }

        protected override void Update()
        {
            base.Update();
            var area = ((RectTransform)whole.transform.parent.parent).rect.height;
            var height = Mathf.Clamp(area - composerRow.rect.height - FreeAbove, 120f, TallestLog);
            if (!Mathf.Approximately(whole.preferredHeight, height))
                whole.minHeight = whole.preferredHeight = height;
        }
    }
}
