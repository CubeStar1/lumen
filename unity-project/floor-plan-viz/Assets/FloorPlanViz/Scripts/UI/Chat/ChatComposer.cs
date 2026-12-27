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
        [SerializeField] Color idleDisc;
        [SerializeField] Color stopDisc;

        bool isWorking;
        bool hasMessages;
        string prompt;

        public event Action<string> Sent;
        public event Action StopRequested;

        /// <summary>The box has been tapped, to write in.</summary>
        public event Action Focused;

        /// <summary>What the empty box says, or null to go by how far the conversation is.</summary>
        public string Prompt
        {
            set
            {
                prompt = value;
                Refresh();
            }
        }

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
            Refresh();
        }

        public void SetState(bool working, bool isUnderWay)
        {
            (isWorking, hasMessages) = (working, isUnderWay);
            Refresh();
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
            placeholder.text = prompt ?? (hasMessages ? NextPrompt : FirstPrompt);
            sendButton.interactable = isWorking || canSend;
            sendIcon.text = isWorking ? Icons.Stop : Icons.ArrowUpward;
            sendDisc.color = isWorking ? stopDisc : canSend ? Theme.Accent : idleDisc;
        }
    }
}
