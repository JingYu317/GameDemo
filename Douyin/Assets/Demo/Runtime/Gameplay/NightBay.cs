using UnityEngine;

namespace NightShift
{
    internal sealed partial class NightBay
    {
        private readonly DemoGame game;
        internal readonly ShiftLeg Leg;
        internal readonly Vector3 Start, Exit;
        internal readonly DemoEnemy Machine;
        private readonly Transform world;
        private readonly GroundOutline target, tell, benchRing;
        private readonly Transform[] parts=new Transform[2];
        internal readonly Vector3[] Fixtures=new Vector3[2];
        private readonly bool[] set=new bool[2];
        private readonly Transform exitHandle, shutter;
        private float clock, delay=1.25f, wind, impact, age, charged;
        private int attackIndex;
        private Vector3 origin, heading, aimPoint;
        private bool aligned, ready, carrying;
        internal int ClearedPins => (set[0]?1:0)+(set[1]?1:0);
        internal bool Ready => ready;
        private bool markLost;
        internal bool Mastered => ready && !markLost && (Leg!=ShiftLeg.Echo || Alive);
        internal static string Standard(ShiftLeg leg) => leg switch {
            ShiftLeg.Shear=>"让折尺鹭亲自剪断两只门闩", ShiftLeg.Prism=>"接通受电口，全程避开棱镜鳐的光束",
            ShiftLeg.Echo=>"保留守卫，别把核心掉在路上", ShiftLeg.Bridge=>"全程不掉下桥",
            ShiftLeg.Bell=>"在钟腹第一次打开时击破它", _=>"" };
        internal bool Alive => Machine!=null && !Machine.Body.IsDead;
        private NightMachineRig Rig => Alive ? Machine.NightRig : null;
        private Vector3 Player => game.Player.position;
        private static Vector3 At(float x,float z) => new Vector3(x,0,z);
        private static float Range(Vector3 a,Vector3 b) { a.y=b.y=0; return Vector3.Distance(a,b); }
        internal string Brief => Leg switch {
            ShiftLeg.Shear=>"站到黄耳座后方，引剪刃划过门闩。剪刃定住就闪开。",
            ShiftLeg.Prism=>"沿光束找反光镜。转动镜座，把光接到蓝色受电口。",
            ShiftLeg.Echo=>"黑色胶带吸声。铁栅上的脚步会引来震波，敲空桶可以骗过听盘。",
            ShiftLeg.Bridge=>"等桥靠过来。先去中间的平台，再换另一段桥。",
            _=>"站在两只制动靴上引落锤。钟腹掀开时集中攻击。" };
        internal string Objective => ready ? "到出口离开" : Leg switch {
            ShiftLeg.Shear=>"切断门闩　"+ClearedPins+" / 2",
            ShiftLeg.Prism=>aligned ? "给炉门蓄电　"+Mathf.FloorToInt(Mathf.Min(1,charged/2.2f)*100)+"%" : "把反光镜对准受电口",
            ShiftLeg.Echo=>carrying ? "把核心带回隔音箱" : "拿到核心",
            ShiftLeg.Bridge=>CrossingObjective,
            _=>Rig!=null && Rig.ThroatOpen ? "击穿钟腹" : "引落锤砸断制动靴　"+ClearedPins+" / 2" };
        private int NearFixture => Range(Player,Fixtures[0])<Range(Player,Fixtures[1])?0:1;
        private int FirstPin => set[0]?1:0;
        internal Vector3 Guidance
        {
            get
            {
                if(ready) return Exit;
                switch(Leg)
                {
                    case ShiftLeg.Shear: return Fixtures[FirstPin];
                    case ShiftLeg.Prism:
                        if(Range(Player,Fixtures[NearFixture])<2.1f) return Fixtures[NearFixture];
                        return set[0] && set[1] ? receiver : Fixtures[!set[0]?0:1];
                    case ShiftLeg.Echo:
                        if(Range(Player,Decoys[NearDecoy])<1.65f && Range(Player,carrying?Exit:core.position)>1.85f)
                            return Decoys[NearDecoy];
                        return carrying ? Exit : core.position;
                    case ShiftLeg.Bridge: return CrossingGuide;
                    default: return ClearedPins==2 && Alive ? Machine.transform.position : Fixtures[FirstPin];
                }
            }
        }
        internal string Marker => ready ? "出口" : Leg switch { ShiftLeg.Shear=>"门闩",ShiftLeg.Prism=>aligned?"受电口":"反光镜",
            ShiftLeg.Echo=>carrying?"隔音箱":"核心",ShiftLeg.Bridge=>"往这里走",_=>ClearedPins==2?"钟腹":"制动靴" };

