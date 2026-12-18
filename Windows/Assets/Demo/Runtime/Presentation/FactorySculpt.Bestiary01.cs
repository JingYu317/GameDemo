using UnityEngine;

namespace NightShift
{
    internal sealed partial class FactorySculpt
    {
        private void FirstBeasts(int id)
        {
            switch(id)
            {
                case 1: ForgeOx(); break;
                case 2: KnifeMantis(); break;
                case 3: KilnApe(); break;
                case 4: LiveEel(); break;
                case 5: FrostBat(); break;
                case 6: RiotRhino(); break;
                case 7: ResonantCicada(); break;
                case 8: CraneCrab(); break;
                case 9: TripHammer(); break;
                case 10: HoistSpider(); break;
            }
        }

        // Stamped shell, rolled shoulders and flattened end caps. Local Z follows the spine.
        static Vector3 B1(float x,float y,float z) => new Vector3(x,y,z);

        void B1Shell(int slot,Vector3 center,float width,float height,float depth,
            float pitch=0,float yaw=0,float roll=0,float taper=.66f)
        {
            var q=Quaternion.Euler(pitch,yaw,roll);
            var scale=B1(width,height,depth)*.5f;
            int n=RoundSteps(16,Mathf.Max(width,height)*.5f);
            for(int row=0;row<7;row++)
            {
                float z=row switch {0=>-1,1=>-.93f,2=>-.66f,3=>.02f,4=>.67f,5=>.94f,_=>1};
                float r=row switch {0=>.42f,1=>.68f,2=>.93f,3=>1,4=>.70f+.3f*taper,5=>taper,_=>taper*.71f};
                float bend=row switch {0=>-3f,1=>-1.2f,2=>-.26f,3=>0,4=>.48f,5=>1.6f,_=>3f};
                int start=points.Count;
                for(int i=0;i<n;i++)
                {
                    float angle=(i+.5f)*2*Mathf.PI/n;
                    float x=Mathf.Cos(angle), y=Mathf.Sin(angle);
                    var p=B1(x*r*scale.x,y*r*scale.y,z*scale.z);
                    var normal=B1(x/scale.x,y/scale.y,bend/scale.z).normalized;
                    Point(center+q*p,q*normal,(byte)(row==1 || row==5 ? 109 : 0),(byte)(y<-.1f ? 62 : 0));
                    if(row==0) continue;
                    int a=start+i,b=start+(i+1)%n;
                    Tri(slot,a-n,b-n,a); Tri(slot,a,b-n,b);
                }
                if(row==0 || row==6)
                {
                    for(int i=1;i<n-1;i++)
                        Tri(slot,start,start+(row==0?i+1:i),start+(row==0?i:i+1));
                }
            }
        }

        // Convex triangular panel with a raised crease and two side bevels.
        void B1Vane(int slot,Vector3 a,Vector3 b,Vector3 c,Vector3 up,float crown)
        {
            var middle=(a+b+c)/3;
            if(Vector3.Dot(Vector3.Cross(b-a,c-a),up)<0) (a,b)=(b,a);
            void Face(Vector3 u,Vector3 v,Vector3 w)
            {
                int start=points.Count;
                var normal=Vector3.Cross(v-u,w-u).normalized;
                Point(u,normal,145); Point(v,normal,145); Point(w,normal,14); Tri(slot,start,start+1,start+2);
            }
            var high=middle+up*crown;
            var low=middle-up*crown*.68f;
            Face(a,b,high); Face(b,c,high); Face(c,a,high);
            Face(b,a,low); Face(c,b,low); Face(a,c,low);
        }

        void B1Strut(int slot,Vector3 a,Vector3 b,float width,float height)
        {
            var dir=(b-a).normalized;
            var up=Mathf.Abs(dir.y)<.92f ? Y : Z;
            Plate(slot,(a+b)*.5f,B1(width,height,(b-a).magnitude),.2f,Quaternion.LookRotation(dir,up));
        }

        void B1Piston(Vector3 a,Vector3 b,float r)
        {
            var mid=Vector3.Lerp(a,b,.56f);
            Disc(Frame,(a+mid)*.5f,b-a,r,(a-mid).magnitude,12);
            Disc(Trim,mid,b-a,r*1.05f,r*.43f,12);
            Disc(Steel,(mid+b)*.5f,b-a,r*.68f,(mid-b).magnitude,12);
        }

