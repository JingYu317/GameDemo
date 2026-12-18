using System.Collections;
using UnityEngine;

namespace NightShift
{
	internal sealed class MachineTactics
	{
		private enum Move
		{
			Idle,
			Strike,
			Charge,
			Bolt,
			Mortar,
			Repair,
			Slam,
			Sweep,
			Suppress,
			Scour,
			CrossArc,
			Hook
		}

		private readonly DemoEnemy unit;

		private readonly DemoGame game;

		private readonly EnemyDefinition data;

		private readonly DemoModelMotion motion;

		private readonly GroundOutline warning;
		private readonly GroundOutline secondArc;
		private readonly FoundryMachinePose machinery;

		private readonly float flankSide;

		private float rest;

		private float remaining;

		private float preparation;

		private float chargeLeft;

		private float socketWindow;

		private float repath;

		private float burstDelay;

		private float reach;

		private float width;

		private Vector3 origin;

		private Vector3 direction;

		private Vector3 impactPoint;

		private Vector3 travelWaypoint;

		private Vector3 navGoal;

		private Move move;

		private DemoEnemy repairTarget;

		private int pattern;

		private int followups;

		private int rounds;

		private bool inCharge;

		private bool hitOnCharge;

		internal int Phase { get; private set; }

		internal string MoveName { get; private set; }

		internal bool SocketOpen
		{
			get
			{
				if (data.Role == EnemyRole.Boss)
				{
					return socketWindow > 0f;
				}
				return true;
			}
		}

		private bool Chief => EnemyCatalog.IsStationChief(data.Role);
		internal bool ChiefRecovering => Chief && move == Move.Idle && socketWindow > 0f;
		internal bool Busy => move != Move.Idle;

		internal MachineTactics(DemoEnemy unit, DemoGame game, EnemyDefinition data, DemoModelMotion motion)
		{
			this.unit = unit;
			this.game = game;
			this.data = data;
			this.motion = motion;
			machinery = unit.GetComponentInChildren<FoundryMachinePose>();
			if (data.Role is EnemyRole.ArcSpider or EnemyRole.SwitchWarden)
				secondArc = new GroundOutline(game.RunWorld, "Second arc warning", DemoGame.Danger, .11f);
			flankSide = (((game.Enemies.Count & 1) == 0) ? 1 : (-1));
			rest = 1.15f + (float)(game.Enemies.Count % 5) * 0.24f;
			Phase = data.Role == EnemyRole.Boss || Chief ? 1 : 0;
			MoveName = "";
			warning = new GroundOutline(game.RunWorld, "Warning_" + data.Role, DemoGame.Danger, (data.Role == EnemyRole.Boss) ? 0.16f : 0.09f);
			if (data.Elite != EliteVariant.None)
			{
				Vector3 p = ((data.Role == EnemyRole.Dasher) ? new Vector3(0f, 1.05f, -0.35f) : new Vector3(0f, 1.73f, -0.15f));
				Transform crown = ShiftWorld.Node(unit.transform, "EliteEquipment_" + data.Elite, p);
				for (int i = -1; i <= 1; i += 2)
				{
					ShiftWorld.Part(crown, "Insulator", PrimitiveType.Cylinder, new Vector3((float)i * 0.25f, 0f, 0f), new Vector3(0.16f, 0.21f, 0.16f), data.DischargeOnArmorBreak ? DemoGame.Energy : DemoGame.Danger, lamp: true);
				}
			}
		}

