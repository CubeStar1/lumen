using System;
using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>Home page: every saved plan as a card with a picture of its model, with the way to start a new one always in reach.</summary>
    public sealed class LibraryScreen : AppScreen
    {
        const string ViewKey = "FloorPlanViz.CardView";

        [SerializeField] LibraryLayout layout;
        [SerializeField] Button settingsButton;
        [SerializeField] Button[] newPlanButtons;
        [SerializeField] SegmentedControl viewSwitch;
        [SerializeField] MomentumScroll scroll;
        [SerializeField] PullToRefresh pull;
        [SerializeField] RectTransform grid;
        [SerializeField] PlanCard cardTemplate;
        [SerializeField] GameObject placeholders;
        [SerializeField] GameObject banner;
        [SerializeField] TMP_Text bannerText;
        [SerializeField] Button bannerButton;
        [SerializeField] MessagePanel message;

        readonly Dictionary<string, PlanCard> cards = new();

        public event Action<RectTransform> NewPlanRequested;
        public event Action SampleRequested;
        public event Action SettingsRequested;
        public event Action RefreshRequested;
        public event Action<PlanSummary> PlanSelected;
        public event Action<PlanSummary, RectTransform> PlanMenuRequested;

        /// <summary>Whether nothing on the page is moving, so there is time for slower work.</summary>
        public bool IsAtRest => IsVisible && !scroll.IsMoving;

        CardView View => (CardView)viewSwitch.Selected;

        void Awake()
        {
            settingsButton.onClick.AddListener(() => SettingsRequested?.Invoke());
            bannerButton.onClick.AddListener(() => SettingsRequested?.Invoke());
            foreach (var button in newPlanButtons)
                button.onClick.AddListener(() => NewPlanRequested?.Invoke((RectTransform)button.transform));
            pull.Requested += () => RefreshRequested?.Invoke();
            viewSwitch.SetSegments(new[] { "3D", "Drawing" }, PlayerPrefs.GetInt(ViewKey, 0));
            viewSwitch.Changed += ChangeView;
            cardTemplate.gameObject.SetActive(false);
        }

        void ChangeView(int selected)
        {
            PlayerPrefs.SetInt(ViewKey, selected);
            foreach (var card in cards.Values)
                card.View = View;
        }

        public void ShowLoading() => placeholders.SetActive(cards.Count == 0 && !message.IsShown);

        /// <summary>Brings the cards up to date, keeping those already there so that nothing flickers and moved cards slide.</summary>
        public void ShowPlans(IReadOnlyList<PlanSummary> plans)
        {
            StopLoading();
            banner.SetActive(false);
            foreach (var gone in cards.Keys.Except(plans.Select(p => p.Id)).ToList())
                Remove(gone);
            for (var i = 0; i < plans.Count; i++)
            {
                if (!cards.TryGetValue(plans[i].Id, out var card))
                    card = Add(plans[i].Id, i);
                card.Show(plans[i]);
                card.transform.SetSiblingIndex(i);
            }
            layout.HasPlans = plans.Count > 0;
            if (plans.Count > 0)
                message.Hide();
            else
                message.Show(Icons.ViewInAr, $"Welcome to {Theme.AppName}", "Choose a photo or scan of a floor plan, then walk around it in 3D.",
                    ("New plan", () => NewPlanRequested?.Invoke(message.PrimaryButton)), ("Try the sample plan", () => SampleRequested?.Invoke()));
        }

        /// <summary>The server can't be reached. Cards already on the page stay, under a banner that says so.</summary>
        public void ShowUnavailable(string detail)
        {
            StopLoading();
            banner.SetActive(cards.Count > 0);
            bannerText.text = detail;
            layout.HasPlans = cards.Count > 0;
            if (cards.Count > 0)
                return;
            message.Show(Icons.CloudOff, "Can't load your plans", detail, ("Try again", TryAgain), ("Server settings", () => SettingsRequested?.Invoke()));
        }

        void TryAgain()
        {
            message.Hide();
            RefreshRequested?.Invoke();
        }

        public void Clear()
        {
            foreach (var id in cards.Keys.ToList())
                Remove(id);
            message.Hide();
            banner.SetActive(false);
        }

        public PlanCard Card(string id) => id != null && cards.TryGetValue(id, out var card) ? card : null;

        /// <summary>The card, if its model's picture can be seen on the page.</summary>
        public PlanCard CardWithModelInView(string id)
        {
            var card = Card(id);
            if (card == null || card.Cover == null || View != CardView.Model)
                return null;
            var centre = scroll.viewport.InverseTransformPoint(card.PictureArea.TransformPoint(card.PictureArea.rect.center));
            var isInView = centre.y > scroll.viewport.rect.yMin && centre.y < scroll.viewport.rect.yMax;
            return isInView ? card : null;
        }

        PlanCard Add(string id, int index)
        {
            var card = Instantiate(cardTemplate, grid);
            card.gameObject.SetActive(true);
            card.View = View;
            card.Opened += plan => PlanSelected?.Invoke(plan);
            card.MenuRequested += (plan, anchor) => PlanMenuRequested?.Invoke(plan, anchor);
            Appear.Play(card.gameObject, index);
            return cards[id] = card;
        }

        void Remove(string id)
        {
            cards.Remove(id, out var card);
            card.gameObject.SetActive(false);
            Destroy(card.gameObject);
        }

        void StopLoading()
        {
            placeholders.SetActive(false);
            pull.Finish();
        }
    }
}
