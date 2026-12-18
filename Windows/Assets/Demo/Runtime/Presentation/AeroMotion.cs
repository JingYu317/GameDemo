using System.Collections.Generic;
using UnityEngine;
namespace NightShift {
 internal sealed partial class BeastMotion {
    bool aerial;
    Transform fuselage,rotor;
    Vector3 datum;
    readonly List<Transform> landingGear=new List<Transform>();
    float shaftAngle;
#if NIGHTSHIFT_CAMPAIGN_CHECK
    int aeroFrames;
    float lowAngle=361,highAngle,flightMin=100,rootDelta;
    readonly List<(Transform part,Vector3[] vertices)> probe=new List<(Transform,Vector3[])>();
    internal bool AeroRan=>aeroFrames>1 && highAngle-lowAngle>1 && flightMin>0 && rootDelta<.002f
         && Mathf.Abs(datum.y-(id==5?2.2f:id==7?2f:id==18?2.1f:1.8f))<.0001f;
    internal string AeroCheck()=>$"L{id:00} datum={datum.y:F3} rootDelta={rootDelta:F5} sampledMinY={flightMin:F4} watch={rotor.name} angle={lowAngle:F2}..{highAngle:F2} frames={aeroFrames}";
    void SurveyAero(){
        var angle=Quaternion.Angle(rotor.localRotation,Quaternion.identity);
        lowAngle=Mathf.Min(angle,lowAngle);highAngle=Mathf.Max(angle,highAngle);
        var actor=GetComponentInParent<DemoEnemy>();
        if(actor)rootDelta=Mathf.Max(rootDelta,Vector3.Distance(actor.transform.position,transform.position));
        if((aeroFrames++%8)!=0)return;
        foreach(var mesh in probe){
            var m=transform.worldToLocalMatrix*mesh.part.localToWorldMatrix;
            float low=flightMin;
            foreach(var p in mesh.vertices)low=Mathf.Min(low,p.x*m.m10+p.y*m.m11+p.z*m.m12+m.m13);
            flightMin=low;
        }
    }
#endif
    internal void BindAero(Dictionary<string,Transform> nodes){
        beast=nodes;aerial=true;
        foreach(var pair in nodes){
            var key=pair.Key;
            if(key.StartsWith("Skin_")||key.StartsWith("Socket_")||key=="Root_Boss")continue;
            Attach(pair.Value,0);
        }
        fuselage=nodes[id switch{5=>"Torso_Core",15=>"Body_Fuselage",21=>"Body_Hull",_=>"Thorax"}];
        datum=fuselage.localPosition;
        Head=nodes[id switch{5=>"Head_Radar",7=>"Dish_Top",15=>"Turbine_Fan",18=>"Head_Hornet",_=>"Jaw_Mouth"}];
        rotor=nodes[id switch{5=>"Wing_Fold_L",7=>"Dish_Top",15=>"Turbine_Fan",18=>"Abdomen_Cannon",_=>"Tail_Seg3"}];
        if(id==7||id==18)for(int k=1;k<=6;k++)landingGear.Add(nodes["Leg_0"+k]);
        leftPort.pivot=nodes["Socket_Weapon_L"];rightPort.pivot=nodes["Socket_Weapon_R"];
        exhaust.pivot=nodes["Socket_Exhaust_01"];
        if(id==18)leftPort.pivot=rightPort.pivot=nodes["Socket_Stinger_Muzzle"];
        if(id==7)leftPort.pivot=rightPort.pivot=nodes["Socket_Mouth_Sonic"];
        Sampled=true;
#if NIGHTSHIFT_CAMPAIGN_CHECK
        if(!exhibition)foreach(var mesh in GetComponentsInChildren<MeshFilter>())probe.Add((mesh.transform,mesh.sharedMesh.vertices));
#endif
    }
    void PoseAero(float dt,float load,float beat,float sway){
        PosePlant(ref load,ref beat,sway);
        var tilt=transform.localRotation;
        transform.localRotation=Quaternion.identity;transform.localPosition=rest;
        float hover=Mathf.Sin(phase),draw=Mathf.Clamp01(load),strike=Mathf.Clamp01(beat);
        float lift=.079f*hover+.071f*draw-.085f*strike-.148f*brace;
        fuselage.localPosition=datum+Vector3.up*lift;
        fuselage.localRotation=Quaternion.SlerpUnclamped(Quaternion.identity,tilt,.35f)*Quaternion.Euler(2*hover,yaw*.24f,4*sway);
        shaftAngle=Mathf.Repeat(shaftAngle+dt*(id==15?817+522*draw:id==7?107+185*draw:0)*(1-.88f*brace),360f);
        void Rot(string k,float x,float y=0,float z=0)=>beast[k].localRotation=Quaternion.Euler(x,y,z);
        for(int side=0;side<2;side++){
            float s=side==0?-1:1;
            if(id==5){
                float sweep=13*Mathf.Sin(phase*2)+8*draw-17*strike;
                Rot(side==0?"Wing_L":"Wing_R",3*hover,0,s*sweep);
                Rot(side==0?"Wing_Fold_L":"Wing_Fold_R",0,-s*(4+9*draw),s*(11*Mathf.Sin(phase*2-.58f)+8*strike));
                Rot(side==0?"Wing_End_L":"Wing_End_R",0,0,s*12*Mathf.Sin(phase*2-1));
                Rot(side==0?"Talon_L":"Talon_R",13*hover-25*strike,0,s*6*draw);
            }else if(id==15){
                Rot(side==0?"Wing_L":"Wing_R",3*hover,0,s*(10*Mathf.Sin(phase*1.42f)+8*draw-12*strike));
                Rot(side==0?"Stabilizer_L":"Stabilizer_R",7*hover,0,s*13*draw);
            }else if(id==7||id==18){
                float rate=id==18?7.1f:4.2f;
                Rot(side==0?"Wing_Upper_L":"Wing_Upper_R",0,s*7*hover,s*(12*Mathf.Sin(phase*rate)+7*draw));
                Rot(side==0?"Wing_Lower_L":"Wing_Lower_R",0,0,s*9*Mathf.Sin(phase*rate-.75f));
            }else Rot(side==0?"Fin_Pectoral_L":"Fin_Pectoral_R",5*hover,0,s*(6*hover+9*draw));
        }
        for(int k=0;k<landingGear.Count;k++)
            landingGear[k].localRotation=Quaternion.Euler(10*Mathf.Sin(phase*2+k*1.21f)+stride*14,0,(k<3?1:-1)*draw*15);
        switch(id){
            case 5:Rot("Head_Radar",pitch+12*brace,yaw*.71f);Rot("Tail_Blade",6*hover+18*draw,13*Mathf.Sin(phase*.84f));break;
            case 7:Rot("Dish_Top",0,shaftAngle);Rot("Abdomen_Resonator",8*hover+21*draw-15*strike);break;
            case 15:Rot("Turbine_Fan",0,shaftAngle);Rot("Tail_Prong",7*hover,11*Mathf.Sin(phase-.96f));break;
            case 18:Rot("Head_Hornet",pitch+4*hover,yaw*.67f);Rot("Abdomen_Cannon",-12-29*draw-13*strike+3*hover,yaw*.65f);break;
            case 21:
                Rot("Jaw_Mouth",3+19*draw+2*hover);
                Rot("Tail_Seg1",2*hover,10*Mathf.Sin(phase*1.52f));
                Rot("Tail_Seg2",0,14*Mathf.Sin(phase*1.52f-.6f));
                Rot("Tail_Seg3",0,18*Mathf.Sin(phase*1.52f-1.2f));
                Rot("Tail_Fin",0,10*Mathf.Sin(phase*1.52f-1.65f));break;
        }
#if NIGHTSHIFT_CAMPAIGN_CHECK
        if(!exhibition)SurveyAero();
#endif
    }
 }
}
