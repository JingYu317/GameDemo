using UnityEngine;
using System.Collections.Generic;
namespace NightShift {
 public sealed partial class DemoGame {
    internal void PaintShearWarnings(ShearFX fx){
        if(lineA==null||roguelikeStageNumber!=2)return;
        lineA.SteamPaint(fx);
        if(FactoryWeak&&roguelikeStageBoss)fx.Bleed(roguelikeStageBoss.Performer);
        if(!factoryCastLive)return;
        if(mantisMove!=0){DrawMantis(fx);return;}
        foreach(var z in factoryZones){
            float t=factoryClock-z.Fire;
            if(t< -z.Warmup||t>.098f||z.Shape==FactoryShape.Gravity||z.Shape==FactoryShape.Echo)continue;
            fx.Mark(z.A,z.B,z.Radius,z.Shape==FactoryShape.Blast?2:0,t,z.Warmup);
        }
    }
 }
 internal sealed partial class ShearFX:MonoBehaviour{
    internal DemoGame game;
    static readonly Color Warm=new Color(1,.21f,.024f),Cool=new Color(.032f,.72f,1);
    readonly List<FoundryFxSurface> pads=new List<FoundryFxSurface>();
    readonly List<(Transform obj,bool enemy)> rounds=new List<(Transform,bool)>();
    readonly MaterialPropertyBlock state=new MaterialPropertyBlock();
    ParticleSystem glow,smoke,embers,shards;
    Material pulse,plasma,beam,fog;
    internal Material Warning=>pulse;
    readonly Light[] bursts=new Light[5];
    int counter,slot;
    float weld;
    internal int launches,impacts,breaks;
    internal float lastShot=-100,lastHit=-100;
    internal Vector3 hitPoint,firePoint;
    ParticleSystem SystemFor(string name,Material m,float gravity,bool streak=false){
        var obj=ShiftWorld.Node(transform,name,Vector3.zero).gameObject;
        var ps=obj.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=1400;
        main.gravityModifier=gravity;main.startSpeed=0;main.loop=true;main.startLifetime=.3f;
        var shape=ps.shape;shape.enabled=false;
        var em=ps.emission;em.enabled=false;
        var size=ps.sizeOverLifetime;size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,m==fog?2:0));
        var fade=ps.colorOverLifetime;fade.enabled=true;
        var grad=new Gradient();
        grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.84f,.47f),new GradientAlphaKey(0,1)});
        fade.color=grad;
        var r=obj.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=m;
        if(streak){r.renderMode=ParticleSystemRenderMode.Stretch;r.velocityScale=.089f;r.lengthScale=2.1f;}
        ps.Play();return ps;
    }
    void Awake(){
        const string path="NightShift/Shear02/";
        pulse=new Material(Resources.Load<Shader>(path+"Signal"));
        plasma=new Material(Resources.Load<Shader>(path+"Spark"));
        beam=new Material(plasma);beam.SetFloat("_Shape",1);beam.SetFloat("_Energy",5);
        fog=new Material(Resources.Load<Shader>(path+"Vapour"));
        glow=SystemFor("Plasma",plasma,0);smoke=SystemFor("Oxides",fog,-.13f);
        embers=SystemFor("Spatter",plasma,2.7f,true);shards=SystemFor("Chips",fog,3.2f,true);
        for(int i=0;i<bursts.Length;i++){
            var l=bursts[i]=ShiftWorld.Node(transform,"Transient",Vector3.zero).gameObject.AddComponent<Light>();
            l.enabled=false;l.range=3.4f;l.shadows=LightShadows.None;
        }
    }
    void OnDestroy(){if(!plant && metalPhase>0){Shader.SetGlobalFloat("_S02Heat",0);Shader.SetGlobalColor("_S02Tint",Color.clear);}if(lens)lens.requiresColorOption=saved;Destroy(plasma);Destroy(fog);Destroy(beam);Destroy(pulse);Destroy(molten);}
    internal void Mark(Vector3 a,Vector3 b,float radius,int mode,float t,float span){
        if(slot>=pads.Count){
            var next=FoundryFxSurface.Create(transform,"Shear warning",pulse);
            FoundryFloor.Quad(next.Mesh,-.5f,.5f,-.5f,.5f);pads.Add(next);
        }
        var pad=pads[slot++];pad.gameObject.SetActive(true);
        var dir=b-a;dir.y=0;
        var pos=mode==0?(a+b)*.5f:a;pos.y=.123f;
        pad.transform.SetPositionAndRotation(pos,dir.sqrMagnitude>.001f?Quaternion.LookRotation(dir):Quaternion.identity);
        pad.transform.localScale=new Vector3(2*radius,1,mode==0?dir.magnitude:2*radius);
        state.SetVector("_Pulse",new Vector4(Mathf.Clamp01(1+t/Mathf.Max(.01f,span)),mode,t<0?0:1-Mathf.Clamp01(t*11),1-Mathf.Clamp01(t*10)));
        pad.Renderer.SetPropertyBlock(state);
    }
    void Ping(Vector3 p,Color c,float power){
        var l=bursts[counter++%bursts.Length];l.transform.position=p;l.intensity=power;l.color=c;l.enabled=true;
    }
    void Emit(ParticleSystem ps,Vector3 p,Vector3 v,Color c,float width,float life){
        var e=new ParticleSystem.EmitParams{position=p,velocity=v,startColor=c,startSize=width,startLifetime=life};
        ps.Emit(e,1);
    }
    internal void Shot(Transform round,bool enemy){
        var c=enemy?Warm:Cool;
        launches++;lastShot=Time.time;firePoint=round.position;
        rounds.Add((round,enemy));
        var r=round.gameObject.AddComponent<TrailRenderer>();
        r.sharedMaterial=beam;r.time=.137f;r.minVertexDistance=.041f;r.numCapVertices=4;
        r.startWidth=enemy?.49f:.38f;r.endWidth=.016f;
        r.startColor=c;r.endColor=new Color(c.r,c.g,c.b,.08f);
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        Emit(glow,round.position,Vector3.zero,c,1.94f,.103f);
        Emit(glow,round.position,Vector3.zero,Color.white,.74f,.079f);
        Ping(round.position,c,8);
        for(int j=0;j<7;j++){
            float a=j*2.399f;
            Emit(embers,round.position,new Vector3(Mathf.Sin(a),.5f,Mathf.Cos(a))*4,c,.12f,.115f);
        }
    }
    internal void Hit(Vector3 p,bool kill){
        impacts++;lastHit=Time.time;hitPoint=p;
        if(FluxFX.Landing){if(kill)breaks++;FluxFX.Weld(p);return;}
        Ping(p,kill?Cool:Warm,kill?15:7);
        Emit(glow,p,Vector3.zero,kill?Cool:Warm,kill?3.7f:1.52f,.16f);
        for(int j=0;j<(kill?35:19);j++){
            float a=2.4f*j+Time.time*9;
            var v=new Vector3(Mathf.Cos(a),.36f+.19f*(j%5),Mathf.Sin(a))*(5.8f+j%9);
            Emit(embers,p+v*.04f,v,j%3==0?new Color(1,.78f,.24f):Warm,.175f+(j%4)*.047f,.23f+(j%6)*.039f);
            if(kill&&j%3==0){
                Emit(shards,p,v*.85f,new Color(.054f,.084f,.118f,1),.4f,.38f);
                Emit(smoke,p,v*.23f,new Color(.21f,.255f,.31f,.56f),1.43f,.57f);
            }
        }
        if(!kill)return;
        breaks++;
        if(!plant){FluxFX.Weld(p);return;}
        for(int i=0;i<3;i++){
            var obj=ShiftWorld.Node(transform,"Discharge",p).gameObject;
            var line=obj.AddComponent<LineRenderer>();line.sharedMaterial=beam;line.useWorldSpace=false;
            line.positionCount=13;line.startWidth=.19f;line.endWidth=.042f;line.startColor=Cool;line.endColor=Color.white;
            for(int j=0;j<13;j++){
                float a=i*2.094f+Mathf.Sin(j*13.7f)*.24f+Time.time;
                line.SetPosition(j,new Vector3(Mathf.Cos(a),.21f,Mathf.Sin(a))*j*.182f);
            }
            Destroy(obj,.119f);
        }
    }
    void LateUpdate(){
        if(!game||!game.Playing)return;
        pulse.SetFloat("_Flux",plant?0:1);
        slot=0;BeginMantisFrame();if(plant)game.PaintPlant(this);else game.PaintShearWarnings(this);TickSlag();
        for(int i=slot;i<pads.Count;i++)pads[i].gameObject.SetActive(false);
        foreach(var l in bursts)if(l.enabled){
            l.intensity*=Mathf.Exp(-Time.deltaTime*24);if(l.intensity<.1f)l.enabled=false;
        }
        for(int i=rounds.Count-1;i>=0;i--){
            var shot=rounds[i];
            if(!shot.obj){rounds.RemoveAt(i);continue;}
            var c=shot.enemy?Warm:Cool;
            var p=shot.obj.position;
            Emit(glow,p,Vector3.zero,c,shot.enemy?.83f:.68f,.053f);
            Emit(glow,p,Vector3.up,Color.white,.28f,.038f);
            float a=Time.frameCount*1.72f+i;
            Emit(glow,p,new Vector3(Mathf.Cos(a)*2,1,Mathf.Sin(a)*2),c,.148f,.174f);
        }
        if(!plant && (weld-=Time.deltaTime)<0){
            weld=1.71f+.45f*Mathf.Sin(Time.time*2);
            foreach(var p in new[]{new Vector3(-161,1.4f,10),new Vector3(-112,2,14),new Vector3(-77,2,9)}){
                if((p-game.Player.position).sqrMagnitude>550)continue;
                for(int j=0;j<16;j++)Emit(embers,p,new Vector3(Mathf.Sin(j)*3,2,Mathf.Cos(j)*3),j%2==0?Cool:Warm,.136f,.39f);
                Ping(p,Cool,6);
            }
        }
    }
 }
}

