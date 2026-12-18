using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
	public sealed class PlayerLoadout
	{
		private readonly HashSet<string> mutations = new HashSet<string>(StringComparer.Ordinal);

		private int arcShots;

		private bool quickFuseReady;

		public ModuleKind CurrentModule { get; private set; }

		public SupportKind Support { get; private set; }

		internal WorkshopProgress Workshop { private get; set; }
		internal int WeaponRank => Workshop?.Rank(CurrentModule) ?? 1;

		internal static float RankDamage(ModuleKind weapon, int rank) =>
			ModuleCatalog.Get(weapon).Damage * (1f + .12f * (rank - 1));

		internal static float RankCooldown(ModuleKind weapon, int rank) =>
			ModuleCatalog.Get(weapon).Cooldown * (weapon == ModuleKind.Rivet && rank == WorkshopProgress.MaxRank ? .78f : 1f);

		internal static float RankHeat(ModuleKind weapon, int rank) =>
			ModuleCatalog.Get(weapon).HeatPerShot * (1f - .05f * Mathf.Max(0, rank - 2));

		public int MutationCount => mutations.Count;

		public bool QuickFuseReady => quickFuseReady;

		public PlayerLoadout()
		{
			Reset();
		}

		public void Equip(ModuleKind module)
		{
			ModuleCatalog.Get(module);
			if (module != CurrentModule)
			{
				arcShots = 0;
			}
			CurrentModule = module;
		}

		public void EquipSupport(SupportKind support)
		{
			if (support < SupportKind.None || support > SupportKind.Cooler)
			{
				throw new ArgumentOutOfRangeException("support");
			}
			Support = support;
		}

		public bool TryAddMutation(string id)
		{
			if (MutationCatalog.Find(id) == null)
			{
				return false;
			}
			return mutations.Add(id);
		}

		public bool HasMutation(string id)
		{
			if (id != null)
			{
				return mutations.Contains(id);
			}
			return false;
		}

		public MutationDefinition[] AvailableMutations(ModuleKind module)
		{
			List<MutationDefinition> choices = new List<MutationDefinition>();
			foreach (MutationDefinition definition in MutationCatalog.All)
			{
				if (definition.Module == module && !mutations.Contains(definition.Id))
				{
					choices.Add(definition);
				}
			}
			return choices.ToArray();
		}

		public string[] MutationIds()
		{
			string[] ids = new string[mutations.Count];
			mutations.CopyTo(ids);
			Array.Sort(ids, StringComparer.Ordinal);
			return ids;
		}

		public AttackProfile GetAttackProfile()
		{
			ModuleDefinition definition = ModuleCatalog.Get(CurrentModule);
			int rank = WeaponRank;
			bool mastered = rank == WorkshopProgress.MaxRank;
			AttackProfile profile = new AttackProfile
			{
				Module = CurrentModule,
				WeaponRank = rank,
				Damage = RankDamage(CurrentModule, rank),
				Cooldown = RankCooldown(CurrentModule, rank),
				HeatPerShot = RankHeat(CurrentModule, rank) * (Support == SupportKind.Cooler ? .72f : 1f),
				ProjectileSpeed = definition.ProjectileSpeed,
				Range = definition.Range,
				Radius = definition.Radius * (mastered && CurrentModule == ModuleKind.Grenade ? 1.18f : 1f),
				Fuse = definition.Fuse,
				ProjectileCount = 1,
				ChainFalloff = 0.75f,
				WeakpointMultiplier = 1f
			};
			if (CurrentModule == ModuleKind.Saw)
			{
				profile.SawReturn = HasMutation("saw_return");
				bool bounce = HasMutation("saw_bounce");
				profile.SawBounce = bounce || mastered;
				profile.SawSplit = HasMutation("saw_split");
				profile.SawOrbit = HasMutation("saw_orbit");
				profile.Bounces = bounce ? 2 : mastered ? 1 : 0;
				if (profile.SawSplit)
				{
					profile.ProjectileCount = 3;
					profile.Damage *= 0.65f;
					profile.Radius *= 0.8f;
				}
			}
			else if (CurrentModule == ModuleKind.Arc)
			{
				bool chain = HasMutation("arc_chain");
				profile.ArcChain = chain || mastered;
				profile.ArcOverload = HasMutation("arc_overload");
				profile.ArcPierce = HasMutation("arc_pierce");
				profile.ArcField = HasMutation("arc_field");
				profile.ChainTargets = (chain ? 2 : 0) + (mastered ? 1 : 0);
				profile.WeakpointMultiplier = (profile.ArcOverload ? 1.75f : 1.2f);
				profile.FieldDuration = (profile.ArcField ? 1.4f : 0f);
			}
			else if (CurrentModule == ModuleKind.Grenade)
			{
				profile.GrenadeSticky = HasMutation("grenade_sticky");
				profile.GrenadeDouble = HasMutation("grenade_double");
				profile.GrenadeFragments = HasMutation("grenade_fragments");
				profile.GrenadeQuickFuse = HasMutation("grenade_quickfuse");
				profile.SecondaryExplosionDelay = 0.3f;
				profile.SecondaryExplosionMultiplier = (profile.GrenadeDouble ? 0.55f : 0f);
				profile.FragmentCount = (profile.GrenadeFragments ? 8 : 0);
				profile.FragmentDamage = profile.Damage * 0.22f;
				if (profile.GrenadeQuickFuse && quickFuseReady)
				{
					profile.Fuse *= 0.55f;
				}
			}
			return profile;
		}

		public AttackProfile CreateShot()
		{
			AttackProfile profile = GetAttackProfile();
			if (CurrentModule == ModuleKind.Arc)
			{
				arcShots = (arcShots + 1) % 3;
				profile.ChargedPiercingShot = profile.ArcPierce && arcShots == 0;
			}
			if (CurrentModule == ModuleKind.Grenade && profile.GrenadeQuickFuse && quickFuseReady)
			{
				profile.ConsumedQuickFuse = true;
				quickFuseReady = false;
			}
			return profile;
		}

		public void RecordKill(ModuleKind damageSource)
		{
			if (damageSource == ModuleKind.Grenade && HasMutation("grenade_quickfuse"))
			{
				quickFuseReady = true;
			}
		}

		public void Reset()
		{
			CurrentModule = ModuleKind.Rivet;
			Support = SupportKind.None;
			mutations.Clear();
			arcShots = 0;
			quickFuseReady = false;
		}
	}
}
