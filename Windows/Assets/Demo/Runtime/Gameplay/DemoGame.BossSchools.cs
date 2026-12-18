using UnityEngine;

namespace NightShift
{
    public readonly struct BossStageProfile
    {
        public readonly int School; // 0=Molten, 1=Arc, 2=Cryo, 3=Acid, 4=Steam, 5=Gravity, 6=GoldSlam, 7=CrimsonCore
        public readonly Color Primary;
        public readonly Color Secondary;
        public readonly Color Core;
        public readonly Color BeamColor;
        public readonly string Phase2Title;
        public readonly string Phase3Title;
        public readonly string UltName;
        public readonly int CrossBeamCount; // 2, 3, 4, or 6 rotating beams!
        public readonly bool UsesLightningGrid;
        public readonly bool UsesMeteorRain;
        public readonly bool UsesGravityPull;

        public BossStageProfile(int school, Color pri, Color sec, Color core, Color beam,
            string p2, string p3, string ult, int beams, bool lightning, bool meteor, bool gravity)
        {
            School = school; Primary = pri; Secondary = sec; Core = core; BeamColor = beam;
            Phase2Title = p2; Phase3Title = p3; UltName = ult;
            CrossBeamCount = beams; UsesLightningGrid = lightning; UsesMeteorRain = meteor; UsesGravityPull = gravity;
        }
    }

    public sealed partial class DemoGame
    {
        internal BossStageProfile CurrentBossProfile
        {
            get
            {
                BossKit30 kit = CurrentBossKit30;
                int s = kit.Stage;
                int school = (s - 1) % 8;
                return new BossStageProfile(
                    school,
                    kit.Primary,
                    kit.Secondary,
                    kit.Core,
                    kit.Primary,
                    $"第{s}区 ·「{kit.Skill1Name}」强化",
                    $"第{s}区终阶 ·「{kit.UltName}」",
                    kit.UltName,
                    kit.BeamCount,
                    kit.Skill1 == BossSkillKind.TeslaArcFence || kit.Skill2 == BossSkillKind.TeslaArcFence || kit.Ult == BossSkillKind.TeslaArcFence,
                    kit.Skill1 == BossSkillKind.MoltenVolcanoRain || kit.Skill2 == BossSkillKind.MoltenVolcanoRain || kit.Ult == BossSkillKind.MoltenVolcanoRain,
                    kit.Skill1 == BossSkillKind.GravitySingularity || kit.Skill2 == BossSkillKind.GravitySingularity || kit.Ult == BossSkillKind.GravitySingularity
                );
            }
        }
    }
}
