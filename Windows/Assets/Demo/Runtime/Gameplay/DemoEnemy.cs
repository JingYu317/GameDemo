using UnityEngine;

namespace NightShift
{
	public sealed class DemoEnemy : MonoBehaviour
	{
		private DemoGame game;

		private EnemyDefinition definition;

		private DemoModelMotion motion;
		internal BeastMotion Performer { get; private set; }
		internal Light CastLight { get; private set; }

		private MachineTactics tactics;
		private BreakerMachine breakerDrive;
		internal NightMachineRig NightRig { get; private set; }
		internal ReflowWardenRig Warden { get; private set; }
		internal bool ServiceOpen => breakerDrive?.Open == true;
		internal string MachineName => definition.Name;

		private ForkliftDuel forklift;

		private Transform module;

		private Transform armor;

		private Transform gauge;

		private Transform healthFill;

		private Transform armorFill;

		private Transform openSocket;

		private Transform contactShadow;

		private float attackTimer = 1.5f;

		private float windup;

		private float windupDuration;

		private float deadFor;

		private float stagger;

		private Vector3 meleeVelocity;

		private float hitFlashTimer;
		private float hitSquashTimer;
		private Vector3 baseScale = Vector3.one;
		private Renderer[] cachedRenderers;
		private MaterialPropertyBlock hitMpb;
		private Transform clutchCover;
		private BeastMotion housing;
		private bool breached;
		private static readonly int BreachId = Shader.PropertyToID("_Breach");
		public Vector3 LastHitDirection { get; private set; } = Vector3.forward;

		private bool preparing;

		private Vector3 attackPoint;
		private Vector3 pursuitCorner;
		private float repathIn;
		private bool detouring;

		public EnemyArmor Body { get; private set; }

		public Vector3 Center => base.transform.position + Vector3.up * ((Body != null && Body.Role == EnemyRole.Boss) ? 1.12f : 0.85f);

		public Vector3 Socket
		{
			get
			{
				if (!(module != null))
				{
					return Center;
				}
				return module.position;
			}
		}

		public bool ForkControlled { get; private set; }

		public bool CanDetach
		{
			get
			{
				if (!ForkControlled && Body.IsExposed && (forklift == null || forklift.Open))
				{
					if (tactics != null)
					{
						return tactics.SocketOpen;
					}
					return true;
				}
				return false;
			}
		}

		public EliteVariant Elite => definition.Elite;

		public int BossPhase => forklift?.Phase ?? tactics?.Phase ?? 0;

		public string AttackName => forklift?.Caption ?? tactics?.MoveName ?? "";

		public ForkliftMove ForkliftAction => forklift?.Move ?? ForkliftMove.None;

		public bool ForkliftCanParry
		{
			get
			{
				if (forklift != null)
				{
					return forklift.CanParry;
				}
				return false;
			}
		}

		public bool IsForklift => forklift != null;

		public float HitRadius
		{
			get
			{
				if (Warden != null) return 1.35f;
				if (NightRig != null) return NightRig.Kind == EnemyRole.FoundryBell ? 1.62f : .84f;
				if (EnemyCatalog.IsStationChief(Body.Role)) return Body.Role == EnemyRole.NightShunter ? 1.38f : 1.10f;
				if (Body.Role != EnemyRole.Boss)
				{
					return 0.55f;
				}
				return 1.42f;
			}
		}

		internal bool OnFactoryTrack { get; set; }
		internal Vector3 ForecastImpact(float seconds) => game.ForecastFactoryTarget(this, seconds);
		internal bool CanBlockFactoryWork => !ForkControlled && stagger <= 0f;

		internal bool CanBeTowed
		{
			get
			{
			if (!ForkControlled && !Body.IsDead && Body.Role != EnemyRole.Boss && !EnemyCatalog.IsStationChief(Body.Role) && Warden == null && !(NightRig != null && NightRig.Anchored))
				{
					return Body.Armor <= 0f;
				}
				return false;
			}
		}

