using UnityEngine;
namespace NightShift
{
    internal sealed partial class BeastMotion
    {
        struct Port {
            internal Transform pivot;
            internal Vector3 local;
            internal Vector3 Point=>pivot.TransformPoint(local);
        }
        Port leftPort,rightPort,exhaust;
        float surgeStart=-100,clapStart=-100;
        internal bool Sampled {get;private set;}
        internal int JointCount=>count;
        internal float Power {get;private set;}
        internal float StrikeHeat=>Mathf.Clamp01(1-(Time.time-clapStart)/.26f);
        internal Vector3 Socket(int sign)=>sign==0?exhaust.Point:sign<0?leftPort.Point:rightPort.Point;
        BossSkillKind action;
        internal void PlantAction(BossSkillKind kind)=>action=kind;
        internal void Surge()=>surgeStart=Time.time;
        internal void Clap()=>clapStart=Time.time;
        bool Flying=>FactorySculpt.Airborne(id);
        bool Punching=>id is 3 or 10 or 14 or 17 or 20 or 28;
        bool Rolling=>id is 1 or 6 or 12 or 13 or 19 or 21 or 22 or 26;

        // Cache actual vertices in the local space of each actuator, once per spawn.
        internal void FitPorts(){
            if(Imported)return;
            var best=new Vector3(-10000,-10000,-10000);
            foreach(var filter in GetComponentsInChildren<MeshFilter>()){
                var mesh=filter.sharedMesh;
                if(!mesh || !FactorySculpt.PortSamples.TryGetValue(mesh,out var samples) || filter.name=="ClutchCover")continue;
                var part=filter.transform;
                var matrix=transform.worldToLocalMatrix*part.localToWorldMatrix;
                float bonus=part.parent!=transform?.45f*size:0;
                foreach(var v in samples){
                    var p=matrix.MultiplyPoint3x4(v);
                    var port=new Port{pivot=part,local=v};
                    float fore=p.z+.34f*p.y+bonus, aft=p.y-.67f*p.z;
                    if(fore-p.x*.69f>best.x){leftPort=port;best.x=fore-p.x*.69f;}
                    if(fore+p.x*.69f>best.y){rightPort=port;best.y=fore+p.x*.69f;}
                    if(aft>best.z){exhaust=port;best.z=aft;}
                }
            }
            Sampled=exhaust.pivot;
            if(!exhaust.pivot){
                exhaust.pivot=Head?Head:transform;
                leftPort.pivot=count>0?joints[0].Pin:exhaust.pivot;
                rightPort.pivot=count>1?joints[1].Pin:exhaust.pivot;
            }
        }

        void PosePlant(ref float load,ref float beat,float sway){
            float t=Time.time-clapStart;
            float flare=Mathf.Clamp01(1-(Time.time-surgeStart)/.72f);
            float pull=1-Mathf.Pow(1-Mathf.Clamp01(load),3);
            float snapIn=Mathf.Pow(2,10*(Mathf.Clamp01(t/.076f)-1));
            float kick=snapIn*Mathf.Exp(-Mathf.Max(0,t-.076f)*8);
            float recoil=kick*Mathf.Cos(Mathf.Max(0,t-.076f)*23);
            Power=load=pull*(1-brace);
            beat=Mathf.Max(beat*.47f,kick);
            float flop=brace*(1+.04f*Mathf.Sin(phase*9));
            float rise=Flying?.22f*Mathf.Sin(phase*1.55f):.045f*Mathf.Abs(sway);
            float bow=(Rolling?12:-10)*load+recoil*(Rolling?-11:17)+flop*14-flare*19;
            float twist=hand*(Punching?21:Flying?12:6)*(recoil-load);
            // Only the presentation pivot recoils. Navigation and the hit volumes stay fixed.
            float stroke=recoil-load;
            switch(action){
                case BossSkillKind.ScissorCrossSlash:twist+=hand*stroke*31;break;
                case BossSkillKind.HydraulicShockSlam:case BossSkillKind.EarthquakeFissure:
                    bow+=stroke*16;rise+=.23f*load-.13f*kick;break;
                case BossSkillKind.SteamCycloneVortex:twist+=52*stroke;break;
                case BossSkillKind.TeslaArcFence:case BossSkillKind.VolumetricLaserGrid:
                    twist+=2.9f*Mathf.Sin(Time.time*68)*(load+kick);rise+=load*.12f;break;
                case BossSkillKind.RailgunSnipeLance:case BossSkillKind.PlasmaGatlingFan:
                    bow-=kick*18;twist*=.32f;break;
                case BossSkillKind.GravitySingularity:case BossSkillKind.SonicResonanceRing:
                    rise+=.38f*load;bow-=9*load;break;
                case BossSkillKind.AcidGeyserDeluge:case BossSkillKind.MoltenVolcanoRain:
                    bow-=18*load;rise+=.18f*load;break;
                case BossSkillKind.CryoFrostBreath:twist+=12*load*Mathf.Sin(phase*1.3f);break;
                case BossSkillKind.JuggernautBullRush:bow+=load*9;rise-=.13f*load;break;
            }
            transform.localRotation=Quaternion.Euler(bow,twist+2*sway,(-sway*3+twist*.22f)+flop*4);
            transform.localPosition=rest+size*(Vector3.up*(rise+.03f*Mathf.Sin(phase)-load*.19f-flop*(Flying?.58f:.32f)+flare*.18f)+Vector3.forward*(recoil*.26f-load*.13f));
        }
        Quaternion PlantJoint(int mode,int side,float load,float beat){
            float surge=Mathf.Clamp01(1-(Time.time-surgeStart)/.64f);
            float drive=(load-beat*1.32f)*(side==hand?1:.58f);
            switch(Mathf.Abs(mode)){
                case 2:return Quaternion.Euler(-drive*(Punching?32:13)+brace*17,side*drive*11,side*surge*19);
                case 3:return Quaternion.Euler(0,0,side*(surge*32-brace*26+drive*19));
                case 7:case 10:return Quaternion.Euler(-drive*18+brace*17,side*drive*24,side*surge*15);
                case 8:return Quaternion.Euler(12*brace-18*surge-6*drive,0,0);
                default:return Quaternion.identity;
            }
        }
    }
}
