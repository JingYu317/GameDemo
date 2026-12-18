using System;

namespace NightShift
{
	public sealed class EnemyArmor
	{
		private readonly bool initiallyHasModule;

		private readonly bool rangedWhenArmed;

		public EnemyRole Role { get; private set; }

		public ModuleKind Module { get; private set; }

		public float Health { get; private set; }

		public float MaxHealth { get; private set; }

		public float Armor { get; private set; }

		public float MaxArmor { get; private set; }

		public bool HasModule { get; private set; }

		public bool Disarmed { get; private set; }

		public bool IsDead => Health <= 0f;

		public bool IsExposed
		{
			get
			{
				if (!IsDead && HasModule && !Disarmed)
				{
					return Armor <= 0f;
				}
				return false;
			}
		}

		public bool CanUseRangedAttack
		{
			get
			{
				if (!IsDead && rangedWhenArmed)
				{
					return !Disarmed;
				}
				return false;
			}
		}

		// Opt-in for the shear boss only. Clamp before reporting damage or death,
        // including multiple projectiles resolving in the same simulation tick.
        internal float PhaseFloor { get; set; }
        internal void ConfigureShearDuel(){
            if(Role==EnemyRole.Boss&&Health==MaxHealth){
                MaxHealth*=.76f;
                Health=MaxHealth;
            }
        }
        internal void SetTrialHealth(float fraction){
            Armor=fraction>=1?MaxArmor:0;
            Health=MaxHealth*fraction;
        }

        public float HealthNormalized => Health / MaxHealth;

		public float ArmorNormalized
		{
			get
			{
				if (!(MaxArmor <= 0f))
				{
					return Armor / MaxArmor;
				}
				return 0f;
			}
		}

		public EnemyArmor(EnemyRole role, ModuleKind module, float health, float armor, bool hasModule)
			: this(role, module, health, armor, hasModule, role == EnemyRole.Gunner || role == EnemyRole.Carrier || role == EnemyRole.Boss)
		{
		}

		public EnemyArmor(EnemyDefinition definition)
			: this(definition.Role, definition.Module, definition.Health, definition.Armor, definition.HasModule, definition.Ranged)
		{
		}

		private EnemyArmor(EnemyRole role, ModuleKind module, float health, float armor, bool hasModule, bool ranged)
		{
			if (!Valid(health) || health <= 0f)
			{
				throw new ArgumentOutOfRangeException("health");
			}
			if (!Valid(armor) || armor < 0f)
			{
				throw new ArgumentOutOfRangeException("armor");
			}
			Role = role;
			Module = module;
			bool isBoss = role == EnemyRole.Boss || role == EnemyRole.NightShunter || role == EnemyRole.FoundryBell || EnemyCatalog.IsStationChief(role);
			float stageMult = 1f + Math.Max(0, CampaignMachineModel.ActiveStageNumber - 1) * 0.035f;
			MaxHealth = health * (isBoss ? (8.5f * stageMult) : (1.45f * (1f + Math.Max(0, CampaignMachineModel.ActiveStageNumber - 1) * 0.015f)));
			MaxArmor = armor * (isBoss ? (3.5f * stageMult) : 1.0f);
			initiallyHasModule = hasModule;
			rangedWhenArmed = ranged;
			Reset();
		}

		public DamageResult TakeDamage(float damage, float armorMultiplier = 1f)
		{
			DamageResult result = default(DamageResult);
			if (IsDead || !Valid(damage) || damage <= 0f || !Valid(armorMultiplier) || armorMultiplier <= 0f)
			{
				return result;
			}
			float healthBefore = Health;
			float armorBefore = Armor;
			bool isBossUnit = Role == EnemyRole.Boss || Role == EnemyRole.NightShunter || Role == EnemyRole.FoundryBell || EnemyCatalog.IsStationChief(Role);
			if (isBossUnit)
			{
				// Prevent single-hit burst cheeses from insta-melting a Boss!
				float cap = MaxHealth * 0.11f;
				if (damage > cap) damage = cap;
			}
			if (Armor > 0f)
			{
				float armorDamage = Math.Min(Armor, damage * armorMultiplier);
				Armor = Math.Max(0f, Armor - armorDamage);
				damage = Math.Max(0f, damage - armorDamage / armorMultiplier);
			}
			Health = Math.Max(PhaseFloor, Health - damage);
			result.HealthDamage = healthBefore - Health;
			result.ArmorDamage = armorBefore - Armor;
			result.BrokeArmor = armorBefore > 0f && Armor <= 0f;
			result.Killed = healthBefore > 0f && Health <= 0f;
			return result;
		}

		public bool TryDetach(out ModuleKind module)
		{
			module = Module;
			if (!IsExposed)
			{
				return false;
			}
			HasModule = false;
			Disarmed = true;
			return true;
		}

		public void Repair(float health)
		{
			if (PhaseFloor>0 && Health<=PhaseFloor) return;
            if (!IsDead && Valid(health) && !(health <= 0f))
			{
				Health = Math.Min(MaxHealth, Health + health);
			}
		}

		public void Reset()
		{
			PhaseFloor=0;
            Health = MaxHealth;
			Armor = MaxArmor;
			HasModule = initiallyHasModule;
			Disarmed = false;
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
