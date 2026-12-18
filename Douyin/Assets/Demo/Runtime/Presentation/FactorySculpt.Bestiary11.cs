using UnityEngine;

namespace NightShift
{
    internal sealed partial class FactorySculpt
    {
        // Second sector. Positive Z is the working end of each machine.
        private void SecondBeasts(int id)
        {
            switch (id)
            {
                case 11: CapacitorMedusa(); break;
                case 12: BoilerSnail(); break;
                case 13: CircuitScarab(); break;
                case 14: ForgeBoxer(); break;
                case 15: TurbineRay(); break;
                case 16: CausticToad(); break;
                case 17: ArcWelder(); break;
                case 18: HangarWasp(); break;
                case 19: CinderWolf(); break;
                case 20: StormScorpion(); break;
            }
        }

        static Vector3 Bp(float x,float y,float z) => new Vector3(x,y,z);

        // Anisotropic, closed shells. Inverse-transpose normals keep narrow ridges
        // and flattened pressure vessels smooth at the edge of the turntable.
        void Carapace(int coat,Vector3 center,float x,float y,float z,
            float pitch=0,float yaw=0,float roll=0,int n=16)
        {
            var q=Quaternion.Euler(pitch,yaw,roll);
            int start=points.Count;
            n=RoundSteps(n,Mathf.Max(x,z));
            int rows=n/2;
            for(int i=0;i<=rows;i++)
            {
                float ang=Mathf.PI*(i/(float)rows-.5f);
                float rad=i==0||i==rows ? 0 : Mathf.Cos(ang);
                float vy=Mathf.Sin(ang);
                for(int j=0;j<n;j++)
                {
                    float t=2*Mathf.PI*j/n;
                    float vx=rad*Mathf.Sin(t),vz=rad*Mathf.Cos(t);
                    Point(center+q*Bp(vx*x,vy*y,vz*z),q*Bp(vx/x,vy/y,vz/z).normalized,0,
                        (byte)(i<rows/3?65:0));
                    if(i==rows) continue;
                    int a=start+i*n+j,b=start+i*n+(j+1)%n;
                    if(i>0) Tri(coat,a,b,a+n);
                    if(i<rows-1) Tri(coat,b,b+n,a+n);
                }
            }
        }

        // Double-curved triangular vanes with a raised central rib.
        void Vane(int coat,Vector3 a,Vector3 b,Vector3 c,float height)
        {
            Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            var center=(a+b+c)/3f;
            var root=center+n*height;
            var bottom=center-n*height;
            void Face(Vector3 p,Vector3 q,Vector3 r)
            {
                int k=points.Count;
                var normal=Vector3.Cross(q-p,r-p).normalized;
                Point(p,normal,132); Point(q,normal,132); Point(r,normal);
                Tri(coat,k,k+1,k+2);
            }
            Face(a,b,root); Face(b,c,root); Face(c,a,root);
            Face(b,a,bottom); Face(c,b,bottom); Face(a,c,bottom);
        }

        void Optic(Vector3 p,Vector3 axis,float radius)
        {
            axis.Normalize();
            Disc(Frame,p,axis,radius,radius*.74f,14);
            Disc(Trim,p+axis*(radius*.36f),axis,radius*.82f,radius*.19f,14);
            Carapace(Signal,p+axis*(radius*.45f),radius*.64f,radius*.64f,radius*.64f,n:10);
        }

        void PistonLink(Vector3 a,Vector3 b,float r,int coat=Paint)
        {
            Vector3 axis=(b-a).normalized;
            float len=(b-a).magnitude;
            Disc(Steel,Vector3.Lerp(a,b,.6f),axis,r*.56f,len*.79f,8);
            Disc(coat,Vector3.Lerp(a,b,.315f),axis,r,len*.63f,8);
            Disc(Frame,Vector3.Lerp(a,b,.63f),axis,r*1.08f,len*.12f,8);
        }

