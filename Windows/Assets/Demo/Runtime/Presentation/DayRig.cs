using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace NightShift {
 internal sealed class DayRig:MonoBehaviour {
    sealed class Part {
        public string name;
        public Vector3 pivot;
        public Mesh mesh;
    }
    static readonly Dictionary<string,Part[]> models=new Dictionary<string,Part[]>();
    static Part[] Load(string id){
        if(models.TryGetValue(id,out var parts)&&parts[0].mesh)return parts;
        var asset=Resources.Load<TextAsset>("NightShift/Shear02/"+id);
        using var b=new BinaryReader(new MemoryStream(asset.bytes));
        parts=new Part[b.ReadInt32()];
        for(int k=0;k<parts.Length;k++){
            var p=parts[k]=new Part();
            p.name=System.Text.Encoding.ASCII.GetString(b.ReadBytes(16)).TrimEnd('\0');
            p.pivot=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
            int n=b.ReadInt32();
            var raw=b.ReadBytes(n*36);
            var mesh=p.mesh=new Mesh{name=id+"."+p.name,indexFormat=IndexFormat.UInt32};
            mesh.SetVertexBufferParams(n,new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Normal),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
            mesh.SetVertexBufferData(raw,0,0,raw.Length);
            var indices=new int[n];for(int j=0;j<n;j++)indices[j]=j;
            mesh.triangles=indices;mesh.RecalculateBounds();mesh.RecalculateTangents();
        }
        models[id]=parts;
        return parts;
    }
    internal static Transform Place(Transform parent,string id,float x,float z,float scale,float angle=0,bool solid=true){
        var root=ShiftWorld.Node(parent,id,new Vector3(x,0,z));
        root.localScale=Vector3.one*scale;
        root.localRotation=Quaternion.Euler(0,angle,0);
        if(!id.StartsWith("PH/")){
            CcRig.Mount(root,id);return root;
        }
        var m=ShearAssets.Finish(id);
        foreach(var p in Load(id)){
            var obj=ShiftWorld.Node(root,p.name,p.pivot).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=p.mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=m;
            if(solid){
                var box=obj.AddComponent<BoxCollider>();
                box.center=p.mesh.bounds.center;box.size=p.mesh.bounds.size*.92f;
                Contact(root,box.center,box.size.x*1.16f,box.size.z*1.2f);
            }
        }
        return root;
    }
    static Material occlusion;
    static Mesh patch;
    internal static void Contact(Transform parent,Vector3 offset,float width,float depth){
        if(!patch){
            patch=new Mesh{name="Contact mask"};
            patch.vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)};
            patch.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            patch.triangles=new[]{0,1,2,2,3,0};patch.RecalculateNormals();
        }
        if(!occlusion)occlusion=new Material(Resources.Load<Shader>("NightShift/Shear02/Footprint"));
        var o=ShiftWorld.Node(parent,"Contact",new Vector3(offset.x,.039f,offset.z));
        o.localScale=new Vector3(width,1,depth);
        o.gameObject.AddComponent<MeshFilter>().sharedMesh=patch;
        var r=o.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=occlusion;r.shadowCastingMode=ShadowCastingMode.Off;
    }
    internal static void Paint(Transform obj,Color color){
        var block=new MaterialPropertyBlock();block.SetColor("_Dye",color);
        foreach(var r in obj.GetComponentsInChildren<MeshRenderer>())r.SetPropertyBlock(block);
    }
    internal static Mesh Pipe=>Load("PH/modular_industrial_pipes_01")[0].mesh;
    internal static float Size(string id)=>id switch{
        "Crusher"=>3.98f,"Guard"=>2.39f,"Medic"=>2.04f,"Rivet"=>2.27f,"Dash"=>1.67f,_=>1.96f
    };
    internal static void Dress(DemoEnemy e,DemoGame g,bool elite=false){
        if(!e||e.Body.Role==EnemyRole.Boss||e.GetComponent<DayRig>())return;
        var role=e.Body.Role;
        string id=elite?"Crusher":role switch {
            EnemyRole.Chaser=>"Saw", EnemyRole.Dasher=>"Dash", EnemyRole.Gunner=>"Rivet",
            EnemyRole.Shield=>"Guard", EnemyRole.Repair=>"Medic", _=>null};
        if(id==null)return;
        foreach(var r in e.GetComponentsInChildren<MeshRenderer>(true)){
            var top=r.transform;
            while(top.parent&&top.parent!=e.transform&&top!=e.transform)top=top.parent;
            if(top.name!="StatusGauge"&&top.name!="ContactShadow"&&top.name!="BossWarningAura")r.forceRenderingOff=true;
        }
        var rig=e.gameObject.AddComponent<DayRig>();
        rig.game=g;rig.motion=e.GetComponent<DemoModelMotion>();
        rig.last=e.transform.position;
        float scale=Size(id);
        rig.skin=Place(e.transform,id,0,0,scale/Mathf.Max(.01f,e.transform.lossyScale.x),0,false);
        rig.robot=rig.skin.GetComponentInChildren<CcRig>();
        rig.surface=rig.robot.GetComponent<SkinnedMeshRenderer>();
        rig.block.SetColor("_Dye",Color.white);
    }
    Transform skin;
    DemoGame game;
    DemoModelMotion motion;
    SkinnedMeshRenderer surface;
    CcRig robot;
    MaterialPropertyBlock block=new MaterialPropertyBlock();
    Vector3 last;
    float t,step,glint;
    float emerge;
    Vector3 entrance;
    internal void Emerge(int side,Vector3 mouth){
        if(!skin)return;
        emerge=.38f;
        entrance=mouth+(side>0?Vector3.forward*.95f:Vector3.down*1.82f);
        skin.position=entrance;
    }
    internal void Flash(){glint=.095f;}
    void LateUpdate(){
        if(!skin||!game.Playing)return;
        float dt=Time.deltaTime;
        t+=dt;
        if(emerge>0){
            emerge=Mathf.Max(0,emerge-dt);
            float phase=1-emerge/.38f;
            if(entrance.y<0 && phase<.58f)
                skin.position=entrance+Vector3.up*1.82f*Mathf.SmoothStep(0,1,phase/.58f);
            else{
                float amount=entrance.y<0?(phase-.58f)/.42f:phase;
                skin.position=Vector3.Lerp(entrance.y<0?entrance+Vector3.up*1.82f:entrance,transform.position,Mathf.SmoothStep(0,1,amount));
            }
        }
        float distance=(transform.position-last).magnitude;
        last=transform.position;step+=distance*3;
        float power=motion?motion.VisualWindup:0;
        block.SetFloat("_Charge",power+.055f*(1+Mathf.Sin(t*14)));
        glint=Mathf.Max(0,glint-dt);block.SetFloat("_Flash",glint*12);
        surface.SetPropertyBlock(block);
        robot.Animate(t,step/3,distance>.001f,power,motion&&motion.VisualStrike);
    }
 }
}
