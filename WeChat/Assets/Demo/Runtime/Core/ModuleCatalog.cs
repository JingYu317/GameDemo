using System;

namespace NightShift
{
	public static class ModuleCatalog
	{
		private static readonly ModuleDefinition[] Definitions = new ModuleDefinition[4]
		{
			new ModuleDefinition(ModuleKind.Rivet, "铆钉枪", "击破黄甲后可以拆卸武器。", 14f, 0.18f, 8f, 30f, 17f, 0.12f, 0f),
			new ModuleDefinition(ModuleKind.Saw, "切割锯", "锯片能穿过一排敌人。", 28f, 0.58f, 20f, 14f, 13f, 0.55f, 0f),
			new ModuleDefinition(ModuleKind.Arc, "电弧线圈", "电近处的敌人，破甲后更疼。", 24f, 0.38f, 14f, 0f, 10f, 0.18f, 0f),
			new ModuleDefinition(ModuleKind.Grenade, "磁吸榴弹", "落地等一会儿，炸一片。", 62f, 0.92f, 28f, 11f, 14f, 2.4f, 0.85f)
		};

		public static ModuleDefinition Get(ModuleKind kind)
		{
			if (kind < ModuleKind.Rivet || (int)kind >= Definitions.Length)
			{
				throw new ArgumentOutOfRangeException("kind");
			}
			return Definitions[(int)kind];
		}

		public static string SupportName(SupportKind kind)
		{
			return kind switch
			{
				SupportKind.Drone => "哨戒无人机", 
				SupportKind.Shield => "应急护盾", 
				SupportKind.Cooler => "冷却器", 
				_ => "未装辅助模块", 
			};
		}
	}
}
