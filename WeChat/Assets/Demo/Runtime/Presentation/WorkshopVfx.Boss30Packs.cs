using UnityEngine;

namespace NightShift
{
    internal sealed partial class WorkshopVfx
    {
        private static Material alphaSmokeMat;
        private ParticleSystem smokeSystem;
        private static Texture2D softCloudTex;

        private static Texture2D BuildRadialSoftTexture(int size, float falloffPow, bool cloudy)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            float inv = 2f / (size - 1);
            for (int y = 0; y < size; y++)
            {
                float dy = y * inv - 1f;
                for (int x = 0; x < size; x++)
                {
                    float dx = x * inv - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float radial = Mathf.Clamp01(1f - r);
                    float a = Mathf.Pow(radial, falloffPow);
                    if (cloudy)
                    {
                        float n = Mathf.PerlinNoise(x * 0.09f + 3.1f, y * 0.09f + 7.4f) * 0.65f
                                + Mathf.PerlinNoise(x * 0.18f + 11.2f, y * 0.18f + 1.9f) * 0.35f;
                        a *= Mathf.Lerp(0.55f, 1.15f, n);
                    }
                    // Force exact 0 alpha on outer rim so NO square quad edge can EVER appear!
                    if (r >= 0.94f) a = 0f;
                    byte ab = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                    pixels[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Material GetAlphaSmokeMat()
        {
            if (alphaSmokeMat != null) return alphaSmokeMat;
            if (softCloudTex == null) softCloudTex = BuildRadialSoftTexture(128, 2.2f, true);
            Shader sh = Shader.Find("NightShift/VfxParticleAlpha") ?? Resources.Load<Shader>("VfxParticleAlpha") ?? Shader.Find("Sprites/Default");
            alphaSmokeMat = new Material(sh);
            alphaSmokeMat.SetColor("_TintColor", Color.white);
            alphaSmokeMat.mainTexture = softCloudTex;
            return alphaSmokeMat;
        }

        // Boss volleys share a world-space smoke buffer. Emission uses explicit position
        // and velocity so simultaneous cones do not redirect particles already in flight.
        private void InitSmoke()
        {
            var go = new GameObject("Pressurized vapour");
            go.transform.SetParent(transform, false);
            smokeSystem = go.AddComponent<ParticleSystem>();
            smokeSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = smokeSystem.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Application.isMobilePlatform ? 54 : 100;
            main.gravityModifier = -.18f;
            var shape = smokeSystem.shape;
            shape.enabled = false;
            var emission = smokeSystem.emission;
            emission.enabled = false;
            var growth = smokeSystem.sizeOverLifetime;
            growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0,.53f,1,1.49f));
            var fade = smokeSystem.colorOverLifetime;
            fade.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] {new GradientColorKey(Color.white,0),new GradientColorKey(Color.gray,1)},
                new[] {new GradientAlphaKey(.18f,0),new GradientAlphaKey(.81f,.24f),new GradientAlphaKey(0,1)});
            fade.color = grad;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = GetAlphaSmokeMat();
        }