        void CapacitorMedusa()
        {
            // Separate inner cathode, slotted dome and freely orbiting tentacle carousel.
            var top=Y*2.56f;
            Group(Look,top);
            Carapace(Paint,top,1.55f,.94f,1.55f,n:24);
            Disc(Frame,top-Y*.29f,Y,1.60f,.29f,24);
            Ring(Signal,top-Y*.26f,Y,1.595f,.064f,32);
            for(int k=0;k<8;k++)
            {
                Quaternion q=Quaternion.Euler(0,22.5f+k*45,0);
                var d=q*Z;
                Arch(Trim,top+Y*.79f+d*.49f,top+Y*.76f+d*1.40f,top-Y*.16f+d*1.51f,.067f);
                Plate(Paint,top+d*1.49f-Y*.30f,Bp(.48f,.40f,.33f),.22f,q*Quaternion.Euler(-20,0,0));
            }
            Disc(Frame,top+Y*.87f,Y,.59f,.22f,16);
            Ring(Trim,top+Y*.97f,Y,.46f,.057f);
            Carapace(Signal,top+Y*.98f,.32f,.24f,.32f);
            Optic(top+Z*1.49f+Y*.16f,Z+Y*.23f,.31f);
            EndGroup();
            Carapace(Signal,top-Y*.79f,.55f,.63f,.55f);
            Disc(Steel,Y*1.43f,Y,.43f,.17f);
            Band(Frame,Y*1.43f,Y*.92f,.32f,.10f,12);
            Section(Y*2.07f,1);
            Ring(Frame,Y*2.06f,Y,1.04f,.15f);
            for(int k=0;k<8;k++)
            {
                var q=Quaternion.Euler(0,k*45,0);
                var a=Y*2.08f+q*Z*1.02f;
                var b=Y*1.28f+q*Bp(.12f,0,1.42f);
                var c=Y*(k%2==0?.38f:.76f)+q*Bp(.68f,0,1.82f);
                PistonLink(a,b,.145f);
                Arch(Frame,b,q*Bp(.11f,.60f,1.62f),c,.096f);
                Disc(Trim,c,Y,.146f,.21f,10);
                Band(Signal,c-Y*.09f,c-Y*.30f,.111f,0,10);
            }
        }

        void BoilerSnail()
        {
            // A copper volute winds around the boiler. Two pressure gauges on stalks
            // give the low prow a face while the twin flywheels turn on one axle.
            Carapace(Frame,Bp(0,.40f,0),1.04f,.40f,2.17f);
            for(int i=-4;i<=4;i++)
                Box(i%3==0?Trim:Paint,0,.26f,i*.40f,2.10f-.053f*i*i,.35f,.33f);
            Group(Look,Bp(0,.78f,1.08f));
            Carapace(Paint,Bp(0,.78f,1.37f),.95f,.69f,1.02f,-21);
            EndGroup();
            var drum=Bp(0,1.77f,-.42f);
            Disc(Paint,drum,X,1.31f,1.45f,28);
            Disc(Frame,drum,X,1.35f,.25f,28);
            foreach(int s in Sides)
            {
                Vector3 flank=drum+X*(s*.74f);
                Disc(Frame,flank,X,1.21f,.13f,28);
                Ring(Trim,flank,X,1.23f,.094f,32);
                for(int i=0;i<16;i++)
                {
                    var r=Quaternion.Euler(i*22.5f,0,0);
                    Plate(Steel,flank+r*Y*1.34f,Bp(.23f,.117f,.27f),.23f,r);
                }
                Vector3 stalk=Bp(s*.91f,2.11f,2.05f);
                Group(Look);
                PistonLink(Bp(.48f*s,1.03f,1.54f),stalk,.145f);
                Optic(stalk,Z+Y*.21f,.248f);
                Arch(Trim,Bp(.85f*s,.55f,.95f),Bp(1.21f*s,1.31f,1.41f),Bp(.67f*s,1.21f,1.69f),.079f);
                EndGroup();
                var vent=Bp(.39f*s,2.15f,-1.39f);
                Disc(Frame,vent+Y*.48f,Y,.208f,1.11f);
                Disc(Trim,vent+Y*.97f,Y,.284f,.154f);
                Disc(Tyre,vent+Y*1.05f,Y,.175f,.03f);
            }
            Group(Look);
            Box(Frame,0,.85f,2.285f,.93f,.31f,.18f,-13);
            for(int i=-2;i<=2;i++) Box(Steel,.167f*i,.85f,2.38f,.057f,.232f,.05f,-13);
            EndGroup();
            Section(drum,6);
            foreach(int s in Sides)
            {
                var p=drum+X*(s*.89f);
                Disc(Trim,p,X,.31f,.29f,10);
                Disc(Signal,p+X*(s*.16f),X,.196f,.07f);
                var prev=p+Y*.27f;
                for(int i=1;i<=32;i++)
                {
                    float t=i/32f;
                    var next=p+Quaternion.Euler(600*t,0,0)*Y*(.27f+.78f*t);
                    Disc(i%8==0?Signal:Trim,(prev+next)*.5f,next-prev,.112f,(next-prev).magnitude+.055f,8);
                    prev=next;
                }
                Carapace(Signal,prev,.14f,.14f,.14f,n:10);
            }
        }