        void B1Joint(Vector3 p,Vector3 axis,float r)
        {
            axis.Normalize();
            Disc(Frame,p,axis,r,r*1.42f,14);
            Disc(Steel,p+axis*r*.7f,axis,r*.79f,r*.21f,14);
            Disc(Trim,p+axis*r*.84f,axis,r*.47f,r*.24f,6);
            if(r<.155f || buildingId>30) return;
            Ring(Frame,p+axis*r*.81f,axis,r*.61f,.068f*r,16);
            Vector3 tang=Vector3.Cross(axis,Mathf.Abs(axis.y)<.92f?Y:X).normalized;
            for(int i=0;i<6;i++)
                Disc(Steel,p+axis*r*.837f+Quaternion.AngleAxis(i*60,axis)*tang*r*.62f,axis,r*.092f,r*.088f,6);
        }

        void B1Eye(Vector3 p,Vector3 axis,float radius)
        {
            axis.Normalize();
            Disc(Tyre,p,axis,radius,radius*.78f,16);
            Ring(Trim,p+axis*radius*.4f,axis,radius*.87f,radius*.112f,16);
            Disc(Signal,p+axis*radius*.46f,axis,radius*.68f,radius*.21f,16);
        }

        void ForgeOx()
        {
            OxFoundry();
            // Rear hocks pushed back and forelegs braced at the shoulders.
            B1Shell(Frame,B1(0,1.45f,-.14f),1.32f,1.13f,2.95f,-8);
            B1Shell(Paint,B1(0,1.62f,-.9f),1.39f,1.28f,1.38f,-12);
            B1Shell(Paint,B1(0,1.92f,.17f),1.84f,1.63f,1.84f,13);
            for(int i=0;i<5;i++)
                Box(i==0?Trim:Frame,0,2.72f-i*.049f,.12f-i*.19f,.82f-i*.055f,.103f,.121f,18);
            foreach(int s in Sides)
            {
                var exhaust=B1(.51f*s,2.1f,-.79f);
                var tilt=(Y*.88f-Z*.47f).normalized;
                Disc(Frame,exhaust+tilt*.32f,tilt,.139f,.74f);
                Disc(Steel,exhaust+tilt*.69f,tilt,.169f,.094f);
                Disc(Tyre,exhaust+tilt*.74f,tilt,.112f,.022f);
                foreach(int k in Sides)
                {
                    var hip=B1(s*.67f,k>0?1.76f:1.54f,k*.89f-.21f);
                    var knee=hip+B1(.22f*s,-.78f,k>0?.01f:-.46f);
                    var ankle=B1(s*(k>0?1.06f:.88f),.3f,k*1.22f-.14f);
                    Group(Feet*s*k);
                    B1Strut(Frame,hip,knee,.41f,.47f);
                    B1Shell(Paint,hip-Y*.12f,.66f,1.02f,.91f,k>0?-14:25);
                    B1Joint(hip+X*(s*.21f),s*X,.255f);
                    B1Joint(knee,s*X,.225f);
                    B1Piston(knee,ankle,.155f);
                    Box(Frame,ankle.x,.224f,ankle.z,.4f,.31f,.41f,9);
                    foreach(int toe in Sides)
                        Box(Steel,ankle.x+toe*.124f,.108f,ankle.z+.11f,.222f,.216f,.51f);
                    EndGroup();
                }
            }
            Arch(Frame,B1(0,1.81f,-1.39f),B1(.21f,1.63f,-2.12f),B1(.68f,.89f,-1.85f),.084f);
            Band(Trim,B1(.66f,.92f,-1.85f),B1(.92f,.69f,-1.87f),.135f,0,8);
            Section(B1(0,1.77f,.75f),Look);
            OxFace();
            B1Shell(Frame,B1(0,1.61f,1.15f),1.28f,1.19f,1.14f,17);
            B1Shell(Paint,B1(0,1.74f,1.36f),1.15f,1.06f,1.23f,32);
            Box(Frame,0,1.2f,1.94f,1.04f,.51f,.5f,10);
            Box(Steel,0,1.36f,2.13f,.9f,.205f,.18f,10);
            Ring(Trim,B1(0,1.03f,2.225f),Z,.203f,.048f,22);
            foreach(int s in Sides)
            {
                Box(Signal,.402f*s,1.58f,1.785f,.364f,.117f,.163f,14,-21*s,23*s);
                Box(Paint,.397f*s,1.77f,1.774f,.54f,.135f,.264f,13,-21*s,23*s);
                Disc(Tyre,B1(.256f*s,1.29f,2.215f),Z,.092f,.043f);
                Disc(Frame,B1(.62f*s,1.89f,1.3f),X,.362f,.33f);
                Disc(Steel,B1(.78f*s,1.89f,1.3f),X,.314f,.164f);
                Arch(Trim,B1(.79f*s,1.89f,1.3f),B1(2.47f*s,1.25f,1.5f),B1(1.94f*s,2.66f,2.31f),.298f,true);
            }
        }

