using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
	internal sealed class FurnaceRun
	{
		internal static readonly Vector3 StartPoint = ShiftWorld.At(0f, -8f);

		internal static readonly Vector3 Junction = ShiftWorld.At(0f, -0.5f);

		internal static readonly Vector3 EndPoint = ShiftWorld.At(0f, 10f);

		internal static readonly Vector3 DockSwitch = EndPoint + ShiftWorld.At(-2.6f, 0.1f);

		private readonly DemoGame game;

		private readonly FreightRig rig;

		private readonly HashSet<DemoEnemy> rammed = new HashSet<DemoEnemy>();

		private float boost;

		private float speed;

		private float unload;

		private float fxClock;

		private float discharge;

		private bool passedGate;

		private bool gateOpen;

		private bool cableArmed;

		private DemoEnemy winch;

		internal bool WinchReleased { get; private set; }

		private bool WinchHolding
		{
			get
			{
				if (winch != null && !winch.Body.IsDead)
				{
					return winch.Body.Armor > 0f;
				}
				return false;
			}
		}

		internal FurnacePhase Phase { get; private set; } = FurnacePhase.Platform;

		internal FurnaceRoute Route { get; private set; }

		internal int Boosts { get; private set; }

		internal int RamHits { get; private set; }

		internal Vector3 Cart => rig.Cart.position;

		internal bool NeedsSwitch
		{
			get
			{
				if (Phase != FurnacePhase.Platform && Phase != FurnacePhase.Junction && Phase != FurnacePhase.Blocked)
				{
					return Phase == FurnacePhase.Dock;
				}
				return true;
			}
		}

		private bool Hot => Route == FurnaceRoute.Furnace;

		internal Vector3 Target
		{
			get
			{
				if (Phase == FurnacePhase.Tethered && WinchHolding)
				{
					return winch.transform.position;
				}
				if (Phase == FurnacePhase.Junction)
				{
					if (!(game.Player.position.x > 0f))
					{
						return Lever(hot: false);
					}
					return Lever(hot: true);
				}
				if (Phase == FurnacePhase.Dock || Phase == FurnacePhase.Unloading || Phase == FurnacePhase.Complete)
				{
					return DockSwitch;
				}
				return Cart;
			}
		}

		internal static Vector3 Lever(bool hot)
		{
			return Junction + ShiftWorld.At(hot ? 3.1f : (-3.1f), 0.1f);
		}

		internal static Vector3 Bend(bool hot)
		{
			return ShiftWorld.At(hot ? 7 : (-7), 4f);
		}

		private bool Near(Vector3 p)
		{
			return (game.Player.position - p).sqrMagnitude <= 8.122499f;
		}

		internal FurnaceRun(DemoGame game)
		{
			this.game = game;
			rig = DemoVisualFactory.CreateFreightYard(game.RunWorld);
			game.ShowHint("靠近轨车，按 {Interact} 发车。", 4f);
		}

		internal void Tick(float dt, bool use)
		{
			if (Phase == FurnacePhase.Unloading)
			{
				unload = Mathf.Min(1f, unload + dt / 1.45f);
				rig.Unload(unload);
				if (unload >= 1f)
				{
					Phase = FurnacePhase.Complete;
					game.FinishRail();
				}
			}
			else
			{
				if (Phase == FurnacePhase.Complete)
				{
					return;
				}
				if (use && NeedsSwitch && Near(Target))
				{
					UseStation();
				}
				if (Phase == FurnacePhase.Departing || Phase == FurnacePhase.Hauling)
				{
					MoveCart(dt);
				}
				if (discharge > 0f)
				{
					discharge -= dt;
					if (discharge <= 0f)
					{
						discharge = -1f;
						StrikeFurnace();
					}
				}
				boost = Mathf.Max(0f, boost - dt);
				if (cableArmed)
				{
					if (WinchHolding)
					{
						rig.DrawCable(winch.Center);
					}
					else
					{
						WinchReleased = true;
						cableArmed = false;
						rig.ReleaseCable();
						game.Sound.Play("forklift_shear", 0.82f);
						DemoEffects.CounterBreak(Cart + Vector3.up * 0.72f, rig.Cart.forward);
						if (Phase == FurnacePhase.Tethered)
						{
							Phase = FurnacePhase.Hauling;
						}
					}
				}
				rig.Signal(game.Player.position, Target, Phase, boost > 0f);
			}
		}

		private void UseStation()
		{
			game.Sound.Play("forklift_gear", 0.7f);
			switch (Phase)
			{
			case FurnacePhase.Platform:
				Phase = FurnacePhase.Departing;
				game.Spawn(EnemyRole.RailCrab, ShiftWorld.At(0.2f, -3f));
				game.Spawn(EnemyRole.Chaser, ShiftWorld.At(-3.4f, 1.8f));
				game.ShowHint("把敌机引到车前，靠近轨车按 {Pulse} 增压。", 4f);
				break;
			case FurnacePhase.Junction:
			{
				bool hot = game.Player.position.x > 0f;
				Route = ((!hot) ? FurnaceRoute.Service : FurnaceRoute.Furnace);
				Phase = FurnacePhase.Hauling;
				boost = 0f;
				rammed.Clear();
				rig.ThrowPoints(hot);
				game.Spawn(hot ? EnemyRole.SlagSnail : EnemyRole.BellowsMoth, Bend(hot) + ShiftWorld.At(-0.3f, 1f));
				game.Spawn(hot ? EnemyRole.Carrier : EnemyRole.Gunner, Bend(hot) + ShiftWorld.At(2.4f, 1.3f));
				winch = game.Spawn(EnemyRole.Gunner, Bend(hot) + ShiftWorld.At(hot ? (-2.4f) : 2.4f, 3.2f), EliteVariant.Capacitor);
				cableArmed = true;
				if (hot)
				{
					rig.ArmFurnace();
					game.ShowHint("把敌机引到挡架旁。轨车进弯时，熔炉会放电。", 3f);
				}
				else
				{
					game.Recharge(35f, 100f);
					DemoEffects.Vent(game.PlayerCenter, Vector3.up);
					game.ShowHint("检修线已接通，生命恢复 35，武器热量已清空。", 3f);
				}
				break;
			}
			case FurnacePhase.Blocked:
				OpenGate();
				break;
			case FurnacePhase.Dock:
				Phase = FurnacePhase.Unloading;
				game.SecureRailLoad();
				game.Sound.Play("reel_in", 0.8f);
				game.ShowHint("正在卸货。", 2f);
				break;
			case FurnacePhase.Departing:
			case FurnacePhase.Hauling:
				break;
			}
		}

		private void MoveCart(float dt)
		{
			bool departing = Phase == FurnacePhase.Departing;
			Vector3 next = (departing ? Junction : (passedGate ? EndPoint : Bend(Hot)));
			Vector3 from = Cart;
			Vector3 direction = (next - from).normalized;
			speed = Mathf.MoveTowards(speed, (boost > 0f) ? 5.5f : 1.65f, dt * (float)((boost > 0f) ? 13 : 4));
			Vector3 to = Vector3.MoveTowards(from, next, speed * dt);
			rig.Roll(to, direction, Vector3.Distance(to, from));
			if (Hot && discharge == 0f && (to - Bend(hot: true)).sqrMagnitude < 6.25f)
			{
				discharge = 0.85f;
				rig.WarnDischarge();
				game.Sound.Play("objective", 0.55f);
			}
			fxClock -= dt;
			if (boost > 0f && fxClock <= 0f)
			{
				fxClock = 0.1f;
				DemoEffects.Impact(to + rig.Cart.right * 0.85f + Vector3.up * 0.28f, -direction, DemoGame.Yellow, 0.83f);
			}
			foreach (DemoEnemy unit in game.Enemies)
			{
				if (!(unit == null) && !unit.Body.IsDead && !rammed.Contains(unit) && !(DemoGame.SegmentDistance(unit.transform.position, from, to + direction * 0.95f) > 1.04f + unit.HitRadius))
				{
					rammed.Add(unit);
					RamHits++;
					game.RailDamage(unit, (boost > 0f) ? 180 : 62, to);
					unit.transform.position = game.MoveBody(unit.transform.position, direction * ((boost > 0f) ? 1.5f : 0.55f), 0.48f);
					DemoEffects.Impact(unit.Center, direction, DemoGame.Yellow, 1.25f);
					game.Sound.Play("impact", 0.68f);
				}
			}
			if (to != next)
			{
				return;
			}
			speed = 0f;
			if (departing)
			{
				Phase = FurnacePhase.Junction;
				boost = 0f;
				game.ShowHint("左侧道岔补给，右侧道岔放电。选一边按 {Interact}。", 5f);
			}
			else if (!passedGate)
			{
				if (!gateOpen && boost <= 0f)
				{
					Phase = FurnacePhase.Blocked;
					game.Warn(heavy: false);
				}
				else
				{
					OpenGate();
				}
			}
			else
			{
				Phase = FurnacePhase.Dock;
				boost = 0f;
				game.DockRail();
				game.Sound.Play("objective", 0.75f);
			}
		}

		private void StrikeFurnace()
		{
			Vector3 center = Bend(hot: true);
			rig.Discharge();
			foreach (DemoEnemy unit in game.Enemies)
			{
				if (!(unit == null) && !unit.Body.IsDead && !((unit.transform.position - center).sqrMagnitude > 49f))
				{
					DemoEffects.Beam(center + Vector3.up * 2.4f, unit.Center, DemoGame.Energy, 0.24f);
					game.RailDamage(unit, 95f, center);
				}
			}
			game.Sound.Play("arc", 0.83f);
		}

		private void OpenGate()
		{
			if (!gateOpen)
			{
				gateOpen = true;
				rig.OpenGate(Hot);
				game.Sound.Play("forklift_shear", 0.7f);
				DemoEffects.ArmorBreak(Bend(Hot) + Vector3.up * 0.7f, rig.Cart.forward);
			}
			if (Phase == FurnacePhase.Blocked || (Cart - Bend(Hot)).sqrMagnitude < 0.01f)
			{
				passedGate = true;
				rammed.Clear();
				Phase = (WinchHolding ? FurnacePhase.Tethered : FurnacePhase.Hauling);
				if (Phase == FurnacePhase.Tethered)
				{
					game.ShowHint("绞盘锁住了轨车。沿钢索找守卫，击破黄甲就能脱钩。", 4f);
				}
			}
		}

		internal bool Boost(Vector3 origin, float radius)
		{
			if (Phase != FurnacePhase.Departing && Phase != FurnacePhase.Hauling && Phase != FurnacePhase.Blocked)
			{
				return false;
			}
			Vector3 socket = Cart + Vector3.up * 0.77f;
			if ((origin - socket).sqrMagnitude > radius * radius || Physics.Linecast(origin, socket, -1, QueryTriggerInteraction.Ignore))
			{
				return false;
			}
			Boosts++;
			boost = 2.25f;
			rammed.Clear();
			if (Phase == FurnacePhase.Blocked)
			{
				OpenGate();
			}
			DemoEffects.CounterBreak(socket, -rig.Cart.forward);
			game.Sound.Play("forklift_drive", 0.78f);
			return true;
		}

		internal void PressGate(Vector3 target, float radius)
		{
			if (Route != FurnaceRoute.Undecided && !gateOpen && !((target - Bend(Hot)).sqrMagnitude > radius * radius))
			{
				OpenGate();
			}
		}

		internal void WriteHud(DemoHudState state)
		{
			state.ZoneName = "熔炉转运站";
			state.CanExtract = false;
			string key = "{Interact}";
			string action = "";
			string objective;
			switch (Phase)
			{
			case FurnacePhase.Platform:
				objective = "靠近轨车，按 " + key + " 发车";
				action = "启动轨车";
				break;
			case FurnacePhase.Departing:
				objective = "护送轨车至道岔  ·  {Pulse} 增压撞击";
				break;
			case FurnacePhase.Junction:
				objective = "选择道岔  ·  左侧补给 / 右侧放电";
				action = ((game.Player.position.x > 0f) ? "接通熔炉线" : "接通检修线");
				break;
			case FurnacePhase.Hauling:
				objective = (gateOpen ? "护送轨车至卸货台" : "冲开挡架  ·  {Pulse} 增压 / {Crane} 落锤");
				break;
			case FurnacePhase.Blocked:
				objective = "轨车被挡  ·  {Pulse} 撞开或靠近按 " + key + " 解锁";
				action = "解除挡架";
				break;
			case FurnacePhase.Tethered:
				objective = "沿钢索击破绞盘守卫的黄甲";
				if (WinchHolding)
				{
					state.BossName = "绞盘守卫";
					state.BossTell = "装甲";
					state.BossHealthNormalized = winch.Body.ArmorNormalized;
				}
				break;
			case FurnacePhase.Dock:
				objective = "靠近卸货台，按 " + key + " 卸货";
				action = "卸下料斗";
				break;
			case FurnacePhase.Unloading:
				objective = "正在卸货";
				break;
			default:
				objective = "转运完成";
				break;
			}
			state.Objective = objective;
			state.XpNormalized = Mathf.Clamp01((Cart.z - StartPoint.z) / (EndPoint.z - StartPoint.z));
			if (action.Length > 0 && Near(Target))
			{
				state.InteractKey = "E";
				state.InteractLabel = action;
			}
			if (Phase == FurnacePhase.Complete)
			{
				state.RunSummary = (Hot ? "熔炉线" : "检修线") + "已卸货\n轨车命中 " + RamHits + " 次";
			}
		}
	}
}
