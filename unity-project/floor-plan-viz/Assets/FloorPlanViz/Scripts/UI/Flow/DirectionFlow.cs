using System;
using System.Linq;
using FloorPlanViz.Api;
using FloorPlanViz.Data;

namespace FloorPlanViz.UI
{
    /// <summary>Finds out which way the open plan's home lies, for whatever needs to know.</summary>
    public sealed class DirectionFlow
    {
        readonly PlanApiClient api;
        readonly RequestRunner requests;
        readonly CompassScreen compass;

        PlanDocument document;
        VastuReport report;
        Action<VastuReport> onSet;

        public DirectionFlow(PlanApiClient api, RequestRunner requests, CompassScreen compass, PopoverMenu menu)
        {
            (this.api, this.requests, this.compass) = (api, requests, compass);
            compass.Chosen += Settle;
            compass.DoorMenuRequested += button => menu.Show(button,
                report.Entrances.Select(door => new MenuAction(door.Name, Icons.DoorFront, () => compass.GoBy(door))).ToArray());
        }

        /// <summary>Asks for the direction. What it does to the home's Vastu is handed on once it is set.</summary>
        public void Ask(PlanDocument asked, VastuReport known, Action<VastuReport> then)
        {
            (document, report, onSet) = (asked, known, then);
            compass.Open(known, asked.Plan.Geometry);
        }

        public void Close() => compass.SetVisible(false);

        async void Settle(float top, VastuEntrance door)
        {
            var orientation = new Orientation { Top = top, Door = door?.Id, Bedroom = report.Bedroom };
            await requests.Run("Setting the direction", token => api.OrientAsync(document.Id, orientation, token), onSet);
        }
    }
}
