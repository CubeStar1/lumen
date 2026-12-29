using FloorPlanViz.Data;
using FloorPlanViz.Lighting;
using FloorPlanViz.Model;
using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>
    /// The stage in AR. All of it, the model with the compass or the sun around it, is set down on a surface of the real room and seen through
    /// the device's camera. The room can also be left for the model at life size, or the model be put up around the viewer in it.
    /// </summary>
    public sealed partial class PlanStage
    {
        const float SmallestSize = 0.08f;
        const float LargestSize = 6f;

        /// <summary>What a model fades towards in AR, where there is no sky behind it.</summary>
        static SkyTone Pale => SkyTone.Plain(LightPaper);

        Camera room;
        Transform spot;
        float firstSize;
        float size;
        float turn;

        /// <summary>Whether the stage is in use for AR.</summary>
        public bool IsInRoom => room != null;

        /// <summary>Whether what is on the screen is the device's camera view, rather than a picture of the stage.</summary>
        public bool ShowsRoom => IsInRoom && visitor == null;

        /// <summary>Whether the model is up around the viewer at life size, to be walked in for real.</summary>
        public bool IsAround { get; private set; }

        /// <summary>Has the stage be seen through this camera from now on. The model stays out of sight until it is set down.</summary>
        public void EnterRoom(Camera through)
        {
            ComeOut();
            room = through;
            stageCamera.View.enabled = false;
            stageCamera.View.targetTexture = null;
            LookThroughViewer();
            Relight();
        }

        /// <summary>Sets the stage down on a spot that it follows from then on.</summary>
        /// <param name="width">How wide the model stands, in metres.</param>
        public void SetDown(Transform onto, float width)
        {
            (spot, firstSize, size, turn) = (onto, width, width, 0f);
            Lay();
            Relight();
            if (model != null)
                model.Effects.Reveal(PreviewRise);
        }

        /// <summary>Takes the stage back out of the room, to be seen through its own camera.</summary>
        public void LeaveRoom()
        {
            if (!IsInRoom)
                return;
            ComeOut();
            (room, spot) = (null, null);
            Lay();
            LookThroughViewer();
            Relight();
            if (model == null || preview == null)
                return;
            stageCamera.View.targetTexture = preview;
            stageCamera.View.enabled = scenery.activeSelf;
            FramePreview(cut: true, PreviewZoom);
            ResetView();
        }

        /// <summary>Makes the model on the surface larger or smaller by a factor.</summary>
        public void Grow(float factor)
        {
            size = Mathf.Clamp(size * factor, SmallestSize, LargestSize);
            Lay();
        }

        /// <summary>Turns the model where it stands.</summary>
        public void Turn(float degrees)
        {
            turn += degrees;
            Lay();
            if (sunlight != null)
                MoveSun(sun);
        }

        /// <summary>Puts the model back to the size and the way round that it was set down.</summary>
        public void Straighten()
        {
            (size, turn) = (firstSize, 0f);
            Turn(0f);
        }

        /// <summary>Puts the model up around the viewer at life size, who then stands in a room of it, facing the most of that.</summary>
        /// <param name="feet">Where the viewer stands on the real floor.</param>
        public void PutAround(int level, RoomData wanted, Vector3 feet)
        {
            HideCompass();
            HideSun();
            IsAround = true;
            Dress(room.transform);
            var stand = scenery.transform;
            stand.localScale = Vector3.one / spot.lossyScale.x;
            var ahead = Vector3.ProjectOnPlane(room.transform.forward, Vector3.up);
            var heading = ahead.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(ahead).eulerAngles.y : 0f;
            stand.rotation = Quaternion.Euler(0f, heading - model.RoomOutlook(level, wanted), 0f);
            stand.position += feet - model.transform.TransformPoint(model.RoomCentre(level, wanted));
            ShowPlainLight();
            Physics.SyncTransforms();
        }

        /// <summary>Has the model at life size, as it is seen from inside.</summary>
        void Dress(Transform occupant)
        {
            Seat(1f);
            model.BaseVisible = false;
            model.SetOccupant(occupant);
        }

        /// <summary>Puts the stage where it belongs: on its spot in the room, or well away from there.</summary>
        void Lay()
        {
            var stand = scenery.transform;
            var isDown = spot != null;
            stand.SetParent(isDown ? spot : transform, false);
            stand.localPosition = Vector3.zero;
            stand.localRotation = Quaternion.Euler(0f, isDown ? turn : 0f, 0f);
            stand.localScale = Vector3.one * (isDown ? size : 1f);
            Physics.SyncTransforms();
        }

        void PutAway()
        {
            var stand = scenery.transform;
            stand.SetParent(transform, false);
            stand.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            stand.localScale = Vector3.one;
        }

        /// <summary>Has the letters and labels on the stage turn to whoever looks at it now.</summary>
        void LookThroughViewer()
        {
            compass.Viewer = sunPath.Viewer = Viewer.transform;
            if (model != null)
                model.LabelViewer = Viewer;
        }

        /// <summary>Lights the model and what it fades into anew, after it has come to stand somewhere else.</summary>
        void Relight()
        {
            if (sunlight != null)
            {
                MoveSun(sun);
                return;
            }
            ShowPlainLight();
            SetSky(SkyTone.Studio);
        }

        /// <summary>The usual light on the model: that of the room it is in, or of the studio.</summary>
        void ShowPlainLight()
        {
            if (ShowsRoom)
                surroundings.ShowRoom();
            else
                surroundings.ShowStudio();
        }

        /// <summary>
        /// Has the stage's own camera look from where the device is, to take a picture without the room. A model on a table is looked at from the
        /// same side but from close by, to fill the picture.
        /// </summary>
        void StandIn()
        {
            if (IsAround)
            {
                stageCamera.View.transform.SetPositionAndRotation(room.transform.position, room.transform.rotation);
                stageCamera.View.projectionMatrix = room.projectionMatrix;
                return;
            }
            var middle = Vector3.up * (model.HeightsOf(model.VisibleUpTo).y * model.transform.localScale.x * TallShare);
            var towards = Quaternion.LookRotation(middle - scenery.transform.InverseTransformPoint(room.transform.position)).eulerAngles;
            stageCamera.Glance(middle, StageCamera.SubjectRadius * PreviewZoom, towards.y, Mathf.Clamp(Mathf.DeltaAngle(0f, towards.x), 0f, 90f));
        }
    }
}