		public void Initialize(DemoGame owner, EnemyDefinition data)
		{
			Initialize(owner, data, null);
		}

		internal void Initialize(DemoGame owner, EnemyDefinition data, ForkliftRig rig)
		{
			game = owner;
			definition = data;
			Body = new EnemyArmor(data);
			NightRig = GetComponent<NightMachineRig>();
			Warden = GetComponent<ReflowWardenRig>();
			contactShadow = base.transform.Find("ContactShadow");
			motion = GetComponent<DemoModelMotion>();
			if (data.Role == EnemyRole.Boss)
			{
				Performer = GetComponentInChildren<BeastMotion>();
				Transform source = transform.Find("BossWarningAura");
				if (source != null) CastLight = source.GetComponent<Light>();
			}
			armor = base.transform.Find("Armor");
			housing = Performer != null ? Performer : GetComponentInChildren<BeastMotion>();
			if (housing != null) clutchCover = housing.transform.Find("ClutchCover");
			baseScale = base.transform.localScale;
			cachedRenderers = GetComponentsInChildren<Renderer>(true);
			hitMpb = new MaterialPropertyBlock();
			Transform mount = ((rig != null) ? rig.Mount : base.transform.Find("WeaponMount"));
			if (data.HasModule && mount != null)
			{
				module = ((rig != null) ? DemoVisualFactory.CreateSawDisc().transform : DemoVisualFactory.CreateModule(data.Module.ToString()).transform);
				module.SetParent(mount, worldPositionStays: false);
				if (rig != null)
				{
					module.localScale = Vector3.one * 2.12f;
					module.localRotation = Quaternion.Euler(-17f, 0f, 0f);
				}
			}
			gauge = new GameObject("StatusGauge").transform;
			gauge.SetParent(base.transform, worldPositionStays: false);
			gauge.localPosition = new Vector3(0f, 2.5f, 0f);
			MakeBar("Track", new Vector3(0f, 0f, 0.012f), new Vector3(1.3f, 0.16f, 0.025f), new Color32(24, 29, 32, byte.MaxValue));
			healthFill = MakeBar("Health", new Vector3(-0.625f, -0.035f, 0f), new Vector3(1.25f, 0.045f, 0.03f), DemoGame.Danger);
			armorFill = MakeBar("Armor", new Vector3(-0.625f, 0.035f, 0f), new Vector3(1.25f, 0.045f, 0.03f), DemoGame.Yellow);
			gauge.gameObject.SetActive(value: false);
			if (mount != null && data.HasModule)
			{
				openSocket = ShiftWorld.Part((rig == null && module != null) ? module : mount, "ExposedCoupler", PrimitiveType.Sphere, new Vector3(0f, 0.18f, 0.05f), new Vector3(0.35f, 0.18f, 0.35f), DemoGame.Energy, lamp: true);
				openSocket.gameObject.SetActive(value: false);
			}
			if (rig != null)
			{
				forklift = new ForkliftDuel(game, this, rig);
			}
			else if (GetComponent<BreakerRig>() != null)
			{
				breakerDrive = new BreakerMachine(game, this, data);
			}
			else if (NightRig == null && (game.FullContract || game.FactoryCombat || game.DefendingBay || (game.MegaHallActive && data.Role != EnemyRole.Boss) || EnemyCatalog.IsStationChief(data.Role)))
			{
				tactics = new MachineTactics(this, game, data, motion);
			}
		}

