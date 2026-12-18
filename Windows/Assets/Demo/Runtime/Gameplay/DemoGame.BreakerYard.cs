using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private BreakerYard breakers;
        private int specimen;
        private string breakerBack = "workshop";
        private void BreakerAction(string action)
        {
            if (action == "breaker:board" && (screen == "workshop" || screen == "contract" || screen == "challenges" || breakers != null && (screen == "result" || screen == "defeat")))
            {
                if (screen != "result" && screen != "defeat") breakerBack = screen;
                if (breakers != null) ResetWorld();
                SetScreen("breaker");
            }
            else if (screen == "breaker")
            {
                if (action=="breaker:start") { StartBreaker(specimen); return; }
                if (action.StartsWith("breaker:pick:") && int.TryParse(action.Substring(13),out int pick) &&
                    pick>=0 && pick<=3 && (pick!=3 || settings.BreakerCollected==7))
                {
                    specimen=pick;
                    Sound.Play("dispatch_switch",.65f);
                    UpdateHud();
                }
            }
        }

        private void StartBreaker(int index)
        {
            shiftLeg=ShiftLeg.None;
            railEntry=null;
            ResetWorld();
            baseYard.SetActive(false);
            yardLift.SetActive(false);
            DemoVisualFactory.CreateRecoveryArena(RunWorld);
            Physics.SyncTransforms();
            yardNavigation=new ShiftNavigation();
            RefreshYardNavigation();
            Player.position=BreakerYard.Bench+Vector3.right*1.45f;
            loader=new PlayerLoader(this,BreakerYard.Bench+new Vector3(1.9f,0,2.1f), false, LoaderFit.Rebound, true);
            breakers=new BreakerYard(this,settings,index);
            PlaceCombatCamera();
            SetScreen("hud");
            Sound.Play("dispatch_launch",.75f);
        }

        internal void FinishBreaker()
        {
            Sound.Play("success",.87f);
            SetScreen("result");
        }

        private void WriteBreakerHud()
        {
            state.Breakers=breakers;
            state.Specimen=specimen;
            state.BreakerOwned=settings.BreakerCollected;
            state.BreakerMint=settings.BreakerIntact;
            state.BreakerPairs=settings.BreakerPairs;
            if (breakers==null) return;
            state.ZoneName="拆件场";
            state.CanExtract=state.HasNextLevel=false;
            state.Objective=breakers.Phase switch
            {
                BreakerYard.Step.Hunt when breakers.Linked => breakers.Relaying ? "切断另一台供电  ·  "+breakers.Seconds+" 秒" : "让两台机器同时停机",
                BreakerYard.Step.Hunt => "拆回"+breakers.PartName,
                BreakerYard.Step.Loose => "拾取"+breakers.PartName,
                BreakerYard.Step.Carry => "把"+breakers.PartName+"送到地磅",
                _ => "已过磅"
            };
            state.GateAction=breakers.Prompt(out var where,out _);
            state.GateControls=where+Vector3.up*.37f;
            state.GateInterlocked=false;
            if (state.GateAction != null)
            {
                state.InteractKey=ShiftBindings.Label(settings.Bindings[ShiftControl.Interact]);
                state.InteractLabel=state.GateAction;
                state.LoaderPromptAction=true;
            }
            if (elapsed >= hintUntil && breakers.Phase==BreakerYard.Step.Hunt && !breakers.Linked)
                state.Hint=BreakerYard.Method[breakers.Index];
        }
    }
}