        void KnifeMantis()
        {
            B1Shell(Paint,B1(0,1.04f,-.78f),.99f,.82f,2.08f,-13,180);
            foreach(int s in Sides)
            {
                B1Vane(Steel,B1(.06f*s,1.62f,-.19f),B1(.63f*s,1.27f,-.54f),B1(.31f*s,.79f,-2.01f),Y,.13f);
                foreach(int k in Sides)
                {
                    var mount=B1(.31f*s,1,-.6f+k*.42f);
                    var knee=B1(1.18f*s,1.24f,-.67f+k*.75f);
                    var foot=B1(1.63f*s,.024f,-.66f+k*1.21f);
                    Group(Feet*s*k);
                    B1Piston(mount,knee,.12f);
                    B1Joint(knee,X*s,.16f);
                    B1Strut(Paint,knee,Vector3.Lerp(knee,foot,.65f),.19f,.25f);
                    Band(Steel,Vector3.Lerp(knee,foot,.53f),foot,.12f,.012f,8);
                    EndGroup();
                }
            }
            B1Shell(Frame,B1(0,1.77f,.23f),.62f,.67f,1.94f,-64);
            B1Shell(Paint,B1(0,2.18f,.39f),.87f,.84f,1.18f,-65);
            Group(Look,B1(0,2.53f,.61f));
            B1Shell(Frame,B1(0,2.77f,.78f),1.15f,.72f,.96f,26);
            B1Vane(Trim,B1(-.62f,3.08f,.69f),B1(.62f,3.08f,.69f),B1(0,2.55f,1.39f),Y,.14f);
            EndGroup();
            foreach(int s in Sides)
            {
                Group(Look);
                B1Eye(B1(s*.47f,2.83f,1.01f),Z+s*X*.7f,.217f);
                Arch(Trim,B1(.28f*s,3.02f,.69f),B1(.49f*s,3.79f,.21f),B1(.91f*s,3.8f,-.27f),.069f,true);
                EndGroup();
                var shoulder=B1(s*.54f,2.21f,.34f);
                var elbow=B1(1.63f*s,2.91f,.55f);
                B1Joint(shoulder,X*s,.263f);
                B1Piston(shoulder,elbow,.184f);
                B1Strut(Paint,shoulder-Y*.22f,elbow-Y*.22f,.32f,.23f);
                B1Joint(elbow,X*s,.271f);
            }
            foreach(int s in Sides)
            {
                var elbow=B1(1.63f*s,2.91f,.55f);
                Section(elbow,7*s);
                var hook=B1(s*1.95f,2.02f,1.65f);
                var tip=B1(s*.83f,.91f,2.14f);
                B1Strut(Paint,elbow,hook,.48f,.36f);
                B1Strut(Trim,elbow+X*s*.22f,hook+X*s*.22f,.09f,.116f);
                B1Vane(Steel,elbow,hook,tip,X*s,.21f);
                B1Vane(Trim,hook,hook+Y*.25f+X*(s*.11f),tip,X*s,.073f);
                for(int j=0;j<4;j++)
                {
                    var p=Vector3.Lerp(elbow,tip,.3f+.13f*j);
                    Band(Steel,p,p+B1(-.11f*s,-.22f,-.21f),.122f,0,7);
                }
            }
        }