		private void TickHitJuice(float dt)
		{
			bool exposedNow = Body.MaxArmor > 0f && Body.Armor <= 0f;
			bool changed = exposedNow != breached;
			if (changed)
			{
				breached = exposedNow;
				if (clutchCover != null)
				{
					clutchCover.gameObject.SetActive(!breached);
					housing.BearingFailure = breached;
				}
				if (breached && !Body.IsDead) SlagBurst.Vent(Center, LastHitDirection);
			}
			if (hitFlashTimer > 0f || changed)
			{
				hitFlashTimer = Mathf.Max(0f, hitFlashTimer - dt);
				if (cachedRenderers != null && hitMpb != null)
				{
					float k = hitFlashTimer / 0.055f;
					Color flashEmit = new Color(1.45f * k, 1.25f * k, 0.92f * k, 1f);
					for (int i = 0; i < cachedRenderers.Length; i++)
					{
						Renderer r = cachedRenderers[i];
						if (r == null || (gauge != null && r.transform.IsChildOf(gauge))) continue;
						r.GetPropertyBlock(hitMpb);
						if (hitFlashTimer > 0f)
						{
							hitMpb.SetColor("_EmissionColor", flashEmit);
						}
						else
						{
							hitMpb.Clear();
						}
						if (breached) hitMpb.SetFloat(BreachId, 1f);
						r.SetPropertyBlock(hitMpb);
					}
				}
			}
		}

		private Transform MakeBar(string name, Vector3 position, Vector3 scale, Color color)
		{
			GameObject obj = DemoGeometry.Box(name, color);
			obj.transform.SetParent(gauge, worldPositionStays: false);
			obj.transform.localPosition = position;
			obj.transform.localScale = scale;
			return obj.transform;
		}