		internal void Tick(float dt)
		{
			if (socketWindow > 0f)
			{
				socketWindow -= dt;
			}
			if (inCharge)
			{
				ContinueCharge(dt);
				return;
			}
			if (rounds > 0)
			{
				burstDelay -= dt;
				if (burstDelay <= 0f)
				{
					FireSuppression();
				}
				return;
			}
			if (move != Move.Idle)
			{
				remaining -= dt;
				machinery?.Wind(1f - Mathf.Clamp01(remaining / preparation));
                if(game.RunWorld.TryGetComponent<ShearFX>(out var polish)){
                    float visual=1-Mathf.Clamp01(remaining/preparation);
                    warning.Charge02(polish,visual);
                    secondArc?.Charge02(polish,visual);
                }
				if (motion != null)
				{
					motion.SetMotion(Vector3.zero);
					motion.Telegraph(1f - Mathf.Clamp01(remaining / preparation));
				}
				if (remaining <= 0f)
				{
					Impact();
				}
				return;
			}
			rest -= dt;
			repath -= dt;
			Vector3 delta = game.Player.position - unit.transform.position;
			float distance = delta.magnitude;
			Vector3 toward = ((delta.sqrMagnitude > 0.001f) ? delta.normalized : unit.transform.forward);
			bool visible = !Physics.Linecast(unit.Center, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore);
			if (data.RepairsAllies && rest <= 0f)
			{
				repairTarget = DamagedAlly();
				if (repairTarget != null)
				{
					Prepare(Move.Repair, 0.52f);
					return;
				}
			}
			if (rest <= 0f && visible && SelectAttack(distance))
			{
				return;
			}
			Vector3 destination = game.Player.position;
			float speed = data.Speed;
			if ((data.Role == EnemyRole.Dasher || data.Role == EnemyRole.CableHound) &&
				!unit.Body.Disarmed && distance > 4f && distance < 12f && visible)
			{
				destination += Vector3.Cross(Vector3.up, toward) * flankSide * Mathf.Min(3.2f, distance * 0.34f);
			}
			if (data.Role == EnemyRole.Repair)
			{
				DemoEnemy anchor = FriendlyAnchor();
				if (anchor != null)
				{
					Vector3 away = (anchor.transform.position - game.Player.position).normalized;
					destination = anchor.transform.position + away * 2f + Vector3.Cross(away, Vector3.up) * flankSide;
				}
				else if (distance < 5f)
				{
					destination = unit.transform.position - toward * 2f;
				}
			}
			if (unit.Body.CanUseRangedAttack && Phase == 0 && visible)
			{
				float desired = ((data.Role == EnemyRole.Carrier) ? 9f : 7.5f);
				if (distance < 3.6f)
				{
					destination = unit.transform.position - toward * 2f;
				}
				else if (distance < desired)
				{
					destination = unit.transform.position;
				}
			}
			if (unit.Body.Disarmed && Phase == 0)
			{
				speed = 3.5f;
			}
			if (Phase > 0)
			{
				speed = Chief ? data.Speed + (Phase - 1) * .38f : Phase == 2 ? 2.25f : 1.85f;
				if (data.Role == EnemyRole.Boss && !game.FactoryCombat) destination.z = Mathf.Max(51.5f, destination.z);
				if (distance < 3.1f)
				{
					destination = unit.transform.position;
				}
			}
			if (game.DefendingBay && DefenseRun.AttacksGate(data.Role) && distance > 3.2f)
			{
				destination = DefenseRun.Gate + Vector3.right * flankSide * .85f + Vector3.forward * 1.1f;
			}
			Vector3 travel = Vector3.zero;
			if ((destination - unit.transform.position).sqrMagnitude > 0.24f)
			{
				if (repath <= 0f || (destination - navGoal).sqrMagnitude > 2f)
				{
					navGoal = destination;
					travelWaypoint = game.NavigationPoint(unit.transform.position, destination);
					repath = 0.19f + 0.03f * Mathf.Abs(flankSide);
				}
				travel = travelWaypoint - unit.transform.position;
				travel.y = 0f;
				travel = Vector3.ClampMagnitude(travel * 4f, speed);
			}
			foreach (DemoEnemy other in game.Enemies)
			{
				if (!(other == null) && !(other == unit) && !other.Body.IsDead)
				{
					Vector3 away2 = unit.transform.position - other.transform.position;
					float sq = away2.sqrMagnitude;
					if (sq > 0.001f && sq < 1.5f)
					{
						travel += away2.normalized * (1.5f - sq) * 1.8f;
					}
				}
			}
			unit.transform.position = game.MoveBody(unit.transform.position, travel * dt, (Phase == 0) ? 0.43f : 0.85f);
			Vector3 facing = (visible ? toward : travel);
			Face(facing, dt * ((data.Role == EnemyRole.Shield && !unit.Body.Disarmed) ? 2.6f : 7f));
			if (motion != null)
			{
				motion.SetMotion(travel);
				motion.Telegraph(0f);
			}
		}

