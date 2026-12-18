using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
namespace NightShift {
 internal static class SteelMantis {
    static readonly Dictionary<string,Mesh> catalog=new Dictionary<string,Mesh>();
    internal static bool Build(Transform body){
        var asset=Resources.Load<TextAsset>("NightShift/Shear02/MantisRig/Body");
        using var b=new BinaryReader(new MemoryStream(asset.bytes));
        var parts=new Transform[b.ReadInt32()];
        var seat=ShiftWorld.Node(body,"Boss_S02",Vector3.zero);
        var motion=seat.gameObject.AddComponent<BeastMotion>();
        motion.Bind(2,1,false,28);
        for(int i=0;i<parts.Length;i++){
            int parent=b.ReadInt32();
            string name=System.Text.Encoding.ASCII.GetString(b.ReadBytes(32)).TrimEnd('\0');
            Vector3 pos=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
            var part=parts[i]=ShiftWorld.Node(parent<0?seat:parts[parent],name,pos);
            int mat=b.ReadInt32();
            if(mat<0){
                int side=name.EndsWith("L")?-1:1;
                if(name=="Head_Mantis")motion.Attach(part,8);
                if(name=="Abdomen_Segmented")motion.Attach(part,12);
                if(name.StartsWith("Arm_Scythe_"))motion.Attach(part,side*13);
                if(name.StartsWith("Forearm_"))motion.Attach(part,side*14);
                if(name.StartsWith("Blade_"))motion.Attach(part,side*7);
                int step=name.EndsWith("FL")||name.EndsWith("BR")?1:-1;
                if(name.StartsWith("Leg_"))motion.Attach(part,step*9);
                if(name.StartsWith("Thigh_"))motion.Attach(part,step*15);
                if(name.StartsWith("Shin_"))motion.Attach(part,step*16);
                if(name.StartsWith("Foot_"))motion.Attach(part,step*17);
                continue;
            }
            int count=b.ReadInt32(),tri=b.ReadInt32();
            if(!catalog.TryGetValue(name,out var mesh)||!mesh){
                mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};

                var v=new Vector3[count];var n=new Vector3[count];var uv=new Vector2[count];var tangents=new Vector4[count];
                for(int j=0;j<count;j++){
                    v[j]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                    n[j]=new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                    uv[j]=new Vector2(b.ReadSingle(),b.ReadSingle());
                    tangents[j]=new Vector4(b.ReadSingle(),b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
                }
                var indices=new int[tri];System.Buffer.BlockCopy(b.ReadBytes(4*tri),0,indices,0,4*tri);
                mesh.vertices=v;mesh.normals=n;mesh.uv=uv;mesh.tangents=tangents;mesh.triangles=indices;
                mesh.RecalculateBounds();catalog[name]=mesh;
            }else b.BaseStream.Seek(count*48+tri*4,SeekOrigin.Current);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var material=ShearAssets.Finish("MantisRig/"+mat);
            material.SetFloat("_SteelMantis",mat==3?9:1);
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        motion.LinkJaw();motion.MountForge(parts);
        return true;
    }
 }
}
