using System;
using System.Linq;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Vastu on the open plan's page: finds out which way the home lies, fetches the verdicts and keeps them up with the plan.</summary>
    public sealed class VastuFlow
    {
        const string Checking = "Checking Vastu";

        readonly PlanApiClient api;
        readonly RequestRunner requests;
        readonly PlanDetailScreen detail;
        readonly CompassScreen compass;
        readonly AssistantFlow assistant;
        readonly Toast toast;

        PlanDocument document;
        VastuReport report;
        CancellationTokenSource fetching;

        public VastuFlow(PlanApiClient api, RequestRunner requests, PlanDetailScreen detail, CompassScreen compass, PopoverMenu menu,
            AssistantFlow assistant, Toast toast)
        {
            (this.api, this.requests, this.detail, this.compass, this.assistant, this.toast) = (api, requests, detail, compass, assistant, toast);
            detail.VastuRequested += Begin;
            detail.DirectionRequested += AskDirection;
            detail.MainBedroomChosen += room => Orient(new Orientation { Top = report.Top, Door = report.Door, Bedroom = room });
            compass.Chosen += (top, door) => Orient(new Orientation { Top = top, Door = door?.Id, Bedroom = report.Bedroom });
            compass.DoorMenuRequested += button => menu.Show(button,
                report.Entrances.Select(door => new MenuAction(door.Name, Icons.DoorFront, () => compass.GoBy(door))).ToArray());
            assistant.PlanChanged += Renew;
        }

        public void Open(PlanDocument opened) => (document, report) = (opened, null);

        public void Close()
        {
            fetching?.Cancel();
            compass.SetVisible(false);
            document = null;
        }

        async void Begin()
        {
            if (!document.IsSaved)
                await assistant.SaveSample();
            if (document is not { IsSaved: true } asked)
                return;
            await requests.Run(Checking, token => api.VastuAsync(asked.Id, token), found =>
            {
                report = found;
                if (found.Top == null)
                    AskDirection();
                else
                    detail.ShowVastu(found);
            });
        }

        void AskDirection() => compass.Open(report, document.Plan.Geometry);

        async void Orient(Orientation orientation)
        {
            var id = document.Id;
            await requests.Run(Checking, token => api.OrientAsync(id, orientation, token), Take);
        }

        void Take(VastuReport found)
        {
            report = found;
            detail.ShowVastu(found);
        }

        /// <summary>Checks the plan again after a change, without getting in the way.</summary>
        async void Renew()
        {
            if (!detail.ShowsVastu)
                return;
            fetching?.Cancel();
            fetching = new CancellationTokenSource();
            var asked = document;
            try
            {
                var found = await api.VastuAsync(asked.Id, fetching.Token);
                if (document == asked && detail.ShowsVastu)
                    Take(found);
            }
            catch (OperationCanceledException)
            {
            }
            catch (PlanApiException error)
            {
                toast.Show(error.Message, ToastKind.Error);
            }
        }
    }
}
