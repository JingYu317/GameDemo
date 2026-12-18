#if NIGHTSHIFT_CAMPAIGN_CHECK
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private sealed partial class CampaignCheck
        {
            private const BindingFlags PrivateMembers = BindingFlags.NonPublic | BindingFlags.Instance;

            private IEnumerator CheckCrewRelease()
            {
                phase = "models and loadout";
                foreach (string name in new[] { "CrewHauler", "CrewRunner", "CrewGunner", "CrewShield", "CrewRepair",
                    "CrewMortar", "CrewForeman", "CrewPump", "CrewSwitch", "CrewHook", "CrewShunter" })
                {
                    Transform model = MachineModels.Build(name, game.RunWorld, Vector3.zero);
                    MeshFilter[] parts = model.GetComponentsInChildren<MeshFilter>();
                    Need(parts.Length > 0 && parts.All(p => p.sharedMesh != null), name + " has renderable geometry");
                    var bounds = parts[0].GetComponent<Renderer>().bounds;
                    foreach (MeshFilter part in parts) bounds.Encapsulate(part.GetComponent<Renderer>().bounds);
                    Need(bounds.size.y > .36f && bounds.size.y < 2.3f && bounds.min.y > -.08f,
                        name + " imports at ground level in meters: " + bounds);
                    Destroy(model.gameObject);
                }
                yield return SaveFrame("01-main-menu");
                typeof(DemoHud).GetMethod("ToggleCabinet", PrivateMembers).Invoke(game.hud, new object[] { true });
                typeof(DemoHud).GetField("tool", PrivateMembers).SetValue(game.hud, 8);
                game.OnAction("gear:weapon:2");
                game.OnAction("gear:support:2");
                for (int slot = 0; slot < 3; slot++) game.OnAction($"gear:skill:{slot}:1");
                yield return SaveFrame("02-loadout");
                DemoSettings loaded = DemoSettings.Load();
                Need(Enumerable.Range(0, 3).All(slot => loaded.SkillChoice(slot) == 1) &&
                    loaded.ReadyWeapon == ModuleKind.Arc && loaded.ReadySupport == SupportKind.Shield,
                    "workshop equipment survived save and reload");
                typeof(DemoHud).GetMethod("ToggleCabinet", PrivateMembers).Invoke(game.hud, new object[] { false });
                game.settings = loaded;
                game.OnAction("challenge:open");
                yield return Wait(22);
                Need(game.screen == "challenges", "challenge menu opens from main menu");
                yield return SaveFrame("03-challenges");
                game.OnAction("challenge:defend");
                yield return Until(() => game.Playing && game.CanReadInput, "defense admission");
                Need(game.Loadout.CurrentModule == ModuleKind.Arc && game.Loadout.Support == SupportKind.Shield,
                    "actual equipment enters a defense run");
                Need(game.HammerRadius(false) == 2.85f, "heavy hammer has the matching concentrated area");
                yield return KeyInput(ShiftControl.Pulse);
                Need(game.PulseCooldown > 9f, "equipped heavy pulse takes longer to recharge");
                yield return KeyInput(ShiftControl.Reel);
                Need(game.AnchorSeconds > 9f, "equipped long cable stays planted longer");
                yield return IntermissionAndDefense();

                phase = "repair boss";
                level = 5;
                game.StartPractice(ShiftLeg.Repair);
                yield return Until(() => game.Playing && game.CanReadInput, "repair admission");
                // Position the regression check at the actual pump task and use its real interact path.
                typeof(FullShiftMission).GetField("work", PrivateMembers).SetValue(game.mission, 7);
                yield return Wait(4);
                var fuse = (TransferFuse)typeof(FullShiftMission).GetField("transfer", PrivateMembers).GetValue(game.mission);
                game.Player.position = fuse.Target;
                yield return KeyInput(ShiftControl.Interact);
                Need(fuse.Carrying, "level 5 cartridge picked up");
                game.Player.position = fuse.Target;
                yield return KeyInput(ShiftControl.Interact);
                Need(game.mission.RepairChief != null, "restoring the pump spawns the foreman");
                var chief = game.mission.RepairChief;
                Need(game.mission.Objective == "打倒铆压领班", "the foreman must be beaten before advancing");
                game.RailDamage(chief, chief.Body.MaxHealth * .70f + chief.Body.Armor, chief.Center);
                Need(chief.BossPhase == 2 && !chief.Body.IsDead, "foreman enters the second phase");
                yield return SaveFrame("05-press-foreman");
                game.RailDamage(chief, 999, chief.Center);
                yield return Wait(8);
                Need((int)typeof(FullShiftMission).GetField("work", PrivateMembers).GetValue(game.mission) == 8,
                    "killing the foreman continues the repair level");
                Report("PASS L05 real pump interaction, two-phase foreman and progression");
                File.WriteAllText(Path.Combine(folder, "pass.txt"), "Crew, loadout, and defense checks passed.");
                Application.Quit(0);
            }

            private IEnumerator IntermissionAndDefense()
            {
                phase = "defense waves";
                var run = game.defense;
                yield return Until(() => game.Enemies.Any(Alive), "first wave deploys", 4f);
                DemoEnemy unit = game.Enemies.First(Alive);
                game.Player.position = ShiftWorld.At(9f, -4f);
                unit.transform.position = DefenseRun.Gate + Vector3.forward * 1.15f;
                yield return Until(() => run.Integrity < 97, "an intruder at the door damages it");
                yield return SaveFrame("04-defend");
                var checkedChiefs = new HashSet<EnemyRole>();
                for (int wave = 1; wave <= DefenseRun.WaveCount; wave++)
                {
                    int frames = Hz * 12;
                    while (!run.Resting && !run.Closed && frames-- > 0)
                    {
                        foreach (var target in game.Enemies.Where(Alive).ToArray())
                        {
                            if (EnemyCatalog.IsStationChief(target.Body.Role) && checkedChiefs.Add(target.Body.Role))
                            {
                                game.RailDamage(target, target.Body.MaxHealth * .70f + target.Body.Armor, target.Center);
                                Need(target.BossPhase == 2 && !target.Body.IsDead, "defense chief has a second phase");
                            }
                            game.RailDamage(target, 999, target.Center);
                        }
                        yield return null;
                    }
                    Need(run.Cleared == wave, "enemies cleared wave " + wave);
                    if (run.Closed) break;
                    float integrity = run.Integrity;
                    game.Player.position = DefenseRun.Gate + ShiftWorld.At(wave == 1 ? -3.7f : 3.65f, .25f);
                    yield return KeyInput(ShiftControl.Interact);
                    Need(run.Wave == wave + 1, "restock advances exactly one wave");
                    if (wave == 1) Need(run.Integrity > integrity, "repair raises door integrity");
                }
                Need(run.Closed && game.screen == "result" && checkedChiefs.Count == 3,
                    "all waves and three bosses reach the defense result");
                var saved = DemoSettings.Load();
                Need(saved.DefenseBestWave == DefenseRun.WaveCount && saved.DefenseBestScore > 0 && saved.Ticket == null,
                    "replay record saves separately from the main campaign");
                yield return SaveFrame("06-defense-result");
                Report("PASS 9 defense waves, three chiefs, two intermission choices, independent record");
                while (Time.unscaledTime < game.navigationUntil) yield return null;
                game.OnAction("challenge:open");
                while (Time.unscaledTime < game.navigationUntil) yield return null;
                game.OnAction("challenge:defend");
                yield return Until(() => game.Playing && game.CanReadInput, "defense replay starts");
                Need(game.defense != run && game.defense.Wave == 1 && game.defense.Integrity == 100,
                    "replay starts with a fresh gate");
            }
        }
    }
}
#endif
