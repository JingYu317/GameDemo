using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace NightShift
{
    // A single premultiplied pass for flying scale, water vapour and the pressure front.
    // Positions are in world space. Never take random samples from the combat simulation.
    internal sealed class SlagBurst : MonoBehaviour
    {
        struct Grain
        {
            internal Vector3 p,v;
            internal float life,age,r,turn;
            internal int kind;
            internal Color tint;
            internal bool bounced,show;
        }
        const int Capacity=480;
        readonly Grain[] grains=new Grain[Capacity];
        readonly List<Vector3> vertices=new List<Vector3>(Capacity*4);
        readonly List<Vector4> coords=new List<Vector4>(Capacity*4);
        readonly List<Color> colors=new List<Color>(Capacity*4);
        readonly List<int> faces=new List<int>(Capacity*6);
        int count;
        uint seed=43847;
        Mesh mesh;
        Material material;
        static SlagBurst current;
        static readonly Color Gold=new Color(3.2f,1.06f,.12f);
        static readonly Color Mist=new Color(.35f,.43f,.50f,.55f);
        static readonly Color Ash=new Color(.088f,.073f,.068f,.58f);
        static SlagBurst Get()
        {
            if(current!=null)return current;
            var go=new GameObject("Hot scale",typeof(MeshFilter),typeof(MeshRenderer));
            var fx=go.AddComponent<SlagBurst>();
            current=fx;
            fx.mesh=new Mesh { name="Pooled hot fragments" };
            fx.mesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh=fx.mesh;
            fx.material=new Material(Resources.Load<Shader>("ShiftSlag"));
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=fx.material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            return fx;
        }
        void OnDestroy()
        {
            if(current==this)current=null;
            Destroy(mesh); Destroy(material);
        }
        internal static void Clear()
        {
            if(current==null)return;
            current.count=0; current.mesh.Clear(); current.enabled=false;
        }
        float Roll(float low,float high)
        {
            seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;
            return Mathf.Lerp(low,high,(seed&65535)/65535f);
        }
        void Add(int kind,Vector3 p,Vector3 v,float r,float life,Color tint,bool show=false)
        {
            if(count>=Capacity)return;
            enabled=true;
            grains[count++]=new Grain {p=p,v=v,r=r,life=life,kind=kind,tint=tint,turn=Roll(0,6.28f),show=show};
        }
        internal static void Strike(Vector3 at,Vector3 axis,float force,bool spread=false,bool show=false,int layer=0)
        {
            if(FluxFX.Landing)return;
            var fx=Get();
            if(fx.gameObject.layer!=layer) { Clear(); fx.gameObject.layer=layer; }
            float k=Mathf.Clamp(force,.42f,2.4f);
            if(!spread && fx.count>Capacity-100)return;
            if(spread && !show)
                fx.Add(1,new Vector3(at.x,.096f,at.z),Vector3.zero,k*1.72f,.45f,new Color(2.62f,.69f,.06f,.94f));
            if(spread)
                for(int j=0;j<7;j++)
                {
                    float theta=j*6.283f/7;
                    Vector3 dir=new Vector3(Mathf.Sin(theta),.32f,Mathf.Cos(theta));
                    fx.Add(3,at+dir*(k*.87f),Vector3.zero,.71f*k,.16f,new Color(2.4f,.58f,.07f,.89f),show);
                }
            fx.Add(3,at,Vector3.zero,1.27f*k,.119f,new Color(4.5f,2.16f,.65f,.94f),show);
            int total=spread?36:force<.74f?6:15;
            for(int i=0;i<total;i++)
            {
                float a=fx.Roll(0,6.283f);
                var ray=new Vector3(Mathf.Cos(a),fx.Roll(.16f,1.24f),Mathf.Sin(a));
                if(!spread)ray=ray*.66f+axis.normalized*.87f;
                ray.y=Mathf.Max(.1f,ray.y);
                float speed=fx.Roll(5.4f,13.2f)*Mathf.Sqrt(k);
                fx.Add(0,at+ray*(spread?.46f*k:.15f),ray*speed,fx.Roll(.035f,.073f)*Mathf.Sqrt(k),fx.Roll(.27f,.84f),
                    i%3==0?new Color(3.4f,2.1f,.63f):Gold,show);
                if(spread && i%6==0)
                    fx.Add(2,at+ray*(.65f*k),ray*1.3f+Vector3.up*.48f,k*fx.Roll(.42f,.88f),fx.Roll(.51f,1.17f),Ash,show);
            }
        }
        internal static void Vent(Vector3 at,Vector3 direction)
        {
            if(FluxFX.Landing)return;
            var fx=Get();
            if(fx.gameObject.layer!=0) { Clear(); fx.gameObject.layer=0; }
            Vector3 jet=direction.sqrMagnitude>.01f?direction.normalized:Vector3.up;
            for(int i=0;i<8;i++)
            {
                var steam=jet*fx.Roll(.8f,3.7f)+Vector3.up*fx.Roll(.64f,2.7f)+Vector3.right*fx.Roll(-.78f,.78f);
                fx.Add(2,at,steam,fx.Roll(.27f,.54f),fx.Roll(.34f,.82f),Mist);
            }
        }
        void Quad(Vector3 p,Vector3 x,Vector3 y,Color c,int kind,float t)
        {
            int i=vertices.Count;
            vertices.Add(p-x-y);vertices.Add(p+x-y);vertices.Add(p+x+y);vertices.Add(p-x+y);
            coords.Add(new Vector4(-1,-1,kind,t));coords.Add(new Vector4(1,-1,kind,t));
            coords.Add(new Vector4(1,1,kind,t));coords.Add(new Vector4(-1,1,kind,t));
            colors.Add(c);colors.Add(c);colors.Add(c);colors.Add(c);
            faces.Add(i);faces.Add(i+1);faces.Add(i+2);faces.Add(i);faces.Add(i+2);faces.Add(i+3);
        }
        void LateUpdate()
        {
            Camera cam=Camera.main;
            if(cam==null)return;
            var tr=cam.transform;
            Vector3 right=tr.right,up=tr.up,view=tr.forward;
            vertices.Clear();coords.Clear();colors.Clear();faces.Clear();
            for(int i=0;i<count;i++)
            {
                ref Grain g=ref grains[i];
                float dt=g.show?Time.unscaledDeltaTime:Time.deltaTime;
                g.age+=dt;
                if(g.age>=g.life){grains[i--]=grains[--count];continue;}
                float t=g.age/g.life;
                var c=g.tint;
                c.a*=1-t*t;
                if(g.kind==0)
                {
                    g.v*=Mathf.Exp(-1.65f*dt);
                    g.v.y-=21*dt;
                    g.p+=g.v*dt;
                    if(g.p.y<.075f && g.v.y<0)
                    {
                        if(g.bounced){g.age=g.life;continue;}
                        g.bounced=true;
                        g.p.y=.075f;g.v*=.58f;g.v.y*=-.66f;
                    }
                    var dir=Vector3.ProjectOnPlane(g.v,view);
                    var across=Vector3.Cross(view,dir).normalized*g.r*(1-.53f*t);
                    c.g*=1-.88f*t;c.b*=1-t;
                    Quad(g.p,dir*.046f+dir.normalized*.048f,across,c,0,t);
                }
                else if(g.kind==1)
                {
                    float size=g.r*(1-Mathf.Pow(1-t,4));
                    Quad(g.p,Vector3.right*size,Vector3.forward*size,c,1,t);
                }
                else if(g.kind==2)
                {
                    g.p+=g.v*dt;
                    g.v*=Mathf.Exp(-2.4f*dt);g.v.y+=1.16f*dt;
                    float s=g.r*(.3f+1.29f*t),angle=g.turn+t*1.14f;
                    var x=s*(Mathf.Cos(angle)*right+Mathf.Sin(angle)*up);
                    c.a*=Mathf.Clamp01(t*8);
                    Quad(g.p,x,Vector3.Cross(view,x),c,2,t);
                }
                else
                {
                    c.a*=1-t;
                    Quad(g.p,right*g.r*(1+t),up*g.r,c,3,t);
                }
            }
            mesh.Clear();
            if(count==0){enabled=false;return;}
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,coords);
            mesh.SetTriangles(faces,0,true);
        }
    }
}
