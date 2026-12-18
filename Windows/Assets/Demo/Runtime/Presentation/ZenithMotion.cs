using System.Collections.Generic;
using UnityEngine;
namespace NightShift {
 internal sealed partial class BeastMotion {
    bool celestial;
    static Material frostMist;
    Transform anchorBody,spindle;
    Vector3 zDatum;
    readonly List<(Transform hip,Transform knee,Transform pad,Vector3 thigh,Vector3 shin)> zFeet=new List<(Transform,Transform,Transform,Vector3,Vector3)>();
    void StepIce(float dip){
        anchorBody.localPosition=zDatum-Vector3.up*dip;
        for(int i=0;i<zFeet.Count;i++){
            var (hip,knee,pad,a,b)=zFeet[i];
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
    int zFrames;
    float ze_lowAngle=361,ze_highAngle,ze_flightMin=100,ze_rootDelta;
    readonly List<(Transform part,Vector3[] vertices)> zMeshes=new List<(Transform,Vector3[])>();
    internal bool ZenithRan=>zFrames>1 && ze_highAngle-ze_lowAngle>1 && ze_rootDelta<.002f && ze_flightMin>-.003f;
    internal string ZenithCheck()=>$"L{id:00} zDatum={zDatum.y:F3} ze_rootDelta={ze_rootDelta:F5} sampledMinY={ze_flightMin:F4} watch={spindle.name} angle={ze_lowAngle:F2}..{ze_highAngle:F2} frames={zFrames}";
    void SurveyZenith(){
        var angle=Quaternion.Angle(spindle.localRotation,Quaternion.identity);
        ze_lowAngle=Mathf.Min(angle,ze_lowAngle);ze_highAngle=Mathf.Max(angle,ze_highAngle);
        var actor=GetComponentInParent<DemoEnemy>();
        if(actor)ze_rootDelta=Mathf.Max(ze_rootDelta,Vector3.Distance(actor.transform.position,transform.position));
        if((zFrames++%8)!=0)return;
        foreach(var mesh in zMeshes){
            var m=transform.worldToLocalMatrix*mesh.part.localToWorldMatrix;
            float low=ze_flightMin;
            foreach(var p in mesh.vertices)low=Mathf.Min(low,p.x*m.m10+p.y*m.m11+p.z*m.m12+m.m13);
            ze_flightMin=low;
        }
    }
#endif
    internal void BindZenith(Dictionary<string,Transform> nodes){
        beast=nodes;celestial=true;
        foreach(var pair in nodes){
            var key=pair.Key;
            if(key.StartsWith("Skin_")||key.StartsWith("Socket_")||key=="Root_Boss")continue;
            Attach(pair.Value,0);
        }


        anchorBody=nodes[id==27?"Core_Orb":id==28?"Pelvis":"Core_Sphere"];
        zDatum=anchorBody.localPosition;
        spindle=nodes[id==27?"Orbital_Ring":id==28?"Arm_L":"Gimbal_Outer"];
        Head=nodes[id==28?"Head_Crown":id==27?"Socket_Eye_Beam":id==30?"Socket_Main_Eye":"Socket_Core_Eye"];
        leftPort.pivot=nodes["Socket_Weapon_L"];rightPort.pivot=nodes["Socket_Weapon_R"];
        exhaust.pivot=nodes["Socket_Exhaust_01"];
        if(id==28)foreach(var s in new[]{"L","R"}){
            var k=nodes["Knee_"+s];var f=nodes["Foot_"+s];
            zFeet.Add((nodes["Leg_"+s],k,f,k.localPosition,f.localPosition));
            if(!exhibition){
                var ps=nodes["Socket_Frost_Vent_"+s].gameObject.AddComponent<ParticleSystem>();
                ps.Stop();var main=ps.main;main.startSpeed=.74f;main.startSize=.13f;main.startLifetime=.56f;
                main.startColor=new Color(.74f,.935f,1,.24f);main.simulationSpace=ParticleSystemSimulationSpace.World;
                var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=16;shape.radius=.06f;shape.rotation=new Vector3(-110,0,0);
                var transparency=ps.colorOverLifetime;transparency.enabled=true;var grad=new Gradient();
                grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.8f,0),new GradientAlphaKey(0,1)});
                transparency.color=grad;
                var renderer=ps.GetComponent<ParticleSystemRenderer>();
                if(!frostMist)frostMist=new Material(Resources.Load<Shader>("NightShift/Zenith/Vent"));
                renderer.sharedMaterial=frostMist;ps.Play();
            }
        }
        Sampled=true;
#if NIGHTSHIFT_CAMPAIGN_CHECK
        if(!exhibition)foreach(var m in GetComponentsInChildren<MeshFilter>())zMeshes.Add((m.transform,m.sharedMesh.vertices));
#endif
    }
    float ringTime;
    void PoseZenith(float dt,float load,float beat,float sway){
        PosePlant(ref load,ref beat,sway);
        transform.localRotation=Quaternion.identity;transform.localPosition=rest;
        float wave=Mathf.Sin(phase),wind=Mathf.Clamp01(load),snap=Mathf.Clamp01(beat);
        ringTime+=dt*(1+wind*1.64f+snap*.84f)*(1-.8f*brace);
        void Rot(string key,float x,float y=0,float z=0)=>beast[key].localRotation=Quaternion.Euler(x,y,z);
        if(id!=28)anchorBody.localPosition=zDatum+Vector3.up*(.079f*wave+.05f*wind-.087f*snap);
        if(id==28){
            StepIce(.023f*(wave+1)+.034f*stride+.099f*wind+.105f*brace);
            Rot("Torso_Cryo",3*wave+16*snap-9*wind,10*sway+yaw*.27f);
            Rot("Head_Crown",4*wave+11*brace,yaw*.46f);
            Rot("Arm_L",21*sway+44*wind-77*snap,0,-7*wind);
            Rot("Arm_R",-21*sway+26*wind-61*snap,0,7*wind);
            Rot("Elbow_L",-37*wind-14*snap);Rot("Elbow_R",-29*wind-16*snap);
        }else if(id==27){
            Rot("Orbital_Ring",0,0,ringTime*83);
            for(int i=1;i<=6;i++)beast["Orbital_Ball_0"+i].localRotation=Quaternion.Euler(0,ringTime*157+i*39,0);
            float flap=14*Mathf.Sin(phase*3)+7*snap;
            Rot("Wing_Upper_L",0,flap,-wind*8);Rot("Wing_Upper_R",0,-flap,wind*8);
            Rot("Wing_Lower_L",0,flap*.73f,5*wave);Rot("Wing_Lower_R",0,-flap*.73f,-5*wave);
        }else{
            Rot("Gimbal_Outer",ringTime*31,0,0);
            Rot("Gimbal_Inner",0,-ringTime*61,ringTime*34);
            if(id==30){
                Rot("Halo_Ring",0,ringTime*47);
                Rot("Wing_L",0,4*wave,-5*wind);Rot("Wing_R",0,-4*wave,5*wind);
                Rot("Thruster_Pods",0,6*wave);
            }
        }
#if NIGHTSHIFT_CAMPAIGN_CHECK
        if(!exhibition)SurveyZenith();
#endif
    }
 }
}
