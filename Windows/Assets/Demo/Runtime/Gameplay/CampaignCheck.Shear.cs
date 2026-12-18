#if NIGHTSHIFT_CAMPAIGN_CHECK
using UnityEngine;
using System.Linq;
using System.Collections;
using static NightShift.ShiftWorld;
namespace NightShift {
 public sealed partial class DemoGame {
  private sealed partial class CampaignCheck {
    IEnumerator View02(string id,Vector3 point,float size,int w=2560,int h=1440){
        yield return new WaitForEndOfFrame();
        var temp=new GameObject("Axial survey");
        var cam=temp.AddComponent<Camera>();cam.CopyFrom(game.GameCamera);cam.enabled=false;
        cam.transform.rotation=(id=="lineup"||id=="Saw"||id=="Dash"||id=="Guard"||id=="Rivet"||id=="Crusher"||id=="Medic")?Quaternion.Euler(21,0,0):game.GameCamera.transform.rotation;
        var data=temp.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();data.SetRenderer(1);data.requiresColorTexture=true;data.renderPostProcessing=true;
        var pos=cam.transform.position;var lens=cam.orthographicSize;
        var far=cam.farClipPlane;var aspect=cam.aspect;
        var rt=RenderTexture.GetTemporary(w,h,24);
        var prev=RenderTexture.active;var old=cam.targetTexture;
        cam.targetTexture=rt;cam.aspect=(float)w/h;cam.farClipPlane=400;
        cam.orthographicSize=size;cam.transform.position=point-cam.transform.forward*(size/Mathf.Tan(15*Mathf.Deg2Rad));
        cam.Render();RenderTexture.active=rt;
        var t=new Texture2D(w,h,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,w,h),0,0);t.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,id+".png"),t.EncodeToPNG());
        cam.targetTexture=old;cam.aspect=aspect;cam.transform.position=pos;cam.orthographicSize=lens;cam.farClipPlane=far;
        RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Destroy(t);Destroy(temp);
    }
    IEnumerator Walk02(float x,float z){
        phase="walk "+x+","+z;
        var dest=At(x,z);
        var test=Where;
        int steps=0;
        while((test-dest).sqrMagnitude>1 && steps++<320){
            var corner=game.yardNavigation.Next(test,dest);
            test=game.MoveBody(test,Vector3.ClampMagnitude(corner-test,.35f),.36f);
        }
        Report("NAV "+phase+" steps "+steps+" end "+test);
        Need(steps<=320,"nav "+phase);
        for(int j=0;j<700&&(Where-dest).sqrMagnitude>.29f;j++){
            if(game.hasActiveDraft)game.PickRunMod(0);
            Input(dest-Where);
            yield return null;
        }
        Input(Vector3.zero);yield return Wait(4);
        Need((Where-dest).sqrMagnitude<.9f,phase);
        Report("WALK "+Where.ToString("F2"));
    }
    IEnumerator Clear02(){
        int n=game.Enemies.Count(e=>e!=null&&!e.Body.IsDead);
        Report("CLEAR "+game.lineA.phase02+" actors "+n);
        var group=game.Enemies.Where(e=>e!=null&&!e.Body.IsDead).ToArray();
        foreach(var unit in group){
            if(unit==null||unit.Body.IsDead)continue;
            for(int i=0;i<32&&!unit.Body.IsDead;i++)if(unit.ReceiveHit(50000,game.Player.position).Killed)game.RegisterDeath(unit,null);
        }
        Need(group.All(unit=>unit==null||unit.Body.IsDead),"group clear");
        for(int i=0;i<40;i++){if(game.hasActiveDraft)game.PickRunMod(0);yield return null;}
        for(int i=0;i<18;i++){if(game.hasActiveDraft)game.PickRunMod(0);yield return null;}
    }
    void Audit02(string label){
        int count=0,off=0,errors=0,pbr=0,missing=0,plain=0;
        foreach(var f in game.RunWorld.GetComponentsInChildren<MeshFilter>(true)){
            ++count;
            var r=f.GetComponent<MeshRenderer>();
            if(!r||!f.sharedMesh||r.sharedMaterials.Length==0){errors++;Report("EMPTY "+f.name);continue;}
            if(r.forceRenderingOff||!r.enabled||!r.gameObject.activeInHierarchy){off++;continue;}
            foreach(var m in r.sharedMaterials){
                if(!m||!m.shader||!m.shader.isSupported||m.shader.name.Contains("Error")||m.name.StartsWith("Default-Material")){errors++;Report("INVALID "+r.name);continue;}
                if(!m.shader.name.StartsWith("NightShift/Shear")){plain++;continue;}
                pbr++;
                foreach(string key in new[]{"_BaseMap","_Norm","_Arm"})if(!m.GetTexture(key)){missing++;Report("MISSING "+m.name+key);}
                if(m.shader.name=="NightShift/Shear02")foreach(string key in new[]{"_Plate","_Field","_Surface","_Trim"})if(!m.GetTexture(key))missing++;
            }
        }
        Report($"MESH {label} nodes={count} inactive={off} invalid={errors} PBRslots={pbr} missing={missing} otherSlots={plain} IBL={Shader.GetGlobalTexture("_Shop")?.width} reflection={RenderSettings.defaultReflectionMode} skin={ShearAssets.Finish("Coat").GetTexture("_BaseMap").width}");
    }
    IEnumerator CheckShear(){
        level=2;game.StartPractice(ShiftRoute.Stops[1]);yield return Wait(12);
        var a=game.lineA;
        if(steelArena){
            yield return Wait(18);
            Need(game.roguelikeStageBoss && a.phase02==11,"trial shortcut");
            yield return TestSteel(game.roguelikeStageBoss,true);
            yield return Clear02();yield return Wait(42);
            Need(game.screen=="gate_choice","trial finish");
            Report("PASS SHEAR gate_choice");Application.Quit(0);yield break;
        }
        Report("START SHEAR "+Where);
        var cam=game.GameCamera;
        Need(!cam.orthographic&&Mathf.Abs(cam.fieldOfView-30)<.01f&&Quaternion.Angle(cam.transform.rotation,Quaternion.Euler(44,0,0))<.05f,"lens");
        Need(Vector3.Distance(game.CameraMovement(Vector2.up),Vector3.forward)<.001f&&Vector3.Distance(game.CameraMovement(Vector2.right),Vector3.right)<.001f,"keys");
        float error=0;
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
            Vector3 p=Where+At(i*9,j*6);
            Ray r=cam.ScreenPointToRay(cam.WorldToScreenPoint(p));
            new Plane(Vector3.up,Vector3.zero).Raycast(r,out float distance);
            error=Mathf.Max(error,(p-r.GetPoint(distance)).magnitude);
        }
        Report("PERSPECTIVE FOV="+cam.fieldOfView+" "+cam.transform.eulerAngles+" ray error "+error);
        Need(error<.001f,"rays");
        Need(game.RunWorld.GetComponentsInChildren<Renderer>().Any(x=>x.name=="Manifold"),"imported pipes");
        var ph=game.RunWorld.GetComponentsInChildren<MeshRenderer>().Where(r=>r.sharedMaterial&&r.sharedMaterial.name.StartsWith("PH/")).Select(r=>r.sharedMaterial.name).Distinct().ToArray();
        Report("LIBRARY "+ph.Length+" "+string.Join(" ",ph));
        Audit02("entry");
        if(FromEnv("SHEAR_CHECK",0)==1){
            yield return View02("01",At(-202,1),12);
            yield return View02("02",At(-161,8),17);
            yield return View02("03",At(-116,11),13);
            yield return View02("04",At(-71,2),12);
            yield return View02("05",At(-34,1),9);
            yield return View02("06",At(0,2),19.9f);
            yield return View02("floor",At(-186,-7.8f),4.65f);
            yield return View02("grate",At(-193,-9.1f),1.86f);
            yield return View02("lift",At(-201,7.3f)+Vector3.up*1.3f,3.74f);
            yield return View02("pallet",At(-205.3f,-6.6f)+Vector3.up*.82f,2.1f);
            yield return View02("coil",At(-164,10)+Vector3.up*1.45f,3.02f);
            yield return View02("roll",At(-155,10)+Vector3.up*.56f,2.82f);
            yield return View02("scanner",At(-214,9)+Vector3.up*1.73f,3.06f);
            int k=0;
            foreach(string id in new[]{"Saw","Dash","Rivet","Medic","Guard","Crusher"}){
                var pos=At(-116,0);
                var model=DayRig.Place(game.RunWorld,id,pos.x,pos.z,DayRig.Size(id),153,false);
                yield return View02(id,pos+Vector3.up*new[]{.52f,1.16f,.98f,1.04f,1.18f,2.12f}[k],new[]{1.13f,1.18f,1.51f,1.39f,1.75f,2.91f}[k]);
                model.gameObject.SetActive(false);Destroy(model.gameObject);k++;
            }
        }
        yield return View02("panorama",At(-98,2),29,7680,1740);
        yield return View02("barrel",At(-207,5)+Vector3.up*.45f,2.1f);
        
        
        yield return View02("branch",At(-161,13),14);
        yield return Clear02();
        if(FromEnv("SHEAR_CHECK",0)==1){
            var line=new System.Collections.Generic.List<Transform>();
            int i=0;
            foreach(string id in new[]{"Saw","Dash","Rivet","Medic","Guard","Crusher"}){
                line.Add(DayRig.Place(game.RunWorld,id,new[]{-124.5f,-121.88f,-119.16f,-116.38f,-113.35f,-109.22f}[i++],0,DayRig.Size(id),166,false));
            }
            var skins=line.Select(o=>o.GetComponentInChildren<SkinnedMeshRenderer>()).ToArray();
            Need(skins.Select(s=>s.sharedMesh).Distinct().Count()==6,"distinct geometry");
            foreach(var r in skins){
                Need(r.bones.Length>0 && r.sharedMesh.bindposes.Length==r.bones.Length && r.sharedMaterial.shader.isSupported,"rig "+r.name);
                foreach(string map in new[]{"_BaseMap","_Arm","_Norm","_Trim"})Need(r.sharedMaterial.GetTexture(map)!=null,map);
                Report("SKIN "+r.name+" verts="+r.sharedMesh.vertexCount+" joints="+r.bones.Length+" bounds="+r.bounds);
            }
            yield return View02("groupTop",At(-116.3f,0)+Vector3.up*1.45f,3.3f,3840,1220);
            yield return View02("lineup",At(-116.3f,0)+Vector3.up*1.71f,3.3f,3840,1220);
            foreach(var ob in line){ob.gameObject.SetActive(false);Destroy(ob.gameObject);}
        }
        yield return Walk02(-204,2.64f);yield return Wait(60);
        yield return new WaitForEndOfFrame();
        var loading=ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"InboundHUD.png"),loading.EncodeToPNG());Destroy(loading);
        yield return Walk02(-201,0);yield return View02("wave",At(-193,2),10);
        var jets=game.RunWorld.GetComponent<ShearFX>();
        int fires=jets.launches,hits=jets.impacts;
        bool fired=false,struck=false;
        for(int i=0;i<94;i++){
            var enemy=game.Enemies.Where(e=>e&&!e.Body.IsDead).OrderBy(e=>(e.transform.position-Where).sqrMagnitude).FirstOrDefault();
            if(!enemy)break;
            Aim(enemy.transform.position,true);Input(Vector3.zero);yield return null;
            if(!fired&&jets.launches>fires){
                fired=true;yield return View02("muzzle",Where+At(3,0),4);
                yield return Wait(3);yield return View02("trail",Where+At(5,0),5);
                yield return new WaitForEndOfFrame();
                var action=ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"CombatHUD.png"),action.EncodeToPNG());Destroy(action);
            }
            if(!struck&&jets.impacts>hits){
                yield return new WaitForEndOfFrame();
                var fire=ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"HitHUD.png"),fire.EncodeToPNG());Destroy(fire);
                struck=true;var target=jets.hitPoint;yield return Wait(2);yield return View02("flash",target,4.05f);
                yield return Wait(4);yield return View02("impact",target,4.05f);
            }
            if(struck&&fired&&jets.breaks>5){
                yield return Wait(3);yield return View02("discharge",jets.hitPoint,4.75f);break;
            }
        }
        Aim(Where);yield return null;
        Report($"EFFECT shots {jets.launches-fires} hits {jets.impacts-hits}");
        yield return Clear02();
        yield return Walk02(-190,6);yield return Wait(24);
        yield return new WaitForEndOfFrame();
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"camera.png"),shot.EncodeToPNG());Destroy(shot);
        yield return Walk02(-183,0);yield return Walk02(-181,0);yield return Clear02();
        if(FromEnv("SHEAR_CHECK",0)==1){
            yield return Walk02(-173,0);yield return Walk02(-173,20);
            yield return Walk02(-161,20);Need(a.Service()&&!a.Service(),"branch");
            yield return Clear02();
            yield return Walk02(-149,20);yield return Walk02(-149,0);
        }
        yield return Walk02(-134,0);
        Need(a.phase02==3,"lock");
        Audit02("plaza");yield return View02("plaza",At(-116,0),20);
        for(int i=3;i<=5;i++){Need(a.phase02==i,"plaza wave "+i);if(i==5)yield return View02("elite",At(-122,3),11);yield return Clear02();}
        Need(a.phase02==6,"release");
        yield return Wait(45);
        if(FromEnv("SHEAR_CHECK",0)==1){
            yield return Walk02(-116,7.6f);yield return Wait(62);
            yield return new WaitForEndOfFrame();
            var real=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"PressHUD.png"),real.EncodeToPNG());Destroy(real);
            yield return View02("PressWide",At(-116,10.38f),12.15f,3840,2160);
            yield return View02("PressDetail",At(-116,13.15f),9.44f);
            yield return View02("PressStencil",At(-120,5),4.4f);
            yield return Walk02(-123.6f,7.35f);yield return Walk02(-123.6f,11.61f);yield return Wait(54);
            yield return new WaitForEndOfFrame();
            real=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,"PressSide.png"),real.EncodeToPNG());Destroy(real);
            yield return Walk02(-123.6f,0);
        }
        yield return Walk02(-113,0);yield return Walk02(-93,0);yield return Walk02(-91,0);yield return Wait(24);yield return View02("steam",At(-89,0),8.1f);yield return Clear02();
        yield return Walk02(-72,0);yield return Walk02(-68,0);yield return Clear02();
        yield return Walk02(-43,0);yield return Walk02(-34,0);
        Need(a.Service(),"aid");
        yield return Wait(55);yield return Walk02(-18,0);
        Need(game.roguelikeStageBoss!=null,"boss");
        Audit02("boss");
        var original=game.roguelikeStageBoss;
        Need(!original.GetComponent<DayRig>()&&!original.transform.Find("Titan"),"boss replaced");
        Need(original.GetComponentsInChildren<Transform>().Any(x=>x.name=="Steel_Mantis_02"),"new GLB");
        Report("STEEL_MANTIS "+original.name+" DayRig=false "+string.Join(",",original.GetComponentsInChildren<MeshRenderer>().Where(r=>!r.forceRenderingOff).Select(r=>r.name).Take(16)));
        yield return TestSteel(original,FromEnv("SHEAR_CHECK",0)==2);
        yield return Clear02();yield return Wait(42);
        Need(game.screen=="gate_choice","result");
        Report("PASS SHEAR "+game.screen);
        Application.Quit(0);
    }

    readonly System.Collections.Generic.List<string> steelOutput=new System.Collections.Generic.List<string>();
    bool showSteelConsole;
    void CaptureSteelOutput(string line,string stack,LogType type){
        if(!line.StartsWith("[S02]"))return;
        // Keep the unmodified console prefix through the numeric cast ID.
        int cut=line.IndexOf(" CAST ");
        if(cut>=0)line=line.Substring(0,cut+9);
        if(line.Contains(" BAG ")||cut>=0||line.Contains(" FIRE "))steelOutput.Add(line);
    }
    void OnGUI(){
        if(!showSteelConsole)return;
        GUI.depth=-500;
        var style=new GUIStyle(GUI.skin.label){fontSize=18};
        style.normal.textColor=Color.white;
        int count=Mathf.Min(21,steelOutput.Count);
        GUI.color=new Color(.035f,.055f,.09f,.95f);
        GUI.DrawTexture(new Rect(30,115,610,58+count*26),Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(new Rect(48,128,580,26),"UNITY  /  PLAYER LOG       S02     CAST + FIRE",style);
        for(int i=0;i<count;i++){
            string line=steelOutput[steelOutput.Count-count+i];
            style.normal.textColor=line.Contains(" BAG ")?Color.cyan:line.Contains(" CAST ")?Color.yellow:Color.white;
            GUI.Label(new Rect(48,164+i*26,578,26),line,style);
        }
    }
    IEnumerator SteelShot(string id){
        yield return new WaitForEndOfFrame();
        var snap=ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,id+".png"),snap.EncodeToPNG());
        Destroy(snap);
    }
    IEnumerator SteelKey(UnityEngine.InputSystem.Key key){
        keyboard.MakeCurrent();
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
        yield return null;
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());
        yield return null;
    }
    IEnumerator TestSteel(DemoEnemy boss,bool hotkeys){
        Application.logMessageReceived+=CaptureSteelOutput;
        game.Player.position=At(-9,-4);boss.transform.position=At(3,-3);
        var body=boss.Body;
        Need(game.steelBody==body,"steel not bound");
        if(hotkeys)yield return SteelKey(UnityEngine.InputSystem.Key.F1);
        for(int phaseNo=1;phaseNo<=3;phaseNo++){
            if(phaseNo>1){
                if(hotkeys)yield return SteelKey(phaseNo==2?UnityEngine.InputSystem.Key.F2:UnityEngine.InputSystem.Key.F3);
                else{
                    for(int j=0;j<48;j++)body.TakeDamage(50000);
                    yield return Wait(4);
                }
                for(int j=0;j<12&&game.steelLock==0;j++)yield return null;
                Need(game.steelPhase==phaseNo&&game.steelLock>0&&!game.factoryCastLive,"phase interrupt "+phaseNo);
                float hp=phaseNo==2?.66f:.33f;
                for(int j=0;j<90&&game.steelLock>0;j++){
                    body.TakeDamage(50000);
                    Need(Mathf.Abs(body.HealthNormalized-hp)<.0001f,"gate leak");yield return null;
                }
                Need(game.steelLock==0&&Mathf.Abs(body.HealthNormalized-(hotkeys?hp-.01f:hp))<.0001f,"gate exit");
            }
            var seen=new System.Collections.Generic.HashSet<int>();
            int total=phaseNo==3?4:5;
            int last=0;
            for(int n=0;n<=total;n++){
                if(hotkeys && !game.factoryCastLive){
                    boss.transform.position=At(4,-4);
                    game.Player.position=At(.6f,-8.7f);
                    boss.transform.rotation=Quaternion.LookRotation(game.Player.position-boss.transform.position);
                }
                for(int j=0;j<420&&(!game.factoryCastLive||game.cueBlows==0);j++){
                    game.health=100;
                    if(game.hasActiveDraft)game.PickRunMod(0);
                    if(n<total&&game.factoryCastLive&&game.cueStart-game.factoryClock>.159f&&game.cueStart-game.factoryClock<.182f)
                        yield return View02("Charge"+game.mantisMove,boss.transform.position+Vector3.up*1.5f,4.65f);
                    yield return null;
                }
                int id=game.mantisMove;
                Need(game.factoryCastLive&&game.cueBlows>0&&steelPools[phaseNo-1].Contains(id),"bad phase/empty "+phaseNo+" id="+id);
                if(n<total)Need(seen.Add(id)&&game.steelRound==1,"repeat "+id);
                else{
                    Need(game.steelRound==2&&id!=last,"bad refill");
                    if(phaseNo==1){
                        showSteelConsole=true;yield return Wait(3);yield return SteelShot("Console");showSteelConsole=false;
                    }
                    break;
                }
                last=id;
                if(id==1||id==6||id==11||id==14||id==7||id==12||id==2){
                    yield return Wait(5);
                    var point=boss.transform.position+Vector3.up*.95f;
                    if(id==1||id==6||id==11)point+=game.heading*2.2f;
                    yield return View02("Arc"+id,point,5.9f);
                    yield return Wait(4);yield return View02("After"+id,point,5.9f);
                    yield return Wait(4);yield return View02("Smoke"+id,point,5.9f);
                }
                yield return Wait(id==6?18:id==12?22:id==9?9:id==8?14:id==5?1:4);
                yield return SteelShot("S"+id.ToString("D2"));
                for(int j=0;j<320&&game.factoryCastLive;j++){game.health=100;yield return null;}
                Need(!game.factoryCastLive,"stalled "+id);
            }
            Report("S02 VERIFIED P"+phaseNo+" unique="+seen.Count+" round=2");
        }
        while(body.HealthNormalized>.10f)body.TakeDamage(Mathf.Min(body.MaxHealth*.05f,body.Health-body.MaxHealth*.095f));
        for(int j=0;j<420&&!(game.mantisMove==15&&game.cueBlows>0);j++){game.health=100;yield return null;}
        Need(game.mantisMove==15&&game.cueBlows>0,"storm");
        yield return Wait(32);yield return SteelShot("S15");
        Report("S02 STORM hp="+body.HealthNormalized);
        if(hotkeys){
            boss.transform.position=At(4,-4);
            game.Player.position=At(.6f,-8.7f);
            boss.transform.rotation=Quaternion.LookRotation(game.Player.position-boss.transform.position);
        }
        game.OpenFactoryWeakness(2.2f);
        yield return Wait(25);yield return View02("Collapse",boss.transform.position+Vector3.up,4.3f);
        yield return SteelShot("Down");
        Application.logMessageReceived-=CaptureSteelOutput;
    }
  }
 }
}
#endif

