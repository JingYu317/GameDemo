using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private DefenseRun defense;
        internal bool DefendingBay => defense != null;
        internal DemoEnemy BayChief => defense?.Chief;

        private void ChallengeAction(string action)
        {
            if (action == "challenge:open" && (screen == "workshop" || defense != null && screen is "result" or "defeat"))
            {
                if (defense != null) ResetWorld();
                SetScreen("challenges");
            }
            else if (action == "challenge:defend" && screen == "challenges") StartDefense();
        }

        private void StartDefense()
        {
            RestoreCampaignSettings();
            shiftLeg = practiceLeg = ShiftLeg.None;
            railEntry = null;
            ResetWorld();
            baseYard.SetActive(false);
            yardLift.SetActive(false);
            trialGate.SetActive(false);
            DemoVisualFactory.CreateRecoveryArena(RunWorld);
            defense = new DefenseRun(this);
            EquipReadyGear();
            Player.position = DefenseRun.Gate + Vector3.forward * 4.1f;
            yardNavigation = new ShiftNavigation();
            RefreshYardNavigation();
            PlaceCombatCamera();
            SetScreen("hud");
            Sound.Play("dispatch_launch", .79f);
        }

        internal void DefenseSupply()
        {
            Recharge(32f, Heat.Capacity);
            PulseCooldown = ReelCooldown = 0f;
        }

        internal void RecordDefense()
        {
            if (defense == null) return;
            int wave = Mathf.Max(settings.DefenseBestWave, defense.Cleared);
            int score = Mathf.Max(settings.DefenseBestScore, defense.Score);
            if (wave == settings.DefenseBestWave && score == settings.DefenseBestScore) return;
            settings.DefenseBestWave = wave;
            settings.DefenseBestScore = score;
            settings.Save();
        }

        internal void EndDefense(bool passed, string reason = null)
        {
            if (defense == null || defense.Closed) return;
            RecordDefense();
            defense.Seal();
            lossSource = reason ?? "";
            Sound.Play(passed ? "success" : "ram_contact", .89f);
            SetScreen(passed ? "result" : "defeat");
        }

        private void WriteDefenseHud()
        {
            state.Defense = defense;
            state.DefenseBestWave = settings.DefenseBestWave;
            state.DefenseBestScore = settings.DefenseBestScore;
            if (defense == null) return;
            state.ZoneName = $"守住货门 · 第 {defense.Wave} 波";
            if (!Playing) return;
            state.Objective = defense.Resting ? "修门或补给" : $"第 {defense.Wave} 波 / {DefenseRun.WaveCount}";
            state.CanExtract = state.HasNextLevel = false;
            DemoEnemy chief = defense.Chief;
            if (chief != null)
            {
                state.BossName = chief.MachineName;
                state.BossHealthNormalized = chief.Body.HealthNormalized;
                state.BossTell = chief.AttackName;
            }
            state.GateAction = defense.Prompt();
            if (state.GateAction == null) return;
            state.GateControls = defense.Controls + Vector3.up * .43f;
            state.GateInterlocked = false;
            state.InteractKey = ShiftBindings.Label(settings.Bindings[ShiftControl.Interact]);
            state.InteractLabel = state.GateAction;
            state.LoaderPromptAction = true;
        }
    }
}