        void KilnApe()
        {
            B1Shell(Frame,B1(0,1.15f,-.44f),1.41f,1.51f,1.67f);
            B1Shell(Paint,B1(0,2.03f,-.16f),2.43f,1.74f,1.99f,17);
            B1Eye(B1(0,1.69f,.71f),Z,.583f);
            for(int i=-2;i<=2;i++)
                Box(Frame,.174f*i,1.68f,1.02f,.081f,.9f-.11f*Mathf.Abs(i),.13f);
            Disc(Frame,B1(0,2.91f,-.48f),Y,.68f,.64f,12);
            Disc(Signal,B1(0,3.21f,-.48f),Y,.543f,.09f,24);
            Ring(Steel,B1(0,3.25f,-.48f),Y,.62f,.084f,20);
            for(int i=0;i<12;i++)
            {
                var q=Quaternion.Euler(0,i*30,0);
                Plate(i%3==0?Trim:Paint,B1(0,2.89f,-.48f)+q*Z*.68f,B1(.27f,.59f,.169f),.15f,q);
            }
            Group(Look,B1(0,2.46f,.52f));
            B1Shell(Frame,B1(0,2.64f,.72f),1.28f,1.08f,1.13f,14);
            Box(Paint,0,2.47f,1.19f,.88f,.37f,.46f);
            EndGroup();
            foreach(int s in Sides)
            {
                Group(Look);
                Box(Signal,.257f*s,2.73f,1.225f,.35f,.104f,.098f,0,-13*s,16*s);
                Box(Trim,.29f*s,2.87f,1.175f,.58f,.149f,.22f,0,-13*s,16*s);
                Disc(Tyre,B1(.146f*s,2.53f,1.426f),Z,.068f,.052f,10);
                EndGroup();
                var knee=B1(.84f*s,.72f,-.59f);
                Group(Feet*s);
                B1Shell(Paint,B1(.76f*s,.88f,-.76f),.69f,1.21f,1.19f);
                B1Joint(knee+X*s*.24f,X*s,.32f);
                B1Strut(Frame,knee,B1(.93f*s,.14f,-1.02f),.42f,.42f);
                Box(Frame,.93f*s,.18f,-.8f,.81f,.36f,1.09f);
                EndGroup();
                B1Shell(Trim,B1(1.29f*s,2.32f,-.08f),1.15f,1.11f,1.41f);
                B1Joint(B1(1.57f*s,2.25f,-.14f),X*s,.46f);
            }
            foreach(int s in Sides)
            {
                Vector3 shoulder=B1(1.39f*s,2.24f,.04f),elbow=B1(1.94f*s,1.4f,.34f);
                Section(shoulder,s*2);
                B1Strut(Frame,shoulder,elbow,.57f,.64f);
                B1Joint(elbow,X*s,.382f);
                B1Piston(shoulder+Z*.36f,elbow+Z*.42f,.17f);
                B1Shell(Paint,B1(1.86f*s,1.14f,.93f),1.08f,1.06f,1.41f,31);
                Disc(Frame,B1(1.84f*s,.77f,1.27f),Y,.594f,.57f,10);
                Disc(Trim,B1(1.84f*s,.89f,1.27f),Y,.621f,.135f,10);
                for(int i=-1;i<=1;i++)
                    Box(Steel,1.84f*s+i*.338f,.52f,1.58f,.302f,.63f,.51f,8);
                Box(Frame,1.4f*s,.63f,1.39f,.355f,.53f,.5f);
            }
        }

        void LiveEel()
        {
            // The low coil doubles back under an elevated neck.
            var path=new[] { B1(-1.67f,.19f,-1.84f),B1(-1.91f,.24f,-1.07f),B1(-1.76f,.28f,-.24f),
                B1(-1.32f,.29f,.38f),B1(-.66f,.31f,.72f),B1(.14f,.35f,.87f),B1(.94f,.39f,.69f),
                B1(1.51f,.41f,.17f),B1(1.77f,.44f,-.51f),B1(1.49f,.47f,-1.22f),B1(.86f,.54f,-1.64f),
                B1(.15f,.76f,-1.67f),B1(-.47f,1.12f,-1.39f),B1(-.76f,1.68f,-.88f),
                B1(-.71f,2.26f,-.37f),B1(-.37f,2.65f,.22f),B1(.05f,2.71f,.82f)};
            for(int i=1;i<path.Length;i++)
            {
                var d=(path[i]-path[i-1]).normalized;
                var p=(path[i]+path[i-1])*.5f;
                float r=.17f+.021f*i;
                Disc(Frame,p,d,r*.87f,(path[i]-path[i-1]).magnitude+.16f,12);
                Disc(Paint,p,d,r,.48f,14);
                Disc(Signal,p+d*.204f,d,r+.006f,.06f,14);
                if (i>=8)
                {
                    var fin=(Y-d*Vector3.Dot(d,Y)).normalized;
                    B1Vane(Trim,p-d*.28f+fin*r*.78f,p+d*.26f+fin*r*.78f,p-d*.47f+fin*(r+.43f),Vector3.Cross(fin,d),.08f);
                }
            }
            foreach(int s in Sides)
                Arch(Trim,path[0],path[0]+X*s*.56f+Z*.1f,path[0]+X*s*.68f-Z*.42f+Y*.61f,.129f,true);
            Section(path[path.Length-1],Look);
            B1Shell(Paint,B1(.02f,2.63f,1.22f),1.38f,1.09f,1.64f,15);
            B1Shell(Frame,B1(.02f,2.18f,1.37f),.92f,.37f,1.31f,20);
            foreach(int s in Sides)
            {
                B1Eye(B1(.5f*s,2.76f,1.55f),Z+X*s,.181f);
                Arch(Signal,B1(.32f*s,2.53f,1.92f),B1(1.52f*s,2.28f,2.38f),B1(1.5f*s,2.51f,.98f),.072f,true);
                Band(Steel,B1(.27f*s,2.37f,1.83f),B1(.21f*s,1.96f,1.95f),.104f,0,10);
                var d=(X*s*.58f+Y-Z*.66f).normalized;
                for(int i=0;i<5;i++)
                    Disc(i%2==0?Steel:Signal,B1(.39f*s,2.86f,.94f)+d*(i*.137f),d,i%2==0?.242f:.147f,.139f,12);
            }
        }

