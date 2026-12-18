using UnityEngine;
using UnityEngine.Rendering;
namespace NightShift {
// One mesh per burst, including all atlas sprites or velocity-aligned streaks.
internal sealed class FluxFX:MonoBehaviour {
    internal static bool Landing;
    static readonly string[] maps={"puddle_mask","arc_beam","slash_trail","spark_streak","smoke_puff","crack_decal_albedo","noise_fbm","noise_fbm","slash_trail","noise_fbm","noise_fbm","noise_fbm","noise_fbm"};
    static readonly Material[] cache=new Material[maps.Length];
    static readonly System.Random random=new System.Random(3892);
    static float R()=>(float)random.NextDouble();
    static Texture2D Map(string name)=>Resources.Load<Texture2D>("NightShift/Flux/vfx_"+name);
    internal static Material Mat(int m){
        if(cache[m])return cache[m];
        var a=cache[m]=new Material(Resources.Load<Shader>("NightShift/Flux/Flux"));
        a.mainTexture=Map(maps[m]);a.SetTexture("_Noise",Map("noise_fbm"));
        a.SetTexture("_Bump",Map(m==0?"puddle_normal":"crack_decal_normal"));
        a.SetTexture("_Mask",Map("crack_decal_alpha"));
        a.SetFloat("_Mode",m);
        a.SetInt("_Dst",m==0||m==4||m==5||m==7||m>=10?10:1);
        a.renderQueue=m==7?2498:m==5?2998:m==0?2999:m==4?3003:3011;
        return a;
    }
    Mesh mesh;
    MeshRenderer display;
    readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
    Vector3[] verts,origin,velocity;
    Vector2[] uv;
    int mode,count;
    float age,life,size;
    Light lamp;
    static FluxFX Create(int m,Vector3 p,float seconds,int count=1){
        var f=new GameObject("Flux / "+maps[m]).AddComponent<FluxFX>();
        f.transform.position=p;f.mode=m;f.life=seconds;f.count=count;
        f.mesh=new Mesh();f.mesh.MarkDynamic();
        f.gameObject.AddComponent<MeshFilter>().sharedMesh=f.mesh;
        f.display=f.gameObject.AddComponent<MeshRenderer>();f.display.sharedMaterial=Mat(m);
        f.display.shadowCastingMode=ShadowCastingMode.Off;f.display.receiveShadows=false;
        f.verts=new Vector3[count*4];f.uv=new Vector2[count*4];
        var tri=new int[count*6];
        for(int j=0;j<count;j++){
            int k=j*4,h=j*6;
            tri[h]=k;tri[h+1]=tri[h+3]=k+1;tri[h+2]=tri[h+5]=k+2;tri[h+4]=k+3;
            f.Quad(j,Vector3.zero,Vector3.right,Vector3.forward);
            if(m==4)for(int i=k;i<k+4;i++)f.uv[i]=f.uv[i]*.487f+new Vector2(j%2,j/2%2)*.5f+Vector2.one*.006f;
        }
        f.mesh.vertices=f.verts;f.mesh.uv=f.uv;f.mesh.triangles=tri;
        return f;
    }
    void Quad(int j,Vector3 p,Vector3 x,Vector3 y){
        int k=j*4;
        verts[k]=p-x-y;verts[k+1]=p+x-y;verts[k+2]=p-x+y;verts[k+3]=p+x+y;
        uv[k]=Vector2.zero;uv[k+1]=Vector2.right;uv[k+2]=Vector2.up;uv[k+3]=Vector2.one;
    }
    void Upload(){mesh.vertices=verts;mesh.RecalculateBounds();}
    internal void Phase(float t){block.SetFloat("_Age",t);display.SetPropertyBlock(block);}
    internal static void Puddle(Transform root){
        var f=Create(0,root.position+Vector3.up*.044f,0);
        f.transform.SetParent(root,true);f.transform.localScale=Vector3.one*4.25f;
        f.enabled=false;
    }
    internal static FluxFX Warning(Transform parent){
        var f=Create(10,Vector3.zero,0);f.transform.SetParent(parent);f.enabled=false;return f;
    }
    internal void Layout(Vector3 a,Vector3 b,float r,int kind){
        display.sharedMaterial=Mat(10+kind);gameObject.SetActive(true);
        var d=Vector3.ProjectOnPlane(b-a,Vector3.up);
        transform.SetPositionAndRotation((kind==0?(a+b)*.5f:a)+Vector3.up*.105f,d.sqrMagnitude>.0001f?Quaternion.LookRotation(d):Quaternion.identity);
        transform.localScale=new Vector3(r,1,kind==0?d.magnitude*.5f:r);
    }
    void Illuminate(Color tint,float intensity,float radius){
        lamp=new GameObject("Transient").AddComponent<Light>();
        lamp.transform.SetParent(transform,false);lamp.transform.position=transform.position+Vector3.up*1.2f;
        lamp.range=radius;lamp.color=tint;lamp.intensity=intensity;size=intensity;
    }
    static Vector3 View(){var c=Camera.main;return c?c.transform.forward:new Vector3(0,-1,1).normalized;}
    static void Ribbon(Vector3 a,Vector3 b,float width,int steps,int m,float seconds){
        var f=Create(m,a,seconds,steps);
        var dir=b-a;var view=View();var prev=Vector3.zero;
        var edge=Vector3.Cross(view,dir).normalized*width;
        for(int i=0;i<steps;i++){
            float u=(i+1f)/steps;
            var next=dir*u;
            if(i<steps-1)next+=new Vector3(R()-.5f,R()-.21f,R()-.5f)*Mathf.Min(.61f,dir.magnitude*.19f);
            var end=Vector3.Cross(view,next-prev).normalized*width*(m==1?1-.62f*u:1);
            if(Vector3.Dot(edge,end)<0)end=-end;
            f.Span(i,prev,edge,next,end);prev=next;edge=end;
            if(steps>10&&i%6==3)Ribbon(a+next,a+next+dir*.13f+new Vector3(R()-.5f,R()-.5f,R()-.5f)*1.9f,width*.42f,6,m,seconds*.79f);
        }
        f.Upload();f.mesh.uv=f.uv;
    }
    void Span(int j,Vector3 a,Vector3 x,Vector3 b,Vector3 y){
        int k=j*4;verts[k]=a-x;verts[k+1]=b-y;verts[k+2]=a+x;verts[k+3]=b+y;
        for(int l=0;l<4;l++)uv[k+l]=new Vector2((j+l%2)/(float)count,l/2);
    }
    internal static void Edge(Vector3 a,Vector3 b,float width,float life=.075f)=>Ribbon(a,b,width,1,8,life);
    internal static void Jet(Vector3 a,Vector3 b)=>Ribbon(a,b,.23f,1,1,.23f);
    internal static void Arc(Vector3 a,Vector3 b,bool light=true){
        Ribbon(a,b,.185f,21,1,.235f);
        if(!light)return;
        var glow=Create(9,b,.15f);glow.transform.localScale=Vector3.one*.3f;
        glow.Illuminate(new Color(.04f,.64f,1),9,3);
        Burst(b,3,6,.39f,.54f);
    }
    internal static void Blade(Vector3 p,Vector3 d){
        var f=Create(2,p,.47f,80);
        Vector3 Rim(float u)=>Quaternion.Euler(0,(u-.5f)*151,0)*d.normalized;
        Vector3 At(float u)=>Rim(u)*4.95f+Vector3.up*(.43f+1.88f*u*u);
        Vector3 Lip(float u)=>(Rim(u)*1.38f+Vector3.up*.86f)*Mathf.Sin(Mathf.PI*u);
        for(int i=0;i<80;i++){
            float u=i/80f,v=(i+1)/80f;
            f.Span(i,At(u),Lip(u),At(v),Lip(v));
            if(i%12==6){Burst(p+At(u),3,8,.47f,.91f);Burst(p+At(u),4,1,.72f,.37f);}
        }
        f.Upload();f.mesh.uv=f.uv;
        f.Illuminate(new Color(1,.28f,.036f),19,6);
        f.lamp.transform.position=p+At(.5f)+Vector3.up;
    }
    static void Burst(Vector3 p,int m,int n,float duration,float speed){
        if(Application.isMobilePlatform)n=Mathf.Max(1,n*2/3);
        var f=Create(m,p,duration,n);f.origin=new Vector3[n];f.velocity=new Vector3[n];
        for(int i=0;i<n;i++){
            var d=Quaternion.Euler(0,(i+R())*360/n,0)*Vector3.forward;
            f.origin[i]=d*.16f;
            f.velocity[i]=(d*(3+R()*9)+Vector3.up*(2+R()*9))*speed;
        }
        f.Particles(0,0);
    }
    void Particles(float dt,float h){
        var view=View();var right=Vector3.Cross(Vector3.up,view).normalized;var up=Vector3.Cross(view,right);
        for(int i=0;i<count;i++){
            var v=velocity[i];
            if(mode==4){
                var pos=v*age/(1+age*2.9f)+Vector3.up*age*.48f;
                float w=(.21f+.83f*Mathf.Sqrt(h))*(.74f+.11f*(i%5));
                var rot=Quaternion.AngleAxis(i*119+age*52,view);
                Quad(i,pos,rot*right*w,rot*up*w);
            }else{
                v.y-=27*dt;origin[i]+=dt*v;
                float floor=.045f-transform.position.y;
                if(origin[i].y<floor){origin[i].y=floor;v.y=Mathf.Abs(v.y)*.48f;v*=.79f;}
                velocity[i]=v;
                Quad(i,origin[i],v*.026f,Vector3.Cross(view,v).normalized*(.032f+.008f*(i%3)));
            }
        }
        Upload();
    }
    internal static void Weld(Vector3 p)=>Burst(p,3,18,.52f,1);
    internal static void Wave(Vector3 p,float radius){
        var air=Create(6,p+Vector3.up*.05f,.35f);air.size=radius*1.04f;
    }
    internal static void Blast(Vector3 p,float radius,bool molten=false){
        p.y=.055f;
        var mark=Create(5,p,6);mark.transform.localScale=Vector3.one*Mathf.Min(radius,4.6f);
        mark.transform.rotation=Quaternion.Euler(0,360*R(),0);
        Wave(p,radius);
        var flash=Create(9,p+Vector3.up*.15f,.24f);flash.transform.localScale=Vector3.one*radius*.86f;
        flash.Illuminate(new Color(1,.52f,.19f),42,8);
        Burst(p,4,21,1.25f,1.42f);Burst(p+Vector3.up*.31f,3,62,.89f,1.72f);
        for(int i=0;i<(Application.isMobilePlatform?8:19);i++){
            var rock=Create(7,p,1.84f);
            var pts=new Vector3[24];var coords=new Vector2[24];var ix=new int[132];
            for(int j=0;j<24;j++){
                float a=(j%8)*Mathf.PI*.25f;
                pts[j]=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(j/8==1?1:.68f)*(1+R()*.32f)+Vector3.up*((j/8-1)*.64f+R()*.2f);
                coords[j]=new Vector2(j%8*.12f,j/8*.5f);
            }
            int l=0;
            void Tri(int a,int b,int c){ix[l++]=a;ix[l++]=b;ix[l++]=c;}
            for(int j=0;j<16;j++){int k=j/8*8+(j+1)%8;Tri(j,k,j+8);Tri(k,k+8,j+8);}
            
            for(int j=1;j<7;j++){Tri(0,j,j+1);Tri(16,j+17,j+16);}
            rock.mesh.Clear();rock.mesh.vertices=pts;rock.mesh.uv=coords;rock.mesh.triangles=ix;
            rock.size=.052f+.043f*(i%3);rock.transform.localScale=Vector3.one*rock.size;
            rock.speed=Quaternion.Euler(0,i*137,0)*Vector3.forward*(2+R()*6)+Vector3.up*(3+R()*7);
        }
    }
    Vector3 speed;
    void Update(){
        float dt=Time.unscaledDeltaTime;age+=dt;
        float h=age/life;
        if(h>=1){Destroy(gameObject);return;}
        Phase(h);
        if(lamp)lamp.intensity=size*Mathf.Pow(1-h,3)*(lamp.color.b>.8f?.77f+.23f*Mathf.Sin(age*113):1);
        if(mode==2)transform.rotation=Quaternion.Euler(0,-9*h,0);
        if(mode==3||mode==4)Particles(dt,h);
        if(mode==6)transform.localScale=Vector3.one*size*(1-(1-h)*(1-h));
        if(mode==7){
            speed.y-=dt*24;var p=transform.position+speed*dt;
            if(age<1.5f&&p.y<size){p.y=size;speed.y=Mathf.Abs(speed.y)*.5f;speed*=.7f;}
            transform.position=p;transform.Rotate(new Vector3(411,276,633)*dt*(1-h));
        }
    }
    void OnDestroy(){if(mesh)Destroy(mesh);}
}
}
