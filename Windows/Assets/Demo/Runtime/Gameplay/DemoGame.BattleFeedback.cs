using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private float battleNoteUntil;
        private string battleNote;
        private bool previousDriving;
        private string summonInput;
        private ModuleKind previousWeapon;
        private int pulseBreaks;
        private DemoSettings GuideProfile => settings;

        private void ResetBattleFeedback()
        {
            battleNoteUntil = 0;
            battleNote = null;
            state.SuggestPulse = state.HasRouteMark = state.Campaign = state.ShowGuideToggle = false;
            state.BattleNote = state.RouteLabel = null;
            pulseBreaks = 0;
            previousDriving = false;
            summonInput = null;
            previousWeapon = ModuleKind.Rivet;
        }

        private void BeginBattleFeedback(ShiftTicket ticket)
        {
            bool saved = ticket != null && settings.WeaponRevision <= ticket.WeaponRevision;
            ReportGear(saved ? "checkpoint" : "workbench", saved ? "继续使用" : "已装备");
        }

        private void BattleNote(string text, float duration = 1.7f)
        {
            if (!roguelikeStageActive) return;
            battleNote = text;
            battleNoteUntil = elapsed + duration;
        }

        private void ReportGear(string cause, string verb)
        {
            if (!roguelikeStageActive) return;
            var now = Loadout.CurrentModule;
            bool mounted = DrivingLoader;
            string command = cause == "mount" ? summonInput ?? settings.Bindings.Format("{Interact}") :
                cause == "throw" ? (TouchControls.Active ? "throw" : "RMB") :
                cause == "salvage" ? (TouchControls.Active ? "salvage" : settings.Bindings.Format("{Salvage}")) :
                cause == "drive" ? (TouchControls.Active ? "interact" : settings.Bindings.Format("{Interact}")) : "-";
            Debug.Log($"[Gear] frame={Time.frameCount} stage={roguelikeStageNumber} source={cause} " +
                      $"device={(TouchControls.Active ? "touch" : "desktop")} action={command} " +
                      $"from={previousWeapon} to={now} driving={mounted}");
            previousWeapon = now;
            previousDriving = mounted;
            summonInput = null;
            if (mounted) BattleNote("武装叉车  ·  机炮");
            else if (now != ModuleKind.Rivet || (cause != "checkpoint" && cause != "workbench"))
                BattleNote(verb + (cause == "throw" || cause == "salvage" ? "" : "  ·  ") + ModuleCatalog.Get(now).Name);
        }

        private void RememberPulseHit()
        {
            if (!roguelikeStageActive || GuideProfile.SeenPulseHit) return;
            GuideProfile.SeenPulseHit = settings.SeenPulseHit = true;
            GuideProfile.Save();
        }

        private void WriteBattleFeedback(bool mobile)
        {
            state.SortingFloor = lineA?.plan;
            state.Campaign = roguelikeStageActive;
            state.BattleNote = null;
            state.SuggestPulse = state.HasRouteMark = state.ShowGuideToggle = false;
            if (!roguelikeStageActive) return;
            state.ShowGuideToggle = !GuideProfile.SeenPulseHit;
            if (screen != "hud") return;
            if (previousDriving != DrivingLoader)
                ReportGear(SeatLocked?"mount":"drive",DrivingLoader?"驾驶":"下车");
            else if (previousWeapon != Loadout.CurrentModule)
                ReportGear("changed", "换上");
            if (DrivingLoader && ForkliftUltActive)
            {
                state.LoaderTag = state.LoaderTool = "机炮";
                state.LoaderPromptAction = false;
                state.Hint = string.Empty;
            }

            if (elapsed < battleNoteUntil) state.BattleNote = battleNote;
            state.RadarPlayer = Player.position;
            state.RadarForward = Player.forward;
            state.RadarSupply = floorEvent?.Supply;
            state.RadarElite = floorEvent?.Elite;
            state.RadarBoss = null;
            state.RadarCount = 0;
            foreach (var e in Enemies)
            {
                if (e == null || e.Body.IsDead) continue;
                if (e.Body.Role == EnemyRole.Boss) state.RadarBoss = e.transform.position;
                else if (state.RadarCount < state.RadarEnemies.Length)
                    state.RadarEnemies[state.RadarCount++] = e.transform.position;
            }

            state.RadarStation = approach?.Radar ?? works?.Radar;
            state.PlantHint = PlantFor(roguelikeStageNumber).Tip;
            lineA?.Mark(state,mobile);
            if (roguelikeWave <= 3 && approach != null)
                state.HasRouteMark = approach.Marker(mobile, out state.RoutePoint, out state.RouteLabel);
            if (!state.HasRouteMark && works != null)
                state.HasRouteMark = works.Marker(mobile, out state.RoutePoint, out state.RouteLabel);
            if (floorEvent != null && floorEvent.Marker(mobile,out var mark,out var label) &&
                (!state.HasRouteMark || (mark - Player.position).sqrMagnitude < (state.RoutePoint - Player.position).sqrMagnitude))
            {
                state.HasRouteMark = true;
                state.RoutePoint = mark;
                state.RouteLabel = label;
            }
            // At the console prefer the interaction prompt over the first-use skill cue.
            if (state.HasRouteMark && (state.RoutePoint - Player.position).sqrMagnitude < 3.35f*3.35f) return;
            if (!state.ShowGuideToggle || GuideProfile.SkipPulseGuide || DrivingLoader || pulling || Reeling ||
                CraneAiming || PulseCooldown > 0 || pulseAge >= 0 || !CanReadInput ||
                (approach != null && !approach.TeachingWindow && roguelikeWave < 3)) return;

            Vector3 origin = PlayerCenter - Player.right * .38f + Player.forward * .43f;
            float max = SkillPressureFront.Radius * SkillPressureFront.Radius;
            int near = 0;
            foreach (var e in Enemies)
            {
                if (e == null || e.Body.IsDead || e.Body.Role == EnemyRole.Boss) continue;
                Vector3 delta = e.Center - origin;
                float d = delta.x*delta.x + delta.z*delta.z;
                if (d > SkillPressureFront.Radius * SkillPressureFront.Radius ||
                    Physics.Linecast(origin,e.Center,-1,QueryTriggerInteraction.Ignore)) continue;
                near++;
                if (d <= max) { state.PulsePoint = e.Center; max = d; }
            }
            state.SuggestPulse = near >= 2 || (near == 1 && roguelikeStageNumber == 1);
        }
    }
}
