using UnityEngine;

namespace NightShift
{
    public enum BossSkillKind
    {
        HydraulicShockSlam = 0,   // Staggered industrial press impacts
        ScissorCrossSlash = 1,    // Twin intersecting razor blade waves + boomerang fan
        MoltenVolcanoRain = 2,    // Erupting magma craters + lobbed slag meteors
        TeslaArcFence = 3,        // High-voltage lightning pylons + forked arc grid
        CryoFrostBreath = 4,      // Frost sweep or glacial wall
        JuggernautBullRush = 5,   // Telegraphed physical ram
        SonicResonanceRing = 6,   // Expanding acoustic rings with relief openings
        RailgunSnipeLance = 7,    // Locked-on high-velocity orbital railgun beam
        EarthquakeFissure = 8,    // Sequential linear ground fissure eruption toward player
        AcidGeyserDeluge = 9,     // Boiling corrosive geysers + toxic pool splash
        SteamCycloneVortex = 10,  // Spinning pressurized turbine cyclone + radial steam jets
        GravitySingularity = 11,  // Inward gravity pull + orbiting debris collapse
        VolumetricLaserGrid = 12, // Laser lanes with staggered discharge
        PlasmaGatlingFan = 13     // Rapid sweeping high-caliber energy barrage fan
    }

    public readonly struct BossKit30
    {
        public readonly int Stage;
        public readonly string BossTitle;
        public readonly string Skill1Name;
        public readonly string Skill2Name;
        public readonly string UltName;
        public readonly BossSkillKind Skill1;
        public readonly BossSkillKind Skill2;
        public readonly BossSkillKind Ult;
        public readonly Color Primary;
        public readonly Color Secondary;
        public readonly Color SmokeTint;
        public readonly Color Core;
        public readonly int BeamCount;
        public readonly int BulletPattern; // 0=Ring, 1=TwinHelix, 2=ConeFan, 3=CrossVolley, 4=SpiralWave

        public BossKit30(int stage, string title, string s1n, string s2n, string un,
            BossSkillKind s1, BossSkillKind s2, BossSkillKind u,
            Color pri, Color sec, Color smoke, Color core, int beams, int bulletPat)
        {
            Stage = stage; BossTitle = title; Skill1Name = s1n; Skill2Name = s2n; UltName = un;
            Skill1 = s1; Skill2 = s2; Ult = u;
            Primary = pri; Secondary = sec; SmokeTint = smoke; Core = core;
            BeamCount = beams; BulletPattern = bulletPat;
        }
    }

    public sealed partial class DemoGame
    {
        private static readonly BossKit30[] Kits30 = BuildAll30BossKits();

        internal static BossKit30 BossForStage(int stage) => Kits30[Mathf.Clamp(stage - 1, 0, Kits30.Length - 1)];

        internal BossKit30 CurrentBossKit30
        {
            get
            {
                int legNum = ShiftRoute.Number(shiftLeg);
                int s = legNum >= 1 && legNum <= 30 ? legNum : CampaignMachineModel.ActiveStageNumber;
                return BossForStage(s);
            }
        }

