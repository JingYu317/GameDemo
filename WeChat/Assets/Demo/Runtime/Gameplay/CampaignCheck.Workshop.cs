#if NIGHTSHIFT_CAMPAIGN_CHECK
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private sealed partial class CampaignCheck
        {
            private int MenuIndex(string id) =>
                (int)typeof(DemoHud).GetMethod("Index", PrivateMembers).Invoke(game.hud, new object[] { id });

            private void FocusMenu(string id)
            {
                Need(MenuIndex(id) >= 0, id + " is interactive");
                typeof(DemoHud).GetMethod("SetFocus", PrivateMembers).Invoke(game.hud, new object[] { id });
            }

            private IEnumerator MenuAction(string id)
            {
                FocusMenu(id);
                yield return ConfirmReceipt();
            }

            private IEnumerator CheckFirstUpgrade()
            {
                var camera = game.GameCamera.transform;
                Vector3 position = camera.position;
                Quaternion rotation = camera.rotation;
                yield return MenuAction("outcome-equipment");
                Need(game.hud.EquipmentOpen && Time.timeScale == 0, "equipment opens during a paused result");
                yield return MenuAction("tool-11");
                yield return MenuAction("gear-upgrade");
                Need(game.settings.Workshop.Parts == 3 && game.settings.Workshop.Rank(ModuleKind.Rivet) == 1,
                    "viewing upgrade keeps the balance and weapon rank");
                yield return MenuAction("upgrade-cancel");
                Need(game.settings.Workshop.Parts == 3 && MenuIndex("gear-upgrade") >= 0,
                    "cancel returns to the same weapon without charging");
                yield return MenuAction("gear-upgrade");
                yield return MenuAction("upgrade-confirm");
                Need(game.settings.Workshop.Parts == 0 && game.settings.Workshop.Rank(ModuleKind.Rivet) == 2,
                    "confirm installs one upgrade and consumes three parts");
                yield return MenuAction("upgrade-more");
                Need(MenuIndex("upgrade-confirm") < 0, "unaffordable upgrade cannot be confirmed");
                yield return MenuAction("parts-wallet");
                yield return MenuAction("return-materials");
                Need(MenuIndex("upgrade-cancel") >= 0, "material details return to the open upgrade preview");
                yield return MenuAction("upgrade-cancel");
                yield return MenuAction("close");
                Need(!game.hud.EquipmentOpen && game.screen == "result" && camera.position == position &&
                    Quaternion.Angle(camera.rotation, rotation) < .01f, "closing equipment restores settled results and their camera");
            }

            private IEnumerator CheckWorkshop()
            {
                phase = "workshop migration";
                Directory.CreateDirectory(DemoSettings.DataFolder);
                File.WriteAllText(Path.Combine(DemoSettings.DataFolder, "settings.json"),
                    "{\"ChapterReached\":17,\"SkillTuning\":7}");
                game.settings = DemoSettings.Load();
                Need(game.settings.Workshop.Parts == 57 && game.settings.SkillChoice(0) == 1 &&
                    game.settings.SkillChoice(1) == 1 && game.settings.SkillChoice(2) == 1, "legacy parts and skill migration");
                game.UpdateHud();

                phase = "choosing equipment";
                yield return MenuAction("equipment");
                yield return MenuAction("tool-0");
                yield return MenuAction("gear-equip");
                yield return MenuAction("parts-wallet");
                yield return SaveWorkshopFrame("01-material-detail");
                yield return MenuAction("return-materials");
                for (int rank = 2; rank <= WorkshopProgress.MaxRank; rank++)
                {
                    yield return MenuAction("gear-upgrade");
                    if (rank == 2)
                    {
                        yield return SaveWorkshopFrame("02-upgrade-preview");
                        yield return CheckUpgradeWriteFailure();
                    }
                    yield return MenuAction("upgrade-confirm");
                    int balance = game.settings.Workshop.Parts;
                    game.SetReadyGear("gear:upgrade:1:" + (rank - 1));
                    Need(game.settings.Workshop.Parts == balance, "duplicate confirmation is rejected");
                    Need(game.settings.Workshop.Rank(ModuleKind.Saw) == rank, "one upgrade per purchase");
                    if (rank == 2) yield return SaveWorkshopFrame("03-installed");
                    yield return MenuAction("upgrade-done");
                }
                Need(MenuIndex("gear-upgrade") < 0, "maxed weapon has no buy action");
                yield return SaveWorkshopFrame("04-weapon-upgrades");
                for (int slot = 0; slot < 3; slot++)
                {
                    yield return MenuAction("tool-" + (6 + slot));
                    yield return MenuAction("gear-skill-2");
                }
                yield return SaveWorkshopFrame("05-skill-loadout");
                yield return MenuAction("close");
                var saved = DemoSettings.Load();
                Need(saved.Workshop.Parts == 31 && saved.Workshop.Rank(ModuleKind.Saw) == 5 &&
                    saved.SkillChoice(0) == 2 && saved.SkillChoice(1) == 2 && saved.SkillChoice(2) == 2,
                    "parts, ranks and independent skills persist without paying legacy rewards twice");

                var profile = new PlayerLoadout { Workshop = saved.Workshop };
                foreach (ModuleKind module in System.Enum.GetValues(typeof(ModuleKind)))
                {
                    profile.Equip(module);
                    AttackProfile baseShot = profile.GetAttackProfile();
                    saved.Workshop.WeaponRanks[(int)module] = 5;
                    AttackProfile maxShot = profile.GetAttackProfile();
                    Need(module == ModuleKind.Saw || maxShot.Damage > baseShot.Damage && maxShot.HeatPerShot < baseShot.HeatPerShot,
                        module + " upgrade changes damage and heat");
                    bool bonus = module switch
                    {
                        ModuleKind.Rivet => maxShot.Cooldown < baseShot.Cooldown,
                        ModuleKind.Saw => maxShot.Bounces == 1,
                        ModuleKind.Arc => maxShot.ChainTargets == 1,
                        _ => maxShot.Radius > baseShot.Radius
                    };
                    Need(bonus, module + " max rank unlocks its distinct firing behavior");
                }
                game.settings = DemoSettings.Load();
                game.StartDefense();
                yield return Until(() => game.CanReadInput, "upgraded kit deployed");
                Need(game.Loadout.CurrentModule == ModuleKind.Saw && game.Loadout.WeaponRank == 5 &&
                    game.Loadout.CreateShot().Bounces == 1, "rank-five ability applies in play");

                phase = "magnetic pulse and cooling reel";
                Vector3 anchor = Where;
                Vector3 away = Vector3.forward;
                yield return KeyInput(ShiftControl.Reel);
                yield return Walk(anchor + away * 3.45f, .25f);
                Vector3 target = Where + away * 3.28f;
                var unit = game.Spawn(EnemyRole.Chaser, target);
                unit.Interrupt(3f);
                Aim(target);
                yield return KeyInput(ShiftControl.Pulse);
                yield return Until(() => (unit.transform.position - target).sqrMagnitude > .24f, "pulse pulls a live machine");
                Need(unit.CanBeTowed && (unit.transform.position - Where).sqrMagnitude < 10f, "magnetic pulse weakens and groups the target");
                game.Heat.Fire(77f);
                float cooldownBefore = game.PulseCooldown;
                yield return KeyInput(ShiftControl.Reel);
                yield return Until(() => game.LastDeliveredMachines > 0 && !game.Reeling, "reel drags a live target to the anchor");
                Need(game.Heat.Current < 34f && game.PulseCooldown < cooldownBefore - 2.9f, "delivery vents heat and hastens the pulse");
                yield return SaveWorkshopFrame("06-cooling-reel");

                phase = "cold double strike";
                Aim(anchor + away * 1.15f);
                yield return KeyInput(ShiftControl.Crane);
                yield return Until(() => game.CraneStrikes == 1, "first crane impact lands");
                yield return Until(() => game.CraneStrikes == 2, "second impact lands without high heat");
                Need(game.HotCraneCasts == 0, "double strike did not require heat");
                yield return SaveWorkshopFrame("07-double-strike");
                Report("PASS material inspection, upgrade confirmation, save rollback, all weapon ranks and perks, independent skills and skill effects");
                File.WriteAllText(Path.Combine(folder, "pass.txt"), "Workshop and skill checks passed.");
                Application.Quit(0);
            }

            private IEnumerator CheckUpgradeWriteFailure()
            {
                const string variable = "NIGHTSHIFT_USER_DATA_DIR";
                string original = Environment.GetEnvironmentVariable(variable);
                string blockedFolder = Path.Combine(folder, "blocked-upgrade-save");
                File.WriteAllText(blockedFolder, "");
                try
                {
                    Environment.SetEnvironmentVariable(variable, blockedFolder);
                    yield return MenuAction("upgrade-confirm");
                    Need(game.settings.Workshop.Parts == 57 && game.settings.Workshop.Rank(ModuleKind.Saw) == 1 &&
                        MenuIndex("upgrade-confirm") >= 0, "failed save rolls back the upgrade and leaves the preview open");
                }
                finally
                {
                    Environment.SetEnvironmentVariable(variable, original);
                    File.Delete(blockedFolder);
                }
                yield return new WaitForSecondsRealtime(.13f);
            }

            private IEnumerator SaveWorkshopFrame(string filename)
            {
                yield return new WaitForEndOfFrame();
                var target = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
                var previous = RenderTexture.active;
                var camera = game.GameCamera;
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                var frame = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                File.WriteAllBytes(Path.Combine(folder, filename + ".png"), frame.EncodeToPNG());
                Destroy(frame);
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
#endif
