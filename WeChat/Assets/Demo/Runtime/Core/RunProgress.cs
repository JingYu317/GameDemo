using System;

namespace NightShift
{
	public sealed class RunProgress
	{
		public const float TargetDurationSeconds = 540f;

		public const float ExtractionDuration = 8f;

		public const int YardScrapTarget = 12;

		public const int MaintenanceScrapTarget = 30;

		public const int CargoScrapTarget = 40;

		private readonly bool[] sideEvents = new bool[2];

		public RunStage Stage { get; private set; }

		public float Elapsed { get; private set; }

		public int Scrap { get; private set; }

		public int Kills { get; private set; }

		public int Salvages { get; private set; }

		public bool BossDefeated { get; private set; }

		public float ExtractionProgress { get; private set; }

		public bool RiskyRoute { get; private set; }

		public string FailureReason { get; private set; }

		public int SideEventsCompleted => (sideEvents[0] ? 1 : 0) + (sideEvents[1] ? 1 : 0);

		public bool Active
		{
			get
			{
				if (Stage >= RunStage.SortingYard)
				{
					return Stage <= RunStage.Extraction;
				}
				return false;
			}
		}

		public int ZoneIndex { get; private set; }

		public int LiftLocks { get; private set; }

		public bool CanAdvance
		{
			get
			{
				switch (Stage)
				{
				case RunStage.SortingYard:
					if (Salvages >= 1)
					{
						return Scrap >= 12;
					}
					return false;
				case RunStage.Maintenance:
					return Scrap >= 30;
				case RunStage.LoadingDock:
					if (BossDefeated)
					{
						return Scrap >= 40;
					}
					return false;
				default:
					return false;
				}
			}
		}

		public string Objective
		{
			get
			{
				switch (Stage)
				{
				case RunStage.SortingYard:
					if (Salvages == 0)
					{
						return "击破持械机器的装甲，按 {Salvage} 拆取模块";
					}
					if (!CanAdvance)
					{
						return "收集零件 " + Scrap + " / " + 12;
					}
					return "回收达标 · 前往维修车间";
				case RunStage.Maintenance:
					if (!CanAdvance)
					{
						return "收集零件 " + Scrap + " / " + 30;
					}
					return "货物齐备 · 前往装卸区";
				case RunStage.LoadingDock:
					if (!BossDefeated)
					{
						return "击败重型拆解机，回收动力核心";
					}
					if (!CanAdvance)
					{
						return "补齐回收零件 " + Scrap + " / " + 40;
					}
					return "动力核心到手 · 启动撤离货梯";
				case RunStage.Extraction:
					return "守住货梯 " + (int)(ExtractionProgress * 100f) + "%";
				case RunStage.Completed:
					return "回收已装车";
				case RunStage.Failed:
					return FailureReason;
				default:
					return "接下委托，开始夜班";
				}
			}
		}

		public RunProgress()
		{
			Reset();
		}

		public void Start(bool riskyRoute = false)
		{
			Reset();
			RiskyRoute = riskyRoute;
			Stage = RunStage.SortingYard;
		}

		internal void ResumeFreight(bool dock, int scrap, bool hoistClaimed)
		{
			Stage = dock ? RunStage.LoadingDock : RunStage.Maintenance;
			ZoneIndex = dock ? 2 : 1;
			Scrap = Math.Max(scrap, dock ? MaintenanceScrapTarget : YardScrapTarget);
			sideEvents[1] = hoistClaimed;
		}

		public void Tick(float dt)
		{
			if (Active && Valid(dt) && dt > 0f)
			{
				Elapsed += dt;
			}
		}

		public void AddScrap(int amount)
		{
			if (Active && amount > 0)
			{
				Scrap = ((amount > int.MaxValue - Scrap) ? int.MaxValue : (Scrap + amount));
			}
		}

		public void RecordSalvage()
		{
			if (Active && Salvages < int.MaxValue)
			{
				Salvages++;
			}
		}

		public void RecordKill(bool boss = false)
		{
			if (Active)
			{
				if (Kills < int.MaxValue)
				{
					Kills++;
				}
				if (boss)
				{
					BossDefeated = true;
				}
			}
		}

		public bool TryAdvance()
		{
			if (!CanAdvance)
			{
				return false;
			}
			Stage = ((Stage == RunStage.SortingYard) ? RunStage.Maintenance : ((Stage == RunStage.Maintenance) ? RunStage.LoadingDock : RunStage.Extraction));
			if (Stage == RunStage.Maintenance)
			{
				ZoneIndex = 1;
			}
			else if (Stage == RunStage.LoadingDock)
			{
				ZoneIndex = 2;
			}
			return true;
		}

		public bool CompleteSideEvent(int index)
		{
			if (!Active || index < 0 || index >= sideEvents.Length || sideEvents[index])
			{
				return false;
			}
			sideEvents[index] = true;
			AddScrap((index == 0) ? 6 : 10);
			return true;
		}

		public bool IsSideEventComplete(int index)
		{
			if (index >= 0 && index < sideEvents.Length)
			{
				return sideEvents[index];
			}
			return false;
		}

		public bool TickExtraction(float dt, bool playerInside)
		{
			if (Stage != RunStage.Extraction || !playerInside || !Valid(dt) || dt <= 0f)
			{
				return false;
			}
			ExtractionProgress = Math.Min(1f, ExtractionProgress + dt / 8f);
			if (ExtractionProgress < 1f)
			{
				return false;
			}
			Stage = RunStage.Completed;
			return true;
		}

		public bool ReleaseLiftLock()
		{
			if (Stage != RunStage.Extraction || LiftLocks >= 2)
			{
				return false;
			}
			LiftLocks++;
			ExtractionProgress = (float)LiftLocks / 3f;
			return true;
		}

		public bool BoardLift()
		{
			if (Stage != RunStage.Extraction || LiftLocks != 2)
			{
				return false;
			}
			ExtractionProgress = 1f;
			Stage = RunStage.Completed;
			return true;
		}

		public void Fail(string reason = "回收员失去行动能力")
		{
			if (Active)
			{
				FailureReason = (string.IsNullOrEmpty(reason) ? "回收员失去行动能力" : reason);
				Stage = RunStage.Failed;
			}
		}

		public void Reset()
		{
			Stage = RunStage.Workshop;
			ZoneIndex = 0;
			Elapsed = 0f;
			Scrap = 0;
			Kills = 0;
			Salvages = 0;
			BossDefeated = false;
			ExtractionProgress = 0f;
			RiskyRoute = false;
			FailureReason = "";
			sideEvents[0] = false;
			sideEvents[1] = false;
			LiftLocks = 0;
		}

		private static bool Valid(float value)
		{
			if (!float.IsNaN(value))
			{
				return !float.IsInfinity(value);
			}
			return false;
		}
	}
}
