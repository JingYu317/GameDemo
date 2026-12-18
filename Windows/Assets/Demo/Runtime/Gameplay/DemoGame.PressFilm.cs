using UnityEngine;
using UnityEngine.InputSystem;

using static NightShift.ShiftWorld;
namespace NightShift {
internal sealed class LoaderRecall:MonoBehaviour {
    float age;
    void Update(){
        age+=Time.deltaTime;
        transform.position+=transform.forward*(age*Time.deltaTime*33);
        transform.localScale=Vector3.one*(.83f*(1-Mathf.SmoothStep(0,1,age/.38f)));
        if(age>.38f)Destroy(gameObject);
    }
}
public sealed partial class DemoGame {
    Vector3 boardFrom;
    float ejectAge,driveAge;
    internal bool PressRun=>roguelikeStageActive && roguelikeStageNumber==2 && lineA!=null;
    internal float Arrival02=-1, Shutdown02, jackpot, exposed02;
    internal int seized,executed,damaged,pressChoice;
    internal string pressNote;
    internal float noteLife,noteDuration;
    internal readonly int[] offer=new int[3];
    int mods02,drafts02;
    float borrowed;
    bool reserveFuel;
    internal bool Boost02(int id)=>PressRun && (mods02&(1<<id))!=0;
    bool Rampage=>Boost02(5)&&killCombo>=10;
    internal float ArrivalFlash=>dropActive?Mathf.Sin(Mathf.PI*Mathf.Clamp01(dropAge/.95f)):0;
    internal int Chain02=>killCombo;
    internal float ChainTime=>comboWindow/ComboWindowDuration;
    void Note02(string msg,float life=2){pressNote=msg;noteDuration=noteLife=life;}
    void ResetPress(){
        link02?.Leave();link02=null;
        reserveFuel=false;Arrival02=-1;Shutdown02=driveAge=ejectAge=borrowed=jackpot=exposed02=noteLife=0;
        mods02=drafts02=pressChoice=seized=executed=damaged=0;
    }
    bool TryPressDraft(){
        if(ejectAge>0||drafts02==0||!Playing||hasActiveDraft||SeatLocked||pulling||Reeling||CraneInFlight||CraneAiming)return false;
        int which=(drafts02&1)!=0?1:(drafts02&2)!=0?2:3;
        drafts02 &= ~(1<<(which-1));pressChoice=which;
        int k=0;
        foreach(int id in which==1?new[]{0,2,3}:which==2?new[]{1,4,5}:new[]{4,0,5,2,3,1})
            if(!Boost02(id)&&k<3)offer[k++]=id;
        BeginDraft(which==3,which);return true;
    }
    void ApplyPress(int slot){
        if(slot<0||slot>2)return;
        mods02|=1<<offer[slot];pressChoice=0;hasActiveDraft=false;
        Sound.Play("install_rivet",.95f);SetScreen("hud");UpdateHud();
    }
    Transform[] blades;
    Quaternion[] rest02;
    Vector3 landing;
    internal void RamImpact(DemoEnemy unit){
        if(!ForkliftUltActive)return;
        freezeUntil=Mathf.Max(freezeUntil,Time.unscaledTime+.04f);cameraShake=Mathf.Max(cameraShake,.52f);
        DemoEffects.MetalContact(unit.Center,Player.forward,true);Sound.Iron("ram");
    }
    Transform seal;Light spot;
    void StartFilm(){
        seal=lineA.SealPanel;seal.localPosition=Vector3.up*4.35f;
        spot=Node(RunWorld,"Crane spot",roguelikeStageBoss.transform.position+Vector3.up*8).gameObject.AddComponent<Light>();
        spot.type=LightType.Spot;spot.range=13;spot.spotAngle=54;spot.transform.rotation=Quaternion.Euler(90,0,0);
        Sound.Iron("hook");
        var boss=roguelikeStageBoss;
        DayRig.Contact(boss.transform,Vector3.zero,1.75f,1.88f);landing=boss.transform.position;Arrival02=0;
        blades=System.Array.FindAll(boss.GetComponentsInChildren<Transform>(),a=>a.name.StartsWith("Arm_Scythe_"));
        rest02=System.Array.ConvertAll(blades,a=>a.localRotation);
        bossIntroBannerShown=true;bossBannerTimer=0;boss.transform.position=landing+Vector3.up*10;
        invulnerable=2.8f;Time.timeScale=0;requireFireRelease=true;
        Sound.Play("ram_windup",.98f);
    }
    bool TickFilm(){
        float step=Time.unscaledDeltaTime;
        if(!PressRun)return false;
        if(Arrival02<0){
            if(reserveFuel&&!SeatLocked&&roguelikeWave==3&&steelLock<=0){
                reserveFuel=false;AddForkliftCharge(1);Note02("主压床已通电  ·  叉车就绪",2);
            }
            if(Shutdown02>0){
                if(Shutdown02>=1.2f){Sound.Iron("rip");FluxFX.Blast(landing,6);}
                if(Shutdown02>.51f&&Shutdown02-step<=.51f)Note02("中枢信号已转移  ·  追踪至熔炉线",2);
                Shutdown02=SkipFilm?0:Mathf.Max(0,Shutdown02-step);
            }
            noteLife-=step;
            exposed02=Mathf.Max(0,exposed02-Time.deltaTime);
            borrowed=Mathf.Max(0,borrowed-Time.deltaTime);
            if(borrowed>0)Heat.Recover(Heat.Capacity);
            if(Rampage&&Time.frameCount%9==0){DemoEffects.Impact(PlayerCenter,Vector3.up,Yellow,.35f);DemoEffects.Vent(Player.position,Vector3.up);}
            if(ForkliftUltActive&&Boost02(4)&&Time.frameCount%3==0)
                foreach(int side in new[]{-1,1}){
                    var tip=Player.position+Player.forward*2.2f+Player.right*side*.82f+Vector3.up*.46f;
                    DemoEffects.MetalContact(tip,-Player.forward,false);
                    DemoEffects.Beam(tip,tip-Player.forward,Energy,.08f);
                }
            return false;
        }
        float prev=Arrival02;
        
        Arrival02=SkipFilm?2.6f:Mathf.Min(2.6f,prev+step);
        if(prev<.45f&&Arrival02>=.45f&&!SkipFilm)Sound.Iron("ram");
        if(seal)seal.localPosition=Vector3.up*4.35f*(1-Mathf.SmoothStep(0,1,Arrival02/.45f));
        if(spot)spot.intensity=Arrival02<.7f?9+6*Mathf.Sin(42*Arrival02):12;
        var b=roguelikeStageBoss;
        if(b){
            b.transform.position=landing+Vector3.up*(10*(1-Mathf.Pow(Mathf.Clamp01((Arrival02-.7f)/.7f),3)));
            b.transform.rotation=Quaternion.Euler(0,-142,0);
            if(prev<1.4f&&Arrival02>=1.4f&&!SkipFilm){
                FluxFX.Blast(landing,6);Sound.Iron("slam");
                Sound.Play("crane_hit",1);cameraShake=2;
                }
            float k=Mathf.Sin(Mathf.PI*Mathf.Clamp01((Arrival02-1.4f)/.94f));
            for(int j=0;j<blades.Length;j++)if(blades[j])blades[j].localRotation=rest02[j]*Quaternion.Euler(-47*k,(j==0?1:-1)*79*k,0);
            if(k>.65f&&b.Performer){
                Vector3 left=b.Performer.MantisEdge(-1,1),right=b.Performer.MantisEdge(1,1);
                var spark=(left+right)*.5f;
                if(Time.frameCount%4==0)FluxFX.Weld(spark);
                if(spot)spot.color=Color.Lerp(Color.white,new Color(1,.49f,.22f),k*.57f);
                if(Time.frameCount%4==0)for(int sign=-1;sign<=1;sign+=2){
                    FluxFX.Edge(b.Performer.MantisEdge(sign,0),b.Performer.MantisEdge(sign,1),.14f,.135f);
                }
            }
            if(prev<1.79f&&Arrival02>=1.79f&&!SkipFilm){
                Sound.Iron("cut");
                Sound.Play("armor_pulse",.95f);
                FluxFX.Weld(b.Center+b.transform.forward*1.45f);
            }
            if(b.CastLight){b.CastLight.color=new Color(1,.13f,.035f);b.CastLight.intensity=4+12*k;}
        }
        if(!b||Arrival02>=2.6f){
            if(spot)Destroy(spot.gameObject);
            for(int i=0;i<blades.Length;i++)if(blades[i])blades[i].localRotation=rest02[i];
            Arrival02=-1;Time.timeScale=1;invulnerable=.6f;requireFireRelease=true;navigationUntil=Time.unscaledTime+.14f;
        }else Time.timeScale=.001f;
        UpdateHud();return true;
    }
    void FilmCamera(){
        if(PressRun&&Arrival02>=0){
            float k=Mathf.SmoothStep(0,1,Arrival02/.68f)*(1-Mathf.SmoothStep(0,1,(Arrival02-2.2f)/.4f));
            float close=Mathf.SmoothStep(0,1,(Arrival02-1.28f)/.46f);
            var aim=landing+Vector3.up*(1.6f+2*Mathf.Sin(Mathf.PI*Mathf.Clamp01((Arrival02-.5f)/.88f)));
            var eye=aim+Vector3.Lerp(new Vector3(-7,5,-12),new Vector3(-9.2f,3.5f,-1.35f),close);
            var cam=GameCamera.transform;
            cam.position=Vector3.Lerp(cam.position,eye,k)+Vector3.up*(Mathf.Sin(Arrival02*77)*Mathf.Max(0,1-Mathf.Abs(1.4f-Arrival02)*4)*.26f*settings.Shake);
            cam.rotation=Quaternion.Slerp(cam.rotation,Quaternion.LookRotation(aim-eye),k);
        }
        if(dropActive){
            float punch=Mathf.Sin(Mathf.PI*Mathf.Clamp01(dropAge/.39f));
            GameCamera.transform.Rotate(0,0,3*punch);
            GameCamera.transform.position+=GameCamera.transform.forward*(3*punch)+Vector3.up*(Mathf.Sin((dropAge-.55f)*67)*Mathf.Max(0,1-Mathf.Abs(dropAge-.55f)*3)*.33f*settings.Shake);
        }
        if(combatCamera.Axial&&(dropActive||ForkliftUltActive||ejectAge>0))
            GameCamera.fieldOfView=30+12*(dropActive?Mathf.SmoothStep(0,1,(dropAge-.55f)/.4f):ForkliftUltActive?1:Mathf.Clamp01(ejectAge/.32f));
        if(ejectAge>0 && !DrivingLoader){
            ejectAge=Mathf.Max(0,ejectAge-Time.deltaTime);
            if(motion)motion.EjectLift=Mathf.Sin(ejectAge/.32f*Mathf.PI)*.88f;
        }
    }
}
}
