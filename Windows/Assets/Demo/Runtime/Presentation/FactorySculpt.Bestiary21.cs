using UnityEngine;

namespace NightShift
{
    internal sealed partial class FactorySculpt
    {
        void LastBeasts(int id)
        {
            switch (id)
            {
                case 21: Hammerhead(); break;
                case 22: RoadCrusher(); break;
                case 23: ToxicBloom(); break;
                case 24: FrostPhoenix(); break;
                case 25: MagneticOrrery(); break;
                case 26: PumpTortoise(); break;
                case 27: RelayMoth(); break;
                case 28: GlacierRegent(); break;
                case 29: FurnaceDragon(); break;
                case 30: ClockworkSeraph(); break;
            }
        }

        // Ellipsoidal shells with true inverse-scale normals. Broad curved armour breaks
        // the outline at room distance while the facets and rim hardware read on the bench.
        void LateShell(int slot, Vector3 p, float w, float h, float d, int count = 18, float pitch = 0)
        {
            var rot = Quaternion.Euler(pitch,0,0);
            count=RoundSteps(count,Mathf.Max(w,d));
            int start = points.Count, rows = count/2;
            for (int j = 0; j <= rows; ++j)
            {
                float a = (j/(float)rows - .5f)*Mathf.PI;
                float y = Mathf.Sin(a), r = j==0 || j==rows ? 0 : Mathf.Cos(a);
                for (int k = 0; k < count; ++k)
                {
                    float t = Mathf.PI*2*k/count;
                    float x = r*Mathf.Sin(t), z = r*Mathf.Cos(t);
                    Point(p + rot*new Vector3(w*x,h*y,d*z),
                        rot*new Vector3(x/w,y/h,z/d).normalized, 0, (byte)(j<2 ? 75 : 0));
                    if (j==0) continue;
                    int i = start + (j-1)*count+k, l = start + (j-1)*count+(k+1)%count;
                    if (j>1) Tri(slot,i,l,l+count);
                    if (j<rows) Tri(slot,i,l+count,i+count);
                }
            }
        }

        // A folded asymmetric feather or armour scale with a raised keel and a sharpened tip.
        void LateFin(int slot, int bevel, Vector3 root, Vector3 tip, Vector3 flat, float width, float thick)
        {
            var axis = tip-root;
            var v = Vector3.Cross(axis,flat).normalized;
            var edge = Vector3.Cross(v,axis).normalized;
            var a = root+axis*.34f + edge*width;
            var b = root+axis*.54f - edge*width*.78f;
            var center = root+axis*.42f;
            foreach(int s in Sides)
            {
                var ridge = center + v*(thick*s);
                Face(slot,root,a,ridge);
                Face(bevel,a,tip,ridge);
                Face(slot,tip,b,ridge);
                Face(slot,b,root,ridge);
            }
            void Face(int m, Vector3 e, Vector3 f, Vector3 ridge)
            {
                var n = Vector3.Cross(f-e,ridge-e).normalized;
                bool reverse = Vector3.Dot(n,ridge-center)<0;
                if (reverse) n=-n;
                int k=points.Count;
                Point(e,n,105); Point(f,n,105); Point(ridge,n,35);
                Tri(m,k,reverse?k+2:k+1,reverse?k+1:k+2);
            }
        }

        void LateEye(Vector3 p, Vector3 sight, float r)
        {
            sight.Normalize();
            Disc(Frame,p,sight,r,r*.68f,18);
            Ring(Trim,p+sight*r*.29f,sight,r*.86f,r*.125f,18);
            Disc(Signal,p+sight*r*.37f,sight,r*.69f,r*.19f,20);
            Disc(Tyre,p+sight*r*.47f,sight,r*.28f,r*.05f,14);
        }

