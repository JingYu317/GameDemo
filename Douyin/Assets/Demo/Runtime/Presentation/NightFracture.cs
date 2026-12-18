using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    internal enum Fracture { Shear, Prism, Echo, Bell, Bank }

    internal sealed class NightFracture : MonoBehaviour
    {
        const float Tau = Mathf.PI * 2f;
        static readonly NightFracture[] Slots = new NightFracture[8];
        static readonly int AgeId = Shader.PropertyToID("_Age");
        static readonly Color32 Hot = new Color32(239, 130, 63, 255);
        static readonly Color32 Cold = new Color32(89, 220, 223, 255);
        static Material ink;
        static int cursor;
        readonly List<Vector3> vertices = new List<Vector3>(192);
        readonly List<Vector2> uv = new List<Vector2>(192);
        readonly List<Vector2> film = new List<Vector2>(192);
        readonly List<Color32> colors = new List<Color32>(192);
        readonly List<int> faces = new List<int>(288);
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        Mesh mesh;
        MeshRenderer surface;
        float age, duration;

        internal static void Clear()
        {
            foreach (var slot in Slots)
                if (slot != null) slot.gameObject.SetActive(false);
        }

        internal static void Play(Fracture kind, Vector3 at, Vector3 direction, float extent)
        {
            int i = cursor++ % Slots.Length;
            if (Slots[i] == null) Slots[i] = new GameObject("Heat and dust after contact").AddComponent<NightFracture>();
            var f = Slots[i];
            direction.y = 0;
            if (direction.sqrMagnitude < .01f) direction = Vector3.forward;
            at.y = Mathf.Max(.12f, at.y);
            f.transform.SetPositionAndRotation(at, Quaternion.LookRotation(direction));
            f.Draw(kind, extent);
            f.gameObject.SetActive(true);
        }

        void Awake()
        {
            mesh = new Mesh { name = "Irregular contact deposits" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface = gameObject.AddComponent<MeshRenderer>();
            if (ink == null)
            {
                ink = new Material(Resources.Load<Shader>("NightFracture"));
                FoundryFxSurface.BindArt(ink);
            }
            surface.sharedMaterial = ink;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
        }

        void Patch(Vector3 center, Vector3 halfWidth, Vector3 halfLength, float onset, int tile, Color32 color)
        {
            int k = vertices.Count;
            vertices.Add(center - halfWidth - halfLength * .76f);
            vertices.Add(center - halfWidth * .76f + halfLength);
            vertices.Add(center + halfWidth + halfLength * .89f);
            vertices.Add(center + halfWidth * .84f - halfLength);
            uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
            for (int j = 0; j < 4; j++)
            {
                colors.Add(color);
                film.Add(new Vector2(onset, tile));
            }
            faces.Add(k); faces.Add(k + 1); faces.Add(k + 2);
            faces.Add(k); faces.Add(k + 2); faces.Add(k + 3);
        }

        void Draw(Fracture kind, float size)
        {
            age = 0;
            duration = kind == Fracture.Bell ? .83f : .68f;
            vertices.Clear(); uv.Clear(); film.Clear(); faces.Clear(); colors.Clear();
            mesh.Clear();

            if (kind == Fracture.Bank || kind == Fracture.Shear)
            {
                int tile = kind == Fracture.Bank ? 9 : 10;
                for (int i = 0; i < 7; i++)
                {
                    float fraction = (i + .6f) / 8f;
                    float lateral = (i % 2 == 0 ? -1 : 1) * (.12f + .27f * fraction);
                    Patch(new Vector3(lateral, .016f + .009f * i, size * fraction),
                        Vector3.right * (.32f + .21f * fraction), Vector3.forward * size * .18f,
                        fraction * .28f, tile, i == 0 || kind == Fracture.Shear ? Hot : Cold);
                }
            }
            else
            {
                bool prism = kind == Fracture.Prism;
                Vector3 origin = transform.position + Vector3.up * .47f;
                int count = prism ? 8 : 15;
                for (int i = 0; i < count; i++)
                {
                    float angle = Tau * (i + .18f * (i % 4)) / count;
                    Vector3 heading = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    float distance = size * (.45f + .40f * (i % 5) / 4f);
                    float room = GroundPressure.Clip(origin, transform.TransformDirection(heading), distance + .62f);
                    distance = Mathf.Min(distance, room * .69f);
                    if (distance < .15f) continue;
                    float height = prism ? .31f + .17f * (i % 4) : .017f + .008f * (i % 3);
                    Vector3 width = Vector3.Cross(Vector3.up, heading) * (.34f + .11f * (i % 3));
                    Vector3 length = heading * Mathf.Min(.36f + size * .11f, room - distance);
                    if (prism) length += Vector3.up * .24f;
                    Patch(heading * distance + Vector3.up * height, width, length,
                        .035f + (distance / size) * .29f, prism || kind == Fracture.Echo ? 9 : 8,
                        kind == Fracture.Bell && i % 3 != 0 ? Hot : Cold);
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, film);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces, 0);
            DrawAge();
        }

        void DrawAge()
        {
            properties.SetFloat(AgeId, age / duration);
            surface.SetPropertyBlock(properties);
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= duration) gameObject.SetActive(false);
            else DrawAge();
        }

        void OnDestroy() => Destroy(mesh);
    }
}
