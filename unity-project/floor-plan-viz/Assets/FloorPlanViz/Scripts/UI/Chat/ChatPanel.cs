using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>The conversation on a plan's page, which takes the place of the plan's details. Its message box belongs to the page.</summary>
    public sealed class ChatPanel : AppScreen
    {
        [SerializeField] Button closeButton;
        [SerializeField] Button chatsButton;
        [SerializeField] Button newButton;
        [SerializeField] TMP_Text subjectText;

        public event Action CloseRequested;

        /// <summary>The list of the plan's chats is wanted.</summary>
        public event Action ChatsRequested;

        public event Action NewRequested;

        /// <summary>What the next message would be about.</summary>
        public string Subject
        {
            set => subjectText.text = $"About {value}";
        }

        /// <summary>Whether anything has been said yet.</summary>
        public bool IsUnderWay
        {
            set => newButton.interactable = value;
        }

        void Awake()
        {
            closeButton.onClick.AddListener(() => CloseRequested?.Invoke());
            chatsButton.onClick.AddListener(() => ChatsRequested?.Invoke());
            newButton.onClick.AddListener(() => NewRequested?.Invoke());
        }
    }
}