        void Hammerhead()
        {
            var keel = new Vector3(0,1.22f,-.14f);
            LateShell(Paint,keel,.78f,.74f,1.65f,22);
            LateShell(Steel,keel-Y*.27f,.71f,.52f,1.58f);
            LateFin(Paint,Trim,keel+Y*.34f+Z*.56f,keel+Y*1.96f-Z*.76f,Z,.56f,.16f);
            var head = new Vector3(0,1.42f,1.22f);
            Group(Look,head);
            LateShell(Frame,head,1.89f,.48f,.62f,22);
            LateShell(Paint,head+Y*.13f,2.07f,.44f,.66f,22);
            EndGroup();
            foreach (int s in Sides)
            {
                var l = X*s;
                var eye = head+l*1.83f+Y*.08f;
                Group(Look);
                LateShell(Frame,eye,.45f,.5f,.61f);
                LateEye(eye+Z*.52f+Y*.13f,Z+Y*.33f+l*.33f,.33f);
                EndGroup();
                LateFin(Frame,Trim,keel+l*.42f+Z*.45f,keel+l*2.25f-Z*.79f,Z,.49f,.18f);
                for(int i=0;i<3;i++)
                    Box(Frame,.725f*s,1.31f,.36f-i*.22f,.106f,.56f,.11f,-24);
            }
            Group(Look);
            for(int i=-3;i<=3;i++)
            {
                Vector3 tooth=head+X*(i*.188f)+Z*(.49f-i*i*.016f)-Y*.14f;
                Band(Steel,tooth,tooth-Y*.285f,.103f,0,6);
            }
            EndGroup();
            var hinge=keel-Z*1.17f;
            Section(hinge,7);
            Band(Frame,hinge,hinge-Z*1.05f,.42f,.18f,14);
            Ring(Trim,hinge-Z*.57f,Z,.295f,.072f);
            LateFin(Paint,Trim,hinge-Z*.51f,hinge-Z*1.55f+Y*1.21f,Y,.39f,.12f);
            LateFin(Paint,Steel,hinge-Z*.56f,hinge-Z*1.47f-Y*.85f,Y,.27f,.12f);
            Section(new Vector3(0,1.01f,.66f),2);
            LateShell(Frame,new Vector3(0,.87f,1.22f),.79f,.19f,.69f);
            LateShell(Signal,new Vector3(0,.968f,1.39f),.6f,.09f,.43f);
            for(int i=-2;i<=2;i++)
            {
                var t=new Vector3(i*.22f,.9f,1.82f-i*i*.027f);
                Band(Steel,t,t+Y*.21f,.085f,0,6);
            }
        }

        void RoadCrusher()
        {
            var spindle=Y*1.54f;
            Disc(Frame,spindle,X,.24f,3.86f);
            LateShell(Frame,spindle+Y*1.22f-Z*.35f,1.52f,.81f,.94f);
            LateShell(Paint,spindle+Y*1.54f-Z*.48f,1.63f,.72f,.94f);
            foreach(int s in Sides)
            {
                var l=X*s;
                var pivot=spindle+l*1.77f;
                Band(Paint,pivot,pivot+Y*1.62f-Z*.5f,.3f,.42f,8);
                Disc(Frame,pivot,X,.66f,.31f,12);
                Disc(Trim,pivot+l*.166f,X,.51f,.13f,12);
                Disc(Steel,pivot+l*.246f,X,.23f,.12f,6);
                Arch(Trim,pivot+Y*.5f,pivot+Y*1.38f+Z*.65f,spindle+Y*1.66f+l*1.17f,.109f);
                Group(Look,Y*3.09f+Z*.49f);
                Box(Frame,s*.62f,3.09f,.483f,1.15f,.45f,.28f,0,0,s*13);
                Box(Signal,s*.62f,3.09f,.638f,.84f,.187f,.061f,0,0,s*13);
                EndGroup();
                LateFin(Trim,Steel,pivot+Y*1.26f-Z*.46f,pivot+l*.61f+Y*2.52f-Z*.94f,X,.24f,.19f);
            }
            for(int i=-3;i<=3;i++)
                Box(Steel,i*.23f,2.75f,.63f,.135f,.28f,.18f,-12);
            Section(spindle,6);
            Disc(Tyre,spindle,X,1.24f,3.1f,28);
            foreach(int s in Sides)
            {
                var l=X*s;
                Disc(Paint,spindle+l*1.43f,X,1.39f,.15f,24);
                Disc(Frame,spindle+l*1.53f,X,1.14f,.092f,20);
                Ring(Trim,spindle+l*1.6f,X,.97f,.09f);
                for(int j=0;j<12;j++)
                {
                    var q=Quaternion.Euler(30*j,0,0);
                    Plate(j%3==0?Trim:Steel,spindle+l*.686f+q*Y*1.33f,
                        new Vector3(1.34f,.224f,.35f),.18f,q*Quaternion.Euler(0,16*s,0));
                    Disc(Signal,spindle+l*1.595f+q*Y*.8f,X,.102f,.08f,8);
                }
            }
        }

