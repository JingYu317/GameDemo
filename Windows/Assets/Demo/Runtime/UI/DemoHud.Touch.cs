using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private DemoGame inputOwner;
        private bool TouchLayout => inputOwner != null && inputOwner.TouchControls.Active;
        private ShiftPointer UiPointer => TouchLayout ? inputOwner.TouchControls.MenuPointer : ShiftPointer.Mouse();

        internal void BindTouch(DemoGame owner) => inputOwner = owner;

        private void PaintTouchCombat(float life)
        {
            ShiftTouch touch = inputOwner.TouchControls;
            float unit = touch.Unit / scale;
            Vector2 start = ToLocal(new Vector2(touch.Safe.xMin + 48f * touch.Unit, touch.Safe.yMax - 56f * touch.Unit));
            var health = new Rect(start.x, start.y, 218f * unit, 5.6f * unit);
            draw.Feather(new Rect(start.x - 28f * unit, start.y - 34f * unit, 280f * unit, 86f * unit), Alpha(GaugeDark, .96f));
            GaugeRail(health, life, life <= .25f ? Red : GaugePaper);
            GaugeRail(new Rect(start.x, start.y + 12f * unit, 104f * unit, 3f * unit), state.Heat,
                state.Overheated ? Red : Hot);
            type.Paint(state.Driving ? state.LoaderTool : state.ModuleName,
                new Rect(start.x, start.y + 24f * unit, 218f * unit, 28f * unit), 19f * unit, GaugePaper);

            if (state.Campaign)
            {
                float y = start.y + 71 * unit;
                draw.Feather(new Rect(start.x-28*unit,y-22*unit,280*unit,79*unit),Alpha(GaugeDark,.9f));
                var bar = new Rect(start.x,y+25*unit,218*unit,5*unit);
                GaugeRail(bar,state.Overclock,state.ForkliftSummonReady ? Teal : GaugeAmber);
                string title = state.OverclockActive ? $"叉车  {state.OverclockSeconds:0.0}s" :
                    state.ForkliftSummonReady ? "叉车就绪" : $"叉车  {state.Overclock:0%}";
                type.Label(title,new Rect(start.x,y-3*unit,212*unit,25*unit),18*unit,GaugePaper);
                if (!state.Driving)
                    DrawSkillWeaponIcon((int)state.ActiveModule,1,new Rect(start.x+165*unit,start.y+15*unit,40*unit,40*unit),Color.white);
            }

            Vector2 center = ToLocal(touch.MoveBase);
            draw.Arc(center, 70f * unit, 2.4f * unit, 0f, 360f, Alpha(GaugeMetal, .48f));
            draw.Disc(center, 68f * unit, Alpha(GaugeDark, .56f));
            for (int i = 0; i < 4; i++)
                draw.Arc(center, 70f * unit, 3.4f * unit, i * 90f - 8f, 16f, Alpha(GaugeAmber, .72f));
            Vector2 thumb = ToLocal(touch.MoveThumb);
            draw.Disc(thumb, 23f * unit, Alpha(GaugeMute, touch.Move.sqrMagnitude > .02f ? .48f : .22f));
            draw.Arc(thumb, 25f * unit, 2f * unit, 0f, 360f, Alpha(GaugePaper, .72f));

            float radius = touch.Radius / scale;
            Vector2 pause = ToLocal(touch.Pause);
            Register("pause", new Rect(pause - Vector2.one * radius, Vector2.one * radius * 2f), "pause");
            TouchPlate(pause, radius * .75f, GaugeMute, FocusAmount("pause") > .5f);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 bar = pause + Vector2.right * (6f * unit * i);
                draw.Stroke(bar - Vector2.up * 12f * unit, bar + Vector2.up * 12f * unit, 4f * unit, GaugePaper);
            }
            foreach (int command in ShiftTouch.Commands)
            {
                if (ShiftTouch.Show(command, state.Driving, state.ActiveModule != ModuleKind.Rivet || inputOwner.ModuleCaption!=null, state.Reflow != null, state.ForkliftSummonReady, state.OverclockActive))
                    PaintTouchCommand(command, ToLocal(touch.Button(command)), radius, unit, touch.Held(command));
            }
            if (state.CraneAiming)
            {
                var cancel = ToLocal(touch.CraneCancelCenter);
                TouchPlate(cancel, radius, touch.CraneCancelHover ? Red : GaugeMute, touch.CraneCancelHover);
                type.Label("取消", new Rect(cancel.x - radius, cancel.y - 14f * unit, 2f * radius, 28f * unit),
                    20f * unit, GaugePaper, TextSide.Center);
            }
            if (!string.IsNullOrEmpty(state.Hint))
            {
                var hint = new Rect(view.x * .27f, view.y - 209f * unit, view.x * .46f, 31f * unit);
                draw.Feather(new Rect(hint.x, hint.y - 18f * unit, hint.width, hint.height + 36f * unit), Alpha(GaugeDark, .83f));
                type.Paint(state.Hint, hint, 21f * unit, GaugePaper, TextSide.Center);
            }
        }

        private void PaintTouchCommand(int command, Vector2 point, float radius, float unit, bool held)
        {
            var action = (ShiftControl)command;
            float cooldown = action switch
            {
                ShiftControl.Pulse => state.PulseCooldown,
                ShiftControl.Reel => state.ReelCooldown,
                ShiftControl.Crane => state.CraneCooldown,
                _ => 0f
            };
            Color tint = action == ShiftControl.Interact && (!string.IsNullOrEmpty(state.GateAction) || state.LoaderPromptAction)
                ? Teal : cooldown > .05f ? GaugeMute : GaugeAmber;
            if (state.Reflow != null)
            {
                if (action == ShiftControl.Reel && (state.Reflow.PadLive || cooldown <= .05f)) tint = Teal;
                if (action == ShiftControl.Crane && state.Reflow.FurnaceHot) tint = Hot;
            }
            if (cooldown <= .05f) tint = SkillSignal(action, tint);
            TouchPlate(point, radius, tint, held);
            if (cooldown > .05f)
            {
                float chargeTime = action == ShiftControl.Pulse ? state.PulseChargeTime :
                    action == ShiftControl.Reel ? state.ReelChargeTime : state.CraneChargeTime;
                draw.Arc(point, radius - 5f * unit, 2.6f * unit, 0f,
                    360f * Mathf.Clamp01(cooldown / chargeTime), Alpha(GaugeMute, .52f));
            }
            if (action == ShiftControl.Summon)
            {
                GuideRing(point,radius);
                DrawGlyph(MillGlyph.Loader,point-Vector2.up*11*unit,38*unit,GaugeAmber);
                type.Label("召唤",new Rect(point.x-radius,point.y+7*unit,2*radius,25*unit),19*unit,GaugePaper,TextSide.Center);
                return;
            }
            if (state.Driving && state.OverclockActive &&
                (command == ShiftTouch.Throw || action == ShiftControl.Salvage || action == ShiftControl.Dash))
            {
                float fraction = command == ShiftTouch.Throw ? state.ForkliftCleaveReady :
                    action == ShiftControl.Salvage ? state.ForkliftRocketReady : state.LoaderDashReady;
                string move = command == ShiftTouch.Throw ? "重铲" : action == ShiftControl.Salvage ? "火箭" : "冲锋";
                type.Label(move,new Rect(point.x-radius,point.y-14*unit,2*radius,28*unit),21*unit,
                    fraction >= .995f ? GaugePaper : GaugeMute,TextSide.Center);
                draw.Arc(point,radius-5*unit,3*unit,-90,360*Mathf.Clamp01(fraction),GaugeAmber);
                return;
            }
            if (state.Campaign && (action == ShiftControl.Pulse || action == ShiftControl.Reel || action == ShiftControl.Crane))
            {
                int slot = action == ShiftControl.Pulse ? 0 : action == ShiftControl.Reel ? 1 : 2;
                DrawSkillWeaponIcon(slot,0,new Rect(point.x-21*unit,point.y-30*unit,42*unit,42*unit),
                    Alpha(Color.white,cooldown > .05f ? .43f : 1));
                if (slot==0 && state.SuggestPulse) GuideRing(point,radius);
                if (cooldown>.05f)
                    type.Label(Mathf.CeilToInt(cooldown).ToString(),new Rect(point.x-radius,point.y-24*unit,2*radius,30*unit),21*unit,GaugePaper,TextSide.Center);
                type.Label(EquippedSkill(slot),new Rect(point.x-radius,point.y+15*unit,2*radius,22*unit),15.5f*unit,GaugePaper,TextSide.Center);
                return;
            }
            MillGlyph glyph = action switch
            {
                ShiftControl.Pulse => MillGlyph.Pulse,
                ShiftControl.Reel => MillGlyph.Reel,
                ShiftControl.Crane => MillGlyph.Crane,
                ShiftControl.Salvage => MillGlyph.Equipment,
                ShiftControl.Melee => MillGlyph.Saw,
                ShiftControl.Vent => MillGlyph.Cooler,
                ShiftControl.Interact => MillGlyph.Service,
                ShiftControl.Dash => MillGlyph.Loader,
                _ => MillGlyph.Rivet
            };
            if (action == ShiftControl.Dash && !state.Driving)
            {
                for (int i = 0; i < 2; i++)
                {
                    Vector2 mid = point + new Vector2((i - .2f) * 11f * unit, 0f);
                    draw.Stroke(mid + new Vector2(-9f, -10f) * unit, mid, 3.8f * unit, GaugePaper);
                    draw.Stroke(mid, mid + new Vector2(-9f, 10f) * unit, 3.8f * unit, GaugePaper);
                }
            }
            else if (command == ShiftTouch.Throw || action == ShiftControl.Interact || action == ShiftControl.Salvage)
                type.Label(command == ShiftTouch.Throw ? (inputOwner.PilotingShell?"技能":inputOwner.ModuleCaption!=null?"模块":"投掷") : action == ShiftControl.Salvage ? inputOwner.ShellAction :
                    state.HasRouteMark && (state.RoutePoint - state.RadarPlayer).sqrMagnitude <= 6.25f ? "操作" :
                    state.Driving ? "下车" : "交互",
                    new Rect(point.x - radius, point.y - 15f * unit, radius * 2f, 30f * unit),
                    22f * unit, GaugePaper, TextSide.Center);
            else
                DrawGlyph(glyph, point, 33f * unit, cooldown > .05f ? GaugeMute : GaugePaper);

            if (state.Reflow != null && action is ShiftControl.Pulse or ShiftControl.Reel or ShiftControl.Crane)
                type.Paint(ReflowSkillName(action),
                    new Rect(point.x - radius - 8f * unit, point.y + radius + 3f * unit, 2f * (radius + 8f * unit), 22f * unit),
                    16f * unit, GaugePaper, TextSide.Center);
        }

        private void TouchPlate(Vector2 point, float radius, Color tint, bool held)
        {
            draw.Disc(point, radius - 1.5f, Alpha(held ? Steel : GaugeDark, held ? .96f : .78f));
            draw.Arc(point, radius - 1.5f, held ? 3.3f : 1.45f, 0f, 360f, Alpha(tint, held ? .96f : .52f));
            draw.Arc(point, radius + 1f, 2f, 320f, 80f, Alpha(tint, .90f));
        }
    }
}
