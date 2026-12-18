using UnityEngine;
using System.Collections.Generic;
using static NightShift.ShiftWorld;
namespace NightShift {
 internal static class ShearAssets {
    const string Path="NightShift/Shear02/";
    static Dictionary<string,Material> library=new Dictionary<string,Material>();
    internal static void Bind(Material m,string folder,bool trim=false){
        foreach(string slot in new[]{"_Arm","_Norm","_BaseMap"}){
            var id=slot=="_Arm"?"arm":slot=="_Norm"?"nor_gl":trim?"diff":"Diffuse";
            var t=Resources.Load<Texture2D>(Path+folder+id);
            if(!t)throw new System.Exception("Missing map "+folder+id);
            t.anisoLevel=8;
            m.SetTexture(trim&&slot=="_BaseMap"?"_Trim":slot,t);
        }
    }
    internal static Material Finish(string name){
        if(library.TryGetValue(name,out var m)&&m)return m;
        m=new Material(Resources.Load<Shader>(Path+"Prop")){name=name+" PBR"};
        if(name=="pressSteel"){
            m.SetFloat("_Projected",1);
            Bind(m,"modular_factory_facade/trim_01_",true);
            m.SetTexture("_BaseMap",m.GetTexture("_Trim"));
        }else if(name.StartsWith("Bots/")){
            if(Resources.Load<Texture2D>(Path+name+"/arm"))Bind(m,name+"/");
            else {
                Bind(m,"Coat/");
                m.SetTexture("_BaseMap",Resources.Load<Texture2D>(Path+name+"/Diffuse"));
            }
            m.SetTexture("_Trim",Resources.Load<Texture2D>(Path+"Coat/Diffuse"));
            m.SetFloat("_Robot",1);
        }else if(name=="gate"||name=="die"){
            if(name=="die")m.SetFloat("_Projected",1);
            Bind(m,"modular_factory_facade/garage_",true);
            m.SetTexture("_BaseMap",m.GetTexture("_Trim"));
        }else Bind(m,name+"/");
        library[name]=m;return m;
    }
    internal static Transform Install(Transform parent,string name,float x,float z,float height,float angle=0,bool solid=true,float y=0){
        Transform mount=Node(parent,name,new Vector3(x,y,z));
        var source=Resources.Load<GameObject>(Path+name+"/"+name);
        var obj=Object.Instantiate(source,mount,false);
        obj.transform.localRotation=Quaternion.AngleAxis(angle,Vector3.up)*obj.transform.localRotation;
        var pieces=obj.GetComponentsInChildren<Renderer>();
        Bounds BoundsOf(){
            var b=pieces[0].bounds;
            foreach(var part in pieces)b.Encapsulate(part.bounds);
            return b;
        }
        foreach(var part in pieces){
            var mats=part.sharedMaterials;
            for(int i=0;i<mats.Length;i++)mats[i]=Finish(name);
            part.sharedMaterials=mats;
            part.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            part.receiveShadows=true;
        }
        obj.transform.localScale*=height/BoundsOf().size.y;
        var bounds=BoundsOf();
        obj.transform.position+=mount.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        if(solid){
            var c=mount.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*height*.5f;
            c.size=new Vector3(bounds.size.x*.89f,height,bounds.size.z*.89f);
            DayRig.Contact(mount,Vector3.zero,bounds.size.x*1.13f,bounds.size.z*1.14f);
        }
        return mount;
    }
    internal static void Conduit(Transform root,float lo,float hi,float z){
        var mesh=DayRig.Pipe;
        var size=mesh.bounds.size;
        var axis=size.y>size.z?Vector3.up:Vector3.forward;
        if(size.x>Mathf.Max(size.y,size.z))axis=Vector3.right;
        var rotation=Quaternion.FromToRotation(axis,Vector3.right);
        int count=Mathf.CeilToInt((hi-lo)/3.75f);
        float length=(hi-lo)/count;
        for(int i=0;i<count;i++)for(int layer=0;layer<2;layer++){
            var center=new Vector3(lo+(i+.5f)*length,2.46f+layer*.52f,z-.4f);
            var obj=Node(root,"Manifold",center);
            obj.localRotation=rotation;
            obj.localScale=Vector3.one*(length/Vector3.Dot(size,axis));
            obj.localPosition-=obj.localRotation*Vector3.Scale(mesh.bounds.center,obj.localScale);
            obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Finish("PH/modular_industrial_pipes_01");
        }
    }
    internal static void Lamp(Transform root,float x,float z,bool cold){
        var shade=DayRig.Place(root,"PH/hanging_industrial_lamp",x,z,2,0,false);
        shade.localPosition+=Vector3.up*3.28f;
        Light l=Node(shade,"Pool",Vector3.down*.035f).gameObject.AddComponent<Light>();
        l.type=LightType.Spot;l.spotAngle=103;l.innerSpotAngle=46;
        l.transform.localRotation=Quaternion.Euler(59,180,0);
        l.range=12;l.intensity=14;l.color=cold?new Color(.47f,.77f,1):new Color(1,.71f,.4f);
        l.shadows=LightShadows.Soft;l.shadowStrength=.74f;
        l.shadowNearPlane=.14f;l.shadowBias=.035f;
    }
    internal static Transform Door(Transform root,float x,float span){
        var mount=Node(root,"Roller shutter",At(x,0));
        var panel=Node(mount,"Rolled steel",Vector3.zero);
        var verts=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
        void Edge(float u,float h,float v){
            int n=verts.Count;
            for(int i=0;i<=8;i++){verts.Add(new Vector3(u,h,(i/8f-.5f)*span));uv.Add(new Vector2(i*span/32,v));}
            if(n>0)for(int i=n;i<n+8;i++)indices.AddRange(new[]{i-9,i-8,i,i,i-8,i+1});
        }
        for(int i=0;i<20;i++){
            Edge(-.39f,i*.2f,i*.05f);Edge(-.46f,i*.2f+.04f,i*.05f+.01f);Edge(-.46f,i*.2f+.17f,i*.05f+.043f);
        }
        Edge(-.39f,4,.99f);Edge(-.32f,4.09f,1);Edge(.32f,4.09f,1.16f);Edge(.39f,4,1.18f);Edge(.39f,0,2.18f);
        var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();mesh.RecalculateTangents();
        panel.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        panel.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Finish("gate");
        var c=mount.gameObject.AddComponent<BoxCollider>();
        c.size=new Vector3(.58f,5,span);c.center=Vector3.up*2.5f;
        return mount;
    }
 }
}
