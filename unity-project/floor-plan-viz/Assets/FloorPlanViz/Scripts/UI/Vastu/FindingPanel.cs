using System;
using System.Linq;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>What Vastu says about one place: the verdict, the reason, where it would be better, and a way to put it right.</summary>
    public sealed class FindingPanel : AppScreen
    {
        const string Bedroom = "bedroom";

        [SerializeField] Button backButton;
        [SerializeField] Image iconBackground;
        [SerializeField] TMP_Text iconText;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text zoneText;
        [SerializeField] TMP_Text verdictText;
        [SerializeField] TMP_Text reasonText;
        [SerializeField] GameObject closeCall;
        [SerializeField] TMP_Text closeCallText;
        [SerializeField] Button fixButton;
        [SerializeField] Button directionButton;
        [SerializeField] Button bedroomButton;
        [SerializeField] TMP_Text placesTitle;
        [SerializeField] PlaceChip chipTemplate;
        [SerializeField] MomentumScroll scroll;

        RowPool<PlaceChip> chips;

        public event Action BackRequested;
        public event Action FixRequested;
        public event Action DirectionRequested;

        /// <summary>The bedroom on show is the main one.</summary>
        public event Action MainBedroomChosen;

        /// <summary>The place on show.</summary>
        public VastuFinding Finding { get; private set; }

        void Awake()
        {
            backButton.onClick.AddListener(() => BackRequested?.Invoke());
            fixButton.onClick.AddListener(() => FixRequested?.Invoke());
            directionButton.onClick.AddListener(() => DirectionRequested?.Invoke());
            bedroomButton.onClick.AddListener(() => MainBedroomChosen?.Invoke());
        }

        public void Show(VastuFinding finding, string icon, string name)
        {
            Finding = finding;
            var colour = VastuStyle.Colour(finding.Rating);
            iconBackground.color = colour.WithAlpha(0.15f);
            iconText.text = icon;
            iconText.color = colour;
            nameText.text = name;
            zoneText.text = VastuStyle.Capital(finding.ZoneName) + (finding.Element == null ? "" : $" · {finding.Element}");
            verdictText.text = VastuStyle.Verdict(finding);
            reasonText.text = finding.Reason;
            closeCall.SetActive(finding.CloseCall != null);
            if (finding.CloseCall is { } near)
                closeCallText.text = $"<b>A close call</b>\nOnly {near.Degrees}° from the {near.Name}, where it would be {Word(near.Rating)}. Check the direction before changing anything.";
            fixButton.gameObject.SetActive(finding.Rating == VastuRating.Poor);
            directionButton.gameObject.SetActive(finding.CloseCall != null);
            bedroomButton.gameObject.SetActive(finding.Subject == Bedroom);

            placesTitle.text = finding.Room == null ? "Which way a main door suits" : $"Where a {finding.Subject} suits";
            chips ??= new RowPool<PlaceChip>(chipTemplate);
            var places = finding.Good.Select(p => (p, VastuRating.Good)).Concat(finding.Fair.Select(p => (p, VastuRating.Fair)))
                .Concat(finding.Poor.Select(p => (p, VastuRating.Poor))).ToList();
            chips.Show(places, (chip, place, _) => chip.Bind(place.p, place.Item2));
            SetVisible(true);
            scroll.JumpToTop();
        }

        static string Word(VastuRating rating) => rating switch
        {
            VastuRating.Good => "favourable",
            VastuRating.Fair => "acceptable",
            _ => "unfavourable",
        };
    }
}
