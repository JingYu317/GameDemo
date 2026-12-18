using UnityEngine;

namespace NightShift
{
    public sealed partial class DemoHud
    {
        private void PaintContract()
        {
            Color sky = Alpha(MenuDark, .84f);
            draw.Gradient(new Rect(0, 0, view.x, top + 269), sky, Alpha(MenuDark, .41f),
                Alpha(MenuDark, 0), Alpha(MenuDark, 0));
            draw.Gradient(new Rect(0, top + 595, view.x, view.y - top - 595),
                Alpha(MenuDark, 0), Alpha(MenuDark, 0), Alpha(MenuDark, .97f), Alpha(MenuDark, .98f));

            float x = MenuLeft;
            bool full = state.FullContract;
            bool risk = state.SelectedRoute == "risk";
            Color signal = risk ? MenuTeal : MenuAmber;
            MenuSection("其他模式");

            ProjectChoice("job-furnace", "熔炉装卸", "contract:short",
                new Rect(x, top + 125, 232, 64), !full, MenuAmber);
            ProjectChoice("job-recovery", "夜班回收", "contract:full",
                new Rect(x + 249, top + 125, 236, 64), full, MenuTeal);

            EntranceChoice(full, false, !risk);
            EntranceChoice(full, true, risk);

            string note = full ? (risk ? "接通高压电，多一次改装机会" : "恢复检修回路")
                               : (risk ? "加急 32 秒，工价 400 起。步行迎战重甲铁牛" : "加急 45 秒，工价 300 起。步行敌机火力较弱");
            var notePosition = new Rect(x + 18, top + 653, 549, 42);
            draw.Fill(new Rect(x + 1, notePosition.center.y - 10, 2f, 20), signal);
            type.Paint(note, notePosition, 23, Color.Lerp(MenuPaper, signal, .31f));

            MenuPrimary("deploy", full ? "开始挑战" : "开叉车进去", "deploy", new Rect(x, top + 708, 258, 66),
                full ? MillGlyph.Dispatch : MillGlyph.Loader);
            if (!full)
                MenuLink("deploy-foot", "走路进去", "deploy_foot", new Rect(x + 277, top + 720, 172, 43));
            MenuBack();
            MenuLink("breaker-board", "拆件挑战", "breaker:board", new Rect(left + 973, MenuFooter, 173, 42), 21);
            MenuLink("breakout", "断电抢运", "start_breakout", new Rect(left + 1169, MenuFooter, 156, 42), 21);
            MenuLink("recovery", "限时回收", "recovery:setup", new Rect(left + 1337, MenuFooter, 151, 42), 21);
        }

        private void ProjectChoice(string id, string label, string command, Rect hit, bool active, Color signal)
        {
            Register(id, hit, command);
            float focus = FocusAmount(id);
            float press = pressedId == id ? 1.3f : 0;
            var caption = new Rect(hit.x + 5, hit.y + press, hit.width - 13, hit.height - 5);
            Color ink = active ? MenuPaper : Color.Lerp(MenuMuted, MenuPaper, focus);
            displayType.Label(label, caption, active ? 48 : 41, ink);
            if (active)
            {
                float end = hit.x + 198;
                draw.Gradient(new Rect(hit.x + 5, hit.yMax + 4, end - hit.x, 2f), signal,
                    Alpha(signal, .12f), Alpha(signal, .12f), signal);
            }
            MenuFocus(Inset(hit, 3), focus);
        }

        private void EntranceChoice(bool full, bool live, bool active)
        {
            var plate = new Rect(0, 0, 280, 76);
            draw.Surface = dispatch.EntranceProjection(full, live, plate);
            string id = live ? "risk" : "safe";
            Register(id, Inset(plate, 3), live ? "route:risk" : "route:safe");
            float focus = FocusAmount(id);
            Color signal = live ? MenuTeal : MenuAmber;
            Color ink = active || focus > 0 ? MenuPaper : Hex(0xABBEB4);
            DrawGlyph(live ? MillGlyph.Risk : MillGlyph.Service, new Vector2(71, 37), 30,
                active ? signal : MenuMuted);
            type.Label(live ? "带电通道" : "检修通道", new Rect(95, 11, 127, 52), 28.5f, ink, heavy: active);
            if (active) Checkmark(new Vector2(240, 37), signal);
            MenuFocus(new Rect(46, 11, 213, 54), focus);
            draw.Surface = default;
        }
    }
}
