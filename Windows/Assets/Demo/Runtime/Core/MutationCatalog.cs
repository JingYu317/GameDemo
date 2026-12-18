using System;
using System.Collections.Generic;

namespace NightShift
{
	public static class MutationCatalog
	{
		private static readonly MutationDefinition[] Definitions = new MutationDefinition[12]
		{
			new MutationDefinition("saw_return", ModuleKind.Saw, "返程切割", "锯片飞回来，再锯一遍。", "分裂锯片也会回收"),
			new MutationDefinition("saw_bounce", ModuleKind.Saw, "沿墙反弹", "锯片碰墙能弹两次。", "返程锯片不再反弹"),
			new MutationDefinition("saw_split", ModuleKind.Saw, "分裂锯片", "一发变三片，每片打出 65% 伤害。", "保留返程与反弹"),
			new MutationDefinition("saw_orbit", ModuleKind.Saw, "短时环绕", "每次开火，多一片锯绕着你转。", "护身锯独立命中，避免重复扣血"),
			new MutationDefinition("arc_chain", ModuleKind.Arc, "跳电", "再电两台，每跳保留 75% 伤害。", "同一次电流不会重复跳中目标"),
			new MutationDefinition("arc_overload", ModuleKind.Arc, "弱点过载", "打中没甲的敌人，旁边的也挨电。", "破甲后保留敌人，先拆模块再收尾"),
			new MutationDefinition("arc_pierce", ModuleKind.Arc, "蓄力穿透", "每第三发都能打穿一排。", "穿透束仍可触发跳电"),
			new MutationDefinition("arc_field", ModuleKind.Arc, "余电场", "在目标脚下放电 1.4 秒。", "每个电场独立计时，同源不叠伤"),
			new MutationDefinition("grenade_sticky", ModuleKind.Grenade, "磁吸引信", "榴弹粘住敌人，跟着它炸。", "吸附目标死亡后落在原地引爆"),
			new MutationDefinition("grenade_double", ModuleKind.Grenade, "延时双响", "隔 0.3 秒再炸一次，威力 55%。", "二次爆炸不再产生新的二次爆炸"),
			new MutationDefinition("grenade_fragments", ModuleKind.Grenade, "碎片散射", "炸开时，碎片朝八个方向飞。", "碎片不会递归生成新碎片"),
			new MutationDefinition("grenade_quickfuse", ModuleKind.Grenade, "连锁引信", "炸倒敌人，下一颗少等 45% 就炸。", "每次加速只消耗一层，最多储存一层")
		};

		public static IList<MutationDefinition> All => Array.AsReadOnly(Definitions);

		public static MutationDefinition Find(string id)
		{
			if (id == null)
			{
				return null;
			}
			for (int i = 0; i < Definitions.Length; i++)
			{
				if (string.Equals(Definitions[i].Id, id, StringComparison.Ordinal))
				{
					return Definitions[i];
				}
			}
			return null;
		}
	}
}
