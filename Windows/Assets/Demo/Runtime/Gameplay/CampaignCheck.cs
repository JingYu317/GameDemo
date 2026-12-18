#if NIGHTSHIFT_CAMPAIGN_CHECK
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        [DefaultExecutionOrder(250)]
        private sealed partial class CampaignCheck : MonoBehaviour
        {
            private const int Hz = 45;
            internal static bool IsRunning { get; private set; }
            private DemoGame game;
            private Keyboard keyboard;
            private Mouse mouse;
            private string folder, phase;
            private int level;
            private int initialStep;
            private FactoryRun Run => game.expansion;
            private Vector3 Where => game.Player.position;

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
            private static void Launch()
            {
                string destination = Environment.GetEnvironmentVariable("NIGHTSHIFT_CAMPAIGN_QA");
                if (string.IsNullOrEmpty(destination)) return;
                IsRunning = true;
                Application.runInBackground = true;
                Application.targetFrameRate = 180;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                QualitySettings.vSyncCount = 0;
                Time.captureFramerate = Hz;
                var check = new GameObject("Campaign input test").AddComponent<CampaignCheck>();
                check.folder = destination;
                Directory.CreateDirectory(destination);
                check.StartCoroutine(check.Play());
            }

            private void Report(string message)
            {
                Debug.Log("[CAMPAIGN] " + message);
                File.AppendAllText(Path.Combine(folder, "levels.txt"), message + "\n");
            }

            private void Need(bool condition, string message)
            {
                if (condition) return;
                string detail = $"L{level:D2} step {Run?.Step} F{Time.frameCount} {phase} {game.screen} at {Where:F2} " +
                    $"HP {game.Health:F1} {Run?.Objective}: {message} {game.lossSource}";
                if (Run != null)
                    foreach (var unit in game.Enemies.Where(unit => unit != null && !unit.Body.IsDead))
                        Debug.Log($"[CAMPAIGN] live {unit.Body.Role} at {unit.transform.position:F2} HP {unit.Body.Health:F1} armor {unit.Body.Armor:F1}");
                Report("FAIL " + detail);
                Application.Quit(2);
                throw new InvalidOperationException(detail);
            }

            private static T Read<T>(FactoryRun run, string member) =>
                (T)typeof(FactoryRun).GetField(member, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(run);

            private static int FromEnv(string name, int fallback) =>
                int.TryParse(Environment.GetEnvironmentVariable(name), out int number) ? number : fallback;

            private static IEnumerator Wait(int frames)
            {
                while (frames-- > 0) yield return null;
            }

            private IEnumerator Until(Func<bool> check, string reason, float seconds = 5)
            {
                int frames = Mathf.CeilToInt(Hz * seconds);
                while (!check() && frames-- > 0 && game.Playing) yield return null;
                Need(check(), reason);
            }

            private IEnumerator Play()
            {
                game = FindObjectOfType<DemoGame>();
                keyboard = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                if(FromEnv("FILM02",0)>0){yield return Wait(2);yield return FilmPlay();yield break;}
                yield return Wait(24);
                Need(ShiftRoute.Stops.Length == 30 && ShiftRoute.Stops.Distinct().Count() == 30, "chapter IDs");
                if(FromEnv("PRESS_LIVE",0)>0){
                    level=2;Time.captureFramerate=0;Application.targetFrameRate=30;
                    game.StartPractice(ShiftRoute.Stops[1]);yield return Wait(12);
                    var start=Time.unscaledTime;
                    for(int n=0;n<6100;n++){
                        if(game.screen=="pause")game.OnAction("resume");
                        if(game.hasActiveDraft){
                            Report("draft "+game.pressChoice);
                            yield return Wait(90);
                            game.PickRunMod(0);yield return null;continue;
                        }
                        if(!game.Playing)break;
                        if(n%200==0)Report($"LIVE {Time.unscaledTime-start:F1}s {Where} phase {game.lineA.phase02} hp {game.health} kills {game.kills} boss {game.stageBossBody?.Health}");
                        if(game.lineA.phase02==11)Need(Where.x>=-22,"sealed arena");
                        var target=game.Enemies.Where(t=>t&&!t.Body.IsDead).OrderBy(t=>(t.transform.position-Where).sqrMagnitude).FirstOrDefault();
                        var goal=new Vector3(1,0,Mathf.Clamp(-Where.z*.5f,-1,1));
                        if(game.lineA.phase02>=8&&Where.x>-44&&Where.x<-35&&game.jackpot==0&&game.mods02<8){
                            Aim(new Vector3(-33,0,1),true);Input(Vector3.right);yield return null;continue;
                        }
                        if(game.Arrival02>=0){Aim(Where);Input(Vector3.zero);yield return null;continue;}
                        if(target){
                            var delta=target.transform.position-Where;
                            if(game.steelPhase==2&&game.exposed02<=0&&target.Body.Role==EnemyRole.Boss&&target.transform.position.sqrMagnitude<10f){
                                Aim(new Vector3(0,0,-3.6f),true);Input(-Where);
                                yield return null;continue;
                            }
                            var walk=delta.magnitude>8?delta:delta.magnitude<3?-delta:Vector3.Cross(delta,Vector3.up);
                            if(game.lineA.phase02<3||game.lineA.phase02>=6&&game.lineA.phase02<=10)walk=goal;
                            if(game.DrivingLoader)walk=delta;
                            else if(game.lineA.phase02==11&&Where.magnitude>15)walk=-Where;
                            Aim(target.transform.position,true);
                            ShiftControl? action=null;
                            if(game.ForkliftSummonReady&&n%5==0&&(game.lineA.phase02<6||game.lineA.phase02==11))action=ShiftControl.Summon;
                            else if(game.DuelWindup>.77f&&n%3==0)action=ShiftControl.Dash;else if(delta.magnitude<6&&n%16==0)action=ShiftControl.Pulse;
                            else if(n%153==3||n%153==4)action=ShiftControl.Crane;
                            else if(n%43==0)action=ShiftControl.Dash;
                            Input(walk,action);
                        }else{Aim(Where+goal*6);Input(goal);}
                        yield return null;
                    }
                    Report($"LIVE finish {game.screen} {Time.unscaledTime-start:F1}s {Where} hp {game.health} kills {game.kills}");
                    yield return SaveFrame("Playtest");Application.Quit();yield break;
                }
                if(FromEnv("HEX_CHECK",0)>0){
                    level=1;Time.captureFramerate=30;
                    game.StartPractice(ShiftRoute.Stops[0]);yield return Wait(18);
                    game.OpenRunModDraft();yield return Wait(78);
                    Need(game.screen=="mod_draft","draft visible");
                    yield return ReviewWorld("Standard");
                    while(Time.unscaledTime<game.navigationUntil)yield return null;
                    mouse.MakeCurrent();
                    var refreshAt=new Vector2(386,223);
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=refreshAt,buttons=1});yield return Wait(3);
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=refreshAt});yield return Wait(15);
                    Need(game.activeDraftRerolled[0],"refresh");
                    while(Time.unscaledTime<game.navigationUntil)yield return null;
                    keyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Digit2));yield return Wait(3);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Wait(6);
                    Need(!game.hasActiveDraft,"pick");
                    game.OpenRunModDraft(true);yield return Wait(78);
                    yield return ReviewWorld("Rare");
                    while(Time.unscaledTime<game.navigationUntil)yield return null;
                    game.OnAction("mod:pick:0");yield return Wait(6);
                    Need(!game.hasActiveDraft,"rare pick");
                    game.OpenRunModDraft();
                    game.activeDraft[0]=game.NextCard(RunModId.OverloadFuel);
                    game.activeDraft[1]=game.NextCard(RunModId.FlameScoop);
                    game.activeDraft[2]=game.NextCard(RunModId.EmpDrop);
                    yield return Wait(80);
                    yield return ReviewWorld("Gold");
                    mouse.MakeCurrent();
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(205,73)});
                    yield return Wait(16);yield return ReviewWorld("Detail");
                    var glass=InputSystem.AddDevice<Touchscreen>();
                    glass.MakeCurrent();
                    foreach(int wide in new[]{2000,2100}){
                        Screen.SetResolution(wide/2,450,FullScreenMode.Windowed);yield return Wait(24);
                        Vector2 tap=new Vector2(Screen.width*.5f-585*Screen.height/900f,74*Screen.height/900f);
                        InputSystem.QueueStateEvent(glass,new TouchState{touchId=wide,position=tap,phase=UnityEngine.InputSystem.TouchPhase.Began});
                        yield return Wait(4);
                        InputSystem.QueueStateEvent(glass,new TouchState{touchId=wide,position=tap,phase=UnityEngine.InputSystem.TouchPhase.Ended});
                        yield return Wait(8);
                        yield return ReviewWorld("Touch"+wide,wide);
                    }
                    InputSystem.RemoveDevice(glass);keyboard.MakeCurrent();
                    Screen.SetResolution(1600,900,FullScreenMode.Windowed);yield return Wait(30);
                    for(int i=0;i<5;i++){
                        game.modSlots[i]=i; game.runModRanks[i]=1;
                    }
                    game.OnAction("mod:swap:1");yield return Wait(50);
                    game.OnAction("mod:swap:4");yield return Wait(20);
                    Need(game.modSlots[1]==4&&game.modSlots[4]==1,"swap");
                    game.OnAction("mod:pick:2");yield return Wait(12);
                    level=2;game.StartPractice(ShiftRoute.Stops[1]);yield return Wait(18);
                    for(int i=0;i<3;i++){
                        game.drafts02=1<<i;
                        yield return Until(()=>game.pressChoice==i+1,"press draft");
                        yield return Wait(78);yield return ReviewWorld("Press"+(i+1));
                        int offered=game.offer[i];
                        while(Time.unscaledTime<game.navigationUntil)yield return null;
                        game.OnAction("mod:pick:"+i);yield return Wait(6);
                        Need(game.Boost02(offered)&&game.screen=="hud","press pick");
                    }
                    Report("HEX PASS: mouse refresh, Digit2, rare, active-reserve swap, three press offers");Application.Quit();yield break;
                }
                if(FromEnv("GRIP_CHECK",0)>0){
                    level=2;Time.captureFramerate=30;game.StartPractice(ShiftRoute.Stops[1]);yield return Wait(18);
                    game.invulnerable=100;yield return Until(()=>game.CanReadInput,"input");
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.link02.Mode==0,"jack module");
                    foreach(string kind in new[]{"Water","Wood","Enemy"}){
                        game.Player.position=kind=="Water"?new Vector3(-209,0,1):new Vector3(-205,0,-1);
                        game.PlaceCombatCamera();yield return Wait(3);
                        if(kind=="Enemy"){
                            var victim=game.Spawn(EnemyRole.Gunner,Where+Vector3.right*1.4f);
                            DayRig.Dress(victim,game);victim.Body.TakeDamage(victim.Body.Armor);victim.Interrupt(3);
                        }
                        for(int j=0;j<5;j++){Aim(Where+(kind=="Water"?Vector3.forward:Vector3.right)*6,true);yield return Wait(1);}
                        Aim(Where);Report(kind+" actual "+game.link02.AirCargo+" enemy "+game.link02.AirEnemy);
                        Need(kind=="Enemy"?game.link02.AirEnemy:game.link02.AirCargo==kind,kind);
                        yield return Wait(6);yield return ReviewWorld(kind);yield return Wait(34);
                    }
                    game.Player.position=new Vector3(-206,0,-3);game.PlaceCombatCamera();yield return Wait(4);
                    yield return KeyInput(ShiftControl.Interact);Need(game.link02.Mode==1,"swap");
                    Report("Direct swap PASS");
                    for(int j=0;j<460&&game.link02.Mode==1;j++){
                        if(game.screen=="mod_draft"){
                            Aim(Where);yield return Wait(18);
                            game.PickRunMod(0);Report("Upgrade chosen during cooldown test");
                        }else Aim(Where+Vector3.right*4,true);
                        yield return Wait(1);
                    }
                    Aim(Where);Need(game.link02.Mode<0,"automatic eject");Report("GRIP PASS");
                    Application.Quit();yield break;
                }
                if(FromEnv("LORE_CHECK",0)>0){
                    level=2;Time.captureFramerate=0;Application.targetFrameRate=60;game.StartPractice(ShiftRoute.Stops[1]);
                    yield return Until(()=>game.reel&&game.reel.frame>85,"video",24);
                    Report("Video frame "+game.reel.frame);yield return ReviewWorld("Intro");
                    keyboard.MakeCurrent();
                    string option=System.Environment.GetEnvironmentVariable("LORE_METHOD");
                    if(option=="click"){mouse.MakeCurrent();InputSystem.QueueStateEvent(mouse,new MouseState{buttons=1});}
                    else if(option=="end"){
                        long lastDecoded=0;
                        while(game.reel&&Time.realtimeSinceStartup-game.reelStart<29){lastDecoded=game.reel.frame;yield return null;}
                        Report("Last frame "+lastDecoded+" at "+(Time.realtimeSinceStartup-game.reelStart));
                        Need(lastDecoded>=490&&game.reelEnded,"play to end");
                    }
                    else InputSystem.QueueStateEvent(keyboard,new KeyboardState(option=="esc"?Key.Escape:Key.Space));
                    yield return Wait(2);
                    Need(!game.reel,"immediate skip");
                    Report("Exit "+(option??"space"));
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return Until(()=>!game.reel&&game.CanReadInput,"resume");yield return Wait(8);
                    yield return ReviewWorld("Skip");Report("LORE PASS");Application.Quit();yield break;
                }
                if(FromEnv("REEL_CHECK",0)>0){yield return Reel();yield break;}
                if(FromEnv("PORT_CHECK",0)>0){
                    yield return Wait(65);game.OnAction("chapters:open");yield return Wait(26);
                    game.OnAction("chapters:pick:1");yield return Wait(65);
                    yield return ReviewWorld("Chapters");
                    level=2;Time.captureFramerate=30;game.StartPractice(ShiftRoute.Stops[1]);yield return Wait(9);
                    game.invulnerable=100;game.Player.position=new Vector3(-203,0,3);game.PlaceCombatCamera();
                    yield return Wait(18);
                    yield return View02("Wall",new Vector3(-199,1,10),3.35f);
                    yield return View02("Hatch",new Vector3(-202,0,-5.7f),3.1f);
                    yield return Wait(3);yield return ReviewWorld("Dispatch");
                    yield return Wait(17);yield return ReviewWorld("Battle");
                    yield return Wait(23);
                    foreach(var unit in game.Enemies.ToArray())if(unit&&!unit.Body.IsDead)game.RailDamage(unit,100000,Where);
                    yield return Until(()=>game.pressChoice==1,"draft");
                    yield return Wait(20);yield return ReviewWorld("Draft");
                    game.PickRunMod(0);yield return Wait(12);
                    game.Player.position=new Vector3(-197,0,-3);game.PlaceCombatCamera();
                    yield return Wait(4);
                    Need(game.Enemies.Any(e=>e&&!e.Body.IsDead&&e.Body.Role==EnemyRole.Chaser&&Vector3.Distance(e.transform.position,Where)<5),"ambush");
                    Report("Crate ambush PASS");
                    var hidden=new Vector3(-151,0,-3);
                    game.link02.Hit(hidden-Vector3.right,hidden+Vector3.right,.15f);
                    Need(game.Enemies.Any(e=>e&&!e.Body.IsDead&&e.Body.Role==EnemyRole.Chaser&&Vector3.Distance(e.transform.position,hidden)<2),"crate shot");
                    Report("Early ambush hit PASS");
                    game.Player.position=new Vector3(-178,0,0);yield return Wait(6);
                    var testUnit=game.Spawn(EnemyRole.Gunner,Where+Vector3.right*1.5f);
                    testUnit.Body.TakeDamage(testUnit.Body.Armor);testUnit.Interrupt(3);Aim(testUnit.transform.position);
                    yield return Wait(3);
                    int oldCount=game.salvages;yield return KeyInput(ShiftControl.Salvage);
                    yield return Until(()=>game.salvages>oldCount,"Q salvage");
                    Report("Q PASS");
                    game.Player.position=new Vector3(-126,0,8);game.PlaceCombatCamera();
                    yield return Wait(34);yield return ReviewWorld("Plaza");
                    yield return View02("PressWall",new Vector3(-116,1.5f,14),11);
                    yield return View02("PressHatch",new Vector3(-115,0,-12.6f),4);
                    
                    Report("PORT PASS");Application.Quit();yield break;
                }
                if(FromEnv("SHELL_CHECK",0)>0){
                    level=2;Time.captureFramerate=30;
                    game.StartPractice(ShiftRoute.Stops[1]);yield return Wait(20);
                    game.invulnerable=300;
                    yield return Until(()=>game.CanReadInput,"shell input");
                    game.Player.position=new Vector3(-214,0,5);game.PlaceCombatCamera();yield return Wait(4);
                    var anchorPos=Where;
                    game.sessionClears=3;
                    void Salvage(EnemyRole role){
                        var bot=game.Spawn(role,anchorPos+Vector3.right*1.55f);
                        Need(bot,"spawn");
                        game.RailDamage(bot,99999,Where);
                    }
                    Salvage(EnemyRole.Gunner);yield return Wait(23);
                    Report("wreck "+game.LinkHint);
                    Need(game.salvageCore!=null,"no core at "+Where+" "+game.LinkHint);
                    yield return ReviewWorld("Core");
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.shellId=="Rivet"&&game.shellLeft>29&&game.shellLeft<=30&&!game.CanAscend,"pilot "+game.ShellStatus);
                    var victim=game.Spawn(EnemyRole.Shield,Where+Vector3.right*4);
                    yield return Wait(3);
                    float beforeShell=victim.Body.Health+victim.Body.Armor;Aim(victim.Center,true);yield return Wait(3);Aim(Where);
                    Need(game.powerWait>0&&victim.Body.Health+victim.Body.Armor<beforeShell,"special hit");
                    yield return ReviewWorld("Pilot");yield return View02("PilotDetail",Where+Vector3.up,2.8f);
                    game.TickShell(game.shellLeft-.1f,false);Need(game.shellVisual,"early exit");
                    game.TickShell(.2f,false);Need(!game.shellVisual&&game.covered.Count==0,"timeout");
                    Report("30s PASS");
                    Salvage(EnemyRole.Chaser);yield return Wait(4);
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.CanAscend,"ready "+game.ShellStatus+" "+game.LinkHint);
                    yield return KeyInput(ShiftControl.Salvage);
                    Need(game.chosenBoss==2,"switch");
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.shellBoss==2&&game.shellLeft>39&&game.shellLeft<=40,"mantis "+game.ShellStatus);
                    Aim(Where+Vector3.right*6,true);yield return Wait(3);Aim(Where+Vector3.right*6);
                    yield return Wait(9);yield return KeyInput(ShiftControl.Salvage);
                    Need(game.ultimateWait>11,"boss ultimate");yield return ReviewWorld("Mantis");yield return View02("MantisDetail",Where+Vector3.up,3);
                    game.TickShell(game.shellLeft-.1f,false);Need(game.shellVisual,"early boss exit");
                    game.TickShell(.2f,false);Need(!game.shellVisual&&game.coreCharge==0,"boss timeout");Report("40s PASS");
                    game.coreCharge=2;game.chosenBoss=30;
                    Need(!game.StartShell(null,30),"locked boss");
                    foreach(var role in new[]{EnemyRole.Repair,EnemyRole.Dasher,EnemyRole.Shield,EnemyRole.Carrier}){
                        game.ClearShell();Salvage(role);
                        Need(game.cores.Count==1&&game.StartShell(game.cores[0],0),"recovery "+role);
                        game.CastShell(Vector3.right,false);game.CastShell(Vector3.right,true);
                        Report("chassis "+game.shellId);yield return Wait(1);
                    }
                    game.sessionClears=(1<<30)-1;
                    for(int id=1;id<=30;id++){
                        game.StopShell();game.Player.position=anchorPos;game.chosenBoss=id;game.coreCharge=2;
                        Need(game.StartShell(null,id)&&game.shellMotion,"rig "+id);
                        game.CastShell(Vector3.back,false);game.CastShell(Vector3.back,true);game.CastShell(Vector3.back,false,true);
                        yield return Wait(2);
                        if(game.screen=="mod_draft"){
                            float remaining=game.shellLeft;yield return Wait(3);
                            Need(game.shellLeft==remaining,"draft timer");
                            game.PickRunMod(0);yield return Wait(5);Report("draft pause PASS");
                        }
                        Report("rig and powers "+id+" "+game.ShellStatus);
                    }
                    game.forkliftCharge=1;yield return KeyInput(ShiftControl.Summon);
                    Need(game.SeatLocked&&!game.shellVisual,"T");
                    Report("SHELL PASS");Application.Quit();yield break;
                }
                if(FromEnv("FPS_CHECK",0)>0){
                    level=2;Time.captureFramerate=0;game.StartPractice(ShiftRoute.Stops[1]);game.invulnerable=200;
                    QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
                    var benchCam=game.GameCamera;
                    var benchRT=RenderTexture.GetTemporary(1600,900,24);
                    benchCam.enabled=false;benchCam.targetTexture=benchRT;
                    for(int j=0;j<60;j++){benchCam.Render();yield return null;}
                    var ms=new double[420];double startTime=Time.realtimeSinceStartupAsDouble,lastTime=startTime;
                    for(int sample=0;sample<ms.Length;sample++){
                        if(sample%90==0)FluxFX.Blast(Where+Vector3.right*2,5);
                        if(sample%21==0)FluxFX.Arc(Where,Where+Vector3.forward*4);
                        if(sample%60==0)FluxFX.Blade(Where,Vector3.right);
                        benchCam.Render();yield return null;
                        double now=Time.realtimeSinceStartupAsDouble;ms[sample]=(now-lastTime)*1000;lastTime=now;
                    }
                    benchCam.targetTexture=null;RenderTexture.ReleaseTemporary(benchRT);System.Array.Sort(ms);
                    Report($"{SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height} 420 frames FPS={420/(lastTime-startTime):F1} p95={ms[398]:F2}ms p99={ms[415]:F2}ms");Application.Quit();yield break;
                }
                if(FromEnv("LINK_CHECK",0)>0){
                    level=2;Time.captureFramerate=30;
                    game.StartPractice(ShiftRoute.Stops[1]);yield return Wait(18);
                    game.invulnerable=200;
                    yield return Until(()=>game.CanReadInput,"input");
                    Report("start "+Where+" "+game.LinkHint+" enemies "+game.Enemies.Count);
                    yield return ReviewWorld("Start");
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.link02.Mode==0,"jack");
                    float shotBefore=game.nextFire;
                    for(int j=0;j<14&&game.nextFire<=shotBefore;j++){
                        mouse.MakeCurrent();InputSystem.QueueStateEvent(mouse,new MouseState{position=game.GameCamera.WorldToScreenPoint(Where+Vector3.forward*4),buttons=1});
                        yield return Wait(1);
                    }
                    Aim(Where);yield return Wait(2);
                    Need(game.nextFire>shotBefore&&game.link02.Mode==0&&!game.link02.InFlight,"independent fire");
                    Report("Primary fire with clamp PASS");
                    for(int i=0;i<20&&!game.link02.InFlight;i++){Aim(new Vector3(-205,0,0),true);yield return Wait(1);}
                    Report("Launch "+game.link02.AirCargo);yield return Wait(7);
                    Aim(Where);Need(game.link02.InFlight,"cargo launched");yield return ReviewWorld("Throw");yield return View02("Lift",Where+Vector3.up*1.1f+Vector3.right,2.9f);yield return Wait(20);
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.link02.Mode==-1,"exit");
                    game.Player.position=new Vector3(-206,0,-3);game.PlaceCombatCamera();
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.link02.Mode==1,"cooler");
                    game.PlaceCombatCamera();yield return Wait(3);
                    for(int i=0;i<7;i++){Aim(new Vector3(-202,0,0),true);yield return Wait(1);}Report("pump "+game.aim+" "+game.ModuleCaption);Aim(Where);
                    yield return KeyInput(ShiftControl.Interact);
                    game.Player.position=new Vector3(-202,0,3);game.PlaceCombatCamera();
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.link02.Mode==2,"welder");
                    game.PlaceCombatCamera();yield return Wait(3);
                    for(int i=0;i<11;i++){Aim(new Vector3(-202,0,0),true);yield return Wait(1);}Report("arc "+game.aim+" "+game.ModuleCaption);
                    yield return View02("Weld",Where+Vector3.up*.65f-Vector3.forward*1.4f,3.8f);yield return ReviewWorld("Arc");Aim(Where);
                    Need(game.link02.Conducting,"conducting");
                    yield return KeyInput(ShiftControl.Interact);
                    game.Player.position=new Vector3(-214,0,0);game.PlaceCombatCamera();
                    var volunteer=game.Spawn(EnemyRole.Gunner,Where+Vector3.right*1.5f);
                    volunteer.Body.TakeDamage(volunteer.Body.Armor);
                    volunteer.Interrupt(3);
                    yield return Wait(3);Report("ally "+game.LinkHint);yield return ReviewWorld("Exposed");
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.link02.Helping,"recruit");
                    yield return ReviewWorld("Ally");
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.link02.Mode==0,"relink "+game.LinkHint);
                    game.forkliftCharge=1;
                    yield return KeyInput(ShiftControl.Summon);
                    yield return Until(()=>game.dropActive,"module released");
                    Need(game.link02.Mode<0&&game.SeatLocked,"drop locks");
                    keyboard.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));yield return Wait(2);
                    Need(game.DrivingLoader&&game.Playing,"Esc skips call");Report("T skip PASS");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return Until(()=>game.DrivingLoader,"loader");
                    Need(game.link02.Mode==-1,"T unlinks");
                    float separation=Vector3.Distance(game.dropPos,game.boardFrom);
                    Need(game.link02.ClearCab(game.dropPos),"overlap");Report("Tool to drop distance "+separation);
                    yield return KeyInput(ShiftControl.Interact);
                    Need(game.DrivingLoader&&game.LinkHint==null&&game.link02.Mode<0,"seat locked");
                    yield return ReviewWorld("Fleet");
                    yield return View02("Machines",new Vector3(-208,.65f,0),6.25f);
                    Report("LINK PASS");Application.Quit();yield break;
                }
                if(FromEnv("PRESS_CHECK",0)>0){
                    level=2;Time.captureFramerate=30;
                    game.StartPractice(ShiftRoute.Stops[1]);yield return Wait(18);
                    yield return Until(()=>game.CanReadInput,"input");
                    Report("start "+Where+" "+game.PressRun+" "+game.shiftLeg);
                    game.Player.position=new Vector3(-200,0,-1);game.PlaceCombatCamera();
                    for(int j=0;j<4;j++){
                        var guard=game.Spawn(EnemyRole.Gunner,Where+Quaternion.Euler(0,j*90,0)*Vector3.forward*4);
                        DayRig.Dress(guard,game);guard.Interrupt(2);
                    }
                    game.forkliftCharge=1;keyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.T));yield return Wait(2);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return Until(()=>game.dropAge>=.695f,"T call");
                    yield return ReviewWorld("01-Drop");
                    yield return View02("DropDetail",game.dropPos+Vector3.up,4.2f);yield return Wait(4);yield return ReviewWorld("Flight");
                    yield return Until(()=>game.DrivingLoader,"board");
                    foreach(Key button in new[]{Key.E,Key.F,Key.T,Key.Space,Key.Q,Key.G}){
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(button));yield return Wait(2);
                        game.AbsorbDamageWithForklift(50000,Where);game.loader.Dismount();
                        Need(game.DrivingLoader&&game.SeatLocked,"seat "+button);
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Wait(2);
                    }
                    Need(!ShiftTouch.Show((int)ShiftControl.Interact,true,false,false,false,true),"touch exit");
                    var panel02=InputSystem.AddDevice<Touchscreen>();
                    panel02.MakeCurrent();
                    var exit02=game.TouchControls.Button((int)ShiftControl.Interact);
                    InputSystem.QueueStateEvent(panel02,new TouchState{touchId=1,position=exit02,phase=UnityEngine.InputSystem.TouchPhase.Began});
                    yield return Wait(2);
                    Need(game.TouchControls.Active&&game.SeatLocked&&game.DrivingLoader,"touch press");
                    InputSystem.QueueStateEvent(panel02,new TouchState{touchId=1,position=exit02,phase=UnityEngine.InputSystem.TouchPhase.Ended});
                    yield return Wait(2);
                    Need(game.SeatLocked&&game.DrivingLoader,"touch release");
                    InputSystem.RemoveDevice(panel02);keyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));yield return Wait(1);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    Report("seat locked E F T Space Q G + direct dismount + depleted durability + synthetic touch at exit. touch exit hidden");
                    Time.captureFramerate=15;
                    yield return Until(()=>!game.SeatLocked,"fuel",18);
                    Report($"exit {game.driveAge} driving={game.DrivingLoader} inv={game.invulnerable} pos={Where}");
                    Need(!game.DrivingLoader&&game.invulnerable>.65f,"safe exit");
                    Time.captureFramerate=30;
                    Vector3 door02=Where;yield return Wait(12);
                    Need(Vector3.Distance(door02,Where)<3&&(game.CanReadInput||game.pressChoice==1),"stable eject");
                    Report("on foot "+Where);
                    if(game.Playing)foreach(var e in game.Enemies.ToArray())if(e&&!e.Body.IsDead)game.RailDamage(e,100000,Where);
                    yield return Until(()=>game.pressChoice==1,"first choice");
                    yield return Wait(9);yield return SaveFrame("03-Choice");game.PickRunMod(0);
                    yield return Wait(12);game.invulnerable=100;
                    foreach(int x02 in new[]{-199,-179,-131,-92,-69,-36}){
                        game.Player.position=new Vector3(x02,0,0);yield return Wait(45);
                        if(x02==-179){
                            var unit=game.Enemies.First(e=>e&&!e.Body.IsDead);
                            unit.transform.position=new Vector3(-163,0,0);
                            game.CheckShotHitBarrels(new Vector3(-168,0,-3.6f),new Vector3(-160,0,-3.6f),50);
                            yield return Wait(16);Report("executed "+game.executed);Need(game.executed>0,"execute");
                        }
                        for(int c=0;c<(x02==-131?3:1);c++){yield return Wait(118);yield return Clear02();}
                    }
                    game.CheckShotHitBarrels(new Vector3(-38,0,1),new Vector3(-30,0,1),100);
                    Need(game.jackpot>0,"chest");
                    Time.captureFramerate=15;
                    for(int j02=0;j02<420&&game.pressChoice!=3;j02++){
                        if(game.screen=="pause")game.OnAction("resume");
                        yield return null;
                    }
                    Need(game.pressChoice==3,"gold "+game.jackpot);game.PickRunMod(1);yield return Clear02();Time.captureFramerate=30;
                    Report("line cleared "+game.lineA.phase02+" mods "+game.mods02);
                    game.Player.position=new Vector3(-16,0,0);
                    yield return Until(()=>game.Arrival02>=1.86f,"intro",16);
                    yield return ReviewWorld("02-Arrival");
                    yield return Until(()=>game.Arrival02<0,"intro over");
                    game.invulnerable=100;
                    Need(game.MoveBody(new Vector3(-19,0,-10),Vector3.left*8,.36f).x>-22,"shutter flank");
                    Report("arena flank sealed");
                    game.StartFilm();yield return Wait(3);
                    mouse.MakeCurrent();InputSystem.QueueStateEvent(mouse,new MouseState{buttons=1});yield return Wait(2);
                    Need(game.Arrival02<0&&game.Playing,"skip boss");
                    Aim(Where);Report("Boss click skip PASS");
                    var current=game.roguelikeStageBoss;
                    game.Player.position=current.transform.position+Vector3.left*5;game.PlaceCombatCamera();
                    game.factoryZones.Clear();game.StartMantis(current,Where,1);
                    game.factoryArt ??= new BossFieldArt(game.RunWorld,true,false);game.BeginBossCue();game.factoryCastLive=true;game.factoryClock=game.factoryZones[0].Fire-.23f;
                    yield return Wait(2);
                    yield return View02("Warning",current.transform.position+Vector3.left*2,5);
                    game.factoryCastLive=false;game.MantisImpact(game.factoryZones[0]);
                    yield return Wait(2);yield return View02("Blade",current.transform.position+Vector3.left*2,5);
                    game.mantisMove=0;game.factoryZones.Clear();
                    var mantis=game.roguelikeStageBoss;
                    for(int k=0;k<25&&mantis.Body.HealthNormalized>.5001f;k++)mantis.ReceiveHit(100000,Where);
                    yield return Until(()=>game.steelPhase==2&&game.steelLock<=0,"unlock");yield return Wait(2);Report("phase "+game.steelPhase+" hp "+mantis.Body.HealthNormalized);
                    mantis.transform.position=Vector3.zero;
                    game.CheckShotHitBarrels(new Vector3(-3,0,-3.6f),new Vector3(3,0,-3.6f),100);
                    yield return Until(()=>game.exposed02>0,"strike");Report("press "+game.exposed02+" factor "+game.BossHitFactor(mantis));
                    yield return Clear02();
                    Report($"post W{game.roguelikeWave} shutdown {game.Shutdown02} time {Time.unscaledDeltaTime} scale {Time.timeScale}");
                    yield return Until(()=>game.screen=="result","receipt",8);
                    yield return new WaitForSecondsRealtime(1.6f);
                    Report("finish "+game.screen);yield return ReviewWorld("04-Receipt");
                    while(Time.unscaledTime<game.navigationUntil)yield return null;game.OnAction("press:gate");yield return Wait(3);Need(game.screen=="gate_choice","gate");
                    Report("gate ok");
                    Application.Quit();yield break;
                }
                if(FromEnv("LOBBY_CHECK",0)>0){
                    Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
                    yield return Wait(44);
                    var ui=DemoHud.Active;ui.ReplayArrival();
                    foreach(var item in new[]{("Drive",.86f),("Lower",2.52f)}){
                        while(ui.ArrivalTime<item.Item2)yield return null;
                        Report(item.Item1+" t="+ui.ArrivalTime);
                        yield return SaveFrame(item.Item1);
                    }
                    while(ui.ArrivalTime<3)yield return null;
                    yield return Wait(6);
                    var cam=game.GameCamera;
                    var body=GameObject.Find("Cover loader");
                    var nodes=body.GetComponentsInChildren<Transform>().Append(cam.transform).ToArray();
                    var poses=nodes.Select(x=>x.localToWorldMatrix).ToArray();
                    int changes=0;
                    for(int k=0;k<120;k++){
                        yield return null;
                        for(int n=0;n<nodes.Length;n++) if(!nodes[n].localToWorldMatrix.Equals(poses[n]))changes++;
                    }
                    Report($"Parked nodes={nodes.Length} frames=120 changes={changes} bodies={body.GetComponentsInChildren<Rigidbody>().Length} colliders={body.GetComponentsInChildren<Collider>().Length}");
                    var urp=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
                    Report($"Scale={urp.renderScale} AA={cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().antialiasing} anisotropy={Resources.Load<Texture2D>("NightShift/Lobby/Concrete/Diffuse").anisoLevel}");
                    Report($"Cover {Screen.width}x{Screen.height} angle={cam.transform.eulerAngles} FOV={cam.fieldOfView}");
                    var fork=GameObject.Find("Cover loader/Mast");
                    if(fork)foreach(float side in new[]{-.474f,.474f}){
                        var tip=fork.transform.parent.TransformPoint(new Vector3(side,.043f,-3.131f));
                        Report($"tip {side} = {cam.WorldToViewportPoint(tip):F4}");
                    }
                    var shadow=Shader.GetGlobalTexture("_MainLightShadowmapTexture");
                    var effects=UnityEngine.Rendering.VolumeManager.instance.stack;
                    Report($"Atlas={shadow?.width}x{shadow?.height} tone={effects.GetComponent<UnityEngine.Rendering.Universal.Tonemapping>().mode.value} focus={effects.GetComponent<UnityEngine.Rendering.Universal.DepthOfField>().mode.value} bloom={effects.GetComponent<UnityEngine.Rendering.Universal.Bloom>().intensity.value}");
                    foreach(var skin in new[]{"Concrete","Wheels","Carriage","Coachwork"}){
                        var tex=Resources.Load<Texture2D>("NightShift/Lobby/"+skin+"/Diffuse");
                        Report($"{skin} {tex.width}x{tex.height}");
                    }
                    yield return SaveFrame("Cover");
                    Report(FoundryOverlayPass.LastCAS);
                    var maps=Resources.FindObjectsOfTypeAll<Material>().Where(m=>m.shader.name=="NightShift/Lobby/Daylight")
                        .SelectMany(m=>new[]{"_BaseMap","_Arm","_Norm"}.Select(key=>m.GetTexture(key))).Where(tex=>tex).Distinct().ToArray();
                    Report($"Textures={maps.Length} minimum AF={maps.Min(x=>x.anisoLevel)}");
                    foreach(bool click in new[]{false,true}){
                        ui.ReplayArrival();yield return Wait(8);
                        if(click){
                            mouse.MakeCurrent();
                            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(352,613),buttons=1});
                        }else{
                            keyboard.MakeCurrent();
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
                        }
                        yield return Wait(2);
                        InputSystem.QueueStateEvent(mouse,new MouseState());
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        yield return Wait(4);
                        Report($"Skip mouse={click} t={ui.ArrivalTime} screen={ui.CurrentScreen}");
                        Need(ui.ArrivalTime==3 && ui.CurrentScreen=="workshop","skip consumed");
                    }
                    Report("COVER DONE");Application.Quit();yield break;
                }
                if(FromEnv("PLANT_CHECK",0)>0){yield return PlantCheck();yield break;}
                if(FromEnv("SHEAR_CHECK",0)>0){yield return CheckShear();yield break;}
                if(FromEnv("NIGHTSHIFT_QA_DISTRICT",0)==1){yield return DistrictChecks();yield break;}
                if (FromEnv("NIGHTSHIFT_QA_LINE", 0)==1)
                {
                    yield return CheckSortingLine();
                    yield break;
                }
                if (FromEnv("NIGHTSHIFT_QA_FOUNDRY", 0)==1)
                {
                    yield return FoundryReview();
                    yield break;
                }
                int receiptCheck = FromEnv("NIGHTSHIFT_QA_RECEIPT", 0);
                if (receiptCheck > 0)
                {
                    if (receiptCheck == 1) yield return CheckReceipts();
                    else yield return CheckCampaignReceipts();
                    yield break;
                }
                if (FromEnv("NIGHTSHIFT_QA_CREW", 0) == 1)
                {
                    yield return CheckCrewRelease();
                    yield break;
                }
                if (FromEnv("NIGHTSHIFT_QA_WORKSHOP", 0) == 1)
                {
                    yield return CheckWorkshop();
                    yield break;
                }
                if (FromEnv("NIGHTSHIFT_QA_SHOWCASE", 0) == 1)
                {
                    yield return Showcase();
                    yield break;
                }
                int first = FromEnv("NIGHTSHIFT_QA_FIRST", 11);
                int last = FromEnv("NIGHTSHIFT_QA_LAST", 30);
                bool campaign = FromEnv("NIGHTSHIFT_QA_CAMPAIGN", 0) == 1;
                if (campaign)
                {
                    Need(first == 11 && last == 30, "campaign covers 11 through 30");
                    var old = new DemoSettings { ChapterReached = 10, ServiceReflowTotalBest = 320f, ExpansionMarks = 1 };
                    old.ExpansionBest[0] = 17.5f;
                    Directory.CreateDirectory(DemoSettings.DataFolder);
                    File.WriteAllText(Path.Combine(DemoSettings.DataFolder, "settings.json"), JsonUtility.ToJson(old));
                    game.settings = DemoSettings.Load();
                    Need(game.settings.Ticket?.Leg == ShiftLeg.Distribution && game.settings.Ticket.Seconds == 320,
                        "old completed ticket resumes at 11");
                    game.ResumeStop();
                }
                for (level = first; level <= last; level++)
                {
                    phase = "entry";
                    if (!campaign) game.StartPractice(ShiftRoute.Stops[level - 1]);
                    yield return Until(() => game.CanReadInput, "stage admission finished");
                    yield return Wait(5);
                    Need(game.Playing && game.shiftLeg == ShiftRoute.Stops[level - 1], "normal entry");
                    Transform dressing = game.RunWorld.Find("Foundry scenery");
                    Need(dressing != null && dressing.childCount == 3, "three authored scene assemblies");
                    foreach (Transform part in dressing)
                        Need(part.GetComponentInChildren<MeshRenderer>() != null, "decor assembly has a runtime mesh");
                    if (level <= 10)
                    {
                        if (game.reflow != null) yield return CheckWarden();
                        Report($"PASS L{level:D2} stage entry and prop meshes" + (game.reflow == null ? "" : ", boss phase and exit"));
                        continue;
                    }
                    Report($"START L{level:D2} {Run.Plan.Name}");
                    while (!Run.Ready)
                    {
                        phase = Run.Current.Job.ToString();
                        initialStep = Run.Step;
                        yield return DoStep(Run.Current);
                        Need(Run.Step == initialStep + 1, "objective advanced exactly once");
                    }
                    phase = "exit";
                    yield return Interact(Run.Plan.At('X'));
                    Need(game.screen == "result", "exit opens the results screen");
                    DemoSettings result = DemoSettings.Load();
                    Need(result.ExpansionChallengeBest[level - 11] > 0, "new record saved");
                    if (campaign)
                    {
                        Need(result.ExpansionBest[0] == 17.5f && result.ExpansionMarks == 1, "old best and mastery preserved");
                        if (level < 30) Need(result.Ticket?.Leg == ShiftRoute.Stops[level], "next level persisted");
                        else Need(result.CampaignCleared && result.CampaignBest > 0 && result.Ticket == null, "completion persisted");
                    }
                    Report($"PASS L{level:D2} {Run.Plan.Name} {game.elapsed:F2}s HP {game.Health:F1}, " +
                        $"{Read<int>(Run, "slips")} mistakes, {Run.Plan.Steps.Length} objectives");
                    if (campaign && level < 30)
                    {
                        while (Time.unscaledTime < game.navigationUntil) yield return null;
                        game.OnAction("next_level");
                    }
                }
                File.WriteAllText(Path.Combine(folder, "pass.txt"), "All requested levels passed.");
                Application.Quit(0);
            }

            private IEnumerator DoStep(FactoryStep step)
            {
                Vector3 Site(int index) => Run.Plan.At(step.Sites[index]);
                switch (step.Job)
                {
                    case FactoryJob.Breakers:
                        yield return Interact(Site(FromEnv("NIGHTSHIFT_QA_ALT", 0)));
                        break;
                    case FactoryJob.Panel:
                        yield return Interact(Site(0));
                        break;
                    case FactoryJob.Sync:
                        yield return Sync(step);
                        break;
                    case FactoryJob.Carry:
                        yield return Carry(step);
                        break;
                    case FactoryJob.Fight:
                        yield return Walk(Site(0), 2.5f);
                        yield return Until(() => Read<bool>(Run, "engaged"), "fight triggers near the floor marker");
                        yield return Fight(() => Run.Step != initialStep, keepNear: Site(0));
                        break;
                    case FactoryJob.Hold:
                        yield return Hold(Site(0), step);
                        break;
                    case FactoryJob.Escort:
                        if (step.Switches.Length != 0) yield return Interact(Run.Plan.At(step.Switches[FromEnv("NIGHTSHIFT_QA_ALT", 0)]));
                        yield return Escort();
                        break;
                    case FactoryJob.Press:
                        yield return Press(Site(0), Site(1), Site(2));
                        break;
                    case FactoryJob.Fork:
                        if (step.Contact == FactoryContact.Ram) yield return Ram();
                        else yield return Throw(step.Contact);
                        break;
                    case FactoryJob.Tow:
                        yield return Tow(step);
                        break;
                }
            }

            private void Aim(Vector3 ground, bool fire = false, float height = .85f)
            {
                Vector3 pixel = game.GameCamera.WorldToScreenPoint(new Vector3(ground.x, height, ground.z));
                mouse.MakeCurrent();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pixel, buttons = (ushort)(fire ? (game.ModuleCaption!=null?2:1) : 0) });
            }

            private void Input(Vector3 direction, ShiftControl? action = null)
            {
                var commands = new List<Key>(3);
                Vector3 right = game.GameCamera.transform.right;
                right.y = 0f;
                right.Normalize();
                Vector3 forward = Vector3.Cross(right, Vector3.up);
                direction.Normalize();
                float x = Vector3.Dot(direction, right), z = Vector3.Dot(direction, forward);
                if (Mathf.Abs(x) > .38f) commands.Add(game.settings.Bindings[x > 0 ? ShiftControl.Right : ShiftControl.Left]);
                if (Mathf.Abs(z) > .38f) commands.Add(game.settings.Bindings[z > 0 ? ShiftControl.Up : ShiftControl.Down]);
                if (action.HasValue) commands.Add(game.settings.Bindings[action.Value]);
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(commands.ToArray()));
            }

            private IEnumerator KeyInput(ShiftControl action)
            {
                yield return Until(() => game.CanReadInput, "gameplay is accepting input");
                Input(Vector3.zero, action);
                yield return Wait(2);
                Input(Vector3.zero);
                yield return Wait(3);
            }

            private bool Line(Vector3 from, Vector3 to) =>
                !Physics.Linecast(from + Vector3.up * .8f, to + Vector3.up * .8f, ~0, QueryTriggerInteraction.Ignore);

            private float Radius => game.DrivingLoader ? .84f : .36f;

            private bool Clear(Vector3 from, Vector3 to) =>
                (game.MoveBody(from, to - from, Radius) - to).sqrMagnitude < .0016f;

            // Use production collision to guide actual keyboard movement around closed shutters and props.
            private Vector3 Route(Vector3 goal, float reach)
            {
                Vector3 current = Where;
                if (Clear(current, goal)) return goal;
                const float stride = .525f;
                Vector2Int Index(Vector3 point) => new Vector2Int(Mathf.RoundToInt(point.x / stride), Mathf.RoundToInt(point.z / stride));
                Vector3 Point(Vector2Int key) => new Vector3(key.x * stride, 0, key.y * stride);
                var start = Index(current);
                var cameFrom = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
                var open = new Queue<Vector2Int>();
                open.Enqueue(start);
                while (open.Count > 0)
                {
                    var cell = open.Dequeue();
                    Vector3 here = cell == start ? current : Point(cell);
                    if (Clear(here, goal) || (here - goal).sqrMagnitude <= reach * reach && Line(here, goal))
                    {
                        var path = new List<Vector3> { goal };
                        while (cell != start)
                        {
                            path.Add(Point(cell));
                            cell = cameFrom[cell];
                        }
                        for (int i = 0; i < path.Count; i++)
                            if (Clear(current, path[i])) return path[i];
                        break;
                    }
                    for (int dx = -1; dx <= 1; dx++)
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        var next = cell + new Vector2Int(dx, dz);
                        if (Mathf.Abs(next.x) > 25 || Mathf.Abs(next.y) > 17 || cameFrom.ContainsKey(next)) continue;
                        Vector3 point = Point(next);
                        if (Physics.CheckSphere(point + Vector3.up * .7f, Radius + .035f, ~0, QueryTriggerInteraction.Ignore) ||
                            !Clear(here, point)) continue;
                        cameFrom[next] = cell;
                        open.Enqueue(next);
                    }
                }
                return current;
            }

            // Follow the same eight-direction movement a player uses. Probe slightly ahead
            // to avoid alternating into the lip of a wall when leaving a narrow gap.
            private Vector3 Steer(Vector3 point)
            {
                Vector3 ideal = (point - Where).normalized;
                float distance = Mathf.Min(.52f, (point - Where).magnitude);
                if (distance < .06f) return Vector3.zero;
                Vector3 best = Vector3.zero;
                float score = 0f;
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    if (x == 0 && y == 0) continue;
                    Vector3 direction = game.CameraMovement(Vector2.ClampMagnitude(new Vector2(x, y), 1f));
                    if (Vector3.Dot(ideal, direction) < .22f) continue;
                    Vector3 end = game.MoveBody(Where, direction * distance, Radius);
                    float gain = (Where - point).sqrMagnitude - (end - point).sqrMagnitude;
                    if (gain <= score) continue;
                    score = gain;
                    best = direction;
                }
                return best;
            }

            private IEnumerator Walk(Vector3 goal, float tolerance = .52f, bool waitForGrates = false, Func<bool> stop = null)
            {
                Vector3 next = Where;
                var hazard = waitForGrates ? Read<FactoryHazards>(Run, "hazards") : null;
                for (int frame = 0; frame < Hz * 22 && game.Playing; frame++)
                {
                    if (stop?.Invoke() == true ||
                        (Where - goal).sqrMagnitude <= tolerance * tolerance && Line(Where, goal)) break;
                    if (frame % 11 == 0 || (next - Where).sqrMagnitude < .076f) next = Route(goal, tolerance);
                    Vector3 direction = Steer(next);
                    bool unsafeStep = waitForGrates && !hazard.LiveAt(Where) &&
                        hazard.LiveAt(Where + direction * .86f);
                    Input(unsafeStep ? Vector3.zero : AvoidIncomingGrenade(direction));
                    yield return null;
                }
                Input(Vector3.zero);
                Need(stop?.Invoke() == true || (Where - goal).sqrMagnitude <= tolerance * tolerance && Line(Where, goal),
                    $"reached {goal:F2} with tolerance {tolerance:F2}");
                yield return Wait(2);
            }

            private IEnumerator Interact(Vector3 goal)
            {
                yield return Walk(goal, 1.48f, true);
                Need(Run.Prompt() != null, $"device at {goal:F2} offers an action");
                yield return KeyInput(ShiftControl.Interact);
            }
        }
    }
}
#endif
