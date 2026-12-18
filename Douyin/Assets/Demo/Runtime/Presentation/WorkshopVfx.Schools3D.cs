using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// AAA Sculpted 3D Skill VFX Engine powered by BossSkillArt.shader (Fresnel Rim + Scrolling Veins + Dissolve):
    /// ZERO flat Unity primitives, ZERO generic colored smoke spam!
    /// </summary>
    internal sealed partial class WorkshopVfx
    {
        private enum Motion3D
        {
            SpireErupt,
            SlashWaveOut,
            ExpandingTorus,
            HelixTornado,
            GyroTorus,
            SpearPlunge,
            ExpandingDome
        }

        private sealed class Active3D
        {
            public Transform Tf;
            public Material Mat;
            public Motion3D Mode;
            public Vector3 StartPos;
            public Vector3 Dir;
            public Vector3 BaseScale;
            public Vector3 SpinEuler;
            public float Age;
            public float Duration;
        }

        private readonly List<Active3D> active3D = new List<Active3D>(128);
        private static Shader bossArtShader;
        private static readonly Dictionary<string, GameObject> vfxMeshCache = new Dictionary<string, GameObject>();
        private static readonly int PropFresnelPow = Shader.PropertyToID("_FresnelPow");
        private static readonly int PropScrollSpeed = Shader.PropertyToID("_ScrollSpeed");

        private static Shader GetBossArtShader()
        {
            if (bossArtShader == null)
                bossArtShader = Shader.Find("NightShift/BossSkillArt") ?? Resources.Load<Shader>("BossSkillArt") ?? Shader.Find("Sprites/Default");
            return bossArtShader;
        }

        private static GameObject GetVfxMeshPrefab(string name)
        {
            if (vfxMeshCache.TryGetValue(name, out var cached) && cached != null) return cached;
            var loaded = Resources.Load<GameObject>("NightShift/VFX/Meshes/" + name);
            vfxMeshCache[name] = loaded;
            return loaded;
        }

        private static Material MakeSkillArtMat(Color outer, Color core, float intensity = 2.9f, float fresnel = 2.0f, float scroll = 4.0f)
        {
            var m = new Material(GetBossArtShader());
            m.SetColor(PropColor, outer);
            m.SetColor(PropCoreColor, core);
            m.SetFloat(PropProgress, 0f);
            m.SetFloat(PropIntensity, intensity);
            m.SetFloat(PropFresnelPow, fresnel);
            m.SetFloat(PropScrollSpeed, scroll);
            return m;
        }

        private Transform SpawnSculptedVfx(string meshName, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            GameObject prefab = GetVfxMeshPrefab(meshName);
            GameObject go = prefab != null ? Object.Instantiate(prefab) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return go.transform;
        }

        private void SpawnSchool3DAccent(Vector3 at, float radius, BossStageProfile prof, bool intense)
        {
            at.y = 0.06f;
            // High-contrast focal ground anchor + zero-plastic dark-smoke & stretched-spark particle burst!
            SpawnTexturedFloorQuad(at, radius * (intense ? 1.55f : 1.15f), texFlareStar, prof.Primary, prof.Core, intense ? 3.0f : 2.2f, intense ? 0.85f : 0.55f, 0.35f);
            Color smoke = Color.Lerp(new Color(0.10f, 0.09f, 0.10f), prof.Primary * 0.25f, 0.35f);
            PlayZeroPlasticBurst(at + Vector3.up * 0.25f, Vector3.up, Mathf.Clamp(radius * (intense ? 1.0f : 0.72f), 2.5f, 10f), prof.Primary, prof.Core, smoke, false);
            switch (prof.School)
            {
                case 0: // MOLTEN FORGE (EXCLUSIVE): Volcanic Caldera Crown + Erupting Jagged Lava Spires!
                {
                    var cMat = MakeSkillArtMat(prof.Primary, prof.Core, 3.4f, 1.7f, 5.2f);
                    var cTf = SpawnSculptedVfx("VfxMesh_MoltenFissureCrown", at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * (radius * (intense ? 0.58f : 0.42f)), cMat);
                    active3D.Add(new Active3D { Tf = cTf, Mat = cMat, Mode = Motion3D.SpireErupt, StartPos = at, BaseScale = cTf.localScale, Duration = intense ? 1.25f : 0.85f });
                    int spikes = intense ? 8 : 5;
                    for (int i = 0; i < spikes; i++)
                    {
                        float a = i * (Mathf.PI * 2f / spikes) + Random.Range(-0.15f, 0.15f);
                        Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                        Vector3 p = at + dir * Random.Range(radius * 0.40f, radius * 0.82f);
                        var mat = MakeSkillArtMat(prof.Primary, prof.Core, 3.2f, 1.8f, 4.5f);
                        float sc = Random.Range(0.75f, intense ? 1.35f : 1.0f);
                        var tf = SpawnSculptedVfx("VfxMesh_LavaCraterSpike", p, Quaternion.LookRotation(dir) * Quaternion.Euler(14f, 0f, 0f), Vector3.one * sc, mat);
                        active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.SpireErupt, StartPos = p, BaseScale = tf.localScale, Duration = intense ? 1.15f : 0.80f });
                    }
                    break;
                }
                case 1: // HIGH-VOLTAGE ARC (EXCLUSIVE): 6-Pillar Tesla Coil Cage + Double-Helix Plasma Tornado!
                {
                    var cageMat = MakeSkillArtMat(prof.Secondary, prof.Core, 3.5f, 1.5f, 8.0f);
                    var cageTf = SpawnSculptedVfx("VfxMesh_TeslaCoilCage", at, Quaternion.Euler(0f, Random.Range(0f, 60f), 0f), Vector3.one * (radius * (intense ? 0.52f : 0.36f)), cageMat);
                    active3D.Add(new Active3D { Tf = cageTf, Mat = cageMat, Mode = Motion3D.HelixTornado, StartPos = at, BaseScale = cageTf.localScale, SpinEuler = new Vector3(0f, 220f, 0f), Duration = intense ? 1.2f : 0.82f });
                    var hMat = MakeSkillArtMat(prof.Primary, prof.Core, 3.5f, 1.5f, 7.5f);
                    var hTf = SpawnSculptedVfx("VfxMesh_LightningHelix", at, Quaternion.identity, Vector3.one * (intense ? 2.0f : 1.3f), hMat);
                    active3D.Add(new Active3D { Tf = hTf, Mat = hMat, Mode = Motion3D.HelixTornado, StartPos = at, BaseScale = hTf.localScale, SpinEuler = new Vector3(0f, -540f, 0f), Duration = intense ? 1.15f : 0.78f });
                    int bolts = intense ? 6 : 3;
                    for (int i = 0; i < bolts; i++)
                    {
                        float a = i * (Mathf.PI * 2f / bolts);
                        Vector3 p = at + new Vector3(Mathf.Sin(a) * radius * 0.55f, 0f, Mathf.Cos(a) * radius * 0.55f);
                        SpawnLightningPillar(p, 2.8f, 17f, prof.Primary, prof.Core, 3.6f, 0.45f, i * 0.04f);
                    }
                    break;
                }
                case 2: // CRYO COOLANT (EXCLUSIVE): 8-Pointed Razor Glacier Starburst + Glacial Ice Crystals!
                {
                    var starMat = MakeSkillArtMat(prof.Primary, prof.Core, 3.3f, 2.2f, 3.5f);
                    var starTf = SpawnSculptedVfx("VfxMesh_CryoGlacierStar", at, Quaternion.Euler(0f, Random.Range(0f, 45f), 0f), Vector3.one * (radius * (intense ? 0.55f : 0.38f)), starMat);
                    active3D.Add(new Active3D { Tf = starTf, Mat = starMat, Mode = Motion3D.ExpandingDome, StartPos = at, BaseScale = starTf.localScale * 1.45f, Duration = intense ? 1.15f : 0.78f });
                    int clusters = intense ? 8 : 5;
                    for (int i = 0; i < clusters; i++)
                    {
                        float a = i * (Mathf.PI * 2f / clusters);
                        Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                        Vector3 p = at + dir * (radius * 0.58f);
                        var mat = MakeSkillArtMat(prof.Primary, prof.Core, 3.0f, 2.4f, 2.8f);
                        float sc = intense ? 1.40f : 0.95f;
                        var tf = SpawnSculptedVfx("VfxMesh_IceCrystal", p, Quaternion.LookRotation(dir) * Quaternion.Euler(16f, 0f, 0f), Vector3.one * sc, mat);
                        active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.SpireErupt, StartPos = p, BaseScale = tf.localScale, Duration = intense ? 1.35f : 0.90f });
                    }
                    break;
                }
                case 3: // CAUSTIC ACID (EXCLUSIVE): Erupting Corrosive Geyser Plume + Bubbling Toxic Floor Crater!
                {
                    SpawnTexturedFloorQuad(at, radius * 2.1f, texAcidCrater, prof.Primary, prof.Secondary, 2.4f, 2.2f, 0.5f);
                    int plumes = intense ? 4 : 2;
                    for (int i = 0; i < plumes; i++)
                    {
                        float a = i * (Mathf.PI * 2f / plumes);
                        Vector3 p = i == 0 ? at : at + new Vector3(Mathf.Sin(a) * radius * 0.45f, 0f, Mathf.Cos(a) * radius * 0.45f);
                        var gMat = MakeSkillArtMat(prof.Primary, prof.Core, 3.2f, 1.7f, 5.5f);
                        var gTf = SpawnSculptedVfx("VfxMesh_AcidGeyserPlume", p, Quaternion.Euler(0f, i * 75f, 0f), Vector3.one * (intense ? 1.6f : 1.15f), gMat);
                        active3D.Add(new Active3D { Tf = gTf, Mat = gMat, Mode = Motion3D.SpireErupt, StartPos = p, BaseScale = gTf.localScale, Duration = 0.95f + i * 0.12f });
                    }
                    break;
                }
                case 4: // SUPERHEATED STEAM (EXCLUSIVE): 3-Tier Spinning Industrial Turbine Cyclone + Flat Supersonic Torus Rings!
                {
                    var vMat = MakeSkillArtMat(prof.Core, prof.Secondary, 3.0f, 2.0f, 6.5f);
                    var vTf = SpawnSculptedVfx("VfxMesh_SteamTurbineVortex", at, Quaternion.identity, Vector3.one * (intense ? 2.1f : 1.35f), vMat);
                    active3D.Add(new Active3D { Tf = vTf, Mat = vMat, Mode = Motion3D.HelixTornado, StartPos = at, BaseScale = vTf.localScale, SpinEuler = new Vector3(0f, 620f, 0f), Duration = intense ? 1.1f : 0.72f });
                    for (int i = 0; i < (intense ? 3 : 2); i++)
                    {
                        var tMat = MakeSkillArtMat(i % 2 == 0 ? prof.Core : prof.Secondary, prof.Primary, 3.0f, 1.6f, 6.0f);
                        var tTf = SpawnSculptedVfx("VfxMesh_ShockTorus", at + Vector3.up * (0.35f + i * 0.65f), Quaternion.identity, Vector3.one, tMat);
                        active3D.Add(new Active3D { Tf = tTf, Mat = tMat, Mode = Motion3D.ExpandingTorus, StartPos = tTf.position, BaseScale = Vector3.one * (radius * (1.05f + i * 0.25f)), Duration = 0.56f + i * 0.12f });
                    }
                    break;
                }
                case 5: // MAGNETIC GRAVITY (EXCLUSIVE): Singularity Black-Hole Core with Orbiting Scrap Shards + Gravity Lens Dome!
                {
                    var bhMat = MakeSkillArtMat(prof.Primary, prof.Core, 3.5f, 1.5f, 7.5f);
                    var bhTf = SpawnSculptedVfx("VfxMesh_GravityBlackHole", at, Quaternion.identity, Vector3.one * (intense ? 2.2f : 1.45f), bhMat);
                    active3D.Add(new Active3D { Tf = bhTf, Mat = bhMat, Mode = Motion3D.GyroTorus, StartPos = at, BaseScale = bhTf.localScale, SpinEuler = new Vector3(45f, 380f, 65f), Duration = intense ? 1.3f : 0.85f });
                    var dMat = MakeSkillArtMat(prof.Secondary, prof.Primary, 2.8f, 2.6f, 6.0f);
                    var dTf = SpawnSculptedVfx("VfxMesh_EnergyDome", at, Quaternion.identity, Vector3.one, dMat);
                    active3D.Add(new Active3D { Tf = dTf, Mat = dMat, Mode = Motion3D.ExpandingDome, StartPos = at, BaseScale = Vector3.one * (intense ? 4.0f : 2.5f), Duration = intense ? 1.2f : 0.8f });
                    break;
                }
                case 6: // HYDRAULIC GOLD-FLAME (EXCLUSIVE): Octagonal Seismic Anvil Shockwave Stamp + Flat Horizontal Golden Crescent Slashes!
                {
                    var pMat = MakeSkillArtMat(prof.Primary, prof.Core, 3.4f, 1.8f, 5.5f);
                    var pTf = SpawnSculptedVfx("VfxMesh_HydraulicPistonRing", at, Quaternion.Euler(0f, Random.Range(0f, 45f), 0f), Vector3.one * (radius * (intense ? 0.52f : 0.36f)), pMat);
                    active3D.Add(new Active3D { Tf = pTf, Mat = pMat, Mode = Motion3D.ExpandingTorus, StartPos = at, BaseScale = pTf.localScale * 1.55f, Duration = intense ? 0.85f : 0.58f });
                    SpawnSlashRing(at, radius * 1.15f, prof, intense ? 6 : 4);
                    break;
                }
                default: // CRIMSON OVERDRIVE (EXCLUSIVE): Fractured Crimson Reactor Core + Sky-Plunging Orbital Spears!
                {
                    var rMat = MakeSkillArtMat(prof.Primary, prof.Core, 3.6f, 1.6f, 7.0f);
                    var rTf = SpawnSculptedVfx("VfxMesh_CrimsonReactorCore", at, Quaternion.identity, Vector3.one * (intense ? 2.15f : 1.4f), rMat);
                    active3D.Add(new Active3D { Tf = rTf, Mat = rMat, Mode = Motion3D.HelixTornado, StartPos = at, BaseScale = rTf.localScale, SpinEuler = new Vector3(0f, -460f, 0f), Duration = intense ? 1.15f : 0.78f });
                    SpawnSpearVolley(at, radius * 0.75f, prof, intense ? 7 : 4);
                    break;
                }
            }
        }

        private void SpawnSlashRing(Vector3 at, float radius, BossStageProfile prof, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * (Mathf.PI * 2f / count) + Random.Range(-0.2f, 0.2f);
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var mat = MakeSkillArtMat(prof.Primary, prof.Core, 3.5f, 1.4f, 6.5f);
                var tf = SpawnSculptedVfx("VfxMesh_EnergySlashArc", at + Vector3.up * 0.65f + dir * 1.4f, Quaternion.LookRotation(dir) * Quaternion.Euler(90f, 0f, 0f), new Vector3(1.15f, 1.05f, 0.34f), mat);
                active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.SlashWaveOut, StartPos = tf.position, Dir = dir * (radius * 1.55f), BaseScale = tf.localScale, Duration = 0.58f });
            }
        }

        private void SpawnSpearVolley(Vector3 at, float spreadR, BossStageProfile prof, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * (Mathf.PI * 2f / count);
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vector3 target = at + dir * (i == 0 ? 0f : spreadR);
                Vector3 skyOrigin = target + Vector3.up * 16f - dir * 3.2f;
                Quaternion rot = Quaternion.LookRotation(Vector3.down + dir * 0.18f) * Quaternion.Euler(-90f, 0f, 0f);
                var mat = MakeSkillArtMat(i % 2 == 0 ? prof.Primary : prof.Secondary, prof.Core, 3.6f, 1.6f, 6.5f);
                var tf = SpawnSculptedVfx("VfxMesh_OrbitalSpear", skyOrigin, rot, Vector3.one * 1.45f, mat);
                active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.SpearPlunge, StartPos = skyOrigin, Dir = target - skyOrigin, BaseScale = tf.localScale, Duration = 0.68f });
            }
        }

        private void Tick3DElements(float dt)
        {
            for (int i = active3D.Count - 1; i >= 0; i--)
            {
                Active3D e = active3D[i];
                e.Age += dt;
                float t = Mathf.Clamp01(e.Age / Mathf.Max(0.05f, e.Duration));

                if (e.Mat != null) e.Mat.SetFloat(PropProgress, t);

                if (e.Tf != null)
                {
                    switch (e.Mode)
                    {
                        case Motion3D.SpireErupt:
                            float pop = t < 0.16f ? Mathf.SmoothStep(0f, 1f, t / 0.16f) : 1f;
                            e.Tf.localScale = new Vector3(e.BaseScale.x, e.BaseScale.y * Mathf.Max(0.04f, pop), e.BaseScale.z);
                            break;
                        case Motion3D.SlashWaveOut:
                            float sk = 1f - Mathf.Pow(1f - t, 2.0f);
                            e.Tf.position = e.StartPos + e.Dir * sk;
                            e.Tf.localScale = e.BaseScale * Mathf.Lerp(0.70f, 1.38f, sk);
                            break;
                        case Motion3D.ExpandingTorus:
                            float tk = 1f - Mathf.Pow(1f - t, 2.2f);
                            e.Tf.localScale = Vector3.Lerp(Vector3.one * 0.6f, e.BaseScale, tk);
                            break;
                        case Motion3D.HelixTornado:
                            e.Tf.Rotate(e.SpinEuler * dt, Space.Self);
                            e.Tf.localScale = e.BaseScale * Mathf.Lerp(0.7f, 1.25f, t);
                            break;
                        case Motion3D.GyroTorus:
                            e.Tf.Rotate(e.SpinEuler * (1f + t * 2.2f) * dt, Space.Self);
                            break;
                        case Motion3D.SpearPlunge:
                            float pt = Mathf.Clamp01(t / 0.26f);
                            e.Tf.position = e.StartPos + e.Dir * (pt * pt * pt);
                            break;
                        case Motion3D.ExpandingDome:
                            float dk = 1f - Mathf.Pow(1f - t, 2.4f);
                            e.Tf.localScale = Vector3.Lerp(Vector3.one * 0.5f, e.BaseScale, dk);
                            break;
                    }
                }

                if (e.Age >= e.Duration)
                {
                    if (e.Tf != null) Object.Destroy(e.Tf.gameObject);
                    if (e.Mat != null) Object.Destroy(e.Mat);
                    active3D.RemoveAt(i);
                }
            }
        }
    }
}
