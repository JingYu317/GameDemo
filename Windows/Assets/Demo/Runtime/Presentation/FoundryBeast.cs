using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Collections.Generic;
namespace NightShift {
 internal static class FoundryBeast {
    const string Folder="NightShift/Beasts/";
    static readonly Dictionary<string,Mesh> geometry=new Dictionary<string,Mesh>();
    static readonly Dictionary<string,Material> finishes=new Dictionary<string,Material>();
    static Material Load(string key,float strength,string folder){
        var asset=folder+key;
        if(finishes.TryGetValue(asset,out var mat)&&mat)return mat;
        bool membrane=folder=="NightShift/Zenith/" && (key=="Crystal"||key=="Veins") || folder=="NightShift/Prism/" && (key=="Glass"||key=="Plasma"||key=="Crystal") || folder=="NightShift/Aero/" && (key=="Crystal"||key=="Veil");
        mat=new Material(Resources.Load<Shader>((folder=="NightShift/Prism/"&&(key=="Core16"||key=="Core23"))?folder+"Acid":membrane?folder+"Membrane":"NightShift/Shear02/Prop")){name="B1 "+key};
        foreach(string slot in new[]{"_BaseMap","_Norm","_Arm"}){
            string path=asset+"/"+(slot=="_BaseMap"?"Diffuse":slot=="_Norm"?"nor_gl":"arm");
            var tex=Resources.Load<Texture2D>(path);
            if(!tex)throw new InvalidDataException(path);
            tex.anisoLevel=8;mat.SetTexture(slot,tex);
        }
        if(membrane){mat.SetFloat("_Opacity",key=="Veins"?.43f:key=="Glass"?.23f:key=="Plasma"?.54f:key=="Crystal"?.63f:.43f);mat.SetFloat("_Radiance",strength);}
        else mat.SetFloat("_SteelMantis",Mathf.Max(1,strength));
        finishes[asset]=mat;return mat;
    }
    static string Name(BinaryReader r)=>System.Text.Encoding.ASCII.GetString(r.ReadBytes(32)).TrimEnd('\0');
    static Vector3 Vec(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    internal static bool Build(Transform body,int id,bool display,bool forge=false,bool arthro=false,bool aero=false,bool prism=false,bool zenith=false){
        var folder=zenith?"NightShift/Zenith/":prism?"NightShift/Prism/":aero?"NightShift/Aero/":arthro?"NightShift/Arthro/":forge?"NightShift/Forge/":Folder;
        var source=Resources.Load<TextAsset>(folder+$"Rig{id:00}");
        using var r=new BinaryReader(new MemoryStream(source.bytes));
        var materials=new Material[r.ReadInt32()];
        for(int i=0;i<materials.Length;i++)materials[i]=Load(Name(r),r.ReadSingle(),folder);
        var parts=new Transform[r.ReadInt32()];
        var pins=new Dictionary<string,Transform>();
        int rendered=0;
        for(int i=0;i<parts.Length;i++){
            int parent=r.ReadInt32();var label=Name(r);
            var node=parts[i]=ShiftWorld.Node(parent<0?body:parts[parent],label,Vec(r));
            pins.Add(label,node);
            int chunks=r.ReadInt32();
            for(int j=0;j<chunks;j++){
                var mat=materials[r.ReadInt32()];int count=r.ReadInt32(),n=r.ReadInt32();
                string key=$"{id}/{i}/{j}";
                if(!geometry.TryGetValue(key,out var mesh)||!mesh){
                    mesh=new Mesh{name=key,indexFormat=IndexFormat.UInt32};
                    var v=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];var tan=new Vector4[count];
                    for(int k=0;k<count;k++){
                        v[k]=Vec(r);normals[k]=Vec(r);uv[k]=new Vector2(r.ReadSingle(),r.ReadSingle());
                        tan[k]=new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    }
                    var idx=new int[n];System.Buffer.BlockCopy(r.ReadBytes(4*n),0,idx,0,4*n);
                    mesh.vertices=v;mesh.normals=normals;mesh.uv=uv;mesh.tangents=tan;mesh.triangles=idx;
                    mesh.RecalculateBounds();
#if NIGHTSHIFT_CAMPAIGN_CHECK
                    mesh.UploadMeshData(!(aero||prism||zenith));
#else
                    mesh.UploadMeshData(true);
#endif
                    geometry[key]=mesh;
                }else r.BaseStream.Seek(48L*count+4L*n,SeekOrigin.Current);
                var target=ShiftWorld.Node(node,mat.name,Vector3.zero).gameObject;
                target.AddComponent<MeshFilter>().sharedMesh=mesh;
                target.AddComponent<MeshRenderer>().sharedMaterial=mat;rendered++;
            }
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Incomplete boss "+id);
        var motion=parts[0].gameObject.AddComponent<BeastMotion>();
        motion.Bind(id,1,display,parts.Length);
        if(zenith)motion.BindZenith(pins);else if(prism)motion.BindPrism(pins);else if(aero)motion.BindAero(pins);else if(arthro)motion.BindArthro(pins);else if(forge)motion.BindIndustrial(pins);else motion.RigBeast(pins);
        Debug.Log($"[Beast] {id:00} nodes={parts.Length} batches={rendered} materials={materials.Length} display={display}");
        return true;
    }
 }

