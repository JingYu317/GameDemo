using System;
using UnityEngine;

namespace NightShift
{
    public enum ShiftLeg { None, Yard, Rail, Repair, Dock, Shear, Prism, Echo, Bridge, Bell, Reflow,
        Distribution, SteamHall, BatteryStore, HydraulicPress, PumpRoom, ServiceTunnel, WeldBay, BackupPower, HotFreight, BreakerHall, RamLane, ReboundLane, BlastBay, SwitchYard, TransferStation, ControlRoom, MaintenanceShed, MagnetDeck, PressureLab, LastDeparture }

    [Serializable]
    public sealed class ShiftTicket
    {
        public ShiftLeg Leg;
        public int Seed, Scrap, Pay, MutationsWaiting;
        public float Seconds;
        public bool Risk, Flywheel, BringLoader, PartEarned, Boosted, HoistDelivered, HoistClaimed;
        public int WeaponRevision, SupportRevision;
        public ModuleKind Weapon;
        public SupportKind Support;
        public LoaderFit Attachment;
        public string[] Mods;
        // Entry state only. Picking upgrades in a room never mutates its own checkpoint.
        public bool EntrySaved, AwaitingGate, FloorDanger;
        public int[] BuildSlots, BuildRanks;
        public int OlderPerk, NewerPerk;
        public float EntryCharge, PreviousTime;
        public int PreviousParts, PreviousKills;

        internal bool IsStop => ShiftRoute.Number(Leg) > 0 && (Leg != ShiftLeg.Yard || EntrySaved && !AwaitingGate);
        internal bool Valid => IsStop && Seconds >= 0f && !float.IsInfinity(Seconds)
            && Enum.IsDefined(typeof(ModuleKind), Weapon) && Enum.IsDefined(typeof(SupportKind), Support)
            && Enum.IsDefined(typeof(LoaderFit), Attachment);

        internal static string Place(ShiftLeg leg)
        {
            switch (leg)
            {
                case ShiftLeg.Yard: return "分拣场";
                case ShiftLeg.Rail: return "熔炉线";
                case ShiftLeg.Repair: return "维修车间";
                case ShiftLeg.Dock: return "装卸区";
                case ShiftLeg.Shear: return "剪切车间";
                case ShiftLeg.Prism: return "配电区";
                case ShiftLeg.Echo: return "隔音仓";
                case ShiftLeg.Bridge: return "移动栈桥";
                case ShiftLeg.Bell: return "落锤车间";
                case ShiftLeg.Reflow: return "熔炉吊装区";
                default: return FactoryPlan.For(leg)?.Name ?? "";
            }
        }
    }

    public sealed partial class DemoGame
    {
        private ShiftLeg shiftLeg;
        private int shiftSeed, shiftPay, stageParts;
        private float priorSeconds, legStart, finishedShiftTime;
        private LoaderFit freightFit;
        private bool newShiftRecord;

        private float ChapterTime => Mathf.Max(0, elapsed - legStart);
        private float ShiftClock => priorSeconds + ChapterTime;
        private bool OnShift => shiftLeg != ShiftLeg.None;
        internal bool IsMainShift => OnShift;

        private void ClockIn()
        {
            if (settings.Ticket != null && settings.Ticket.Valid) { ResumeStop(); return; }
            settings.Ticket = StartingTicket(ShiftLeg.Yard);
            settings.Save();
            ResumeStop();
        }

        private ShiftTicket StartingTicket(ShiftLeg leg)
        {
            return new ShiftTicket {
                Leg = leg, Seed = ContractSeed(), EntrySaved = true,
                Weapon = settings.ReadyWeapon, Support = settings.ReadySupport,
                WeaponRevision = settings.WeaponRevision, SupportRevision = settings.SupportRevision,
                Flywheel = settings.ReadyWeapon == ModuleKind.Saw
            };
        }

        private ShiftTicket PackGear()
        {
            return new ShiftTicket {
                Weapon = Loadout.CurrentModule, Support = Loadout.Support, Mods = Loadout.MutationIds(),
                WeaponRevision = settings.WeaponRevision, SupportRevision = settings.SupportRevision,
                Flywheel = FlywheelReady, Boosted = supportBoost, MutationsWaiting = pendingMutations,
                BringLoader = expansion != null ? parkedLoader : loader != null && loader.WasDriven || machineBay != null && parkedLoader,
                Attachment = expansion != null ? freightFit : loader?.Attachment ?? freightFit,
                PartEarned = expansion != null ? parkedPart : loader != null && loader.PartEarned && (YardOrder == null || loader.Attachment != LoaderFit.Stock) || machineBay != null && parkedPart
            };
        }

        private void UnpackGear(ShiftTicket ticket)
        {
            RestoreRunBuild(ticket);
            ModuleKind weapon = settings.WeaponRevision > ticket.WeaponRevision ? settings.ReadyWeapon : ticket.Weapon;
            SupportKind support = settings.SupportRevision > ticket.SupportRevision ? settings.ReadySupport : ticket.Support;
            Loadout.Equip(weapon);
            EquipVisual(weapon);
            FlywheelReady = weapon == ModuleKind.Saw && (settings.WeaponRevision > ticket.WeaponRevision || ticket.Flywheel);
            FitSupport(support);
            supportBoost = ticket.Boosted && support == ticket.Support;
            foreach (string id in ticket.Mods ?? Array.Empty<string>())
                if (!string.IsNullOrEmpty(id)) Loadout.TryAddMutation(id);
            upgraded = Loadout.MutationCount > 0;
            pendingMutations = ticket.MutationsWaiting;
        }

