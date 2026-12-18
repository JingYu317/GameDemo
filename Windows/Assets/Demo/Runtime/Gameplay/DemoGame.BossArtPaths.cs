using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private sealed partial class BossFieldArt
        {
            private void Ice(Vector3 p, Vector3 axis, float r, float u, int count)
            {
                Vector3 normal = Vector3.Cross(Up, axis);
                float alpha = Ease(1f, .77f, u);
                for (int i = 0; i < count; i++)
                {
                    float k = Mathf.Repeat(i * .384f + offset, 1);
                    float h = r * (.94f + k) * (.25f + .75f * Ease(.037f * i, .31f + .037f * i, u));
                    Vector3 side = normal * ((i & 1) == 1 ? -1 : 1);
                    Vector3 foot = p + side * (.34f * r * k);
                    Vector3 tip = foot + (side * .24f + Up) * h + axis * (.21f * r);
                    Splinter(foot, tip, axis * (r * .39f), side * (r * .32f), heat * .45f, hot, alpha);
                    Quad(tip, foot, foot + axis * (.15f * r), tip, Fade(hot, .8f * alpha), Fade(heat, 0));
                }
            }

            private void Lightning(Vector3 a, Vector3 b, Vector3 side, float r, float u, float life)
            {
                const int n = 21;
                float t = u * life;
                float alpha = Ease(1, .93f, u);
                Vector3 across = Vector3.Cross((b - a).normalized, side);
                Vector3 prev = a;
                for (int i = 1; i <= n; i++)
                {
                    float x = i / (float)n;
                    float bend = Mathf.Sin(i * 4.61f + t * 21f) * Mathf.Sin(x * Mathf.PI);
                    var p = Vector3.Lerp(a, b, x) + side * (r * .53f * bend)
                        + across * (r * .64f * Mathf.Sin(t * 32 + i * 33) * Mathf.Sin(x * Mathf.PI));
                    Ribbon(prev, p, side * (.45f * r), Fade(flare * 1.8f, alpha), Fade(flare, 0));
                    Ribbon(prev, p, across * (.62f * r), Fade(heat * 1.7f, alpha), Fade(heat, 0));
                    Ribbon(prev, p, across * .15f, Fade(hot, alpha), Fade(heat, 0));
                    Ribbon(prev, p, side * .12f, Fade(hot, alpha), Fade(heat, 0));
                    if (i % 4 == 1)
                    {
                        var fork = p + across * r * (bend > 0 ? 1 : -1);
                        Quad(prev - side * .09f, prev + side * .09f, fork, fork, Fade(hot, alpha), Fade(heat, 0));
                    }
                    prev = p;
                }
            }

            private void FurnaceRail(Vector3 a, Vector3 b, Vector3 right, float r, float u, bool railgun)
            {
                Vector3 span = b - a;
                float alpha = Ease(1f, .74f, u);
                Vector3 along = span.normalized;
                Vector3 h = Up * (.68f * r);
                float travel = Mathf.Min(1f, u * 5.5f);
                Ribbon(a, b, right * r, Fade(heat * 2.3f, alpha), Fade(heat, 0));
                Ribbon(a + h, b + h, Up * r, Fade(heat * 2.5f, alpha), Fade(heat, 0));
                Ribbon(a + h, b + h, right * (.5f * r), Fade(hot, alpha), Fade(heat, 0));
                Ribbon(a + h, b + h, Up * (.28f * r), Fade(hot, alpha), Fade(heat, 0));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 prev = a + h;
                    for (int i = 1; i <= 52; i++)
                    {
                        float f = i / 52f;
                        float k = Mathf.Repeat(i * .618f + side * .14f + offset, 1f);
                        float phi = f * Turn * (railgun ? 7 : 3) - u * 12f;
                        var p = a + span * f;
                        var next = p + h + (right * Mathf.Cos(phi) + Up * Mathf.Sin(phi)) * (side * r * .67f);
                        var spread = Up * (.1f + .14f * k);
                        Quad(prev, next, next + spread, prev + spread, Fade(railgun ? hot : flare * 2.3f, alpha), Fade(heat, 0));
                        prev = next;
                        if (railgun || i == 52 || f > travel) continue;
                        // Ramp the rows up as the arc front reaches them. Narrow tips clear first.
                        float rise = Ease(f * .16f, .19f + f * .16f, u);
                        var root = p + right * (side * r * (.46f + .19f * k));
                        var tip = p + right * (side * r * .96f) + Up * (r * (.42f + 1.75f * k) * rise)
                            - along * (.59f * (1 - k));
                        Splinter(root, tip, along * .23f, right * (r * .13f), heat * 1.76f, flare * 1.34f, .73f * alpha);
                    }
                }
                if (travel < 1) Flare(a + span * travel + h, 1.8f * r, Fade(hot, .75f));
            }

            private void Vent(Vector3 a, Vector3 b, Vector3 side, float r, float pressure, float u)
            {
                // In the warning the two turbine intakes open at the ends of the actual vent.
                // At ignition their intersecting, coiling jets drive the softer steam.
                Vector3 span = b - a;
                if (span.sqrMagnitude < .04f) return;
                float alpha = Ease(.13f, .76f, pressure) * Ease(1, .84f, u);
                Vector3 h = Up * r * .66f;
                Vector3 axis = span.normalized;
                for (int s = 0; s < 2; ++s)
                {
                    Vector3 mouth = (s == 0 ? a : b) + h;
                    Vector3 dir = s == 0 ? axis : -axis;
                    float spin = offset + pressure * pressure * 5.4f + u * 8.6f;
                    Vector3 previous = default;
                    for (int i = 0; i <= 14; i++)
                    {
                        float angle = i * (Turn / 14f) + spin;
                        var rim = (side * Mathf.Sin(angle) + Up * Mathf.Cos(angle)) * r * .63f;
                        if (i > 0)
                        {
                            var lip = dir * .28f;
                            Quad(mouth + rim, mouth + previous, mouth + previous + lip, mouth + rim + lip,
                                Fade(Soot, alpha), Fade(flare * 1.3f, alpha));
                            Quad(mouth + rim + lip, mouth + previous + lip, mouth + previous * .74f + lip,
                                mouth + rim * .74f + lip, Fade(heat, alpha), Fade(hot, alpha));
                            Quad(mouth + rim * .71f, mouth + previous * .71f, mouth + previous * .21f + lip,
                                mouth + rim * .21f, Fade(heat * .42f, alpha), Fade(hot, alpha));
                        }
                        previous = rim;
                    }
                    if (u <= 0) continue;
                    for (int i = 0; i <= 38; i++)
                    {
                        float x = i / 38f;
                        float angle = x * 3.7f * Turn - u * 15f + s * Mathf.PI;
                        var loc = mouth + (s == 0 ? span : -span) * (.49f * x);
                        var jet = loc + (side * Mathf.Sin(angle) + Up * Mathf.Cos(angle)) * r * (.41f + .21f * x);
                        if (i > 0)
                            Quad(previous, jet, Vector3.Lerp(jet, loc, .58f), Vector3.Lerp(previous, loc, .58f),
                                Fade(hot, .62f * alpha * (1f - x)), Fade(heat, 0));
                        previous = jet;
                    }
                }
            }

            private void Channel(FactoryZone z, Vector3 a, Vector3 b, float progress, float u, bool live, BossSkillKind kind)
            {
                float r = z.Radius;
                Vector3 axis = (b - a).normalized;
                Vector3 side = Vector3.Cross(Up, axis);
                if (axis.sqrMagnitude < .2f) return;
                if (kind == BossSkillKind.SteamCycloneVortex)
                {
                    Vent(a, b, side, r, progress, u);
                    return;
                }
                if (kind == BossSkillKind.TeslaArcFence)
                {
                    var height = Up * (1.49f * Ease(0, .38f, progress));
                    Pylon(a);
                    Pylon(b);
                    if (live) Lightning(a + height, b + height, side, r, u, z.Life);

                    void Pylon(Vector3 at)
                    {
                        float opacity = Ease(0, .2f, progress) * Ease(1, .91f, u);
                        Collar(at, r * .53f, height.y, .52f, Soot, flare, opacity);
                        Collar(at + height * .78f, r * .72f, height.y * .23f, .79f, heat, hot, opacity, true);
                        Flare(at + height, r * 1.18f, Fade(heat * 1.9f, opacity * progress));
                    }
                    return;
                }
                if (!live)
                {
                    if (kind != BossSkillKind.VolumetricLaserGrid && kind != BossSkillKind.RailgunSnipeLance) return;
                    float glow = Ease(.06f, .88f, progress);
                    // Pairs of capacitors close down onto the beam before it fires.
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 p = Vector3.Lerp(a, b, (i + .5f) / 7f);
                        Vector3 inset = side * (r * (1f - glow * .81f));
                        for (int sign = -1; sign <= 1; sign += 2)
                        {
                            Vector3 foot = p + inset * sign;
                            var tip = foot + Up * (.38f + 1.38f * glow) + axis * .41f;
                            Splinter(foot, tip, side * .13f, axis * .34f, heat * 2.6f, flare * .66f, glow);
                        }
                    }
                    return;
                }
                if (kind == BossSkillKind.CryoFrostBreath)
                {
                    for (int i = 1; i < 13; i++)
                        Ice(Vector3.Lerp(a, b, i / 13f), axis, r, u, 3);
                }
                else FurnaceRail(a, b, side, r, u, kind == BossSkillKind.RailgunSnipeLance);
            }

            private void Travel(FactoryZone z, Vector3 p, float progress, float u, bool live)
            {
                float r = z.Radius;
                Vector3 aim = (z.B - z.A).normalized;
                if (aim.sqrMagnitude < .1f) aim = Facing;
                Vector3 right = Vector3.Cross(Up, aim);
                if (z.Shape == FactoryShape.Volley)
                {
                    float alpha = live ? Ease(1, .87f, u) : Ease(.4f, .96f, progress);
                    p += Up * .89f;
                    var head = p + aim * (.9f * r);
                    var tail = p - aim * (live ? 3.42f : .91f);
                    for (int i = 0; i < 9; i++)
                    {
                        float spin = i * Turn / 9;
                        var d = (right * Mathf.Sin(spin) + Up * Mathf.Cos(spin)) * r;
                        var side = Vector3.Cross(aim, d) * .31f;
                        var root = p + d * (.56f + .19f * Mathf.Sin(spin + u * 14));
                        Quad(root - side, root + side, tail, tail, Fade(heat * 1.84f, alpha), Fade(flare, 0));
                        Quad(root - side, root + side, head, head, Fade(flare * 2, alpha), Fade(hot, alpha));
                    }
                    Flare(head, r * 1.2f, Fade(hot, alpha * .65f));
                    return;
                }
                if (z.Shape == FactoryShape.Saw)
                {
                    if (!live) return;
                    float angle = u * z.Life * 13.35f;
                    for (int i = 0; i < 12; i++)
                    {
                        var d = Radial(angle + i * Turn / 12);
                        var next = Radial(angle + (i + 1) * Turn / 12);
                        Vector3 hub = p + Up * .72f;
                        Quad(hub + d * r, hub + next * (.74f * r), hub + next * (.56f * r), hub + d * (.64f * r),
                            hot, Fade(heat, .04f));
                        var root = p + d * (.72f * r);
                        var tip = p + next * r + Up * (.47f + .27f * Mathf.Sin(i * 7 + angle * .5f));
                        Quad(root, root + d * .24f, tip, tip, Fade(heat * 2.7f, .96f), Fade(flare, 0));
                    }
                    return;
                }
                float strength = live ? Ease(1, .87f, u) : Ease(.05f, .95f, progress);
                float behind = live ? 3.24f : 1.24f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 side = right * s;
                    Vector3 prev = p + aim * r;
                    for (int i = 1; i <= 19; i++)
                    {
                        float k = i / 19f;
                        var d = aim * Mathf.Cos(k * 1.98f) + side * Mathf.Sin(k * 1.98f);
                        var next = p + d * r;
                        var crown = Up * (r * (.35f + k * .82f) * strength);
                        Quad(prev, next, next + crown, prev + crown, Fade(heat * 1.35f, strength), Fade(flare, 0));
                        Quad(prev, next, next + crown * .37f, prev + crown * .37f, Fade(hot, strength), Fade(heat, 0));
                        prev = next;
                    }
                    for (int i = 0; i < 14; i++)
                    {
                        float f = Mathf.Repeat(u * 3f + i * .618f + offset, 1f);
                        float k = Mathf.Repeat(i * .251f, 1);
                        var foot = p + side * (r * (.56f + .36f * k)) + Up * (k * .84f);
                        var plume = foot - aim * (behind * f * r) + Up * (r * .77f * f);
                        var width = Up * (.07f + k * .34f);
                        Quad(foot - width, foot + width, plume, plume, Fade(i % 3 == 0 ? hot : heat * 1.5f, strength * (1f - f)), Fade(heat, 0));
                    }
                }
            }

            private void Resonance(Vector3 a, Vector3 axis, float radius, float u, bool live)
            {
                var normal = Vector3.Cross(Up, axis);
                float aperture = Mathf.Acos(Mathf.Clamp01((FactorySafeWidth + .12f) / radius));
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 last = default;
                    float prev = 0f;
                    for (int i = -32; i <= 32; i++)
                    {
                        float angle = aperture * i / 32f;
                        var d = normal * (s * Mathf.Cos(angle)) + axis * Mathf.Sin(angle);
                        float h = (.27f + Mathf.Abs(Mathf.Sin(i * .69f + u * 18f)) * 1.54f) * (live ? 1 : u);
                        Vector3 p = a + d * radius;
                        if (i > -32)
                        {
                            Quad(p, last, last + Up * prev, p + Up * h, Fade(heat * 1.66f, .84f), Fade(flare, 0));
                            Quad(p, last, last + Up * .28f, p + Up * .28f, hot, Fade(heat, .06f));
                        }
                        last = p;
                        prev = h;
                    }
                }
            }

            // Orbit within the two unsafe lobes. Both the particles and their tails stop
            // at the same relief width as the pull and damage code.
            private void Collapse(Vector3 a, Vector3 axis, float radius, float progress, float u, bool live)
            {
                var normal = Vector3.Cross(Up, axis);
                float strength = Ease(.02f, .35f, progress) * Ease(1, .64f, u);
                float t = progress + u * .19f;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    for (int i = 0; i < 36; i++)
                    {
                        float frac = Mathf.Repeat(i * .618f + offset, 1f);
                        float age = Mathf.Repeat(i * .387f + t * 1.94f, 1f);
                        float size = .1f + .37f * frac;
                        float alpha = strength * Ease(0, .16f, age) * Ease(1, .91f, age);
                        Vector3 prev = default;
                        for (int j = 0; j <= 6; j++)
                        {
                            float f = Mathf.Max(0, age - j * .049f);
                            float dist = Mathf.Lerp(radius - .69f, FactorySafeWidth + .85f, f);
                            float limit = Mathf.Acos(Mathf.Clamp01((FactorySafeWidth + .63f) / dist));
                            float phi = Mathf.Sin(frac * Turn + f * 2.19f) * limit;
                            Vector3 d = (normal * Mathf.Cos(phi) + axis * Mathf.Sin(phi)) * sign;
                            var p = a + d * dist + Up * (f * f * 2.9f + frac * .69f);
                            if (j == 0)
                            {
                                Halo(a + d * dist, Across * size * 1.26f, Facing * size, Fade(Soot, alpha * .7f));
                                var rot = Radial(t * 8.7f + i);
                                Splinter(p, p + rot * size, Up * size, axis * size, Soot, flare * 1.8f, alpha);
                            }
                            else
                            {
                                var span = Up * (size * (1 - j / 7f));
                                float fade = alpha * (1 - j / 7f);
                                Quad(prev, prev + span, p + span, p, Fade(heat * 2.8f, fade), Fade(flare, fade * .25f));
                            }
                            prev = p;
                        }
                    }
                }
            }
        }
    }
}