        void ToxicBloom()
        {
            var collar=Y*1.83f;
            Band(Paint,Y*.29f,collar,.73f,.48f,14);
            for (int i=0;i<7;i++)
            {
                var u=Quaternion.Euler(0,360f/7*i,0)*Z;
                var foot=u*1.52f+Y*.14f;
                Group(Feet*(i%2==0?1:-1));
                Arch(Frame,Y*.9f+u*.44f,Y*.87f+u*1.25f,foot,.162f);
                Disc(Paint,foot,Y,.275f,.28f,10);
                Disc(Signal,foot+Y*.11f,Y,.152f,.126f,10);
                EndGroup();
            }
            Group(Look,Y*1.27f);
            LateEye(Y*1.27f+Z*.61f,Z+Y*.19f,.474f);
            EndGroup();
            foreach(int s in Sides)
                Arch(Trim,Y*1.78f+X*.41f*s,Y*.84f+X*1.25f*s,Y*.26f+X*.58f*s,.08f);
            Section(collar,4);
            Disc(Frame,collar,Y,1.07f,.23f,20);
            var p=Y*2.17f;
            LateShell(Signal,p,2.04f,.35f,2.04f,24);
            LateShell(Paint,p+Y*.32f,2.16f,.89f,2.16f,28);
            Ring(Frame,p+Y*.17f,Y,2.108f,.087f,36);
            for(int i=0;i<12;i++)
            {
                var u=Quaternion.Euler(0,30*i,0)*Z;
                var peg=p+u*1.81f-Y*.14f;
                Disc(Frame,peg,Y,.156f,.238f,10);
                LateShell(Signal,peg-Y*.146f,.137f,.19f,.137f,10);
                var big=i%2==0;
                Vector3 vent=p+u*(big?1.31f:1.76f)+Y*(big?1.01f:.835f);
                var n=(Y+u*(big?.35f:.58f)).normalized;
                Disc(Trim,vent,n,big?.324f:.208f,.13f,14);
                Disc(Frame,vent+n*.067f,n,big?.264f:.161f,.062f,14);
                Disc(Signal,vent+n*.102f,n,big?.194f:.117f,.025f,12);
            }
            Disc(Frame,Y*3.35f,Y,.42f,.214f,12);
            LateShell(Signal,Y*3.49f,.34f,.282f,.34f);
        }

        void FrostPhoenix()
        {
            var chest=new Vector3(0,1.52f,.08f);
            LateShell(Frame,chest,.575f,.727f,1.074f,18,-21);
            LateShell(Paint,chest+Y*.116f,.56f,.691f,1.12f,20,-21);
            var face=chest+Z*.79f+Y*.62f;
            Group(Look,face);
            LateShell(Trim,face,.399f,.437f,.49f);
            LateFin(Frame,Signal,face+Z*.12f,face+Z*.96f-Y*.296f,X,.264f,.18f);
            LateFin(Signal,Trim,face+Y*.29f,face+Y*.96f-Z*.87f,Y,.185f,.091f);
            EndGroup();
            for(int i=-2;i<=2;i++)
            {
                var end=new Vector3(i*.58f,.34f+.098f*i*i,-2.34f+.194f*i*i);
                LateFin(i%2==0 ? Trim : Paint,Signal,chest-Z*.5f+X*(i*.145f),end,X,.214f,.112f);
            }
            foreach(int s in Sides)
            {
                var l=X*s;
                Group(Look);
                LateEye(face+l*.314f+Z*.205f,Z+l,.151f);
                EndGroup();
                var ankle=chest+l*.28f-Y*.9f;
                Band(Frame,chest+l*.25f,ankle,.182f,.09f,10);
                Arch(Steel,ankle,ankle+Z*.45f,ankle+Z*.51f-Y*.31f,.115f,true);
                var hinge=chest+l*.475f;
                Disc(Trim,hinge,X,.363f,.27f);
            }
            foreach(int s in Sides)
            {
                var l=X*s;
                var hinge=chest+l*.475f;
                Section(hinge,3*s);
                var wrist=hinge+l*1.069f+Y*.66f-Z*.19f;
                Band(Paint,hinge,wrist,.297f,.18f,10);
                Disc(Frame,wrist,Z,.219f,.32f);
                for(int j=0;j<6;j++)
                {
                    float t=j*.2f;
                    var a=Vector3.Lerp(wrist,hinge,t);
                    var b=chest+l*(2.53f-.14f*j)+Y*(1.827f-.405f*j)-Z*(.415f+.262f*j);
                    LateFin(j%2==0?Trim:Paint,Signal,a,b,Y,.254f,.111f);
                    LateFin(Steel,Trim,a+Z*.081f,Vector3.Lerp(a,b,.51f)+Z*.103f,Y,.154f,.098f);
                }
            }
        }

