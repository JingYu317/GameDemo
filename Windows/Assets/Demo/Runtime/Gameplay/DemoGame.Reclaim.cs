using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
namespace NightShift {
public sealed partial class DemoGame {
    // A wreck owns only a visual rig. It never rejoins the enemy roster.
    sealed class WreckCore {
        internal Transform root;
        internal string model;
        internal float expires;
    }
    readonly List<WreckCore> cores=new List<WreckCore>();
    WreckCore salvageCore;
    Transform shellVisual;
    BeastMotion shellMotion;
    CcRig shellRobot;
    readonly List<Renderer> covered=new List<Renderer>();
    string shellId;
    int shellBoss,chosenBoss,coreCharge,sessionClears;
    float shellLeft,weaponWait,powerWait,ultimateWait,travelled;
    Vector3 lastShellPos;
    internal bool PilotingShell=>shellVisual;
    internal string ShellAction=>shellBoss!=0?"奥义":CanAscend&&shellVisual?"切换":"拆";
    bool CanAscend=>coreCharge>=2 && chosenBoss!=0 && shellBoss==0;
    int Defeated=>sessionClears|(campaignSettings??settings).Workshop.PaidStages;
    string FormName(string id)=>id switch{
        "Saw"=>"圆锯机","Dash"=>"突进机","Guard"=>"盾卫","Rivet"=>"铆钉兵",
        "Medic"=>"维修机","Crusher"=>"碾压机",_=>"机械"};
    string PowerName=>shellBoss>0?BossForStage(shellBoss).Skill2Name:shellId switch{
        "Saw"=>"旋切","Dash"=>"突袭","Guard"=>"盾撞","Rivet"=>"散射","Medic"=>"自修","Crusher"=>"震地",_=>""};
    internal string ShellStatus {
        get {
            if(!roguelikeStageActive||SeatLocked||DrivingLoader||roguelikeWave==4)return null;
            string use=TouchControls.Active?"交互":settings.Bindings.Format("{Interact}");
            string swap=TouchControls.Active?ShellAction:settings.Bindings.Format("{Salvage}");
            string prompt=CanAscend?$"{use} 化身{BossForStage(chosenBoss).BossTitle}"+((Defeated&(Defeated-1))!=0?$"  {swap} 切换":""):"";
            if(!shellVisual)return CanAscend&&salvageCore==null&&link02?.hint==null&&(link02?.Mode??-1)<0?$"{use} 化身{BossForStage(chosenBoss).BossTitle}":null;
            var name=shellBoss>0?BossForStage(shellBoss).BossTitle:FormName(shellId);
            string key=TouchControls.Active?"技能":"右键";
            string power=powerWait>0?$"{PowerName} {powerWait:F1}s":PowerName;
            if(shellBoss>0){
                var kit=BossForStage(shellBoss);
                string cd=ultimateWait>0?$" {ultimateWait:F1}s":"";
                string ult=TouchControls.Active?"奥义":swap+" "+kit.UltName;
                string primary=TouchControls.Active?"开火":"左键";
                return $"{name} {Mathf.CeilToInt(shellLeft)}s   ·   {primary} {kit.Skill1Name}   {key} {power}   {ult}{cd}   ·   {use} 脱离";
            }
            string info=CanAscend?prompt:$"{use} 脱离"+(shellBoss==0&&Defeated!=0?$"  核心 {coreCharge}/2":"");
            return $"{name}  {Mathf.CeilToInt(shellLeft)}s   ·   {key} {power}   ·   {info}";
        }
    }
    void PickShellBoss(){
        int mask=Defeated;
        for(int i=0;i<30;i++){
            chosenBoss=chosenBoss%30+1;
            if((mask&(1<<(chosenBoss-1)))!=0)return;
        }
        chosenBoss=0;
    }
    void DropCore(DemoEnemy e){
        if(!roguelikeStageActive||roguelikeWave==4||e.IsForklift||e.Body.Role==EnemyRole.Boss||EnemyCatalog.IsStationChief(e.Body.Role))return;
        string id=e.Body.Role switch{
            EnemyRole.Chaser=>"Saw",EnemyRole.Dasher=>"Dash",EnemyRole.Gunner=>"Rivet",
            EnemyRole.Repair=>"Medic",EnemyRole.Shield=>"Guard",EnemyRole.Carrier=>"Crusher",_=>null};
        if(id==null)return;
        if(e.Elite!=EliteVariant.None)id="Crusher";
        var p=e.transform.position;
        // Keep a small, spaced set of salvageable chassis, even in swarm encounters.
        foreach(var old in cores)if(old.root&&(old.root.position-p).sqrMagnitude<2.25f)return;
        if(cores.Count>=5)Discard(0);
        var root=DayRig.Place(RunWorld,id,p.x,p.z,1.46f,e.transform.eulerAngles.y,false);
        var mesh=root.GetComponentInChildren<CcRig>().transform;
        mesh.localRotation=Quaternion.Euler(0,0,72);
        mesh.localPosition=new Vector3(.28f,.18f,0);
        var block=new MaterialPropertyBlock();block.SetFloat("_Charge",.28f);
        root.GetComponentInChildren<SkinnedMeshRenderer>().SetPropertyBlock(block);
        cores.Add(new WreckCore{root=root,model=id,expires=elapsed+20});
    }
    void Discard(int i){
        var c=cores[i];if(c==salvageCore)salvageCore=null;
        if(c.root)Destroy(c.root.gameObject);
        cores.RemoveAt(i);
    }
    void StopShell(){
        if(shellVisual){shellVisual.gameObject.SetActive(false);Destroy(shellVisual.gameObject);}
        foreach(var r in covered)if(r)r.forceRenderingOff=false;
        covered.Clear();shellVisual=null;shellRobot=null;shellMotion=null;shellLeft=0;shellBoss=0;shellId=null;
    }
    void ClearShell(){
        StopShell();while(cores.Count>0)Discard(cores.Count-1);
        coreCharge=chosenBoss=0;salvageCore=null;
    }
    bool StartShell(WreckCore core,int boss){
        if(SeatLocked||DrivingLoader||!Playing||!Player||!roguelikeStageActive||roguelikeWave==4)return false;
        if(boss!=0&&(boss!=chosenBoss||!CanAscend||(Defeated&(1<<(boss-1)))==0))return false;
        if(boss==0&&(core==null||!core.root||!cores.Contains(core)))return false;
        var host=ShiftWorld.Node(RunWorld,"Recovered chassis",Player.position);
        if(boss>0){
            var body=ShiftWorld.Node(host,"Pilot",Vector3.zero);
            if(!FactorySculpt.Build(body,host,boss,"Boss")){Destroy(host.gameObject);return false;}
            var box=new Bounds(host.position,Vector3.zero);
            foreach(var r in host.GetComponentsInChildren<Renderer>())box.Encapsulate(r.bounds);
            host.localScale=Vector3.one*(4.3f/Mathf.Max(1,box.size.x,box.size.y,box.size.z));
        }
        link02?.Leave();StopShell();CancelThrowAim();CancelCraneAim();
        shellVisual=host;shellBoss=boss;shellLeft=boss>0?40:30;
        if(boss>0){
            shellMotion=host.GetComponentInChildren<BeastMotion>();coreCharge=0;
        }else{
            shellId=core.model;host.localScale=Vector3.one*(shellId=="Crusher"?2.6f:1.98f);
            shellRobot=CcRig.Mount(host,shellId);
            Discard(cores.IndexOf(core));coreCharge=Mathf.Min(2,coreCharge+1);
            if(chosenBoss==0)PickShellBoss();
        }
        foreach(var r in Player.GetComponentsInChildren<Renderer>(true)){
            if(r.forceRenderingOff)continue;
            r.forceRenderingOff=true;covered.Add(r);
        }
        lastShellPos=Player.position;travelled=ultimateWait=powerWait=weaponWait=0;
        requireFireRelease=true;Sound.Play("armor_pulse",.78f);
        FluxFX.Wave(Player.position,boss>0?4:2);
        return true;
    }
    bool TickShell(float dt,bool use){
        salvageCore=null;
        if(!roguelikeStageActive||roguelikeWave==4)return false;
        for(int i=cores.Count-1;i>=0;i--)if(!cores[i].root||elapsed>=cores[i].expires)Discard(i);
        if(shellVisual){
            shellLeft-=dt;weaponWait-=dt;powerWait-=dt;ultimateWait-=dt;
            if(shellLeft<=0||SeatLocked||DrivingLoader){StopShell();return true;}
        }
        if(!CanReadInput||SeatLocked||DrivingLoader||pulling||Recovering||Reeling||WantsPause||CraneAiming||link02?.Mode>=0)return false;
        if(!shellVisual&&(link02?.hint!=null||CanBoardLoader))return false;
        if(shellVisual&&CanAscend&&CommandPressed(ShiftControl.Salvage))PickShellBoss();
        if(shellVisual){
            if(use){
                if(CanAscend)StartShell(null,chosenBoss);
                else StopShell();
            }
            return use;
        }
        float best=3.25f;
        foreach(var c in cores){
            float d=Vector3.Distance(c.root.position,Player.position);
            if(d>=best||Physics.Linecast(PlayerCenter,c.root.position+Vector3.up*.68f,-1,QueryTriggerInteraction.Ignore))continue;
            best=d;salvageCore=c;
        }
        if(use&&salvageCore!=null)return StartShell(salvageCore,0);
        return use&&CanAscend&&StartShell(null,chosenBoss);
    }
    void DriveShell(float dt,bool allow){
        var d=aim-Player.position;d.y=0;
        d=d.sqrMagnitude>.001f?d.normalized:Player.forward;
        var delta=Player.position-lastShellPos;lastShellPos=Player.position;
        travelled+=delta.magnitude;
        bool alt=TouchControls.Active?touch.Held(ShiftTouch.Throw):Mouse.current?.rightButton.isPressed==true;
        bool ultimate=allow&&shellBoss>0&&ultimateWait<=0&&CommandPressed(ShiftControl.Salvage);
        bool special=allow&&alt&&powerWait<=0&&!ultimate;
        bool shoot=allow&&CombatPointer.Held&&weaponWait<=0;
        if(dt>0&&(ultimate||special||shoot)){
            if(ultimate)ultimateWait=12;
            if(special&&shellId=="Guard")invulnerable=Mathf.Max(invulnerable,.55f);
            if(special)powerWait=shellBoss>0?3.6f:shellId=="Medic"?6:2.4f;
            weaponWait=special?.35f:shellBoss>0?.74f:shellId=="Rivet"?.16f:.37f;
            shellMotion?.Fire(ultimate?3:special?2:1);
            CastShell(d,special,ultimate);
        }
        if(!shellVisual)return;
        shellVisual.SetPositionAndRotation(Player.position,Quaternion.LookRotation(d));
        if(shellRobot)shellRobot.Animate(elapsed,travelled,delta.sqrMagnitude>.00001f,0,shoot||special||ultimate);
        if(shellMotion){
            var velocity=delta/Mathf.Max(.001f,dt);shellMotion.Direct(d,velocity,false,false);
            shellMotion.Pose(dt,velocity.magnitude,0,Mathf.Clamp01(weaponWait*2));
        }
    }
    void CastShell(Vector3 d,bool special,bool ultimate=false){
        var pos=Player.position;var gun=pos+Vector3.up;
        bool boss=shellBoss!=0;
        var kit=BossForStage(shellBoss);
        var kind=boss?(ultimate?kit.Ult:special?kit.Skill2:kit.Skill1):shellId switch{
            "Saw"=>special?BossSkillKind.SonicResonanceRing:BossSkillKind.ScissorCrossSlash,
            "Dash"=>special?BossSkillKind.JuggernautBullRush:BossSkillKind.PlasmaGatlingFan,
            "Guard"=>special?BossSkillKind.JuggernautBullRush:BossSkillKind.HydraulicShockSlam,
            "Crusher"=>special?BossSkillKind.EarthquakeFissure:BossSkillKind.HydraulicShockSlam,
            "Medic"=>BossSkillKind.TeslaArcFence,
            _=>special?BossSkillKind.PlasmaGatlingFan:BossSkillKind.RailgunSnipeLance};
        if(!boss&&shellId=="Medic"&&special){
            health=Mathf.Min(100,health+12);FluxFX.Wave(pos,3);Sound.Play("success",.55f);return;
        }
        if(ultimate){
            FluxFX.Wave(pos,6);Sound.Iron("slam",.85f);
            cameraShake=Mathf.Max(cameraShake,.45f);
        }
        float damage=ultimate?285:boss?(special?150:69):special?68:shellId=="Rivet"?15:32;
        float reach=boss?8:4.3f,width=0,cone=-1,stun=0;
        bool pull=false,arc=false,grid=false;
        Vector3 center=pos;
        Vector3 End(Vector3 axis,float range){
            return Physics.Raycast(gun,axis,out var wall,range,-1,QueryTriggerInteraction.Ignore)
                ?wall.point:gun+axis*range;
        }
        switch(kind){
            case BossSkillKind.JuggernautBullRush:
                for(int i=0;i<(boss?21:13);i++)Player.position=MoveBody(Player.position,d*.36f,.36f);
                reach=Vector3.Distance(pos,Player.position)+1.3f;width=2;stun=.65f;
                FluxFX.Edge(gun,PlayerCenter,.42f,.26f);FluxFX.Wave(Player.position,4);break;
            case BossSkillKind.ScissorCrossSlash:
                cone=.2f;FluxFX.Blade(pos,d);break;
            case BossSkillKind.TeslaArcFence:
                reach=10;arc=true;stun=.28f;FluxFX.Arc(gun,End(d,5));break;
            case BossSkillKind.RailgunSnipeLance:
                reach=19;width=boss?1.5f:.84f;FluxFX.Edge(gun,End(d,reach),.14f,.15f);break;
            case BossSkillKind.VolumetricLaserGrid:
                grid=true;reach=14;width=1.05f;
                for(int k=-1;k<=1;k++) {
                    var axis=Quaternion.Euler(0,k*42,0)*d;
                    FluxFX.Edge(gun,End(axis,reach),.23f,.28f);
                }
                break;
            case BossSkillKind.PlasmaGatlingFan:
            case BossSkillKind.CryoFrostBreath:
                reach=12;cone=.77f;
                for(int j=-2;j<=2;j++){
                    var end=End(Quaternion.Euler(0,j*18,0)*d,reach);
                    if(kind==BossSkillKind.CryoFrostBreath){FluxFX.Jet(gun,end);stun=.8f;}
                    else FluxFX.Edge(gun,end,.1f,.14f);
                }break;
            case BossSkillKind.MoltenVolcanoRain:
            case BossSkillKind.AcidGeyserDeluge:
            case BossSkillKind.GravitySingularity:
                center=End(d,Mathf.Clamp(Vector3.Dot(aim-pos,d),2,13))-Vector3.up;reach=4.6f;
                pull=kind==BossSkillKind.GravitySingularity;
                if(pull){
                    FluxFX.Wave(center,reach);
                    for(int i=0;i<5;i++)FluxFX.Arc(center+Vector3.up*.3f+Quaternion.Euler(0,72*i,0)*d*reach,center+Vector3.up,false);
                }else if(kind==BossSkillKind.AcidGeyserDeluge){
                    FluxFX.Jet(gun,center);FluxFX.Wave(center,reach);stun=.6f;
                }else FluxFX.Blast(center,reach,true);
                break;
            case BossSkillKind.EarthquakeFissure:
                reach=11;width=2.25f;stun=.52f;
                for(int j=1;j<=3;j++)FluxFX.Wave(pos+d*3*j,2.6f);break;
            case BossSkillKind.SteamCycloneVortex:
                reach=6;pull=true;FluxFX.Blade(pos,d);FluxFX.Blade(pos,-d);break;
            case BossSkillKind.SonicResonanceRing:
                reach=boss?7:5;FluxFX.Wave(pos,reach);stun=.32f;break;
            default:
                reach=boss?5:3.6f;center=pos+d*1.55f;FluxFX.Wave(center,reach);stun=.24f;break;
        }
        Sound.Iron(arc?"arc":width>0?"ram":"cut",special?.85f:.5f);
        foreach(var e in Enemies.ToArray()){
            if(!e||e.Body.IsDead||e.ForkControlled||!e.gameObject.activeInHierarchy)continue;
            var v=e.transform.position-center;v.y=0;
            float front=Vector3.Dot(v,d);
            if(grid){
                bool crossed=false;
                for(int k=-1;k<=1;k++){
                    var axis=Quaternion.Euler(0,k*42,0)*d;
                    float along=Vector3.Dot(v,axis);
                    if(along>=0&&along<=reach&&(v-axis*along).magnitude<=width)crossed=true;
                }
                if(!crossed)continue;
            }else if(width>0?(front<0||front>reach||(v-d*front).magnitude>width):(v.magnitude>reach||Vector3.Dot(v.normalized,d)<cone))continue;
            if(Physics.Linecast(gun,e.Center,-1,QueryTriggerInteraction.Ignore))continue;
            if(arc)FluxFX.Arc(gun,e.Center);
            if(e.Body.Role!=EnemyRole.Boss){
                if(stun>0)e.Interrupt(stun);
                if(pull||special||ultimate)e.PushFromMelee(v.normalized*(pull?-1:1),6);
            }
            RailDamage(e,damage,pos);
        }
    }
}
}
