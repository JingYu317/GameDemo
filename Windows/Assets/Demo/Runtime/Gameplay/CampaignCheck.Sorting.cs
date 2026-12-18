#if NIGHTSHIFT_CAMPAIGN_CHECK
using System.Collections;
using System.Linq;
using UnityEngine;
using static NightShift.ShiftWorld;
namespace NightShift{
 public sealed partial class DemoGame{
  private sealed partial class CampaignCheck{
    IEnumerator LineWalk(float x,float z){
        Vector3 goal=At(x,z);
        for(int f=0; f<220 && (Where-goal).sqrMagnitude>.36f;f++){
            if(game.hasActiveDraft) game.PickRunMod(0);
            Input(goal-Where);
            yield return null;
        }
        Input(Vector3.zero);
        Need((Where-goal).sqrMagnitude<.5f,"walk to "+goal);
        yield return Wait(3);
    }
    IEnumerator LineClear(int expected){
        int n=0;
        foreach(var e in game.Enemies.ToArray()){
            if(e==null||e.Body.IsDead)continue;
            n++;
            for(int i=0;i<32&&!e.Body.IsDead;i++)
                if(e.ReceiveHit(50000,game.Player.position).Killed)game.RegisterDeath(e,null);
            Need(e.Body.IsDead,"remove "+e.Body.Role);
        }
        Need(n==expected,"expected "+expected+" actors, observed "+n);
        for(int i=0;i<40;i++){
            if(game.hasActiveDraft)game.PickRunMod(0);
            yield return null;
        }
    }
    IEnumerator DistrictChecks(){
        if(FromEnv("BRANCH_B",0)>0){yield return BranchChecks();yield break;}
        for(int i=FromEnv("LINE_FIRST",2);i<=FromEnv("LINE_LAST",30);i++){
            level=i;
            phase="inbound";
            game.StartPractice(ShiftRoute.Stops[i-1]);
            yield return Wait(5);
            var a=game.lineA;var p=a.plan;var r=p.rooms;
            var one=r[1].Center;var two=r[4].Center;
            Need(!Line(one-Vector3.right*2,one+Vector3.right*2),"inbound locked");
            yield return Panorama();
            yield return LineClear(1);
            Need(!a.opening,"front group");
            yield return LineClear(p.split-1);
            Need(a.opening,"gate one");
            phase="middle";
            yield return LineWalk(one.x-6,one.z);
            yield return LineWalk(r[2].x+3,one.z);
            Need(game.roguelikeWave==2&&!a.opening,"armed second");
            yield return ReviewWorld(i.ToString("00")+"-middle");
            yield return LineClear(p.packs.Length-p.split);
            Need(a.opening,"gate two");
            bool visit=FromEnv("LINE_SKIP",0)==0;
            if(visit){
            phase="service";
            yield return LineWalk(p.work.x,r[2].Center.z);
            yield return LineWalk(p.work.x,p.work.z);
            yield return KeyInput(ShiftControl.Interact);
            yield return Wait(14);
            Need(a.serviced&&game.hasActiveDraft&&!a.Service(),"one service draft");
            game.PickRunMod(0);
            yield return LineWalk(p.work.x,r[2].Center.z);
             }else{
                yield return LineWalk(p.work.x,r[2].Center.z);
                Need(!a.serviced,"skip service");
            }
            phase="boss";
            yield return LineWalk(r[4].x-3,two.z);
            yield return LineWalk(-11,two.z);
            Need(game.roguelikeWave==3&&game.roguelikeStageBoss!=null,"boss arrived");
            Need(!Line(At(-15,two.z),At(-13,two.z)),"no return");
            yield return LineWalk(-8,two.z);
            yield return Wait(20);
            yield return ReviewWorld(i.ToString("00")+"-boss");
            yield return LineClear(game.Enemies.Count(e=>e!=null&&!e.Body.IsDead));
            yield return Wait(38);
            Need(game.screen==(i==30?"result":"gate_choice"),"complete");
            Report("PASS "+i+" "+p.theme+" "+p.split+" + "+(p.packs.Length-p.split)+" + boss, "+(visit?"service":"skip")+", "+game.screen);
        }
        Report("DONE DISTRICT"); Application.Quit(0);
    }
    IEnumerator Panorama(){
        var temp=new GameObject("Camera for overview");
        var cam=temp.AddComponent<Camera>();
        cam.CopyFrom(game.GameCamera);
        cam.enabled=false;
        bool multi=FromEnv("NIGHTSHIFT_QA_DISTRICT",0)==1;
        var center=multi?At(-26,0):At(-21,1); var offset=new Vector3(6,50,-36);
        temp.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset));
        cam.orthographicSize=multi?26:22;
        cam.farClipPlane=120;
        var rt=RenderTexture.GetTemporary(3200,1800,24);
        var prev=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var tex=new Texture2D(3200,1800,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,3200,1800),0,0);tex.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,multi?level.ToString("00")+"-map.png":"06-map.png"),tex.EncodeToPNG());
        if(multi){
              var room=game.lineA.plan.rooms[0];
              center=room.Center+new Vector3(0,1,10);
              offset=new Vector3(6,18,-22);
              temp.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset));
              cam.orthographicSize=5.85f;
              cam.Render();
              RenderTexture.active=rt;
              tex.ReadPixels(new Rect(0,0,3200,1800),0,0);tex.Apply();
              System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,level.ToString("00")+"-detail.png"),tex.EncodeToPNG());
          }
          RenderTexture.active=prev;
        cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);Destroy(temp);Destroy(tex);
        yield return null;
    }
    void ChooseUpgrade(){
        int k=System.Array.FindIndex(game.activeDraft,card=>card.Id==RunModId.EmpDrop);
        if(k<0)k=System.Array.FindIndex(game.activeDraft,card=>card.Id==RunModId.ColdForge);
        game.PickRunMod(Mathf.Max(0,k));
    }
    IEnumerator LiveLine(){
        phase="live input";
        game.RestoreCampaignSettings();
        game.practiceLeg=ShiftLeg.None;
        game.settings=new DemoSettings();
        game.ClockIn();
        yield return Wait(8);
        for(int wave=1;wave<=3;wave++){
            for(int f=0;f<(wave==3?8200:2250);f++){
                if(game.hasActiveDraft){ChooseUpgrade();yield return null;continue;}
                if(!game.Playing||game.roguelikeWave==4||game.lineA.opening)break;
                var e=game.Enemies.Where(a=>a!=null&&!a.Body.IsDead).OrderBy(a=>(a.transform.position-Where).sqrMagnitude).FirstOrDefault();
                if(e!=null){
                    var d=e.transform.position-Where;
                    Aim(e.transform.position,true);
                    ShiftControl? action=null;
                    if(wave==3 && f%350==115){
                        Report("Ox frame "+f+" pos="+e.transform.position+" hp="+e.Body.Health+" armor="+e.Body.Armor+" near="+Where+" loader="+game.DrivingLoader);
                        yield return ReviewWorld("07-duel"+f);
                    }
                    if(wave==3 && f<300 && f%30==3 && game.ForkliftSummonReady)action=ShiftControl.Summon;
                    else if(f%210==16||f%210==17)action=ShiftControl.Crane;
                    else if(d.magnitude<5 && f%22==1)action=ShiftControl.Pulse;
                    else if(d.magnitude<3 && f%15==0)action=ShiftControl.Melee;
                    Vector3 move=d.magnitude>7?d:d.magnitude<3?-d:Vector3.zero;
                    if(wave==3){
                        move=Vector3.Cross(d.normalized,Vector3.up)*.7f+
                            (d.magnitude>6?d.normalized:d.magnitude<3?-d.normalized:Vector3.zero);
                        move+=At(Mathf.Clamp((1-Where.x)*.115f,-1,1),Mathf.Clamp(-Where.z*.115f,-1,1));
                    }
                    if(wave==3 && !game.DrivingLoader && game.DuelWindup>.77f && game.DuelWindup<.91f && f%3==0)action=ShiftControl.Dash;
                    Input(move,action);
                }
                else {Aim(Where);Input(Vector3.zero);}
                yield return null;
            }
            Aim(Where);Input(Vector3.zero);
            Report("Input run: zone "+wave+" at "+Where+" HP "+game.health+" kills "+game.kills+" screen "+game.screen);
            if(!game.Playing||wave<3&&!game.lineA.opening)break;
            if(wave==1){yield return LineWalk(-43,1);yield return LineWalk(-30,1);}
            if(wave==2){
                yield return LineWalk(-24,4);
                yield return LineWalk(-23,12);
                yield return KeyInput(ShiftControl.Interact);
                yield return Wait(12);
                Need(game.hasActiveDraft && game.lineA.serviced,"campaign repair");
                ChooseUpgrade();
                yield return LineWalk(-23,3);
                yield return LineWalk(-22,-2);
                yield return LineWalk(-8,-2);
            }
        }
        yield return Wait(78);
        Report("Live input result: "+game.screen);
        Need(game.screen=="gate_choice","clear first stage using input only");
        Need(game.settings.Ticket!=null && game.settings.Ticket.AwaitingGate && game.settings.Ticket.Leg==ShiftRoute.Stops[1],"L02 pending");
        Report("PASS campaign input / clear, next ticket, parts "+game.settings.Workshop.Parts);
    }
    IEnumerator CheckSortingLine(){
        level=1;
        for(int run=0;run<2;run++){
            phase="line "+run;
            game.StartPractice(ShiftRoute.Stops[0]);
            yield return Until(()=>game.CanReadInput,"start",10);
            yield return Wait(9);
            var a=game.lineA;
            Need(a!=null&&!a.serviced && !a.opening,"line reset");
            Need(!Line(At(-39,1),At(-33,1))&&!Line(At(-17,-2),At(-11,-2)),"two gates locked");
            if(run==0){yield return ReviewWorld("01-inbound");yield return Panorama();}
            yield return LineClear(1);
            Need(!a.opening,"scout cannot open gate alone");
            yield return LineClear(5);
            Need(a.opening&&Line(At(-39,1),At(-33,1)),"A1 open");
            yield return LineWalk(-43,1);
            yield return LineWalk(-31,1);
            Need(game.roguelikeWave==2&&!Line(At(-39,1),At(-33,1)),"A2 seal");
            if(run==0)yield return ReviewWorld("02-sorter");
            yield return LineClear(8);
            Need(a.opening&&Line(At(-17,-2),At(-11,-2)),"A2 open");
            if(run==0){
                yield return LineWalk(-24,4);
                yield return LineWalk(-23,12);
                yield return ReviewWorld("03-service");
                yield return KeyInput(ShiftControl.Interact);
                Need(a.serviced&&!a.Service(),"one service");
                yield return Wait(12);
                Need(game.hasActiveDraft,"branch card");
                game.PickRunMod(0);
                yield return LineWalk(-23,3);
            }
            yield return LineWalk(-22,-2);
            if(run==0)yield return ReviewWorld("04-link");
            yield return LineWalk(-8,-2);
            Need(game.roguelikeWave==3 && !Line(At(-17,-2),At(-11,-2)) && game.roguelikeStageBoss!=null,"A3 seal and ox");
            if(run==0){
                yield return LineWalk(-4,-1);
                yield return Wait(11);
                yield return ReviewWorld("05-ox");
            }
            yield return LineClear(1);
            yield return Wait(39);
            Need(game.screen=="gate_choice","stage result");
            Report("PASS line: real directional inputs + simulated kills, service="+a.serviced+" result="+game.screen);
        }
        game.StartPractice(ShiftRoute.Stops[1]);
        yield return Wait(12);
        Need(game.lineA!=null&&game.approach!=null&&game.roguelikeStageNumber==2,"L02 transition");
        Report("PASS sorting route and L02 isolation");
        yield return LiveLine();
        Application.Quit(0);
    }
  }
 }
}
#endif
