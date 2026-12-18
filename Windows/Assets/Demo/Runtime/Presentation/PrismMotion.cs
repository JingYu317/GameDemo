using System.Collections.Generic;
using UnityEngine;
namespace NightShift {
 internal sealed partial class BeastMotion {
    bool prismatic;
    Transform hub,watchJoint;
    Vector3 neutral;
    readonly List<Transform> hose=new List<Transform>();
    float orbit;
    readonly List<(Transform hip,Transform knee,Transform pad,Vector3 thigh,Vector3 shin)> supports=new List<(Transform,Transform,Transform,Vector3,Vector3)>();
    void PlantFeet(float dip){
        hub.localPosition=neutral-Vector3.up*dip;
        for(int i=0;i<supports.Count;i++){
            var (hip,knee,pad,a,b)=supports[i];
            float s=i%2==0?1:-1;
            var end=a+b+Vector3.up*(dip+stride*.115f*Mathf.Max(0,s*Mathf.Cos(gait)))+Vector3.forward*(.108f*s*stride*Mathf.Sin(gait));
            var axis=end.normalized;
            float length=Mathf.Clamp(end.magnitude,Mathf.Abs(a.magnitude-b.magnitude)+.001f,a.magnitude+b.magnitude-.001f);
            float x=(length*length+a.sqrMagnitude-b.sqrMagnitude)/(2*length);
            var mid=axis*x+Vector3.ProjectOnPlane(a,axis).normalized*Mathf.Sqrt(Mathf.Max(0,a.sqrMagnitude-x*x));
            hip.localRotation=Quaternion.FromToRotation(a,mid);
            var lower=Quaternion.FromToRotation(b,axis*length-mid);
            knee.localRotation=Quaternion.Inverse(hip.localRotation)*lower;
            // Keep the toe pad level and compensate sub-millimetre solver drift.
            pad.localRotation=Quaternion.Inverse(hip.localRotation*knee.localRotation);
            pad.localPosition=pad.localRotation*(end-hip.localRotation*a);
        }
    }
#if NIGHTSHIFT_CAMPAIGN_CHECK
    int sampleFrames;
    float pr_lowAngle=361,pr_highAngle,pr_flightMin=100,pr_rootDelta;
    readonly List<(Transform part,Vector3[] vertices)> surveyMeshes=new List<(Transform,Vector3[])>();
    internal bool PrismRan=>sampleFrames>1 && pr_highAngle-pr_lowAngle>1 && pr_rootDelta<.002f && pr_flightMin>-.003f;
    internal string PrismCheck()=>$"L{id:00} neutral={neutral.y:F3} pr_rootDelta={pr_rootDelta:F5} sampledMinY={pr_flightMin:F4} watch={watchJoint.name} angle={pr_lowAngle:F2}..{pr_highAngle:F2} frames={sampleFrames}";
    void SurveyPrism(){
        var angle=Quaternion.Angle(watchJoint.localRotation,Quaternion.identity);
        pr_lowAngle=Mathf.Min(angle,pr_lowAngle);pr_highAngle=Mathf.Max(angle,pr_highAngle);
        var actor=GetComponentInParent<DemoEnemy>();
        if(actor)pr_rootDelta=Mathf.Max(pr_rootDelta,Vector3.Distance(actor.transform.position,transform.position));
        if((sampleFrames++%8)!=0)return;
        foreach(var mesh in surveyMeshes){
            var m=transform.worldToLocalMatrix*mesh.part.localToWorldMatrix;
            float low=pr_flightMin;
            foreach(var p in mesh.vertices)low=Mathf.Min(low,p.x*m.m10+p.y*m.m11+p.z*m.m12+m.m13);
            pr_flightMin=low;
        }
    }
#endif
    internal void BindPrism(Dictionary<string,Transform> nodes){
        beast=nodes;prismatic=true;
        foreach(var pair in nodes){
            var key=pair.Key;
            if(key.StartsWith("Skin_")||key.StartsWith("Socket_")||key=="Root_Boss")continue;
            Attach(pair.Value,0);
        }

        hub=nodes[id switch{4=>"Seg_01",11=>"Dome_Cap",16=>"Body_Torso",23=>"Stem_Filter",_=>"Torso_Cryo"}];
        neutral=hub.localPosition;
        watchJoint=nodes[id switch{4=>"Head_Jaw",11=>"Orbital_Ring",16=>"Jaw_Lower",23=>"Cap_Umbrella",_=>"Wing_L"}];
        Head=nodes[id switch{4=>"Head_Crown",11=>"Core_Plasma",16=>"Body_Torso",23=>"Cap_Umbrella",_=>"Neck_Head"}];
        leftPort.pivot=nodes["Socket_Weapon_L"];rightPort.pivot=nodes["Socket_Weapon_R"];exhaust.pivot=nodes["Socket_Exhaust_01"];
        if(id==4||id==16)leftPort.pivot=rightPort.pivot=nodes[id==4?"Socket_Mouth":"Socket_Mouth_Acid"];
        if(id==11)for(int i=1;i<=8;i++){
            hose.Add(nodes["Tentacle_0"+i]);
            for(int k=1;k<=3;k++)hose.Add(nodes["Hose_0"+i+"_"+k]);
        }
        if(id==16||id==23)foreach(string s in id==16?new[]{"FL","FR","BR","BL"}:new[]{"01","02","03","04","05","06"}){
            var k=nodes["Knee_"+s];var f=nodes["Foot_"+s];
            supports.Add((nodes["Leg_"+s],k,f,k.localPosition,f.localPosition));
        }
        Sampled=true;
#if NIGHTSHIFT_CAMPAIGN_CHECK
        if(!exhibition)foreach(var m in GetComponentsInChildren<MeshFilter>())surveyMeshes.Add((m.transform,m.sharedMesh.vertices));
#endif
    }
    void PosePrism(float dt,float load,float beat,float sway){
        PosePlant(ref load,ref beat,sway);
        transform.localRotation=Quaternion.identity;transform.localPosition=rest;
        float wave=Mathf.Sin(phase),wind=Mathf.Clamp01(load),snap=Mathf.Clamp01(beat);
        void Rot(string key,float x,float y=0,float z=0)=>beast[key].localRotation=Quaternion.Euler(x,y,z);
        if(supports.Count>0)PlantFeet(.012f*(wave+1)+.032f*stride+.077f*wind+.074f*brace);
        if(id==4){
            hub.localPosition=neutral+Vector3.up*(.185f+.064f*wave+.04f*wind);
            for(int i=1;i<=10;i++){
                var w=Mathf.Sin(phase*1.61f-i*.8f);
                Rot(i==10?"Seg_10":"Seg_0"+i,.78f*w,4*w,1.25f*w);
            }
            Rot("Head_Jaw",6*wave+23*wind-9*snap);
            Rot("Tail_Discharge",11*wave,17*sway);
        }else if(id==11){
            hub.localPosition=neutral+Vector3.up*(.109f*wave+.087f*wind-.16f*snap);
            hub.localScale=new Vector3(1+.031f*wave,1-.036f*wave,1+.031f*wave);
            orbit=Mathf.Repeat(orbit+dt*(38+92*wind),360);
            Rot("Orbital_Ring",0,orbit);
            for(int i=0;i<hose.Count;i++){
                var a=phase*1.56f-(i%4)*.71f+i/4;
                hose[i].localRotation=Quaternion.Euler(5*Mathf.Cos(a),0,(6+wind*3)*Mathf.Sin(a));
            }
        }else if(id==16){
            Rot("Jaw_Lower",4*wave+21*wind-9*snap);
            Rot("Acid_Tank_L",3*wave-7*snap);
            Rot("Acid_Tank_R",3*wave-7*snap);
        }else if(id==23){
            Rot("Cap_Umbrella",2*wave,6*wave+8*wind);
            watchJoint.localScale=new Vector3(1+.03f*wind,1+.066f*wave-.15f*wind+.092f*snap,1+.03f*wind);
        }else{
            hub.localPosition=neutral+Vector3.up*(.08f*wave+.064f*wind-.07f*snap);
            Rot("Neck_Head",6*wave+14*snap,-yaw*.19f);
            Rot("Tail_Plumage",6*wave,8*sway);
            float flap=16*Mathf.Sin(phase*1.62f)+8*wind-16*snap;
            Rot("Wing_L",0,0,-flap);Rot("Wing_R",0,0,flap);
            Rot("Talon_L",11*wave-18*wind);Rot("Talon_R",11*wave-18*wind);
        }
#if NIGHTSHIFT_CAMPAIGN_CHECK
        if(!exhibition)SurveyPrism();
#endif
    }
 }
}
