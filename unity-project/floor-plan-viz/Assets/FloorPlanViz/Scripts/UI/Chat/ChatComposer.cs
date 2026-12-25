using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// The box a message is written in. It says what the message will be about, and its button sends the message or, while an answer is being
    /// worked on, stops it.
    /// </summary>
    public sealed class ChatComposer : MonoBehaviour
    {
        const string FirstPrompt = "Ask Lumen anything";
        const string NextPrompt = "Ask for another change";

        [SerializeField] TMP_InputField field;
        [SerializeField] TMP_Text placeholder;
        [SerializeField] Button sendButton;
        [SerializeField] Image sendDisc;
        [SerializeField] TMP_Text sendIcon;
        [SerializeField] TMP_Text subjectIcon;
        [SerializeField] TMP_Text subjectText;
        [SerializeField] Button clearSubjectButton;
        [SerializeField] Color idleDisc;
        [SerializeField] Color stopDisc;

        bool isWorking;

        public event Action<string> Sent;
        public event Action StopRequested;

        /// <summary>The box has been tapped, to write in.</summary>
        public event Action Focused;

        /// <summary>The message shouldn't be about the room that was picked after all.</summary>
        public event Action SubjectCleared;

        string Message => field.text.Trim();

        void Awake()
        {
            field.shouldHideMobileInput = true;
            field.onValueChanged.AddListener(_ => Refresh());
            field.onSelect.AddListener(_ => Focused?.Invoke());
            field.onSubmit.AddListener(_ => Send());
            sendButton.onClick.AddListener(() =>
            {
                if (isWorking)
                    StopRequested?.Invoke();
                else
                    Send();
            });
            clearSubjectButton.onClick.AddListener(() => SubjectCleared?.Invoke());
            Refresh();
        }

        public void SetState(bool working, bool hasMessages)
        {
            isWorking = working;
            placeholder.text = hasMessages ? NextPrompt : FirstPrompt;
            Refresh();
        }

        /// <summary>Says what the message will be about: a room, which can be let go of, or everything on show.</summary>
        public void SetSubject(string icon, string name, bool isRoom)
        {
            subjectIcon.text = icon;
            subjectText.text = name;
            clearSubjectButton.gameObject.SetActive(isRoom);
        }

        /// <summary>Puts words in the box, such as a message that didn't get through.</summary>
        public void Fill(string text) => field.text = text;

        void Send()
        {
            if (isWorking || Message.Length == 0)
                return;
            var text = Message;
            field.text = "";
            field.DeactivateInputField();
            Sent?.Invoke(text);
        }

        void Refresh()
        {
            var canSend = Message.Length > 0;
            sendButton.interactable = isWorking || canSend;
            sendIcon.text = isWorking ? Icons.Stop : Icons.ArrowUpward;
            sendDisc.color = isWorking ? stopDisc : canSend ? Theme.Accent : idleDisc;
        }
    }
}