		private bool SelectAttack(float distance)
		{
			if (Chief) return ChiefAttack(distance);
			if (Phase > 0)
			{
				if (distance > 15f)
				{
					return false;
				}
				int beat = pattern++ % ((Phase == 2) ? 3 : 4);
				if (distance < 7.2f && beat == 1)
				{
					followups = ((Phase == 2) ? 1 : 0);
					Prepare(Move.Sweep, 1f);
				}
				else if (!unit.Body.Disarmed && (beat == 2 || (distance >= 11f && beat != 0)))
				{
					Prepare(Move.Suppress, 1.13f);
				}
				else
				{
					Prepare(Move.Slam, (Phase == 2) ? 1.08f : 1.28f);
				}
				return true;
			}
			if (unit.Body.Disarmed)
			{
				if (distance < 1.85f)
				{
					Prepare(Move.Strike, 0.42f);
					return true;
				}
				return false;
			}
			switch (data.Role)
			{
			case EnemyRole.CableHound when distance < data.AttackRange:
				followups = 1;
				Prepare(Move.Charge, .91f);
				return true;
			case EnemyRole.KilnCrawler when distance < data.AttackRange:
				Prepare(Move.Scour, 1.11f);
				return true;
			case EnemyRole.ArcSpider when distance < data.AttackRange:
				Prepare(Move.CrossArc, .84f);
				return true;
			case EnemyRole.ClampWalker when distance < data.AttackRange:
				Prepare(Move.Hook, .98f);
				return true;
			}
			if ((data.Role == EnemyRole.Dasher || data.ChargeFollowup) && distance < 7.3f)
			{
				followups = data.ChargeFollowup ? 1 : 0;
				Prepare(Move.Charge, 0.79f);
				return true;
			}
			if (unit.Body.CanUseRangedAttack && distance < data.AttackRange)
			{
				Prepare((data.Role == EnemyRole.Carrier) ? Move.Mortar : Move.Bolt, (data.Role == EnemyRole.Carrier) ? 0.85f : 0.67f);
				return true;
			}
			if (distance < 1.75f)
			{
				Prepare(Move.Strike, (data.Role == EnemyRole.Shield) ? 0.76f : 0.48f);
				return true;
			}
			return false;
		}

		private bool ChiefAttack(float distance)
		{
			if (distance > data.AttackRange) return false;
			int beat = pattern++ % 3;
			bool enraged = Phase == 2;
			float wind = enraged ? .92f : 1.18f;
			Move attack;
			switch (data.Role)
			{
				case EnemyRole.PressForeman:
					attack = beat == 0 || distance > 6f ? Move.Slam : Move.Sweep;
					break;
				case EnemyRole.PumpSentinel:
					attack = beat == 2 ? Move.Slam : Move.Scour;
					break;
				case EnemyRole.SwitchWarden:
					attack = beat == 1 ? Move.Suppress : Move.CrossArc;
					break;
				case EnemyRole.FreightHook:
					attack = beat == 2 ? Move.Slam : Move.Hook;
					break;
				default:
					attack = beat == 0 || distance > 6.4f ? Move.Charge : Move.Sweep;
					break;
			}
			followups = enraged && ((data.Role == EnemyRole.NightShunter && beat == 0)
				|| (data.Role == EnemyRole.PressForeman && attack == Move.Sweep && beat == 1)) ? 1 : 0;
			Prepare(attack, wind);
			return true;
		}

