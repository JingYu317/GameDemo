namespace NightShift
{
	public sealed class EnemyDefinition
	{
		public EnemyRole Role;

		public EliteVariant Elite;

		public string Name;

		public float Health;

		public float Armor;

		public float Speed;

		public float Damage;

		public float AttackInterval;

		public float AttackRange;

		public ModuleKind Module;

		public bool HasModule;

		public bool Ranged;

		public bool RepairsAllies;

		public bool ChargeFollowup;

		public bool DischargeOnArmorBreak;
	}
}
