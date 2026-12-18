using UnityEngine;

namespace NightShift
{
    internal sealed partial class FactorySculpt
    {
        // Machinery in model space. Bake the roof, spindle and heat shield separately
        // only where they move independently. No per-fastener draw calls.
        static Part loaderRoof, loaderLines;
        internal static void RetrofitLoader(Transform roof,Transform mast)
        {
            if(loaderRoof==null)
            {
                var kit=new FactorySculpt {buildingId=37};
                // Dry-sump compressor with two filter cans and a slatted heat exchanger.
                kit.Box(Frame,0,2.39f,.19f,1.52f,.105f,.74f);
                kit.Box(Trim,0,2.461f,.21f,1.35f,.1f,.66f);
                kit.Box(Tyre,0,2.515f,.21f,1.11f,.066f,.55f);
                for(int j=-5;j<=5;j++)
                    kit.Box(Steel,j*.092f,2.563f,.21f,.043f,.077f,.494f,0,0,21);
                foreach(int s in Sides)
                {
                    var p=B1(s*.762f,2.5f,.164f);
                    kit.Disc(Frame,p,Z,.121f,.81f,20);
                    foreach(int k in Sides)
                    {
                        kit.Disc(Steel,p+k*Z*.281f,Z,.137f,.051f,14);
                        kit.Disc(Trim,p+k*Z*.402f,Z,.086f,.062f,12);
                        kit.Disc(Frame,p+k*Z*.444f,Z,.062f,.034f,6);
                    }
                    kit.Arch(Tyre,p-Z*.397f,p-Z*.89f+Y*.105f,B1(.02f*s,2.394f,-.44f),.043f);
                    // Slotted side protection with a raised grab rail and turned end bosses.
                    kit.Box(Frame,s*1.062f,1.01f,-.28f,.156f,.38f,1.68f);
                    for(int j=0;j<5;j++)
                        kit.Box(Trim,s*1.148f,1.01f,.28f-j*.284f,.05f,.34f,.14f,28);
                    kit.Arch(Steel,B1(1.09f*s,1.06f,-.86f),B1(1.42f*s,1.9f,-.39f),B1(1.08f*s,1.13f,.35f),.043f);
                }
                loaderRoof=kit.Bake(37,"Compressor and crash rails");
                foreach(int s in Sides)
                {
                    // Outer lift cylinder and the loop returning to its own fixed manifold.
                    var p=B1(s*1.087f,1.67f,.17f);
                    kit.Disc(Frame,p,Y,.109f,1.27f);
                    kit.Disc(Steel,p+Y*.728f,Y,.069f,.25f);
                    for(int j=0;j<4;j++)kit.Disc(Trim,p+Y*(j*.328f-.47f),Y,.123f,.049f,12);
                    kit.Arch(Tyre,p+Y*.83f,p+Y*1.31f+X*s*.22f,p+Y*.32f+X*s*.207f,.054f);
                    kit.Disc(Steel,p+X*s*.207f+Y*.28f,Y,.081f,.14f,6);
                    kit.Box(Frame,p.x+s*.068f,p.y+.18f,p.z,.365f,.113f,.19f);
                }
                // Protective chevron bar on the fixed mast. A hood shades each inset work lamp.
                kit.Box(Frame,0,2.47f,.448f,1.65f,.237f,.072f);
                foreach(int s in Sides)
                {
                    for(int j=0;j<4;j++)
                        kit.Box(Trim,s*(.083f+j*.138f),2.47f,.491f,.093f,.169f,.036f,0,0,s*29);
                    kit.Box(Tyre,s*.695f,2.47f,.49f,.295f,.21f,.115f);
                    kit.Box(Steel,s*.695f,2.579f,.548f,.304f,.043f,.194f);
                    for(int k=-1;k<=1;k++)
                        kit.Disc(Signal,B1(s*.695f+k*.078f,2.47f,.561f),Z,.036f,.044f,10);
                }
                loaderLines=kit.Bake(37,"Lift hydraulics");
            }
            loaderRoof.Place(roof,"Filter deck",1);
            loaderLines.Place(mast,"Servo manifold",1);
        }

        // Overlapping shell plates follow the torso, with the rivets facing the tactical camera.
        void OperatorCowl()
        {
            foreach(int s in Sides)
            {
                var c=B1(s*.345f,1.46f,-.012f);
                B1Shell(Frame,c,.342f,.324f,.503f,0,0,-s*16);
                for(int j=0;j<3;j++)
                {
                    float x=s*(.318f+j*.061f),y=1.604f-j*.044f;
                    Box(j==0?Trim:Paint,x,y,-.018f,.166f,.071f,.468f-j*.031f,0,0,-s*27);
                    foreach(int k in Sides) Disc(Steel,B1(x,y+.044f,k*.156f-.02f),Y,.019f,.02f,6);
                }
                Arch(Tyre,B1(.23f*s,1.43f,-.199f),B1(.43f*s,1.68f,-.341f),B1(.165f*s,1.501f,-.345f),.031f);
                Disc(Frame,B1(.244f*s,1.745f,-.034f),X,.124f,.087f,16);
                Disc(Trim,B1(.291f*s,1.745f,-.034f),X,.096f,.045f,12);
                Disc(Tyre,B1(.319f*s,1.745f,-.034f),X,.061f,.024f,8);
            }
            // Reinforced crown, safety stripe and a protected inspection light.
            Arch(Trim,B1(0,1.78f,-.244f),B1(0,2.229f,-.05f),B1(0,1.83f,.252f),.037f);
            Box(Frame,0,1.854f,.239f,.264f,.094f,.118f);
            for(int j=-1;j<=1;j++)Disc(Signal,B1(.072f*j,1.853f,.304f),Z,.03f,.027f,10);
        }

