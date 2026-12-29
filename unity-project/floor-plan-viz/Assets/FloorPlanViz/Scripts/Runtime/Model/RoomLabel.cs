using System.Globalization;
using FloorPlanViz.Data;
using TMPro;
using UnityEngine;

namespace FloorPlanViz.Model
{
    /// <summary>What a label says instead of a room's name: some words after a dot, or only the dot.</summary>
    public sealed class RoomNote
    {
        public Color Colour { get; set; }
        public string Words { get; set; }
    }

    /// <summary>A world-space room name on a rounded card that always faces the camera.</summary>
    [RequireComponent(typeof(TextMeshPro))]
    public sealed class RoomLabel : MonoBehaviour
    {
        [SerializeField] SpriteRenderer background;
        [SerializeField] Vector2 padding = new(0.5f, 0.3f);

        /// <summary>Nearer than this, in the model's metres, a label would only be in the way.</summary>
        const float ClosestView = 1.9f;

        const float DotSize = 0.5f;

        /// <summary>The card and its words in the app's dark look.</summary>
        static readonly Color DarkCard = new(0.17f, 0.195f, 0.25f, 0.94f);
        const string Faint = "6E6E73";
        const string PaleFaint = "C4C6CC";

        /// <summary>The camera to face, or null for the main one.</summary>
        public Camera Viewer { private get; set; }

        /// <summary>The room it names.</summary>
        public RoomData Room { get; private set; }

        TextMeshPro text;
        Color ink;
        bool? isShown;
        ModelEffects effects;

        void Awake()
        {
            text = GetComponent<TextMeshPro>();
            ink = text.color;
        }

        void Start() => effects = GetComponentInParent<ModelEffects>();

        public void Show(RoomData room)
        {
            Room = room;
            transform.localPosition = room.Centroid.ToWorld();
            Write(null);
        }

        /// <summary>Puts a note on the card, or the room's name and area when there is none.</summary>
        public void Write(RoomNote note)
        {
            var isDot = note != null && note.Words == null;
            text.text = note == null ? $"{TitleCase(Room.Name)}\n<size=70%><color=#{(Appearance.IsDark ? PaleFaint : Faint)}>{Room.Area:0.#} m²</color></size>"
                : isDot ? "" : $"<size=165%><size=240%><voffset=-0.09em><color=#{ColorUtility.ToHtmlStringRGB(note.Colour)}>•</color></voffset></size> {note.Words}</size>";
            isShown = null;
            background.color = isDot ? note.Colour : Appearance.IsDark ? DarkCard : Color.white;
            text.color = Appearance.IsDark ? Color.white : ink;
            background.transform.localScale = Vector3.one;
            if (isDot)
            {
                ShrinkToDot();
                return;
            }
            text.ForceMeshUpdate();
            background.size = (Vector2)text.textBounds.size + padding;
            background.transform.localPosition = new Vector3(text.textBounds.center.x, text.textBounds.center.y, 0.01f);
        }

        /// <summary>Two corners of the card make a circle, which is brought to the size of a dot.</summary>
        void ShrinkToDot()
        {
            var circle = 2f * background.sprite.border.x / background.sprite.pixelsPerUnit;
            background.size = Vector2.one * circle;
            background.transform.localScale = Vector3.one * (DotSize / circle);
            background.transform.localPosition = Vector3.forward * 0.01f;
        }

        public static string TitleCase(string value) =>
            CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.Trim().ToLowerInvariant());

        void LateUpdate()
        {
            var camera = Viewer != null ? Viewer : Camera.main;
            if (camera == null)
                return;
            var viewer = camera.transform;
            var offset = transform.position - viewer.position;
            transform.rotation = Quaternion.LookRotation(offset, viewer.up);
            var isBuilt = effects == null || effects.HasWalls;
            var isVisible = isBuilt && offset.magnitude > ClosestView * transform.lossyScale.x;
            if (isShown != isVisible)
                SetShown(isVisible);
        }

        /// <summary>Text that needs more than one page of letters is drawn in several parts, which come and go with the words.</summary>
        void SetShown(bool value)
        {
            isShown = value;
            foreach (var part in GetComponentsInChildren<Renderer>(true))
                part.forceRenderingOff = !value;
        }
    }
}
