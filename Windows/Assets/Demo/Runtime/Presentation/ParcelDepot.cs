using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
namespace NightShift
{
    // Interleaved mesh stream from Blender, with one batch per building zone.
    internal static class ParcelDepot
    {
        const string Path="NightShift/SortingA/";
        static Mesh[] sections;
        static string loaded;
        internal static string Folder(int stage) => stage==1?Path:Path+"L"+stage.ToString("00")+"/";
        static int[] roles;
        [System.Serializable] internal struct Install { public float x,z,span; }
        [System.Serializable] internal class Rig{public Install[] arms, belts;}
        static Material surface;
        static Texture2D Data(string id,bool tile)
        {
            var blob=Resources.Load<TextAsset>((tile?Path:loaded)+id);
            var stream=new BinaryReader(new MemoryStream(blob.bytes));
            int w=stream.ReadInt32(),h=stream.ReadInt32();
            var map=new Texture2D(w,h,TextureFormat.RGBA32,true,true){
                name=id,filterMode=FilterMode.Trilinear,anisoLevel=8,
                wrapMode=tile?TextureWrapMode.Repeat:TextureWrapMode.Clamp};
            map.SetPixelData(stream.ReadBytes(w*h*4),0);
            map.Apply(true,true);
            stream.Dispose();
            Resources.UnloadAsset(blob);
            return map;
        }
        static void Read()
        {
            bool continuous=loaded=="NightShift/Shear02/";
            var shader=Resources.Load<Shader>(continuous?loaded+"Site":loaded.StartsWith("NightShift/BranchB/")?"NightShift/BranchB/Branch":Path+"Depot");
            surface=new Material(shader){name="Sorting line • tempered steel"};
            var scale=Resources.Load<Texture2D>(Path+"MillScale");
            scale.anisoLevel=8;
            scale.filterMode=FilterMode.Trilinear;
            surface.SetTexture("_BaseMap",scale);
            if(surface.HasProperty("_Plate")) surface.SetTexture("_Plate",Resources.Load<Texture2D>("NightShift/BranchB/Plate"));
            if(continuous){
                ShearAssets.Bind(surface,"modular_factory_facade/trim_01_",true);
                foreach(string name in new[]{"Grime","Runway","Abrasion","PressStencil"})
                    surface.SetTexture("_"+name,Resources.Load<Texture2D>(loaded+name));
                foreach(var key in new[]{"_Plate","_BaseMap","_Trim","_Arm","_Norm"}){
                    var tex=surface.GetTexture(key);
                    if(tex.wrapMode==TextureWrapMode.Repeat)continue;
                    var local=Object.Instantiate(tex);local.wrapMode=TextureWrapMode.Repeat;surface.SetTexture(key,local);
                }
            }
            surface.SetTexture("_Field",Data("Beam",false));
            surface.SetTexture("_Surface",Data("Surface",true));
            var asset=Resources.Load<TextAsset>(loaded+"Deck");
            using(var reader=new BinaryReader(new MemoryStream(asset.bytes))){
                sections=new Mesh[reader.ReadInt32()];
                roles=new int[sections.Length];
                for(int i=0;i<sections.Length;i++){
                    roles[i]=reader.ReadInt32();
                    int n=reader.ReadInt32(),count=reader.ReadInt32();
                    var mesh=sections[i]=new Mesh{name="Depot sector "+i,indexFormat=IndexFormat.UInt32};
                    var raw=reader.ReadBytes(n*36);
                    mesh.SetVertexBufferParams(n,new VertexAttributeDescriptor(VertexAttribute.Position),
                        new VertexAttributeDescriptor(VertexAttribute.Normal),
                        new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                        new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                    // Unity requires Color before TexCoord0, the exporter stores it last.
                    for(int v=0;v<raw.Length;v+=36){
                        for(int j=0;j<4;j++){
                            byte c=raw[v+32+j];
                            raw[v+32+j]=raw[v+28+j];
                            raw[v+28+j]=raw[v+24+j];
                            raw[v+24+j]=c;
                        }
                    }
                    mesh.SetVertexBufferData(raw,0,0,raw.Length);
                    var indices=new int[count];
                    System.Buffer.BlockCopy(reader.ReadBytes(count*4),0,indices,0,count*4);
                    mesh.triangles=indices;
                    mesh.RecalculateBounds();mesh.RecalculateTangents();
                    mesh.UploadMeshData(true);
                }
            }
            Resources.UnloadAsset(asset);
            Debug.Log("Depot A • source "+scale.width+" px, "+scale.width/2+" px/m, "+sections.Length+" mesh groups");
        }
        internal static DepotMotion Mount(Transform parent,int stage,string room=null)
        {
            if(loaded!=(room??Folder(stage))){
                if(sections!=null)foreach(var old in sections)if(old!=null)Object.Destroy(old);
                if(surface!=null){
                    Object.Destroy(surface.GetTexture("_Field"));
                    Object.Destroy(surface.GetTexture("_Surface"));
                    Object.Destroy(surface);
                }
                surface=null;sections=null;loaded=room??Folder(stage);
            }
            if(surface==null||sections==null||sections[0]==null)Read();
            var motion=parent.gameObject.AddComponent<DepotMotion>();
            var rig=JsonUtility.FromJson<Rig>(Resources.Load<TextAsset>(loaded+"Rig").text);
            motion.pivots=new Transform[rig.arms.Length];
            Transform Instance(Transform root,Mesh mesh){
                var part=ShiftWorld.Node(root,mesh.name,Vector3.zero);
                part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=surface;
                return part;
            }
            for(int i=0;i<sections.Length;i++){
                int kind=roles[i];
                if(kind==100){
                    foreach(var b in rig.belts){
                        int n=(int)(b.span/2);
                        for(int j=0;j<n;j++){
                            var box=Instance(parent,sections[i]);
                            box.localRotation=Quaternion.Euler(0,j*13%21-10,0);
                            motion.boxes.Add(new DepotMotion.Carrier{item=box,rail=b,phase=(j+.5f)/n});
                        }
                    }
                }
                else if(kind>0){
                    var a=rig.arms[kind-1];
                    var p=motion.pivots[kind-1]=ShiftWorld.Node(parent,"Pick arm "+kind,ShiftWorld.At(a.x,a.z));
                    Instance(p,sections[i]).localPosition=-p.localPosition;
                }
                else Instance(parent,sections[i]);
            }
            motion.Step(0);
            return motion;
        }
    }
    internal sealed class DepotMotion:MonoBehaviour
    {
        internal struct Carrier{public Transform item; public ParcelDepot.Install rail;public float phase;}
        internal readonly System.Collections.Generic.List<Carrier> boxes=new System.Collections.Generic.List<Carrier>();
        internal Transform[] pivots;
        internal void Step(float t)
        {
            for(int i=0;i<pivots.Length;i++)
                pivots[i].localRotation=Quaternion.Euler(0,Mathf.SmoothStep(-23,23,.5f+.55f*Mathf.Sin(1.46f*t+i)),0);
            foreach(var p in boxes){
                float s=Mathf.Repeat(p.phase+t*.83f/p.rail.span,1);
                float rise=Mathf.SmoothStep(0,1,Mathf.Min(s,1-s)*p.rail.span*1.65f);
                p.item.localPosition=new Vector3(p.rail.x+(s-.5f)*(p.rail.span-1),1.105f-.65f*(1-rise),p.rail.z);
            }
        }
    }
}
