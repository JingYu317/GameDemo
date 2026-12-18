using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace NightShift {
 // Runtime view of one packed Quaternius skin. Mesh and sampled local poses are shared.
 internal sealed class CcRig : MonoBehaviour {
    struct Pose { public Vector3 position,scale; public Quaternion rotation; }
    sealed class Clip { public float duration; public int frames; public Pose[] keys; }
    sealed class Model {
        public Mesh mesh;
        public int[] parents,bones;
        public Clip[] actions=new Clip[3];
        public Bounds rest;
        public Model(string id){
            var src=Resources.Load<TextAsset>("NightShift/Shear02/Bots/"+id);
            using var b=new BinaryReader(new MemoryStream(src.bytes));
            int[] ArrayOfInts(){
                var a=new int[b.ReadInt32()];
                for(int i=0;i<a.Length;i++)a[i]=b.ReadInt32();
                return a;
            }
            float F()=>b.ReadSingle();
            Vector3 V()=>new Vector3(F(),F(),F());
            parents=ArrayOfInts();bones=ArrayOfInts();
            var bind=new Matrix4x4[bones.Length];
            for(int i=0;i<bind.Length;i++)for(int j=0;j<16;j++)bind[i][j]=F();
            int n=b.ReadInt32();
            var points=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var weights=new BoneWeight[n];
            for(int i=0;i<n;i++){
                points[i]=V();normals[i]=V();uv[i]=new Vector2(F(),F());
                weights[i]=new BoneWeight{boneIndex0=(int)F(),boneIndex1=(int)F(),boneIndex2=(int)F(),boneIndex3=(int)F(),
                    weight0=F(),weight1=F(),weight2=F(),weight3=F()};
            }
            mesh=new Mesh{name="CC0 "+id,vertices=points,normals=normals,uv=uv,triangles=ArrayOfInts(),bindposes=bind,boneWeights=weights};
            mesh.RecalculateTangents();
            var sensor=Resources.Load<TextAsset>("NightShift/Shear02/Bots/"+id+".sensor").bytes;
            var mask=new Color32[n];
            for(int i=0;i<n;i++)mask[i]=new Color32(sensor[i*3],sensor[i*3+1],sensor[i*3+2],255);
            mesh.colors32=mask;
            for(int j=0;j<actions.Length;j++){
                var c=actions[j]=new Clip{duration=F(),frames=b.ReadInt32()};
                c.keys=new Pose[c.frames*parents.Length];
                for(int i=0;i<c.keys.Length;i++)
                    c.keys[i]=new Pose{position=V(),rotation=new Quaternion(F(),F(),F(),F()),scale=V()};
            }
        }
    }
    static readonly Dictionary<string,Model> cache=new Dictionary<string,Model>();
    Model model;
    Transform[] joints;
    float attack=-1;
    bool striking;
    internal static CcRig Mount(Transform root,string id){
        var pivot=ShiftWorld.Node(root,"CC0 "+id,Vector3.zero);
        var rig=pivot.gameObject.AddComponent<CcRig>();
        if(!cache.TryGetValue(id,out var m)||!m.mesh)cache[id]=m=new Model(id);
        rig.model=m;
        var nodes=rig.joints=new Transform[m.parents.Length];
        for(int i=0;i<nodes.Length;i++)nodes[i]=ShiftWorld.Node(pivot,"Joint "+i,Vector3.zero);
        for(int i=0;i<nodes.Length;i++)if(m.parents[i]>=0)nodes[i].SetParent(nodes[m.parents[i]],false);
        rig.Sample(0,0);
        var skin=pivot.gameObject.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh=m.mesh;skin.bones=System.Array.ConvertAll(m.bones,i=>nodes[i]);
        skin.rootBone=pivot;skin.quality=SkinQuality.Bone4;
        skin.sharedMaterial=ShearAssets.Finish("Bots/"+id);
        skin.sharedMaterial.SetVector("_Sensor",id switch {
            "Crusher"=>new Vector4(.051f,.938f,.72f,.023f),
            "Guard"=>new Vector4(0,.81f,.414f,.034f),
            "Medic"=>new Vector4(0,.735f,.61f,.047f),
            "Saw"=>new Vector4(.113f,.708f,.803f,.042f),
            "Rivet"=>new Vector4(0,.88f,.906f,.031f),
            _=>new Vector4(0,.50f,.78f,.043f)
        });
        if(m.rest.size.y<=0){
            var bytes=Resources.Load<TextAsset>("NightShift/Shear02/Bots/"+id+".bounds");
            using var reader=new BinaryReader(new MemoryStream(bytes.bytes));
            Vector3 ReadPoint()=>new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            m.rest.SetMinMax(ReadPoint(),ReadPoint());
        }
        var box=m.rest;var size=box.size;
        float scale=1/Mathf.Max(size.x,Mathf.Max(size.y,size.z));
        pivot.localScale=Vector3.one*scale;
        pivot.localPosition=-scale*new Vector3(box.center.x,box.min.y,box.center.z)+Vector3.up*(id=="Dash"?.32f:.016f);
        skin.localBounds=new Bounds(box.center,size+Vector3.one/scale);
        DayRig.Contact(root,Vector3.zero,Mathf.Max(.46f,size.x*scale*.79f),Mathf.Max(.36f,size.z*scale*.82f));
        return rig;
    }
    void Sample(int index,float time){
        var c=model.actions[index];
        float at=Mathf.Clamp01(time)*(c.frames-1);
        int k=Mathf.Min((int)at,c.frames-2);
        float f=at-k;
        for(int i=0;i<joints.Length;i++){
            int start=k*joints.Length+i;
            var a=c.keys[start];var b=c.keys[start+joints.Length];var node=joints[i];
            node.SetLocalPositionAndRotation(Vector3.Lerp(a.position,b.position,f),Quaternion.Slerp(a.rotation,b.rotation,f));
            node.localScale=Vector3.Lerp(a.scale,b.scale,f);
        }
    }
    internal void Animate(float t,float stride,bool walking,float windup,bool strike){
        if(strike&&!striking)attack=.36f;
        striking=strike;
        if(windup>.015f){Sample(2,.37f*windup);attack=.37f;}
        else if(attack>=0){
            Sample(2,attack);attack+=Time.deltaTime/.49f;if(attack>=1)attack=-1;
        }else Sample(walking?1:0,Mathf.Repeat(walking?stride/2.7f:t/model.actions[0].duration,1));
    }
 }
}

