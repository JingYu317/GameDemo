using UnityEngine;

namespace NightShift
{
    internal sealed partial class NightBay
    {
        private float ringRadius;
        private bool waveHit;
        private Vector3 gap;

        private void TickShear(float dt)
        {
            if(!Alive || Machine.ForkControlled)
            {
                tell.Hide(); target.Hide(); wind=0; delay=Mathf.Max(delay,1);
                return;
            }
            Vector3 here=Machine.transform.position;
            if(wind<=0)
            {
                Face(Player,dt);
                if(Range(here,Player)>4.3f)
                    Machine.transform.position=game.MoveBody(here,(Player-here).normalized*dt*1.95f,.58f);
                if(delay>0 || Range(here,Player)>8.9f) return;
                origin=Machine.transform.position;
                heading=Player-origin; heading.y=0;
                heading=heading.sqrMagnitude>.01f ? heading.normalized:Machine.transform.forward;
                wind=.96f; aimPoint=origin+heading*9.6f;
                game.Sound.Play("dispatch_switch",.57f);
            }
            wind-=dt;
            tell.Lane(origin,heading,9.6f,.68f);
            target.Circle(aimPoint,.28f+.48f*Mathf.Max(0,wind));
            if(wind>0) return;
            tell.Hide(); target.Hide(); impact=1; delay=1.75f;
            Pinpoint(origin+heading*1.30f,1.18f);
            NightFracture.Play(Fracture.Shear,origin,heading,9.6f);
            DemoEffects.Beam(origin+Vector3.up*.36f,aimPoint+Vector3.up*.18f,DemoGame.Yellow,.082f);
            if(LineDistance(Player,origin,heading,9.6f)<1.02f) game.DamagePlayer(16,origin,"折尺鹭 · 剪切");
            for(int i=0;i<2;i++) if(LineDistance(Fixtures[i],origin,heading,9.6f)<1.24f) BreakPin(i);
        }

        private void TickBell(float dt)
        {
            if(!Alive) { Release(); return; }
            var rig=Rig;
            if(ringRadius>0)
            {
                float previous=ringRadius;
                ringRadius+=dt*6.45f;
                target.OpenRing(aimPoint,gap,ringRadius,31);
                Vector3 bearing=Player-aimPoint; bearing.y=0;
                if(!waveHit && bearing.magnitude>=previous-.40f && bearing.magnitude<=ringRadius+.40f &&
                    Vector3.Angle(bearing,gap)>31)
                {
                    waveHit=true;
                    game.DamagePlayer(11,aimPoint,"吊钟母机 · 回音");
                }
                if(ringRadius>7.5f){ ringRadius=0; target.Hide(); }
            }
            if(rig.ThroatOpen)
            {
                charged-=dt;
                Machine.transform.position=Vector3.MoveTowards(Machine.transform.position,At(0,1),dt*3.8f);
                if(charged>0) return;
                markLost=true; rig.ThroatOpen=false;
                int latch=attackIndex%2;
                set[latch]=false;
                parts[latch].localRotation=Quaternion.identity;
                parts[latch].localPosition=Vector3.up*.18f;
                delay=1.15f;
                game.ShowHint("一只制动靴重新咬合。再引它砸开。",2.6f);
            }
            if(wind<=0)
            {
                if(delay>0 || ringRadius>0) return;
                wind=1.34f; aimPoint=Player; aimPoint.y=0;
                origin=Machine.transform.position; attackIndex++;
                game.Sound.Play("dispatch_switch",.72f);
            }
            wind-=dt;
            float lift=1-Mathf.Clamp01(wind/1.34f);
            Machine.transform.position=Vector3.Lerp(origin,aimPoint,Mathf.SmoothStep(0,1,lift*1.7f));
            rig.Stress=Mathf.SmoothStep(0,1,lift);
            tell.Circle(aimPoint,2.18f);
            target.Circle(aimPoint,Mathf.Lerp(.22f,2.15f,Mathf.Clamp01(wind/1.34f)));
            if(wind>0) return;
            impact=1; delay=1.5f; tell.Hide(); target.Hide();
            Pinpoint(aimPoint,2.1f);
            DemoEffects.PressStrike(aimPoint,2.18f,true);
            NightFracture.Play(Fracture.Bell,aimPoint,Vector3.forward,2.18f);
            if(Range(Player,aimPoint)<2.39f) game.DamagePlayer(21,aimPoint,"吊钟母机 · 落锤");
            for(int i=0;i<2;i++) if(Range(aimPoint,Fixtures[i])<2.13f) BreakPin(i);
            if(attackIndex%2==0 || Machine.Body.Health<220)
            {
                ringRadius=.32f; waveHit=false;
                gap=Fixtures[!set[0]?0:1]-aimPoint;
                gap=gap.sqrMagnitude>.04f?gap.normalized:Vector3.back;
            }
        }
    }
}