        void CircuitScarab()
        {
            Carapace(Frame,Y*1.12f,1.18f,.71f,1.60f);
            Carapace(Paint,Bp(0,1.07f,1.39f),.93f,.52f,.63f,15);
            foreach(int s in Sides)
            {
                for(int i=-1;i<=1;i++)
                {
                    var knee=Bp(s*(1.68f-.18f*i*i),1.18f,1.26f*i);
                    var step=Bp(s*(2.16f-.29f*i*i),.08f,1.77f*i);
                    Group(Feet*s*(i==0?-1:1));
                    PistonLink(Bp(.65f*s,1.05f,.68f*i),knee,.21f,Frame);
                    Disc(Trim,knee,X,.211f,.32f,10);
                    Band(Paint,knee,step,.19f,.072f,8);
                    Disc(Frame,step,Y,.14f,.16f,8);
                    EndGroup();
                }
                Carapace(Paint,Bp(s*.61f,1.59f,-.19f),.64f,.59f,1.47f,-6,-8*s);
                Group(Look,Bp(0,1.17f,1.41f));
                Optic(Bp(.54f*s,1.26f,1.79f),Z+X*(s*.34f),.203f);
                Arch(Trim,Bp(.64f*s,.96f,1.62f),Bp(.89f*s,.74f,2.39f),Bp(.27f*s,1.31f,2.36f),.164f,true);
                EndGroup();
            }
            var summit=Bp(0,2.29f,.9f);
            var left=Bp(-.91f,2.14f,-.78f);
            var right=Bp(.91f,2.14f,-.78f);
            Vane(Frame,left,right,summit,.16f);
            foreach(var t in new[]{left,right,summit})
            {
                Disc(Trim,t,Y,.216f,.34f,8);
                Disc(Signal,t+Y*.20f,Y,.144f,.136f,8);
            }
            Section(Y*2.29f,4);
            var apex=summit+Y*.37f;
            foreach(int s in Sides)
            {
                var p=(s<0?left:right)+Y*.37f;
                Disc(Signal,(p+apex)*.5f,p-apex,.056f,(p-apex).magnitude,8);
                Disc(Frame,p-Y*.23f,Y,.078f,.46f,8);
                Carapace(Signal,p,.13f,.13f,.13f,n:10);
            }
            Disc(Signal,(left+right)*.5f+Y*.37f,X,.056f,1.82f,8);
            Disc(Trim,apex-Y*.23f,Y,.098f,.46f,8);
            Band(Trim,apex,apex+Y*.28f+Z*.67f,.18f,0,7);
        }

