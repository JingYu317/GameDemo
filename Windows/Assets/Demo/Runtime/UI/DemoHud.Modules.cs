using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        static readonly Color[] Alloy={Hex(0x4FD1C5),Hex(0xF59E0B),Hex(0x60A5FA)};
        static readonly string[] Quality={"战术","黄金","稀有"};
        static readonly string[] Callsign={"VOLTAGE BANK","OVERDRIVE TANK","FLAME SCOOP","ORBITAL HAMMER","ARC STRIKE","TRIPLE BURST","AUTO REPAIR","HOMING MISSILES"};
        static readonly string[] PressCode={"RICOCHET RIVETS","WEAPON OVERRIDE","ARMOR BURST","PRESSURE WINCH","TWIN FORKS","RUNAWAY DRIVE"};
        readonly float[] turnedAt={-10,-10,-10};
        readonly bool[] refreshed=new bool[3];
        readonly RunModCard[] lastCard=new RunModCard[3], previousCard=new RunModCard[3];
        float moduleOpened=-1;
        int inspect=-1, lastHot=-1;

        void Plate(Rect r,Color edge,Color body,float cut=7)
        {
            void Layer(Rect b,Color c){
                draw.Fill(new Rect(b.x+cut,b.y,b.width-cut*2,b.height),c);
                draw.HudQuad(new Vector2(b.x,b.y+cut),new Vector2(b.x+cut,b.y),new Vector2(b.x+cut,b.yMax),new Vector2(b.x,b.yMax-cut),c,c);
                draw.HudQuad(new Vector2(b.xMax-cut,b.y),new Vector2(b.xMax,b.y+cut),new Vector2(b.xMax,b.yMax-cut),new Vector2(b.xMax-cut,b.yMax),c,c);
            }
            Layer(r,edge);
            Layer(new Rect(r.x+1.4f,r.y+1.4f,r.width-2.8f,r.height-2.8f),body);
        }
        void PaintHexFrame(Rect r,int tier,Color accent,float focus){
            if(focus>0 || tier==1)
                draw.Feather(new Rect(r.x-39,r.y-31,r.width+78,r.height+62),Alpha(accent,.48f*focus+(tier==1?.24f:0)));
            draw.ArtRegion(moduleFrames[tier],r,new Rect(0,0,1,1),Color.white);
            if(focus>0)draw.Feather(new Rect(r.center.x-36,r.y+r.height*16/520-20,72,40),
                Alpha(Color.white,focus*(.25f+.16f*Mathf.Cos(Time.unscaledTime*7))));
        }
        RunModCard PressModule(int id,int tier)=>new RunModCard((RunModId)id,tier,trigger[id],modsTitle[id],benefit[id],1,"专属改装");
        void ModuleText(string effect,Rect rect,float size,Color accent){
            var lines=effect.Split('\n');
            float y=rect.center.y-lines.Length*size*.69f;
            foreach(string line in lines){
                float font=Mathf.Min(size,size*rect.width/Mathf.Max(1,type.Measure(line,size)));
                float x=rect.center.x-type.Measure(line,font)*.5f;
                bool Bright(char c)=>char.IsDigit(c)||"+%.→".IndexOf(c)>=0;
                for(int i=0,j;i<line.Length;i=j){
                    bool on=Bright(line[i]);
                    for(j=i+1;j<line.Length&&Bright(line[j])==on;j++){}
                    string part=line.Substring(i,j-i);
                    float w=type.Measure(part,font);
                    type.Label(part,new Rect(x,y,w+4,size*1.38f),font,on?accent:GaugePaper,heavy:on);
                    x+=w;
                }
                y+=size*1.38f;
            }
        }
        void PaintModDraft(){
            var g=inputOwner;
            bool press=g.pressChoice!=0;
            if(state.RunModDraft==null&&!press)return;
            float cx=view.x*.5f,top=(view.y-900)*.5f,time=Time.unscaledTime,elapsed=time-openedAt;
            bool opening=moduleOpened!=openedAt;
            if(opening){moduleOpened=openedAt;inspect=lastHot=-1;}
            draw.Fill(all,Alpha(Hex(0x0A0E14),.80f));
            string heading=press?(g.pressChoice==3?"黄金强化":"机械超频 · 选择强化"):state.ModRare?"稀有强化":"机械超频 · 选择强化";
            Color brass=Hex(0xDDB378),paper=Hex(0xFFF0D1),mute=Hex(0xAFBAC3);
            float arm=type.Measure(heading,34)*.5f+68;
            draw.Gradient(new Rect(cx-arm-134,top+44,134,2),Color.clear,brass,brass,Color.clear);
            draw.Gradient(new Rect(cx+arm,top+44,134,2),brass,Color.clear,Color.clear,brass);
            type.Label("◇  "+heading+"  ◇",new Rect(cx-310,top+17,620,51),34,paper,TextSide.Center,heavy:true,shadow:true);
            type.Label("OVERDRIVE MOD SELECTION  //  请选择一项强化模块",new Rect(cx-320,top+70,640,27),16,mute,TextSide.Center);
            type.Label("◇  当前波次   "+g.ModuleLocation,new Rect(cx-746,top+28,365,33),18,paper);
            if(!TouchLayout)type.Label("[1] / [2] / [3]  或点击确认选择",new Rect(cx+420,top+28,326,33),18,mute,TextSide.Right);
            int match=-1,family=-1,hot=-1;
            for(int i=0;i<3;i++){
                var card=press?PressModule(g.offer[i],g.pressChoice==3?1:0):state.RunModDraft[i];
                string key="mod:pick:"+i,reroll="mod:reroll:"+i;
                float x=cx+(i-1)*414;
                var hit=new Rect(x-180,top+118,360,520);
                Register(key,hit,key);
                float f=FocusAmount(key);
                if((pointerMode?hoveredId:focusedId)==key){
                    hot=i;
                    if(!card.Temporary){match=(int)card.Id;if(!press)family=g.ModuleFamily(card.Id);}
                }
                bool locked=press||state.ModRare,used=locked||state.RunModRerolled?[i]==true;
                if(opening)turnedAt[i]=-10;
                else if(used&&!refreshed[i]&&!locked){turnedAt[i]=time;previousCard[i]=lastCard[i];}
                refreshed[i]=used;lastCard[i]=card;
                float turn=Mathf.Clamp01((time-turnedAt[i])/.24f);
                if(turn<.5f)card=previousCard[i];
                float appear=Mathf.SmoothStep(0,1,(elapsed-i*.06f)/.22f);
                float s=1+f*.03f,w=360*s*Mathf.Abs(Mathf.Cos(turn*Mathf.PI));
                float y=hit.y+22*(1-appear)-f*15.8f;
                var r=new Rect(x-w/2,y,w,520*s);
                Color edge=Alloy[card.Tier],ink=Color.Lerp(edge,Color.white,.32f);
                if(w>1&&appear>0)PaintHexFrame(r,card.Tier,edge,f);
                if(w>310&&appear>0){
                    Rect Row(float off,float h,float width=302)=>new Rect(x-width*s/2,y+off*s,width*s,h*s);
                    int id=(int)card.Id;
                    draw.Part(WorkshopArt.Get(press?ModIcons[id]:ModArtFor(card.Id)),Row(86,130,130),Color.white);
                    type.Label(card.Title,Row(260,38),29*s,card.Tier==1?paper:Color.white,TextSide.Center,heavy:true,shadow:true);
                    type.Label(card.Temporary?"SECTOR BOOST":press?PressCode[id]:Callsign[id],Row(298,22),15*s,Alpha(ink,.8f),TextSide.Center,tracking:1);
                    draw.Fill(Row(331,1,270),Alpha(edge,.55f));
                    draw.Fill(Row(325,14,32),Hex(0x14191E));
                    type.Label("◆",Row(319,24,26),15*s,ink,TextSide.Center);
                    string badge="◇ "+Quality[card.Tier]+" · "+card.Trade;
                    var label=Row(351,31,Mathf.Min(302,type.Measure(badge,17)+30));
                    Plate(label,Alpha(edge,.75f),Color.Lerp(Hex(0x0D141C),edge,.13f),4);
                    type.Label(badge,label,17*s,ink,TextSide.Center,heavy:true);
                    ModuleText(card.Summary,Row(389,57,304),20*s,ink);
                    string tag=press?card.Tag:card.Temporary?"本关生效":DemoGame.SynergyLabel((IndustrialSynergy)g.ModuleFamily(card.Id))+"  Lv."+card.NextRank;
                    type.Label("[ "+tag+" ]      "+(TouchLayout?"点击装上":$"按 {i+1} 装上"),Row(452,29),17*s,ink,TextSide.Center);
                }
                if(appear<1)draw.Fill(new Rect(hit.x-10,hit.y-18,380,560),Alpha(Hex(0x0A0E14),1-appear));
                var button=new Rect(x-102,hit.yMax+10,204,58);
                if(!used)Register(reroll,new Rect(x-115,button.y-8,230,71),reroll);
                float hover=used?0:FocusAmount(reroll);
                Plate(button,used?Hex(0x505860):Color.Lerp(Hex(0x8794A0),brass,hover),used?Hex(0x171E26):Color.Lerp(Hex(0x26313D),Hex(0x584730),hover),10);
                draw.Fill(new Rect(x-87,button.y+3,174,1),Alpha(Color.white,.17f));
                if(!used){
                    Vector2 p=button.center+Vector2.left*51;
                    Vector2 Arc(float a)=>p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*10;
                    for(int j=0;j<22;j++)draw.Stroke(Arc(j*.24f),Arc((j+1)*.24f),2,brass);
                    draw.Stroke(Arc(5.28f),p+new Vector2(5,-16),2,brass);
                    draw.Stroke(Arc(5.28f),p+new Vector2(-2,-7),2,brass);
                    button.x+=15;
                }
                type.Label(locked?"本轮不可刷新":used?"已刷新":"换一张",button,used?17:TouchLayout?23:20,used?mute:paper,TextSide.Center);
            }
            if(hot>=0&&hot!=lastHot&&!opening)MenuCue("dispatch_latch",.28f);
            lastHot=hot;
            ModuleRail(cx,top+732,press,match,family);
        }

        void ModuleRail(float cx,float y,bool press,int match,int family){
            var g=inputOwner;
            float left=cx-690;
            Color gold=Hex(0xDABA84),dim=Hex(0x98A7B5);
            Plate(new Rect(left-20,y,1420,150),Hex(0x826C4E),Hex(0x10171F),14);
            int filled=0,detail=-1;
            RunModCard info=default;
            var pointer=UiPointer;
            Vector2 point=MousePoint();
            if(TouchLayout&&pointer.Pressed)inspect=-1;
            float pulse=.65f+.35f*Mathf.Sin(Time.unscaledTime*5);
            bool full=!press&&state.ModSlots?[3]!=null;
            for(int i=0;i<6;i++){
                bool reserve=i>=4;
                var slot=new Rect(left+i*230+(reserve?10:0),y+52,216,81);
                if(i==4)draw.Fill(new Rect(slot.x-13,slot.y,1,slot.height),gold);
                bool has=press?g.Boost02(i):state.ModSlots?[i]!=null;
                if(!has)continue;
                var card=press?PressModule(i,0):g.InspectModule(i);
                int id=(int)card.Id;
                string key="mod:swap:"+i;
                if(full)Register(key,slot,key);
                int index=press?filled:i;
                if(press)slot.x=left+index*230;
                filled++;
                if(TouchLayout&&pointer.Pressed&&slot.Contains(point))inspect=index;
                bool show=TouchLayout?inspect==index:pointer.Valid&&slot.Contains(point);
                if(show){detail=index;info=card;}
                Color edge=Alloy[card.Tier];
                bool selected=full&&state.ModSwap==index;
                if(match==id)draw.Feather(new Rect(slot.x-14,slot.y-16,244,113),Alpha(edge,pulse));
                Plate(slot,selected||show?gold:match==id?Color.Lerp(edge,Color.white,pulse):Alpha(edge,.58f),
                    Color.Lerp(Hex(0x16202A),selected?gold:edge,selected?.22f:match==id?.21f*pulse:.04f));
                draw.Fill(new Rect(slot.x+3,slot.y+10,4,61),edge);
                draw.Part(WorkshopArt.Get(press?ModIcons[id]:ModArtFor(card.Id)),new Rect(slot.x+13,slot.y+12,56,56),Color.white);
                type.Label(card.Title,new Rect(slot.x+77,slot.y+9,134,32),19,GaugePaper,heavy:true);
                type.Label((selected?"待替换":reserve?"备用":"在用")+"   Lv."+card.NextRank,new Rect(slot.x+77,slot.y+42,133,26),16,Color.Lerp(edge,Color.white,.34f));
            }
            for(int i=0;i<6;i++){
                if(press?i<filled:state.ModSlots?[i]!=null)continue;
                var slot=new Rect(left+i*230+(i>=4?10:0),y+52,216,81);
                Plate(slot,Hex(0x35434E),Hex(0x0A1016));
                for(int j=0;j<16;j++)foreach(float h in new[]{9f,71f})
                    draw.Fill(new Rect(slot.x+14+j*12,slot.y+h,7,1),Hex(0x34404B));
                type.Label((i>=4?"备用":"在用")+"  ·  空槽位",slot,16,Hex(0x798792),TextSide.Center);
            }
            if(detail<0||detail>=3)type.Label($"已选强化  {filled} / 6",new Rect(left,y+6,210,40),22,gold,heavy:true);
            if(detail<0||detail>=3)type.Label($"在用 {Mathf.Min(4,filled)}/4    ·    备用 {Mathf.Max(0,filled-4)}/2",new Rect(left+210,y+6,240,40),18,GaugePaper);
            if(full&&detail<0)type.Label(filled>4?"点选在用，再点备用交换":"点选要替换的强化",new Rect(left+470,y+6,330,40),16,dim);
            for(int j=0;j<4&&detail<3;j++){
                var kind=(IndustrialSynergy)j;
                int count=g.SynergyCount(kind);
                var chip=new Rect(cx+161+133*j,y+10,125,30);
                bool lit=family==j;
                Plate(chip,lit?gold:Hex(0x37444E),Color.Lerp(Hex(0x172029),gold,lit?.33f*pulse:0),5);
                type.Label("◆ "+DemoGame.SynergyLabel(kind)+" ×"+count,chip,16,lit||count>0?gold:dim,TextSide.Center);
            }
            if(detail<0)return;
            // Expand only the rail header so a touch inspection never masks a reroll target.
            float x=detail<3?left:left+636;
            Plate(new Rect(x,y-21,740,69),gold,Hex(0x10161D),10);
            type.Label(info.Title+"   Lv."+info.NextRank,new Rect(x+16,y-17,205,32),21,gold,heavy:true);
            type.Label((detail>=4?"备用 · 未生效":"在用")+"  "+info.Tag,new Rect(x+16,y+14,200,26),16,dim);
            draw.Fill(new Rect(x+197,y-10,1,46),Alpha(gold,.55f));
            ModuleText(info.Summary,new Rect(x+203,y-17,333,61),19,gold);
            var bond=(IndustrialSynergy)g.ModuleFamily(info.Id);
            int stacks=g.SynergyCount(bond);
            string note=press?"本关专属改装":stacks<2?"羁绊未激活":DemoGame.SynergyEffectSummary(bond,stacks);
            type.Label(press?"机械超频":info.Tag+" ×"+stacks,new Rect(x+539,y-16,190,30),17,gold,TextSide.Center);
            type.Label(note,new Rect(x+539,y+11,190,29),Mathf.Min(16,2900/Mathf.Max(1,type.Measure(note,16))),dim,TextSide.Center);
        }
    }
}
