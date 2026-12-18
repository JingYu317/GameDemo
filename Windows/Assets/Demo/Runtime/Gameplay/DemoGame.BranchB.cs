using UnityEngine;
using static NightShift.ShiftWorld;
namespace NightShift {
public sealed partial class DemoGame {
 private sealed partial class SortLine {
    [System.Serializable] internal struct Solid { public float x,z,w,d; }
    [System.Serializable] internal class Room { public int width,depth,shape; public string doors; public Solid[] walls; }
    [System.Serializable] internal class Pool { public Room[] nodes; }
    internal static bool Pilot(int s)=>s==2||s==11||s==30;
    internal Pool route;
    internal int index,kind;
    internal Room Current=>route.nodes[index];
    internal string NextDoors=>index+1<route.nodes.Length?route.nodes[index+1].doors:"";
    internal float Edge=>Current.width*.5f;
    internal float GateZ(int i)=>NextDoors.Length==1?0:i==0?7:-7;
    bool Supply=>kind==3||kind==5;
    Transform roomRoot,warning,rotor,smoke;
    Transform[,] leaves=new Transform[2,2];
    GameObject[] ready=new GameObject[2];
    float slide,clock,hazard;
    
    Vector3 target;
    static readonly string[] labels={"装卸平台","作业区","高压区","维修站","精英区","整备室","决战厅"};
    static readonly Color amberB=new Color(1,.44f,.04f),redB=new Color(1,.048f,.016f),greenB=new Color(.08f,1,.28f);
    void InitRooms(){
        route=JsonUtility.FromJson<Pool>(Resources.Load<TextAsset>("NightShift/BranchB/"+stage.ToString("00")).text);
        BuildRoom();
    }
    BoxCollider[] stops=new BoxCollider[2];
    void Passage(){
        float h=Current.depth/2;
        BoxCollider Wall(float x,float z,float w,float d){
            var c=Node(roomRoot,"Gate stop",At(x,z)).gameObject.AddComponent<BoxCollider>();
            c.size=new Vector3(w,5,d);return c;
        }
        if(NextDoors.Length==0){Wall(Edge+.42f,0,.84f,2*h);return;}
        float limit=NextDoors.Length==1?3.6f:10.6f;
        for(int j=-1;j<=1;j+=2)Wall(Edge+2.45f,j*(h+limit)/2,5,h-limit);
        if(NextDoors.Length==2)Wall(Edge+2.45f,0,5,6.8f);
        Wall(Edge+4.9f,0,.6f,2*h);
        for(int i=0;i<NextDoors.Length;i++)stops[i]=Wall(Edge,GateZ(i),.86f,7.24f);
    }
    void Supplies(){
        g.arenaBarrels.Clear();
        foreach(var drop in g.coreDrops)if(drop.Root)Object.Destroy(drop.Root.gameObject);
        g.coreDrops.Clear();
        if(kind==5)return;
        if(Current.shape==4)g.PlaceCore(At(-Edge+11,Current.depth/2-3),2,false);
        for(int j=-1;j<=1;j+=2){
            var pt=At(4*j,7*j);
            var tank=Node(roomRoot,"Volatile",pt);
            Part(tank,"Oil",PrimitiveType.Cylinder,Vector3.up*.68f,new Vector3(.96f,.67f,.96f),new Color(.74f,.11f,.032f));
            foreach(float y in new[]{.14f,.54f,.85f,1.26f})
                Part(tank,"Band",PrimitiveType.Cylinder,Vector3.up*y,new Vector3(1,.044f,1),amberB,true);
            g.arenaBarrels.Add(new SlagBarrel{Root=tank,Position=pt,Hp=18f});
        }
    }
    void BuildRoom(){
        if(roomRoot!=null){roomRoot.gameObject.SetActive(false);Object.Destroy(roomRoot.gameObject);}
        roomRoot=Node(root,"BAY "+(index+1),Vector3.zero);
        var r=Current;
        plan.rooms=new[]{new BayRect{x=-r.width/2,z=-r.depth/2,w=r.width,d=r.depth}};
        plan.work=new BayPin{x=-9,z=-5};
        plan.start=new BayPin{x=-r.width/2+3,z=0};
        ParcelDepot.Mount(roomRoot,stage,$"NightShift/BranchB/{stage:00}_{index+1:00}/");
        foreach(var a in r.walls){
            var c=Node(roomRoot,"Solid",At(a.x,a.z)).gameObject.AddComponent<BoxCollider>();
            c.center=Vector3.up;c.size=new Vector3(a.w,4,a.d);
        }
        Passage();Supplies();
        g.Player.position=plan.start.Point;
        g.roguelikeWave=kind==6?3:index==0?1:2;
        serviced=opening=false;slide=clock=0;hazard=3;
        for(int i=0;i<NextDoors.Length;i++)Gate(i,NextDoors[i]-'0');
        if(Supply){
            serviceBeacon=Node(roomRoot,"Supply",plan.work.Point);
            Block(serviceBeacon,"Terminal",new Vector3(0,.55f,1.6f),new Vector3(1.95f,1.1f,.8f),Steel);
            Block(serviceBeacon,"Screen",new Vector3(0,1.2f,1.6f),new Vector3(1.67f,.12f,.65f),mint,true);
            for(int j=0;j<2;j++)Block(serviceBeacon,"Aid",Vector3.up*.08f,new Vector3(.39f,.06f,2),mint,true).localRotation=Quaternion.Euler(0,90*j,0);
        }
        rotor=Node(roomRoot,"Beacon",At(-6,r.depth/2-1)+Vector3.up*2);
        Block(rotor,"Sweep",Vector3.zero,new Vector3(1.3f,.21f,.23f),amberB,true);
        smoke=Node(roomRoot,"Vent",At(1,r.depth/2-3));
        for(int j=0;j<12;j++)Part(smoke,"Sparks",PrimitiveType.Sphere,new Vector3(Mathf.Sin(j*4),j*.18f,Mathf.Cos(j)),Vector3.one*.064f,stage==11?mint:amberB,true);
        warning=Node(roomRoot,"Forecast",Vector3.zero);
        for(int j=0;j<4;j++){
            var side=Node(warning,"Edge",Vector3.zero);
            side.localRotation=Quaternion.Euler(0,90*j,0);
            Block(side,"Danger",new Vector3(0,.085f,3),new Vector3(6.1f,.06f,.14f),redB,true);
        }
        warning.gameObject.SetActive(false);
        if(kind==6){
            g.approach=Approach.Create(g,stage);
            if(g.approach==null)g.works=new FactoryWorks(g,stage);
        }
        Physics.SyncTransforms();g.RefreshYardNavigation();
    }
    void Gate(int i,int type){
        float z=GateZ(i);
        var frame=Node(roomRoot,"Airlock",At(Edge,z));
        for(int j=0;j<2;j++){
            int s=j*2-1;
            var door=leaves[i,j]=Node(frame,"Leaf",At(0,s*1.86f));
            Block(door,"Armour",Vector3.up*1.27f,new Vector3(.75f,2.54f,3.71f),Steel);
            for(int l=0;l<4;l++)Block(door,"Rib",new Vector3(-.41f,1.3f,l-.5f*3),new Vector3(.18f,2.29f,.19f),Rubber);
            Block(door,"Lock",new Vector3(-.46f,1.37f,-s*1.63f),new Vector3(.1f,2.22f,.16f),redB,true);
        }
        ready[i]=Block(frame,"Unlocked",new Vector3(-.55f,.11f,0),new Vector3(.29f,.13f,7.29f),greenB,true).gameObject;
        ready[i].SetActive(false);
        var pad=Node(frame,"Projector",new Vector3(-3,.067f,0));
        Color color=type==2?redB:type==3||type==5?mint:type==4||type==6?amberB:Ivory;
        void line(float x,float y,float w,float h,float angle=0){
            Block(pad,"Glyph",At(x,y),new Vector3(w,.035f,h),color,true).localRotation=Quaternion.Euler(0,angle,0);
        }
        if(type==2){
            line(0,-1,2.8f,.19f);line(-.7f,.19f,2.83f,.19f,-60);line(.7f,.19f,2.83f,.19f,60);
            line(0,.24f,.2f,.87f);line(0,-.59f,.21f,.24f);
        }else if(type==1){
            for(int q=0;q<8;q++){float t=q*Mathf.PI/4;line(Mathf.Cos(t),Mathf.Sin(t),.68f,.46f,-45*q);}
            for(int q=0;q<12;q++){float t=q*Mathf.PI/6;line(.69f*Mathf.Cos(t),.69f*Mathf.Sin(t),.29f,.48f,-30*q);}
        }else for(int j=-1;j<=1;j+=2){
            line(0,0,.25f,3,j*45);
            if(type==3||type==5){line(j*.94f,.94f,.91f,.26f,j*45);line(j*1.29f,.96f,.25f,.62f);line(j*.96f,1.29f,.62f,.25f);}
            else line(-j*.65f,-.65f,1.04f,.23f,j*45);
        }
    }
    void Populate(){
        if(kind==5)return;
        if(kind==6){g.SpawnRoguelikeBoss();return;}
        int count=kind==0?4:kind==3?5:index<4?8:12;
        for(int i=0;i<count;i++){
            var slot=plan.packs[(i+index)%plan.packs.Length];
            var role=(EnemyRole)System.Enum.Parse(typeof(EnemyRole),slot.role);
            var pt=At(5.9f+(i/4)*3.18f,new float[]{-8,8,-4,4}[i%4]);
            
            g.Spawn(role,pt,kind==4&&i<2?(i==0?EliteVariant.Breacher:EliteVariant.Capacitor):EliteVariant.None);
        }
    }
    string RoomLabel(int n)=>$"{plan.theme}  {index+1:00}/{route.nodes.Length} · "+(opening?(NextDoors.Length==2?"选择绿灯出口":"通过绿灯门"):labels[kind]+" · "+n);
    void Directions(DemoHudState state){
        if(kind==6)return;
        state.RadarStation=null;
        state.PlantHint="齿轮 战斗　红三角 机关　扳手 维修　双刀 精英";
        if(Supply&&!serviced){
            state.RadarSupply=plan.work.Point;
            state.RoutePoint=plan.work.Point;
            state.RouteLabel=(Here-plan.work.Point).sqrMagnitude<6.25f?g.settings.Bindings.Format("按 {Interact} 补给"):"维修终端";
            state.HasRouteMark=true;return;
        }
        if(!opening)return;
        int i=NextDoors.Length==2&&Here.z<0?1:0;
        state.RoutePoint=At(Edge+2,GateZ(i));state.HasRouteMark=true;
        state.RouteLabel=NextDoors.Length==2?"北 "+labels[NextDoors[0]-48]+" / 南 "+labels[NextDoors[1]-48]:labels[NextDoors[0]-48];
    }
    void Trap(float dt){
        hazard-=dt;
        if(hazard<=1.5f&&!warning.gameObject.activeSelf){
            target=Here;warning.localPosition=target;warning.gameObject.SetActive(true);
        }
        if(hazard>0)return;
        warning.gameObject.SetActive(false);
        hazard=kind==2?4.5f:7;
        DemoEffects.PressStrike(target,3,true);
        bool In(Vector3 v)=>Mathf.Abs(v.x-target.x)<=3&&Mathf.Abs(v.z-target.z)<=3;
        if(In(Here))g.DamagePlayer(8,target,"车间过载");
        for(int i=g.Enemies.Count-1;i>=0;i--){
            var e=g.Enemies[i];
            if(e!=null&&!e.Body.IsDead&&In(e.transform.position)&&e.ReceiveHit(40,target).Killed)g.RegisterDeath(e,null);
        }
    }
    void Advance(float dt){
        if(!g.Playing)return;
        clock+=dt;rotor.Rotate(0,dt*155,0);
        smoke.localPosition=new Vector3(1+.4f*Mathf.Sin(clock*3),Mathf.Repeat(clock,2),Current.depth/2-3);
        smoke.Rotate(0,dt*77,0);
        if(kind==6)return;
        if(!opening){
            foreach(var e in g.Enemies)if(e!=null&&!e.Body.IsDead){
                if(kind==2||kind==4)Trap(dt);return;
            }
            warning.gameObject.SetActive(false);
            if(g.hasActiveDraft||g.floorDraftPending)return;
            opening=true;
            foreach(var o in ready)if(o)o.SetActive(true);
            g.Sound.Play("dispatch_launch",.76f);
            if(kind==4||kind==2)g.AwardFloorDraft();
            if(kind==4)g.PlaceCore(Here+Vector3.right,2,false);
        }
        slide=Mathf.Min(1,slide+dt*1.45f);
        for(int i=0;i<NextDoors.Length;i++)for(int j=0;j<2;j++)
            leaves[i,j].localPosition=At(0,(2*j-1)*(1.86f+3.82f*Mathf.SmoothStep(0,1,slide)));
        if(slide>=1&&stops[0].enabled){for(int i=0;i<NextDoors.Length;i++)stops[i].enabled=false;Physics.SyncTransforms();g.RefreshYardNavigation();}
        if(slide<1||Here.x<Edge+1.85f||g.dropActive||g.CraneInFlight||g.floorDraftPending||g.hasActiveDraft||g.CraneAiming||g.pulling||g.Reeling)return;
        for(int i=0;i<NextDoors.Length;i++)if(Mathf.Abs(Here.z-GateZ(i))<3.57f){
            kind=NextDoors[i]-48;index++;BuildRoom();Populate();g.PlaceCombatCamera();return;
        }
    }
 }
}
}