        void MagneticOrrery()
        {
            var p=Y*2.34f;
            LateShell(Tyre,p,.86f,.86f,.86f,24);
            Ring(Signal,p,Y,.88f,.061f);
            foreach(int s in Sides)
            {
                var polar=Y*s;
                Disc(Paint,p+polar*.575f,Y,.721f,.213f,12);
                Disc(Signal,p+polar*.748f,Y,.385f,.189f,12);
                Disc(Trim,p+polar*.848f,Y,.27f,.087f,8);
            }
            Group(Look,p);
            LateEye(p+Z*.74f,Z,.47f);
            EndGroup();
            for(int i=0;i<3;i++)
            {
                Section(p,i==0?1:i==1?-6:5);
                var axis=Quaternion.Euler(i==0?24:0,i==1?34:0,i==2?30:0)*(i==0?Y:i==1?X:Z);
                var tangent=Vector3.Cross(axis,Y+Z).normalized;
                float r=1.28f+i*.394f;
                Ring(i==1?Paint:Trim,p,axis,r,.085f,40);
                Ring(Signal,p,axis,r-.126f,.031f,40);
                int count=i==2?5:3;
                for(int j=0;j<count;j++)
                {
                    var d=Quaternion.AngleAxis(360f*j/count,axis)*tangent;
                    var w=Vector3.Cross(axis,d);
                    var a=p+d*r;
                    Disc(Frame,a,w,.203f,.314f,10);
                    Disc(Signal,a,w,.219f,.12f,10);
                    Plate(Paint,a+d*.148f,new Vector3(.146f,.466f,.45f),.23f,Quaternion.LookRotation(w,axis));
                }
            }
        }

        void PumpTortoise()
        {
            var p=Y*1.17f-Z*.25f;
            LateShell(Frame,p,1.57f,1.023f,1.85f,24);
            LateShell(Paint,p+Y*.22f,1.62f,.897f,1.81f,24);
            foreach(int s in Sides)
            {
                var l=X*s;
                foreach(int j in Sides)
                {
                    var knee=p+l*1.347f+Z*(j*1.005f)-Y*.25f;
                    Group(Feet*s*j);
                    Band(Trim,p+Z*(j*.87f)+l*.92f,knee,.273f,.367f,10);
                    var paw=knee+l*.254f-Y*.691f;
                    Band(Frame,knee,paw,.35f,.436f,10);
                    Disc(Paint,paw,Y,.468f,.45f,10);
                    Disc(Signal,paw+Y*.179f,Y,.44f,.099f,10);
                    for(int k=-1;k<=1;k++) Band(Steel,paw+X*(k*.213f)+Z*.23f,
                        paw+X*(k*.25f)+Z*.626f-Y*.174f,.13f,0,6);
                    EndGroup();
                }
                for(int i=-1;i<=1;i++)
                {
                    var a=p+l*(1.09f-.212f*i*i)+Y*.738f+Z*(i*.993f);
                    var n=(Y+l*.598f+Z*(i*.68f)).normalized;
                    Disc(Frame,a,n,.578f,.15f,6);
                    Disc(Paint,a+n*.09f,n,.477f,.128f,6);
                    Disc(Trim,a+n*.148f,n,.128f,.085f,6);
                }
            }
            var head=Y*1.087f+Z*1.719f;
            Group(Look,head);
            LateShell(Trim,head,.663f,.495f,.761f);
            LateShell(Paint,head+Y*.137f,.632f,.503f,.742f);
            foreach(int s in Sides) LateEye(head+Y*.16f+Z*.473f+X*(s*.386f),Z+X*s*.56f,.193f);
            Box(Frame,0,1.04f,2.423f,.55f,.126f,.12f);
            EndGroup();
            Disc(Frame,p+Y*1.01f,Y,.763f,.435f,14);
            Disc(Steel,p+Y*1.458f,Y,.461f,.787f,18);
            Section(p+Y*1.55f,4);
            for(int i=0;i<4;i++) Disc(i==2?Signal:Steel,p+Y*(1.21f+.135f*i),Y,.562f,.094f,18);
            Disc(Frame,p+Y*1.799f,Y,.697f,.262f,16);
            Disc(Paint,p+Y*1.916f,Y,.749f,.17f,16);
            Disc(Signal,p+Y*2.04f,Y,.44f,.111f,16);
            foreach(int s in Sides)
                Arch(Trim,p+Y*1.791f+X*(s*.542f),p+Y*2.15f+X*s*1.24f,p+Y*1.13f+X*s,.095f);
        }

