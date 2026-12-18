#if NIGHTSHIFT_CAMPAIGN_CHECK
using System;
using System.Collections;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Unity.Collections;
namespace NightShift{
 public sealed partial class DemoHud{
    internal Vector2 FilmPoint(string id){
        var p=controls.First(v=>v.Id==id).Bounds.center*scale;
        return new Vector2(viewport.xMin+p.x,viewport.yMax-p.y);
    }
 }
 public sealed partial class DemoGame{
  private sealed partial class CampaignCheck{
    bool filmDone;
    int frames;
    IEnumerator RecordRun(){
        int w=Screen.width,h=Screen.height;
        Time.captureFramerate=30;
        var cam=game.GameCamera;
        var target=new RenderTexture(w,h,24);
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        Shader.SetGlobalFloat("_NightShiftOffscreen",SystemInfo.graphicsUVStartsAtTop?1:0);
        cam.targetTexture=target;
        var proc=new System.Diagnostics.Process();
        proc.StartInfo=new System.Diagnostics.ProcessStartInfo("ffmpeg.exe",$"-loglevel error -y -f rawvideo -pix_fmt rgb24 -s {w}x{h} -r 30 -i pipe:0 -vf vflip -c:v libx264 -threads 6 -preset veryfast -crf 16 -pix_fmt yuv420p -g 60 -f matroska capture.mkv"){
            WorkingDirectory=folder,CreateNoWindow=true,UseShellExecute=false,RedirectStandardInput=true};
        proc.Start();
        var output=proc.StandardInput.BaseStream;
        int channels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;
        bool sound=AudioRenderer.Start();
        Report($"Film {w}x{h} audio {sound} {AudioSettings.outputSampleRate} {channels}");
        var end=new WaitForEndOfFrame();
        using(var audio=File.Create(Path.Combine(folder,"audio.raw"))){
         while(!filmDone&&frames<8400&&(game.screen!="workshop"||frames<260)){
            yield return end;
            var last=RenderTexture.active;RenderTexture.active=target;
            tex.ReadPixels(new Rect(0,0,w,h),0,0,false);
            RenderTexture.active=last;
            var data=tex.GetRawTextureData<byte>();
            if(frames==0||frames==110||frames==190||frames==300||frames%600==0)
                File.WriteAllBytes(Path.Combine(folder,frames+".jpg"),tex.EncodeToJPG(90));
            if(rgb==null)rgb=new byte[data.Length];
            data.CopyTo(rgb);
            output.Write(rgb,0,rgb.Length);
            if(sound){
              int count=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
              if(count>0)using(var samples=new NativeArray<float>(count,Allocator.Temp)){
                AudioRenderer.Render(samples);
                var b=samples.Reinterpret<byte>(4).ToArray();
                audio.Write(b,0,b.Length);
              }
            }
            frames++;
         }
        }
        if(sound)AudioRenderer.Stop();
        output.Close();proc.WaitForExit();
        Report($"End {frames} frames encoder {proc.ExitCode}");
        cam.targetTexture=null;
        Application.Quit();
    }
    byte[] rgb;
    IEnumerator FilmClick(string id){
        var point=game.hud.FilmPoint(id);
        mouse.MakeCurrent();
        InputSystem.QueueStateEvent(mouse,new MouseState{position=point,delta=Vector2.one});
        yield return Wait(13);
        InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=1});
        yield return Wait(3);
        InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
        yield return Wait(12);
        Report($"{frames} {id} -> {game.screen}");
    }
    IEnumerator FilmPlay(){
        level=2;
        Application.targetFrameRate=30;StartCoroutine(RecordRun());
        yield return Wait(128);
        yield return FilmClick("routes");
        Application.targetFrameRate=180;
        if(game.screen=="workshop")yield return FilmClick("routes");
        yield return Wait(25);
        yield return FilmClick("chapter-1");
        yield return Wait(43);
        yield return FilmClick("chapter-play");
        Need(game.PressRun,"open 02");
        var start=Time.unscaledTime;
        for(int n=0;n<7700;n++){
            if(game.screen=="mod_draft"||game.screen=="upgrade"){
                Aim(Where);Input(Vector3.zero);
                yield return Wait(49);
                int pick=game.pressChoice==2?1:0;
                Report($"Choose {frames} {game.screen} draft {game.pressChoice} slot {pick+1}");
                yield return FilmClick(game.screen=="upgrade"?"choice-0":"mod:pick:"+pick);
                continue;
            }
            if(game.screen=="pause"){game.OnAction("resume");yield return null;continue;}
            if(!game.Playing)break;
            if(n%150==0)Report($"{frames} {game.lineA.phase02} {Where} hp {game.health:F0} kills {game.kills} boss {game.stageBossBody?.Health:F0}");
            if(game.Arrival02>=0||game.Shutdown02>0){Aim(Where);Input(Vector3.zero);yield return null;continue;}
            if(game.requireFireRelease){Aim(Where);Input(Vector3.zero);yield return null;continue;}
            var target=game.Enemies.Where(t=>t&&!t.Body.IsDead).OrderBy(t=>(t.transform.position-Where).sqrMagnitude).FirstOrDefault();
                        var goal=new Vector3(1,0,Mathf.Clamp(-Where.z*.5f,-1,1));
                        if(game.lineA.phase02>=8&&Where.x>-44&&Where.x<-35&&game.jackpot==0&&game.lineA.phase02==8){
                            Aim(new Vector3(-33,0,1),true);Input(Vector3.right);yield return null;continue;
                        }
                        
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
        Aim(Where);Input(Vector3.zero);
        Report($"Finish {frames} {game.screen} kills {game.kills} hp {game.health}");
        yield return Wait(147);
        filmDone=true;
    }
  }
 }
}
#endif