        void ForgeBoxer()
        {
            Carapace(Frame,Bp(0,1.52f,-.24f),.79f,.88f,.69f);
            Disc(Trim,Bp(0,1.47f,-.24f),Y,.78f,.20f,10);
            Plate(Paint,Bp(0,2.18f,-.04f),Bp(2.25f,1.18f,1.45f),.32f,Quaternion.Euler(9,0,0));
            Disc(Frame,Bp(0,2.11f,.68f),Z,.43f,.28f,12);
            Ring(Signal,Bp(0,2.11f,.83f),Z,.31f,.077f,16);
            Group(Look,Bp(0,2.64f,.14f));
            Carapace(Frame,Bp(0,2.89f,.14f),.57f,.53f,.55f);
            Box(Signal,0,2.92f,.641f,.78f,.138f,.14f);
            Plate(Paint,Bp(0,3.22f,.17f),Bp(1.17f,.33f,1.10f),.31f,Quaternion.identity);
            EndGroup();
            foreach(int s in Sides)
            {
                float stride=.33f*s;
                var knee=Bp(.79f*s,.90f,.15f+stride);
                Group(Feet*s);
                PistonLink(Bp(.40f*s,1.45f,-.3f),knee,.30f,Frame);
                Disc(Trim,knee,X,.35f,.65f,10);
                Box(Paint,.79f*s,.61f,stride,.70f,.79f,.73f,13);
                Box(Frame,.79f*s,.197f,stride+.16f,.91f,.394f,1.33f);
                Box(Steel,.79f*s,.35f,stride+.60f,.90f,.20f,.45f,10);
                EndGroup();
                var shoulder=Bp(1.35f*s,2.38f,-.11f);
                Disc(Frame,shoulder,X,.59f,.89f,12);
                Box(Paint,1.44f*s,2.73f,-.08f,.97f,.59f,1.39f,0,0,s*-13);
                Disc(Trim,shoulder+X*(s*.46f),X,.37f,.13f,10);
                for(int j=0;j<3;j++) Box(Frame,s*1.49f,3.032f,.25f-j*.23f,.49f,.051f,.095f,0,0,-13*s);
            }
            foreach(int s in Sides)
            {
                var shoulder=Bp(1.35f*s,2.38f,-.11f);
                Section(shoulder,s*2);
                var elbow=Bp(1.78f*s,1.63f,-.21f);
                var fist=Bp(1.67f*s,1.66f+.18f*s,1.08f+.27f*s);
                PistonLink(shoulder,elbow,.38f,Steel);
                Disc(Frame,elbow,X,.41f,.79f,10);
                PistonLink(elbow,fist,.42f,Trim);
                Disc(Frame,fist-Z*.24f,Z,.62f,.48f,10);
                Plate(Paint,fist,Bp(1.27f,1.21f,.86f),.22f,Quaternion.identity);
                for(int i=-1;i<=1;i++)
                {
                    Box(Trim,fist.x+.375f*i,fist.y+.12f,fist.z+.46f,.33f,.79f,.28f);
                    Box(Steel,fist.x+.375f*i,fist.y-.34f,fist.z+.40f,.33f,.29f,.29f);
                }
                Box(Signal,fist.x,fist.y+.60f,fist.z,.78f,.073f,.14f);
            }
        }

