using UnityEngine;
namespace NightShift
{
    internal sealed partial class ShearFX
    {
        internal bool plant;
        Color plantTint;
        float nextDust,nextCloud,nextSpit;
        Vector3 portL,portR;
        bool havePorts;
        internal void ReleaseLens(){
            if(lens)lens.requiresColorOption=saved;
            lens=null;
        }
        internal void SetPlant(int rank,Color a,Color b){
            Spectrum(rank);
            var tint=Color.Lerp(a,b,rank==1?.16f:rank==2?.55f:.32f);
            plantTint=Color.Lerp(tint,PhaseColor,.39f);
            molten.SetColor("_PlantTone",tint);
        }
        internal void Wake(Vector3 p,Vector3 velocity){
            p.y=.33f;
            Emit(glow,p,Vector3.up,ion,.81f,.067f);
            Emit(filings,p,-velocity.normalized*4+Vector3.up*3,ion,.12f,.35f);
            if(Time.time<nextDust)return;
            nextDust=Time.time+.071f;
            Emit(smoke,p,Vector3.up*1.25f,new Color(.06f,.05f,.08f,.72f),1.4f,.72f);
            TraceAt(8,p,Vector3.forward,.92f,1.7f);
        }
        internal void Ports(BeastMotion rig,bool broken,BossSkillKind kind){
            var vent=rig.Socket(0);
            float strike=rig.StrikeHeat;
            float energy=broken?0:Mathf.Max(rig.Power,strike);
            bool arc=kind is BossSkillKind.TeslaArcFence or BossSkillKind.VolumetricLaserGrid or BossSkillKind.GravitySingularity;
            bool spit=Time.time>=nextSpit;
            if(spit)nextSpit=Time.time+.039f;
            if(Time.time>=nextCloud){
                nextCloud=Time.time+(broken?.06f:energy>.4f?.09f:.36f);
                Emit(smoke,vent,Vector3.up*(broken?3:1.7f),broken?new Color(.74f,.85f,.9f,.78f):new Color(.11f,.09f,.12f,.59f),broken?1.8f:.85f,.85f);
            }
            for(int side=-1;side<=1;side+=2){
                var port=rig.Socket(side);
                var prev=side<0?portL:portR;
                if(side<0)portL=port;else portR=port;
                if(broken){
                    if(spit)Emit(filings,port,Dir(Time.time*71)*3+Vector3.up*2,Cool,.11f,.5f);
                    continue;
                }
                if(energy<.04f)continue;
                Emit(glow,port,Vector3.zero,ion,1.14f*energy,.066f);
                Emit(glow,port,Vector3.zero,Color.white,.48f*energy,.045f);
                if(spit)Emit(filings,port,Vector3.up*3+Dir(Time.time*39)*3,ion,.12f,.37f);
                if(havePorts && strike>0 && (port-prev).sqrMagnitude<9){
                    Streak02(prev,port,.24f*strike,ion);
                    Streak02(prev,port,.064f*strike,Color.white);
                }
                if(!arc || energy<.42f)continue;
                var p=vent;
                for(int i=1;i<=14;i++){
                    float u=i/14f;
                    var q=Vector3.Lerp(vent,port,u)+Mathf.Sin(u*Mathf.PI)*(Vector3.up*.42f+Dir(8*i+Time.time*67)*.15f);
                    Streak02(p,q,.041f*energy,ion);
                    p=q;
                }
            }
            havePorts=true;
        }
    }
}
