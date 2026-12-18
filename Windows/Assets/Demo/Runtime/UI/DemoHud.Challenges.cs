using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private void PaintChallenges()
        {
            dispatch?.HideMenuPanel();
            MenuBackdrop(860, 740, .80f);
            MenuSection("挑战");

            float x = MenuLeft;
            const float w = 342f;
            Heading("守卫货门", new Rect(x - 2, top + 186, 360, 78), 64);
            TealBadge(new Rect(x + 286, top + 208, 108, 34), "10 波守卫", 16f);
            IndustrialRule(x, top + 276, 420, true);

            string desc = state.DefenseBestWave > 0
                ? $"最高守住 {state.DefenseBestWave} 波   /   {state.DefenseBestScore} 分"
                : "击退多波失控机群，波次间隙可修门或领补给。";
            draw.Fill(new Rect(x, top + 298, 4f, 24), MenuAmber);
            type.Paint(desc, new Rect(x + 14, top + 292, 500, 40), 21f, MenuPaper);

            MenuPrimary("challenge-defend", "开始挑战", "challenge:defend",
                new Rect(x, top + 364, w, 62), MillGlyph.Shield);

            displayType.Label("其他挑战", new Rect(x, top + 462, 200, 26), 17.5f, MenuMuted, tracking: 1.8f);
            IndustrialRule(x, top + 492, w, false);
            MenuLatch("challenge-recovery", "限时回收", "recovery:setup",
                new Rect(x, top + 508, w, 56), false, MillGlyph.Recovery);
            MenuLatch("challenge-breaker", "拆件挑战", "breaker:board",
                new Rect(x, top + 574, w, 56), false, MillGlyph.Equipment);

            MenuBack();
        }

        private void PaintDefenseGauge()
        {
            DefenseRun run = state.Defense;
            float x = CombatInset;
            var rail = new Rect(x + 1, 61, 181, 5);
            draw.Feather(new Rect(x - 35, 23, 251, 74), Alpha(GaugeDark, .83f));
            Color signal = run.Integrity > 34 ? MenuTeal : Red;
            type.Paint("货门", new Rect(x, 31, 70, 26), 18, GaugePaper);
            type.Paint($"{Mathf.CeilToInt(run.Integrity)}%", new Rect(x + 98, 31, 84, 26), 17, signal, TextSide.Right);
            GaugeRail(rail, run.Integrity * .01f, signal);
            if (run.Resting && state.GateAction == null)
                YardMark(DefenseRun.Gate, "补给点", MenuTeal);
        }

        private void PaintDefenseReceipt(bool won)
        {
            ReceiptSubject(won ? "防卫成功" : "挑战结束");
            float x = MenuLeft;
            ReceiptDetails();
            type.Paint("守卫货门", new Rect(x, top + 328, 360, 43), 27, MenuMuted);
            type.Paint($"{state.Defense.Cleared} / {DefenseRun.WaveCount} 波　·　{ReceiptScore(state.Defense.Score)} 分",
                new Rect(x, top + 372, 600, 53), 35, MenuPaper);
            ReceiptActions();
            MenuPrimary("outcome-primary", "再来一局", "retry", new Rect(x, top + 477, 286, 64), MillGlyph.Shield);
            MenuLink("outcome-secondary", "返回挑战", "challenge:open", new Rect(x + 324, top + 488, 238, 47));
        }
    }
}