        void FrostBat()
        {
            B1Shell(Frame,B1(0,1.27f,-.34f),1.06f,1.19f,1.95f,-33);
            B1Shell(Paint,B1(0,1.57f,.12f),1.23f,1.28f,1.19f);
            Group(Look,B1(0,1.82f,.45f));
            B1Shell(Frame,B1(0,1.92f,.69f),1.05f,.98f,.91f,17);
            B1Vane(Steel,B1(-.27f,1.94f,1.09f),B1(.27f,1.94f,1.09f),B1(0,1.49f,1.37f),Z,.141f);
            EndGroup();
            foreach(int s in Sides)
            {
                Group(Look);
                B1Vane(Paint,B1(.11f*s,2.17f,.81f),B1(.57f*s,1.98f,.59f),B1(.71f*s,2.97f,.19f),Z,.19f);
                B1Eye(B1(.29f*s,2.04f,.999f),Z+s*X*.33f,.165f);
                EndGroup();
                B1Piston(B1(.19f*s,1f,-.58f),B1(.41f*s,.24f,-.39f),.116f);
                Box(Frame,.41f*s,.144f,-.39f,.28f,.288f,.51f);
                Band(Steel,B1(.41f*s,.14f,-.24f),B1(.49f*s,.06f,.38f),.135f,0,8);
                B1Joint(B1(.56f*s,1.68f,.1f),Z,.23f);
            }
            foreach(int s in Sides)
            {
                var root=B1(.54f*s,1.68f,.1f);
                Section(root,3*s);
                var wrist=B1(1.4f*s,2.46f,.18f);
                var tips=new[]{B1(.48f*s,.98f,-1.32f),B1(1.31f*s,1.18f,-1.51f),B1(2.05f*s,1.46f,-1.06f),
                    B1(2.68f*s,1.72f,-.58f),B1(2.41f*s,2.32f,.17f)};
                B1Strut(Frame,root,wrist,.28f,.3f);
                B1Joint(wrist,Z,.184f);
                Band(Trim,wrist,wrist+Y*.47f+Z*.21f,.152f,0,7);
                for(int i=0;i<tips.Length;i++)
                {
                    var tip=tips[i];
                    var next=i==0?root:tips[i-1];
                    var recess=Vector3.Lerp(Vector3.Lerp(tip,next,.5f),wrist,.27f);
                    B1Vane(i%2==0?Paint:Steel,wrist,tip,recess,Y,.083f);
                    B1Vane(Paint,wrist,next,recess,Y,.094f);
                    Band(Trim,wrist,tip,.108f,.011f,7);
                    Band(Signal,wrist+Z*.075f,tip,.049f,0,7);
                }
            }
        }

