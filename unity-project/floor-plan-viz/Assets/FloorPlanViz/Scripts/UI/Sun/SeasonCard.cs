using System;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FloorPlanViz.UI
{
    /// <summary>A room at one end of the year, with a picture of the sun in it.</summary>
    public sealed class SeasonCard : MonoBehaviour
    {
        const int Width = 480;
        const int Height = 336;

        public const float Aspect = (float)Width / Height;

        [SerializeField] Button button;
        [SerializeField] RawImage picture;
        [SerializeField] TMP_Text hoursText;

        RenderTexture film;

        public event Action Tapped;

        /// <summary>What the picture is taken on.</summary>
        public RenderTexture Film => film != null ? film : film = new RenderTexture(new RenderTextureDescriptor(Width, Height, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4, sRGB = true });

        void Awake() => button.onClick.AddListener(() => Tapped?.Invoke());

        public void Show(SunSeason season)
        {
            hoursText.text = SunStyle.Hours(season.Hours);
            picture.enabled = false;
        }

        public void Reveal()
        {
            picture.texture = film;
            picture.enabled = true;
        }

        void OnDestroy()
        {
            if (film == null)
                return;
            film.Release();
            Destroy(film);
        }
    }
}