        // Turned clutch with eight curved impeller blades, a recessed seal and a bolted rim.
        // The top assembly is part of the combat rig; only the stamped cover can tear off.
        void Clutch(Vector3 seat,float r)
        {
            Disc(Frame,seat-Y*r*.12f,Y,r,r*.59f,20);
            Disc(Tyre,seat+Y*r*.17f,Y,r*.91f,r*.08f,20);
            Ring(Steel,seat+Y*r*.22f,Y,r*.91f,r*.071f,20);
            Disc(Signal,seat+Y*r*.219f,Y,r*.76f,r*.044f,16);
            for(int j=0;j<8;j++)
            {
                var q=Quaternion.Euler(0,j*45,0);
                var d=q*Z;
                Disc(Trim,seat+(Y*.289f+d*.92f)*r,Y,r*.072f,r*.094f,6);
            }
            Group(1,seat);
            for(int j=0;j<8;j++)
            {
                var q=Quaternion.Euler(0,j*45,0);
                Plate(Frame,seat+(Y*.277f+q*Z*.51f)*r,B1(.14f,.11f,.53f)*r,.16f,q*Quaternion.Euler(5,26,9));
            }
            Disc(Steel,seat+Y*r*.30f,Y,r*.346f,r*.134f,12);
            Disc(Frame,seat+Y*r*.40f,Y,r*.19f,r*.126f,6);
            EndGroup();
        }

        void ClutchCover(Vector3 seat,float r)
        {
            Group(11,seat);
            foreach(int s in Sides)
            {
                var q=Quaternion.Euler(0,0,-s*13);
                Plate(Paint,seat+(Y*.558f+X*s*.48f)*r,B1(.882f,.17f,1.61f)*r,.24f,q);
                Plate(Trim,seat+(Y*.726f+X*s*.24f)*r,B1(.117f,.102f,1.32f)*r,.12f,q);
                for(int j=-1;j<=1;j++)
                    Plate(Frame,seat+(Y*.62f+X*s*.562f+Z*j*.34f)*r,B1(.426f,.095f,.149f)*r,.13f,q*Quaternion.Euler(0,26*s,0));
            }
            EndGroup();
        }

        void OxFoundry()
        {
            var spine=B1(0,2.76f,.086f);
            Clutch(spine,.585f);
            ClutchCover(spine,.585f);
            foreach(int s in Sides)
            {
                var shoulder=B1(.81f*s,2.065f,.353f);
                B1Shell(Frame,shoulder,.635f,.642f,1.41f,14);
                for(int k=0;k<4;k++)
                {
                    var hinge=shoulder+Z*(.511f-.308f*k)+Y*(.249f+.078f*k);
                    Plate(k==0?Trim:Paint,hinge,B1(.719f,.177f,.438f),.23f,Quaternion.Euler(23,0,-26*s));
                    Disc(Steel,hinge+X*s*.233f+Y*.019f,Y,.049f,.045f,6);
                }
                Arch(Tyre,shoulder+X*s*.143f,shoulder+X*s*.82f-Z*.28f,B1(.584f*s,2.256f,-.864f),.082f);
                B1Piston(B1(.457f*s,1.91f,-1.18f),B1(.956f*s,2.21f,-.207f),.09f);
                // Articulated foot struts and retaining rings, baked into the existing diagonal pair.
                foreach(int k in Sides)
                {
                    Group(Feet*s*k);
                    var a=B1(s*.91f,k>0?1.81f:1.54f,k*.89f-.21f);
                    Ring(Tyre,a+X*s*.18f,X,.295f,.042f,18);
                    for(int j=0;j<6;j++)
                        Disc(Steel,a+X*s*.194f+Quaternion.Euler(j*60,0,0)*Y*.29f,X,.043f,.082f,6);
                    EndGroup();
                }
            }
        }
        void OxFace()
        {
            // Hinged brow, chromed tension cables, and split steel shoes on the outer horns.
            for(int j=-2;j<=2;j++)Box(Frame,j*.125f,1.884f,1.839f,.077f,.348f,.087f,-28);
            foreach(int s in Sides)
            {
                var hub=B1(.848f*s,1.89f,1.3f);
                Ring(Frame,hub,X,.31f,.064f,24);
                for(int j=0;j<5;j++)
                {
                    float t=.055f+j*.058f;
                    Vector3 a=B1(.79f*s,1.89f,1.3f),b=B1(2.47f*s,1.25f,1.5f),c=B1(1.94f*s,2.66f,2.31f);
                    var m=Vector3.Lerp(a,b,t);var n=Vector3.Lerp(b,c,t);
                    Disc(j==2?Signal:Steel,Vector3.Lerp(m,n,t),n-m,.32f*(1-t),.071f,18);
                }
                B1Vane(Steel,hub+Y*.28f,B1(1.34f*s,2.28f,1.47f),hub+Z*.33f,Y,.094f);
                Arch(Frame,hub-Y*.22f,hub-Z*.54f-Y*.81f,B1(.433f*s,1.26f,1.458f),.055f);
            }
        }
    }
}
