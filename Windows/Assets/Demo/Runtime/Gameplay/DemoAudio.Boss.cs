using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoAudio
    {
        // The first sound identifies a tell even outside the viewport. The attack couples
        // a short resonant body to a recognisable material (ratchet, arcing, vent, etc.).
        private enum Body { Press, Blade, Furnace, Coil, Ice, Void }
        private readonly struct Cue
        {
            internal readonly string Charge, Material;
            internal readonly float Rate, Pitch, Level;
            internal readonly Body Weight;

            internal Cue(string charge, float rate, string material, float pitch, float level, Body weight)
            {
                Charge = charge; Rate = rate;
                Material = material; Pitch = pitch; Level = level; Weight = weight;
            }
        }

        private static Cue Voice(BossSkillKind kind) => kind switch
        {
            BossSkillKind.HydraulicShockSlam => new Cue("yard_feed", .81f, "ram_contact", .82f, .62f, Body.Press),
            BossSkillKind.ScissorCrossSlash => new Cue("skate_flange", .77f, "heron_cut", 1.15f, .97f, Body.Blade),
            BossSkillKind.MoltenVolcanoRain => new Cue("yard_furnace", 1.17f, "unit_kiln", .91f, .77f, Body.Furnace),
            BossSkillKind.TeslaArcFence => new Cue("yard_coil", 1.03f, "breakout_arc", 1.17f, .87f, Body.Coil),
            BossSkillKind.CryoFrostBreath => new Cue("prism_latch", .86f, "vent", 1.14f, .53f, Body.Ice),
            BossSkillKind.JuggernautBullRush => new Cue("forklift_horn", .81f, "forklift_drive", 1.20f, .46f, Body.Press),
            BossSkillKind.SonicResonanceRing => new Cue("echo_return", 1.13f, "bell_drop", .86f, .99f, Body.Void),
            BossSkillKind.RailgunSnipeLance => new Cue("unit_arc", .85f, "yard_wedge", 1.29f, .70f, Body.Blade),
            BossSkillKind.EarthquakeFissure => new Cue("yard_unseal", .84f, "yard_grit", 1.13f, .63f, Body.Press),
            BossSkillKind.AcidGeyserDeluge => new Cue("reel_in", .82f, "vent_grenade", .73f, .52f, Body.Furnace),
            BossSkillKind.SteamCycloneVortex => new Cue("yard_wedge", .71f, "forklift_shear", .78f, .58f, Body.Ice),
            BossSkillKind.GravitySingularity => new Cue("yard_conjugate", .63f, "ram_aftershock", .77f, .63f, Body.Void),
            BossSkillKind.VolumetricLaserGrid => new Cue("breakout_power", .81f, "unit_arc", 1.12f, .69f, Body.Coil),
            BossSkillKind.PlasmaGatlingFan => new Cue("unit_clamp", .85f, "grenade", 1.35f, .57f, Body.Coil),
            _ => new Cue("ram_windup", 1f, "ram_contact", .97f, .62f, Body.Press)
        };

        // No PlayOneShot stacking. The lock and charge have their own sources, and two
        // alternating surface impacts let successive hits overlap without a voice per zone.
        private const int ChargeChannel = 0, LockChannel = 1, BodyChannel = 2, SurfaceChannel = 3;
        private readonly AudioSource[] bossSound = new AudioSource[5];
        private readonly float[] bossLevel = new float[5];
        private readonly AudioClip[] resonances = new AudioClip[6];
        private bool bossSoundsPaused;
        private readonly string[] cueClips = new string[8];
        private int nextCueClip = 8, cueStage;

        // Feed the same single-request prefetcher as the menu while the first waves play.
        private void QueueBossClips(int stage)
        {
            if (stage == cueStage) return;
            cueStage = stage;
            var kit = DemoGame.BossForStage(stage);
            for (int i = 0; i < 3; ++i)
            {
                var cue = Voice(i == 0 ? kit.Skill1 : i == 1 ? kit.Skill2 : kit.Ult);
                cueClips[2 * i] = cue.Charge;
                cueClips[2 * i + 1] = cue.Material;
            }
            cueClips[6] = "dispatch_tick";
            cueClips[7] = "dispatch_switch";
            nextCueClip = 0;
        }

        private void CreateBossVoices()
        {
            for (int i = 0; i < bossSound.Length; i++)
            {
                bossSound[i] = Source(false);
                bossSound[i].priority = i < BodyChannel ? 19 : 47;
            }
#if !UNITY_WEBGL && !UNITY_MINIGAME && !UNITY_WEIXINMINIGAME
            // Generated once at startup. Mini-game players use the bundled foley bank.
            var samples = new float[11025];
            for (int i = 0; i < resonances.Length; ++i)
                resonances[i] = RenderBody((Body)i, samples);
#endif
        }

        private void OnDestroy()
        {
            for (int i = 0; i < resonances.Length; ++i)
                if (resonances[i] != null) Destroy(resonances[i]);
        }

        private void RefreshBossVolume()
        {
            for (int i = 0; i < bossSound.Length; i++)
                bossSound[i].volume = effects.volume * bossLevel[i];
        }

        private void PauseBossVoices(bool paused)
        {
            if (bossSoundsPaused == paused) return;
            bossSoundsPaused = paused;
            foreach (var source in bossSound)
            {
                if (paused) source.Pause();
                else source.UnPause();
            }
        }

        internal void ClearBossVoices()
        {
            foreach (var source in bossSound)
                if (source != null) source.Stop();
        }

        internal void EndBossWindup()
        {
            if (bossSound[ChargeChannel] != null) bossSound[ChargeChannel].Stop();
            if (bossSound[LockChannel] != null) bossSound[LockChannel].Stop();
        }

        private void EmitBoss(int channel, string id, float gain, float pitch, float pan, AudioClip clip = null)
        {
            if (bossSoundsPaused || effects.volume <= 0f) return;
            if (clip == null && !TryClip(id, out clip)) return;
            var source = bossSound[channel];
            source.Stop();
            source.clip = clip;
            source.pitch = pitch;
#if !UNITY_WEBGL && !UNITY_MINIGAME && !UNITY_WEIXINMINIGAME
            source.panStereo = pan;
#endif
            source.volume = effects.volume * (bossLevel[channel] = Mathf.Clamp01(gain));
            source.Play();
        }

        internal void BossWindup(BossSkillKind kind, float pan, float duration, bool ultimate)
        {
            var cue = Voice(kind);
            if (effects.volume <= 0f) return;
            // Leave a small pocket of silence before the latch clicks home.
            float rate = cue.Rate;
            if (TryClip(cue.Charge, out var clip))
                rate = Mathf.Min(1.45f, Mathf.Max(rate, clip.length / Mathf.Max(.36f, duration - .16f)));
            EmitBoss(ChargeChannel, cue.Charge, kind == BossSkillKind.JuggernautBullRush ? .49f : .76f,
                rate, pan, clip);
            if (ultimate) DuckImpact();
        }

        internal void BossLatch(float pan, bool ultimate)
        {
            EmitBoss(LockChannel, ultimate ? "dispatch_switch" : "dispatch_tick",
                ultimate ? .92f : .82f, ultimate ? .87f : 1.23f, pan * .7f);
        }

        internal void PlantMaterial(BossSkillKind type,float pan,int beat,float gain){
            if(effects.volume<=0 || bossSoundsPaused)return;
            var cue=Voice(type);
            EmitBoss(SurfaceChannel+(beat&1),cue.Material,cue.Level*gain*.49f,
                cue.Pitch*(beat==1?1:beat%2==0?1.09f:.94f),pan);
        }

        internal void BossReport(BossSkillKind kind, float pan, int beat, bool last, bool ultimate, float proximity)
        {
            var cue = Voice(kind);
            bool first = beat == 1;
            if (first) EndBossWindup();
            if (effects.volume <= 0f || bossSoundsPaused) return;
            float distanceGain = Mathf.Lerp(.68f, 1f, proximity);
            float note = first ? 1f : last ? .88f : beat % 2 == 0 ? 1.13f : 1.04f;
            float weight = first ? 1f : last ? .82f : .56f;
            EmitBoss(SurfaceChannel + (beat & 1), cue.Material,
                cue.Level * distanceGain * weight, cue.Pitch * note, pan);
            if (!first && !last) return;
            var resonance = resonances[(int)cue.Weight];
            string backup = cue.Weight switch
            {
                Body.Blade => "yard_clank", Body.Coil => "armor_pulse", Body.Ice => "prism_latch",
                Body.Void => "echo_return", Body.Furnace => "yard_furnace", _ => "yard_grit"
            };
            EmitBoss(BodyChannel, backup, (ultimate ? .90f : .74f) * distanceGain * weight,
                (ultimate ? .85f : 1f) * note, pan * .38f, resonance);
            if (first) DuckImpact();
        }

#if !UNITY_WEBGL && !UNITY_MINIGAME && !UNITY_WEIXINMINIGAME
        // Half-second mono impulses. A descending fundamental locates the impact;
        // inharmonic partials keep the material legible on small speakers.
        private static AudioClip RenderBody(Body body, float[] samples)
        {
            const int rate = 22050;
            const float dt = 1f / rate;
            const float turn = Mathf.PI * 2f;
            float phase = 0, low = 0;
            uint seed = 0xa5639d2;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i * dt;
                float fast = Mathf.Exp(-34f * t);
                float decay = Mathf.Exp(-7.2f * t);
                seed = unchecked(seed * 1664525u + 1013904223u);
                float hiss = (seed >> 8) / 8388608f - 1f;
                low += (hiss - low) * .113f;
                float signal;
                switch (body)
                {
                    case Body.Blade:
                        phase += turn * (190f + 920f * decay) * dt;
                        signal = (.43f * Mathf.Sin(phase) + .27f * Mathf.Sin(phase * 1.43f) + .25f * hiss) * decay;
                        break;
                    case Body.Furnace:
                        phase += turn * (64f + 110f * fast) * dt;
                        signal = (.37f * Mathf.Sin(phase) + 1.41f * low + .16f * hiss * fast) * decay;
                        break;
                    case Body.Coil:
                        phase += turn * (135f + 620f * decay) * dt;
                        signal = (.58f * Mathf.Sin(phase + 2.3f * Mathf.Sin(phase * 1.64f))
                                  + .23f * Mathf.Sin(phase * .34f)) * decay * (.8f + .2f * Mathf.Cos(t * 255f));
                        break;
                    case Body.Ice:
                        phase += turn * (1280f - 620f * fast) * dt;
                        signal = (.24f * Mathf.Sin(phase) + .15f * Mathf.Sin(phase * 1.61f)
                                  + .23f * Mathf.Sin(phase * .24f) + .24f * hiss) * decay;
                        break;
                    case Body.Void:
                        phase += turn * (40f + 124f * decay) * dt;
                        signal = (.59f * Mathf.Sin(phase) + .24f * Mathf.Sin(phase * 2.05f)
                                  + .16f * Mathf.Sin(phase * 3.01f)) * Mathf.Exp(-4.85f * t);
                        break;
                    default:
                        phase += turn * (56f + 156f * fast) * dt;
                        signal = (.65f * Mathf.Sin(phase) + .21f * Mathf.Sin(phase * 2.7f)
                                  + .28f * fast * hiss) * decay;
                        break;
                }
                float edge = Mathf.Clamp01(t / .003f) * Mathf.Clamp01((.5f - t) / .048f);
                samples[i] = signal * edge / (1f + .46f * Mathf.Abs(signal));
            }
            var result = AudioClip.Create("Boss / " + body, samples.Length, 1, rate, false);
            if (result != null && result.SetData(samples, 0)) return result;
            if (result != null) Destroy(result);
            return null;
        }
#endif
    }
}