        private ShiftTicket GateTicket(ShiftLeg next)
        {
            var ticket = PackGear();
            ticket.Leg = next;
            ticket.Seed = shiftSeed;
            ticket.Risk = rail != null ? rail.Route == FurnaceRoute.Furnace : risky;
            ticket.Seconds = ShiftClock;
            ticket.Pay = YardOrder?.Total ?? shiftPay;
            ticket.Scrap = mission?.Progress.Scrap ?? RunProgress.YardScrapTarget;
            ticket.HoistDelivered = mission?.HoistDelivered ?? false;
            ticket.HoistClaimed = mission?.Progress.IsSideEventComplete(1) ?? false;
            ticket.EntrySaved = true;
            ticket.AwaitingGate = true;
            ticket.PreviousTime = ChapterTime;
            ticket.PreviousKills = kills;
            ticket.BuildSlots = (int[])modSlots.Clone();
            ticket.BuildRanks = (int[])runModRanks.Clone();
            ticket.OlderPerk = (int)olderPerk;
            ticket.NewerPerk = (int)newerPerk;
            ticket.EntryCharge = Mathf.Clamp(forkliftCharge, 0f, .30f);
            return ticket;
        }

        private void SaveStop(ShiftLeg next)
        {
            if (!OnShift || practiceLeg != ShiftLeg.None || settings.PracticeOnly ||
                settings.Ticket?.AwaitingGate == true || ShiftRoute.Next(shiftLeg) != next || next == ShiftLeg.None) return;
            var ticket = GateTicket(next);
            settings.ChapterReached = Mathf.Max(settings.ChapterReached, ShiftRoute.Number(next));
            settings.Ticket = ticket;
            stageParts = settings.Workshop.Earn(ShiftRoute.Number(shiftLeg));
            ticket.PreviousParts = stageParts;
            settings.Save();
        }

        internal void ReachedDock()
        {
            if (!Playing || shiftLeg != ShiftLeg.Repair) return;
            SaveStop(ShiftLeg.Dock);
            FinishPractice();
        }

        private void ContinueShift()
        {
            ShiftTicket ticket = settings.Ticket;
            if (ticket == null) return;
            if (ticket.AwaitingGate) { ResumeStop(); return; }
            if (shiftLeg == ShiftLeg.Repair && ticket.Leg == ShiftLeg.Dock && mission != null)
            {
                if (settings.WeaponRevision > ticket.WeaponRevision)
                {
                    Loadout.Equip(settings.ReadyWeapon);
                    EquipVisual(settings.ReadyWeapon);
                }
                if (settings.SupportRevision > ticket.SupportRevision && Loadout.Support != settings.ReadySupport)
                    FitSupport(settings.ReadySupport);
                stageParts = 0;
                priorSeconds = ticket.Seconds;
                legStart = elapsed;
                shiftLeg = ShiftLeg.Dock;
                SetScreen("hud");
                return;
            }

            ResumeStop();
        }

        private void ResumeStop()
        {
            ShiftTicket ticket = settings.Ticket;
            if (ticket == null || !ticket.Valid) return;
            if (!ticket.AwaitingGate) { EnterStop(ticket); return; }

            // A quit on the receipt or at the gates must not silently choose the safe route.
            ShiftLeg previous = ShiftRoute.Stops[ShiftRoute.Number(ticket.Leg) - 2];
            if (shiftLeg != previous || screen != "result")
            {
                shiftLeg = previous;
                shiftSeed = ticket.Seed;
                shiftPay = ticket.Pay;
                elapsed = ticket.PreviousTime;
                legStart = finishedShiftTime = 0f;
                priorSeconds = Mathf.Max(0, ticket.Seconds - elapsed);
                stageParts = ticket.PreviousParts;
                kills = ticket.PreviousKills;
                RestoreRunBuild(ticket);
            }
            SetScreen("gate_choice");
        }

        private void EnterStop(ShiftTicket ticket)
        {
            if (ticket == null || !ticket.Valid) return;
            shiftLeg = ticket.Leg;
            CampaignMachineModel.ActiveStageNumber = Mathf.Clamp(ShiftRoute.Number(ticket.Leg), 1, 30);
            shiftSeed = ticket.Seed;
            shiftPay = ticket.Pay;
            priorSeconds = ticket.Seconds;
            legStart = finishedShiftTime = 0f;
            newShiftRecord = false;
            risky = ticket.Risk;
            freightFit = ticket.Attachment;
            fullSelected = false;
            startDriving = false;
            // All 30 campaign stages run on the unified pure-roguelike combat loop (ZERO legacy puzzles, ZERO default forklifts!)
            StartRoguelikeStage(ticket.Leg, ticket);
        }

        private void RecordOriginalShift()
        {
            float time = ShiftClock;
            float best = risky ? settings.HotReflowTotalBest : settings.ServiceReflowTotalBest;
            if (best > 0 && time >= best) return;
            if (risky) settings.HotReflowTotalBest = time;
            else settings.ServiceReflowTotalBest = time;
        }

        private void CloseShift()
        {
            if (shiftLeg != ShiftLeg.LastDeparture || practiceLeg != ShiftLeg.None || settings.PracticeOnly ||
                settings.Ticket?.Leg != shiftLeg || settings.Ticket.AwaitingGate) return;
            finishedShiftTime = ShiftClock;
            newShiftRecord = settings.CampaignBest <= 0 || finishedShiftTime < settings.CampaignBest;
            if (newShiftRecord) settings.CampaignBest = finishedShiftTime;
            settings.ChapterReached = ShiftRoute.Stops.Length;
            settings.CampaignCleared = true;
            settings.Ticket = null;
            stageParts = settings.Workshop.Earn(ShiftRoute.Number(shiftLeg));
            settings.Save();
        }
    }
}
