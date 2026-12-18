using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // All shapes share the footprint mesh, including hot vertices above the bloom threshold.
        // Animation time comes from the zone, so pause, slow motion and interrupts stay in sync.
        private sealed partial class BossFieldArt
        {
            private const float Turn = Mathf.PI * 2;
            private static readonly Vector3 Up = Vector3.up;
            private static readonly Vector3 Across = new Vector3(13, 0, 9).normalized;
            private static readonly Vector3 Facing = new Vector3(9, 0, -13).normalized;
            private static readonly Vector3 ScreenUp = (Up - Facing).normalized;
            private static readonly Color Soot = new Color(.018f, .015f, .025f);
            private Color hot, heat, flare;
            private float offset;

            private static Vector3 Radial(float t) => new Vector3(Mathf.Sin(t), 0, Mathf.Cos(t));
            private static float Ease(float a, float b, float t)
            {
                float x = Mathf.InverseLerp(a, b, t);
                return x * x * (3 - 2 * x);
            }

            private void Palette(FactoryZone z, BossKit30 kit)
            {
                offset = Mathf.Repeat(.77f * z.A.x + .45f * z.A.z + z.Fire * 2.7f, Turn);
                heat = kit.Primary.linear;
                flare = kit.Secondary.linear;
                hot = Fade(kit.Core.linear * 3.1f, 1f);
            }

            // The brightest part is a tapered solid with a broad falloff, still visible without bloom.
            private void Halo(Vector3 at, Vector3 x, Vector3 y, Color c)
            {
                Vector3 last = at + x;
                for (int i = 1; i <= 12; i++)
                {
                    Vector3 next = at + x * Mathf.Cos(i * Turn / 12) + y * Mathf.Sin(i * Turn / 12);
                    Quad(at, at, next, last, c, Fade(c, 0));
                    last = next;
                }
            }

            private void Flare(Vector3 at, float r, Color c)
            {
                Halo(at, Across * r, ScreenUp * r, c);
                Halo(at, Across * (1.5f * r), ScreenUp * (.17f * r), Fade(hot, c.a * .85f));
            }

            // A bevelled die ring, drawn back to front with separate rim and face values.
            private void Collar(Vector3 basePoint, float radius, float height, float topFraction,
                Color body, Color rim, float alpha, bool capped = false)
            {
                Vector3 top = basePoint + Up * height;
                const int n = 16;
                Vector3 last = Vector3.forward;
                for (int i = 1; i <= n; i++)
                {
                    Vector3 d = Radial(i * Turn / n);
                    Vector3 a = top + last * (radius * topFraction), b = top + d * (radius * topFraction);
                    if (Vector3.Dot(d + last, Facing) > 0)
                    {
                        float light = .34f + .65f * Mathf.Abs(Vector3.Dot(d, Across));
                        if (i == 5 || i == 10) light *= 1.45f;
                        Quad(basePoint + last * radius, basePoint + d * radius, b, a,
                            Fade(body * light, alpha), Fade(rim * light, alpha));
                    }
                    if (capped) Quad(a, b, top, top, Fade(rim, alpha), Fade(body, alpha));
                    last = d;
                }
            }

            // A tapered wedge with a hot underside and a darker upper face.
            private void Splinter(Vector3 foot, Vector3 tip, Vector3 span, Vector3 depth,
                Color shade, Color light, float opacity)
            {
                Vector3 a = foot + span, b = foot - span, c = foot + depth, d = foot - depth;
                Vector3 spine = tip + depth * .22f;
                Quad(c, a, tip, spine, Fade(shade, opacity), Fade(light * .77f, opacity));
                Quad(c, b, tip, spine, Fade(shade * .65f, opacity), Fade(light * .36f, opacity));
                Quad(d, a, tip, tip, Fade(shade * .4f, opacity), Fade(light * .53f, opacity));
                Quad(d, b, tip, tip, Fade(shade, opacity), Fade(light, opacity));
            }

            // Scars and ejecta cool after damage ends. The director can hide them at any time.
            internal void Afterglow(FactoryZone z, float age, BossKit30 kit, BossSkillKind kind)
            {
                if (age < 0f || age > .39f || z.Shape != FactoryShape.Blast || z.Life > .65f) return;
                Palette(z, kit);
                Fracture(z.A + Floor, z.Radius, kind, age + z.Life, Ease(.39f, 0f, age));
            }

            private void Fracture(Vector3 a, float r, BossSkillKind kind, float age, float alpha)
            {
                bool ice = kind == BossSkillKind.CryoFrostBreath;
                bool quake = kind == BossSkillKind.EarthquakeFissure;
                float launch = 1f - Mathf.Exp(-age * 24f);
                float travel = Mathf.Clamp01(age * 1.98f);
                float lift = (1f - travel) * travel * 4f;
                float burn = Ease(.34f, .02f, age);
                Color crust = ice ? heat : Color.Lerp(Soot, heat, .06f);
                Halo(a, Across * r, Facing * r, Fade(Soot, alpha));
                Halo(a, Across * r, Facing * r, Fade(heat * 2.4f, alpha * burn));
                for (int i = 0; i < 11; i++)
                {
                    float k = Mathf.Repeat(i * .618f + offset, 1f);
                    Vector3 normal = Radial(offset + (i + .34f * k) * (Turn / 11f));
                    Vector3 tangent = Vector3.Cross(Up, normal);
                    Vector3 tip = a + normal * (r * (.68f + k * .27f));
                    Vector3 jaw = a + normal * (r * (.24f + .21f * k));
                    Vector3 along = tangent * (r * (.026f + .035f * k));
                    Quad(jaw - along, jaw + along, tip, tip, Fade(hot, alpha * burn), Fade(heat, alpha));
                    var foot = a + normal * (r * (.29f + .35f * k) * launch);
                    var high = foot + normal * (r * .24f) + Up * (r * launch * (.48f + .61f * k) *
                        (quake ? 1.25f : .56f) * (1f - travel));
                    Splinter(foot, high, tangent * (r * .135f), normal * (.17f * r),
                        Color.Lerp(crust, hot, .8f * burn), crust * 2.5f, alpha);
                    // Separate, tumbling, dark-capped ejecta with their own contact shadows.
                    var chip = a + normal * (r * (.5f + k * .41f) * launch);
                    float size = r * (.045f + .052f * k);
                    Halo(chip, tangent * size * 1.8f, normal * size, Fade(Soot, .58f * alpha));
                    chip += Up * (r * (.28f + .83f * k) * lift + .07f);
                    var spin = (tangent * Mathf.Cos(age * 13 + i) + Up * Mathf.Sin(age * 13 + i)) * size;
                    Splinter(chip, chip + spin * 2.6f, normal * size, Up * size, heat * burn, crust * 3, alpha);
                }
            }

            private void Press(Vector3 a, float r, float lead, bool live, float u)
            {
                float alpha = Ease(.91f, .54f, lead) * (live ? Ease(1f, .53f, u) : 1f);
                if (alpha <= .001f) return;
                float fall = Ease(0, .31f, lead);
                float width = .47f * r;
                float y = live ? .12f * u * u : .14f + 2.95f * fall + .34f * Ease(.53f, .31f, lead);
                if (!live) y *= Ease(0f, .10f, lead);
                Halo(a, Facing * width * 1.55f, Across * width * 1.55f, Fade(Soot, alpha * .97f));
                Vector3 basePoint = a + Up * y;
                Color steel = new Color(.21f, .26f, .31f);
                Color bronze = new Color(.76f, .28f, .042f);
                float h = Mathf.Min(1.4f, width);
                Collar(basePoint, width, .23f * h, 1, Soot, steel, alpha);
                Collar(basePoint + Up * (.23f * h), width, .14f * h, 1, heat * 1.8f, hot, alpha);
                Collar(basePoint + Up * (.37f * h), width, .53f * h, .94f, bronze * .61f, bronze * 1.38f, alpha, true);
                for (int i = 0; i < 12; i++)
                {
                    var v = Radial(i * Turn / 12);
                    if (Vector3.Dot(v, Facing) < 0f) continue;
                    var side = Vector3.Cross(Up, v) * .13f * width;
                    var low = basePoint + v * width + Up * (.4f * h);
                    var top = basePoint + v * (.94f * width) + side * 1.4f + Up * (.87f * h);
                    Quad(low - side, low + side, top + side, top - side, Fade(Soot, alpha), Fade(Soot, alpha));
                }
                Collar(basePoint + Up * (.9f * h), width * .87f, .18f * h, .89f, Soot, steel, alpha, true);
                Collar(basePoint + Up * (1.08f * h), width * .59f, .29f * h, .89f, Soot, steel * .17f, alpha, true);
                Collar(basePoint + Up * (1.37f * h), width * .4f, .06f * h, 1f, heat, flare * 1.8f, alpha, true);
                Flare(basePoint + Up * (1.44f * h), .74f * width, Fade(heat * 2f, alpha * .69f));
            }

            private void Slag(Vector3 a, float r, float lead)
            {
                float alpha = Ease(.84f, .61f, lead);
                if (alpha <= 0f) return;
                float t = Mathf.Clamp01(lead / .74f);
                var spine = (Up + Across * .29f).normalized;
                Vector3 p = a + spine * (8.7f * t * (1.32f - .32f * t));
                float w = .37f * r;
                Halo(a, Facing * w * 1.74f, Across * w * 1.74f, Fade(hot, alpha * (1f - t)));
                var axis = Vector3.Cross(spine, Facing);
                for (int i = 0; i < 14; i++)
                {
                    float k = Mathf.Repeat(i * .611f, 1f);
                    float spin = (i * Turn / 14f + offset) + lead * 4.2f;
                    var tangent = axis * Mathf.Sin(spin) + Facing * Mathf.Cos(spin);
                    var side = Vector3.Cross(spine, tangent) * (w * .29f);
                    var foot = p + tangent * w;
                    var tip = p + spine * ((1.8f + k * 4) * w) + tangent * (w * k);
                    Quad(foot - side, foot + side, tip, tip, Fade(i % 3 == 0 ? flare : heat * 2f, alpha),
                        Fade(heat, 0));
                    Splinter(foot, p - spine * w, side, spine * w * (.34f + k * .58f),
                        i % 3 == 0 ? heat * 2f : Soot, i % 3 == 0 ? hot : flare * .32f, alpha);
                }
                Flare(p - spine * w * .51f, w * 1.64f, Fade(heat * 2.2f, .77f * alpha));
            }

            private void Geyser(Vector3 a, float r, float u, bool acid)
            {
                float fade = Ease(1f, .83f, u);
                float rise = .18f + .8f * Ease(0f, .22f, u);
                for (int i = 0; i < 24; i++)
                {
                    float k = Mathf.Repeat(i * .67f + offset + u * 2f, 1f);
                    float angle = i * 2.4f + offset + u * 4.5f;
                    Vector3 foot = a + Radial(angle) * r * (.41f + .38f * Mathf.Sin(i * 31f));
                    if (acid)
                    {
                        var p = foot + Up * (k * (1f - k) * r * rise * 2.45f);
                        float span = r * (.043f + .093f * (1f - k));
                        Halo(p, Across * span * 1.56f, ScreenUp * span * 1.56f, Fade(flare, .9f * fade));
                        Halo(p, Across * span, ScreenUp * span, Fade(hot, .9f * fade));
                    }
                    else
                    {
                        Vector3 last = foot;
                        for (int j = 1; j <= 5; j++)
                        {
                            float l = j / 5f;
                            var p = a + Radial(angle + l * 1.9f) * (r * (.57f + .34f * l)) + Up * (rise * r * l * (1 + .31f * k));
                            Quad(last, last + Up * (.17f * r), p + Up * (.17f * r * (1f - l)), p,
                                Fade(heat, fade * .57f * (1f - l)), Fade(hot, fade * .46f * (1f - l)));
                            last = p;
                        }
                    }
                }
            }

            private void Stamp(FactoryZone z, Vector3 a, float progress, float u, bool live, BossSkillKind kind)
            {
                float radius = z.Radius, lead = (1f - progress) * z.Warmup;
                if (!live)
                {
                    if (kind == BossSkillKind.MoltenVolcanoRain) Slag(a, radius, lead);
                    else if (kind == BossSkillKind.HydraulicShockSlam) Press(a, radius, lead, false, 0f);
                    else
                    {
                        float glow = Ease(.72f, .06f, lead);
                        if (glow <= 0) return;
                        for (int i = 0; i < 7; i++)
                        {
                            float t = Mathf.Repeat(progress * 1.6f + .61f * i, 1f);
                            var foot = a + Radial(offset + i * 2.4f) * (radius * (.37f + .41f * t));
                            var h = radius * (.16f + t * .42f) * glow;
                            var v = Across * (.064f * radius);
                            Quad(foot - v, foot + v, foot + Up * h, foot + Up * h,
                                Fade(heat * 1.9f, glow), Fade(heat, 0f));
                        }
                    }
                    return;
                }
                float age = z.Life * u;
                if (kind == BossSkillKind.AcidGeyserDeluge || kind == BossSkillKind.SteamCycloneVortex)
                    Geyser(a, radius, u, kind == BossSkillKind.AcidGeyserDeluge);
                else if (kind == BossSkillKind.CryoFrostBreath)
                    Ice(a, Across, radius, u, 8);
                else if (kind == BossSkillKind.TeslaArcFence)
                    Lightning(a, a + Up * 8f, Across, radius * .65f, u, z.Life);
                else
                {
                    Fracture(a, radius, kind, age, 1f);
                    if (kind == BossSkillKind.HydraulicShockSlam) Press(a, radius, 0, true, u);
                }
                if (age < .13f) Flare(a + Up * .64f, radius, Fade(hot, .85f * Ease(.13f, 0, age)));
            }
        }
    }
}
