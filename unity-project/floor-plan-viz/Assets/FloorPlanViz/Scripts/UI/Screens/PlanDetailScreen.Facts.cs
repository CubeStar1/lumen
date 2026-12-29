using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Model;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>The top of the panel on a plan's page: the facts of the open tab, and the picture behind the first one's title.</summary>
    public sealed partial class PlanDetailScreen
    {
        const float CoverHeight = 218f;
        const float PhoneCoverHeight = 132f;
        const int PortraitWidth = 1200;

        /// <summary>Which part of a tall picture the cover keeps: the furniture of a room, and the middle of a home.</summary>
        const float RoomFocusHeight = 0.24f;
        const float HomeFocusHeight = 0.5f;

        RenderTexture portrait;
        bool needsPortrait;

        /// <summary>The photo on the cover, or null while the model is on it.</summary>
        string coverPhoto;

        public event Action CityRequested;

        void ArrangePanel()
        {
            var height = IsInAr ? 0f : layout.IsSheet ? PhoneCoverHeight : CoverHeight;
            header.Arrange(layout.IsSheet, height, folds: layout.IsCard);
            overview.Arrange(height);
            photos.IsNarrow = layout.IsSheet;
        }

        /// <summary>Puts the name of what is on show and a few facts about it at the top of the panel.</summary>
        void ShowName()
        {
            if (photos.Current is { } photo)
                header.ShowPlace(LookOf(photo), PhotoLook.Facts(photo), canStep: photos.All.Count > 1);
            else if (picked is { } pick)
                header.ShowPlace(PlaceLook.Of(pick.room), Facts(levels[pick.level], pick.room), canStep: true);
            else if (isAtDoor)
                header.ShowPlace(PlaceLook.Of(null), DoorFacts(), canStep: false);
            else
                header.ShowHome(HomeFacts());
        }

        IReadOnlyList<Fact> HomeFacts()
        {
            var size = shown.Plan.Geometry.Bounds.Size;
            var area = new Fact("Area", Format.Area(ShownLevels().SelectMany(l => l.level.Rooms).Where(r => !r.Outdoor).Sum(r => r.Area)));
            var extent = new Fact("Size", Format.Size(size.x, size.y));
            return Tab switch
            {
                PlanTab.Sunlight => SunFacts(),
                PlanTab.Vastu => VastuStyle.Facts(vastu),
                PlanTab.Renders => new[] { new Fact("Renders", photos.All.Count.ToString()), area, extent },
                _ when shown.IsSaved => new[] { new Fact("Version", shown.Version.ToString(), () => VersionsRequested?.Invoke()), area, extent },
                _ => new[] { new Fact("Rooms", ShownLevels().Sum(l => l.level.Rooms.Count).ToString()), area, extent },
            };
        }

        /// <summary>The sun on the home. Until it is known which way that lies, only what goes for the whole city is.</summary>
        IReadOnlyList<Fact> SunFacts()
        {
            var report = sun.Report ?? knownSun;
            var lit = !sun.IsShown ? null : sun.LitCount == 0 ? "None" : Format.Rooms(sun.LitCount);
            return new[]
            {
                new Fact("In the sun", lit),
                new Fact("Sunset", report == null ? null : SunStyle.Clock(report.Sunset)),
                new Fact("City", report?.City.Name, sun.IsShown ? () => CityRequested?.Invoke() : null),
            };
        }

        IReadOnlyList<Fact> Facts(LevelGeometry level, RoomData room)
        {
            var facts = RoomFacts.Of(room, level);
            return new[]
            {
                new Fact("Area", Format.Area(room.Area)), new Fact("Size", Format.Size(facts.Size.x, facts.Size.y)),
                IsBuilding ? new Fact("Floor", Format.LevelLabel(level.Name)) : new Fact("Windows", facts.Windows.ToString()),
            };
        }

        IReadOnlyList<Fact> DoorFacts() => vastu?.Entrance is not { } door ? Array.Empty<Fact>()
            : new[] { new Fact("Door", door.Name), new Fact("Faces", Bearing.Name(VastuStyle.Facing(vastu))) };

        /// <summary>The room that a photo is of, by its name, if the plan still has it.</summary>
        (int level, RoomData room)? RoomOf(Photo photo) => photo.View != PhotoVantage.Inside ? null
            : levels.SelectMany((level, i) => level.Rooms.Select(room => ((int, RoomData)?)(i, room))).FirstOrDefault(r => RoomLabel.TitleCase(r.Value.Item2.Name) == photo.Title);

        PlaceLook LookOf(Photo photo) => RoomOf(photo) is { } found ? PlaceLook.Of(found.room) : PlaceLook.Home(photo.Title);

        /// <summary>What a photo taken now would be of: the view of the one that is on show, or else what the model shows.</summary>
        public PhotoRequest DescribePhoto()
        {
            if (photos.Current is not { } photo)
                return photos.Describe(preview.Model, !IsBuilding || shownLevel == AllLevels ? null : levels[shownLevel].Index);
            return RoomOf(photo) is { } found
                ? photos.DescribeAgain(levels[found.level].Index, found.room.Id)
                : photos.DescribeAgain(levels.FirstOrDefault(l => l.Name == photo.Title)?.Index, null);
        }

        /// <summary>Shows the latest photo behind the title, or the model until there is one.</summary>
        async void ShowCover()
        {
            var count = photos.All.Count;
            header.CoverLink = count == 0 ? "New render" : count == 1 ? "1 render" : $"{count} renders";
            var latest = photos.All.FirstOrDefault();
            if (latest != null && latest.Id == coverPhoto)
                return;
            coverPhoto = latest?.Id;
            if (latest == null)
            {
                overview.ShowCover(portrait, HomeFocusHeight);
                return;
            }
            try
            {
                var picture = await photos.LoadPicture(latest);
                if (this != null && coverPhoto == latest.Id && picture != null)
                    overview.ShowCover(picture, latest.View == PhotoVantage.Inside ? RoomFocusHeight : HomeFocusHeight);
            }
            catch (OperationCanceledException)
            {
            }
        }

        void ForgetCover()
        {
            (coverPhoto, needsPortrait) = (null, true);
            overview.ShowCover(null, HomeFocusHeight);
        }

        /// <summary>Takes the model's picture for the cover as soon as nothing else is going on with it.</summary>
        void TakePortrait()
        {
            if (IsInAr || !needsPortrait || coverPhoto != null || Tab != PlanTab.Overview || picked != null || Selected != View.Model || !preview.IsReady)
                return;
            if (portrait == null)
                portrait = new RenderTexture(PortraitWidth, Mathf.RoundToInt(PortraitWidth * CoverHeight / DetailLayout.MaxPanel), 24, RenderTextureFormat.ARGB32)
                {
                    name = "Cover", antiAliasing = 4,
                };
            if (!preview.Portray(portrait))
                return;
            needsPortrait = false;
            overview.ShowCover(portrait, HomeFocusHeight);
        }

        /// <summary>Opens the latest photo, or the tab to make the first one.</summary>
        void FollowCover()
        {
            if (photos.All.FirstOrDefault() is { } latest)
                photos.Open(latest);
            else
                ShowTab(PlanTab.Renders);
        }

        void OnDestroy()
        {
            if (portrait == null)
                return;
            portrait.Release();
            Destroy(portrait);
        }
    }
}
