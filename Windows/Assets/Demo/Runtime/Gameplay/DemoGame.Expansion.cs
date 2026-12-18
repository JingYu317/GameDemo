using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private FactoryRun expansion;

        internal bool FactoryCombat => expansion != null;
        internal void FactoryBossMusic(bool active) => Sound.SetMusicState(active ? "boss" : "combat");
        internal bool LoaderInFlight => loader?.Flying == true;
        internal Vector3 ForecastFactoryTarget(DemoEnemy target, float seconds) =>
            expansion?.ForecastTarget(target, seconds) ?? target.transform.position;

        internal void RepairAtFactoryStation(float amount)
        {
            health = Mathf.Min(100f, health + amount);
            Sound.Play("install_rivet", .63f);
        }

        private void StartExpansion(ShiftTicket ticket)
        {
            railEntry = null;
            ResetWorld();
            baseYard.SetActive(false);
            yardLift.SetActive(false);
            trialGate.SetActive(false);
            parkedLoader = ticket.BringLoader;
            parkedPart = ticket.PartEarned;
            CampaignMachineModel.ActiveStageNumber = Mathf.Clamp(ShiftRoute.Number(ticket.Leg), 1, 30);
            var plan = FactoryPlan.For(ticket.Leg);
            expansion = new FactoryRun(this, plan);
            EnsureMegaHall(ShiftRoute.Number(ticket.Leg), preserveCenter: true);
            expansion.Begin();
            Player.position = expansion.Start;
            if (expansion.LoaderStage)
            {
                loader = new PlayerLoader(this, Player.position, false, expansion.Fit, expansion.Fit != LoaderFit.Stock);
                loader.Board();
                StageForkRound(expansion);
            }
            UnpackGear(ticket);
            Physics.SyncTransforms();
            yardNavigation = new ShiftNavigation();
            RefreshYardNavigation();
            PlaceCombatCamera();
            SetScreen("hud");
            Sound.Play("dispatch_launch", .77f);
            if (expansion.LoaderStage && expansion.Fit != LoaderFit.Stock)
                ShowHint("按住瞄准，松手甩出。", 3.8f);
            else if (plan.Leg == ShiftLeg.MagnetDeck)
                ShowHint("{Pulse} 拆甲，{Reel} 拖动铁机。", 4.4f);
            UpdateHud();
        }

        internal bool CanStageFork => DrivingLoader && loader.Load == null && !loader.Flying;

        internal void StageForkRound(FactoryRun run)
        {
            DemoEnemy cargo = run.StageForkRound();
            if (cargo != null) loader.StagePracticeLoad(cargo, run.LaunchPoint, run.LaunchDirection);
        }

        internal void FinishExpansion(FactoryRun run)
        {
            if (!Playing || !run.Ready) return;
            DemoSettings record = campaignSettings ?? settings;
            int slot = (int)run.Plan.Leg - (int)ShiftLeg.Distribution;
            float time = Mathf.Max(.01f, elapsed);
            run.NewTime = record.ExpansionChallengeBest[slot] <= 0 || time < record.ExpansionChallengeBest[slot];
            if (run.NewTime) record.ExpansionChallengeBest[slot] = time;
            int bonus = 0;
            if (run.Mastered)
            {
                record.ExpansionChallengeMarks |= 1 << slot;
                bonus = record.Workshop.EarnBonus(ShiftRoute.Number(run.Plan.Leg));
            }
            if (practiceLeg != ShiftLeg.None)
                record.Save();
            else if (shiftLeg == ShiftLeg.LastDeparture)
                CloseShift();
            else
                SaveStop(ShiftRoute.Next(shiftLeg));
            stageParts += bonus;
            FinishPractice();
        }

        private void WriteExpansionHud()
        {
            state.Expansion = expansion;
            DemoSettings record = campaignSettings ?? settings;
            state.ExpansionBest = record.ExpansionChallengeBest;
            state.ExpansionMarks = record.ExpansionChallengeMarks;
            if (expansion == null || screen != "hud") return;
            state.Objective = expansion.Objective;
            state.CanExtract = state.HasNextLevel = false;
            if (expansion.Boss != null)
            {
                state.BossName = expansion.Boss.MachineName;
                state.BossHealthNormalized = expansion.Boss.Body.HealthNormalized;
                state.BossTell = expansion.Boss.AttackName;
            }
            state.GateAction = expansion.Prompt();
            if (state.GateAction == null) return;
            state.GateControls = expansion.Controls + Vector3.up * .43f;
            state.GateInterlocked = false;
            state.InteractKey = ShiftBindings.Label(settings.Bindings[ShiftControl.Interact]);
            state.InteractLabel = state.GateAction;
            state.LoaderPromptAction = true;
        }
    }
}
