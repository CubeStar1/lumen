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

        PlanDocument document;
        VastuReport report;
        CancellationTokenSource fetching;

        public VastuFlow(PlanApiClient api, RequestRunner requests, PlanDetailScreen detail, DirectionFlow direction, AssistantFlow assistant)
        {
            (this.api, this.requests, this.detail, this.direction, this.assistant) = (api, requests, detail, direction, assistant);
            detail.VastuRequested += Begin;
            detail.DirectionRequested += AskDirection;
            detail.MainBedroomChosen += room => Orient(new Orientation { Top = report.Top, Door = report.Door, Bedroom = room });
            assistant.PlanChanged += Renew;
        }

        public void Open(PlanDocument opened)
        {
            (document, report) = (opened, null);
            Renew();
        }

        public void Close()
        {
            fetching?.Cancel();
            document = null;
        }

        /// <summary>Shows what is known at once, or else finds out.</summary>
        async void Begin()
        {
            if (report != null)
            {
                Show();
                return;
            }
            if (!document.IsSaved)
                await assistant.SaveSample();
            if (document is { IsSaved: true } asked)
                await requests.Run(Checking, token => api.VastuAsync(asked.Id, token), found =>
                {
                    report = found;
                    Show();
                });
            if (report == null)
                detail.GiveUp(PlanTab.Vastu);
        }

        void Show()
        {
            if (report.Top == null)
                AskDirection();
            else
                detail.ShowVastu(report);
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

        /// <summary>Checks the plan without getting in the way, when it is opened and after each change.</summary>
        async void Renew()
        {
            fetching?.Cancel();
            if (document is not { IsSaved: true } asked)
                return;
            var source = fetching = new CancellationTokenSource();
            try
            {
                var found = await api.VastuAsync(asked.Id, source.Token);
                if (document != asked || source.IsCancellationRequested)
                    return;
                report = found;
                if (found.Top != null)
                    detail.ShowVastu(found);
            }
            catch (OperationCanceledException)
            {
            }
            catch (PlanApiException)
            {
                // What was known is out of date. The tab asks again when it is opened, and says what is wrong.
                report = null;
            }
        }
    }
}
