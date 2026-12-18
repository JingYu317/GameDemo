using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        // A second lock-on AFTER a pattern, never during its tell. A steady orbit creates
        // an intercept; changing direction or using an opening beats it. All hazards run
        // through the same pose, footprint, damage, timing and interruption code.
        private void InterceptDuel(Vector3 target, Vector3 boss)
        {
            Vector3 front = target - boss;
            front.y = 0;
            front.Normalize();
            Vector3 across = Vector3.Cross(Vector3.up,front);
            Vector3 lead = Vector3.ClampMagnitude(duelVelocity*.6f,4f);
            switch (CurrentBossKit30.Skill1)
            {
                case BossSkillKind.RailgunSnipeLance:
                case BossSkillKind.VolumetricLaserGrid:
                case BossSkillKind.TeslaArcFence:
                    factoryKind = BossSkillKind.RailgunSnipeLance;
                    factoryAction = "封路齐射";
                    CutLane(target, across, 24, 1.4f, 1.15f, .22f);
                    CutLane(target+lead, front, 24, 1.4f, 1.72f, .26f);
                    break;
                case BossSkillKind.HydraulicShockSlam:
                case BossSkillKind.JuggernautBullRush:
                case BossSkillKind.EarthquakeFissure:
                    factoryKind = BossSkillKind.HydraulicShockSlam;
                    factoryAction = "拦路锤";
                    BlastAt(target, 2.8f, 1.23f);
                    BlastAt(target + front*4.1f + lead*.6f, 3f, 1.62f);
                    break;
                default:
                    factoryKind = BossSkillKind.MoltenVolcanoRain;
                    factoryAction = "空投拦截";
                    BlastAt(target, 2.7f, 1.19f);
                    BlastAt(target+lead+across*3f, 2.45f, 1.65f);
                    BlastAt(target+lead-across*3f, 2.45f, 1.65f);
                    break;
            }
        }

        private void ChainDuel(int stage, DemoEnemy boss, Vector3 p)
        {
            Vector3 a = boss.transform.position;
            a.y = 0;
            Vector3 f = (p-a).normalized;
            if (f.sqrMagnitude < .1f) f = Vector3.forward;
            Vector3 s = Vector3.Cross(Vector3.up,f);
            if (Vector3.Dot(s,duelVelocity)<0) s = -s;
            Vector3 lead = p + Vector3.ClampMagnitude(duelVelocity * .68f, 4.6f);
            Vector3 mid = (p+lead)*.5f;


            void Name(BossSkillKind kind, string label) { factoryKind = kind; factoryAction = label; }
            void Crossing(Vector3 origin, Vector3 dir, float start, float size = 1.12f)
            {
                Vector3 to = Unobstructed(origin,dir,22f);
                if ((to-origin).sqrMagnitude < .16f) return;
                AddZone(FactoryShape.Saw,origin,to,size,start,1.74f);
            }
            void Halo(Vector3 center, int n, float orbit, float rad, float fire, float step, float life = .19f)
            {
                for(int i=0; i<n; i++)
                {
                    float angle = Mathf.PI * 2*i/n;
                    BlastAt(center + orbit*(Mathf.Cos(angle)*s + Mathf.Sin(angle)*f),rad,fire+step*i,life);
                }
            }
            void Fan(Vector3 origin, Vector3 heading, int n, float degrees, float gap, float at)
            {
                for(int i=0;i<n;++i)
                {
                    Vector3 axis = Rotated(heading, (i - (n-1)*.5f)*degrees);
                    AddZone(FactoryShape.Volley,origin,Unobstructed(origin,axis,27f),.83f,at+gap*i,1.22f,.97f);
                }
            }

            switch (stage)
            {
                case 1:
                    Name(BossSkillKind.JuggernautBullRush,"回头冲撞");
                    var wall = ChargeStop(a,f,19);
                    if ((wall-a).sqrMagnitude > 6.25f)
                        AddZone(FactoryShape.Rush,a,wall,2.18f,1.24f,Mathf.Max(.34f,(a-wall).magnitude/19f),1.24f);
                    break;
                case 2:
                    Name(BossSkillKind.ScissorCrossSlash,"剪刀回切");
                    Crossing(a, (mid-a).sqrMagnitude > .1f ? (mid-a).normalized : f, 1.16f);
                    if (!factoryBroken) Crossing(a+s*3.5f,(p-a-s*3.5f).normalized,1.61f);
                    break;
                case 3:
                    Name(BossSkillKind.EarthquakeFissure,"分流熔沟");
                    for(int i=0;i<4;i++) for(int side=-1;side<=1;side+=2)
                        BlastAt(p+f*(i*3.5f-2f)+s*(side*(1.35f+i*1.3f)),2.18f,1.12f+i*.24f);
                    break;
                case 4:
                    Name(BossSkillKind.RailgunSnipeLance,"交替放电");
                    CutLane(p, f, 24, 1.47f, 1.12f, .32f);
                    CutLane(lead,s,24,1.52f,1.83f,.32f);
                    break;
                case 5:
                    Name(BossSkillKind.CryoFrostBreath,"冰库合闸");
                    for(int i=0;i<3;i++) for(int k=-1;k<=1;k+=2)
                        CutLane(mid+s*((8f-i*3.35f)*k),f,22,1.51f,1.05f+i*.43f,.62f);
                    break;
                case 6:
                    Name(BossSkillKind.JuggernautBullRush,"斜切冲锋");
                    Vector3 to = ChargeStop(a,(lead-a).sqrMagnitude < .1f ? f : (lead-a).normalized,24);
                    if ((to-a).sqrMagnitude > 6.25f)
                        AddZone(FactoryShape.Rush,a,to,2.05f,1.06f,Mathf.Max(.32f,(to-a).magnitude/22f));
                    break;
                case 7:
                    Name(BossSkillKind.SonicResonanceRing,"错拍回声");
                    AddZone(FactoryShape.Echo,a,ReliefAxis(a,p,f),24f,1.02f,1.77f);
                    AddZone(FactoryShape.Echo,a,f,19f,2.21f,1.48f);
                    break;
                case 8:
                    Name(BossSkillKind.RailgunSnipeLance,"吊臂封道");
                    for(int i=-1;i<=1;i++)
                        CutLane(mid+s*(i*4.4f),f,28f,1.14f,1.25f+i*.22f,.54f);
                    CutLane(lead,s,23f,1.15f,2.28f,.25f);
                    break;
                case 9:
                    Name(BossSkillKind.HydraulicShockSlam,"对冲锤");
                    for(int j=0;j<2;j++) for(int k=-1;k<=1;k+=2)
                        BlastAt(mid+s*(k*(8.1f-j*4.2f)),2.53f,1.07f+j*.41f);
                    BlastAt(mid,3.04f,1.95f);
                    break;
                case 10:
                    Name(BossSkillKind.MoltenVolcanoRain,"钢包翻覆");
                    // The halo closes first. Wait inside, then leave before the centre drops.
                    Halo(p,8,6.3f,2.63f,1.22f,0,.42f);
                    BlastAt(p,4.6f,2.62f);
                    break;
                case 11:
                    Name(BossSkillKind.TeslaArcFence,"极板换向");
                    for(int k=-1;k<=1;k+=2)
                        CutLane(p+f*(k*4.1f),s,20,1.09f,1.15f,1.54f);
                    CutLane(p,f,17,1.42f,1.57f,.41f);
                    CutLane(lead,f,17,1.28f,2.31f,.33f);
                    break;
                case 12:
                    Name(BossSkillKind.SteamCycloneVortex,"泄压回流");
                    CutLane(p,s,25,1.44f,1.22f,.69f);
                    if (!factoryBroken) for(int k=-1;k<=1;k+=2)
                        CutLane(p+s*(k*4.55f),f,19,1.63f,1.86f,.72f);
                    break;
                case 13:
                    Name(BossSkillKind.TeslaArcFence,"断电三角");
                    CutLane(mid,f,23,1.1f,1.06f,.44f);
                    CutLane(mid+s*3f,Rotated(f,60),20,1.17f,1.56f,.42f);
                    CutLane(mid-s*3f,Rotated(f,-60),20,1.17f,2.06f,.44f);
                    break;
                case 14:
                    Name(BossSkillKind.HydraulicShockSlam,"交错双排");
                    for(int j=0;j<3;j++) for(int k=-1;k<=1;k+=2)
                        BlastAt(mid+f*(k*2.45f)+s*(k*(j-1)*4.8f),2.73f,1.12f+j*.44f);
                    break;
                case 15:
                    Name(BossSkillKind.CryoFrostBreath,"涡心冻结");
                    BlastAt(p,3.3f,1.08f,.38f);
                    Halo(p,7,6.1f,2.81f,1.96f,.06f,.71f);
                    break;
                case 16:
                    Name(BossSkillKind.AcidGeyserDeluge,"酸池夹击");
                    BlastAt(p,2.56f,1.06f,1.78f);
                    BlastAt(lead+s*3.1f,3.16f,1.4f,1.45f);
                    BlastAt(p-s*4.75f,3.16f,1.71f,1.16f);
                    break;
                case 17:
                    Name(BossSkillKind.ScissorCrossSlash,"焊缝飞刃");
                    Crossing(a,f,1.02f);
                    Crossing(a,Rotated(f,28),1.53f);
                    Crossing(a,Rotated(f,-28),1.53f);
                    break;
                case 18:
                    Name(BossSkillKind.PlasmaGatlingFan,"夹角连发");
                    Fan(a+s*1.38f, Rotated(f,13),4,13,.11f,1.05f);
                    Fan(a-s*1.38f, Rotated(f,-13),4,-13,.11f,1.84f);
                    break;
                case 19:
                    Name(BossSkillKind.EarthquakeFissure,"窑口回火");
                    for(int i=0;i<6;i++) BlastAt(p+f*(10-3.85f*i),2.68f,1.01f+i*.23f);
                    BlastAt(lead,3.08f,2.55f);
                    break;
                case 20:
                    Name(BossSkillKind.TeslaArcFence,"换相电网");
                    for (int i=-1;i<=1;i++)
                    {
                        CutLane(p+s*i*5.55f,f,24,1.18f,1.09f,.76f);
                        CutLane(mid+f*i*5.55f,s,24,1.18f,2.03f,.72f);
                    }
                    BlastAt(lead,3.1f,2.85f);
                    break;
                case 21:
                    Name(BossSkillKind.HydraulicShockSlam,"回旋锻锤");
                    Halo(mid,6,4.6f,2.61f,1.07f,.21f);
                    BlastAt(mid,2.78f,1.4f);
                    break;
                case 22:
                    Name(BossSkillKind.RailgunSnipeLance,"错轨追射");
                    for(int i=0;i<4;i++)
                        CutLane(p+s*(3.7f*i),f,30,1.45f,1.08f+i*.36f,.24f);
                    break;
                case 23:
                    Name(BossSkillKind.AcidGeyserDeluge,"离心飞酸");
                    Halo(p,5,5.34f,2.5f,1.11f,.16f,1.6f);
                    BlastAt(p,2.8f,1.28f,.92f);
                    break;
                case 24:
                    Name(BossSkillKind.CryoFrostBreath,"冰墙错位");
                    for(int k=-2;k<=2;k++)
                    {
                        if (k!=1) BlastAt(mid-f*2.5f+s*k*4.3f,2.47f,1.1f,.84f);
                        if (k!=-1) BlastAt(mid+f*2.5f+s*k*4.3f,2.47f,1.91f,.73f);
                    }
                    break;
                case 25:
                    Name(BossSkillKind.GravitySingularity,"磁极翻转");
                    var safe = ReliefAxis(a,p,f);
                    AddZone(FactoryShape.Gravity,a,safe,14.5f,2.15f,.14f,2.15f);
                    AddZone(FactoryShape.Echo,a,Rotated(safe,90f),22f,2.43f,2.31f,.97f);
                    break;
                case 26:
                    Name(BossSkillKind.SteamCycloneVortex,"回流喷口");
                    for(int i=0;i<3;i++) CutLane(mid,Rotated(f,60f*i),26f,1.24f,1.09f+i*.58f,.49f);
                    break;
                case 27:
                    Name(BossSkillKind.VolumetricLaserGrid,"光栅转向");
                    for(int i=0;i<5;i++) CutLane(mid,Rotated(f,36f*i),30,1.04f,1.07f+i*.34f,.25f);
                    break;
                case 28:
                    Name(BossSkillKind.ScissorCrossSlash,"冰刃回巢");
                    for(int i=-2;i<=2;i++) Crossing(a+s*i*2.1f,f,1.06f+.27f*Mathf.Abs(i),1.05f);
                    break;
                case 29:
                    Name(BossSkillKind.MoltenVolcanoRain,"熔核迸裂");
                    Halo(mid,7,7.2f,2.9f,1.17f,.14f,.32f);
                    BlastAt(p,3.7f,1.07f);
                    BlastAt(lead,3.25f,2.39f);
                    break;
                default: // 30. Converging tracks cut the escape, then the switch changes axis.
                    Name(BossSkillKind.VolumetricLaserGrid,"末班交轨");
                    for(int k=-1;k<=1;k+=2)
                    {
                        CutLane(p+Vector3.forward*k*5.3f,Vector3.right,38,1.51f,1.08f,.54f);
                        CutLane(lead+Vector3.right*k*4.9f,Vector3.forward,32,1.33f,2.25f,.52f);
                    }
                    CutLane(p,Vector3.forward,32,1.63f,1.35f,.45f);
                    CutLane(mid,Vector3.right,38,1.35f,2.45f,.37f);
                    CutLane(mid,Rotated(f,45),29,1.5f,3.27f,.34f);
                    CutLane(mid,Rotated(f,-45),29,1.5f,3.27f,.34f);
                    break;
            }
            // A jammed axle or a wall can block the entire approach. Never charge in place.
            if(factoryZones.Count==0)
            {
                Name(BossSkillKind.HydraulicShockSlam,"原地重压");
                BlastAt(p,2.85f,1.17f);
            }
        }
    }
}
