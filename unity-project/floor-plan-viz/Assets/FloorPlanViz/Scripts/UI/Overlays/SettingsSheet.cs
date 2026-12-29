using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    public enum ConnectionState
    {
        Checking,
        Online,
        Offline,
    }

    /// <summary>Bottom sheet for the look of the app, and the server address with a connection check.</summary>
    public sealed class SettingsSheet : AppScreen
    {
        static readonly string[] Looks = { "Automatic", "Light", "Dark" };

        [SerializeField] SegmentedControl lookSwitch;
        [SerializeField] TMP_InputField serverField;
        [SerializeField] Button testButton;
        [SerializeField] Button doneButton;
        [SerializeField] Button dismissArea;
        [SerializeField] ConnectionBadge status;

        public event Action<AppearanceChoice> LookChosen;
        public event Action<string> TestRequested;
        public event Action<string> Closed;

        AppearanceChoice look;

        string Url => serverField.text.Trim();

        void Awake()
        {
            lookSwitch.SetSegments(Looks, (int)look);
            lookSwitch.Changed += index => LookChosen?.Invoke((AppearanceChoice)index);
            serverField.shouldHideMobileInput = true;
            testButton.onClick.AddListener(() => TestRequested?.Invoke(Url));
            doneButton.onClick.AddListener(() => Closed?.Invoke(Url));
            dismissArea.onClick.AddListener(() => Closed?.Invoke(Url));
        }

        public void Show(AppearanceChoice current, string url, ConnectionState state, string detail)
        {
            look = current;
            lookSwitch.Select((int)look);
            serverField.SetTextWithoutNotify(url);
            SetStatus(state, detail);
            SetVisible(true);
        }

        public void SetStatus(ConnectionState state, string detail) => status.Set(state, detail);
    }
}
