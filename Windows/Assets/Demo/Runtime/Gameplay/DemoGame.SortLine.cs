using UnityEngine;
using static NightShift.ShiftWorld;
namespace NightShift
{
    public sealed partial class DemoGame
    {
        private SortLine lineA;
        [System.Serializable] internal struct BayRect
        {
            public int x,z,w,d;
            public Vector3 Center => At(x+w*.5f,z+d*.5f);
            public bool Contains(float a,float b) => a>=x && a<x+w && b>=z && b<z+d;
        }
        [System.Serializable] internal struct BayPin
        {
            public int x,z;
            public string role;
            public Vector3 Point => At(x,z);
        }
        [System.Serializable] internal sealed class SortingPlan
        {
            public BayRect[] rooms;
            public int split;
            public string theme;
            public BayPin start,work,ox;
            public BayPin[] packs;
            public bool Inside(float x,float z)
            {
                foreach(var r in rooms) if(r.Contains(x,z))return true;
                return false;
            }
        }
        private sealed partial class SortLine
        {
            readonly DemoGame g;
            readonly Transform root;
            internal readonly SortingPlan plan;
            readonly Transform[] shutters=new Transform[2];
            readonly BayRect[] links=new BayRect[2];
            readonly Color mint=new Color(.12f,.98f,.86f);
            internal bool opening, serviced;
            bool first=true;
            float impactLock;
            Transform serviceBeacon;
            readonly DepotMotion motion;
            int stage=>g.roguelikeStageNumber;
            int split=>stage==1?6:plan.split;
            int zone=>g.roguelikeWave;
            Vector3 Here=>g.Player.position;
            internal SortLine(DemoGame game)
            {
                g=game;
                root=Node(g.RunWorld,"Parcel line A",Vector3.zero);
                g.megaHallRoot=root.gameObject;
                g.megaHallActive=true;
                plan=JsonUtility.FromJson<SortingPlan>(Resources.Load<TextAsset>(ParcelDepot.Folder(stage)+"Plan").text);
                if(stage==2){BuildShear();return;}
                g.Player.position=plan.start.Point;
                if(Pilot(stage)){InitRooms();return;}
                links[0]=plan.rooms[1];links[1]=plan.rooms[4];
                BuildShell();
                motion=ParcelDepot.Mount(root,stage);
                for(int i=0;i<2;i++){
                    var p=links[i].Center;
                    shutters[i]=Node(root,"Interlock "+i,p);
                    var wall=shutters[i].gameObject.AddComponent<BoxCollider>();
                    wall.size=new Vector3(.38f,4,links[i].d+.12f);
                    wall.center=Vector3.up;
                    Block(shutters[i],"Stop",new Vector3(0,.58f,0),new Vector3(.38f,1.16f,links[i].d),Steel);
                    for(int j=0;j<links[i].d;j++)
                        Block(shutters[i],"Locked",new Vector3(0,1.2f,j-links[i].d*.5f+.5f),new Vector3(.4f,.1f,.69f),new Color(1,.33f,.06f),true);
                }
                serviceBeacon=Node(root,"Service",plan.work.Point+Vector3.up*.055f);
                Block(serviceBeacon,"Plus",Vector3.zero,new Vector3(1.27f,.024f,.28f),mint,true);
                Block(serviceBeacon,"Cross",Vector3.up*.006f,new Vector3(.28f,.024f,1.27f),mint,true);
            }
            void BuildShell()
            {
                foreach(var r in plan.rooms)
                {
                    for(int k=0;k<4;k++){
                        bool side=k<2;
                        Vector3 along=side?Vector3.forward:Vector3.right;
                        Vector3 outward=(side?Vector3.right:Vector3.forward)*(k%2==0?1:-1);
                        int n=side?r.d:r.w;
                        Vector3 a=r.Center+outward*(side?r.w:r.d)*.5f-along*n*.5f;
                        int start=0;
                        for(int j=0;j<=n;j++){
                            var q=a+outward*.2f+along*(j+.5f);
                            if(j<n && !plan.Inside(q.x,q.z))continue;
                            if(j>start){
                                var p=a+outward*.25f+along*((j+start)*.5f);
                                var v=along*(j-start+.02f)+(side?Vector3.right:Vector3.forward)*.5f;
                                var c=Node(root,"Boundary",p).gameObject.AddComponent<BoxCollider>();
                                c.center=Vector3.up; c.size=v+Vector3.up*5;

                            }
                            start=j+1;
                        }
                    }
                }
            }
            internal void Pack(int from,int end)
            {
                if(stage==2){
                    if(steelArena){
                        phase02=10;raise=1;
                        bulkhead.gameObject.SetActive(false);
                        rearSeal.gameObject.SetActive(true);
                        g.Player.position=At(-12,-4);
                        g.RefreshYardNavigation();
                    }else ShearPack(-202,5);
                    return;
                }
                if(route!=null){Populate();return;}
                for(int i=from;i<end;i++){
                    var p=plan.packs[i];
                    var role=(EnemyRole)System.Enum.Parse(typeof(EnemyRole),p.role);
                    var e=g.Spawn(role,p.Point);
                    if(e!=null)e.Interrupt(.45f+(i%3)*.13f);
                }
            }
            internal bool Service()
            {
                if(stage==2)return UseShear();
                if(route!=null && !Supply)return false;
                if(zone!=2 || serviced || (Here-plan.work.Point).sqrMagnitude>6.25f)return false;
                serviced=true;
                serviceBeacon.gameObject.SetActive(false);
                g.health=Mathf.Min(100,g.health+30);
                g.Heat.Recover(g.Heat.Capacity);
                g.AwardFloorDraft();
                g.Sound.Play("install_rivet",.85f);
                g.BattleNote("维修完成 · 获得额外改装");
                return true;
            }
            internal void Mark(DemoHudState state,bool mobile)
            {
                if(stage==2){GuideShear(state);return;}
                if(route!=null){Directions(state);return;}
                if(zone>2)return;
                state.RadarStation=null;
                state.PlantHint="清场后沿白箭头穿过闸口，蓝绿色支路通往维修间。";
                if(zone==2&&!serviced){
                    state.RadarSupply=plan.work.Point;
                    if((Here-plan.work.Point).sqrMagnitude<25){
                        state.RoutePoint=plan.work.Point;
                        state.RouteLabel=(Here-plan.work.Point).sqrMagnitude<=6.25f?
                            (mobile?"点交互":g.settings.Bindings.Format("按 {Interact}"))+" 维修 + 改装":"维修间";
                        state.HasRouteMark=true;
                        return;
                    }
                }
                if(!opening)return;
                var link=links[zone-1];
                state.RadarStation=state.RoutePoint=link.Center+Vector3.right*(Here.x<link.x?0:link.w*.5f+2.5f);
                state.RouteLabel=stage==1?(zone==1?"前往分拣线":"进入装运区"):(zone==1?"前往作业区":"进入"+plan.theme);
                state.HasRouteMark=true;
            }
            internal string Goal(int n)=>stage==2?ShearGoal(n):route!=null?RoomLabel(n):stage>1?$"{stage:00}  {plan.theme}  ·  "+(opening?(zone==1?"通过前闸":"前往首领区"):(zone==1?"入场":"作业区")+$"  ·  剩 {n} 台"):opening?(zone==1?"A1  闸门已开 · 前往分拣线":"A2  闸门已开 · 进入装运区"):
                (zone==1?"A1  卸货口":"A2  分拣线")+"  ·  剩 "+n+" 台";
            internal void Step(float dt)
            {
                if(stage==2){TickShear(dt);return;}
                if(route!=null){Advance(dt);return;}
                motion.Step(g.elapsed);
                if(stage==1 && zone==3 && g.roguelikeStageBoss!=null && g.FactoryCharging && g.elapsed>=impactLock)
                {
                    Vector3 p=g.roguelikeStageBoss.transform.position;
                    if(Mathf.Abs(p.z)>8.2f||p.x>11.2f||p.x< -9.2f){
                        impactLock=g.elapsed+5;
                        g.OpenFactoryWeakness(2.2f);
                        DemoEffects.PressStrike(p,2.45f,true);
                        g.Sound.Play("ram_contact",.9f);
                    }
                }
                if(zone>2 || !g.Playing)return;
                if(!opening){
                    foreach(var e in g.Enemies)if(e!=null&&!e.Body.IsDead)return;
                    if((g.roguelikeWaveDelay+=dt)<.48f)return;
                    g.roguelikeWaveDelay=0;
                    if(first){first=false;Pack(1,split);return;}
                    opening=true;
                    shutters[zone-1].gameObject.SetActive(false);
                    g.RefreshYardNavigation();
                    g.Sound.Play("dispatch_launch",.76f);
                }
                int index=zone-1;
                var link=links[index];
                if(Here.x<link.x+link.w+1.1f || g.dropActive || g.CraneInFlight || g.floorDraftPending || g.hasActiveDraft || g.CraneAiming || g.pulling || g.Reeling)return;
                // Reclose at the inner lip, after the entire loader clears the throat.
                shutters[index].localPosition=link.Center+Vector3.right*(link.w*.5f-.32f);
                shutters[index].gameObject.SetActive(true);
                g.RefreshYardNavigation();
                opening=false;
                if(++g.roguelikeWave==2)Pack(split,plan.packs.Length);
                else g.SpawnRoguelikeBoss();
            }
        }
    }
}
