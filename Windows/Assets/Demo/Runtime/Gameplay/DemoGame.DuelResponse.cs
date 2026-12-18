using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private float recoilAge = -1f;
        private const float ParryTime = SkillPressureFront.WindUp + .155f;

        // Time to the front edge at the actor's current position, not the start of a whole
        // volley. Only a threatening zone may advertise the short pulse counter.
        private float IncomingTime(Vector3 player)
        {
            float earliest = 9f;
            player.y = 0f;
            for (int i=0;i<factoryZones.Count;i++)
            {
                var z=factoryZones[i];
                float until=z.Fire-factoryClock;
                if (until > z.Warmup || until+z.Life<0f) continue;
                if (z.Shape==FactoryShape.Rush || z.Shape==FactoryShape.Volley || z.Shape==FactoryShape.Saw)
                {
                    Vector3 path=z.B-z.A;
                    float len=path.magnitude;
                    if(len<.02f) continue;
                    Vector3 d=player-z.A;
                    float along=Vector3.Dot(d,path)/len;
                    float q=z.Radius*z.Radius-(d.sqrMagnitude-along*along);
                    if(q<0)continue;
                    float travel=Mathf.Sqrt(q);
                    if(along+travel<0 || along-travel>len)continue;
                    float entry=Mathf.Clamp01((along-travel)/len);
                    if(z.Shape==FactoryShape.Saw)
                    {
                        float first=.5f-.5f*Mathf.Sqrt(1f-entry);
                        float last=.5f+.5f*Mathf.Sqrt(1f-Mathf.Clamp01((along+travel)/len));
                        entry=until+z.Life*first>=0f ? first : last;
                    }
                    until+=entry*z.Life;
                }
                else if(z.Shape==FactoryShape.Echo)
                {
                    float d=(player-z.A).magnitude;
                    if(FactorySafe(z,player) || d<2.15f || d>z.Radius+.65f)continue;
                    until+=z.Life*Mathf.InverseLerp(2.8f,z.Radius,d-.65f);
                }
                else if(!InStationaryZone(z,player,0,0))continue;
                if(until>=0) earliest=Mathf.Min(earliest,until);
            }
            return earliest;
        }

        private void Rebound(DemoEnemy boss)
        {
            recoilAge=0f;
            factoryArt.Rebound(boss.Center,0f);
            DamageResult damage=boss.ReceiveHit(boss.Body.MaxHealth*.04f/BossHitFactor(boss),PlayerCenter);
            if(settings.ShowDamage) numbers?.Show(boss.Center,damage.ArmorDamage+damage.HealthDamage,Energy);
            if(damage.Killed) RegisterDeath(boss,null);
        }

        private sealed partial class BossFieldArt
        {
            // Two staggered bursts of sheared copper peel off the housing. Cyan always means
            // the player's counter succeeded; it has no new hit volume.
            internal void Rebound(Vector3 at,float age)
            {
                Begin();
                hot = new Color(1.42f,3.4f,2.75f);
                heat = new Color(.025f,1.31f,.78f);
                var brass = new Color(.91f,.31f,.08f);
                float fade=Ease(.54f,.08f,age);
                float shock=1-Mathf.Exp(-age*24);
                Vector3 floor = at; floor.y=.14f;
                Halo(floor, Vector3.right*4.7f,Vector3.forward*4.7f,Fade(heat,.74f*fade));
                Flare(at,3.4f+shock*1.4f,Fade(hot,.96f*Ease(.21f,0f,age)));
                for(int i=0;i<22;i++)
                {
                    float a=i*Turn/22f;
                    Vector3 axis=Radial(a), side=Vector3.Cross(Up,axis);
                    float k=Mathf.Repeat(.618f*i,1f);
                    float t=Mathf.Clamp01((age-.055f*(i%2))/.55f);
                    float outwards=t*(2f-t);
                    Vector3 p=at+axis*(1.15f+outwards*(1.45f+2.4f*k))
                        +Up*(t*(1f-t)*(5.3f+k*8f)-t);
                    Vector3 spin=axis*Mathf.Cos(t*9f)+Up*Mathf.Sin(t*9f);
                    Vector3 q=p+spin*(.23f+.72f*k);
                    float visibility=Ease(1f,.57f,t);
                    Splinter(p,q,side*(.11f+k*.13f),Vector3.Cross(side,spin)*.13f,
                        Soot,Color.Lerp(hot,brass,Mathf.Clamp01(t*2)),visibility);
                    var tail=p-axis*(1.27f*(1f-t));
                    Quad(p-side*.1f,p+side*.1f,tail,tail,Fade(hot,fade),Fade(heat,0));
                    if(i%2!=0)continue;
                    Vector3 end=Radial(a+.44f);
                    float r=1.28f+shock*2.77f;
                    Quad(floor+axis*r,floor+end*r,floor+end*(r-.7f),floor+axis*(r-.7f),
                        Fade(hot,fade),Fade(heat,0));
                }
                End();
            }
        }
    }
}
