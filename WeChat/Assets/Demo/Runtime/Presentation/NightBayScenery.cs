using UnityEngine;

namespace NightShift
{
    public static partial class DemoVisualFactory
    {
        internal static Transform NightDeck(Transform root, string name, Vector3 point, Vector3 size, string finish)
            => Part(root, name,"bevel",point,size,finish).transform;

        internal static Transform BayMarker(Transform root, Vector3 point, string asset, float width)
        {
            var mount=Node(root,asset+" bed",point);
            Part(mount,"Recessed socket","bevel",new Vector3(0,.10f,0),new Vector3(width,.21f,width),"soot");
            for(int s=-1;s<=1;s+=2)
                Part(mount,"Floor lug","bevel",new Vector3(s*width*.48f,.14f,0),new Vector3(.18f,.24f,width*.70f),"ochre");
            return mount;
        }

        internal static Transform MirrorStand(Transform root, Vector3 at)
        {
            var foot=BayMarker(root,at,"Optical index",1.6f);
            Part(foot,"Geared spindle","bevel",new Vector3(0,.50f,0),new Vector3(.32f,.82f,.42f),"ochre");
            var pivot=Node(foot,"Mirror normal",new Vector3(0,.83f,0));
            Part(pivot,"Back and bezel","bevel",Vector3.zero,new Vector3(1.65f,.91f,.17f),"dark");
            for(int s=-1;s<=1;s+=2)
                Part(pivot,"Polished optical face","cube",new Vector3(0,0,s*.105f),new Vector3(1.45f,.73f,.025f),"brightSteel");
            Part(pivot,"Copper top clamp","bevel",new Vector3(0,.46f,0),new Vector3(1.63f,.065f,.18f),"ochre");
            return pivot;
        }

        internal static Transform FerryDeck(Transform root, Vector3 point, string name)
        {
            var ferry=Node(root,name,point);
            MachineModels.Build("BridgeDeck", ferry, Vector3.zero);
            return ferry;
        }

