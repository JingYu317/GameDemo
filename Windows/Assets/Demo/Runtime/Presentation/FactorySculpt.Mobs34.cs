using UnityEngine;

namespace NightShift
{
    internal sealed partial class FactorySculpt
    {
        private void MobGuard(int id)
        {
            switch(id)
            {
                case 34: RiotBiped(); break;
                case 35: TankPorter(); break;
                case 36: AirMedic(); break;
            }
        }

        void RiotBiped()
        {
            // A triangular stance, heel servos and the peephole remain visible from above.
            Plate(Frame,Bp(0,1.08f,-.22f),Bp(.89f,.78f,.56f),.26f,Quaternion.identity);
            Carapace(Paint,Bp(0,1.59f,-.083f),.39f,.34f,.38f,n:12);
            Box(Frame,0,1.61f,.224f,.66f,.216f,.15f);
            Box(Signal,0,1.64f,.308f,.46f,.095f,.061f);
            foreach(int s in Sides)
            {
                float x=.36f*s,step=.108f*s;
                Group(Feet*(s));
                Box(Frame,x,.12f,-.20f+step,.42f,.24f,.68f);
                Box(Steel,x,.215f,-.003f+step,.43f,.125f,.29f,12);
                var knee=Bp(x,.54f,-.18f+step);
                PistonLink(Bp(.27f*s,.91f,-.21f),knee,.148f);
                Disc(Trim,knee,X,.148f,.34f,8);
                Band(Steel,knee,Bp(x,.19f,-.35f+step),.128f,.09f,8);
                EndGroup();
                Box(Paint,.485f*s,1.29f,-.23f,.317f,.44f,.56f,12);
                Disc(Frame,Bp(.35f*s,1.04f,.133f),Z,.137f,.66f,8);
            }
            Disc(Trim,Bp(0,1.31f,.36f),Y,.155f,.38f,10);
            Section(Bp(0,1.04f,.46f),7);
            Box(Frame,0,.956f,.50f,1.73f,1.23f,.18f);
            Box(Trim,0,.411f,.60f,1.72f,.125f,.15f);
            foreach(int s in Sides)
            {
                Box(Paint,.53f*s,1.02f,.587f,.74f,1.27f,.17f,0,11*s);
                for(int k=-1;k<=1;k++)
                {
                    Box(Steel,.55f*s,.84f+.172f*k,.712f,.51f,.07f,.099f,0,11*s,16*s);
                    Disc(Frame,Bp(.79f*s,.84f+.172f*k,.695f),Z,.042f,.059f,6);
                }
                Box(Trim,.55f*s,1.627f,.59f,.72f,.12f,.22f,0,11*s);
                Box(Steel,.863f*s,.95f,.515f,.096f,1.34f,.23f);
                Box(Frame,.45f*s,1.344f,.693f,.40f,.189f,.064f,0,11*s);
                Box(Signal,.45f*s,1.344f,.727f,.305f,.078f,.036f,0,11*s);
                for(int i=0;i<2;i++)
                    Box(Trim,.425f*s,.735f+i*.205f,.71f,.512f,.084f,.092f,0,11*s,s*27);
            }
            Box(Frame,0,1.002f,.655f,.32f,1.11f,.22f);
            Box(Steel,0,1.10f,.784f,.119f,.82f,.076f);
        }

        void TankPorter()
        {
            // The bottles swing as one payload from a common fore/aft trunnion.
            Box(Frame,0,.836f,0,.458f,.63f,1.62f);
            Box(Paint,0,1.11f,.023f,.54f,.33f,1.78f);
            Optic(Bp(0,1.06f,.91f),Z+Y*.23f,.186f);
            for(int i=-1;i<=1;i++)
                Box(Steel,0,1.28f,.29f+i*.18f,.398f,.062f,.082f,8);
            foreach(int end in Sides)
            {
                var axle=Bp(0,.63f,end*.722f);
                Disc(Frame,axle,X,.142f,1.12f,8);
                foreach(int s in Sides)
                {
                    var knee=axle+Bp(s*.55f,-.147f,end*.14f);
                    var foot=Bp(.67f*s,.097f,.776f*end);
                    Group(Feet*(s*end));
                    Disc(Trim,knee,X,.172f,.25f,8);
                    Band(Steel,knee,foot,.126f,.076f,8);
                    Disc(Frame,foot,Y,.167f,.194f,8);
                    Band(Paint,knee,axle+X*(.38f*s),.112f,.122f,8);
                    EndGroup();
                }
            }
            Disc(Trim,Bp(0,1.41f,0),Z,.134f,.57f,10);
            Section(Bp(0,1.41f,0),3);
            Box(Frame,0,1.41f,0,1.53f,.143f,.289f);
            foreach(int s in Sides)
            {
                var tank=Bp(.633f*s,1.01f,0);
                Box(Trim,tank.x,1.32f,0,.125f,.273f,.178f);
                Disc(Paint,tank,Z,.316f,.956f,14);
                foreach(int end in Sides)
                {
                    Disc(Trim,tank+Z*(.294f*end),Z,.34f,.084f,12);
                    Disc(Frame,tank+Z*(.48f*end),Z,.263f,.102f,12);
                    Disc(Signal,tank+Z*(.538f*end),Z,.165f,.043f,10);
                }
                Arch(Steel,tank-Z*.50f,tank+Bp(0,.54f,-.94f),tank+Bp(0,.40f,0),.052f);
                Box(Signal,tank.x,1.32f,.182f,.16f,.046f,.104f);
            }
        }

        void AirMedic()
        {
            // The four ducts orbit an inertial centre pod. Its diagnostic mark stays upright.
            var hub=Y*.89f;
            Disc(Frame,hub,Y,.366f,.49f,16);
            Disc(Steel,hub+Y*.17f,Y,.41f,.114f,16);
            Disc(Paint,hub+Y*.27f,Y,.398f,.14f,16);
            Disc(Frame,hub+Y*.35f,Y,.333f,.067f,16);
            Box(Signal,0,1.284f,0,.167f,.093f,.562f);
            Box(Signal,0,1.284f,0,.561f,.089f,.167f);
            Ring(Signal,hub-Y*.18f,Y,.37f,.035f,16);
            Band(Steel,hub-Y*.244f,hub-Y*.397f,.26f,.161f,12);
            Disc(Signal,hub-Y*.402f,Y,.154f,.077f,12);
            Section(hub,1);
            for(int i=0;i<4;i++)
            {
                var q=Quaternion.Euler(0,i*90+45,0);
                var p=hub+q*Z*.876f;
                Plate(Frame,hub+q*Z*.468f,Bp(.17f,.133f,.36f),.17f,q);
                Disc(Paint,p,Y,.36f,.139f,16);
                Disc(Frame,p,Y,.31f,.162f,16);
                Ring(Steel,p+Y*.086f,Y,.329f,.051f,16);
                Disc(Signal,p+Y*.093f,Y,.086f,.083f,8);
                for(int k=0;k<3;k++)
                {
                    var blade=q*Quaternion.Euler(0,k*120,0);
                    var m=p+Y*.101f;
                    Vane(Steel,m+blade*Z*.051f,m+blade*Bp(.08f,0,.264f),
                        m+blade*Bp(-.098f,0,.21f),.033f);
                }
            }
        }
    }
}
