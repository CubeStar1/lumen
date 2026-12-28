using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.AR;
using FloorPlanViz.Lighting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Floating controls over the camera view: close, coaching hint, place button, the view toolbar and the walking thumbsticks.</summary>
    public sealed class ArHud : AppScreen
    {
        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text titleText;
        [SerializeField] GameObject hintPill;
        [SerializeField] TMP_Text hintText;
        [SerializeField] GameObject placingControls;
        [SerializeField] Button placeButton;
        [SerializeField] CanvasGroup placeGroup;
        [SerializeField] GameObject toolbar;
        [SerializeField] ToolbarButton roofButton;
        [SerializeField] ToolbarButton furnitureButton;
        [SerializeField] ToolbarButton labelsButton;
        [SerializeField] ToolbarButton modeButton;
        [SerializeField] ToolbarButton resetButton;
        [SerializeField] ToolbarButton editButton;
        [SerializeField] ToolbarButton explodeButton;
        [SerializeField] ToolbarButton controlsButton;
        [SerializeField] GameObject walkControls;
        [SerializeField] SegmentedControl levelPicker;
        [SerializeField] ArChat chat;

        bool roofOn;
        bool furnitureOn = true;
        bool labelsOn = true;
        bool explodedOn;
        bool firstPersonOn;
        int levelCount = 1;

        public event Action CloseRequested;
        public event Action PlaceRequested;
        public event Action<bool> RoofToggled;
        public event Action<bool> FurnitureToggled;
        public event Action<bool> LabelsToggled;
        public event Action ModeRequested;
        public event Action ResetRequested;
        public event Action<int> LevelSelected;
        public event Action<bool> ExplodeToggled;
        public event Action<bool> FirstPersonToggled;

        void Awake()
        {
            closeButton.onClick.AddListener(() => CloseRequested?.Invoke());
            placeButton.onClick.AddListener(() => PlaceRequested?.Invoke());
            roofButton.Clicked += () => RoofToggled?.Invoke(!roofOn);
            furnitureButton.Clicked += () => FurnitureToggled?.Invoke(!furnitureOn);
            labelsButton.Clicked += () => LabelsToggled?.Invoke(!labelsOn);
            modeButton.Clicked += () => ModeRequested?.Invoke();
            resetButton.Clicked += () => ResetRequested?.Invoke();
            editButton.Clicked += () => SetChatting(true);
            chat.Closed += () => SetChatting(false);
            explodeButton.Clicked += () => ExplodeToggled?.Invoke(!explodedOn);
            controlsButton.Clicked += () => FirstPersonToggled?.Invoke(!firstPersonOn);
            levelPicker.Changed += segment => LevelSelected?.Invoke(levelCount - 1 - segment);
            resetButton.Set(Icons.RestartAlt, "Reset", false);
            editButton.Set(Icons.AutoAwesome, "Ask", false);
        }

        public ArChat Chat => chat;

        /// <summary>The conversation takes the toolbar's place.</summary>
        void SetChatting(bool chatting)
        {
            chat.SetVisible(chatting);
            toolbar.SetActive(!chatting);
        }

        /// <summary>The building's levels, lowest first; the picker lists them top down, like lift buttons.</summary>
        public void SetLevels(IReadOnlyList<string> names, int selected)
        {
            levelCount = names.Count;
            if (levelCount > 1)
                levelPicker.SetSegments(names.Reverse().ToList(), levelCount - 1 - selected);
        }

        public void ShowPlacing(string title)
        {
            titleText.text = title;
            placingControls.SetActive(true);
            toolbar.SetActive(false);
            chat.Cut(false);
            walkControls.SetActive(false);
            levelPicker.gameObject.SetActive(false);
            SetPlaceReady(false);
        }

        public void SetPlaceReady(bool ready)
        {
            placeButton.interactable = ready;
            placeGroup.alpha = ready ? 1f : 0.45f;
            SetHint(ready ? "Tap Place, or tap a spot on the surface."
                : VirtualRoom.Current != null ? "Right-drag to look around, W A S D to move."
                : "Move slowly to find a flat surface.");
        }

        /// <param name="furniture">Whether the furniture is showing, or null if the plan has none.</param>
        public void ShowPlaced(ViewMode mode, bool roof, bool? furniture, bool labels, bool exploded, bool firstPerson)
        {
            placingControls.SetActive(false);
            toolbar.SetActive(!chat.IsVisible);
            roofOn = roof;
            furnitureOn = furniture ?? true;
            labelsOn = labels;
            explodedOn = exploded;
            firstPersonOn = firstPerson;
            var tabletop = mode == ViewMode.Tabletop;
            var building = levelCount > 1;
            levelPicker.gameObject.SetActive(building);
            explodeButton.gameObject.SetActive(building && tabletop);
            roofButton.gameObject.SetActive(tabletop);
            furnitureButton.gameObject.SetActive(furniture.HasValue);
            resetButton.gameObject.SetActive(tabletop);
            controlsButton.gameObject.SetActive(!tabletop);
            walkControls.SetActive(!tabletop && firstPerson);
            explodeButton.Set(Icons.Layers, "Explode", exploded);
            roofButton.Set(Icons.Roofing, "Roof", roof);
            furnitureButton.Set(Icons.Weekend, "Furniture", furnitureOn);
            labelsButton.Set(Icons.Label, "Labels", labels);
            modeButton.Set(tabletop ? Icons.Walk : Icons.ViewInAr, tabletop ? "Walk in" : "Model", false);
            controlsButton.Set(Icons.Gamepad, "Controls", firstPerson);
        }

        public void SetHint(string hint)
        {
            hintPill.SetActive(!string.IsNullOrEmpty(hint));
            if (hintText.text != hint)
                hintText.text = hint;
        }
    }
}