        internal static void MachineBayFloor(Transform parent, ShiftLeg leg)
        {
            var t=Node(parent,leg+" shop",Vector3.zero);
            bool gap=leg==ShiftLeg.Bridge;
            var apron = Part(t,"Shop apron","surface",new Vector3(0,gap ? -1.85f : -.25f,0),new Vector3(75,1,57),gap?"soot":"apron");
            FinishMachineBayFloor(apron, leg);
            if(gap)
            {
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var bank = NightDeck(t,"Abutment",new Vector3(0,-.467f,sign*(BridgeLayout.BankEdge+7.5f)),new Vector3(50,.92f,15),"apron");
                    FinishMachineBayFloor(bank.gameObject, leg);
                    Part(t,"Flush abutment lip","cube",new Vector3(0,-.055f,sign*(BridgeLayout.BankEdge+.08f)),new Vector3(27,.11f,.16f),"steel");
                    for(int i=-8;i<=8;i++)
                        Part(t,"Bank edge warning","cube",new Vector3(i*1.1f,.003f,sign*(BridgeLayout.BankEdge+.20f)),new Vector3(.54f,.007f,.08f),"ochre",new Vector3(0,23,0));
                    for(int k=-1;k<=1;k+=2)
                    {
                        float z=sign*BridgeLayout.DeckCenterZ+k*.91f;
                        Part(t,"Traverse girder","bevel",new Vector3(0,-.72f,z),new Vector3(21,.50f,.31f),"dark");
                        Part(t,"Traverse rail","cube",new Vector3(0,-.486f,z),new Vector3(21,.09f,.145f),"brightSteel");
                        for(int i=-6;i<=6;i++)
                        {
                            Part(t,"Girder shoe","bevel",new Vector3(i*1.55f,-1.28f,z),new Vector3(.37f,1.22f,.42f),"steel");
                            Part(t,"Trench brace","bevel",new Vector3(i*1.55f,-.84f,z),new Vector3(.64f,.15f,.72f),"dark");
                        }
                    }
                    for(int k=-1;k<=1;k+=2)
                    {
                        float z=sign*BridgeLayout.DeckCenterZ;
                        var bed=BayMarker(t,new Vector3(k*9.4f,-.98f,z),"Bridge drive",1.55f);
                        MachineModels.Build("ReturnWinch",bed,new Vector3(0,.24f,0));
                    }
                }
                MachineModels.Build("BridgeTransfer", t, Vector3.zero);
                for(int j=-8;j<=8;j++)
                    Part(t,"Patrol sleeper","bevel",new Vector3(j*.75f,.018f,BridgeLayout.PatrolZ),new Vector3(.21f,.038f,1.34f),"dark");
                for(int sign=-1;sign<=1;sign+=2)
                    Part(t,"Patrol rail","cube",new Vector3(0,BridgeLayout.PatrolRailHeight-.022f,BridgeLayout.PatrolZ+sign*BridgeLayout.PatrolHalfGauge),new Vector3(13.95f,.044f,.095f),"brightSteel");

                Vector3 boarding = BridgeLayout.BoardingMark;
                for(int dot=-1;dot<=1;dot+=2)
                    Part(t,"Berth chevron","cube",new Vector3(boarding.x+dot*.19f,.009f,boarding.z-.25f),new Vector3(.43f,.014f,.075f),"ochre",new Vector3(0,dot*25,0));
            }
            else
            {
                for(int j=-2;j<=2;j++)
                    Part(t,"Expansion joint","cube",new Vector3(0,-.046f,j*4.2f),new Vector3(35,.025f,.051f),"soot");
                for(int s=-1;s<=1;s+=2)
                for(int j=0;j<12;j++)
                    Part(t,"Service gutter","cube",new Vector3(s*12,.034f,-8+j*1.6f),new Vector3(1.2f,.045f,.13f),"soot");
            }
            if(leg==ShiftLeg.Shear)
            {
                for(int i=0;i<3;i++)
                {
                    float z=-6+i*7;
                    for(int s=-1;s<=1;s+=2)
                    {
                        Part(t,"Shear-line girder","bevel",new Vector3(s*10,2,z),new Vector3(.51f,4.2f,.52f),"ochre");
                        Part(t,"Press foot","bevel",new Vector3(s*10,.28f,z),new Vector3(1.24f,.55f,1.17f),"steel");
                    }
                    Part(t,"Raised service track","bevel",new Vector3(-10,4.15f,z+2),new Vector3(.57f,.26f,4.6f),"steel");
                }
            }
            if(leg==ShiftLeg.Prism)
            {
                for(int i=0;i<6;i++)
                {
                    var cabinet=BayMarker(t,new Vector3(8.6f+i%2*1.37f,0,-4+i/2*2),"Relay bank",1.32f);
                    Part(cabinet,"Insulated inverter","bevel",Vector3.up*.7f,new Vector3(.95f,1.24f,1.08f),"loaderTeal");
                    for(int k=0;k<4;k++) Part(cabinet,"Cooling fin","cube",new Vector3(0,1.18f+k*.12f,0),new Vector3(.82f,.06f,.87f),"brightSteel");
                }
            }
            if(leg==ShiftLeg.Echo)
            {
                NightDeck(t,"Rubber sound mat",new Vector3(-.7f,.024f,-4),new Vector3(16.7f,.05f,2.4f),"dark");
                NightDeck(t,"Rubber sound mat",new Vector3(6,.026f,.45f),new Vector3(2.4f,.051f,10.9f),"dark");
                for(int s=0;s<3;s++)
                    for(int j=0;j<12;j++)
                        Part(t,"Resonant floor louvre","cube",new Vector3(-4+j*.63f,.03f,-1+s*1.16f),new Vector3(.43f,.065f,.93f),"steel");
                for(int j=0;j<4;j++)
                    Part(t,"Settling vessel","cylinder",new Vector3(-9.4f,.81f,1+j*2.47f),new Vector3(1.75f,2.8f,1.75f),"oxide");
            }
            if(leg==ShiftLeg.Bell)
            {
                for(int i=0;i<40;i++)
                {
                    float angle=i*Mathf.PI/20;
                    Part(t,"Annular pit liner","bevel",new Vector3(8.4f*Mathf.Sin(angle),.025f,1+8.4f*Mathf.Cos(angle)),
                        new Vector3(1.21f,.09f,i%5==0?.40f:.18f),i%5==0?"ochre":"steel",new Vector3(0,angle*Mathf.Rad2Deg,0));
                }
                for(int i=-1;i<=1;i+=2)
                {
                    for(int j=-1;j<=1;j+=2)
                        Part(t,"Hoist column","bevel",new Vector3(i*8.9f,2.95f,1+j*6.4f),new Vector3(.73f,5.95f,.80f),"steel");
                    Part(t,"Overhead runway","bevel",new Vector3(i*8.9f,5.87f,1),new Vector3(.71f,.28f,13.6f),"ochre");
                }
            }
            // Inner ±18.6m safety barriers removed so Stages 2-9 open freely into the 156m x 116m compound!
            FinishShop(t,leg);
        }
    }
}
