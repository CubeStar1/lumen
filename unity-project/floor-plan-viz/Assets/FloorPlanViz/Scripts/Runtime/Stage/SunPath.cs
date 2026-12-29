using System.Collections.Generic;
using System.Linq;
using FloorPlanViz.Data;
using FloorPlanViz.Geometry;
using FloorPlanViz.Model;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>The sun and its way over a model, with the horizon it rises from and sets behind, in the model's metres.</summary>
    public sealed class SunPath : MonoBehaviour
    {
        const float Clearance = 1.5f;
        const float LetterClearance = 1.09f;
        const float LetterSize = 0.17f;
        const float DiscSize = 0.34f;
        const int RingSteps = 90;

        [SerializeField] LineRenderer horizon;
        [SerializeField] LineRenderer passed;
        [SerializeField] LineRenderer ahead;
        [SerializeField] Transform disc;

        [Tooltip("N, E, S and W.")]
        [SerializeField] TextMeshPro[] letters;
        CompassInk ink;

        [SerializeField] Transform viewer;

        readonly Dictionary<LineRenderer, float> widths = new();
        SunReport report;
        List<SunPoint> daytime;
        float radius;

        /// <summary>How far from the middle of the stage it reaches.</summary>
        public float Reach { get; private set; }

        /// <summary>Whoever looks at it, whom the sun and the letters turn to.</summary>
        public Transform Viewer
        {
            set => viewer = value;
        }

        public void Show(FloorPlanModel model, SunReport shown)
        {
            report = shown;
            daytime = shown.Path.Where(p => p.Altitude > 0f).ToList();
            var place = model.transform;
            var bounds = model.Geometry.Bounds;
            var (min, max) = (bounds.Min.ToVector2(), bounds.Max.ToVector2());
            var centre = (min + max) / 2f;
            var scale = place.localScale.x;
            transform.localScale = Vector3.one * scale;
            transform.localPosition = place.localPosition + new Vector3(centre.x, -model.BaseThickness, centre.y) * scale;
            radius = CompassRing.Radius(min, max, centre) + Clearance;
            Reach = radius * LetterClearance * scale;

            Draw(horizon, Enumerable.Range(0, RingSteps).Select(i => Sky(i * 360f / RingSteps, 0f)));
            (ink ??= new CompassInk(letters)).Paint();
            for (var i = 0; i < letters.Length; i++)
            {
                letters[i].transform.localPosition = Sky(i * 360f / letters.Length, 0f) * LetterClearance;
                letters[i].fontSize = radius * LetterSize * 5f;
            }
            disc.localScale = Vector3.one * (radius * DiscSize);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        public void Move(SunPoint now)
        {
            var isUp = now.Altitude > 0f;
            disc.gameObject.SetActive(isUp);
            var here = Sky(now.Azimuth, now.Altitude);
            disc.localPosition = here;
            var start = isUp ? new[] { here } : System.Array.Empty<Vector3>();
            Draw(passed, daytime.Where(p => p.Minute < now.Minute).Select(Sky).Concat(start));
            Draw(ahead, start.Concat(daytime.Where(p => p.Minute > now.Minute).Select(Sky)));
        }

        Vector3 Sky(SunPoint point) => Sky(point.Azimuth, point.Altitude);

        Vector3 Sky(float azimuth, float altitude)
        {
            var way = Bearing.OnPlan(azimuth, report.Top ?? 0f);
            var up = altitude * Mathf.Deg2Rad;
            return new Vector3(way.x * Mathf.Cos(up), Mathf.Sin(up), way.y * Mathf.Cos(up)) * radius;
        }

        static void Draw(LineRenderer line, IEnumerable<Vector3> points)
        {
            var all = points.ToArray();
            line.positionCount = all.Length;
            line.SetPositions(all);
        }

        /// <summary>Keeps the lines in proportion to the stage, whose size they don't take on by themselves.</summary>
        void Thicken()
        {
            foreach (var line in new[] { horizon, passed, ahead })
            {
                if (!widths.TryGetValue(line, out var width))
                    widths[line] = width = line.widthMultiplier;
                line.widthMultiplier = width * transform.parent.lossyScale.x;
            }
        }

        /// <summary>Turns the sun and the letters to whoever is looking.</summary>
        void LateUpdate()
        {
            Thicken();
            disc.rotation = viewer.rotation;
            var turn = Quaternion.Euler(90f, viewer.eulerAngles.y, 0f);
            foreach (var letter in letters)
                letter.transform.rotation = turn;
        }
    }
}
