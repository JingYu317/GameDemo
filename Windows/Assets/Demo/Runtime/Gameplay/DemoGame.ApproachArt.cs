using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private sealed partial class Approach
        {
            private readonly Transform[] gates = new Transform[2], hazard = new Transform[2],
                pointers = new Transform[2], wheels = new Transform[2];
            private readonly float[] lift = { -1, -1 };
            private Transform ram, warningLights, hook;
            private readonly Transform[] pallets = new Transform[6];
            private static readonly Color Enamel = new Color32(46,115,109,255);
            private static readonly Color Copper = new Color32(175,86,48,255);
            private static readonly Color Amber = new Color(1.6f,.64f,.09f);

            private void Build()
            {
                if(stage==2&&game.lineA!=null){
                    DayRig.Place(root,"PH/utility_box_01",Control.x,Control.z,1.65f);
                    warningLights=Node(root,"Press warning",Vector3.zero);
                    for(int j=-1;j<=1;j+=2)
                        Block(warningLights,"Limit",new Vector3(0,.11f,j*2),new Vector3(5.7f,.04f,.09f),Amber,true);
                    warningLights.gameObject.SetActive(false);
                    ram=Node(root,"Drop die",new Vector3(0,3.55f,1.98f));
                    var die=Fit("ForgeHammerHead",ram,Vector3.zero,4.7f,1.15f);
                    var frame=Fit("ForgePressFrame",root,At(0,2),7,3.4f);
                    foreach(var asset in new[]{die,frame})
                    foreach(var piece in asset.GetComponentsInChildren<Renderer>()){
                        var m=piece.sharedMaterials;
                        for(int i=0;i<m.Length;i++)m[i]=ShearAssets.Finish("die");
                        piece.sharedMaterials=m;
                        DayRig.Paint(piece.transform,asset==die?new Color(1.62f,1.16f,.45f):new Color(.51f,.89f,1.41f));
                    }
                    return;
                }
                // Free approaches on all four sides. Machinery stays local to the station.
                if(game.lineA==null)for (int side = -1; side <= 1; side += 2)
                {
                    if (stage != 12)
                    {
                        MachineBay(stage == 1 ? "MillCellRack" : "MillCompressor",side,side*12.5f);
                        MachineBay(stage == 1 ? "RiggingWinch" : "MillSlagCar",side,-side*14.5f);
                    }
                    else MachineBay("MillExchanger",side,side*14.5f);
                }
                if (stage == 12)
                {
                    Valve(0,ValvePos(0),JetZ(0));
                    Valve(1,ValvePos(1),JetZ(1));
                }
                else
                {
                    Desk(Control);
                    if (stage == 1)
                    {
                        gates[0] = Shutter(root,"Sorting lift",At(0,ExitZ),6.6f);
                        Sorter();
                    }
                    else Press();
                }
            }

            // Fit the authored machine to its gameplay footprint, including models with offset pivots.
            internal static Transform Fit(string asset, Transform parent, Vector3 foot, float width, float depth)
            {
                var anchor = Node(parent,asset,foot);
                var model = MachineModels.Build(asset,anchor,Vector3.zero);
                var pieces = model.GetComponentsInChildren<Renderer>();
                if (pieces.Length == 0) return anchor;
                var bounds = pieces[0].bounds;
                foreach (var piece in pieces) bounds.Encapsulate(piece.bounds);
                float size = Mathf.Min(width/Mathf.Max(.01f,bounds.size.x),depth/Mathf.Max(.01f,bounds.size.z));
                model.localPosition -= new Vector3(bounds.center.x-anchor.position.x,bounds.min.y-anchor.position.y,bounds.center.z-anchor.position.z);
                anchor.localScale = Vector3.one * size;
                return anchor;
            }

            private void MachineBay(string asset, float side, float z)
            {
                Vector3 p = At(side*10.99f,z);
                var basePlate = Block(root,"Service pad",p+Vector3.up*.12f,new Vector3(2.98f,.24f,4.48f),Steel);
                var solid = basePlate.gameObject.AddComponent<BoxCollider>();
                solid.center = Vector3.up * 2;
                solid.size = new Vector3(1,5,1);
                Fit(asset,root,p+Vector3.up*.24f,2.84f,4.28f);
                for (int edge=-1;edge<=1;edge+=2)
                    Block(root,"Safety lip",p+new Vector3(0,.28f,edge*2.16f),new Vector3(2.86f,.11f,.14f),Yellow);
            }

            private void Desk(Vector3 point)
            {
                Fit("MillControlDesk",root,point,1.8f,1.32f);
                var pad = Block(root,"Desk plinth",point+Vector3.up*.07f,new Vector3(1.9f,.14f,1.38f),Enamel);
                var box = pad.gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(.88f,9,.86f);
                box.center = Vector3.up*4;
                Block(root,"Key",point+new Vector3(0,.17f,-.7f),new Vector3(1.5f,.09f,.09f),Amber,true);
            }

            private void Sorter()
            {
                for (int side=-1;side<=1;side+=2)
                {
                    var belt = Node(root,"Roller line",At(side*13.7f,side*3f));
                    Block(belt,"Belt",Vector3.up*.15f,new Vector3(1.7f,.30f,14f),Rubber);
                    for (int i=0;i<15;i++)
                        Part(belt,"Roller",PrimitiveType.Cylinder,new Vector3(0,.32f,i*.92f-6.5f),
                            new Vector3(.26f,.8f,.26f),Steel).localRotation=Quaternion.Euler(0,0,90);
                    Block(belt,"Fence",new Vector3(-side*.85f,.31f,0),new Vector3(.15f,.58f,14),Yellow);
                    var box=belt.gameObject.AddComponent<BoxCollider>();
                    box.size=new Vector3(1.82f,1.2f,14);
                    box.center=Vector3.up*.56f;
                    for(int n=0;n<3;n++)
                    {
                        Vector3 seat = new Vector3(0,.46f,(n-1)*4f);
                        pallets[n+(side>0?3:0)] = n==1 ? Cargo(belt,seat,false) :
                            Fit("ReinforcedCrate",belt,seat,1.42f,1.55f);
                    }
                    for (int i=0;i<6;i++)
                        Block(root,"Loading lane",new Vector3(side*12.22f,.038f,i*2.04f-5.17f+side*3f),
                            new Vector3(.12f,.02f,1.27f),Yellow);
                    for(int n=0;n<5;n++)
                        Block(root,"Keep clear",new Vector3(side*(10.48f+.38f*n),.038f,-7.15f+side*3f),
                            new Vector3(.21f,.02f,.72f),Yellow).localRotation=Quaternion.Euler(0,side*35,0);
                }
                var cage=gates[0];
                for(int n=-1;n<=1;n++)
                    Cargo(cage,new Vector3(n*1.78f,.04f,.88f),false);
                for (int s=-1;s<=1;s+=2)
                {
                    Block(root,"Column",new Vector3(3.42f*s,2.5f,ExitZ),new Vector3(.25f,5,.36f),Yellow);
                    Block(cage,"Hoist strap",new Vector3(2.5f*s,2.78f,0),new Vector3(.075f,3.9f,.075f),Rubber);
                }
                Block(root,"Gantry",new Vector3(0,5,ExitZ),new Vector3(7.4f,.4f,.54f),Yellow);
                hook=Node(root,"Pulley",new Vector3(0,4.68f,ExitZ));
                Fit("ReturnWinch",hook,Vector3.zero,1.55f,1);
                Fit("ClampHook",hook,new Vector3(0,-1.7f,0),1.05f,.85f);
                Block(hook,"Cable",Vector3.down*.63f,new Vector3(.09f,1.31f,.09f),Steel);
            }

            private void Press()
            {
                Block(root,"Anvil",Vector3.up*.047f,new Vector3(5.6f,.085f,4),Rubber);
                for (int n=-4;n<=4;n++)
                    Block(root,"Platen",new Vector3(n*.58f,.1f,0),new Vector3(.5f,.04f,3.5f),Steel);
                warningLights=Node(root,"Press warning",Vector3.zero);
                for(int side=-1;side<=1;side+=2)
                {
                    Block(root,"Bed edge",new Vector3(side*2.82f,.105f,0),new Vector3(.24f,.075f,4),Yellow);
                    for(int n=-6;n<=6;n++)
                        Block(root,"Caution",new Vector3(n*.41f,.13f,side*1.84f),new Vector3(.19f,.025f,.32f),Yellow)
                            .localRotation=Quaternion.Euler(0,-32,0);
                    Block(warningLights,"Edge lamps",new Vector3(0,.15f,side*2.07f),new Vector3(5.7f,.13f,.12f),Amber,true);
                    Block(root,"Lift post",new Vector3(side*3.1f,2,2),new Vector3(.41f,4,.53f),Copper).gameObject.AddComponent<BoxCollider>();
                }
                Block(root,"Lift header",new Vector3(0,4.12f,2),new Vector3(6.8f,.43f,.71f),Yellow);
                ram = Node(root,"Drop die",new Vector3(0,3.55f,1.98f));
                Fit("ForgeHammerHead",ram,Vector3.up*.15f,4.7f,1.15f);
                Block(ram,"Die",Vector3.zero,new Vector3(5.6f,.32f,.89f),Steel);
                for(int n=-5;n<=5;n++)
                    Block(ram,"Caution",new Vector3(n*.47f,0,-.46f),new Vector3(.22f,.3f,.03f),Yellow).localRotation=Quaternion.Euler(0,0,-32);
            }

            private void Valve(int index, Vector3 point, float z)
            {
                float side = Mathf.Sign(point.x);
                MachineBay("HeavySteamBoiler",side,z+1.55f);
                Part(root,"Steam main",PrimitiveType.Cylinder,point+new Vector3(side*2.44f,.44f,0),
                    new Vector3(.33f,2.44f,.33f),Copper).localRotation=Quaternion.Euler(0,0,90);
                var pedestal=Part(root,"Stem",PrimitiveType.Cylinder,point+Vector3.up*.58f,new Vector3(.93f,.58f,.93f),Enamel);
                pedestal.gameObject.AddComponent<BoxCollider>();
                var wheel=wheels[index]=Node(root,"Wheel",point+Vector3.up*1.28f);
                for(int i=0;i<8;i++)
                {
                    float angle=i*45;
                    var pivot=Node(wheel,"Rim",Vector3.zero);
                    pivot.localRotation=Quaternion.Euler(0,angle,0);
                    Block(pivot,"Grip",Vector3.forward*.68f,new Vector3(.58f,.16f,.16f),Danger);
                    if(i%2==0) Block(pivot,"Spoke",Vector3.forward*.35f,new Vector3(.1f,.1f,.64f),Yellow);
                }
                Part(root,"Dial",PrimitiveType.Cylinder,point+Vector3.up*1.36f,new Vector3(.78f,.065f,.78f),Ivory);
                pointers[index]=Node(root,"Pressure",point+Vector3.up*1.45f);
                Block(pointers[index],"Needle",Vector3.forward*.13f,new Vector3(.073f,.049f,.36f),Rubber);
                hazard[index]=Node(root,"Vent lamps",Vector3.zero);
                hazard[index].gameObject.SetActive(false);
                Block(root,"Drain",new Vector3(0,.051f,z),new Vector3(18.1f,.095f,1.55f),Steel);
                for (int s=-1;s<=1;s+=2)
                    Block(hazard[index],"Warning",new Vector3(0,.14f,z+s*.73f),new Vector3(18,.11f,.12f),Amber,true);
                for (int n=-9;n<=9;n++)
                {
                    Block(root,"Grating",new Vector3(n*.93f,.104f,z),new Vector3(.61f,.05f,1.24f),Rubber);
                    Block(root,"Hot",new Vector3(n*.93f,.137f,z),new Vector3(.2f,.021f,.84f),Yellow).localRotation=Quaternion.Euler(0,38,0);
                }
            }

            private void Animate(float dt)
            {
                if (hook != null)
                {
                    hook.localPosition=new Vector3(.74f*Mathf.Sin(age*1.4f),4.68f,ExitZ);
                    for(int i=0;i<pallets.Length;i++)
                    {
                        var pos=pallets[i].localPosition;
                        pos.z=(i%3-1)*4f+(i<3?-1:1)*1.26f*Mathf.Sin(age*.78f);
                        pallets[i].localPosition=pos;
                    }
                }
                for (int i=0;i<gates.Length;i++)
                {
                    if (lift[i] < 0 || lift[i] >= 1) continue;
                    lift[i]=Mathf.Min(1,lift[i]+dt*1.32f);
                    var gate=gates[i];
                    var local=gate.localPosition;
                    local.y = Mathf.SmoothStep(0,4.9f,lift[i]);
                    gate.localPosition=local;
                    if (lift[i] >= 1) gate.gameObject.SetActive(false);
                }
            }
        }
    }
}