        void RelayMoth()
        {
            var p=Y*2.07f;
            LateShell(Frame,p,.738f,.841f,.847f,22);
            LateShell(Paint,p-Z*.67f,.63f,.576f,.96f);
            var n=(Z+Y*.3f).normalized;
            Group(Look,p);
            LateEye(p+n*.759f,n,.679f);
            EndGroup();
            foreach(int s in Sides)
            {
                var a=p+X*(s*.3f)+Y*.43f;
                var b=a+X*(s*.446f)+Y*1.046f-Z*.42f;
                Band(Trim,a,b,.093f,.04f,8);
                LateShell(Signal,b,.131f,.189f,.14f,10);
                LateFin(Paint,Steel,p-X*(s*.17f)-Z*.46f,
                    p-X*(s*.44f)-Z*2.06f-Y*.977f,X,.261f,.137f);
            }
            Section(p,5);
            for(int i=0;i<6;i++)
            {
                var q=Quaternion.Euler(0,0,i*60);
                var u=q*X;
                var wing=p+u*1.416f-Z*.22f;
                // The emitter pods sit aft of the eye so that only the lens projects forward.
                var end=p+u*1.98f-Z*.56f;
                LateFin(Paint,Trim,p+u*.446f-Z*.16f,end,q*Y,.374f,.126f);
                Disc(Frame,wing,Z,.294f,.655f,10);
                Disc(Steel,wing+Z*.378f,Z,.255f,.216f,10);
                Disc(Signal,wing+Z*.501f,Z,.185f,.094f,12);
            }
        }

