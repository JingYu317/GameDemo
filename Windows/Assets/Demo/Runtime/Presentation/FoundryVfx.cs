using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    // Short, world-space bursts share a dynamic mesh. The glow is painted into each ribbon so it
    // also reads when the mini-game renderer disables HDR.
    internal sealed class FoundryVfx : MonoBehaviour
    {
        private enum Shape { Wedge, Pressure, Tether, Hammer, Furnace, Coil, Breach }
        private sealed class Burst
        {
            internal Shape Kind;
            internal Vector3 Origin, Axis;
            internal Transform Socket;
            internal Vector3 LastSocket;
            internal float Size, Width, Age, Duration;
            internal int Seed;
            internal bool Charged;
            internal readonly float[] Stops = new float[Sectors + 1];
            internal bool Clipped;
        }

        private const int Sectors = 36;
        private const int MaxBursts = 18;
        private static readonly Color Heat = new Color(2.15f, .47f, .08f);
        private static readonly Color WhiteHeat = new Color(2.62f, 1.64f, .75f);
        private static readonly Color Cold = new Color(.12f, 1.18f, 1.73f);
        private static readonly Color Violet = new Color(1.28f, .35f, 2.13f);
        private static readonly Color Ash = new Color(.46f, .35f, .28f);
        private readonly List<Burst> bursts = new List<Burst>(MaxBursts);
        private readonly Stack<Burst> spare = new Stack<Burst>(MaxBursts);
        private readonly List<Vector3> vertices = new List<Vector3>(4096);
        private readonly List<Vector2> uv = new List<Vector2>(4096);
        private readonly List<Vector2> surface = new List<Vector2>(4096);
        private readonly List<Color> colors = new List<Color>(4096);
        private readonly List<int> triangles = new List<int>(6144);
        private Mesh mesh;
        private Material material;
        private Light impact;
        private DemoGame game;
        private int serial;

        internal static FoundryVfx Create(DemoGame owner)
        {
            var fx = ShiftWorld.Node(owner.RunWorld, "Foundry skill effects", Vector3.zero).gameObject.AddComponent<FoundryVfx>();
            fx.game = owner;
            fx.mesh = new Mesh { name = "Skill energy strips" };
            fx.mesh.MarkDynamic();
            fx.gameObject.AddComponent<MeshFilter>().sharedMesh = fx.mesh;
            var renderer = fx.gameObject.AddComponent<MeshRenderer>();
            var shader = Resources.Load<Shader>("FoundryEnergy");
            if (shader != null)
            {
                renderer.sharedMaterial = fx.material = new Material(shader);
                FoundryFxSurface.BindArt(fx.material);
            }
            else renderer.enabled = false;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            fx.impact = ShiftWorld.Node(fx.transform, "Contact light", Vector3.zero).gameObject.AddComponent<Light>();
            fx.impact.type = LightType.Point;
            fx.impact.enabled = false;
            return fx;
        }

        internal void Wedge(Vector3 start, Vector3 axis, float length)
            => Add(Shape.Wedge, start, axis, length, 1.02f);
        internal void Pressure(Vector3 start, float radius)
            => Radial(Shape.Pressure, start, radius, .83f, false);
        internal void Hammer(Vector3 start, float radius, bool hot)
            => Radial(Shape.Hammer, start, radius, 1.58f, hot);
        internal void Coil(Vector3 point, float radius, bool hammer)
            => Radial(Shape.Coil, point, radius, .98f, hammer);
        internal void Furnace(Vector3 point, Vector3 axis, float length, float halfWidth)
            => Add(Shape.Furnace, point, axis, length, 1.36f).Width = halfWidth;
        internal void Breach(Vector3 point, Vector3 axis)
            => Add(Shape.Breach, point, axis, 2.19f, .81f);
        internal void Tether(Vector3 anchor, Transform target, bool heavy = false)
        {
            if (target == null) return;
            var shot = Add(Shape.Tether, anchor, Vector3.forward, 0, .69f, heavy);
            shot.Socket = target;
            shot.LastSocket = target.position + Vector3.up * .64f;
        }

        private Burst Add(Shape kind, Vector3 origin, Vector3 axis, float size, float duration, bool charged = false)
        {
            Burst burst;
            if (bursts.Count == MaxBursts)
            {
                burst = bursts[0];
                bursts.RemoveAt(0);
            }
            else burst = spare.Count > 0 ? spare.Pop() : new Burst();
            burst.Kind = kind;
            burst.Origin = origin;
            burst.Axis = axis;
            burst.Size = size;
            burst.Duration = duration;
            burst.Charged = charged;
            burst.Seed = ++serial * 379 + 57;
            burst.Socket = null;
            burst.Age = burst.Width = 0;
            burst.Clipped = false;
            bursts.Add(burst);
            return burst;
        }

        private void Radial(Shape kind, Vector3 point, float radius, float duration, bool charged)
        {
            point.y = 0;
            var burst = Add(kind, point, Vector3.forward, radius, duration, charged);
            burst.Clipped = true;
            for (int i = 0; i <= Sectors; i++)
            {
                Vector3 ray = Polar(i * Mathf.PI * 2 / Sectors);
                burst.Stops[i] = Physics.Raycast(point + Vector3.up * .72f, ray, out var hit, radius, ~0, QueryTriggerInteraction.Ignore)
                    ? Mathf.Max(0, hit.distance - .045f) : radius;
            }
        }

        private void LateUpdate()
        {
            if (bursts.Count == 0 || !game.Playing) return;
            // Contact keeps moving during hit stop. Closing or pausing the run holds the whole image.
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            Vector3 camera = game.GameCamera.transform.forward;
            float light = 0;
            vertices.Clear(); uv.Clear(); surface.Clear(); colors.Clear(); triangles.Clear();
            for (int i = bursts.Count - 1; i >= 0; i--)
            {
                Burst b = bursts[i];
                if (b.Age > b.Duration) { b.Socket = null; spare.Push(b); bursts.RemoveAt(i); continue; }
                switch (b.Kind)
                {
                    case Shape.Wedge: DrawWedge(b, camera); break;
                    case Shape.Pressure: DrawRadial(b, Heat, .35f, camera); break;
                    case Shape.Tether: DrawTether(b, camera); break;
                    case Shape.Hammer: DrawHammer(b, camera); break;
                    case Shape.Furnace: DrawFlame(b, camera); break;
                    case Shape.Coil: DrawCoil(b, camera); break;
                    case Shape.Breach: DrawBreach(b, camera); break;
                }
                if (b.Kind == Shape.Hammer || b.Kind == Shape.Coil)
                {
                    float power = Rise(b.Age + .013f, .036f) * Fall(b.Age, .048f, .25f) *
                        (b.Kind == Shape.Hammer ? b.Charged ? 14f : 9.5f : b.Charged ? 19f : 15.5f);
                    if (power > light)
                    {
                        light = power;
                        impact.transform.position = b.Origin + Vector3.up * 1.05f;
                        impact.color = b.Kind == Shape.Hammer ? new Color(1f, .37f, .12f) :
                            b.Charged ? new Color(.64f, .32f, 1f) : new Color(.18f, .82f, 1f);
                        impact.range = b.Size + 2.6f;
                    }
                }
                b.Age += dt;
            }
            impact.enabled = light > .02f;
            impact.intensity = light;
            mesh.Clear();
            if (vertices.Count == 0) return;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, surface);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
        }

        private void DrawWedge(Burst b, Vector3 camera)
        {
            Vector3 side = Vector3.Cross(Vector3.up, b.Axis);
            float front = b.Size * Mathf.Clamp01(b.Age / ReflowYard.WedgeTravel);
            for (int i = 0; i < 11; i++)
            {
                float along = (i + .12f) * b.Size / 11;
                if (front < along) break;
                float age = b.Age - along / Mathf.Max(.01f, b.Size) * ReflowYard.WedgeTravel;
                float glow = Fall(age, .03f, .45f);
                if (glow <= 0) continue;
                float lateral = .41f + .63f * along / Mathf.Max(.01f, b.Size);
                Vector3 axis = b.Origin + b.Axis * along + Vector3.up * .052f;
                Vector3 tip = b.Origin + b.Axis * Mathf.Min(b.Size, along + 1.0f) + Vector3.up * .068f;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 edge = axis + side * (sign * lateral * Noise(b, i + sign + 19, .58f, 1.12f));
                    RayStrip(edge, tip, Vector3.up, .29f * glow, .10f, Fade(Heat, glow * .84f));
                    RayStrip(edge, tip, Vector3.up, .073f, .030f, Fade(WhiteHeat, glow));
                    Vector3 uplift = edge + Vector3.up * (Noise(b, i + 91, .36f, 1.39f) * glow);
                    RayStrip(axis, uplift, camera, .24f * glow, .018f, Fade(Heat, glow * .74f));
                }
            }
            if (front > .15f)
            {
                float cut = Rise(b.Age, .045f) * Fall(b.Age, .23f, .51f);
                Vector3 tip = b.Origin + b.Axis * front + Vector3.up * .09f;
                float shell = Mathf.Min(front * .44f, 1.86f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 heel = tip - b.Axis * shell + side * (sign * .93f) + Vector3.up * .39f;
                    RayStrip(heel, tip, camera, .64f * cut, .028f, Fade(Heat, cut * .92f));
                    RayStrip(heel, tip, camera, .17f * cut, .034f, Fade(WhiteHeat, cut));
                }
                DrawSwarf(b, b.Origin + b.Axis * Mathf.Min(front, b.Size * .83f), b.Axis, camera, 11, Ash, .86f);
            }
        }

        private void DrawTether(Burst b, Vector3 camera)
        {
            if (b.Socket != null) b.LastSocket = b.Socket.position + Vector3.up * .64f;
            float glow = Rise(b.Age, .048f) * Fall(b.Age, .24f, b.Duration);
            Vector3 from = b.Origin + Vector3.up * .36f;
            Vector3 axis = b.LastSocket - from;
            float length = axis.magnitude;
            if (length < .18f) return;
            Vector3 side = Vector3.Cross(Vector3.up, axis / length);
            for (int strand = 0; strand < 3; strand++)
            {
                Vector3 prev = from;
                for (int j = 1; j <= 14; j++)
                {
                    float t = j / 14f;
                    float wrap = t * 17f - b.Age * 22f + strand * 2.094f;
                    float taper = Mathf.Sin(t * Mathf.PI) * (strand == 0 ? .32f : .51f) * glow;
                    Vector3 next = from + axis * t + taper * (Mathf.Sin(wrap) * side + Mathf.Cos(wrap) * Vector3.up);
                    next += side * (Noise(b, strand * 21 + j, -.14f, .14f) * taper);
                    float width = (strand == 0 ? .36f : .12f) * (.3f + .7f * glow);
                    RayStrip(prev, next, camera, width, width, Fade(strand == 0 ? Cold : b.Charged ? Violet : WhiteHeat, glow * .79f));
                    prev = next;
                }
            }
        }

        private void DrawHammer(Burst b, Vector3 camera)
        {
            // Pressure skirts the die, then breaks through in clusters. Silhouette
            // and direction come from the jets, not overlapping luminous discs.
            Color copper = b.Charged ? new Color(2.32f,.33f,.035f) : new Color(1.78f,.53f,.12f);
            float grit = Rise(b.Age, .17f) * Fall(b.Age, .30f, 1.26f);
            int vents = b.Charged ? 12 : 9;
            for (int i = 0; i < vents; ++i)
            {
                float age = b.Age - Noise(b,i+70,0,.056f);
                if (age < 0) continue;
                float angle = (i + Noise(b,i,-.25f,.23f)) * (6.283185f / vents);
                float limit = StopAt(b, angle);
                if (limit < .56f) continue;
                Vector3 dir = Polar(angle);
                float burst = GroundPressure.ReachAt(age / .19f);
                float life = Fall(age,.045f,b.Charged ? .36f : .27f);
                float size = Noise(b, i + 88, .55f,1.12f);
                float heel = Mathf.Min(1.20f,limit * .61f);
                float front = Mathf.Lerp(heel,limit * Noise(b,i+18,.78f,1f),burst);
                Vector3 start = b.Origin + Vector3.up * .09f + dir * heel;
                Vector3 end = b.Origin + Vector3.up * .09f + dir * front;
                if (grit > .01f)
                {
                    float rise = .21f + age * .62f * size;
                    float width = (1.34f + age * 1.8f) * size;
                    VolumeCard(end + Vector3.up * rise, width * 1.28f, width, camera,
                        Fade(new Color(.137f,.09f,.057f), grit * .62f), 4, i * .12f + age * .22f);
                }
                if (life <= .005f) continue;
                Vector3 foot = Vector3.Lerp(start, end, .32f + .35f * (1 - life));
                Vector3 tip = end + Vector3.up * ((b.Charged ? 2.6f : 1.67f) * size * life + .13f);
                Vector3 span = Vector3.Cross(camera, tip - foot).normalized * (.96f * size);
                Ribbon(foot - span, tip - span * .57f, foot + span, tip + span * .57f,
                    Fade(copper, .97f * life), 1, i * .33f + age * 1.2f);
                if (i % 3 == 0)
                    HeatCard(foot, size * 1.22f, (b.Charged ? 3.7f : 2.2f) * life, camera,
                        Fade(copper,.81f * life), 1, i * .21f + age);
            }
            float flash = Fall(b.Age, .02f, .124f);
            if (flash > 0)
                VolumeCard(b.Origin + Vector3.up * .48f, b.Charged ? 3.4f : 2.8f, 1.28f,
                    camera, Fade(WhiteHeat, flash * .68f), 3, b.Seed * .01f);
            DrawSwarf(b, b.Origin, Vector3.zero, camera, b.Charged ? 44 : 30, copper, b.Size);
        }

        private void DrawCoil(Burst b, Vector3 camera)
        {
            if (b.Charged)
            {
                DrawDischarge(b, camera);
                return;
            }
            DrawRadial(b, Cold, .48f, camera);
            float flux = Rise(b.Age, .046f) * Fall(b.Age, .18f, .78f);
            if (flux <= 0) return;
            float reach = Mathf.Lerp(1f, .46f, Rise(b.Age, .66f));
            const int arms = 5;
            for (int arm = 0; arm < arms; arm++)
            {
                Vector3 previous = b.Origin + Vector3.up * .17f;
                for (int segment = 1; segment <= 13; segment++)
                {
                    float t = segment / 13f;
                    float angle = arm * Mathf.PI * 2 / arms + t * 2.46f + b.Age * 4.7f;
                    float radius = Mathf.Min(b.Size * reach * t, StopAt(b, angle));
                    float rise = Mathf.Sin(t * Mathf.PI) * flux * .54f;
                    Vector3 next = b.Origin + Polar(angle) * radius + Vector3.up * (.11f + rise);
                    float variation = Noise(b, segment + 19 * arm, .44f, 1f);
                    RayStrip(previous, next, camera, (.27f - t * .16f) * flux, .084f,
                        Fade(Cold, flux * variation));
                    RayStrip(previous, next, camera, .047f * flux, .026f,
                        Fade(new Color(.53f, 1.7f, 2.31f), flux * .83f));
                    previous = next;
                }
            }
        }

        private void DrawDischarge(Burst b, Vector3 camera)
        {
            float drive = Rise(b.Age, .035f) * Fall(b.Age, .17f, .66f);
            float reach = Mathf.Lerp(.44f, 1f, Rise(b.Age, .19f));
            Color core = new Color(1.72f, 1.21f, 2.42f);
            if (drive > .01f)
            {
                const int arms = 6;
                for (int arm = 0; arm < arms; arm++)
                {
                    float angle = Mathf.PI * 2 * arm / arms + Noise(b, arm + 90, -.21f, .21f);
                    float radius = Mathf.Min(b.Size * reach * Noise(b, arm, .81f, 1f), StopAt(b, angle));
                    float crown = Noise(b, arm + 17, 1.32f, 2.84f) * (.71f + drive * .29f);
                    Vector3 previous = b.Origin + Polar(angle) * Mathf.Min(.6f, radius) + Vector3.up * 1.32f;
                    const int steps = 7;
                    for (int step = 1; step <= steps; step++)
                    {
                        float t = (float)step / steps;
                        float twist = Mathf.Sin(t * Mathf.PI) * Noise(b, arm * 17 + step, -.32f, .43f);
                        twist += Mathf.Sin(b.Age * 41f + arm + step * 1.82f) * .048f;
                        Vector3 ray = Polar(angle + twist);
                        float distance = Mathf.Min(Mathf.Lerp(.6f, radius, t), StopAt(b, angle + twist));
                        float height = Mathf.Lerp(1.32f, .075f, t) + Mathf.Sin(t * Mathf.PI) * crown;
                        Vector3 next = b.Origin + ray * distance + Vector3.up * height;
                        float width = drive * Mathf.Lerp(.30f, .085f, t);
                        RayStrip(previous, next, camera, width, width * .81f, Fade(Violet, drive * .90f));
                        RayStrip(previous, next, camera, width * .34f, width * .28f, Fade(core, drive));
                        if (step == 3 || step == 5)
                        {
                            float split = angle + (step == 3 ? -.38f : .42f);
                            Vector3 tip = b.Origin + Polar(split) * Mathf.Min(radius * (.48f + t * .52f), StopAt(b, split));
                            Vector3 bend = Vector3.Lerp(next, tip, .48f) + Vector3.up * .28f;
                            RayStrip(next, bend, camera, width * .56f, width * .34f, Fade(core, drive * .82f));
                            RayStrip(bend, tip + Vector3.up * .08f, camera, width * .34f, .012f, Fade(Violet, drive));
                        }
                        previous = next;
                    }
                }
            }
            DrawSwarf(b, b.Origin, Vector3.zero, camera, 21, Violet, b.Size * .91f);
        }

        private void DrawBreach(Burst b, Vector3 camera)
        {
            Vector3 hinge = Vector3.Cross(Vector3.up, b.Axis).normalized;
            float vent = Rise(b.Age, .036f) * Fall(b.Age, .10f, .39f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 direction = hinge * s;
                Vector3 socket = b.Origin + direction * .64f + Vector3.up * 1.12f;
                for (int i = 0; i < 6; i++)
                {
                    Vector3 tip = socket + direction * Noise(b, i, .32f, 1.42f) * vent + Vector3.up *
                        Noise(b, i + 41, .43f, 1.71f) + b.Axis * Noise(b, i + 76, -.83f, .83f);
                    RayStrip(socket, tip, camera, .23f * vent, .013f, Fade(WhiteHeat, vent));
                }
                DrawSwarf(b, socket, direction, camera, 7, Heat, b.Size);
            }
        }

        private static float StopAt(Burst b, float angle)
        {
            float spoke = Mathf.Repeat(angle / (Mathf.PI * 2) * Sectors, Sectors);
            int i = Mathf.Clamp(Mathf.FloorToInt(spoke), 0, Sectors - 1);
            return Mathf.Min(b.Stops[i], b.Stops[i + 1]);
        }

        private void DrawRadial(Burst b, Color edge, float travel, Vector3 camera)
        {
            float front = b.Size * GroundPressure.ReachAt(b.Age / travel);
            float tail = Fall(b.Age, .08f, b.Kind == Shape.Coil ? .79f : .64f);
            float seam = Fall(b.Age, .24f, b.Duration);
            for (int i = 0; i < Sectors; i++)
            {
                if (b.Stops[i] < .12f || b.Stops[i+1] < .12f) continue;
                Vector3 ray = Polar(i * Mathf.PI * 2 / Sectors);
                Vector3 next = Polar((i + 1) * Mathf.PI * 2 / Sectors);
                float rn = Noise(b, i, .78f, 1.0f), nn = Noise(b, (i + 1) % Sectors, .78f, 1.0f);
                float radius = Mathf.Min(front * rn, b.Stops[i]);
                float nextRadius = Mathf.Min(front * nn, b.Stops[i+1]);
                Vector3 p = b.Origin + ray * radius + Vector3.up * .087f;
                Vector3 q = b.Origin + next * nextRadius + Vector3.up * .087f;
                float strength = Noise(b, 40 + i, .38f, 1f);
                if (tail > 0 && i % 11 != 7)
                {
                    Vector3 rear = ray * Mathf.Max(.05f, radius - .54f) + b.Origin + Vector3.up * .087f;
                    Vector3 rearNext = next * Mathf.Max(.05f, nextRadius - .51f) + b.Origin + Vector3.up * .087f;
                    Ribbon(rear, p, rearNext, q, Fade(edge, strength * tail));
                    RayStrip(p, q, Vector3.up, .13f, .075f, Fade(WhiteHeat, strength * tail));
                    if (i % 2 == 1)
                    {
                        Vector3 lift = Vector3.up * Noise(b, i + 8, .20f, .94f) * tail;
                        Ribbon(p, p + lift, q, q + lift * .51f, Fade(edge, strength * tail * .77f));
                    }
                }
                if (seam > 0 && i % 3 != 1)
                {
                    Vector3 basePoint = b.Origin + Vector3.up * .059f;
                    Vector3 notch = basePoint + ray * radius * .5f + next * radius * .16f;
                    RayStrip(basePoint + ray * (.14f * radius), notch, Vector3.up, .13f, .075f, Fade(edge, seam * .46f));
                    RayStrip(notch, p, Vector3.up, .075f, .012f, Fade(edge, seam * .44f));
                }
            }
            DrawSwarf(b, b.Origin, Vector3.zero, camera, b.Kind == Shape.Hammer ? 28 : 15, edge, b.Size * .86f);
        }

        private void DrawFlame(Burst b, Vector3 camera)
        {
            Vector3 side = Vector3.Cross(Vector3.up, b.Axis);
            float head = b.Size * Mathf.Clamp01(b.Age / ReflowYard.FurnaceTravel);
            float blast = Rise(b.Age, .055f) * Fall(b.Age, .12f, .41f);
            if (blast > .01f)
            {
                for (int i = 0; i < 5; i++)
                {
                    float advance = head * (.12f + i * .18f);
                    Vector3 blade = b.Origin + b.Axis * advance + side * Noise(b, i + 108, -.37f, .37f);
                    HeatCard(blade + Vector3.up * .14f, (1.31f - i * .077f) * b.Width * 2.01f,
                        (3.23f - i * .31f) * (.73f + blast * .34f), camera,
                        Fade(Heat, blast * (.82f - i * .065f)), 1, b.Age * 2.18f + i * .73f);
                }
            }
            for (int i = 0; i < 18; i++)
            {
                float z = b.Size * (i + .13f) / 18;
                if (head < z) break;
                float age = b.Age - z / b.Size * ReflowYard.FurnaceTravel;
                float glow = Rise(age, .032f) * Fall(age, .11f, .49f);
                Vector3 ground = b.Origin + b.Axis * z;
                float trace = Rise(age, .097f) * Fall(age, .21f, 1.13f);
                if (trace > .01f && i % 2 == 0)
                {
                    Vector3 soot = ground + side * Noise(b, i + 127, -.46f, .46f);
                    HeatCard(soot + Vector3.up * (.1f + age * .27f), 2.38f, .76f + age * 2.1f, camera,
                        Fade(new Color(.14f, .092f, .069f), trace * .52f), 2, age * .91f + i * .41f);
                }
                if (glow <= 0f) continue;
                float reach = Mathf.Min(b.Size, z + 1.3f);
                for (int s = -1; s <= 1; s++)
                {
                    float spread = s * b.Width * Noise(b, i + s + 33, .46f, .79f);
                    Vector3 p = ground + side * spread + Vector3.up * .092f;
                    Vector3 q = b.Origin + b.Axis * reach + side * spread * .76f + Vector3.up *
                        (.18f + Noise(b, i + s + 76, .42f, 1.75f) * glow);
                    RayStrip(p, q, camera, (.59f + (s == 0 ? .48f : .12f)) * glow, .025f, Fade(Heat, glow * .85f));
                    RayStrip(p, Vector3.Lerp(p, q, .67f), camera, .20f * glow, .025f, Fade(WhiteHeat, glow * .8f));
                    RayStrip(p, b.Origin + b.Axis * reach + Vector3.up * .08f, Vector3.up,
                        .46f * glow, .42f, Fade(Heat, glow * .61f));
                }
                if (i % 2 == 0)
                {
                    float plume = Noise(b, i + 77, 1.73f, 2.6f) * (.63f + .37f * glow);
                    HeatCard(ground + b.Axis * Mathf.Min(.47f, b.Size - z) + Vector3.up * .055f,
                        b.Width * 1.57f, plume, camera, Fade(Heat, glow * .91f), 1, age * 1.78f + i * .43f);
                }
            }
            DrawSwarf(b, b.Origin + b.Axis * head * .61f, b.Axis, camera, 18, Heat, 1.52f);
        }

        private void VolumeCard(Vector3 center, float width, float height, Vector3 camera, Color tint, float mode, float phase)
        {
            Vector3 right = Vector3.Cross(Vector3.up, camera).normalized;
            Vector3 vertical = Vector3.Cross(camera, right).normalized;
            Quaternion curl = Quaternion.AngleAxis(Mathf.Sin(phase * 11f) * 33f, camera);
            right = curl * right * (width * .5f);
            vertical = curl * vertical * (height * .5f);
            Ribbon(center - right - vertical, center - right + vertical,
                center + right - vertical, center + right + vertical, tint, mode, phase);
        }

        private void HeatCard(Vector3 bottom, float width, float height, Vector3 camera, Color tint, float mode, float phase)
        {
            Vector3 right = Vector3.Cross(Vector3.up, camera).normalized * (width * .5f);
            Vector3 top = bottom + Vector3.up * height;
            Ribbon(bottom - right, top - right * .63f, bottom + right, top + right * .63f, tint, mode, phase);
        }

        private void DrawSwarf(Burst b, Vector3 origin, Vector3 bias, Vector3 camera, int count, Color accent, float range)
        {
            for (int i = 0; i < count; i++)
            {
                float age = b.Age - Noise(b, i + 110, .019f, .15f);
                float life = Noise(b, i + 220, .30f, .81f);
                if (age <= 0 || age >= life) continue;
                float angle = Noise(b, i + 180, 0, 6.283185f);
                Vector3 outward = (Polar(angle) + bias * .93f).normalized;
                float speed = Noise(b, i + 206, .52f, 1.25f);
                float reach = Mathf.Min(range, (1f - Mathf.Exp(-4.4f * age)) * range * speed);
                if (b.Clipped) reach = Mathf.Min(reach, b.Stops[Mathf.Min(Sectors - 1, Mathf.FloorToInt(angle * Sectors / 6.283185f))]);
                float jump = Mathf.Max(.075f, age * Noise(b, i + 260, 2.3f, 6.9f) - 7.8f * age * age);
                Vector3 p = origin + outward * reach + Vector3.up * jump;
                float fade = Fall(age, life * .39f, life);
                float length = Noise(b, i + 300, .13f, .52f) * fade;
                Vector3 velocity = outward * (4.4f * range * speed * Mathf.Exp(-4.4f * age));
                if (jump > .075f) velocity.y = Noise(b, i + 260, 2.3f, 6.9f) - 15.6f * age;
                Vector3 q = p - velocity.normalized * length;
                q.y = Mathf.Max(.05f,q.y);
                float width = i % 4 == 0 ? .128f : .054f;
                RayStrip(q, p, camera, width, .028f, Fade(i % 4 == 0 ? Ash : accent, fade * .91f));
            }
        }

        private void RayStrip(Vector3 start, Vector3 end, Vector3 normal, float startWidth, float endWidth, Color color)
        {
            Vector3 perpendicular = Vector3.Cross(normal, end - start).normalized * .5f;
            Ribbon(start - perpendicular * startWidth, end - perpendicular * endWidth,
                start + perpendicular * startWidth, end + perpendicular * endWidth, color);
        }

        private void Ribbon(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float mode = 0, float phase = 0)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.right); uv.Add(Vector2.one);
            for (int n = 0; n < 4; n++)
            {
                colors.Add(color);
                surface.Add(new Vector2(mode, phase));
            }
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i + 2); triangles.Add(i + 1); triangles.Add(i + 3);
        }

        private static Vector3 Polar(float angle) => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        private static Color Fade(Color color, float alpha) { color.a = alpha; return color; }
        private static float Rise(float t, float duration) => Mathf.SmoothStep(0, 1, t / duration);
        private static float Fall(float t, float hold, float end) => 1 - Rise(t - hold, end - hold);
        private static float Noise(Burst b, int i, float lo, float hi)
        {
            uint n = unchecked((uint)(b.Seed + i * 15973));
            n = (n ^ n >> 13) * 1274126177u;
            return Mathf.Lerp(lo, hi, (n & 0xffff) / 65535f);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
