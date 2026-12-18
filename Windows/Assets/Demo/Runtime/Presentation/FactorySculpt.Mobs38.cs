using UnityEngine;

namespace NightShift
{
    internal sealed partial class FactorySculpt
    {
        void MobFerals(int id)
        {
            switch(id)
            {
                case 38: ArcWeaver(); break;
                case 39: TetherJackal(); break;
                case 40: EmberCentipede(); break;
            }
        }

        // Eight recurved legs surround the high-voltage abdomen. The twin electrodes
        // turn on the same central bearing as the cross-arc attack winds up.
        void ArcWeaver()
        {
            var rear = new Vector3(0,.51f,-.265f);
            var face = new Vector3(0,.46f,.355f);
            LateShell(Frame,rear,.409f,.341f,.502f,14);
            LateShell(Paint,rear+Y*.071f,.405f,.318f,.48f,14);
            LateShell(Frame,face,.336f,.259f,.321f,12);
            LateShell(Paint,face+Y*.105f,.336f,.204f,.303f,12);
            foreach(int sign in Sides)
            {
                var side=X*sign;
                for(int j=0; j<4; j++)
                {
                    float sweep=(j-1.5f)/1.5f;
                    float outwards=1-.28f*sweep*sweep;
                    var hip=side*.222f+Z*(sweep*.335f)+Y*.444f;
                    var knee=Y*(.701f+.128f*sweep*sweep)+side*(.74f*outwards)+Z*(sweep*.739f);
                    var foot=side*(1.063f*outwards)+Z*(sweep*.941f)+Y*.034f;
                    Group(Feet*(sign*(j%2==0?1:-1)));
                    Band(Frame,hip,knee,.091f,.073f,8);
                    LateShell(Trim,knee,.105f,.102f,.097f,8);
                    var midway=Vector3.Lerp(knee,foot,.52f);
                    Band(Paint,knee,midway,.081f,.067f,8);
                    Band(Steel,midway,foot,.071f,.034f,8);
                    Band(Frame,foot,foot-Y*.033f,.043f,0,6);
                    Band(Signal,knee+side*.087f,knee+side*.119f,.048f,.018f,8);
                    EndGroup();
                }
                var lens=face+side*.132f+Z*.255f+Y*.059f;
                LateShell(Signal,lens,.084f,.082f,.067f,10);
                LateShell(Signal,face+side*.252f+Z*.184f+Y*.107f,.044f,.044f,.045f,8);
                Arch(Steel,face+side*.183f+Z*.16f,face+side*.337f+Z*.48f,
                    face+side*.095f+Z*.417f-Y*.174f,.078f,true);
            }
            Disc(Frame,rear+Y*.285f,Y,.339f,.102f,12);
            Ring(Signal,rear+Y*.333f,Y,.281f,.033f,16);
            Section(rear+Y*.328f,1);
            Box(Steel,0,.877f,-.265f,.689f,.105f,.193f);
            foreach(int sign in Sides)
            {
                var a=rear+Y*.434f+X*(sign*.25f);
                Disc(Frame,a+Y*.106f,Y,.072f,.302f,8);
                for(int j=0;j<3;j++)
                    Disc(j==1 ? Signal : Trim,a+Y*(j*.086f),Y,.131f,.051f,10);
                LateShell(Signal,a+Y*.284f,.094f,.106f,.094f,10);
            }
        }

