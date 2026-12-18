using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    internal sealed class StrikeRibbon : MonoBehaviour
    {
        private const int Slices = 32;
        private const float Duration = .22f;
        private static readonly int Fade = Shader.PropertyToID("_Fade");
        private static readonly int Phase = Shader.PropertyToID("_Phase");
        private static readonly int Power = Shader.PropertyToID("_Power");
        private readonly Vector3[] vertices = new Vector3[(Slices + 1) * 2];
        private readonly MaterialPropertyBlock finish = new MaterialPropertyBlock();
        private Mesh mesh;
        private Material material;
        private MeshRenderer surface;
        private float age;

        internal static StrikeRibbon Create(Transform parent)
        {
            var ribbon = ShiftWorld.Node(parent, "Cutting edge", Vector3.zero).gameObject.AddComponent<StrikeRibbon>();
            ribbon.material = new Material(Resources.Load<Shader>("StrikeRibbon"));
            FoundryFxSurface.BindArt(ribbon.material);
            ribbon.mesh = new Mesh { name = "Melee edge" };
            ribbon.mesh.MarkDynamic();
            var uv = new Vector2[ribbon.vertices.Length];
            var indices = new int[Slices * 6];
            for (int i = 0; i <= Slices; i++)
            {
                int pair = i * 2;
                uv[pair] = new Vector2(i / (float)Slices, 0f);
                uv[pair + 1] = new Vector2(i / (float)Slices, 1f);
                if (i == Slices) break;
                int face = i * 6;
                indices[face] = pair;
                indices[face + 1] = pair + 1;
                indices[face + 2] = pair + 2;
                indices[face + 3] = pair + 2;
                indices[face + 4] = pair + 1;
                indices[face + 5] = pair + 3;
            }
            ribbon.mesh.vertices = ribbon.vertices;
            ribbon.mesh.uv = uv;
            ribbon.mesh.SetTriangles(indices, 0, false);
            ribbon.gameObject.AddComponent<MeshFilter>().sharedMesh = ribbon.mesh;
            ribbon.surface = ribbon.gameObject.AddComponent<MeshRenderer>();
            ribbon.surface.sharedMaterial = ribbon.material;
            ribbon.surface.shadowCastingMode = ShadowCastingMode.Off;
            ribbon.surface.receiveShadows = false;
            ribbon.Hide();
            return ribbon;
        }

        internal void Play(Vector3 origin, Vector3 direction, float reach, float halfAngle, bool heavy)
        {
            transform.position = origin;
            for (int i = 0; i <= Slices; i++)
            {
                float t = i / (float)Slices;
                float arc = Mathf.Sin(t * Mathf.PI);
                Vector3 ray = Quaternion.AngleAxis(Mathf.Lerp(-halfAngle, halfAngle, heavy ? 1 - t : t), Vector3.up) * direction;
                float tip = GroundPressure.Clip(origin, ray, reach * Mathf.Lerp(.82f, 1f, arc));
                float heel = Mathf.Max(0f, tip - (heavy ? .71f : .50f) * arc * Mathf.Clamp01(tip));
                Vector3 lift = Vector3.up * (.30f * (t - .5f));
                vertices[i * 2] = ray * heel + lift - Vector3.up * arc * .17f;
                vertices[i * 2 + 1] = ray * tip + lift;
            }
            mesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(reach * 2, 1f, reach * 2));
            age = 0f;
            finish.SetFloat(Power, heavy ? 1.28f : 1f);
            Render();
            gameObject.SetActive(true);
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= Duration) Hide();
            else Render();
        }

        private void Render()
        {
            finish.SetFloat(Phase, Mathf.Lerp(.59f, 1f, Mathf.Clamp01(age / .054f)));
            finish.SetFloat(Fade, 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.056f, Duration, age)));
            surface.SetPropertyBlock(finish);
        }

        internal void Hide() => gameObject.SetActive(false);

        private void OnDestroy()
        {
            Destroy(mesh);
            Destroy(material);
        }
    }
}