 internal sealed partial class BeastMotion {
    Dictionary<string,Transform> beast;
    Transform bodyHub,turret,gun,lower;
    Vector3 hubHome,gunHome;
    readonly List<Transform> segments=new List<Transform>(),sails=new List<Transform>();
    internal bool Imported=>beast!=null;
    internal void RigBeast(Dictionary<string,Transform> nodes){
        beast=nodes;
        foreach(var pair in beast){
            var s=pair.Key;var t=pair.Value;
            if(s.StartsWith("Socket_")||s.StartsWith("Skin_")||s=="Root_Boss")continue;
            if(s.StartsWith("Head_")||s=="Neck_Head")Head=t;
            if(s.StartsWith("Tail_"))segments.Add(t);
            if(s.StartsWith("Wing_"))sails.Add(t);
            if(s=="Jaw_Lower")lower=t;
            if(s=="Mortar_Barrel"){gun=t;gunHome=t.localPosition;}
            if(s=="Turret_Yaw")turret=t;
            if(t.parent==transform && s!="ClutchCover"){bodyHub=t;hubHome=t.localPosition;}
            Attach(t,0);
        }
        var codes=new[]{"FL","BR","FR","BL"};
        for(int k=0;k<4;k++){
            var code=codes[k];
            var leg=paws[k]=new Leg{hip=nodes["Thigh_"+code],knee=nodes["Shin_"+code],foot=nodes["Foot_"+code]};
            leg.rest=transform.InverseTransformPoint(leg.foot.position);
            leg.a=leg.knee.localPosition.magnitude;leg.b=leg.foot.localPosition.magnitude;
        }
        leftPort.pivot=nodes["Socket_Weapon_L"];rightPort.pivot=nodes["Socket_Weapon_R"];
        exhaust.pivot=nodes["Socket_Exhaust_01"];Sampled=true;
    }
    void PoseBeast(float load,float beat,float sway){
        // Reuse the strike envelope without tilting the contact plane.
        PosePlant(ref load,ref beat,sway);
        var turn=transform.localRotation;var shift=transform.localPosition-rest;
        transform.localPosition=rest;transform.localRotation=Quaternion.identity;
        bodyHub.localRotation=Quaternion.SlerpUnclamped(Quaternion.identity,turn,.48f);
        bodyHub.localPosition=hubHome+shift*.61f;
        if(BearingFailure)bodyHub.localRotation*=Quaternion.Euler(0,0,Mathf.Sin(phase*5)*3);
        float lift=Mathf.Sin(phase);
        Head.localRotation=Quaternion.Euler((id==1||id==6?22:-12)*load+pitch+lift*2-13*beat+brace*22,yaw*.8f,0);
        if(lower)lower.localRotation=Quaternion.Euler(5*lift+24*load+30*beat,0,0);
        if(gun){
            turret.localRotation=Quaternion.Euler(0,yaw,0);
            gun.localRotation=Quaternion.Euler(-17*load+9*beat,0,0);
            gun.localPosition=gunHome+new Vector3(0,-.05f,-.17f)*beat;
        }
        for(int k=0;k<segments.Count;k++)
            segments[k].localRotation=Quaternion.Euler(4*Mathf.Sin(phase-1.1f*k)+beat*7,8*Mathf.Sin(phase*.7f-.74f*k),0);
        for(int k=0;k<sails.Count;k++){
            var pin=sails[k];float scale=pin.name.Length==6?1:.25f;
            pin.localRotation=Quaternion.Euler(0,0,(pin.name.EndsWith("L")?1:-1)*(lift*5-load*13+beat*15+brace*18)*scale);
        }
        // Two-link solution in model space, with alternating diagonal lift.
        for(int k=0;k<4;k++){
            var leg=paws[k];float cycle=gait+(k<2?0:Mathf.PI);
            var start=transform.InverseTransformPoint(leg.hip.position);
            var target=leg.rest+stride*(Vector3.up*(.18f*Mathf.Max(0,Mathf.Sin(cycle)))+stepAxis*(.24f*Mathf.Cos(cycle)));
            var line=target-start;float d=Mathf.Clamp(line.magnitude,Mathf.Abs(leg.a-leg.b)+.0001f,leg.a+leg.b-.0001f);
            float run=(leg.a*leg.a-leg.b*leg.b+d*d)/(2*d);
            var bend=Vector3.ProjectOnPlane(leg.knee.localPosition,line).normalized;
            var mid=start+line.normalized*run+bend*Mathf.Sqrt(Mathf.Max(0,leg.a*leg.a-run*run));
            leg.hip.rotation=transform.rotation*Quaternion.FromToRotation(leg.knee.localPosition,mid-start);
            leg.knee.rotation=transform.rotation*Quaternion.FromToRotation(leg.foot.localPosition,target-mid);
            leg.foot.rotation=transform.rotation;
            leg.foot.position=transform.TransformPoint(target);
        }
    }
 }
}