        void RiotRhino()
        {
            B1Shell(Frame,B1(0,1.2f,-.47f),1.95f,1.62f,2.94f);
            for(int j=0;j<4;j++)
            {
                var p=B1(0,1.47f+j*.134f,-1.38f+j*.51f);
                B1Shell(Paint,p,2.06f+j*.112f,1.64f,.98f,-7);
                Box(j==3?Trim:Steel,0,p.y+.78f,p.z,1.01f,.11f,.18f);
            }
            foreach(int s in Sides)
            {
                foreach(int k in Sides)
                {
                    var p=B1(s*.93f,.72f,-.38f+k*.96f);
                    Group(Feet*s*k);
                    Disc(Frame,p,Y,.396f,1.19f,10);
                    B1Shell(Paint,p+Y*.3f,.95f,1.15f,.97f);
                    B1Joint(p+X*s*.39f+Y*.34f,X*s,.27f);
                    Disc(Trim,p-Y*.29f,Y,.417f,.11f,10);
                    Disc(Tyre,p-Y*.544f,Y,.455f,.352f,10);
                    for(int i=-1;i<=1;i++)
                        Box(Steel,p.x+.216f*i,.15f,p.z+.41f-.054f*Mathf.Abs(i),.191f,.266f,.28f);
                    EndGroup();
                }
                for(int j=-1;j<=1;j++)
                    Box(Frame,1.18f*s,1.78f,j*.274f-.48f,.25f,.64f,.153f,-24);
                B1Joint(B1(1.17f*s,1.91f,.39f),X*s,.392f);
            }
            Section(B1(0,1.56f,.46f),Look);
            B1Shell(Paint,B1(0,1.31f,1.23f),1.79f,1.54f,1.94f,28);
            B1Shell(Frame,B1(0,.87f,1.87f),1.37f,.78f,.84f,10);
            Arch(Steel,B1(0,1.17f,1.86f),B1(0,2.12f,2.04f),B1(0,2.82f,2.67f),.39f,true);
            Band(Trim,B1(0,1.75f,1.34f),B1(0,2.47f,1.63f),.29f,0,10);
            foreach(int s in Sides)
            {
                Box(Signal,.655f*s,1.38f,1.62f,.117f,.131f,.53f,28,-17*s);
                B1Vane(Trim,B1(.44f*s,1.93f,.83f),B1(.82f*s,1.41f,1.33f),B1(1.29f*s,2.41f,.82f),Z,.13f);
                Disc(Steel,B1(.32f*s,.94f,2.272f),Z,.127f,.059f,8);
            }
        }

        void ResonantCicada()
        {
            B1Shell(Frame,B1(0,1.13f,-.56f),1.25f,1.23f,2.62f,-13,180);
            for(int j=0;j<6;j++)
                Disc(j==2?Signal:Paint,B1(0,.89f+.11f*j,-1.71f+.276f*j),Z+Y*.32f,.34f+.058f*j,.186f,12);
            B1Shell(Paint,B1(0,1.47f,.39f),1.61f,1.48f,1.5f);
            Vector3 throat=B1(0,1.51f,.84f),d=(Z+.54f*Y).normalized;
            Group(Look,throat);
            Band(Paint,throat,throat+d*.92f,.32f,.79f,26);
            Band(Frame,throat,throat+d*.92f,.29f,.778f,26,inside:true);
            Ring(Trim,throat+d*.92f,d,.792f,.065f,26);
            Disc(Signal,throat+d*.48f,d,.474f,.089f,26);
            Disc(Frame,throat+d*.54f,d,.337f,.11f,18);
            Band(Trim,throat+d*.59f,throat+d*.983f,.12f,0,12);
            EndGroup();
            foreach(int s in Sides)
            {
                Group(Look);
                B1Eye(B1(.64f*s,1.95f,.77f),Z+Y*.3f+X*s*.58f,.274f);
                Arch(Steel,B1(.38f*s,2.08f,.34f),B1(.41f*s,2.9f,.52f),B1(1.02f*s,2.98f,.67f),.074f,true);
                EndGroup();
                for(int i=-1;i<=1;i++)
                {
                    var knee=B1(1.07f*s,.86f,i*.91f-.12f);
                    B1Strut(Frame,B1(.34f*s,1.1f,i*.39f),knee,.158f,.149f);
                    B1Joint(knee,X*s,.114f);
                    Band(Trim,knee,B1(1.28f*s,.012f,i*1.26f-.21f),.093f,0,7);
                }
            }
            foreach(int s in Sides)
            {
                var p=B1(.51f*s,1.69f,.29f);
                Section(p,s*3);
                for(int j=0;j<2;j++)
                {
                    var end=B1((2.13f-.74f*j)*s,2.48f-.82f*j,-1.18f-1.17f*j);
                    var axis=(end-p).normalized;
                    var side=Vector3.Cross(Y,axis).normalized*s;
                    var midpoint=(end+p)*.5f;
                    var q=Quaternion.LookRotation(axis);
                    B1Shell(Paint,midpoint,1.03f,.24f,(end-p).magnitude,q.eulerAngles.x,q.eulerAngles.y);
                    Arch(Trim,p,midpoint+side*.964f,end,.066f);
                    Arch(Frame,p,midpoint-side*.966f,end,.069f);
                    B1Strut(Signal,p+Y*.09f,end+Y*.045f,.054f,.07f);
                    for(int m=-1;m<=1;m++)
                        B1Strut(Steel,midpoint+axis*(m*.33f)+Y*.11f,midpoint+axis*(.24f+m*.33f)+side*.45f,.061f,.052f);
                }
            }
        }

