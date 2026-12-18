using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace NightShift {
 public sealed partial class DemoGame {
    int mantisMove;
    Vector3 takeoff,heading;
    ShearFX mantisFx;
    Transform cargo02;
    Vector3 target02;
    void StartMantis(DemoEnemy boss,Vector3 player,int id){
        mantisFx=RunWorld.GetComponent<ShearFX>();
        mantisFx.EnableHeat(GameCamera.GetUniversalAdditionalCameraData());
        takeoff=boss.transform.position;takeoff.y=0;
        target02=player;
        Vector3 delta=player-takeoff;
        heading=delta.sqrMagnitude<.001f?boss.transform.forward:delta.normalized;
        mantisMove=id;Sound.Iron(id==12?"arc":"air",.61f);
        switch(id){
            case 1: TripleCut();break;
            case 2: SpringSlam();break;
            case 3: PistonJet();break;
            case 4: SawReturn();break;
            case 5: CargoDrop();break;
            case 6: MoltenCross();break;
            case 7: ChainSpin();break;
            case 8: IronRift();break;
            case 9: SlagRain();break;
            case 10: MagnetSlam();break;
            case 11: Frenzy();break;
            case 12: ArcGrid();break;
            case 13: WellRupture();break;
            case 14: SkyPress();break;
            case 15: FaultStorm();break;
            default:throw new System.ArgumentOutOfRangeException(nameof(id));
        }
    }
    void Cue02(string name,BossSkillKind kind,int tier=0){
        factoryAction=name;factoryKind=kind;factoryLastSlot=tier;
    }
    void Arc02(int arc,Vector3 a,Vector3 b,float radius,float fire,float life,float warm){
        factoryZones.Add(new FactoryZone{Shape=arc==4?FactoryShape.Volley:FactoryShape.Blast,
            A=a,B=b,Radius=radius,Fire=fire,Life=life,Warmup=warm,Arc=arc,Sector=arc==1});
    }
    void Cut02(float angle,float time,float warm,float reach=8){
        Arc02(1,takeoff,Rotated(heading,angle),reach,time,.15f,warm);
    }
    Vector3 Land02(Vector3 to){
        Vector3 end=takeoff;
        for(int j=0;j<88;j++){
            Vector3 next=MoveBody(end,Vector3.ClampMagnitude(to-end,.45f),1.28f);
            if((next-end).sqrMagnitude<.0001f)break;
            end=next;
        }
        return end;
    }
    void Split02(Vector3 origin,Vector3 axis,int count,float angle,float time){
        for(int j=0;j<count;j++){
            Vector3 dir=Rotated(axis,(j-(count-1)*.5f)*angle);
            Arc02(4,origin,origin+dir*26,.93f,time,1.32f,.55f);
        }
    }
    void TripleCut(){
        Cue02("断钢连环三连斩",BossSkillKind.ScissorCrossSlash);
        Cut02(-26,.58f,.58f);Cut02(26,1.06f,.36f);Cut02(0,1.62f,.42f,9);
    }
    void SpringSlam(){
        Cue02("气动弹跳重砸",BossSkillKind.HydraulicShockSlam);
        var end=Land02(target02);
        Arc02(2,end,end,4.5f,.8f,.2f,.8f);
    }
    void PistonJet(){
        Cue02("活塞高压气流冲击",BossSkillKind.SteamCycloneVortex,1);
        AddZone(FactoryShape.Lane,takeoff,takeoff+heading*27,2.1f,.75f,.56f);
    }
    void SawReturn(){
        Cue02("齿刃旋回断空斩",BossSkillKind.ScissorCrossSlash,1);
        Arc02(3,takeoff,takeoff,5.45f,.76f,.78f,.76f);
        for(int j=-1;j<=1;j+=2)AddZone(FactoryShape.Saw,takeoff,takeoff+Rotated(heading,16*j)*13,.9f,.8f,1.16f);
    }
    void CargoDrop(){
        Cue02("货箱砸击",BossSkillKind.HydraulicShockSlam,1);
        BlastAt(target02,3.65f,1.04f,.24f);
        if(!cargo02)cargo02=DayRig.Place(RunWorld,"PH/wooden_crate_02",0,0,2.2f,15,false);
        cargo02.gameObject.SetActive(true);
    }
    void MoltenCross(){
        Cue02("熔火十字爆裂斩",BossSkillKind.ScissorCrossSlash,1);
        Cut02(0,.65f,.65f);
        for(int i=-1;i<=1;i+=2)CutLane(target02,Rotated(heading,i*45),26,1.18f,1.02f,.42f);
        BlastAt(target02,3.25f,1.46f);
    }
    void ChainSpin(){
        Cue02("360°超频链式旋风斩",BossSkillKind.SteamCycloneVortex,2);
        Arc02(3,takeoff,takeoff,5.45f,1,2.5f,1);
        AddZone(FactoryShape.Echo,takeoff,Rotated(heading,65),12,1.24f,1.1f);
        AddZone(FactoryShape.Echo,takeoff,Rotated(heading,-45),14,2.35f,1);
    }
    void IronRift(){
        Cue02("熔铁地裂破",BossSkillKind.EarthquakeFissure,1);
        Split02(takeoff,heading,3,19,.62f);
    }
    void SlagRain(){
        Cue02("飞散熔渣弹雨",BossSkillKind.MoltenVolcanoRain,1);
        BlastAt(target02,2.3f,.85f,.38f);
        for(int i=0;i<8;i++)BlastAt(target02+Rotated(heading,i*137.51f)*(3.5f+i*.54f),2.02f,1+i*.15f,.42f);
    }
    void MagnetSlam(){
        Cue02("磁力液压捕捉重砸",BossSkillKind.GravitySingularity,2);
        var end=Land02(target02-heading*2.6f);
        AddZone(FactoryShape.Gravity,end,Rotated(heading,90),8,1.32f,.16f,1.32f);
        Arc02(2,end,end,4.35f,1.84f,.2f,.8f);
    }
    void Frenzy(){
        Cue02("狂乱失控暴走连斩",BossSkillKind.ScissorCrossSlash,1);
        for(int i=0;i<5;i++)Cut02(i==4?0:i%2==0?-38:38,.46f+i*.38f,i==0?.46f:.28f,7+i*.88f);
    }
    void ArcGrid(){
        Cue02("全场磁暴电弧网",BossSkillKind.TeslaArcFence,2);
        for(int i=-2;i<=2;i++){
            CutLane(new Vector3(i*7,0,0),Vector3.forward,38,.99f,.96f,.66f);
            CutLane(new Vector3(0,0,i*6),Vector3.right,44,1.12f,1.4f,.7f);
        }
    }
    void WellRupture(){
        Cue02("过载引力地裂碎",BossSkillKind.GravitySingularity,1);
        var well=target02-heading*3;
        AddZone(FactoryShape.Gravity,well,Rotated(heading,60),12,1.42f,.18f,1.42f);
        Split02(well,heading,8,45,1.76f);
    }
    void SkyPress(){
        Cue02("高压液压天崩重压",BossSkillKind.HydraulicShockSlam,2);
        var end=Land02(target02);
        Arc02(2,end,end,6.3f,1.03f,.25f,1.03f);
        AddZone(FactoryShape.Echo,end,Rotated(heading,90),17,1.23f,1.04f);
        for(int i=-1;i<=1;i+=2)BlastAt(end+Rotated(heading,90*i)*7,3.4f,1.77f);
    }
    void FaultStorm(){
        Cue02("末日断钢断层风暴",BossSkillKind.EarthquakeFissure,2);
        Arc02(3,takeoff,takeoff,5.45f,.94f,2.85f,.94f);
        Split02(takeoff,heading,8,45,1.22f);
        Split02(takeoff,Rotated(heading,22.5f),8,45,2.55f);
        AddZone(FactoryShape.Echo,takeoff,Rotated(heading,70),18,3.47f,1.16f);
    }
    void AdvanceMantis(DemoEnemy boss,float dt){
        if(mantisMove==5&&cargo02){
            float k=Mathf.Clamp01(factoryClock/1.04f);
            cargo02.position=Vector3.Lerp(takeoff+Vector3.up*2,target02,k)+Vector3.up*(22*k*(1-k));
            cargo02.rotation=Quaternion.Euler(0,15+150*k,38*(1-k));
        }
        int pose=0;
        float age=0,warm=1;
        for(int i=0;i<factoryZones.Count;i++){
            var z=factoryZones[i];
            float t=factoryClock-z.Fire;
            if(z.Arc==0||t< -z.Warmup||t>z.Life)continue;
            if(z.Arc==2){
                float u=Mathf.SmoothStep(0,1,(t+.59f)/.59f);
                boss.transform.position=Vector3.Lerp(takeoff,z.A,u);
            }
            if(z.Arc==3&&t>=0&&mantisMove!=4){
                Vector3 dir=CueListener-z.A;dir.y=0;
                z.A=z.B=boss.transform.position=MoveBody(z.A,Vector3.ClampMagnitude(dir,dt*3.65f),1.28f);
                factoryZones[i]=z;
            }
            if(pose==0){pose=z.Arc;age=t;warm=z.Warmup;}
        }
        if(boss.Performer)boss.Performer.MantisPose(pose,age,warm);
    }
    void SteelPunch(Vector3 at,float seconds){
        freezeUntil=Mathf.Max(freezeUntil,Time.unscaledTime+seconds);
        cameraShake=Mathf.Max(cameraShake,1.04f);
        combatCamera?.ContactImpulse(at-PlayerCenter,Time.unscaledTime,cameraShake);
        worldGrade?.SteelImpact();
    }
    void MantisImpact(FactoryZone z){
        SteelLog($"FIRE {mantisMove:D2} beat={cueBlows} kind={factoryKind}");
        var contact=z.Shape==FactoryShape.Lane?(z.A+z.B)*.5f:z.A;
        if(z.Arc==1)contact=takeoff+z.B*4;
        if(z.Arc==4&&roguelikeStageBoss.Performer)contact=roguelikeStageBoss.Performer.MantisEdge(1,1);
        if(z.Arc==1||z.Arc==3||mantisMove==6&&z.Shape==FactoryShape.Lane){
            var a=z.Shape==FactoryShape.Lane?z.A:takeoff;
            var end=z.Shape==FactoryShape.Lane?z.B:z.Arc==1?takeoff+z.B*z.Radius:contact;
            var dir=end==a?heading:(end-a).normalized;
            FluxFX.Blade(a,dir);Sound.Iron("cut");
            if(PressRun){lineA.BreakPillars(a,end);link02?.Evaporate(a,end,1.8f);lineA.SliceCases(a,end);}
        }
        if(z.Arc==2||mantisMove==5){FluxFX.Blast(contact,Mathf.Max(3,z.Radius));Sound.Iron("slam");}
        if(mantisMove==9){FluxFX.Blast(contact,2.2f,true);Sound.Iron("rip",.5f);}
        if(mantisMove==12||mantisMove==13){FluxFX.Arc(takeoff+Vector3.up*2,contact);Sound.Iron("arc");}
        if(z.Shape==FactoryShape.Lane&&mantisMove==12){
            foreach(var lane in factoryZones)if(lane.Fire==z.Fire)
                mantisFx.Temper(Vector3.Lerp(lane.A,lane.B,Mathf.Clamp01(Vector3.Dot(PlayerCenter-lane.A,lane.B-lane.A)/(lane.B-lane.A).sqrMagnitude)),heading,1.72f);
        }else if(z.Arc==0&&mantisMove!=6)mantisFx.Temper(contact,heading,Mathf.Clamp(z.Radius*.68f,1.55f,4));
        if(z.Arc==0){
            if(z.Shape==FactoryShape.Blast)mantisFx.PressDust(z.A);
            else mantisFx.Spray(z.Shape==FactoryShape.Lane?(z.A+z.B)*.5f:z.A,16);
            return;
        }
        var p=z.Arc==1?takeoff+z.B*4:z.A;
        mantisFx.Impact02(z.Arc,p,z.Arc==1?z.B:heading);
        if(z.Arc==1||z.Arc==2){
            SteelPunch(p,z.Arc==2?.065f:.05f);
            cameraShake=Mathf.Max(cameraShake,z.Arc==2?1.16f:.74f);
            combatCamera?.ContactImpulse(p-PlayerCenter,Time.unscaledTime,cameraShake);
#if NIGHTSHIFT_CAMPAIGN_CHECK
            Debug.Log($"MANTIS impact={mantisMove} stop=50ms shake={cameraShake}");
#endif
        }
        if(z.Arc==2)foreach(var unit in Enemies){
            if(!unit||unit==roguelikeStageBoss||unit.Body.IsDead)continue;
            var d=unit.transform.position-p;
            if(d.sqrMagnitude<=z.Radius*z.Radius){unit.PushFromMelee(d.normalized,7);mantisFx.Spray(unit.Center,23);}
        }
    }
    void MantisContact(Vector3 player){
        mantisFx.Spray(PlayerCenter,22);
        cameraShake=Mathf.Max(cameraShake,.81f);
        if((mantisMove==2||mantisMove==14||mantisMove==10)&&!DrivingLoader){
            var d=player-factoryZones[0].A;
            var dir=d.sqrMagnitude<.01f?heading:d.normalized;
            for(int i=0;i<6;i++)Player.position=MoveBody(Player.position,dir*.26f,.45f);
        }
    }
    void DrawMantis(ShearFX fx){
        if(!roguelikeStageBoss)return;
        var b=roguelikeStageBoss;
        int index=0;
        if((mantisMove==10||mantisMove==12||mantisMove==13)&&factoryClock<cueStart+.19f){
            var aim=mantisMove==12?target02:factoryZones[0].A;
            fx.Filament(b.Performer,aim+Vector3.up*.21f,Mathf.Clamp01(factoryClock/cueStart));
        }
        bool posed=false;
        foreach(var z in factoryZones){
            float t=factoryClock-z.Fire;
            if(z.Arc==0){
                if(t>=-z.Warmup&&t<0&&(z.Shape==FactoryShape.Lane||z.Shape==FactoryShape.Blast)){
                    fx.Rail(z.A,z.B,z.Radius,z.Shape==FactoryShape.Lane?0:2);
                    if(mantisMove==9)fx.Rain(b.Performer.Optic02,z.A,1+t/z.Warmup);
                }else if(t>=0&&t<=z.Life&&(z.Shape==FactoryShape.Lane||z.Shape==FactoryShape.Blast))
                    fx.Field02(z.A,z.B,z.Radius,t,z.Warmup,z.Life,z.Shape==FactoryShape.Lane?14:15);
                continue;
            }
            int track=z.Arc==4?index++:0;
            if(t< -z.Warmup||t>z.Life)continue;
            if(!posed||z.Arc!=4)
                fx.Mantis(b,z.Arc,t,z.Warmup,takeoff,z.Arc==1?z.B:heading,z.A,z.Radius);
            posed=true;
            if(z.Arc==4)fx.Fault(track,z.A,z.B,z.Radius,t,z.Life);
        }
    }
 }
}
