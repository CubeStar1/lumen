using System;
using System.Collections.Generic;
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

        [SerializeField] TMP_Text markText;
        [SerializeField] TMP_Text verdictText;
        [SerializeField] TMP_Text reasonText;
        [SerializeField] TMP_Text goodText;
        [SerializeField] TMP_Text fairText;
        [SerializeField] TMP_Text poorText;
        [SerializeField] TMP_Text closeCallText;
        [SerializeField] Button fixButton;
        [SerializeField] Button directionButton;
        [SerializeField] Button bedroomButton;
        [SerializeField] MomentumScroll scroll;

        public event Action FixRequested;
        public event Action DirectionRequested;

        /// <summary>The bedroom on show is the main one.</summary>
        public event Action MainBedroomChosen;

        /// <summary>The place on show.</summary>
        public VastuFinding Finding { get; private set; }

        void Awake()
        {
            fixButton.onClick.AddListener(() => FixRequested?.Invoke());
            directionButton.onClick.AddListener(() => DirectionRequested?.Invoke());
            bedroomButton.onClick.AddListener(() => MainBedroomChosen?.Invoke());
        }

        public void Show(VastuFinding finding)
        {
            Finding = finding;
            markText.text = VastuStyle.Icon(finding.Rating);
            markText.color = VastuStyle.Colour(finding.Rating);
            verdictText.text = VastuStyle.Verdict(finding);
            reasonText.text = finding.Reason;
            List(goodText, finding.Good);
            List(fairText, finding.Fair);
            List(poorText, finding.Poor);
            closeCallText.gameObject.SetActive(finding.CloseCall != null);
            if (finding.CloseCall is { } near)
                closeCallText.text = $"It is only {near.Degrees}° from the {near.Name}, where it would be {Word(near.Rating)}. Check the direction before changing anything.";
            fixButton.gameObject.SetActive(finding.Rating == VastuRating.Poor);
            directionButton.gameObject.SetActive(finding.CloseCall != null);
            bedroomButton.gameObject.SetActive(finding.Subject == Bedroom);
            SetVisible(true);
            scroll.JumpToTop();
        }

        /// <summary>Names the directions in a row, or leaves the row out.</summary>
        static void List(TMP_Text text, IReadOnlyCollection<string> places)
        {
            text.transform.parent.gameObject.SetActive(places.Count > 0);
            text.text = VastuStyle.Capital(string.Join(", ", places));
        }

        static string Word(VastuRating rating) => rating == VastuRating.Poor ? "unfavourable" : VastuStyle.Title(rating).ToLowerInvariant();
    }
}
