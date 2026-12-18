using UnityEngine;
using System.IO;
using System.Collections.Generic;
using static NightShift.ShiftWorld;
namespace NightShift {
public sealed partial class DemoGame {
    private sealed partial class SortLine {
        const string PortPath="NightShift/Lobby/";
        sealed class Port {
            public Transform leaf,left,right;
            public Renderer warning;
            public float age=-1,hold;
            readonly MaterialPropertyBlock light=new MaterialPropertyBlock();
            public void Tick(float dt,DemoGame owner){
                if(age<0)return;
                float prev=age;age+=dt;
                if(prev<.45f&&age>=.45f)owner.Sound.Play("dispatch_shutter",.46f);
                float open=Mathf.SmoothStep(0,1,(age-.45f)/.53f)*(1-Mathf.SmoothStep(0,1,(age-hold)/.52f));
                if(leaf){
                    leaf.localScale=new Vector3(1,1-.99f*open,1);
                    leaf.localPosition=Vector3.up*(2.095f*open);
                }else{
                    left.localRotation=Quaternion.Euler(0,0,85*open);
                    right.localRotation=Quaternion.Euler(0,0,-85*open);
                }
                if(age>=hold+.52f){age=-1;owner.Sound.Play("dispatch_latch",.32f);}
                light.SetFloat("_Glow",age<0?.025f:1+5*Mathf.Pow(Mathf.Cos(age*11),4));
                warning.SetPropertyBlock(light);
            }
        }
        readonly Dictionary<int,Port> ports=new Dictionary<int,Port>();
        static int PortKey(float x)=>x==-114?-115:x==-102?-104:x==-28?-29:(int)x;
        static Vector3 PortPoint(int x,int side){
            float edge=x>=-46?8:x>=-94?12:x>=-138?21:x>=-186?14:12;
            float centre=x;
            if(side>0){
                if(x==-202)centre=-199;
                if(x==-115)centre=-130;
                if(x==-184)centre=-182;
                if(x==-161)centre=-159;
                if(x==-148)centre=-142;
                if(x==-104)centre=-100.25f;
                if(x==-82)centre=-83;
                if(x==-29)centre=-26;
            }
            if(side>0)return At(centre,edge-2.58f);
            // Keep every shaft clear of the drainage strip and the maintenance lane.
            if(x==-130)centre=-127;
            if(x==-104)centre=-108;
            if(x==-40)centre=-43;
            if(x==-82)centre=-84;
            return At(centre,edge==21?-12.6f:edge==14?-7.4f:edge==8?-3.6f:-5.7f);
        }
        internal static Transform LoadPort(Transform parent,string id){
            string dir=PortPath+id+"/";
            var root=Node(parent,id,Vector3.zero);
            var mat=new Material(Resources.Load<Shader>("NightShift/Shear02/Port"));
            mat.SetTexture("_BaseMap",Resources.Load<Texture2D>(dir+"Diffuse"));
            mat.SetTexture("_Arm",Resources.Load<Texture2D>(dir+"arm"));
            mat.SetTexture("_Norm",Resources.Load<Texture2D>(dir+"nor_gl"));
            var bytes=Resources.Load<TextAsset>(dir+"parts").bytes;
            using var r=new BinaryReader(new MemoryStream(bytes));
            Vector3 Read()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            int count=r.ReadInt32();
            for(int i=0;i<count;i++){
                string label=System.Text.Encoding.ASCII.GetString(r.ReadBytes(32)).TrimEnd('\0');
                var t=Node(root,label,Read());int n=r.ReadInt32(),length=r.ReadInt32();
                var pos=new Vector3[n];var norm=new Vector3[n];var uv=new Vector2[n];
                for(int j=0;j<n;j++){pos[j]=Read();norm[j]=Read();uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());}
                int[] idx=new int[length];
                System.Buffer.BlockCopy(r.ReadBytes(length*4),0,idx,0,length*4);
                var mesh=new Mesh{name=label,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.vertices=pos;mesh.normals=norm;mesh.uv=uv;mesh.triangles=idx;mesh.RecalculateTangents();mesh.UploadMeshData(true);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=t.gameObject.AddComponent<MeshRenderer>();
                if(label=="Tank"){
                    var glass=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    glass.SetColor("_BaseColor",new Color(.13f,.58f,.86f,.34f));
                    glass.SetFloat("_Surface",1);glass.SetFloat("_ZWrite",0);
                    glass.SetFloat("_SrcBlend",5);glass.SetFloat("_DstBlend",10);
                    glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.renderQueue=3000;
                    renderer.sharedMaterial=glass;
                }else{
                    renderer.sharedMaterial=mat;
                    if(label=="Void"||id.StartsWith("mech_")){
                        var block=new MaterialPropertyBlock();
                        block.SetFloat("_Body",label=="Void"?-1:1);renderer.SetPropertyBlock(block);
                    }
                }
            }
            return root;
        }
        static Transform gateAsset,hatchAsset;
        void BuildPorts(){
            var holes=new Vector4[12];int index=0;
            foreach(int x in new[]{-202,-184,-161,-148,-130,-115,-104,-82,-76,-56,-40,-29}){
                foreach(int side in new[]{1,-1}){
                    if(x==-115&&side>0)continue;
                    ref Transform asset=ref (side>0?ref gateAsset:ref hatchAsset);
                    if(!asset){
                        asset=LoadPort(root,side>0?"spawn_gate_wall":"spawn_hatch_floor");
                        asset.gameObject.SetActive(false);
                        asset.SetParent(null);Object.DontDestroyOnLoad(asset.gameObject);
                    }
                    var t=Object.Instantiate(asset,root,false);t.localPosition=PortPoint(x,side);
                    if(side<0)holes[index++]=new Vector4(t.position.x,t.position.z,0,0);
                    t.gameObject.SetActive(true);
                    ports.Add(side*x,new Port{leaf=t.Find("Gate_Shutter"),left=t.Find("Hatch_Door_L"),right=t.Find("Hatch_Door_R"),warning=t.Find("Warning").GetComponent<Renderer>()});
                }
            }
            Shader.SetGlobalVectorArray("_PortHoles",holes);
        }
        void PrimePorts(float x,int n){
            for(int side=1;side>=-1;side-=2){
                if(side<0&&n==1)continue;
                int key=PortKey(x);
                var port=ports[side>0&&key==-115?-130:side*key];
                port.age=0;port.hold=2.15f+.32f*((n-1)/2);
            }
        }
    }
}
}
