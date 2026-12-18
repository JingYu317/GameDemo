using UnityEngine;
using System.Collections.Generic;
namespace NightShift {
 internal sealed partial class ShearFX {
    struct Slag {
        public Vector3 p,v;
        public float life,age;
        public Color tint;
    }
    readonly List<Slag> shavings=new List<Slag>(512);
    readonly List<Vector3> points02=new List<Vector3>(2400);
    readonly List<Color> tints02=new List<Color>(2400);
    readonly List<Vector2> uv02=new List<Vector2>(2400);
    readonly List<int> tris02=new List<int>(3600);
    FoundryFxSurface cinders;
    void Streak02(Vector3 a,Vector3 b,float width,Color c){
        var across=Vector3.Cross(b-a,new Vector3(0,-.695f,.719f)).normalized*width;
        int k=points02.Count;
        points02.Add(a-across);points02.Add(a+across);points02.Add(b+across);points02.Add(b-across);
        uv02.Add(Vector2.zero);uv02.Add(Vector2.up);uv02.Add(Vector2.one);uv02.Add(Vector2.right);
        for(int i=0;i<4;i++)tints02.Add(c);
        tris02.Add(k);tris02.Add(k+1);tris02.Add(k+2);tris02.Add(k+2);tris02.Add(k+3);tris02.Add(k);
    }
    internal void Filament(BeastMotion rig,Vector3 target,float load){
        if(!rig)return;
        var start=rig.Optic02;
        var right=Vector3.Cross(Vector3.up,target-start).normalized;
        var prev=start;
        for(int i=1;i<=32;i++){
            float u=i/32f;
            var p=Vector3.Lerp(start,target,u)+Mathf.Sin(u*Mathf.PI)*(Vector3.up*(.68f+.21f*Mathf.Sin(i*4+Time.time*74))+right*(Mathf.Cos(i*1.38f+Time.time*41)*.24f));
            Streak02(prev,p,.071f*load,ion);
            prev=p;
        }
        Emit(glow,start,Vector3.zero,ion,.76f,.068f);
    }
    void TickSlag(){
        if(!filings)return;
        if(!cinders)cinders=FoundryFxSurface.Create(transform,"Hot spall",plasma);
        float dt=Mathf.Min(.04f,Time.deltaTime);
        for(int i=shavings.Count-1;i>=0;i--){
            var s=shavings[i];s.age+=dt;
            if(s.age>=s.life){shavings.RemoveAt(i);continue;}
            s.v.y-=24*dt;
            s.p+=s.v*dt;
            if(s.p.y<.09f){
                s.p.y=.09f;s.v.y=-s.v.y*.46f;s.v.x*=.68f;s.v.z*=.68f;
            }
            var tip=s.p+s.v*.015f;
            var tail=s.p-s.v*.018f;tail.y=Mathf.Max(.08f,tail.y);
            Streak02(tail,tip,.046f*Mathf.Sqrt(1-s.age/s.life),s.tint);
            shavings[i]=s;
        }
        var mesh=cinders.Mesh;mesh.Clear(false);
        mesh.SetVertices(points02);mesh.SetColors(tints02);mesh.SetUVs(0,uv02);mesh.SetTriangles(tris02,0,true);
        points02.Clear();tints02.Clear();uv02.Clear();tris02.Clear();
    }
 }
}
