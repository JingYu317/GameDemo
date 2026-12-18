using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        internal const int ChaptersPerPage = 10;

        private void PaintChapters()
        {
            dispatch?.HideMenuPanel();
            MenuBackdrop(900, 750, .82f);
            displayType.Label("选择关卡",new Rect(MenuLeft,top+48,410,48),29,MenuPaper,tracking:3);
            draw.Fill(new Rect(MenuLeft+152,top+73,404,1),Alpha(Brass,.7f));
            float x = MenuLeft;
            const float blockW = 556f;
            ShiftLeg leg = ShiftRoute.Stops[state.ChapterPick];

            bool approach = DemoGame.HasApproach(state.ChapterPick + 1);
            PaintStageDossier(leg, state.ChapterPick, approach);

            int page = state.ChapterPick / ChaptersPerPage;
            int tabCount = (ShiftRoute.Stops.Length + ChaptersPerPage - 1) / ChaptersPerPage;
            const float tabGap = 12f;
            float tabW = (blockW - tabGap * (tabCount - 1)) / tabCount;
            for (int tab = 0; tab < tabCount; tab++)
            {
                string id = "chapter-page-" + tab;
                var bounds = new Rect(x + tab * (tabW + tabGap), top + 120, tabW, 44);
                Register(id, bounds, "chapters:page:" + tab);
                bool active = tab == page;
                float focus = FocusAmount(id);
                BrassPanel(bounds,active?1:focus);
                if(active)draw.Fill(new Rect(bounds.x+2,bounds.y+2,bounds.width-4,bounds.height-4),Brass);
                string range = (tab * ChaptersPerPage + 1).ToString("00") + " – " + ((tab + 1) * ChaptersPerPage).ToString("00");
                displayType.Label(range, new Rect(bounds.x + (active ? 10 : 4), bounds.y - 1, bounds.width - (active ? 14 : 8), bounds.height),
                    19f, active ? StampInk : (focus > 0 ? MenuPaper : MenuMuted), TextSide.Center, tracking: 1.4f, shadow: !active);
            }

            // Open Stenciled Chapter Title + Forklift Enamel-Teal Sector Tag + Industrial Rule + Dispatch Order
            Heading(ShiftTicket.Place(leg), new Rect(x - 2, top + 186, blockW - 108, 72), 58);
            Rect district=new Rect(x+blockW-96,top+206,96,36);
            BrassPanel(district);
            type.Label($"{state.ChapterPick+1:00} 区",district,18,Brass,TextSide.Center);
            IndustrialRule(x, top + 270, blockW, true);
            draw.Fill(new Rect(x, top + 292, 4f, 24), MenuAmber);
            string objective = DemoGame.PlantFor(state.ChapterPick+1).Name;
            type.Label(objective, new Rect(x + 14, top + 286, blockW - 14, 36), 21.5f, MenuPaper);

            // Symmetrical 2-column x 5-row Stamped Cast-Iron Dispatch Grid
            int first = page * ChaptersPerPage;
            int last = Mathf.Min(first + ChaptersPerPage, ShiftRoute.Stops.Length);
            const float colGap = 14f;
            const float rowStep = 58f;
            float cellW = (blockW - colGap) * .5f;
            float gridTop = top + 344f;
            for (int i = first; i < last; i++)
            {
                int column = (i - first) % 2;
                int row = (i - first) / 2;
                var rect = new Rect(x + column * (cellW + colGap), gridTop + row * rowStep, cellW, 50);
                string id = "chapter-" + i;
                Register(id, rect, "chapters:pick:" + i);
                bool selected = i == state.ChapterPick;
                bool stageCleared = (state.GearSettings.Workshop.PaidStages & (1 << i)) != 0;
                bool milestone = (i + 1) % 5 == 0;
                float focus = FocusAmount(id);

                BrassPanel(rect,selected?1:focus);
                if(selected)draw.Fill(new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4),Brass);
                Color nameColor=selected?StampInk:MenuPaper;
                displayType.Label((i+1).ToString("00"),new Rect(rect.x,rect.y,54,rect.height),20,selected?StampInk:Brass,TextSide.Center);
                Color sepColor = selected ? Alpha(StampInk, .38f) : Alpha(MenuSteel, .68f);

                draw.Fill(new Rect(rect.x + 54, rect.y + 13, 1.5f, rect.height - 26), sepColor);

                var name = new Rect(rect.x + 64, rect.y - 1, rect.width - 86, rect.height);
                string location = ShiftTicket.Place(ShiftRoute.Stops[i]);
                float size = Mathf.Min(20f, name.width / Mathf.Max(1f, displayType.Measure(location, 20f)) * 20f);
                displayType.Label(location, name, size, nameColor, tracking: 0.8f, shadow: !selected);

                if (stageCleared)
                    draw.Fill(new Rect(rect.xMax - 14, rect.y + 14, 4.5f, rect.height - 28),
                        selected ? StampInk : MenuTeal);
            }

            MenuBack();
            if (leg == ShiftLeg.Reflow && state.ReflowBest > 0)
                MenuLink("chapter-pressure", "困难模式", "chapters:pressure", new Rect(left + 770, MenuFooter, 150, 40), 20.5f);
            MenuLink("chapter-jobs", "其他模式", "chapters:jobs", new Rect(left + 944, MenuFooter, 158, 40), 20.5f);
            bool main = leg == DemoGame.CampaignEntry(state.GearSettings);
            bool cleared = (state.GearSettings.Workshop.PaidStages & (1 << state.ChapterPick)) != 0;
            var start=new Rect(left+1152,MenuFooter-16,316,62);
            Register("chapter-play",start,"chapters:play");
            float hover=FocusAmount("chapter-play");
            BrassPanel(start,hover);
            draw.Fill(new Rect(start.x+3,start.y+3,310,56),Color.Lerp(Brass,Hex(0xE6C487),hover));
            displayType.Label(main?"继续闯关":"练习本关",start,26,StampInk,TextSide.Center,tracking:2);
        }

        private void PaintStageDossier(ShiftLeg leg, int chapterIndex, bool approach)
        {
            int stageNum = chapterIndex + 1;
            bool milestone = stageNum % 5 == 0;
            WorkshopProgress progress = state.GearSettings.Workshop;
            bool cleared = (progress.PaidStages & (1 << chapterIndex)) != 0;
            int firstParts = WorkshopProgress.StageReward(stageNum);
            var boss = DemoGame.BossForStage(stageNum);
            bool practice = leg != DemoGame.CampaignEntry(state.GearSettings);

            float x = left + 1094;
            float y = top + 148;
            float w = 376;
            draw.Feather(new Rect(x - 54, y - 40, w + 96, 510), Alpha(Black, .72f));

            // 1. Sector Classification + Accent Hairline
            displayType.Label(practice ? "单关练习" : milestone ? "双倍奖励" : "主线关卡", new Rect(x, y, 220, 28), 18f,
                milestone ? MenuAmber : MenuTeal, tracking: 2.0f, shadow: true);
            draw.Stroke(new Vector2(x, y + 36), new Vector2(x + 92, y + 36), 2f, milestone ? MenuAmber : MenuTeal);

            if (practice)
            {
                displayType.Label("练习不计进度", new Rect(x,y+65,w,44),26,MenuPaper,shadow:true);
            }
            else
            {
                if (materialIcon != null)
                    draw.ArtRegion(materialIcon, new Rect(x-4,y+54,68,68), new Rect(0,0,1,1), Color.white);
                displayType.Label(cleared ? "已领取" : "+"+firstParts, new Rect(x+80,y+48,168,56),
                    cleared ? 28 : 46, cleared ? MenuTeal : MenuAmber,shadow:true);
                type.Label("首通零件", new Rect(x+226,y+64,144,28),18,MenuPaper);
            }
            draw.Fill(new Rect(x,y+142,w,1f),Alpha(MenuPaper,.18f));
            string tip = DemoGame.PlantFor(stageNum).Tip;
            displayType.Label("场地机关", new Rect(x,y+162,w,26),18,MenuPaper,tracking:1,shadow:true);
            type.Paint(tip, new Rect(x, y + 196, w, 54), 17.5f, MenuMuted, maxLines: 2, top: true);
            draw.Fill(new Rect(x, y + 266, w, 1f), Alpha(MenuPaper, .18f));
            displayType.Label("本关首领", new Rect(x, y + 286, 120, 24), 16f, MenuMuted, tracking: 1.4f);
            displayType.Label(boss.BossTitle, new Rect(x, y + 314, w, 34), 21f, MenuPaper, shadow: true);

            type.Label($"持有零件  {progress.Parts}", new Rect(x, y + 372, w, 26), 18f, MenuAmber);
        }

        private void PaintChapterReceipt(bool success)
        {
            ShiftLeg leg = state.ShiftLeg;
            bool last = leg == ShiftLeg.LastDeparture && success && !state.Practice;
            bool next = success && !state.Practice && !last;
            bool select = state.Practice && !next;
            ReceiptSubject(!success ? "挑战失败" : last ? "主线通关" : "过关");
            float x = MenuLeft;
            float elapsed = last ? state.ShiftTime : state.ChapterTime;
            bool record = success && (state.YardOrder?.NewBest == true || state.Expansion?.NewTime == true ||
                state.Reflow?.NewTime == true || last && state.ShiftRecord);
            ReceiptRunDetails(elapsed, ShiftTicket.Place(leg), record);
            if (success && state.YardOrder != null)
            {
                ReceiptDetails();
                type.Paint("得分 " + ReceiptScore(state.YardOrder.Total), new Rect(x + 356, top + 387, 200, 36), 28, MenuPaper);
            }
            if (success && state.StageParts > 0)
                PaintMaterialReward(state.StageParts);
            string target = next ? "next_level" : select ? "chapters:open" : last ? "workshop" : "retry";
            string label = next ? "下一关" : select ? "返回选关" : last ? "返回主菜单" : "重试";
            ReceiptActions();
            if (success && leg == ShiftLeg.Shear)
            {
                MenuPrimary("outcome-primary", "下一关", "press:gate", new Rect(x, top + 500, 320, 64), MillGlyph.Routes);
                MenuLink("outcome-retry", "重试", "retry", new Rect(x + 345, top + 514, 110, 42));
                MenuLink("outcome-secondary", select ? "返回选关" : "返回主菜单", select ? "chapters:open" : "workshop", new Rect(x + 460, top + 514, 176, 42));
                if (!state.Practice) MenuLink("outcome-equipment", "装备", "@equipment", new Rect(x + 650, top + 514, 105, 42));
                return;
            }
            MenuPrimary("outcome-primary", label, target, new Rect(x, top + 500, 320, 64), MillGlyph.Routes);
            var secondary = new Rect(x + 366, top + 514, 222, 42);
            if (select) MenuLink("outcome-retry", "重试", "retry", secondary);
            else if (!last) MenuLink("outcome-secondary", "返回主菜单", "workshop", secondary);
            if (success && !state.Practice)
                MenuLink("outcome-equipment", "装备", "@equipment", new Rect(x + (last ? 366 : 601), top + 514, 128, 42));
        }
    }
}
