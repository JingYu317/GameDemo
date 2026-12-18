using UnityEngine;

namespace NightShift {
 public sealed partial class DemoHud {
    int steelId;
    float steelHP,steelGhost,steelLag,steelArmor,steelCrack;
    bool steelDown;

    // Presentation only. No interactive controls or pointer registration.
    void PaintSteelBoss(){
        float hp=Mathf.Clamp01(state.BossHealthNormalized), now=Time.time;
        bool down=state.SteelStun>0;
        float armor=down?0:Mathf.Clamp01(state.SteelArmor);
        if(steelId!=state.SteelBossId){
            steelId=state.SteelBossId;
            steelHP=steelGhost=hp;
            steelArmor=armor;
            steelDown=false;
            steelCrack=-20;
        }
        if(hp<steelHP && steelGhost<=steelHP+.0001f)steelLag=now+.25f;
        if(now>=steelLag)steelGhost=Mathf.MoveTowards(steelGhost,hp,Time.deltaTime*Mathf.Max(.36f,7*(steelGhost-hp)));
        if((down&&!steelDown)||(armor<=0&&steelArmor>0))steelCrack=now;
        steelGhost=Mathf.Max(hp,steelGhost);
        steelHP=hp;steelArmor=armor;steelDown=down;

        float w=Mathf.Round(view.x*.46f), x=Mathf.Round((view.x-w)*.5f), y=40;
        var gold=Hex(0xE6C389);
        var ice=Hex(0x99E4EF);
        var dark=Alpha(Hex(0x090F15),.86f);
        int phase=hp<=.500001f?2:1;
        void Label(string s,Rect rect,float size,Color c,TextSide side){
            var shade=rect;
            shade.x-=1;
            type.Paint(s,shade,size,Black,side,heavy:true);
            shade.x+=2;
            type.Paint(s,shade,size,Black,side,heavy:true);
            shade.x-=1;shade.y+=1.5f;
            type.Paint(s,shade,size,Black,side,heavy:true);
            type.Paint(s,rect,size,c,side,heavy:true,shadow:true);
        }
        Label("断钢螳螂",new Rect(x,10,180,29),21,Hex(0xFFE5B2),TextSide.Left);
        Label("×"+(3-phase),new Rect(x+w-75,10,75,29),22,Hex(0xFF976C),TextSide.Right);
        draw.Fill(new Rect(x-1,y-1,w+2,16),dark);
        draw.Fill(new Rect(x,y,w,14),gold);
        draw.Fill(new Rect(x+1,y+1,w-2,12),dark);
        for(int i=-1;i<=1;i+=2){
            var a=new Vector2(i<0?x:x+w,y+7);
            var b=a+Vector2.right*i*6;
            draw.Stroke(a+Vector2.up*7,b,1,gold);
            draw.Stroke(a-Vector2.up*7,b,1,gold);
            draw.Stroke(b,b+Vector2.right*i*21,1,Alpha(gold,.68f));
        }
        float left=x+2, span=w-4, fill=span*hp;
        Color mid=phase==1?Hex(0xF7B73F):phase==2?Hex(0xF46722):Hex(0xE6263D);
        Color low=phase==1?Hex(0xAB601F):phase==2?Hex(0xAA3214):Hex(0x870E26);
        Color top=Color.Lerp(mid,Color.white,.46f);
        if(steelGhost>hp)draw.Fill(new Rect(left+fill,y+2,span*(steelGhost-hp),10),Hex(0xFFF6DC));
        if(fill>0){
            draw.Gradient(new Rect(left,y+2,fill,10),top,top,low,mid);
            draw.Fill(new Rect(left,y+11,fill,1),Alpha(top,.8f));
            float last=0;
            for(float j=0;j<fill;j+=3){
                float dx=Mathf.Min(3,fill-j);
                if(phase==3){
                    float v=1.65f*Mathf.Sin(j*.093f+now*7)+Mathf.Sin(j*.64f+Mathf.Floor(now*13));
                    draw.Stroke(new Vector2(left+j,y+7+last),new Vector2(left+j+dx,y+7+v),1,Alpha(Color.white,.63f));
                    last=v;
                }else if(j+7<fill && Mathf.Repeat(j-now*12,12)<5)
                    draw.Stroke(new Vector2(left+j,y+11),new Vector2(left+j+6,y+3),2,Alpha(top,.23f));
            }
            draw.Fill(new Rect(left+fill-1,y+2,1,10),top);
        }
        for(int j=1;j<=1;j++){
            float at=Mathf.Round(left+span*j*.50f);
            draw.Fill(new Rect(at-2,y+1,4,12),dark);
            draw.Fill(new Rect(at-1,y,2,14),gold);
        }
        Label("韧性",new Rect(x,y+11,34,20),13,ice,TextSide.Left);
        if(!string.IsNullOrEmpty(state.SteelCast))
            Label("正在释放："+state.SteelCast,new Rect(x+w-320,y+26,320,23),15,Hex(0xFFE3AD),TextSide.Right);
        float aWidth=w-37;
        draw.Fill(new Rect(x+35,y+17,aWidth+2,6),Alpha(ice,.6f));
        draw.Fill(new Rect(x+36,y+18,aWidth,4),dark);
        if(armor>0)draw.Gradient(new Rect(x+36,y+18,aWidth*armor,4),ice,Color.white,Hex(0x228AB0),ice);
        else if(down||now-steelCrack<.52f)
            draw.Fill(new Rect(x+36,y+18,aWidth,4),Alpha(Hex(0xFF3645),.55f+.38f*Mathf.Cos((now-steelCrack)*22)));
    }
 }
}