        void TurbineRay()
        {
            Carapace(Paint,Y*1.36f,.87f,.57f,1.65f);
            Group(Look,Bp(0,1.24f,.9f));
            Carapace(Frame,Bp(0,1.24f,1.11f),.78f,.36f,.68f);
            EndGroup();
            var fan=Y*1.84f;
            Disc(Frame,fan,Y,.747f,.21f,24);
            Ring(Trim,fan+Y*.123f,Y,.738f,.084f,24);
            for(int i=0;i<9;i++)
            {
                var q=Quaternion.Euler(0,i*40,0);
                Plate(Steel,fan+Y*.18f+q*Z*.39f,Bp(.138f,.066f,.53f),.17f,q*Quaternion.Euler(0,26,25));
            }
            Disc(Signal,fan+Y*.18f,Y,.21f,.19f);
            Arch(Frame,Bp(0,1.39f,-1.05f),Bp(0,1.15f,-1.94f),Bp(0,1.56f,-2.37f),.21f,true);
            foreach(int s in Sides)
            {
                Group(Look);
                Optic(Bp(s*.49f,1.45f,1.47f),Z+X*(s*.28f),.188f);
                EndGroup();
                Vane(Trim,Bp(0,1.4f,-1.55f),Bp(.68f*s,1.81f,-2.33f),Bp(0,1.51f,-2.15f),.087f);
                Disc(Frame,Bp(.66f*s,1.41f,.06f),Z,.24f,1.33f,12);
            }
            foreach(int s in Sides)
            {
                Section(Bp(.66f*s,1.41f,.06f),s*3);
                var a=Bp(.53f*s,1.42f,.85f);
                var b=Bp(2.49f*s,1.98f,-.80f);
                var c=Bp(.57f*s,1.17f,-1.18f);
                Vane(Paint,a,b,c,.31f);
                Arch(Trim,a,Bp(2.15f*s,1.67f,.49f),b,.12f,true);
                Vane(Signal,a,Bp(2.33f*s,1.94f,-.69f),Bp(1.56f*s,1.71f,.17f),.083f);
                Vane(Frame,c,b,Bp(1.36f*s,1.12f,-1.55f),.128f);
                Band(Trim,c,Bp(1.63f*s,1.49f,-1.05f),.13f,.052f,9);
            }
        }

        void CausticToad()
        {
            Carapace(Frame,Bp(0,.79f,-.37f),1.34f,.765f,1.47f);
            Carapace(Paint,Bp(0,1.19f,-.21f),1.34f,.84f,1.24f);
            Group(Look,Bp(0,1.17f,.64f));
            Carapace(Paint,Bp(0,1.33f,.77f),1.43f,.71f,1.05f);
            Carapace(Frame,Bp(0,1.01f,1.17f),1.35f,.31f,.88f);
            for(int j=-2;j<=2;j++) Disc(Signal,Bp(.27f*j,1.05f,2.03f-.025f*j*j),Z,.073f,.11f,8);
            EndGroup();
            foreach(int s in Sides)
            {
                Group(Look);
                Carapace(Paint,Bp(.90f*s,1.81f,.93f),.46f,.54f,.51f);
                Optic(Bp(.93f*s,1.91f,1.32f),Bp(.27f*s,.25f,1),.385f);
                EndGroup();
                var knee=Bp(1.79f*s,.69f,-.24f);
                var hock=Bp(1.36f*s,.25f,-1.47f);
                Group(Feet*s);
                Carapace(Paint,Bp(1.42f*s,.81f,-.66f),.56f,.65f,.97f,-21,29*s);
                Disc(Trim,knee,X,.36f,.53f,12);
                PistonLink(knee,hock,.255f,Steel);
                var elbow=Bp(1.62f*s,.68f,.49f);
                var wrist=Bp(1.58f*s,.155f,1.34f);
                PistonLink(Bp(1.08f*s,1.09f,.28f),elbow,.22f);
                PistonLink(elbow,wrist,.19f,Trim);
                foreach(var pad in new[]{hock,wrist})
                {
                    Disc(Frame,pad,Y,.25f,.23f,10);
                    for(int k=-1;k<=1;k++)
                    {
                        var toe=pad+Bp(s*(k*.26f+.18f),.092f-pad.y,pad.z<0?-.46f:.49f);
                        Band(Paint,pad,toe,.104f,.078f,7);
                        Disc(Trim,toe,Y,.136f,.184f,8);
                    }
                }
                EndGroup();
                var tank=Bp(.64f*s,1.62f,-.87f);
                Disc(Frame,tank,Y,.377f,.61f);
                Disc(Signal,tank+Y*.16f,Y,.328f,.64f);
                Ring(Trim,tank+Y*.485f,Y,.28f,.07f,16);
            }
            Section(Bp(0,.86f,.60f),2);
            Carapace(Trim,Bp(0,.82f,1.24f),1.25f,.206f,.84f);
            Carapace(Signal,Bp(0,.68f,1.13f),.76f,.255f,.74f);
            for(int j=-2;j<=2;j++) Box(Frame,.28f*j,.57f,1.60f-.032f*j*j,.08f,.41f,.12f,-30);
        }

