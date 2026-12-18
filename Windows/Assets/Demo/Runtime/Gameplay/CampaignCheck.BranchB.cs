#if NIGHTSHIFT_CAMPAIGN_CHECK
using System.Collections;
using System.Linq;
using UnityEngine;
using static NightShift.ShiftWorld;
namespace NightShift{
 public sealed partial class DemoGame{
  private sealed partial class CampaignCheck{
    IEnumerator BranchChecks(){
      foreach(int s in new[]{2,11,30}){
        level=s;game.StartPractice(ShiftRoute.Stops[s-1]);yield return Wait(4);
        var a=game.lineA;
        for(int n=0;n<a.route.nodes.Length;n++){
          phase="Room "+n;
          Need(a.index==n,"arrived");
          string id=$"{s:00}-{n+1:00}";
          int count=game.Enemies.Count(e=>e!=null&&!e.Body.IsDead);
          Need(a.kind==5?count==0:count>0,"spawn "+id);
          if(a.kind==4)Need(!a.opening,"lock");
          if(FromEnv("BRANCH_B",0)==1)yield return Photo(id,a,0);
          yield return LineClear(count);
          if(a.kind==6){
             yield return Wait(48);
             Need(game.screen==(s==30?"result":"gate_choice"),"finish");
             Report("PASS "+id+" "+game.screen);
             break;
          }
          for(int j=0;j<95;j++){if(game.hasActiveDraft)game.PickRunMod(0);yield return null;}
          Need(a.opening,"open");
          if(a.kind==5||a.kind==3){
            game.Player.position=a.plan.work.Point;
            Need(a.Service()&&!a.Service(),"service");
            for(int j=0;j<22;j++){if(game.hasActiveDraft)game.PickRunMod(0);yield return null;}
          }
          if(n==0&&FromEnv("BRANCH_B",0)==1)yield return Photo(id+"-doors",a,1);
          int door=a.NextDoors.Length==1?0:FromEnv("BRANCH_B",0)-1;
          var goal=At(a.Edge-1,a.GateZ(door));
          var pos=game.Player.position;
          int steps=0;
          while((pos-goal).sqrMagnitude>1&&steps++<300){
            var steer=game.yardNavigation.Next(pos,goal);
            pos=game.MoveBody(pos,Vector3.ClampMagnitude(steer-pos,.39f),.36f);
          }
          Report("NAV "+id+" "+steps+" end "+pos+" goal "+goal);
          Need(steps<=300,"navigation "+id);
          game.Player.position=pos;
          for(int j=0;j<120&&a.index==n;j++){Input(Vector3.right);yield return null;}
          Input(Vector3.zero);yield return Wait(3);
          Need(a.index==n+1,"cross "+id);
          Report("PASS "+id+" via "+door+" next "+a.kind);
        }
      }
      Report("DONE BRANCH");Application.Quit(0);
    }
    IEnumerator Photo(string id,SortLine a,int detail){
        var temp=new GameObject("Review");
        var cam=temp.AddComponent<Camera>();cam.CopyFrom(game.GameCamera);cam.enabled=false;
        var offset=new Vector3(5,48,-32);
        var center=detail==1?At(a.Edge-4,0):Vector3.zero;
        temp.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset));
        cam.orthographicSize=detail==1?11:a.Current.depth*.5f+4;
        cam.farClipPlane=130;
        var rt=RenderTexture.GetTemporary(2560,1440,24);
        var prev=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(2560,1440,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,2560,1440),0,0);tex.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,id+".png"),tex.EncodeToPNG());
        RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(temp);Destroy(tex);
        yield return null;
    }
  }
 }
}
#endif
