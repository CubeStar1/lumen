using System;
using System.Linq;
using FloorPlanViz.AR;
using FloorPlanViz.Data;
using FloorPlanViz.Lighting;
using FloorPlanViz.Model;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace FloorPlanViz.UI
{
    /// <summary>The AR part of the app: runs the session, places the model and drives the HUD.</summary>
    public sealed class ArExperience : MonoBehaviour
    {
        static string PlacedHint => VirtualRoom.Current != null
            ? "Drag to turn · Scroll to resize · Click to move"
            : "Pinch to resize · Twist to rotate · Tap to move";

        const float ChangeSeconds = 1.8f;

        [SerializeField] ARSession session;
        [SerializeField] Camera arCamera;
        [SerializeField] FloorPlanBuilder builder;
        [SerializeField] PlacementController placement;
        [SerializeField] ViewModeController viewMode;
        [SerializeField] ArHud hud;

        FloorPlanModel model;
        int level;
        bool firstPerson = true;

        public event Action CloseRequested;

        public bool IsActive => model != null;

        /// <summary>The conversation over the camera view.</summary>
        public ArChat Chat => hud.Chat;

        /// <summary>The index of the level picked in the HUD, as the backend numbers it, or null where there is only one.</summary>
        public int? LevelInView => model.Levels.Count > 1 ? model.Levels[level].Index : null;

        void Awake()
        {
            placement.Placed += OnPlaced;
            hud.CloseRequested += () => CloseRequested?.Invoke();
            hud.PlaceRequested += () => placement.PlaceAhead();
            hud.RoofToggled += visible =>
            {
                model.RoofVisible = visible;
                RefreshToolbar();
            };
            hud.FurnitureToggled += visible =>
            {
                model.FurnitureVisible = visible;
                RefreshToolbar();
            };
            hud.LabelsToggled += visible =>
            {
                model.LabelsVisible = visible;
                RefreshToolbar();
            };
            hud.ModeRequested += ToggleMode;
            hud.ResetRequested += () => viewMode.ShowTabletop(model);
            hud.LevelSelected += SelectLevel;
            hud.ExplodeToggled += exploded =>
            {
                model.Exploded = exploded;
                RefreshToolbar();
            };
            hud.FirstPersonToggled += on =>
            {
                firstPerson = on;
                ShowWalkthrough();
                RefreshToolbar();
            };
        }

        void Update()
        {
            if (model != null && !placement.IsPlaced && hud.IsVisible)
                hud.SetPlaceReady(placement.IsAimed);
        }

        public void Enter(PlanDocument document)
        {
            session.enabled = true;
            arCamera.enabled = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            model = builder.Build(document.Plan.Geometry, null);
            level = model.Levels.Count - 1;
            hud.SetLevels(model.Levels.Select(l => Format.LevelLabel(l.Name)).ToList(), level);
            viewMode.LeaveInterior();
            placement.Begin(model, viewMode.TabletopSize);
            hud.ShowPlacing(document.Name);
            hud.Chat.View.ShowIdeas(ChatIdeas.For(document.Plan.Geometry, null));
        }

        public void Exit()
        {
            viewMode.LeaveRoom();
            placement.Clear();
            if (model != null)
                Destroy(model.gameObject);
            model = null;
            session.enabled = false;
            arCamera.enabled = false;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        /// <summary>Sweeps the model with light while a change to it is worked out.</summary>
        public void SetWorking(bool working)
        {
            if (model != null)
                model.Effects.IsScanning = working;
        }

        /// <summary>Swaps in an edited plan, keeping the placement, view mode and toggles.</summary>
        public void Rebuild(PlanResponse plan)
        {
            var parent = model.transform.parent;
            var wasPlaced = placement.IsPlaced;
            var labelsVisible = model.LabelsVisible;
            var roofVisible = model.RoofVisible;
            var furnitureHidden = model.HasFurniture && !model.FurnitureVisible;
            var exploded = model.Exploded;
            var local = (model.transform.localPosition, model.transform.localRotation, model.transform.localScale);
            var replaced = model;
            model = builder.Build(plan.Geometry, parent);
            replaced.gameObject.SetActive(false);
            Destroy(replaced.gameObject);
            model.LabelsVisible = labelsVisible;
            model.FurnitureVisible = !furnitureHidden;
            level = Mathf.Min(level, model.Levels.Count - 1);
            model.VisibleUpTo = level;
            hud.SetLevels(model.Levels.Select(l => Format.LevelLabel(l.Name)).ToList(), level);
            if (!wasPlaced)
            {
                placement.Begin(model, viewMode.TabletopSize);
                return;
            }

            placement.Replace(model);
            if (viewMode.Mode == ViewMode.Walkthrough)
                ShowWalkthrough();
            else
            {
                viewMode.ShowTabletop(model, animate: false);
                model.RoofVisible = roofVisible;
                model.Exploded = exploded;
                (model.transform.localPosition, model.transform.localRotation, model.transform.localScale) = local;
            }
            model.Effects.Reveal(ChangeSeconds);
            RefreshToolbar();
        }

        void OnPlaced()
        {
            viewMode.ShowTabletop(model);
            RefreshToolbar();
            hud.SetHint(PlacedHint);
        }

        void ToggleMode()
        {
            if (viewMode.Mode == ViewMode.Tabletop)
            {
                model.Exploded = false;
                ShowWalkthrough();
            }
            else
            {
                viewMode.ShowTabletop(model);
                model.VisibleUpTo = level;
                hud.SetHint(PlacedHint);
            }
            placement.TapToMove = viewMode.Mode == ViewMode.Tabletop;
            RefreshToolbar();
        }

        void SelectLevel(int index)
        {
            level = index;
            model.VisibleUpTo = index;
            if (viewMode.Mode == ViewMode.Walkthrough)
                ShowWalkthrough();
            RefreshToolbar();
        }

        /// <summary>Stands the viewer in the selected level's largest room. With game controls every level stays up so the stairs lead somewhere.</summary>
        void ShowWalkthrough()
        {
            viewMode.ShowWalkthrough(model, placement.EstimateFloorHeight(), level, firstPerson);
            model.VisibleUpTo = firstPerson ? model.Levels.Count - 1 : level;
            hud.SetHint(WalkthroughHint());
        }

        string WalkthroughHint()
        {
            var building = model.Levels.Count > 1;
            if (firstPerson)
                return building
                    ? "Left thumb to walk, right thumb to look. Take the stairs or pick a level."
                    : "Left thumb to walk, right thumb to look around.";
            return building
                ? $"You're on the {model.Levels[level].Name.ToLowerInvariant()}, in its largest room."
                : "You're standing in the largest room. Walk around to explore.";
        }

        void RefreshToolbar() =>
            hud.ShowPlaced(viewMode.Mode, model.RoofVisible, model.HasFurniture ? model.FurnitureVisible : null, model.LabelsVisible,
                model.Exploded, viewMode.FirstPerson);
    }
}
