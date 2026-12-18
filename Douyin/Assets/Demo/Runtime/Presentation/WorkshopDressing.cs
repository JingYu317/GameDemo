using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static NightShift.ShiftWorld;

namespace NightShift
{
    // Two static meshes per room. Factory paint and all hit volumes stay independent of the set dressing.
    internal sealed class WorkshopDressing
    {
        private const int Cast = 0, Rim = 1, Enamel = 2, Brass = 3, Lamp = 4;
        private readonly List<Vector3> v = new List<Vector3>(16384);
        private readonly List<int>[] sub = new List<int>[5];
        private readonly List<Vector3> paper = new List<Vector3>(900);
        private readonly List<Vector2> uv = new List<Vector2>(900);
        private readonly List<Color32> ink = new List<Color32>(900);
        private readonly List<int> idx = new List<int>(1500);
        private readonly Vector3[] lower = new Vector3[8], upper = new Vector3[8];
        private static readonly Vector2[] rim = {
            new Vector2(-1,-.5f), new Vector2(-1,.5f), new Vector2(-.5f,1), new Vector2(.5f,1),
            new Vector2(1,.5f),new Vector2(1,-.5f),new Vector2(.5f,-1),new Vector2(-.5f,-1)
        };

        private static Material transfers;
        private static Texture2D masks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            if (transfers != null) Object.Destroy(transfers);
            if (masks != null) Object.Destroy(masks);
        }

        // Four padded islands. The masks are made once without consuming any gameplay RNG state.
        private static Material Transfers()
        {
            if (transfers != null) return transfers;
            Shader shader = Resources.Load<Shader>("VfxParticleAlpha") ?? Shader.Find("NightShift/VfxParticleAlpha") ?? Shader.Find("Sprites/Default");
            if (shader == null) return null;
            const int n = 128, w = 2*n;
            var px = new Color32[w*w];
            for (int y=0; y<n; y++) for(int x=0; x<n; x++)
            {
                float a=(x-63.5f)/60, b=(y-63.5f)/60;
                float u=Mathf.Abs(a), t=Mathf.Abs(b);
                float speck = Mathf.PerlinNoise(x*.35f,y*.42f);
                float grain = Mathf.PerlinNoise(x*.062f+3,y*.14f);
                float d = Mathf.Sqrt(a*a+b*b);
                float edge = Mathf.Max(u,t);
                float feather = Fade(edge,.90f,1);
                float tread = Mathf.Repeat(b*9.4f+u*.76f,1);
                int p=y*w+x;
                px[p]=Mask(Fade(d,0,1)*Fade(d,.06f,1));
                px[p+n]=Mask(Fade(u,.55f,1)*Fade(t,.71f,1));
                px[p+n*w]=Mask(Fade(u,.67f,1)*Fade(t,.3f,1)*Mathf.Clamp01((grain+speck-.65f)*1.65f)
                    *(tread>.77f || u<.10f || Mathf.Abs(.63f-u)<.045f ? .24f : 1));
                px[p+n*w+n]=Mask(feather*Fade(d,.42f,1)*Mathf.Clamp01((grain*.72f+speck*.43f-d*.54f-.19f)*3.1f));
            }
            masks=new Texture2D(w,w,TextureFormat.RGBA32,true) {
                name="Apron transfer masks", wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear };
            masks.SetPixels32(px);
            masks.Apply(true,true);
            transfers = new Material(shader) {name="Apron transfers",mainTexture=masks,renderQueue=2920};
            return transfers;
        }

