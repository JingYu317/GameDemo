using UnityEngine;
namespace NightShift {
 internal sealed partial class ShearFX {
    readonly Light[] anvils=new Light[12];
    readonly float[] lit=new float[12];
    int lampSlot,metalPhase;
    float nextFume;
    ParticleSystem filings;
    Color ion=>plant?plantTint:PhaseColor;
    Color PhaseColor=>metalPhase==1?new Color(.12f,.64f,1):metalPhase==2?new Color(1,.31f,.039f):new Color(.41f,.18f,1);
    internal void Spectrum(int phase){
        metalPhase=phase;
        if(!molten)molten=new Material(Resources.Load<Shader>("NightShift/Shear02/Mantis"));
        molten.SetFloat("_Stage",phase);
        if(!plant)Shader.SetGlobalFloat("_S02Heat",phase);
        if(filings)return;
        filings=SystemFor("Hot steel / bounce",plasma,2.1f,true);
        var deck=ShiftWorld.Node(transform,"Contact plane",Vector3.up*.07f);
        var collision=filings.collision;
        collision.enabled=true;collision.type=ParticleSystemCollisionType.Planes;
        collision.AddPlane(deck);collision.bounce=.43f;collision.dampen=.31f;collision.lifetimeLoss=.13f;
        var streak=filings.GetComponent<ParticleSystemRenderer>();streak.velocityScale=.056f;streak.lengthScale=1.2f;
    }
    void Flare02(Vector3 at,float power){
        int n=lampSlot++%anvils.Length;
        if(!anvils[n]){
            var src=anvils[n]=ShiftWorld.Node(transform,"Strike pool",Vector3.zero).gameObject.AddComponent<Light>();
            src.type=LightType.Point;src.shadows=LightShadows.None;src.range=6.8f;
        }
        var l=anvils[n];lit[n]=Time.time;
        l.transform.position=new Vector3(at.x,1.5f,at.z);
        l.color=ion;l.intensity=power;l.enabled=true;
    }
    readonly Vector4[] hotSpots=new Vector4[12];
    void Cool02(){
        for(int i=0;i<anvils.Length;i++){
            hotSpots[i]=Vector4.zero;
            var l=anvils[i];if(!l||!l.enabled)continue;
            if(Time.time-lit[i]>=.235f)l.enabled=false;
            else{
                l.intensity*=Mathf.Exp(-Time.deltaTime*8);
                var p=l.transform.position;
                hotSpots[i]=new Vector4(p.x,p.y,p.z,l.intensity/72f);
            }
        }
        if(!plant && metalPhase>0){
            Shader.SetGlobalVectorArray("_S02Flash",hotSpots);
            Shader.SetGlobalColor("_S02Tint",ion);
        }
    }
    internal void FootDust(Vector3 at){
        Emit(smoke,at,Vector3.up*.71f,new Color(.35f,.34f,.32f,.56f),.88f,.39f);
    }
    internal void Temper(Vector3 point,Vector3 axis,float radius){
        if(!filings)return;
        point.y=.28f;
        Flare02(point,72);
        TraceAt(5,point,axis,radius*1.55f,.42f);
        TraceAt(8,point,axis,radius,3.1f);
        TraceAt(16,point,axis,radius*1.62f,1.1f);
        Emit(glow,point+Vector3.up*.6f,Vector3.zero,Color.white,3.6f,Mathf.Max(.012f,Time.deltaTime));
        for(int j=0;j<52;j++){
            float f=Mathf.Repeat(j*.313f,1);
            var axis02=Dir(j*2.39996f+Time.time);
            if(shavings.Count<510)shavings.Add(new Slag{
                p=point+axis02*(.21f+f*radius*.48f),v=axis02*(4+f*12)+Vector3.up*(2+Mathf.Repeat(j*.6871f,1)*10),
                tint=j%4==0?new Color(1,.61f,.19f):ion,life=.46f+f*.48f
            });
            var dir=Dir(j*2.39996f+Time.time);
            float t=Mathf.Repeat(.618f*j,1);
            Emit(filings,point+dir*.29f,dir*(2.1f+11*t)+Vector3.up*(1.5f+6*Mathf.Repeat(j*.47f,1)),j%3==0?Color.white:ion,.083f+.093f*t,.79f+.5f*t);
            if(j%4==0){
                var p=point+dir*radius*(.17f+.48f*t);
                Emit(smoke,p,dir*1.4f+Vector3.up*(.65f+t),new Color(.043f,.035f,.05f,.91f),2.15f+t,.98f);
                if(j%12==0)Emit(smoke,p,Vector3.up*1.45f,new Color(.095f,.086f,.096f,.68f),.85f,2.2f);
            }
        }
    }
    internal void Bleed(BeastMotion rig){
        if(!rig||Time.time<nextFume)return;
        nextFume=Time.time+.048f;
        Emit(smoke,rig.Vent02,Vector3.up*3.6f,new Color(.87f,.91f,.98f,.81f),1.5f,.86f);
        for(int j=-1;j<=1;j+=2)
            Emit(filings,rig.MantisEdge(j,0),Dir(Time.time*81)*4+Vector3.up*3,Cool,.11f,.62f);
    }
    internal void Field02(Vector3 a,Vector3 b,float radius,float t,float warm,float life,int mode){
        var axis=(b-a).normalized;
        if(t<0){Surface(mode==14?4:2,(a+b)*.5f,mode==14?axis:Vector3.forward,radius,mode==14?(b-a).magnitude*.5f:radius,.146f,1+t/warm);return;}
        Surface(mode,(a+b)*.5f,mode==14?axis:Vector3.forward,radius,mode==14?(b-a).magnitude*.5f:radius,.23f,t/life);
    }
 }
}