		private void Update()
		{
			if (game == null || Body == null || !game.Playing)
			{
				return;
			}
			float dt = Time.deltaTime;
			TickHitJuice(dt);
			if (!ForkControlled && dt > 0f && meleeVelocity.sqrMagnitude > .0001f)
			{
				transform.position = game.MoveBody(transform.position, meleeVelocity * dt, .45f);
				meleeVelocity = Vector3.MoveTowards(meleeVelocity, Vector3.zero, 29f * dt);
			}
			if (Body.IsDead)
			{
				deadFor += dt;
				if (IsForklift)
				{
					Quaternion wreck = Quaternion.Euler(-13f, base.transform.eulerAngles.y, 32f);
					base.transform.rotation = Quaternion.Slerp(base.transform.rotation, wreck, dt * 5f);
					if (deadFor > 1.75f) Object.Destroy(base.gameObject);
				}
				else
				{
					// Crisp AAA directional blast-back + rapid shatter shrink (0.24s)
					float life = 0.24f;
					float t = Mathf.Clamp01(deadFor / life);
					Vector3 blast = LastHitDirection * (11.5f * (1f - t) * dt);
					base.transform.position = game.MoveBody(base.transform.position, blast, 0.35f);
					base.transform.Rotate(new Vector3(420f, 180f, 260f) * dt, Space.Self);
					float shrink = Mathf.Lerp(1.08f, 0.05f, t * t);
					base.transform.localScale = baseScale * shrink;
					if (deadFor >= life) Object.Destroy(base.gameObject);
				}
			}
			else
			{
				if (ForkControlled)
				{
					return;
				}
				if (forklift != null)
				{
					forklift.Tick(dt);
					if (module != null)
					{
						module.Rotate(0f, (float)(forklift.Open ? 160 : 680) * dt, 0f, Space.Self);
					}
					RefreshGauge(forklift.Open);
					return;
				}
				if (stagger > 0f)
				{
					stagger -= dt;
					RefreshGauge(active: true);
					return;
				}
				if (Warden != null) { gauge.gameObject.SetActive(false); return; }
				if (NightRig != null) { RefreshGauge(NightRig.Stress > .68f || NightRig.ThroatOpen); return; }
				if (breakerDrive != null)
				{
					breakerDrive.Tick(dt);
					RefreshGauge(breakerDrive.Active);
					return;
				}
				if (Body.Role == EnemyRole.Boss && game.InDuel(this))
				{
					// The campaign director alone owns attacks. Do not leak a legacy ranged
					// windup into the interval in which players are supposed to counter.
					preparing = false;
					Vector3 speed = game.DuelMovement(this, dt, ref repathIn, ref detouring, ref pursuitCorner);
					game.DirectBeast(this,speed);
					if (motion != null)
					{
						motion.SetMotion(speed);
						motion.Telegraph(game.DuelWindup);
					}
					return;
				}
				if (Body.Role == EnemyRole.Boss && game.FactoryStunned)
				{
					preparing = false;
					if (motion != null) motion.Telegraph(0f);
					return;
				}
				if (game.TickApproachUnit(this, dt))
				{
					RefreshGauge(active: true);
					return;
				}
				if (tactics != null)
				{
					tactics.Tick(dt);
					RefreshGauge(tactics.Busy);
					return;
				}
				Vector3 delta = game.Player.position - base.transform.position;
				delta.y = 0f;
				float distance = delta.magnitude;
				Vector3 direction = delta.normalized;
				bool ranged = Body.CanUseRangedAttack;
				float preferred = ranged ? 7f : 1.35f;
				repathIn -= dt;
				if (!preparing && repathIn <= 0f)
				{
					detouring = game.TryCampaignDetour(transform.position, preferred, out pursuitCorner);
					// Stagger route queries so a whole wave doesn't repath on the same tick.
					repathIn = .16f + .012f * (GetInstanceID() & 7);
				}
				Vector3 turn = detouring ? pursuitCorner - transform.position : direction;
				if (turn.sqrMagnitude > .0001f && !preparing)
				{
					base.transform.rotation = Quaternion.Slerp(base.transform.rotation, Quaternion.LookRotation(turn), dt * 7f);
				}
				attackTimer -= dt;
				if (preparing)
				{
					windup -= dt;
					if (motion != null)
					{
						motion.SetMotion(Vector3.zero);
						motion.Telegraph(1f - windup / Mathf.Max(0.01f, windupDuration));
					}
					if (Body.Disarmed)
					{
						preparing = false;
						attackTimer = 0.35f;
						if (motion != null)
						{
							motion.Telegraph(0f);
						}
					}
					else if (windup <= 0f)
					{
						preparing = false;
						if (motion != null)
						{
							motion.Telegraph(0f);
						}
						ExecuteAttack();
						attackTimer = definition.AttackInterval;
					}
				}
				else
				{
					if (motion != null)
					{
						motion.Telegraph(0f);
					}
					float speed = Body.Disarmed ? 3.5f : definition.Speed;
					Vector3 move = distance > preferred ? direction * speed : Vector3.zero;
					if (detouring)
					{
						move = Vector3.ClampMagnitude(turn * 6f, speed);
					}
					else if (ranged && distance < 4f)
					{
						move = -direction * definition.Speed * 0.65f;
					}
					foreach (DemoEnemy other in game.Enemies)
					{
						if (!(other == null) && !(other == this) && !other.Body.IsDead)
						{
							Vector3 away = base.transform.position - other.transform.position;
							away.y = 0f;
							if (away.sqrMagnitude > 0.001f && away.sqrMagnitude < 1.4f)
							{
								move += away.normalized * (1.4f - away.sqrMagnitude) * 2f;
							}
						}
					}
					base.transform.position = game.MoveBody(base.transform.position, move * dt, 0.45f);
					if (motion != null)
					{
						motion.SetMotion(move);
					}
					if (attackTimer <= 0f && distance < (ranged ? definition.AttackRange : 1.8f) && !Physics.Linecast(Center, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore))
					{
						attackPoint = game.PlayerCenter;
						if (Body.Disarmed)
						{
							ExecuteAttack();
							attackTimer = 1.2f;
						}
						else
						{
							preparing = true;
							windup = (ranged ? 0.6f : 0.4f);
							windupDuration = windup;
							if (ranged)
							{
								DemoEffects.Beam(Center, attackPoint, DemoGame.Danger * 0.65f, 0.12f);
							}
						}
					}
				}
				RefreshGauge(preparing);
			}
		}