        void GlacierRegent()
        {
            var torso=Y*1.974f;
            LateShell(Frame,torso,.937f,.997f,.714f,20);
            Disc(Paint,torso-Y*.603f,Y,.77f,.438f,8);
            LateFin(Steel,Signal,torso+Y*.744f+Z*.66f,torso-Y*.77f+Z*.584f,X,.434f,.187f);
            var head=torso+Y*.93f;
            Group(Look,head);
            LateShell(Paint,head,.604f,.648f,.603f);
            Disc(Frame,head+Y*.239f,Y,.633f,.188f,12);
            for(int j=0;j<8;j++)
            {
                var q=Quaternion.Euler(0,45*j,0);
                var d=q*Z;
                var a=head+Y*.281f+d*.442f;
                LateFin(j%2==0?Trim:Steel,Signal,a,a+Y*(j%2==0?1.18f:.785f)+d*.371f,q*X,.267f,.151f);
            }
            EndGroup();
            foreach(int s in Sides)
            {
                var l=X*s;
                var knee=Y*.78f+l*.464f;
                var foot=knee-Y*.549f+Z*.16f;
                Group(Feet*s);
                Band(Frame,knee,torso-Y*.59f+l*.394f,.34f,.394f,8);
                Disc(Paint,knee-Y*.211f,Y,.387f,.706f,8);
                Box(Frame,foot.x,foot.y,foot.z,.927f,.45f,1.181f);
                LateFin(Trim,Steel,knee+Z*.24f,knee+Y*.43f+Z*.524f,X,.294f,.207f);
                EndGroup();
                Group(Look);
                Box(Frame,s*.242f,2.914f,.513f,.574f,.239f,.211f,0,s*16,s*15);
                Box(Signal,s*.242f,2.91f,.602f,.43f,.099f,.087f,0,s*16,s*15);
                LateFin(Trim,Signal,head+l*.36f,torso+Y*.176f+Z*.78f,X,.17f,.204f);
                EndGroup();
                var joint=torso+l*1.068f+Y*.307f;
                LateShell(Paint,joint,.615f,.657f,.633f);
                for(int j=-1;j<=1;j++)
                    LateFin(Paint,Trim,joint+Z*(j*.275f),joint+l*(.983f-.16f*j*j)+Y*(1.07f-.25f*j*j)+Z*(j*.631f),X,.323f,.216f);
            }
            foreach(int s in Sides)
            {
                var joint=torso+X*(1.07f*s)+Y*.3f;
                Section(joint,s*2);
                var fist=joint+X*(.45f*s)-Y*1.086f+Z*.59f;
                Band(Steel,joint,fist,.321f,.337f,10);
                Disc(Frame,fist+Y*.226f,Y,.542f,.61f,8);
                Disc(Signal,fist+Y*.38f,Y,.57f,.135f,8);
                LateShell(Paint,fist,.586f,.61f,.664f,14);
                for (int k=-1;k<=1;k++)
                    LateFin(Trim,Signal,fist+X*(k*.236f),fist+X*(k*.289f)+Z*.971f-Y*.28f,X,.159f,.257f);
            }
        }

        void FurnaceDragon()
        {
            var chest=Y*1.26f;
            LateShell(Frame,chest,.828f,.861f,1.137f,20, -27);
            LateShell(Signal,chest+Z*.42f,.672f,.729f,.765f,18);
            for(int k=-1;k<=1;k++)
                Ring(Paint,chest+Y*(k*.244f)+Z*.323f,Y,.773f-.056f*k*k,.111f,22);
            var face=chest+Z*1.31f+Y*.913f;
            Band(Paint,chest+Z*.46f,face,.612f,.516f,14);
            Group(Look,face);
            LateShell(Paint,face,.693f,.61f,.673f);
            LateShell(Frame,face+Z*.559f-Y*.105f,.582f,.304f,.546f);
            LateShell(Signal,face+Z*.605f-Y*.325f,.423f,.149f,.434f);
            EndGroup();
            foreach(int s in Sides)
            {
                var l=X*s;
                Group(Look);
                var h=face+l*.4f+Y*.35f;
                Arch(Trim,h,h+l*.684f+Y*.739f,h+l*.39f+Y*.748f-Z*1.086f,.227f,true);
                LateEye(face+l*.482f+Z*.39f+Y*.124f,Z+l*.8f+Y*.247f,.21f);
                LateFin(Trim,Paint,face+Y*.218f+Z*.47f,face+l*1.005f+Y*.526f-Z*.207f,Y,.24f,.122f);
                for (int i=0;i<3;i++)
                {
                    var t=face+l*(.376f-.037f*i)+Z*(.937f-.196f*i)-Y*.182f;
                    Band(Steel,t,t-Y*(i==0?.331f:.238f),.097f,0,6);
                }
                EndGroup();
                foreach(int j in Sides)
                {
                    var hip=chest+l*.599f+Z*(j*.512f)-Y*.17f;
                    var foot=hip+l*.437f-Y*.826f+Z*(j*.389f);
                    Group(Feet*s*j);
                    Band(Frame,hip,foot,.319f,.214f,10);
                    LateShell(Paint,hip,.434f,.421f,.434f,12);
                    Disc(Paint,foot,Y,.37f,.517f,8);
                    for(int k=-1;k<=1;k++)
                    {
                        var t=foot+X*(k*.18f)+Z*.169f;
                        Band(Trim,t,t-Y*.147f+Z*.467f,.114f,0,6);
                    }
                    EndGroup();
                }
                var wing=chest+l*.565f+Y*.397f-Z*.16f;
                var knuckle=wing+l*1.12f+Y*1.305f-Z*.561f;
                Group(3*s,wing);
                Band(Paint,wing,knuckle,.232f,.148f,10);
                Band(Trim,knuckle,knuckle+l*.61f+Y*.243f+Z*.302f,.177f,0,8);
                for(int k=0;k<4;k++)
                {
                    var end=chest+l*(2.412f-.374f*k)+Y*(.852f-.365f*k)-Z*(1.142f+.295f*k);
                    LateFin(Paint,Signal,knuckle-Y*(k*.161f)-l*(k*.143f),end,X,.417f,.103f);
                }
                EndGroup();
            }
            var swivel=chest-Z*.72f;
            Section(swivel,7);
            Arch(Paint,swivel,swivel-Z*1.147f-Y*1.04f,swivel-Z*1.72f+Y*.28f,.409f,true);
            LateFin(Trim,Signal,swivel-Z*1.496f-Y*.169f,swivel-Z*1.914f+Y*.758f,Z,.249f,.151f);
            Section(face-Z*.179f-Y*.266f,2);
            LateShell(Paint,face+Z*.472f-Y*.52f,.529f,.18f,.643f,16,9);
        }