        private static Color32 Mask(float f) => new Color32(255,255,255,(byte)(255*Mathf.Clamp01(f)));
        private static float Fade(float x,float l,float r) => Mathf.SmoothStep(1,0,(x-l)/(r-l));
        private static Color32 Tone(int rgb,byte alpha) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,alpha);

        private void Stamp(int slot, Vector3 p, float w,float h, float yaw, int rgb, byte alpha)
        {
            Vector3 x = Quaternion.Euler(0,yaw,0)*Vector3.right*(w*.5f);
            Vector3 z = Quaternion.Euler(0,yaw,0)*Vector3.forward*(h*.5f);
            p.y=.012f;
            int k=paper.Count;
            paper.Add(p-x-z); paper.Add(p-x+z); paper.Add(p+x+z); paper.Add(p+x-z);
            Vector2 corner = new Vector2((slot&1)*.5f+.008f,(slot>>1)*.5f+.008f);
            const float span=.484f;
            uv.Add(corner);uv.Add(corner+Vector2.up*span);uv.Add(corner+Vector2.one*span);uv.Add(corner+Vector2.right*span);
            for(int i=0;i<4;i++) ink.Add(Tone(rgb,alpha));
            Quad(idx,k);
        }

        private void Light(int stage)
        {
            // Long translucent shadows of roof trusses with a warm edge from the clerestory.
            bool hot = stage==3 || stage==10 || stage==19 || stage==29;
            int shade = hot ? 0x0F0A1A : 0x090F21;
            int bounce = hot ? 0xFD681D : 0xFFD58C;
            float angle = (hot ? 24 : -32) + (stage%4)*3;
            Quaternion q=Quaternion.Euler(0,angle,0);
            for (int i=-5;i<=5;i++)
            {
                float x=11.7f+i*22.6f;
                Stamp(1,q*At(x,0),15,214,angle,shade,127);
                Stamp(1,q*At(x+8.4f,0),2.35f,214,angle,shade,68);
                Stamp(1,q*At(x-7.55f,0),.84f,214,angle,shade,53);
                for(int j=-2;j<=2;j++)
                {
                    float z=36*j+i*3;
                    Stamp(0,q*At(x-11,z),14,40,angle,bounce,23);
                    Stamp(1,q*At(x-11,z+18),9.5f,1.27f,angle,shade,48);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                for (int i=0;i<6;i++)
                {
                    var center=At((i%3)*21-23,s*(i<3?8:30));
                    float yaw=-48+9*((i+stage)%5);
                    Quaternion turn=Quaternion.Euler(0,yaw,0);
                    for(int k=-1;k<=1;k+=2)
                        Stamp(2,center+turn*At(k*.88f,0),.49f,11+i,yaw,0x050712,70);
                    Stamp(3,center+turn*At(.9f,-2.4f),2.7f,4,yaw,0x151020,43);
                }
                Stamp(1,At(0,s*56),165,9,0,shade,120);
                Stamp(1,At(77*s,0),9,121,0,shade,120);
            }
        }

        private static void Quad(List<int> list,int n)
        {
            list.Add(n);list.Add(n+1);list.Add(n+2);list.Add(n);list.Add(n+2);list.Add(n+3);
        }

        // Machined plate with vertical walls, cut corners and a bevel catching the sun.
        private void Plate(int mat, Vector3 p, float width, float height, float depth, float yaw=0, float cut=.065f)
        {
            Quaternion q=Quaternion.Euler(0,yaw,0);
            cut=Mathf.Min(cut,.37f*Mathf.Min(width,depth));
            float bevel=Mathf.Min(cut*.55f,height*.39f,.038f);
            float x=width*.5f,z=depth*.5f;
            for(int i=0;i<8;i++)
            {
                Vector2 c=rim[i];
                float dx=Mathf.Sign(c.x),dz=Mathf.Sign(c.y);
                lower[i]=p+q*At(dx*(x-(Mathf.Abs(c.x)<1 ? cut:0)),dz*(z-(Mathf.Abs(c.y)<1 ? cut:0)));
                upper[i]=lower[i]+q*new Vector3(-dx*bevel,height,-dz*bevel);
            }
            Vector3 y=Vector3.up*(height-bevel);
            var tr=sub[mat];
            for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                int n=v.Count;
                v.Add(lower[i]); v.Add(lower[j]); v.Add(lower[j]+y); v.Add(lower[i]+y);
                Quad(tr,n);
                v.Add(lower[i]+y);v.Add(lower[j]+y);v.Add(upper[j]);v.Add(upper[i]);
                Quad(tr,n+4);
            }
            int start=v.Count;
            v.AddRange(upper);
            for(int i=1;i<7;i++) {tr.Add(start);tr.Add(start+i);tr.Add(start+i+1);}
        }

        private void Sill(Vector3 p,float w,float d)
        {
            Stamp(1,p,w+1.45f,d+1.5f,0,0x03050B,147);
            Stamp(3,p+At(w*.42f,-d*.46f),3,2.9f,23,0x060808,97);
            for (int k=-1;k<=1;k+=2)
            {
                Vector3 rail=p+At(k*(w*.5f-.14f),0);
                Plate(Cast,rail,.33f,.31f,d+.05f);
                Plate(Enamel,rail+Vector3.up*.3f,.31f,.09f,d-.14f);
                for (int j=-1;j<=1;j+=2)
                {
                    Vector3 cap=rail+At(0,j*(d*.5f-.28f));
                    Plate(Brass,cap+Vector3.up*.31f,.37f,.13f,.51f);
                    Plate(Rim,cap+Vector3.up*.44f,.13f,.04f,.13f);
                }
            }
        }

        private void Boost(Vector3 p)
        {
            float yaw=Mathf.Abs(p.x)>Mathf.Abs(p.z) ? Mathf.Sign(p.x)*90 : p.z<0 ? 180 : 0;
            Quaternion q=Quaternion.Euler(0,yaw,0);
            Stamp(1,p,4.02f,4.02f,0,0x020911,134);
            Plate(Cast,p,3.05f,.046f,3.05f,0,.36f);
            Plate(Rim,p+Vector3.up*.044f,2.96f,.022f,2.95f,0,.36f);
            Plate(Cast,p+Vector3.up*.064f,2.79f,.014f,2.8f,0,.35f);
            for(int side=-1;side<=1;side+=2)
            {
                var rail=p+q*At(side*1.31f,0);
                Stamp(0,rail,2.8f,4.8f,yaw,0x0B9891,43);
                Plate(Enamel,rail+Vector3.up*.078f,.33f,.125f,2.28f,yaw);
                Plate(Lamp,rail+Vector3.up*.202f,.097f,.023f,1.22f,yaw);
                for(int j=-1;j<=1;j+=2)
                {
                    var cap=rail+q*At(0,j*.92f);
                    Plate(Brass,cap+Vector3.up*.202f,.29f,.056f,.33f,yaw);
                    Plate(Cast,cap+Vector3.up*.258f,.12f,.02f,.12f);
                }
                for(int j=-1;j<=1;j++)
                {
                    var wing=p+q*At(side*.447f,j*.721f);
                    Plate(Enamel,wing+Vector3.up*.078f,1.21f,.042f,.408f,yaw+side*28);
                    Plate(Lamp,wing+Vector3.up*.12f,1.065f,.028f,.216f,yaw+side*28);
                }
            }
        }

        private void Sorter()
        {
            Stamp(1,At(0,8.25f),9.8f,3.8f,0,0x07060D,118);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 p=At(side*13.7f,side*3);
                Stamp(1,p,3.8f,16.65f,0,0x04040B,161);
                Stamp(2,p+At(-side*1.38f,-4),.49f,9,0,0x03070C,124);
                for(int k=-1;k<=1;k+=2)
                {
                    var channel=p+At(k*.831f,0);
                    Plate(Cast,channel,.15f,.49f,14);
                    Plate(Rim,channel+Vector3.up*.50f,.17f,.112f,13.85f);
                    for(int j=-3;j<=3;j++)
                    {
                        Vector3 clamp=channel+At(0,j*2.19f);
                        Plate(Enamel,clamp,.21f,.627f,.68f);
                        Plate(Brass,clamp+Vector3.up*.625f,.19f,.056f,.49f);
                        Plate(Cast,clamp+Vector3.up*.681f,.12f,.025f,.16f);
                    }
                }
                for(int k=-1;k<=1;k+=2)
                {
                    var end=p+At(0,k*6.82f);
                    Plate(Enamel,end,1.71f,.52f,.35f);
                    for (int j=-1;j<=1;j++) Plate(Brass,end+Vector3.up*.515f,.23f,.041f,.34f,26);
                }
                Vector3 leg=At(3.42f*side,8);
                Plate(Cast,leg,.72f,.32f,.9f);
                Plate(Rim,leg+Vector3.up*.32f,.59f,.21f,.76f);
                Plate(Enamel,leg+Vector3.up*.53f,.4f,.84f,.52f);
                Plate(Brass,leg+Vector3.up*1.37f,.44f,.175f,.57f);
                Plate(Enamel,leg+Vector3.up*4.53f,.55f,.79f,.71f);
                Plate(Rim,leg+Vector3.up*5.32f,.49f,.12f,.69f);
                for(int j=-1;j<=1;j++)
                    Plate(Cast,leg+new Vector3(j*.145f,5.43f,0),.1f,.07f,.14f);
            }
            Plate(Cast,new Vector3(0,5.2f,8),6.36f,.16f,.36f);
            for(int k=-1;k<=1;k+=2)
            {
                Plate(Enamel,new Vector3(k*2.12f,5.31f,8),1.97f,.156f,.5f);
                Plate(Lamp,new Vector3(k*2.12f,5.46f,8),1.61f,.06f,.23f);
            }
        }

        internal static void Install(Transform root, int stage, Vector3[] pads, out Mesh plant, out Mesh print)
        {
            var art=new WorkshopDressing();
            for(int i=0;i<art.sub.Length;i++) art.sub[i]=new List<int>(7500);
            art.Light(stage);
            foreach(var p in pads) art.Boost(p);
            if(stage==1) art.Sorter();
            // Only decorate permanent foundations, never project contact onto moving actors or doors.
            foreach (Transform group in root.parent)
            {
                if (group.name.StartsWith("FoundryMegaHall_",System.StringComparison.Ordinal)) continue;
                foreach(Transform item in group)
                {
                    if (item.name!="Bay" && item.name!="Service pad") continue;
                    if (!group.name.StartsWith("Approach_") && !group.name.StartsWith("Work cell ")) continue;
                    var center = root.InverseTransformPoint(item.position);
                    center.y=0;
                    if(item.name=="Bay") art.Sill(center,3.2f,2.67f);
                    else art.Sill(center,2.98f,4.48f);
                }
            }
            plant=new Mesh {name="Machined floor fittings"};
            plant.SetVertices(art.v);
            plant.subMeshCount=art.sub.Length;
            for(int i=0;i<art.sub.Length;i++) plant.SetTriangles(art.sub[i],i);
            plant.RecalculateNormals();
            plant.UploadMeshData(true);
            Attach(root,plant,new[] {
                Paint(new Color32(34,43,53,255)),Paint(new Color32(151,160,159,255)),
                Paint(new Color32(28,101,104,255)),Paint(new Color32(243,161,51,255)),
                DemoGeometry.Material(new Color(.34f,1.22f,.94f)) });
            var m=Transfers();
            print=null;
            if (m==null) return;
            print=new Mesh {name="Skylight and wheel transfers"};
            print.SetVertices(art.paper);
            print.SetColors(art.ink);
            print.SetUVs(0,art.uv);
            print.SetTriangles(art.idx,0);
            print.UploadMeshData(true);
            Attach(root,print,new[]{m});
        }

        // A soft footprint and engraved registration marks sit just above the top face of the inspection stand.
        internal static Mesh Platen(Transform bench)
        {
            Material ink=Transfers();
            if (ink==null) return null;
            var art=new WorkshopDressing();
            art.Stamp(0,Vector3.zero,3.78f,3.76f,0,0x000205,213);
            art.Stamp(0,Vector3.zero,2.96f,2.78f,0,0x010205,230);
            for(int n=0;n<60;n++)
            {
                float a=n*6;
                if(n%15==0 || n%15==14) continue;
                bool anchor=n%5==0;
                Vector3 p=Quaternion.Euler(0,a,0)*At(0,1.36f);
                art.Stamp(1,p,anchor?.038f:.014f,anchor?.117f:.058f,a,0x030505,178);
            }
            Mesh mesh=new Mesh {name="Indexed platen"};
            mesh.SetVertices(art.paper);
            mesh.SetUVs(0,art.uv);
            mesh.SetColors(art.ink);
            mesh.SetTriangles(art.idx,0);
            mesh.UploadMeshData(true);
            var stand=Node(bench,"Platen",Vector3.up*.56f);
            Attach(stand,mesh,new[]{ink});
            return mesh;
        }

        private static void Attach(Transform root,Mesh mesh,Material[] materials)
        {
            var anchor=Node(root,mesh.name,Vector3.zero);
            anchor.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=anchor.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterials=materials;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.lightProbeUsage=LightProbeUsage.Off;
        }
    }
}

