#if NIGHTSHIFT_CAMPAIGN_CHECK
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private sealed partial class CampaignCheck
        {

            private static readonly FieldInfo ReceiptOpened = typeof(DemoHud).GetField("openedAt", PrivateMembers);
            private static readonly FieldInfo ReceiptControls = typeof(DemoHud).GetField("controls", PrivateMembers);
            private static readonly PropertyInfo ReceiptCount = typeof(DemoHud).GetProperty("ReceiptCount", PrivateMembers);

            private IEnumerator CheckCampaignReceipts()
            {
                game.settings = new DemoSettings { Width = 960, Height = 540 };
                game.SetScreen("workshop");
                yield return new WaitForSecondsRealtime(.14f);
                yield return MenuAction("routes");
                yield return new WaitForSecondsRealtime(.14f);
                Need(MenuIndex("chapter-rush") < 0, "no duplicate campaign entry appears in the level list");
                yield return MenuAction("chapter-play");
                Need(game.practiceLeg == ShiftLeg.None, "starting the current level enters the main campaign");
                for (level = 1; level <= ShiftRoute.Stops.Length; level++)
                {
                    ShiftLeg leg = ShiftRoute.Stops[level - 1];
                    phase = "mainline defeat";
                    yield return VerifyStageDefeat(leg, false);

                    phase = "mainline clear";
                    yield return ClearStage();
                    yield return VerifyReceipt("result", level == 30 ? 2 : 3);
                    int reward = level % 5 == 0 ? 6 : 3;
                    Need(game.state.StageParts == reward, "stage displays its first-clear parts");
                    var saved = DemoSettings.Load();
                    Need(saved.Workshop.Parts == level * 3 + (level / 5) * 3 - (level > 1 ? 3 : 0),
                        "stage payout was saved exactly once");
                    if (level < ShiftRoute.Stops.Length)
                        Need(saved.Ticket?.Leg == ShiftRoute.Stops[level], "next stage saved before confirmation");
                    if (level == 1) yield return CheckFirstUpgrade();
                    if (leg == ShiftLeg.Repair)
                    {
                        yield return MenuAction("outcome-equipment");
                        yield return MenuAction("tool-1");
                        if (game.state.ReadyWeapon != ModuleKind.Arc) yield return MenuAction("gear-equip");
                        yield return MenuAction("close");
                    }

                    FullShiftMission repair = game.mission;
                    float health = game.Health;
                    FocusMenu("outcome-primary");
                    yield return ConfirmReceipt();
                    if (leg == ShiftLeg.Yard)
                        Need(game.Loadout.WeaponRank == 2 && game.Loadout.GetAttackProfile().Damage > 14f,
                            "upgraded weapon enters the next level");
                    if (leg == ShiftLeg.Repair)
                        Need(game.shiftLeg == ShiftLeg.Dock && ReferenceEquals(game.mission, repair) &&
                            game.Health == health && game.state.ChapterTime < .20f && game.Loadout.CurrentModule == ModuleKind.Arc,
                            "dock continues the same mission with the chosen weapon and a fresh timer");
                    if (leg == ShiftLeg.LastDeparture)
                        Need(game.screen == "workshop" && DemoSettings.Load().CampaignCleared, "campaign completion returns to menu");
                    Report($"PASS mainline L{level:D2}: defeat, retry, animated clear, confirmation");
                }

                for (level = 1; level <= ShiftRoute.Stops.Length; level++)
                {
                    ShiftLeg leg = ShiftRoute.Stops[level - 1];
                    game.StartPractice(leg);
                    phase = "level select defeat";
                    yield return VerifyStageDefeat(leg, true);
                    phase = "level select clear";
                    yield return ClearStage();
                    yield return VerifyReceipt("result", 2);
                    Need(game.state.StageParts == 0 && DemoSettings.Load().Workshop.Parts == 105,
                        "replay keeps the campaign wallet unchanged");
                    yield return ConfirmReceipt();
                    Need(game.screen == "chapters", "single-level result returns to level selection");
                    Report($"PASS level select L{level:D2}: defeat, retry, animated clear, confirmation");
                }

                Need(MenuIndex("chapter-rush") < 0, "chapter menu contains no separate campaign chain");
                File.WriteAllText(Path.Combine(folder, "pass.txt"), "30 campaign and 30 single-level results verified.");
                Application.Quit(0);
            }

            private IEnumerator VerifyStageDefeat(ShiftLeg leg, bool practice)
            {
                yield return WaitForStageInput();
                Need(game.shiftLeg == leg, "expected stage after confirmation");
                game.invulnerable = 0;
                game.DamagePlayer(250, game.Player.position + Vector3.forward);
                yield return VerifyReceipt("defeat", 2);
                if (practice)
                {
                    keyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
                    yield return Wait(2);
                }
                yield return ConfirmReceipt();
                yield return WaitForStageInput();
                Need(game.Playing && game.shiftLeg == leg && game.Health > 0, "retry restarts the same stage");
            }

            private IEnumerator WaitForStageInput()
            {
                for (int frame = 0; !game.CanReadInput && frame < Hz * 7; frame++)
                {
                    if (game.screen == "upgrade" && Time.unscaledTime >= game.navigationUntil && MenuIndex("choice-0") >= 0)
                        yield return MenuAction("choice-0");
                    else
                        yield return null;
                }
                Need(game.CanReadInput, "stage is accepting input");
            }

            private IEnumerator ClearStage()
            {
                // Arrange the last checkpoint and exercise the real exit interaction.
                if (game.YardOrder != null)
                {
                    game.loader.Dismount();
                    game.Player.position = game.ShippingLift;
                    typeof(YardShift).GetProperty("Phase", PrivateMembers).SetValue(game.YardOrder, YardPhase.Checkout);
                    yield return KeyInput(ShiftControl.Interact);
                }
                else if (game.machineBay != null)
                {
                    typeof(NightBay).GetField("ready", PrivateMembers).SetValue(game.machineBay, true);
                    game.Player.position = game.machineBay.Exit;
                    Need(game.machineBay.Use(), "machine bay exit accepts interaction");
                }
                else if (game.rail != null)
                {
                    typeof(FurnaceRun).GetProperty("Phase", PrivateMembers).SetValue(game.rail, FurnacePhase.Unloading);
                    game.rail.Tick(1.5f, false);
                }
                else if (game.mission != null)
                {
                    bool repair = game.shiftLeg == ShiftLeg.Repair;
                    var progress = game.mission.Progress;
                    progress.AddScrap(RunProgress.CargoScrapTarget);
                    if (!repair)
                    {
                        progress.RecordKill(boss: true);
                        Need(progress.TryAdvance() && progress.ReleaseLiftLock() && progress.ReleaseLiftLock(), "dock lift unlocked");
                    }
                    typeof(FullShiftMission).GetField("work", PrivateMembers).SetValue(game.mission, repair ? 9 : 16);
                    game.Player.position = ShiftWorld.At(0, repair ? 46 : 76);
                    yield return KeyInput(ShiftControl.Interact);
                }
                else if (game.reflow != null)
                {
                    typeof(ReflowYard).GetField("motorDown", PrivateMembers).SetValue(game.reflow, true);
                    game.Player.position = ReflowYard.Exit;
                    Need(game.reflow.Use(), "foundry exit accepts interaction");
                }
                else
                {
                    typeof(FactoryRun).GetField("index", PrivateMembers).SetValue(Run, Run.Plan.Steps.Length);
                    game.Player.position = Run.Guidance;
                    Need(Run.Use(), "factory exit accepts interaction");
                }
            }

            private IEnumerator VerifyReceipt(string outcome, int buttons)
            {
                Need(game.screen == outcome && game.hud.CurrentScreen == outcome && Time.timeScale == 0, "exit opens paused receipt");
                var controls = (IList)ReceiptControls.GetValue(game.hud);
                Need(controls.Count == 0, "receipt starts without active buttons");
                float elapsed = game.elapsed;

                ReceiptOpened.SetValue(game.hud, Time.unscaledTime - .44f);
                yield return Wait(1);
                float rolling = (float)ReceiptCount.GetValue(game.hud);
                Need(rolling > 0 && rolling < 1 && controls.Count == 0, "counter rolls before the controls appear");

                ReceiptOpened.SetValue(game.hud, Time.unscaledTime - .93f);
                yield return Wait(2);
                Need((float)ReceiptCount.GetValue(game.hud) == 1 && game.elapsed == elapsed, "counter reaches the frozen stage time");
                Need(controls.Count == buttons, "finished receipt has the expected actions");
                while (Time.unscaledTime < game.navigationUntil) yield return null;
            }

            private IEnumerator CheckReceipts()
            {
                phase = "animated result";
                level = ShiftRoute.Number(ShiftLeg.Reflow);
                game.StartPractice(ShiftLeg.Reflow);
                yield return Until(() => game.CanReadInput, "stage admission");
                yield return Wait(Hz * 9);
                yield return CheckWarden();
                Need(game.screen == "result" && Time.timeScale == 0 && game.elapsed > 5, "boss clear opens timed, paused result");

                // Use the same renderer at regular intervals for a preview independent of capture I/O.
                FieldInfo opened = typeof(DemoHud).GetField("openedAt", BindingFlags.Instance | BindingFlags.NonPublic);
                opened.SetValue(game.hud, Time.unscaledTime);
                yield return ConfirmReceipt();
                Need(game.screen == "result", "confirm before buttons appear leaves the result open");
                if (FromEnv("NIGHTSHIFT_QA_RECEIPT_FRAMES", 0) == 1)
                    yield return CaptureReceipt(opened, "clear");
                yield return new WaitForSecondsRealtime(1);
                yield return ConfirmReceipt();
                Need(game.screen == "chapters", "visible result button returns to level selection");
                Report("PASS boss clear, animation with gameplay paused, and confirmed return to chapters");

                phase = "animated defeat";
                game.StartPractice(ShiftLeg.Reflow);
                yield return Until(() => game.CanReadInput, "stage restarted");
                yield return Wait(Hz * 5);
                game.DamagePlayer(250, game.Player.position + Vector3.forward);
                Need(game.screen == "defeat" && Time.timeScale == 0, "lethal damage opens paused defeat");
                if (FromEnv("NIGHTSHIFT_QA_RECEIPT_FRAMES", 0) == 1)
                    yield return CaptureReceipt(opened, "defeat");
                yield return new WaitForSecondsRealtime(1);
                yield return Wait(2);
                // The retry button is the second control on the single-stage result.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
                yield return Wait(2);
                yield return ConfirmReceipt();
                Need(game.screen == "hud" && Time.timeScale == 1 && game.Health > 0, "retry starts the stage again");
                Report("PASS defeat, animated retry, and gameplay resumed");
                File.WriteAllText(Path.Combine(folder, "pass.txt"), "Animated results verified.");
                Application.Quit(0);
            }

            private IEnumerator ConfirmReceipt()
            {
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return Wait(2);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Wait(2);
            }

            private IEnumerator CaptureReceipt(FieldInfo opened, string title)
            {
                const int frames = 25;
                for (int index = 0; index <= frames; index++)
                {
                    opened.SetValue(game.hud, Time.unscaledTime - index / 24f);
                    yield return SaveFrame(title + "-" + index.ToString("D2"));
                    // Re-enter the next frame before LateUpdate rebuilds the overlay.
                    yield return null;
                }
            }
        }
    }
}
#endif
