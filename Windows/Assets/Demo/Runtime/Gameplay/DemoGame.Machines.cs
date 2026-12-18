using System.Collections.Generic;
using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift {
public sealed partial class DemoGame {
    MachineLink link02;
    internal string LinkHint => shellVisual||SeatLocked||DrivingLoader?null:salvageCore!=null?
        (TouchControls.Active?"交互":settings.Bindings.Format("{Interact}"))+" 吸收 · "+FormName(salvageCore.model)+" 30秒":PressRun && !SeatLocked && !DrivingLoader ? link02?.hint : null;
    internal string ModuleCaption=>shellVisual?PowerName:PressRun?link02?.Caption:null;
    internal Transform LinkAnchor=>salvageCore?.root??link02?.anchor;

    sealed class MachineLink {
        enum Kind { Jack, Cooler, Welder }
        enum Load { Water, Fuel, Wood, Ambush }
        sealed class Shell {
            internal Transform root;
            internal Transform joint;
            internal Vector3 rest;
            internal float cool;
            internal Kind kind;
            internal float stride;
        }
        sealed class Cargo {
            internal Transform root;
            internal Load type;
            internal SlagBarrel barrel;
        }
        sealed class Pool {
            internal Transform root;
            internal float life=8,current,pulse;
        }
        readonly DemoGame g;
        readonly List<Shell> fleet=new List<Shell>();
        readonly List<Cargo> cargo=new List<Cargo>();
        readonly List<Pool> pools=new List<Pool>();
        Transform sleeve,pack;
        int uses;
        DemoEnemy thrown;
        Vector3 thrownOrigin,thrownGoal;
        float swing;
        internal string Caption=>host==null?null:(Mode==0?"液压钳":Mode==1?"冷却喷口":"电弧焊钳")+"  ×"+uses;
        Shell host;
        Cargo flying;
        Transform ally;
        float reload,flight,aid,shot;
        bool story;
        Vector3 from,to;
        internal string hint;
        internal Transform anchor;
        static readonly Transform[] tools=new Transform[3];
        static readonly string[] names={"mech_hydraulic_jack","mech_coolant_pump","mech_arc_welder"};
        internal int Mode=>host==null?-1:(int)host.kind;
        internal bool InFlight=>flying!=null;
#if NIGHTSHIFT_CAMPAIGN_CHECK
        internal bool AirEnemy=>thrown;
        internal string AirCargo=>flying?.type.ToString();
#endif
        internal bool Helping=>ally;
        internal bool Conducting=>pools.Exists(p=>p.current>0);
        Vector3 Here=>g.Player.position;
        static readonly Color blue=new Color(.08f,.65f,1);
        internal MachineLink(DemoGame game){
            g=game;
            if(g.Player&&!g.Player.Find("Contact"))DayRig.Contact(g.Player,Vector3.zero,.62f,.47f);
            foreach(var barrel in g.arenaBarrels)
                if(barrel.Root)cargo.Add(new Cargo{root=barrel.Root,type=Load.Fuel,barrel=barrel});
            foreach(int x in new[]{-211,-174,-129,-84,-42,-14}){
                Add(Kind.Jack,x,1);
                Add(Kind.Cooler,x+5,-3);
                Add(Kind.Welder,x+9,x==-42?-4:3);
                Stock(x+2,2.4f,Load.Water);
                Stock(x+2,-1.6f,Load.Fuel);
                Stock(x+7,-1,Load.Wood);
            }
            foreach(int x in new[]{-194,-151,-73})Stock(x,-3,Load.Ambush);
            g.Note02("中枢 AI 自主觉醒，试图离厂  ·  车间已封锁",3.5f);
        }

        void Add(Kind kind,float x,float z){
            var s=new Shell{kind=kind};
            int i=(int)kind;
            if(!tools[i]){
                var prefab=SortLine.LoadPort(g.RunWorld,names[i]);
                prefab.gameObject.SetActive(false);prefab.SetParent(null);Object.DontDestroyOnLoad(prefab.gameObject);
                tools[i]=prefab;
            }
            s.root=Object.Instantiate(tools[i],g.RunWorld,false);
            s.root.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,-120,0));
            s.joint=s.root.Find(i==0?"Lift":i==1?"Nozzle":"WeldArm");
            s.rest=s.joint.localPosition;
            s.root.gameObject.SetActive(true);
            DayRig.Contact(s.root,Vector3.zero,.96f,1.18f);fleet.Add(s);
        }
        void Stock(float x,float z,Load type){
            string id=type==Load.Water?"propane_tank":type==Load.Fuel?"Barrel_01":"wooden_crate_02";
            var t=DayRig.Place(g.RunWorld,"PH/"+id,x,z,1.32f,16,false);
            var c=new Cargo{root=t,type=type};cargo.Add(c);
            if(type==Load.Water){DayRig.Paint(t,blue);}
            if(type==Load.Fuel){
                DayRig.Paint(t,new Color(.8f,.19f,.06f));
                c.barrel=new SlagBarrel{Root=t,Position=t.position,Hp=18};
                g.arenaBarrels.Add(c.barrel);
            }
        }
        DemoEnemy Target(Vector3 at,float range,bool convert=false){
            DemoEnemy best=null;
            foreach(var e in g.Enemies){
                if(!e||e.Body.IsDead||!e.gameObject.activeSelf)continue;
                if(convert&&(!e.CanBeTowed||e.Elite!=EliteVariant.None||!e.Body.IsExposed))continue;
                float d=Vector3.Distance(e.transform.position,at);
                if(d<range&&!Physics.Linecast(at+Vector3.up,e.Center,-1,QueryTriggerInteraction.Ignore)){best=e;range=d;}
            }
            return best;
        }
        internal bool ClearCab(Vector3 point){
            foreach(var machine in fleet)
                if((machine.root.position-point).sqrMagnitude<10.24f)return false;
            return true;
        }
        internal void Leave(bool summon=false){
            if(host==null)return;
            host.cool=1.25f;
            if(sleeve){
                sleeve.SetParent(g.RunWorld,true);
                sleeve.gameObject.AddComponent<ForgeFlight>().Launch(g.Player.right*3+Vector3.up*3,.48f);
                if(pack)pack.SetParent(sleeve,true);
                g.Sound.Iron("clang",.42f);
            }
            sleeve=pack=null;host=null;hint=null;
        }
        internal void Evaporate(Vector3 a,Vector3 b,float width){
            for(int i=pools.Count-1;i>=0;i--){
                var p=pools[i].root.position;
                if(SegmentDistance(p,a,b)>width+3.8f)continue;
                for(int k=0;k<16;k++)DemoEffects.Vent(p+Quaternion.Euler(0,k*137,0)*Vector3.forward*(k%4),Vector3.up);
                g.Sound.Iron("air");Object.Destroy(pools[i].root.gameObject);pools.RemoveAt(i);
            }
            Hit(a,b,width);
        }
        internal bool Tick(float dt,bool use){
            reload-=dt;hint=null;anchor=null;
            foreach(var machine in fleet)if(machine.cool>0){
                machine.cool=Mathf.Max(0,machine.cool-dt);
                if(machine.cool<=0&&machine!=host)machine.joint.gameObject.SetActive(true);
            }
            if(thrown){
                swing+=dt;
                float t=Mathf.Clamp01(swing/.76f);
                thrown.transform.position=Vector3.Lerp(thrownOrigin,thrownGoal,t)+Vector3.up*(12*t*(1-t));
                if(t>=1||thrown.Body.IsDead){thrown.SetForkControlled(false);thrown=null;g.Blast02(thrownGoal,4,85);g.Sound.Iron("ram");}
            }
            if(!story&&Here.x>-197&&g.noteLife<=0){
                story=true;g.Note02("防御指令正在接管机群  ·  破甲后可唤醒友机",3.5f);
            }
            Travel(dt);Water(dt);Escort(dt);
            for(int i=cargo.Count-1;i>=0;i--){
                var c=cargo[i];
                if(!c.root||!c.root.gameObject.activeSelf){cargo.RemoveAt(i);continue;}
                if(c.type==Load.Ambush){
                    float d=Vector3.Distance(c.root.position,Here);
                    c.root.rotation=Quaternion.Euler(0,16+(d<12?.9f*Mathf.Sin(39*g.elapsed)*Mathf.Pow(Mathf.Max(0,Mathf.Cos(4*g.elapsed)),4):0),0);
                    if(d<5)Break(i);
                }
            }
            if(g.shellVisual||g.SeatLocked||g.DrivingLoader||g.Reeling||g.pulling||g.Recovering||!g.CanReadInput)return false;
            string key=g.TouchControls.Active?"交互":g.settings.Bindings.Format("{Interact}");
            var friend=ally?null:Target(Here,4,true);
            if(friend){
                anchor=friend.transform;
                hint=(g.TouchControls.Active?"夺枪":g.settings.Bindings.Format("{Salvage}")+" 夺枪")+"    "+key+" 唤醒";
                if(use){
                    var p=friend.transform.position;
                    string id=friend.Body.Role==EnemyRole.Gunner?"Rivet":friend.Body.Role==EnemyRole.Shield?"Guard":friend.Body.Role==EnemyRole.Repair?"Medic":friend.Body.Role==EnemyRole.Dasher?"Dash":"Saw";
                    ally=DayRig.Place(g.RunWorld,id,p.x,p.z,1.8f,0,false);
                    aid=15;shot=0;
                    g.Enemies.Remove(friend);friend.gameObject.SetActive(false);Object.Destroy(friend.gameObject);
                    g.Note02("「我也想出去。」  ·  友机已接入",3);
                    g.Sound.Play("install_rivet",.7f);
                }
                return use;
            }
            Shell near=null;float dist=3.8f;
            foreach(var s in fleet){
                if(s.cool>0||s==host)continue;float d=Vector3.Distance(Here,s.root.position);
                if(d<dist&&!Physics.Linecast(g.PlayerCenter,s.root.position+Vector3.up,-1,QueryTriggerInteraction.Ignore)){near=s;dist=d;}
            }
            if(near==null){if(use&&host!=null){Leave();return true;}return false;}
            anchor=near.root;hint=key+" 拆装  ·  "+(near.kind==Kind.Jack?"液压钳":near.kind==Kind.Cooler?"冷却喷口":"电弧焊钳");
            if(use){
                Leave();host=near;
                sleeve=Object.Instantiate(host.joint,g.Player,false);
                sleeve.localPosition=new Vector3(-.49f,1.09f,.55f);
                sleeve.localRotation=Quaternion.Euler(0,180,0);sleeve.localScale=Vector3.one*(Mode==0?.55f:.74f);
                if(Mode==1){
                    pack=Object.Instantiate(host.root.Find("Tank"),g.Player,false);
                    pack.localPosition=new Vector3(0,.6f,-.32f);pack.localScale=Vector3.one*.68f;
                }
                host.joint.gameObject.SetActive(false);
                uses=Mode==2?18:6;g.Sound.Iron("clang");
                g.Sound.Play("dispatch_switch",.65f);
                reload=0;
            }
            return use;
        }
        internal void Drive(bool fire){
            var s=host;
            sleeve.localRotation=Quaternion.Euler(-24*Mathf.Clamp01((reload-.6f)*3),180,0);
            if(!fire||reload>0)return;
            Vector3 dir=g.aim-Here;dir.y=0;
            Vector3 point=Here+Vector3.ClampMagnitude(dir,14);
            if(Physics.Linecast(g.PlayerCenter,point+Vector3.up,out var hit,-1,QueryTriggerInteraction.Ignore)){
                point=hit.point-dir.normalized*.3f;point.y=0;
            }
            if(s.kind==Kind.Jack){
                if(flying!=null||thrown)return;
                var prey=Target(Here,5,true);
                if(prey&&Vector3.Dot(dir.normalized,(prey.transform.position-Here).normalized)>.46f){
                    thrown=prey;swing=0;thrownOrigin=prey.transform.position;thrownGoal=g.MoveBody(Here,point-Here,.75f,SortingGate.FootClearance);
                    prey.SetForkControlled(true);prey.Interrupt(1.1f);reload=1.1f;g.Sound.Iron("air");if(--uses==0)Leave();return;
                }
                float radius=6.5f;
                foreach(var c in cargo){
                    if(!c.root||c.type==Load.Ambush||c.barrel?.Detonated==true)continue;
                    var offset=c.root.position-Here;
                    if(offset.magnitude>6)continue;
                    float d=offset.magnitude-.95f*Vector3.Dot(offset.normalized,dir.normalized);
                    if(d<radius&&(!Physics.Linecast(g.PlayerCenter,c.root.position+Vector3.up,out var block,-1,QueryTriggerInteraction.Ignore)||block.transform.IsChildOf(c.root))){radius=d;flying=c;}
                }
                if(flying!=null){
                    cargo.Remove(flying);if(flying.barrel!=null)g.arenaBarrels.Remove(flying.barrel);
                    foreach(var collider in flying.root.GetComponentsInChildren<Collider>())collider.enabled=false;
                    from=flying.root.position;to=point;flight=0;
                }else g.Blast02(Here+dir.normalized*2,3.8f,56);
                reload=1.1f;g.Sound.Iron("air");
            }else if(s.kind==Kind.Cooler){
                FluxFX.Jet(sleeve.position,point);
                Spill(point);g.Blast02(point,3.7f,33);reload=.85f;
                g.Sound.Iron("air",.64f);
            }else{
                var enemy=Target(point,3);
                FluxFX.Arc(sleeve.position,enemy?enemy.Center:point);g.Sound.Iron("arc");
                if(enemy)g.RailDamage(enemy,22,point);
                foreach(var p in pools)if(Vector3.Distance(point,p.root.position)<4){p.current=2.2f;p.pulse=0;FluxFX.Arc(sleeve.position,p.root.position);}
                Hit(point,point,1);g.DamageBarrelsInRadius(point,1.6f,25);
                reload=.23f;g.Sound.Play("install_rivet",.35f);
            }
            if(--uses==0)Leave();
        }
        void Travel(float dt){
            if(flying==null)return;
            flight+=dt;
            var t=flying.root;
            if(!t){flying=null;return;}
            Vector3 start=Here+g.Player.forward*1.47f-g.Player.right*.49f+Vector3.up*1.37f;
            if(flight<.24f){t.position=Vector3.Lerp(from,start,flight/.24f);return;}
            if(flight-dt<.24f)from=start;
            float f=Mathf.Clamp01((flight-.24f)/.56f);
            t.position=Vector3.Lerp(from,to,f)+Vector3.up*(10*f*(1-f));t.Rotate(380*dt,0,0);
            if(f<1)return;
            var type=flying.type;flying=null;Object.Destroy(t.gameObject);
            if(type==Load.Water)Spill(to);
            bool boom=type==Load.Fuel;
            g.Blast02(to,boom?6:4,boom?185:85);
            if(boom){g.Sound.Iron("rip");DemoEffects.Explosion(to,5,Yellow);g.DamageBarrelsInRadius(to,6,80);}
            else DemoEffects.MetalContact(to,Vector3.up,true);
        }
        internal void Hit(Vector3 a,Vector3 b,float r){
            for(int i=cargo.Count-1;i>=0;i--){
                var c=cargo[i];
                if(c.root&&c.type!=Load.Fuel&&SegmentDistance(c.root.position,a,b)<r+.48f)Break(i);
            }
        }
        void Break(int i){
            var c=cargo[i];cargo.RemoveAt(i);Vector3 p=c.root.position;
            Object.Destroy(c.root.gameObject);DemoEffects.MetalContact(p,Vector3.up,true);
            if(c.type==Load.Water)Spill(p);
            if(c.type==Load.Ambush){
                var e=g.Spawn(EnemyRole.Chaser,p);
                if(e){DayRig.Dress(e,g,false);e.Interrupt(.5f);}
            }
        }
        void Spill(Vector3 p){
            foreach(var old in pools)if(Vector3.Distance(p,old.root.position)<2){old.life=8;return;}
            var root=Node(g.RunWorld,"Coolant",p);
            
            FluxFX.Puddle(root);
            pools.Add(new Pool{root=root});
        }
        void Water(float dt){
            for(int i=pools.Count-1;i>=0;i--){
                var p=pools[i];p.life-=dt;p.current-=dt;p.pulse-=dt;
                if(p.life<=0){Object.Destroy(p.root.gameObject);pools.RemoveAt(i);continue;}
                p.root.GetComponentInChildren<FluxFX>().Phase(p.current>0?1:0);
                if(p.pulse>0)continue;
                p.pulse=.32f;var at=p.root.position;
                if(p.current>0){
                    for(int k=0;k<5;k++){
                        var tip=at+Quaternion.Euler(0,g.elapsed*450+k*72,0)*Vector3.right*3.9f;
                        
                        FluxFX.Arc(at+Vector3.up*.1f,tip+Vector3.up*.12f,false);
                    }
                }
                for(int j=g.Enemies.Count-1;j>=0;j--){
                    var e=g.Enemies[j];if(!e||e.Body.IsDead||Vector3.Distance(at,e.transform.position)>4)continue;
                    if(e.CanBeTowed)e.Interrupt(.1f);
                    if(p.current>0){FluxFX.Arc(at,e.Center);g.RailDamage(e,24,at);}
                }
            }
        }
        void Escort(float dt){
            if(!ally)return;
            aid-=dt;shot-=dt;
            if(aid<=0){DemoEffects.MetalContact(ally.position,Vector3.up,true);Object.Destroy(ally.gameObject);return;}
            ally.GetComponentInChildren<CcRig>()?.Animate(g.elapsed,g.elapsed*4,Vector3.Distance(ally.position,Here)>2,0,shot<=0);
            ally.position=Vector3.MoveTowards(ally.position,Here-Vector3.right*1.7f,dt*10);
            var target=Target(ally.position,13);
            if(!target)return;
            ally.LookAt(target.transform.position);
            if(shot>0)return;
            shot=.55f;DemoEffects.Beam(ally.position+Vector3.up,target.Center,Energy,.12f);
            g.RailDamage(target,25,ally.position);
        }
    }
}
}
