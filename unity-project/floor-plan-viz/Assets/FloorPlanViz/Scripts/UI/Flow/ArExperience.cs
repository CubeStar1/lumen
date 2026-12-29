using System;
using FloorPlanViz.AR;
using FloorPlanViz.Lighting;
using FloorPlanViz.Rendering;
using FloorPlanViz.Stage;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace FloorPlanViz.UI
{
    /// <summary>
    /// The AR part of the app: runs the session and finds a surface for the stage to stand on. The plan's page then goes over the camera view, and
    /// what fingers do to the model there is done here.
    /// </summary>
    public sealed class ArExperience : MonoBehaviour, IModelHandling
    {
        const float DegreesPerPixel = 0.25f;
        const float WheelStep = 1.08f;

        [SerializeField] ARSession session;
        [SerializeField] Camera arCamera;
        [SerializeField] PlanStage stage;
        [SerializeField] PlacementController placement;
        [SerializeField] ArHud hud;
        [SerializeField] float tabletopSize = 0.6f;

        bool isOnModel;

        public event Action CloseRequested;

        /// <summary>The stage stands in the room.</summary>
        public event Action Placed;

        public bool IsActive { get; private set; }

        /// <summary>How wide a model stands on a table, in metres.</summary>
        float TabletopSize => VirtualRoom.Current is { } room ? room.ModelSize : tabletopSize;

        void Awake()
        {
            placement.Placed += () =>
            {
                hud.SetVisible(false);
                stage.SetDown(placement.Spot, TabletopSize);
                Placed?.Invoke();
            };
            hud.CloseRequested += () => CloseRequested?.Invoke();
            hud.PlaceRequested += () => placement.PlaceAhead();
        }

        void Update()
        {
            if (IsActive && !placement.IsPlaced)
                hud.SetPlaceReady(placement.IsAimed);
        }

        public void Enter(string planName)
        {
            IsActive = true;
            session.enabled = true;
            arCamera.enabled = true;
            ViewCopy.Watched = arCamera;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            stage.EnterRoom(arCamera);
            placement.Begin(TabletopSize);
            hud.ShowPlacing(planName);
        }

        public void Exit()
        {
            IsActive = false;
            stage.LeaveRoom();
            placement.Clear();
            hud.Cut(false);
            ViewCopy.Watched = null;
            session.enabled = false;
            arCamera.enabled = false;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        public void Take(bool isOnTheModel) => isOnModel = isOnTheModel;

        public void Drag(Vector2 from, Vector2 to)
        {
            if (isOnModel)
                placement.Slide(from, to);
            else
                stage.Turn((from.x - to.x) * DegreesPerPixel);
        }

        public void Pinch(float ratio, float degrees)
        {
            stage.Grow(ratio);
            stage.Turn(degrees);
        }

        public void Scroll(float turns) => stage.Grow(Mathf.Pow(WheelStep, turns));

        public void Let() => placement.Settle();

        public void Straighten() => stage.Straighten();
    }
}
