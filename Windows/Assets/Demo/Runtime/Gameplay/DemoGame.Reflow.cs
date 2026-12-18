using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private ReflowYard reflow;
        private FoundryVfx foundryFx;
        private bool pressurePractice;

        internal ReflowYard Reflow => reflow;
        internal FoundryVfx FoundryFx => foundryFx != null ? foundryFx : (foundryFx = FoundryVfx.Create(this));
        internal bool ReflowFeedPreview => loader?.AimPath?.Fed == true;

        private void StartReflow(ShiftTicket ticket)
        {
            railEntry = null;
            ResetWorld();
            baseYard.SetActive(false);
            yardLift.SetActive(false);
            trialGate.SetActive(false);
            CampaignMachineModel.ActiveStageNumber = Mathf.Clamp(ShiftRoute.Number(ticket.Leg), 1, 30);
            reflow = new ReflowYard(this, practiceLeg == ShiftLeg.Reflow && pressurePractice);
            EnsureMegaHall(ShiftRoute.Number(ticket.Leg), preserveCenter: true);
            LoaderFit fit = ticket.Attachment == LoaderFit.Stock ? LoaderFit.Rebound : ticket.Attachment;
            Player.position = ReflowYard.Start;
            UnpackGear(ticket);
            Physics.SyncTransforms();
            yardNavigation = new ShiftNavigation();
            RefreshYardNavigation();
            PlaceCombatCamera();
            SetScreen("hud");
            Sound.Play("dispatch_launch", .81f);
            ShowHint("{Reel} 开磁台　按住 {Crane} 瞄准", 4.6f);
        }

        internal void ReflowContact(Vector3 point, float strength)
        {
            if ((Player.position - point).sqrMagnitude < 144f)
                ContactBeat(point, strength >= 1, strength);
        }

        internal void ReflowMotorDown() => SetScreenMusic();

        internal void FinishReflow()
        {
            if (!Playing || reflow?.Ready != true) return;
            DemoSettings record = campaignSettings ?? settings;
            float time = Mathf.Max(.01f, elapsed);
            float best = reflow.Pressure ? record.ReflowPressureBest : record.ReflowBest;
            reflow.NewTime = best <= 0 || time < best;
            if (reflow.NewTime)
            {
                if (reflow.Pressure) record.ReflowPressureBest = time;
                else record.ReflowBest = time;
            }
            record.ReflowToolsBest = Mathf.Max(record.ReflowToolsBest, reflow.ToolsUsed);
            if (practiceLeg == ShiftLeg.None)
            {
                RecordOriginalShift();
                SaveStop(ShiftLeg.Distribution);
            }
            else record.Save();
            FinishPractice();
        }

        private void WriteReflowHud()
        {
            state.Reflow = reflow;
            DemoSettings record = campaignSettings ?? settings;
            state.ReflowBest = record.ReflowBest;
            state.ReflowPressureBest = record.ReflowPressureBest;
            state.ReflowToolsBest = record.ReflowToolsBest;
            if (reflow == null || screen != "hud") return;
            state.Objective = reflow.Objective;
            state.BossName = reflow.Ready ? "" : "炉钳";
            state.BossHealthNormalized = reflow.BossHealth;
            state.BossTell = reflow.Armed != ReflowYard.Tool.None ? ReflowYard.Label(reflow.Armed) + "已中" : "";
            state.CanExtract = state.HasNextLevel = false;
            state.GateAction = reflow.Prompt();
            if (state.GateAction == null) return;
            state.GateControls = ReflowYard.Exit + Vector3.up * .35f;
            state.GateInterlocked = false;
            state.InteractKey = ShiftBindings.Label(settings.Bindings[ShiftControl.Interact]);
            state.InteractLabel = state.GateAction;
            state.LoaderPromptAction = true;
        }
    }
}