		private void Prepare(Move next, float seconds)
		{
			move = next;
			preparation = (remaining = seconds);
			origin = unit.transform.position;
			impactPoint = game.Player.position;
			direction = (impactPoint - origin).normalized;
			if (direction.sqrMagnitude < 0.01f)
			{
				direction = unit.transform.forward;
			}
			Face(direction, 1f);
			switch (move)
			{
			case Move.Strike:
				reach = 1.95f;
				width = 65f;
				warning.Sector(origin, direction, reach, width);
				break;
			case Move.Charge:
				if (Chief) MoveName = followups > 0 ? "连续冲撞" : "冲撞";
				reach = Mathf.Clamp(Vector3.Distance(origin, impactPoint) + 1.4f, 3.2f, Chief ? 12.8f : 8.1f);
				width = Chief ? 1.20f : 0.86f;
				warning.Lane(origin, direction, reach, width);
				if (data.Role == EnemyRole.CableHound)
					game.Sound.PlayContact("unit_hound", unit.Center, .84f);
				break;
			case Move.Scour:
				if (Chief) MoveName = "喷出热蒸汽";
				reach = data.AttackRange;
				width = 38f;
				warning.Sector(origin, direction, reach, width);
				game.Sound.PlayContact("unit_kiln", unit.Center, .90f, .89f);
				break;
			case Move.CrossArc:
				if (Chief) MoveName = "双路放电";
				reach = 10.2f;
				WarnCrossArc();
				game.Sound.PlayContact("unit_arc", unit.Center, .78f);
				break;
			case Move.Hook:
				if (Chief) MoveName = "磁钩拉拽";
				reach = Mathf.Min(data.AttackRange, VisibleShotLength(data.AttackRange));
				width = .57f;
				warning.Lane(origin, direction, reach, width);
				game.Sound.PlayContact("unit_clamp", unit.Center, .84f);
				break;
			case Move.Bolt:
				warning.Lane(origin, direction, VisibleShotLength(15.5f), 0.5f);
				break;
			case Move.Mortar:
				reach = 2.2f;
				warning.Circle(impactPoint, reach);
				break;
			case Move.Repair:
				if (repairTarget != null)
				{
					DemoEffects.Beam(unit.Center, repairTarget.Center, DemoGame.Energy, 0.23f);
				}
				break;
			case Move.Slam:
				MoveName = data.Role == EnemyRole.FreightHook ? "砸下吊钩" : "液压重击";
				reach = Phase == 2 ? 3.3f : 2.85f;
				warning.Circle(impactPoint, reach);
				break;
			case Move.Sweep:
				MoveName = ((followups > 0) ? "双臂横扫" : "摆臂横扫");
				reach = 6.55f;
				width = 72f;
				warning.Sector(origin, direction, reach, width);
				break;
			case Move.Suppress:
				MoveName = "锁线压制";
				reach = 17.5f;
				warning.Lane(origin, direction, VisibleShotLength(reach), 0.76f);
				break;
			}
			if (move != Move.Repair)
			{
				game.Warn(Phase > 0);
			}
			if (motion != null)
			{
				motion.SetMotion(Vector3.zero);
				motion.Telegraph(0.15f);
			}
		}

