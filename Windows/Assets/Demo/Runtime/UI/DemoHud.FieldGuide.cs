using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private string EquippedSkill(int slot) => SkillNames[slot, state.GearSettings.SkillChoice(slot)];

        private void PaintCombatCue()
        {
            if (!state.Campaign || TargetCamera == null) return;
            PaintRadar();
            if (state.SuggestPulse)
            {
                string verb = TouchLayout ? "点" : state.Bindings.Format("按 {Pulse}  ");
                YardMark(state.PulsePoint, verb + EquippedSkill(0), GaugeAmber, 220, 85);
            }
            else if (state.HasRouteMark)
                YardMark(state.RoutePoint, state.RouteLabel, GaugeAmber);
            if (string.IsNullOrEmpty(state.BattleNote)) return;

            float w = type.Measure(state.BattleNote, 21) + 50;
            float y = view.y - (TouchLayout ? 285f : 195f);
            var strip = new Rect((view.x-w)*.5f, y, w, 35);
            draw.Feather(new Rect(strip.x-20, strip.y-10, w+40, 55), Alpha(GaugeDark,.96f));
            type.Label(state.BattleNote, strip, 21, GaugePaper, TextSide.Center);
        }

        private void PaintRadar()
        {
            // Stay above the desktop synergy rows, or below the touch life and charge bars.
            Vector2 center = new Vector2(CombatInset + 55, 74);
            float radius = 54;
            if (TouchLayout)
            {
                var touch = inputOwner.TouchControls;
                float unit = touch.Unit / scale;
                center = ToLocal(new Vector2(touch.Safe.xMin, touch.Safe.yMax)) + new Vector2(115, 247) * unit;
                radius = 67 * unit;
            }

            var face = Hex(0x141E20);
            var rim = Alpha(GaugeMute, .59f);
            draw.Disc(center, radius + 2, Alpha(GaugeDark, .47f));
            draw.Disc(center, radius, Alpha(face, .68f));
            draw.Arc(center, radius, 1.25f, 0, 360, rim);
            draw.Arc(center, radius * .5f, 1, 0, 360, Alpha(GaugePaper, .13f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                bool major = i % 3 == 0;
                draw.Stroke(center + dir * (radius - (major ? 6 : 3)), center + dir * radius,
                    major ? 2 : 1, i == 0 ? GaugeAmber : rim);
            }

            // Rotate the floor with the camera's yaw, without foreshortening distances.
            const float range = 30f;
            var cameraRight = TargetCamera.transform.right;
            var xAxis = new Vector2(cameraRight.x, cameraRight.z).normalized;
            var zAxis = new Vector2(xAxis.y, -xAxis.x);
            var player = state.RadarPlayer;
            float pixels = radius / range;
            Vector2 Heading(Vector3 v) => xAxis * v.x + zAxis * v.z;
            Vector2 Blip(Vector3 world, float pad)
            {
                var offset = Heading(world - player) * pixels;
                float d = offset.magnitude;
                if (d < .001f) return center;
                return center + offset * (Mathf.Clamp(d, pad + 5, radius - pad) / d);
            }

            // Clip each nearby wall to both the circular display and the actual hall corners.
            void Wall(Vector2 normal, float distance, Vector2 tangent, float along, float limit)
            {
                if (Mathf.Abs(distance) >= range) return;
                float span = Mathf.Sqrt(range * range - distance * distance);
                var basePoint = center + normal * (distance * pixels);
                draw.Stroke(basePoint - tangent * (Mathf.Min(span, limit + along) * pixels),
                    basePoint + tangent * (Mathf.Min(span, limit - along) * pixels), 2, rim);
            }
            if(state.SortingFloor!=null){
                var floor=state.SortingFloor;
                foreach(var r in floor.rooms)
                for(int x=r.x;x<r.x+r.w;x++)
                {
                    float dx=x+.5f-player.x;
                    if(Mathf.Abs(dx)>=range-1)continue;
                    float extent=Mathf.Sqrt((range-1)*(range-1)-dx*dx);
                    float lo=Mathf.Max(-extent,r.z-player.z),hi=Mathf.Min(extent,r.z+r.d-player.z);
                    if(hi>lo)draw.Stroke(center+(xAxis*dx+zAxis*lo)*pixels,center+(xAxis*dx+zAxis*hi)*pixels,
                        pixels+.18f,Alpha(GaugeMute,.25f));
                }
            }
            else {
            Wall(xAxis, DemoGame.MegaHalfX - player.x, zAxis, player.z, DemoGame.MegaHalfZ);
            Wall(zAxis, DemoGame.MegaHalfZ - player.z, xAxis, player.x, DemoGame.MegaHalfX);
            Wall(-xAxis, DemoGame.MegaHalfX + player.x, zAxis, player.z, DemoGame.MegaHalfZ);
            Wall(-zAxis, DemoGame.MegaHalfZ + player.z, xAxis, player.x, DemoGame.MegaHalfX);

            }
            Color danger = Hex(0xFF765C);
            for (int i = 0; i < state.RadarCount; i++)
            {
                var p = Blip(state.RadarEnemies[i], 4);
                draw.Diamond(p, 4.1f, face);
                draw.Diamond(p, 3.1f, danger);
            }
            // Both stations can line up on the rim at the far end of the hall. Keep their
            // bearings and move the nearer station inward rather than hiding one.
            var supply = Blip(state.RadarSupply.GetValueOrDefault(), 7);
            var elite = Blip(state.RadarElite.GetValueOrDefault(), 7);
            var boss = Blip(state.RadarBoss.GetValueOrDefault(), 9);
            if (state.RadarSupply.HasValue && state.RadarElite.HasValue && (supply - elite).sqrMagnitude < 15 * 15)
            {
                if ((state.RadarSupply.Value - player).sqrMagnitude < (state.RadarElite.Value - player).sqrMagnitude)
                    supply = center + (supply - center).normalized * (radius - 22);
                else elite = center + (elite - center).normalized * (radius - 22);
            }
            if (state.RadarSupply.HasValue && state.RadarBoss.HasValue && (supply - boss).sqrMagnitude < 16 * 16)
            {
                float bossRange = (boss - center).magnitude;
                supply = center + (supply - center).normalized * (bossRange + 16 <= radius - 7 ? bossRange + 16 : bossRange - 16);
            }
            if (state.RadarSupply.HasValue)
            {
                var p = supply;
                draw.Disc(p, 6.5f, face);
                draw.Stroke(p - Vector2.right * 5, p + Vector2.right * 5, 3, MenuTeal);
                draw.Stroke(p - Vector2.up * 5, p + Vector2.up * 5, 3, MenuTeal);
            }
            if (state.RadarElite.HasValue)
            {
                var p = elite;
                draw.Disc(p, 7, face);
                for (int i = -1; i <= 1; i += 2)
                {
                    var tip = p + new Vector2(0, i * 2.5f - 2);
                    draw.Stroke(tip + new Vector2(-4.5f, 4), tip, 2.5f, GaugeAmber);
                    draw.Stroke(tip + new Vector2(4.5f, 4), tip, 2.5f, GaugeAmber);
                }
            }
            if(state.RadarStation.HasValue)
            {
                var station = Blip(state.RadarStation.Value, 7);
                draw.Diamond(station, 5.8f, GaugeAmber);
                draw.Diamond(station, 2.8f, face);
            }
            if (state.RadarBoss.HasValue)
            {
                var p = boss;
                draw.Arc(p, 7.5f + Mathf.Sin(Time.unscaledTime * 5), 1.5f, 0, 360, danger);
                draw.Diamond(p, 5.5f, danger);
                draw.Diamond(p, 2, GaugePaper);
            }

            var facing = Heading(state.RadarForward).normalized;
            var side = new Vector2(-facing.y, facing.x);
            draw.Disc(center, 7, face);
            draw.Stroke(center - facing * 4 + side * 5, center + facing * 6, 3, GaugePaper);
            draw.Stroke(center - facing * 4 - side * 5, center + facing * 6, 3, GaugePaper);
            draw.Disc(center, 2, GaugePaper);
        }

        private void GuideRing(Vector2 point, float r)
        {
            float phase = Mathf.Repeat(Time.unscaledTime * 1.25f, 1);
            draw.Arc(point,r+phase*10,2f,0,360,Alpha(GaugeAmber,(1-phase)*.9f));
            for (int i=0; i<4; i++) draw.Arc(point,r,3f, i*90+20,50,GaugeAmber);
        }

        private void PaintFieldGuide(float x,float y)
        {
            if (!state.Campaign) return;
            float width = Mathf.Min(555,view.x - x - 46);
            draw.Feather(new Rect(x-74,y-64,width+152,550),Alpha(MenuDark,.93f));
            string mode = state.Driving ? "武装叉车" : state.ModuleName;
            type.Label(mode,new Rect(x,y,width,58),36,MenuPaper);
            string note = state.Driving ? (TouchLayout ? "按住右侧开火，点重铲或火箭" : state.Bindings.Format("左键开火，右键重铲，{Salvage} 发射火箭")) :
                state.ActiveModule == ModuleKind.Rivet
                    ? (TouchLayout ? "打破护甲后，点拆卸换上敌机的武器" : state.Bindings.Format("打破护甲后，按 {Salvage} 换上敌机的武器"))
                    : (TouchLayout ? "投掷后换回铆钉枪，拆下的武器直接装上" : state.Bindings.Format("右键投掷后换回铆钉枪，{Salvage} 拆下武器并换上"));
            type.Paint(note,new Rect(x,y+55,width,39),18,MenuMuted);
            IndustrialRule(x,y+93,width,true);
            for(int i=0;i<4;i++)
            {
                float ry = y+110+i*55;
                var key = i==3 ? ShiftControl.Summon : BenchKeys[i];
                if (i<3) DrawSkillWeaponIcon(i,0,new Rect(x+3,ry+4,34,34),Color.white);
                else DrawGlyph(MillGlyph.Loader,new Vector2(x+20,ry+21),31,MenuAmber);
                if (!TouchLayout) KeyTop(ShiftBindings.Label(state.Bindings[key]),new Rect(x+56,ry+4,70,34), MenuAmber);
                string name = i==3 ? "召唤叉车" : EquippedSkill(i);
                string benefit = i switch
                {
                    0 => state.GearSettings.SkillChoice(0)==2 ? "震开护甲，拉近敌人" : "震碎周围敌机的护甲",
                    1 => "放锚，再按一次收索",
                    2 => "按住瞄准，松开砸下",
                    _ => "击败敌机充能"
                };
                float tx=x+(TouchLayout?56:144);
                type.Label(name,new Rect(tx,ry,112,42),21,MenuPaper);
                type.Paint(benefit,new Rect(tx+126,ry,x+width-tx-126,42),18,MenuMuted);
            }
            if (!string.IsNullOrEmpty(state.PlantHint))
                type.Paint(state.PlantHint,new Rect(x,y+389,width,52),17,MenuPaper,maxLines:2);
            if (!string.IsNullOrEmpty(state.Perks))
                type.Label(state.Perks,new Rect(x,y+431,width,26),17,MenuAmber);
            if (state.ShowGuideToggle)
                MenuLatch("pulse-guide",state.GearSettings.SkipPulseGuide ? "开启技能提示" : "跳过技能提示",
                    "pulse-guide",new Rect(x,y+343,250,48),false,MillGlyph.Pulse);
        }
    }
}
