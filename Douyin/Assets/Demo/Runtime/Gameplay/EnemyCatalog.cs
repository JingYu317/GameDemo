using System;

namespace NightShift
{
	public static class EnemyCatalog
	{
		internal static bool IsStationChief(EnemyRole role) =>
			role is EnemyRole.PressForeman or EnemyRole.PumpSentinel or EnemyRole.SwitchWarden
				or EnemyRole.FreightHook or EnemyRole.NightShunter;

		public static EnemyDefinition Get(EnemyRole role, EliteVariant elite = EliteVariant.None)
		{
			EnemyDefinition result;
			switch (role)
			{
			case EnemyRole.Chaser:
				result = Define(role, "搬运残机", 48f, 0f, 3.2f, 9f, 1.1f, 1.2f, ModuleKind.Rivet, hasModule: false, ranged: false);
				break;
			case EnemyRole.Dasher:
				result = Define(role, "巡检突进机", 68f, 16f, 3.8f, 15f, 2.4f, 6f, ModuleKind.Rivet, hasModule: false, ranged: false);
				break;
			case EnemyRole.Gunner:
				result = Define(role, "电焊巡逻机", 88f, 38f, 2.4f, 11f, 1.1f, 10f, ModuleKind.Arc, hasModule: true, ranged: true);
				break;
			case EnemyRole.Shield:
				result = Define(role, "挡板警戒机", 125f, 64f, 1.8f, 18f, 1.7f, 1.7f, ModuleKind.Saw, hasModule: true, ranged: false);
				break;
			case EnemyRole.Repair:
				result = Define(role, "维修蜂", 60f, 12f, 2.7f, 5f, 1.8f, 7f, ModuleKind.Rivet, hasModule: false, ranged: false);
				result.RepairsAllies = true;
				break;
			case EnemyRole.Carrier:
				result = Define(role, "榴弹装载机", 165f, 50f, 1.5f, 23f, 2.1f, 12f, ModuleKind.Grenade, hasModule: true, ranged: true);
				break;
			case EnemyRole.RailCrab:
				result = Define(role, "钳口蟹", 112f, 26f, 2.5f, 19f, 2f, 6.4f, ModuleKind.Saw, false, false);
				break;
			case EnemyRole.BellowsMoth:
				result = Define(role, "风箱蛾", 82f, 14f, 2.8f, 15f, 2f, 8.2f, ModuleKind.Arc, false, false);
				break;
			case EnemyRole.SlagSnail:
				result = Define(role, "炉渣螺", 144f, 32f, 1.7f, 22f, 2.3f, 4.65f, ModuleKind.Rivet, false, false);
				break;
			case EnemyRole.ShearHeron: result = Define(role, "折尺鹭", 160, 28, 2, 18, 3, 9, ModuleKind.Saw, false, false); break;
			case EnemyRole.PrismRay: result = Define(role, "棱镜鳐", 125, 22, 3, 14, 3, 12, ModuleKind.Arc, false, false); break;
			case EnemyRole.ListeningWheel: result = Define(role, "听瓮", 178, 30, 2, 15, 3, 8, ModuleKind.Arc, false, false); break;
			case EnemyRole.RailSkate: result = Define(role, "巡逻车", 190, 35, 4, 16, 2, 4, ModuleKind.Rivet, false, false); break;
			case EnemyRole.FoundryBell: result = Define(role, "吊钟母机", 440, 0, 0, 22, 3, 15, ModuleKind.Saw, false, false); break;
			case EnemyRole.FoundryWarden: result = Define(role, "炉钳", 310, 0, 0, 18, 3, 7, ModuleKind.Saw, false, false); break;
			case EnemyRole.CableHound:
				result = Define(role, "双跳剪机", 91f, 17f, 3.68f, 12f, 2.65f, 6.95f, ModuleKind.Saw, false, false);
				break;
			case EnemyRole.KilnCrawler:
				result = Define(role, "喷炉车", 121f, 23f, 2.04f, 21f, 2.8f, 5.6f, ModuleKind.Grenade, false, false);
				break;
			case EnemyRole.ArcSpider:
				result = Define(role, "电弧蛛", 105f, 15f, 2.78f, 14f, 2.42f, 8.5f, ModuleKind.Arc, false, true);
				break;
			case EnemyRole.ClampWalker:
				result = Define(role, "钩臂机", 123f, 26f, 2.2f, 17f, 2.8f, 5.4f, ModuleKind.Rivet, false, false);
				break;
			case EnemyRole.PressForeman:
				result = Define(role, "铆压领班", 280f, 48f, 2.02f, 18f, 1.8f, 7f, ModuleKind.Rivet, false, false);
				break;
			case EnemyRole.PumpSentinel:
				result = Define(role, "双缸泵车", 340f, 57f, 1.86f, 18f, 1.8f, 7.4f, ModuleKind.Rivet, false, false);
				break;
			case EnemyRole.SwitchWarden:
				result = Define(role, "总闸守卫", 480f, 80f, 1.74f, 20f, 1.9f, 10.2f, ModuleKind.Arc, false, false);
				break;
			case EnemyRole.FreightHook:
				result = Define(role, "吊货钩车", 390f, 64f, 1.89f, 20f, 1.8f, 8.6f, ModuleKind.Rivet, false, false);
				break;
			case EnemyRole.NightShunter:
				result = Define(role, "末班调车机", 620f, 96f, 2.22f, 23f, 1.8f, 13f, ModuleKind.Rivet, false, false);
				break;
			case EnemyRole.Boss:
				result = Define(role, "重型拆解机", 1350f, 170f, 1.7f, 27f, 2f, 14f, ModuleKind.Saw, hasModule: true, ranged: true);
				break;
			default:
				throw new ArgumentOutOfRangeException("role");
			}
			result.Elite = elite;
			switch (elite)
			{
			case EliteVariant.Breacher:
				result.Name = "破门型 · " + result.Name;
				result.Health *= 1.25f;
				result.Speed *= 1.12f;
				result.ChargeFollowup = true;
				break;
			case EliteVariant.Capacitor:
				result.Name = "蓄电型 · " + result.Name;
				result.Armor = Math.Max(24f, result.Armor * 1.3f);
				result.DischargeOnArmorBreak = true;
				break;
			default:
				throw new ArgumentOutOfRangeException("elite");
			case EliteVariant.None:
				break;
			}
			return result;
		}

		private static EnemyDefinition Define(EnemyRole role, string name, float health, float armor, float speed, float damage, float interval, float range, ModuleKind module, bool hasModule, bool ranged)
		{
			return new EnemyDefinition
			{
				Role = role,
				Name = name,
				Health = health,
				Armor = armor,
				Speed = speed,
				Damage = damage,
				AttackInterval = interval,
				AttackRange = range,
				Module = module,
				HasModule = hasModule,
				Ranged = ranged
			};
		}
	}
}