		private void Impact()
		{
			machinery?.Strike();
			secondArc?.Hide();
			if (motion != null)
			{
				motion.Kick((Phase > 0) ? 1.4f : 0.74f);
				motion.Telegraph(0f);
			}
			if (move != Move.Charge && move != Move.Suppress)
			{
				warning.Hide();
			}
			switch (move)
			{
			case Move.Charge:
				inCharge = true;
				hitOnCharge = false;
				chargeLeft = reach;
				return;
			case Move.Strike:
				if (InsideSector())
				{
					game.DamagePlayer(unit.Body.Disarmed ? 7f : data.Damage, origin, data.Name);
				}
				break;
			case Move.Scour:
				for (int i = -1; i <= 1; i++)
				{
					Vector3 bearing = Quaternion.Euler(0, i * width * .62f, 0) * direction;
					float length = GroundPressure.Clip(origin + Vector3.up * .78f, bearing, reach);
					if (length > .48f) game.FoundryFx.Furnace(origin + bearing * .18f, bearing, length, .75f);
				}
				if (InsideSector()) game.DamagePlayer(data.Damage, origin, data.Name);
				game.Sound.PlayContact("unit_kiln", unit.Center, .72f, 1.20f);
				break;
			case Move.CrossArc:
				FireCrossArc();
				break;
			case Move.Hook:
				StrikeHook();
				break;
			case Move.Bolt:
				Bolt(data.Damage, 10.6f, 15.5f, 0.13f);
				break;
			case Move.Mortar:
			{
				AttackProfile grenade = new AttackProfile
				{
					Module = ModuleKind.Grenade,
					SourceName = data.Name + " · 延时榴弹",
					Damage = data.Damage,
					ProjectileSpeed = 12f,
					Radius = reach,
					Fuse = 0.62f,
					Range = 15f
				};
				DemoProjectile.Grenade(game, unit.Center, impactPoint, grenade, hostile: true);
				break;
			}
			case Move.Repair:
				if (repairTarget != null && !repairTarget.Body.IsDead && !Physics.Linecast(unit.Center, repairTarget.Center, -1, QueryTriggerInteraction.Ignore))
				{
					repairTarget.Body.Repair(14f);
					DemoEffects.Beam(unit.Center, repairTarget.Center, DemoGame.Energy, 0.32f);
				}
				break;
			case Move.Slam:
				DemoEffects.TankRupture(impactPoint,reach);
				game.Sound.Play("explode", 0.73f);
				if ((game.Player.position - impactPoint).sqrMagnitude <= reach * reach &&
					!Physics.Linecast(impactPoint + Vector3.up*.76f, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore))
				{
					game.DamagePlayer(Chief ? data.Damage + (Phase - 1) * 4f : Phase == 2 ? 26f : 21f, impactPoint, data.Name);
				}
				break;
			case Move.Sweep:
			{
				DemoEffects.MeleeSweep(origin, direction, reach, width, true);
				game.Sound.PlayContact("impact", unit.Center, .85f, .82f);
				if (InsideSector())
				{
					game.DamagePlayer(Chief ? data.Damage : 23f, origin, data.Name);
				}
				if (followups > 0)
				{
					followups--;
					Prepare(Move.Sweep, 0.71f);
					return;
				}
				break;
			}
			case Move.Suppress:
				rounds = ((Phase == 2) ? 5 : 3);
				FireSuppression();
				return;
			}
			Recover();
		}

		private Vector3 ArcMuzzle(int side) => origin + Vector3.Cross(Vector3.up, direction) * (side * .45f);
		private Vector3 ArcCourse(int side)
		{
			Vector3 sidestep = Vector3.Cross(Vector3.up, direction) * (side == flankSide ? side * 1.67f : 0f);
			Vector3 route = impactPoint + sidestep - ArcMuzzle(side);
			route.y = 0;
			return route.sqrMagnitude > .001f ? route.normalized : direction;
		}

		private void WarnCrossArc()
		{
			for (int side = -1; side <= 1; side += 2)
			{
				Vector3 p = ArcMuzzle(side), heading = ArcCourse(side);
				float length = GroundPressure.Clip(p + Vector3.up * .85f, heading, reach);
				(side < 0 ? warning : secondArc).Lane(p, heading, length, .34f);
			}
		}

