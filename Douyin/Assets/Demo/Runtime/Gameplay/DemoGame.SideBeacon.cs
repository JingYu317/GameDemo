using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // A single translucent mesh for a bevelled plinth, illuminated segments and a moving cell.
        // The outer rim follows the job's actual pickup or trap radius. No physics components.
        private sealed class SideBeacon
        {
            private readonly Transform root;
            private readonly Material face;
            private readonly Mesh mesh;
            private readonly float radius;
            private readonly SideMode mode;
            private readonly List<Vector3> vertices = new List<Vector3>(1500);
            private readonly List<Color32> paint = new List<Color32>(1500);
            private readonly List<int> tris = new List<int>(2250);
            private static readonly Color32 Blue = new Color32(53, 212, 255, 255);
            private static readonly Color32 Dark = new Color32(8, 24, 39, 235);
            private static readonly Color32 White = new Color32(194, 250, 255, 255);
            private static readonly Color32 Brass = new Color32(251, 174, 67, 255);

            internal SideBeacon(Transform parent, SideMode shape, float reach)
            {
                mode = shape;
                radius = reach;
                root = ShiftWorld.Node(parent, "Bonus job", Vector3.zero);
                mesh = new Mesh { name = "Charge pad" };
                mesh.MarkDynamic();
                root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                face = new Material(Resources.Load<Shader>("VfxParticleAlpha") ??
                    Shader.Find("NightShift/VfxParticleAlpha") ?? Shader.Find("Sprites/Default")) { name = "Charge pad glass" };
                var r = root.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial = face;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            internal void Release()
            {
                if (root != null)
                {
                    root.gameObject.SetActive(false);
                    Object.Destroy(root.gameObject);
                }
                if (mesh != null) Object.Destroy(mesh);
                if (face != null) Object.Destroy(face);
            }

            private void Patch(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 low, Color32 high)
            {
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                paint.Add(low); paint.Add(low); paint.Add(high); paint.Add(high);
                tris.Add(i); tris.Add(i+1); tris.Add(i+2);
                tris.Add(i); tris.Add(i+2); tris.Add(i+3);
            }

            private static Vector3 Span(float angle) => new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            private static Color32 Alpha(Color32 c, float opacity)
            {
                c.a = (byte)Mathf.Clamp(opacity, 0, 255);
                return c;
            }

            internal void Draw(Vector3 at, float age, float progress)
            {
                root.position = new Vector3(at.x, .095f, at.z);
                vertices.Clear(); tris.Clear(); paint.Clear();
                float pulse = .5f + .5f * Mathf.Sin(5 * age);
                const int n = 48;
                const float unit = Mathf.PI * 2 / n;
                Vector3 up = Vector3.up;
                for (int i = 0; i < n; ++i)
                {
                    Vector3 a = Span(i * unit);
                    Vector3 b = Span((i + 1) * unit);
                    Vector3 r = a * radius, s = b * radius;
                    Patch(Vector3.zero, Vector3.zero, s, r, Alpha(Blue, 10), Alpha(Blue, 91));
                    Patch(r, s, s * .91f, r * .91f, Dark, Alpha(Dark, 126));
                    bool on = i < n * progress;
                    if (i % 4 != 3)
                    {
                        Patch(r * .985f, s * .985f, s * .942f, r * .942f, on ? White : Blue, on ? Blue : Alpha(Blue, 91));
                        Vector3 h = up * (.25f + (on ? .62f : .22f * pulse));
                        Patch(r, s, s+h, r+h, Alpha(Blue, on ? 158 : 77), Alpha(Blue, 0));
                    }
                    if (i % 12 == 0)
                    {
                        Vector3 v = Vector3.Cross(up, a) * .33f;
                        float inward = mode == SideMode.Lure ? 1f - Mathf.Repeat(age * 1.45f, 1) : pulse;
                        var center = r * (.62f + .21f * inward);
                        Patch(center+v, center-v, center-.36f*a, center-.36f*a, White, Blue);
                    }
                }
                if (mode == SideMode.Relay) Cell(age, pulse);
                if (mode == SideMode.Lure || mode == SideMode.Hold) Stamp(progress, pulse);
                if (mode == SideMode.Hunt)
                {
                    var top = up * (3.38f + .22f * pulse);
                    var side = new Vector3(.47f, 0, .32f);
                    for (int j = 0; j < 2; ++j)
                    {
                        var tip = top - up * (.55f * j);
                        Patch(tip+side, tip-side, tip-up*.63f, tip-up*.63f, Dark, Dark);
                        Patch(tip+side*.78f, tip-side*.78f, tip-up*.49f, tip-up*.49f, White, Blue);
                    }
                }
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetColors(paint);
                mesh.SetTriangles(tris, 0);
            }

            // Broad floor stencils face the fixed gameplay camera. The jaws close as a trap arms.
            private void Stamp(float progress, float pulse)
            {
                var right = new Vector3(.82f, 0, .57f);
                var back = new Vector3(-.57f, 0, .82f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var x = sign * right;
                    if (mode == SideMode.Hold)
                    {
                        var tip = -back * 1.29f;
                        var shoulder = back * .81f + x;
                        var flank = x * .87f - back * .47f;
                        Patch(back * 1.12f, shoulder, flank, tip, Dark, Alpha(Blue, 150));
                        Patch(back * 1.12f, shoulder, shoulder * .78f, back * .88f, White, Blue);
                        Patch(shoulder, flank, flank * .78f, shoulder * .78f, White, Blue);
                        Patch(flank, tip, tip * .78f, flank * .78f, Blue, White);
                        continue;
                    }
                    var jaw = x * (progress > 0 ? 1.18f - progress * .4f : 1.34f + pulse * .23f);
                    Patch(jaw+back, jaw-back, jaw-back+x*.3f, jaw+back+x*.3f, Blue, Dark);
                    for (int tooth = -1; tooth <= 1; ++tooth)
                    {
                        var center = jaw + back * (.67f * tooth);
                        var point = center - x * .57f;
                        Patch(center + back*.28f, center - back*.28f, point, point, White, Blue);
                    }
                }
            }

            private void Cell(float age, float pulse)
            {
                float y = .48f + pulse * .23f;
                var bottom = Vector3.up * y;
                var top = bottom + Vector3.up * 1.22f;
                for (int i = 0; i < 8; i++)
                {
                    float angle = age * 1.84f + i * Mathf.PI / 4;
                    var a = Span(angle) * .56f;
                    var b = Span(angle + Mathf.PI / 4) * .56f;
                    var tint = i % 2 == 0 ? White : Alpha(Blue, 214);
                    Patch(a, b, b+bottom, a+bottom, Alpha(Blue, 13), Alpha(Blue, 138));
                    Patch(a+bottom,b+bottom,b+top,a+top,Blue,tint);
                    for (int h = 0; h < 2; h++)
                    {
                        var center = h == 0 ? bottom : top;
                        var low = center - Vector3.up * .125f;
                        var high = center + Vector3.up * .125f;
                        Patch(low+a*1.2f,low+b*1.2f,high+b*1.2f,high+a*1.2f,Dark,Brass);
                        Patch(high+a*1.2f,high+b*1.2f,high+b*.88f,high+a*.88f,Brass,Dark);
                        if (h == 1) Patch(high+a*.88f,high+b*.88f,high,high,Dark,White);
                    }
                }
            }
        }
    }

    public sealed partial class DemoHud
    {
        private void PaintSideJob()
        {
            if (!state.Campaign || inputOwner == null || TargetCamera == null || !string.IsNullOrEmpty(state.BossName)) return;
            var job = inputOwner.ActiveSideJob;
            if (job == null) return;
            var blue = Hex(0x62DFFF);
            var tint = job.Remaining > 3f ? blue : GaugeAmber;
            float size = TouchLayout ? 21 : 18;
            float width = type.Measure(job.Caption, size) + 48;
            var panel = new Rect((view.x - width) * .5f, 72, width, 34);
            draw.Feather(panel, Alpha(GaugeDark,.93f));
            var symbol = job.Mode switch
            {
                DemoGame.SideMode.Hold => MillGlyph.Shield,
                DemoGame.SideMode.Lure => MillGlyph.Reel,
                DemoGame.SideMode.Relay => MillGlyph.Arc,
                _ => MillGlyph.Risk
            };
            DrawGlyph(symbol, new Vector2(panel.x+18, panel.center.y-1), 20, blue);
            type.Paint(job.Caption, new Rect(panel.x+33,panel.y-1,width-36,panel.height), size, GaugePaper);
            draw.Fill(new Rect(panel.x + 5, panel.yMax - 2, (panel.width-10) * job.TimeFraction, 2), tint);

            // Only indicate direction off screen. The world beacon itself is the in-bounds marker.
            var projected = TargetCamera.WorldToScreenPoint(job.Target);
            var pos = ToLocal(projected);
            var edge = new Vector2(Mathf.Clamp(pos.x, 118, view.x-118), Mathf.Clamp(pos.y, 150, view.y-230));
            if ((pos - edge).sqrMagnitude <= 1) return;
            var axis = (pos - edge).normalized;
            var across = new Vector2(-axis.y, axis.x);
            draw.Disc(edge, 13, Alpha(GaugeDark,.9f));
            draw.Stroke(edge + axis * 6, edge - axis * 4 + across * 6, 3, blue);
            draw.Stroke(edge + axis * 6, edge - axis * 4 - across * 6, 3, blue);
        }
    }
}
