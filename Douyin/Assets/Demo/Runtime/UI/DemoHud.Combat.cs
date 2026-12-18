using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private struct AbilitySignal
        {
            internal bool Charging;
            internal float ReadyUntil;
        }

        private readonly AbilitySignal[] abilitySignals = new AbilitySignal[3];
        private static readonly Color GaugePaper = Hex(0xFFF0D5);
        private static readonly Color GaugeMute = Hex(0xE3CBB4);
        private static readonly Color GaugeMetal = Hex(0xA9825E);
        private static readonly Color GaugeDark = Hex(0x261D1C);
        private static readonly Color GaugeAmber = Hex(0xF5BC75);

        private float CombatInset => 52f + Mathf.Max(0, view.x - 1840f) * .5f;
        private Rect PauseHotRect => new Rect(view.x - CombatInset - 69, 29, 69, 36);

        private void PaintCombat()
        {
            float life = state.HealthNormalized;
            PaintHealthFeedback(life);
            PaintOverclockFeedback();
            if (state.ImpactFlashAlpha > 0.01f)
            {
                float a = state.ImpactFlashAlpha;
                draw.Fill(all, Alpha(Hex(0xFFF3D4), a * 0.62f));
                float border = Mathf.Min(view.x, view.y) * 0.22f;
                Color rim = Hex(0xFF9C2E);
                draw.Gradient(new Rect(0, 0, view.x, border), Alpha(rim, a * 0.45f), Alpha(rim, a * 0.45f), Alpha(rim, 0f), Alpha(rim, 0f));
                draw.Gradient(new Rect(0, view.y - border, view.x, border), Alpha(rim, 0f), Alpha(rim, 0f), Alpha(rim, a * 0.55f), Alpha(rim, a * 0.55f));
            }

            if (state.ShowDamage) damageNumbers?.Paint(type, TargetCamera, viewport, scale);
            int linedUp = state.Recovery != null ? PaintRecoveryTargets(state.Recovery) : 0;
            PaintObjective(linedUp);
            PaintSideJob();
            if (state.Defense != null) PaintDefenseGauge();
            if (state.Breakout != null) PaintBreakoutMark(state.Breakout);
            if (state.YardOrder != null) PaintYardMarks(state.YardOrder);
            if (state.Breakers != null) PaintBreakerMarks(state.Breakers);
            if (state.Bay != null && state.GateAction == null) YardMark(state.Bay.Guidance, state.Bay.Marker, GaugeAmber);
            if (state.Expansion != null && state.GateAction == null)
                YardMark(state.Expansion.Guidance, state.Expansion.Marker, state.Expansion.Ready ? Teal : GaugeAmber);
            if (state.Reflow != null) PaintReflowMarks(state.Reflow);
            PaintGateControls();
            PaintCombatCue();
            if (TouchLayout)
            {
                PaintTouchCombat(life);
                if (inputOwner.TouchControls.AcceptedAim) PaintReticle();
                return;
            }
            PaintVitals(life);
            PaintOverclockGauge();
            PaintEquipment();
            PaintPrompts();
            PaintReticle();
        }

        private bool GateLabelVisible()
        {
            if (string.IsNullOrEmpty(state.GateAction) || TargetCamera == null) return false;
            Vector3 pixel = TargetCamera.WorldToScreenPoint(state.GateControls);
            return pixel.z > 0 && new Rect(48, 132, view.x - 96, view.y - 284).Contains(ToLocal(pixel));
        }

        private void PaintGateControls()
        {
            if (!GateLabelVisible()) return;
            Vector2 mount = ToLocal(TargetCamera.WorldToScreenPoint(state.GateControls));

            const float textSize = 18;
            Color tint = state.GateInterlocked ? Red : GaugeAmber;
            string key = ShiftBindings.Label(state.Bindings[ShiftControl.Interact]);
            float keyWidth = state.GateInterlocked || TouchLayout ? 0 : Mathf.Max(27, type.Measure(key, 15) + 14);
            float textWidth = type.Measure(state.GateAction, textSize) + 10;
            var label = new Rect(mount.x - (textWidth + keyWidth) * .5f, mount.y - 53, textWidth + keyWidth, 28);
            draw.Feather(new Rect(label.x - 26, label.y - 10, label.width + 52, 49), Alpha(GaugeDark, .96f));
            if (keyWidth > 0)
                PaintCombatKey(key, new Rect(label.x, label.y + 2, keyWidth - 4, 24), tint, 15);
            type.Paint(state.GateAction, new Rect(label.x + keyWidth + 3, label.y, textWidth, label.height),
                textSize, state.GateInterlocked ? tint : GaugePaper);
            draw.Stroke(new Vector2(mount.x, label.yMax + 3), mount, 1.25f, Alpha(tint, .84f));
            draw.Diamond(mount, 4.3f, tint);
        }

        private void PaintHealthFeedback(float life)
        {
            if (life < lastHealth - .001f) hazardUntil = Time.unscaledTime + .32f;
            lastHealth = life;
            healthTrail = Mathf.MoveTowards(healthTrail, life, Time.unscaledDeltaTime * .66f);
            float hit = Mathf.Clamp01((hazardUntil - Time.unscaledTime) / .32f);
            if (hit <= 0) return;

            Color red = Hex(0xA12D20);
            float edge = Mathf.Min(view.x * .28f, 440);
            draw.Gradient(new Rect(0, view.y - 174, edge, 174),
                Alpha(red, 0), Alpha(red, 0), Alpha(red, 0), Alpha(red, hit * .34f));
            draw.Gradient(new Rect(view.x - edge, view.y - 174, edge, 174),
                Alpha(red, 0), Alpha(red, 0), Alpha(red, hit * .20f), Alpha(red, 0));
        }

        private void PaintObjective(int linedUp)
        {
            if (state.Breakout != null) PaintBreakoutObjective(state.Breakout);
            else if (state.Recovery != null) PaintRecoveryClock(state.Recovery, linedUp);
            else if (!string.IsNullOrEmpty(state.Objective))
                PaintMissionHeading(state.Objective, GaugeAmber, 27, 21);

            if (!string.IsNullOrEmpty(state.BossName))
            {
                const int totalBars = 3;
                float scaled = Mathf.Clamp01(state.BossHealthNormalized) * totalBars;
                int currentBar = Mathf.Clamp(Mathf.CeilToInt(scaled), 1, totalBars);
                float barFill = state.BossHealthNormalized <= 0f ? 0f : Mathf.Clamp01(scaled - (currentBar - 1));

                Color activeCol = currentBar==3 ? Hex(0xD9A438) : currentBar==2 ? Hex(0xF58A2E) : Hex(0xE83B2E);
                Color underCol = currentBar==3 ? Hex(0xF58A2E) : currentBar==2 ? Hex(0xE83B2E) : Alpha(GaugeDark,.96f);
                var rail = new Rect(view.x * .5f - 236, 92, 472, 9);
                draw.Feather(new Rect(rail.x - 76, 50, rail.width + 152, 86), Alpha(GaugeDark, .94f));
                displayType.Label(state.BossName, new Rect(rail.x, 60, 241, 28), 19, GaugePaper, shadow: true);
                displayType.Label($"×{currentBar}", new Rect(rail.x + 244, 58, 46, 30), 20, activeCol, shadow: true);
                string formText = !string.IsNullOrEmpty(state.BossFormLabel) ? state.BossFormLabel : state.BossTell;
                type.Paint(formText, new Rect(rail.x + 292, 63, 180, 25), 16.5f, state.DuelReward ? Hex(0x83FFDA) : activeCol, TextSide.Right);

                // Multi-bar stacked HP: draw next lower bar underneath current bar so player feels the x3 -> x2 -> x1 layers!
                draw.Fill(new Rect(rail.x - 2, rail.y - 2, rail.width + 4, rail.height + 4), Alpha(GaugeMetal, .72f));
                draw.Fill(rail, currentBar > 1 ? Alpha(underCol, .62f) : Alpha(GaugeDark, .97f));
                if (barFill > 0.002f)
                {
                    float fw = rail.width * barFill;
                    draw.Gradient(new Rect(rail.x, rail.y, fw, rail.height),
                        Color.Lerp(activeCol, Color.white, .22f), activeCol,
                        Color.Lerp(activeCol, GaugeDark, .25f), activeCol);
                }
                if (state.Campaign && state.DuelMeter > 0f)
                {
                    float width = rail.width * Mathf.Clamp01(state.DuelMeter);
                    Color cue = state.DuelReward ? Hex(0x6EFFD4) : Hex(0xFF8153);
                    draw.Fill(new Rect(rail.x, rail.yMax + 5, width, 2), cue);
                    draw.Diamond(new Vector2(rail.x + width, rail.yMax + 6), 3.5f, GaugePaper);
                }
                MountPin(new Vector2(rail.x - 9, rail.center.y), .82f);
                MountPin(new Vector2(rail.xMax + 9, rail.center.y), .82f);
                if (state.Reflow != null) PaintReflowGauge(state.Reflow, rail);
            }
            if (!state.Campaign || state.BossBannerTitle != state.BossName) PaintBossPhaseBanner();

            if (TouchLayout) return;
            Rect pause = PauseHotRect;
            Register("pause", pause, "pause");
            float focus = FocusAmount("pause");
            Color tint = Color.Lerp(GaugeMute, GaugeAmber, focus);
            PaintHudBacking(pause, .79f + focus * .15f);
            var point = new Vector2(pause.x + 13, pause.center.y);
            draw.Stroke(point + new Vector2(0, -5), point + new Vector2(0, 5), 1.8f, tint);
            draw.Stroke(point + new Vector2(4, -5), point + new Vector2(4, 5), 1.8f, tint);
            type.Paint("Esc", new Rect(pause.x + 24, pause.y, 40, pause.height), 15, tint, TextSide.Center);
            if (focus > 0) draw.Stroke(new Vector2(pause.x + 8, pause.yMax), new Vector2(pause.xMax - 8, pause.yMax),
                1.2f, Alpha(GaugeAmber, focus));
        }

        private void PaintBossPhaseBanner()
        {
            if (state.BossBannerAlpha <= 0.01f || string.IsNullOrEmpty(state.BossBannerTitle)) return;
            float a = state.BossBannerAlpha;
            float bw = Mathf.Min(view.x * 0.72f, 760f);
            float bh = 74f;
            float bx = (view.x - bw) * 0.5f;
            float by = 156f - (1f - a) * 18f;
            Color crimson = Hex(0xD93829);
            Color amber = Hex(0xF5B651);

            // Dramatic sleek dark-crimson feathered announcement ribbon
            draw.Feather(new Rect(bx - 90f, by - 14f, bw + 180f, bh + 28f), Alpha(Hex(0x160C0B), a * 0.90f));
            draw.Gradient(new Rect(bx - 40f, by, bw + 80f, 2f), Alpha(crimson, 0f), Alpha(amber, a * 0.92f), Alpha(amber, a * 0.92f), Alpha(crimson, 0f));
            draw.Gradient(new Rect(bx - 40f, by + bh - 2f, bw + 80f, 2f), Alpha(crimson, 0f), Alpha(crimson, a * 0.92f), Alpha(crimson, a * 0.92f), Alpha(crimson, 0f));

            displayType.Label(state.BossBannerTitle, new Rect(bx, by + 10f, bw, 32f),
                24f, Alpha(GaugePaper, a), TextSide.Center, tracking: 2.2f, shadow: true);
            type.Label(state.BossBannerSub, new Rect(bx, by + 44f, bw, 22f),
                15f, Alpha(amber, a * 0.95f), TextSide.Center);
        }

        private Rect PaintMissionHeading(string caption, Color signal, float y, float size)
        {
            float width = Mathf.Clamp(displayType.Measure(caption, size) + 40, 109, 880);
            var line = new Rect((view.x - width) * .5f, y, width, 39);
            PaintHudBacking(new Rect(line.x - 9, line.y, line.width + 18, line.height), .86f);
            DrawGlyph(MillGlyph.Mission, new Vector2(line.x + 11, line.center.y), 22, signal);
            displayType.Paint(caption, new Rect(line.x + 30, line.y, line.width - 31, line.height), size, GaugePaper);
            return line;
        }

        private void PaintHudBacking(Rect rect, float opacity)
        {
            // Pure soft feathered backdrop — ZERO hard rectangular box edge!
            draw.Feather(new Rect(rect.x - 36, rect.y - 12, rect.width + 72, rect.height + 24), Alpha(GaugeDark, opacity * .86f));
        }

        private void PaintVitals(float life)
        {
            float x = CombatInset;
            float y = view.y - 96;
            draw.Feather(new Rect(x - 66, y - 52, 438, 132), Alpha(GaugeDark, .89f));

            Color health = life > .3f ? GaugePaper : Red;
            var rail = new Rect(x + 28, y, UsingLineHud ? 207 : 247, UsingLineHud ? 4 : 6);
            var stamp = new Vector2(x + 8, rail.center.y);
            draw.Stroke(stamp - Vector2.right * 5, stamp + Vector2.right * 5, 1.5f, health);
            draw.Stroke(stamp - Vector2.up * 5, stamp + Vector2.up * 5, 1.5f, health);
            GaugeRail(rail, life, health, healthTrail);
            for (int i = 1; i < 4; i++)
            {
                float mark = rail.x + rail.width * i * .25f;
                draw.Stroke(new Vector2(mark, rail.yMax + 3), new Vector2(mark, rail.yMax + (i == 2 ? 7 : 5)),
                    1, Alpha(GaugeMetal, .82f));
            }
            if (!UsingLineHud) MountPin(new Vector2(rail.xMax + 10, rail.center.y), .9f);

            string max = "/" + Mathf.CeilToInt(state.MaxHealth);
            float maxWidth = type.Measure(max, 14);
            string current = Mathf.CeilToInt(Mathf.Max(0f, state.Health)).ToString();
            type.Paint(current, new Rect(rail.xMax - 93 - maxWidth, y - 25, 89, 22), 19, health, TextSide.Right);
            type.Paint(max, new Rect(rail.xMax - maxWidth, y - 23, maxWidth + 1, 20), 14, GaugeMute);

            if (state.Driving)
            {
                var dash = new Rect(rail.x, y + 29, 102, 3);
                Color dashTint = state.LoaderDashReady >= .999f ? GaugeAmber : GaugeMute;
                var arrow = new Vector2(x + 3, dash.center.y);
                draw.Stroke(arrow + new Vector2(0, -4), arrow + new Vector2(6, 0), 1.4f, dashTint);
                draw.Stroke(arrow + new Vector2(6, 0), arrow + new Vector2(0, 4), 1.4f, dashTint);
                draw.Stroke(arrow + new Vector2(6, -4), arrow + new Vector2(12, 0), 1.4f, dashTint);
                draw.Stroke(arrow + new Vector2(12, 0), arrow + new Vector2(6, 4), 1.4f, dashTint);
                GaugeRail(dash, state.LoaderDashReady, dashTint);
                PaintBoundAction(state.Bindings.Format("{Dash}"), "冲撞", new Vector2(dash.xMax + 11, dash.center.y),
                    dashTint);
                return;
            }

            var heat = new Rect(rail.x, y + 29, 114, 3);
            Color heatTint = state.Overheated ? Red : GaugeAmber;
            for (int i = 0; i < 3; i++)
            {
                var curl = new Vector2(x + 3 + i * 5, heat.center.y);
                draw.Stroke(curl + new Vector2(0, 4), curl + new Vector2(2, -1), 1.25f, heatTint);
                draw.Stroke(curl + new Vector2(2, -1), curl + new Vector2(1, -5), 1.25f, heatTint);
            }
            GaugeRail(heat, state.Heat, heatTint);
            draw.Stroke(new Vector2(heat.center.x, heat.y - 3), new Vector2(heat.center.x, heat.y + 5),
                1f, Alpha(GaugePaper, .69f));
            if (state.Overheated)
            {
                type.Paint("过热", new Rect(heat.xMax + 11, heat.center.y - 10, 33, 20), 16, Red);
                PaintBoundAction(ShiftBindings.Label(state.Bindings[ShiftControl.Vent]), "按住散热",
                    new Vector2(heat.xMax + 51, heat.center.y), GaugePaper);
            }
        }

        private void PaintOverclockFeedback()
        {
            if (!state.OverclockActive) return;
            float pulse = .72f + .28f * Mathf.Sin(Time.unscaledTime * 9.5f);
            Color glow = Hex(0xF09B2E);
            float edge = Mathf.Min(view.x * .20f, 320f);
            draw.Gradient(new Rect(0, 0, edge, view.y),
                Alpha(glow, .14f * pulse), Alpha(glow, 0), Alpha(glow, 0), Alpha(glow, .18f * pulse));
            draw.Gradient(new Rect(view.x - edge, 0, edge, view.y),
                Alpha(glow, 0), Alpha(glow, .14f * pulse), Alpha(glow, .18f * pulse), Alpha(glow, 0));
        }

        private void PaintOverclockGauge()
        {
            float x = CombatInset;
            float y = view.y - (state.OverclockActive ? 192f : 154f);
            float barW = UsingLineHud ? 207f : 247f;
            bool active = state.OverclockActive;
            bool ready = state.ForkliftSummonReady;
            float level = Mathf.Clamp01(state.Overclock);

            // Soft frameless dark feather behind bottom-left cluster (ZERO boxy rectangle!)
            draw.Feather(new Rect(x - 42f, y - 44f, barW + 104f, 88f), Alpha(GaugeDark, .86f));
            if (active || ready)
            {
                float pulse = .74f + .26f * Mathf.Sin(Time.unscaledTime * 7.5f);
                draw.Feather(new Rect(x - 16f, y - 16f, barW + 64f, 52f), Alpha(active ? MenuAmber : MenuTeal, .24f * pulse));
            }

            // Subtle next mod milestone right above bar (frameless, crisp)
            string modHint = state.TacticalFrenzyActive
                ? "火力狂潮：射速暴涨免过热"
                : state.NextModKillsRemaining > 0
                    ? $"改装：再清 {state.NextModKillsRemaining} 台"
                    : state.NextModKillsRemaining < 0 ? "" : "改装就绪";
            type.Label(modHint, new Rect(x + 28, y - 28, 220, 18), 12.5f,
                state.TacticalFrenzyActive ? MenuAmber : Alpha(GaugePaper, .74f));

            // Floating forged Forklift icon + crisp title + percentage
            DrawGlyph(MillGlyph.Loader, new Vector2(x + 9, y + 12), 18,
                active ? MenuAmber : (ready ? MenuTeal : GaugePaper));

            string title = active
                ? $"武装叉车  {state.OverclockSeconds:0.0}s"
                : ready ? state.Bindings.Format("[{Summon}] 召唤叉车") : "叉车充能";
            Color titleTint = active ? MenuAmber : (ready ? MenuTeal : GaugePaper);
            displayType.Label(title, new Rect(x + 28, y - 6, 182, 22), 14.5f,
                titleTint, tracking: 0.8f, shadow: true);

            if (!active)
            {
                string pct = ready ? "就绪" : $"{Mathf.RoundToInt(level * 100)}%";
                type.Label(pct, new Rect(x + 28 + barW - 56, y - 6, 56, 20), 13.5f,
                    ready ? MenuTeal : GaugePaper, TextSide.Right);
            }

            var rail = new Rect(x + 28, y + 16, barW, (active || ready) ? 5f : 3.5f);
            Color fillCol = active ? MenuAmber : (ready ? MenuTeal : Color.Lerp(Hex(0x4E8E89), MenuTeal, level));
            GaugeRail(rail, level, fillCol);

            // Forklift Armored Chassis Durability Bar (absorbs 100% of incoming damage while driving!)
            if (active && state.ForkliftDurabilityMax > 0)
            {
                var durRail = new Rect(x + 28, y + 28, barW, 4.5f);
                Color durCol = state.ForkliftDurability > 0.3f ? MenuTeal : Red;
                GaugeRail(durRail, state.ForkliftDurability, durCol);
                type.Label($"护甲耐久 {state.ForkliftDurabilityValue}/{state.ForkliftDurabilityMax}",
                    new Rect(x + 28, y + 34, barW, 16), 11.5f, durCol, TextSide.Right);
            }

            if (ready)
            {
                Register("summon_forklift", new Rect(x, y - 10, barW + 36, 36), "summon_forklift");
            }

            // Frameless 4-Weapon Floating Icons when driving Armed Forklift
            if (state.Driving && state.OverclockActive)
            {
                PaintForkliftWeaponBar();
            }

            // Frameless DMC-Style Rampage Rank Letter on right-mid
            if (state.StyleTier >= 1)
            {
                PaintRampageRankBadge();
            }

            // Frameless Left-Mid TFT Industrial Synergy Tracker & Circuit Puzzle Guide
            PaintSynergyTracker();
            PaintCircuitPuzzleHud();

            // Punchy multi-kill combo stamp on right-mid when chaining >= 2 kills
            if (state.KillCombo >= 2 && state.ComboNormalized > 0f)
            {
                float cx = view.x - CombatInset - 156f;
                float cy = view.y - 214f;
                var stamp = new Rect(cx, cy, 156, 46);
                ConsoleSlice(active ? LiveLatchArt : KeyArt, stamp, new Vector2(14, 14), Color.white);
                Color ink = active ? StampInk : MenuAmber;
                displayType.Label($"连破 ×{state.KillCombo}", new Rect(stamp.x + 12, stamp.y + 4, stamp.width - 24, 30),
                    20f, ink, TextSide.Center, tracking: 1.2f, shadow: !active);
                draw.Fill(new Rect(stamp.x + 10, stamp.yMax - 6, (stamp.width - 20) * state.ComboNormalized, 3f),
                    active ? StampInk : MenuAmber);
            }
        }

        private void GaugeRail(Rect r, float fill, Color tint, float trail = 0f)
        {
            var rim = new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4);
            if (!UsingLineHud) draw.Plate(rim, 3, Alpha(GaugeMetal, .66f), Alpha(GaugeDark, .98f), Alpha(GaugeMute, .44f));
            draw.Fill(r, Alpha(GaugeDark, .97f));
            if (trail > fill)
                draw.Fill(new Rect(r.x, r.y, r.width * trail, r.height), Alpha(Hex(0xC76D4A), .82f));
            float width = r.width * Mathf.Clamp01(fill);
            if (width <= .01f) return;

            Color lit = Color.Lerp(tint, Color.white, .17f);
            Color shade = Color.Lerp(tint, GaugeDark, .27f);
            draw.Gradient(new Rect(r.x, r.y, width, r.height), lit, tint, shade, tint);
            draw.Fill(new Rect(r.x + width - Mathf.Min(width, 1.7f), r.y, Mathf.Min(width, 1.7f), r.height), lit);
        }

        private void PaintEquipment()
        {
            float right = view.x - CombatInset;
            bool useSkills = !state.Driving || state.Reflow != null || state.OverclockActive;
            float dock = right - (!useSkills ? 185 : UsingLineHud ? 386 : 418);
            float y = view.y - 96;
            if (useSkills)
                draw.Feather(new Rect(dock - 48, y - 56, right - dock + 104, 138), Alpha(GaugeDark, .85f));
            else
                PaintHudBacking(new Rect(dock - 8, y - 28, right - dock + 17, 69), .88f);
            if (!UsingLineHud) PaintEquipmentMount(dock, right, y + 47);

            if (useSkills)
            {
                var origin = new Vector2(dock + 34, y - 6);
                PaintAbility(origin, MillGlyph.Pulse, ShiftControl.Pulse,
                    state.PulseCooldown, 1f - state.PulseCooldown / state.PulseChargeTime, false, false);

                bool armed = state.AnchorSeconds > 0 || state.Reflow?.PadLive == true;
                float reelTime = state.Reeling || state.Reflow?.PadLive == true ? 0 : state.AnchorSeconds > 0 ? state.AnchorSeconds : state.ReelCooldown;
                float reelLevel = state.Reflow?.PadLive == true ? 1 : armed ? state.AnchorSeconds / state.AnchorLife
                    : 1f - state.ReelCooldown / state.ReelChargeTime;
                float spacing = UsingLineHud ? 68 : 76;
                PaintAbility(origin + Vector2.right * spacing, MillGlyph.Reel, ShiftControl.Reel,
                    reelTime, reelLevel, armed, state.Reeling);
                PaintAbility(origin + Vector2.right * (spacing * 2), MillGlyph.Crane, ShiftControl.Crane,
                    state.CraneCooldown, 1f - state.CraneCooldown / state.CraneChargeTime,
                    state.CraneCooldown <= 0f && (state.Heat >= .5f || state.Reflow?.FurnaceHot == true || state.GearSettings.SkillChoice(2) == 2),
                    state.CraneAiming || state.CraneInFlight);

                if (state.Reflow != null)
                {
                    PaintReflowSkillName(ShiftControl.Pulse, origin);
                    PaintReflowSkillName(ShiftControl.Reel, origin + Vector2.right * spacing);
                    PaintReflowSkillName(ShiftControl.Crane, origin + Vector2.right * (2 * spacing));
                }

                float divider = dock + (UsingLineHud ? 210 : 234);
                draw.Gradient(new Rect(divider, y - 35, 1, 68), Alpha(GaugeMetal, 0), Alpha(GaugeMetal, 0),
                    Alpha(GaugeMetal, .66f), Alpha(GaugeMetal, .66f));
            }

            if (state.Driving)
            {
                DrawGlyph(MillGlyph.Loader, new Vector2(right - 143, y + 1), 44, Color.Lerp(GaugePaper, state.ActiveModuleTint, .32f));
            }
            else
            {
                int wCol = state.ActiveModule switch
                {
                    ModuleKind.Saw => 1,
                    ModuleKind.Arc => 2,
                    ModuleKind.Grenade => 3,
                    _ => 0
                };
                var wRect = new Rect(right - 172, y - 27, 56, 56);
                DrawSkillWeaponIcon(wCol, 1, wRect, Color.white);
            }
            string name = state.Driving ? state.LoaderTag : state.ModuleName;
            type.Paint(name, new Rect(right - 114, y - 16, 111, 31), 22, GaugePaper, TextSide.Right);
            if (state.Recovery != null) return;

            string key = ShiftBindings.Label(state.Bindings[state.Driving ? ShiftControl.Interact : ShiftControl.Melee]);
            string action = state.Driving ? "下车" : "近战";
            float labelWidth = type.Measure(key, 15) + type.Measure(action, 16) + 16;
            PaintBoundAction(key, action, new Vector2(right - labelWidth - 4, y + 30), GaugeMute);
        }

        private void PaintEquipmentMount(float leftEnd, float rightEnd, float y)
        {
            var bed = new Rect(leftEnd, y - 2, rightEnd - leftEnd, 5);
            draw.Gradient(bed, Alpha(GaugeDark, 0), Alpha(GaugeMetal, .78f), Alpha(GaugeDark, .92f), Alpha(GaugeDark, 0));
            draw.Gradient(new Rect(leftEnd + 5, y - 2, bed.width - 12, 1), Alpha(GaugeMetal, 0), Alpha(GaugePaper, .70f),
                Alpha(GaugePaper, .70f), Alpha(GaugeMetal, 0));
            draw.Stroke(new Vector2(rightEnd - 9, y - 2), new Vector2(rightEnd - 3, y - 8), 1.5f, Alpha(GaugeMetal, .9f));
            MountPin(new Vector2(rightEnd - 2, y - 9), .8f);
        }

        private static Texture2D skillWeaponSheet;

        private void DrawSkillWeaponIcon(int col, int row, Rect rect, Color tint)
        {
            if (skillWeaponSheet == null)
                skillWeaponSheet = Resources.Load<Texture2D>("NightShift/UI/SkillWeaponIcons_Sheet");
            // Beveled dark gunmetal socket backing with crisp machined-steel rim
            var box = new Rect(rect.x - 3, rect.y - 3, rect.width + 6, rect.height + 6);
            draw.Fill(box, Alpha(Hex(0x141211), 0.78f));
            Color rim = Alpha(GaugeMetal, 0.58f);
            draw.Fill(new Rect(box.x, box.y, box.width, 1.5f), rim);
            draw.Fill(new Rect(box.x, box.yMax - 1.5f, box.width, 1.5f), rim);
            draw.Fill(new Rect(box.x, box.y, 1.5f, box.height), rim);
            draw.Fill(new Rect(box.xMax - 1.5f, box.y, 1.5f, box.height), rim);
            if (skillWeaponSheet != null)
            {
                // Unity Texture UV y=0 is bottom row (row==1 weapons), y=0.5 is top row (row==0 skills)
                float v0 = row == 0 ? 0.5f : 0f;
                draw.ArtRegion(skillWeaponSheet, rect, new Rect(col * 0.25f, v0, 0.25f, 0.5f), tint);
            }
        }

        private void PaintAbility(Vector2 origin, MillGlyph glyph, ShiftControl bind, float remaining, float fraction,
            bool primed, bool busy)
        {
            bool counting = remaining > .001f && !busy;
            Color signal = SkillSignal(bind, primed || busy ? GaugeAmber : GaugePaper);
            int sCol = glyph == MillGlyph.Pulse ? 0 : (glyph == MillGlyph.Reel ? 1 : 2);
            var iconRect = new Rect(origin.x - 24, origin.y - 26, 48, 48);
            Color iconTint = counting && !primed ? Alpha(Color.white, 0.42f) : (primed || busy ? Color.Lerp(Color.white, GaugeAmber, 0.22f) : Color.white);
            DrawSkillWeaponIcon(sCol, 0, iconRect, iconTint);

            bool guided = sCol == 0 && state.SuggestPulse;
            if (guided) GuideRing(iconRect.center, 31);
            if (counting && !primed)
                draw.Arc(iconRect.center, 24, 2.3f,-90,360f*Mathf.Clamp01(1-fraction),Alpha(GaugeAmber,.88f));
            if (state.Reflow == null)
                type.Label(EquippedSkill(sCol),new Rect(origin.x-33,origin.y-53,66,20),14f,
                    guided ? GaugeAmber : Alpha(GaugePaper,counting ? .69f : 1f),TextSide.Center);

            var channel = new Rect(origin.x - 19, origin.y + 24, 38, 2.5f);
            draw.Fill(channel, Alpha(GaugeMetal, .45f));
            var charge = new Rect(channel.x, channel.y, channel.width * Mathf.Clamp01(fraction), channel.height);
            draw.Fill(charge, Alpha(signal, counting ? .8f : .94f));
            if (primed || busy) draw.Diamond(new Vector2(channel.x - 7, channel.center.y), 2.5f, GaugeAmber);
            PaintChargeReturn(glyph, channel, counting && !primed || busy);
            if (counting)
            {
                // Centered bold cooldown badge INSIDE the icon socket (never overlaps frame border!)
                draw.Fill(new Rect(origin.x - 14, origin.y - 12, 28, 22), Alpha(Hex(0x12100F), 0.78f));
                type.Label(Mathf.CeilToInt(remaining).ToString(), new Rect(origin.x - 16, origin.y - 12, 32, 22),
                    17, GaugeAmber, TextSide.Center);
            }

            string key = ShiftBindings.Label(state.Bindings[bind]);
            type.Paint(key, new Rect(origin.x - 34, origin.y + 28, 68, 20), 16,
                counting ? GaugeMute : signal, TextSide.Center);
        }

        private Color SkillSignal(ShiftControl control, Color fallback)
        {
            switch (control)
            {
                case ShiftControl.Pulse when state.GearSettings.SkillChoice(0) == 2:
                case ShiftControl.Reel when state.GearSettings.SkillChoice(1) == 2:
                    return Teal;
                case ShiftControl.Crane when state.GearSettings.SkillChoice(2) == 2:
                    return GaugeAmber;
                default:
                    return fallback;
            }
        }

        private void PaintChargeReturn(MillGlyph glyph, Rect channel, bool charging)
        {
            const float sweep = .28f;
            float now = Time.unscaledTime;
            ref AbilitySignal signal = ref abilitySignals[(int)glyph];
            if (signal.Charging && !charging) signal.ReadyUntil = now + sweep;
            signal.Charging = charging;
            float remaining = Mathf.Clamp01((signal.ReadyUntil - now) / sweep);
            if (charging || remaining <= 0) return;

            float x = Mathf.Lerp(channel.x, channel.xMax - 10, 1 - remaining);
            draw.Feather(new Rect(x - 2, channel.y - 3, 14, channel.height + 6), Alpha(GaugePaper, remaining * .96f));
            draw.Fill(new Rect(x + 3, channel.y - .5f, 5, channel.height + 1), Alpha(Color.white, remaining));
        }

        private static MillGlyph WeaponGlyph(ModuleKind type) => type switch
        {
            ModuleKind.Saw => MillGlyph.Saw,
            ModuleKind.Arc => MillGlyph.Arc,
            ModuleKind.Grenade => MillGlyph.Grenade,
            _ => MillGlyph.Rivet
        };

        private void MountPin(Vector2 p, float opacity)
        {
            draw.Diamond(p, 2.9f, Alpha(GaugeDark, opacity));
            draw.Stroke(p + new Vector2(-1.5f, 1.1f), p + new Vector2(1.5f, -1.1f), 1.15f, Alpha(GaugePaper, opacity));
        }

        private void PaintBoundAction(string key, string label, Vector2 position, Color tint)
        {
            float size = type.Measure(key, 15);
            var cap = new Rect(position.x, position.y - 10, size + 12, 20);
            PaintCombatKey(key, cap, tint, 15);
            type.Paint(label, new Rect(cap.xMax + 6, cap.y, type.Measure(label, 16) + 3, cap.height), 16, tint);
        }

        private void PaintCombatKey(string key, Rect r, Color tint, float size)
        {
            draw.Plate(r, 5, Alpha(GaugeDark, .80f), Alpha(GaugeDark, .42f), Alpha(GaugeMetal, .68f));
            type.Paint(key, r, size, tint, TextSide.Center);
        }

        private void PaintPrompts()
        {
            string text = state.Driving ? state.LoaderTool : state.InteractLabel;
            string key = state.Driving ? (state.LoaderPromptAction ? "左键" : null) : state.InteractKey;
            if (!state.Driving && state.CraneAiming)
            {
                text = state.Heat >= .5f ? "松手连砸" : "松手落锤";
                key = ShiftBindings.Label(state.Bindings[ShiftControl.Crane]);
            }

            float y = (state.Driving && state.OverclockActive) ? view.y - 148f : view.y - 133f;
            bool warMachine = state.Driving && state.OverclockActive;
            bool showScoop = !warMachine && (state.Recovery != null || state.Breakout != null ? state.LoaderThrows == 0 : state.Elapsed < 4);
            bool show = !warMachine && !string.IsNullOrEmpty(text) && text != "拆武器" && (text != "按住铲起" || showScoop);
            if (show && (!state.LoaderPromptAction || state.Driving || !GateLabelVisible()))
                PromptStrip(text, key, y, state.Driving ? 0 : state.InteractProgressNormalized);
            else if (!show && !string.IsNullOrWhiteSpace(state.Hint) && state.Hint != state.Objective && state.Hint != state.GateAction)
                PromptStrip(state.Hint, null, y, 0);
        }

        private void PromptStrip(string value, string key, float y, float progress)
        {
            bool action = !string.IsNullOrEmpty(key);
            float size = action ? 21 : 18;
            float keyWidth = action ? Mathf.Clamp(type.Measure(key, 16) + 13f, 27f, 88f) : 0f;
            float width = Mathf.Clamp(type.Measure(value, size) + 33f + (action ? keyWidth + 10f : 0), 104, 830);
            var r = new Rect((view.x - width) * .5f, y, width, 36);
            PaintHudBacking(r, action ? .88f : .80f);
            float textX = r.x + (action ? keyWidth + 25 : 7);
            if (action) PaintCombatKey(key, new Rect(r.x + 12, r.y + 6, keyWidth, 24), GaugeAmber, 16);
            type.Paint(value, new Rect(textX, r.y, r.xMax - textX - 7, r.height), size,
                action ? GaugePaper : GaugeMute, action ? TextSide.Left : TextSide.Center);
            if (progress > 0)
                GaugeRail(new Rect(r.x + 12, r.yMax + 1, r.width - 24, 2), progress, GaugeAmber);
        }

        private void PaintReticle()
        {
            Vector2 point = MousePoint();
            if (!all.Contains(point) || PauseHotRect.Contains(point)) return;
            bool aiming = state.AimHeld;
            Color shadow = Alpha(GaugeDark, .93f);
            Color color = aiming ? GaugeAmber : GaugePaper;
            float inner = aiming ? 9f : 6f;
            float outer = aiming ? 15f : 11f;
            ReticleStem(point, Vector2.left, inner, outer, color, shadow);
            ReticleStem(point, Vector2.right, inner, outer, color, shadow);
            ReticleStem(point, Vector2.up, inner, outer, color, shadow);
            ReticleStem(point, Vector2.down, inner, outer, color, shadow);
            draw.Diamond(point, 2.8f, shadow);
            draw.Diamond(point, 1.4f, color);

            float remaining = Mathf.Clamp01((hitUntil - Time.unscaledTime) / Mathf.Max(.001f, hitSpan));
            if (remaining <= 0) return;
            float spread = (1f - remaining) * 5;
            for (int i = 0; i < 4; i++)
            {
                var direction = new Vector2(i < 2 ? 1 : -1, i % 2 == 0 ? 1 : -1).normalized;
                ReticleStem(point, direction, 10 + spread, 18 + spread, Alpha(hitColor, remaining), Alpha(shadow, remaining));
            }
        }

        private void ReticleStem(Vector2 p, Vector2 dir, float close, float far, Color tint, Color shadow)
        {
            Vector2 a = p + dir * close;
            Vector2 b = p + dir * far;
            draw.Stroke(a, b, 3.65f, shadow);
            draw.Stroke(a, b, 1.65f, tint);
        }

        private static WorkshopPiece ModArtFor(RunModId id)
        {
            switch (id)
            {
                case RunModId.ColdForge: return WorkshopPiece.PodScatter;
                case RunModId.TwinHammer: return WorkshopPiece.DropHammer;
                case RunModId.EmpDrop: return WorkshopPiece.Grenade;
                case RunModId.ChainArc: return WorkshopPiece.ArcChain;
                case RunModId.FlameScoop: return WorkshopPiece.BurstPin;
                case RunModId.OverloadFuel: return WorkshopPiece.ArcOverload;
                case RunModId.HighVoltageCharge: return WorkshopPiece.PodRelay;
                default: return WorkshopPiece.Shield;
            }
        }

        private void PaintModDraft()
        {
            RunModCard[] draft = state.RunModDraft;
            if (draft == null || draft.Length == 0) return;

            // Cinematic darkened backdrop with subtle warm radial spotlight (TFT / Golden Spatula Hextech vibe!)
            draw.Fill(all, Alpha(Black, .72f));
            draw.Feather(new Rect(view.x * .14f, view.y * .10f, view.x * .72f, view.y * .80f), Alpha(MenuAmber, .07f));

            int count = Mathf.Min(3, draft.Length);
            float cardW = 328f;
            float cardH = 468f;
            float gap = 36f;
            float totalW = cardW * count + gap * (count - 1);
            float startX = (view.x - totalW) * .5f;
            float cardY = (view.y - cardH) * .5f - 36f;

            bool occupied=state.ModSlots!=null && state.ModSlots[3]!=null;
            displayType.Label(state.ModRare ? "稀有强化" : "选择强化", new Rect(0,cardY-83,view.x,45),35,
                GaugePaper, TextSide.Center, tracking:2.6f, shadow:true);
            if (occupied)
                type.Label(state.ModSlots[4]==null ? "点选要换下的强化" : "选中在用的强化，再点备用即可交换",
                    new Rect(0,cardY-36,view.x,22),16,MenuMuted,TextSide.Center);

            for (int i = 0; i < count; i++)
            {
                RunModCard card = draft[i];
                string pickId = "mod:pick:" + i;
                var hitRect = new Rect(startX + i * (cardW + gap), cardY, cardW, cardH);
                Register(pickId, hitRect, pickId);
                float focus = FocusAmount(pickId);

                Color tierColor = card.Tier == 2 ? Hex(0x74EEFF) : (card.Tier == 1 ? MenuAmber : Hex(0x9ED8D6));
                float lift = focus * 14f;
                var r = new Rect(hitRect.x - focus * 4f, hitRect.y - lift, hitRect.width + focus * 8f, hitRect.height + focus * 8f);

                // Hover radiant aura behind the sculpted metallic monolith
                if (focus > .02f)
                {
                    draw.Feather(new Rect(r.x - 24f, r.y - 20f, r.width + 48f, r.height + 40f), Alpha(tierColor, .34f * focus));
                }

                // 1. Baked Sculpted Silver / Gold / Prismatic Hextech-Industrial Tablet (from HexAugmentFrames.png)
                if (hexAugmentArt != null)
                {
                    float u0 = Mathf.Clamp(card.Tier, 0, 2) / 3f;
                    draw.ArtRegion(hexAugmentArt, r, new Rect(u0, 0f, 1f / 3f, 1f), Color.white);
                }
                else
                {
                    ConsoleSlice(SurfaceArt, r, new Vector2(24, 24), Color.white);
                }

                // 2. Huge Centered Hand-Inked WorkshopArt Illustration inside the Glowing Hex Medallion!
                float medCy = r.y + r.height * 0.31f;
                float artSize = 148f + focus * 10f;
                var artRect = new Rect(r.center.x - artSize * .5f, medCy - artSize * .5f, artSize, artSize);
                draw.Part(WorkshopArt.Get(ModArtFor(card.Id)), artRect, Color.white);

                // 3. Bold Centered Serif Title right above the ornate diamond divider
                displayType.Label(card.Title, new Rect(r.x + 26f, r.y + r.height * 0.525f, r.width - 52f, 36f),
                    24.5f, focus > .05f ? Color.Lerp(GaugePaper, tierColor, .35f) : GaugePaper,
                    TextSide.Center, tracking: 1.2f, shadow: true);

                type.Label(card.Trade,new Rect(r.x+16,r.y+300,r.width-32,23),15f,tierColor,TextSide.Center);
                type.Paint(card.Summary, new Rect(r.x+30,r.y+326,r.width-60,61),
                    16.5f,Alpha(GaugePaper,.95f),TextSide.Center,maxLines:3,top:true);
                string meta = card.Temporary ? card.Tag : $"{card.Tag}  ·  {card.NextRank} 级";
                type.Label(meta, new Rect(r.x+24,r.yMax-81,r.width-48,22),15,tierColor,TextSide.Center);
                string hintText = TouchLayout ? "装上" : $"[{i+1}]  装上";
                type.Label(hintText,new Rect(r.x+24,r.yMax-57,r.width-48,21),15,
                    focus>.05f ? GaugePaper : MenuMuted,TextSide.Center);
                bool used=state.ModRare || state.RunModRerolled != null && i < state.RunModRerolled.Length && state.RunModRerolled[i];
                if (state.ModRare) continue;
                var rrRect = new Rect(hitRect.center.x - 78f, hitRect.yMax + 16f, 156f, 48f);
                string rrId = "mod:reroll:" + i;
                if (!used) Register(rrId, rrRect, rrId);
                float rrFocus = used ? 0f : FocusAmount(rrId);

                ConsoleSlice(rrFocus > .05f ? LiveLatchArt : LatchArt, rrRect, new Vector2(12, 12),
                    Alpha(Color.white, used ? .38f : (rrFocus > .05f ? 1f : .88f)));
                displayType.Label(used ? "已刷新" : "换一张", rrRect, 17f,
                    used ? Alpha(MenuMuted, .6f) : (rrFocus > .05f ? Hex(0x181716) : GaugePaper),
                    TextSide.Center, tracking: 1.0f);
            }
            if (state.ModSlots==null || state.ModSlots[0]==null) return;
            float railY=cardY+cardH+(state.ModRare?38:98);
            float slotW=(totalW-64)/6;
            for(int n=0;n<6;n++)
            {
                bool reserve=n>=4, selected=occupied && state.ModSwap==n;
                string id="mod:swap:"+n;
                var slot=new Rect(startX+n*(slotW+10)+(reserve?14:0),railY,slotW,56);
                bool filled=state.ModSlots[n]!=null;
                if(filled && occupied)Register(id,slot,id);
                var accent=reserve ? MenuTeal : MenuAmber;
                if(n==0 || n==4) type.Label(reserve ? "备用" : "在用",
                    new Rect(slot.x,railY-27,slotW,24),16,accent);
                ConsoleSlice(selected ? LiveLatchArt : LatchArt,slot,new Vector2(14,14),
                    Alpha(Color.white,filled?1:.48f));
                type.Label(state.ModSlots[n] ?? "空",slot,17,selected ? StampInk :
                    !filled ? GaugeMute : FocusAmount(id)>.05f ? accent : GaugePaper, TextSide.Center);
            }
        }

        private void PaintForkliftWeaponBar()
        {
            // Pure frameless floating hand-inked WorkshopArt icons (zero ugly tiny SVGs, zero boxes!)
            float spacing = 78f;
            float totalW = spacing * 3f + 48f;
            float x0 = (view.x - totalW) * .5f + 24f;
            float y = view.y - 84f;

            draw.Feather(new Rect(x0 - 54f, y - 36f, totalW + 108f, 94f), Alpha(GaugeDark, .84f));
            PaintFramelessForkMove(new Vector2(x0, y), WorkshopPiece.PodScatter, "左键", "机炮", 1f);
            PaintFramelessForkMove(new Vector2(x0 + spacing, y), WorkshopPiece.BurstPin, "右键", "重铲", state.ForkliftCleaveReady);
            PaintFramelessForkMove(new Vector2(x0 + spacing * 2f, y), WorkshopPiece.ReboundSpindle, state.Bindings.Format("{Dash}"), "冲锋", state.LoaderDashReady);
            PaintFramelessForkMove(new Vector2(x0 + spacing * 3f, y), WorkshopPiece.PodMagnet, state.Bindings.Format("{Salvage}"), "火箭", state.ForkliftRocketReady);
        }

        private void PaintFramelessForkMove(Vector2 origin, WorkshopPiece art, string key, string label, float ready)
        {
            bool live = ready >= 0.995f;
            var iconRect = new Rect(origin.x - 22f, origin.y - 22f, 44f, 44f);
            draw.Part(WorkshopArt.Get(art), iconRect, Alpha(Color.white, live ? 1f : .42f));
            var bar = new Rect(origin.x - 17f, origin.y + 23f, 34f, 2.5f);
            draw.Fill(bar, Alpha(GaugeDark, .65f));
            draw.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(ready), bar.height), live ? MenuAmber : MenuTeal);
            type.Label(key, new Rect(origin.x - 24f, origin.y + 28f, 48f, 18f), 13.5f, live ? MenuAmber : GaugeMute, TextSide.Center);
            type.Label(label, new Rect(origin.x - 26f, origin.y - 38f, 52f, 16f), 12f, Alpha(GaugePaper, live ? .88f : .45f), TextSide.Center);
        }

        private void PaintRampageRankBadge()
        {
            // Frameless floating high-craft rank stamp on right edge
            float rx = view.x - CombatInset - 118f;
            float ry = 104f;
            Color rankTint = state.StyleTier >= 4 ? MenuAmber : (state.StyleTier >= 2 ? MenuTeal : GaugePaper);
            string rankName = state.StyleTier == 5 ? "失控暴走" :
                state.StyleTier == 4 ? "极速清场" :
                state.StyleTier == 3 ? "火力全开" :
                state.StyleTier == 2 ? "连战压制" : "进入节奏";

            draw.Feather(new Rect(rx - 22f, ry - 12f, 152f, 92f), Alpha(GaugeDark, .76f));
            displayType.Label(state.StyleLetter, new Rect(rx, ry, 54f, 48f), 44f, rankTint, TextSide.Center, shadow: true);
            displayType.Label(rankName, new Rect(rx + 56f, ry + 10f, 70f, 20f), 13.5f, GaugePaper, shadow: true);
            type.Label($"+{state.StyleTier * 4}% 移速", new Rect(rx + 56f, ry + 32f, 70f, 18f), 12f, GaugeMute);
            GaugeRail(new Rect(rx + 8f, ry + 56f, 108f, 3f), state.StyleNormalized, rankTint);
        }

        private void PaintSynergyTracker()
        {
            int shown = 0;
            float x = CombatInset;
            float y = 138f;

            for (int i = 0; i < 4; i++)
            {
                int c = i == 0 ? state.SynergyFurnace : i == 1 ? state.SynergyArc : i == 2 ? state.SynergyMissile : state.SynergyHeavy;
                if (c <= 0) continue;
                Color col = c >= 4 ? Hex(0x74EEFF) : (c >= 2 ? MenuAmber : GaugeMute);
                float rowY = y + shown * 30f;
                draw.Feather(new Rect(x - 16f, rowY - 4f, 148f, 28f), Alpha(GaugeDark, .72f));
                draw.Diamond(new Vector2(x + 6f, rowY + 10f), c >= 2 ? 4.5f : 3.2f, col);
                displayType.Label(i==0?"熔炉":i==1?"电弧":i==2?"导弹":"重装", new Rect(x + 18f, rowY, 54f, 22f), 14.5f, c >= 2 ? GaugePaper : GaugeMute, shadow: true);
                displayType.Label(c>=4 ? "满级" : c<2 ? "1/2" : c==2 ? "2/4" : "3/4", new Rect(x + 74f, rowY, 44f, 22f), 14.5f, col, TextSide.Right, shadow: true);
                shown++;
            }
        }

        private void PaintCircuitPuzzleHud()
        {
            float topY = !string.IsNullOrEmpty(state.BossName) ? 124f : 88f;
            if (state.CircuitShorted)
            {
                float w = 260f;
                var r = new Rect((view.x - w) * .5f, topY, w, 24f);
                draw.Feather(new Rect(r.x - 24f, r.y - 4f, r.width + 48f, 32f), Alpha(GaugeDark, .82f));
                displayType.Label("高压回路已短路 · 敌军破盾瘫痪", r, 14f, MenuTeal, TextSide.Center, shadow: true);
                return;
            }
            if (!state.CircuitShieldActive || !state.ActiveCircuitNodePos.HasValue) return;

            // Top-subline puzzle instruction (auto-offset below Boss HP bar so it NEVER overlaps!)
            string line = $"配电破盾回路：按序激活节点 {state.CircuitNextIndex} / 3";
            var topR = new Rect((view.x - 290f) * .5f, topY, 290f, 22f);
            draw.Feather(new Rect(topR.x - 24f, topR.y - 4f, topR.width + 48f, 30f), Alpha(GaugeDark, .80f));
            displayType.Label(line, topR, 14f, MenuAmber, TextSide.Center, shadow: true);

            // World-space floating numbered marker over the active 1/2/3 pylon!
            if (TargetCamera != null)
            {
                Vector3 screenPt = TargetCamera.WorldToScreenPoint(state.ActiveCircuitNodePos.Value + Vector3.up * 2.65f);
                if (screenPt.z > 0f)
                {
                    Vector2 p = ToLocal(screenPt);
                    p.x = Mathf.Clamp(p.x, 60f, view.x - 60f);
                    p.y = Mathf.Clamp(p.y, 120f, view.y - 120f);
                    draw.Feather(new Rect(p.x - 32f, p.y - 20f, 64f, 40f), Alpha(MenuAmber, .36f));
                    displayType.Label($"节点 {state.CircuitNextIndex}", new Rect(p.x - 42f, p.y - 14f, 84f, 28f),
                        16f, GaugePaper, TextSide.Center, shadow: true);
                }
            }
        }

        private void PaintGateChoice()
        {
            draw.Fill(all, Alpha(Black, .74f));
            draw.Feather(new Rect(view.x * .14f, view.y * .10f, view.x * .72f, view.y * .80f), Alpha(MenuAmber, .08f));

            float cardW = 356f;
            float cardH = 472f;
            float gap = 56f;
            float startX = (view.x - (cardW * 2f + gap)) * .5f;
            float cardY = (view.y - cardH) * .5f - 8f;

            bool upgrade = state.SafePerk != null;
            displayType.Label(upgrade ? "选一条路，装上改造" : "下一关走哪条路？", new Rect(0, cardY - 82f, view.x, 42f), 34f,
                GaugePaper, TextSide.Center, tracking: 2.6f, shadow: true);
            type.Label(state.GearSettings.SaveFailed ? "存档失败，请重试" : state.NextPlant ?? "",
                new Rect(0, cardY - 36f, view.x, 22f), 16f, MenuMuted, TextSide.Center);

            PaintSectorGateCard(new Rect(startX, cardY, cardW, cardH), "gate:safe", 1,
                WorkshopPiece.Shield, "维修通道", "叉车充能 +35%", "首波后选择强化",
                state.SafePerk ?? "常规敌群", "[1]");

            PaintSectorGateCard(new Rect(startX + cardW + gap, cardY, cardW, cardH), "gate:risk", 2,
                WorkshopPiece.DropHammer, "精英通道", "首波后选稀有强化", upgrade ? "不能刷新  ·  第二波有 2 台精英" : "第二波有 2 台精英",
                state.DangerPerk ?? "稀有强化不能刷新", "[2]");

            // Clean bottom option to exit to receipt if player wants to wrap up
            bool showSlots = upgrade && !string.IsNullOrEmpty(state.Perks);
            if (showSlots)
                type.Label(state.Perks,new Rect(0,cardY+cardH+6,view.x,26),17f,GaugePaper,TextSide.Center);
            var exitR = new Rect((view.x - 160f) * .5f, cardY + cardH + (showSlots ? 36f : 22f), 160f, 36f);
            Register("gate:result", exitR, "gate:result");
            float ef = FocusAmount("gate:result");
            displayType.Label("本关结算", exitR, 15.5f, ef > .05f ? MenuAmber : MenuMuted, TextSide.Center);
        }

        private void PaintSectorGateCard(Rect hitRect, string id, int tier, WorkshopPiece art, string title, string reward, string desc, string tag, string key)
        {
            Register(id, hitRect, id);
            float focus = FocusAmount(id);
            Color tierColor = tier == 2 ? Hex(0x74EEFF) : MenuAmber;
            float lift = focus * 14f;
            var r = new Rect(hitRect.x - focus * 4f, hitRect.y - lift, hitRect.width + focus * 8f, hitRect.height + focus * 8f);

            if (focus > .02f)
                draw.Feather(new Rect(r.x - 24f, r.y - 20f, r.width + 48f, r.height + 40f), Alpha(tierColor, .34f * focus));

            if (hexAugmentArt != null)
                draw.ArtRegion(hexAugmentArt, r, new Rect(tier / 3f, 0f, 1f / 3f, 1f), Color.white);
            else
                ConsoleSlice(SurfaceArt, r, new Vector2(24, 24), Color.white);

            float medCy = r.y + r.height * 0.31f;
            float artSize = 152f + focus * 10f;
            draw.Part(WorkshopArt.Get(art), new Rect(r.center.x - artSize * .5f, medCy - artSize * .5f, artSize, artSize), Color.white);

            displayType.Label(title, new Rect(r.x + 24f, r.y + r.height * 0.525f, r.width - 48f, 36f),
                25f, focus > .05f ? Color.Lerp(GaugePaper, tierColor, .35f) : GaugePaper, TextSide.Center, tracking: 1.2f, shadow: true);
            type.Label(reward, new Rect(r.x + 24f, r.y + r.height * .65f, r.width - 48f, 27f),
                20f, GaugePaper, TextSide.Center);
            type.Label(desc, new Rect(r.x + 24f, r.y + r.height * .715f, r.width - 48f, 24f),
                17f, Alpha(GaugePaper, .92f), TextSide.Center);
            type.Label(tag, new Rect(r.x + 24f, r.yMax - 92f, r.width - 48f, 22f), 15f, tierColor, TextSide.Center);
            type.Label(TouchLayout ? "选择" : key, new Rect(r.x + 24f, r.yMax - 60f, r.width - 48f, 20f),
                13.5f, focus > .05f ? GaugePaper : Alpha(MenuMuted, .75f), TextSide.Center);
        }
    }
}
