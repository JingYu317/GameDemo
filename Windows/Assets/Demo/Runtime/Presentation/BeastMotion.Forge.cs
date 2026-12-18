using UnityEngine;
namespace NightShift {
 internal sealed partial class BeastMotion {
    Transform pelvis,thorax,tail,eye,vent;
    readonly Transform[] tips=new Transform[2];
    Vector3 hipRest,prevBody;
    int action02,stage02;
    float gate02,clock02,first02,step02,air02,twist02,spin02;
    ShearFX foundry;
    sealed class Leg {
        internal Transform hip,knee,foot;
        internal Vector3 rest,anchor;
        internal float a,b;
        internal bool swing;
    }
    readonly Leg[] paws=new Leg[4];
    internal bool ForgeMounted=>pelvis!=null;
    internal Vector3 Vent02=>vent?vent.position:transform.position;
    internal Vector3 Optic02=>eye?eye.position:transform.position;
    internal void MountForge(Transform[] parts){
        Transform Find(string n)=>System.Array.Find(parts,t=>t.name==n);
        pelvis=Find("Root_Pelvis");thorax=Find("Thorax_Torso");tail=Find("Abdomen_Segmented");
        hipRest=pelvis.localPosition;prevBody=transform.position;
        vent=ShiftWorld.Node(tail,"Abdomen_Vents",new Vector3(0,.32f,-2.14f));
        eye=ShiftWorld.Node(Head,"Head_Optic",new Vector3(0,.34f,.6f));
        foreach(int s in new[]{-1,1}){
            string key=s<0?"L":"R";
            tips[s<0?0:1]=ShiftWorld.Node(Find("Blade_"+key),"Scythe_Tip_"+key,new Vector3(.312f*s,-1.51f,.736f));
        }
        string[] names={"FL","BR","FR","BL"};
        for(int i=0;i<4;i++){
            var n=names[i];var l=paws[i]=new Leg{hip=Find("Thigh_"+n),knee=Find("Shin_"+n),foot=Find("Foot_"+n)};
            l.a=l.knee.localPosition.magnitude;l.b=l.foot.localPosition.magnitude;
            l.rest=transform.InverseTransformPoint(l.foot.position);
            l.anchor=l.foot.position;
        }
    }
    internal void DriveForge(ShearFX fx,int skill,int stage,float gate,float clock,float first){
        foundry=fx;action02=skill;stage02=stage;gate02=gate;clock02=clock;first02=first;
    }
    static float Out02(float x){x=1-Mathf.Clamp01(x);return 1-x*x*x;}
    void PoseForge(float dt){
        transform.SetLocalPositionAndRotation(rest,Quaternion.identity);
        Vector3 drift=transform.position-prevBody;prevBody=transform.position;
        Vector3 vel=Vector3.ClampMagnitude(drift/Mathf.Max(.001f,dt),20);
        float speed=vel.magnitude;
        float walk=Mathf.Clamp01(speed*.55f);
        step02=Mathf.Repeat(step02+dt*Mathf.Clamp(speed*.58f,1.5f,8),1);
        float cycle=step02*2*Mathf.PI;
        bool roar=gate02>0;
        bool jump=move02==2&&!roar;
        bool spinCut=move02==3&&!roar;
        bool drive=action02==8||action02==12||action02==13||action02==10||action02==15;
        float age=move02>0?time02:clock02-first02;
        float u=move02>0?load02:Mathf.Clamp01(clock02/Mathf.Max(first02,.01f));
        float ready=action02!=0?Out02(u/.4f):0;
        float slash=move02==1?1:0;
        float snap=Mathf.Pow(2,10*(Mathf.Clamp01((age+.052f)/.084f)-1));
        float recoil=Mathf.Max(0,age-.032f);
        float bounce=Mathf.Exp(-10*recoil)*Mathf.Cos(23*recoil);
        float follow=action02==0?0:snap*(.68f+.42f*bounce);
        float pull=ready*(1-snap);
        float slam=jump?Mathf.Sin(Mathf.PI*Mathf.Clamp01(1+age/.59f)):0;
        float fold=jump?Mathf.Clamp01(ready-slam):0;
        float lean=stage02==3?1:0;
        float howl=roar?Mathf.Sin(Mathf.PI*gate02/1.2f):0;
        float shiver=Mathf.Sin(phase*24)*(stage02>=2?.75f:.15f)+brace*5*Mathf.Pow(Mathf.Max(0,Mathf.Sin(phase*4)),9);
        float sink=brace*.59f+.43f*fold+.16f*pull*(1-fold)+.15f*lean+(spinCut?.19f:0)+.11f*follow;
        float air=4.8f*slam;
        air02=jump?air:Mathf.MoveTowards(air02,0,dt*38);
        pelvis.localPosition=hipRest+Vector3.up*(air02-sink+.058f*walk*Mathf.Abs(Mathf.Sin(cycle))+.014f*Mathf.Sin(phase));
        pelvis.localRotation=Quaternion.Euler(0,0,walk*3*Mathf.Cos(cycle));
        int striking=contacts+(age<0?1:0);
        int side=(striking&1)==0?-1:1;
        bool doubleCut=action02==6||striking>=(action02==11?5:3);
        float targetTwist=doubleCut?0:side*slash*(pull*32-follow*28);
        twist02=Mathf.MoveTowards(twist02,targetTwist,dt*(snap>.01f?1500:420));
        spin02=spinCut?Mathf.Max(0,age)*1008:Mathf.MoveTowardsAngle(spin02,0,dt*860);
        float plant=drive&&!spinCut?follow:0;
        float tilt=brace*17+lean*9-33*howl+shiver+(spinCut?7:0)-pull*14+follow*12-18*slam+plant*8;
        thorax.localRotation=Quaternion.Euler(tilt,twist02+spin02,shiver*.7f);
        Head.localRotation=Quaternion.Euler(pitch+brace*26-20*howl-10*slam-tilt*.46f,yaw-twist02*.7f,shiver);
        tail.localRotation=Quaternion.Euler(5*Mathf.Sin(phase*1.4f)+12*pull-16*brace-11*slam,4*Mathf.Sin(phase),0);
        for(int i=0;i<count;i++){
            var bone=joints[i];int s=bone.Mode<0?-1:1;
            float active=doubleCut||s==side?1:.25f;
            float wind=pull*active, strike=follow*active;
            float sweep=slash*(wind*58-strike*65);
            float spread=howl*66+lean*9+shiver;
            if(spinCut)spread+=79;
            if(Mathf.Abs(bone.Mode)==13)
                bone.Pin.localRotation=Quaternion.Euler(-wind*28+strike*13-brace*9+plant*8,s*(sweep+spread+brace*48),s*(wind*14+howl*36));
            if(Mathf.Abs(bone.Mode)==14)
                bone.Pin.localRotation=Quaternion.Euler(-wind*19+plant*8,-s*strike*7,s*(spinCut?24:0));
            if(Mathf.Abs(bone.Mode)==7)
                bone.Pin.localRotation=Quaternion.Euler(-wind*44+strike*14+plant*11+shiver+brace*7-(spinCut?56:0)-howl*52,s*(wind*16-strike*15),s*brace*20);
        }
        // Ground contact constrains each blade independently, without moving a hit volume.
        foreach(var tip in tips){
            var pivot=tip.parent;
            if(tip.position.y<.075f && pivot.position.y>.1f){
                var ray=tip.position-pivot.position;
                var flat=Vector3.ProjectOnPlane(ray,Vector3.up);
                var vertical=.075f-pivot.position.y;
                var reach=Mathf.Sqrt(Mathf.Max(.0001f,ray.sqrMagnitude-vertical*vertical));
                if(flat.sqrMagnitude<.001f)flat=transform.forward;
                pivot.rotation=Quaternion.FromToRotation(ray,flat.normalized*reach+Vector3.up*vertical)*pivot.rotation;
            }
        }
        for(int i=0;i<4;i++){
            var leg=paws[i];float frac=Mathf.Repeat(step02+(i<2?0:.5f),1);
            Vector3 goal=transform.TransformPoint(leg.rest);
            goal.y+=air02;
            bool lifting=frac<.5f&&(walk>.05f||Vector3.Distance(goal,leg.anchor)>.14f);
            if(jump||roar||brace>.1f){
                goal+=transform.TransformDirection(new Vector3(leg.rest.x,0,leg.rest.z))*(.13f*fold-.42f*slam);
                goal.y+=.33f*slam;
                leg.anchor=goal;lifting=false;
            }else if(lifting){
                float amount02=Mathf.Clamp01(dt*Mathf.Clamp(speed*.58f,1.5f,8)/(.51f-frac));
                leg.anchor=Vector3.Lerp(leg.anchor,goal+Vector3.ClampMagnitude(vel*.07f,.39f),Out02(amount02));
            }else if(leg.swing&&foundry)foundry.FootDust(leg.foot.position);
            leg.swing=lifting;
            if((leg.anchor-goal).sqrMagnitude>1.1f)leg.anchor=goal;
            Vector3 target=leg.anchor+Vector3.up*(lifting?.39f*Mathf.Sin(frac*Mathf.PI*2):0);
            Vector3 axis=target-leg.hip.position;
            float d=Mathf.Clamp(axis.magnitude,Mathf.Abs(leg.a-leg.b)+.01f,leg.a+leg.b-.001f);
            axis.Normalize();
            float proj=(d*d+leg.a*leg.a-leg.b*leg.b)/(2*d);
            Vector3 bend=Vector3.ProjectOnPlane(Vector3.up,axis).normalized;
            Vector3 upper=axis*proj+bend*Mathf.Sqrt(Mathf.Max(0,leg.a*leg.a-proj*proj));
            leg.hip.rotation=Quaternion.FromToRotation(transform.rotation*leg.knee.localPosition,upper)*transform.rotation;
            leg.knee.rotation=Quaternion.FromToRotation(transform.rotation*leg.foot.localPosition,target-leg.knee.position)*transform.rotation;
            leg.foot.rotation=transform.rotation;
        }
    }
 }
}
