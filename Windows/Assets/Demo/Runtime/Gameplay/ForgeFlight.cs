using UnityEngine;
namespace NightShift {
internal sealed class ImpactFlash:MonoBehaviour {
    internal Light lamp;
    float t;
    void Update(){t+=Time.unscaledDeltaTime;lamp.intensity=65*Mathf.Pow(Mathf.Clamp01(1-t/.36f),2);if(t>=.36f)Destroy(gameObject);}
}
internal sealed class ShockLift:MonoBehaviour {
    internal Vector3 origin,direction;internal Quaternion rest;
    float t;
    void LateUpdate(){
        t=Mathf.Min(1,t+Time.deltaTime/.82f);
        transform.localPosition=origin+Vector3.up*(15*t*(1-t))+direction*Mathf.Sin(t*Mathf.PI);
        transform.localRotation=rest*Quaternion.Euler(360*t,0,0);
        if(t>=1)Destroy(this);
    }
}
internal sealed class ForgeFlight:MonoBehaviour{
    Vector3 origin,velocity,scale;
    float age,life;
    bool ring;
    static Mesh chip;
    static Material concrete;
    static System.Random rng=new System.Random(723);
    static float R()=> (float)rng.NextDouble();
    static readonly Color ember=new Color(4,.43f,.055f),core=new Color(6,3,1);
    internal void Launch(Vector3 v,float duration,bool expand=false){
        origin=transform.position;scale=transform.localScale;velocity=v;life=duration;ring=expand;
    }
    void Update(){
        age+=Time.unscaledDeltaTime;float t=age/life;
        if(t>=1){Destroy(gameObject);return;}
        if(ring){transform.localScale=scale*(1-Mathf.Pow(1-t,3));var l=GetComponent<LineRenderer>();l.widthMultiplier=.127f*(1-t*t);return;}
        transform.position=origin+velocity*age-Vector3.up*12*age*age;
        transform.Rotate(320*Time.unscaledDeltaTime,170*Time.unscaledDeltaTime,0);
        transform.localScale=scale*(1-t*t*t);
    }
    internal static LineRenderer Line(int count,Color color,float width,float ttl){
        var o=new GameObject("Filament");var l=o.AddComponent<LineRenderer>();
        l.positionCount=count;l.useWorldSpace=false;l.sharedMaterial=DemoGeometry.Material(color);l.widthMultiplier=width;l.numCornerVertices=2;
        if(ttl>0)Destroy(o,ttl);return l;
    }
    static Mesh Solid(){
        int n=5; var v=new Vector3[n*4];var tri=new int[(n-1)*24+12];int h=0;
        void Side(int a,int b,int c,int d){tri[h++]=a;tri[h++]=b;tri[h++]=c;tri[h++]=c;tri[h++]=d;tri[h++]=a;}
        for(int i=0;i<n;i++){
            float u=i/(n-1f),a=(u-.5f)*2.9f,k=.018f+Mathf.Sin(u*Mathf.PI);
            Vector3 dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
            var p=new Vector3(0,u-.5f,0);
            for(int j=0;j<4;j++){
                int q=i*4+j;float phi=j*Mathf.PI*.5f;
                v[q]=p+(new Vector3(Mathf.Cos(phi),0,Mathf.Sin(phi))*(.3f+.4f*R()))*k;
                if(i>0){int r=4*i+(j+1)%4;Side(q-4,r-4,r,q);}
            }
        }
        int m=n*4;Side(3,2,1,0);Side(m-4,m-3,m-2,m-1);
        var mesh=new Mesh();mesh.vertices=v;mesh.triangles=tri;mesh.RecalculateNormals();return mesh;
    }
    static GameObject Body(Vector3 p,Mesh mesh,Material mat,float size){
        var o=new GameObject("Forged");o.transform.position=p;o.transform.localScale=Vector3.one*size;
        o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=mat;return o;
    }
    Mesh scrap;
    void OnDestroy(){if(scrap)Destroy(scrap);}
    internal static void Wreck(SkinnedMeshRenderer source,Vector3 d){
        var shell=new Mesh();source.BakeMesh(shell,true);shell.RecalculateBounds();
        var tr=source.transform;
        var o=Body(tr.position+Vector3.up*.6f,shell,source.sharedMaterial,1);
        o.transform.rotation=tr.rotation;
        var fall=o.AddComponent<ForgeFlight>();fall.scrap=shell;
        fall.Launch(d*5+Vector3.up*(8+R()*3),.84f);
    }
    internal static void Blast(Vector3 p,float radius,bool molten=false){
        if(!chip)chip=Solid();
        if(!concrete){concrete=new Material(Shader.Find("Universal Render Pipeline/Lit"));concrete.color=new Color(.28f,.25f,.23f);}
        for(int i=0;i<(molten?10:31);i++){
            var d=Quaternion.Euler(0,137.5f*i,0)*Vector3.forward;
            float y=3+R()*7;
            var o=Body(p+Vector3.up*.19f,chip,molten?DemoGeometry.Material(ember):concrete,(.12f+.36f*R())*(molten?.43f:1));
            o.AddComponent<ForgeFlight>().Launch(d*(radius*(.45f+R()))+Vector3.up*y,y/12);
            if(i%3==0)DemoEffects.Vent(p+d*radius*.33f,Vector3.up);
        }
        if(molten)return;
        var burst=new GameObject("Impact light");burst.transform.position=p+Vector3.up*1.8f;
        var lit=burst.AddComponent<Light>();lit.color=new Color(1,.49f,.16f);lit.range=radius*1.33f;
        burst.AddComponent<ImpactFlash>().lamp=lit;
        for(int j=0;j<3;j++){
            var l=Line(96,j==0?new Color(2,1.2f,.52f):new Color(.95f,.91f,.79f),.07f,0);
            l.loop=true;l.transform.position=p+Vector3.up*.09f;l.transform.localScale=Vector3.one*radius*(1-.14f*j);
            for(int i=0;i<96;i++)l.SetPosition(i,Quaternion.Euler(0,i*3.75f,0)*Vector3.forward+Vector3.up*(j*.54f+.15f+.15f*Mathf.Sin(i*.59f+j))/radius);
            l.gameObject.AddComponent<ForgeFlight>().Launch(Vector3.zero,.52f+j*.11f,true);
        }
        for(int j=0;j<11;j++){
            var l=Line(8,new Color(.075f,.054f,.042f),.064f,6);l.endWidth=.005f;
            for(int i=0;i<8;i++)l.SetPosition(i,p+Vector3.up*.052f+Quaternion.Euler(0,j*137+R()*10,0)*Vector3.forward*(.08f*radius*i));
        }
    }
}
}
