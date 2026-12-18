using UnityEngine;
using System.Collections.Generic;
using static NightShift.ShiftWorld;
namespace NightShift {
public sealed partial class DemoGame {
    internal void Break02(DemoEnemy e){
        freezeUntil=Mathf.Max(freezeUntil,Time.unscaledTime+.05f);
        if(!PressRun)return;
        Sound.Iron("fracture");DemoEffects.ArmorBreak(e.Center,Vector3.up);
        SalvageBurst(e.Center,3);
        
    }
    void Arc02(DemoEnemy e,float dmg){
        DemoEnemy a=null,b=null;
        float first=81,second=81;
        foreach(var t in Enemies){
            if(!t||t==e||t.Body.IsDead)continue;
            float d=(t.Center-e.Center).sqrMagnitude;
            if(d<first){second=first;b=a;first=d;a=t;}
            else if(d<second){second=d;b=t;}
        }
        void Arc(DemoEnemy t){
            if(!t)return;
            FluxFX.Arc(e.Center,t.Center);
            RailDamage(t,dmg*.72f,e.Center);
        }
        Arc(a);Arc(b);
    }
    void Blast02(Vector3 p,float radius,float dmg){
        FluxFX.Wave(p,radius);
        for(int i=Enemies.Count-1;i>=0;i--){
            var e=Enemies[i];if(e&&!e.Body.IsDead&&(e.Center-p).sqrMagnitude<radius*radius)RailDamage(e,dmg,p);
        }
    }
    int pickupPitch;
    void SalvageBurst(Vector3 p,int count){
        if(!RunWorld||!Player)return;
        for(int j=0;j<count;j++){
            float a=j*2.4f;
            var piece=Block(RunWorld,"Rivet",p,new Vector3(.1f,.08f,.24f),j%2==0?Yellow:Energy,true);
            piece.gameObject.AddComponent<PressShard>().Init(Player,new Vector3(Mathf.Cos(a),1.4f,Mathf.Sin(a))*(count>10?8:2),j*.009f);
        }
        if(count!=3){seized+=count;Sound.PlayContact("install_rivet",Player.position,.23f,.9f+.06f*(pickupPitch++%8));}
    }
    private sealed partial class SortLine {
        sealed class Tool {
            internal Vector3 p;
            internal Transform target,blade;
            internal float reset;
            internal bool fired, caught;
        }
        readonly List<Tool> tools=new List<Tool>();
        readonly List<Transform> pillars=new List<Transform>(),cases=new List<Transform>();
        readonly List<DemoEnemy> warm=new List<DemoEnemy>();
        bool paid;
        Transform bonus;
        void Pillar02(float x,float z){
            var column=Block(root,"Shear support",At(x,z)+Vector3.up*2.2f,new Vector3(2.21f,4.4f,2.21f),new Color(.19f,.24f,.3f));
            column.gameObject.AddComponent<BoxCollider>();pillars.Add(column);
            for(int j=0;j<2;j++)Block(column,"Brace",Vector3.up*(j*.64f-.36f),new Vector3(1.05f,.04f,1.05f),Yellow);
        }
        internal void BreakPillars(Vector3 a,Vector3 b){
            a.y=b.y=0;
            foreach(var shaft in pillars)if(shaft&&shaft.gameObject.activeSelf){
                var p=shaft.position;p.y=0;
                if(SegmentDistance(p,a,b)>2.85f)continue;
                shaft.gameObject.SetActive(false);g.damaged++;g.RefreshYardNavigation();
                DemoEffects.ArmorBreak(p+Vector3.up,Vector3.up);g.SalvageBurst(p,8);
                g.Sound.Play("crane_hit",.85f);
            }
        }
        void Tools02(){
            foreach(int x in new[]{-163,-116,-67,0}){
                var p=At(x,0);
                var valve=Node(root,"High pressure",p+new Vector3(0,.85f,-3.6f));
                Part(valve,"Spindle",PrimitiveType.Cylinder,Vector3.down*.43f,new Vector3(.42f,.45f,.42f),new Color(.2f,.23f,.25f));
                for(int j=0;j<10;j++){
                    var q=Quaternion.Euler(0,0,j*36);
                    Block(valve,"Handwheel",q*Vector3.up*.56f,new Vector3(.39f,.13f,.16f),Yellow,true).localRotation=q;
                    if(j%2==0)Block(valve,"Spoke",q*Vector3.up*.26f,new Vector3(.09f,.57f,.12f),Yellow).localRotation=q;
                }
                foreach(int side in new[]{-1,1}){
                    Block(root,"Strike zone",p+At(0,side*2.32f)+Vector3.up*.042f,new Vector3(6,.02f,.095f),Yellow);
                    Block(root,"Strike zone",p+At(3*side,0)+Vector3.up*.042f,new Vector3(.095f,.02f,4.7f),Yellow);
                }
                var blade=Approach.Fit("ForgeHammerHead",root,p,6,2.2f);
                blade.gameObject.SetActive(false);
                tools.Add(new Tool{p=p,target=valve,blade=blade});
            }
            foreach(int x in new[]{-192,-158,-108,-81,-57})cases.Add(DayRig.Place(root,"PH/wooden_crate_01",x,4,1.4f,27,false));
            bonus=DayRig.Place(root,"PH/metal_tool_chest",-33,1,1.9f,180,false);
            Block(bonus,"Overload",Vector3.up*1.25f,new Vector3(.8f,.1f,.1f),Yellow,true);
        }
        internal void SliceCases(Vector3 a,Vector3 b){
            foreach(var box in cases)if(box&&box.gameObject.activeSelf&&SegmentDistance(box.position,a,b)<2){
                box.gameObject.SetActive(false);g.damaged++;DemoEffects.ArmorBreak(box.position+Vector3.up,Vector3.up);
            }
        }
        internal void Trigger02(Vector3 a,Vector3 b,float r){
            a.y=b.y=0;
            g.link02?.Hit(a,b,r);
            bool Hit(Transform t){var p=t.position;p.y=0;return SegmentDistance(p,a,b)<=r;}
            foreach(var tool in tools)if(tool.reset<=0&&tool.target.gameObject.activeSelf&&Hit(tool.target)){
                tool.reset=6;tool.fired=false;
                tool.caught=tool.p.x==0&&Within(tool.p,g.roguelikeStageBoss);tool.target.gameObject.SetActive(false);
                g.Sound.Play("ram_windup",.65f);
            }
            foreach(var box in cases)if(box&&box.gameObject.activeSelf&&Hit(box)){
                box.gameObject.SetActive(false);g.damaged++;g.SalvageBurst(box.position,5);DemoEffects.ArmorBreak(box.position,Vector3.up);
            }
            if(bonus&&bonus.gameObject.activeSelf&&phase02>=8&&phase02<11&&Here.x<-24&&Hit(bonus)){
                bonus.gameObject.SetActive(false);g.jackpot=12;if(phase02>=9){phase02=9;bulkhead.gameObject.SetActive(true);bulkhead.localPosition=At(-22,0);g.RefreshYardNavigation();}ShearPack(-29,7);
            }
        }
        static bool Within(Vector3 p,DemoEnemy e){
            if(!e||e.Body.IsDead)return false;
            var d=e.transform.position-p;
            return Mathf.Abs(d.x)<=3.6f&&Mathf.Abs(d.z)<=3;
        }
        void Strike(Tool t){
            var p=t.p;
            g.Sound.Play("crane_hit",1);WorkshopVfx.PlayForkliftTouchdown(p,4,true);
            g.cameraShake=1.35f;
            for(int j=g.Enemies.Count-1;j>=0;j--){
                var e=g.Enemies[j];if(!e||e.Body.IsDead)continue;
                if(!Within(p,e)&&!(e==g.roguelikeStageBoss&&t.caught))continue;
                if(e.Body.Role==EnemyRole.Boss){
                    if(g.steelPhase!=2||g.steelLock>0)continue;
                    e.transform.position=p;g.OpenFactoryWeakness(4);g.exposed02=4;g.AddForkliftCharge(1f);g.Note02("核心裸露  200%   /   T 叉车冲撞",4);continue;
                }
                var hit=e.PressCrush();
                DemoEffects.ArmorBreak(e.Center,Vector3.up);
                if(hit.Killed)g.RegisterDeath(e,null);else e.Interrupt(1);
                g.executed++;g.Note02("压床处决  ·  叉车充能 +35%");
                g.AddForkliftCharge(.35f);g.freezeUntil=Time.unscaledTime+.08f;
            }
        }
        void TickTools(float dt){
            if(!paid&&!dispatch02.Exists(d=>d.wave==0)&&warm.Count>0&&warm.TrueForAll(e=>!e||e.Body.IsDead)){paid=true;g.drafts02|=1;}
            if(g.DrivingLoader)Trigger02(Here,Here,2);
            if(g.jackpot>0){
                int wave=Mathf.CeilToInt(g.jackpot/4);g.jackpot=Mathf.Max(0,g.jackpot-dt);
                if(g.jackpot<=0)g.drafts02|=4;
                else if(wave>Mathf.CeilToInt(g.jackpot/4))ShearPack(wave==3?-40:-28,9);
            }else if(bonus&&bonus.gameObject.activeSelf&&Here.x>-44&&Here.x<-25)g.Note02("射击超载拆解箱   /   坚守 12 秒",.3f);
            foreach(var t in tools){
                t.reset=Mathf.Max(0,t.reset-dt);
                bool ready=t.p.x!=0||g.steelPhase==2&&g.steelLock<=0;
                t.target.gameObject.SetActive(ready&&t.reset<=0);
                float age=6-t.reset;
                if(age<=.3f&&t.p.x==0&&Within(t.p,g.roguelikeStageBoss))t.caught=true;
                if(age>=.25f&&!t.fired&&t.reset>0){t.fired=true;Strike(t);}
                bool down=t.p.x==0&&g.exposed02>0;
                t.blade.gameObject.SetActive(age<.75f||down);
                if(t.blade.gameObject.activeSelf)t.blade.localPosition=t.p+Vector3.up*(down?1.4f:6*(1-Mathf.SmoothStep(0,1,age*4)+Mathf.SmoothStep(0,1,(age-.35f)/.4f)));
            }
        }
    }
}
internal sealed class PressShard:MonoBehaviour {
    Vector3 start,lift;float age;Transform target;
    internal void Init(Transform t,Vector3 v,float delay){start=transform.position;lift=v;target=t;age=-delay;}
    void Update(){
        if(!target){Destroy(gameObject);return;}
        age+=Time.unscaledDeltaTime;
        float t=Mathf.Clamp01(age/.77f);
        transform.position=Vector3.Lerp(start,target.position+Vector3.up,t*t*t)+lift*(4*t*(1-t));
        transform.Rotate(530*Time.unscaledDeltaTime,0,320*Time.unscaledDeltaTime);
        if(t>=1)Destroy(gameObject);
    }
}
}
