using UnityEngine;

namespace NightShift
{
    internal sealed partial class FactorySculpt
    {
        private void MobFront(int id)
        {
            if(id==31) PursuitFang();
            else if(id==32) SprintWheel();
            else if(id==33) SentinelTripod();
        }

        // A flat triangular shield above six hooked feet. The paired lower
        // mandibles pivot together so the pale fangs read against dark concrete.
        void PursuitFang()
        {
            Clutch(B1(0,.795f,-.126f),.342f);
            ClutchCover(B1(0,.795f,-.126f),.342f);
            B1Shell(Frame,B1(0,.355f,-.07f),1.02f,.481f,1.19f);
            B1Shell(Paint,B1(0,.531f,-.097f),1.153f,.486f,1.261f,8,180);
            B1Vane(Trim,B1(-.268f,.723f,.262f),B1(.268f,.723f,.262f),B1(0,.701f,-.579f),Y,.093f);
            foreach(int s in Sides)
            {
                for(int i=-1;i<=1;i++)
                {
                    var hip=B1(s*.34f,.423f,i*.267f-.055f);
                    var knee=B1(s*(.86f-.084f*Mathf.Abs(i)),.519f,i*.491f-.153f);
                    var foot=B1(s*(1.031f-.134f*Mathf.Abs(i)),.012f,i*.756f-.126f);
                    Group(Feet*(s*(i==0?-1:1)));
                    B1Strut(Frame,hip,knee,.15f,.15f);
                    Disc(Paint,knee,Y,.127f,.217f,8);
                    Band(Steel,knee,foot,.107f,0,7);
                    EndGroup();
                }
                for(int j=0;j<3;j++)
                {
                    var cl=B1(.421f*s,.72f-j*.016f,.21f-j*.24f);
                    Plate(j==2?Trim:Paint,cl,B1(.298f,.073f,.254f),.23f,Quaternion.Euler(14,0,-32*s));
                    Disc(Frame,cl+Y*.042f,Y,.037f,.03f,6);
                }
                var plate=B1(s*.42f,.601f,-.054f);
                B1Vane(Paint,plate+Z*.44f,plate-Y*.12f+X*(s*.276f),plate-Z*.69f+Y*.086f,Y,.139f);
                Box(Signal,.222f*s,.536f,.485f,.286f,.114f,.104f,0,-15*s,24*s);
                Disc(Trim,B1(.435f*s,.355f,.326f),X,.145f,.176f,8);
            }
            Section(B1(0,.354f,.323f),2);
            foreach(int s in Sides)
            {
                var socket=B1(.385f*s,.334f,.346f);
                var jaw=B1(.472f*s,.281f,.735f);
                B1Strut(Paint,socket,jaw,.235f,.182f);
                B1Vane(Steel,jaw+X*s*.093f,jaw-X*s*.14f,B1(.093f*s,.47f,1.115f),Y,.098f);
                Band(Trim,jaw-Z*.106f,jaw-X*s*.267f+Z*.09f,.082f,0,7);
            }
        }

        // One central traction drum, twin forks and an open V-tail.
        void SprintWheel()
        {
            var axle=B1(0,.591f,.068f);
            foreach(int s in Sides)
            {
                var fork=axle+X*(s*.336f);
                B1Piston(fork+Z*.42f+Y*.131f,fork-Z*.54f+Y*.394f,.086f);
                Arch(Frame,fork+Z*.36f,fork+Y*.58f+X*.26f*s,fork-Z*.35f,.045f);
                B1Shell(Paint,fork+Z*.087f,.261f,.599f,1.27f,8);
                Disc(Frame,fork+X*s*.11f,X,.244f,.171f,12);
                Disc(Trim,fork+X*s*.203f,X,.178f,.048f,12);
                Disc(Signal,fork+X*s*.246f,X,.098f,.062f,10);
                B1Strut(Frame,fork+Y*.113f,B1(.32f*s,.964f,-.69f),.139f,.164f);
                B1Vane(Paint,B1(.242f*s,.836f,.032f),B1(.319f*s,.803f,-.771f),B1(.913f*s,1.25f,-.981f),Y,.139f);
                B1Vane(Trim,B1(.341f*s,.796f,-.716f),B1(.691f*s,1.024f,-.76f),B1(.937f*s,1.24f,-1.093f),Y,.052f);
                B1Strut(Signal,B1(.307f*s,.889f,.013f),B1(.899f*s,1.27f,-.97f),.067f,.058f);
            }
            B1Shell(Frame,B1(0,.739f,.734f),.721f,.358f,.506f,12);
            Box(Signal,0,.789f,.921f,.478f,.098f,.087f,11);
            B1Strut(Paint,B1(-.374f,.916f,-.724f),B1(.374f,.916f,-.724f),.241f,.173f);
            Section(axle,6);
            Disc(Tyre,axle,X,.538f,.414f,24);
            for(int i=0;i<16;i++)
            {
                var turn=Quaternion.Euler(i*22.5f,0,0);
                Plate(i%4==0?Trim:Frame,axle+turn*Y*.546f,B1(.411f,.087f,.129f),.13f,
                    turn*Quaternion.Euler(0,7f,0));
            }
        }

        // Light-catching stepped iris canted toward the tactical camera.
        void SentinelTripod()
        {
            var hub=B1(0,.723f,0);
            for(int i=0;i<3;i++)
            {
                var dir=Quaternion.Euler(0,60+i*120,0)*Z;
                var knee=hub+dir*.677f-Y*.105f;
                var foot=dir*1.009f+Y*.087f;
                Group(Feet*(i==1?-1:1));
                B1Strut(Frame,hub,knee,.19f,.226f);
                B1Strut(Paint,knee,foot,.198f,.188f);
                Disc(Steel,knee,Vector3.Cross(dir,Y),.17f,.242f,10);
                Disc(Frame,foot,Y,.186f,.174f,8);
                Disc(Trim,foot+Y*.091f,Y,.138f,.041f,8);
                EndGroup();
            }
            Disc(Frame,hub,Y,.396f,.276f,12);
            Disc(Signal,hub+Y*.171f,Y,.327f,.086f,12);
            Section(hub+Y*.197f,7);
            var eye=B1(0,1.413f,.04f);
            var axis=(Z+.34f*Y).normalized;
            B1Shell(Paint,eye,1.277f,1.22f,1.326f,-19,0,0,.9f);
            Disc(Frame,eye+axis*.581f,axis,.578f,.32f,20);
            Ring(Trim,eye+axis*.748f,axis,.52f,.047f,22);
            Disc(Steel,eye+axis*.759f,axis,.449f,.075f,16);
            Disc(Tyre,eye+axis*.803f,axis,.379f,.061f,20);
            Disc(Signal,eye+axis*.836f,axis,.298f,.052f,20);
            Disc(Frame,eye+axis*.87f,axis,.129f,.044f,12);
            foreach(int s in Sides)
            {
                Disc(Frame,eye+X*s*.573f,X,.298f,.209f,12);
                Disc(Steel,eye+X*s*.68f,X,.219f,.069f,12);
                Disc(Paint,eye+X*s*.726f,X,.113f,.068f,8);
            }
            for(int i=-1;i<=1;i++)
                Box(Frame,i*.158f,2.008f-Mathf.Abs(i)*.019f,.057f,.094f,.071f,.52f,-12);
        }
    }
}
