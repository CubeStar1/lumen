using System;
using System.Collections.Generic;
using System.Threading;
using FloorPlanViz.Api;
using FloorPlanViz.Data;
using UnityEngine;

namespace FloorPlanViz.UI
{
    /// <summary>Sunlight on the open plan's page: fetches the sun for a day and a city, and keeps it up with the plan.</summary>
    public sealed class SunFlow
    {
        const string Following = "Following the sun";
        const string CityKey = "FloorPlanViz.City";
        const int TypicalDay = 21;
        const int June = 6;
        const int December = 12;

        readonly PlanApiClient api;
        readonly RequestRunner requests;
        readonly PlanDetailScreen detail;
        readonly DirectionFlow direction;
        readonly AssistantFlow assistant;
        readonly PopoverMenu menu;
        readonly Toast toast;

        PlanDocument document;
        CancellationTokenSource fetching;
        List<City> cities;
        int? month;

        public SunFlow(PlanApiClient api, RequestRunner requests, PlanDetailScreen detail, DirectionFlow direction, AssistantFlow assistant, PopoverMenu menu, Toast toast)
        {
            (this.api, this.requests, this.detail, this.direction, this.assistant) = (api, requests, detail, direction, assistant);
            (this.menu, this.toast) = (menu, toast);
            detail.SunlightRequested += Begin;
            detail.Sun.DayRequested += GoTo;
            detail.Sun.DaysRequested += OfferDays;
            detail.CityRequested += AskCity;
            detail.Sun.DirectionRequested += AskDirection;
            assistant.PlanChanged += Renew;
        }

        public void Open(PlanDocument opened)
        {
            (document, month) = (opened, null);
            Preview();
        }

        public void Close()
        {
            fetching?.Cancel();
            document = null;
        }

        /// <summary>The day on show, as the device has it, which may not be the server's.</summary>
        DateTime Day => month is { } typical ? new DateTime(DateTime.Today.Year, typical, TypicalDay) : DateTime.Today;

        async void Begin()
        {
            month = null;
            if (!document.IsSaved)
                await assistant.SaveSample();
            if (document is not { IsSaved: true } asked)
            {
                detail.GiveUp(PlanTab.Sunlight);
                return;
            }
            SunReport report = null;
            await requests.Run(Following, token => FetchAsync(asked.Id, token), found => report = found);
            if (report == null)
                detail.GiveUp(PlanTab.Sunlight);
            else if (report.Top == null)
                AskDirection();
            else
                Take(report);
        }

        /// <summary>A plan that hasn't been given a city is taken to be where the last one was.</summary>
        async Awaitable<SunReport> FetchAsync(string id, CancellationToken cancellation)
        {
            var found = await api.SunlightAsync(id, Day, cancellation);
            var last = PlayerPrefs.GetString(CityKey);
            return found.CityChosen || last == "" || last == found.City.Id ? found : await api.SettleAsync(id, last, Day, cancellation);
        }

        void Take(SunReport found) => detail.ShowSunlight(found, month);

        async void AskDirection()
        {
            var asked = document;
            await requests.Run(Following, token => api.VastuAsync(asked.Id, token), known => direction.Ask(asked, known, _ => Refresh()));
        }

        void OfferDays(RectTransform button) => menu.Show(button,
            new MenuAction("Today", Icons.Sun, () => GoTo(null)),
            new MenuAction("June", Icons.Calendar, () => GoTo(June)),
            new MenuAction("December", Icons.Calendar, () => GoTo(December)),
            new MenuAction("Another month", Icons.MoreHoriz, detail.Sun.PickMonth));

        void GoTo(int? wanted)
        {
            month = wanted;
            Refresh();
        }

        async void AskCity()
        {
            if (cities != null)
            {
                detail.Sun.PickCity(cities, Settle);
                return;
            }
            await requests.Run("Loading cities", token => api.CitiesAsync(token), found =>
            {
                cities = found;
                detail.Sun.PickCity(cities, Settle);
            });
        }

        async void Settle(City city)
        {
            var id = document.Id;
            PlayerPrefs.SetString(CityKey, city.Id);
            await requests.Run(Following, token => api.SettleAsync(id, city.Id, Day, token), Take);
        }

        /// <summary>Works the sun out again after a change to the plan.</summary>
        void Renew()
        {
            if (detail.Sun.IsShown)
                Refresh();
            else
                Preview();
        }

        /// <summary>Finds out about today without a word, for the short account of a room.</summary>
        async void Preview()
        {
            fetching?.Cancel();
            if (document is not { IsSaved: true } asked)
                return;
            var source = fetching = new CancellationTokenSource();
            try
            {
                var found = await api.SunlightAsync(asked.Id, DateTime.Today, source.Token);
                if (document == asked && !source.IsCancellationRequested)
                    detail.Know(found);
            }
            catch (OperationCanceledException)
            {
            }
            catch (PlanApiException)
            {
                // The account of a room does without it. The tab says what is wrong when it is opened.
            }
        }

        /// <summary>Fetches the day on show without getting in the way.</summary>
        async void Refresh()
        {
            fetching?.Cancel();
            var source = fetching = new CancellationTokenSource();
            var asked = document;
            try
            {
                var found = await FetchAsync(asked.Id, source.Token);
                if (document == asked && !source.IsCancellationRequested)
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
