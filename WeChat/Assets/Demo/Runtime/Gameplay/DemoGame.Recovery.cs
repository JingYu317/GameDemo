using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private LoaderFit recoveryFit = LoaderFit.Rebound;
        private RecoveryRun recovery;
        private string recoveryBackScreen = "workshop";
        private bool RelayAvailable => settings.ServiceReflowTotalBest>0 || settings.HotReflowTotalBest>0 ||
            settings.ServiceLongBest>0 || settings.HotLongBest>0 || settings.ServiceShiftBest>0 || settings.HotShiftBest>0 ||
            settings.Recovery.Rebound.Cleared>0 || settings.Recovery.Burst.Cleared>0;

        internal bool Recovering => recovery != null;
        internal LoaderFlight.AimPath? RecoveryAim => loader?.AimPath;
        internal bool IsRecoveryTarget(DemoEnemy unit) => recovery?.IsTarget(unit) == true || expansion?.IsFixture(unit) == true;
        internal void RecoveryContact(DemoEnemy unit, RecoveryHit hit)
        {
            recovery?.Hit(unit, hit);
            expansion?.Contact(unit, hit);
        }

        internal void RecoveryShotSettled()
        {
            recovery?.FinishShot();
            expansion?.ShotSettled();
        }

        private void HandleRecoveryAction(string action)
        {
            if (action=="recovery:relay" && RelayAvailable &&
                (screen=="recovery" || screen=="result" && (recovery?.Cleared==true || shiftLeg==ShiftLeg.Bell)))
            {
                StartRecovery(true);
                return;
            }
            if (action=="recovery:cash" && settings.Recovery.RelayClears>0 &&
                (screen=="recovery" || screen=="result" && recovery?.Relay==true && recovery.Cleared))
            {
                settings.Recovery.CashRelay(settings.Recovery.RelayPot);
                settings.Save();
                ResetWorld();
                SetScreen("recovery");
                Sound.Play("dispatch_latch",.8f);
                return;
            }
            if (action == "recovery:setup" && (screen == "workshop" || screen == "contract" || screen == "challenges" ||
                recovery != null && (screen == "result" || screen == "defeat")))
            {
                if (screen != "result" && screen != "defeat") recoveryBackScreen = screen;
                if (recovery != null) ResetWorld();
                SetScreen("recovery");
            }
            else if (screen == "recovery")
            {
                if (action == "recovery:deploy")
                {
                    StartRecovery();
                    return;
                }

                if (action != "recovery:burst" && action != "recovery:rebound") return;
                LoaderFit part = action == "recovery:burst" ? LoaderFit.Burst : LoaderFit.Rebound;
                if (part == recoveryFit) return;
                recoveryFit = part;
                Sound.Play("dispatch_switch", .70f);
                UpdateHud();
            }
        }

        private void StartRecovery(bool relay = false)
        {
            if (relay)
            {
                var book = settings.Recovery;
                if (book.RelayClears==0) book.RelayFirst=recoveryFit;
                recoveryFit=book.RelayClears%2==0 ? book.RelayFirst :
                    book.RelayFirst==LoaderFit.Rebound ? LoaderFit.Burst : LoaderFit.Rebound;
            }
            shiftLeg = ShiftLeg.None;
            railEntry = null;
            ResetWorld();
            baseYard.SetActive(false);
            yardLift.SetActive(false);
            DemoVisualFactory.CreateRecoveryArena(RunWorld);
            Physics.SyncTransforms();
            yardProps = new YardProps(this, recovery: true);
            recovery = new RecoveryRun(this, recoveryFit, settings.Recovery.For(recoveryFit), relay ? settings.Recovery : null);
            loader = new PlayerLoader(this, RecoveryRun.StartPoint, yard: false, recoveryFit, earned: true);
            loader.Board();
            recovery.Begin();
            ShowHint(relay ? "清掉金标就能收分。" + recovery.Trick + "另加 160。" : "铲起小机，甩向金标目标。", 5f);
            PlaceCombatCamera();
            settings.Save();
            Sound.Play("dispatch_launch", .79f);
            SetScreen("hud");
        }

        internal void EndRecovery(bool cleared)
        {
            if (recovery == null || recovery.Closed) return;
            if (cleared) Sound.Play("success", .87f);
            else lossSource = "时间到";
            SaveRecovery(cleared);
            SetScreen(cleared ? "result" : "defeat");
        }

        private void SaveRecovery(bool cleared)
        {
            if (recovery == null || recovery.Closed) return;
            recovery.Seal(cleared);
            settings.Save();
        }

        private void UpdateRecoveryHud()
        {
            state.Recovery = recovery;
            state.RelayAvailable = RelayAvailable;
            state.RecoveryFit = recoveryFit;
            state.RecoveryRecords = settings.Recovery;
            if (recovery == null) return;

            state.ZoneName = "回收棚";
            state.Objective = "";
            state.CanExtract = false;
            state.HasNextLevel = false;
        }
    }
}
