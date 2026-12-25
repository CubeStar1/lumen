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
        [SerializeField] Button versionsButton;
        [SerializeField] Button chatsButton;
        [SerializeField] Button newButton;
        [SerializeField] TMP_Text detailText;

        public event Action CloseRequested;
        public event Action VersionsRequested;

        /// <summary>The list of the plan's other chats is wanted.</summary>
        public event Action ChatsRequested;

        public event Action NewRequested;

        void Awake()
        {
            closeButton.onClick.AddListener(() => CloseRequested?.Invoke());
            versionsButton.onClick.AddListener(() => VersionsRequested?.Invoke());
            chatsButton.onClick.AddListener(() => ChatsRequested?.Invoke());
            newButton.onClick.AddListener(() => NewRequested?.Invoke());
        }

        /// <param name="title">The words the chat was started with, or null when nothing has been said yet.</param>
        public void SetTitle(string title)
        {
            detailText.text = title ?? "New chat";
            newButton.interactable = title != null;
        }
    }
}