		private void RefreshGauge(bool active)
		{
			if (motion != null)
			{
				motion.SetConnectorOpen(CanDetach);
			}
			if (openSocket != null)
			{
				openSocket.gameObject.SetActive(CanDetach);
			}
			gauge.gameObject.SetActive(Body.Role != EnemyRole.Boss && !EnemyCatalog.IsStationChief(Body.Role) && (Body.Armor < Body.MaxArmor || Body.Health < Body.MaxHealth || active));
			if (gauge.gameObject.activeSelf)
			{
				gauge.rotation = game.GameCamera.transform.rotation;
				UpdateFill(healthFill, Body.HealthNormalized);
				UpdateFill(armorFill, CanDetach ? 1f : Body.ArmorNormalized);
				armorFill.GetComponent<Renderer>().sharedMaterial = DemoGeometry.Material(CanDetach ? DemoGame.Energy : DemoGame.Yellow);
			}
		}

		private static void UpdateFill(Transform fill, float amount)
		{
			float width = 1.25f * Mathf.Clamp01(amount);
			Vector3 scale = fill.localScale;
			scale.x = Mathf.Max(0.001f, width);
			fill.localScale = scale;
			Vector3 position = fill.localPosition;
			position.x = -0.625f + width * 0.5f;
			fill.localPosition = position;
		}

		private void ExecuteAttack()
		{
			if (Body.IsDead)
			{
				return;
			}
			if (motion != null)
			{
				motion.Kick(0.8f);
			}
			if (Body.CanUseRangedAttack)
			{
				AttackProfile attack = new AttackProfile
				{
					Module = definition.Module,
					SourceName = definition.Name,
					Damage = definition.Damage,
					ProjectileSpeed = 9f,
					Range = 18f,
					Radius = 0.17f,
					Fuse = 1f,
					ProjectileCount = 1
				};
				if (definition.Role == EnemyRole.Carrier)
				{
					attack.Radius = 2.2f;
					DemoProjectile.Grenade(game, Center, attackPoint, attack, hostile: true);
				}
				else
				{
					bool isBossUnit = definition.Role == EnemyRole.Boss || IsForklift || EnemyCatalog.IsStationChief(definition.Role);
					DemoProjectile.Shoot(game, Center + base.transform.forward * 0.7f, (attackPoint - Center).normalized, attack, hostile: true, isBossShot: isBossUnit);
				}
			}
			else if (Vector3.Distance(Center, game.PlayerCenter) < 1.9f)
			{
				game.DamagePlayer(Body.Disarmed ? 8f : definition.Damage, Center);
			}
		}