        // Crouched front suspension, trailing hocks, swept ears and a braided cable tail.
        // The front canines travel with the lower jaw instead of following the skull.
        void TetherJackal()
        {
            var shoulder=new Vector3(0,.612f,.24f);
            var rump=new Vector3(0,.565f,-.432f);
            LateShell(Frame,Y*.555f-Z*.08f,.241f,.241f,.568f,14);
            LateShell(Paint,shoulder,.33f,.334f,.347f,14);
            LateShell(Paint,rump,.278f,.26f,.29f,12);
            for(int i=0;i<3;i++)
                Disc(i==1 ? Signal : Steel,new Vector3(0,.57f,-.243f+.079f*i),Z,.244f,.05f,12);
            var head=shoulder+Z*.352f+Y*.202f;
            Band(Trim,shoulder,head,.278f,.213f,12);
            LateShell(Frame,head,.284f,.259f,.309f,14);
            LateShell(Paint,head+Y*.086f,.261f,.196f,.318f,12);
            LateShell(Paint,head+Z*.238f-Y*.039f,.2f,.13f,.236f,12);
            LateShell(Tyre,head+Z*.436f-Y*.031f,.137f,.082f,.091f,10);
            foreach(int sign in Sides)
            {
                var l=X*sign;
                var ear=head+l*.143f+Y*.11f-Z*.112f;
                LateFin(Paint,Trim,ear,ear+Y*.383f+l*.193f-Z*.186f,X,.121f,.092f);
                LateFin(Signal,Frame,ear+Z*.06f,ear+Y*.292f+l*.117f-Z*.06f,X,.074f,.051f);
                Box(Signal,head.x+.177f*sign,.881f,.797f,.189f,.069f,.072f,0,27*sign,20*sign);
                LateFin(Steel,Paint,head+l*.168f,head+l*.401f-Y*.042f-Z*.285f,Y,.131f,.074f);
                foreach(int fore in Sides)
                {
                    bool front=fore>0;
                    var hip=(front?shoulder:rump)+l*.244f;
                    var joint=hip+l*.045f-Y*.24f-Z*(front?.086f:-.118f);
                    var ankle=new Vector3(sign*.315f,.166f,front?.386f+sign*.095f:-.582f+sign*.093f);
                    Group(Feet*(sign*fore));
                    Band(Frame,hip,joint,.121f,.097f,8);
                    Disc(Paint,hip,X,.183f,.168f,10);
                    Disc(Trim,hip+l*.094f,X,.079f,.047f,8);
                    Band(Steel,joint,ankle,.093f,.068f,8);
                    LateShell(Frame,joint,.116f,.11f,.109f,8);
                    Box(Frame,ankle.x,.087f,ankle.z+.072f,.202f,.171f,.322f);
                    Box(Trim,ankle.x,.079f,ankle.z+.217f,.165f,.087f,.068f);
                    EndGroup();
                }
            }
            var tip=new Vector3(-.207f,1.127f,-.932f);
            Arch(Tyre,rump-Z*.167f,new Vector3(.193f,.58f,-1.326f),tip,.063f);
            Arch(Trim,rump-Z*.208f+X*.042f,new Vector3(.234f,.61f,-1.355f),tip+X*.042f,.027f);
            Disc(Steel,tip,Y,.085f,.125f,8);
            LateShell(Signal,tip+Y*.078f,.072f,.081f,.073f,8);
            var hinge=head-Y*.113f;
            Section(hinge,2);
            LateShell(Frame,hinge+Z*.194f-Y*.112f,.181f,.078f,.258f,10,8);
            LateShell(Signal,hinge+Z*.223f-Y*.058f,.12f,.045f,.169f,10,8);
            foreach(int s in Sides)
            {
                var a=hinge+X*(s*.128f)+Z*.331f-Y*.131f;
                Band(Steel,a,a+Y*.169f+Z*.028f,.054f,0,6);
            }
        }

        // Low, bowed train of kiln segments, with hot seams visible from overhead.
        // Each segment has its own pair of exhaust fins and hooked walking legs.
        void EmberCentipede()
        {
            Vector3 prior=default;
            for(int j=0;j<5;j++)
            {
                float r=.278f+.046f*Mathf.Sin(j*.837f)-.019f*j;
                var center=new Vector3(.091f*Mathf.Sin(j*1.368f),.293f+.044f*Mathf.Sin(j*.795f),.368f-j*.282f);
                if(j>0) Band(Signal,center,prior,r*.987f,r*1.031f,12);
                prior=center;
                LateShell(Frame,center,r*1.21f,r*1.057f,.134f,12);
                LateShell(Paint,center+Y*.049f,r*1.141f,r*.968f,.127f,12);
                LateFin(Trim,Signal,center+Y*r*.719f,center+Y*r*1.749f-Z*.122f,X,r*.293f,.062f);
                foreach(int s in Sides)
                {
                    var side=X*s;
                    var basePt=center+side*(r*.77f);
                    var knee=center+side*(r*1.83f)+Y*.026f-Z*.074f;
                    var claw=new Vector3(center.x+s*(r*1.993f),.029f,center.z+.073f);
                    Group(Feet*(s*(j%2==0?1:-1)));
                    Band(Frame,basePt,knee,.08f,.066f,8);
                    LateShell(Trim,knee,.083f,.084f,.083f,8);
                    Band(Steel,knee,claw,.068f,.029f,8);
                    EndGroup();
                    LateFin(Paint,Signal,basePt+Y*.068f,
                        center+side*(r*1.68f)+Y*.246f-Z*.116f,Y,.092f,.063f);
                }
            }
            foreach(int s in Sides)
                LateFin(Frame,Trim,prior+X*(s*.124f),prior+X*(s*.367f)-Z*.377f+Y*.249f,X,.084f,.059f);
            var pivot=new Vector3(0,.321f,.453f);
            Section(pivot,7);
            var head=pivot+Z*.197f;
            LateShell(Frame,head,.376f,.271f,.235f,14);
            LateShell(Paint,head+Y*.091f,.339f,.233f,.224f,12);
            Disc(Signal,head+Z*.207f,Z,.149f,.097f,12);
            Ring(Trim,head+Z*.259f,Z,.152f,.032f,14);
            Disc(Frame,head+Z*.263f,Z,.081f,.021f,10);
            foreach(int s in Sides)
            {
                var p=head+X*(s*.229f);
                Arch(Steel,p,p+X*(s*.219f)+Z*.295f-Y*.116f,p-X*(s*.046f)+Z*.477f,.089f,true);
                LateShell(Signal,p+Z*.137f+Y*.161f,.078f,.065f,.085f,10);
                LateFin(Trim,Signal,p+Y*.138f,p+X*(s*.225f)+Y*.491f-Z*.187f,X,.069f,.067f);
            }
        }
    }
}
