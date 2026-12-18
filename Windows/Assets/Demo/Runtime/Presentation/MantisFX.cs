using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;
namespace NightShift{
 internal sealed partial class ShearFX {
    Material molten;
    UniversalAdditionalCameraData lens;
    CameraOverrideOption saved;
    internal void EnableHeat(UniversalAdditionalCameraData cam){
        if(lens)return;
        lens=cam;saved=lens.requiresColorOption;lens.requiresColorTexture=true;
    }
    struct Trace {internal Vector3 p,d;internal float size,start,life;internal int mode;}
    readonly List<Trace> marks=new List<Trace>();
    readonly List<FoundryFxSurface> layers=new List<FoundryFxSurface>(),ribbons=new List<FoundryFxSurface>();
    int used,curves;
    float nextTrace,nextJet;
    readonly float[] lastTrail=new float[16];
    void BladeHeat(BeastMotion rig,float load,bool jet){
        if(!rig)return;
        for(int k=0;k<2;k++){
            int side=k*2-1;
            if(jet){
                FluxFX.Edge(rig.MantisEdge(side,0),rig.MantisEdge(side,1),.085f+load*.11f,.048f);
                if(load>.69f&&Time.frameCount%6==0)FluxFX.Weld(rig.MantisEdge(side,1));
            }
        }
    }
    // Sample the live scythe pivots and carry the swept cutting edge into a tapered crescent.
    const int Steps=76;
    readonly Vector3[] sweep=new Vector3[2*(Steps+1)];
    readonly Vector3[] priorTip=new Vector3[2];
    readonly float[] lastSample={-10,-10};
    void Sweep(BeastMotion rig,Vector3 p,Vector3 heading,int hand,float t,bool spin,bool jet){
        if(!rig)return;
        int side=hand*2-1;
        var tip=rig.MantisEdge(side,1);
        var old=Time.time-lastSample[hand]<.07f?priorTip[hand]:tip;
        priorTip[hand]=tip;lastSample[hand]=Time.time;
        float k=Mathf.Clamp01(t/.15f);
        Vector3 axis=spin?Vector3.ProjectOnPlane(tip-p,Vector3.up).normalized:heading;
        var layer=Get(true);
        layer.transform.SetPositionAndRotation(p,Quaternion.identity);
        layer.transform.localScale=Vector3.one;
        float length=spin?2.86f:1.18f+1.74f*k;
        for(int i=0;i<=Steps;i++){
            float u=(float)i/Steps;
            float a=spin?-length*u:side*(1.65f-k*.38f-length*u);
            Vector3 r=Quaternion.AngleAxis(a*Mathf.Rad2Deg,Vector3.up)*axis;
            float rad=spin?4.9f:5.95f+.47f*side;
            Vector3 v=r*rad+Vector3.up*(spin?1.1f+.74f*side*Mathf.Sin(u*3):.32f+(1-k)*1.5f+1.42f*u*u);
            v=Vector3.Lerp(Vector3.Lerp(tip,old,u*8)-p,v,Mathf.SmoothStep(0,1,u/.31f));
            Vector3 width=(r+Vector3.up*(spin?.55f:.38f*side))*(spin?.86f:1.28f)*Mathf.SmoothStep(.015f,1,u/.23f);
            sweep[i*2]=v-width;
            sweep[i*2+1]=v+width;
        }
        layer.Renderer.sharedMaterial=FluxFX.Mat(2);
        layer.Mesh.vertices=sweep;
        layer.Mesh.RecalculateBounds();
        state.Clear();state.SetFloat("_Age",spin?0:k*.76f);
        layer.Renderer.SetPropertyBlock(state);
        if(!jet)return;
        var at=p+sweep[44];
        if(Time.frameCount%3==0)FluxFX.Weld(at);
    }
    internal void PhasePulse(Vector3 at){
        TraceAt(5,at,Vector3.forward,48,1.15f);
        TraceAt(6,at,Vector3.forward,32,.92f);
        Spray(at+Vector3.up,62);
        Ping(at+Vector3.up*2,Warm,55);
    }
    internal void PressDust(Vector3 p){
        p.y=.17f;
        TraceAt(8,p,Vector3.forward,3.1f,3);
        for(int i=0;i<22;i++){
            var v=Dir(i*2.4f);
            Emit(smoke,p+v*1.4f,v*2+Vector3.up*(i%4),new Color(.57f,.51f,.44f,.42f),1.36f,.73f);
            Emit(embers,p+v*1.35f,v*(3+i%6)+Vector3.up*(2+i%5),Warm,.078f,.38f);
        }
    }
    static Vector3 Dir(float a)=>new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
    readonly System.Collections.Generic.List<FluxFX> rails=new System.Collections.Generic.List<FluxFX>();
    readonly System.Collections.Generic.List<Transform> drops=new System.Collections.Generic.List<Transform>();
    int railCount,dropCount;
    internal void Rain(Vector3 p,Vector3 q,float u){
        if(dropCount==drops.Count){
            var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.GetComponent<Collider>().enabled=false;Destroy(o.GetComponent<Collider>());
            o.transform.SetParent(transform);o.GetComponent<Renderer>().sharedMaterial=DemoGeometry.Material(new Color(5,1.04f,.12f));drops.Add(o.transform);
        }
        var ball=drops[dropCount++];ball.gameObject.SetActive(true);
        ball.position=Vector3.Lerp(p,q,u)+Vector3.up*(21*u*(1-u)+.2f);
        ball.localScale=new Vector3(.43f,.58f,.43f);
        if(Time.frameCount%4==0)DemoEffects.Vent(ball.position,Vector3.up);
    }
    internal void Rail(Vector3 a,Vector3 b,float radius,int mode){
        if(railCount==rails.Count)rails.Add(FluxFX.Warning(transform));
        rails[railCount++].Layout(a,b,radius,mode);
    }
    void BeginMantisFrame(){
        for(int i=0;i<railCount;i++)rails[i].gameObject.SetActive(false);
        for(int i=0;i<dropCount;i++)drops[i].gameObject.SetActive(false);
        railCount=dropCount=0;
        Cool02();
        if(!molten)molten=new Material(Resources.Load<Shader>("NightShift/Shear02/Mantis"));
        for(int i=0;i<used;i++)layers[i].gameObject.SetActive(false);
        for(int i=0;i<curves;i++)ribbons[i].gameObject.SetActive(false);
        used=curves=0;
        
        for(int i=marks.Count-1;i>=0;i--){
            var z=marks[i];float age=(Time.time-z.start)/z.life;
            if(age>=1){marks.RemoveAt(i);continue;}
            bool wave=z.mode<7;
            float w=z.mode==11?.48f:z.size;
            Surface(z.mode,z.p,z.d,w,z.size,.085f+z.mode*.004f,wave?.08f+.82f*Mathf.Sqrt(age):age,(1-age*age)*(z.mode==13?.41f:1));
        }
    }
    void TraceAt(int mode,Vector3 p,Vector3 d,float size,float life){
        marks.Add(new Trace{mode=mode,p=p,d=d,start=Time.time,size=size,life=life});
    }
    FoundryFxSurface Get(bool ribbon){
        var list=ribbon?ribbons:layers;
        int n=ribbon?curves++:used++;
        if(n==list.Count){
            var layer=FoundryFxSurface.Create(transform,"Mantis",molten);
            list.Add(layer);
            if(!ribbon)FoundryFloor.Quad(layer.Mesh,-.5f,.5f,-.5f,.5f);
            else{
                const int N=76;
                var pts=new Vector3[2*N+2];var uv=new Vector2[pts.Length];var tris=new int[N*6];
                for(int i=0;i<=N;i++){
                    float u=(float)i/N;var v=Dir((u-.5f)*2.71f);
                    for(int j=0;j<2;j++){
                        pts[i*2+j]=v*(.86f+.25f*j)+Vector3.up*(.28f*u+.10f*j);
                        uv[i*2+j]=new Vector2(u,j);
                    }
                    if(i<N){int b=i*2;int[] quad={b,b+1,b+2,b+1,b+3,b+2};quad.CopyTo(tris,i*6);}
                }
                layer.Mesh.vertices=pts;layer.Mesh.uv=uv;layer.Mesh.triangles=tris;
            }
        }
        var s=list[n];s.gameObject.SetActive(true);return s;
    }
    void Surface(int mode,Vector3 p,Vector3 d,float w,float h,float y,float t,float fade=1){
        var z=Get(mode==9);z.Renderer.sharedMaterial=molten;p.y=y;
        z.transform.SetPositionAndRotation(p,Quaternion.LookRotation(d));
        z.transform.localScale=mode==9?new Vector3(w,h,w):new Vector3(w*2,1,h*2);
        state.Clear();state.SetVector("_Beat",new Vector4(mode,t,fade,0));z.Renderer.SetPropertyBlock(state);
    }
    internal void Spray(Vector3 p,int n){
        if(!plant){FluxFX.Weld(p);return;}
        for(int i=0;i<n;i++){
            var dir=Dir(i*2.39996f+Time.time);
            float a=Mathf.Repeat(i*.6937f,.99f);
            Emit(embers,p+dir*.24f,dir*(2+9*a)+Vector3.up*(2+6*Mathf.Repeat(i*.37f,1)),i%4==0?Color.white:Warm,.058f+.041f*a,.23f+.36f*a);
            if(i%4==0)Emit(shards,p,dir*(4+a*6)+Vector3.up*(4+a*4),new Color(.19f,.115f,.065f),.23f,.62f);
            if(i%9==0)Emit(smoke,p+dir,dir*4+Vector3.up*2,new Color(.81f,.72f,.62f,.48f),1.28f,.8f);
        }
    }
    internal void Impact02(int m,Vector3 p,Vector3 d){
        p.y=.18f;
        if(m==1||m==2)return;
        FluxFX.Weld(p);
        Ping(p+Vector3.up,Warm,24);
        
        Emit(glow,p,Vector3.up,Warm,1.6f,.115f);
    }
    internal void Mantis(DemoEnemy boss,int m,float t,float warm,Vector3 start,Vector3 d,Vector3 target,float radius){
        var p=boss.transform.position;var side=Vector3.Cross(Vector3.up,d);
        float load=Mathf.Clamp01(1+t/warm);
        bool jet=Time.time>=nextJet;
        if(jet)nextJet=Time.time+.024f;
        BladeHeat(boss.Performer,load,jet);
        if(t<0){
            if(m!=4)Rail(m==1?start:target,start+d,radius,m==1?1:2);
            if(m==2){
                Surface(6,start,d,4,4,.22f,.08f+.85f*load,1-load);
                if(jet&&load<.37f)Emit(shards,start+Vector3.up,Dir(t*157)*10+Vector3.up*4,Color.gray,.24f,.51f);
            }
            if(jet){
                foreach(int j in new[]{-1,1}){
                    Vector3 joint=boss.Performer.Vent02+side*j*.085f;
                    Emit(smoke,joint,side*j*3+Vector3.up*4-d*2,m==3?Color.Lerp(ion,new Color(.07f,.056f,.064f,.7f),.73f):new Color(.94f,.98f,1,.63f),.92f,.55f);
                    Emit(glow,joint,Vector3.zero,ion,1.42f*load,.127f);
                    Emit(embers,joint,Dir(t*154)*6+Vector3.up*2,ion,.13f,.25f);
                }
                Ping(p+Vector3.up*2,m==2?Cool:Warm,load*19);
            }
            return;
        }
        if(m==1||m==3){
            for(int i=0;i<2;i++)Sweep(boss.Performer,p,d,i,t,m==3,jet);
            if(m==3&&Time.time>=nextTrace){nextTrace=Time.time+.32f;TraceAt(13,p,d,5.38f,.92f);}
        }
    }
    internal void Fault(int index,Vector3 a,Vector3 b,float radius,float t,float duration){
        var d=(b-a).normalized;
        if(t<0){Rail(a,b,radius,0);return;}
        var p=Vector3.Lerp(a,b,t/duration);
        Surface(10,p-d*.55f,d,radius*1.45f,1.94f,.27f,t);
        if(Time.deltaTime<=0)return;
        if(t<lastTrail[index]||t-lastTrail[index]>.032f){
            float step=Mathf.Clamp(t-lastTrail[index],.032f,.085f)*(b-a).magnitude/duration;
            lastTrail[index]=t;
            TraceAt(11,p-d*step*.5f,d,step*.65f+.36f,2.12f);
        }
        for(int i=0;i<4;i++){
            var v=Dir(i*2.4f+t*90);
            Emit(embers,p,v*5+Vector3.up*(3+i*2),Warm,.19f,.32f);
            Emit(glow,p+v*.31f,Vector3.up*(4+i*2),i==0?Color.white:ion,.69f,.18f);
        }
        Emit(smoke,p-d,Vector3.up*2,new Color(.27f,.21f,.18f,.5f),.83f,.58f);
    }
 }
}