        void ArcWelder()
        {
            // Three floor outriggers support a crown of independently piped torches.
            var core=Y*1.60f;
            Disc(Frame,Y*.79f,Y,.49f,1.52f,12);
            for(int i=0;i<3;i++)
            {
                var q=Quaternion.Euler(0,60+i*120,0);
                var knee=q*Z*1.18f+Y*.93f;
                var foot=q*Z*1.46f+Y*.16f;
                Group(Feet*(i==1?-1:1));
                PistonLink(Y*.69f,knee,.255f);
                Disc(Trim,knee,q*X,.26f,.51f,10);
                PistonLink(knee,foot,.181f,Steel);
                Plate(Frame,foot,Bp(.64f,.32f,.79f),.19f,q);
                EndGroup();
            }
            Group(Look,core);
            Disc(Paint,core,Y,.81f,1.08f,12);
            Ring(Trim,core-Y*.38f,Y,.78f,.079f);
            Optic(core+Z*.75f,Z,.36f);
            EndGroup();
            Disc(Frame,Y*2.16f,Y,.95f,.26f);
            Disc(Signal,Y*2.30f,Y,.82f,.115f);
            Section(Y*2.35f,1);
            Disc(Paint,Y*2.46f,Y,.83f,.27f,12);
            Disc(Frame,Y*2.63f,Y,.44f,.164f,8);
            Disc(Signal,Y*2.75f,Y,.24f,.10f);
            for(int i=0;i<3;i++)
            {
                var q=Quaternion.Euler(0,i*120,0);
                var elbow=q*Z*1.38f+Y*2.92f;
                var hand=q*Z*2.15f+Y*1.85f;
                PistonLink(q*Z*.43f+Y*2.38f,elbow,.245f,Trim);
                Disc(Frame,elbow,q*X,.32f,.65f,12);
                PistonLink(elbow,hand,.24f);
                Arch(Frame,q*Z*.48f+Y*2.49f,q*Z*2.17f+Y*4.34f,hand,.074f);
                Disc(Trim,hand,Y,.29f,.39f,10);
                Band(Steel,hand-Y*.16f,hand-Y*.66f,.192f,.117f,10);
                Disc(Signal,hand-Y*.697f,Y,.126f,.14f);
                foreach(int s in Sides)
                    Disc(Steel,elbow+q*X*(.33f*s),q*X,.184f,.09f,8);
            }
        }

        void HangarWasp()
        {
            // A narrow coupler breaks up the abdomen and the flight motor.
            var body=Bp(0,1.48f,.15f);
            Carapace(Paint,body,.62f,.62f,.76f);
            var thorax=Bp(0,1.56f,-1.11f);
            Carapace(Trim,thorax,.60f,.57f,.93f);
            for(int i=-1;i<=1;i++)
                Disc(Frame,thorax+Z*(.346f*i),Z,i==0?.626f:.586f,.187f);
            Band(Steel,thorax-Z*.83f,thorax-Z*1.42f,.20f,0,8);
            var mask=Bp(0,1.54f,1.03f);
            Group(Look,mask);
            Carapace(Frame,mask,.73f,.52f,.53f);
            EndGroup();
            Disc(Signal,body+Y*.565f,Y,.29f,.128f);
            foreach(int s in Sides)
            {
                Group(Look);
                Carapace(Signal,mask+Bp(.44f*s,.13f,.34f),.22f,.274f,.182f,11,21*s,21*s);
                Arch(Trim,mask+Bp(.18f*s,.32f,0),Bp(.42f*s,2.46f,1.20f),Bp(.74f*s,2.18f,1.74f),.089f,true);
                EndGroup();
                var gun=Bp(.76f*s,1.09f,.71f);
                PistonLink(body,gun,.14f);
                Disc(Paint,gun,Z,.23f,1.41f,10);
                Disc(Trim,gun+Z*.68f,Z,.267f,.29f,10);
                Disc(Frame,gun+Z*.84f,Z,.189f,.052f,10);
                Disc(Signal,gun+Z*.87f,Z,.114f,.046f,10);
                for(int k=0;k<2;k++)
                {
                    var knee=Bp(.92f*s,.87f,.04f-k*.67f);
                    Band(Frame,body-Z*(k*.36f),knee,.125f,.098f,8);
                    Band(Trim,knee,knee-Y*.65f-Z*.36f,.105f,0,8);
                }
            }
            foreach(int s in Sides)
            {
                var wing=Bp(.42f*s,1.84f,.17f);
                Section(wing,s*3);
                Disc(Frame,wing,Z,.224f,.71f,12);
                for(int k=0;k<2;k++)
                {
                    var tip=Bp(s*(2.40f-.49f*k),2.21f-.23f*k,.49f-1.96f*k);
                    var corner=Bp(s*(1.92f-.36f*k),2.13f-.31f*k,-.42f-1.39f*k);
                    var start=wing-Z*(k*.26f);
                    Vane(k==0?Trim:Paint,start,tip,corner,.117f);
                    Band(Frame,start,tip,.084f,.048f,8);
                    Band(Steel,corner,tip,.057f,.039f,8);
                    Band(Paint,start,corner,.078f,.046f,8);
                }
            }
        }