		private void FireCrossArc()
		{
			for (int side = -1; side <= 1; side += 2)
			{
				Vector3 heading = ArcCourse(side);
				Vector3 p = ArcMuzzle(side) + Vector3.up * .85f;
				DemoProjectile.Shoot(game, p, heading, new AttackProfile
				{
					Module = ModuleKind.Arc, SourceName = data.Name, Damage = data.Damage,
					ProjectileSpeed = 13.3f, Range = reach, Radius = .27f
				}, hostile: true);
				DemoEffects.Muzzle(p, heading, DemoGame.Energy, .65f);
			}
			game.Sound.PlayContact("unit_arc", unit.Center, .66f, 1.2f);
		}

		private void StrikeHook()
		{
			Vector3 delta = game.Player.position - origin;
			delta.y = 0;
			float ahead = Vector3.Dot(delta, direction);
			float lateral = Vector3.Cross(delta, direction).magnitude;
			bool caught = ahead >= 0f && ahead <= reach && lateral <= width &&
				!Physics.Linecast(unit.Center, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore);
			Vector3 end = origin + direction * Mathf.Clamp(caught ? ahead : reach, .35f, data.AttackRange) + Vector3.up * .52f;
			DemoEffects.MetalContact(end, -direction, caught);
			if (!caught) return;
			float health = game.Health;
			game.DamagePlayer(data.Damage, origin, data.Name);
			if (game.Playing && game.Health < health && !game.DrivingLoader)
				game.Player.position = game.MoveBody(game.Player.position, -direction * Mathf.Min(1.85f, ahead * .52f), .44f);
		}

		private void Bolt(float damage, float speed, float range, float radius)
		{
			Vector3 start = unit.Center + direction * 0.72f;
			start.y = game.PlayerCenter.y;
			AttackProfile shot = new AttackProfile
			{
				Module = ModuleKind.Arc,
				SourceName = data.Name,
				Damage = damage,
				ProjectileSpeed = speed,
				Range = range,
				Radius = radius
			};
			DemoProjectile.Shoot(game, start, direction, shot, hostile: true);
			DemoEffects.Muzzle(start, direction, DemoGame.Danger, 0.48f);
		}

		private float VisibleShotLength(float maximum)
		{
			if (!Physics.Raycast(origin + Vector3.up * 0.85f, direction, out var cover, maximum, -1, QueryTriggerInteraction.Ignore))
			{
				return maximum;
			}
			return cover.distance;
		}

		private void FireSuppression()
		{
			Bolt(13f, 15f, reach, 0.2f);
			if (motion != null)
			{
				motion.Kick(0.8f);
			}
			rounds--;
			burstDelay = 0.31f;
			if (rounds == 0)
			{
				warning.Hide();
				Recover();
			}
		}

		private void ContinueCharge(float dt)
		{
			Vector3 from = unit.transform.position;
			float step = Mathf.Min(chargeLeft, dt * 11.2f);
			Vector3 to = game.MoveBody(from, direction * step, Chief ? .85f : .46f);
			unit.transform.position = to;
			if (!hitOnCharge && DemoGame.SegmentDistance(game.Player.position, from, to) <= width)
			{
				hitOnCharge = true;
				game.DamagePlayer(data.Damage, from, data.Name + " · 冲撞");
			}
			if (motion != null)
			{
				motion.SetMotion(direction * 6f);
			}
			chargeLeft -= step;
			if (!(chargeLeft > 0.03f) || !((to - from).magnitude > step * 0.5f))
			{
				inCharge = false;
				warning.Hide();
				if (followups > 0)
				{
					followups--;
					Prepare(Move.Charge, 0.68f);
				}
				else
				{
					Recover();
				}
			}
		}

		private bool InsideSector()
		{
			Vector3 delta = game.Player.position - origin;
			if (delta.sqrMagnitude <= reach * reach && (delta.sqrMagnitude < 0.01f || Vector3.Angle(direction, delta) <= width))
			{
				return !Physics.Linecast(unit.Center, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore);
			}
			return false;
		}

