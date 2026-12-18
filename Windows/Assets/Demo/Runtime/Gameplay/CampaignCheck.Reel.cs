#if NIGHTSHIFT_CAMPAIGN_CHECK
using UnityEngine;
using System.Linq;
using System.Collections;
using static NightShift.ShiftWorld;
namespace NightShift {
 public sealed partial class DemoGame {
  private sealed partial class CampaignCheck {
    IEnumerator Reel(){
        level=2; Time.captureFramerate=25; game.StartPractice(ShiftRoute.Stops[1]);yield return Wait(14);
        game.enabled=false; Time.timeScale=1;
        var world=game.RunWorld;
        var cam=new GameObject("Dolly").AddComponent<Camera>();cam.CopyFrom(game.GameCamera);cam.enabled=false;
        var data=cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();data.SetRenderer(1);data.requiresColorTexture=true;data.renderPostProcessing=true;
        var rt=RenderTexture.GetTemporary(1920,1080,24);cam.targetTexture=rt;cam.aspect=16f/9;cam.nearClipPlane=.08f;cam.farClipPlane=180;
        var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
        var baseP=new Vector3(-115,0,0);var up=Vector3.up;
        foreach(var o in world.GetComponentsInChildren<Transform>())if(o.name=="High pressure")o.gameObject.SetActive(false);
        for(int i=-3;i<6;i++){
            var deck=SortLine.LoadPort(world,"spawn_gate_wall");deck.position=baseP+new Vector3(5.4f*i,2.63f,8);deck.localScale=new Vector3(1.7f,2.6f,1);
        }
        var core=Node(world,"Signal",baseP+up*3);
        var light=Node(world,"Pulse",core.position-Vector3.forward).gameObject.AddComponent<Light>();light.range=9;
        var rings=new LineRenderer[4];
        for(int j=0;j<4;j++){
           var r=rings[j]=Node(core,"Coil",Vector3.zero).gameObject.AddComponent<LineRenderer>();
           r.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));r.loop=true;r.useWorldSpace=false;r.widthMultiplier=j==0?.12f:.035f;r.positionCount=100;
           for(int a=0;a<100;a++){float x=a*Mathf.PI/50;r.SetPosition(a,new Vector3(Mathf.Sin(x),Mathf.Cos(x),0)*(.54f+j*.2f));}
        }
        var boss=Node(world,"Sentinel",baseP);SteelMantis.Build(boss);boss.rotation=Quaternion.Euler(0,160,0);boss.GetComponentInChildren<BeastMotion>().enabled=false;
        var arms=boss.GetComponentsInChildren<Transform>().Where(a=>a.name.StartsWith("Arm_Scythe_")).ToArray();
        var gates=new Transform[30];
        for(int i=0;i<30;i++){
          var gate=i==0?SortLine.LoadPort(world,"spawn_gate_wall"):Object.Instantiate(gates[0].parent,world);
          gate.position=baseP+new Vector3((i-3)*3.27f,0,5);
          gates[i]=gate.Find("Gate_Shutter");
        }
        var man=game.Player;man.position=baseP;man.rotation=Quaternion.Euler(0,145,0);
        var cuff=SortLine.LoadPort(world,"mech_arc_welder").Find("WeldArm");cuff.SetParent(man,false);cuff.localScale=Vector3.one*.46f;cuff.parent.gameObject.SetActive(true);
        var truck=new PlayerLoader(game,baseP, false,LoaderFit.Burst,true);
        var unit=DayRig.Place(world,"Rivet",baseP.x+2,0,1.8f,270,false);
        var boxes=Enumerable.Range(0,8).Select(i=>DayRig.Place(world,"PH/wooden_crate_02",baseP.x+i*.92f-3.1f,-3,1.05f,12*i,false)).ToArray();
        for(int i=0;i<500;i++){
            float t=i/25f;
            float Ramp(float start,float duration)=>Mathf.Clamp01((t-start)/duration);
            void Look(Vector3 eye,Vector3 focus,float fov=34){
                cam.transform.position=baseP+eye;cam.transform.LookAt(baseP+focus);cam.fieldOfView=fov;
            }
            core.gameObject.SetActive(t<5);
            man.gameObject.SetActive(t>=10&&t<12.4f||t>=15&&t<17.35f);
            boss.gameObject.SetActive(t>=6.6f&&t<10);
            unit.gameObject.SetActive(t>=15&&t<17.35f);
            for(int j=0;j<30;j++)gates[j].localPosition=up*(2.2f*(1-Mathf.Pow(Ramp(5+j*.044f,.26f),3)));
            foreach(var box in boxes)box.gameObject.SetActive(t>=17.35f);
            light.color=t<3||t>=15&&t<17.35f?Color.cyan:new Color(1,.16f,.025f);
            light.intensity=9+5*Mathf.Cos(t*25);
            light.transform.position=baseP+new Vector3(t>15?1:0,t<5?3:1.6f,-1);
            float drive=Ramp(17.35f,2.3f);
            Vector3 cab=new Vector3(0,0,t<12.4f||t>=15&&t<17.35f?50:t<15?0:6-10*drive);
            truck.SetDropPose(baseP+cab,Quaternion.Euler(0,180,0),-.105f,1);
            if(t<5){
                for(int j=0;j<4;j++){rings[j].transform.localRotation=Quaternion.Euler(t*31*j,t*50+j*40,t*32);rings[j].sharedMaterial.color=light.color*4;}
                Look(new Vector3(-9+1.94f*t,6-.7f*t,-14+2*t),up*3,37);
                if(t>3&&i%6==0)DemoEffects.MetalContact(core.position,up,true);
            }else if(t<6.6f)Look(new Vector3(-7+(t-5)*5,1.1f,-2),new Vector3(3,1.5f,5),42);
            else if(t<10){
                float k=Mathf.Sin(Ramp(7.45f,1.9f)*Mathf.PI);
                for(int j=0;j<arms.Length;j++)arms[j].localRotation=Quaternion.Euler(-39*k,(j==0?1:-1)*68*k,0);
                if(t>8.1f&&t<8.9f)DemoEffects.MetalContact(baseP+new Vector3(.55f,1.95f,-1.8f),up,true);
                Look(new Vector3(6-(t-6.6f)*1.45f,3.2f,-8+.65f*(t-6.6f)),up*1.9f,39);
            }else if(t<12.4f){
                cuff.localPosition=new Vector3(-.32f,1.15f,.59f+1-Ramp(10,.65f));
                if(i==267)DemoEffects.MetalContact(baseP+up,up,true);
                man.position=baseP+Vector3.forward*Ramp(11.4f,1)*3.1f;
                man.rotation=Quaternion.Euler(-18*Mathf.Sin(Ramp(11.32f,.43f)*Mathf.PI),145-145*Ramp(10.9f,.47f),0);
                gates[3].localPosition=up*2.4f*Ramp(11.4f,.24f);
                Look(new Vector3(1.5f,1.45f,-2.6f),man.position-baseP+up*1.1f,35);
            }else if(t<15){
                Look(new Vector3(4.8f-(t-12.4f),1.1f,-4.8f),up*1.42f,36);
                if(i%2==0)DemoEffects.Vent(baseP+up*2.35f,up);if(i%11==0)DemoEffects.MetalContact(baseP+up*2.24f,up,true);
            }else if(t<17.35f){
                man.position=baseP+Vector3.right*.59f*Mathf.Sin(Ramp(15,.83f)*Mathf.PI);man.rotation=Quaternion.Euler(0,55+35*Ramp(15,.34f),0);
                unit.rotation=Quaternion.Euler(0,270-165*Ramp(16,.85f),0);
                if(i==384)DemoEffects.ArmorBreak(unit.position+up,Vector3.right);
                if(t>15.55f)DemoEffects.Beam(baseP+up*1.2f,unit.position+up,Color.cyan,.18f);
                Look(new Vector3(2-(t-15),1.7f,-5.1f),Vector3.right+up);
            }else{
                Look(new Vector3(2-drive*2,2.1f-drive*.8f,-9),cab+up*1.25f,42);
                for(int j=0;j<8;j++){
                    float a=Ramp(18.47f,.78f);
                    boxes[j].position=baseP+new Vector3(j*.92f-3.1f+(j<4?-1:1)*a*3,9*a*(1-a),-3-4*a);
                    boxes[j].rotation=Quaternion.Euler(260*a,12*j,160*a);
                }
            }
            yield return new WaitForEndOfFrame();
            cam.Render();var old=RenderTexture.active;RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);pixels.Apply();RenderTexture.active=old;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,i.ToString("D4")+".jpg"),pixels.EncodeToJPG(96));
        }
        Report("REEL PASS");Application.Quit();
    }
  }
 }
}
#endif
