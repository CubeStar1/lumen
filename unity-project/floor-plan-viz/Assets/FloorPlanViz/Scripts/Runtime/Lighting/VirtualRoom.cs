using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace FloorPlanViz.Lighting
{
    /// <summary>The room that stands in for the real one where there is no camera to see it with, as in the Editor.</summary>
    public sealed class VirtualRoom : MonoBehaviour
    {
        /// <summary>The layer AR Foundation puts the room on. Only its stand-in for the device's camera draws it.</summary>
        public const int Layer = 30;

        [SerializeField] Vector3 sunAngles;
        [SerializeField] Color sunColour = Color.white;
        [SerializeField] float sunPower = 1f;

        [Tooltip("Width of a model that suits the table, in metres.")]
        [SerializeField] float modelSize = 1f;

        [Tooltip("Index of the renderer for things at life size.")]
        [SerializeField] int lifeSizeRenderer;

        /// <summary>The room in use, or null where the camera shows a real one.</summary>
        public static VirtualRoom Current { get; private set; }

        public Quaternion Sun => Quaternion.Euler(sunAngles);
        public Color SunColour => sunColour;
        public float SunPower => sunPower;
        public float ModelSize => modelSize;

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        IEnumerator Start()
        {
            Camera view = null;
            while (view == null)
            {
                yield return null;
                view = FindObjectsByType<Camera>(FindObjectsInactive.Include).FirstOrDefault(c => c.scene == gameObject.scene);
            }
            view.clearFlags = CameraClearFlags.Skybox;
            var look = view.GetUniversalAdditionalCameraData();
            look.SetRenderer(lifeSizeRenderer);
            look.renderPostProcessing = true;
            look.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            look.volumeLayerMask = 1 << Layer;
        }
    }
}