        internal NightBay(DemoGame owner,ShiftLeg leg)
        {
            game=owner; Leg=leg; world=ShiftWorld.Node(game.RunWorld,leg.ToString(),Vector3.zero);
            DemoVisualFactory.MachineBayFloor(world,leg);
            Start=leg==ShiftLeg.Bridge ? BridgeLayout.Start : leg==ShiftLeg.Echo ? At(-8,-4) : At(-6,-5.8f);
            Exit=leg==ShiftLeg.Bridge ? BridgeLayout.Exit : leg==ShiftLeg.Echo ? Start : At(7,6.4f);
            shutter = leg==ShiftLeg.Echo ? null : DemoVisualFactory.FreightDoor(world,Exit);
            var post=DemoVisualFactory.BayMarker(world,Exit,"Exit windlass",1.65f);
            exitHandle=MachineModels.Build("ReturnWinch",post,new Vector3(0,.19f,0));
            exitHandle.localScale=Vector3.one*.66f;
            tell=new GroundOutline(world,"Strike footprint",DemoGame.Danger,.095f);
            target=new GroundOutline(world,"Dead centre",DemoGame.Yellow,.05f);
            benchRing=new GroundOutline(world,"Freight pickup",DemoGame.Energy,.069f);
            Vector3 spawn;
            switch(leg)
            {
                case ShiftLeg.Shear:
                case ShiftLeg.Bell:
                    Fixtures[0]=leg==ShiftLeg.Shear ? At(-3,0):At(-3.2f,1);
                    Fixtures[1]=leg==ShiftLeg.Shear ? At(4.8f,2.4f):At(3.2f,1);
                    for(int i=0;i<2;i++)
                    {
                        var foot=DemoVisualFactory.BayMarker(world,Fixtures[i],"Brake shoe",1.76f);
                        parts[i]=MachineModels.Build(leg==ShiftLeg.Shear?"ShearJaw":"ReboundSpindle",foot,Vector3.up*.18f);
                        parts[i].localScale=Vector3.one*(leg==ShiftLeg.Shear?1.35f:.91f);
                    }
                    spawn=leg==ShiftLeg.Bell ? At(0,1):At(0,4.4f);
                    break;
                case ShiftLeg.Prism: PrepareOptics(); spawn=At(3.8f,2.8f);break;
                case ShiftLeg.Echo: PrepareEcho(); spawn=At(0,2.7f);break;
                default: PrepareCrossing(); spawn=At(0,BridgeLayout.PatrolZ)+Vector3.up*BridgeLayout.PatrolRailHeight;break;
            }
            int index=(int)leg-(int)ShiftLeg.Shear;
            Machine=game.Spawn(NightMachineRig.Kinds[index],spawn);
            previousStep=Start;
        }

        internal string Prompt()
        {
            if(ready) return Range(Player,Exit)<2.15f ? "离开关卡" : null;
            switch(Leg)
            {
                case ShiftLeg.Prism: return Range(Player,Fixtures[NearFixture])<1.95f ? "转动反光镜" : null;
                case ShiftLeg.Shear: return !Alive && Range(Player,Fixtures[FirstPin])<2 ? "手动退销" : null;
                case ShiftLeg.Echo:
                    if(!carrying && Range(Player,core.position)<1.90f) return "捡起核心";
                    if(carrying && Range(Player,Exit)<2.1f) return "放进隔音箱";
                    if(Range(Player,Decoys[NearDecoy])<1.65f) return "敲响空桶";
                    break;
            }
            return null;
        }