        void ClockworkSeraph()
        {
            var p=Y*2.079f;
            Vector3 n=(Z+Y*.417f).normalized;
            LateShell(Paint,p,1.021f,1.041f,1.043f,26);
            Group(Look,p);
            LateEye(p+n*.764f,n,.796f);
            Ring(Steel,p+n*.588f,n,.921f,.085f,36);
            Ring(Signal,p+n*.394f,n,.982f,.065f,36);
            EndGroup();
            LateFin(Paint,Trim,p-Y*.59f,p-Y*2.025f,X,.398f,.318f);
            LateFin(Signal,Trim,p-Y*.869f+Z*.423f,p-Y*1.797f+Z*.194f,X,.147f,.121f);
            var crown=p+Y*1.556f;
            Ring(Trim,crown,Y,.923f,.097f,40);
            Ring(Signal,crown,Y,.776f,.051f,32);
            foreach(int s in Sides)
            {
                Disc(Trim,p+X*s*.946f,X,.381f,.277f,12);
                LateFin(Steel,Trim,p+X*(s*.382f)+Y*.798f,crown+X*(s*.558f)+Y*.713f,X,.183f,.094f);
                LateFin(Trim,Steel,p+X*(s*.46f)-Y*.571f,p+X*(s*.793f)-Y*1.766f-Z*.632f,X,.21f,.149f);
            }
            var pivot=p-Z*.46f;
            Section(pivot,5);
            Ring(Trim,pivot,Z,1.32f,.087f,48);
            Ring(Frame,pivot,Z,1.482f,.085f,48);
            for(int k=0;k<12;k++)
            {
                var q=Quaternion.Euler(0,0,k*30);
                var d=q*Y;
                var socket=pivot+d*1.41f;
                Plate(Steel,socket,new Vector3(.234f,.36f,.192f),.28f,q);
                Disc(Signal,socket+Z*.109f,Z,.089f,.068f,10);
            }
            foreach(int s in Sides)
            {
                var l=X*s;
                var shoulder=p+l*.965f;
                Section(shoulder,s*3);
                for(int i=-1;i<=1;i++)
                {
                    var hinge=shoulder+l*.323f+Y*(i*.294f);
                    var end=p+l*(2.665f-.312f*i*i)+Y*(i*1.748f)+Z*(.187f-.628f*i*i);
                    Band(Trim,shoulder,hinge,.139f,.106f,8);
                    var axis=(end-hinge).normalized;
                    var fan=Vector3.Cross(Z*s,axis).normalized;
                    LateFin(Trim,Steel,hinge,end,fan,.315f,.171f);
                    for(int j=1;j<=3;j++)
                    {
                        var tip=end-axis*(.175f*j)-fan*(j*.172f)-Z*(j*.222f);
                        LateFin(j==2?Paint:Steel,Trim,hinge-axis*.11f-Z*(.063f*j),tip,fan,.183f,.108f);
                    }
                    var optic=hinge+axis*.426f+Z*.106f;
                    LateEye(optic,Z+axis*.37f+Y*.22f,.202f);
                }
            }
        }
    }
}
