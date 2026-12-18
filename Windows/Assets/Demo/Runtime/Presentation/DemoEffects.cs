using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    /// <summary>
    /// Directional sparks, torn metal, short heat and dusty blast residue.
    /// Light hits use a small cone; explosions use their supplied gameplay radius.
    /// All simulation uses scaled time, so pause freezes particles and their pool ages.
    /// </summary>
    public static class DemoEffects
    {
        static DemoEffectsPool pool;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetReference() { pool = null; }

        static DemoEffectsPool Pool
        {
            get
            {
                if (pool == null) pool = new GameObject("NightShift Effects Pool").AddComponent<DemoEffectsPool>();
                return pool;
            }
        }

        public static void Impact(Vector3 position, Vector3 normal, Color tint, float scale)
        {
            if(FluxFX.Landing)return;
            if (scale >= .68f) SlagBurst.Strike(position,normal,scale*.63f);
            Pool.EmitImpact(position, normal, tint, Mathf.Clamp(scale, .25f, 3));
        }

        internal static void MetalContact(Vector3 position, Vector3 direction, bool heavy)
        {
            if(FluxFX.Landing)return;
            SlagBurst.Strike(position,direction,heavy?1.14f:.61f);
            Pool.EmitMetalContact(position, direction, heavy);
        }

        internal static void SurfaceScuff(Vector3 position, Vector3 direction)
        {
            Pool.EmitSurfaceScuff(position, direction);
        }

        public static void Beam(Vector3 from, Vector3 to, Color tint, float duration)
        {
            Pool.EmitBeam(from, to, tint, Mathf.Clamp(duration, .045f, .8f), false);
        }

        public static void Explosion(Vector3 position, float radius, Color tint)
        {
            if(FluxFX.Landing){FluxFX.Weld(position);return;}
            SlagBurst.Strike(position,Vector3.up,Mathf.Max(.82f,radius*.81f),true);
            Pool.EmitExplosion(position, Mathf.Clamp(radius, .25f, 9), tint);
        }

        public static void Muzzle(Vector3 position, Vector3 direction, Color tint, float scale)
        {
            Pool.EmitMuzzle(position, direction, tint, Mathf.Clamp(scale, .25f, 2));
        }

        public static void ArmorBreak(Vector3 socket, Vector3 incoming)
        {
            if(FluxFX.Landing){FluxFX.Weld(socket);return;}
            SlagBurst.Strike(socket,incoming,1.24f);
            Pool.EmitCoupling(socket, incoming, true);
        }

        public static void Unlatch(Vector3 socket, Vector3 towardPlayer)
        {
            Pool.EmitCoupling(socket, towardPlayer, false);
        }

        internal static void MagnetSnap(Vector3 socket, Vector3 toward) =>
            Pool.EmitImpact(socket, toward, new Color(.41f, .84f, 1f), .87f);

        internal static void CoolingDischarge(Vector3 position, Vector3 axis) =>
            Pool.EmitCoolingDischarge(position, axis);

        internal static Material PressureStrip => Pool.PressureStrip;
        internal static Material CableMaterial => Pool.CableMaterial;
        internal static void Wake(Vector3 position, Vector3 direction, Color tint, float size, float time) =>
            Pool.EmitWake(position, direction, tint, size, time);
        internal static Material GroundPressureMaterial => Pool.GroundPressureMaterial;
        internal static void ForkBurst(Vector3 center, float radius) => Pool.EmitForkBurst(center, radius);
        internal static void ForkWallContact(Vector3 at, Vector3 wall, Vector3 incoming, Vector3 turn, float approach, float exit)
            { Pool.EmitForkWall(at,wall,incoming,turn,approach,exit);
               NightFracture.Play(Fracture.Bank, new Vector3(at.x,.13f,at.z),turn,Mathf.Clamp(exit,1.5f,4.8f)); }
        internal static void FuseBridge(Vector3 a, Vector3 b)
        {
            Pool.EmitBeam(a,b,new Color(.32f,1.22f,1.42f),.16f,false);
            Vector3 split = Vector3.Lerp(a,b,.57f);
            Pool.EmitBeam(split,Vector3.Lerp(a,b,.82f)+Vector3.up*.31f,new Color(.63f,.71f,1.25f),.095f,false);
        }
        internal static void Hammer(Vector3 center) { Pool.EmitHammer(center); NightFracture.Play(Fracture.Bell, center, Vector3.forward, 3.1f); }
        internal static void CounterBreak(Vector3 at, Vector3 direction) { Pool.EmitAxleBreak(at, direction); }
        internal static void PressStrike(Vector3 center, float radius, bool hot) { SlagBurst.Strike(center+Vector3.up*.16f,Vector3.up,Mathf.Min(2.4f,radius*(hot?.96f:.76f)),true);
            Pool.EmitPressStrike(center, radius, hot); }
        internal static void MeleeSweep(Vector3 origin, Vector3 direction, float reach, float halfAngle, bool heavy)
        { Pool.EmitMeleeSweep(origin, direction, reach, halfAngle, heavy); }
        internal static void SteamStrip(float z) => Pool.EmitSteamStrip(z);
        internal static void TankVent(Vector3 at, Vector3 direction) => Pool.EmitTankVent(at, direction);
        internal static void TankRupture(Vector3 at, float radius) => Pool.EmitForkBurst(at, radius, vessel: true);

        public static void ThrowTrail(Transform part, Color tint)
        {
            FoundryWake.Attach(part.gameObject, tint, .33f, .22f).emitting = true;
        }

        /// <summary>One sharp magnetic snap. Call once per completed pull, not every frame.</summary>
        public static void Pull(Vector3 source, Vector3 destination)
        {
            Vector3 lead = source - destination;
            Vector3 normal = lead.sqrMagnitude > .001f ? lead.normalized : Vector3.up;
            Pool.EmitBeam(destination + normal * Mathf.Min(lead.magnitude, 1.2f), destination, DemoVisualFactory.EnergyBlue, .14f, true);
            Pool.EmitCoupling(destination, normal, false);
        }

        public static void Vent(Vector3 position, Vector3 direction)
        {
            SlagBurst.Vent(position,direction);
            Pool.EmitVent(position, direction);
        }

        public static void Clear()
        {
            SlagBurst.Clear();
            NightFracture.Clear();
            if (pool != null) pool.Clear();
        }

        /// <summary>Diagnostic counts for a real gameplay performance check.</summary>
        public static int ActiveEffects { get { return pool == null ? 0 : pool.ActiveEffects; } }
    }

    public sealed class DemoEffectsPool : MonoBehaviour
    {
        const int MaxBursts = 36;
        const int MaxBeams = 48;
        const int MaxLights = 4;
        readonly List<Burst> bursts = new List<Burst>(MaxBursts);
        readonly List<BeamShot> beams = new List<BeamShot>(MaxBeams);
        readonly List<LightFlash> lights = new List<LightFlash>(MaxLights);
        readonly GroundPressure[] deckWaves = new GroundPressure[4];
        Material glow, streak, dust, metal, pressure, tether, spark, nozzle, groundPressureMaterial;
        ParticleSystem wakeLight, wakeDust;
        StrikeRibbon cuttingEdge;
        int nextWave, nextImprint;
        readonly ArcImprint[] imprints = new ArcImprint[5];
        Material imprintMaterial;
        Mesh debrisMesh;
        uint random = 0x32FAB319;
        bool initialized;

        public int ActiveEffects
        {
            get
            {
                int count = 0;
                for (int i = 0; i < bursts.Count; i++) if (bursts[i].Remaining > 0) count++;
                for (int i = 0; i < beams.Count; i++) if (beams[i].Remaining > 0) count++;
                return count;
            }
        }

        sealed class Burst
        {
            public GameObject Root;
            public ParticleSystem Core, Sparks, Shards, Dust, Footprint, Muzzle;
            public float Remaining;
        }

        sealed class BeamShot
        {
            public FoundrySpan Volume;
            public float Remaining, Duration;
            public Color Color;
            public readonly Vector3[] Points = new Vector3[9];
        }

        sealed class LightFlash
        {
            public Light Light;
            public float Remaining, Duration, Intensity;
        }

        void Initialize()
        {
            if (initialized) return;
            Shader shader = Resources.Load<Shader>("NightShiftFX");
            if (shader == null) shader = Shader.Find("NightShift/ImpactParticles");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            glow = MakeMaterial(shader, "NS_PooledGlow", 0, BlendMode.SrcAlpha, BlendMode.One);
            streak = MakeMaterial(shader, "NS_PooledStreak", 1, BlendMode.SrcAlpha, BlendMode.One);
            dust = MakeMaterial(shader, "NS_PooledDust", 2, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha);
            metal = MakeMaterial(shader, "NS_PooledMetal", 3, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha);
            pressure = MakeMaterial(shader, "NS_PressureFront", 4, BlendMode.SrcAlpha, BlendMode.One);
            tether = MakeMaterial(shader, "NS_MagneticCable", 6, BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha);
            spark = MakeMaterial(shader, "Forging sparks", 7, BlendMode.SrcAlpha, BlendMode.One);
            nozzle = MakeMaterial(shader, "Muzzle combustion", 8, BlendMode.SrcAlpha, BlendMode.One);
            groundPressureMaterial = new Material(Resources.Load<Shader>("GroundPressure"));
            FoundryFxSurface.BindArt(groundPressureMaterial);
            for (int i = 0; i < deckWaves.Length; i++)
                deckWaves[i] = GroundPressure.Create(transform, groundPressureMaterial);
            imprintMaterial = new Material(Resources.Load<Shader>("ArcImprint"));
            FoundryFxSurface.BindArt(imprintMaterial);
            for (int i=0;i<imprints.Length;i++) imprints[i]=ArcImprint.Create(transform,imprintMaterial);
            debrisMesh = MakeDebrisMesh();
            initialized = true;
        }

        static Material MakeMaterial(Shader shader, string name, float mode, BlendMode source, BlendMode destination)
        {
            Material m = new Material(shader) { name = name };
            m.SetFloat("_Mode", mode);
            m.SetFloat("_Brightness", mode < 1.5f ? 1.15f : 1);
            m.SetInt("_SrcBlend", (int)source);
            m.SetInt("_DstBlend", (int)destination);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            m.renderQueue = 3000;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            FoundryFxSurface.BindArt(m);
            return m;
        }

        float R(float min, float max)
        {
            random ^= random << 13;
            random ^= random >> 17;
            random ^= random << 5;
            return Mathf.Lerp(min, max, (random & 0xFFFFFF) / 16777215f);
        }

        Vector3 Direction(Vector3 forward, float width)
        {
            Vector3 n = forward.sqrMagnitude > .001f ? forward.normalized : Vector3.up;
            Vector3 tangent = Vector3.Cross(n, Mathf.Abs(n.y) > .94f ? Vector3.right : Vector3.up).normalized;
            Vector3 bitangent = Vector3.Cross(n, tangent);
            float a = R(0, Mathf.PI * 2);
            return (n + (tangent * Mathf.Cos(a) + bitangent * Mathf.Sin(a)) * R(0, width)).normalized;
        }

        public void EmitImpact(Vector3 p, Vector3 normal, Color tint, float scale)
        {
            Initialize();
            Burst b = TakeBurst(false);
            if (b == null) return;
            Vector3 n = normal.sqrMagnitude > .01f ? normal.normalized : Vector3.up;
            b.Remaining = .72f;
            Emit(b.Core, p, Vector3.zero, .075f, .46f * scale, Hot(tint, 1.42f), 0);
            for (int i = 0; i < 8; i++)
            {
                Vector3 direction = Direction(n + Vector3.up * .35f, .9f);
                Emit(b.Sparks, p, direction * R(2.8f, 6.7f) * scale, R(.13f, .35f), R(.06f, .11f) * scale, Hot(tint, R(1.1f, 1.7f)), 0);
            }
            for (int i = 0; i < 3; i++)
                Emit(b.Shards, p, Direction(n + Vector3.up * .5f, 1.5f) * R(1.7f, 3.8f) * scale, R(.33f, .65f), R(.06f, .13f) * scale, new Color(.47f, .52f, .53f, 1), R(0, 360));
            Emit(b.Dust, p + n * .12f, (n + Vector3.up * .3f) * .45f, .62f, .36f * scale, new Color(.46f, .49f, .47f, .34f), R(0, 360));
            Flash(p + n * .20f, tint, .075f, 1.1f * scale, 2.0f * scale);
        }

        internal void EmitMetalContact(Vector3 point, Vector3 bearing, bool heavy)
        {
            Initialize();
            Burst burst = TakeBurst(heavy);
            if (burst == null) return;
            burst.Remaining = .69f;
            Vector3 forward = bearing.normalized;
            Vector3 outward = (forward * .78f + Vector3.up * .64f).normalized;
            Color amber = new Color(1f, .53f, .19f);
            Color core = new Color(1.8f, 1.35f, .81f);
            Emit(burst.Core, point, Vector3.zero, .049f, heavy ? .69f : .43f, core, 0f);
            int count = heavy ? 20 : 11;
            for (int i = 0; i < count; i++)
            {
                Vector3 kick = Direction(outward, heavy ? .94f : .59f);
                Color burn = Color.Lerp(amber, core, R(.14f, .74f));
                Emit(burst.Sparks, point, kick * R(4.6f, 10.2f), R(.086f, .31f), R(.055f, .10f), burn, 0f);
            }
            for (int i = 0; i < (heavy ? 5 : 2); i++)
                Emit(burst.Shards, point, Direction(outward, .91f) * R(1.5f, 3.6f), R(.24f, .52f),
                    R(.07f, .13f), new Color(.43f, .49f, .52f), R(0f, 360f));
            Vector3 haze = point + forward * .33f + Vector3.down * .22f;
            Emit(burst.Dust, haze, forward * .64f + Vector3.up * .11f, .57f,
                heavy ? .55f : .30f, new Color(.46f, .47f, .43f, .26f), R(0f, 360f));
            Flash(point, amber, heavy ? .072f : .048f, heavy ? 2.35f : 1.53f, heavy ? 2.7f : 1.7f);
        }

        internal void EmitSurfaceScuff(Vector3 point, Vector3 direction)
        {
            Initialize();
            Burst burst = TakeBurst(false);
            if (burst == null) return;
            burst.Remaining = .34f;
            Emit(burst.Dust, point + Vector3.up * .15f, direction * .56f + Vector3.up * .12f,
                .32f, .39f, new Color(.49f, .48f, .40f, .25f), R(0f, 360f));
        }

        public void EmitMuzzle(Vector3 p, Vector3 direction, Color tint, float scale)
        {
            Initialize();
            Burst b = TakeBurst(false);
            if (b == null) return;
            bool tuned = scale >= 1f;
            b.Remaining = tuned ? .48f : .27f;
            Vector3 forward = direction.sqrMagnitude > .01f ? direction.normalized : Vector3.forward;
            Emit(b.Muzzle, p + forward * .13f, forward * 1.9f, .066f, .68f * scale, Hot(tint, 1.9f), 0);
            for (int i = 0; i < (tuned ? 7 : 3); i++)
                Emit(b.Sparks, p, Direction(forward, .17f) * R(5, 9), R(.045f, .09f), .065f * scale, Hot(tint, 1.5f), 0);
            Emit(b.Dust, p, forward * .7f + Vector3.up * .25f, .24f, .19f * scale, new Color(.55f, .57f, .54f, .14f), R(0, 360));
            if (tuned)
            {
                Emit(b.Core, p + forward * .32f, forward * 1.6f, .077f, .51f * scale, Hot(tint, 1.55f), 0);
                Emit(b.Dust, p + forward * .28f, forward * 1.1f + Vector3.up * .42f, .44f, .48f * scale,
                    new Color(.56f, .56f, .52f, .23f), R(0, 360));
            }
        }

        internal void EmitCoolingDischarge(Vector3 p, Vector3 axis)
        {
            Initialize();
            Burst b = TakeBurst(false);
            if (b == null) return;
            b.Remaining = .96f;
            Color tint = new Color(.29f, .81f, 1f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 bearing = axis * side;
                Vector3 port = p + bearing * .32f;
                Emit(b.Core, port, bearing * 1.6f, .09f, .34f, Hot(tint, 1.55f), 0f);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 plume = Direction(bearing + Vector3.up * .28f, .24f);
                    Emit(b.Dust, port + bearing * (.08f * i), plume * R(1.1f, 3.5f), R(.44f, .91f),
                        R(.34f, .76f), new Color(.61f, .77f, .79f, .38f), R(0f, 360f));
                }
            }
            Flash(p, tint, .10f, 1.8f, 2.65f);
        }

        public void EmitCoupling(Vector3 p, Vector3 direction, bool broken)
        {
            Initialize();
            Burst burst = TakeBurst(true);
            if (burst == null) return;
            burst.Remaining = broken ? .86f : .44f;
            Vector3 normal = direction.sqrMagnitude > .001f ? direction.normalized : Vector3.forward;
            Vector3 across = Vector3.Cross(Vector3.up, normal);
            if (across.sqrMagnitude < .01f) across = Vector3.right;
            across.Normalize();
            Color tint = broken ? DemoVisualFactory.WorkYellow : DemoVisualFactory.EnergyBlue;
            Emit(burst.Core, p, Vector3.zero, broken ? .085f : .065f, broken ? .95f : .65f, Hot(tint, 1.9f), 0);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 lug = p + across * side * .19f;
                Vector3 force = (across * side + normal * .46f + Vector3.up * .72f).normalized;
                if (broken)
                {
                    Emit(burst.Shards, lug, force * R(4.8f, 6.6f), R(.58f, .79f), R(.51f, .69f),
                        new Color(.84f, .62f, .35f, 1), R(0, 360));
                    Emit(burst.Shards, lug, Direction(force, .48f)*4.4f, .6f, .36f, new Color(.57f,.66f,.68f,1), R(0,360));
                }
                for (int i = 0; i < (broken ? 6 : 4); i++)
                    Emit(burst.Sparks, lug, Direction(force, .52f) * R(2.1f, broken ? 6.1f : 4.2f), R(.12f, .28f), R(.08f, .13f), Hot(tint, 1.45f), 0);
                if (!broken) EmitBeam(lug + force * .43f, p, tint, .1f, true);
            }
            if (broken) Emit(burst.Dust, p, normal * .48f + Vector3.up * .26f, .61f, .56f, new Color(.52f, .53f, .47f, .30f), R(0, 360));
            Flash(p + Vector3.up * .15f, tint, broken ? .105f : .075f, broken ? 3.0f : 1.8f, broken ? 2.7f : 1.7f);
        }

        internal Material PressureStrip { get { Initialize(); return streak; } }
        internal Material CableMaterial { get { Initialize(); return tether; } }

        internal void EmitWake(Vector3 at, Vector3 forward, Color tint, float size, float time)
        {
            Initialize();
            if (wakeLight == null)
            {
                wakeLight = System(transform, "Wake fragments", spark, ParticleSystemRenderMode.Billboard, 96, .45f, false);
                wakeDust = System(transform, "Wake turbulence", dust, ParticleSystemRenderMode.Billboard, 72, 0, true);
                var wakes = wakeLight.main;
                wakes.loop = true;
                var dustTrail = wakeDust.main;
                dustTrail.loop = true;
                wakeLight.Play();
                wakeDust.Play();
            }
            Color sparkColor = Hot(Color.Lerp(tint, new Color(.94f, .71f, .46f), .19f), 1.28f);
            Color grit = Color.Lerp(new Color(.44f, .42f, .37f), tint, .22f);
            grit.a = .43f;
            Emit(wakeLight, at, -forward * R(.45f, 1.35f) + Vector3.up * R(.4f, 1.3f),
                time * R(.61f, .95f), size * R(.43f, .75f), sparkColor, R(0f, 360f));
            Emit(wakeDust, at, -forward * .24f + Vector3.up * R(.21f, .58f),
                time * R(1.35f, 1.95f), size * R(1.28f, 2f), grit, R(0f, 360f));
        }

        internal void EmitAxleBreak(Vector3 at, Vector3 direction)
        {
            Initialize();
            Burst b = TakeBurst(true);
            if (b == null) return;
            b.Remaining = 1.24f;
            Vector3 across = Vector3.Cross(Vector3.up,direction).normalized;
            Color brass = new Color(1,.73f,.26f), primer = new Color(.57f,.18f,.075f);
            for (int side=-1;side<=1;side+=2)
            {
                Vector3 vent = at + across*side*.62f;
                Vector3 jet = (across*side + Vector3.up*.41f-direction*.27f).normalized;
                Emit(b.Core,vent,jet,.10f,1.20f,Hot(brass,1.9f),0);
                EmitBeam(vent,vent+jet*1.72f,brass,.11f,true);
                for (int i=0;i<13;i++)
                    Emit(b.Sparks,vent,Direction(jet,.36f)*R(7,14),R(.16f,.38f),R(.09f,.19f),Hot(brass,1.68f),0);
                for (int i=0;i<4;i++)
                {
                    Emit(b.Shards,vent,Direction(jet+Vector3.up*.46f,.48f)*R(3.5f,6.9f),R(.55f,.91f),R(.33f,.73f),
                        i%2==0 ? primer : new Color(.76f,.76f,.70f),R(0,360));
                    Emit(b.Dust,vent+jet*i*.22f,jet*R(1.8f,4.2f)+Vector3.up*.62f,R(.43f,.79f),R(.74f,1.34f),
                        new Color(.82f,.80f,.71f,.48f),R(0,360));
                }
            }
            Flash(at+Vector3.up*.35f,brass,.14f,4.1f,5.4f);
        }

        internal void EmitHammer(Vector3 center)
        {
            Initialize();
            Burst b = TakeBurst(true);
            if (b == null) return;
            b.Remaining = .95f;
            Vector3 foot = new Vector3(center.x, .13f, center.z);
            Color arc = new Color(.12f, .81f, .95f);
            Emit(b.Core, foot + Vector3.up * .15f, Vector3.zero, .061f, .84f, Hot(arc, 1.83f), 0);
            for (int i = 0; i < 24; i++)
            {
                float a = (i + R(-.24f, .24f)) * Mathf.PI * 2 / 24;
                Vector3 direction = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float clearance = GroundPressure.Clip(center, direction, SkillPressureFront.Radius);
                if (clearance < .26f) continue;
                Vector3 start = foot + direction * Mathf.Min(.52f, clearance * .28f);
                Vector3 spread = direction * Mathf.Min(R(5f, 9.2f), clearance * 2.8f);
                Emit(b.Sparks, start, spread + Vector3.up * R(.14f, 1.05f), R(.11f, .29f), R(.064f, .128f),
                    Hot(Color.Lerp(arc, Color.white, R(.03f, .29f)), 1.35f), 0);
                if (i % 3 == 0) Emit(b.Dust, start, spread * .43f + Vector3.up * .09f, R(.34f, .55f),
                    R(.48f, .94f), new Color(.50f, .55f, .52f, .37f), R(0, 360));
            }
            Flash(foot + Vector3.up * .34f, arc, .075f, 2.45f, 3.4f);
        }

        internal Material GroundPressureMaterial { get { Initialize(); return groundPressureMaterial; } }

        private void DeckWave(Vector3 center, float radius, Color color, float sweep, float fade,
            GroundPressure.Form form = GroundPressure.Form.Detonation)
        {
            deckWaves[nextWave].Begin(center + Vector3.up * .76f, color, radius, sweep, fade, form: form);
            nextWave = (nextWave + 1) % deckWaves.Length;
        }

        private ArcImprint Imprint()
        {
            ArcImprint slot=imprints[nextImprint];
            nextImprint=(nextImprint+1)%imprints.Length;
            return slot;
        }

        internal void EmitForkWall(Vector3 contact, Vector3 normal, Vector3 incoming, Vector3 turn, float approach, float exit)
        {
            Initialize();
            Burst b = TakeBurst(true);
            b.Remaining = .80f;
            Imprint().Bank(contact,normal,incoming,turn,approach,exit);
            Color hot = new Color(1f, .66f, .28f);
            var start = contact + normal * .044f;
            Vector3 travel = Vector3.Reflect(incoming, normal);
            Vector3 tangent = Vector3.Cross(normal, Vector3.up);
            Emit(b.Core, start, Vector3.zero, .059f, .81f, Hot(hot, 2.12f), 0);
            for (int i = 0; i < 20; i++)
            {
                Vector3 spit = Direction(travel + normal * .38f + Vector3.up * .66f, .65f);
                Emit(b.Sparks, start + tangent * R(-.24f, .24f), spit * R(5.6f, 13.4f), R(.13f, .34f),
                    R(.089f, .162f), Hot(hot, R(1.32f, 1.85f)), 0);
                if (i % 3 == 0)
                    Emit(b.Shards, start, spit * R(1.8f, 3.4f), R(.38f, .69f), R(.07f, .14f),
                        new Color(.55f, .49f, .38f, 1), R(0, 360));
            }
            Emit(b.Dust, start + normal * .15f, normal * .52f + Vector3.up * .08f, .70f, .64f,
                new Color(.65f, .55f, .42f, .39f), R(0, 360));
            EmitBeam(start - tangent * .23f - Vector3.up * .095f, start + tangent * .21f + Vector3.up * .12f,
                hot, .17f, false);
            Flash(start + normal * .15f, hot, .064f, 1.9f, 2.75f);
        }

        internal void EmitTankVent(Vector3 at, Vector3 direction)
        {
            Initialize();
            Burst b = TakeBurst(false);
            if (b == null) return;
            b.Remaining = .69f;
            for (int i = 0; i < 6; i++)
            {
                Vector3 jet = Vector3.Lerp(direction, Vector3.up, i * .11f);
                Emit(b.Dust, at + direction * (i * .073f), jet * R(.84f, 1.62f), R(.43f, .66f),
                    R(.25f, .42f), new Color(.70f, .73f, .68f, .64f), R(0, 360));
            }
            for (int i = 0; i < 5; i++)
                Emit(b.Sparks, at, Direction(direction + Vector3.up * .27f, .35f) * R(1.6f, 4.6f),
                    R(.16f, .27f), .073f, new Color(1.68f, .65f, .18f), 0);
        }

        internal void EmitForkBurst(Vector3 at, float radius, bool vessel = false)
        {
            Initialize();
            Burst b = TakeBurst(true);
            b.Remaining = vessel ? 1.32f : 1.13f;
            Color copper = vessel ? new Color(1f, .44f, .19f, .94f) : new Color(1f, .72f, .33f, .93f);
            DeckWave(at, radius, copper, .145f, .31f);
            Imprint().Blast(at,radius,vessel);
            Vector3 contact = at + Vector3.up * (vessel ? .52f : .27f);
            Emit(b.Core, contact, Vector3.zero, .083f, vessel ? 1.53f : 1.52f, Hot(copper, 2.09f), 0);
            Emit(b.Core, contact + Vector3.up * (vessel ? .48f : .80f), Vector3.up * 1.8f,
                .10f, 1.28f, Hot(copper, 2.1f), R(0, 360));
            for (int i = 0; i < 24; i++)
            {
                float angle = (i + R(-.31f, .31f)) * Mathf.PI * 2 / 24;
                var ray = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float distance = GroundPressure.Clip(at + Vector3.up * .76f, ray, radius);
                if (distance < .24f) continue;
                Vector3 speed = ray * Mathf.Min(R(5.7f, 10f), distance * 3.4f);
                Emit(b.Sparks, contact, speed + Vector3.up * R(.62f, vessel ? 5.1f : 2.8f), R(.12f, .28f),
                    R(.068f, .119f), Hot(copper, R(1.16f, 1.78f)), 0);
                if (i % 2 != 0) continue;
                Emit(b.Shards, contact, speed * .67f + Vector3.up * R(1.9f, 4.1f), R(.46f, .87f),
                    R(.065f, .16f), new Color(.54f, .46f, .35f, 1), R(0, 360));
                Emit(b.Dust, at + ray * (distance * .21f) + Vector3.up * .37f, speed * .31f + Vector3.up * (vessel ? .62f : .34f),
                    R(.69f, vessel ? 1.23f : 1.05f), R(.78f, 1.23f), new Color(.58f, .52f, .45f, .63f), R(0, 360));
            }
            // A short axial jet rises after the ground hit; soot outlasts the incandescent grains.
            Vector3 vent = new Vector3(.29f,1f,-.13f).normalized;
            for (int i=0;i<5;i++)
            {
                var lift = contact+vent*(.12f+i*.12f);
                Emit(b.Core,lift,vent*(4.1f-i*.48f),.11f+i*.014f,1.16f-i*.13f,Hot(copper,1.62f-i*.08f),0);
                Emit(b.Dust,lift,vent*(2.9f-i*.23f),.48f+i*.07f,.76f+i*.09f,new Color(.38f,.32f,.29f,.56f),R(0,360));
            }
            Flash(contact + Vector3.up * .30f, copper, .13f, 3.6f, 5.10f);
        }

        internal void EmitPressStrike(Vector3 p, float radius, bool hot)
        {
            Initialize();
            Burst b = TakeBurst(true);
            if (b == null) return;
            b.Remaining = 1.52f;
            p.y = .20f;
            Color flare = hot ? new Color(1,.31f,.061f) : new Color(1f,.65f,.24f);
            Color dustTint = hot ? new Color(.58f,.41f,.28f,.58f) : new Color(.57f,.56f,.48f,.61f);
            var ground = new Vector3(p.x, 0, p.z);
            DeckWave(ground, radius, flare, hot ? .14f : .17f, hot ? .29f : .16f, GroundPressure.Form.Stamp);
            if (hot) Imprint().Blast(ground,radius,true);
            Emit(b.Core, p + Vector3.up * .18f, Vector3.zero, .062f, hot ? 1.28f : .94f, Hot(flare, 1.78f), 0);
            for (int i=0;i<16;i++)
            {
                float a=(i+R(-.20f,.20f))*Mathf.PI/8;
                Vector3 outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                float clearance = GroundPressure.Clip(ground + Vector3.up * .76f, outward, radius);
                if (clearance < .29f) continue;
                Vector3 edge = p + outward * Mathf.Min(1.21f, clearance * .37f);
                float envelope = Mathf.Clamp01(clearance / 1.8f);
                Emit(b.Dust,edge,outward*(R(2.5f,4.9f)*envelope)+Vector3.up*R(.25f,.9f),R(.57f,1.08f),R(.90f,1.39f),dustTint,R(0,360));
                if (i%2==0)
                    Emit(b.Shards,edge,(outward*envelope+Vector3.up*R(.48f,.90f))*R(4.4f,6.8f),R(.63f,1.13f),R(.21f,.44f),new Color(.54f,.58f,.56f,1),R(0,360));
                for (int k=0;k<2;k++)
                    Emit(b.Sparks,edge,Direction(outward+Vector3.up*R(.05f,.42f),.16f)*(R(7,hot?18:12)*envelope),
                        R(.23f,.53f),R(.13f,.22f),Hot(flare,R(1.2f,1.8f)),0);
                if (hot && i%2==0)
                    Emit(b.Sparks,edge+Vector3.up*.19f,outward*(R(3.2f,6.8f)*envelope)+Vector3.up*R(2.3f,4.1f),
                        R(.39f,.64f),R(.10f,.18f),Hot(flare,1.38f),0);
            }
            Flash(p+Vector3.up*.58f,flare,hot?.13f:.09f,hot?4.35f:3.2f,radius*1.65f);
        }

        public void EmitExplosion(Vector3 p, float radius, Color tint)
        {
            Initialize();
            Burst b = TakeBurst(true);
            if (b == null) return;
            b.Remaining = 1.5f;
            Color groundColor = tint; groundColor.a = .38f;
            Emit(b.Footprint, new Vector3(p.x, .081f, p.z), Vector3.zero, .25f, radius * 2, groundColor, R(0f, 360f));
            Emit(b.Core, p + Vector3.up * .23f, Vector3.up * .4f, .085f, Mathf.Min(1.4f, radius * .63f), Hot(tint, 2.05f), 0);
            for (int i = 0; i < 7; i++)
            {
                float angle = R(0, Mathf.PI * 2);
                Vector3 outward = new Vector3(Mathf.Cos(angle), R(.2f, .6f), Mathf.Sin(angle));
                Emit(b.Core, p + outward * radius * .23f, outward * radius * 1.04f, R(.10f, .19f),
                    Mathf.Min(1.48f, radius * R(.28f, .45f)), Hot(tint, 1.25f), R(0, 360));
            }
            for (int i = 0; i < 18; i++)
            {
                Vector3 d = Direction(Vector3.up, 3);
                Emit(b.Sparks, p + d * .15f, d * R(3, 7) * Mathf.Sqrt(radius), R(.18f, .42f), R(.08f, .13f), Hot(tint, R(1.1f, 1.8f)), 0);
            }
            for (int i = 0; i < 9; i++)
                Emit(b.Shards, p + Vector3.up * .15f, Direction(Vector3.up, 3) * R(2.1f, 4.8f) * Mathf.Sqrt(radius), R(.5f, 1.05f), R(.08f, .21f), new Color(.44f, .47f, .43f, 1), R(0, 360));
            for (int i = 0; i < 10; i++)
            {
                float angle = i * Mathf.PI * 2 / 10 + R(-.12f, .12f);
                Vector3 d = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Emit(b.Dust, p + d * radius * .2f + Vector3.up * .18f, d * radius * .55f + Vector3.up * .15f,
                    R(.65f, 1.2f), radius * R(.34f, .49f), new Color(.38f, .41f, .40f, R(.22f, .32f)), R(0, 360));
            }
            for (int i = 0; i < 3; i++)
                Emit(b.Dust, p + Vector3.up * .5f, Direction(Vector3.up, .5f) * .7f, R(.8f, 1.4f), radius * .65f, new Color(.25f, .28f, .29f, .29f), R(0, 360));
            Flash(p + Vector3.up * .7f, tint, .16f, 3.8f, radius * 3.2f);
        }

        public void EmitSteamStrip(float z)
        {
            Initialize();
            // A single pooled burst covers the whole grate. No per-nozzle emitters.
            var b = TakeBurst(false);
            if (b == null) return;
            b.Remaining = .76f;
            for (int i = -9; i <= 9; i++)
            {
                Vector3 nozzle = new Vector3(i*.93f, .18f, z);
                Vector3 jet = new Vector3(R(-.42f,.42f),R(1.75f,3.4f),R(-.47f,.47f));
                Emit(b.Dust, nozzle, jet, R(.52f,.73f),R(1.45f,2.2f),new Color(.91f,.98f,1f,.83f),R(0,360));
                Emit(b.Sparks, nozzle, jet*1.36f, .21f,.11f,new Color(1.16f,1.4f,1.5f,.7f),0);
            }
        }

        public void EmitVent(Vector3 p, Vector3 direction)
        {
            Initialize();
            Burst b = TakeBurst(false);
            if (b == null) return;
            b.Remaining = .95f;
            for (int i = 0; i < 5; i++)
                Emit(b.Dust, p + direction * i * .07f, Direction(direction + Vector3.up * .5f, .3f) * R(.4f, .8f), R(.45f, .9f), .25f + i * .045f, new Color(.65f, .71f, .72f, .20f), R(0, 360));
            for (int i = 0; i < 3; i++)
                Emit(b.Sparks, p, Direction(direction, .35f) * 1.2f, .13f, .05f, new Color(1.5f, .72f, .24f, 1), 0);
        }

        public void EmitBeam(Vector3 from, Vector3 to, Color tint, float duration, bool magnetic)
        {
            Initialize();
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 0.05f) return;
            Vector3 dir = d / len;
            Vector3 side = Vector3.Cross(dir, Vector3.up).normalized;
            if (side.sqrMagnitude < .01f) side = Vector3.right;

            // Layer 1: Crisp volumetric outer energy sheath (straight for lasers/vulcan, subtle crisp zig-zag only for electric/magnetic arcs)
            bool isArc = magnetic || (tint.b > tint.r * 1.15f && tint.b > 0.65f);
            BeamShot outer = TakeBeam();
            if (outer != null)
            {
                outer.Duration = duration;
                outer.Remaining = duration;
                outer.Color = tint;
                for (int i = 0; i < outer.Points.Length; i++)
                {
                    float t = i / (float)(outer.Points.Length - 1);
                    float envelope = Mathf.Sin(t * Mathf.PI);
                    float jitter = isArc ? (magnetic ? Mathf.Sin(t * Mathf.PI * 3f) * .09f : R(-.11f, .11f)) : 0f;
                    outer.Points[i] = Vector3.Lerp(from, to, t) + side * (jitter * envelope);
                }
                float outerWidth = isArc ? .26f : .22f;
                outer.Volume.Show(outer.Points, outer.Points.Length, outerWidth, new Color(tint.r, tint.g, tint.b, .78f));
            }

            // Layer 2: Thin colored inner core (never blown out to solid white wall!)
            BeamShot core = TakeBeam();
            if (core != null)
            {
                core.Duration = duration * 0.85f;
                core.Remaining = duration * 0.85f;
                Color innerTint = Color.Lerp(tint, Color.white, 0.35f);
                core.Color = innerTint;
                for (int i = 0; i < core.Points.Length; i++)
                {
                    float t = i / (float)(core.Points.Length - 1);
                    core.Points[i] = Vector3.Lerp(from, to, t);
                }
                core.Volume.Show(core.Points, core.Points.Length, .08f, new Color(innerTint.r, innerTint.g, innerTint.b, 0.92f));
            }

            // Layer 3: Muzzle flare + terminal impact sparks on real combat beams
            if (len > 1.6f && duration >= 0.08f)
            {
                EmitMuzzle(from, dir, tint, 0.65f);
                EmitImpact(to, -dir, tint, 0.55f);
            }
        }

        internal void EmitMeleeSweep(Vector3 origin, Vector3 direction, float reach, float halfAngle, bool heavy)
        {
            Initialize();
            if (cuttingEdge == null) cuttingEdge = StrikeRibbon.Create(transform);
            cuttingEdge.Play(origin, direction, reach, halfAngle, heavy);
        }

        Burst TakeBurst(bool important)
        {
            for (int i = 0; i < bursts.Count; i++)
            {
                if (bursts[i].Remaining > 0) continue;
                bursts[i].Root.SetActive(true);
                Play(bursts[i]);
                return bursts[i];
            }
            if (bursts.Count >= MaxBursts)
            {
                if (!important) return null;
                Burst earliest = bursts[0];
                for (int i = 1; i < bursts.Count; i++)
                    if (bursts[i].Remaining < earliest.Remaining) earliest = bursts[i];
                Stop(earliest);
                earliest.Root.SetActive(true);
                Play(earliest);
                return earliest;
            }
            Burst b = new Burst();
            b.Root = new GameObject("PooledMetalImpact_" + bursts.Count);
            b.Root.transform.SetParent(transform, false);
            b.Core = System(b.Root.transform, "Heat", glow, ParticleSystemRenderMode.Billboard, 16, 0, false);
            b.Footprint = System(b.Root.transform, "BlastFootprint", pressure, ParticleSystemRenderMode.HorizontalBillboard, 2, 0, false);
            var footprintSize = b.Footprint.sizeOverLifetime;
            footprintSize.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
                new Keyframe(0, .70f), new Keyframe(.30f, 1), new Keyframe(1, 1)));
            b.Sparks = System(b.Root.transform, "Sparks", spark, ParticleSystemRenderMode.Stretch, 32, .8f, false);
            b.Muzzle = System(b.Root.transform, "Muzzle", nozzle, ParticleSystemRenderMode.Stretch, 4, 0, false);
            b.Shards = System(b.Root.transform, "Metal", metal, ParticleSystemRenderMode.Mesh, 16, 1, false);
            ParticleSystemRenderer shardRenderer = b.Shards.GetComponent<ParticleSystemRenderer>();
            shardRenderer.mesh = debrisMesh;
            b.Dust = System(b.Root.transform, "Dust", dust, ParticleSystemRenderMode.Billboard, 20, 0, true);
            bursts.Add(b);
            Play(b);
            return b;
        }

        BeamShot TakeBeam()
        {
            for (int i = 0; i < beams.Count; i++)
            {
                if (beams[i].Remaining > 0) continue;
                return beams[i];
            }
            if (beams.Count >= MaxBeams) return null;
            BeamShot beam = new BeamShot();
            beam.Volume = new FoundrySpan(transform, "Ionized vapor");
            beams.Add(beam);
            return beam;
        }

        ParticleSystem System(Transform parent, string name, Material material, ParticleSystemRenderMode mode, int max, float gravity, bool smoke)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            ParticleSystem ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.startLifetime = 1;
            main.duration = 2;
            main.startSpeed = 0;
            main.gravityModifier = gravity;
            main.useUnscaledTime = false;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(smoke ? 0 : 1, 0), new GradientAlphaKey(1, smoke ? .12f : .08f), new GradientAlphaKey(.65f, .52f), new GradientAlphaKey(0, 1) });
            color.color = fade;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, smoke ? AnimationCurve.EaseInOut(0, .55f, 1, 1.7f) : AnimationCurve.EaseInOut(0, 1, 1, .15f));
            if (smoke)
            {
                var limit = ps.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.drag = .9f;
                limit.multiplyDragByParticleSize = false;
                limit.multiplyDragByParticleVelocity = true;
                var custom = ps.customData;
                custom.enabled = true;
                custom.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Vector);
                custom.SetVectorComponentCount(ParticleSystemCustomData.Custom1, 1);
                custom.SetVector(ParticleSystemCustomData.Custom1, 0,
                    new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, 1)));
            }
            if (mode == ParticleSystemRenderMode.Mesh)
            {
                var rotation = ps.rotationOverLifetime;
                rotation.enabled = true;
                rotation.separateAxes = true;
                rotation.x = 4.1f; rotation.y = 2.3f; rotation.z = 6.2f;
            }
            ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.renderMode = mode;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 1;
            r.sortMode = smoke ? ParticleSystemSortMode.Distance : ParticleSystemSortMode.None;
            if (mode == ParticleSystemRenderMode.Stretch)
            {
                r.velocityScale = .035f;
                r.lengthScale = .88f;
            }
            if (mode == ParticleSystemRenderMode.Mesh)
                r.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV });
            if (smoke)
                r.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position,
                    ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.Custom1X });
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 p, Vector3 velocity, float life, float size, Color color, float rotation)
        {
            var e = new ParticleSystem.EmitParams();
            e.position = p;
            e.velocity = velocity;
            e.startLifetime = life;
            e.startSize = size;
            e.startColor = color;
            e.rotation = rotation;
            // Stop/clear happens when returned to the pool, never between particles.
            ps.Emit(e, 1);
        }

        void Flash(Vector3 p, Color color, float duration, float intensity, float range)
        {
            LightFlash slot = null;
            for (int i = 0; i < lights.Count; i++) if (lights[i].Remaining <= 0) { slot = lights[i]; break; }
            if (slot == null && lights.Count < MaxLights)
            {
                slot = new LightFlash();
                GameObject g = new GameObject("ImpactLight_" + lights.Count);
                g.transform.SetParent(transform, false);
                slot.Light = g.AddComponent<Light>();
                slot.Light.type = LightType.Point;
                slot.Light.shadows = LightShadows.None;
                lights.Add(slot);
            }
            if (slot == null) return;
            slot.Light.transform.position = p;
            slot.Light.color = color;
            slot.Light.range = range;
            slot.Light.intensity = intensity;
            slot.Light.enabled = true;
            slot.Duration = slot.Remaining = duration;
            slot.Intensity = intensity;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < bursts.Count; i++)
            {
                Burst b = bursts[i];
                if (b.Remaining <= 0) continue;
                b.Remaining -= dt;
                if (b.Remaining <= 0) Stop(b);
            }
            for (int i = 0; i < beams.Count; i++)
            {
                BeamShot b = beams[i];
                if (b.Remaining <= 0) continue;
                b.Remaining -= dt;
                float t = Mathf.Clamp01(b.Remaining / b.Duration);
                b.Volume.Colorize(new Color(b.Color.r, b.Color.g, b.Color.b, .85f * t));
                if (b.Remaining <= 0) b.Volume.Hide();
            }
            for (int i = 0; i < lights.Count; i++)
            {
                LightFlash f = lights[i];
                if (f.Remaining <= 0) continue;
                f.Remaining -= dt;
                float t = Mathf.Clamp01(f.Remaining / f.Duration);
                f.Light.intensity = f.Intensity * t * t;
                if (f.Remaining <= 0) f.Light.enabled = false;
            }
        }

        static Color Hot(Color tint, float value)
        {
            Color c = Color.Lerp(tint, new Color(1, .96f, .86f), .38f) * value;
            c.a = 1;
            return c;
        }

        static void Stop(Burst b)
        {
            b.Core.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            b.Muzzle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            b.Footprint.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            b.Sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            b.Shards.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            b.Dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            b.Root.SetActive(false);
            b.Remaining = 0;
        }

        static void Play(Burst b)
        {
            b.Core.Play(false);
            b.Muzzle.Play(false);
            b.Footprint.Play(false);
            b.Sparks.Play(false);
            b.Shards.Play(false);
            b.Dust.Play(false);
        }

        public void Clear()
        {
            for (int i = 0; i < bursts.Count; i++) Stop(bursts[i]);
            for (int i = 0; i < beams.Count; i++) { beams[i].Remaining = 0; beams[i].Volume.Hide(); }
            if (wakeLight != null) { wakeLight.Clear(); wakeDust.Clear(); }
            for (int i = 0; i < lights.Count; i++) { lights[i].Remaining = 0; lights[i].Light.enabled = false; }
            foreach (GroundPressure wave in deckWaves) if (wave != null) wave.Hide();
            if (cuttingEdge != null) cuttingEdge.Hide();
            foreach (ArcImprint mark in imprints) if (mark != null) mark.Hide();
        }

        void OnDestroy()
        {
            if (imprintMaterial != null) Destroy(imprintMaterial);
            if (groundPressureMaterial != null) Destroy(groundPressureMaterial);
            if (glow != null) Destroy(glow);
            if (streak != null) Destroy(streak);
            if (dust != null) Destroy(dust);
            if (metal != null) Destroy(metal);
            if (pressure != null) Destroy(pressure);
            if (tether != null) Destroy(tether);
            if (spark != null) Destroy(spark);
            if (nozzle != null) Destroy(nozzle);
            if (debrisMesh != null) Destroy(debrisMesh);
        }

        static Mesh MakeDebrisMesh()
        {
            Mesh mesh = new Mesh { name = "Sheared flange" };
            Vector3[] edge =
            {
                new Vector3(-.56f, -.058f, -.19f), new Vector3(.18f, -.058f, -.35f),
                new Vector3(.57f, -.058f, -.07f), new Vector3(.33f, -.058f, .33f),
                new Vector3(-.32f, -.058f, .20f)
            };
            var vertices = new List<Vector3>();
            var faces = new List<int>();
            var uvs = new List<Vector2>();
            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                faces.Add(vertices.Count); faces.Add(vertices.Count + 1); faces.Add(vertices.Count + 2);
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                uvs.Add(new Vector2(a.x + .5f, a.z + .5f));
                uvs.Add(new Vector2(b.x + .5f, b.z + .5f));
                uvs.Add(new Vector2(c.x + .5f, c.z + .5f));
            }
            Vector3 Lift(Vector3 part) => part * .88f + Vector3.up * (.16f + part.z * .18f);
            for (int i = 0; i < edge.Length; i++)
            {
                Vector3 a = edge[i], b = edge[(i + 1) % edge.Length];
                Triangle(Vector3.down * .058f, a, b);
                Triangle(Vector3.up * .158f, Lift(b), Lift(a));
                Triangle(a, Lift(a), Lift(b));
                Triangle(a, Lift(b), b);
            }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(faces, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
