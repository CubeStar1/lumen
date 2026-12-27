using System;
using System.Linq;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Finds out which way the open plan's home lies, for whatever needs to know: by hand on its page, or with the device's compass.</summary>
    public sealed class DirectionFlow
    {
        readonly PlanApiClient api;
        readonly RequestRunner requests;
        readonly PlanDetailScreen detail;
        readonly CompassScreen compass;
        readonly PopoverMenu menu;

        PlanDocument document;
        VastuReport report;
        Action<VastuReport> onSet;

        public DirectionFlow(PlanApiClient api, RequestRunner requests, PlanDetailScreen detail, CompassScreen compass, PopoverMenu menu)
        {
            (this.api, this.requests, this.detail, this.compass, this.menu) = (api, requests, detail, compass, menu);
            var byHand = detail.Direction;
            byHand.Chosen += Settle;
            byHand.CompassRequested += () => compass.Open(report, document.Plan.Geometry, byHand.Door);
            byHand.DoorMenuRequested += button => OfferDoors(button, byHand.GoBy);
            compass.Chosen += Settle;
            compass.DoorMenuRequested += button => OfferDoors(button, compass.GoBy);
        }

        /// <summary>Asks for the direction. What it does to the home's Vastu is handed on once it is set.</summary>
        public void Ask(PlanDocument asked, VastuReport known, Action<VastuReport> then)
        {
            (document, report, onSet) = (asked, known, then);
            detail.AskDirection(known);
        }

        public void Close() => compass.SetVisible(false);

        void OfferDoors(RectTransform button, Action<VastuEntrance> onPicked) =>
            menu.Show(button, report.Entrances.Select(door => new MenuAction(door.Name, Icons.DoorFront, () => onPicked(door))).ToArray());

        async void Settle(float top, VastuEntrance door)
        {
            var orientation = new Orientation { Top = top, Door = door?.Id, Bedroom = report.Bedroom };
            await requests.Run("Setting the direction", token => api.OrientAsync(document.Id, orientation, token), onSet);
        }
    }
}
