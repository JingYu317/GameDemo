using System.Collections.Generic;
using UnityEngine;
namespace NightShift {
 internal sealed partial class BeastMotion {
    bool industrial;
    float rollAngle;
    readonly Dictionary<string,Vector3> origins=new Dictionary<string,Vector3>();
    internal void BindIndustrial(Dictionary<string,Transform> nodes){
        beast=nodes;industrial=true;
        foreach(var pair in nodes){
            var label=pair.Key;
            if(label.StartsWith("Skin_") || label.StartsWith("Socket_") || label=="Root_Boss")continue;
            origins[label]=pair.Value.localPosition;
            Attach(pair.Value,0);
        }
        Head=nodes[id switch{3=>"Head_Ape",14=>"Head_Visor",9=>"Sensor_Mast",17=>"Torch_Head",_=>"Chassis_Body"}];
        leftPort.pivot=nodes["Socket_Weapon_L"];
        rightPort.pivot=nodes["Socket_Weapon_R"];
        exhaust.pivot=nodes["Socket_Exhaust_01"];
        Sampled=true;
    }
    void PoseIndustrial(float dt,float load,float beat,float sway){
        PosePlant(ref load,ref beat,sway);
        var recoilRotation=transform.localRotation;
        transform.localRotation=Quaternion.identity;transform.localPosition=rest;
        float breath=Mathf.Sin(phase),wind=Mathf.Clamp01(load),hit=Mathf.Clamp01(beat);
        void rotate(string node,float x,float y=0,float z=0)=>beast[node].localRotation=Quaternion.Euler(x,y,z);
        void slide(string node,float height)=>beast[node].localPosition=origins[node]+Vector3.up*height;
        if(id==9){
            rotate("Turret_Yaw",0,yaw*.65f);
            rotate("Sensor_Mast",pitch+6*wind,yaw*.25f);
            // Opposed hinges keep the ram slide vertical.
            float cock=5*wind;
            rotate("Boom_Lower",-cock);rotate("Boom_Upper",cock);
            float drop=-1.99f*hit-.19f*brace+.04f*wind;
            slide("Hammer_Head",drop);slide("Guide_1",drop*.33f);slide("Guide_2",drop*.67f);
        }else if(id==17){
            rotate("Turret_Ring",0,yaw);
            rotate("Arm_Seg1",breath*2-10*wind+12*hit+7*brace);
            rotate("Arm_Seg2",17*wind-19*hit);
            rotate("Arm_Seg3",-18*wind+22*hit);
            rotate("Torch_Head",pitch+5*breath+15*hit,18*Mathf.Sin(phase*1.63f)*(wind+hit));
        }else if(id==22){
            rollAngle=Mathf.Repeat(rollAngle+dt*(72+450*stride+820*wind+1320*hit)*(1-brace),360);
            rotate("Roller_Drum",rollAngle);
            // Keep the contact locator on the lower tangent as teeth pass underneath.
            var drum=beast["Roller_Drum"];
            beast["Socket_Roller_Ground"].position=drum.position-transform.up*.844f;
            for(int k=0;k<2;k++){
                string side=k==0?"L":"R";
                rotate("Arm_Pivot_"+side,-2*wind+hit);
                rotate("Track_Pod_"+side,0,yaw*.052f);
            }
        }else{
            beast["Torso_Boiler"].localRotation=Quaternion.SlerpUnclamped(Quaternion.identity,recoilRotation,.62f);
            slide("Torso_Boiler",.025f*breath-.09f*wind-.18f*brace);
            Head.localRotation=Quaternion.Euler(pitch+brace*24,yaw,0);
            for(int k=0;k<2;k++){
                string side=k==0?"L":"R";
                int sign=1-k*2;
                float force=hit*(sign==hand?1:.57f);
                float step=sway*sign;
                rotate("Arm_"+side,18*wind-(id==3?47:29)*force+step*4,sign*8*wind,sign*(wind*13+hit*8));
                rotate("Forearm_"+side,id==3?-23*wind-26*force:13*wind+48*force+brace*27);
                rotate("Fist_"+side,5*wind-12*force,sign*7*force,sign*21*force);
                float lift=stride*Mathf.Max(0,sign*Mathf.Cos(gait));
                rotate("Leg_"+side,-17*step-19*lift);
                rotate("Shin_"+side,33*lift);
                rotate("Foot_"+side,17*step-14*lift);
                var toe=beast["Foot_"+side];
                var local=transform.InverseTransformPoint(toe.position);
                local.y=origins["Leg_"+side].y+origins["Pelvis"].y+origins["Shin_"+side].y+origins["Foot_"+side].y+.119f*lift;
                toe.position=transform.TransformPoint(local);
            }
        }
    }
 }
}