		private void Recover()
		{
			if (Phase > 0)
			{
				socketWindow = ((move == Move.Suppress) ? 1.3f : 2.7f);
				rest = socketWindow;
				MoveName = Chief ? "收招破绽" : unit.Body.IsExposed ? "锯臂接口开放" : "液压复位";
			}
			else
			{
				rest = (unit.Body.Disarmed ? 1.15f : data.AttackInterval);
			}
			move = Move.Idle;
		}

		private DemoEnemy DamagedAlly()
		{
			DemoEnemy best = null;
			float lowest = 0.96f;
			foreach (DemoEnemy ally in game.Enemies)
			{
				if (!(ally == null) && !(ally == unit) && !ally.Body.IsDead && ally.Body.Role != EnemyRole.Boss && !(ally.Body.HealthNormalized >= lowest) && !((ally.Center - unit.Center).sqrMagnitude > 56f) && !Physics.Linecast(unit.Center, ally.Center, -1, QueryTriggerInteraction.Ignore))
				{
					best = ally;
					lowest = ally.Body.HealthNormalized;
				}
			}
			return best;
		}

		private DemoEnemy FriendlyAnchor()
		{
			DemoEnemy best = null;
			float nearest = 90f;
			foreach (DemoEnemy ally in game.Enemies)
			{
				if (!(ally == null) && !(ally == unit) && !ally.Body.IsDead && ally.Body.Role != EnemyRole.Repair)
				{
					float distance = (unit.transform.position - ally.transform.position).sqrMagnitude;
					if (distance < nearest)
					{
						nearest = distance;
						best = ally;
					}
				}
			}
			return best;
		}

		private void Face(Vector3 facing, float blend)
		{
			facing.y = 0f;
			if (facing.sqrMagnitude > 0.001f)
			{
				unit.transform.rotation = Quaternion.Slerp(unit.transform.rotation, Quaternion.LookRotation(facing), blend);
			}
		}

		internal void OnHit(DamageResult hit)
		{
			if (hit.BrokeArmor && data.DischargeOnArmorBreak)
			{
				game.StartCoroutine(Discharge(unit.transform.position));
			}
			if (hit.Killed)
			{
				Cancel();
			}
			else if (Phase == 1 && unit.Body.HealthNormalized <= 0.55f)
			{
				Cancel();
				Phase = 2;
				socketWindow = 3f;
				rest = 2.8f;
				pattern = 0;
				MoveName = "二段启动";
				if (!Chief) game.BossPhaseChanged();
				else game.BayContact(unit.transform.position, true);
				DemoEffects.Vent(unit.Center + Vector3.up * 0.8f, -unit.transform.forward);
			}
		}

		private IEnumerator Discharge(Vector3 point)
		{
			GroundOutline ring = new GroundOutline(game.RunWorld, "Warning_Capacitor", DemoGame.Danger, 0.12f);
			ring.Circle(point, 3.15f);
			game.Warn(heavy: false);
			yield return new WaitForSeconds(0.94f);
			if (game.Playing)
			{
				DemoEffects.Explosion(point + Vector3.up * 0.2f, 3.15f, DemoGame.Energy);
				if (Vector3.Distance(game.Player.position, point) <= 3.15f && !Physics.Linecast(point + Vector3.up * 0.7f, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore))
				{
					game.DamagePlayer(15f, point, "蓄电精英 · 破甲放电");
				}
			}
			Object.Destroy(ring.Root.gameObject);
		}

		internal void Cancel()
		{
			warning.Hide();
			secondArc?.Hide();
			machinery?.Wind(0f);
			move = Move.Idle;
			inCharge = false;
			rounds = 0;
			followups = 0;
			rest = 0.72f;
			if (motion != null)
			{
				motion.Telegraph(0f);
			}
		}

		internal void DestroyMarker()
		{
			if (warning.Root != null)
			{
				Object.Destroy(warning.Root.gameObject);
			}
			if (secondArc != null && secondArc.Root != null)
				Object.Destroy(secondArc.Root.gameObject);
		}
	}
}
