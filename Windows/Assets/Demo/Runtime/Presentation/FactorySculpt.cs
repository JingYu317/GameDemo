using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    // Y-up, nose along +Z. The display case and the fight use the same baked geometry.
    // R/G in DispatchSurface are edge abrasion and cavity occlusion, not albedo.
    internal sealed partial class FactorySculpt
    {
        const int Paint=0, Frame=1, Steel=2, Trim=3, Signal=4, Tyre=5;
        static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
        static readonly int[] Sides = { -1,1 };
        static readonly int[] Paints = {
            0, 0xb62f1c,0x28639a,0xa63612,0x146879,0x72b8cf,0x578245,
            0x635c91,0x3650a0,0xeb8c15,0xa91e17,0x39457a,0x267175,
            0x26618d,0xb23a1d,0x287774,0x729c26,0xac4023,0x486081,
            0x863328,0x273e6b,0xf5ad30,0x9a401f,0x558956,0x53a7bf,
            0x9c2943,0x37628b,0x75549b,0x588399,0xbe3520,0x363451,
            0xcc4822,0xe58718,0x6b64a5,0x2a7196,0xa33c24,0x43b18b,0x13747A,0x1a93bd,0xb8492b,0xdd6517
        };
        sealed class Part
        {
            internal Mesh Shape;
            internal Material[] Surface;
            internal Vector3 Pivot;
            internal int Mode;
            internal Transform Place(Transform parent,string label,float scale)
            {
                var node=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
                node.transform.SetParent(parent,false);
                node.transform.localScale=Vector3.one*scale;
                node.GetComponent<MeshFilter>().sharedMesh=Shape;
                node.GetComponent<MeshRenderer>().sharedMaterials=Surface;
                return node.transform;
            }
        }

        sealed class Rig
        {
            internal readonly List<Part> Parts = new List<Part>(4);
            internal Bounds Bounds;
        }
        static readonly Dictionary<int,Rig> Rigs = new Dictionary<int,Rig>();
        static readonly Dictionary<(int,int),Material> Surfaces = new Dictionary<(int,int),Material>();
        static Part harness,guard;
        static readonly Part[] intakes=new Part[8];
        // Preserve intentional hexagonal fasteners. Round major silhouettes at camera scale.
        int RoundSteps(int basis,float radius)
        {
            if(basis<8)return basis;
            bool light=Application.isMobilePlatform || Application.platform==RuntimePlatform.WebGLPlayer;
            if(light) return radius>=.38f ? basis+2 : basis;
            if(buildingId>30 && buildingId!=37)return basis+(radius>=.24f?4:2);
            return basis+(radius>=.38f?10:radius>=.16f?6:2);
        }
        static Shader surface;
        int buildingId, mode;
        Vector3 pivot;
        Rig assembling;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear()
        {
            if(loaderRoof!=null) Object.Destroy(loaderRoof.Shape);
            if(loaderLines!=null) Object.Destroy(loaderLines.Shape);
            loaderRoof=loaderLines=null;
            if(harness!=null) Object.Destroy(harness.Shape);
            harness=null;
            if(guard!=null)Object.Destroy(guard.Shape);
            guard=null;
            for(int i=0;i<intakes.Length;i++)
            {
                if(intakes[i]!=null) Object.Destroy(intakes[i].Shape);
                intakes[i]=null;
            }
            foreach(var rig in Rigs.Values)
                foreach(var piece in rig.Parts) Object.Destroy(piece.Shape);
            foreach(var mat in Surfaces.Values) Object.Destroy(mat);
            Rigs.Clear();
            Surfaces.Clear();
            surface=null;
        }

        // Parts are modelled in one space. Split only at the bearings and retain the
        // rest bounds, so that one shared mesh per joint fits both the bench and combat.
        // Collect disjoint bits of a face or a diagonal pair in a single mesh.
        // All allocation occurs once, on first bake. No per-foot renderer.
        const int Look=8, Feet=9, Claw=10;
        Dictionary<int,FactorySculpt> groups;
        FactorySculpt active;
        void Swap(FactorySculpt other)
        {
            (points,other.points)=(other.points,points);
            (normals,other.normals)=(other.normals,normals);
            (wear,other.wear)=(other.wear,wear);
            (faces,other.faces)=(other.faces,faces);
        }
        void Group(int key,Vector3 axis=default)
        {
            groups ??= new Dictionary<int,FactorySculpt>();
            if(!groups.TryGetValue(key,out active))
            {
                active=new FactorySculpt{buildingId=buildingId,assembling=assembling,pivot=axis,mode=key};
                groups.Add(key,active);
            }
            Swap(active);
        }
        void EndGroup(){Swap(active);active=null;}

        void Section(Vector3 axle, int kind)
        {
            if(points.Count!=0)
            {
                Part piece = Bake(buildingId, mode==0 ? "Hull" : "Actuator");
                piece.Pivot=mode==Look && pivot==Vector3.zero ? piece.Shape.bounds.center : pivot;
                piece.Mode=mode;
                if(assembling.Parts.Count==0) assembling.Bounds=piece.Shape.bounds;
                else assembling.Bounds.Encapsulate(piece.Shape.bounds);
                assembling.Parts.Add(piece);
            }
            pivot=axle;
            mode=kind;
        }

        internal static bool Airborne(int id) => id is 4 or 5 or 7 or 11 or 15 or 18 or 21 or 24 or 25 or 27 or 30 or 36;
        internal static bool Build(Transform body,Transform chassis,int stage,string role)
        {
            int id=role switch {
                "Chaser"=>31, "Dasher"=>32, "Gunner"=>33, "Shield"=>34, "Carrier"=>35, "Repair"=>36,
                "ArcSpider"=>38, "CableHound"=>39, "KilnCrawler"=>40,
                "Boss" or "PressForeman" or "PumpSentinel" or "SwitchWarden" or "FreightHook" or "NightShunter"
                    => Mathf.Clamp(stage,1,30),
                _=>0
            };
            if(id==0) return false;
            if(role=="Boss" && (id is 25 or 27 or 28 or 30))
                return FoundryBeast.Build(body,id,body==chassis,zenith:true);
            if(role=="Boss" && (id is 4 or 11 or 16 or 23 or 24))
                return FoundryBeast.Build(body,id,body==chassis,prism:true);
            if(role=="Boss" && (id is 5 or 7 or 15 or 18 or 21))
                return FoundryBeast.Build(body,id,body==chassis,aero:true);
            if(role=="Boss" && (id is 8 or 10 or 12 or 13 or 20))
                return FoundryBeast.Build(body,id,body==chassis,arthro:true);
            if(role=="Boss" && (id is 3 or 9 or 14 or 17 or 22))
                return FoundryBeast.Build(body,id,body==chassis,true);
            if(role=="Boss" && (id is 1 or 6 or 19 or 26 or 29))
                return FoundryBeast.Build(body,id,body==chassis);
            if(id==2 && role=="Boss" && body!=chassis)return SteelMantis.Build(body);
            bool chief=id<=30;
            if(!Rigs.TryGetValue(id,out Rig rig))
            {
                rig=new Rig();
                var sculpt=new FactorySculpt{buildingId=id,assembling=rig};
                if(id<=10) sculpt.FirstBeasts(id);
                else if(id<=20) sculpt.SecondBeasts(id);
                else if(id<=30) sculpt.LastBeasts(id);
                else if(id<=33) sculpt.MobFront(id);
                else if(id<=36) sculpt.MobGuard(id);
                else sculpt.MobFerals(id);
                sculpt.Section(Vector3.zero,0);
                if(sculpt.groups!=null)
                    foreach(var group in sculpt.groups.Values) group.Section(Vector3.zero,0);
                Rigs.Add(id,rig);
            }
            float size=id switch {
                30=>7.2f, 10 or 20 or 24 or 27 or 29=>6.32f,
                4 or 5 or 7 or 11 or 15 or 18 or 21 or 25=>6f,
                34 or 35 or 38 or 39 or 40=>2.18f,
                _=>chief ? 5.12f : 1.82f
            };
            var b=rig.Bounds;
            float scale=size/Mathf.Max(.01f,Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z)));
            var seat=ShiftWorld.Node(body,chief ? $"Boss_S{id:00}" : $"Mob_S{stage:00}",
                -new Vector3(b.center.x,b.min.y,b.center.z)*scale);
            var motion=seat.gameObject.AddComponent<BeastMotion>();
            motion.Bind(id,scale,body==chassis,rig.Parts.Count);
            foreach(var part in rig.Parts)
            {
                if(part.Mode==0) part.Place(seat,"Hull",scale);
                else
                {
                    var pin=ShiftWorld.Node(seat,"Bearing",part.Pivot*scale);
                    part.Place(pin,"Actuator",scale).localPosition=-pin.localPosition;
                    if(part.Mode==11) pin.name="ClutchCover";
                    else motion.Attach(pin,part.Mode);
                }
            }
            motion.LinkJaw();
            return true;
        }

        // Workwear reads by colour at play distance. All trims share the pilot's animated torso.
        internal static void EquipPilot(Transform root)
        {
            Transform body=root.Find("Body");
            if(body==null || body.GetComponentInChildren<MeshRenderer>()==null) return;
            const int pilot=37;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                string name=r.name;
                int suffix=name.IndexOf('.');
                if(suffix>=0) name=name.Substring(0,suffix);
                int slot=name switch {
                    "SafetyHelmet" or "HelmetBrim" or "KneePad" or "BeltBumper" or "ShoulderGuard" => Trim,
                    "BrowLamp" or "ChestCore" or "VisorGlow" => Signal,
                    "BackHousing" or "Forearm" or "ShinGuard" or "ChestHatch" => Paint,
                    "AirCylinder" or "TankValve" => Steel,
                    _ => -1
                };
                if(slot>=0) r.sharedMaterial=Finish(pilot,slot);
            }
            if(harness==null)
            {
                var kit=new FactorySculpt{buildingId=pilot};
                kit.Box(Frame,0,1.285f,-.358f,.156f,.406f,.121f);
                kit.Box(Signal,0,1.322f,-.425f,.097f,.205f,.031f);
                kit.Box(Trim,0,1.118f,-.422f,.155f,.059f,.03f);
                foreach(int i in Sides)
                {
                    for(int j=-1;j<=1;j+=2)
                        kit.Disc(Frame,new Vector3(i*.133f,1.307f+j*.12f,-.33f),Y,.09f,.049f,14);
                    kit.Arch(Paint,new Vector3(i*.13f,1.516f,-.324f),new Vector3(i*.289f,1.625f,-.269f),
                        new Vector3(i*.251f,1.31f,-.062f),.031f);
                    kit.Box(Steel,.207f*i,1.352f,.186f,.083f,.218f,.064f,5,0,14*i);
                }
                // Twin regulators, insulated return hoses and the protective cage around the work light.
                foreach(int side in Sides)
                {
                    var pos=new Vector3(side*.138f,1.31f,-.342f);
                    kit.Disc(Paint,pos,Y,.076f,.206f,18);
                    kit.Disc(Trim,pos+Y*.157f,Y,.06f,.039f,16);
                    kit.Disc(Steel,pos+Y*.184f,Y,.032f,.022f,12);
                    kit.Arch(Frame,pos+Y*.19f,pos+Y*.275f-Z*.14f,new Vector3(side*.065f,1.461f,-.402f),.021f);
                    kit.Disc(Steel,new Vector3(side*.068f,1.32f,-.447f),Y,.011f,.265f,8);
                    for(int j=0;j<3;j++)
                        kit.Disc(Trim,pos+Y*((j-1)*.053f),Y,.08f,.013f,12);
                }
                for(int j=0;j<4;j++)kit.Box(Frame,0,1.242f+j*.056f,-.449f,.14f,.013f,.018f);
                kit.OperatorCowl();
                harness=kit.Bake(pilot,"Operator harness");
            }
            var bracket=ShiftWorld.Node(root,"Pack clips",Vector3.zero);
            bracket.SetParent(body,true);
            harness.Place(bracket,"Tank clamps and work light",1);
        }

        // Flush service covers. All detail stays inside the foot clearance of the walkable deck.
        internal static void ServicePorts(Transform floor,int theme)
        {
            if(intakes[theme]==null)
            {
                var k=new FactorySculpt();
                int accent=theme==2||theme==1?Trim:Paint;
                k.Disc(Frame,Y*.002f,Y,1.26f,.017f,32);
                k.Disc(Tyre,Y*.012f,Y,1.106f,.008f,32);
                k.Ring(Steel,Y*.013f,Y,1.155f,.016f,36);
                int n=8+theme%3*2;
                for(int j=0;j<n;j++)
                {
                    var q=Quaternion.Euler(0,360f*j/n,0);
                    var a=q*Z;
                    k.Disc(Steel,a*1.209f+Y*.014f,Y,.041f,.018f,6);
                    if(theme%2==0)
                        k.Plate(accent,a*.64f+Y*.019f,new Vector3(.117f,.018f,.798f),.013f,q*Quaternion.Euler(0,12,0));
                }
                if(theme%2!=0)
                    for(int j=-6;j<=6;j++){
                        float z=j*.159f;
                        k.Box(accent,0,.021f,z,2*Mathf.Sqrt(1.12f-z*z),.015f,.079f);
                    }
                k.Disc(Frame,Y*.032f,Y,.33f,.021f,20);
                k.Disc(accent,Y*.046f,Y,.238f,.016f,8);
                k.Disc(Steel,Y*.059f,Y,.113f,.011f,6);
                intakes[theme]=k.Bake(1+theme,"Service port");
            }
            for(int j=0;j<4;j++)
            {
                var socket=intakes[theme].Place(floor,"Flush access cover",1);
                socket.localPosition=new Vector3((j%2==0?1:-1)*(j<2?9.45f:24.15f),0,(j%2==0?-1:1)*(j<2?6.3f:13.65f));
                socket.localRotation=Quaternion.Euler(0,theme*45,0);
                socket.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        internal static Transform Foreguard(Transform host)
        {
            if(guard==null)
            {
                var k=new FactorySculpt();
                for(int n=-3;n<=3;n++)
                {
                    Quaternion q=Quaternion.Euler(0,n*22f,0);
                    Vector3 p=q*Z*2.76f;
                    k.Plate(Frame,p,new Vector3(1.01f,.54f,.23f),.18f,q);
                    k.Plate(Trim,p+q*Z*.12f,new Vector3(.90f,.31f,.085f),.2f,q);
                    k.Plate(Signal,p+Y*.279f,new Vector3(.74f,.041f,.118f),.23f,q);
                    k.Disc(Steel,p+q*Z*.175f,q*Z,.094f,.055f,8);
                }
                guard=k.Bake(14,"Breakaway plates");
            }
            var ring=guard.Place(host,"Front armour",1);
            ring.localPosition=Y*.54f;
            return ring;
        }

        static Material Finish(int id,int slot)
        {
            bool frost=id is 4 or 5 or 11 or 15 or 20 or 24 or 26 or 28 or 38;
            bool acid=id is 16 or 23 or 36;
            int rgb=slot switch {
                Paint=>Paints[id], Frame=>0x25303e, Steel=>0xb9b9b1,
                Trim=>id is 25 or 27 ? 0xecdfff : id==37 ? 0xffae20 : frost ? 0xe3f6ff : acid ? 0xf1eb72 : 0xf7ad38,
                Signal=>id is 25 or 27 ? 0xff58f5 : id is 36 or 37 ? 0x5affde : frost ? 0x43eaff : acid ? 0x9cff49 : id==30 ? 0xff395e : 0xff490f,
                _=>0x181b21
            };
            if(Surfaces.TryGetValue((rgb,slot),out Material m)) return m;
            if(surface==null) surface=Resources.Load<Shader>("DispatchSurface") ?? Shader.Find("Universal Render Pipeline/Lit");
            m=new Material(surface){ name=$"Forge {slot} {rgb:X6}", enableInstancing=true };
            Color paint=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            m.SetColor("_BaseColor",paint);
            m.SetFloat("_Metallic",slot==Steel?.76f:slot==Frame?.6f:slot==Tyre?.04f:.29f);
            m.SetFloat("_Smoothness",slot==Tyre?.18f:slot==Paint?.49f:.63f);
            if(m.HasProperty("_PressedFinish"))
            {
                m.SetFloat("_PressedFinish",slot==Signal?0:slot==Tyre?.28f:.83f);
                m.SetFloat("_MachineFinish",1f);
                m.SetFloat("_Brushed",slot==Steel?.96f:.21f);
                m.SetFloat("_SurfaceGrain",slot==Signal?0:.55f);
                m.SetFloat("_Wear",slot==Signal?0:.48f);
                // Cell glass replaces the authored emission with cyan. Reserve it for cool tanks.
                m.SetFloat("_CellGlass",slot==Signal && frost ? 1 : 0);
            }
            if (id==37 && slot==Trim)
            {
                m.SetFloat("_Metallic",.16f);
                m.SetColor("_EmissionColor",paint.linear*.31f);
            }
            if(slot==Signal)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor",paint.linear*(id==37?2.1f:3.3f));
            }
            Surfaces.Add((rgb,slot),m);
            return m;
        }

        List<Vector3> points=new List<Vector3>(), normals=new List<Vector3>();
        List<Color32> wear=new List<Color32>();
        List<int>[] faces={ new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>() };
        internal static readonly Dictionary<Mesh,Vector3[]> PortSamples=new Dictionary<Mesh,Vector3[]>();
        Part Bake(int id,string title)
        {
            var mesh=new Mesh{name=$"{title} {id:00}"};
            if(points.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(wear);
            var mats=new List<Material>();
            for(int i=0;i<faces.Length;i++) if(faces[i].Count>0) mats.Add(Finish(id,i));
            mesh.subMeshCount=mats.Count;
            int sub=0;
            foreach(var group in faces)
            {
                if(group.Count>0) mesh.SetTriangles(group,sub++,false);
                group.Clear();
            }
            mesh.RecalculateBounds();
            if(id>=1 && id<=30 && id!=2 && points.Count>0){
                var ends=new Vector3[3];
                for(int k=0;k<3;k++){
                    var axis=k==2?new Vector3(0,1,-.67f):new Vector3(k==0?-.69f:.69f,.34f,1);
                    float best=float.NegativeInfinity;
                    foreach(var p in points){
                        float d=Vector3.Dot(p,axis);
                        if(d>best){best=d;ends[k]=p;}
                    }
                }
                PortSamples[mesh]=ends;
            }
            mesh.UploadMeshData(true);
            points.Clear(); normals.Clear(); wear.Clear();
            return new Part{Shape=mesh,Surface=mats.ToArray()};
        }

        void Point(Vector3 p,Vector3 n,byte edge=0,byte cavity=0)
        {
            points.Add(p);
            normals.Add(n);
            wear.Add(new Color32(edge,cavity,0,255));
        }

        void Tri(int slot,int a,int b,int c)
        {
            var list=faces[slot];
            list.Add(a); list.Add(b); list.Add(c);
        }

        // Clockwise perimeter seen from above (positive Y normal).
        readonly Vector3[] rim=new Vector3[32];
        void Plate(int slot,Vector3 center,Vector3 size,float cut,Quaternion turn)
        {
            Vector3 half=size*.5f;
            float t=Mathf.Min(size.x,size.z);
            float bevel=Mathf.Min(size.y*.22f,t*.07f);
            Vector3 up=turn*Y;
            for(int h=0;h<4;h++)
            {
                float lip=h==0 || h==3 ? bevel : 0;
                float x=half.x-lip,z=half.z-lip,c=cut*(t-2*lip);
                float y=h<2 ? -half.y+bevel-lip : half.y-bevel+lip;
                int j=8*h;
                rim[j]=new Vector3(-x+c,y,-z); rim[j+1]=new Vector3(-x,y,-z+c);
                rim[j+2]=new Vector3(-x,y,z-c); rim[j+3]=new Vector3(-x+c,y,z);
                rim[j+4]=new Vector3(x-c,y,z); rim[j+5]=new Vector3(x,y,z-c);
                rim[j+6]=new Vector3(x,y,-z+c); rim[j+7]=new Vector3(x-c,y,-z);
                for(int k=j;k<j+8;k++) rim[k]=center+turn*rim[k];
                if(h==0 || h==3)
                {
                    int start=points.Count;
                    for(int i=0;i<8;i++) Point(rim[j+i],h==0?-up:up);
                    for(int i=1;i<7;i++) Tri(slot,start,start+(h==0?i+1:i),start+(h==0?i:i+1));
                }
                if(h==0) continue;
                for(int i=0;i<8;i++)
                {
                    int k=j+i,l=j+(i+1)%8;
                    Vector3 a=rim[k-8],b=rim[l-8],d=rim[k];
                    Vector3 n=Vector3.Cross(b-a,d-a).normalized;
                    int start=points.Count;
                    byte edge=(byte)(h==2?0:172);
                    Point(a,n,edge,(byte)(h==1?108:0)); Point(b,n,edge,(byte)(h==1?108:0));
                    Point(rim[l],n,edge); Point(d,n,edge);
                    Tri(slot,start,start+1,start+2); Tri(slot,start,start+2,start+3);
                }
            }
        }

        void Box(int m,float x,float y,float z,float w,float h,float d,float pitch=0,float yaw=0,float roll=0)
            =>Plate(m,new Vector3(x,y,z),new Vector3(w,h,d),.16f,Quaternion.Euler(pitch,yaw,roll));

        // Lathe in a local radial plane. Each profile interval has a separate normal
        // so flange lips stay crisp while the circumference stays smooth.
        void Band(int slot,Vector3 a,Vector3 b,float r,float s,int count,byte edge=0,bool inside=false)
        {
            Vector3 axis=(b-a).normalized;
            Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)<.95f?Y:X).normalized,v=Vector3.Cross(axis,u);
            float offset=(r-s)/(b-a).magnitude;
            int start=points.Count;
            for(int i=0;i<count;i++)
            {
                float angle=2*Mathf.PI*i/count;
                Vector3 d=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
                Vector3 n=(d+axis*offset).normalized;
                if(inside) n=-n;
                Point(a+r*d,n,edge); Point(b+s*d,n,edge);
                int k=start+i*2,l=start+((i+1)%count)*2;
                if(inside)
                {
                    if(r>0) Tri(slot,k,k+1,l);
                    if(s>0) Tri(slot,k+1,l+1,l);
                }
                else
                {
                    if(r>0) Tri(slot,k,l,k+1);
                    if(s>0) Tri(slot,k+1,l,l+1);
                }
            }
        }

        void Disc(int slot,Vector3 p,Vector3 axis,float radius,float length,int n=16)
        {
            n=RoundSteps(n,radius);
            axis.Normalize();
            float bevel=Mathf.Min(radius*.13f,length*.21f);
            Vector3 a=p-axis*(length*.5f),b=p+axis*(length*.5f);
            Band(slot,a,a+axis*bevel,radius-bevel,radius,n,168);
            Band(slot,a+axis*bevel,b-axis*bevel,radius,radius,n);
            Band(slot,b-axis*bevel,b,radius,radius-bevel,n,168);
            for(int j=0;j<2;j++)
            {
                int start=points.Count;
                Vector3 normal=j==0?-axis:axis;
                Vector3 u=Vector3.Cross(normal,Mathf.Abs(normal.y)<.95f?Y:X).normalized,v=Vector3.Cross(normal,u);
                for(int i=0;i<n;i++)
                {
                    float angle=2*Mathf.PI*i/n;
                    Point((j==0?a:b)+(u*Mathf.Cos(angle)+v*Mathf.Sin(angle))*(radius-bevel),normal);
                }
                for(int i=1;i<n-1;i++) Tri(slot,start,start+i,start+i+1);
            }
        }

        void Ring(int slot,Vector3 p,Vector3 normal,float radius,float tube,int segments=28)
        {
            segments=RoundSteps(segments,radius);
            normal.Normalize();
            Vector3 u=Vector3.Cross(normal,Mathf.Abs(normal.y)<.95f?Y:X).normalized,v=Vector3.Cross(normal,u);
            int start=points.Count;
            for(int i=0;i<segments;i++)
            {
                float angle=2*Mathf.PI*i/segments;
                Vector3 d=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
                for(int j=0;j<8;j++)
                {
                    float phi=2*Mathf.PI*j/8;
                    Vector3 n=d*Mathf.Cos(phi)+normal*Mathf.Sin(phi);
                    Point(p+d*radius+n*tube,n);
                    int a=start+i*8,b=start+((i+1)%segments)*8,k=(j+1)%8;
                    Tri(slot,a+j,b+j,a+k); Tri(slot,b+j,b+k,a+k);
                }
            }
        }

        void Arch(int slot,Vector3 a,Vector3 b,Vector3 c,float radius,bool taper=false)
        {
            int start=points.Count;
            Vector3 u=Vector3.Cross(b-a,c-b).normalized;
            for(int i=0;i<=12;i++)
            {
                float t=i/12f;
                Vector3 p=Vector3.Lerp(a,b,t),q=Vector3.Lerp(b,c,t);
                Vector3 v=Vector3.Cross((q-p).normalized,u);
                for(int j=0;j<10;j++)
                {
                    float angle=Mathf.PI*j/5f;
                    Vector3 n=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
                    Point(Vector3.Lerp(p,q,t)+n*radius*(taper?1-t:1),n);
                    if(i==12) continue;
                    int k=start+i*10,l=(j+1)%10;
                    Tri(slot,k+j,k+l,k+j+10);
                    if(!taper || i!=11) Tri(slot,k+j+10,k+l,k+l+10);
                }
            }
        }
    }
}
