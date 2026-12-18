namespace NightShift
{
	public sealed class AttackProfile
	{
		public ModuleKind Module;

		public string SourceName;

		public float Damage;

		internal int WeaponRank = 1;

		public float Cooldown;

		public float HeatPerShot;

		public float ProjectileSpeed;

		public float Range;

		public float Radius;

		public float Fuse;

		public int ProjectileCount;

		public int Bounces;

		public int ChainTargets;

		public float ChainFalloff;

		public float WeakpointMultiplier;

		public float FieldDuration;

		public float SecondaryExplosionDelay;

		public float SecondaryExplosionMultiplier;

		public int FragmentCount;

		public float FragmentDamage;

		public bool SawReturn;

		public bool SawBounce;

		public bool SawSplit;

		public bool SawOrbit;

		public bool ArcChain;

		public bool ArcOverload;

		public bool ArcPierce;

		public bool ArcField;

		public bool GrenadeSticky;

		public bool GrenadeDouble;

		public bool GrenadeFragments;

		public bool GrenadeQuickFuse;

		public bool ChargedPiercingShot;

		public bool ConsumedQuickFuse;
	}
}
