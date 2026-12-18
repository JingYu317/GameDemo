using System.Linq;

namespace NightShift
{
    internal static class ShiftRoute
    {
        // The enum values are save-file IDs. The physical order of the stations can change.
        private static readonly ShiftLeg[] Original = { ShiftLeg.Yard, ShiftLeg.Shear, ShiftLeg.Rail, ShiftLeg.Prism,
            ShiftLeg.Repair, ShiftLeg.Dock, ShiftLeg.Echo, ShiftLeg.Bridge, ShiftLeg.Bell, ShiftLeg.Reflow };
        internal static readonly ShiftLeg[] Stops = Original.Concat(FactoryPlan.Plans.Select(plan => plan.Leg)).ToArray();
        internal static readonly string[] Orders = new[]
        {
            "清掉两波敌机，击败首领",
            "绕开压床，击败首领",
            "护送轨车穿越高温熔炉带",
            "校准双面反光镜，接通炉门供电",
            "夺回冷却核心，重新并入主泵",
            "击溃重型铁牛，回收动力核心",
            "避开警戒网，夺取核心并撤离",
            "借双段移桥越过深坑，直抵对岸出口",
            "借天车落锤震碎护甲底座，击毁核心",
            "将敌机抛入熔炉，借车间机关瓦解首领"
        }.Concat(FactoryPlan.Plans.Select(plan => plan.Order)).ToArray();
        internal static int Number(ShiftLeg leg) => System.Array.IndexOf(Stops, leg) + 1;
        internal static ShiftLeg Next(ShiftLeg leg)
        {
            int number = Number(leg);
            return number > 0 && number < Stops.Length ? Stops[number] : ShiftLeg.None;
        }
        internal static bool NewBay(ShiftLeg leg) => leg >= ShiftLeg.Shear && leg <= ShiftLeg.Bell;
    }
}
