using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // One dynamic, vertex-coloured mesh per encounter. No trigger colliders, invisible
        // damage volumes, per-frame material instances or independent animation clocks.
        private sealed partial class BossFieldArt
        {
            private readonly List<Vector3> vertices = new List<Vector3>(12288);
            private readonly List<Color> colors = new List<Color>(12288);
            private readonly List<int> triangles = new List<int>(18432);
            private readonly List<Transform> blades = new List<Transform>(5);
            private readonly Mesh mesh;
            private readonly GameObject root;
            private readonly Material material;
            private static readonly Vector3 Floor = Vector3.up * .105f;
            private static readonly Color Warning = new Color(1f, .225f, .065f);
            private static readonly Color Escape = new Color(.16f, 1f, .78f);
            private static readonly Color Steep = new Color(.16f, .025f, .015f);
            private Color edge, fill, accent;
            private static Color Fade(Color c, float a) { c.a = a; return c; }

            internal BossFieldArt(Transform parent,bool forge=false,bool plant=false)
            {
                root = new GameObject("Boss / Footprints");
                root.transform.SetParent(parent, true);
                mesh = new Mesh { name = "Boss zones" };
                mesh.MarkDynamic();
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                Shader shader = Shader.Find("NightShift/VfxParticleAlpha")
                    ?? Resources.Load<Shader>("VfxParticleAlpha") ?? Shader.Find("Sprites/Default");
                if(forge)shader=Resources.Load<Shader>("NightShift/Shear02/ForgeField");
                if(plant)shader=Resources.Load<Shader>("NightShift/Kilns/Foundry");
                material = new Material(shader);
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            internal Transform Blade(int id)
            {
                while (id >= blades.Count)
                {
                    Transform blade = DemoVisualFactory.CreateSawDisc().transform;
                    blade.SetParent(root.transform, false);
                    blade.localScale = Vector3.one * 2.4f;
                    blade.gameObject.SetActive(false);
                    blades.Add(blade);
                }
                blades[id].gameObject.SetActive(true);
                return blades[id];
            }

            internal void Hide()
            {
                if (root == null) return;
                foreach (var blade in blades) if (blade != null) blade.gameObject.SetActive(false);
                root.SetActive(false);
            }

            internal void Release()
            {
                if (root != null) Object.Destroy(root);
                if (mesh != null) Object.Destroy(mesh);
                if (material != null) Object.Destroy(material);
            }

            internal void Begin()
            {
                if (!root.activeSelf) root.SetActive(true);
                vertices.Clear();
                colors.Clear();
                triangles.Clear();
            }

            internal void End()
            {
                mesh.Clear(false);
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0, true);
            }

            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color first, Color second)
            {
                int v = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                colors.Add(first); colors.Add(first); colors.Add(second); colors.Add(second);
                triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2);
                triangles.Add(v); triangles.Add(v + 2); triangles.Add(v + 3);
            }

            private void Ribbon(Vector3 a, Vector3 b, Vector3 across, Color center, Color fringe)
            {
                Quad(a, b, b + across, a + across, center, fringe);
                Quad(a, b, b - across, a - across, center, fringe);
            }

            private void Disc(Vector3 p, float r, float progress, bool live)
            {
                int n = r < 2f ? 24 : 40;
                float width = Mathf.Min(.16f, r * .12f);
                Vector3 prev = Vector3.forward;
                Color ivory = Fade(Color.white, .78f);
                for (int i = 1; i <= n; i++)
                {
                    float angle = Mathf.PI * 2f * i / n;
                    var next = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    Vector3 a = p + prev * r;
                    Vector3 b = p + next * r;
                    Quad(p, p, b, a, Fade(fill, live ? .42f : .13f), fill);
                    Quad(a + prev * .08f, b + next * .08f, b - next * width, a - prev * width,
                        Fade(Steep, .9f), edge);
                    if (i <= n * progress)
                        Quad(a, b, b - next * width * .55f, a - prev * width * .55f, ivory, edge);
                    if (live)
                        Quad(a, b, b + Vector3.up * .63f, a + Vector3.up * .63f, edge, Fade(accent, 0));
                    else if (i % 2 == 0)
                    {
                        float rr = r * progress;
                        Quad(p + prev * rr, p + next * rr, p + next * (rr + width),
                            p + prev * (rr + width), edge, Fade(edge, 0));
                    }
                    prev = next;
                }
            }

            // Cut both lobes out geometrically. The same half-width is used by FactorySafe.
            private void Lobes(Vector3 p, Vector3 axis, float outer, float inner)
            {
                var n = Vector3.Cross(Vector3.up, axis);
                float gap = FactorySafeWidth;
                for (int s = -1; s <= 1; s += 2)
                {
                    var side = n * s;
                    Vector3 po = default, pi = default, pn = default;
                    float max = Mathf.Acos(gap / outer);
                    float min = inner > gap ? Mathf.Acos(gap / inner) : 0f;
                    for (int i = -24; i <= 24; i++)
                    {
                        float t = i / 24f;
                        var norm = side * Mathf.Cos(t * max) + axis * Mathf.Sin(t * max);
                        Vector3 a = p + norm * outer;
                        Vector3 b = inner > gap
                            ? p + (side * Mathf.Cos(t * min) + axis * Mathf.Sin(t * min)) * inner : p + side * gap;
                        if (i > -24)
                        {
                            Quad(pi, b, a, po, inner > gap ? edge : fill, fill);
                            Quad(po, a, a - norm * .21f, po - pn * .21f, edge, Fade(edge, .04f));
                        }
                        if (i == -24 || i == 24)
                            Quad(a, b, b + side * .18f, a + side * .18f, Escape, Fade(Escape, .3f));
                        po = a; pi = b; pn = norm;
                    }
                }
            }

            private void Lane(Vector3 a, Vector3 b, float width, float progress, bool live)
            {
                float len = (b - a).magnitude;
                if (len < .02f) return;
                Vector3 along = (b - a) / len;
                Vector3 right = Vector3.Cross(Vector3.up, along);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 rim = right * (i * width);
                    Quad(a, b, b + rim, a + rim, Fade(fill, .1f), fill);
                    Quad(a + rim, b + rim, b + rim * .88f, a + rim * .88f, edge, Fade(edge, .16f));
                    if (!live)
                    {
                        Vector3 m = Vector3.Lerp(a, b, progress);
                        Quad(a + rim, m + rim, m + rim * .94f, a + rim * .94f, Color.white, edge);
                        for (float k = 1f; k < len - .65f; k += 2.9f)
                        {
                            var d = a + along * k;
                            Quad(d + along * .49f, d + rim * .41f, d + rim * .41f - along * .14f,
                                d + along * .35f, Fade(edge, .8f), Fade(edge, .2f));
                        }
                    }
                }
            }

            internal void Paint(FactoryZone z, Vector3 point, float progress, float u, bool live,
                BossKit30 kit, BossSkillKind kind)
            {
                // Keep amber on the ground until ignition, even when a machine is already winding up.
                Palette(z, kit);
                accent = heat;
                edge = live ? Color.Lerp(kit.Primary, kit.Core, .6f) : Color.Lerp(Warning, new Color(1f, .8f, .2f), progress);
                fill = Fade(live ? accent : Warning, live ? .52f : .24f + progress * .23f);
                Vector3 a = z.A + Floor, b = z.B + Floor;
                switch (z.Shape)
                {
                    case FactoryShape.Gravity:
                        Lobes(a, z.B, z.Radius, 0f);
                        Collapse(a, z.B, z.Radius, progress, u, live);
                        if (!live)
                        {
                            var side = Vector3.Cross(Vector3.up, z.B);
                            Ribbon(a - z.B * 14f, a + z.B * 14f, side * FactorySafeWidth, Fade(Escape, .14f), Fade(Escape, .31f));
                            float r = Mathf.Lerp(13.95f, 2.4f, progress);
                            Lobes(a, z.B, r, r - .42f);
                        }
                        break;
                    case FactoryShape.Echo:
                        float radius = RingAt(z, u);
                        Lobes(a, z.B, radius + .65f, radius - .65f);
                        Resonance(a, z.B, radius, live ? u : progress, live);
                        break;
                    case FactoryShape.Blast:
                        Disc(a, z.Radius, progress, live);
                        Stamp(z, a, progress, u, live, kind);
                        break;
                    case FactoryShape.Lane:
                        Lane(a, b, z.Radius, progress, live);
                        Channel(z, a, b, progress, u, live, kind);
                        if (live && kind == BossSkillKind.SteamCycloneVortex)
                        {
                            // Soft overlapping vapour puffs share the same mesh as the warning.
                            // Offset the two ranks to avoid exposing a regular lattice.
                            var axis = (b - a).normalized;
                            var across = Vector3.Cross(Vector3.up, axis);
                            for (int i = 0; i < 47; ++i)
                            {
                                float f = Mathf.Repeat(u * 1.58f + i * .618f, 1f);
                                var pos = Vector3.Lerp(a, b, (i + .5f) / 47f)
                                    + Vector3.up * (.36f + f * 1.45f)
                                    + across * (Mathf.Sin(i * 1.65f + u * 2.2f) * z.Radius * .36f);
                                float puffRadius = Mathf.Min(z.Radius * .77f, .68f + f * .79f);
                                Color vapor = Fade(kit.Core, .62f * (1f - f));
                                Vector3 last = pos + axis * puffRadius;
                                for (int j = 1; j <= 10; j++)
                                {
                                    float phase = j * Mathf.PI * .2f;
                                    var here = pos + axis * (Mathf.Cos(phase) * puffRadius)
                                        + Vector3.up * (Mathf.Sin(phase) * puffRadius * 1.18f);
                                    Quad(pos, pos, here, last, vapor, Fade(accent, 0));
                                    last = here;
                                }
                            }
                        }
                        break;
                    default:
                        if (!live || z.Shape == FactoryShape.Saw)
                            Lane(a, b, z.Radius, progress, false);
                        if (live || z.Shape == FactoryShape.Rush)
                            Disc(point + Floor, z.Radius, progress, live);
                        if (!live && (z.B - z.A).sqrMagnitude > z.Radius * z.Radius)
                            Disc(b, z.Radius, progress, false);
                        Travel(z, point + Floor, progress, u, live);
                        break;
                }
            }
        }
    }
}
