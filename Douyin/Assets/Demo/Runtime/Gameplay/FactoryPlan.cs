using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal enum FactoryTheme { Power, Steam, Rail, Dispatch }
    internal enum FactoryMedal { Clean, Intact, Fast, Express, Freight }
    internal enum FactoryJob { Breakers, Panel, Sync, Carry, Hold, Press, Fight, Escort, Fork, Tow }
    internal enum FactoryContact { Ram, Bank, Burst }

    internal readonly struct FactoryCrew
    {
        internal readonly string Posts;
        internal readonly EnemyRole[] Roles;

        internal FactoryCrew(string posts, EnemyRole[] roles)
        {
            if (posts.Length != roles.Length) throw new ArgumentException("Each enemy needs a post.");
            Posts = posts;
            Roles = roles;
        }
    }

    internal sealed class FactoryStep
    {
        internal readonly FactoryJob Job;
        internal readonly string Sites;
        internal readonly float Seconds;
        internal readonly FactoryContact Contact;
        internal readonly int Bank;
        internal string Doors = "";
        internal string Alternate = "";
        internal string Switches = "";
        internal FactoryCrew Crew = new FactoryCrew("", Array.Empty<EnemyRole>());
        internal FactoryCrew Later = new FactoryCrew("", Array.Empty<EnemyRole>());
        internal FactoryCrew AlternateCrew = new FactoryCrew("", Array.Empty<EnemyRole>());
        internal EnemyRole PressRole = EnemyRole.Chaser;
        internal float Repair;

        internal FactoryStep(FactoryJob job, string sites, float seconds = 0f, int bank = 0,
            FactoryContact contact = FactoryContact.Ram)
        {
            Job = job;
            Sites = sites;
            Seconds = seconds;
            Bank = bank;
            Contact = contact;
        }

        internal FactoryStep Open(string doors) { Doors = doors; return this; }
        internal FactoryStep With(string posts, params EnemyRole[] roles) { Crew = new FactoryCrew(posts, roles); return this; }
        internal FactoryStep Then(string posts, params EnemyRole[] roles) { Later = new FactoryCrew(posts, roles); return this; }
        internal FactoryStep Aid(float health) { Repair = health; return this; }
    }

    internal sealed class FactoryPlan
    {
        internal const float Cell = 2.1f;
        internal readonly ShiftLeg Leg;
        internal readonly string Name, Order, Extra;
        internal readonly FactoryTheme Theme;
        internal readonly FactoryMedal Medal;
        internal readonly float Limit;
        internal readonly string[] Map;
        internal readonly FactoryStep[] Steps;
        private readonly Dictionary<char, Vector3> sites = new Dictionary<char, Vector3>();

        private FactoryPlan(ShiftLeg leg, string name, string order, FactoryTheme theme,
            FactoryMedal medal, string extra, float limit, string[] map, params FactoryStep[] steps)
        {
            Leg = leg;
            Name = name;
            Order = order;
            Theme = theme;
            Medal = medal;
            Extra = extra;
            Limit = limit;
            Map = map;
            Steps = steps;
            for (int z = 0; z < map.Length; z++)
                for (int x = 0; x < map[z].Length; x++)
                    if (char.IsLetterOrDigit(map[z][x])) sites.Add(map[z][x], Tile(x, z));
        }

        internal static Vector3 Tile(int x, int z) => new Vector3((x - 6) * Cell, 0, (4 - z) * Cell);
        internal Vector3 At(char key) => sites[key];
        internal static FactoryPlan For(ShiftLeg leg)
        {
            int index = (int)leg - (int)ShiftLeg.Distribution;
            return index >= 0 && index < Plans.Length ? Plans[index] : null;
        }

        private static FactoryStep Breakers(string sites) => new FactoryStep(FactoryJob.Breakers, sites);
        private static FactoryStep Panel(char at, int bank, string doors = "", string posts = "", params EnemyRole[] enemies) =>
            new FactoryStep(FactoryJob.Panel, at.ToString(), bank: bank).Open(doors).With(posts, enemies);
        private static FactoryStep Sync(string sites, float time, string doors, string posts, params EnemyRole[] enemies) =>
            new FactoryStep(FactoryJob.Sync, sites, time).Open(doors).With(posts, enemies);
        private static FactoryStep Carry(string sites, float time, string doors, string posts, params EnemyRole[] enemies) =>
            new FactoryStep(FactoryJob.Carry, sites, time).Open(doors).With(posts, enemies);
        private static FactoryStep Hold(char at, float time, string posts, params EnemyRole[] enemies) =>
            new FactoryStep(FactoryJob.Hold, at.ToString(), time).With(posts, enemies);
        private static FactoryStep Press(string sites, float trapTime, string doors, EnemyRole role = EnemyRole.Chaser) =>
            new FactoryStep(FactoryJob.Press, sites, trapTime) { Doors = doors, PressRole = role };
        private static FactoryStep Fight(char at, string doors, string posts, params EnemyRole[] enemies) =>
            new FactoryStep(FactoryJob.Fight, at.ToString()).Open(doors).With(posts, enemies);
        private static FactoryStep Escort(string path, string doors, string posts, params EnemyRole[] enemies) =>
            new FactoryStep(FactoryJob.Escort, path).Open(doors).With(posts, enemies);
        private static FactoryStep Switch(string path, string alternate, string switches, string posts, EnemyRole[] crew,
            string alternatePosts, EnemyRole[] alternateCrew) =>
            new FactoryStep(FactoryJob.Escort, path)
            {
                Alternate = alternate,
                Switches = switches,
                AlternateCrew = new FactoryCrew(alternatePosts, alternateCrew)
            }.With(posts, crew);
        private static FactoryStep Fork(string sites, FactoryContact contact, float time = 0f) =>
            new FactoryStep(FactoryJob.Fork, sites, time, contact: contact);
        private static FactoryStep Tow(string sites, string posts, params EnemyRole[] enemies) =>
            new FactoryStep(FactoryJob.Tow, sites).With(posts, enemies);

        // # is solid, a–b are shutters, ^ and ~ are hazard banks, | is the flight baffle.
        // Letters locate devices and destinations. Digits place the enemies in a crew.
        internal static readonly FactoryPlan[] Plans =
        {
            new FactoryPlan(ShiftLeg.Distribution, "配电间", "给设备送电，守住供电区", FactoryTheme.Power,
                FactoryMedal.Clean, "送电不停，且不踩通电的格栅", 0f, new[]
                {
                    ".....3X......",
                    "..##....4##..",
                    "......C...2..",
                    "...1#...#....",
                    ".............",
                    "###^#####~###",
                    ".............",
                    "...A.....B...",
                    "......S......",
                }, Breakers("AB"), Hold('C', 12.5f, "12", EnemyRole.CableHound, EnemyRole.ArcSpider)
                    .Then("34", EnemyRole.Chaser, EnemyRole.Shield)),
            new FactoryPlan(ShiftLeg.SteamHall, "蒸汽走廊", "绕开蒸汽，击败首领", FactoryTheme.Steam,
                FactoryMedal.Clean, "关完两道阀，全程没被蒸汽烫到", 0f, new[]
                {
                    "......3..4.X.",
                    ".........B.2.",
                    "#######~~####",
                    "#######a#####",
                    ".....##......",
                    "....A..1.....",
                    "###^^########",
                    ".............",
                    "..S..........",
                }, Panel('A', 1, "a", "1", EnemyRole.CableHound), Panel('B', 2, "", "2", EnemyRole.KilnCrawler),
                Fight('B', "", "34", EnemyRole.ArcSpider, EnemyRole.Shield)),
            new FactoryPlan(ShiftLeg.BatteryStore, "电池库", "把电池送到接线台", FactoryTheme.Power,
                FactoryMedal.Intact, "两块电池都没掉", 0f, new[]
                {
                    ".............",
                    ".............",
                    "..##..2.B.C..",
                    ".............",
                    "####^#####a##",
                    ".....##...3..",
                    ".........~~..",
                    ".SA.1...4..DX",
                    ".............",
                }, Carry("AB", 0, "a", "12", EnemyRole.ClampWalker, EnemyRole.Gunner),
                Carry("CD", 0, "", "34", EnemyRole.Shield, EnemyRole.CableHound)),
            new FactoryPlan(ShiftLeg.HydraulicPress, "液压压机", "用压机开路，把冷箱运出去", FactoryTheme.Steam,
                FactoryMedal.Intact, "两次落锤命中，冷箱也没跌落", 0f, new[]
                {
                    "..G....~.....",
                    ".....##~.1...",
                    ".......~.E.F.",
                    "........D.H.X",
                    "########a####",
                    "....C........",
                    "....B.A......",
                    ".......##....",
                    "..S..........",
                }, Press("ABC", 2.5f, "a"), Press("DEF", 2.25f, "", EnemyRole.ClampWalker),
                Carry("GH", 12.5f, "", "1", EnemyRole.Dasher)),
            new FactoryPlan(ShiftLeg.PumpRoom, "冷却泵房", "启动冷却泵", FactoryTheme.Steam,
                FactoryMedal.Intact, "第一次就接上回流，稳住出水口", 0f, new[]
                {
                    "......#..3..X",
                    "..........C..",
                    "......#...2..",
                    "......#......",
                    "...A.^^^.B...",
                    "......^..1...",
                    "......#...#..",
                    "..S...#...#..",
                    "......#......",
                }, Sync("AB", 5.6f, "", "1", EnemyRole.Dasher),
                Hold('C', 9.5f, "2", EnemyRole.KilnCrawler).Aid(18f),
                Fight('C', "", "3", EnemyRole.PumpSentinel)),
            new FactoryPlan(ShiftLeg.ServiceTunnel, "地沟检修道", "把冷箱送过排气口", FactoryTheme.Steam,
                FactoryMedal.Intact, "冷箱没摔坏，也没过热", 0f, new[]
                {
                    ".........2...",
                    ".....#....B.X",
                    ".......1.....",
                    "..###.^......",
                    "#.####^######",
                    "....#..^.....",
                    ".......#.....",
                    "..A..........",
                    ".S...........",
                }, Carry("AB", 9.2f, "", "12", EnemyRole.ClampWalker, EnemyRole.Gunner)),
            new FactoryPlan(ShiftLeg.WeldBay, "焊装区", "先拆维修蜂，再清焊装区", FactoryTheme.Dispatch,
                FactoryMedal.Fast, "90 秒内打通两间车间", 90f, new[]
                {
                    "........4..X.",
                    "...##.6..#...",
                    "..##....B....",
                    "...........5.",
                    "########a####",
                    "...##1.2...#.",
                    ".....A....3..",
                    ".......##....",
                    "..S..........",
                }, Fight('A', "a", "123", EnemyRole.Repair, EnemyRole.CableHound, EnemyRole.ArcSpider).Aid(30f),
                Fight('B', "", "45", EnemyRole.Carrier, EnemyRole.ClampWalker)
                    .Then("64", EnemyRole.KilnCrawler, EnemyRole.Repair)),
            new FactoryPlan(ShiftLeg.BackupPower, "备用电源间", "守到备用电源充满", FactoryTheme.Power,
                FactoryMedal.Intact, "一次充满，充电后没掉过进度", 0f, new[]
                {
                    ".......X.....",
                    "######a######",
                    "...##.2.##...",
                    "....4..5..~..",
                    "..#...A.1.~..",
                    "..#.....3.~..",
                    "...#^^^..#...",
                    ".............",
                    ".S...........",
                }, Hold('A', 16f, "123", EnemyRole.CableHound, EnemyRole.ArcSpider, EnemyRole.Chaser)
                    .Then("45", EnemyRole.ClampWalker, EnemyRole.Repair).Open("a")),
            new FactoryPlan(ShiftLeg.HotFreight, "热件转运道", "护送货车穿过喷口", FactoryTheme.Rail,
                FactoryMedal.Freight, "货车到站时至少剩 80% 耐久", 0f, new[]
                {
                    ".............",
                    "...........4X",
                    "........C..D.",
                    "........~..#.",
                    ".###.##.~3.#.",
                    ".....##.~....",
                    ".A..^^^2B....",
                    ".S...1.......",
                    ".............",
                }, Escort("ABCD", "", "12", EnemyRole.CableHound, EnemyRole.RailCrab)
                    .Then("34", EnemyRole.KilnCrawler, EnemyRole.Gunner)),
            new FactoryPlan(ShiftLeg.BreakerHall, "总闸房", "夺下总闸，限时送电", FactoryTheme.Power,
                FactoryMedal.Intact, "三道闸一次接通", 0f, new[]
                {
                    ".............",
                    "............X",
                    "....#...~.D5.",
                    "#########~###",
                    ".......3C.4..",
                    "######a######",
                    "....B^^.2....",
                    "...A..#......",
                    "..S.1........",
                }, Fight('A', "a", "12", EnemyRole.ClampWalker, EnemyRole.ArcSpider),
                Sync("BCD", 7.4f, "", "34", EnemyRole.CableHound, EnemyRole.Gunner).Aid(24f),
                Fight('D', "", "5", EnemyRole.SwitchWarden)),
            new FactoryPlan(ShiftLeg.RamLane, "货叉试车道", "连撞三台，换道再跑一轮", FactoryTheme.Rail,
                FactoryMedal.Fast, "33 秒内完成两轮连撞", 33f, new[]
                {
                    ".............",
                    "...E....1....",
                    ".........C..X",
                    "..###.....D..",
                    "....F.##.....",
                    ".........B...",
                    "....A........",
                    "..S....#.....",
                    ".............",
                }, Fork("ABC", FactoryContact.Ram, 11f),
                Fork("DEF", FactoryContact.Ram, 13f).With("1", EnemyRole.Gunner)),
            new FactoryPlan(ShiftLeg.ReboundLane, "反弹试车间", "借墙弹回，打中移动靶", FactoryTheme.Rail,
                FactoryMedal.Intact, "两轮都一投命中", 0f, new[]
                {
                    ".............",
                    ".##.....|....",
                    "........|....",
                    "........|....",
                    "........|....",
                    "........|....",
                    "....S.....X..",
                    "..##...##....",
                    ".............",
                }, Fork("", FactoryContact.Bank), Fork("", FactoryContact.Bank)),
            new FactoryPlan(ShiftLeg.BlastBay, "隔墙爆震场", "利用爆震，隔墙打中两台靶", FactoryTheme.Rail,
                FactoryMedal.Intact, "两轮各一投，墙后两次都没受伤", 0f, new[]
                {
                    ".............",
                    "........|....",
                    "........|....",
                    "........|....",
                    "........|....",
                    "..S.....|....",
                    "..........X..",
                    "..##....##...",
                    ".............",
                }, Fork("", FactoryContact.Burst), Fork("", FactoryContact.Burst)),
            new FactoryPlan(ShiftLeg.SwitchYard, "道岔站", "接通道岔，选择近路或绕行", FactoryTheme.Rail,
                FactoryMedal.Express, "走近道，货车到站至少剩 80% 耐久", 0f, new[]
                {
                    "......3......",
                    "..D......4E..",
                    "....#####....",
                    ".I..1...2....",
                    "..A.^^B^^.C..",
                    "..F..........",
                    "....G####..X.",
                    ".HS...##.....",
                    ".............",
                }, Sync("HI", 6.8f, "", ""),
                Switch("ABC", "ADEC", "FG", "12", new[] { EnemyRole.ClampWalker, EnemyRole.KilnCrawler },
                    "34", new[] { EnemyRole.ArcSpider, EnemyRole.CableHound })),
            new FactoryPlan(ShiftLeg.TransferStation, "双轨中转站", "护送两辆货车", FactoryTheme.Rail,
                FactoryMedal.Fast, "110 秒内送到两辆车", 110f, new[]
                {
                    ".............",
                    ".X....##3...6",
                    "..D4~~....EF.",
                    "........5....",
                    "###########~#",
                    "......1....C.",
                    "..A.^^....B..",
                    ".S...##..2...",
                    ".............",
                }, Escort("AB", "", "12", EnemyRole.ArcSpider, EnemyRole.Dasher),
                Sync("CF", 6.1f, "", "3", EnemyRole.CableHound).Aid(22f),
                Fight('F', "", "6", EnemyRole.FreightHook),
                Escort("ED", "", "45", EnemyRole.ClampWalker, EnemyRole.Repair)),
            new FactoryPlan(ShiftLeg.ControlRoom, "控制室", "合闸，守住控制室", FactoryTheme.Power,
                FactoryMedal.Intact, "一次合闸，守控制台时没掉进度", 0f, new[]
                {
                    "......X......",
                    "......3......",
                    "....5.C.4....",
                    "...##...##...",
                    "...#..1..#...",
                    "####a###b####",
                    "..A.^^^~~.B..",
                    ".......2.....",
                    "......S......",
                }, Sync("AB", 5f, "ab", "2", EnemyRole.Dasher),
                Hold('C', 12.4f, "13", EnemyRole.ArcSpider, EnemyRole.Repair)
                    .Then("45", EnemyRole.CableHound, EnemyRole.RailCrab)),
            new FactoryPlan(ShiftLeg.MaintenanceShed, "保养车间", "护车入库，再搬走零件", FactoryTheme.Dispatch,
                FactoryMedal.Intact, "车没退回，零件没掉", 0f, new[]
                {
                    ".............",
                    "...##.3......",
                    "..B..^.C.D...",
                    "...2.......5.",
                    ".1^########..",
                    "..........4..",
                    "..A.##..#~E.X",
                    ".S...........",
                    ".............",
                }, Escort("ABC", "", "12", EnemyRole.ClampWalker, EnemyRole.Repair)
                    .Then("3", EnemyRole.ArcSpider),
                Carry("DE", 0, "", "45", EnemyRole.BellowsMoth, EnemyRole.CableHound)),
            new FactoryPlan(ShiftLeg.MagnetDeck, "磁运平台", "破甲后拖铁机绕墙", FactoryTheme.Dispatch,
                FactoryMedal.Fast, "40 秒内把同一台铁机拖过两座垫", 40f, new[]
                {
                    "...........X.",
                    ".............",
                    "...##..C2#...",
                    ".............",
                    "######.~.####",
                    ".....#...#...",
                    "...A.^.B1....",
                    "..S..........",
                    ".............",
                }, Tow("ABC", "12", EnemyRole.Repair, EnemyRole.ClampWalker)),
            new FactoryPlan(ShiftLeg.PressureLab, "耐压试验间", "压掉堵门的铁机，再泄压", FactoryTheme.Steam,
                FactoryMedal.Clean, "没被蒸汽烫到，泄压没掉过进度", 0f, new[]
                {
                    "...........X.",
                    "....##..1.3..",
                    ".........D.2.",
                    ".......~~~...",
                    "#######a#####",
                    "....C........",
                    "....B.A..##..",
                    ".............",
                    "..S..........",
                }, Press("ABC", 2.4f, "a", EnemyRole.RailCrab),
                Hold('D', 12f, "12", EnemyRole.KilnCrawler, EnemyRole.CableHound)
                    .Then("3", EnemyRole.ArcSpider)),
            new FactoryPlan(ShiftLeg.LastDeparture, "末班发车站", "击倒调车机，护送末班车", FactoryTheme.Dispatch,
                FactoryMedal.Freight, "货车到站至少剩 80%，中途没退回", 0f, new[]
                {
                    ".............",
                    "..##.....#3.X",
                    "..E..F~~..G6.",
                    "..4##..5D..#.",
                    ".........2...",
                    "########a####",
                    "....B^^...C..",
                    "...A....1....",
                    "..S..........",
                }, Panel('A', 0), Sync("BC", 5.5f, "a", "1", EnemyRole.Dasher),
                Fight('D', "", "23", EnemyRole.NightShunter, EnemyRole.Repair).Aid(42f),
                Escort("EFG", "", "45", EnemyRole.ClampWalker, EnemyRole.KilnCrawler)
                    .Then("6", EnemyRole.Carrier)),
        };
    }
}
