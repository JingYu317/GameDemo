using UnityEngine;
namespace NightShift {
public sealed partial class DemoHud {
    static readonly Color Brass=Hex(0xC99D55), Coal=Hex(0x12151A);
    void BrassPanel(Rect r,float focus=0,bool detail=false){
        var edge=Color.Lerp(Brass,Hex(0xFFE1A3),focus);
        if(focus>.01f)draw.Feather(new Rect(r.x-9,r.y-9,r.width+18,r.height+18),Alpha(edge,.17f*focus));
        draw.Fill(r,Alpha(Coal,.9f));
        draw.Fill(new Rect(r.x,r.y,r.width,1),edge);
        draw.Fill(new Rect(r.x,r.yMax-1,r.width,1),edge);
        draw.Fill(new Rect(r.x,r.y,1,r.height),edge);
        draw.Fill(new Rect(r.xMax-1,r.y,1,r.height),edge);
        if(!detail)return;
        for(int i=0;i<4;i++){
            float x=i%2==0?r.x+11:r.xMax-11,y=i<2?r.y+11:r.yMax-11;
            draw.HudQuad(new Vector2(x-3,y),new Vector2(x,y-3),new Vector2(x+3,y),new Vector2(x,y+3),edge,edge);
        }
    }
    void Communication(string text,float fade){
        float w=Mathf.Min(725,type.Measure(text,20)+90);
        var r=new Rect((view.x-w)/2,view.y-258,w,42);
        draw.Feather(new Rect(r.x-40,r.y-13,w+80,68),Alpha(Coal,.76f*fade));
        type.Label(text,r,20,Alpha(GaugePaper,fade),TextSide.Center,shadow:true);
    }
    void WorldLink(DemoGame g){
        if(!g.LinkAnchor||string.IsNullOrEmpty(g.LinkHint))return;
        var world=TargetCamera.WorldToScreenPoint(g.LinkAnchor.position+Vector3.up*2.15f);
        if(world.z<=0)return;
        var p=ToLocal(world);
        if(p.y<108||p.y>view.y-286||p.x<105||p.x>view.x-105)return;
        var sections=g.LinkHint.Split(new[]{"    "},System.StringSplitOptions.None);
        float w=0;
        foreach(var item in sections)w+=type.Measure(item,18)+32;
        float x=p.x-w*.5f;
        draw.Feather(new Rect(x-20,p.y-43,w+40,55),Alpha(Coal,.83f));
        foreach(var item in sections){
            int sep=item.IndexOf(' ');
            if(sep<0)continue;
            string key=item.Substring(0,sep),verb=item.Substring(sep+1);
            float keyW=type.Measure(key,17)+18;
            ConsoleSlice(KeyArt,new Rect(x,p.y-31,keyW,29),new Vector2(7,7),Color.white);
            type.Label(key,new Rect(x,p.y-32,keyW,29),17,Brass,TextSide.Center,heavy:true);
            type.Label(verb,new Rect(x+keyW+7,p.y-33,215,31),18,Color.white,shadow:true);
            x+=type.Measure(item,18)+32;
        }
    }
    void PaintPA(){
        var g=inputOwner;
        if(g.ArrivalFlash>0){
            var hot=Alpha(Brass,g.ArrivalFlash);
            draw.Fill(new Rect(0,0,8,view.y),hot);draw.Fill(new Rect(view.x-8,0,8,view.y),hot);
            draw.Fill(new Rect(0,view.y-7,view.x,7),hot);
            for(int i=0;i<38;i++){
                float angle=i*2.4f;var d=new Vector2(Mathf.Cos(angle)*view.x,Mathf.Sin(angle)*view.y);
                var edge=view*.5f+d*.52f;
                if(edge.x<view.x*.78f||edge.y>view.y*.2f)draw.Stroke(edge,edge-d*(.04f+.032f*Mathf.Sin(16*i)),1.4f,Alpha(GaugePaper,g.ArrivalFlash*.29f));
            }
        }
        if(g.Arrival02<0){
            WorldLink(g);
            string status=g.ShellStatus;
            if(status!=null){
                var row=new Rect(view.x*.5f-320,view.y-187,640,28);
                draw.Feather(new Rect(row.x,row.y-12,row.width,52),Alpha(Coal,.79f));
                type.Label(status,row,18,GaugePaper,TextSide.Center,shadow:true);
            }
        }
        if(!g.PressRun)return;
        if(g.Arrival02>=0){
            float t=g.Arrival02;
            float x=left+75-760*(1-Mathf.SmoothStep(0,1,(t-1.32f)/.22f)+Mathf.SmoothStep(0,1,(t-2.18f)/.27f));
            draw.Feather(new Rect(x-110,top+267,610,234),Alpha(Coal,.83f));
            draw.Fill(new Rect(x+15,top+325,2,121),Brass);
            type.Label("02区防卫首领",new Rect(x+30,top+320,390,28),19,Brass);
            displayType.Label("断钢螳螂",new Rect(x+27,top+349,395,71),54,GaugePaper,tracking:4);
            type.Label("中枢封锁协议执行中",new Rect(x+30,top+428,390,30),20,MenuMuted);
            return;
        }
        if(g.ShellStatus==null&&g.ModuleCaption!=null)type.Label(g.ModuleCaption,new Rect(view.x*.5f-160,view.y-190,320,30),20,Brass,TextSide.Center,shadow:true);
        if(g.jackpot>0||g.noteLife>0)
            Communication(g.jackpot>0?$"超载拆解  ·  坚守 {g.jackpot:F1} 秒":g.pressNote,g.jackpot>0?1:Mathf.SmoothStep(0,1,Mathf.Min(g.noteLife,g.noteDuration-g.noteLife)/.23f));
        if(g.Chain02>1&&g.ChainTime>0){
            type.Paint("连击  ×"+g.Chain02,new Rect(left+55,top+252,160,32),21,GaugePaper,heavy:true,shadow:true);
            draw.Fill(new Rect(left+55,top+286,125*Mathf.Clamp01(g.ChainTime),2),GaugeMetal);
        }
    }
    static readonly string[] modsTitle={"弹射铆钉","超载夺枪","震甲连爆","高压回拉","双叉狂飙","失控过载"};
    static readonly string[] trigger={"命中钢甲","Q  夺枪","F  破甲","G  回拉","T  叉车","连续击毁 10 台"};
    static readonly string[] benefit={"额外弹射 2 台敌机","6 秒无限弹药 · 射速 +60%","追加碎铁范围爆炸","聚拢 3 米内敌机","撞击伤害翻倍 · 额外零件","移速 +25% · 射速 +35%"};
    static readonly WorkshopPiece[] ModIcons={WorkshopPiece.PodScatter,WorkshopPiece.ArcOverload,WorkshopPiece.DropHammer,WorkshopPiece.PodMagnet,WorkshopPiece.BurstPin,WorkshopPiece.ArcChain};

}
}