        private static BossKit30[] BuildAll30BossKits()
        {
            // Stable campaign indices, short HUD titles and slot labels.
            return new BossKit30[]
            {
                // S01 分拣场
                new BossKit30(1, "铁牛", "液压三连锤", "重装冲撞", "地面震裂",
                    BossSkillKind.HydraulicShockSlam, BossSkillKind.JuggernautBullRush, BossSkillKind.EarthquakeFissure,
                    new Color(1.00f, 0.24f, 0.06f), new Color(1.00f, 0.64f, 0.10f), new Color(0.16f, 0.10f, 0.09f), new Color(1.00f, 0.94f, 0.78f), 2, 0),
                // S02 剪切车间
                new BossKit30(2, "断钢螳螂", "双刃回旋", "锯齿弹幕", "十字切割",
                    BossSkillKind.ScissorCrossSlash, BossSkillKind.PlasmaGatlingFan, BossSkillKind.VolumetricLaserGrid,
                    new Color(0.96f, 0.14f, 0.34f), new Color(1.00f, 0.56f, 0.22f), new Color(0.18f, 0.08f, 0.12f), new Color(1.00f, 0.90f, 0.92f), 2, 2),
                // S03 熔炉线
                new BossKit30(3, "熔炉巨猿", "钢水喷涌", "熔岩裂隙", "炉渣雨",
                    BossSkillKind.MoltenVolcanoRain, BossSkillKind.EarthquakeFissure, BossSkillKind.MoltenVolcanoRain,
                    new Color(1.00f, 0.30f, 0.04f), new Color(1.00f, 0.74f, 0.08f), new Color(0.14f, 0.07f, 0.05f), new Color(1.00f, 0.96f, 0.72f), 3, 4),
                // S04 配电区
                new BossKit30(4, "高压电鳗", "高压围栏", "十字电网", "落雷牢笼",
                    BossSkillKind.TeslaArcFence, BossSkillKind.VolumetricLaserGrid, BossSkillKind.TeslaArcFence,
                    new Color(0.12f, 0.72f, 1.00f), new Color(0.36f, 0.38f, 1.00f), new Color(0.08f, 0.12f, 0.22f), new Color(0.88f, 0.98f, 1.00f), 4, 3),
                // S05 维修车间
                new BossKit30(5, "冰翼蝠", "霜冻横扫", "回旋冰刃", "极寒收缩",
                    BossSkillKind.CryoFrostBreath, BossSkillKind.ScissorCrossSlash, BossSkillKind.GravitySingularity,
                    new Color(0.16f, 0.88f, 1.00f), new Color(0.55f, 0.96f, 1.00f), new Color(0.10f, 0.20f, 0.28f), new Color(0.94f, 1.00f, 1.00f), 3, 2),
                // S06 装卸区
                new BossKit30(6, "装甲犀牛", "折返冲撞", "火力压制", "重锤连砸",
                    BossSkillKind.JuggernautBullRush, BossSkillKind.PlasmaGatlingFan, BossSkillKind.HydraulicShockSlam,
                    new Color(1.00f, 0.16f, 0.18f), new Color(1.00f, 0.54f, 0.12f), new Color(0.18f, 0.09f, 0.08f), new Color(1.00f, 0.92f, 0.84f), 2, 1),
                // S07 隔音仓
                new BossKit30(7, "回声蝉", "共振环", "回声涡流", "真空内爆",
                    BossSkillKind.SonicResonanceRing, BossSkillKind.SteamCycloneVortex, BossSkillKind.GravitySingularity,
                    new Color(0.76f, 0.34f, 1.00f), new Color(0.28f, 0.86f, 1.00f), new Color(0.14f, 0.10f, 0.22f), new Color(0.95f, 0.90f, 1.00f), 3, 0),
                // S08 移动栈桥
                new BossKit30(8, "磁轨巨蟹", "三连点射", "磁极牵引", "栈桥轰炸",
                    BossSkillKind.RailgunSnipeLance, BossSkillKind.GravitySingularity, BossSkillKind.MoltenVolcanoRain,
                    new Color(0.56f, 0.20f, 1.00f), new Color(0.98f, 0.26f, 0.76f), new Color(0.14f, 0.07f, 0.20f), new Color(0.98f, 0.88f, 1.00f), 4, 3),
                // S09 落锤车间
                new BossKit30(9, "千吨落锤", "地面开裂", "双重落锤", "碎石震荡",
                    BossSkillKind.EarthquakeFissure, BossSkillKind.HydraulicShockSlam, BossSkillKind.EarthquakeFissure,
                    new Color(1.00f, 0.44f, 0.08f), new Color(0.92f, 0.18f, 0.10f), new Color(0.16f, 0.10f, 0.07f), new Color(1.00f, 0.94f, 0.80f), 2, 4),
                // S10 熔炉吊装区
                new BossKit30(10, "吊爪蛛王", "交替火网", "钢包倾倒", "熔核内爆",
                    BossSkillKind.VolumetricLaserGrid, BossSkillKind.MoltenVolcanoRain, BossSkillKind.GravitySingularity,
                    new Color(1.00f, 0.20f, 0.04f), new Color(1.00f, 0.62f, 0.06f), new Color(0.18f, 0.06f, 0.04f), new Color(1.00f, 0.95f, 0.74f), 4, 1),
                // S11 电池仓
                new BossKit30(11, "电浆水母", "双脉冲", "高压点射", "短路电网",
                    BossSkillKind.SonicResonanceRing, BossSkillKind.RailgunSnipeLance, BossSkillKind.TeslaArcFence,
                    new Color(0.22f, 0.94f, 0.64f), new Color(0.14f, 0.72f, 1.00f), new Color(0.08f, 0.18f, 0.16f), new Color(0.90f, 1.00f, 0.96f), 3, 0),
                // S12 蒸汽管廊
                new BossKit30(12, "锅炉蜗牛", "蒸汽横喷", "高温冲撞", "爆管气浪",
                    BossSkillKind.SteamCycloneVortex, BossSkillKind.JuggernautBullRush, BossSkillKind.SonicResonanceRing,
                    new Color(0.30f, 0.84f, 1.00f), new Color(0.84f, 0.94f, 1.00f), new Color(0.18f, 0.22f, 0.26f), new Color(0.98f, 1.00f, 1.00f), 2, 2),
                // S13 总闸房
                new BossKit30(13, "断路锹甲", "三角电网", "四向切割", "高压齐射",
                    BossSkillKind.TeslaArcFence, BossSkillKind.VolumetricLaserGrid, BossSkillKind.RailgunSnipeLance,
                    new Color(0.20f, 0.62f, 1.00f), new Color(0.68f, 0.28f, 1.00f), new Color(0.08f, 0.10f, 0.22f), new Color(0.90f, 0.95f, 1.00f), 4, 3),
                // S14 压机区
                new BossKit30(14, "锻压拳王", "左右连拳", "铁屑扫射", "交错冲压",
                    BossSkillKind.HydraulicShockSlam, BossSkillKind.PlasmaGatlingFan, BossSkillKind.HydraulicShockSlam,
                    new Color(1.00f, 0.36f, 0.08f), new Color(1.00f, 0.78f, 0.18f), new Color(0.16f, 0.12f, 0.08f), new Color(1.00f, 0.96f, 0.84f), 2, 4),
                // S15 泵房
                new BossKit30(15, "冰鳐", "冰涡", "冰霜横扫", "寒潮",
                    BossSkillKind.SteamCycloneVortex, BossSkillKind.CryoFrostBreath, BossSkillKind.SonicResonanceRing,
                    new Color(0.10f, 0.82f, 0.96f), new Color(0.42f, 0.96f, 0.88f), new Color(0.08f, 0.18f, 0.24f), new Color(0.92f, 1.00f, 1.00f), 3, 1),
                // S16 排污地沟
                new BossKit30(16, "酸液蟾蜍", "横排喷酸", "酸雾扫射", "酸池漫溢",
                    BossSkillKind.AcidGeyserDeluge, BossSkillKind.PlasmaGatlingFan, BossSkillKind.AcidGeyserDeluge,
                    new Color(0.54f, 0.98f, 0.10f), new Color(0.12f, 0.84f, 0.32f), new Color(0.10f, 0.18f, 0.06f), new Color(0.92f, 1.00f, 0.72f), 2, 0),
                // S17 焊装线
                new BossKit30(17, "焊接巨臂", "十字焊接", "飞刃回旋", "三向切割",
                    BossSkillKind.RailgunSnipeLance, BossSkillKind.ScissorCrossSlash, BossSkillKind.VolumetricLaserGrid,
                    new Color(1.00f, 0.52f, 0.12f), new Color(0.28f, 0.82f, 1.00f), new Color(0.16f, 0.12f, 0.14f), new Color(1.00f, 0.98f, 0.90f), 3, 2),
                // S18 备用机库
                new BossKit30(18, "突击黄蜂", "双联扫射", "装甲冲撞", "燃烧弹雨",
                    BossSkillKind.PlasmaGatlingFan, BossSkillKind.JuggernautBullRush, BossSkillKind.MoltenVolcanoRain,
                    new Color(1.00f, 0.28f, 0.14f), new Color(1.00f, 0.72f, 0.16f), new Color(0.18f, 0.11f, 0.09f), new Color(1.00f, 0.94f, 0.82f), 4, 4),
                // S19 热处理窑
                new BossKit30(19, "焚炉狼", "熔岩分叉", "烈焰涡流", "烈焰雨",
                    BossSkillKind.EarthquakeFissure, BossSkillKind.SteamCycloneVortex, BossSkillKind.MoltenVolcanoRain,
                    new Color(1.00f, 0.18f, 0.06f), new Color(1.00f, 0.50f, 0.08f), new Color(0.16f, 0.06f, 0.05f), new Color(1.00f, 0.92f, 0.72f), 3, 1),
                // S20 变电站
                new BossKit30(20, "雷暴巨蝎", "六柱电牢", "锁钳尾刺", "六向放电",
                    BossSkillKind.TeslaArcFence, BossSkillKind.HydraulicShockSlam, BossSkillKind.VolumetricLaserGrid,
                    new Color(0.18f, 0.76f, 1.00f), new Color(0.76f, 0.32f, 1.00f), new Color(0.08f, 0.10f, 0.22f), new Color(0.92f, 0.98f, 1.00f), 6, 3),
                // S21 冲压主线
                new BossKit30(21, "锤头鲨", "三连横锤", "月牙飞刃", "地面震裂",
                    BossSkillKind.HydraulicShockSlam, BossSkillKind.ScissorCrossSlash, BossSkillKind.EarthquakeFissure,
                    new Color(1.00f, 0.34f, 0.06f), new Color(1.00f, 0.74f, 0.14f), new Color(0.18f, 0.10f, 0.06f), new Color(1.00f, 0.96f, 0.80f), 2, 0),
                // S22 轨运枢纽
                new BossKit30(22, "碾压者", "双向碾压", "三轨齐射", "脱轨震荡",
                    BossSkillKind.JuggernautBullRush, BossSkillKind.RailgunSnipeLance, BossSkillKind.EarthquakeFissure,
                    new Color(0.98f, 0.22f, 0.18f), new Color(1.00f, 0.66f, 0.18f), new Color(0.18f, 0.10f, 0.10f), new Color(1.00f, 0.94f, 0.86f), 3, 2),
                // S23 酸洗池
                new BossKit30(23, "毒伞", "纵排喷酸", "腐蚀飞刃", "强酸涡流",
                    BossSkillKind.AcidGeyserDeluge, BossSkillKind.ScissorCrossSlash, BossSkillKind.GravitySingularity,
                    new Color(0.42f, 0.98f, 0.16f), new Color(0.78f, 0.98f, 0.12f), new Color(0.08f, 0.18f, 0.06f), new Color(0.92f, 1.00f, 0.78f), 4, 4),
                // S24 冷却塔
                new BossKit30(24, "冰凤凰", "冰墙升起", "六向冰阵", "冰爆环",
                    BossSkillKind.CryoFrostBreath, BossSkillKind.VolumetricLaserGrid, BossSkillKind.SonicResonanceRing,
                    new Color(0.18f, 0.90f, 1.00f), new Color(0.36f, 0.60f, 1.00f), new Color(0.08f, 0.16f, 0.26f), new Color(0.95f, 1.00f, 1.00f), 6, 1),
                // S25 磁吸分拣
                new BossKit30(25, "磁星", "黑洞引力", "碎片扫射", "磁极坍缩",
                    BossSkillKind.GravitySingularity, BossSkillKind.PlasmaGatlingFan, BossSkillKind.GravitySingularity,
                    new Color(0.68f, 0.18f, 1.00f), new Color(1.00f, 0.22f, 0.74f), new Color(0.14f, 0.06f, 0.22f), new Color(0.98f, 0.88f, 1.00f), 4, 3),
                // S26 压力舱
                new BossKit30(26, "铁甲龟", "三重音爆", "高压涡流", "重力塌陷",
                    BossSkillKind.SonicResonanceRing, BossSkillKind.SteamCycloneVortex, BossSkillKind.HydraulicShockSlam,
                    new Color(0.24f, 0.88f, 0.92f), new Color(0.96f, 0.44f, 0.24f), new Color(0.14f, 0.18f, 0.22f), new Color(0.96f, 1.00f, 1.00f), 3, 0),
                // S27 中继塔
                new BossKit30(27, "电弧飞蛾", "六向光阵", "激光点射", "电弧封锁",
                    BossSkillKind.VolumetricLaserGrid, BossSkillKind.RailgunSnipeLance, BossSkillKind.TeslaArcFence,
                    new Color(0.96f, 0.16f, 0.56f), new Color(0.32f, 0.84f, 1.00f), new Color(0.18f, 0.06f, 0.16f), new Color(1.00f, 0.92f, 0.98f), 6, 2),
                // S28 极寒冷库
                new BossKit30(28, "冰晶王", "五刃回旋", "霜冻横扫", "冰层开裂",
                    BossSkillKind.ScissorCrossSlash, BossSkillKind.CryoFrostBreath, BossSkillKind.EarthquakeFissure,
                    new Color(0.12f, 0.78f, 1.00f), new Color(0.64f, 0.42f, 1.00f), new Color(0.08f, 0.14f, 0.26f), new Color(0.94f, 0.98f, 1.00f), 4, 4),
                // S29 熔芯炉底
                new BossKit30(29, "熔岩巨龙", "交错熔岩", "六向火轮", "火山喷发",
                    BossSkillKind.EarthquakeFissure, BossSkillKind.VolumetricLaserGrid, BossSkillKind.MoltenVolcanoRain,
                    new Color(1.00f, 0.14f, 0.04f), new Color(1.00f, 0.56f, 0.06f), new Color(0.18f, 0.05f, 0.04f), new Color(1.00f, 0.94f, 0.70f), 6, 1),
                // S30 终班核心
                new BossKit30(30, "失控天使", "六连光炮", "引力坍缩", "轨道熔毁",
                    BossSkillKind.VolumetricLaserGrid, BossSkillKind.GravitySingularity, BossSkillKind.MoltenVolcanoRain,
                    new Color(1.00f, 0.08f, 0.22f), new Color(0.90f, 0.14f, 0.76f), new Color(0.16f, 0.04f, 0.08f), new Color(1.00f, 0.92f, 0.96f), 6, 3),
            };
        }
    }
}