        void CinderWolf()
        {
            Carapace(Frame,Bp(0,1.25f,-.18f),.66f,.58f,1.40f,-9);
            Carapace(Paint,Bp(0,1.49f,.40f),.78f,.78f,.86f);
            Carapace(Paint,Bp(0,1.32f,-1.03f),.73f,.57f,.66f);
            Arch(Paint,Bp(0,1.41f,-1.44f),Bp(0,1.67f,-2.20f),Bp(-.33f,2.41f,-2.26f),.306f,true);
            foreach(int s in Sides)
            {
                for(int i=0;i<3;i++)
                {
                    var p=Bp(.49f*s,1.54f,-.02f-i*.35f);
                    var axis=Bp(.45f*s,1,-.42f).normalized;
                    float h=1.12f-i*.22f;
                    Disc(Frame,p+axis*(h*.45f),axis,.178f,h,12);
                    Disc(Trim,p+axis*h,axis,.201f,.18f,12);
                    Disc(Signal,p+axis*(h+.094f),axis,.138f,.05f,12);
                }
                for(int k=0;k<2;k++)
                {
                    var hip=Bp(.62f*s,k==0?1.42f:1.25f,k==0?.55f:-1.05f);
                    var knee=hip+Bp(.13f*s,-.56f,k==0?-.17f:.42f);
                    var ankle=Bp(.74f*s,.31f,k==0?.70f+s*.23f:-1.34f);
                    Group(Feet*s*(k==0?1:-1));
                    Disc(Paint,hip,X,.42f,.38f,10);
                    Disc(Trim,hip+X*(.22f*s),X,.25f,.10f,10);
                    PistonLink(hip,knee,.228f,Frame);
                    Disc(Steel,knee,X,.206f,.39f,10);
                    PistonLink(knee,ankle,.194f);
                    Box(Frame,ankle.x,.164f,ankle.z+.133f,.47f,.328f,.69f);
                    for(int j=-1;j<=1;j++) Box(Trim,ankle.x+j*.15f,.12f,ankle.z+.47f,.11f,.13f,.23f,9);
                    EndGroup();
                }
            }
            var neck=Bp(0,1.86f,.93f);
            Disc(Trim,neck,X,.413f,1.02f,12);
            Section(neck,Look);
            Carapace(Paint,Bp(0,2.04f,1.21f),.61f,.565f,.61f);
            Plate(Frame,Bp(0,1.87f,1.75f),Bp(.83f,.43f,1.05f),.28f,Quaternion.Euler(12,0,0));
            Box(Trim,0,1.67f,2.22f,.49f,.33f,.24f,9);
            Box(Signal,0,1.45f,1.72f,.59f,.155f,.76f,17);
            Box(Paint,0,1.34f,1.70f,.69f,.164f,.86f,19);
            foreach(int s in Sides)
            {
                Vane(Frame,Bp(.16f*s,2.43f,1.31f),Bp(.60f*s,2.20f,1.06f),Bp(.64f*s,2.94f,.78f),.21f);
                Vane(Trim,Bp(.52f*s,2.26f,1.23f),Bp(.58f*s,2.79f,.94f),Bp(.34f*s,2.43f,1.34f),.102f);
                Box(Signal,.386f*s,2.154f,1.635f,.36f,.132f,.11f,11,s*35,s*27);
                Band(Steel,Bp(.30f*s,1.59f,1.98f),Bp(.28f*s,1.25f,1.91f),.097f,0,7);
            }
        }