		public DamageResult ReceiveHit(float damage, Vector3 attacker)
		{
			float armorMultiplier = 1f;
			if (NightRig != null && NightRig.Kind == EnemyRole.FoundryBell) damage = NightRig.ThroatOpen ? damage * 1.85f : damage * 0.65f;
			if (Warden != null)
			{
				damage = Warden.Exposed ? damage * 1.34f : 0f;
				if (game.Reflow?.SecondPhase == false)
					damage = Mathf.Min(damage, Body.Armor + Mathf.Max(0, Body.Health - Body.MaxHealth * ReflowYard.RecoveryThreshold));
			}
			if (ServiceOpen) damage *= 1.65f;
			if (definition.Role == EnemyRole.Boss) damage *= game.BossHitFactor(this);
			if (forklift != null && forklift.Open)
			{
				Vector3 bearing = attacker - Center;
				bearing.y = 0f;
				bool intoCooler = Vector3.Dot(bearing.normalized, base.transform.forward) < -0.48f;
				damage *= (intoCooler ? 1.85f : 1.4f);
				if (intoCooler)
				{
					DemoEffects.Impact(Center - base.transform.forward * 0.85f + Vector3.up * 0.52f, Vector3.up, DemoGame.Energy, 1.16f);
				}
			}
			if (definition.Role == EnemyRole.Shield && Vector3.Dot((attacker - Center).normalized, base.transform.forward) > 0.55f)
			{
				armorMultiplier = ((tactics != null) ? 0.46f : 0.7f);
			}
			if (!ForkControlled && game.NeedsFirstModule && Body.Role == EnemyRole.Gunner && !Body.Disarmed)
			{
				damage = Mathf.Min(damage, Body.Armor / armorMultiplier + Mathf.Max(0f, Body.Health - 4f));
			}
			if (tactics?.ChiefRecovering == true) damage *= 1.30f;
			DamageResult result = Body.TakeDamage(damage, armorMultiplier);if(result.BrokeArmor&&game)game.Break02(this);
            if(game!=null && game.InDuel(this) && game.RunWorld && (game.PlantActive || game.RunWorld.TryGetComponent<ShearFX>(out _)) && result.HealthDamage+result.ArmorDamage>0)
                game.Sound?.ForgeHit(result.BrokeArmor?"Fracture":game.FactoryWeak||result.HealthDamage>Body.MaxHealth*.02f?"Tear":"Chime",result.BrokeArmor?.94f:.53f);
			if (damage > 0f)
			{
				Vector3 dir = base.transform.position - attacker;
				dir.y = 0f;
				if (dir.sqrMagnitude > 0.001f) LastHitDirection = dir.normalized;
				hitFlashTimer = 0.055f;
                if(game!=null&&game.RunWorld&&game.RunWorld.TryGetComponent<ShearFX>(out var polish)){
                    if(TryGetComponent<DayRig>(out var rig))rig.Flash();
                    var surface=Center-LastHitDirection*Mathf.Min(HitRadius,.85f)+Vector3.up*(Body.Role==EnemyRole.Boss?1.22f:.56f);
                    polish.Hit(surface,result.Killed);
                }
				if (!ForkControlled && Body.Role != EnemyRole.Boss && !EnemyCatalog.IsStationChief(Body.Role) && Warden == null)
				{
					meleeVelocity += LastHitDirection * (result.BrokeArmor ? 5.8f : 2.2f);
				}
			}
			if (motion != null)
			{
				motion.SetDamaged(0.12f);
			}
			return FinishHit(result);
        }

        internal DamageResult PressCrush(){
            return FinishHit(Body.TakeDamage(Body.Armor + Body.MaxHealth*(Elite==EliteVariant.None?2f:.5f)));
        }

        private DamageResult FinishHit(DamageResult result){
            if (result.BrokeArmor && armor != null)
			{
				armor.gameObject.SetActive(value: false);
			}
			if (result.Killed)
			{
				preparing = false;
				if (motion != null)
				{
					motion.Telegraph(0f);
				}
				gauge.gameObject.SetActive(value: false);
			}
			if (tactics != null)
			{
				tactics.OnHit(result);
			}
			if (forklift != null)
			{
				forklift.OnHit(result);
			}
			return result;
		}

		internal void ShockCouplings(Vector3 from)
		{
			breakerDrive?.Shock();
			if (ForkliftCanParry)
			{
				forklift.Counter("震锤截停", Socket);
				RefreshGauge(active: true);
				return;
			}
			bool boss = Body.Role == EnemyRole.Boss || EnemyCatalog.IsStationChief(Body.Role);
			DamageResult result = Body.TakeDamage(boss ? Mathf.Min(40f, Body.Armor) : Body.Armor);if(result.BrokeArmor&&game)game.Break02(this);
			if (!boss)
			{
				Interrupt(1.15f);
			}
			if (motion != null)
			{
				motion.SetDamaged(0.2f);
				motion.Kick(0.7f);
			}
			if (result.BrokeArmor)
			{
				if (armor != null)
				{
					armor.gameObject.SetActive(value: false);
				}
				DemoEffects.ArmorBreak(Socket, (Center - from).normalized);
			}
			else
			{
				DemoEffects.Impact(Center, (Center - from).normalized, DemoGame.Yellow, 0.55f);
			}
			if (tactics != null)
			{
				tactics.OnHit(result);
			}
			RefreshGauge(active: true);
		}

