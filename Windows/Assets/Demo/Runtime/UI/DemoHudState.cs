using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
	[Serializable]
	public sealed class DemoHudState
	{
		public ShiftLeg ShiftLeg, SavedStop;
		internal NightBay Bay;
		internal bool Practice;
		internal int MachineMarks;
		internal float ChapterTime;
		internal int ChapterPick, ChapterReached;
		public float ShiftTime, ShiftBest;
		internal ReflowYard Reflow;
		public float ReflowBest, ReflowPressureBest;
		public int ReflowToolsBest;
		public bool ShiftRecord, RelayAvailable;
		public int ShiftPay;

		public float Health = 100f;

		public float MaxHealth = 100f;

		public float Armor;

		public float Heat;

		public bool Overheated;

		public float PulseCooldown;

		public float ReelCooldown;

		public float AnchorSeconds;

		public bool Reeling;

		public bool CraneAiming;

		public bool CraneInFlight;

		public float CraneCooldown;

		public int AttachedMachines;

		public int Level = 1;

		public float XpNormalized;

		public float Elapsed;

		public string ModuleName = "铆钉枪";

		public ModuleKind ActiveModule;

		public string AmmoText = "基础工具";

		public string Objective = "打掉黄甲，拆把武器";

		public string Hint = "";

		public int Credits;

		public int Salvages;

		public int Kills;

		public string ZoneName = "分拣场";

		public string BossName = "";

		public string BossTell = "";

		internal int SteelBossId;
        internal float SteelArmor, SteelStun, SteelMultiplier, SteelWind;
        internal bool SteelGuard;
        internal string SteelCast;
        public float BossHealthNormalized = 1f;

		public bool CanExtract;

		public Color ActiveModuleTint = new Color32(104, 184, 188, byte.MaxValue);

		public List<DemoChoiceData> Choices = new List<DemoChoiceData>();

		public float MasterVolume = 0.8f;

		public float MusicVolume = 0.55f;

		public float SfxVolume = 0.85f;

		public float Shake = 0.55f;

		public bool IsFullscreen;

		public string ResolutionLabel = "1600 × 900";

		public string RunSummary = "";

		public string SelectedRoute = "safe";

		public bool FullContract;

		public bool HasNextLevel;

		public bool IsRailLevel;

		public bool Driving;

		public float LoaderDashReady;

		public bool DroveThisStage;

		public int LoaderThrows;

		public int LoaderChain;

		public int LoaderCrushes;

		public string LoaderTool;

		public bool LoaderPromptAction;

		public bool AimHeld;

		internal RecoveryRun Recovery;
		internal BreakerYard Breakers;
		internal int Specimen, BreakerOwned, BreakerMint, BreakerPairs;
		internal BreakoutRun Breakout;

		internal LoaderFit RecoveryFit;

		internal RecoveryRecords RecoveryRecords;
		internal YardShift YardOrder;

		public string LoaderTag;

		public ShiftBindings Bindings = new ShiftBindings();
		internal ModuleKind ReadyWeapon;
		internal SupportKind ReadySupport;
		internal DemoSettings GearSettings;
		internal bool Campaign, SuggestPulse, ShowGuideToggle, HasRouteMark;
		internal string BattleNote, RouteLabel;
		internal Vector3 PulsePoint, RoutePoint;
		internal Vector3 RadarPlayer, RadarForward;
		internal Vector3? RadarSupply, RadarElite, RadarBoss;
		internal readonly Vector3[] RadarEnemies = new Vector3[96];
		internal int RadarCount;
		internal int StageParts;
		internal float PulseChargeTime, ReelChargeTime, AnchorLife, CraneChargeTime;
		internal DefenseRun Defense;
		internal int DefenseBestWave, DefenseBestScore;

		public string SupportName = "";

		public string SupportLabel = "";

		public bool ShowDamage = true;

		public string InteractKey = "Q";

		public string InteractLabel = "拆武器";

		public string GateAction;
        internal FactoryRun Expansion;
        internal float[] ExpansionBest;
        internal int ExpansionMarks;
		public Vector3 GateControls;
		public bool GateInterlocked;

		public float InteractProgressNormalized;

		public float Overclock;
		public bool OverclockActive;
		public float ForkliftDurability;
		public int ForkliftDurabilityValue;
		public int ForkliftDurabilityMax;
		public bool ForkliftSummonReady;
		public float OverclockSeconds;
		public int KillCombo;
		public float ComboNormalized;
		public RunModCard[] RunModDraft;
		public bool[] RunModRerolled;
		public string[] ModSlots;
		public int ModSwap;
		public bool ModRare;
		internal DemoGame.SortingPlan SortingFloor;
		internal Vector3? RadarStation;
		internal string PlantHint, NextPlant, SafePerk, DangerPerk, Perks;
		public int NextModKillsRemaining;
		public int TotalModsInstalled;
		public float ForkliftCleaveReady;
		public float ForkliftRocketReady;
		public string StyleLetter = "D";
		public int StyleTier;
		public float StyleNormalized;
		public bool TacticalFrenzyActive;
		public int SynergyFurnace;
		public int SynergyArc;
		public int SynergyMissile;
		public int SynergyHeavy;
		public bool CircuitShieldActive;
		public bool CircuitShorted;
		public int CircuitProgress;
		public int CircuitNextIndex;
		public Vector3? ActiveCircuitNodePos;
		public float ImpactFlashAlpha;
		public int BossPhaseIndex = 1;
		public string BossFormLabel = "";
		public float DuelMeter;
		public bool DuelReward;
		public string BossBannerTitle = "";
		public string BossBannerSub = "";
		public float BossBannerAlpha;

		public float HealthNormalized
		{
			get
			{
				if (!(MaxHealth > 0f))
				{
					return 0f;
				}
				return Mathf.Clamp01(Health / MaxHealth);
			}
		}
	}
}
