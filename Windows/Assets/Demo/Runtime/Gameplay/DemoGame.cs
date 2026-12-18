using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NightShift
{
	public sealed partial class DemoGame : MonoBehaviour
	{
		public const float CraneRecharge = 16f;

		public const float CraneRadius = 3.6f;

		public const float HotCraneRadius = 4.8f;

		private const float FirstContact = 0.43f;

		private const float SecondContact = 1.01f;

		private DropHammerRig crane;

		private float craneAge = -1f;

		private bool hotCast;

		private int strikesThisCast;

		public static readonly Color Energy = new Color32(104, 184, 188, byte.MaxValue);

		public static readonly Color Yellow = new Color32(231, 182, 74, byte.MaxValue);

		public static readonly Color Danger = new Color32(216, 91, 75, byte.MaxValue);

		public readonly List<DemoEnemy> Enemies = new List<DemoEnemy>();

		private DemoHud hud;

		private readonly DemoHudState state = new DemoHudState();

		private DemoSettings settings;
		internal YardShift YardOrder { get; private set; }

		private DemoModelMotion motion;

		private Transform weaponMount;

		private Transform magnetSocket;

		private GameObject baseYard;

		private GameObject yardLift;

		private GameObject weapon;

		private string screen = "workshop";

		private string previousScreen = "workshop";

		private Vector3 aim;

		private Vector3 velocity;

		private Vector3 dashDirection;

		private float health = 100f;

		private float elapsed;

		private float nextFire;

		private float nextSpawn;

		private float invulnerable;

		private float dashRemaining;

		private float dashCooldown;

		private float extraction;

		private float pullProgress;

		private float pullCooldown;

		private float cameraShake;

		private float hintUntil;

		private float navigationUntil;

		private int kills;

		private int salvages;

		private int spawned;

		private bool pulling;

		private bool upgradePending;

		private bool upgraded;

		private bool requireFireRelease = true;

		private bool risky;

		private string temporaryHint = "";

		private readonly Vector3 lift = new Vector3(0f, 0f, -8f);

		private DemoEnemy highlighted;

		private readonly HashSet<string> offered = new HashSet<string>(StringComparer.Ordinal);

		public const float ForkliftArrival = 18f;

		private bool wireTripped;

		private ShiftNavigation yardNavigation;
		private SortingGate sortingGate;

		private PlayerLoader loader;

		private bool startDriving = true;

		private FullShiftMission mission;

		private ShiftDamageNumbers numbers;

		private GameObject trialGate;

		private Transform supportRig;

		private Transform carriedCore;

		private float shieldRecharge;

		private float nextDrone;

		private float nextPickupSound;

		private float nextWarning;

		private float nextVent;

		private int pendingMutations;

		private ModuleKind? exhaustedModule;

		private Vector3 pullOrigin;

		private bool fullSelected;

		private bool supportPending;

		private bool wasVenting;

		private bool boarding;

		private bool supportBoost;

		private string lossSource = "";

		private readonly HashSet<ModuleKind> introducedModules = new HashSet<ModuleKind>();

		private readonly Dictionary<DemoEnemy, float> lastFieldHit = new Dictionary<DemoEnemy, float>();

		private static int shiftNumber;

		private FurnaceRun rail;

		private ShiftTicket railEntry;

		public const float PulseRadius = 5.5f;

		public const float PulseRecharge = 8f;

		public const float ReelRecharge = 10f;

		public const float AnchorWindow = 7f;

		private float pulseAge;

		private float blockedFor;

		private float reelAge;

		private Vector3 pulseOrigin;

		private readonly HashSet<DemoEnemy> shocked = new HashSet<DemoEnemy>();

		private readonly List<Vector3> cablePath = new List<Vector3>(180);

		private int rewindIndex;

		private SkillPressureFront front;

		private SkillWinch winch;

		internal const int HookCount = 3;

		private readonly DemoEnemy[] hooks = new DemoEnemy[HookCount];

		private readonly Vector3[] hookStarts = new Vector3[HookCount];

		private readonly DemoEnemy[] deliveredHooks = new DemoEnemy[HookCount];

		private float nextSkid;

		private float landedGrace;

		private bool railCaughtPulse;

		private bool craneComboArmed;

		private const float ThrowReach = 12.5f;

		private const float SawWidth = 0.9f;

		private const float CoilReach = 4.4f;

		private const float DrumRadius = 3.8f;

		private Transform breaker;

		private GroundOutline throwFootprint;

		private bool throwAiming;

		private bool aimingAtBreaker;

		public float CraneCooldown { get; private set; }

		public bool CraneAiming { get; private set; }

		public bool CraneInFlight => craneAge >= 0f;

		public Vector3 CraneTarget { get; private set; }

		public int CraneStrikes { get; private set; }

		public int HotCraneCasts { get; private set; }

		public int LastCraneHits { get; private set; }

		public PlayerLoadout Loadout { get; private set; }

		public HeatModel Heat { get; private set; }

		public Transform Player { get; private set; }

		public Transform RunWorld { get; private set; }

		public bool Playing
		{
			get
			{
				if (screen == "hud" && health > 0f)
				{
					return !boarding;
				}
				return false;
			}
		}

		private bool CanReadInput
		{
			get
			{
				if (Playing)
				{
					return Time.unscaledTime >= navigationUntil;
				}
				return false;
			}
		}

		public Vector3 PlayerCenter => Player.position + Vector3.up * 0.85f;

		public DemoAudio Sound { get; private set; }

		public Camera GameCamera { get; private set; }

		public DemoEnemy YardBoss { get; private set; }

		public bool YardBossDefeated { get; private set; }

		public bool FlywheelReady { get; private set; }

		public int FlywheelHits { get; private set; }

		public int ForkliftCounters { get; private set; }

		public string LastForkliftCounter { get; private set; }

		public bool DrivingLoader
		{
			get
			{
				if (loader != null)
				{
					return loader.Mounted;
				}
				return false;
			}
		}

		public DemoEnemy ForkLoad => loader?.Load;

		public Vector3 LoaderPosition => loader?.Position ?? Vector3.zero;

		public LoaderFit LoaderAttachment => loader?.Attachment ?? LoaderFit.Stock;

		public int LoaderThrows => loader?.Throws ?? 0;

		public int LoaderContacts => loader?.Contacts ?? 0;

		public int LoaderBestChain => loader?.BestChain ?? 0;

		public int LoaderCrushes => loader?.Crushes ?? 0;

		public int LoaderRebounds => loader?.Rebounds ?? 0;

		public int LoaderBursts => loader?.Bursts ?? 0;

		public bool LoaderShotInFlight
		{
			get
			{
				if (loader != null)
				{
					return loader.Flying;
				}
				return false;
			}
		}

		internal bool IsSalvagePrompt
		{
			get
			{
				if (!(highlighted != null))
				{
					return pulling;
				}
				return true;
			}
		}

		internal bool DashKeyDown => CommandPressed(ShiftControl.Dash);

		internal bool CanBoardLoader
		{
			get
			{
				if (loader != null && !loader.Mounted && !Reeling && !pulling && !CraneAiming && !CraneInFlight && (loader.Position - Player.position).sqrMagnitude < 7.2900004f && ClearCabDoor(loader.Position, Player.position))
				{
					if (breakout != null && (!breakout.CanBoard || breakout.CanIsolate(Player.position))) return false;
					if (rail != null && rail.NeedsSwitch)
					{
						return !((Player.position - rail.Target).sqrMagnitude <= 8.122499f);
					}
					return true;
				}
				return false;
			}
		}

		public bool FullContract => fullSelected;

		public RunStage Stage
		{
			get
			{
				if (mission != null)
				{
					return mission.Progress.Stage;
				}
				if (screen == "result")
				{
					return RunStage.Completed;
				}
				if (screen == "defeat")
				{
					return RunStage.Failed;
				}
				if (rail != null)
				{
					return RunStage.FurnaceTransfer;
				}
				if (!(screen == "hud") && !(screen == "upgrade") && !(screen == "pause"))
				{
					return RunStage.Workshop;
				}
				return RunStage.SortingYard;
			}
		}

		public Vector3 ObjectivePoint
		{
			get
			{
				if (rail == null)
				{
					if (mission != null)
					{
						return mission.ObjectivePoint;
					}
					return lift;
				}
				return rail.Target;
			}
		}

		public bool ObjectiveRequiresUse
		{
			get
			{
				if (rail == null)
				{
					if (mission != null)
					{
						return mission.RequiresUse;
					}
					return false;
				}
				return rail.NeedsSwitch;
			}
		}

		public int Parts
		{
			get
			{
				if (mission != null)
				{
					return mission.Progress.Scrap;
				}
				return 0;
			}
		}

		public bool HasCore
		{
			get
			{
				if (mission != null)
				{
					return mission.HasCore;
				}
				return false;
			}
		}

		public int RunSeed
		{
			get
			{
				if (mission != null)
				{
					return mission.Seed;
				}
				return 0;
			}
		}

		public int BossPhase
		{
			get
			{
				if (mission == null)
				{
					if (!(YardBoss != null) || YardBoss.Body.IsDead)
					{
						return 0;
					}
					return YardBoss.BossPhase;
				}
				return mission.BossPhase;
			}
		}

		public int SideEventsCompleted
		{
			get
			{
				if (mission != null)
				{
					return mission.Progress.SideEventsCompleted;
				}
				return 0;
			}
		}

		public ShiftSideState CoolantEventState
		{
			get
			{
				if (mission != null)
				{
					return mission.EventState(0);
				}
				return ShiftSideState.Locked;
			}
		}

		public ShiftSideState CargoEventState
		{
			get
			{
				if (mission != null)
				{
					return mission.EventState(1);
				}
				return ShiftSideState.Locked;
			}
		}

		public bool RiskyRoute => risky;

		public bool SupportBoosted => supportBoost;

		public int StoredModifications => pendingMutations;

		public float Health => health;

		public float RunElapsed => elapsed;

		public bool IsPulling => pulling;

		public string CurrentObjective => state.Objective;

		internal bool NeedsFirstModule
		{
			get
			{
				if (!roguelikeStageActive && !DefendingBay && expansion == null && !DrivingLoader && rail == null && (mission == null || mission.Progress.Stage == RunStage.SortingYard))
				{
					return salvages == 0;
				}
				return false;
			}
		}

		internal Vector3 PullOrigin => pullOrigin;

		private bool LookingAtWorkshop
		{
			get
			{
				if (screen != "workshop" && screen != "contract" && screen != "recovery" && screen != "breaker" && screen != "challenges")
				{
					if (screen == "settings" || screen == "controls")
					{
						return previousScreen == "workshop";
					}
					return false;
				}
				return true;
			}
		}

		private bool CanAdvanceToRail
		{
			get
			{
				if (!fullSelected && rail == null)
				{
					if (YardOrder != null) return YardOrder.Phase == YardPhase.Delivered;
					return YardBossDefeated;
				}
				return false;
			}
		}

		public FurnacePhase RailPhase => rail?.Phase ?? FurnacePhase.Inactive;

		public FurnaceRoute RailRoute => rail?.Route ?? FurnaceRoute.Undecided;

		public Vector3 RailCart => rail?.Cart ?? Vector3.zero;

		public int RailBoosts => rail?.Boosts ?? 0;

		public int RailHits => rail?.RamHits ?? 0;

		public bool RailWinchReleased
		{
			get
			{
				if (rail != null)
				{
					return rail.WinchReleased;
				}
				return false;
			}
		}

		public float PulseCooldown { get; private set; }

		public float ReelCooldown { get; private set; }

		public float AnchorSeconds { get; private set; }

		public bool Reeling { get; private set; }

		public int AttachedMachines { get; private set; }

		public int LastDeliveredMachines { get; private set; }

		public int BreakersTripped { get; private set; }

		public int ModulesThrown { get; private set; }

		public bool BreakerAvailable
		{
			get
			{
				if (breaker != null)
				{
					return breaker.gameObject.activeInHierarchy;
				}
				return false;
			}
		}

		public Vector3 BreakerPoint
		{
			get
			{
				if (!BreakerAvailable)
				{
					return Vector3.zero;
				}
				return breaker.position + Vector3.up * 0.85f;
			}
		}

		public bool TrialLiftReady
		{
			get
			{
				if (mission == null)
				{
					if (YardOrder != null) return YardOrder.Ready || YardOrder.Phase == YardPhase.Delivered;
					return YardBossDefeated;
				}
				return false;
			}
		}

		private void ResetCrane()
		{
			crane = null;
			craneAge = -1f;
			CraneAiming = (hotCast = false);
			craneComboArmed = false;
			CraneCooldown = 0f;
			strikesThisCast = LastCraneHits = HotCraneCasts = CraneStrikes = 0;
		}

		private void CancelCraneAim()
		{
			if (CraneAiming)
			{
				CraneAiming = false;
				crane.HideTarget();
			}
		}

		private void TickCrane(float dt, bool controls)
		{
			CraneCooldown = Mathf.Max(0f, CraneCooldown - dt * OverclockCooldownScale);
			if (crane != null)
			{
				crane.AgeMark(dt);
			}
			if (CraneInFlight)
			{
				craneAge += dt;
				if (strikesThisCast == 0 && craneAge >= 0.43f)
				{
					StrikeCrane(second: false);
				}
				if (DoubleDrop && strikesThisCast == 1 && craneAge >= 1.01f)
				{
					StrikeCrane(second: true);
				}
				float last = DoubleDrop ? 1.01f : 0.43f;
				if (craneAge >= last + 0.55f)
				{
					crane.Finish();
					craneAge = -1f;
					return;
				}
				float height;
				if (craneAge < 0.43f)
				{
					float t = Mathf.Clamp01((craneAge - 0.06f) / 0.37f);
					height = 7.4f * (1f - t * t);
				}
				else if (DoubleDrop && craneAge < 1.01f)
				{
					float t2 = Mathf.Clamp01((craneAge - 0.43f - 0.085f) / 0.49499997f);
					height = 3.4f * Mathf.Sin(t2 * MathF.PI);
				}
				else
				{
					height = 8.3f * Mathf.SmoothStep(0f, 1f, (craneAge - last - 0.085f) / 0.45f);
				}
				crane.Travel(height, DoubleDrop && strikesThisCast > 0);
				return;
			}
			ShiftPointer pointer = CombatPointer;
			if (!controls || Reeling || boarding || pointer.Canceled)
			{
				CancelCraneAim();
				return;
			}
			if (ConsumeIntent(ref queuedCrane, CraneCooldown))
			{
				if (crane == null)
				{
					crane = new DropHammerRig(RunWorld);
				}
				CraneAiming = true;
			}
			if (!CraneAiming)
			{
				return;
			}
			Vector3 target = Player.position + Player.forward * 4f;
			if (pointer.Valid)
			{
				Ray ray = GameCamera.ScreenPointToRay(pointer.Position);
				if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance))
				{
					target = ray.GetPoint(distance);
				}
			}
			target = Player.position + Vector3.ClampMagnitude(target - Player.position, 11f);
			CraneTarget = ShiftWorld.At(Mathf.Clamp(target.x, -WorldHalfX, WorldHalfX), Mathf.Clamp(target.z, WorldMinZ, WorldMaxZ));
			bool blocked = Physics.CheckSphere(CraneTarget + Vector3.up * 0.72f, 0.28f, -1, QueryTriggerInteraction.Ignore);
			bool furnaceHot = reflow?.FurnaceHot == true;
			bool hot = Heat.Normalized >= 0.5f || furnaceHot;
			crane.Preview(CraneTarget, blocked, HammerRadius(false), hot || DoubleHammer ? HammerRadius(hot) : 0f);
			if (CommandHeld(ShiftControl.Crane))
			{
				return;
			}
			bool released = TouchControls.Active ? touch.Released((int)ShiftControl.Crane) :
				Keyboard.current != null && Keyboard.current[settings.Bindings[ShiftControl.Crane]].wasReleasedThisFrame;
			if (!released)
			{
				CancelCraneAim();
				return;
			}
			if (blocked)
			{
				CancelCraneAim();
				ShowHint("落点被挡住了。", 1f);
				return;
			}
			CraneAiming = false;
			craneAge = 0f;
			craneComboArmed = !Recovering && landedGrace > 0f && LastDeliveredMachines > 0;
			int num = (LastCraneHits = 0);
			strikesThisCast = num;
			hotCast = hot;
			if (hotCast)
			{
				if (furnaceHot) reflow.VentHeat();
				else Heat.Recover(Heat.Capacity * 0.5f);
				HotCraneCasts++;
			}
			CraneCooldown = CraneCharge;
			crane.Drop(DoubleDrop);
			Sound.Play("ram_windup", 0.82f);
			Sound.PlayContact("crane_lock", CraneTarget, .58f, DoubleDrop ? .84f : 1.05f);
		}

		private void StrikeCrane(bool second)
		{
			int hitsBefore = LastCraneHits;
			strikesThisCast++;
			CraneStrikes++;
			float radius = HammerRadius(second && hotCast);
			rail?.PressGate(CraneTarget, radius);
			bool discharge = reflow?.CraneHit(CraneTarget, radius) == true;
			Vector3 origin = CraneTarget + Vector3.up * 0.72f;
			ArmYardPressure(origin, radius);
			bool completesReel = false, shattered = false;
			foreach (DemoEnemy enemy in Enemies)
			{
				if (!(enemy == null) && !enemy.Body.IsDead && (reflow == null || !enemy.ForkControlled) &&
					StampInReach(origin, enemy, radius))
				{
					float damage = DoubleHammer ? (second ? 60f : 48f) : (second ? 78f : 66f) + (HeavyHammer ? 42f : 0f);
					DamageResult hit = enemy.ReceiveHit(damage, enemy.Center + Vector3.up * 2f);
					shattered |= hit.BrokeArmor;
					completesReel |= craneComboArmed && Array.IndexOf(deliveredHooks, enemy) >= 0;
					if (!hit.Killed && enemy.IsForklift)
					{
						enemy.StopForkliftWithCrane();
					}
					LastCraneHits++;
					if (settings.ShowDamage && numbers != null && hit.HealthDamage + hit.ArmorDamage > 0)
					{
						numbers.Show(enemy.Center, hit.HealthDamage + hit.ArmorDamage, second ? DropHammerRig.Orange : ShiftWorld.Ivory);
					}
					if (hit.BrokeArmor)
					{
						DemoEffects.ArmorBreak(enemy.Socket, (enemy.Center - origin).normalized);
					}
					if (hit.Killed)
					{
						RegisterDeath(enemy, null);
					}
					else if (enemy.Body.Role != EnemyRole.Boss)
					{
						enemy.Interrupt(second ? 1.13f : .88f);
						if (enemy.NightRig == null && (expansion == null || !expansion.IsFixture(enemy)))
						{
							Vector3 outward = enemy.transform.position - CraneTarget;
							enemy.PushFromMelee(outward.normalized, second ? 7.4f : DoubleDrop ? 0.6f : 4.5f);
						}
					}
				}
			}
			int contacts = LastCraneHits - hitsBefore;
			OnCraneImpactHit(contacts);
			if (contacts > 0) BattleNote($"命中 {contacts} 台", 1f);
			DamageBarrelsInRadius(CraneTarget, radius, 80f);
			ResolveStamp(second, contacts, shattered);
			if (discharge) reflow.DischargeMagnet();
			if (completesReel)
			{
				craneComboArmed = false;
				PulseCooldown = 0f;
				Sound.Play("dispatch_latch", .6f);
				ShowHint("回收连击　震甲锤就绪", 2.2f);
			}
		}

		private FoundryGrade worldGrade;

		private void Start()
		{
			settings = DemoSettings.Load();
			Loadout = new PlayerLoadout();
			Heat = new HeatModel();
			baseYard = DemoVisualFactory.CreateArena();
			baseYard.transform.SetParent(base.transform);
			Light worldSun = CreateSliceLightingAndMarkers();
			GameObject cameraObject = new GameObject("DemoCamera");
			cameraObject.tag = "MainCamera";
			cameraObject.transform.SetParent(base.transform);
			GameCamera = cameraObject.AddComponent<Camera>();
			combatCamera = new CombatCamera(GameCamera);
			GameCamera.orthographic = true;
			GameCamera.orthographicSize = 11.5f;
			GameCamera.nearClipPlane = 0.1f;
			GameCamera.farClipPlane = 160f;
			GameCamera.backgroundColor = new Color32(119, 126, 136, 255);
			GameCamera.clearFlags = CameraClearFlags.Color;
			worldGrade = FoundryGrade.Attach(GameCamera, worldSun);
			cameraObject.AddComponent<AudioListener>();
			Sound = base.gameObject.AddComponent<DemoAudio>();
			Sound.SetLevels(settings);
			GameObject ui = new GameObject("DemoUI");
			ui.transform.SetParent(base.transform);
			hud = ui.AddComponent<DemoHud>();
			hud.Initialize(OnAction, GameCamera, Sound);
			hud.BindTouch(this);
			ResetWorld();
			ApplyDisplay();
			SetScreen("workshop");
			Debug.Log("NightShift initialized.");
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var launchArgs=System.Environment.GetCommandLineArgs();
            int districtArg=System.Array.IndexOf(launchArgs,"-district");
            if(districtArg>=0 && districtArg+1<launchArgs.Length &&
               int.TryParse(launchArgs[districtArg+1],out int district) && district>=2 && district<=30)
                StartPractice(ShiftRoute.Stops[district-1]);
            else if(System.Array.IndexOf(launchArgs,"-sortingA")>=0)
                StartPractice(ShiftRoute.Stops[0]);
#endif
		}

		private void ResetWorld()
		{
            CloseReel();Sound?.Engine(false);
            if(combatCamera!=null&&combatCamera.Axial){GameCamera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>()?.SetRenderer(-1);combatCamera.Axial=false;}
			StopAllCoroutines();
			ResetCombatFeel();
			DemoEffects.Clear();
			WorkshopVfx.ClearStage();
			if (RunWorld != null)
			{
				RunWorld.gameObject.SetActive(value: false);
				UnityEngine.Object.Destroy(RunWorld.gameObject);
			}
			RunWorld = new GameObject("RunWorld").transform;
			RunWorld.SetParent(base.transform);
			loader = null;
			reflow = null;
			expansion = null;
			foundryFx = null;
			yardProps = null;
			YardOrder = null;
			breakers = null;
			machineBay = null;
			sortingGate = null;
			recovery = null;
			defense = null;
			breakout = null;
			rail = null;
			ResetRoguelikeStage();
			baseYard.SetActive(value: true);
			yardLift.SetActive(value: true);
			ResetContractSystems();
			ResetSkills();
			Enemies.Clear();
			Loadout.Reset();
			Loadout.Workshop = settings.Workshop;
			stageParts = 0;
			Heat.Reset();
			health = 100f;
			elapsed = 0f;
			kills = 0;
			salvages = 0;
			spawned = 0;
			nextFire = 0f;
			nextSpawn = 4f;
			invulnerable = 0f;
			dashRemaining = 0f;
			dashCooldown = 0f;
			extraction = 0f;
			pullProgress = 0f;
			pullCooldown = 0f;
			cameraShake = 0f;
			pulling = false;
			upgradePending = false;
			upgraded = false;
			requireFireRelease = true;
			highlighted = null;
			offered.Clear();
			state.Choices.Clear();
			hintUntil = 0f;
			temporaryHint = "";
			GameObject model = DemoVisualFactory.CreatePlayer();
			model.transform.SetParent(RunWorld);
			Player = model.transform;
			Player.position = new Vector3(0f, 0f, -4f);
			motion = model.GetComponent<DemoModelMotion>();
			weaponMount = Player.Find("WeaponMount");
			magnetSocket = Player.Find("MagnetSocket");
			if (weaponMount == null)
			{
				throw new InvalidOperationException("Player visual is missing WeaponMount.");
			}
			weapon = null;
			EquipVisual(ModuleKind.Rivet);
			velocity = Vector3.zero;
		}

		private void Deploy()
		{
			// Stage 1 (分拣场) now runs on the unified pure-roguelike 30-stage combat director (ZERO default forklift, ZERO puzzles!)
			StartRoguelikeStage(shiftLeg != ShiftLeg.None ? shiftLeg : ShiftLeg.Yard);
		}

		internal void SpawnFirstCrew()
		{
			Spawn(EnemyRole.Gunner, ShiftWorld.At(0f, 13.5f));
			Spawn(EnemyRole.Shield, ShiftWorld.At(-12.5f, 8.5f));
			Spawn(EnemyRole.Chaser, ShiftWorld.At(13.0f, 9.5f));
			Spawn(EnemyRole.Dasher, ShiftWorld.At(-16.5f, 16.0f));
			Spawn(EnemyRole.Chaser, ShiftWorld.At(16.5f, 16.5f));
			Spawn(EnemyRole.Gunner, ShiftWorld.At(-8.0f, 19.5f));
			Spawn(EnemyRole.Carrier, ShiftWorld.At(8.5f, 20.5f));
			Spawn(EnemyRole.Repair, ShiftWorld.At(0f, 23.0f));
			ShowHint("大批失控机械涌入！用 {Pulse} 破甲，清敌积攒 [T] 召唤武装叉车。", 3.8f);
		}

		private void Update()
		{
			if(reel){if(SkipFilm||reelEnded||Time.realtimeSinceStartup-reelStart>28)CloseReel();return;}
            if (hud == null || Player == null)
			{
				return;
			}
			if (screen == "mod_draft" && Keyboard.current != null)
			{
				if (Keyboard.current.digit1Key.wasPressedThisFrame) { PickRunMod(0); return; }
				if (Keyboard.current.digit2Key.wasPressedThisFrame) { PickRunMod(1); return; }
				if (Keyboard.current.digit3Key.wasPressedThisFrame) { PickRunMod(2); return; }
			}
			if (screen == "gate_choice" && Keyboard.current != null)
			{
				if (Keyboard.current.digit1Key.wasPressedThisFrame) { PickNextSectorGate(false); return; }
				if (Keyboard.current.digit2Key.wasPressedThisFrame) { PickNextSectorGate(true); return; }
			}
			if (Playing)
			{
                if(steelBody!=null && !steelBody.IsDead && roguelikeStageBoss)
                    ReadSteelKeys(roguelikeStageBoss);
				if(TickFilm())return;
                TickCombatTime();
				float dt = Time.unscaledTime < freezeUntil ? 0f : Time.deltaTime;
				elapsed += dt;
				Heat.Tick(dt);
				TrackDropMovement();
				TickOverclock(dt);
				if (!Playing) return;
				dashCooldown = Mathf.Max(0f, dashCooldown - dt);
				invulnerable = Mathf.Max(0f, invulnerable - dt);
				pullCooldown = Mathf.Max(0f, pullCooldown - dt);
				if (!CombatPointer.Held)
				{
					requireFireRelease = false;
				}
				bool overUI = hud.PointerBlocksPlay;
				bool use = CanReadInput && !SeatLocked && !WantsPause && CommandPressed(ShiftControl.Interact);
                if(PressRun && link02!=null && link02.Tick(dt,use&&!overUI&&!shellVisual))use=false;
                if(TickShell(dt,use&&!overUI))use=false;
				if (use && !overUI && !Reeling && !pulling && !Recovering && (lineA?.Service() == true || approach?.Use() == true || works?.Use() == true || floorEvent?.Use() == true)) use = false;
				if (use && !overUI && !Reeling && !pulling && (expansion?.Use() == true || reflow?.Use() == true || machineBay?.Use() == true || breakers?.Use() == true || defense?.Use() == true))
				{
					use = false;
					if (!Playing) return;
				}
				if (use && !overUI && YardOrder?.Ready == true && AtShippingLift)
				{
					YardOrder.Stamp();
					SaveStop(ShiftLeg.Shear);
					Sound.Play("success", .86f);
					SetScreen("result");
					UpdateHud();
					return;
				}
				if (use && !overUI && !Reeling && !pulling && sortingGate != null && sortingGate.TryUse(Player.position, DrivingLoader))
					use = false;
				Vector3 beforeMovement = Player.position;
				bool startedDriving = DrivingLoader;
				if (DrivingLoader)
				{
					UpdateAim((ForkLoad != null) ? 0.2f : 0.85f, turnPlayer: false);
					if (reflow != null || ForkliftUltActive) TickSkills(dt);
					bool controls = CanReadInput && !requireFireRelease && (recovery == null || recovery.Seconds > 0f);
					if (use && !SeatLocked && !Recovering)
					{
						loader.Dismount();
						use = false;
					}
					else
					{
						loader.Drive(dt, ReadMovement(), aim, controls, overUI || CraneAiming);
					}
				}
				else
				{
					TickOnFoot(dt, overUI);
					use = use && !Reeling && !pulling;
					if (use && CanBoardLoader)
					{
						loader.Board();
						if (breakout?.Phase == BreakoutPhase.Press)
							ShowHint("左键按住铲起小机，对准压料口松手。", 3.4f);
						use = false;
					}
				}
				if (startedDriving == DrivingLoader)
				{
					yardProps?.Touch(beforeMovement, Player.position, DrivingLoader);
					if (!DrivingLoader) Footfalls(Player.position - beforeMovement);
				}
				sortingGate?.Tick(dt);
				yardProps?.Tick(dt);
				loader?.TickWorld(dt);
				if (expansion != null || reflow != null || machineBay != null || rail != null || mission != null || defense != null || YardOrder?.RushCleared == true || roguelikeStageActive)
				{
					TickSupport(dt);
				}
				if (rail != null)
				{
					rail.Tick(dt, use);
				}
				else if (mission != null)
				{
					mission.Tick(dt, use);
				}
				else if (machineBay != null)
				{
					machineBay.Tick(dt);
				}
				else if (expansion != null)
            {
                expansion.Tick(dt);
            }
            else if (reflow != null)
				{
					reflow.Tick(dt);
				}
				else if (breakers != null)
				{
					breakers.Tick(dt);
				}
				else if (defense != null)
				{
					defense.Tick(dt);
				}
				else if (recovery != null)
				{
					recovery.Tick(dt);
				}
				else if (breakout != null)
				{
					breakout.Tick(dt, use, beforeMovement);
				}
				else if (roguelikeStageActive)
				{
					TickRoguelikeStage(dt);
					if (Playing && lastMusicWave != roguelikeWave) SetScreenMusic();
				}
				else if (YardOrder != null)
				{
					YardOrder.Tick(dt);
				}
				else
				{
					UpdateEncounter();
					bool trialLiftReady = TrialLiftReady;
					if (trialLiftReady && BreakerAvailable)
					{
						SetBreaker(null);
					}
					if (trialLiftReady && Vector3.Distance(Player.position, lift) < 2.4f)
					{
						extraction = Mathf.Min(1f, extraction + dt / 4f);
						if (extraction >= 1f)
						{
							SetScreen("result");
						}
					}
				}
				if (Playing && !PressRun && RailPhase != FurnacePhase.Unloading)
				{
					OpenQueuedChoice();
				}
			}
			UpdateHud();
		}

		private void TickOnFoot(float dt, bool overUI)
		{
			ReadDodge(overUI);
			TryDodge(dt);
			bool num = TickSkills(dt);
			if (dropActive) return;
			if (!num)
			{
				UpdateMovement(dt);
			}
			UpdateAnchorCable();
			UpdateAim(turnPlayer: strikeAt < 0f);
            if(shellVisual){
                DriveShell(dt,!num&&!requireFireRelease&&CanReadInput&&!overUI&&!WantsPause&&!CraneAiming);
                return;
            }
            bool attached=PressRun && link02!=null && link02.Mode>=0;
            if(attached){
                link02.Drive(!num && !requireFireRelease && CanReadInput && !overUI && (TouchControls.Active?touch.Held(ShiftTouch.Throw):Mouse.current?.rightButton.isPressed==true));
            }
			bool vent = !num && CanReadInput && CommandHeld(ShiftControl.Vent);
			TickManualVent(vent, dt);
			bool requestPull = !num && CanReadInput && CommandPressed(ShiftControl.Salvage);
			bool usingThrow = !attached && !num && strikeAt < 0f && HandleThrowInput(overUI, requestPull);
			bool usingMelee = ReadMelee(!CraneAiming && !WantsPause && !num && !usingThrow && !requestPull && !overUI && !pulling && !vent);
			bool blockedByHudButton = overUI && CombatPointer.Pressed;
			if (!overUI && !hasActiveDraft) requireFireRelease = false;
			if (!num && !usingMelee && !usingThrow && !requestPull && !CraneAiming && CanReadInput && !requireFireRelease && !blockedByHudButton && !pulling && !vent && CombatPointer.Held && elapsed >= nextFire)
			{
				Fire();
			}
			highlighted = FindSalvageTarget();
			if (requestPull && !usingMelee)
			{
				TrySalvage();
			}
		}

		private void LateUpdate()
		{
			if (GameCamera == null || Player == null || LookingAtWorkshop)
			{
				return;
			}
			if (Playing)
			{
				float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
				combatCamera.OpenFloor = roguelikeStageActive;
				Vector3? threat = roguelikeStageActive && roguelikeStageBoss != null && !roguelikeStageBoss.Body.IsDead
					? roguelikeStageBoss.Center : (Vector3?)null;
				combatCamera.Tick(Player.position, aim, Player.forward, DrivingLoader, ForkLoad != null,
					cameraShake, settings.Shake, Time.unscaledTime, dt, threat, CraneAiming);
				cameraShake = Mathf.MoveTowards(cameraShake, 0f, dt * 3.25f);
                FilmCamera();
			}
			if (numbers != null)
			{
				numbers.Tick(Time.deltaTime, settings.ShowDamage);
			}
			Enemies.RemoveAll((DemoEnemy enemy) => enemy == null);
		}

		private Vector3 MovementDirection(Keyboard keyboard)
		{
			Vector2 input = Vector2.zero;
			if (keyboard != null)
			{
				input.x = (keyboard[settings.Bindings[ShiftControl.Right]].isPressed ? 1 : 0) - (keyboard[settings.Bindings[ShiftControl.Left]].isPressed ? 1 : 0);
				input.y = (keyboard[settings.Bindings[ShiftControl.Up]].isPressed ? 1 : 0) - (keyboard[settings.Bindings[ShiftControl.Down]].isPressed ? 1 : 0);
			}
			input = Vector2.ClampMagnitude(input, 1f);
			return CameraMovement(input);
		}

		private Vector3 CameraMovement(Vector2 input)
		{
			Vector3 right = GameCamera.transform.right;
			right.y = 0f;
			right.Normalize();
			Vector3 forward = Vector3.Cross(right, Vector3.up);
			return right * input.x + forward * input.y;
		}

		private void UpdateMovement(float dt)
		{
			if (dt <= 0f) return;
			Vector3 before = Player.position;
			Vector3 belt = mission != null ? mission.BeltDrift(before) : Vector3.zero;
			float walkSeconds = dt;
			if (dashRemaining > 0f)
			{
				float slice = Mathf.Min(dt, dashRemaining);
				float distance = DodgeTravel(dashRemaining - slice) - DodgeTravel(dashRemaining);
				Player.position = MoveBody(before, dashDirection * distance + belt * slice, .36f, SortingGate.FootClearance);
				dashRemaining -= slice;
				walkSeconds -= slice;
				velocity = Vector3.zero;
			}
			if (walkSeconds > 0f)
			{
				Vector3 desired = ReadMovement() * (pulling ? 3f : (CanReadInput && CommandHeld(ShiftControl.Vent) ? 3.4f : 5.8f)) *
					(expansion?.WalkFactor ?? 1f);
				if (roguelikeStageActive && !pulling) desired *= (Rampage?1.25f:1)*StyleMoveSpeedMultiplier * (floorEvent?.WalkScale ?? 1f);
				float acceleration = desired.sqrMagnitude <= .01f || Vector3.Dot(velocity, desired) < 0 ? 104f : 88f;
				float ramp = Mathf.Min(walkSeconds, (desired - velocity).magnitude / acceleration);
				Vector3 next = Vector3.MoveTowards(velocity, desired, acceleration * walkSeconds);
				Vector3 motionStep = next * walkSeconds + (velocity - next) * (.5f * ramp);
				velocity = next;
				Player.position = MoveBody(Player.position, motionStep + belt * walkSeconds, .36f, SortingGate.FootClearance);
			}
			motion?.SetMotion((Player.position - before) / dt);
		}

		internal void ResetBridgeWalker(Vector3 point)
		{
			Player.position = point;
			velocity = Vector3.zero;
			dashRemaining = 0;
			motion?.SetMotion(Vector3.zero);
		}

		public Vector3 MoveBody(Vector3 position, Vector3 displacement, float radius, float headroom = 0f)
		{
			for (int slide = 0; slide < 3; slide++)
			{
				float distance = displacement.magnitude;
				if (distance < 1E-07f)
				{
					break;
				}
				Vector3 direction = displacement / distance;
				Vector3 sweepBase = position + Vector3.up * .7f;
				bool checkHead = sortingGate != null && sortingGate.NeedsHeadClearance(position, distance, headroom);
				bool blocked = checkHead
					? Physics.CapsuleCast(sweepBase, position + Vector3.up * (headroom - radius), radius, direction, out var hit,
						distance + .018f, -1, QueryTriggerInteraction.Ignore)
					: Physics.SphereCast(sweepBase, radius, direction, out hit, distance + .018f, -1, QueryTriggerInteraction.Ignore);
				if (!blocked)
				{
					position += displacement;
					break;
				}
				Vector3 normal = hit.normal;
				normal.y = 0f;
				if (normal.sqrMagnitude < 0.01f)
				{
					break;
				}
				normal.Normalize();
				float travel = Mathf.Clamp(hit.distance - 0.018f, 0f, distance);
				position += direction * travel;
				Vector3 rest = displacement - direction * travel;
				float inward = Vector3.Dot(rest, normal);
				if (inward >= 0f)
				{
					position += rest;
					break;
				}
				displacement = rest - normal * inward;
				if (hit.distance < 0.009f)
				{
					position += normal * (0.0099f - hit.distance);
				}
			}
			position.y = 0f;
			position.x = Mathf.Clamp(position.x, -WorldHalfX, WorldHalfX);
			position.z = Mathf.Clamp(position.z, WorldMinZ, WorldMaxZ);
			return position;
		}

		private void UpdateAim(float height = 0.85f, bool turnPlayer = true)
		{
			ShiftPointer pointer = CombatPointer;
			if (!pointer.Valid || YardOrder?.Phase == YardPhase.Load && TouchControls.Active && !TouchControls.AcceptedAim)
			{
				aim = PlayerCenter + Player.forward * 10f;
				return;
			}
			Ray ray = GameCamera.ScreenPointToRay(pointer.Position);
			if (new Plane(Vector3.up, new Vector3(0f, height, 0f)).Raycast(ray, out float distance))
			{
				aim = ray.GetPoint(distance);
			}
			SteadyTouchAim();
			Vector3 direction = aim - PlayerCenter;
			direction.y = 0f;
			if (turnPlayer && direction.sqrMagnitude > 0.04f)
			{
				Player.rotation = Quaternion.Slerp(Player.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-24f * Time.deltaTime));
			}
		}

		private void Fire()
		{
			AttackProfile preview = Loadout.GetAttackProfile();
			if (!Heat.Fire(preview.HeatPerShot * 0.24f * OverclockHeatScale))
			{
				return;
			}
			AttackProfile shot = Loadout.CreateShot();
			shot.Damage *= Heat.DamageMultiplier * OverclockDamageMultiplier;
			nextFire = elapsed + shot.Cooldown * OverclockFireScale/(PressRun&&borrowed>0?1.6f:Rampage?1.35f:1);
			Transform muzzleTransform = ((weapon == null) ? null : weapon.transform.Find("Muzzle"));
			Vector3 muzzle = ((muzzleTransform != null) ? muzzleTransform.position : (weaponMount.position + Player.forward * 0.7f));
			Vector3 direction = aim - PlayerCenter;
			direction.y = 0f;
			if (direction.sqrMagnitude < 0.01f)
			{
				direction = Player.forward;
			}
			else
			{
				direction.Normalize();
			}
			// Prevent bullets from spawning inside a nearby wall/prop and vanishing with 0 damage
			if (Physics.Linecast(PlayerCenter, muzzle, -1, QueryTriggerInteraction.Ignore))
			{
				muzzle = PlayerCenter + direction * 0.35f;
			}
			CheckShotHitBarrels(muzzle, muzzle + direction * 18f, shot.Damage);
			CheckShotHitCircuitPylons(muzzle, muzzle + direction * 18f);
			OnPlayerShotSynergy(muzzle, direction);
			float tuning = (shot.WeaponRank - 1) * .25f;
			Sound.Play(shot.Module.ToString().ToLowerInvariant(), .7f + tuning * .17f);
			if (motion != null)
			{
				motion.Kick(.6f + tuning * .24f);
			}
			DemoEffects.Muzzle(muzzle, direction, PressRun&&borrowed>0?new Color(2,.15f,.025f):ModuleTint(shot.Module), .6f + tuning * .62f);
			if (shot.Module == ModuleKind.Saw && FlywheelReady)
			{
				FlywheelReady = false;
				FlywheelCut.Launch(this, muzzle, direction, shot.Damage * 1.86f);
				Sound.Play("wheel_cast", 0.92f);
				if (motion != null)
				{
					motion.Kick(1.2f);
				}
				cameraShake = Mathf.Max(cameraShake, 0.46f);
			}
			else if (shot.Module == ModuleKind.Arc)
			{
				FireArc(muzzle, direction, shot);
			}
			else if (shot.Module == ModuleKind.Grenade)
			{
				Vector3 target = muzzle + direction * Mathf.Clamp(Vector3.Distance(muzzle, aim), 2f, shot.Range);
				target.y = 0.3f;
				DemoProjectile.Grenade(this, muzzle, target, shot);
			}
			else
			{
				for (int i = 0; i < shot.ProjectileCount; i++)
				{
					float angle = ((float)i - (float)(shot.ProjectileCount - 1) * 0.5f) * 13f;
					Vector3 ray = Quaternion.Euler(0f, angle, 0f) * direction;
					// Keep the flash on the model, but don't start the projectile beyond a close target.
					Vector3 start = muzzle;
					float reach = Vector3.Distance(muzzle, PlayerCenter);
					foreach (var enemy in Enemies)
					{
						if (enemy == null || enemy.Body.IsDead) continue;
						Vector3 delta = enemy.Center - PlayerCenter;
						float along = Vector3.Dot(delta, ray);
						float clearance = enemy.HitRadius + shot.Radius;
						if (along < 0 || along > reach + clearance ||
							(delta - ray * along).sqrMagnitude > clearance * clearance) continue;
						start = PlayerCenter;
						break;
					}
					DemoProjectile.Shoot(this, start, ray, shot, hostile: false);
				}
				if (shot.SawOrbit)
				{
					DemoProjectile.Orbit(this, muzzle, shot, direction);
				}
			}
			if (Heat.Overheated)
			{
				Sound.Play("overheat_" + shot.Module.ToString().ToLowerInvariant(), 0.75f);
				DemoEffects.Vent(PlayerCenter, -Player.forward);
			}
		}

		private void FireArc(Vector3 origin, Vector3 direction, AttackProfile shot)
		{
			DemoEnemy target = BestTarget(origin, direction, shot.Range, 0.65f, null);
			if (target == null)
			{
				Vector3 end = origin + direction * shot.Range;
				if (Physics.Raycast(origin, direction, out var contact, shot.Range, -1, QueryTriggerInteraction.Ignore))
				{
					end = contact.point;
					if (contact.collider.TryGetComponent(out PressureTank tank)) tank.Arm();
				}
				DemoEffects.Beam(origin, end, Energy, 0.07f);
				return;
			}
			List<DemoEnemy> visited = new List<DemoEnemy>();
			if (shot.ChargedPiercingShot)
			{
				Vector3 end = origin + direction * shot.Range;
				if (Physics.Raycast(origin, direction, out var wall, shot.Range, -1, QueryTriggerInteraction.Ignore))
				{
					end = wall.point;
					if (wall.collider.TryGetComponent(out PressureTank tank)) tank.Arm();
				}
				DemoEffects.Beam(origin, end, Color.white, 0.16f);
				foreach (DemoEnemy enemy in Enemies)
				{
					if (enemy != null && !enemy.Body.IsDead && SegmentDistance(enemy.Center, origin, end) < enemy.HitRadius + 0.25f)
					{
						Hit(enemy, shot.Damage * 1.35f, shot.Module, shot.WeaponRank);
						visited.Add(enemy);
					}
				}
			}
			else
			{
				DemoEffects.Beam(origin, target.Center, Energy, 0.14f);
				bool unarmored = target.Body.Armor <= 0f;
				Hit(target, shot.Damage * (unarmored ? shot.WeakpointMultiplier : 1f), shot.Module, shot.WeaponRank);
				if (unarmored && shot.ArcOverload)
				{
					DemoEffects.Impact(target.Center, Vector3.up, Energy, 1.25f);
					foreach (DemoEnemy other in Enemies)
					{
						if (!(other == null) && !(other == target) && !other.Body.IsDead && !((other.Center - target.Center).sqrMagnitude > 3.8f) && !Physics.Linecast(target.Center, other.Center, -1, QueryTriggerInteraction.Ignore))
						{
							DemoEffects.Beam(target.Center, other.Center, Energy, 0.16f);
							Hit(other, shot.Damage * 0.42f, shot.Module);
						}
					}
				}
				visited.Add(target);
			}
			Vector3 start = target.Center;
			float damage = shot.Damage;
			for (int i = 0; i < shot.ChainTargets; i++)
			{
				DemoEnemy next = BestTarget(start, Vector3.zero, 4f, -1f, visited);
				if (next == null)
				{
					break;
				}
				damage *= shot.ChainFalloff;
				DemoEffects.Beam(start, next.Center, Energy, 0.15f);
				Hit(next, damage, shot.Module, shot.WeaponRank);
				visited.Add(next);
				start = next.Center;
			}
			if (shot.ArcField)
			{
				StartCoroutine(Field(target.Center, shot.FieldDuration, shot.Damage * 0.16f));
			}
		}

		private IEnumerator Field(Vector3 center, float duration, float damage)
		{
			float remaining = duration;
			GroundOutline ring = new GroundOutline(RunWorld, "ResidualArc", Energy, 0.055f);
			ring.Circle(center, 2f);
			while (remaining > 0f)
			{
				while (!Playing)
				{
					yield return null;
				}
				foreach (DemoEnemy enemy in Enemies)
				{
					if (!(enemy == null) && !enemy.Body.IsDead && !(Vector3.Distance(center, enemy.Center) >= 2f) && (!lastFieldHit.TryGetValue(enemy, out var previous) || !(elapsed - previous < 0.24f)))
					{
						lastFieldHit[enemy] = elapsed;
						DemoEffects.Beam(center + Vector3.up * 0.15f, enemy.Center, Energy, 0.1f);
						Hit(enemy, damage, ModuleKind.Arc);
					}
				}
				yield return new WaitForSeconds(0.25f);
				remaining -= 0.25f;
			}
			UnityEngine.Object.Destroy(ring.Root.gameObject);
		}

		public DemoEnemy BestTarget(Vector3 origin, Vector3 direction, float range, float cone, List<DemoEnemy> excluded)
		{
			DemoEnemy result = null;
			float best = float.MaxValue;
			foreach (DemoEnemy enemy in Enemies)
			{
				if (enemy == null || enemy.Body.IsDead || (excluded != null && excluded.Contains(enemy)))
				{
					continue;
				}
				Vector3 delta = enemy.Center - origin;
				delta.y = 0f;
				float distance = delta.magnitude;
				if (distance > range)
				{
					continue;
				}
				float dot = ((direction.sqrMagnitude > 0.01f) ? Vector3.Dot(delta.normalized, direction) : 1f);
				if (!(dot < cone) && !Physics.Linecast(origin, enemy.Center, -1, QueryTriggerInteraction.Ignore))
				{
					float score = distance + (1f - dot) * 3f;
					if (score < best)
					{
						result = enemy;
						best = score;
					}
				}
			}
			return result;
		}

		private DemoEnemy FindSalvageTarget()
		{
			DemoEnemy best = null;
			float score = float.MaxValue;
			foreach (DemoEnemy enemy in Enemies)
			{
				if (enemy == null || !enemy.CanDetach)
				{
					continue;
				}
				float distance = Vector3.Distance(PlayerCenter, enemy.Center);
				if (!(distance > 9f) && !Physics.Linecast(PlayerCenter, enemy.Center, -1, QueryTriggerInteraction.Ignore))
				{
					float candidate = Vector3.Distance(aim, enemy.Center) + distance * 0.25f;
					if (candidate < score)
					{
						best = enemy;
						score = candidate;
					}
				}
			}
			return best;
		}

		private void TrySalvage()
		{
			if (pulling || pullCooldown > 0f)
			{
				return;
			}
			ModuleKind module;
			if (highlighted == null)
			{
				ShowHint("先打掉黄甲，再绕过掩体靠近拆。", 2f);
			}
			else if (highlighted.Body.TryDetach(out module))
			{
				pulling = true;
				pullCooldown = 1f;
				invulnerable = Mathf.Max(invulnerable, 0.25f);
				Vector3 socket = highlighted.Socket;
				pullOrigin = new Vector3(socket.x, 0f, socket.z);
				DemoEffects.Unlatch(socket, (PlayerCenter - socket).normalized);
				Sound.Play("unlatch_" + module.ToString().ToLowerInvariant(), 0.8f);
				Transform part = highlighted.DetachVisual();
				if (highlighted.Body.Role == EnemyRole.Boss)
				{
					Hit(highlighted, highlighted.Body.MaxHealth * 0.16f, module);
				}
				StartCoroutine(PullModule(part, module));
			}
		}

		private IEnumerator PullModule(Transform part, ModuleKind module)
		{
			if (part == null)
			{
				part = DemoVisualFactory.CreateModule(module.ToString()).transform;
				part.position = highlighted.Center;
			}
			part.SetParent(RunWorld, worldPositionStays: true);
			Vector3 start = part.position;
            var cable = new FoundrySpan(RunWorld, "Magnetic pull");
			float t = 0f;
			while (t < 0.6f && part != null && Player != null)
			{
				if (!Playing)
				{
					yield return null;
					continue;
				}
				t += Time.deltaTime;
				float phase = Mathf.Clamp01((t - 0.12f) / 0.48f);
				pullProgress = Mathf.Clamp01(t / 0.6f);
				if (motion != null)
				{
					motion.SetPullPose(pullProgress);
				}
				float eased = phase * phase * (3f - 2f * phase);
				Vector3 end = weaponMount.position;
				part.position = Vector3.Lerp(start, end, eased) + Vector3.up * Mathf.Sin(phase * MathF.PI) * 1.4f;
				part.Rotate(0f, 600f * Time.deltaTime * (1f - phase), 0f, Space.World);
				Vector3 arm = ((magnetSocket == null) ? (PlayerCenter + Player.right * 0.4f) : magnetSocket.position);
                cable.Show(arm, part.position, .37f, new Color(.49f, 1.33f, 1.24f, .91f), -.12f);
				yield return null;
			}
			while (!Playing)
			{
				yield return null;
			}
			UnityEngine.Object.Destroy(cable.Root.gameObject);
			DemoEffects.Pull(start, weaponMount.position);
			if (part != null)
			{
				UnityEngine.Object.Destroy(part.gameObject);
			}
			EquipVisual(module);
			Loadout.Equip(module);
			ReportGear("salvage", "拆下并换上");
			Heat.Recover(25f);
			CraneCooldown = Mathf.Max(0f, CraneCooldown - 6f);
			salvages++;if(PressRun){invulnerable=Mathf.Max(invulnerable,.6f);if(Boost02(1))borrowed=6;DemoEffects.MagnetSnap(PlayerCenter,PlayerCenter+Vector3.up);}
			pulling = false;
			pullProgress = 0f;
			Sound.Play("install_" + module.ToString().ToLowerInvariant());
			cameraShake = 0.6f;
			if (motion != null)
			{
				motion.SetPullPose(0f);
				motion.Kick(1f);
			}
			ShowHint((salvages == 1) ? "左键用它打，按住右键瞄准，松手甩出去。" : ("换上了" + ModuleCatalog.Get(module).Name), (salvages == 1) ? 6 : 2);
			if (AnchorSeconds > 0f)
			{
				ShowHint("枪到手了。按 {Reel}，收索！", AnchorSeconds);
			}
			if (FlywheelReady)
			{
				landedGrace = Mathf.Max(landedGrace, 1.1f);
				ShowHint("飞轮到手。左键甩出去，回来还能切一刀。", 3f);
			}
			if (mission != null)
			{
				mission.RecordSalvage();
				if (introducedModules.Add(module))
				{
					QueueMutation();
				}
			}
			else if (!upgraded)
			{
				upgradePending = true;
			}
		}

		private void EquipVisual(ModuleKind module)
		{
			FlywheelReady = module == ModuleKind.Saw;
			if (weapon != null)
			{
				weapon.SetActive(value: false);
				UnityEngine.Object.Destroy(weapon);
			}
			weapon = DemoVisualFactory.CreateModule(module.ToString());
			weapon.transform.SetParent(weaponMount, worldPositionStays: false);
			weapon.transform.localPosition = Vector3.zero;
			weapon.transform.localRotation = Quaternion.identity;
		}

		public void Hit(DemoEnemy enemy, float damage, ModuleKind source, int weaponRank = 1)
		{
			HitFrom(enemy, damage, source, PlayerCenter, weaponRank);
		}

		internal void HitFrom(DemoEnemy enemy, float damage, ModuleKind source, Vector3 attacker, int weaponRank = 1)
		{
			if (!Playing || enemy == null || enemy.Body.IsDead)
			{
				return;
			}
			if(PressRun&&source==ModuleKind.Rivet&&enemy.Body.Armor>0)Sound.Iron("clang",.45f);
            if (CircuitShieldActive && (enemy.Body.Role == EnemyRole.Boss || enemy.Body.Role == EnemyRole.Shield || enemy.Body.Role == EnemyRole.Carrier))
			{
				damage *= 0.45f;
			}
			DamageResult hit = enemy.ReceiveHit(damage, attacker);
			OnWeaponDamageDealt(enemy, hit.HealthDamage + hit.ArmorDamage, source);if(Boost02(0)&&hit.ArmorDamage>0)Arc02(enemy,damage);
			Vector3 hitDir = (enemy.Center - attacker).normalized;
			float scale = (hit.BrokeArmor ? 1.20f : .68f) + .10f * (weaponRank - 1);
			DemoEffects.Impact(enemy.Center, hitDir, ModuleTint(source), scale);
			combatCamera?.ContactImpulse(hitDir, Time.unscaledTime, hit.BrokeArmor ? 0.65f : 0.22f);
			cameraShake = Mathf.Max(cameraShake, hit.BrokeArmor ? 0.34f : 0.08f);
			if (hit.BrokeArmor)
			{
				bool isBoss = enemy.Body.Role == EnemyRole.Boss || enemy.IsForklift || EnemyCatalog.IsStationChief(enemy.Body.Role);
				freezeUntil = Mathf.Max(freezeUntil, Time.unscaledTime + (isBoss ? 0.045f : 0.020f));
				if (isBoss) combatCamera?.FrameContact(enemy.Center, Time.unscaledTime);
			}
			if (weaponRank == WorkshopProgress.MaxRank && hit.BrokeArmor)
				ContactBeat(enemy.Center, false, .72f);
			if (settings.ShowDamage && numbers != null)
			{
				numbers.Show(enemy.Center, hit.HealthDamage + hit.ArmorDamage, (hit.ArmorDamage > 0f) ? Yellow : ShiftWorld.Ivory);
			}
			Sound.Play("hit_" + source.ToString().ToLowerInvariant(), 0.38f);
			if (hit.BrokeArmor)
			{
				Sound.Play("break", 0.68f);
				DemoEffects.ArmorBreak(enemy.Socket, (enemy.Center - PlayerCenter).normalized);
				if (enemy.Body.HasModule)
				{
					ShowHint(enemy.IsForklift ? "甲掉了，趁铁牛停车按 {Salvage} 拆飞轮。" : ((enemy.Body.Role == EnemyRole.Boss) ? "等锯臂收回，按 {Salvage} 拆。" : "甲掉了，靠近按 {Salvage} 拆。"), 2.5f);
				}
			}
			if (hit.Killed)
			{
				RegisterDeath(enemy, source);
			}
		}

		private void RegisterDeath(DemoEnemy enemy, ModuleKind? source)
		{
            if(plantFx && enemy==roguelikeStageBoss){
                plantFx.Temper(enemy.transform.position,Vector3.forward,6);
                SteelPunch(enemy.transform.position,.074f);
                Sound?.ForgeEnd(true);
                RetirePlant();
            }
            if(enemy.Body==steelBody){
                Sound?.ForgeEnd(true);
                mantisFx.Temper(enemy.transform.position,enemy.transform.forward,6.5f);
                SteelPunch(enemy.transform.position,.076f);
            }
			DropCore(enemy);
            kills++;if(PressRun)SalvageBurst(enemy.Center,ForkliftUltActive&&Boost02(4)?6:2);
			works?.Salvage(enemy);
			if (source.HasValue)
			{
				Loadout.RecordKill(source.Value);
			}
			bool isBoss = enemy.Body.Role == EnemyRole.Boss || enemy.IsForklift || EnemyCatalog.IsStationChief(enemy.Body.Role);
			bool isHeavy = isBoss || enemy.Body.Role == EnemyRole.Shield || enemy.Body.Role == EnemyRole.Carrier;
			Vector3 blastDir = enemy.LastHitDirection;
			Sound.Play("impact", isHeavy ? 0.72f : 0.48f);
			if(enemy.Body!=steelBody)DemoEffects.Explosion(enemy.Center, isHeavy ? 1.35f : 0.85f, Yellow);
			WorkshopVfx.PlayKillShatter(enemy.Center, blastDir, isHeavy);
			cameraShake = Mathf.Max(cameraShake, isBoss ? 0.85f : (isHeavy ? 0.36f : 0.16f));
			combatCamera?.ContactImpulse(blastDir, Time.unscaledTime, isHeavy ? 0.85f : 0.32f);
			// AAA twin-stick rule (Hades/Synthetik): NEVER yank camera or stutter on trash-mob kills; reserve Hitstop & zoom for Heavy/Boss!
			if (isBoss)
			{
				freezeUntil = Mathf.Max(freezeUntil, Time.unscaledTime + 0.068f);
				combatCamera?.FrameContact(enemy.Center, Time.unscaledTime);
				WorkshopVfx.PlayDropHammerBlast(enemy.Center, 3.2f, true);
			}
			else if (isHeavy)
			{
				freezeUntil = Mathf.Max(freezeUntil, Time.unscaledTime + 0.030f);
			}
			if (enemy.IsForklift)
			{
				DemoEffects.CounterBreak(enemy.Center, -enemy.transform.forward);
				DemoEffects.Explosion(enemy.Center + Vector3.up * 0.55f, 2.5f, Yellow);
				ForkliftDefeated();
			}
			if (mission != null)
			{
				mission.EnemyDown(enemy);
			}
			// Combat sustain: killing mobs restores HP so aggressive play stays alive!
			if (health > 0f && health < 100f)
			{
				health = Mathf.Min(100f, health + (isBoss ? 30f : (isHeavy ? 10f : 3f)));
			}
			RecordOverclockKill(enemy, source);
		}

		public void DamagePlayer(float amount, Vector3 from)
		{
			DamagePlayer(amount, from, "敌机火力");
		}

		internal void DamagePlayer(float amount, Vector3 from, string cause)
		{
			if (!Playing || Reeling || invulnerable > 0f || amount <= 0f || BlockWithShield(from))
			{
				return;
			}
			if (breakers?.BlockImpact(from) == true) return;
			float heavyMitigation = SynergyCount(IndustrialSynergy.Heavy) >= 2 ? 0.82f : 1f;
			amount *= 0.65f * heavyMitigation;
            if(PressRun&&steelPhase==2)amount*=.78f;
			// While driving the Summoned Armed Forklift, its heavy chassis Durability absorbs 100% of damage (Player HP is protected!)
			if (AbsorbDamageWithForklift(amount, from)) return;
			health = Mathf.Max(0f, health - amount);
			invulnerable = 0.85f;
			cameraShake = 0.65f;
			// The mantis contact already emits metal sparks at the hit point.
            if(!(roguelikeStageNumber==2 && lineA!=null && mantisMove!=0 && cause==factoryAction))
                DemoEffects.Impact(PlayerCenter, (PlayerCenter - from).normalized, Danger, 0.7f);
			if (motion != null)
			{
				motion.SetDamaged(0.16f);
			}
			Sound.Play("impact", 0.7f);
			if (health <= 0f)
			{
				lossSource = cause;
				if (mission != null)
				{
					mission.Progress.Fail(cause);
				}
				SaveRecovery(false);
				if (defense != null) { EndDefense(false, cause); return; }
				StopAllCoroutines();
				pulling = false;
				if (motion != null)
				{
					motion.SetPullPose(0f);
				}
				SetScreen("defeat");
			}
		}

		internal Vector3 FindFreePosition(Vector3 requested, float radius)
		{
			float maxZ = ((mission == null) ? 12.5f : (mission.MaxZ - 0.6f));
			requested.y = 0f;
			requested.x = Mathf.Clamp(requested.x, -17f, 17f);
			requested.z = Mathf.Clamp(requested.z, -10.7f, maxZ);
			for (int i = 0; i <= 96; i++)
			{
				Vector3 point = requested;
				if (i > 0)
				{
					float angle = (float)((i - 1) % 16) * MathF.PI / 8f;
					float ring = 1 + (i - 1) / 16;
					point += ShiftWorld.At(Mathf.Cos(angle), Mathf.Sin(angle)) * (ring * 1.25f);
				}
				if (!(Mathf.Abs(point.x) > 17.1f) && !(point.z < -10.7f) && !(point.z > maxZ) && !Physics.CheckSphere(point + Vector3.up * Mathf.Max(0.7f, radius), radius, -1, QueryTriggerInteraction.Ignore))
				{
					return point;
				}
			}
			return new Vector3(0f, 0f, Mathf.Clamp(requested.z, -7f, maxZ));
		}

		internal DemoEnemy Spawn(EnemyRole role, Vector3 position, EliteVariant elite = EliteVariant.None,
			EnemyDefinition configuration = null)
		{
			if (mission != null)
			{
				position = FindFreePosition(position, (role == EnemyRole.Boss) ? 1.4f : 0.7f);
			}
			else
			{
				bool found = false;
				for (int attempt = 0; attempt < 33; attempt++)
				{
					Vector3 candidate = position;
					if (attempt > 0)
					{
						float angle = (float)((attempt - 1) % 16) * MathF.PI / 8f;
						float radius = ((attempt <= 16) ? 1.8f : 3.6f);
						candidate += new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
					}
					float extent = roguelikeStageActive && role == EnemyRole.Boss ? 1.4f : .8f;
					bool inBounds = roguelikeStageActive
						? Mathf.Abs(candidate.x) <= WorldHalfX - extent && candidate.z >= WorldMinZ + extent && candidate.z <= WorldMaxZ - extent
						: Mathf.Abs(candidate.x) <= 17f && candidate.z >= -10f && candidate.z <= 12.5f;
					if (inBounds && !Physics.CheckSphere(candidate + Vector3.up * Mathf.Max(.7f, extent), extent, -1, QueryTriggerInteraction.Ignore))
					{
						position = candidate;
						found = true;
						break;
					}
				}
				if (!found)
				{
					return null;
				}
			}
			string appearance = FactoryCombat && !roguelikeStageActive && role == EnemyRole.Boss ? "YardEngine" : role.ToString();
			GameObject obj = DemoVisualFactory.CreateEnemy(appearance);
			obj.transform.SetParent(RunWorld);
			obj.transform.position = position;
			EnemyDefinition data = configuration ?? EnemyCatalog.Get(role, elite);
			if (roguelikeStageActive && configuration == null) TuneFactoryMachine(data);
			if (mission != null)
			{
				float tuning = 1f + (float)mission.Progress.ZoneIndex * 0.13f;
				data.Health *= tuning;
				data.Armor *= tuning;
				data.Damage *= (risky ? 0.83f : 0.7f);
			}
			DemoEnemy enemy = obj.AddComponent<DemoEnemy>();
			enemy.Initialize(this, data);
			Enemies.Add(enemy);
			spawned++;
			return enemy;
		}

		private void UpdateEncounter()
		{
			if (YardBossDefeated || YardBoss != null)
			{
				return;
			}
			if (elapsed >= 18f || (salvages > 0 && kills >= 3))
			{
				CallForklift();
			}
			else
			{
				if (elapsed < nextSpawn || TrialLiftReady)
				{
					return;
				}
				nextSpawn = elapsed + (risky ? 3.2f : 5.5f);
				int active = 0;
				bool salvageAvailable = false;
				foreach (DemoEnemy enemy in Enemies)
				{
					if (!(enemy == null) && !enemy.Body.IsDead)
					{
						active++;
						if (enemy.Body.HasModule)
						{
							salvageAvailable = true;
						}
					}
				}
				if (active < (risky ? 7 : 5))
				{
					EnemyRole role = ((!salvageAvailable) ? ((spawned % 3 == 0) ? EnemyRole.Carrier : ((spawned % 3 == 1) ? EnemyRole.Shield : EnemyRole.Gunner)) : EnemyRole.Chaser);
					Vector3 at = new Vector3((spawned % 2 == 0) ? (-12) : 12, 0f, 8 - spawned % 4 * 4);
					Spawn(role, at);
				}
			}
		}

		private bool OpenUpgrade()
		{
			state.Choices.Clear();
			offered.Clear();
			MutationDefinition[] available = Loadout.AvailableMutations(Loadout.CurrentModule);
			if (mission != null)
			{
				for (int i = available.Length - 1; i > 0; i--)
				{
					int j = mission.RandomIndex(i + 1);
					MutationDefinition swap = available[i];
					available[i] = available[j];
					available[j] = swap;
				}
			}
			for (int k = 0; k < Mathf.Min(3, available.Length); k++)
			{
				MutationDefinition option = available[k];
				offered.Add(option.Id);
				state.Choices.Add(new DemoChoiceData(option.Id, option.Name, option.Description, option.Combination, ModuleTint(option.Module)));
			}
			if (state.Choices.Count == 0)
			{
				return false;
			}
			SetScreen("upgrade");
			return true;
		}

		private void OnAction(string action)
		{
			if(skipFrame==Time.frameCount||reel||Arrival02>=0||dropActive||Shutdown02>0){if(action=="pause")skipFrame=Time.frameCount;return;}
            if (action == "pulse-guide" && screen == "pause")
			{
				GuideProfile.SkipPulseGuide = settings.SkipPulseGuide = !GuideProfile.SkipPulseGuide;
				GuideProfile.Save();
				UpdateHud();
				return;
			}
			if (boarding && screen == "hud")
			{
				return;
			}
			if (screen == "controls" && (action.StartsWith("bind:") || action == "default_keys"))
			{
				if (action == "default_keys")
				{
					settings.Bindings.Reset();
				}
				else
				{
					string[] parts = action.Split(':');
					if (parts.Length != 3 || !int.TryParse(parts[1], out var index) || !Enum.TryParse<Key>(parts[2], out var key) || !settings.Bindings.TrySet(index, key))
					{
						return;
					}
				}
				settings.Save();
				UpdateHud();
			}
			else if (action.StartsWith("master:") || action.StartsWith("music:") || action.StartsWith("sfx:") || action.StartsWith("shake:") || action.StartsWith("fullscreen:") || action.StartsWith("resolution:") || action == "damage:toggle")
			{
				if (screen == "settings")
				{
					ChangeSetting(action);
				}
			}
			else if (Time.unscaledTime < navigationUntil && action != "back")
			{
				hud.ShowScreen(screen);
			}
			else if (action.StartsWith("challenge:", StringComparison.Ordinal))
			{
				ChallengeAction(action);
			}
			else if (action.StartsWith("gear:", StringComparison.Ordinal))
			{
				SetReadyGear(action);
			}
			else if (action.StartsWith("chapters:", StringComparison.Ordinal))
			{
				ChapterAction(action);
			}
			else if (action.StartsWith("breaker:", StringComparison.Ordinal))
			{
				BreakerAction(action);
			}
			else if (action.StartsWith("recovery:", StringComparison.Ordinal))
			{
				HandleRecoveryAction(action);
			}
			else if (action == "contract:short" || action == "contract:full")
			{
				if (screen == "contract")
				{
					fullSelected = action == "contract:full";
					UpdateHud();
				}
			}
			else if (action.StartsWith("route:"))
			{
				if (screen == "contract")
				{
					risky = action == "route:risk";
					UpdateHud();
				}
			}
			else if (action.StartsWith("upgrade:"))
			{
				string id = action.Substring(8);
				if (ApplyChoice(id))
				{
					if (!id.StartsWith("loader_", StringComparison.Ordinal))
					{
						upgraded = true;
					}
					offered.Clear();
					SetScreen("hud");
				}
			}
			else if (action == "yard:start" && screen == "workshop")
			{
				ClockIn();
			}
			else if (action == "yard:cash" && screen == "upgrade" && YardOrder?.Phase == YardPhase.Offer)
			{
				YardOrder.TakeBase();
				offered.Clear();
				SetScreen("hud");
			}
			else if (action == "start_contract" && screen == "workshop")
			{
				contractBack = "workshop";
				SetScreen("contract");
			}
			else if (action == "start_breakout" && (screen == "workshop" || screen == "contract"))
			{
				StartBreakout();
			}
			else if ((action == "deploy" || action == "deploy_foot") && screen == "contract")
			{
				startDriving = action == "deploy" && !fullSelected;
				Deploy();
			}
			else if (action == "pause" && screen == "hud")
			{
				SetScreen("pause");
			}
			else if (action == "summon_forklift" && screen == "hud"&&Arrival02<0&&Shutdown02<=0)
			{
				TrySummonForklift();
			}
			else if (action.StartsWith("mod:swap:") && screen == "mod_draft" && int.TryParse(action.Substring(9), out int replace))
			{
				SelectModSwap(replace);
			}
			else if (action.StartsWith("mod:pick:") && screen == "mod_draft")
			{
				if (int.TryParse(action.Substring(9), out int slot))
					PickRunMod(slot);
			}
			else if (action.StartsWith("mod:reroll:") && screen == "mod_draft")
			{
				if (int.TryParse(action.Substring(11), out int slot))
					RerollRunMod(slot);
			}
			else if(action=="press:gate"&&screen=="result"&&shiftLeg==ShiftLeg.Shear)SetScreen("gate_choice");else if (action == "gate:safe" && screen == "gate_choice")
			{
				PickNextSectorGate(false);
			}
			else if (action == "gate:risk" && screen == "gate_choice")
			{
				PickNextSectorGate(true);
			}
			else if (action == "gate:result" && screen == "gate_choice")
			{
				SetScreen("result");
			}
			else if (action == "resume" && screen == "pause")
			{
				SetScreen("hud");
			}
			else if (action == "settings" && (screen == "pause" || screen == "workshop"))
			{
				previousScreen = screen;
				SetScreen("settings");
			}
			else if (action == "controls" && screen == "settings")
			{
				SetScreen("controls");
			}
			else if (action == "back")
			{
				if (screen == "controls")
				{
					SetScreen("settings");
				}
				else if (screen == "settings")
				{
					SetScreen(previousScreen);
				}
				else if (screen == "recovery")
				{
					SetScreen(recoveryBackScreen);
				}
				else if (screen == "breaker")
				{
					SetScreen(breakerBack);
				}
				else if (screen == "contract")
				{
					SetScreen(contractBack);
				}
				else if (screen == "chapters" || screen == "challenges")
				{
					SetScreen("workshop");
				}
			}
			else if (action == "next_level" && screen == "result")
			{
				if (OnShift && practiceLeg == ShiftLeg.None && settings.Ticket != null) ContinueShift();
				else if (CanAdvanceToRail) AdvanceToRail();
			}
			else if (action == "retry" && (screen == "pause" || screen == "defeat" || screen == "result"))
			{
				if (defense != null) StartDefense();
				else if (practiceLeg != ShiftLeg.None) { StartPractice(practiceLeg); }
				else if (OnShift && settings.Ticket != null)
				{
					ResumeStop();
				}
				else if (OnShift)
				{
					ClockIn();
				}
				else if (breakers != null)
				{
					StartBreaker(breakers.Index);
				}
				else if (recovery != null)
				{
					StartRecovery(recovery.Relay);
				}
				else if (breakout != null)
				{
					StartBreakout();
				}
				else if (rail != null && railEntry != null)
				{
					StartRailLevel();
				}
				else
				{
					Deploy();
				}
			}
			else if (action == "workshop" && (screen == "pause" || screen == "defeat" || screen == "result"))
			{
				railEntry = null;
				RestoreCampaignSettings();
				shiftLeg = practiceLeg = ShiftLeg.None;
				ResetWorld();
				SetScreen("workshop");
			}
			else if (action == "quit" && screen == "workshop")
			{
				settings.Save();
				Application.Quit();
			}
		}

		private void ChangeSetting(string action)
		{
			int split = action.IndexOf(':');
			string key = action.Substring(0, split);
			string value = action.Substring(split + 1);
			if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
			{
				number = Mathf.Clamp01(number);
				if (key == "master")
				{
					settings.Master = number;
				}
				if (key == "music")
				{
					settings.Music = number;
				}
				if (key == "sfx")
				{
					settings.Sfx = number;
				}
				if (key == "shake")
				{
					settings.Shake = number;
				}
			}
			if (key == "fullscreen")
			{
				settings.Fullscreen = value == "1";
				ApplyDisplay();
			}
			if (key == "damage" && value == "toggle")
			{
				settings.ShowDamage = !settings.ShowDamage;
			}
			if (key == "resolution")
			{
				string[] parts = value.Split('x');
				if (parts.Length == 2 && int.TryParse(parts[0], out var w) && int.TryParse(parts[1], out var h) && w >= 1280 && h >= 720)
				{
					settings.Width = w;
					settings.Height = h;
					ApplyDisplay();
				}
			}
			Sound.SetLevels(settings);
			settings.Save();
			UpdateHud();
		}

		private void ApplyDisplay()
		{
#if !UNITY_EDITOR
			if (ShiftTouch.Platform) return;
			Screen.SetResolution(settings.Width, settings.Height,
				settings.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
#endif
		}

		private void SetScreen(string next)
		{
			if(next=="result"||next=="workshop")ClearShell();
            bool leavingForkBench = next == "hud" && hud.ForkFittingVisible;
			ClearCombatBeat();
			CancelThrowAim();
			CancelCraneAim();
			if (next != "hud")
			{
				loader?.SuspendControls();
			}
			screen = next;
			if (screen == "gate_choice" || screen == "pause") state.Perks = PerkLoadout();
			if (screen == "gate_choice" && shiftLeg != ShiftLeg.None)
			{
				ShiftLeg target = ShiftRoute.Next(shiftLeg);
				state.SafePerk = GatePerk(false);
				state.DangerPerk = GatePerk(true);
				state.NextPlant = target == ShiftLeg.None ? "" : ShiftTicket.Place(target) + "    ·    " + PlantFor(ShiftRoute.Number(target)).Tip;
			}
			Time.timeScale = ((next == "hud") ? 1 : 0);
			requireFireRelease = true;
			navigationUntil = Time.unscaledTime + 0.12f;
			if (screen == "workshop")
			{
				ResetCampaignRunMods();
				PlaceWorkshop();
			}
			if (Sound != null)
			{
				SetScreenMusic();
			}
			UpdateHud();
			hud.ShowScreen(next);
			if (leavingForkBench) PlaceCombatCamera();
			if (next == "contract") Sound?.Play("dispatch_latch", .66f);
			else if (next != "workshop" && next != "hud" && next != "result" && next != "defeat")
				Sound?.Play("dispatch_tick", .48f);
		}

		private void UpdateHud()
		{
			state.Bindings = settings.Bindings;
			state.GearSettings = settings;
			state.StageParts = stageParts;
			WriteOverclockHud();
			ShiftTicket ticket = settings.Ticket;
			state.ReadyWeapon = ticket != null && settings.WeaponRevision <= ticket.WeaponRevision ? ticket.Weapon : settings.ReadyWeapon;
			state.ReadySupport = ticket != null && settings.SupportRevision <= ticket.SupportRevision ? ticket.Support : settings.ReadySupport;
			state.HasNextLevel = CanAdvanceToRail || (shiftLeg == ShiftLeg.Rail && RailPhase == FurnacePhase.Complete);
			state.ShiftLeg = shiftLeg;
			state.SavedStop = settings.Ticket?.Leg ?? ShiftLeg.None;
			state.ShiftTime = finishedShiftTime > 0f ? finishedShiftTime : ShiftClock;
			state.ShiftRecord = newShiftRecord;
			state.ShiftBest = settings.CampaignBest;
			state.ShiftPay = shiftPay;
			state.IsRailLevel = rail != null;
			state.PulseCooldown = PulseCooldown;
			state.PulseChargeTime = PulseCharge;
			state.ReelChargeTime = ReelCharge;
			state.AnchorLife = LongCable ? 10f : 7f;
			state.CraneChargeTime = CraneCharge;
			state.ReelCooldown = ReelCooldown;
			state.AnchorSeconds = AnchorSeconds;
			state.Reeling = Reeling;
			state.AttachedMachines = AttachedMachines;
			state.CraneCooldown = CraneCooldown;
			state.CraneAiming = CraneAiming;
			state.CraneInFlight = CraneInFlight;
			state.Health = health;
			state.MaxHealth = 100f;
			state.Heat = Heat.Normalized;
			state.Overheated = Heat.Overheated;
			state.Elapsed = elapsed;
			state.ChapterTime = ChapterTime;
			state.Kills = kills;
			state.Salvages = salvages;
			state.Credits = kills * 4 + salvages * 8;
			state.ModuleName = ModuleCatalog.Get(Loadout.CurrentModule).Name;
			state.AmmoText = (Heat.Overheated ? "过热排气" : (pulling ? "正在装配" : ("热量 " + Mathf.RoundToInt(Heat.Normalized * 100f) + "%")));
			state.ActiveModule = Loadout.CurrentModule;
			state.ActiveModuleTint = ModuleTint(Loadout.CurrentModule);
			state.Level = 1 + Loadout.MutationCount;
			state.XpNormalized = (TrialLiftReady ? 1f : ((YardBoss != null) ? (0.5f + 0.5f * (1f - YardBoss.Body.HealthNormalized)) : (0.5f * Mathf.Clamp01(elapsed / 18f))));
			state.CanExtract = TrialLiftReady;
			state.Objective = roguelikeStageActive ? "" : state.CanExtract ? "乘货梯撤离" : "夺回货梯   ·   铁牛 " + Mathf.Max(0, Mathf.CeilToInt(18f - elapsed)) + " 秒后到";
			state.Hint = ((elapsed < hintUntil) ? temporaryHint : "");
			state.InteractProgressNormalized = (pulling ? pullProgress : extraction);
			state.InteractKey = "Q";
			state.InteractLabel = (pulling ? "正在拆" : ((!(highlighted != null)) ? "拆武器" : (highlighted.IsForklift ? "拆飞轮" : ("拆" + ModuleCatalog.Get(highlighted.Body.Module).Name))));
			if (screen == "defeat" || screen == "result")
			{
				state.RunSummary = ((screen == "defeat") ? ("停机原因  " + lossSource + "\n") : "") + "拆回 " + salvages + " 件装备";
			}
			state.MasterVolume = settings.Master;
			state.MusicVolume = settings.Music;
			state.SfxVolume = settings.Sfx;
			state.Shake = settings.Shake;
			state.IsFullscreen = settings.Fullscreen;
			state.ResolutionLabel = settings.Width + " × " + settings.Height;
			state.SelectedRoute = (risky ? "risk" : "safe");
			UpdateContractHud();
			if (rail != null)
			{
				rail.WriteHud(state);
			}
			if (throwAiming || (Loadout.CurrentModule != ModuleKind.Rivet && highlighted == null && !pulling && state.InteractKey == "Q"))
			{
				state.InteractKey = "右键";
				if (throwAiming)
				{
					state.InteractLabel = (aimingAtBreaker ? "松手砸闸" : "松手甩出");
				}
				else if (Loadout.CurrentModule == ModuleKind.Saw)
				{
					state.InteractLabel = "甩锯切一排";
				}
				else
				{
					state.InteractLabel = ((Loadout.CurrentModule == ModuleKind.Arc) ? "甩线圈连电" : "甩弹鼓聚怪");
				}
			}
			state.Driving = DrivingLoader;
			state.GateAction = sortingGate != null && !pulling && !Reeling && sortingGate.IsNearControls(Player.position, DrivingLoader)
				? sortingGate.Caption : null;
			if (state.GateAction != null)
			{
				state.GateControls = sortingGate.Controls + Vector3.up * .28f;
				state.GateInterlocked = sortingGate.Interlocked;
			}
			state.DroveThisStage = false;
			state.LoaderTag = "";
			state.LoaderPromptAction = false;
			state.AimHeld = throwAiming || CraneAiming;
			if (loader != null)
			{
				loader.WriteHud(state, CanBoardLoader);
			}
			state.InteractKey = ((state.InteractKey == "Q") ? ShiftBindings.Label(settings.Bindings[ShiftControl.Salvage]) : ((state.InteractKey == "E") ? ShiftBindings.Label(settings.Bindings[ShiftControl.Interact]) : state.InteractKey));
			UpdateRecoveryHud();
			UpdateBreakoutHud();
			bool touchLayout = TouchControls.Active;
			state.YardOrder = YardOrder;
			if (YardOrder != null) WriteYardOrderHud(touchLayout);
			WriteBreakerHud();
			WriteChapterHud();
			WriteReflowHud();
			WriteExpansionHud();
			WriteRoguelikeHud();
			WriteDefenseHud();
			WriteBattleFeedback(touchLayout);
			WriteDuelHud(touchLayout);
			if (OnShift && screen == "hud") state.ZoneName = (reflow?.Pressure == true ? "高压  " : practiceLeg == ShiftLeg.None ? "" : "试玩  ") + ShiftRoute.Number(shiftLeg) + "/" + ShiftRoute.Stops.Length + "  " + ShiftTicket.Place(shiftLeg);
			state.Hint = touchLayout ? TouchHint(state.Hint) : settings.Bindings.Format(state.Hint);
			state.Objective = touchLayout ? TouchHint(state.Objective) : settings.Bindings.Format(state.Objective);
			hud.SetState(state);
		}

		public void ShowHint(string text, float duration)
		{
			temporaryHint = text;
			hintUntil = elapsed + duration;
		}

		internal Vector3 ShippingLift => lift;
		internal bool AtShippingLift => (Player.position - lift).sqrMagnitude <= 6.25f;

		private void WriteYardOrderHud(bool touchLayout)
		{
			var job = YardOrder;
			bool loaded = ForkLoad != null;
			state.GateAction = null;
			state.Hint = "";
			state.LoaderTool = "";
			state.LoaderPromptAction = false;
			state.InteractLabel = "";
			state.Credits = job.Total;
			state.CanExtract = job.Ready;
			switch (job.Phase)
			{
			case YardPhase.Load:
				state.Objective = loaded || LoaderShotInFlight ? "把小机甩进压料口" : "铲起第一台小机";
				state.Hint = LoaderShotInFlight ? "" : loaded ? "对准投料口，松手" :
					touchLayout ? "按住小机，货叉会向前铲" : "瞄准小机，按住左键铲起";
				break;
			case YardPhase.Offer:
				state.Objective = "第一捆已入秤";
				break;
			case YardPhase.Rush:
				state.Objective = job.Order + "　" + Mathf.CeilToInt(job.Seconds) + " 秒";
				state.Hint = !loaded && !LoaderShotInFlight ? (job.LastMiss ?? "铲起供料小机") : job.Fit == LoaderFit.Burst ?
					"移动落点，让两台标记机同时亮起" : "瞄准撞墙点，调整折返线直到目标亮起";
				break;
			case YardPhase.Checkout:
				state.Objective = "去货梯交货　" + job.Total;
				state.Hint = AtShippingLift ? (touchLayout ? "点交互交货" : "按 {Interact} 交货") :
					job.RushCleared ? (YardBossDefeated ? "铁牛赏金已计入" : "已领护盾。现在交货，或击倒铁牛再赚 200") :
					job.Fit == LoaderFit.Stock ? "把车开到货梯" : "加急超时。把首捆送到货梯领 60";
				break;
			}
			if (!DrivingLoader && (job.Phase == YardPhase.Load || job.Phase == YardPhase.Rush))
				state.Hint = CanBoardLoader ? (touchLayout ? "点交互上车" : "按 {Interact} 上车") : "回到叉车旁";
		}

		private Light CreateSliceLightingAndMarkers()
		{
			Light sun = DemoVisualFactory.CreateYardLighting(base.transform);
			yardLift = new GameObject("G1_ReturnLift");
			Transform platform = yardLift.transform;
			platform.SetParent(base.transform);
			platform.position = lift;
			DemoVisualFactory.CreateReturnLiftDeck().transform.SetParent(platform, worldPositionStays: false);
			GameObject obj = (trialGate = DemoGeometry.Box("MaintenanceGate_ClosedForG1", new Color32(55, 66, 69, byte.MaxValue)));
			obj.transform.SetParent(base.transform);
			obj.transform.position = new Vector3(0f, 0.9f, 14.2f);
			obj.transform.localScale = new Vector3(11f, 1.8f, 0.4f);
			obj.AddComponent<BoxCollider>();
			return sun;
		}

		public static Color ModuleTint(ModuleKind module)
		{
			return module switch
			{
				ModuleKind.Grenade => Danger, 
				ModuleKind.Arc => Energy, 
				_ => Yellow, 
			};
		}

		public static float SegmentDistance(Vector3 point, Vector3 a, Vector3 b)
		{
			Vector3 delta = b - a;
			float t = ((delta.sqrMagnitude < 1E-06f) ? 0f : Mathf.Clamp01(Vector3.Dot(point - a, delta) / delta.sqrMagnitude));
			return Vector3.Distance(point, a + delta * t);
		}

		private void OnApplicationFocus(bool focus)
		{
#if NIGHTSHIFT_CAMPAIGN_CHECK
			if (CampaignCheck.IsRunning) return;
#endif
			if (!focus) ReleaseTouchInput();
			if (!focus && Playing && hud != null && !reel && Arrival02<0 && !dropActive)
			{
				SetScreen("pause");
			}
		}

		private void OnDestroy()
		{
            CloseReel();
			ResetBossUltimates();
			Time.timeScale = 1f;
			DemoEffects.Clear();
			WorkshopVfx.ClearStage();
			Cursor.visible = true;
		}

		private void ResetYardDuel()
		{
			YardBoss = null;
			bool flag = (FlywheelReady = false);
			YardBossDefeated = (wireTripped = flag);
			int forkliftCounters = (FlywheelHits = 0);
			ForkliftCounters = forkliftCounters;
			LastForkliftCounter = "";
			yardNavigation = null;
		}

		private void CallForklift()
		{
			if (mission == null && !YardBossDefeated && !(YardBoss != null))
			{
				Vector3 spawn = ForkliftEntry();
				ForkliftRig rig = DemoVisualFactory.CreateForklift(RunWorld);
				rig.Root.position = spawn;
				Vector3 face = Player.position - spawn;
				if (face.sqrMagnitude > 0.01f)
				{
					rig.Root.rotation = Quaternion.LookRotation(face.normalized);
				}
				EnemyDefinition data = EnemyCatalog.Get(EnemyRole.Boss);
				data.Name = "铁牛";
				data.Health = (risky ? 650 : 550);
				data.Armor = 64f;
				DemoEnemy boss = rig.Root.gameObject.AddComponent<DemoEnemy>();
				boss.Initialize(this, data, rig);
				Enemies.Add(boss);
				YardBoss = boss;
				yardNavigation = new ShiftNavigation();
				RefreshYardNavigation();
				Sound.Play("forklift_horn", 0.94f);
				ShowHint(DrivingLoader ? "铁牛来了。留一台小机，等它压低货叉。" : "铁牛来了。躲开车道，或迎头按 {Pulse}！", 3f);
				SetScreenMusic();
			}
		}

		internal void RefreshYardNavigation() =>
			yardNavigation?.Rebuild(roguelikeStageActive ? WorldMaxZ : 13.5f, roguelikeStageActive);

		private Vector3 ForkliftEntry()
		{
			Vector3 away = Vector3.forward;
			Vector3 fallback = FindFreePosition(Player.position + away * 7.8f, 1.45f);
			for (int i = 0; i < 12; i++)
			{
				float angle = (float)(((i % 2 == 0) ? 1 : (-1)) * ((i + 1) / 2)) * 30f;
				Vector3 point = Player.position + Quaternion.Euler(0f, angle, 0f) * away * 7.8f;
				if ((loader == null || !((point - PlayerLoader.PressPoint).sqrMagnitude < 13f)) && !(Mathf.Abs(point.x) > 15.5f) && !(point.z < -9.5f) && !(point.z > 12f) && !Physics.CheckSphere(point + Vector3.up * 1.45f, 1.37f, -1, QueryTriggerInteraction.Ignore) && !Physics.Linecast(point + Vector3.up, PlayerCenter, -1, QueryTriggerInteraction.Ignore))
				{
					return point;
				}
			}
			return fallback;
		}

		private void TripYardBreaker()
		{
			bool alreadyHere = YardBoss != null;
			CallForklift();
			if (YardBoss != null)
			{
				YardBoss.CutForkliftPower();
			}
			ShowHint(alreadyHere ? "断电了，去拆它的飞轮！" : "电闸拉断，铁牛带故障进场！", 2.4f);
		}

		internal void ForkliftStopped(string cause, Vector3 at, Vector3 direction)
		{
			ForkliftCounters++;
			LastForkliftCounter = cause;
			Sound.Play("forklift_shear", 0.96f);
			DemoEffects.CounterBreak(at, direction);
			cameraShake = Mathf.Max(cameraShake, 0.91f);
			ContactBeat(at, featureShot: true, strength: 1.22f);
			string follow = ((YardBoss != null && YardBoss.Body.Disarmed) ? "绕后打散热口" : (DrivingLoader ? "按 {Interact} 下车，再按 {Salvage} 拆飞轮" : "靠近按 {Salvage} 拆飞轮"));
			ShowHint(cause + "！" + follow + "。", 2.3f);
		}

		internal void ForkliftDefeated()
		{
			if (!YardBossDefeated)
			{
				YardBossDefeated = true;
				extraction = 0f;
				SetBreaker(null);
				cameraShake = Mathf.Max(cameraShake, 1.15f);
				ShowHint("铁牛趴下了，货梯开了！", 3.5f);
				Sound.Play("objective", 0.82f);
				SetScreenMusic();
			}
		}

		internal bool CatchForkliftOnWire(Vector3 from, Vector3 to, out Vector3 hook)
		{
			hook = from;
			if (wireTripped || AnchorSeconds <= 0f || cablePath.Count == 0)
			{
				return false;
			}
			int count = (Reeling ? (rewindIndex + 1) : cablePath.Count);
			if (count < 1)
			{
				return false;
			}
			if ((Player.position - cablePath[0]).sqrMagnitude < 2.25f)
			{
				float length = Vector3.Distance(cablePath[count - 1], Player.position);
				for (int i = 1; i < count; i++)
				{
					if (!(length < 1.5f))
					{
						break;
					}
					length += Vector3.Distance(cablePath[i - 1], cablePath[i]);
				}
				if (length < 1.5f)
				{
					return false;
				}
			}
			for (int j = 0; j < count; j++)
			{
				Vector3 a = cablePath[j];
				Vector3 b = ((j + 1 < count) ? cablePath[j + 1] : Player.position);
				Vector3 closest = ClosestWirePoint(a, b, from, to);
				if (!(SegmentDistance(closest, from, to) > 1.19f) && !Physics.Linecast(closest + Vector3.up * 0.65f, to + Vector3.up * 0.65f, -1, QueryTriggerInteraction.Ignore))
				{
					hook = closest;
					wireTripped = true;
					DemoEffects.Beam(closest + Vector3.up * 0.32f, to + Vector3.up * 0.77f, Energy, 0.21f);
					Vector3[] backToPin = new Vector3[j + 2];
					backToPin[0] = closest;
					for (int n = 0; n <= j; n++)
					{
						backToPin[n + 1] = cablePath[j - n];
					}
					StartCoroutine(FlashTrippedWire(backToPin));
					return true;
				}
			}
			return false;
		}

		private static Vector3 ClosestWirePoint(Vector3 a, Vector3 b, Vector3 from, Vector3 to)
		{
			Vector3 wire = b - a;
			Vector3 nose = to - from;
			Vector3 gap = from - a;
			float cross = wire.x * nose.z - wire.z * nose.x;
			if (Mathf.Abs(cross) > 1E-05f)
			{
				float t = (gap.x * nose.z - gap.z * nose.x) / cross;
				float u = (gap.x * wire.z - gap.z * wire.x) / cross;
				if (t >= 0f && t <= 1f && u >= 0f && u <= 1f)
				{
					return a + t * wire;
				}
			}
			float length = Mathf.Max(1E-05f, wire.sqrMagnitude);
			Vector3 p = a + wire * Mathf.Clamp01(Vector3.Dot(from - a, wire) / length);
			Vector3 q = a + wire * Mathf.Clamp01(Vector3.Dot(to - a, wire) / length);
			if (!(SegmentDistance(p, from, to) < SegmentDistance(q, from, to)))
			{
				return q;
			}
			return p;
		}

		private IEnumerator FlashTrippedWire(Vector3[] path)
		{
			Vector3 pos = path[0];
			Vector3 height = Vector3.up * 0.3f;
			int leg = 1;
			while (leg < path.Length)
			{
				if (!Playing)
				{
					yield return null;
					continue;
				}
				float reach = 26f * Time.deltaTime;
				while (reach > 0f && leg < path.Length)
				{
					Vector3 next = Vector3.MoveTowards(pos, path[leg], reach);
					float spent = Vector3.Distance(pos, next);
					if (spent > 0.015f)
					{
						DemoEffects.Beam(pos + height, next + height, Energy, 0.14f);
					}
					reach -= spent;
					pos = next;
					if (!((pos - path[leg]).sqrMagnitude < 1E-05f))
					{
						break;
					}
					leg++;
				}
				yield return null;
			}
			DemoEffects.Unlatch(pos + height, Vector3.up);
		}

		internal void RecordFlywheelHit()
		{
			FlywheelHits++;
		}

		internal bool ClearCabDoor(Vector3 center, Vector3 step)
		{
			Vector3 path = step - center;
			RaycastHit hitInfo;
			if (!(path.sqrMagnitude < 0.001f))
			{
				return !Physics.SphereCast(center + Vector3.up * 0.72f, 0.36f, path.normalized, out hitInfo, path.magnitude, -1, QueryTriggerInteraction.Ignore);
			}
			return true;
		}

		internal void RewardYardTrick()
		{
			FitSupport(SupportKind.Shield);
			Sound.Play("success", .78f);
			CallForklift();
		}

		internal void TakeLoaderSeat(bool seated, Vector3 position, Quaternion rotation)
		{
			if (!seated && SeatLocked)return;
            if (seated && pulseAge >= 0f)
			{
				front?.Hide();
				pulseAge = -1f;
			}
			Player.SetPositionAndRotation(position, rotation);
			Player.gameObject.SetActive(!seated);
			velocity = Vector3.zero;
			dashRemaining = 0f;
			float carryUntil = dropMoveExpiry;
			ForgetCommands();
			if (seated) dropMoveExpiry = carryUntil;
			strikeAt = -1f;
			stepDistance = 0f;
			motion?.EndMelee();
			requireFireRelease = true;
			highlighted = null;
			CancelThrowAim();
			CancelCraneAim();
			invulnerable = Mathf.Max(invulnerable, 0.37f);
		}

		internal void LoaderKick(float amount)
		{
			cameraShake = Mathf.Max(cameraShake, amount);
		}

		internal void HitWithLoader(DemoEnemy enemy, float damage, Vector3 contact, bool thrown)
		{
			if (!(enemy == null) && !enemy.Body.IsDead)
			{
				if (thrown && breakers?.HasPerk(0) == true) damage *= 1.2f;
				RailDamage(enemy, enemy.LoaderImpactDamage(damage, contact, thrown), contact);
			}
		}

		internal bool LoaderMeetsTrack(Vector3 from, Vector3 to, bool canBoost)
		{
			if (rail == null)
			{
				return false;
			}
			bool result = canBoost && SegmentDistance(rail.Cart, from, to) < 2f && rail.Boost(rail.Cart + Vector3.up * 0.77f, 1f);
			if (rail.Route != FurnaceRoute.Undecided)
			{
				Vector3 gate = FurnaceRun.Bend(rail.Route == FurnaceRoute.Furnace);
				if (SegmentDistance(gate, from, to) <= 1.2f)
				{
					rail.PressGate(gate, 1f);
				}
			}
			return result;
		}

		// The campaign's ordinary enemies use lightweight pursuit, not the contract AI.
		// Keep their normal stand-off behaviour whenever they have a clear shot.
		internal bool TryCampaignDetour(Vector3 from, float preferredRange, out Vector3 corner)
		{
			corner = from;
			if (!roguelikeStageActive || yardNavigation == null) return false;
			Vector3 goal = Player.position;
			goal.y = from.y = 0f;
			if ((goal - from).sqrMagnitude <= preferredRange * preferredRange &&
				!Physics.Linecast(from + Vector3.up * .85f, PlayerCenter, -1, QueryTriggerInteraction.Ignore))
				return false;
			corner = yardNavigation.Next(from, goal);
			return (corner - goal).sqrMagnitude > .0001f && (corner - from).sqrMagnitude > .0025f;
		}

		public Vector3 NavigationPoint(Vector3 from, Vector3 to)
		{
			if (mission != null)
			{
				return mission.Navigation.Next(from, to);
			}
			if (yardNavigation == null)
			{
				return to;
			}
			return yardNavigation.Next(from, to);
		}

		private void ResetContractSystems()
		{
			mission = null;
			supportRig = null;
			carriedCore = null;
			ResetThrow();
			ResetYardDuel();
			introducedModules.Clear();
			lastFieldHit.Clear();
			supportPending = (boarding = (supportBoost = false));
			pendingMutations = 0;
			exhaustedModule = null;
			nextDrone = 0f;
			shieldRecharge = 0f;
			nextPickupSound = (nextWarning = (nextVent = 0f));
			wasVenting = false;
			lossSource = "";
			numbers = new ShiftDamageNumbers();
			hud.SetDamageNumbers(numbers);
			if (trialGate != null)
			{
				trialGate.SetActive(value: true);
			}
		}

		private int ContractSeed()
		{
			string[] args = Environment.GetCommandLineArgs();
			for (int i = 0; i + 1 < args.Length; i++)
			{
				if (args[i] == "-nightshift-seed" && int.TryParse(args[i + 1], out var value))
				{
					return value;
				}
			}
			return Environment.TickCount + ++shiftNumber * 104729;
		}

		private void EnterFullShift()
		{
			trialGate.SetActive(value: false);
			mission = new FullShiftMission(this, risky, ContractSeed());
			mission.Deploy();
		}

		internal void Recharge(float healthAmount, float cooling)
		{
			health = Mathf.Min(100f, health + healthAmount);
			Heat.Recover(cooling);
		}

		internal void PickupSound()
		{
			if (!(elapsed < nextPickupSound))
			{
				nextPickupSound = elapsed + 0.13f;
				Sound.Play("pickup", 0.48f);
			}
		}

		internal void Warn(bool heavy)
		{
			if (heavy || !(elapsed < nextWarning))
			{
				nextWarning = elapsed + 0.45f;
				Sound.Play(heavy ? "boss_warn" : "warn", heavy ? 0.78f : 0.38f);
			}
		}

		internal void BossPhaseChanged()
		{
			if (mission != null)
			{
				mission.PhaseChange();
			}
		}

		internal void QueueMutation()
		{
			if (mission != null)
			{
				pendingMutations++;
			}
		}

		internal void QueueSupport()
		{
			supportPending = true;
		}

		internal void CarryCore(Transform core)
		{
			carriedCore = core;
			core.SetParent(Player, worldPositionStays: false);
			core.localPosition = new Vector3(0.16f, 0.98f, -0.56f);
			core.localScale = Vector3.one * 0.56f;
		}

		internal void FinishFullContract()
		{
			if (!boarding)
			{
				boarding = true;
				StartCoroutine(LoadCore());
			}
		}

		private IEnumerator LoadCore()
		{
			if (carriedCore != null)
			{
				carriedCore.SetParent(RunWorld, worldPositionStays: true);
				Vector3 from = carriedCore.position;
				Vector3 to = new Vector3(1.65f, 0.58f, 76f);
				float t = 0f;
				while (t < 1f)
				{
					t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.68f);
					float eased = Mathf.SmoothStep(0f, 1f, t);
					carriedCore.position = Vector3.Lerp(from, to, eased) + Vector3.up * Mathf.Sin(t * MathF.PI) * 0.65f;
					if (motion != null)
					{
						motion.SetPullPose(t);
					}
					yield return null;
				}
				DemoEffects.Unlatch(to, Vector3.up);
			}
			if (motion != null)
			{
				motion.SetPullPose(0f);
			}
			SaveStop(ShiftLeg.Echo);
			Sound.Play("success", 0.85f);
			SetScreen("result");
			boarding = false;
		}

		internal void BoostSupport()
		{
			supportBoost = true;
			shieldRecharge = 0f;
			ShowHint("接上高压电，辅助装备更强了。", 3f);
		}

		private void OpenQueuedChoice()
		{
			if (!Playing || pulling || Reeling || CraneAiming || CraneInFlight || landedGrace > 0f || (AnchorSeconds > 0f && Loadout.CurrentModule != ModuleKind.Rivet))
			{
				return;
			}
			if (loader != null && (YardOrder == null || YardOrder.Phase == YardPhase.Offer) && loader.OpenPartChoice())
			{
				offered.Clear();
				state.Choices.Clear();
				SupportChoice("loader_rebound", "反弹轴", "甩出的敌机撞墙后可再折返一次", Energy);
				SupportChoice("loader_burst", "爆震销", "落地或撞墙时爆震。\n半径 " + LoaderFlight.BlastRadius.ToString("0.0", CultureInfo.InvariantCulture) + " 米，墙面会阻挡。", Yellow);
				SetScreen("upgrade");
			}
			else if (supportPending)
			{
				supportPending = false;
				offered.Clear();
				state.Choices.Clear();
				SupportChoice("support_drone", "哨戒无人机", "跟着你，约每秒开一枪。", Yellow);
				SupportChoice("support_shield", "应急护盾", "替你挡一次伤害，8 秒后恢复。", Energy);
				SupportChoice("support_cooler", "冷却器", "每枪少攒 28% 热量，散热更快。", new Color32(167, 202, 204, byte.MaxValue));
				SetScreen("upgrade");
			}
			else if (upgradePending)
			{
				if (Loadout.CurrentModule != ModuleKind.Rivet)
				{
					upgradePending = false;
					OpenUpgrade();
				}
			}
			else if (pendingMutations != 0 && Loadout.CurrentModule != ModuleKind.Rivet && exhaustedModule != Loadout.CurrentModule)
			{
				if (OpenUpgrade())
				{
					pendingMutations--;
					return;
				}
				exhaustedModule = Loadout.CurrentModule;
				ShowHint("这把改满了，换把武器还能接着改。", 4f);
			}
		}

		private void SupportChoice(string id, string name, string description, Color tint)
		{
			offered.Add(id);
			state.Choices.Add(new DemoChoiceData(id, name, description, "", tint));
		}

		private bool ApplyChoice(string id)
		{
			if (screen != "upgrade" || !offered.Contains(id))
			{
				return false;
			}
			SupportKind support;
			switch (id)
			{
			case "loader_rebound":
			case "loader_burst":
				if (loader != null)
				{
					LoaderFit fit = id == "loader_rebound" ? LoaderFit.Rebound : LoaderFit.Burst;
					if (!loader.Fit(fit)) return false;
					YardOrder?.Accept(fit);
					return true;
				}
				return false;
			case "support_drone":
				support = SupportKind.Drone;
				break;
			case "support_shield":
				support = SupportKind.Shield;
				break;
			case "support_cooler":
				support = SupportKind.Cooler;
				break;
			default:
				return Loadout.TryAddMutation(id);
			}
			FitSupport(support);
			ShowHint("装上了" + ModuleCatalog.SupportName(support), 2f);
			return true;
		}

		private void FitSupport(SupportKind support)
		{
			if (supportRig != null) UnityEngine.Object.Destroy(supportRig.gameObject);
			supportRig = null;
			Loadout.EquipSupport(support);
			if (support != SupportKind.None)
			{
				supportRig = ShiftWorld.BuildSupport(Player, support);
				if (support == SupportKind.Drone)
				{
					supportRig.SetParent(RunWorld, worldPositionStays: true);
					supportRig.position = PlayerCenter + Vector3.up * 0.72f - Player.right;
				}
				shieldRecharge = 0f;
			}
		}

		private void TickSupport(float dt)
		{
			if (Loadout.Support == SupportKind.Cooler)
			{
				Heat.Recover(dt * (float)(supportBoost ? 13 : 7));
			}
			if (Loadout.Support == SupportKind.Shield)
			{
				shieldRecharge = Mathf.Max(0f, shieldRecharge - dt);
			}
			if (Loadout.Support != SupportKind.Drone || supportRig == null)
			{
				return;
			}
			Vector3 hover = Player.position - Player.right * 1.25f - Player.forward * 0.32f + Vector3.up * (1.75f + 0.1f * Mathf.Sin(elapsed * 3f));
			supportRig.position = Vector3.Lerp(supportRig.position, hover, 1f - Mathf.Exp(-7f * dt));
			if (elapsed < nextDrone)
			{
				return;
			}
			DemoEnemy target = BestTarget(supportRig.position, Vector3.zero, 8.5f, -1f, null);
			nextDrone = elapsed + ((target == null) ? 0.22f : (supportBoost ? 0.76f : 1.18f));
			if (!(target == null))
			{
				Vector3 dir = target.Center - supportRig.position;
				if (dir.sqrMagnitude > 0.01f)
				{
					supportRig.rotation = Quaternion.LookRotation(dir);
				}
				DemoEffects.Beam(supportRig.position, target.Center, Energy, 0.13f);
				Sound.Play("drone", 0.44f);
				Hit(target, 14f, ModuleKind.Rivet);
			}
		}

		private bool BlockWithShield(Vector3 from)
		{
			if (Loadout.Support != SupportKind.Shield || shieldRecharge > 0f)
			{
				return false;
			}
			shieldRecharge = (supportBoost ? 5.8f : 8f);
			invulnerable = 0.45f;
			Vector3 outwards = PlayerCenter - from;
			outwards.y = 0f;
			if (outwards.sqrMagnitude < 0.01f)
			{
				outwards = Player.forward;
			}
			DemoEffects.Impact(PlayerCenter - outwards.normalized * 0.48f, -outwards.normalized, Energy, 1.4f);
			Sound.Play("shield", 0.85f);
			ShowHint("护盾替你挡了一下。", 1.6f);
			return true;
		}

		private void UpdateContractHud()
		{
			state.FullContract = fullSelected;
			state.ShowDamage = settings.ShowDamage;
			state.SupportName = ((Loadout.Support == SupportKind.None) ? "" : ModuleCatalog.SupportName(Loadout.Support));
			state.SupportLabel = ((Loadout.Support != SupportKind.Shield) ? "" : ((shieldRecharge > 0f) ? ("充能 " + Mathf.CeilToInt(shieldRecharge) + "秒") : "就绪"));
			if (supportBoost && Loadout.Support != SupportKind.None)
			{
				state.SupportLabel += " · 增压";
			}
			state.ZoneName = ((mission == null) ? "分拣场" : mission.Zone);
			state.BossName = "";
			state.BossTell = "";
			state.BossHealthNormalized = 1f;
			if (mission == null)
			{
				if (BossPhase > 0)
				{
					state.BossName = "铁牛 " + ((BossPhase == 2) ? "Ⅱ" : "Ⅰ");
					state.BossTell = (DrivingLoader && YardBoss.ForkliftCanParry) ? "可用甩投截停" : YardBoss.AttackName;
					state.BossHealthNormalized = YardBoss.Body.HealthNormalized;
					state.Objective = (YardBoss.CanDetach ? "车头翻了，靠近按 {Salvage} 拆飞轮" : ((YardBoss.Body.Disarmed && YardBoss.ForkliftAction == ForkliftMove.Exposed) ? "绕到车尾，打敞开的散热口" : ((AnchorSeconds > 0f && !wireTripped) ? "站到索的另一边，引铁牛冲过来" : "击倒铁牛，夺回货梯")));
				}
				if (YardBossDefeated && screen == "result")
				{
					state.RunSummary = "铁牛已拆   ·   回收 " + salvages + " 件装备";
				}
				return;
			}
			RunProgress progress = mission.Progress;
			state.Credits = progress.Scrap;
			state.XpNormalized = (float)progress.Scrap / 40f;
			state.CanExtract = progress.Stage == RunStage.Extraction || progress.Stage == RunStage.Completed;
			state.Objective = mission.Objective;
			if (mission.NearbyAction.Length > 0)
			{
				state.Hint = mission.NearbyAction;
			}
			if (mission.CanUseHere && !pulling)
			{
				state.InteractKey = "E";
				state.InteractLabel = ((state.CanExtract && progress.LiftLocks < 2) ? ("松地锁 " + progress.LiftLocks + "/2") : "操作设备");
			}
			state.InteractProgressNormalized = (pulling ? pullProgress : (state.CanExtract ? progress.ExtractionProgress : 0f));
			if (mission.RepairChief != null)
			{
				state.BossName = mission.RepairChief.MachineName;
				state.BossTell = mission.RepairChief.AttackName;
				state.BossHealthNormalized = mission.RepairChief.Body.HealthNormalized;
			}
			else if (mission.BossPhase > 0)
			{
				state.BossName = "重型拆解机 " + ((mission.BossPhase == 2) ? "Ⅱ" : "Ⅰ");
				state.BossTell = mission.Boss.AttackName;
				state.BossHealthNormalized = mission.Boss.Body.HealthNormalized;
			}
			if (screen == "result" || screen == "defeat")
			{
				state.RunSummary = ((screen == "defeat") ? ("停机原因  " + lossSource) : "动力核心已装车") + "\n额外工单  " + progress.SideEventsCompleted + "/2";
			}
		}

		private void TickManualVent(bool vent, float dt)
		{
			if (!vent)
			{
				wasVenting = false;
				return;
			}
			if (Heat.Current > 9f && !wasVenting && !Heat.Overheated)
			{
				Sound.Play("vent_" + Loadout.CurrentModule.ToString().ToLowerInvariant(), 0.48f);
			}
			if (Heat.Current > 9f && elapsed >= nextVent)
			{
				DemoEffects.Vent(PlayerCenter, -Player.forward);
				nextVent = elapsed + 0.46f;
			}
			wasVenting = true;
			Heat.Recover(40f * dt);
		}

		private void PlaceWorkshop()
		{
			Player.position = new Vector3(-10.55f, 0f, 26.8f);
			Player.rotation = Quaternion.Euler(0f, 144f, 0f);
			Vector3 offset = new Vector3(5.6f, 5.1f, -9.2f);
			Quaternion angle = Quaternion.LookRotation(-offset);
			Vector3 center = Player.position + Vector3.up * 0.95f - angle * Vector3.right * 2.5f;
			GameCamera.orthographicSize = 4.25f;
			GameCamera.transform.SetPositionAndRotation(center + offset, angle);
		}

		private void PlaceCombatCamera()
		{
			bool openAir = baseYard.activeSelf || rail != null || recovery != null ||
				shiftLeg == ShiftLeg.Bridge || shiftLeg == ShiftLeg.SwitchYard || shiftLeg == ShiftLeg.LastDeparture;
			worldGrade.SetWorld(openAir, roguelikeStageActive ? roguelikeStageNumber : 0);
			if (lineA == null && shiftLeg != ShiftLeg.None && RunWorld.GetComponentInChildren<FoundrySet>() == null)
				FoundrySet.Mount(this, shiftLeg);
			float lens = expansion != null ? (expansion.LoaderStage ? .81f : .78f) : reflow != null ? 1.06f : machineBay == null ? 1f : machineBay.Leg == ShiftLeg.Bridge ? .81f : .73f;
			combatCamera.OpenFloor = roguelikeStageActive;
			combatCamera.Axial=lineA!=null && roguelikeStageNumber==2;
            if(combatCamera.Axial)UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(GameCamera).SetRenderer(1);
            combatCamera.Sorting=lineA!=null;
			combatCamera.Snap(Player.position, DrivingLoader, breakout != null, lineA==null?lens:.76f, reflow != null, rail != null);
		}

		private void SetScreenMusic()
		{
			bool subdued = screen == "pause" || screen == "upgrade" || screen == "mod_draft" ||
				screen == "gate_choice" || (previousScreen == "pause" && (screen == "settings" || screen == "controls"));
			Sound.MenuMix(subdued);
			if (subdued) return;
			if (screen == "hud" && roguelikeStageActive)
			{
				lastMusicWave = roguelikeWave;
				Sound.SetMusicState(roguelikeWave >= 4 ? "extraction" : roguelikeWave == 3 ? "boss" : "combat");
				return;
			}

			string track = "combat";
			if (LookingAtWorkshop || screen == "result" || screen == "defeat")
				track = "workshop";
			else if (reflow?.Ready == true || Stage == RunStage.Extraction ||
				RailPhase == FurnacePhase.Dock || RailPhase == FurnacePhase.Unloading || YardBossDefeated)
				track = "extraction";
			else if (reflow != null || BossPhase > 0 || YardBoss != null || expansion?.Boss != null ||
				mission?.RepairChief != null || BayChief != null)
				track = "boss";

			Sound.SetMusicState(track);
		}

		private void AdvanceToRail()
		{
			railEntry = PackGear();
			StartRailLevel();
		}

		private void StartRailLevel()
		{
			ResetWorld();
			baseYard.SetActive(value: false);
			yardLift.SetActive(value: false);
			trialGate.SetActive(value: false);
			UnpackGear(railEntry);
			Player.position = FurnaceRun.StartPoint + new Vector3(-2f, 0f, -0.6f);
			rail = new FurnaceRun(this);
			PlaceCombatCamera();
			SetScreen("hud");
		}

		internal void RailDamage(DemoEnemy enemy, float amount, Vector3 impact)
		{
			if (!(enemy == null) && !enemy.Body.IsDead && Playing)
			{
				DamageResult hit = enemy.ReceiveHit(amount, impact);
				if (settings.ShowDamage && numbers != null && hit.HealthDamage + hit.ArmorDamage > 0)
				{
					numbers.Show(enemy.Center, hit.HealthDamage + hit.ArmorDamage, Yellow);
				}
				if (hit.BrokeArmor)
				{
					DemoEffects.ArmorBreak(enemy.Socket, (enemy.Center - impact).normalized);
				}
				if (hit.Killed)
				{
					RegisterDeath(enemy, null);
				}
				else
				{
					enemy.Interrupt(0.5f);
				}
			}
		}

		internal void DockRail()
		{
			SetScreenMusic();
		}

		internal void SecureRailLoad()
		{
			invulnerable = Mathf.Max(invulnerable, 2f);
		}

		internal void FinishRail()
		{
			SaveStop(ShiftLeg.Prism);
			Sound.Play("success", 0.9f);
			SetScreen("result");
		}

		private void ResetSkills()
		{
			front = null;
			winch = null;
			pulseAge = -1f;
			float num = (PulseCooldown = 0f);
			float anchorSeconds = (ReelCooldown = num);
			AnchorSeconds = anchorSeconds;
			Reeling = false;
			blockedFor = 0f;
			cablePath.Clear();
			shocked.Clear();
			Array.Clear(hooks, 0, hooks.Length);
			Array.Clear(deliveredHooks, 0, deliveredHooks.Length);
			int lastDeliveredMachines = (AttachedMachines = 0);
			LastDeliveredMachines = lastDeliveredMachines;
			landedGrace = 0f;
			ResetCrane();
			ResetOverclock();
		}

		private bool TickSkills(float dt)
		{
			float cd = dt * OverclockCooldownScale;
			PulseCooldown = Mathf.Max(0f, PulseCooldown - cd);
			landedGrace = Mathf.Max(0f, landedGrace - dt);
			ReelCooldown = Mathf.Max(0f, ReelCooldown - cd);
			bool controls = CanReadInput && !pulling && !dropActive && !WantsPause;
			QueueSkills(controls);
			bool wasAiming = CraneAiming;
			TickCrane(dt, controls);
			controls &= !CraneAiming && !wasAiming && dt > 0f;
			if (reflow != null)
			{
				if (!controls || CraneAiming) return false;
				if (ConsumeIntent(ref queuedCable, ReelCooldown) && reflow.StartMagnet())
					ReelCooldown = ReelCharge;
				if (ConsumeIntent(ref queuedPulse, PulseCooldown))
				{
					PulseCooldown = PulseCharge;
					reflow.BeginWedge(aim);
					if (DrivingLoader) loader.BraceWedge();
					else motion.Kick(.64f);
				}
				return false;
			}
			if (!Reeling && controls)
			{
				if (ConsumeIntent(ref queuedCable, cableReturn ? 0f : ReelCooldown))
				{
					if (AnchorSeconds > 0f)
					{
						StartReel();
					}
					else if (ReelCooldown == 0f)
					{
						PlantAnchor();
					}
				}
				if (!Reeling && ConsumeIntent(ref queuedPulse, PulseCooldown))
				{
					FirePulse();
				}
			}
			if (pulseAge >= 0f)
			{
				AdvancePulse(dt);
			}
			if (Reeling)
			{
				WindCable(dt);
				return true;
			}
			if (AnchorSeconds > 0f)
			{
				AnchorSeconds = Mathf.Max(0f, AnchorSeconds - dt);
				if (AnchorSeconds == 0f)
				{
					StowAnchor();
				}
			}
			return false;
		}

		private void FirePulse()
		{
			PulseCooldown = PulseCharge;
			pulseBreaks = 0;
			pulseAge = 0f;
			railCaughtPulse = false;
			shocked.Clear();
			if (front == null)
			{
				front = new SkillPressureFront(RunWorld, Player);
			}
			front.Brace();
			Sound.Play("crane_lock", .33f);
		}

		private void AdvancePulse(float dt)
		{
			float before = pulseAge;
			pulseAge += dt;
			front.Pose(pulseAge);
			float sinceContact = pulseAge - SkillPressureFront.WindUp;
			if (sinceContact < 0) return;
			if (before < SkillPressureFront.WindUp)
			{
				pulseOrigin = PlayerCenter - Player.right * .38f + Player.forward * .43f;
				front.Contact(pulseOrigin);
				DemoEffects.Hammer(pulseOrigin);
				DamageBarrelsInRadius(pulseOrigin, SkillPressureFront.Radius, 45f);
				Sound.Play("armor_pulse", .95f);
				motion.Kick(1.15f);
				cameraShake = Mathf.Max(cameraShake, .68f);
			}
			float radius = SkillPressureFront.Radius * GroundPressure.ReachAt(sinceContact / SkillPressureFront.Sweep);
			ArmYardPressure(pulseOrigin, radius);
			if(PressRun)lineA.Trigger02(pulseOrigin,pulseOrigin,radius);if (rail != null && !railCaughtPulse)
			{
				railCaughtPulse = rail.Boost(pulseOrigin, radius);
			}
			foreach (DemoEnemy enemy in Enemies)
			{
				if (!(enemy == null) && !enemy.Body.IsDead && !shocked.Contains(enemy))
				{
					Vector3 delta = enemy.Center - pulseOrigin;
					if (!(delta.x * delta.x + delta.z * delta.z > radius * radius) && !Physics.Linecast(pulseOrigin, enemy.Center, -1, QueryTriggerInteraction.Ignore))
					{
						shocked.Add(enemy);
						bool armored = enemy.Body.Armor > 0f;
						enemy.ShockCouplings(pulseOrigin);if(PressRun&&enemy.Body.Role!=EnemyRole.Boss)enemy.PushFromMelee(delta.normalized,16);
						if (armored && enemy.Body.Armor <= 0)
						{
							if(Boost02(2))Blast02(enemy.Center,4,85);if (++pulseBreaks == 1)
							{
								ContactBeat(enemy.Center, false, .78f);
								Sound.PlayContact("yard_break", enemy.Center, .78f);
							}
							DemoEffects.MetalContact(enemy.Socket, (enemy.Center - pulseOrigin).normalized, true);
						}
						RememberPulseHit();
						BattleNote(pulseBreaks > 0 ? $"震中 {shocked.Count} 台  ·  破甲 {pulseBreaks} 台" :
							$"震中 {shocked.Count} 台", 1.45f);
						DemoEffects.Impact(enemy.Center, (enemy.Center - pulseOrigin).normalized, Energy, 0.95f);
						if (MagneticPulse) PullWithPulse(enemy, pulseOrigin + Player.forward * 1.8f);
						if (expansion?.IsFixture(enemy) != true)
						{
							float pulseDmg = StrongPulse ? 52f : 26f;
							DamageResult blow = enemy.ReceiveHit(pulseDmg, pulseOrigin);
							AddForkliftCharge(0.03f);
							if (blow.Killed) RegisterDeath(enemy, null);
						}
					}
				}
			}
			front.Draw(sinceContact);
			if (sinceContact >= SkillPressureFront.Sweep + SkillPressureFront.Settle)
			{
				if (shocked.Count == 0) BattleNote("靠近敌机再震", 1.2f);
				front.Hide();
				pulseAge = -1f;
				shocked.Clear();
			}
		}

		private void PlantAnchor()
		{
			wireTripped = false;
			if (winch == null)
			{
				winch = new SkillWinch(RunWorld);
			}
			cablePath.Clear();
			cablePath.Add(Player.position);
			winch.Plant(Player.position, Player.forward);
			AnchorSeconds = LongCable ? 10f : 7f;
			Sound.Play("anchor_set", 0.76f);
			DemoEffects.MetalContact(Player.position + Player.forward * .12f + Vector3.up * .15f, Player.forward, false);
			ShowHint("靠近破甲敌机，再按 {Reel} 一起拖走。", 2.5f);
		}

		private void UpdateAnchorCable()
		{
			if (!(AnchorSeconds <= 0f) || Reeling)
			{
				if (!Reeling && (Player.position - cablePath[cablePath.Count - 1]).sqrMagnitude >= 0.045f)
				{
					cablePath.Add(Player.position);
				}
				winch.ShowCable(cablePath, Reeling ? (rewindIndex + 1) : cablePath.Count, Player.position, Reeling);
			}
		}

		private void StartReel()
		{
			Reeling = true;
			Array.Clear(deliveredHooks, 0, deliveredHooks.Length);
			craneComboArmed = false;
			rewindIndex = cablePath.Count - 1;
			blockedFor = (reelAge = 0f);
			int lastDeliveredMachines = (AttachedMachines = 0);
			LastDeliveredMachines = lastDeliveredMachines;
			nextSkid = 0.12f;
			for (int i = 0; i < 3; i++)
			{
				DemoEnemy closest = null;
				float best = PressRun?(LongCable?81f:42.25f):LongCable ? 49f : 23.04f;
				foreach (DemoEnemy machine in Enemies)
				{
					if (!(machine == null) && machine.CanBeTowed && Array.IndexOf(hooks, machine) < 0)
					{
						float d = (machine.Center - PlayerCenter).sqrMagnitude;
						if (!(d >= best) && !Physics.Linecast(PlayerCenter, machine.Center, -1, QueryTriggerInteraction.Ignore))
						{
							closest = machine;
							best = d;
						}
					}
				}
				if (closest == null)
				{
					break;
				}
				if(Boost02(3))foreach(var a in Enemies)if(a&&a!=closest&&!a.Body.IsDead&&a.Body.Role!=EnemyRole.Boss&&(a.Center-closest.Center).sqrMagnitude<9)a.PushFromMelee((PlayerCenter-a.Center).normalized,24);hooks[i] = closest;
				hookStarts[i] = closest.transform.position;
				closest.Interrupt(0.55f);
				DemoEffects.Beam(PlayerCenter, closest.Center, Energy, 0.24f);
				DemoEffects.MagnetSnap(closest.Center, PlayerCenter);
				if (expansion?.IsFixture(closest) != true)
				{
					DamageResult yank = closest.ReceiveHit(32f, PlayerCenter);
					AddForkliftCharge(0.045f);
					if (yank.Killed) RegisterDeath(closest, null);
				}
				AttachedMachines++;
				winch.Branch(i, PlayerCenter, closest.Socket);
				DemoEffects.Pull(PlayerCenter, closest.Socket);
				FoundryFx.Tether(Player.position, closest.transform);
			}
			dashRemaining = 0f;
			velocity = Vector3.zero;
			CancelThrowAim();
			requireFireRelease = true;
			Sound.Play("reel_in", 0.84f);
			DemoEffects.Unlatch(PlayerCenter, (cablePath[0] - Player.position).normalized);
		}

		private void WindCable(float dt)
		{
			reelAge += dt;
			if (reelAge < 0.085f)
			{
				return;
			}
			float budget = Mathf.Lerp(10f, 23f, Mathf.Clamp01((reelAge - 0.085f) / 0.12f)) * dt;
			Vector3 before = Player.position;
			while (rewindIndex >= 0 && budget > 0.0001f)
			{
				Vector3 delta = cablePath[rewindIndex] - Player.position;
				float distance = delta.magnitude;
				if (distance < 0.025f)
				{
					rewindIndex--;
					continue;
				}
				float step = Mathf.Min(budget, distance);
				Player.position = MoveBody(Player.position, delta * (step / distance), 0.36f);
				budget -= step;
				if ((cablePath[rewindIndex] - Player.position).sqrMagnitude >= 0.000625f)
				{
					break;
				}
				rewindIndex--;
			}
			Vector3 travel = Player.position - before;
			TowMachines(dt, travel.magnitude);
			motion.SetMotion((dt > 0f) ? Vector3.ClampMagnitude(travel / dt, 9f) : Vector3.zero);
			blockedFor = ((travel.sqrMagnitude < 2.5E-05f) ? (blockedFor + dt) : 0f);
			if (rewindIndex >= 0 && blockedFor < 0.18f)
			{
				return;
			}
			if (rewindIndex < 0)
			{
				DemoEffects.MetalContact(Player.position + Vector3.up * .16f, Player.forward, AttachedMachines > 0);
				Sound.Play("anchor_set", 0.48f);
				cameraShake = Mathf.Max(cameraShake, 0.3f);
				for (int i = 0; i < 3; i++)
				{
					if (hooks[i] != null && (hooks[i].transform.position - hookStarts[i]).sqrMagnitude >= 1f && (hooks[i].transform.position - cablePath[0]).sqrMagnitude <= 5.76f)
					{
						deliveredHooks[i] = hooks[i];
						LastDeliveredMachines++;
						expansion?.Towed(hooks[i], cablePath[0]);
					}
				}
				if (LastDeliveredMachines > 0)
				{
					landedGrace = 2.4f;
					CoolFromReel(PlayerCenter);
				}
				if (shiftLeg == ShiftLeg.MagnetDeck && expansion != null)
					ShowHint(expansion.Ready ? "铁机到位，从出货门出去。" :
						LastDeliveredMachines > 0 ? "照着地上的标记继续拖。" : "拖歪了，绕开挡路的墙再试。", 2f);
				else
					ShowHint((LastDeliveredMachines > 0) ? "拖到了。按住 {Crane} 对准这堆，再松手。" : "收索到位。", 2f);
			}
			else
			{
				ShowHint("索被卡住了。", 1.6f);
			}
			StowAnchor();
		}

		private void StowAnchor()
		{
			for (int i = 0; i < 3; i++)
			{
				if (hooks[i] != null && !hooks[i].Body.IsDead)
				{
					hooks[i].Interrupt(1.2f);
				}
				hooks[i] = null;
				winch.Release(i);
			}
			AttachedMachines = 0;
			Reeling = false;
			AnchorSeconds = 0f;
			ReelCooldown = ReelCharge;
			cablePath.Clear();
			winch.Hide();
		}

		private void TowMachines(float dt, float playerTravel)
		{
			bool scrape = reelAge >= nextSkid;
			if (scrape)
			{
				nextSkid = reelAge + 0.13f;
			}
			for (int i = 0; i < hooks.Length; i++)
			{
				DemoEnemy machine = hooks[i];
				if (machine == null)
				{
					continue;
				}
				if (!machine.CanBeTowed || Physics.Linecast(PlayerCenter, machine.Center, -1, QueryTriggerInteraction.Ignore))
				{
					hooks[i] = null;
					winch.Release(i);
					AttachedMachines--;
					continue;
				}
				Vector3 at = machine.transform.position;
				Vector3 delta = Player.position - at;
				float d = delta.magnitude;
				if (d > 0.98f)
				{
					Vector3 step = delta * (Mathf.Min(d - 0.98f, playerTravel + (PressRun?23f:17f) * dt) / d);
					machine.transform.position = MoveBody(at, step, 0.45f);
					if (scrape && (machine.transform.position - at).sqrMagnitude > 0.001f)
					{
						DemoEffects.MetalContact(at + Vector3.up * .13f, delta.normalized, false);
					}
				}
				machine.Interrupt(0.32f);
				winch.Branch(i, PlayerCenter, machine.Socket);
			}
		}

		private void ResetThrow()
		{
			breaker = null;
			throwFootprint = null;
			throwAiming = (aimingAtBreaker = false);
			int modulesThrown = (BreakersTripped = 0);
			ModulesThrown = modulesThrown;
		}

		internal void SetBreaker(Vector3? location)
		{
			if (!location.HasValue)
			{
				if (breaker != null)
				{
					breaker.gameObject.SetActive(value: false);
				}
				return;
			}
			if (breaker == null)
			{
				breaker = ShiftWorld.Breaker(RunWorld);
			}
			breaker.position = FindFreePosition(location.Value, 0.55f);
			breaker.gameObject.SetActive(value: true);
		}

		private void CancelThrowAim()
		{
			throwAiming = (aimingAtBreaker = false);
			if (throwFootprint != null)
			{
				throwFootprint.Hide();
			}
		}

		private bool HandleThrowInput(bool overUI, bool requestingPull)
		{
			Mouse mouse = Mouse.current;
			bool mobile = TouchControls.Active;
			if (!CanReadInput || overUI || (!mobile && mouse == null) || (mobile && touch.Pointer.Canceled) ||
				pulling || requestingPull || Loadout.CurrentModule == ModuleKind.Rivet)
			{
				if (throwAiming)
				{
					CancelThrowAim();
				}
				return false;
			}
			if (mobile ? touch.Pressed(ShiftTouch.Throw) : mouse.rightButton.wasPressedThisFrame)
			{
				throwAiming = true;
			}
			if (!throwAiming)
			{
				return false;
			}
			Vector3 from = PlayerCenter;
			ModuleKind kind = Loadout.CurrentModule;
			Vector3 end = ThrowTarget(from);
			aimingAtBreaker = BreakerAvailable && (end - BreakerPoint).sqrMagnitude < 0.04f;
			if (mobile ? touch.Released(ShiftTouch.Throw) : mouse.rightButton.wasReleasedThisFrame)
			{
				CancelThrowAim();
				Transform part = weapon.transform;
				part.SetParent(RunWorld, worldPositionStays: true);
				weapon = null;
				Loadout.Equip(ModuleKind.Rivet);
				EquipVisual(ModuleKind.Rivet);
				ReportGear("throw", "投出" + ModuleCatalog.Get(kind).Name + "  ·  换回");
				ModulesThrown++;
				nextFire = elapsed + 0.18f;
				if (motion != null)
				{
					motion.Kick(1.15f);
				}
				Sound.Play("unlatch_" + kind.ToString().ToLowerInvariant(), 0.85f);
				DemoEffects.Unlatch(part.position, (end - from).normalized);
				DemoEffects.ThrowTrail(part, ModuleTint(kind));
				StartCoroutine(FlyModule(part, kind, from, end));
				return true;
			}
			if (mobile ? !touch.Held(ShiftTouch.Throw) : !mouse.rightButton.isPressed)
			{
				CancelThrowAim();
				return false;
			}
			if (throwFootprint == null)
			{
				throwFootprint = new GroundOutline(RunWorld, "ThrowFootprint", Energy, 0.085f);
			}
			if (kind == ModuleKind.Saw)
			{
				throwFootprint.Lane(from, end - from, Vector3.Distance(from, end), 0.9f);
			}
			else
			{
				throwFootprint.Circle(end, (kind == ModuleKind.Arc) ? 4.4f : 3.8f);
			}
			return true;
		}

		private Vector3 ThrowTarget(Vector3 from)
		{
			Vector3 axis = aim - from;
			axis.y = 0f;
			float distance = Mathf.Clamp(axis.magnitude, 0.6f, 12.5f);
			Vector3 direction = ((axis.sqrMagnitude < 0.0025f) ? Player.forward : axis.normalized);
			if (Physics.SphereCast(from, 0.2f, direction, out var wall, distance, -1, QueryTriggerInteraction.Ignore))
			{
				distance = Mathf.Max(0f, wall.distance - 0.02f);
			}
			Vector3 end = from + direction * distance;
			if (BreakerAvailable)
			{
				Vector3 socket = BreakerPoint;
				if (SegmentDistance(socket, from, end) < 0.82f && !Physics.Linecast(from, socket, -1, QueryTriggerInteraction.Ignore))
				{
					end = socket;
				}
			}
			return end;
		}

		private IEnumerator FlyModule(Transform part, ModuleKind kind, Vector3 from, Vector3 end)
		{
			Vector3 launch = part.position;
			Vector3 previous = from;
			float duration = Mathf.Clamp(Vector3.Distance(from, end) / 19f, 0.23f, 0.68f);
			float arc = kind switch
			{
				ModuleKind.Grenade => 2.35f, 
				ModuleKind.Saw => 0.32f, 
				_ => 1.25f, 
			};
			HashSet<DemoEnemy> cut = ((kind == ModuleKind.Saw) ? new HashSet<DemoEnemy>() : null);
			float time = 0f;
			while (time < duration)
			{
				yield return null;
				if (!Playing)
				{
					continue;
				}
				time = Mathf.Min(duration, time + Time.deltaTime);
				float t = time / duration;
				Vector3 line = Vector3.Lerp(from, end, t);
				part.position = Vector3.Lerp(launch, end, t) + Vector3.up * (4f * t * (1f - t) * arc);
				part.Rotate((kind == ModuleKind.Saw) ? Vector3.up : new Vector3(0.88f, 0.31f, 0.33f), 720f * Time.deltaTime, Space.World);
				if (cut != null)
				{
					foreach (DemoEnemy enemy in Enemies)
					{
						if (!(enemy == null) && !enemy.Body.IsDead && !cut.Contains(enemy) && !(SegmentDistance(enemy.Center, previous, line) > 0.9f + enemy.HitRadius) && !Physics.Linecast(line, enemy.Center, -1, QueryTriggerInteraction.Ignore))
						{
							cut.Add(enemy);
							Hit(enemy, 112f, kind);
						}
					}
				}
				previous = line;
			}
			if (BreakerAvailable && (end - BreakerPoint).sqrMagnitude < 0.04f)
			{
				DemoEffects.ArmorBreak(end, (end - from).normalized);
				Sound.Play("break", 0.95f);
				BreakersTripped++;
				Transform latch = breaker.Find("LiveLink");
				breaker.Find("StatusLight").gameObject.SetActive(value: false);
				breaker.name = "SpentBreaker";
				breaker = null;
				StartCoroutine(TossLatch(latch, (end - from).normalized));
				if (mission == null)
				{
					TripYardBreaker();
				}
				else
				{
					mission.TripBreaker();
				}
			}
			cameraShake = Mathf.Max(cameraShake, 0.65f);
			switch (kind)
			{
			case ModuleKind.Arc:
				yield return DischargeCoil(end);
				break;
			case ModuleKind.Grenade:
				yield return CollapseDrum(end);
				break;
			default:
				DemoEffects.Impact(end, (from - end).normalized, Yellow, 1.65f);
				Sound.Play("hit_saw", 0.85f);
				break;
			}
			UnityEngine.Object.Destroy(part.gameObject);
		}

		private IEnumerator TossLatch(Transform latch, Vector3 direction)
		{
			Vector3 start = latch.position;
			Vector3 ground = start + direction * 0.95f;
			ground.y = 0.11f;
			float t = 0f;
			while (t < 1f)
			{
				yield return null;
				if (Playing)
				{
					t = Mathf.Min(1f, t + Time.deltaTime / 0.42f);
					latch.position = Vector3.Lerp(start, ground, t) + Vector3.up * (3.2f * t * (1f - t));
					latch.localRotation = Quaternion.Euler(0f, 74f * t, 180f * t);
				}
			}
			DemoEffects.Impact(ground, Vector3.up, Yellow, 0.48f);
		}

		private IEnumerator DischargeCoil(Vector3 point)
		{
			List<DemoEnemy> struck = new List<DemoEnemy>(4);
			DemoEffects.Impact(point, Vector3.up, Energy, 1.55f);
			Sound.Play("arc", 0.95f);
			for (int link = 0; link < 4; link++)
			{
				DemoEnemy enemy = BestTarget(point, Vector3.zero, 4.4f, -1f, struck);
				if (!(enemy == null))
				{
					Vector3 contact = enemy.Center;
					DemoEffects.Beam(point, contact, Energy, 0.19f);
					Hit(enemy, 92 - 8 * link, ModuleKind.Arc);
					struck.Add(enemy);
					point = contact;
					yield return new WaitForSeconds(0.075f);
					continue;
				}
				break;
			}
		}

		private IEnumerator CollapseDrum(Vector3 point)
		{
			GroundOutline ring = new GroundOutline(RunWorld, "DrumCollapse", Danger, 0.11f);
			Sound.Play("pull", 0.65f);
			HashSet<DemoEnemy> caught = new HashSet<DemoEnemy>();
			float time = 0f;
			while (time < 0.42f)
			{
				yield return null;
				if (!Playing)
				{
					continue;
				}
				time += Time.deltaTime;
				ring.Circle(point, Mathf.Lerp(3.8f, 0.42f, time / 0.42f));
				foreach (DemoEnemy enemy in Enemies)
				{
					if (enemy == null || enemy.Body.IsDead)
					{
						continue;
					}
					Vector3 pull = point - enemy.Center;
					pull.y = 0f;
					if (!(pull.sqrMagnitude > 14.44f) && !Physics.Linecast(point, enemy.Center, -1, QueryTriggerInteraction.Ignore))
					{
						if (caught.Add(enemy))
						{
							DemoEffects.Beam(point, enemy.Center, Danger, 0.15f);
						}
						if (enemy.Body.Role != EnemyRole.Boss)
						{
							enemy.transform.position = MoveBody(enemy.transform.position, Vector3.ClampMagnitude(pull, 8.5f * Time.deltaTime), 0.45f);
						}
					}
				}
			}
			UnityEngine.Object.Destroy(ring.Root.gameObject);
			DemoEffects.Explosion(point, 3.8f, Danger);
			Sound.Play("explode", 0.95f);
			foreach (DemoEnemy enemy2 in Enemies)
			{
				if (enemy2 != null && !enemy2.Body.IsDead && (enemy2.Center - point).sqrMagnitude <= 14.44f && !Physics.Linecast(point, enemy2.Center, -1, QueryTriggerInteraction.Ignore))
				{
					Hit(enemy2, 156f, ModuleKind.Grenade);
				}
			}
		}
	}
}
