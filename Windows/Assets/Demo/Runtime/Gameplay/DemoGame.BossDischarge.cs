using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private sealed partial class BossFieldArt
        {
            // Cast energy comes from the machine. All airborne shapes stay above the floor,
            // leaving the danger footprint as the sole indicator of where a hit can land.
            internal void Discharge(DemoEnemy boss,BossKit30 kit,float age,float lead,float impact,int slot,bool rush)
            {
                var unit=boss.transform;
                int s=kit.Stage;
                float tension=Ease(0f,lead,age);
                float pulse=Ease(.38f,0f,impact);
                float energy=Mathf.Max(tension*Ease(lead+.48f,lead+.06f,age),pulse);
                if(rush)energy=Mathf.Max(energy,.8f);
                if(boss.CastLight!=null)
                {
                    var light=boss.CastLight;
                    light.intensity=5f+energy*8f+pulse*(slot==2 ? 20f : 12f);
                    light.range=7.5f+energy*3f;
                    light.color=Color.Lerp(kit.Primary,kit.Secondary,pulse*.64f);
                }
                if(energy<.01f)return;
                heat=kit.Primary.linear;
                flare=kit.Secondary.linear*1.42f;
                hot=kit.Core.linear*2.8f;
                Vector3 z=unit.forward,x=unit.right;
                Vector3 spine=unit.position+Up*(s==30?2.55f:s==20 || s==21 || s==15?1.52f:2.04f);
                float span=(.5f+energy*.5f)*(slot==2 ? 1.21f : 1f);
                float reach=(.82f+.18f*tension+pulse*.39f)*span;
                float active=.83f*energy;
                int count;
                switch(s)
                {
                    // Heat plumes open from the stacks. Short, curved jet trails cool from white to soot.
                    case 1: case 3: case 6: case 9: case 10: case 14: case 19: case 22: case 29:
                        if(s==1 && boss.Performer!=null)
                        {
                            for(int sign=-1;sign<=1;sign+=2)
                                Exhaust(boss.Performer.Nozzle(sign),x*sign,z,age,energy,pulse,rush);
                            break;
                        }
                        count=s==29 ? 10 : s==3 || s==10 ? 6 : 4;
                        for(int j=0;j<count;j++)
                        {
                            int sign=(j&1)==1 ? 1 : -1;
                            float arm=(j/2)*2f/count;
                            Vector3 side=x*sign;
                            var start=spine+side*(.65f+arm*.8f)-z*(.54f+arm*.39f);
                            float flick=.9f+.13f*Mathf.Sin(j*3.7f+age*26f);
                            Vector3 throwDir=side*(.9f+arm*1.4f)+Up*(1.86f-arm*.82f)-z*(s==1||s==6 ? 2.4f : .77f);
                            Vector3 end=start+throwDir*(reach*flick);
                            Splinter(start,end,side*.42f*span,z*.49f*span,hot,heat,active);
                            var tip=start+(end-start)*.73f;
                            Quad(start-side*.26f,start+side*.26f,end,tip,Fade(hot,active),Fade(flare,.02f));
                            Halo(tip,Across*span,ScreenUp*1.06f*span,Fade(heat,active*.45f));
                            Flare(start,.55f*span,Fade(flare,energy));
                        }
                        break;
                    case 4: case 11: case 13: case 17: case 20: case 27:
                        // A corona of shorted fork contacts. The scorpion charges through its raised tail.
                        var hub=spine+Up*(s==20?1.65f:.94f)-z*(s==20?1.24f:.12f);
                        if(s==20 && boss.Performer!=null)hub=boss.Performer.Nozzle(0);
                        count=s==20||s==27 ? 6 : s==4?2:4;
                        for(int i=0;i<count;i++)
                        {
                            float angle=Turn*i/count+age*(s==20?.38f:1.75f);
                            var outwards=Radial(angle);
                            var tip=hub+(outwards*(2.22f+1.44f*pulse)+Up*Mathf.Sin(i*5.43f+age*4)*.75f)*span;
                            var cross=Vector3.Cross(Up,outwards);
                            ShortArc(hub,tip,cross,age+i*9f,active);
                            Splinter(tip-Up*.53f,tip+Up*.65f,cross*.23f,outwards*.24f,heat,hot,energy);
                            Flare(tip,.67f*span,Fade(flare,energy));
                        }
                        Flare(hub,span*1.25f,Fade(hot,active));
                        break;
                    case 5: case 15: case 24: case 28: case 30:
                        // A backlit, folding crown, shaped around each creature's shoulders.
                        count=s==30 ? 16 : s==28 ? 7 : 10;
                        float sweep=s==28?.97f:s==30?1.78f:1.39f;
                        Vector3 center=spine-z*.68f;
                        for(int i=0;i<count;i++)
                        {
                            float t=sweep*(i*2f/(count-1)-1f);
                            if(s!=28 && Mathf.Abs(t)<.29f)continue;
                            float dx=Mathf.Sin(t),dy=Mathf.Cos(t);
                            var ray=x*dx+Up*dy;
                            var cross=x*dy-Up*dx;
                            float length=(s==30 ? 3.6f:2.65f)*reach*((i%3==0)?.81f:1.03f);
                            var foot=center+ray*(1f+1.15f*pulse);
                            var tip=foot+ray*length-z*(span*1.02f);
                            Splinter(foot,tip,cross*.36f*span,z*.39f*span,heat*.56f,flare,active);
                            Quad(foot,foot-cross*.25f*span,tip,tip,Fade(hot,active),Fade(flare,active*.23f));
                            Halo(tip,Across*.51f,ScreenUp*.74f,Fade(flare,active*.68f));
                        }
                        break;
                    case 16: case 23:
                        // Suspended blisters rise, separate and burst before the pool erupts.
                        count=s==16?10:17;
                        for(int j=0;j<count;j++)
                        {
                            float t=Mathf.Repeat(age*.67f+j*.37f,1);
                            float r=(.13f+.26f*Mathf.Sin(t*3.14f))*span;
                            Vector3 point=spine+Radial(j*2.39f+age*.76f)*((1.48f+t+pulse)*span)+Up*(2*t-.32f+pulse);
                            Halo(point,Across*r,ScreenUp*r,Fade(heat,energy));
                            Halo(point+(ScreenUp-Across)*r*.41f,Across*r*.38f,ScreenUp*r*.3f,Fade(hot,active));
                            Halo(point,Across*r*1.76f,ScreenUp*r*1.76f,Fade(flare,active*.34f));
                        }
                        break;
                    default:
                        // Swept blades and impellers. Profiles change from sickles to crossed orbital arcs.
                        count=s==25?3:s==7||s==21?2:4;
                        for(int i=0;i<count;i++)
                        {
                            float t=age*(s==25?3.4f:5.4f)+Turn*i/count;
                            var normal=s==25?Quaternion.AngleAxis(i*60f,z)*x:x;
                            var plane=s==25?z:z+Up*((i%2==1?.7f:-.7f));
                            float r=(s==21 ? 3.27f : 2.76f)*reach;
                            Vector3 source=spine+Up*(s==25?.64f:0f);
                            Crescent(source,normal,plane,t,r,count==2?2.6f:1.53f,energy);
                        }
                        break;
                }

                // A rush of quenched fragments moves inward while charging and out on release.
                for(int j=0;j<22;j++)
                {
                    float f=age>=lead?1f-pulse:1f-Mathf.Repeat(age*1.4f+j*.61f,1f);
                    var d=Radial(j*2.391f+age*.38f);
                    var p=spine+d*(1.3f+f*2.21f)+Up*(.16f+(j%7)*.34f+f*.76f);
                    float w=(.032f+.015f*(j%3))*energy;
                    Splinter(p,p+(d+Up*.43f)*w*6.7f,Across*w,Up*w,flare,hot,energy);
                }
            }

            private void Exhaust(Vector3 origin,Vector3 side,Vector3 forward,float t,float power,float kick,bool rushing)
            {
                Vector3 trail=Up*(rushing ? .28f:1f)+side*.28f-forward*(rushing?1.7f:.68f);
                float length=(1.42f+kick*.72f+(rushing?1f:0f))*power;
                for(int i=0;i<12;i++)
                {
                    float a=Turn*i/12+t*9;
                    Vector3 ray=side*Mathf.Cos(a)+Up*Mathf.Sin(a);
                    float streak=.69f+.32f*Mathf.Sin(t*26+i*1.7f);
                    Vector3 root=origin+ray*.15f;
                    Vector3 tip=root+(trail+ray*.34f)*(length*streak);
                    var width=Vector3.Cross(ray,trail).normalized*(.18f*power);
                    Quad(root-width,root+width,tip,tip,Fade(flare*2,power),Fade(heat,.02f));
                    float u=Mathf.Repeat(i*.418f+t*1.91f,1);
                    var ember=origin+(trail+ray*.68f)*length*u*1.42f;
                    Splinter(ember,ember+trail*.31f,side*.054f,Up*.05f,hot,heat,power*(1-u));
                }
                var core=origin+trail*.52f*length;
                Halo(core,Across*power*1.26f,ScreenUp*power*1.16f,Fade(heat,power*.53f));
                Ribbon(origin,core,side*.22f*power,Fade(hot,power),Fade(flare,0));
                Flare(origin,.75f*power,Fade(hot,power));
            }

            internal void ConnectCoils(DemoEnemy boss,System.Collections.Generic.List<FactoryZone> zones,float clock)
            {
                if(boss.Performer==null) return;
                Vector3 start=boss.Performer.Nozzle(0);
                float best=float.PositiveInfinity;
                Vector3 contact=default;
                float age=0f;
                // Route one airborne discharge to the closest live electrode, never across the floor.
                foreach(var zone in zones)
                {
                    float relative=clock-zone.Fire;
                    if(zone.Shape!=FactoryShape.Lane || relative<-.26f || relative>.19f)continue;
                    var next=(start-zone.A).sqrMagnitude<(start-zone.B).sqrMagnitude?zone.A:zone.B;
                    float dist=(start-next).sqrMagnitude;
                    if(dist>=best) continue;
                    best=dist; contact=next+Up*1.59f; age=relative;
                }
                if(best>28f*28f) return;
                float alpha=Ease(-.26f,-.04f,age)*Ease(.19f,.01f,age);
                Vector3 bend=Vector3.Lerp(start,contact,.5f)+Up*1.81f;
                var side=Vector3.Cross(Up,contact-start).normalized;
                ShortArc(start,bend,side,clock,alpha);
                ShortArc(bend,contact,side,clock+7f,alpha);
                var focus=Vector3.Lerp(start,contact,Mathf.Clamp01(1f+age/.26f));
                focus+=Up*(Mathf.Sin(Mathf.PI*Mathf.Clamp01(1f+age/.26f))*1.81f);
                Flare(focus,1.08f,Fade(hot,alpha));
            }

            // A projectile is airborne until the scheduled instant. No extra hurt boxes.
            internal void SignatureFlight(Signature kind,DemoEnemy boss,FactoryZone z,int index,float t,BossKit30 kit)
            {
                if(t>0 || t<-.48f)return;
                Palette(z,kit);
                Vector3 forward=boss.transform.forward, side=boss.transform.right;
                float u=Mathf.Clamp01(1+t/.48f);
                if(kind==Signature.Ram)
                {
                    for(int i=-1;i<=1;i+=2)
                    {
                        Vector3 hoof=boss.transform.position+side*(.86f*i)+Up*.13f;
                        for(int j=0;j<7;j++)
                        {
                            float w=Mathf.Repeat(u*2+j/7f,1);
                            Vector3 chip=hoof-forward*w*2.1f+side*i*w*(.32f+j*.12f)+Up*(w*(1-w)*1.7f);
                            Splinter(chip,chip-forward*.42f,side*.073f,Up*.07f,hot,heat,u*(1-w));
                        }
                    }
                    return;
                }
                if(z.Shape!=FactoryShape.Blast)return;
                bool tail=kind==Signature.Sting;
                float dir=index==0?1:index==1?-1:0;
                Vector3 from=boss.Performer!=null && boss.Performer.ForgeMounted?boss.Performer.Optic02:tail && boss.Performer!=null ? boss.Performer.Nozzle(0) :
                    boss.Center+side*(dir*1.6f)+forward*.94f+Up*.68f;
                Vector3 at=z.A+Up*.21f;
                float v=Ease(.28f,1,u);
                Vector3 p=Vector3.Lerp(from,at,v)+Up*(4*v*(1-v)*(tail?2.5f:index==2?3.25f:1.25f));
                float alpha=Ease(0,.32f,u);
                float r=(tail?.52f:index==2?1.04f:.7f)*alpha;
                if(tail)
                {
                    Vector3 axis=(at-p).normalized;
                    if(axis.sqrMagnitude<.5f)axis=-Up;
                    Vector3 normal=Vector3.Cross(axis,side).normalized;
                    Splinter(p-axis*1.35f,p,side*r,normal*r,flare,hot,alpha);
                    for(int j=0;j<5;j++)
                    {
                        float a=j*Turn/5+u*5;
                        Vector3 wing=side*Mathf.Cos(a)+normal*Mathf.Sin(a);
                        Splinter(p-axis*1.65f+wing*r*1.64f,p-axis*.32f,wing*.15f,Vector3.Cross(wing,axis)*.17f,heat,hot,alpha);
                    }
                    if(u>.15f) ShortArc(from,p,side,u,alpha*.65f);
                }
                else
                {
                    Collar(p,r,.62f*r,.91f,Soot,flare,alpha,true);
                    Collar(p+Up*.62f*r,r*.78f,r*.6f,.75f,heat,hot,alpha,true);
                    for(int j=0;j<6;j++)
                    {
                        Vector3 n=Radial(j*Turn/6);
                        var start=p+n*r*.86f+Up*.55f*r;
                        Splinter(start,start+Up*(1.26f*r)-forward*.36f,n*.13f,Vector3.Cross(n,Up)*.18f,hot,flare,alpha*.74f);
                    }
                }
                Flare(p,r*1.26f,Fade(hot,alpha*.82f));
            }

            private void ShortArc(Vector3 from,Vector3 to,Vector3 cross,float t,float a)
            {
                var p=from;
                for(int k=1;k<=9;k++)
                {
                    float w=k/9f;
                    var next=Vector3.Lerp(from,to,w);
                    if(k!=9) next+=(cross*Mathf.Sin(t*28+k*7.6f)+Up*Mathf.Cos(t*31+k*9.73f))*.32f;
                    Ribbon(p,next,Up*.26f,Fade(flare,a*.78f),Fade(heat,0));
                    Ribbon(p,next,cross*.09f,Fade(hot,a),Fade(flare,0));
                    Ribbon(p,next,Up*.095f,Fade(hot,a),Fade(flare,0));
                    p=next;
                }
            }
            private void Crescent(Vector3 p,Vector3 x,Vector3 y,float angle,float r,float length,float a)
            {
                Vector3 outer=p,inner=p,edgePoint=p;
                for(int i=0;i<=17;i++)
                {
                    float u=i/17f;
                    float t=angle+length*u;
                    Vector3 dir=x*Mathf.Cos(t)+y*Mathf.Sin(t);
                    float taper=Mathf.Sin(u*Mathf.PI)*r;
                    var tip=p+dir*r;
                    var basePoint=tip-dir*taper*.24f;
                    var edgeStart=tip-dir*taper*.044f;
                    if(i>0)
                    {
                        Quad(inner,basePoint,tip,outer,Fade(heat,0),Fade(flare,a*.91f));
                        Quad(edgePoint,edgeStart,tip,outer,Fade(flare,a*.25f),Fade(hot,a));
                    }
                    outer=tip;inner=basePoint;edgePoint=edgeStart;
                }
                Flare(outer,.23f*r,Fade(flare,a));
            }
        }
    }
}
