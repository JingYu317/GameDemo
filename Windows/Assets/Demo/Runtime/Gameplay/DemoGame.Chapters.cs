using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private NightBay machineBay;
        private ShiftLeg practiceLeg;
        private int chapterPick;
        private string contractBack = "workshop";
        private DemoSettings campaignSettings;
        private bool parkedLoader, parkedPart;

        private void ChapterAction(string action)
        {
            if (action == "chapters:open" && (screen == "workshop" || screen == "result" || screen == "defeat"))
            {
                if (screen != "workshop") { RestoreCampaignSettings(); practiceLeg = shiftLeg = ShiftLeg.None; ResetWorld(); }
                else chapterPick = Mathf.Max(0, ShiftRoute.Number(settings.Ticket?.Leg ?? ShiftLeg.Yard) - 1);
                SetScreen("chapters");
                return;
            }
            if (screen != "chapters") return;
            if (action.StartsWith("chapters:page:") && int.TryParse(action.Substring(14), out int page)
                && page >= 0 && page * DemoHud.ChaptersPerPage < ShiftRoute.Stops.Length)
            {
                chapterPick = page * DemoHud.ChaptersPerPage;
                Sound.Play("dispatch_switch", .6f);
                UpdateHud();
                return;
            }
            if (action == "chapters:jobs")
            {
                contractBack = "chapters";
                SetScreen("contract");
                return;
            }
            if (action == "chapters:pressure" && ShiftRoute.Stops[chapterPick] == ShiftLeg.Reflow && settings.ReflowBest > 0)
            { pressurePractice = true; StartPractice(ShiftLeg.Reflow); return; }
            if (action == "chapters:play")
            {
                pressurePractice = false;
                ShiftLeg picked = ShiftRoute.Stops[chapterPick];
                if (picked == CampaignEntry(settings)) ClockIn();
                else StartPractice(picked);
                return;
            }
            if (action.StartsWith("chapters:pick:") && int.TryParse(action.Substring(14), out int choice)
                && choice >= 0 && choice < ShiftRoute.Stops.Length)
            { chapterPick = choice; Sound.Play("dispatch_switch", .6f); UpdateHud(); }
        }

        internal static ShiftLeg CampaignEntry(DemoSettings save) =>
            save.Ticket?.Leg ?? (save.CampaignCleared ? ShiftLeg.None : ShiftLeg.Yard);

        private void RestoreCampaignSettings()
        {
            pressurePractice = false;
            if (campaignSettings == null) return;
            settings = campaignSettings; campaignSettings = null;
        }

        private void StartPractice(ShiftLeg leg)
        {
            if (settings.PracticeOnly && practiceLeg == leg && settings.Ticket?.Leg == leg)
            {
                EnterStop(settings.Ticket);
                return;
            }
            if (campaignSettings == null) campaignSettings = settings;
            settings = JsonUtility.FromJson<DemoSettings>(JsonUtility.ToJson(campaignSettings));
            settings.PracticeOnly = true;
            practiceLeg = leg;
            settings.Ticket = StartingTicket(leg);
            EnterStop(settings.Ticket);
        }

        private void StartMachineBay(ShiftTicket ticket)
        {
            railEntry = null;
            ResetWorld();
            baseYard.SetActive(false); yardLift.SetActive(false); trialGate.SetActive(false);
            parkedLoader = ticket.BringLoader;
            parkedPart = ticket.PartEarned;
            CampaignMachineModel.ActiveStageNumber = Mathf.Clamp(ShiftRoute.Number(ticket.Leg), 1, 30);
            machineBay = new NightBay(this, ticket.Leg);
            EnsureMegaHall(ShiftRoute.Number(ticket.Leg), preserveCenter: true);
            Player.position = machineBay.Start;
            // Forklift is now strictly summoned via the [R] Ultimate skill on all campaign stages.
            UnpackGear(ticket);
            Physics.SyncTransforms();
            yardNavigation = new ShiftNavigation();
            RefreshYardNavigation();
            PlaceCombatCamera();
            SetScreen("hud");
            Sound.Play("dispatch_launch", .7f);
            ShowHint(machineBay.Brief, 5f);
        }

        internal void BayContact(Vector3 p,bool heavy)
        {
            if ((Player.position-p).sqrMagnitude<54f) ContactBeat(p,heavy,heavy?1.02f:.55f);
        }

        private void FinishPractice()
        {
            Sound.Play("success", .84f);
            ShiftLeg completedLeg = practiceLeg != ShiftLeg.None ? practiceLeg : shiftLeg;
            ShiftLeg nextLeg = ShiftRoute.Next(completedLeg);
            bool hasNext = practiceLeg != ShiftLeg.None ? nextLeg != ShiftLeg.None
                : OnShift && settings.Ticket?.AwaitingGate == true;
            if(completedLeg==ShiftLeg.Shear&&hasNext&&lineA!=null)SetScreen("result");else if (hasNext && defense == null && recovery == null)
                SetScreen("gate_choice");
            else
                SetScreen("result");
        }

        internal void FinishMachineBay()
        {
            if (!Playing) return;
            int bonus = BankMastery();
            if (practiceLeg == ShiftLeg.None)
            {
                SaveStop(ShiftRoute.Next(shiftLeg));
            }
            stageParts += bonus;
            FinishPractice();
        }

        private int BankMastery()
        {
            if (machineBay == null || !machineBay.Mastered || settings.PracticeOnly || practiceLeg != ShiftLeg.None) return 0;
            DemoSettings record = settings;
            int bit = 1 << ((int)shiftLeg - (int)ShiftLeg.Shear);
            int earned = record.Workshop.EarnBonus(ShiftRoute.Number(shiftLeg));
            if ((record.MachineMarks & bit) == 0 || earned > 0)
            {
                record.MachineMarks |= bit;
                record.Save();
            }
            settings.MachineMarks = record.MachineMarks;
            return earned;
        }

        private void WriteChapterHud()
        {
            state.Bay = machineBay;
            state.Practice = practiceLeg != ShiftLeg.None;
            state.MachineMarks = settings.MachineMarks;
            state.ChapterPick = chapterPick;
            state.ChapterReached = Mathf.Max(1, settings.ChapterReached, ShiftRoute.Number(settings.Ticket?.Leg ?? ShiftLeg.None));
            if (machineBay == null || screen != "hud") return;
            state.Objective = machineBay.Objective;
            state.CanExtract = state.HasNextLevel = false;
            state.GateAction = machineBay.Prompt();
            if (state.GateAction != null)
            {
                state.GateControls = machineBay.Guidance + Vector3.up * .35f;
                state.GateInterlocked = false;
                state.InteractKey = ShiftBindings.Label(settings.Bindings[ShiftControl.Interact]);
                state.InteractLabel = state.GateAction;
                state.LoaderPromptAction = true;
            }
        }
    }
}
