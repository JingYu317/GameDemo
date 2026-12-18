namespace NightShift
{
	public sealed class ModuleDefinition
	{
		public readonly ModuleKind Kind;

		public readonly string Name;

		public readonly string Description;

		public readonly float Damage;

		public readonly float Cooldown;

		public readonly float HeatPerShot;

		public readonly float ProjectileSpeed;

		public readonly float Range;

		public readonly float Radius;

		public readonly float Fuse;

		public ModuleDefinition(ModuleKind kind, string name, string description, float damage, float cooldown, float heat, float speed, float range, float radius, float fuse)
		{
			Kind = kind;
			Name = name;
			Description = description;
			Damage = damage;
			Cooldown = cooldown;
			HeatPerShot = heat;
			ProjectileSpeed = speed;
			Range = range;
			Radius = radius;
			Fuse = fuse;
		}
	}
}
