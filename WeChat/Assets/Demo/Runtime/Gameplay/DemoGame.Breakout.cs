using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private BreakoutRun breakout;

        internal void PowerBreakoutPress() => breakout?.PowerPress();

        private void StartBreakout()
        {
            railEntry = null;
            ResetWorld();
            baseYard.SetActive(false);
            yardLift.SetActive(false);
            Player.position = BreakoutRun.Entry;
            breakout = new BreakoutRun(this);
            loader = new PlayerLoader(this, BreakoutRun.Loader, yard: true, LoaderFit.Rebound, earned: true);
            breakout.Begin();
            yardProps = new YardProps(this, recovery: true);
            PlaceCombatCamera();
            SetScreen("hud");
            Sound.Play("dispatch_launch", .69f);
        }

        internal void FinishBreakout()
        {
            breakout.Record(breakout.Isolated ? settings.BreakoutIsolationBest : settings.BreakoutRailBest);
            if (breakout.NewBest)
            {
                if (breakout.Isolated) settings.BreakoutIsolationBest = breakout.BestSeconds;
                else settings.BreakoutRailBest = breakout.BestSeconds;
                settings.Save();
            }
            Sound.Play("success", .90f);
            SetScreen("result");
        }

        private void UpdateBreakoutHud()
        {
            state.Breakout = breakout;
            if (breakout == null) return;
            state.ZoneName = "东线装卸站";
            state.Objective = "";
            state.CanExtract = false;
            state.HasNextLevel = false;
            state.InteractProgressNormalized = 0f;
            if (breakout.CanIsolate(Player.position) && !DrivingLoader)
            {
                state.InteractKey = ShiftBindings.Label(settings.Bindings[ShiftControl.Interact]);
                state.InteractLabel = "切断轨道电源";
            }
            else if (breakout.Phase == BreakoutPhase.Latch && !DrivingLoader)
            {
                state.InteractKey = ShiftBindings.Label(settings.Bindings[ShiftControl.Melee]);
                state.InteractLabel = breakout.LatchStrength == 1 ? "再打一记" : "拆锁";
            }
        }
    }
}
