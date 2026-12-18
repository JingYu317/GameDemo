using System.Collections.Generic;
using UnityEngine;

namespace NightShift {
 internal sealed partial class BeastMotion {
    bool arthropod;
    Transform casing,watch,claw,cord;
    Vector3 shellRest,clawRest;
    readonly List<Transform> groundPins=new List<Transform>();
    readonly List<Leg> legs3=new List<Leg>();
    float minTravel3=999f,maxTravel3=-999f,groundError3;
    int sampleCount3;
    internal bool ArthroRan=>sampleCount3>1 && maxTravel3-minTravel3>.001f && groundError3<.002f;
    internal string ArthroCheck()=>$"L{id:00} {watch.name} {(claw?"local Y (m)":"local rotation angle (deg)")} min={minTravel3:F4} max={maxTravel3:F4} feet={legs3.Count} maxFootHeightError={groundError3:F6} samples={sampleCount3}";
    internal void BindArthro(Dictionary<string,Transform> nodes){
        beast=nodes;arthropod=true;
        foreach(var pair in nodes){
            var k=pair.Key;
            if(k.StartsWith("Skin_") || k.StartsWith("Socket_") || k=="Root_Boss")continue;
            Attach(pair.Value,0);
        }
        casing=nodes[id switch{8=>"Carapace_Base",10=>"Body_Pod",12=>"Base_Tracks",13=>"Thorax_Elytra",_=>"Body_Carapace"}];
        shellRest=casing.localPosition;
        Head=nodes[id switch{8=>"Eye_Stalk_L",10=>"Crane_Yaw",12=>"Head_Neck",13=>"Head_Unit",_=>"Body_Carapace"}];
        watch=nodes[id switch{8=>"RailTop_L",10=>"Winch_Claw",12=>"Valve_Wheel",13=>"Mandible_L",_=>"Tesla_Stinger"}];
        if(id==10){claw=watch;clawRest=claw.localPosition;cord=nodes["Hoist_Line"];}
        if(id==20)for(int i=1;i<=5;i++)segments.Add(nodes["Tail_Seg"+i]);
        leftPort.pivot=nodes["Socket_Weapon_L"];rightPort.pivot=nodes["Socket_Weapon_R"];
        exhaust.pivot=nodes["Socket_Exhaust_01"];
        if(id!=12)for(int i=1;i<=(id==10?4:3);i++)foreach(string side in new[]{"L","R"}){
            string tag=side+i;
            var part=new Leg{hip=nodes["Leg_"+tag],knee=nodes["Shin_"+tag],foot=nodes["Foot_"+tag]};
            part.rest=transform.InverseTransformPoint(part.foot.position);
            part.a=part.knee.localPosition.magnitude;part.b=part.foot.localPosition.magnitude;
            legs3.Add(part);groundPins.Add(nodes["Socket_Foot_"+tag]);
        }
        Sampled=true;
    }
    void PlaceLegs(){
        for(int i=0;i<legs3.Count;i++){
            var part=legs3[i];
            float angle=gait+(((i/2+i)%2)==0?0:Mathf.PI);
            float lift=Mathf.Max(0,Mathf.Sin(angle))*stride;
            Vector3 target=part.rest+Vector3.up*(.119f*lift)+stepAxis*(.162f*Mathf.Cos(angle)*stride);
            var start=transform.InverseTransformPoint(part.hip.position);
            var axis=target-start;
            float span=Mathf.Clamp(axis.magnitude,Mathf.Abs(part.a-part.b)+.0001f,part.a+part.b-.0001f);
            float along=(part.a*part.a-part.b*part.b+span*span)/(2*span);
            var bend=Vector3.ProjectOnPlane(part.knee.localPosition,axis).normalized;
            var mid=axis.normalized*along+bend*Mathf.Sqrt(Mathf.Max(0,part.a*part.a-along*along));
            part.hip.rotation=transform.rotation*Quaternion.FromToRotation(part.knee.localPosition,mid);
            part.knee.rotation=transform.rotation*Quaternion.FromToRotation(part.foot.localPosition,axis-mid);
            part.foot.rotation=transform.rotation;
            part.foot.position=transform.TransformPoint(target);
            var contact=groundPins[i];
                groundError3=Mathf.Max(groundError3,Mathf.Abs(transform.InverseTransformPoint(contact.position).y-.119f*lift));
        }
    }
    void PoseArthro(float dt,float load,float beat,float sway){
        PosePlant(ref load,ref beat,sway);
        var turn=transform.localRotation;
        transform.localRotation=Quaternion.identity;transform.localPosition=rest;
        float draw=Mathf.Clamp01(load),hit=Mathf.Clamp01(beat),wave=Mathf.Sin(phase);
        if(id!=12){
            casing.localRotation=Quaternion.SlerpUnclamped(Quaternion.identity,turn,.173f);
            casing.localPosition=shellRest+Vector3.up*(wave*.017f+.042f*Mathf.Abs(sway)-draw*.085f-brace*.133f);
        }
        void Rot(string key,float x,float y=0,float z=0)=>beast[key].localRotation=Quaternion.Euler(x,y,z);
        for(int k=0;k<2;k++){
            string side=k==0?"L":"R";float sign=1-2*k;
            if(id==8||id==12)Rot(k==0?"Eye_Stalk_L":"Eye_Stalk_R",pitch+wave*4+brace*18,yaw*.57f,sign*4*draw);
            if(id==8){
                Rot("Arm_Railgun_"+side,-10*draw+8*hit,sign*(-7*draw+6*hit));
                Rot("Clamp_"+side,pitch,yaw*.41f);
                float opening=2+8*draw-5*hit;
                Rot("RailTop_"+side,-opening);Rot("RailBase_"+side,opening);
            }else if(id==13){
                Rot("Mandible_"+side,-draw*7+hit*10,sign*(-13*draw+8*hit-wave));
            }else if(id==20){
                Rot("Pincer_"+side,hit*9-draw*8,sign*(-7*draw+12*hit));
                Rot("Clamp_"+side,-4*wave,yaw*.32f);
                Rot("TalonIn_"+side,0,-sign*(10*draw-8*hit));
                Rot("TalonOut_"+side,0,sign*(10*draw-8*hit));
            }
        }
        if(id==10){
            Rot("Crane_Yaw",0,yaw*.68f+wave*4);
            float drop=.043f*(1+wave)+.863f*hit+.177f*brace;
            claw.localPosition=clawRest-Vector3.up*drop;
            cord.localScale=new Vector3(1,1+drop/Mathf.Abs(clawRest.y),1);
            for(int k=0;k<3;k++){
                var axis=Quaternion.Euler(0,-120*k,0)*Vector3.forward;
                beast[k==0?"Grab_1":k==1?"Grab_2":"Grab_3"].localRotation=Quaternion.AngleAxis(hit*24-draw*12+wave*2,axis);
            }
        }else if(id==12){
            Rot("Head_Neck",pitch-12*draw+hit*15+brace*12,yaw*.63f);
            Rot("Boiler_Shell",wave*1.5f-5*draw+hit*6,0,2*sway);
            Rot("Valve_Wheel",0,spin);
        }else if(id==13)Rot("Head_Unit",pitch-8*draw+hit*9,yaw*.47f);
        else if(id==20){
            for(int n=0;n<5;n++){
                float curl=1.41f*Mathf.Sin(phase-n*.68f)-4*draw+7*hit-1.7f*brace;
                segments[n].localRotation=Quaternion.Euler(curl,yaw*.085f,0);
            }
            Rot("Tesla_Stinger",pitch+3*wave+16*hit-13*draw,yaw*.32f);
        }
        PlaceLegs();
        float value=claw?watch.localPosition.y:Quaternion.Angle(Quaternion.identity,watch.localRotation);
        minTravel3=Mathf.Min(minTravel3,value);maxTravel3=Mathf.Max(maxTravel3,value);sampleCount3++;
    }
 }
}
