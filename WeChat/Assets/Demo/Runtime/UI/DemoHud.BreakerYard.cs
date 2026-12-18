using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private void PaintBreakerBoard()
        {
            MenuBackdrop(780,740,.61f);
            MenuSection("支线挑战");
            int index=state.Specimen;
            bool linked=index==3;
            bool unlocked=state.BreakerOwned==7;
            float x=MenuLeft;
            MenuSubject(linked ? "同时拆两台" : BreakerYard.Names[index],66);
            string description=linked ? "两台共用供电。先削弱两边，再在十二秒内让它们一起停机。" : BreakerYard.Method[index];
            type.Paint(description,new Rect(x,top+329,506,78),24,MenuMuted,maxLines:2,top:true);
            string part=linked ? "联控继电器" : BreakerYard.Parts[index];
            bool clean=!linked && (state.BreakerMint&(1<<index))!=0;
            bool recorded=!linked && (state.BreakerOwned&(1<<index))!=0;
            StationSection("可回收零件",x,top+429,445);
            type.Paint(part,new Rect(x,top+463,355,47),34,Paper);
            string condition=linked ? "已拆 "+state.BreakerPairs+" 组" : clean ? "整件已入库" : recorded ? "已收残件" : "待回收";
            type.Paint(condition,new Rect(x+272,top+474,174,32),20,clean ? Teal : MenuMuted,TextSide.Right);
            if (!linked)
                type.Paint(BreakerYard.Benefit[index],new Rect(x,top+527,513,51),20,MenuMuted,maxLines:2,top:true);
            float slot=318f, gap=15f;
            for(int i=0;i<4;i++)
            {
                Rect row=new Rect(x+i*(slot+gap),top+648,slot,71);
                if (i==3 && !unlocked)
                {
                    draw.Stroke(new Vector2(row.x,row.yMax),new Vector2(row.xMax,row.yMax),1,Alpha(MenuSteel,.52f));
                    type.Paint("回收 3 种零件后解锁",row,20,MenuMuted,TextSide.Center);
                }
                else MenuLatch("breaker-pick-"+i,i==3 ? "同时拆两台" : BreakerYard.Names[i],
                    "breaker:pick:"+i,row,i==index,i==3 ? MillGlyph.Routes : MillGlyph.Equipment);
            }
            MenuBack();
            MenuPrimary("breaker-start","开始挑战","breaker:start",new Rect(left+1175,MenuFooter-20,304,66),MillGlyph.Loader);
        }

        private void PaintBreakerMarks(BreakerYard job)
        {
            if (state.GateAction!=null) return;
            if (job.Phase==BreakerYard.Step.Carry) { YardMark(BreakerYard.Bench,"地磅",Teal); return; }
            if (job.Phase==BreakerYard.Step.Loose) { YardMark(job.LoosePoint,job.PartName,GaugeAmber); return; }
            for(int i=0;i<job.ActiveCount;i++)
            {
                DemoEnemy unit=job.Unit(i);
                if (unit==null || unit.Body.IsDead) continue;
                YardMark(unit.transform.position,unit.ServiceOpen ? "可拆" : BreakerYard.Names[job.Slot(i)],
                    unit.ServiceOpen ? Teal : GaugeAmber);
            }
        }

        private void PaintBreakerReceipt(BreakerYard job,bool success)
        {
            ReceiptSubject(!success ? "挑战失败" : job.Intact ? "拿到完整零件" : "拿到破损零件", 76);
            float x=MenuLeft;
            string receipt=success ? job.PartName : (job.Linked ? "两台机器仍在互相供电。" : BreakerYard.Method[job.Index]);
            ReceiptDetails();
            type.Paint(receipt,new Rect(x,top+337,750,67),37,Paper,maxLines:2,top:true);
            if (job.OpenedPair)
            {
                ReceiptNote();
                type.Paint("已解锁双机挑战",new Rect(x,top+457,658,49),26,Teal);
            }
            ReceiptActions();
            MenuPrimary("outcome-primary",success ? "选择挑战" : "重试",success ? "breaker:board" : "retry",
                new Rect(x,top+663,315,66),MillGlyph.Routes);
            MenuLink("outcome-secondary",success ? "返回主菜单" : "选择挑战",success ? "workshop" : "breaker:board",
                new Rect(x,MenuFooter,222,39),23,true);
        }
    }
}
