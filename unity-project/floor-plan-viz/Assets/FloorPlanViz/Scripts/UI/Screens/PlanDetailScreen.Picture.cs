using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Model;
using FloorPlanViz.Stage;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The picture on a plan's page: how the model and the floor plan are drawn for the open tab, and the controls around them.</summary>
    public sealed partial class PlanDetailScreen
    {
        void ShowView()
        {
            var isModel = Selected == View.Model;
            preview.SetShown(isModel);
            ShowControls();
            original.gameObject.SetActive(Selected == View.Original);
            if (Selected != View.Plan)
                return;
            outline.Draw();
            if (shownLevel == AllLevels)
                levelPicker.Select(levels.Count - (picked?.level ?? 0), notify: true);
        }

        /// <summary>The controls around the picture: those of the open tab, unless another state of the plan is being looked at.</summary>
        void ShowControls()
        {
            var isLooking = compareBar.IsVisible || versionBar.IsVisible;
            var hasRoom = Selected != View.Original && !isLooking && !(layout.IsSheet && chatPanel.IsVisible);
            var isWalking = IsInAr && photos.IsInside && photos.Current == null;
            modelMenu.IsInside = isWalking;
            modelMenu.Place(!layout.IsSheet, layout.IsSheet ? EyeSide : stageBar.Beside, !layout.IsSheet ? EyeTop : isWalking ? EyeOverBar : EyeFoot);
            modelMenu.IsAvailable = hasRoom && Selected == View.Model && !sun.IsShown && (!photos.IsShown || isWalking) && !direction.IsOpen;
            doorPill.gameObject.SetActive(hasRoom && vastu != null && !direction.IsOpen && picked == null && !isAtDoor);
            ViewPicker.gameObject.SetActive(!photos.IsShown && !IsInAr);
            layout.IsAsking = direction.IsOpen;
            levelPicker.gameObject.SetActive(IsBuilding && photos.Current == null);
            preview.IsCovered = photos.Current != null;
            zoom.ShowsStill = Selected == View.Model && photos.Current == null;
            sun.IsClockVisible = hasRoom && sun.IsShown && !direction.IsOpen;
            var side = outline.rectTransform.offsetMin.x;
            outline.rectTransform.offsetMin = new Vector2(side, sun.IsShown ? Top(sun.ClockArea) + OutlineGap : OutlineFoot);
        }

        void PointToOriginal(string id, int? level) =>
            original.SetSource($"{id}/{level}", cancellation => LoadPicture(id, level, cancellation));

        void OnBuilt()
        {
            DressModel();
            Focus();
            if (Tab == PlanTab.Renders && !photos.IsOpen)
                BeginPhoto();
        }

        /// <summary>Moves the picture in on the room it is about, or back out to the whole home.</summary>
        void Focus()
        {
            outline.Highlighted = Focused?.room;
            if (!preview.IsReady || photos.IsInside)
                return;
            if (Focused is { } room)
                preview.Bring(room.level, room.room);
            else if (preview.HasRoom)
                preview.Bring(0, null);
        }

        /// <summary>Lifts off the floors above the one on show, or above the room that is picked out, and marks the rooms as the open tab does.</summary>
        void DressModel()
        {
            if (!preview.IsReady)
                return;
            var model = preview.Model;
            var hasMarks = (vastu != null || sun.IsShown) && !direction.IsOpen;
            modelMenu.Apply(model, isOpen: Focused != null || sun.IsShown);
            model.VisibleUpTo = Focused?.level ?? (shownLevel == AllLevels ? levels.Count - 1 : shownLevel);
            if (hasMarks)
                model.LabelsVisible = Focused == null;
            if (photos.IsShown || direction.IsOpen)
                model.LabelsVisible = false;
            if (photos.IsInside)
                (model.Exploded, model.VisibleUpTo) = (false, levels.Count - 1);
            model.Annotate(hasMarks ? Mark : null);
            if (sun.IsShown && !direction.IsOpen)
                preview.ShowSun(sun.Report, sun.Now, Top(sun.ClockArea));
            else
                preview.HideSun();
            DressCompass();
        }

        void DressCompass()
        {
            DressPlan();
            if (!preview.IsReady)
                return;
            var hasRing = vastu != null || direction.IsOpen;
            preview.ShowCompass(hasRing ? Compass?.top : null, Compass?.centre ?? Vector2.zero, Top((RectTransform)doorPill.transform));
            var door = direction.IsOpen ? direction.Door : null;
            preview.ShowDoor(door == null ? 0 : Mathf.Max(0, levels.FindIndex(l => l.Index == door.Level)), door);
        }

        void ShowWhole()
        {
            Pick(null);
            if (preview.IsReady)
                preview.ShowWhole();
        }

        /// <summary>Colours the floor plan by Vastu's verdicts or by where the sun is, inside a compass.</summary>
        void DressPlan()
        {
            var level = levels[NearestLevel];
            outline.Highlighted = Focused?.room;
            outline.Verdicts = direction.IsOpen ? null
                : vastu != null ? LensPaint.Verdicts(level, vastu)
                : sun.IsShown ? LensPaint.Shades(level, sun.Report, sun.Now.Minute) : null;
            if (Compass is not { } compass)
            {
                wheel.Hide();
                outline.Surround = null;
                return;
            }
            var bounds = shown.Plan.Geometry.Bounds;
            var radius = CompassRing.Radius(bounds.Min.ToVector2(), bounds.Max.ToVector2(), compass.centre) + CompassClearance;
            outline.Surround = (compass.centre, radius * (1f + CompassWheel.WidthShare) * (1f + CompassWheel.ArrowShare));
            wheel.Show(compass.top, compass.centre, radius);
        }

        /// <summary>The bearing of the plan's top and the point directions are seen from, where they matter.</summary>
        (float top, Vector2 centre)? Compass
        {
            get
            {
                if (direction.IsOpen)
                    return (direction.Top, direction.Report.Centre.ToVector2());
                if (vastu != null)
                    return (vastu.Top.Value, vastu.Centre.ToVector2());
                if (!sun.IsShown)
                    return null;
                var bounds = shown.Plan.Geometry.Bounds;
                return (sun.Report.Top.Value, (bounds.Min.ToVector2() + bounds.Max.ToVector2()) / 2f);
            }
        }

        RoomNote Mark(LevelGeometry level, RoomData room) =>
            vastu != null ? LensPaint.Mark(level, room, vastu) : LensPaint.Mark(level, room, sun.Report, sun.Now.Minute);

        /// <summary>Pictures the room that is picked out in the sun of June and December.</summary>
        void TakePictures()
        {
            picturesAt = null;
            if (picked is { } room && sun.IsShown)
                sun.Illustrate((at, film) => preview.PictureRoom(room.level, room.room, at, film));
        }
    }
}