        void CraneCrab()
        {
            B1Shell(Frame,B1(0,.85f,-.27f),2.31f,.93f,1.75f);
            B1Shell(Paint,B1(0,1.22f,-.37f),2.38f,1.02f,1.77f);
            for(int j=-2;j<=2;j++) Box(Trim,j*.18f,1.735f-.022f*j*j,-.46f,.105f,.096f,.62f);
            foreach(int s in Sides)
            {
                for(int j=0;j<3;j++)
                {
                    var a=B1(.72f*s,.84f,.21f-j*.44f);
                    var knee=B1((1.88f-j*.21f)*s,.98f,.37f-.81f*j);
                    var toe=B1((2.32f-j*.27f)*s,.012f,.53f-j*1.17f);
                    Group(Feet*s*(j==1?-1:1));
                    B1Strut(Paint,a,knee,.238f,.289f);
                    B1Joint(knee,Z,.157f);
                    Band(Steel,knee,toe,.17f,.015f,8);
                    EndGroup();
                }
                Group(Look,B1(0,1.19f,.39f));
                B1Piston(B1(.44f*s,1.13f,.27f),B1(.54f*s,1.82f,.65f),.124f);
                B1Eye(B1(.54f*s,1.82f,.65f),Z+Y*.21f,.186f);
                EndGroup();
                B1Strut(Frame,B1(.62f*s,.78f,.23f),B1(1.73f*s,1.07f,.75f),.419f,.37f);
                B1Joint(B1(1.73f*s,1.07f,.75f),X*s,.231f);
                B1Piston(B1(1.73f*s,1.07f,.75f),B1(1.49f*s,1.58f,1.28f),.186f);
                B1Shell(Paint,B1(1.46f*s,1.62f,1.34f),1.13f,.674f,.82f);
                Arch(Trim,B1(1.83f*s,1.58f,1.37f),B1(2.49f*s,1.71f,2.38f),B1(.93f*s,1.74f,2.61f),.28f,true);
                B1Joint(B1(1.24f*s,1.76f,1.35f),Y,.23f);
            }
            foreach(int s in Sides)
            {
                var root=B1(1.24f*s,1.6f,1.35f);
                Section(root,7*s);
                Arch(Steel,root,B1(.55f*s,1.64f,1.96f),B1(.88f*s,1.77f,2.49f),.261f,true);
                Band(Trim,B1(.91f*s,1.65f,1.98f),B1(1.37f*s,1.65f,2.01f),.085f,0,6);
            }
        }

        void TripHammer()
        {
            // Reverse knee linkages hold a vertical piston through the open centre.
            foreach(int s in Sides)
            {
                var ankle=B1(1.07f*s,.4f,-.46f);
                var knee=B1(1.17f*s,1.42f,-1.26f);
                var hip=B1(.83f*s,2.03f,-.18f);
                Group(Feet*s);
                Box(Frame,ankle.x,.206f,-.18f,.77f,.412f,1.57f);
                for(int j=-1;j<=1;j++) Box(Trim,ankle.x+j*.241f,.16f,.62f,.204f,.31f,.44f,8);
                B1Strut(Paint,ankle,knee,.513f,.42f);
                B1Piston(ankle+X*.151f*s+Z*.42f,knee+Z*.42f,.144f);
                B1Joint(knee,X*s,.35f);
                B1Strut(Frame,knee,hip,.542f,.62f);
                B1Joint(hip,X*s,.506f);
                EndGroup();
                Box(Paint,1.11f*s,2.99f,.12f,.46f,1.77f,.68f);
                Box(Frame,1.11f*s,3.39f,.45f,.306f,.661f,.09f);
                for(int j=0;j<3;j++)
                    Box(Signal,1.11f*s,3.17f+j*.2f,.505f,.22f,.092f,.05f);
                B1Piston(B1(1.11f*s,3.46f,.31f),B1(.49f*s,3.36f,1.09f),.19f);
            }
            B1Shell(Frame,B1(0,2.21f,-.27f),1.93f,1.39f,1.4f);
            Group(Look,B1(0,2.64f,-.16f));
            B1Shell(Paint,B1(0,2.64f,-.16f),1.64f,.97f,1.21f,16);
            B1Eye(B1(0,2.64f,.414f),Z,.408f);
            EndGroup();
            Box(Trim,0,3.74f,.32f,2.78f,.36f,.68f);
            Box(Frame,0,3.59f,.99f,1.41f,.39f,1.19f);
            Disc(Paint,B1(0,3.68f,1.17f),Y,.64f,.61f,10);
            Section(B1(0,3.46f,1.17f),4);
            Disc(Steel,B1(0,2.89f,1.17f),Y,.341f,2.48f,18);
            Disc(Frame,B1(0,4.18f,1.17f),Y,.443f,.188f,10);
            Disc(Trim,B1(0,2.04f,1.17f),Y,.493f,.264f,10);
            Box(Paint,0,1.49f,1.17f,2.31f,.866f,1.28f);
            Box(Frame,0,1.056f,1.17f,2.376f,.3f,1.34f);
            Box(Signal,0,1.228f,1.818f,2.01f,.092f,.039f);
            for(int j=-3;j<=3;j++) Box(Steel,.285f*j,.871f,1.17f,.227f,.131f,1.17f);
        }

