#if NIGHTSHIFT_CAMPAIGN_CHECK
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private sealed partial class CampaignCheck
        {
            private IEnumerator SaveFrame(string filename)
            {
                yield return new WaitForEndOfFrame();
                var frame = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(folder, filename + ".png"), frame.EncodeToPNG());
                Destroy(frame);
            }

            // Render the scene to a texture even on a minimized QA player.
            private IEnumerator ReviewWorld(string label,int width=1600)
            {
                yield return new WaitForEndOfFrame();
                var cam=game.GameCamera;
                var old=cam.targetTexture;
                var active=RenderTexture.active;
                var rt=RenderTexture.GetTemporary(width,900,24);
                var shot=new Texture2D(width,900,TextureFormat.RGB24,false);
                try
                {
                    Shader.SetGlobalFloat("_NightShiftOffscreen",SystemInfo.graphicsUVStartsAtTop?1:0);
                    cam.targetTexture=rt;
                    cam.Render();
                    RenderTexture.active=rt;
                    shot.ReadPixels(new Rect(0,0,width,900),0,0);
                    shot.Apply();
                    File.WriteAllBytes(Path.Combine(folder,label+".png"),shot.EncodeToPNG());
                }
                finally
                {
                    Shader.SetGlobalFloat("_NightShiftOffscreen",0);
                    cam.targetTexture=old;
                    RenderTexture.active=active;
                    RenderTexture.ReleaseTemporary(rt);
                    Destroy(shot);
                }
            }

            private IEnumerator FoundryReview()
            {
                yield return Wait(81);
                yield return ReviewWorld("01-workshop");
                yield return Wait(171);
                yield return ReviewWorld("01b-loader");
                game.StartPractice(ShiftRoute.Stops[0]);
                yield return Until(() => game.CanReadInput, "practice ready",12);
                yield return Wait(15);
                yield return ReviewWorld("02-floor");
                game.SpawnRoguelikeBoss();
                var boss=game.roguelikeStageBoss;
                Need(boss!=null,"boss created");
                boss.transform.position=game.Player.position+new Vector3(3.4f,0,1.4f);
                game.Sound.SetMusicState("boss");
                yield return Wait(9);
                yield return ReviewWorld("03-ox");
                Transform cap=boss.GetComponentInChildren<BeastMotion>().transform.Find("ClutchCover");
                Need(cap!=null && cap.gameObject.activeSelf,"armor attached");
                boss.ReceiveHit(boss.Body.MaxArmor+1f, game.Player.position);
                if(boss.Body.Armor>0) boss.ShockCouplings(game.Player.position);
                Aim(boss.transform.position, height:0);
                yield return Wait(2);
                yield return KeyInput(ShiftControl.Crane);
                yield return Until(() => game.CraneStrikes==1, "drop hammer input",5);
                yield return Wait(11);
                yield return ReviewWorld("04-impact");
                Need(!cap.gameObject.activeSelf,"clutch exposed");
                yield return Wait(35);
                yield return ReviewWorld("05-breach");
                foreach(var state in new[]{"extraction","workshop","combat","boss"})
                {
                    game.Sound.SetMusicState(state);
                    Need(game.Sound.Mood==state,"music state "+state);
                }
                Report("PASS foundry review");
                Application.Quit(0);
            }

            private IEnumerator Showcase()
            {
                yield return Wait(60);
                yield return SaveFrame("01-menu");
                game.OnAction("chapters:open");
                yield return Wait(24);
                game.OnAction("chapters:pick:16");
                yield return Wait(25);
                yield return SaveFrame("02-level-select");
                for (int i = 1; i <= 30; i++)
                {
                    level = i;
                    game.StartPractice(ShiftRoute.Stops[i - 1]);
                    yield return Until(() => game.CanReadInput, "stage admission");
                    yield return Wait(9);
                    yield return SaveFrame($"level-{i:D2}");
                }
                game.StartPractice(ShiftLeg.WeldBay);
                yield return Until(() => game.CanReadInput, "weld bay admission");
                level = ShiftRoute.Number(ShiftLeg.WeldBay);
                Vector3 mark = Run.Plan.At(Run.Current.Sites[0]);
                yield return Walk(mark, 3.1f);
                yield return Until(() => game.Enemies.Any(unit => unit != null && unit.Body.Role == EnemyRole.ArcSpider),
                    "weld bay encounter spawned the arc spider");
                var spider = game.Enemies.First(unit => unit != null && unit.Body.Role == EnemyRole.ArcSpider);
                Vector3 point = spider.transform.position;
                yield return SaveFrame("07-weld-bay-encounter");
                game.Heat.Fire(game.Heat.Capacity * .86f);
                Aim(point, height: 0);
                yield return Wait(2);
                Input(Vector3.zero, ShiftControl.Crane);
                Aim(point, height: 0);
                yield return Wait(4);
                Need(game.CraneAiming, "X starts aiming");
                yield return SaveFrame("03-hammer-aim");
                Aim(point, height: 0);
                Input(Vector3.zero);
                yield return Until(() => game.CraneStrikes == 1, "first real X impact");
                yield return Wait(7);
                yield return SaveFrame("04-hammer-contact");
                yield return Until(() => game.CraneStrikes == 2, "heated X hits twice");
                yield return Wait(9);
                yield return SaveFrame("05-hammer-aftershock");
                Report("PASS X aim, first impact and heated second impact");
                File.WriteAllText(Path.Combine(folder, "pass.txt"), "Render captures complete.");
                Application.Quit(0);
            }

            private IEnumerator CheckWarden()
            {
                phase = "boss phase change";
                var floor = game.reflow;
                var boss = game.Enemies.First(unit => unit != null && unit.Body.Role == EnemyRole.FoundryWarden);
                boss.transform.position = ReflowYard.Pad;
                game.Player.position = ReflowYard.Pad + Vector3.forward * 2.5f;
                Need(floor.StartMagnet(), "magnet activates");
                yield return Until(() => floor.PadLive, "magnet opens");
                boss.transform.position = ReflowYard.Pad;
                floor.DischargeMagnet();
                floor.CraneHit(ReflowYard.Pad, CraneRadius);
                Need(floor.Open, "two mechanisms open first shell");
                game.RailDamage(boss, 2000, boss.Center);
                yield return Until(() => floor.SecondPhase, "crosses the second-phase threshold");
                Need(!boss.Body.IsDead && !floor.Open && Mathf.Abs(floor.BossHealth - .48f) < .001f,
                    "first opening can only bring the boss to its phase threshold");
                bool restarted = false;
                yield return Until(() => restarted || (restarted = floor.StartMagnet()), "magnet resets");
                yield return Until(() => floor.PadLive, "second magnet charge");
                boss.transform.position = ReflowYard.Pad;
                floor.DischargeMagnet();
                floor.CraneHit(ReflowYard.Pad, CraneRadius);
                Need(floor.Open && floor.Openings == 2, "boss can be opened again");
                game.RailDamage(boss, 2000, boss.Center);
                yield return Until(() => floor.Ready, "second-phase defeat opens exit");
                game.loader.Dismount();
                game.Player.position = ReflowYard.Exit;
                yield return KeyInput(ShiftControl.Interact);
                Need(game.screen == "result", "boss exit reaches normal result");
                if (FromEnv("NIGHTSHIFT_QA_WARDEN_FRAME", 0) == 1) yield return SaveFrame("06-boss-results");
            }
        }
    }
}
#endif
