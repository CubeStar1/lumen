using System;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Vastu on the open plan's page: fetches the verdicts and keeps them up with the plan.</summary>
    public sealed class VastuFlow
    {
        const string Checking = "Checking Vastu";

        readonly PlanApiClient api;
        readonly RequestRunner requests;
        readonly PlanDetailScreen detail;
        readonly DirectionFlow direction;
        readonly AssistantFlow assistant;
        readonly Toast toast;

        PlanDocument document;
        VastuReport report;
        CancellationTokenSource fetching;

        public VastuFlow(PlanApiClient api, RequestRunner requests, PlanDetailScreen detail, DirectionFlow direction, AssistantFlow assistant,
            Toast toast)
        {
            (this.api, this.requests, this.detail, this.direction, this.assistant, this.toast) = (api, requests, detail, direction, assistant, toast);
            detail.VastuRequested += Begin;
            detail.DirectionRequested += AskDirection;
            detail.MainBedroomChosen += room => Orient(new Orientation { Top = report.Top, Door = report.Door, Bedroom = room });
            assistant.PlanChanged += Renew;
        }

        public void Open(PlanDocument opened) => (document, report) = (opened, null);

        public void Close()
        {
            fetching?.Cancel();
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

        void AskDirection() => direction.Ask(document, report, Take);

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
