using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
	internal sealed class FullShiftMission
	{
		private enum Task
		{
			Induction,
			Work,
			YardGate,
			Rack,
			DockGate,
			Boss,
			Core,
			Lock,
			Board
		}

		private enum Pack
		{
			Scrap,
			Shield,
			Flank,
			Welding,
			Capacitor,
			Freight,
			Breacher,
			Service,
			Dock
		}

		private sealed class Order
		{
			internal readonly Task Task;

			internal readonly string Name;

			internal readonly Vector3 Point;

			internal readonly Pack[] Packs;

			internal Order(Task task, string name, float x, float z, params Pack[] packs)
			{
				Task = task;
				Name = name;
				Point = ShiftWorld.At(x, z);
				Packs = packs;
			}
		}

		private static readonly Vector3 YardCache = ShiftWorld.At(-12f, 11f);

		private static readonly Vector3 HoistPanel = ShiftWorld.At(12f, 43f);

		private static readonly Vector3 BonusPallet = ShiftWorld.At(11f, 71f);

		private static readonly Vector3 PowerCabinet = ShiftWorld.At(7f, 33f);

		private readonly DemoGame game;

		private readonly System.Random random;

		private readonly Order[] orders;

		private readonly List<DemoEnemy> guards = new List<DemoEnemy>(8);

		private readonly List<DemoEnemy>[] eventGuards = new List<DemoEnemy>[2]
		{
			new List<DemoEnemy>(),
			new List<DemoEnemy>()
		};

		private readonly List<ShiftDrop> drops = new List<ShiftDrop>();

		private readonly bool[] eventStarted = new bool[2];

		private readonly Transform yardShutter;

		private readonly Transform dockShutter;

		private readonly Transform objectiveArrow;

		private readonly Transform beacon;

		private readonly Transform cacheLamp;

		private readonly Transform hoistLamp;

		private readonly GroundOutline focus;

		private readonly GroundOutline yardEvent;

		private readonly GroundOutline hoistEvent;

		private readonly GroundOutline voltage;

		private readonly ShiftConveyor yardBelt;

		private readonly ShiftConveyor repairBelt;

		internal readonly RunProgress Progress = new RunProgress();

		internal readonly ShiftNavigation Navigation = new ShiftNavigation();

		internal readonly int Seed;

		private string nearbyAction = "";

		private int work;

		private int packet;

		private bool reached;

		private bool yardRewardReady;

		private bool normalHoistDelivered;
		private TransferFuse transfer;
		internal bool HoistDelivered => normalHoistDelivered;

		private bool assistCalled;

		private float nextFocus;

		private float voltageTimer;

		private bool voltageWarning;

		private ShiftDrop core;

		private DemoEnemy boss;

		private Transform lockedHull;

		private Transform westCable;

		private Transform eastCable;

		internal Vector3 ObjectivePoint { get; private set; }

		internal bool RequiresUse { get; private set; }

		internal bool CanUseHere { get; private set; }

		internal bool HasCore { get; private set; }

		internal string Objective { get; private set; }

		internal string NearbyAction => nearbyAction;

		internal DemoEnemy Boss => boss;

		internal int BossPhase
		{
			get
			{
				if (!(boss == null) && !boss.Body.IsDead)
				{
					return boss.BossPhase;
				}
				return 0;
			}
		}

		internal float MaxZ
		{
			get
			{
				if (Progress.Stage != RunStage.SortingYard)
				{
					if (Progress.Stage != RunStage.Maintenance)
					{
						return 80.5f;
					}
					return 47.2f;
				}
				return 15.45f;
			}
		}

		internal string Zone
		{
			get
			{
				if (Progress.ZoneIndex != 0)
				{
					if (Progress.ZoneIndex != 1)
					{
						return "装卸区";
					}
					return "维修车间";
				}
				return "分拣场";
			}
		}

		internal ShiftSideState EventState(int index)
		{
			if (Progress.IsSideEventComplete(index))
			{
				return ShiftSideState.Claimed;
			}
			if (index == 0 && game.IsMainShift) return ShiftSideState.Locked;
			if (index == 0 && yardRewardReady)
			{
				return ShiftSideState.Ready;
			}
			if (index == 1 && normalHoistDelivered)
			{
				if (Progress.Stage != RunStage.Extraction)
				{
					return ShiftSideState.AtDock;
				}
				return ShiftSideState.Ready;
			}
			if (eventStarted[index])
			{
				return ShiftSideState.Defending;
			}
			if (index != 1 || Progress.ZoneIndex != 0)
			{
				return ShiftSideState.Available;
			}
			return ShiftSideState.Locked;
		}

		internal FullShiftMission(DemoGame game, bool risky, int seed)
		{
			this.game = game;
			Seed = seed;
			random = new System.Random(seed);
			Progress.Start(risky);
			int side = (risky ? 1 : (-1));
			orders = new Order[17]
			{
				new Order(Task.Induction, "挑一台，拆下它的武器", 0f, 5f),
				new Order(Task.Work, "接通分拣传送带", -8f, -2f, Pack.Scrap, Pack.Shield),
				new Order(Task.Work, "释放磁选机料斗", 8.7f, 6.8f, Pack.Welding, Pack.Flank),
				new Order(Task.Work, "封装第一批零件", -3.2f, 9f, Pack.Freight),
				new Order(Task.YardGate, "开启维修闸门", 0f, 14f),
				new Order(Task.Rack, "领取辅助模块", side * 6, 23f),
				new Order(Task.Work, risky ? "接入高压配电柜" : "恢复检修回路", side * 9, 26f, (!risky) ? Pack.Shield : Pack.Capacitor, Pack.Service),
				new Order(Task.Work, risky ? "切换带电传送带" : "更换冷却泵芯", (float)side * 5.6f, 34f, Pack.Flank, risky ? Pack.Breacher : Pack.Freight),
				new Order(Task.Work, "挂接吊装横梁", side * 6, 42f, Pack.Welding, Pack.Capacitor),
				new Order(Task.DockGate, "放下装卸区坡道", 0f, 46f),
				new Order(Task.Work, "解锁西侧吊索", -8f, 58f, Pack.Dock, Pack.Service),
				new Order(Task.Work, "解锁东侧吊索", 8f, 66f, Pack.Freight, Pack.Breacher),
				new Order(Task.Boss, "击败重型拆解机", 0f, 67f),
				new Order(Task.Core, "拾取动力核心", 0f, 67f),
				new Order(Task.Lock, "松开西侧货梯地锁", -5f, 73f),
				new Order(Task.Lock, "松开东侧货梯地锁", 4f, 78f),
				new Order(Task.Board, "登上撤离货梯", 0f, 76f)
			};
			Transform root = game.RunWorld;
			yardShutter = ShiftWorld.Shutter(root, "YardShutter", ShiftWorld.At(0f, 16f), 11.1f);
			dockShutter = ShiftWorld.Shutter(root, "DockShutter", ShiftWorld.At(0f, 48f), 35.5f);
			ShiftWorld.Shutter(root, risky ? "WestLaneLocked" : "EastLaneLocked", ShiftWorld.At((float)(-side) * 9.3f, 22f), 18.6f);
			ShiftWorld.Block(root, "TransferLineHousing", new Vector3(0f, 0.78f, 30.8f), new Vector3(3.6f, 1.56f, 18.4f), ShiftWorld.Steel).gameObject.AddComponent<BoxCollider>();
			for (int i = 0; i < 5; i++)
			{
				ShiftWorld.Block(root, "InspectionCover", new Vector3(0f, 1.61f, 24f + (float)i * 3.2f), new Vector3(3.25f, 0.12f, 2.45f), (i == 2) ? DemoGame.Yellow : ShiftWorld.Rubber);
			}
			yardBelt = new ShiftConveyor(root, -8f, -1f);
			repairBelt = new ShiftConveyor(root, 7f, 32f);
			Order[] array = orders;
			foreach (Order o in array)
			{
				if (o.Task == Task.Work || o.Task == Task.Rack || o.Task == Task.Lock)
				{
					ShiftWorld.Workstation(root, o.Point, (o.Point.z > 50f) ? 1 : 0);
				}
			}
			focus = new GroundOutline(root, "CurrentWorkRadius", DemoGame.Yellow, 0.105f);
			objectiveArrow = ShiftWorld.Node(root, "WorkDirection", Vector3.zero);
			ShiftWorld.Arrow(objectiveArrow, Vector3.zero, ShiftWorld.Rubber, 1.75f);
			ShiftWorld.Arrow(objectiveArrow, Vector3.up * 0.045f, DemoGame.Yellow, 1.36f);
			beacon = ShiftWorld.Node(root, "WorkLocationBeacon", Vector3.zero);
			ShiftWorld.Block(beacon, "SignalStem", Vector3.up * 0.55f, new Vector3(0.055f, 1.1f, 0.055f), ShiftWorld.Ivory, lamp: true);
			ShiftWorld.Block(beacon, "SignalHead", Vector3.up * 1.27f, Vector3.one * 0.27f, DemoGame.Yellow, lamp: true).localRotation = Quaternion.Euler(45f, 0f, 45f);
			yardEvent = new GroundOutline(root, "OptionalCoolantValve", DemoGame.Energy, 0.075f);
			hoistEvent = new GroundOutline(root, "OptionalCargoHoist", DemoGame.Energy, 0.075f);
			yardEvent.Circle(YardCache, 1.95f);
			cacheLamp = ShiftWorld.Node(root, "CoolantServiceBeacon", YardCache);
			hoistLamp = ShiftWorld.Node(root, "CargoServiceBeacon", HoistPanel);
			ShiftWorld.Part(cacheLamp, "ServiceLight", PrimitiveType.Cylinder, Vector3.up * 2.4f, new Vector3(0.33f, 0.1f, 0.33f), DemoGame.Energy, lamp: true);
			ShiftWorld.Part(hoistLamp, "ServiceLight", PrimitiveType.Cylinder, Vector3.up * 2.4f, new Vector3(0.33f, 0.1f, 0.33f), DemoGame.Energy, lamp: true);
			hoistLamp.gameObject.SetActive(value: false);
			voltage = new GroundOutline(root, "Warning_LiveCabinet", DemoGame.Danger, 0.13f);
			Navigation.Rebuild(MaxZ);
			ObjectivePoint = orders[0].Point;
			Objective = orders[0].Name;
		}

		private DemoEnemy repairForeman;
		private bool pumpRestored;
		internal DemoEnemy RepairChief => repairForeman != null && !repairForeman.Body.IsDead ? repairForeman : null;

		internal void EnterFromFreight(ShiftTicket stop)
		{
			bool dock = stop.Leg == ShiftLeg.Dock;
			Progress.ResumeFreight(dock, stop.Scrap, stop.HoistClaimed);
			yardShutter.gameObject.SetActive(false);
			yardEvent.Hide();
			cacheLamp.gameObject.SetActive(false);
			repairBelt.Run(dock ? 1.6f : -1.6f);
			normalHoistDelivered = stop.HoistDelivered;
			if (normalHoistDelivered && !stop.HoistClaimed)
			{
				ShiftWorld.Cargo(game.RunWorld, BonusPallet, coreCradle: false);
				hoistLamp.position = BonusPallet;
				hoistEvent.Circle(BonusPallet, 2f);
			}
			else if (!stop.HoistClaimed) hoistEvent.Circle(HoistPanel, 1.95f);
			hoistLamp.gameObject.SetActive(!stop.HoistClaimed);
			if (dock) { dockShutter.gameObject.SetActive(false); RigDock(); }
			Navigation.Rebuild(MaxZ);
			work = dock ? 9 : 4;
			NextOrder();
			game.Player.position = game.FindFreePosition(dock ? ShiftWorld.At(0f, 51f) :
				ShiftWorld.At(stop.Risk ? 7f : -7f, 20f), .65f);
		}

		internal void Deploy()
		{
			game.SpawnFirstCrew();
		}

		internal void Tick(float dt, bool use)
		{
			Progress.Tick(dt);
			yardBelt.Tick(dt);
			repairBelt.Tick(dt);
			TickDrops(dt);
			if (!Progress.Active)
			{
				return;
			}
			TickVoltage(dt);
			if (!game.Playing)
			{
				return;
			}
			TickEvents();
			Order order = orders[work];
			bool nearMain = Near(order.Point, 2.55f);
			bool stillUsing = use;
			nearbyAction = "";
			CanUseHere = false;
			if (TickOptionalInteraction(use, nearMain))
			{
				stillUsing = false;
			}
			UpdateOrder(order, nearMain, stillUsing, dt);
			CanUseHere |= nearMain && RequiresUse;
			if (!game.Playing)
			{
				return;
			}
			nextFocus -= dt;
			if (nextFocus <= 0f)
			{
				nextFocus = 0.12f;
				focus.Circle(ObjectivePoint, RequiresUse ? 1.7f : 0.82f);
				beacon.position = ObjectivePoint + Vector3.up * (RequiresUse ? 0.1f : 1.15f);
				Vector3 dir = Navigation.Next(game.Player.position, ObjectivePoint) - game.Player.position;
				dir.y = 0f;
				if (dir.sqrMagnitude < 0.08f)
				{
					dir = ObjectivePoint - game.Player.position;
				}
				bool far = (ObjectivePoint - game.Player.position).sqrMagnitude > 15f && dir.sqrMagnitude > 0.01f;
				objectiveArrow.gameObject.SetActive(far);
				if (far)
				{
					objectiveArrow.position = game.Player.position + dir.normalized * 2f + Vector3.up * 0.2f;
					objectiveArrow.rotation = Quaternion.LookRotation(dir);
				}
			}
		}

		private void UpdateOrder(Order order, bool nearMain, bool use, float stepTime)
		{
			RequiresUse = false;
			ObjectivePoint = order.Point;
			if (order.Task == Task.Induction)
			{
				if (Progress.Salvages > 0)
				{
					NextOrder();
					return;
				}
				if (game.IsPulling)
				{
					ObjectivePoint = game.PullOrigin;
					Objective = "正在拆武器";
					return;
				}
				DemoEnemy target = null;
				float nearest = float.PositiveInfinity;
				foreach (DemoEnemy enemy in game.Enemies)
				{
					if (!(enemy == null) && !enemy.Body.IsDead && enemy.Body.HasModule)
					{
						float score = (enemy.Center - game.PlayerCenter).sqrMagnitude + (float)((!enemy.CanDetach) ? 1000 : 0);
						if (score < nearest)
						{
							nearest = score;
							target = enemy;
						}
					}
				}
				if (target != null)
				{
					ObjectivePoint = target.transform.position;
				}
				Objective = ((target != null && target.CanDetach) ? ("靠近按 {Salvage} 拆" + ModuleCatalog.Get(target.Body.Module).Name) : "拆一把枪：靠近按 {Pulse} 震甲，再按 {Salvage}");
				return;
			}
			if (work == 7)
			{
				if (pumpRestored)
				{
					if (RepairChief != null)
					{
						ObjectivePoint = RepairChief.transform.position;
						Objective = "打倒铆压领班";
						return;
					}
					game.FactoryBossMusic(false);
					CompleteStation(order);
					return;
				}
				if (transfer == null) transfer = new TransferFuse(game, Progress.RiskyRoute, order.Point);
				if (transfer.Tick(stepTime, use))
				{
					pumpRestored = true;
					if (!game.IsMainShift)
					{
						CompleteStation(order);
						return;
					}
					Vector3 post = order.Point + ShiftWorld.At(3.6f, 3.4f);
					repairForeman = game.Spawn(EnemyRole.PressForeman, post);
					if (RepairChief != null)
					{
						game.FactoryBossMusic(true);
						game.Warn(true);
						game.ShowHint("躲开压头，趁它抬起来还手。", 3.4f);
					}
				}
				else
				{
					ObjectivePoint = transfer.Target;
					Objective = transfer.Task;
					RequiresUse = CanUseHere = transfer.CanUse;
				}
				return;
			}
			if (order.Task == Task.Work)
			{
				if (Near(order.Point, 10f))
				{
					reached = true;
				}
				DemoEnemy nearest2 = ClosestLiving(guards);
				if (nearest2 == null && reached && packet < order.Packs.Length)
				{
					guards.Clear();
					SpawnPack(order.Packs[packet++], order.Point, guards);
					nearest2 = ClosestLiving(guards);
				}
				if (nearest2 != null)
				{
					ObjectivePoint = nearest2.transform.position;
					Objective = (game.BreakerAvailable ? (order.Name + "：清场，或把武器甩向黄闸") : (order.Name + "    还剩 " + LivingCount(guards) + " 台"));
					return;
				}
				if (!reached)
				{
					Objective = order.Name;
					return;
				}
			}
			if (order.Task == Task.Boss)
			{
				if (Progress.BossDefeated)
				{
					NextOrder();
					return;
				}
				if (boss == null)
				{
					if (lockedHull != null)
					{
						lockedHull.gameObject.SetActive(value: false);
						UnityEngine.Object.Destroy(lockedHull.gameObject);
						lockedHull = null;
					}
					boss = game.Spawn(EnemyRole.Boss, order.Point);
					if (boss != null)
					{
						game.Sound.SetMusicState("boss");
						game.ShowHint("躲开地上的警戒圈，货柜能挡子弹。", 4f);
					}
				}
				ObjectivePoint = ((boss == null) ? order.Point : boss.transform.position);
				Objective = ((boss != null && boss.CanDetach) ? "锯臂露出来了，按 {Salvage} 拆" : "打倒重型拆解机");
			}
			else if (order.Task == Task.Core)
			{
				if (!HasCore)
				{
					ObjectivePoint = ((core == null) ? order.Point : core.Ground);
					Objective = "捡起动力核心";
				}
				else if (RequireParts(40) && Progress.TryAdvance())
				{
					game.Sound.SetMusicState("extraction");
					ShiftWorld.Cargo(game.RunWorld, ShiftWorld.At(1.65f, 76f), coreCradle: true);
					SpawnPack(Pack.Flank, ShiftWorld.At(0f, 70f), null);
					game.ShowHint(normalHoistDelivered ? "吊箱到了。走之前可以去东边装上。" : "追兵来了！松开两边地锁。", 4f);
					NextOrder();
				}
			}
			else
			{
				if ((order.Task == Task.YardGate && !RequireParts(12)) || (order.Task == Task.DockGate && !RequireParts(30)))
				{
					return;
				}
				RequiresUse = true;
				Objective = (nearMain ? "{Interact}  " : "") + order.Name;
				if (!nearMain || !use)
				{
					return;
				}
				game.Sound.Play("objective", 0.72f);
				DemoEffects.Impact(order.Point + Vector3.up * 0.6f, Vector3.up, DemoGame.Energy, 0.7f);
				if (order.Task == Task.Board)
				{
					if (Progress.BoardLift())
					{
						game.FinishFullContract();
					}
					return;
				}
				if (order.Task == Task.Lock)
				{
					Progress.ReleaseLiftLock();
				}
				if (order.Task == Task.YardGate || order.Task == Task.DockGate)
				{
					if (!Progress.TryAdvance())
					{
						return;
					}
					((order.Task == Task.YardGate) ? yardShutter : dockShutter).gameObject.SetActive(value: false);
					Navigation.Rebuild(MaxZ);
					if (order.Task == Task.YardGate)
					{
						repairBelt.Run(-1.6f);
						hoistEvent.Circle(HoistPanel, 1.95f);
						hoistLamp.gameObject.SetActive(value: true);
						game.ShowHint(Progress.RiskyRoute ? "东门开了。接通高压电能多改一次。" : "西门开了。去架子上挑件装备。", 4f);
					}
					else
					{
						RigDock();
						game.ShowHint("先松开两边的吊索。", 3f);
					}
					game.Recharge(14f, 40f);
					game.QueueMutation();
					if (order.Task == Task.DockGate) game.ReachedDock();
				}
				if (order.Task == Task.Rack)
				{
					game.QueueSupport();
				}
				if (order.Task == Task.Work)
				{
					CompleteStation(order);
				}
				else
				{
					NextOrder();
				}
			}
		}

		private void CompleteStation(Order order)
		{
			Drop(ShiftDropKind.Parts, order.Point + Vector3.forward * 0.5f, 2);
			Drop(ShiftDropKind.Battery, order.Point + Vector3.right * 0.5f, 1);
			Operate(work, order.Point);
			if (work == 2 || work == 7 || work == 11 || (work == 6 && Progress.RiskyRoute))
			{
				game.QueueMutation();
			}
			NextOrder();
		}

		internal void TripBreaker()
		{
			CompleteStation(orders[work]);
			game.ShowHint("黄闸断了，设备已启动。", 3f);
		}

		private void Operate(int number, Vector3 station)
		{
			switch (number)
			{
			case 1:
				yardBelt.Run(1.55f);
				game.ShowHint("站上传送带，能搭一段。", 3f);
				break;
			case 2:
			{
				int bin = 0;
				foreach (ShiftDrop drop in drops)
				{
					if (drop.Kind == ShiftDropKind.Parts && !((drop.Ground - station).sqrMagnitude > 144f) && !Physics.Linecast(drop.Ground + Vector3.up * 0.7f, station + Vector3.up * 0.7f, -1, QueryTriggerInteraction.Ignore))
					{
						Vector3 destination = station + ShiftWorld.At((float)(bin++ % 3 - 1) * 0.4f, -0.7f);
						drop.Transfer(destination);
					}
				}
				game.ShowHint("零件都在出料口，去捡吧。", 3f);
				break;
			}
			case 3:
				ShiftWorld.Cargo(game.RunWorld, station + Vector3.left * 1.2f, coreCradle: false);
				break;
			case 6:
				if (Progress.RiskyRoute)
				{
					game.BoostSupport();
					break;
				}
				game.Recharge(22f, 100f);
				game.ShowHint("电通了，血和冷却液补上了。", 3f);
				break;
			case 7:
				repairBelt.Run(1.6f);
				voltageWarning = false;
				voltage.Hide();
				game.ShowHint("传送带现在通往装卸区。", 3f);
				break;
			case 10:
				if (westCable != null)
				{
					westCable.gameObject.SetActive(value: false);
				}
				break;
			case 11:
				if (eastCable != null)
				{
					eastCable.gameObject.SetActive(value: false);
				}
				break;
			case 4:
			case 5:
			case 8:
			case 9:
				break;
			}
		}

		private void RigDock()
		{
			Vector3 center = orders[12].Point;
			lockedHull = DemoVisualFactory.CreateEnemy(EnemyRole.Boss.ToString()).transform;
			lockedHull.SetParent(game.RunWorld, worldPositionStays: false);
			lockedHull.position = center;
			lockedHull.rotation = Quaternion.Euler(0f, 180f, 0f);
			Transform west = ShiftWorld.Node(game.RunWorld, "WestHoistHead", orders[10].Point + new Vector3(0.9f, 0f, 0.8f));
			Transform east = ShiftWorld.Node(game.RunWorld, "EastHoistHead", orders[11].Point + new Vector3(0.9f, 0f, 0.8f));
			Transform[] array = new Transform[2] { west, east };
			foreach (Transform parent in array)
			{
				ShiftWorld.Block(parent, "Mast", Vector3.up * 1.6f, new Vector3(0.24f, 3.2f, 0.24f), ShiftWorld.Steel);
				ShiftWorld.Block(parent, "Sheave", Vector3.up * 3.13f, new Vector3(0.52f, 0.34f, 0.52f), DemoGame.Yellow);
			}
			westCable = ShiftWorld.Cable(game.RunWorld, west.position + Vector3.up * 3.14f, center + new Vector3(-1.23f, 1.5f, 0f));
			eastCable = ShiftWorld.Cable(game.RunWorld, east.position + Vector3.up * 3.14f, center + new Vector3(1.23f, 1.5f, 0f));
		}

		private bool RequireParts(int amount)
		{
			if (Progress.Scrap >= amount)
			{
				return true;
			}
			float best = float.PositiveInfinity;
			ShiftDrop target = null;
			foreach (ShiftDrop d in drops)
			{
				if (d.Kind == ShiftDropKind.Parts)
				{
					float distance = (game.Player.position - d.Ground).sqrMagnitude;
					if (distance < best)
					{
						best = distance;
						target = d;
					}
				}
			}
			if (target == null)
			{
				target = Drop(ShiftDropKind.Parts, orders[work].Point - Vector3.forward * 0.8f, amount - Progress.Scrap);
			}
			ObjectivePoint = target.Ground;
			Objective = "捡黄色零件  " + Progress.Scrap + "/" + amount;
			return false;
		}

		private void NextOrder()
		{
			work++;
			packet = 0;
			reached = false;
			guards.Clear();
			ObjectivePoint = orders[work].Point;
			Objective = orders[work].Name;
			RequiresUse = false;
			bool hasBreaker = work == 1 || work == 10;
			game.SetBreaker(hasBreaker ? new Vector3?(orders[work].Point + ShiftWorld.At(-0.7f, -0.5f)) : ((Vector3?)null));
			nextFocus = 0f;
		}

		private bool TickOptionalInteraction(bool use, bool nearMain)
		{
			if (nearMain && RequiresUse)
			{
				return false;
			}
			if (Near(BonusPallet, 2.6f) && EventState(1) == ShiftSideState.Ready)
			{
				CanUseHere = true;
				nearbyAction = "{Interact}  装吊箱，拿 10 个零件";
				if (use && Progress.CompleteSideEvent(1))
				{
					hoistEvent.Hide();
					hoistLamp.gameObject.SetActive(value: false);
					game.Sound.Play("objective", 0.8f);
					game.ShowHint("吊箱装好了，零件 +10", 3f);
				}
				return use;
			}
			int index = ((!Near(YardCache, 3.1f)) ? (Near(HoistPanel, 3.1f) ? 1 : (-1)) : 0);
			if (index < 0)
			{
				return false;
			}
			ShiftSideState eventState = EventState(index);
			if (eventState == ShiftSideState.Defending)
			{
				nearbyAction = "守卫还剩 " + LivingCount(eventGuards[index]) + " 台";
				return false;
			}
			if (index == 0 && eventState == ShiftSideState.Ready)
			{
				CanUseHere = true;
				nearbyAction = "{Interact}  领零件和电池";
				if (use && Progress.CompleteSideEvent(0))
				{
					yardEvent.Hide();
					cacheLamp.gameObject.SetActive(value: false);
					Drop(ShiftDropKind.Battery, YardCache + ShiftWorld.At(1f, -1f), 2);
					game.QueueMutation();
					game.Sound.Play("objective", 0.8f);
					game.ShowHint("零件 +6，拿到电池，还能改一次武器。", 4f);
				}
				return use;
			}
			if (eventState != ShiftSideState.Available)
			{
				return false;
			}
			CanUseHere = true;
			nearbyAction = ((index == 0) ? "{Interact}  修冷却阀，拿电池（可选）" : "{Interact}  开吊机，拿吊箱（可选）");
			if (!use)
			{
				return false;
			}
			eventStarted[index] = true;
			SpawnPack((index == 0) ? Pack.Capacitor : Pack.Breacher, (index == 0) ? YardCache : HoistPanel, eventGuards[index], index);
			game.ShowHint((index == 0) ? "打掉蓄电机，再回来领电池。" : "打掉守卫，吊箱就能运到东边货梯。", 4f);
			game.Sound.Play("warn", 0.6f);
			return true;
		}

		private void TickEvents()
		{
			if (eventStarted[0] && !yardRewardReady && LivingCount(eventGuards[0]) == 0)
			{
				yardRewardReady = true;
				game.ShowHint("阀修好了，回西边的青圈领东西。", 4f);
			}
			if (eventStarted[1] && !normalHoistDelivered && LivingCount(eventGuards[1]) == 0)
			{
				normalHoistDelivered = true;
				ShiftWorld.Cargo(game.RunWorld, BonusPallet, coreCradle: false);
				hoistEvent.Circle(BonusPallet, 2f);
				hoistLamp.position = BonusPallet;
				game.ShowHint("吊箱到了，走之前去东边装上。", 4f);
			}
		}

		private void TickVoltage(float dt)
		{
			if (!Progress.RiskyRoute || Progress.Stage != RunStage.Maintenance || work >= 7)
			{
				return;
			}
			voltageTimer -= dt;
			if (voltageWarning && voltageTimer <= 0f)
			{
				voltageWarning = false;
				voltage.Hide();
				voltageTimer = 3.2f;
				DemoEffects.Explosion(PowerCabinet + Vector3.up * 0.35f, 2.8f, DemoGame.Energy);
				if (Near(PowerCabinet, 2.8f))
				{
					game.DamagePlayer(14f, PowerCabinet, "高压配电柜放电");
				}
			}
			else if (!voltageWarning && voltageTimer <= 0f && Near(PowerCabinet, 5.8f))
			{
				voltageWarning = true;
				voltageTimer = 1.2f;
				voltage.Circle(PowerCabinet, 2.8f);
				game.Sound.Play("warn", 0.55f);
			}
		}

		internal Vector3 BeltDrift(Vector3 point)
		{
			return yardBelt.Drift(point) + repairBelt.Drift(point);
		}

		private void SpawnPack(Pack pack, Vector3 site, List<DemoEnemy> members, int zone = -1)
		{
			if (zone < 0)
			{
				zone = Progress.ZoneIndex;
			}
			EliteVariant elite = EliteVariant.None;
			EnemyRole[] roster;
			switch (pack)
			{
			case Pack.Shield:
				roster = new EnemyRole[4]
				{
					EnemyRole.Shield,
					EnemyRole.Gunner,
					EnemyRole.Chaser,
					EnemyRole.Chaser
				};
				break;
			case Pack.Welding:
				roster = new EnemyRole[4]
				{
					EnemyRole.Gunner,
					EnemyRole.Gunner,
					EnemyRole.Shield,
					EnemyRole.Chaser
				};
				break;
			case Pack.Flank:
				roster = new EnemyRole[4]
				{
					EnemyRole.Dasher,
					EnemyRole.RailCrab,
					EnemyRole.Gunner,
					EnemyRole.Chaser
				};
				break;
			case Pack.Freight:
				roster = new EnemyRole[5]
				{
					EnemyRole.Carrier,
					EnemyRole.SlagSnail,
					EnemyRole.Repair,
					EnemyRole.Chaser,
					EnemyRole.Chaser
				};
				break;
			case Pack.Capacitor:
				roster = new EnemyRole[4]
				{
					EnemyRole.Gunner,
					EnemyRole.Repair,
					EnemyRole.Dasher,
					EnemyRole.Shield
				};
				elite = EliteVariant.Capacitor;
				break;
			case Pack.Breacher:
				roster = new EnemyRole[4]
				{
					EnemyRole.Dasher,
					EnemyRole.Carrier,
					EnemyRole.Dasher,
					EnemyRole.Gunner
				};
				elite = EliteVariant.Breacher;
				break;
			case Pack.Service:
				roster = new EnemyRole[5]
				{
					EnemyRole.Repair,
					EnemyRole.BellowsMoth,
					EnemyRole.Gunner,
					EnemyRole.Dasher,
					EnemyRole.Chaser
				};
				break;
			case Pack.Dock:
				roster = new EnemyRole[4]
				{
					EnemyRole.Shield,
					EnemyRole.Carrier,
					EnemyRole.Dasher,
					EnemyRole.Chaser
				};
				elite = EliteVariant.Breacher;
				break;
			default:
				roster = new EnemyRole[4]
				{
					EnemyRole.Gunner,
					EnemyRole.Dasher,
					EnemyRole.Chaser,
					EnemyRole.Chaser
				};
				break;
			}
			if (pack != Pack.Scrap && roster[^1] == EnemyRole.Chaser && random.Next(3) == 0)
			{
				roster[^1] = EnemyRole.Dasher;
			}
			float start = (float)random.NextDouble() * MathF.PI * 2f;
			for (int i = 0; i < roster.Length; i++)
			{
				float angle = start + (float)(i * 2) * MathF.PI / (float)roster.Length;
				Vector3 at = site + ShiftWorld.At(Mathf.Cos(angle), Mathf.Sin(angle)) * (7 + random.Next(4));
				if (zone == 0)
				{
					at.z = Mathf.Clamp(at.z, -9.5f, 13f);
				}
				if (zone == 1)
				{
					at.z = Mathf.Clamp(at.z, 23.5f, 45.2f);
					if (at.z < 40.4f)
					{
						at.x = (float)(Progress.RiskyRoute ? 1 : (-1)) * Mathf.Clamp(Mathf.Abs(at.x), 4.4f, 15.5f);
					}
				}
				if (zone == 2)
				{
					at.z = Mathf.Clamp(at.z, 52f, 79f);
				}
				at.x = Mathf.Clamp(at.x, -16f, 16f);
				if ((at - game.Player.position).sqrMagnitude < 12f)
				{
					at.x = Mathf.Clamp(at.x + (float)((at.x > game.Player.position.x) ? 4 : (-4)), -16.4f, 16.4f);
				}
				DemoEnemy enemy = game.Spawn(roster[i], at, (i == 0) ? elite : EliteVariant.None);
				if (enemy != null)
				{
					members?.Add(enemy);
				}
			}
		}

		internal void EnemyDown(DemoEnemy enemy)
		{
			bool heavy = enemy.Body.Role == EnemyRole.Boss;
			Progress.RecordKill(heavy);
			Vector3 ground = enemy.transform.position;
			Drop(ShiftDropKind.Parts, ground, heavy ? 6 : ((enemy.Elite == EliteVariant.None) ? 1 : 3));
			if (heavy)
			{
				core = Drop(ShiftDropKind.Core, ground + ShiftWorld.At(0.68f, 0.28f), 1);
				game.ShowHint("核心掉了，走进白圈就能捡。", 3f);
			}
			if (heavy || Progress.Kills % 4 == 0 || enemy.Body.Role == EnemyRole.Repair)
			{
				Drop(ShiftDropKind.Battery, ground + ShiftWorld.At(0.55f, -0.3f), (!heavy) ? 1 : 2);
			}
		}

		internal void PhaseChange()
		{
			if (!assistCalled)
			{
				assistCalled = true;
				Drop(ShiftDropKind.Battery, boss.transform.position + Vector3.right * 2.1f, 1);
				game.Sound.Play("boss_warn", 0.9f);
				game.ShowHint("它会连扫两次。等它砸空，再拆锯臂。", 5f);
			}
		}

		internal void RecordSalvage()
		{
			Progress.RecordSalvage();
		}

		internal int RandomIndex(int size)
		{
			if (size > 1)
			{
				return random.Next(size);
			}
			return 0;
		}

		private ShiftDrop Drop(ShiftDropKind kind, Vector3 point, int amount)
		{
			Vector3 ground = game.FindFreePosition(point, 0.35f);
			ShiftDrop d = new ShiftDrop(game.RunWorld, ground, kind, amount);
			drops.Add(d);
			return d;
		}

		private void TickDrops(float dt)
		{
			for (int i = drops.Count - 1; i >= 0; i--)
			{
				ShiftDrop drop = drops[i];
				if (drop.Tick(game, dt, BeltDrift(drop.Ground)))
				{
					if (drop.Kind == ShiftDropKind.Parts)
					{
						Progress.AddScrap(drop.Amount);
					}
					if (drop.Kind == ShiftDropKind.Battery)
					{
						game.Recharge(14 * drop.Amount, 48f);
					}
					if (drop.Kind == ShiftDropKind.Core)
					{
						HasCore = true;
						core = null;
						game.Sound.Play("core");
						DemoEffects.Pull(drop.Ground + Vector3.up * 0.55f, game.PlayerCenter);
						game.CarryCore(drop.Object);
					}
					else
					{
						game.PickupSound();
					}
					if (drop.Kind != ShiftDropKind.Core)
					{
						UnityEngine.Object.Destroy(drop.Object.gameObject);
					}
					drops.RemoveAt(i);
				}
			}
		}

		private bool Near(Vector3 p, float range)
		{
			return (game.Player.position - p).sqrMagnitude <= range * range;
		}

		private static int LivingCount(List<DemoEnemy> list)
		{
			int n = 0;
			foreach (DemoEnemy enemy in list)
			{
				if (enemy != null && !enemy.Body.IsDead)
				{
					n++;
				}
			}
			return n;
		}

		private DemoEnemy ClosestLiving(List<DemoEnemy> list)
		{
			float best = float.PositiveInfinity;
			DemoEnemy found = null;
			foreach (DemoEnemy enemy in list)
			{
				if (!(enemy == null) && !enemy.Body.IsDead)
				{
					float d = (enemy.transform.position - game.Player.position).sqrMagnitude;
					if (d < best)
					{
						best = d;
						found = enemy;
					}
				}
			}
			return found;
		}
	}
}