        public static void PlayZeroPlasticBurst(Vector3 pos, Vector3 dir, float radius, Color primary, Color core,
            Color smokeTint, bool coneMode = false, float coneAngle = 48f)
        {
            var host = Ensure();
            if (host.smokeSystem == null) host.InitSmoke();
            float scale = Mathf.Clamp(radius, 1.3f, 8f);
            pos.y = Mathf.Max(.23f,pos.y);
            float bearing = Mathf.Atan2(dir.z, dir.x);
            float arc = coneMode ? coneAngle * Mathf.Deg2Rad : Mathf.PI * 2;
            int count = Application.isMobilePlatform ? 9 : 13;
            // Stable variations independent of the game's random stream.
            var particle = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; ++i)
            {
                float seed = Mathf.Repeat(i * .618034f + pos.x * .33f + pos.z * .15f,1);
                float yaw = bearing + ((i + seed) / count - .5f) * arc;
                Vector3 axis = new Vector3(Mathf.Cos(yaw),0,Mathf.Sin(yaw));
                particle.position = pos + axis * scale * (.07f + seed * .24f);
                particle.velocity = axis * scale * ((coneMode ? .76f : .29f) + seed * .63f) + Vector3.up * (.24f + .7f * seed);
                particle.startLifetime = .52f + seed * .39f;
                particle.startSize = scale * (.34f + seed * .46f);
                particle.rotation = seed * 360;
                particle.startColor = Color.Lerp(smokeTint, primary, .14f * seed);
                host.smokeSystem.Emit(particle,1);
            }
            var state = Random.state;
            host.EmitRadialSparks(pos, primary, core, count * 2, .39f + scale * .049f, dir, coneMode ? coneAngle : 360f);
            Random.state = state;
        }

        public static void PlayBossKitSkillVfx(BossSkillKind kind, Vector3 origin, Vector3 target, float radius, BossKit30 kit)
        {
            Ensure();
            EnsureVfxTextures();
            if (instance == null) return;
            Vector3 dir = target - origin;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();

            var prof = new BossStageProfile(
                kit.Stage % 8, kit.Primary, kit.Secondary, kit.Core, kit.Primary,
                kit.Skill1Name, kit.Skill2Name, kit.UltName, kit.BeamCount, false, false, false);

            switch (kind)
            {
                case BossSkillKind.HydraulicShockSlam:
                {
                    PlayZeroPlasticBurst(origin, Vector3.up, radius, kit.Primary, kit.Core, kit.SmokeTint, false);
                    var mat = MakeSkillArtMat(kit.Primary, kit.Core, 3.2f, 1.6f, 5.0f);
                    var tf = instance.SpawnSculptedVfx("VfxMesh_HydraulicPistonRing", origin + Vector3.up * 0.08f, Quaternion.identity, Vector3.one * (radius * 0.35f), mat);
                    instance.active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.ExpandingTorus, StartPos = tf.position, BaseScale = Vector3.one * (radius * 0.65f), Duration = 0.72f });
                    break;
                }
                case BossSkillKind.ScissorCrossSlash:
                {
                    PlayZeroPlasticBurst(origin, dir, radius * 0.85f, kit.Primary, kit.Core, kit.SmokeTint, true, 55f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 sDir = Quaternion.Euler(0f, s * 22f, 0f) * dir;
                        var mat = MakeSkillArtMat(kit.Primary, kit.Core, 3.4f, 1.4f, 7.0f);
                        var tf = instance.SpawnSculptedVfx("VfxMesh_EnergySlashArc", origin + Vector3.up * 0.65f + sDir * 1.3f,
                            Quaternion.LookRotation(sDir) * Quaternion.Euler(90f, 0f, s * 16f), new Vector3(1.25f, 1.1f, 0.32f), mat);
                        instance.active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.SlashWaveOut, StartPos = tf.position, Dir = sDir * (radius * 1.7f), BaseScale = tf.localScale, Duration = 0.55f });
                    }
                    break;
                }
                case BossSkillKind.MoltenVolcanoRain:
                {
                    PlayZeroPlasticBurst(target, Vector3.up, radius, kit.Primary, kit.Core, kit.SmokeTint, false);
                    var mat = MakeSkillArtMat(kit.Primary, kit.Core, 3.3f, 1.7f, 5.5f);
                    var tf = instance.SpawnSculptedVfx("VfxMesh_MoltenFissureCrown", target + Vector3.up * 0.06f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * (radius * 0.45f), mat);
                    instance.active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.SpireErupt, StartPos = tf.position, BaseScale = tf.localScale, Duration = 1.05f });
                    break;
                }
                case BossSkillKind.TeslaArcFence:
                {
                    PlayZeroPlasticBurst(target, Vector3.up, radius * 0.9f, kit.Primary, kit.Core, kit.SmokeTint, false);
                    instance.SpawnLightningPillar(target, 2.8f, 18f, kit.Primary, kit.Core, 3.6f, 0.48f, 0f);
                    var mat = MakeSkillArtMat(kit.Secondary, kit.Core, 3.4f, 1.5f, 8.0f);
                    var tf = instance.SpawnSculptedVfx("VfxMesh_TeslaCoilCage", target, Quaternion.identity, Vector3.one * (radius * 0.42f), mat);
                    instance.active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.HelixTornado, StartPos = target, BaseScale = tf.localScale, SpinEuler = new Vector3(0f, 240f, 0f), Duration = 0.85f });
                    break;
                }
                case BossSkillKind.CryoFrostBreath:
                {
                    PlayZeroPlasticBurst(origin + dir * 1.2f, dir, radius * 1.15f, kit.Primary, kit.Core, kit.SmokeTint, true, 78f);
                    var mat = MakeSkillArtMat(kit.Primary, kit.Core, 3.2f, 2.0f, 4.0f);
                    var tf = instance.SpawnSculptedVfx("VfxMesh_CryoGlacierStar", origin + dir * (radius * 0.55f), Quaternion.LookRotation(dir), Vector3.one * (radius * 0.42f), mat);
                    instance.active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.SpireErupt, StartPos = tf.position, BaseScale = tf.localScale, Duration = 0.95f });
                    break;
                }
                case BossSkillKind.SonicResonanceRing:
                {
                    PlayZeroPlasticBurst(origin, Vector3.up, radius * 0.8f, kit.Primary, kit.Core, kit.SmokeTint, false);
                    for (int r = 0; r < 2; r++)
                    {
                        var mat = MakeSkillArtMat(r == 0 ? kit.Primary : kit.Secondary, kit.Core, 3.1f, 1.6f, 6.0f);
                        var tf = instance.SpawnSculptedVfx("VfxMesh_ShockTorus", origin + Vector3.up * (0.35f + r * 0.5f), Quaternion.identity, Vector3.one, mat);
                        instance.active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.ExpandingTorus, StartPos = tf.position, BaseScale = Vector3.one * (radius * (0.95f + r * 0.25f)), Duration = 0.55f + r * 0.14f });
                    }
                    break;
                }
                case BossSkillKind.AcidGeyserDeluge:
                {
                    PlayZeroPlasticBurst(target, Vector3.up, radius, kit.Primary, kit.Core, kit.SmokeTint, false);
                    instance.SpawnTexturedFloorQuad(target + Vector3.up * 0.05f, radius * 2.0f, texAcidCrater, kit.Primary, kit.Secondary, 2.4f, 1.8f, 0.45f);
                    var mat = MakeSkillArtMat(kit.Primary, kit.Core, 3.2f, 1.7f, 5.5f);
                    var tf = instance.SpawnSculptedVfx("VfxMesh_AcidGeyserPlume", target, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Vector3.one * (radius * 0.45f), mat);
                    instance.active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.SpireErupt, StartPos = target, BaseScale = tf.localScale, Duration = 0.95f });
                    break;
                }
                case BossSkillKind.SteamCycloneVortex:
                {
                    PlayZeroPlasticBurst(origin, Vector3.up, radius, kit.Primary, kit.Core, kit.SmokeTint, false);
                    var mat = MakeSkillArtMat(kit.Primary, kit.Core, 3.0f, 1.9f, 6.5f);
                    var tf = instance.SpawnSculptedVfx("VfxMesh_SteamTurbineVortex", origin, Quaternion.identity, Vector3.one * (radius * 0.45f), mat);
                    instance.active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.HelixTornado, StartPos = origin, BaseScale = tf.localScale, SpinEuler = new Vector3(0f, 640f, 0f), Duration = 0.95f });
                    break;
                }
                case BossSkillKind.GravitySingularity:
                {
                    PlayZeroPlasticBurst(origin, Vector3.up, radius * 1.1f, kit.Primary, kit.Core, kit.SmokeTint, false);
                    var mat = MakeSkillArtMat(kit.Primary, kit.Core, 3.4f, 1.5f, 7.5f);
                    var tf = instance.SpawnSculptedVfx("VfxMesh_GravityBlackHole", origin, Quaternion.identity, Vector3.one * (radius * 0.35f), mat);
                    instance.active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.GyroTorus, StartPos = origin, BaseScale = tf.localScale, SpinEuler = new Vector3(50f, 420f, 70f), Duration = 1.15f });
                    break;
                }
                case BossSkillKind.EarthquakeFissure:
                {
                    PlayZeroPlasticBurst(target, dir, radius * 0.85f, kit.Primary, kit.Core, kit.SmokeTint, true, 42f);
                    var mat = MakeSkillArtMat(kit.Primary, kit.Core, 3.3f, 1.7f, 5.2f);
                    var tf = instance.SpawnSculptedVfx("VfxMesh_LavaCraterSpike", target, Quaternion.LookRotation(dir) * Quaternion.Euler(14f, 0f, 0f), Vector3.one * 1.35f, mat);
                    instance.active3D.Add(new Active3D { Tf = tf, Mat = mat, Mode = Motion3D.SpireErupt, StartPos = target, BaseScale = tf.localScale, Duration = 0.95f });
                    break;
                }
                default:
                {
                    PlayZeroPlasticBurst(origin, dir, radius, kit.Primary, kit.Core, kit.SmokeTint, true, 55f);
                    instance.SpawnSchool3DAccent(target, radius, prof, false);
                    break;
                }
            }
        }
    }
}
