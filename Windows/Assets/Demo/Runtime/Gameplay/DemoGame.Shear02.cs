using UnityEngine;
using static NightShift.ShiftWorld;
using System.Collections.Generic;
namespace NightShift{
 public sealed partial class DemoGame{
  private sealed partial class SortLine{
    internal int phase02;
    internal bool workshopTaken,aidTaken;
    readonly List<DemoEnemy> coolingGroup=new List<DemoEnemy>();
    float purgeLimit;
    bool purgeDone;
    Transform nearGate,farGate,bulkhead,alarm;
    Transform[] mist=new Transform[4];
    Light flash;
    readonly List<DemoEnemy> plazaGroup=new List<DemoEnemy>();
    float raise,time02,warning02,delay02;
    internal Transform SealPanel=>bulkhead.Find("Rolled steel");
    Transform rearSeal;
    static BayRect Span(int a,int b,int h)=>new BayRect{x=a,z=-h,w=b-a,d=h*2};
    void BuildShear(){
        plan.rooms=new[]{Span(-218,-186,12),Span(-186,-138,14),Span(-138,-94,21),Span(-94,-46,12),Span(-46,-22,8),Span(-22,22,22),new BayRect{x=-178,z=14,w=34,d=12}};
        plan.start=new BayPin{x=-214,z=0};plan.ox=new BayPin{x=0,z=0};
        plan.work=new BayPin{x=-161,z=21};
        g.Player.position=plan.start.Point;
        BuildShell();
        ParcelDepot.Mount(root,2,"NightShift/Shear02/");
        void Stop(float x,float z,float w,float d){
            var c=Node(root,"Structure",At(x,z)).gameObject.AddComponent<BoxCollider>();
            c.size=new Vector3(w,5,d);c.center=Vector3.up;
        }
        Stop(-161,14,16,1.3f);
        Stop(-2.74f,2,.63f,1.21f);Stop(2.74f,2,.63f,1.21f);
        foreach(int j in new[]{-1,1}){
            foreach(int l in new[]{-1,1})Pillar02(10*j,10*l);
            Stop(-138,13.48f*j,1.1f,1.1f);Stop(-22,7.6f*j,1.1f,1.1f);
            Stop(-94,13.48f*j,1.1f,1.1f);
        }
        rearSeal=ShearAssets.Door(root,-46,16);rearSeal.gameObject.SetActive(false);
        nearGate=ShearAssets.Door(root,-138,27);
        farGate=ShearAssets.Door(root,-94,24);
        bulkhead=ShearAssets.Door(root,-22,16);
        // The room widens from 16 to 44 m. Seal both shoulders beyond the shutter.
        foreach(int side in new[]{-1,1})Stop(-22,side*15,.85f,14.4f);
        nearGate.gameObject.SetActive(false);farGate.gameObject.SetActive(false);
        foreach(var region in plan.rooms)
            if(region.x!=-186)ShearAssets.Conduit(root,region.x,region.x+region.w,region.z+region.d);
        ShearAssets.Conduit(root,-186,-178,14);ShearAssets.Conduit(root,-144,-138,14);
        int id=0;
        foreach(int x in new[]{-211,-193,-181,-141,-132,-103,-89,-74,-59,-36,-15,0,14}){
            float h=x<-186?12:x<-138?14:x<-94?21:x<-46?12:x<-22?8:22;
            ShearAssets.Lamp(root,x+1,h-.54f,id++%3!=0);
        }
        foreach(int x in new[]{-174,-162,-150})ShearAssets.Lamp(root,x,25.3f,true);
        const string Weld="portable_welding_cart",Shelf="steel_frame_shelves_01",Switch="power_box_01",Barrier="concrete_road_barrier_02",Gas="propane_tank";
        Transform Studio(string key,float x,float z,float height,float angle=180)=>DayRig.Place(root,"PH/"+key,x,z,height,angle);
        void Fixture(float x,float z,float y,bool warm){
            var mount=DayRig.Place(root,warm?"PH/industrial_caged_sconce":"PH/industrial_wall_lamp",x,z,1.16f,180,false);
            mount.localPosition+=Vector3.up*y;
            var bulb=Node(mount,"Pool",new Vector3(0,.34f,-.34f)).gameObject.AddComponent<Light>();
            bulb.range=7.4f;bulb.intensity=warm?14:10;
            bulb.color=warm?new Color(1,.52f,.17f):new Color(.12f,.82f,1);
        }
        const string A="wooden_crate_01",B="wooden_crate_02",Cart="industrial_storage_cart",Motor="old_military_compressor",Tool="metal_tool_chest",Gen="portable_generator";
        Studio(B,-213,8.7f,1.68f,86);Studio(A,-208.3f,9.1f,1.74f,187);
        Studio(A,-204.5f,9.2f,1.17f);
        Studio(B,-192.7f,9,1.32f,106);Studio(Cart,-209,-6.84f,1.85f,194);
        Fixture(-202,11.16f,3.1f,true);
        Studio(Shelf,-164.2f,11.7f,5.1f);
        Studio(Weld,-154,10.6f,3.48f,156);Studio(Gas,-156,10.6f,2.21f);
        Studio("tool_cart",-165,8.82f,2.43f,192);
        Studio(Barrier,-195,-6.4f,1.41f,165);Studio(Barrier,-192.89f,-6.01f,1.41f);
        
        Studio(Switch,-189.4f,8.7f,2.8f);Studio("tool_cart",-212.8f,-6.76f,1.92f,165);
        Studio(B,-170,-9.1f,1.49f,72);
        Studio(Tool,-161,23.7f,2.2f);Studio(Gen,-166,23.3f,2,189);
        Studio(Weld,-155,23,3.3f,169);Fixture(-161,25.3f,3.1f,false);
        // The original factory press assembly, anchored by its imported bounds.
        var frame=Approach.Fit("ForgePressFrame",root,At(-116,12.91f),12.38f,6.56f);
        var ram=Approach.Fit("ForgeHammerHead",root,At(-116,12.91f)+Vector3.up*1.91f,8.18f,2.37f);
        // Compact the tall foundry frame to fit the east bay roof.
        frame.localScale=Vector3.Scale(frame.localScale,new Vector3(1,.475f,1));
        ram.localScale=Vector3.Scale(ram.localScale,new Vector3(1,.61f,1));
        foreach(var machine in new[]{frame,ram}){
            int panel=0;
            foreach(var piece in machine.GetComponentsInChildren<Renderer>()){
                var materials=piece.sharedMaterials;
                for(int k=0;k<materials.Length;k++)materials[k]=ShearAssets.Finish("pressSteel");
                piece.sharedMaterials=materials;
                var mp=new MaterialPropertyBlock();
                mp.SetColor("_Dye",machine==ram?new Color(1.77f,1.07f,.26f):panel++%3==0?new Color(.65f,.82f,.97f):new Color(.81f,.92f,1.1f));
                piece.SetPropertyBlock(mp);
            }
        }
        Stop(-116,12.91f,12.22f,6.38f);
        DayRig.Contact(root,At(-116,12.91f),9.7f,5.33f);
        foreach(int x in new[]{-135,-125,-107,-97}){
            Stop(x,16.81f,2.02f,2.04f);Fixture(x,15.64f,3.1f,x==-125||x==-97);
        }
        foreach(int x in new[]{-131,-101})Stop(x,11.8f,6.1f,.82f);
        foreach(float x in new[]{-120.55f,-111.45f}){
            Stop(x,8.93f,3.7f,.53f);
            var spot=Node(root,"Die light",At(x,10.41f)+Vector3.up*2.24f).gameObject.AddComponent<Light>();
            spot.color=x<-116?new Color(.12f,.67f,1):new Color(1,.41f,.103f);
            spot.range=7.5f;spot.intensity=22;
            Fixture(x,9.55f,2.73f,x>-116);
        }
        Studio(Motor,-132.8f,-11.8f,4.23f,95);Studio(Gen,-98.4f,-11.8f,3.46f,182);
        Studio(Tool,-126.14f,13.96f,1.71f,195);Studio(Cart,-106.7f,13.45f,1.92f,187);
        Studio(B,-130,-14,2.14f,92);Studio(A,-123.96f,-14.28f,1.74f,189);
        Studio(Cart,-102,-13.4f,2.53f,165);Studio(Tool,-104.9f,-14.04f,1.61f,188);
        Studio(Weld,-109.02f,14.27f,3.32f,218);Studio(Gas,-108.2f,12.3f,1.81f);
        Studio("tool_cart",-134,8.45f,2.17f,168);Studio("metal_toolbox",-128.52f,8.46f,.91f,221);
        Studio(Switch,-100.2f,9.2f,2.93f);Studio(Barrier,-101.55f,8.16f,1.54f,176);
        
        Studio(Gas,-70,8.5f,2.48f);Studio(Gas,-71.62f,9,2.22f);
        Studio(Motor,-66.15f,9.05f,3.39f,84);
        Studio(Tool,-61,9.4f,1.83f);
        Studio("medical_box",-34,4.66f,.54f,181);
        Studio("utility_box_01",-36.8f,5.53f,3.8f);
        Fixture(-34,7.42f,3.55f,false);
        Studio(Switch,-3,18.65f,4.23f);Studio("utility_box_01",1.21f,19,5.1f);
        Studio(Gen,6.22f,18.31f,3.06f,197);Studio(Barrier,-5.5f,15.4f,1.6f,154);
        Studio(Barrier,3.72f,15.12f,1.64f,191);
        id=0;
        foreach(var p in new[]{At(-207,5),At(-198,-5),At(-174,-6),At(-157,7),At(-134,-7),At(-110,6),At(-83,5),At(-54,-5),At(14,4),At(-14,-4)}){
            var tank=Studio("Barrel_01",p.x,p.z,1.55f,32+id++*67);
            g.arenaBarrels.Add(new SlagBarrel{Root=tank,Position=p,Hp=18});
            if(id%2==1){
                var pair=p+At(1.8f,.55f);
                var fuel=Studio("Barrel_01",pair.x,pair.z,1.42f,72);
                g.arenaBarrels.Add(new SlagBarrel{Root=fuel,Position=pair,Hp=18});
            }
        }
        alarm=Node(root,"Steam forecast",Vector3.zero);
        BuildPorts();
        Tools02();g.RunWorld.gameObject.AddComponent<ShearFX>().game=g;
        for(int i=0;i<4;i++){
            
            
            mist[i]=Node(root,"Vent",At(-88+i*12,0));
            var ps=mist[i].gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.startLifetime=1.4f;main.startSpeed=2.45f;main.startSize=.38f;
            main.startColor=new Color(.65f,.8f,.9f,.25f);
            var em=ps.emission;em.rateOverTime=9;
            var shape=ps.shape;shape.angle=18;shape.radius=.18f;
            ps.transform.rotation=Quaternion.Euler(-90,0,0);
            var renderer=ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=new Material(Resources.Load<Shader>("NightShift/Shear02/Vapour"));
            var pulses=em; pulses.rateOverTime=new ParticleSystem.MinMaxCurve(16,new AnimationCurve(new Keyframe(0,0),new Keyframe(.17f,1),new Keyframe(.34f,0),new Keyframe(1,0)));main.duration=3.8f+.27f*i;ps.Play();
            var l=Node(root,"Trench glow",At(-88+i*12,0)+Vector3.up*.42f).gameObject.AddComponent<Light>();
            l.color=new Color(.18f,.64f,1);l.range=4;l.intensity=2;
        }
        alarm.gameObject.SetActive(false);
        flash=Node(root,"Sweep",At(-119,17)+Vector3.up*3).gameObject.AddComponent<Light>();
        flash.type=LightType.Spot;flash.color=amberB;flash.range=10;flash.spotAngle=53;flash.intensity=17;
    }
    internal bool UseShear(){
        if((Here-At(-161,21)).sqrMagnitude<10&&!workshopTaken){
            workshopTaken=true;g.AddForkliftCharge(.25f);
        }else if((Here-At(-34,2)).sqrMagnitude<10&&!aidTaken)aidTaken=true;
        else return false;
        g.health=Mathf.Min(100,g.health+30);g.Heat.Recover(g.Heat.Capacity);
        g.Sound.Play("install_rivet",.85f);g.BattleNote("维修完成");return true;
    }
    static Vector3 Exit02(float x,int side,float offset){
        return PortPoint(PortKey(x),side)+At(offset*.28f,-side*.23f);
    }
    readonly List<(float at,float x,int index,int wave,EnemyRole role,bool elite)> dispatch02=new List<(float,float,int,int,EnemyRole,bool)>();
    void ShearPack(float x,int n,bool elite=false){
        PrimePorts(x,n);
        for(int i=0;i<n;i++){
            var slot=plan.packs[(i+phase02)%plan.packs.Length];
            var role=elite?EnemyRole.Shield:(EnemyRole)System.Enum.Parse(typeof(EnemyRole),slot.role);
            dispatch02.Add((1f+.32f*(i/2),x,i,phase02,role,elite));
        }
    }
    void Release02(float x,int i,int wave,EnemyRole role,bool elite){
            int side=i%2==0?1:-1;
            var e=g.Spawn(role,Exit02(x,side,elite?0:((i/2)%3-1)*1.58f),elite?EliteVariant.Breacher:EliteVariant.None);
            if(e){e.Interrupt(.28f);e.PushFromMelee(Vector3.back*side,9+i%4*2);}
            if(!e)return;
            if(wave==7||wave==8)coolingGroup.Add(e);
            if(wave==0)warm.Add(e);
            DayRig.Dress(e,g,elite);
            e.GetComponent<DayRig>()?.Emerge(side,PortPoint(PortKey(x),side));
            if(wave>=3&&wave<=5)plazaGroup.Add(e);
    }
    string ShearGoal(int n){
        if(zone==3)return "剪切车间 · 决战";
        if(phase02>=3&&phase02<=5)return "冲压广场 · "+(phase02==5?"精英":phase02==3?"第一波":"第二波");
        return Here.x<-186?"卸货台 · 沿箭头向右":Here.x<-138?"剪切主线 · 北侧可维修":Here.x<-94?"冲压广场":Here.x<-46?"双车道 · 避开蒸汽":"整备通道 · 进入决战厅";
    }
    void GuideShear(DemoHudState state){
        if(zone==3)return;
        bool wing=Here.x<-138;
        Vector3 supply=wing?At(-161,21):At(-34,2);
        bool available=wing?!workshopTaken:!aidTaken;
        if(available)state.RadarSupply=supply;
        state.RadarStation=null;
        state.PlantHint="沿主线向右推进，北侧维修支路可回到主线。";
        bool close=available&&(supply-Here).sqrMagnitude<10;
        state.RoutePoint=close?supply:Here.z>15&&wing?At(-149,10):At(Mathf.Min(0,Here.x+12),0);
        state.RouteLabel=close?g.settings.Bindings.Format("按 {Interact} 维修"):phase02>=3&&phase02<=5?"清场解除封锁":"向东推进";
        state.HasRouteMark=true;
    }
    internal void SteamPaint(ShearFX fx){
        if(alarm.gameObject.activeSelf)fx.Mark(alarm.position,alarm.position,3,1,-warning02,1.5f);
        else if(delay02>2 && Here.x>=-94 && Here.x<=-46)fx.Mark(alarm.position,alarm.position,3,1,2.1f-delay02,1.5f);
    }
    void Vent02(float dt){
        if(Here.x< -94||Here.x> -46){alarm.gameObject.SetActive(false);warning02=0;return;}
        if(warning02<=0){
            if((delay02-=dt)>0)return;
            alarm.localPosition=At(Mathf.Clamp(Here.x,-90,-50),Here.z<0?-5:5);
            alarm.gameObject.SetActive(true);warning02=1.5f;return;
        }
        warning02-=dt;if(warning02>0)return;
        delay02=2.1f;var point=alarm.position;alarm.gameObject.SetActive(false);
        DemoEffects.Vent(point,Vector3.up);
        bool In(Vector3 p)=>Mathf.Abs(p.x-point.x)<=3&&Mathf.Abs(p.z-point.z)<=3;
        if(In(Here))g.DamagePlayer(8,point,"高压蒸汽");
        for(int i=g.Enemies.Count-1;i>=0;i--){
            var e=g.Enemies[i];if(e!=null&&!e.Body.IsDead&&In(e.transform.position)&&e.ReceiveHit(40,point).Killed)g.RegisterDeath(e,null);
        }
    }
    void TickShear(float dt){
        if(!g.Playing)return;TickTools(dt);
        foreach(var port in ports.Values)port.Tick(dt,g);
        foreach(var actor in g.Enemies)if(actor&&actor.Body.Role!=EnemyRole.Boss&&!actor.Body.IsDead&&!actor.TryGetComponent<DayRig>(out _))DayRig.Dress(actor,g);
        flash.transform.rotation=Quaternion.Euler(33,time02*84,0);
        time02+=dt;
        for(int i=dispatch02.Count-1;i>=0;i--){
            var next=dispatch02[i];
            next.at-=dt;
            if(next.at>0){dispatch02[i]=next;continue;}
            dispatch02.RemoveAt(i);
            Release02(next.x,next.index,next.wave,next.role,next.elite);
        }
        float x=Here.x;
        if(phase02==0&&x>=-202){phase02++;ShearPack(-184,9);}
        if(phase02==1&&x>=-183){phase02++;ShearPack(-161,12);ShearPack(-148,8);}
        if(phase02==2&&x>=-135){
            phase02=3;g.roguelikeWave=2;
            for(int j=0;j<warm.Count;j++)if(warm[j]&&!warm[j].Body.IsDead){
                warm[j].transform.position=Exit02(-130,j%2==0?1:-1,j%3-1);warm[j].GetComponent<DayRig>()?.Emerge(j%2==0?1:-1,PortPoint(-130,j%2==0?1:-1));plazaGroup.Add(warm[j]);
            }
            nearGate.gameObject.SetActive(true);farGate.gameObject.SetActive(true);g.RefreshYardNavigation();
            ShearPack(-115,16);ShearPack(-104,10);
        }
        if(phase02>=3&&phase02<=5){
            if(dispatch02.Count!=0)return;
            foreach(var e in plazaGroup)if(e!=null&&!e.Body.IsDead)return;
            plazaGroup.Clear();
            if(phase02==3){phase02=4;ShearPack(-130,14);ShearPack(-104,17);}
            else if(phase02==4){phase02=5;ShearPack(-114,1,true);}
            else{phase02=6;g.drafts02|=2;g.Sound.Play("dispatch_launch",.8f);}
        }
        if(phase02>=6&&raise<1){
            raise=Mathf.Min(1,raise+dt);
            foreach(var door in new[]{nearGate,farGate}){
                door.localPosition=new Vector3(door.localPosition.x,-4.7f*raise,0);
                if(raise==1)door.gameObject.SetActive(false);
            }
            if(raise==1)g.RefreshYardNavigation();
        }
        if(phase02==6&&x>=-93){phase02=7;rearSeal.gameObject.SetActive(true);g.RefreshYardNavigation();ShearPack(-76,13);ShearPack(-102,8);}
        if(phase02==7&&x>=-70){phase02=8;purgeLimit=28;ShearPack(-56,12);ShearPack(-82,8);}
        Vent02(dt);
        if(phase02==8&&!purgeDone){
            // The interlock also vents on its own if a straggler cannot reach the lane.
            purgeLimit-=dt;
            int remaining=dispatch02.Count;foreach(var unit in coolingGroup)if(unit&&!unit.Body.IsDead)remaining++;
            if(remaining>8&&purgeLimit>0){
                if(x>-61)g.Note02($"冷却联锁   /   再击毁 {remaining-8} 台   ·   {Mathf.CeilToInt(purgeLimit)}s",.25f);
                return;
            }
            purgeDone=true;rearSeal.gameObject.SetActive(false);g.RefreshYardNavigation();
        }
        if(phase02==8&&x>=-44&&!rearSeal.gameObject.activeSelf){rearSeal.gameObject.SetActive(true);g.RefreshYardNavigation();}
        if(phase02==8&&x>=-38){phase02=9;time02=0;}
        if(phase02==9){
            if(g.jackpot>0||g.drafts02!=0||g.dropActive){time02=0;return;}
            bulkhead.localPosition=At(-22,0)-Vector3.up*4.7f*Mathf.SmoothStep(0,1,time02);
            if(time02>=1){phase02=10;bulkhead.gameObject.SetActive(false);g.RefreshYardNavigation();}
        }
        if(phase02==10&&x>=-19&&g.jackpot<=0&&g.drafts02==0){
            phase02=11;g.roguelikeWave=3;
            foreach(var unit in g.Enemies)if(unit&&!unit.Body.IsDead&&unit.Body.Role!=EnemyRole.Boss){
                unit.Interrupt(2);if(unit.transform.position.x>-23)unit.transform.position=At(-28,0);
            }
            bulkhead.localPosition=At(-22,0);bulkhead.gameObject.SetActive(true);g.RefreshYardNavigation();g.SpawnRoguelikeBoss();
        }
    }
  }
 }
}


