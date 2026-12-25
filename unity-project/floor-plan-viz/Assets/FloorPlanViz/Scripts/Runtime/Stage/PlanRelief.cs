using UnityEngine;

namespace FloorPlanViz.Stage
{
    /// <summary>The user's drawing as a sheet lying in space, whose walls rise off the paper as light once a beam has read them.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class PlanRelief : MonoBehaviour
    {
        const int Resolution = 200;
        const int InkSize = 384;
        const int SourceSize = 512;
        const float ArriveSeconds = 1.1f;
        const float FirstScanSeconds = 3.4f;
        const float SweepSeconds = 2.6f;
        const float DissolveSeconds = 1.1f;

        static readonly int PhotoId = Shader.PropertyToID("_Photo");
        static readonly int InkId = Shader.PropertyToID("_Ink");
        static readonly int RiseId = Shader.PropertyToID("_Rise");
        static readonly int ScanId = Shader.PropertyToID("_Scan");
        static readonly int BeamId = Shader.PropertyToID("_Beam");
        static readonly int FadeId = Shader.PropertyToID("_Fade");

        static readonly Vector3 StartPosition = new(0f, 1.1f, -0.7f);
        static readonly Quaternion StartRotation = Quaternion.Euler(-68f, 0f, 9f);

        [SerializeField] Material inkMaterial;

        Material material;
        Mesh mesh;
        RenderTexture ink;
        float time;
        float leaving = -1f;

        /// <summary>Where the beam is, from -0.5 to 0.5 across the sheet, for the dust that rises from it.</summary>
        public float BeamOffset { get; private set; }

        public bool IsReading => gameObject.activeSelf && time > ArriveSeconds * 0.7f && leaving < 0f;

        void Awake()
        {
            material = GetComponent<MeshRenderer>().material;
            mesh = Sheet();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public void Show(Texture photo)
        {
            gameObject.SetActive(true);
            time = 0f;
            leaving = -1f;
            Release();
            ink = InkMap(photo);
            material.SetTexture(PhotoId, photo);
            material.SetTexture(InkId, ink);
            var aspect = (float)photo.width / photo.height;
            transform.localScale = aspect > 1f ? new Vector3(1f, 1f, 1f / aspect) : new Vector3(aspect, 1f, 1f);
            Animate();
        }

        /// <summary>Sinks the walls of light and fades the sheet, to make way for the real model.</summary>
        public void Dissolve() => leaving = Mathf.Max(leaving, 0f);

        public void Hide()
        {
            gameObject.SetActive(false);
            Release();
        }

        void Update()
        {
            time += Time.deltaTime;
            if (leaving >= 0f)
                leaving += Time.deltaTime / DissolveSeconds;
            Animate();
            if (leaving >= 1f)
                Hide();
        }

        void Animate()
        {
            var arrival = 1f - Mathf.Pow(1f - Mathf.Clamp01(time / ArriveSeconds), 3f);
            transform.localPosition = Vector3.LerpUnclamped(StartPosition, Vector3.zero, arrival);
            transform.localRotation = Quaternion.SlerpUnclamped(StartRotation, Quaternion.identity, arrival);

            var reading = Mathf.Max(0f, time - ArriveSeconds * 0.8f);
            var first = Mathf.SmoothStep(0f, 1f, reading / FirstScanSeconds);
            var again = Mathf.PingPong(Mathf.Max(0f, reading - FirstScanSeconds) / SweepSeconds, 1f);
            var beam = reading < FirstScanSeconds ? first : 1f - Mathf.SmoothStep(0f, 1f, again);
            BeamOffset = Mathf.Lerp(-0.55f, 0.55f, beam);

            var staying = 1f - Mathf.SmoothStep(0f, 1f, leaving);
            material.SetFloat(BeamId, leaving < 0f ? Mathf.Lerp(-0.05f, 1.05f, beam) : -2f);
            material.SetFloat(ScanId, Mathf.Lerp(-0.05f, 1.1f, first));
            material.SetFloat(RiseId, Mathf.Clamp01(reading * 3f) * staying);
            material.SetFloat(FadeId, Mathf.Clamp01(time * 3f) * staying);
        }

        RenderTexture InkMap(Texture photo)
        {
            var source = RenderTexture.GetTemporary(new RenderTextureDescriptor(SourceSize, SourceSize, RenderTextureFormat.ARGB32, 0)
            {
                useMipMap = true,
                autoGenerateMips = true,
            });
            source.filterMode = FilterMode.Trilinear;
            Graphics.Blit(photo, source);
            var dark = RenderTexture.GetTemporary(InkSize, InkSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var thin = RenderTexture.GetTemporary(dark.descriptor);
            var result = new RenderTexture(dark.descriptor) { name = "Ink", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Graphics.Blit(source, dark, inkMaterial, 0);
            Graphics.Blit(dark, thin, inkMaterial, 1);
            Graphics.Blit(thin, result, inkMaterial, 2);
            RenderTexture.ReleaseTemporary(source);
            RenderTexture.ReleaseTemporary(dark);
            RenderTexture.ReleaseTemporary(thin);
            return result;
        }

        static Mesh Sheet()
        {
            var vertices = new Vector3[Resolution * Resolution];
            var uvs = new Vector2[vertices.Length];
            for (var i = 0; i < vertices.Length; i++)
            {
                var uv = new Vector2(i % Resolution, i / Resolution) / (Resolution - 1f);
                uvs[i] = uv;
                vertices[i] = new Vector3(uv.x - 0.5f, 0f, uv.y - 0.5f);
            }
            var triangles = new int[(Resolution - 1) * (Resolution - 1) * 6];
            for (int y = 0, t = 0; y < Resolution - 1; y++)
            for (var x = 0; x < Resolution - 1; x++)
            {
                var corner = y * Resolution + x;
                triangles[t++] = corner;
                triangles[t++] = corner + Resolution;
                triangles[t++] = corner + Resolution + 1;
                triangles[t++] = corner;
                triangles[t++] = corner + Resolution + 1;
                triangles[t++] = corner + 1;
            }
            return new Mesh
            {
                name = "Relief",
                vertices = vertices,
                uv = uvs,
                triangles = triangles,
                bounds = new Bounds(Vector3.zero, new Vector3(1.2f, 1f, 1.2f)),
            };
        }

        void Release()
        {
            if (ink == null)
                return;
            ink.Release();
            Destroy(ink);
            ink = null;
        }

        void OnDestroy()
        {
            Release();
            Destroy(mesh);
            Destroy(material);
        }
    }
}