        void StormScorpion()
        {
            Carapace(Frame,Bp(0,.92f,-.13f),.96f,.59f,1.49f);
            for(int i=-2;i<=1;i++)
            {
                float k=1-.067f*i*i;
                Carapace(Paint,Bp(0,1.09f,.39f*i),k,.56f*k,.42f);
                Box(Trim,0,1.07f+.555f*k,.39f*i,.48f,.068f,.12f);
            }
            Group(Look,Bp(0,.93f,.86f));
            Carapace(Paint,Bp(0,.93f,1.01f),.76f,.54f,.53f);
            EndGroup();
            foreach(int s in Sides)
            {
                for(int j=-1;j<=1;j++)
                {
                    var knee=Bp(s*(1.54f-.14f*j*j),1.11f,.92f*j-.32f);
                    var toe=Bp(s*(2.10f-.16f*j*j),.09f,1.31f*j-.42f);
                    Group(Feet*s*(j==0?-1:1));
                    PistonLink(Bp(.64f*s,.88f,j*.55f-.19f),knee,.155f);
                    Disc(Steel,knee,X,.169f,.31f,8);
                    Band(Frame,knee,toe,.156f,.082f,8);
                    Disc(Signal,toe,Y,.123f,.18f,8);
                    EndGroup();
                }
                Group(Look);
                Optic(Bp(.31f*s,1.12f,1.39f),Z+Y*.27f,.18f);
                EndGroup();
                var knuckle=Bp(1.55f*s,.87f,1.39f);
                Group(Claw*s,Bp(.62f*s,.91f,.68f));
                PistonLink(Bp(.62f*s,.91f,.68f),knuckle,.24f,Trim);
                Carapace(Paint,knuckle,.48f,.42f,.48f);
                Arch(Trim,knuckle+X*.23f*s,Bp(2.47f*s,1.07f,2.34f),Bp(1.19f*s,1.23f,2.48f),.259f,true);
                Arch(Steel,knuckle-X*.23f*s,Bp(.72f*s,1.11f,1.92f),Bp(1.14f*s,1.37f,2.18f),.181f,true);
                Disc(Signal,knuckle+Y*.37f,Y,.198f,.115f,10);
                EndGroup();
            }
            var mount=Bp(0,1.19f,-1.22f);
            Disc(Trim,mount,Y,.36f,.39f,12);
            Section(mount,7);
            Vector3[] chain={mount,Bp(0,1.51f,-1.83f),Bp(0,2.20f,-2.04f),Bp(0,2.81f,-1.74f),
                Bp(0,3.16f,-1.14f),Bp(0,3.21f,-.42f),Bp(0,3.03f,.24f)};
            for(int i=1;i<chain.Length;i++)
            {
                var a=chain[i-1]; var b=chain[i];
                Disc(i%2==0?Paint:Frame,(a+b)*.5f,b-a,.278f,(b-a).magnitude*.98f,10);
                Disc(Trim,b,X,.249f,.566f,10);
                Disc(Signal,b,X,.147f,.61f,10);
            }
            var sting=Bp(0,3.01f,.42f);
            Carapace(Paint,sting,.45f,.43f,.52f);
            Ring(Signal,sting,Z,.446f,.062f,16);
            var end=sting+Bp(0,-.49f,.62f);
            Band(Trim,sting,end,.28f,.102f,10);
            Band(Signal,end,end+Bp(0,-.34f,.19f),.10f,0,9);
        }
    }
}
