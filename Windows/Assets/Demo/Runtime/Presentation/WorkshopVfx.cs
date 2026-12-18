using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// High-craft URP HLSL shader + ParticleSystem + dynamic PointLight VFX controller
    /// for X (Drop Hammer), F (EMP Seismic Pulse), and R (Forklift Orbital Airdrop).
    /// </summary>
    internal sealed partial class WorkshopVfx : MonoBehaviour
    {
        private static WorkshopVfx instance;
        private static Shader waveShader;
        private static Shader texShader;
        private static Material sparkParticleMat;
        private static Material cloudParticleMat;
        private static Texture2D texVortex, texFireSmoke, texLightning, texAcidCrater, texFlareStar;

        private sealed class ActiveEffect
        {
            public GameObject Root;
            public Material Mat;
            public Light FlashLight;
            public float LightPeak;
            public float Age;
            public float Duration;
            public float Delay;
            public bool DestroyOnDone;
            public Stack<ActiveEffect> Pool;
        }

        private readonly List<ActiveEffect> active = new List<ActiveEffect>(24);
        private ParticleSystem sparkSystem;
        private ParticleSystem cloudSystem;

        private static readonly int PropColor = Shader.PropertyToID("_Color");
        private static readonly int PropCoreColor = Shader.PropertyToID("_CoreColor");
        private static readonly int PropProgress = Shader.PropertyToID("_Progress");
        private static readonly int PropIntensity = Shader.PropertyToID("_Intensity");
        private static readonly int PropMode = Shader.PropertyToID("_Mode");
        private static readonly int PropSpin = Shader.PropertyToID("_Spin");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            instance = null;
            waveShader = null;
            texShader = null;
            if (sparkParticleMat != null) Object.Destroy(sparkParticleMat);
            if (cloudParticleMat != null) Object.Destroy(cloudParticleMat);
            if (alphaSmokeMat != null) Object.Destroy(alphaSmokeMat);
            if (softCloudTex != null) Object.Destroy(softCloudTex);
            alphaSmokeMat = null;
            softCloudTex = null;
            sparkParticleMat = null;
            cloudParticleMat = null;
            texVortex = texFireSmoke = texLightning = texAcidCrater = texFlareStar = null;
        }

        private static Shader GetTexShader()
        {
            if (texShader == null)
            {
                texShader = Shader.Find("NightShift/WorkshopVfxTex")
                    ?? Resources.Load<Shader>("WorkshopVfxTex")
                    ?? Shader.Find("Sprites/Default");
            }
            return texShader;
        }

        private static void EnsureVfxTextures()
        {
            if (texVortex == null) texVortex = Resources.Load<Texture2D>("NightShift/VFX/Vfx_VortexSpiral");
            if (texFireSmoke == null) texFireSmoke = Resources.Load<Texture2D>("NightShift/VFX/Vfx_FireSmoke");
            if (texLightning == null) texLightning = Resources.Load<Texture2D>("NightShift/VFX/Vfx_LightningArc");
            if (texAcidCrater == null) texAcidCrater = Resources.Load<Texture2D>("NightShift/VFX/Vfx_AcidCrater");
            if (texFlareStar == null) texFlareStar = Resources.Load<Texture2D>("NightShift/VFX/Vfx_FlareStar");
        }

        private static WorkshopVfx Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("WorkshopVfxHost");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<WorkshopVfx>();
            instance.InitSparks();
            return instance;
        }

        private static Shader GetWaveShader()
        {
            if (waveShader == null)
            {
                waveShader = Shader.Find("NightShift/WorkshopSkillWave")
                    ?? Resources.Load<Shader>("WorkshopSkillWave")
                    ?? Shader.Find("Sprites/Default");
            }
            return waveShader;
        }

        private void InitSparks()
        {
            var go = new GameObject("VfxSparks");
            go.transform.SetParent(transform, false);
            sparkSystem = go.AddComponent<ParticleSystem>();
            sparkSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = sparkSystem.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = false;
            main.playOnAwake = false;
            var sparkEmission = sparkSystem.emission;
            sparkEmission.enabled = false;
            var sparkShape = sparkSystem.shape;
            sparkShape.enabled = false;
            main.maxParticles = 320;
            main.gravityModifier = 1.65f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 17f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.19f);

            var colOverLife = sparkSystem.colorOverLifetime;
            colOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, .92f, .81f), 0.45f), new GradientColorKey(new Color(.69f, .56f, .46f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.55f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var sizeOverLife = sparkSystem.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.velocityScale = 0.046f;
            psr.lengthScale = 1.72f;

            if (sparkParticleMat == null)
            {
                Shader s = Shader.Find("NightShift/VfxParticleAdditive") ?? Resources.Load<Shader>("VfxParticleAdditive") ?? Shader.Find("Sprites/Default");
                sparkParticleMat = new Material(s);
                sparkParticleMat.SetColor("_TintColor", Color.white);
                sparkParticleMat.mainTexture = BuildSoftSparkTex();
            }
            psr.sharedMaterial = sparkParticleMat;
        }

        private static Texture2D BuildSoftSparkTex()
        {
            const int sz = 32;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float ny = (y / (float)(sz - 1)) * 2f - 1f;
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x / (float)(sz - 1)) * 2f - 1f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(nx * nx + ny * ny));
                    float a = d * d;
                    px[y * sz + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private void EmitRadialSparks(Vector3 at, Color primary, Color core, int count, float speedScale,
            Vector3 heading = default, float arcDegrees = 360f)
        {
            if (sparkSystem == null) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                float ang = Mathf.Atan2(heading.z,heading.x) + Random.Range(-.5f,.5f) * arcDegrees * Mathf.Deg2Rad;
                float elev = Random.Range(0.22f, 0.92f);
                float spd = Random.Range(6.5f, 16.5f) * speedScale;
                Vector3 dir = new Vector3(Mathf.Cos(ang) * Mathf.Cos(elev), Mathf.Sin(elev), Mathf.Sin(ang) * Mathf.Cos(elev));
                ep.position = at + new Vector3(Mathf.Cos(ang) * 0.45f, 0.25f, Mathf.Sin(ang) * 0.45f);
                ep.velocity = dir * spd;
                ep.startColor = Color.Lerp(primary, core, Random.value);
                ep.startSize = Random.Range(0.08f, 0.18f);
                ep.startLifetime = Random.Range(0.28f, 0.68f);
                sparkSystem.Emit(ep, 1);
            }
        }

        // Each stamp owns one material. Keep simultaneous progress values independent, reuse them across rooms.
        private readonly Stack<ActiveEffect> waves = new Stack<ActiveEffect>(24);
        private readonly Stack<ActiveEffect> stamps = new Stack<ActiveEffect>(16);
        private int flashes;

        private ActiveEffect TakeStamp(Stack<ActiveEffect> pool, Shader shader)
        {
            if (pool.Count > 0) return pool.Pop();
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = pool == waves ? "Impact wave" : "Impact decal";
            var collider = go.GetComponent<Collider>();
            if (collider != null) { collider.enabled = false; Destroy(collider); }
            go.transform.SetParent(transform, false);
            var renderer = go.GetComponent<Renderer>();
            var mat = new Material(shader);
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return new ActiveEffect{ Root=go, Mat=mat, Pool=pool, DestroyOnDone=true };
        }

        private void ArmStamp(ActiveEffect fx, float duration, float delay, Color color, float peak, float range)
        {
            fx.Age = -delay;
            fx.Duration = duration;
            fx.Delay = delay;
            if (peak > .1f && flashes < (Application.isMobilePlatform ? 2 : 4))
            {
                if (fx.FlashLight == null)
                {
                    var lamp = new GameObject("Impact light");
                    lamp.transform.SetParent(fx.Root.transform, false);
                    lamp.transform.localPosition = new Vector3(0f, 0f, -1.35f);
                    fx.FlashLight = lamp.AddComponent<Light>();
                    fx.FlashLight.type = LightType.Point;
                    fx.FlashLight.shadows = LightShadows.None;
                }
                fx.FlashLight.color = color;
                fx.FlashLight.range = range;
                fx.FlashLight.enabled = true;
                fx.FlashLight.intensity = peak;
                fx.LightPeak = peak;
                flashes++;
            }
            fx.Root.SetActive(delay <= 0);
            active.Add(fx);
        }

        private void Retire(ActiveEffect fx)
        {
            if (fx.LightPeak > 0 && fx.Pool != null)
            {
                flashes--;
                fx.LightPeak = 0;
                if (fx.FlashLight != null) fx.FlashLight.enabled = false;
            }
            if (fx.Root != null) fx.Root.SetActive(false);
            if (fx.Pool != null && fx.Root != null && fx.Mat != null &&
                fx.Pool.Count < (fx.Pool == waves ? 24 : 16))
            {
                fx.Pool.Push(fx);
                return;
            }
            if (fx.DestroyOnDone && fx.Root != null) Destroy(fx.Root);
            if (fx.Mat != null) Destroy(fx.Mat);
        }

        internal static void ClearStage()
        {
            var v = instance;
            if (v == null) return;
            foreach (var fx in v.active) v.Retire(fx);
            v.active.Clear();
            foreach (var item in v.active3D)
            {
                if (item.Tf != null)
                {
                    item.Tf.gameObject.SetActive(false);
                    Destroy(item.Tf.gameObject);
                }
                if (item.Mat != null) Destroy(item.Mat);
            }
            v.active3D.Clear();
            if (v.smokeSystem != null) v.smokeSystem.Clear(true);
            if (v.sparkSystem != null) v.sparkSystem.Clear(true);
            if (v.cloudSystem != null) v.cloudSystem.Clear(true);
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            ClearStage();
            foreach (var item in waves) if (item.Mat != null) Destroy(item.Mat);
            foreach (var item in stamps) if (item.Mat != null) Destroy(item.Mat);
            instance = null;
        }

        private Material SpawnFloorQuad(Vector3 pos, float diameter, int mode, Color primary, Color core, float intensity, float duration, float delay = 0f, float lightPeak = 0f, float lightRange = 12f)
        {
            var fx = TakeStamp(waves, GetWaveShader());
            var go = fx.Root;
            go.transform.position = new Vector3(pos.x, pos.y + 0.055f + mode * 0.008f, pos.z);
            go.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            go.transform.localScale = new Vector3(diameter, diameter, 1f);

            var mat = fx.Mat;
            mat.SetColor(PropColor, primary);
            mat.SetColor(PropCoreColor, core);
            mat.SetFloat(PropProgress, 0f);
            mat.SetFloat(PropIntensity, intensity);
            mat.SetFloat(PropMode, mode);

            ArmStamp(fx, duration, delay, Color.Lerp(primary, core, .35f), lightPeak, lightRange);
            return mat;
        }

        private void SpawnVerticalBeam(Vector3 pos, float width, float height, Color primary, Color core, float intensity, float duration)
        {
            var root = new GameObject("SkillBeamPillar");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;

            var mat = new Material(GetWaveShader());
            mat.SetColor(PropColor, primary);
            mat.SetColor(PropCoreColor, core);
            mat.SetFloat(PropProgress, 0f);
            mat.SetFloat(PropIntensity, intensity);
            mat.SetFloat(PropMode, 1f);

            // Crossed dual quads for clean 360-degree volumetric beam look
            for (int i = 0; i < 2; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(root.transform, false);
                q.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
                q.transform.localRotation = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                q.transform.localScale = new Vector3(width, height, 1f);
                var r = q.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            active.Add(new ActiveEffect
            {
                Root = root,
                Mat = mat,
                Age = 0f,
                Duration = duration,
                DestroyOnDone = true
            });
        }

        // Secondary explosions: a short, coloured envelope and low rolling smoke.
        // The physical X press has its own die, exhaust jets and impact mesh.
        internal static void PlayDropHammerBlast(Vector3 at, float radius, bool second)
        {
            var v = Ensure();
            EnsureVfxTextures();
            Color fire = new Color(1f,.29f,.026f);
            Color copper = new Color(1f,.61f,.14f);
            float spread = Mathf.Min(radius * .37f, 1.86f);
            at.y = .04f;
            v.SpawnFloorQuad(at, radius * 2f, 0, fire, copper, second ? .82f : .57f,
                second ? .36f : .26f, 0f, second ? 6.5f : 3.2f, Mathf.Min(9f,radius * 1.6f));
            if (texFireSmoke != null)
                v.SpawnTexturedFloorQuad(at, radius * 1.47f, texFireSmoke, fire, copper, .89f,.49f,.42f);
            v.EmitFireClouds(at, spread, fire, copper, second ? 13 : 7, second ? 1.09f : .79f);
            v.EmitRadialSparks(at, fire, copper, second ? 41 : 23, second ? .94f : .63f);
        }

        /// <summary>
        /// F-Skill (EMP Seismic Pulse) spectacular HDR electromagnetic wave + vertical discharge + electric sparks.
        /// </summary>
        internal static void PlayEmpSeismicWave(Vector3 at, float radius)
        {
            var v = Ensure();
            Color cyan = new Color(0.14f, 0.86f, 0.96f, 1f);
            Color whiteCyan = new Color(.27f,.91f,1f);
            // One edge at the actual radius. Chained hits should not blanket four targets in white.
            bool local = radius <= 3.5f;
            v.SpawnFloorQuad(at, 2*radius, 0, cyan, whiteCyan, local ? .48f : .79f,
                local ? .26f : .43f, 0f, local ? 0 : 6f, Mathf.Min(radius*1.5f, 12f));
            if (!local) v.SpawnVerticalBeam(at, .98f, 3.65f, cyan, whiteCyan, .63f, .21f);
            v.EmitRadialSparks(at, cyan, whiteCyan, local ? 14 : 36, local ? .48f : .86f);
        }

        /// <summary>
        /// R-Skill (Forklift Orbital Airdrop) holographic tactical beacon & orbital beam.
        /// </summary>
        internal static GameObject CreateAirdropBeacon(Vector3 at, out Material reticleMat, out Material beamMat)
        {
            Ensure();
            var root = new GameObject("HolographicAirdropBeacon");
            root.transform.position = at;

            Color teal = new Color(0.16f, 0.88f, 0.86f, 1f);
            Color amber = new Color(1.0f, 0.72f, 0.24f, 1f);

            // Ground tactical holographic reticle (Mode 2)
            var ret = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(ret.GetComponent<Collider>());
            ret.transform.SetParent(root.transform, false);
            ret.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            ret.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ret.transform.localScale = new Vector3(6.8f, 6.8f, 1f);
            reticleMat = new Material(GetWaveShader());
            reticleMat.SetColor(PropColor, teal);
            reticleMat.SetColor(PropCoreColor, amber);
            reticleMat.SetFloat(PropProgress, 0f);
            reticleMat.SetFloat(PropIntensity, 2.6f);
            reticleMat.SetFloat(PropMode, 2f);
            var rr = ret.GetComponent<Renderer>();
            rr.sharedMaterial = reticleMat;
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Crossed orbital drop laser pillar (Mode 1)
            beamMat = new Material(GetWaveShader());
            beamMat.SetColor(PropColor, teal);
            beamMat.SetColor(PropCoreColor, new Color(0.86f, 1f, 0.98f, 1f));
            beamMat.SetFloat(PropProgress, 0f);
            beamMat.SetFloat(PropIntensity, 2.2f);
            beamMat.SetFloat(PropMode, 1f);
            for (int i = 0; i < 2; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(root.transform, false);
                b.transform.localPosition = new Vector3(0f, 11f, 0f);
                b.transform.localRotation = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                b.transform.localScale = new Vector3(1.8f, 22f, 1f);
                var br = b.GetComponent<Renderer>();
                br.sharedMaterial = beamMat;
                br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }

        /// <summary>
        /// R-Skill (Forklift Orbital Airdrop) cataclysmic touchdown blast.
        /// </summary>
        internal static void PlayForkliftTouchdown(Vector3 at, float radius, bool emp, bool industrial=false)
        {
            var v = Ensure();
            Color primary = emp ? new Color(0.14f, 0.88f, 0.98f, 1f) : new Color(1.0f, 0.44f, 0.10f, 1f);
            Color core = emp ? new Color(0.86f, 1.0f, 1.0f, 1f) : new Color(1.0f, 0.94f, 0.72f, 1f);
            float d = radius * 2.04f;

            if(!industrial)v.SpawnFloorQuad(at, d, 0, primary, Color.Lerp(primary,core,.23f), .86f, .46f, 0f, 7f, radius * 1.4f);
            if(!industrial) v.SpawnVerticalBeam(at, 2.6f, 8f, primary, core, .85f, .24f);
            EnsureVfxTextures();
            v.SpawnTexturedFloorQuad(at, radius * 2.1f, texVortex, primary, core, industrial?.78f:2.6f, 0.65f, 4.8f);
            v.EmitFireClouds(at, radius * .37f, primary, core, 13, .95f);
            v.EmitRadialSparks(at, primary, core, 85, 1.35f);
        }

        private void InitCloudParticles()
        {
            EnsureVfxTextures();
            var go = new GameObject("VfxFireClouds");
            go.transform.SetParent(transform, false);
            cloudSystem = go.AddComponent<ParticleSystem>();
            cloudSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = cloudSystem.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = false;
            main.playOnAwake = false;
            var cloudEmission = cloudSystem.emission;
            cloudEmission.enabled = false;
            var cloudShape = cloudSystem.shape;
            cloudShape.enabled = false;
            main.maxParticles = 240;
            main.gravityModifier = -0.35f; // Rises organically like fiery smoke / caustic mist!
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 4.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var rot = cloudSystem.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);

            var sizeLife = cloudSystem.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.55f, 1f, 1.55f));

            var colLife = cloudSystem.colorOverLifetime;
            colLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 0.55f), new GradientColorKey(new Color(0.25f, 0.25f, 0.25f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.88f, 0.16f), new GradientAlphaKey(0f, 1f) }
            );
            colLife.color = g;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            if (cloudParticleMat == null)
            {
                Shader s = Shader.Find("NightShift/VfxParticleAdditive") ?? Resources.Load<Shader>("VfxParticleAdditive") ?? Shader.Find("Sprites/Default");
                cloudParticleMat = new Material(s);
                cloudParticleMat.SetColor("_TintColor", Color.white);
                cloudParticleMat.mainTexture = BuildRadialSoftTexture(128, 2.0f, true);
            }
            pr.sharedMaterial = cloudParticleMat;
        }

        private void EmitFireClouds(Vector3 at, float spreadRadius, Color colorA, Color colorB, int count, float sizeScale = 1f)
        {
            if (cloudSystem == null) InitCloudParticles();
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector2 r = Random.insideUnitCircle * spreadRadius;
                ep.position = at + new Vector3(r.x, Random.Range(0.25f, 1.1f), r.y);
                Vector3 outDir = new Vector3(r.x, Random.Range(0.6f, 2.2f), r.y).normalized;
                ep.velocity = outDir * Random.Range(1.6f, 5.2f);
                ep.startColor = Color.Lerp(colorA, colorB, Random.value);
                ep.startSize = Random.Range(1.1f, 2.4f) * sizeScale;
                ep.startLifetime = Random.Range(0.45f, 0.95f);
                cloudSystem.Emit(ep, 1);
            }
        }

        private void SpawnTexturedFloorQuad(Vector3 at, float diameter, Texture2D tex, Color color, Color core,
            float intensity, float duration, float spin = 0f, float delay = 0f, float lightPeak = 0f, float lightRange = 12f)
        {
            var fx = TakeStamp(stamps, GetTexShader());
            var quad = fx.Root;
            quad.transform.position = new Vector3(at.x, 0.08f, at.z);
            quad.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);
            quad.transform.localScale = new Vector3(diameter, diameter, 1f);

            var mat = fx.Mat;
            mat.SetTexture("_MainTex", tex);
            mat.SetColor(PropColor, color);
            mat.SetColor(PropCoreColor, core);
            mat.SetFloat(PropProgress, 0f);
            mat.SetFloat(PropIntensity, Mathf.Min(1.36f,intensity));
            mat.SetFloat(PropSpin, spin);

            ArmStamp(fx, duration, delay, color, Mathf.Min(10f, lightPeak), Mathf.Min(12f, lightRange));
        }

        private void SpawnLightningPillar(Vector3 at, float width, float height, Color color, Color core, float intensity, float duration, float delay = 0f)
        {
            EnsureVfxTextures();
            var root = new GameObject("VfxLightningPillar");
            root.transform.position = at;
            var mat = new Material(GetTexShader());
            if (texLightning != null) mat.SetTexture("_MainTex", texLightning);
            mat.SetColor(PropColor, color);
            mat.SetColor(PropCoreColor, core);
            mat.SetFloat(PropProgress, 0f);
            mat.SetFloat(PropIntensity, Mathf.Min(1.68f,intensity));
            mat.SetFloat(PropSpin, 0f);

            for (int i = 0; i < 2; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(root.transform, false);
                q.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
                q.transform.localRotation = Quaternion.Euler(0f, 35f + i * 90f, 0f);
                q.transform.localScale = new Vector3(width, height, 1f);
                var r = q.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            if (delay > 0f) root.SetActive(false);
            active.Add(new ActiveEffect { Root = root, Mat = mat, Age = -delay, Duration = duration, Delay = delay, DestroyOnDone = true });
        }

        /// <summary>
        /// Parameterized 8-School Boss Signature Nova (each school uses distinct texture, spin, lightning/cloud recipe!).
        /// </summary>
        internal static void PlayBossSchoolNova(Vector3 at, float radius, BossStageProfile prof)
        {
            var v = Ensure();
            EnsureVfxTextures();
            Texture2D mainTex = prof.School switch
            {
                0 or 5 or 7 => texVortex,
                1 or 2 or 6 => texFlareStar,
                3 => texAcidCrater,
                _ => texFireSmoke
            };
            float spin = prof.School is 0 or 5 or 7 ? 6.0f : (prof.School is 1 or 2 ? -4.2f : 1.5f);
            v.SpawnTexturedFloorQuad(at, radius * 2.35f, mainTex, prof.Primary, prof.Core, 2.9f, 0.68f, spin, 0f, 20f, radius * 3.0f);
            if (prof.School is 1 or 5)
            {
                v.SpawnLightningPillar(at, radius * 0.9f, 15f, prof.Primary, prof.Core, 3.2f, 0.36f);
            }
            v.SpawnSchool3DAccent(at, radius, prof, intense: false);
            v.EmitRadialSparks(at, prof.Primary, prof.Secondary, 32, 1.05f);
        }

        internal static void PlayBossSchoolStrike(Vector3 at, float radius, BossStageProfile prof, bool isLightning)
        {
            var v = Ensure();
            EnsureVfxTextures();
            v.SpawnSchool3DAccent(at, radius, prof, intense: false);
            if (isLightning || prof.School is 1 or 5)
            {
                v.SpawnLightningPillar(at, radius * 1.45f, 18.5f, prof.Primary, prof.Core, 3.6f, 0.44f);
            }
            v.EmitRadialSparks(at, prof.Primary, prof.Core, 26, 1.0f);
        }

        internal static void PlayBossSchoolSupernova(Vector3 at, float radius, BossStageProfile prof)
        {
            var v = Ensure();
            EnsureVfxTextures();
            v.SpawnSchool3DAccent(at, radius, prof, intense: true);
            v.EmitFireClouds(at, radius * 0.45f, prof.Primary, prof.Secondary, 12, 1.15f);
            v.EmitRadialSparks(at, prof.Primary, prof.Secondary, 95, 1.65f);
        }

        /// <summary>
        /// Crisp pulsing ground danger-zone telegraph ring before Boss Ultimates impact!
        /// </summary>
        internal static void PlayBossTelegraph(Vector3 at, float radius, float duration, Color color)
        {
            var v = Ensure();
            v.SpawnFloorQuad(at, radius * 2.05f, 2, color, new Color(1f, 0.92f, 0.85f, 1f), 2.4f, duration);
        }

        /// <summary>
        /// Single jagged forked orbital lightning strike with impact flare & smoke puff.
        /// </summary>
        internal static void PlayOrbitalLightningStrike(Vector3 at, float radius)
        {
            var v = Ensure();
            EnsureVfxTextures();
            Color cyanMag = new Color(0.76f, 0.22f, 1.0f, 1f);
            Color whiteCore = new Color(0.95f, 0.92f, 1.0f, 1f);
            v.SpawnLightningPillar(at, radius * 1.45f, 18.5f, cyanMag, whiteCore, 3.6f, 0.42f);
            v.SpawnTexturedFloorQuad(at, radius * 2.2f, texFlareStar, cyanMag, whiteCore, 3.0f, 0.36f, 3.5f, 0f, 18f, radius * 3.0f);
            v.EmitFireClouds(at, radius * 0.35f, cyanMag, whiteCore, 10, 0.95f);
            v.EmitRadialSparks(at, cyanMag, whiteCore, 24, 1.0f);
        }

        /// <summary>
        /// Boss Phase 3 Cataclysmic Supernova Meltdown Detonation!
        /// </summary>
        internal static void PlayBossSupernovaDetonation(Vector3 at, float radius)
        {
            var v = Ensure();
            EnsureVfxTextures();
            Color crimson = new Color(1.0f, 0.12f, 0.22f, 1f);
            Color gold = new Color(1.0f, 0.72f, 0.18f, 1f);
            Color whiteHot = new Color(1.0f, 0.96f, 0.92f, 1f);
            v.SpawnTexturedFloorQuad(at, radius * 2.2f, texVortex, crimson, whiteHot, 4.2f, 1.15f, 8.0f, 0f, 45f, radius * 3.5f);
            v.SpawnTexturedFloorQuad(at, radius * 1.85f, texFlareStar, gold, whiteHot, 3.8f, 0.55f, -5.0f);
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f * Mathf.Deg2Rad;
                Vector3 p = at + new Vector3(Mathf.Sin(ang) * radius * 0.48f, 0f, Mathf.Cos(ang) * radius * 0.48f);
                v.SpawnLightningPillar(p, 4.2f, 22f, crimson, whiteHot, 3.8f, 0.55f, i * 0.03f);
            }
            v.EmitFireClouds(at, radius * 0.65f, crimson, gold, 48, 1.85f);
            v.EmitRadialSparks(at, crimson, gold, 110, 1.65f);
        }

        /// <summary>
        /// Boss Signature VFX #1: Swirling Textured Crimson-Violet Plasma Vortex + Volumetric Fireball Cloud + Flare Star.
        /// </summary>
        internal static void PlayBossCrimsonNova(Vector3 at, float radius)
        {
            var v = Ensure();
            EnsureVfxTextures();
            Color crimson = new Color(0.98f, 0.12f, 0.30f, 1f);
            Color violet = new Color(0.76f, 0.16f, 1.0f, 1f);
            Color core = new Color(1.0f, 0.86f, 0.92f, 1f);
            v.SpawnTexturedFloorQuad(at, radius * 2.4f, texVortex, crimson, core, 2.8f, 0.65f, 5.2f, 0f, 20f, radius * 3.0f);
            v.SpawnTexturedFloorQuad(at, radius * 1.55f, texFlareStar, violet, core, 2.6f, 0.36f, -2.5f);
            v.EmitFireClouds(at, radius * 0.42f, crimson, violet, 18, 1.15f);
            v.EmitRadialSparks(at, crimson, violet, 42, 1.05f);
        }

        /// <summary>
        /// Boss Signature VFX #2: Textured Bubbling Toxic-Slag Hazard Pool + Rising Caustic Vapor Plume.
        /// </summary>
        internal static void PlayBossAcidSlagRain(Vector3 at, float radius)
        {
            var v = Ensure();
            EnsureVfxTextures();
            Color toxic = new Color(0.68f, 0.98f, 0.14f, 1f);
            Color molten = new Color(1.0f, 0.42f, 0.08f, 1f);
            v.SpawnTexturedFloorQuad(at, radius * 2.15f, texAcidCrater, toxic, molten, 2.2f, 2.4f, 0.65f, 0f, 14f, radius * 2.4f);
            v.EmitFireClouds(at, radius * 0.48f, toxic, molten, 14, 1.05f);
            v.EmitRadialSparks(at, toxic, molten, 26, 0.88f);
        }

        /// <summary>
        /// Boss Signature VFX #3: Cataclysmic Phase-Shift Meltdown (Textured Vortex + 4 Forked Lightning Pillars + Billowing Fireball Cloud).
        /// </summary>
        internal static void PlayBossPhaseShatter(Vector3 at, float radius)
        {
            var v = Ensure();
            EnsureVfxTextures();
            Color crimson = new Color(1.0f, 0.10f, 0.24f, 1f);
            Color magenta = new Color(0.92f, 0.18f, 0.92f, 1f);
            Color whiteHot = new Color(1.0f, 0.94f, 0.98f, 1f);
            v.SpawnTexturedFloorQuad(at, radius * 2.6f, texVortex, crimson, whiteHot, 3.4f, 0.88f, 6.5f, 0f, 32f, radius * 3.8f);
            v.SpawnTexturedFloorQuad(at, radius * 1.9f, texFlareStar, magenta, whiteHot, 3.2f, 0.45f, -4.0f);
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f * Mathf.Deg2Rad;
                Vector3 boltPos = at + new Vector3(Mathf.Sin(ang) * radius * 0.42f, 0f, Mathf.Cos(ang) * radius * 0.42f);
                v.SpawnLightningPillar(boltPos, 3.4f, 15.5f, magenta, whiteHot, 3.2f, 0.46f, i * 0.04f);
            }
            v.EmitFireClouds(at, radius * 0.55f, crimson, magenta, 34, 1.55f);
            v.EmitRadialSparks(at, crimson, magenta, 85, 1.45f);
        }

        // Keep the point of impact readable even during a multi-kill. Reserve floor
        // flashes for large machines, and carry the impulse through the exit side.
        internal static void PlayKillShatter(Vector3 at, Vector3 blastDir, bool heavy)
        {
            var v = Ensure();
            Color primary = heavy ? new Color(1f,.27f,.038f) : new Color(1f,.53f,.14f);
            Color core = new Color(1f,.83f,.48f);
            blastDir.y = 0f;
            if (blastDir.sqrMagnitude < .01f) blastDir = Vector3.forward;
            blastDir.Normalize();
            if (heavy)
            {
                EnsureVfxTextures();
                if (texFireSmoke != null)
                    v.SpawnTexturedFloorQuad(at,3.38f,texFireSmoke,primary,core,.94f,.39f,.31f,0,3.6f,4.1f);
            }
            v.EmitRadialSparks(at + blastDir * .19f, primary,core,heavy ? 29 : 14,
                heavy ? .96f : .63f,blastDir,heavy ? 153f : 84f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Tick3DElements(dt);

            for (int i = active.Count - 1; i >= 0; i--)
            {
                ActiveEffect fx = active[i];
                fx.Age += dt;
                if (fx.Age < 0f) continue;

                if (fx.Root != null && !fx.Root.activeSelf)
                    fx.Root.SetActive(true);

                float t = Mathf.Clamp01(fx.Age / Mathf.Max(0.01f, fx.Duration));
                if (fx.Mat != null)
                {
                    fx.Mat.SetFloat(PropProgress, t);
                }
                if (fx.FlashLight != null)
                {
                    fx.FlashLight.intensity = fx.LightPeak * (1f - t) * (1f - t);
                }

                if (fx.Age >= fx.Duration)
                {
                    Retire(fx);
                    int last = active.Count-1;
                    active[i] = active[last];
                    active.RemoveAt(last);
                }
            }
        }
    }
}
