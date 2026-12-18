using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // Squad strings describe formations in spawn order. Each letter maps to a role with its own attack.
        internal enum Fixture { Sorter, Press, Furnace, Relay, Hold, Drop, Echo, Train, PressRow, Collect, Steam, Magnet, Escort }
        internal readonly struct PlantPlan
        {
            internal readonly Fixture Kind;
            internal readonly int Bearing, Flanks;
            internal readonly string Front, Rear, Name, Tip;
            internal PlantPlan(Fixture kind, int bearing, int flanks, string front, string rear, string name, string tip)
            {
                Kind=kind; Bearing=bearing; Flanks=flanks; Front=front; Rear=rear; Name=name; Tip=tip;
            }
        }
        private static readonly PlantPlan[] Plants =
        {
            new PlantPlan(Fixture.Sorter, 0, 2, "cdg", "csgdcc", "分拣台", "引铁牛撞上满载的货架，趁它卡住时反击。"),
            new PlantPlan(Fixture.Press, 25, 2, "cdg", "ccdsgr", "冲压机", "把敌人引上压床，再按左侧开关。"),
            new PlantPlan(Fixture.Furnace, -16, 1, "kccsg", "gskrcd", "浇铸槽", "扳动阀门，稍后烧穿中间的一排敌机。"),
            new PlantPlan(Fixture.Relay, 63, 2, "sgcc", "sarcdg", "双路电闸", "依次踩亮两座电闸，让附近的敌机短路。"),
            new PlantPlan(Fixture.Hold, 90, 3, "rdccg", "rsdgc", "检修台", "站稳两秒修复机体，离开后进度逐渐回落。"),
            new PlantPlan(Fixture.Drop, -45, 2, "hdcsg", "hcsgr", "吊钩", "把追兵引到黄框里，按开关放下吊架。"),
            new PlantPlan(Fixture.Echo, 155, 1, "sgscc", "dscrg", "回声鼓", "灯环收拢时敲鼓，震散周围的敌机。"),
            new PlantPlan(Fixture.Train, 80, 2, "cdhg", "scdgr", "双跨货道", "切换黄灯，让货车从敌人背后穿过。"),
            new PlantPlan(Fixture.PressRow, -92, 1, "hcsdg", "ccshrg", "连压床", "按开关依次砸下三座压床，沿亮起的顺序躲避。"),
            new PlantPlan(Fixture.Collect, 0, 2, "kcsdg", "rksmcg", "废料斗", "在料斗旁拆掉三台敌机，攒下对付首领的落锤。"),
            new PlantPlan(Fixture.Relay, 30, 3, "agsdc", "rsacdg", "配电柜", "踩亮两柜回满脉冲，首领出现后还能再用一次。"),
            new PlantPlan(Fixture.Steam, 180, 2, "scd", "dgsckr", "双蒸汽阀", "关阀充能。两阀全关能让首领泄压。"),
            new PlantPlan(Fixture.Magnet, 135, 1, "acsgd", "aadsrg", "磁极台", "反转磁极，将周围敌人拖向吸盘再引爆。"),
            new PlantPlan(Fixture.PressRow, 15, 2, "chds", "mhdsgr", "对压床", "两端先落，中间后落。带敌人从中路穿过。"),
            new PlantPlan(Fixture.Escort, -75, 3, "dcgas", "dracsg", "冷却泵", "跟上移动泵车，充满后立即冷却落锤。"),
            new PlantPlan(Fixture.Furnace, 180, 1, "ksmcd", "kksgcr", "排污闸", "从北侧开闸，清掉南北通道上的追兵。"),
            new PlantPlan(Fixture.Collect, -55, 3, "rgsch", "rsgahd", "焊接站", "在焊台旁拆掉两台敌机，积攒一次落锤。"),
            new PlantPlan(Fixture.Escort, 0, 2, "sgacm", "ardcsg", "发电车", "跟车蓄电，蓄满后给叉车充能并震退附近的敌机。"),
            new PlantPlan(Fixture.Train, -122, 1, "kkgcd", "ksdcrm", "窑车", "看灯躲窑车，切换轨道能让它撞上追兵。"),
            new PlantPlan(Fixture.Relay, 75, 3, "argdc", "rsgamc", "三路总闸", "依次踩亮三座电闸，让首领停机三秒。"),
            new PlantPlan(Fixture.Train, 145, 2, "hdcdg", "hdsrga", "试车线", "拨道岔改变试车方向，别挡在车头前。"),
            new PlantPlan(Fixture.Drop, 35, 1, "hsdcg", "rhscdm", "冲击吊架", "等敌人挤进黄框再放吊架，能一击打断首领。"),
            new PlantPlan(Fixture.Magnet, 0, 3, "kmgsc", "kdshgr", "磁力槽", "把追兵吸往中间，离开爆炸范围。"),
            new PlantPlan(Fixture.Train, 90, 2, "adchg", "adhsrg", "冷轨", "在货车进站前切轨，截断敌人的冲锋。"),
            new PlantPlan(Fixture.Train, -65, 3, "dahsc", "rhmdsc", "双列车", "两车先后进站，第二辆从对向驶来。"),
            new PlantPlan(Fixture.Echo, 20, 1, "mcsgh", "gmsrad", "气压鼓", "等绿灯亮起再敲鼓，返还技能冷却。"),
            new PlantPlan(Fixture.Collect, -175, 2, "rrgscd", "rahsdg", "回收臂", "在回收臂附近拆机，攒满后引首领来吃落锤。"),
            new PlantPlan(Fixture.Escort, 110, 3, "acdhg", "haksrg", "磁浮车", "跟车积攒脉冲，蓄满会打断附近的首领。"),
            new PlantPlan(Fixture.PressRow, 0, 2, "kghcd", "mksrgh", "压力舱", "先压中央再压两侧，沿反方向撤出。"),
            new PlantPlan(Fixture.Train, 88, 3, "haksdc", "arhkmgsc", "末班车", "在信号灯旁切换轨道，让列车撞停首领。"),
        };
        internal static PlantPlan PlantFor(int stage) => Plants[Mathf.Clamp(stage,1,Plants.Length)-1];
        private static EnemyRole PlantRole(char c) => c switch
        {
            'c' => EnemyRole.Chaser, 's' => EnemyRole.Shield, 'g' => EnemyRole.Gunner,
            'd' => EnemyRole.Dasher, 'm' => EnemyRole.Carrier, 'r' => EnemyRole.Repair,
            'a' => EnemyRole.ArcSpider, 'h' => EnemyRole.CableHound, 'k' => EnemyRole.KilnCrawler,
            _ => throw new System.ArgumentOutOfRangeException(nameof(c))
        };

        private void TuneFactoryMachine(EnemyDefinition data)
        {
            int s = roguelikeStageNumber;
            if (data.Role == EnemyRole.Boss)
            {
                // Durability in three tiers. Escort pressure is reserved for milestones.
                float tier = s % 10 == 0 ? 1.45f : s % 5 == 0 ? 1.14f : .88f;
                // A fresh practice ticket carries no accumulated draft ranks. EnemyArmor
                // also applies 8.5 x the district scale, so budget the final value here.
                float intro=s==1?.79f:s==2?.88f:s==3?.95f:1f;
                float baseHp=(1070+s*21)*tier*intro;
                if(settings.PracticeOnly)
                {
                    float milestone=s%10==0 ? 1.24f : s%5==0 ? 1.11f : 1;
                    float budget=(8200f+137f*s)*milestone;
                    baseHp=Mathf.Min(baseHp,budget/(8.5f*(1f+.035f*(s-1))));
                }
                data.Health = Mathf.Round(baseHp);
                data.Armor = Mathf.Round((106 + s * 4) * tier);
                data.Damage = Mathf.Lerp(14, 24, s / 30f);
                return;
            }
            data.Damage *= Mathf.Lerp(.66f, 1f, (s-1)/29f);
            if (s < 5) data.AttackInterval *= 1.15f;
        }

        private FactoryWorks works;
        // The fixtures own no victory flags. Ignoring a machine must never make a fight unwinnable.
        private sealed class FactoryWorks
        {
            private readonly DemoGame game;
            private readonly int stage;
            private readonly PlantPlan plan;
            private readonly Fixture kind;
            private readonly Transform root;
            private readonly Vector3 home;
            private readonly Transform[] pads = new Transform[3], rings = new Transform[3], beds = new Transform[3];
            private readonly Transform[] greens = new Transform[3], trainLamps = new Transform[2];
            private readonly System.Collections.Generic.HashSet<DemoEnemy> clipped = new System.Collections.Generic.HashSet<DemoEnemy>();
            private Transform vehicle, carriage, head;
            private float retract = -1;
            private readonly Transform[] drops = new Transform[3];
            private int index, scrap, step, lane, direction;
            private float clock, cycle, cooldown, wind = -1f, charge;
            private bool stopped, fired, reversing, active, switched;
            private const float TrainLead = 1.75f, Travel = 2.55f;
            private int Required => stage == 17 ? 2 : 3;
            private int Nodes => stage == 20 ? 3 : 2;
            private float Beat => Mathf.Repeat(clock, stage == 26 ? 2.35f : 3.2f);
            private bool OnBeat => Beat >= 1.05f && Beat < 1.83f;
            private bool Near => (game.Player.position - Point).sqrMagnitude <= 2.5f*2.5f;
            private Vector3 Point => pads[index].position;
            private bool Rail => kind == Fixture.Train;
            private static readonly Color Tarnish = new Color32(24,73,76,255);
            private static readonly Color Ready = new Color(.12f,1.35f,1.08f);
            private static readonly Color Hot = new Color(1.6f,.46f,.085f);
            internal bool Reserved(Vector3 p)
            {
                var local = p-home;
                if (Rail && Mathf.Abs(local.z) < 6f) return true;
                if (kind == Fixture.Escort && Mathf.Abs(local.x)<8f && Mathf.Abs(local.z)<4.5f) return true;
                foreach (var pad in pads)
                    if (pad != null && (pad.position-p).sqrMagnitude < 8f) return true;
                foreach (var bed in beds)
                    if (bed != null && InsideAt(bed, p)) return true;
                return false;
            }

            private static bool InsideAt(Transform t, Vector3 p)
            {
                Vector3 d = p - t.position;
                return Mathf.Abs(d.x) < .5f * t.localScale.x + 1f && Mathf.Abs(d.z) < .5f * t.localScale.z + 1f;
            }

            internal Vector3? Radar => stopped || cooldown > 0 || fired || wind >= 0 || (Rail && (active || reversing)) ? (Vector3?)null : Point;

            internal FactoryWorks(DemoGame game, int stage)
            {
                this.game=game;
                this.stage=stage;
                plan=PlantFor(stage);
                kind=plan.Kind;
                // In later bays the work cell sits in a different quadrant of the main hall.
                float x = Rail ? 0 : (stage % 3 - 1) * (stage < 10 ? 4 : 9);
                float z = Rail ? 0 : stage % 2 == 0 ? -2 : 2;
                home=game.lineA!=null?Vector3.zero:At(x,z);
                root=Node(game.RunWorld,"Work cell "+stage,home);
                if(game.lineA==null)game.Player.position=home + At(0, -8);
                string machinery = kind switch
                {
                    Fixture.Furnace => stage == 3 ? "MillForge" : "MillSteamDrum",
                    Fixture.Relay => "MillSwitchgear",
                    Fixture.Train => "MillSlagCar",
                    Fixture.Echo => "MillCompressor",
                    Fixture.Magnet => "MillCellRack",
                    Fixture.PressRow => "MillKiln",
                    Fixture.Collect => "MillSlagCar",
                    Fixture.Escort => "MillExchanger",
                    Fixture.Hold => "ServiceBay",
                    _ => "RiggingWinch"
                };
                int side = (stage & 1)==1 ? 1 : -1;
                // Solid silhouettes double as cover. The area around all controls remains clear.
                for(int k=-1;k<=1;k+=2)
                {
                    float cx=Rail ? k*9.3f : k*(kind==Fixture.Relay ? 12.2f : 10.8f);
                    float cz=Rail ? 9.3f : (stage%4==0 ? 8.7f : k*side*6.5f);
                    if(game.lineA!=null && k<0)cz=9.3f;
                    var at=At(cx,cz);
                    var bay = Node(root,"Bay",at);
                    var box=bay.gameObject.AddComponent<BoxCollider>();
                    box.size=new Vector3(3.18f,2f,2.62f);
                    box.center=Vector3.up;
                    Block(bay,"Base",Vector3.up*.12f,new Vector3(3.2f,.24f,2.66f),Rubber);
                    Approach.Fit(k==1 ? machinery : stage%3==0 ? "ReinforcedCrate" : "MillCellRack",bay,Vector3.up*.24f,3.1f,2.58f);
                    for(int j=-1;j<=1;j+=2)
                        Block(bay,"Bumper",new Vector3(j*1.5f,.2f,0),new Vector3(.14f,.24f,2.68f),Yellow);
                }
                if (kind==Fixture.Relay)
                {
                    Dial(0, At(-6*side,-3));
                    Dial(1, At(6*side,3));
                    if(Nodes==3) Dial(2,At(-7,9));
                    for (int i=1;i<Nodes;i++) rings[i].gameObject.SetActive(false);
                    return;
                }
                if (Rail)
                {
                    Dial(0,At(-5*side,0));
                    BuildTrain();
                    return;
                }
                if (kind==Fixture.Escort || kind==Fixture.Hold || kind==Fixture.Collect || kind==Fixture.Echo)
                {
                    Dial(0,At(0,0));
                    if(kind==Fixture.Escort)
                    {
                        carriage=Node(pads[0],"Dynamo",Vector3.up*.22f);
                        Approach.Fit("MillCompressor",carriage,Vector3.forward*1.96f,1.45f,1.22f);
                        pads[0].localPosition=At(0,3.3f);
                    }
                    return;
                }
                bool north = stage==16;
                Dial(0,north ? At(4,6) : At(side*5.6f,-4.9f));
                if (kind==Fixture.PressRow)
                {
                    for(int n=0;n<3;n++)
                    {
                        int pos=(stage==14 ? (n==0 ? 0 : n==1 ? 2 : 1) :
                                stage==29 ? (n==0 ? 1 : n==1 ? 0 : 2) : n)-1;
                        Bed(n,At(pos*4.45f,0),4.34f,6.7f);
                    }
                }
                else if(kind==Fixture.Furnace) Bed(0,Vector3.zero,north? 4:18,north?18:4);
                else Bed(0,Vector3.zero,6.9f,6.9f);
            }

            private void Dial(int i,Vector3 p)
            {
                var pad=pads[i]=Node(root,"Floor clutch",p);
                Part(pad,"Flange",PrimitiveType.Cylinder,Vector3.up*.063f,new Vector3(3.4f,.035f,3.4f),Rubber);
                Part(pad,"Rim",PrimitiveType.Cylinder,Vector3.up*.103f,new Vector3(3.1f,.024f,3.1f),Steel);
                Part(pad,"Clutch",PrimitiveType.Cylinder,Vector3.up*.131f,new Vector3(2.64f,.021f,2.64f),Tarnish);
                rings[i]=Node(pad,"Gauge",Vector3.up*.17f);
                greens[i]=Node(pad,"Ready",Vector3.up*.17f);
                greens[i].gameObject.SetActive(false);
                for(int n=0;n<8;n++)
                {
                    var q=Quaternion.Euler(0,n*45,0);
                    var p1=q*Vector3.forward*1.4f;
                    Block(rings[i],"Amber",p1,new Vector3(.72f,.04f,.16f),Hot,true).localRotation=q;
                    Block(greens[i],"Mint",p1,new Vector3(.9f,.05f,.23f),Ready,true).localRotation=q;
                }
                for(int j=0;j<=i;j++)
                    Block(pad,"Tooth",new Vector3((j-i*.5f)*.46f,.165f,0),new Vector3(.25f,.036f,1.21f),Ivory);
            }

            private void Bed(int i,Vector3 p,float w,float d)
            {
                Transform plinth=Node(root,"Drop bed",p);
                Block(plinth,"Plate",Vector3.up*.061f,new Vector3(w,.052f,d),Steel);
                Block(plinth,"Recess",Vector3.up*.091f,new Vector3(w-.38f,.028f,d-.38f),Rubber);
                for(int j=-1;j<=1;j+=2)
                {
                    Block(plinth,"Edge",new Vector3(0,.11f,j*(d*.5f-.15f)),new Vector3(w,.06f,.18f),Yellow);
                    for(int n=-2;n<=2;n++)
                        Block(plinth,"Stripe",new Vector3(j*(w*.5f-.44f),.12f,n*.59f),new Vector3(.63f,.035f,.2f),Yellow)
                            .localRotation=Quaternion.Euler(0,j*29,0);
                }
                var b=beds[i]=Node(plinth,"Strike footprint",Vector3.up*.14f);
                b.localScale=new Vector3(w,1,d);
                for(int j=-4;j<=4;j++)
                    Block(b,"Heating",new Vector3(0,0,j*.11f),new Vector3(.94f,.032f,.052f),Hot,true);
                b.gameObject.SetActive(false);
                if (kind == Fixture.PressRow || kind == Fixture.Drop)
                    drops[i] = BuildPunch(plinth, w, d);
            }

            // Open centre keeps the player and the warning footprint visible as the hoist comes down.
            private Transform BuildPunch(Transform frame, float w, float d)
            {
                var plate=Node(frame,"Press carriage",Vector3.zero);
                float x=w*.5f-.25f, z=d*.5f-.25f;
                for(int side=-1;side<=1;side+=2)
                {
                    Block(plate,"Strike shoe",new Vector3(0,0,side*z),new Vector3(w-.32f,.38f,.44f),Yellow);
                    Block(plate,"Skid",new Vector3(side*x,0,0),new Vector3(.35f,.39f,d-.84f),Tarnish);
                    Block(plate,"Die rib",new Vector3(side*x*.5f,0,0),new Vector3(.19f,.26f,d-.92f),Steel);
                    for(int j=-1;j<=1;j+=2)
                    {
                        var pin = new Vector3(side*x,.25f,j*z);
                        Block(plate,"Guide",pin,new Vector3(.48f,.27f,.48f),Rubber);
                        Block(plate,"Socket",pin+Vector3.up*.2f,new Vector3(.27f,.14f,.27f),Steel);
                        Block(plate,"Drop cable",pin+Vector3.up*3.8f,new Vector3(.072f,7.4f,.072f),Rubber);
                        Block(plate,"Hot corner",new Vector3(side*x*.77f,.206f,j*z),new Vector3(.31f,.048f,.34f),Hot,true);
                    }
                }
                plate.gameObject.SetActive(false);
                return plate;
            }

            private void MovePunch(float dt)
            {
                if (head != null && retract >= 0f)
                {
                    retract+=dt;
                    float lift=Mathf.Clamp01((retract-.09f)/.38f);
                    head.localPosition=Vector3.up*(.34f+8*lift*lift);
                    if (lift>=1) { head.gameObject.SetActive(false); head=null; retract=-1; }
                }
                if (wind<0 || wind>.36f || drops[step]==null) return;
                var drop=drops[step];
                if (!drop.gameObject.activeSelf) drop.gameObject.SetActive(true);
                float t=Mathf.Clamp01(1-wind/.36f);
                drop.localPosition=Vector3.up*(.34f+8*(1-t*t));
            }

            private void BuildTrain()
            {
                for(int i=0;i<2;i++)
                {
                    var signal=trainLamps[i]=Node(root,"Signal",At(0,i==0 ? -4:4));
                    for(int j=-1;j<=1;j+=2)
                        Block(signal,"Signal rail",new Vector3(0,.115f,j*1.38f),new Vector3(34,.048f,.12f),Hot,true);
                    signal.gameObject.SetActive(false);
                }
                vehicle=Node(root,"Shunter",Vector3.zero);
                Block(vehicle,"Carriage",Vector3.up*.25f,new Vector3(4.65f,.45f,2.38f),Rubber);
                Approach.Fit(stage == 30 ? "YardEngine" : "HeavySlagCar",vehicle,Vector3.up*.46f,2.24f,4.48f)
                    .localRotation=Quaternion.Euler(0,90,0);
                Block(vehicle,"Lip",new Vector3(2.34f,.48f,0),new Vector3(.14f,.46f,2.33f),Yellow);
                for(int j=-1;j<=1;j+=2)
                {
                    Block(vehicle,"Headlamp",new Vector3(2.43f,.6f,j*.82f),new Vector3(.078f,.19f,.35f),Ready,true);
                }
                vehicle.gameObject.SetActive(false);
                direction=1;
                cycle=-1f;
            }
            internal void Stop()
            {
                stopped=true;
                if (vehicle != null) vehicle.gameObject.SetActive(false);
                foreach(var drop in drops) if (drop!=null) drop.gameObject.SetActive(false);
                foreach(var b in beds) if(b != null)b.gameObject.SetActive(false);
                foreach(var lamp in trainLamps) if(lamp!=null)lamp.gameObject.SetActive(false);
            }

            internal void BossArrived()
            {
                cooldown=0;
                if(Rail && cycle<0) cycle=-.3f;
                if(kind==Fixture.Collect && scrap>=Required) FirePress();
            }

            internal void Salvage(DemoEnemy e)
            {
                if(stopped || kind!=Fixture.Collect || fired || (e.transform.position-Point).sqrMagnitude>8f*8f) return;
                if(e.Body.Role==EnemyRole.Boss || scrap>=Required) return;
                scrap++;
                DemoEffects.MetalContact(Point, Vector3.up, false);
                game.Sound.Play("yard_feed",.54f);
                if (scrap>=Required)
                {
                    game.BattleNote("落锤就绪");
                    if(game.roguelikeWave==3) FirePress();
                    else game.PrimeLine();
                }
            }

            private void FirePress()
            {
                var b=game.roguelikeStageBoss;
                if(b==null || b.Body.IsDead) return;
                fired=true;
                game.OpenFactoryWeakness(2.1f);
                WorkshopVfx.PlayDropHammerBlast(b.Center,3.9f,true);
                game.Sound.Play("crane_hot",.86f);
                Strike(b,125);
            }

            private void Strike(DemoEnemy enemy,float damage)
            {
                if(enemy.Body.IsDead) return;
                if(!Rail || switched) game.PrimeLine();
                if(enemy.ReceiveHit(damage, enemy.transform.position+Vector3.up).Killed) game.RegisterDeath(enemy,null);
                else if (enemy.Body.Role!=EnemyRole.Boss) enemy.Interrupt(1.18f);
            }

            private void Surge(Vector3 p,float radius,float weak)
            {
                game.PrimeLine();
                WorkshopVfx.PlayEmpSeismicWave(p,radius);
                game.Sound.Play("armor_pulse",.75f);
                for(int i=game.Enemies.Count-1;i>=0;i--)
                {
                    var e=game.Enemies[i];
                    if(e==null || e.Body.IsDead || (p-e.transform.position).sqrMagnitude>radius*radius) continue;
                    if(e.Body.Role==EnemyRole.Boss) game.OpenFactoryWeakness(weak);
                    else
                    {
                        e.ShockCouplings(p);
                        e.PushFromMelee((e.transform.position-p).normalized,7f);
                    }
                    Strike(e,46f);
                }
                game.AddForkliftCharge(.15f);
            }

            internal bool Use()
            {
                if(stopped || !Near || wind>=0 || cooldown>0 || game.roguelikeWave>3) return false;
                if(Rail)
                {
                    if (cycle >= TrainLead || reversing) return false;
                    lane=1-lane;
                    switched=true;
                    if(stage==21) direction=-direction;
                    cycle=Mathf.Max(.02f,cycle);
                    cooldown=.42f;
                    game.Sound.Play("dispatch_switch",.76f);
                    return true;
                }
                if (kind==Fixture.Echo)
                {
                    if (OnBeat)
                    {
                        Surge(Point,11,2.1f);
                        if(stage==26) game.CraneCooldown=Mathf.Max(0,game.CraneCooldown-6);
                        cooldown=6f;
                    }
                    else
                    {
                        game.Sound.Play("yard_clank",.54f);
                        game.BattleNote("等绿灯",.8f);
                    }
                    return true;
                }
                if (beds[0]==null) return false;
                step=0;
                wind=kind==Fixture.Magnet ? 1.48f : .92f;
                beds[0].gameObject.SetActive(true);
                game.Sound.Play("ram_windup",.76f);
                return true;
            }

            internal void Step(float dt)
            {
                if(stopped) return;
                clock+=dt;
                cooldown=Mathf.Max(0,cooldown-dt);
                if (drops[0]!=null) MovePunch(dt);
                if(Rail) Train(dt);
                else if(wind>=0) ResolveBed(dt);
                else if(kind==Fixture.Relay && cooldown<=0 && Near)
                {
                    greens[index].gameObject.SetActive(true);
                    rings[index].gameObject.SetActive(false);
                    game.Sound.Play("install_rivet",.6f);
                    if(index+1==Nodes)
                    {
                        Surge(Point,stage==20?22:16,stage==20?3:2.15f);
                        if(stage==11) game.PulseCooldown=0;
                        cooldown=12;
                        index=0;
                    }
                    else index++;
                }
                else if(kind==Fixture.Escort || kind==Fixture.Hold)
                {
                    if(carriage!=null)
                    {
                        pads[0].localPosition=At(Mathf.Sin(clock*.34f)*6.5f,Mathf.Cos(clock*.34f)*3.3f);
                        carriage.localRotation=Quaternion.Euler(0,clock*32,0);
                    }
                    if(cooldown<=0)
                    {
                        charge=Mathf.Clamp01(charge+(Near ? dt*.5f : -dt*.26f));
                        if(charge>=1)
                        {
                            charge=0;
                            Surge(Point,10,2.4f);
                            if(stage==5) game.health=Mathf.Min(100,game.health+25);
                            if(stage==15) game.CraneCooldown=0;
                            if(stage==18) game.AddForkliftCharge(.3f);
                            cooldown=12;
                        }
                    }
                }
                bool green = kind==Fixture.Echo ? OnBeat : kind==Fixture.Collect ? scrap>=Required : cooldown>0;
                if (kind==Fixture.Relay && cooldown<=0)
                    for(int i=index+1;i<Nodes;i++) greens[i].gameObject.SetActive(false);
                greens[index].gameObject.SetActive(green);
                rings[index].gameObject.SetActive(!green);
                if(!green)
                {
                    rings[index].localRotation=Quaternion.Euler(0,clock*36f,0);
                    float scale=kind==Fixture.Echo ? 1.8f-.8f*Mathf.Clamp01(Beat/1.05f) : 1+charge*.54f;
                    rings[index].localScale=Vector3.one*scale;
                }
            }

            private void ResolveBed(float dt)
            {
                var b=beds[step];
                wind-=dt;
                bool fire=wind<=0;
                var p=b.position;
                var size=b.localScale*.5f;
                bool Inside(Vector3 a) => Mathf.Abs(a.x-p.x)<=size.x && Mathf.Abs(a.z-p.z)<=size.z;
                if(kind==Fixture.Magnet && !fire)
                {
                    for(int i=game.Enemies.Count-1;i>=0;i--)
                    {
                        var e=game.Enemies[i];
                        if(e==null || e.Body.IsDead || e.ForkControlled || e.Body.Role==EnemyRole.Boss) continue;
                        Vector3 d=p-e.transform.position;
                        d.y=0;
                        if(d.sqrMagnitude<100 && d.sqrMagnitude>1)
                            e.transform.position=game.MoveBody(e.transform.position,Vector3.ClampMagnitude(d,dt*7),.48f);
                    }
                }
                if(!fire) return;
                if(drops[step]!=null)
                {
                    head=drops[step];
                    head.localPosition=Vector3.up*.34f;
                    head.gameObject.SetActive(true);
                    retract=0;
                }
                b.gameObject.SetActive(false);
                for(int i=game.Enemies.Count-1;i>=0;i--)
                {
                    var e=game.Enemies[i];
                    if(e==null || e.Body.IsDead || !Inside(e.transform.position)) continue;
                    bool boss=e.Body.Role==EnemyRole.Boss;
                    if(boss) game.OpenFactoryWeakness(2.25f);
                    Strike(e,boss ? 95:235);
                }
                if(Inside(game.Player.position)) game.DamagePlayer(13,p,plan.Name);
                if(kind==Fixture.Furnace)
                {
                    Vector3 axis=stage==16 ? Vector3.forward : Vector3.right;
                    game.FoundryFx.Furnace(p-axis*9,axis,18,2f);
                    game.Sound.Play("bay_furnace",.7f);
                }
                else
                {
                    DemoEffects.PressStrike(p,Mathf.Min(size.x,size.z),true);
                    game.Sound.Play("ram_contact",.82f);
                }
                game.cameraShake=Mathf.Max(game.cameraShake,.37f);
                if(kind==Fixture.PressRow && step<2)
                {
                    beds[++step].gameObject.SetActive(true);
                    wind=.71f;
                }
                else {wind=-1;cooldown=7f;}
            }

            private void Train(float dt)
            {
                cycle+=dt;
                if(cycle<0) return;
                if(cycle<TrainLead)
                {
                    if(!trainLamps[lane].gameObject.activeSelf)
                    {
                        trainLamps[1-lane].gameObject.SetActive(false);
                        trainLamps[lane].gameObject.SetActive(true);
                        game.Sound.Play("skate_flange",.62f);
                    }
                    return;
                }
                if(!active)
                {
                    active=true;
                    clipped.Clear();
                    vehicle.gameObject.SetActive(true);
                    vehicle.localRotation=Quaternion.Euler(0,direction==1 ? 0 : 180,0);
                    game.Sound.Play("forklift_horn",.61f);
                    trainLamps[lane].gameObject.SetActive(true);
                }
                float X(float t)=>direction*Mathf.Lerp(-17,17,(t-TrainLead)/Travel);
                float a=X(cycle-dt), x=X(cycle);
                vehicle.localPosition=At(x,lane==0 ? -4:4);
                Vector3 p=vehicle.position;
                bool Crossed(Vector3 at)=>Mathf.Abs(at.z-p.z)<1.43f &&
                    at.x>home.x+Mathf.Min(a,x)-2.36f && at.x<home.x+Mathf.Max(a,x)+2.36f;
                for(int i=game.Enemies.Count-1;i>=0;i--)
                {
                    var e=game.Enemies[i];
                    if(e==null || e.Body.IsDead || !Crossed(e.transform.position) || !clipped.Add(e))continue;
                    bool boss=e.Body.Role==EnemyRole.Boss;
                    if(boss)game.OpenFactoryWeakness(stage==30 ? 3f : 1.9f);
                    else e.PushFromMelee(Vector3.right*direction,12f);
                    DemoEffects.MetalContact(e.Center,Vector3.up,boss);
                    Strike(e,boss?128:270);
                }
                if(!playerClipped && Crossed(game.Player.position))
                {
                    playerClipped=true;
                    game.DamagePlayer(16,p,plan.Name);
                }
                if(cycle < TrainLead+Travel) return;
                active=playerClipped=switched=false;
                vehicle.gameObject.SetActive(false);
                trainLamps[lane].gameObject.SetActive(false);
                lane=1-lane;
                direction=-direction;
                reversing=stage==25 && !reversing;
                cycle=reversing ? 0 : stage==30 ? -1.9f : -3.3f;
            }
            private bool playerClipped;

            internal bool Marker(bool mobile,out Vector3 point,out string label)
            {
                point=Point; label=null;
                if(stopped || cooldown>0 || wind>=0 || fired || (point-game.Player.position).sqrMagnitude>12*12)return false;
                if(Rail && (active || reversing))return false;
                if(kind==Fixture.Relay) label="踩亮电闸  "+(index+1)+"/"+Nodes;
                else if(kind==Fixture.Escort || kind==Fixture.Hold)
                    label=Near ? "充能  "+Mathf.FloorToInt(charge*100)+"%" : kind==Fixture.Hold ? "站上去维修" : "跟车充能";
                else if(kind==Fixture.Collect) label=scrap>=Required ? "落锤就绪" : "附近拆机  "+scrap+"/"+Required;
                else if(!Near) label=plan.Name;
                else if(kind==Fixture.Echo && !OnBeat)label="等绿灯";
                else label=(mobile ? "点交互 " : game.settings.Bindings.Format("{Interact}  "))+
                    (Rail ? "切轨" : kind==Fixture.Echo ? "震荡" : "启动"+plan.Name);
                return true;
            }
        }
    }
}
