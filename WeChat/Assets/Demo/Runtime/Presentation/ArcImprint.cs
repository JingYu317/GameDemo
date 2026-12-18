using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    // Contact leaves small pools of incandescent grit that contract and cool on the struck surface.
    internal sealed class ArcImprint : MonoBehaviour
    {
        const int Capacity = 24;
        static readonly Color Copper = new Color(1.75f, .53f, .14f);
        static readonly Color Ice = new Color(.19f, 1.24f, 1.31f);
        static readonly Color Ash = new Color(.175f, .133f, .107f);

        struct Deposit
        {
            internal Vector3 Center, Across, Along;
            internal float Arrival;
            internal Color Heat;
        }

        readonly Deposit[] deposits = new Deposit[Capacity];
        readonly Vector3[] vertices = new Vector3[Capacity * 4];
        readonly Color[] colors = new Color[Capacity * 4];
        Mesh mesh;
        int count;
        float age, life;

        internal static ArcImprint Create(Transform parent, Material shared)
        {
            var go = new GameObject("Hot grit and cooling deposits");
            go.transform.SetParent(parent, false);
            var imprint = go.AddComponent<ArcImprint>();
            var mesh = imprint.mesh = new Mesh { name = "Contact deposit patches" };
            mesh.MarkDynamic();
            var uv = new Vector2[Capacity * 4];
            var triangles = new int[Capacity * 6];
            for (int i = 0; i < Capacity; i++)
            {
                int v = i * 4, t = i * 6;
                uv[v] = Vector2.zero; uv[v + 1] = Vector2.right;
                uv[v + 2] = Vector2.up; uv[v + 3] = Vector2.one;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh.vertices = imprint.vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 22f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shared;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            imprint.Hide();
            return imprint;
        }

        void Begin(Vector3 at, float duration)
        {
            transform.position = at;
            age = 0;
            life = duration;
            count = 0;
            System.Array.Clear(vertices, 0, vertices.Length);
            gameObject.SetActive(true);
        }

        void Add(Vector3 center, Vector3 across, Vector3 along, float arrival, Color heat)
        {
            deposits[count++] = new Deposit { Center = center, Across = across, Along = along, Arrival = arrival, Heat = heat };
        }

        internal void Bank(Vector3 at, Vector3 normal, Vector3 incoming, Vector3 turn, float approach, float exit)
        {
            Begin(at, .57f);
            Vector3 side = Vector3.Cross(Vector3.up, normal);
            if (Vector3.Dot(side, incoming) < 0) side = -side;
            Vector3 face = normal * .060f;
            Add(face + side * .08f, side * .54f, Vector3.up * .33f, 0, Copper);
            Add(face + side * .42f + Vector3.up * .17f, side * .32f, Vector3.up * .27f, .035f, Copper);

            Vector3 bounce = Vector3.Reflect(incoming, normal).normalized;
            Vector3 deck = turn - at + Vector3.up * .135f;
            AddWake(deck, -incoming, approach, .015f, new Color(Ice.r, Ice.g, Ice.b, .63f));
            AddWake(deck, bounce, exit, .037f, Ice);
            Render();
        }

        void AddWake(Vector3 deck, Vector3 direction, float range, float arrival, Color heat)
        {
            Vector3 across = Vector3.Cross(Vector3.up, direction);
            for (int i = 0; i < 4; i++)
            {
                float fraction = .16f + i * .22f;
                float span = Mathf.Min(range * .16f, .44f);
                float spread = i % 2 == 0 ? -.09f : .09f;
                Add(deck + direction * (range * fraction) + across * spread + Vector3.up * (i * .005f),
                    across * (.23f + i * .018f), direction * span, arrival + i * .024f, heat);
            }
        }

        internal void Blast(Vector3 center, float radius, bool vessel)
        {
            Begin(center + Vector3.up * .118f, vessel ? 1.13f : .98f);
            float spin = center.x * .74f + center.z * .53f;
            Vector3 eye = center + Vector3.up * .76f;
            for (int i = 0; i < 18; i++)
            {
                float angle = spin + i * 2.39996f;
                var ray = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float clear = GroundPressure.Clip(eye, ray, radius);
                if (clear < .48f) continue;
                float distance = clear * (.27f + (i % 7) * .074f);
                float spread = Mathf.Min(clear * .15f, .41f + (i % 3) * .07f);
                Vector3 tangent = Vector3.Cross(Vector3.up, ray);
                Vector3 point = ray * distance;
                float sideways = Mathf.Min(
                    GroundPressure.Clip(eye + point, tangent, spread),
                    GroundPressure.Clip(eye + point, -tangent, spread));
                if (sideways < .11f) continue;
                Color heat = Color.Lerp(Copper, new Color(.87f, .26f, .08f), (i % 4) * .19f);
                heat.a = .76f + (i % 3) * .08f;
                Add(point + Vector3.up * ((i % 3) * .006f), tangent * sideways,
                    ray * spread, .025f + distance / radius * .12f, heat);
            }
            Render();
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= life) Hide();
            else Render();
        }

        void Render()
        {
            for (int i = 0; i < count; i++)
            {
                Deposit deposit = deposits[i];
                float local = age - deposit.Arrival;
                float rise = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.009f, .12f, local));
                float cool = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.06f, life * .62f, local));
                float fade = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(life * .51f, life, age));
                Vector3 across = deposit.Across * (.57f + .43f * rise);
                Vector3 along = deposit.Along * (.48f + .52f * rise);
                Vector3 p = deposit.Center;
                int v = i * 4;
                vertices[v] = p - across - along * .84f;
                vertices[v + 1] = p + across - along * .94f;
                vertices[v + 2] = p - across * .91f + along;
                vertices[v + 3] = p + across * .78f + along;
                Color tint = Color.Lerp(deposit.Heat, Ash, cool);
                tint.a = fade * rise * (1f - .28f * cool) * deposit.Heat.a;
                colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = tint;
            }
            mesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetColors(colors);
        }

        internal void Hide() => gameObject.SetActive(false);
        void OnDestroy() => Destroy(mesh);
    }
}
