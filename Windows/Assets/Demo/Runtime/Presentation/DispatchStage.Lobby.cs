using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.IO;

namespace NightShift {
 internal sealed partial class DispatchStage {
    const string LobbyPath="NightShift/Lobby/";
    readonly List<Mesh> lobbyMeshes=new List<Mesh>();
    Transform liftEngine,truck,lift;
    readonly Transform[] wheels=new Transform[4];
    Material slab;
    AudioSource arrival;
    bool requested,posed;
    double epoch;
    float aspect,oldScale;
    AnisotropicFiltering oldFilter;
    AntialiasingQuality oldAA;
    bool oldDynamic;
    internal float Elapsed=>requested?0:hangarClock;
    internal float MenuAlpha=>Mathf.SmoothStep(0,1,(Elapsed-2.3f)*2);
    internal void RequestArrival(){requested=true;}
    internal void FinishArrival(){requested=false;hangarClock=3;if(arrival)arrival.Stop();posed=false;}
    void RunArrival(bool menu,bool cut){
        if(!menu){if(Elapsed<3)FinishArrival();}
        else if(requested||cut){
            requested=false;posed=false;hangarClock=0;epoch=Time.realtimeSinceStartupAsDouble;
            arrival.volume=shopSound?shopSound.ArrivalGain:0;arrival.Play();
        }
        else if(hangarClock<3)hangarClock=Mathf.Min(3,(float)(Time.realtimeSinceStartupAsDouble-epoch));
        amber.SetFloat("_Glow",4.2f+(hangarClock<3?1.8f:.42f)*Mathf.Sin(Time.unscaledTime*2.6f));
        if(posed && !cut && aspect==camera.aspect)return;
        aspect=camera.aspect;
        DayShot(hangarClock);
        posed=hangarClock>=3;
    }
    Material amber;
    bool beforeDepth;
    Vector3 skyValues;
    Color oldSky,oldGround,oldEquator;
    static string Tag(BinaryReader r)=>System.Text.Encoding.ASCII.GetString(r.ReadBytes(32)).TrimEnd('\0');
    static Vector3 ReadPoint(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    Transform Install(Transform parent,string name,bool hero){
        var data=Resources.Load<TextAsset>(LobbyPath+name);
        using var r=new BinaryReader(new MemoryStream(data.bytes));
        var paint=new Material[r.ReadInt32()];
        for(int i=0;i<paint.Length;i++){
            string keyName=Tag(r);
            var m=new Material(Resources.Load<Shader>(LobbyPath+(keyName=="Amber"?"Amber":"Daylight"))){name=keyName};
            materials.Add(m);paint[i]=m;
            string dir=LobbyPath+keyName+"/";
            foreach(var map in new[]{"_BaseMap","_Arm","_Norm"}){
                var tex=Resources.Load<Texture2D>(dir+(map=="_BaseMap"?"Diffuse":map=="_Arm"?"arm":"nor_gl"));
                if(!tex)throw new InvalidDataException(dir+map);
                tex.anisoLevel=16;m.SetTexture(map,tex);
            }
            m.SetFloat("_Glow",r.ReadSingle());m.SetFloat("_Body",hero?1:0);
            if(keyName=="Concrete"){
                slab=m;m.SetFloat("_Slab",1);m.SetTexture("_Contact",Resources.Load<Texture2D>(LobbyPath+"Underbody"));
            }
            if(keyName=="Heat")amber=m;
        }
        var parts=new Transform[r.ReadInt32()];
        for(int i=0;i<parts.Length;i++){
            int index=r.ReadInt32();string label=Tag(r);
            var node=parts[i]=Node(index<0?parent:parts[index],label,ReadPoint(r));
            if(label=="Engine")liftEngine=node;
            if(label=="Lift")lift=node;
            if(label.StartsWith("Wheel"))wheels[label[5]-'0']=node;
            int count=r.ReadInt32();
            for(int j=0;j<count;j++){
                Material m=paint[r.ReadInt32()];int n=r.ReadInt32(),len=r.ReadInt32();
                var mesh=new Mesh{name=label+" "+m.name,indexFormat=IndexFormat.UInt32};
                var pos=new Vector3[n];var norm=new Vector3[n];var uv=new Vector2[n];var t=new Vector4[n];
                for(int k=0;k<n;k++){
                    pos[k]=ReadPoint(r);norm[k]=ReadPoint(r);uv[k]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    t[k]=new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                }
                int[] idx=new int[len];System.Buffer.BlockCopy(r.ReadBytes(len*4),0,idx,0,len*4);
                mesh.vertices=pos;mesh.normals=norm;mesh.uv=uv;mesh.tangents=t;mesh.triangles=idx;
                mesh.UploadMeshData(true);lobbyMeshes.Add(mesh);
                var obj=Node(node,m.name,Vector3.zero).gameObject;
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=m;
                if(label=="Skin_Structure"||m.name=="Pane")renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(name);
        return parts[0];
    }
    void BuildHangar(){
        hangar=Node(root,"Day shift",Vector3.zero);
        Install(hangar,"lobby_hangar",false);
        CreateOptics();
        truck=Install(hangar,"hero_forklift",true);
        truck.name="Cover loader";
        arrival=truck.gameObject.AddComponent<AudioSource>();
        arrival.playOnAwake=false;arrival.spatialBlend=0;arrival.clip=Resources.Load<AudioClip>(LobbyPath+"Arrival");
        truck.localRotation=Quaternion.Euler(0,-37,0);
        truck.localPosition=new Vector3(.652f,0,0);
        var air=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(air.GetComponent<Collider>());air.name="Contact occlusion and sun shafts";air.layer=Layer;
        air.transform.SetParent(hangar,false);air.transform.localPosition=Vector3.up*1.5f;
        var screen=air.GetComponent<MeshRenderer>();screen.shadowCastingMode=ShadowCastingMode.Off;
        screen.sharedMaterial=new Material(Resources.Load<Shader>(LobbyPath+"Air"));materials.Add(screen.sharedMaterial);
        foreach(var p in new[]{new Vector3(-2,4.79f,8),new Vector3(2.517f,4.79f,9.19f),new Vector3(-6,4.79f,12)}){
            var lamp=Node(hangar,"Enamel pendant",p).gameObject.AddComponent<Light>();
            lamp.type=LightType.Point;lamp.color=new Color32(214,236,255,255);lamp.intensity=6;lamp.range=6;
        }
    }
    VolumeProfile dayProfile;
    UniversalRenderPipelineAsset pipeline;
    int shadowSize,cascades;
    bool soft,post;
    float reach;
    void CreateOptics(){
        var global=Node(hangar,"Daylight grade",Vector3.zero).gameObject;
        global.layer=0;
        var vol=global.AddComponent<Volume>();vol.isGlobal=true;vol.priority=100;
        dayProfile=ScriptableObject.CreateInstance<VolumeProfile>();vol.sharedProfile=dayProfile;
        dayProfile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var grade=dayProfile.Add<ColorAdjustments>();
        grade.postExposure.Override(.11f);grade.contrast.Override(10);grade.saturation.Override(-3);
        var glow=dayProfile.Add<Bloom>();glow.threshold.Override(1.75f);glow.intensity.Override(.064f);glow.scatter.Override(.37f);
        dayProfile.Add<Vignette>().intensity.Override(.139f);
        var focus=dayProfile.Add<DepthOfField>();focus.mode.Override(DepthOfFieldMode.Off);
        var dust=Node(hangar,"Window dust",new Vector3(1.9f,2.6f,3.6f)).gameObject.AddComponent<ParticleSystem>();
        dust.Stop();var main=dust.main;main.prewarm=true;main.startLifetime=6;main.startSpeed=.06f;
        main.startSize=new ParticleSystem.MinMaxCurve(.004f,.014f);main.startColor=new Color(1,.94f,.79f,.23f);
        var shape=dust.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(5,4,7);
        var emission=dust.emission;emission.rateOverTime=14;
        dust.GetComponent<ParticleSystemRenderer>().sharedMaterial=HangarParticleMaterial(2f,1.31f,true);dust.Play();
    }
    // URP 14 exposes internal setters for these two settings. Never persist changes to the project asset.
    void ShadowAtlas(int size,bool useSoft){
        var type=typeof(UniversalRenderPipelineAsset);
        type.GetProperty("mainLightShadowmapResolution").SetValue(pipeline,size);
        type.GetProperty("supportsSoftShadows").SetValue(pipeline,useSoft);
    }
    void StartOptics(){
        post=cameraData.renderPostProcessing;cameraData.renderPostProcessing=true;
        pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if(!pipeline)return;
        oldScale=pipeline.renderScale;pipeline.renderScale=1;
        oldDynamic=camera.allowDynamicResolution;camera.allowDynamicResolution=false;
        oldFilter=QualitySettings.anisotropicFiltering;QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
        oldAA=cameraData.antialiasingQuality;cameraData.antialiasingQuality=AntialiasingQuality.High;
        reach=pipeline.shadowDistance;cascades=pipeline.shadowCascadeCount;
        shadowSize=pipeline.mainLightShadowmapResolution;soft=pipeline.supportsSoftShadows;
        ShadowAtlas(4096,true);pipeline.shadowDistance=22;pipeline.shadowCascadeCount=1;
    }
    void StopOptics(){
        cameraData.renderPostProcessing=post;
        if(!pipeline)return;
        pipeline.renderScale=oldScale;camera.allowDynamicResolution=oldDynamic;
        QualitySettings.anisotropicFiltering=oldFilter;cameraData.antialiasingQuality=oldAA;
        ShadowAtlas(shadowSize,soft);pipeline.shadowDistance=reach;pipeline.shadowCascadeCount=cascades;
        pipeline=null;
    }
    void EnterDay(){
        StartOptics();
        beforeDepth=cameraData.requiresDepthTexture;cameraData.requiresDepthTexture=true;
        skyValues=new Vector3(key.shadowStrength,key.shadowBias,key.shadowNormalBias);
        oldSky=RenderSettings.ambientSkyColor;oldGround=RenderSettings.ambientGroundColor;oldEquator=RenderSettings.ambientEquatorColor;
        RenderSettings.ambientSkyColor=new Color32(204,223,241,255);RenderSettings.ambientGroundColor=new Color32(163,154,141,255);
        RenderSettings.ambientEquatorColor=new Color32(183,191,202,255);
        key.shadowStrength=.94f;key.shadowBias=.024f;key.shadowNormalBias=.13f;
    }
    void LeaveDay(){
        FinishArrival();StopOptics();
        camera.ResetProjectionMatrix();cameraData.requiresDepthTexture=beforeDepth;
        RenderSettings.ambientSkyColor=oldSky;RenderSettings.ambientGroundColor=oldGround;RenderSettings.ambientEquatorColor=oldEquator;
        key.shadowStrength=skyValues.x;key.shadowBias=skyValues.y;key.shadowNormalBias=skyValues.z;
    }
    void DayShot(float t){
        // Match the incoming speed to the first derivative of the cubic brake.
        const float speed=4.5f/(1.8f+.5f/3);
        float u=Mathf.Clamp01((2.3f-t)*2);
        float left=t<1.8f ? 4.5f-speed*t : speed/6*u*u*u;
        truck.localPosition=new Vector3(.652f,0,0)+truck.localRotation*Vector3.forward*left;
        for(int i=0;i<4;i++){
            float radius=i%2==0?.493f:.423f;
            wheels[i].localRotation=Quaternion.AngleAxis(left/radius*Mathf.Rad2Deg,Vector3.right);
        }
        float dip=Mathf.SmoothStep(0,1,(t-1.8f)/.15f)*(1-Mathf.SmoothStep(0,1,(t-1.95f)/.35f));
        liftEngine.localRotation=Quaternion.Euler(-1.8f*dip,0,0);
        float raise=1-Mathf.SmoothStep(0,1,(t-2.3f)/.6f);
        lift.localPosition=Vector3.up*(.307f*raise);
        slab.SetVector("_Arrival",new Vector4(left,raise,0,0));
        float welcome=1-Mathf.SmoothStep(0,1,(t-2.3f)/.6f);
        key.color=Mathf.CorrelatedColorTemperatureToRGB(5400);key.intensity=2.14f;
        key.transform.rotation=Quaternion.LookRotation(new Vector3(-1,-.948f,.46f));
        SetSpot(fill,new Vector3(-2,4,-4),Vector3.up,14,82,5.4f,new Color32(217,236,255,255));
        SetSpot(rim,new Vector3(3,4,3),Vector3.up,11,76,8.4f,new Color32(255,232,194,255));
        float dist=Mathf.Max(8.05f,2.82f+8.85f/camera.aspect);
        camera.transform.SetPositionAndRotation(root.TransformPoint(new Vector3(0,1.48f-.116f*welcome,-dist-.12f*welcome)),Quaternion.Euler(6,0,0));
        camera.fieldOfView=36+.65f*welcome;
        // Shift the framing without rolling the optical axis.
        var projection=Matrix4x4.Perspective(camera.fieldOfView,camera.aspect,camera.nearClipPlane,camera.farClipPlane);
        projection.m12=.315f-.025f*welcome;camera.projectionMatrix=projection;
    }
 }
}