        internal bool Use()
        {
            string action=Prompt();
            if(action==null) return false;
            if(ready) { game.FinishMachineBay(); return true; }
            if(Leg==ShiftLeg.Prism)
            {
                int i=NearFixture; set[i]=!set[i];
                parts[i].localRotation=Quaternion.Euler(0,set[i]?-45:45,0);
                game.Sound.Play("dispatch_latch",.72f);
                TraceOptics();
            }
            if(Leg==ShiftLeg.Shear) { markLost=true; BreakPin(FirstPin); }
            if(Leg==ShiftLeg.Echo)
            {
                if(action=="捡起核心") { carrying=true; core.SetParent(game.Player,false); core.localPosition=new Vector3(-.42f,.97f,-.28f); game.Sound.Play("dispatch_latch",.69f); }
                else if(action=="放进隔音箱") { carrying=false; core.SetParent(world,true); core.position=Exit+Vector3.up*.55f; Release(); }
                else { Hear(Decoys[NearDecoy],true); game.Sound.Play("forklift_gear",.81f); }
            }
            return true;
        }
        private void Release()
        {
            if(ready) return;
            ready=true; wind=0; tell.Hide(); target.Hide();
            if(Alive){ Rig.Stress=0; Rig.Strike=0; }
            benchRing.Circle(Exit,1.22f);
            game.Sound.Play("dispatch_latch",.83f);
            game.ShowHint("出口开了，过去按互动键。",2.8f);
        }
        private void BreakPin(int i)
        {
            if(set[i]) return;
            set[i]=true;
            parts[i].localRotation=Quaternion.Euler(17,38,66);
            parts[i].localPosition+=Vector3.right*.46f;
            DemoEffects.ArmorBreak(Fixtures[i]+Vector3.up*.52f,Vector3.right);
            if(ClearedPins!=2) return;
            if(Leg==ShiftLeg.Shear) Release();
            else if(Alive) { Rig.ThroatOpen=true; charged=5.8f; game.ShowHint("钟腹打开，集中攻击！",2.4f); }
        }
        internal void Tick(float dt)
        {
            if(dt<=0) return;
            if(!ready && !Alive && Leg!=ShiftLeg.Bridge)
            {
                Release();
            }
            if(ready)
            {
                if(shutter!=null) shutter.localScale=new Vector3(1,Mathf.MoveTowards(shutter.localScale.y,.08f,dt*1.63f),1);
                if(shutter!=null) shutter.localPosition=Vector3.up*(1-shutter.localScale.y)*2.15f;
                if(Leg==ShiftLeg.Bridge)
                {
                    clock += dt;
                    delay -= dt;
                    TickCrossing();
                }
                if(Range(Player, Exit) <= 2.85f) { game.FinishMachineBay(); return; }
                return;
            }
            clock+=dt; delay-=dt;
            impact=Mathf.MoveTowards(impact,0,dt*3.4f);
            if(Alive) { Rig.Strike=impact; Rig.Stress=wind>0?1-Mathf.Clamp01(wind):0; }
            if(Leg==ShiftLeg.Shear) TickShear(dt);
            else if(Leg==ShiftLeg.Prism) TickOptics(dt);
            else if(Leg==ShiftLeg.Echo) TickEcho(dt);
            else if(Leg==ShiftLeg.Bridge) TickCrossing();
            else TickBell(dt);
        }
        private void Face(Vector3 point,float dt)
        {
            Vector3 d=point-Machine.transform.position; d.y=0;
            if(d.sqrMagnitude>.01f) Machine.transform.rotation=Quaternion.RotateTowards(Machine.transform.rotation,Quaternion.LookRotation(d),dt*260);
        }
        private void Pinpoint(Vector3 p,float size)
        {
            DemoEffects.Impact(p+Vector3.up*.33f,Vector3.up,DemoGame.Yellow,size);
            game.Sound.Play(Leg==ShiftLeg.Bell?"bell_drop":"heron_cut",.83f);
            game.BayContact(p,Leg==ShiftLeg.Bell);
        }
        private static float LineDistance(Vector3 p,Vector3 start,Vector3 dir,float length)
            =>Range(p,start+dir*Mathf.Clamp(Vector3.Dot(p-start,dir),0,length));
    }
}