        void HoistSpider()
        {
            var hub=B1(0,1.47f,-.24f);
            B1Shell(Frame,hub,1.93f,1.39f,2.06f);
            B1Shell(Paint,B1(0,1.77f,-.68f),1.88f,1.66f,1.82f);
            Disc(Signal,hub+Y*1.02f-Z*.43f,Y,.663f,.458f,20);
            Ring(Trim,hub+Y*1.23f-Z*.43f,Y,.624f,.107f,22);
            for(int i=0;i<10;i++)
            {
                var rot=Quaternion.Euler(0,36*i,0);
                Plate(Frame,hub+Y*.87f-Z*.43f+rot*Z*.681f,B1(.182f,.577f,.092f),.18f,rot);
            }
            foreach(int s in Sides)
            {
                for(int j=0;j<4;j++)
                {
                    float arc=(j-1.5f)*.49f;
                    var dir=B1(Mathf.Cos(arc)*s,0,Mathf.Sin(arc));
                    var knee=hub+dir*1.86f+Y*(.45f+.32f*Mathf.Cos(arc*3));
                    var foot=hub+dir*2.62f-Y*1.46f;
                    Group(Feet*s*(j%2==0?1:-1));
                    B1Piston(hub+dir*.59f,knee,.135f);
                    B1Strut(Frame,hub+dir*.53f-Y*.27f,knee-Y*.25f,.169f,.189f);
                    B1Joint(knee,Vector3.Cross(dir,Y),.205f);
                    var bend=Vector3.Lerp(knee,foot,.45f)+dir*.18f;
                    B1Strut(Paint,knee,bend,.388f,.31f);
                    Band(Steel,bend,foot,.167f,.029f,9);
                    Disc(Trim,bend,foot-bend,.242f,.154f,10);
                    EndGroup();
                }
                Group(Look,hub);
                for(int k=0;k<2;k++) B1Eye(B1((.188f+k*.31f)*s,1.68f-k*.14f,.74f-.113f*k),Z+X*(s*.22f),.189f-k*.043f);
                Band(Trim,B1(.34f*s,1.36f,.69f),B1(.26f*s,.89f,1.34f),.135f,0,8);
                EndGroup();
                var head=B1(.81f*s,2.97f,.69f);
                B1Strut(Paint,B1(.62f*s,1.64f,.27f),head,.328f,.44f);
                B1Joint(head,X*s,.27f);
            }
            foreach(int s in Sides)
            {
                var head=B1(.81f*s,2.97f,.69f);
                Section(head,2*s);
                var end=B1(1.29f*s,2.84f,2.34f);
                B1Strut(Trim,head,end,.363f,.322f);
                B1Strut(Frame,head+Y*.28f,end+Y*.28f,.122f,.126f);
                for(int k=0;k<5;k++)
                    B1Strut(Steel,Vector3.Lerp(head,end,k*.2f),Vector3.Lerp(head,end,(k+1)*.2f)+Y*.28f,.081f,.089f);
                B1Joint(end,X*s,.247f);
                var claw=end-Y*.96f;
                foreach(int cable in Sides) B1Strut(Frame,end+X*cable*.105f,claw+X*cable*.105f,.07f,.068f);
                Disc(Paint,claw,Y,.292f,.38f,10);
                Disc(Signal,claw-Y*.133f,Y,.305f,.074f,10);
                foreach(int tine in Sides)
                {
                    var tip=claw+B1(.48f*tine,-.47f,0);
                    B1Strut(Trim,claw,tip,.166f,.209f);
                    Band(Steel,tip,claw+B1(.09f*tine,-.94f,.16f),.144f,0,8);
                }
            }
        }
    }
}