		internal void SetForkControlled(bool captured)
		{
			ForkControlled = captured;
			if (captured) meleeVelocity = Vector3.zero;
			if (contactShadow != null)
			{
				contactShadow.gameObject.SetActive(!captured);
			}
			if (captured)
			{
				Interrupt(0.45f);
				gauge.gameObject.SetActive(value: false);
				return;
			}
			Vector3 pos = base.transform.position;
			base.transform.position = new Vector3(pos.x, 0f, pos.z);
			base.transform.rotation = Quaternion.Euler(0f, base.transform.eulerAngles.y, 0f);
			if (!Body.IsDead)
			{
				Interrupt(0.7f);
			}
		}

		internal float LoaderImpactDamage(float damage, Vector3 contact, bool direct)
		{
			breakerDrive?.StruckByCargo(direct);
			if (forklift == null)
			{
				return damage;
			}
			if (direct && forklift.CanParry)
			{
				forklift.Counter("飞掷撞停", contact);
			}
			if (forklift.Open)
			{
				return damage;
			}
			if (direct)
			{
				DemoEffects.Impact(Center, (contact - Center).normalized, DemoGame.Energy, 0.66f);
				game.Sound.Play("shield", 0.66f);
				game.ShowHint("擦过前甲。等铁牛挂挡再甩。", 1.65f);
			}
			return damage * 0.3f;
		}

		internal void ShedForkliftArmor()
		{
			if (Body.Armor > 0f && Body.TakeDamage(Body.Armor).BrokeArmor)
			{
				DemoEffects.ArmorBreak(Socket, -base.transform.forward);
			}
		}

		internal void CutForkliftPower()
		{
			forklift?.Counter("断电", Center);
		}

		internal void StopForkliftWithCrane()
		{
			forklift?.Counter("重锤压停", Center + Vector3.up);
		}

		internal void Interrupt(float seconds)
		{
			preparing = false;
			windup = 0f;
			attackTimer = 0.65f;
			stagger = Mathf.Max(stagger, seconds);
			breakerDrive?.Cancel();
			if (tactics != null)
			{
				tactics.Cancel();
			}
			if (motion != null)
			{
				motion.SetMotion(Vector3.zero);
				motion.Telegraph(0f);
			}
		}

		internal void PushFromMelee(Vector3 direction, float speed)
		{
			if (ForkControlled || Body.Role == EnemyRole.Boss) return;
			meleeVelocity = direction * speed;
			motion?.Kick(.75f);
		}

		internal void LaunchVisual(Vector3 direction){
            var rig=GetComponentInChildren<CcRig>();
            if(!rig)return;
            var o=rig.transform;
            if(o==transform)return;
            var lift=o.gameObject.AddComponent<ShockLift>();lift.origin=o.localPosition;lift.rest=o.localRotation;
            lift.direction=transform.InverseTransformDirection(direction);
        }
        public Transform DetachVisual()
		{
			preparing = false;
			attackTimer = 0.5f;
			if (motion != null)
			{
				motion.Telegraph(0f);
			}
			if (tactics != null)
			{
				tactics.Cancel();
			}
			if (openSocket != null)
			{
				openSocket.SetParent(game.RunWorld, worldPositionStays: true);
				openSocket.gameObject.SetActive(value: false);
				Object.Destroy(openSocket.gameObject);
				openSocket = null;
			}
			if (armor != null)
			{
				armor.gameObject.SetActive(value: false);
			}
			Transform result = module;
			module = null;
			if (result != null)
			{
				result.SetParent(game.RunWorld, worldPositionStays: true);
			}
			return result;
		}

		private void OnDestroy()
		{
			breakerDrive?.Clear();
			tactics?.DestroyMarker();
			forklift?.DestroyMarker();
		}
	}
}
