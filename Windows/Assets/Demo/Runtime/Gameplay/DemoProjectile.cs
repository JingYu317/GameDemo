using System;
using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
	public sealed class DemoProjectile : MonoBehaviour
	{
		private DemoGame game;

		private AttackProfile profile;

		private Vector3 direction;

		private Vector3 initial;

		private Vector3 target;

		private Vector3 releaseDirection;

		private bool hostile;

		private bool bossShot;

		private bool grenade;

		private bool returning;

		private bool orbiting;

		private bool landed;

		private bool exploded;

		private float age;

		private float travelled;

		private float countdown;

		private float travelTime;

		private float orbitAngle;

		private float secondaryTimer;

		private int bounces;

		private DemoEnemy attached;

		private readonly HashSet<DemoEnemy> hit = new HashSet<DemoEnemy>();

		private Transform visual;

		private GroundOutline landingWarning;

		private Vector3 warningPoint;

		public static void Shoot(DemoGame game, Vector3 origin, Vector3 direction, AttackProfile shot, bool hostile, bool isBossShot = false)
		{
			DemoProjectile demoProjectile = New(game, origin, shot, hostile);
			demoProjectile.bossShot = hostile && isBossShot;
			demoProjectile.direction = direction.normalized;
			demoProjectile.bounces = shot.Bounces;
			demoProjectile.MakeVisual(!hostile && shot.Module == ModuleKind.Saw);
		}

		public static void Orbit(DemoGame game, Vector3 origin, AttackProfile shot)
		{
			Orbit(game, origin, shot, game.Player.forward);
		}

		public static void Orbit(DemoGame game, Vector3 origin, AttackProfile shot, Vector3 exitDirection)
		{
			DemoProjectile demoProjectile = New(game, origin, shot, hostile: false);
			demoProjectile.releaseDirection = exitDirection.normalized;
			demoProjectile.orbiting = true;
			demoProjectile.MakeVisual(saw: true);
			demoProjectile.orbitAngle = Mathf.Atan2(game.Player.forward.z, game.Player.forward.x) * 57.29578f;
			demoProjectile.transform.position = game.PlayerCenter + game.Player.forward * 1.8f;
		}

		public static void Grenade(DemoGame game, Vector3 origin, Vector3 target, AttackProfile shot, bool hostile = false)
		{
			DemoProjectile result = New(game, origin, shot, hostile);
			result.grenade = true;
			result.target = target;
			result.target.y = 0.3f;
			result.travelTime = Mathf.Clamp(Vector3.Distance(origin, target) / Mathf.Max(6f, shot.ProjectileSpeed), 0.3f, 1.2f);
			result.countdown = Mathf.Max(0.12f, shot.Fuse);
			result.MakeVisual(saw: false);
			result.visual.localScale = Vector3.one * 0.25f;
			if (hostile)
			{
				result.landingWarning = new GroundOutline(game.RunWorld, "IncomingGrenade", DemoGame.Danger, 0.1f);
				result.warningPoint = target;
				result.landingWarning.Circle(target, shot.Radius);
			}
		}

		private static DemoProjectile New(DemoGame game, Vector3 origin, AttackProfile shot, bool hostile)
		{
			GameObject obj = new GameObject(hostile ? "EnemyShot" : "PlayerShot");
			obj.transform.SetParent(game.RunWorld);
			obj.transform.position = origin;
			DemoProjectile demoProjectile = obj.AddComponent<DemoProjectile>();
			demoProjectile.game = game;
			demoProjectile.profile = shot;
			demoProjectile.initial = origin;
			demoProjectile.hostile = hostile;
			return demoProjectile;
		}

		private void MakeVisual(bool saw)
		{
			Color tint = (hostile ? DemoGame.Danger : DemoGame.ModuleTint(profile.Module));
			GameObject obj;
			if (saw)
			{
				obj = DemoVisualFactory.CreateSawDisc();
				obj.transform.localScale = Vector3.one * (profile.SawSplit ? 0.7f : 1f);
			}
			else if (grenade)
			{
				obj = new GameObject(hostile ? "EnemyCanister" : "MagneticCanister");
				ShiftWorld.Part(obj.transform, "Shell", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.05f, 0.68f, 1.05f), ShiftWorld.Steel);
				for (int i = -1; i <= 1; i += 2)
				{
					ShiftWorld.Part(obj.transform, "LiveBand", PrimitiveType.Cylinder, Vector3.up * ((float)i * 0.46f), new Vector3(1.1f, 0.1f, 1.1f), hostile ? DemoGame.Danger : (profile.ConsumedQuickFuse ? DemoGame.Energy : DemoGame.Yellow), lamp: true);
				}
			}
			else if (hostile && bossShot)
			{
				obj = BuildHostileEnergyOrb();
			}
			else if (hostile)
			{
				obj = BuildNpcFlakShell();
			}
			else
			{
				obj = BuildPlayerWeaponProjectile(tint);
			}
			visual = obj.transform;
            if(game.RunWorld.TryGetComponent<ShearFX>(out var polish))polish.Shot(transform,hostile);
			visual.SetParent(base.transform, worldPositionStays: false);
			if (!grenade && direction.sqrMagnitude > 0.001f)
			{
				base.transform.rotation = Quaternion.LookRotation(direction);
			}
		}

		private static readonly Dictionary<int, Material> playerProjMats = new Dictionary<int, Material>();
		private static readonly Dictionary<string, GameObject> playerProjMeshCache = new Dictionary<string, GameObject>();

		private GameObject BuildPlayerWeaponProjectile(Color tint)
		{
			bool forkliftShot = game != null && game.DrivingLoader;
			string meshName;
			int matKey;
			Color primary;
			Color core;
			float trailWidth;
			float trailTime;
			Vector3 meshScale;

			if (forkliftShot)
			{
				meshName = "VfxMesh_ForkliftShell";
				matKey = 100;
				primary = new Color(0.18f, 0.90f, 1.00f);   // Tactical Titanium-Cyan (NEVER yellow like Boss!)
				core = new Color(0.95f, 1.00f, 1.00f);
				trailWidth = 0.22f;
				trailTime = 0.08f;
				meshScale = Vector3.one * 1.15f;
			}
			else if (profile.Module == ModuleKind.Arc)
			{
				meshName = "VfxMesh_PlayerArcBolt";
				matKey = 101;
				primary = new Color(0.16f, 0.56f, 1.00f);   // Deep Cobalt-Blue Lightning
				core = new Color(0.88f, 0.96f, 1.00f);
				trailWidth = 0.20f;
				trailTime = 0.08f;
				meshScale = Vector3.one * 1.10f;
			}
			else if (profile.Module == ModuleKind.Grenade)
			{
				meshName = "VfxMesh_PlayerMagOrb";
				matKey = 102;
				primary = new Color(0.05f, 0.96f, 0.72f);   // Tactical Emerald-Teal Flux
				core = new Color(0.90f, 1.00f, 0.96f);
				trailWidth = 0.22f;
				trailTime = 0.09f;
				meshScale = Vector3.one * 1.05f;
			}
			else
			{
				meshName = "VfxMesh_PlayerRivetSlug";
				matKey = 103;
				primary = new Color(0.06f, 0.86f, 1.00f);   // Crisp Electric Cyan Kinetic Rail-Slug (100% distinct from Boss & NPC!)
				core = new Color(0.94f, 1.00f, 1.00f);
				trailWidth = 0.14f;
				trailTime = 0.06f;
				meshScale = Vector3.one * 1.05f;
			}

			if (!playerProjMeshCache.TryGetValue(meshName, out GameObject prefab) || prefab == null)
			{
				prefab = Resources.Load<GameObject>("NightShift/VFX/Meshes/" + meshName);
				playerProjMeshCache[meshName] = prefab;
			}

			GameObject root = new GameObject("Player_" + meshName);
			GameObject meshGo = prefab != null ? UnityEngine.Object.Instantiate(prefab, root.transform) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
			meshGo.transform.SetParent(root.transform, false);
			meshGo.transform.localScale = meshScale;
			foreach (Collider c in meshGo.GetComponentsInChildren<Collider>()) UnityEngine.Object.Destroy(c);

			if (!playerProjMats.TryGetValue(matKey, out Material pMat) || pMat == null)
			{
				Shader sh = Shader.Find("NightShift/BossSkillArt") ?? Resources.Load<Shader>("BossSkillArt") ?? Shader.Find("Sprites/Default");
				pMat = new Material(sh);
				pMat.SetColor("_Color", primary);
				pMat.SetColor("_CoreColor", core);
				pMat.SetFloat("_Progress", 0.06f);
				pMat.SetFloat("_Intensity", 3.4f);
				pMat.SetFloat("_FresnelPow", 1.35f);
				pMat.SetFloat("_ScrollSpeed", 8.0f);
				playerProjMats[matKey] = pMat;
			}
			foreach (Renderer r in meshGo.GetComponentsInChildren<Renderer>(true))
			{
				r.sharedMaterial = pMat;
				r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
				r.receiveShadows = false;
			}

			if (hostileTrailMat == null)
			{
				Shader tSh = Shader.Find("NightShift/VfxParticleAdditive") ?? Resources.Load<Shader>("VfxParticleAdditive") ?? Shader.Find("Sprites/Default");
				hostileTrailMat = new Material(tSh);
				hostileTrailMat.SetColor("_TintColor", Color.white);
			}

			TrailRenderer tr = root.AddComponent<TrailRenderer>();
			tr.time = trailTime;
			tr.minVertexDistance = 0.06f;
			tr.numCapVertices = 3;
			tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			tr.receiveShadows = false;
			tr.sharedMaterial = hostileTrailMat;
			tr.widthCurve = new AnimationCurve(
				new Keyframe(0f, trailWidth),
				new Keyframe(0.45f, trailWidth * 0.42f),
				new Keyframe(1f, 0.01f)
			);
			Gradient g = new Gradient();
			g.SetKeys(
				new GradientColorKey[]
				{
					new GradientColorKey(core, 0f),
					new GradientColorKey(primary, 0.45f),
					new GradientColorKey(primary * 0.55f, 1f)
				},
				new GradientAlphaKey[]
				{
					new GradientAlphaKey(0.92f, 0f),
					new GradientAlphaKey(0.48f, 0.45f),
					new GradientAlphaKey(0f, 1f)
				}
			);
			tr.colorGradient = g;

			return root;
		}

		private static Material npcFlakMetalMat;
		private static Material npcFlakGlowMat;

		/// <summary>
		/// Regular NPC Mob projectile: gritty dark-gunmetal iron flak slug + burnt-orange exhaust cap + tiny spark trail.
		/// Visually 100% distinct from BOTH Player's cold cyan kinetic tracers AND Boss's crimson-rimmed elemental orbs!
		/// </summary>
		private GameObject BuildNpcFlakShell()
		{
			GameObject root = new GameObject("NpcFlakShell");

			if (npcFlakMetalMat == null)
			{
				Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
				npcFlakMetalMat = new Material(lit);
				if (npcFlakMetalMat.HasProperty("_BaseColor")) npcFlakMetalMat.SetColor("_BaseColor", new Color(0.18f, 0.16f, 0.17f, 1f));
				if (npcFlakMetalMat.HasProperty("_Metallic")) npcFlakMetalMat.SetFloat("_Metallic", 0.85f);
				if (npcFlakMetalMat.HasProperty("_Smoothness")) npcFlakMetalMat.SetFloat("_Smoothness", 0.55f);
			}
			if (npcFlakGlowMat == null)
			{
				Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
				npcFlakGlowMat = new Material(unlit);
				Color hotOrange = new Color(1.00f, 0.36f, 0.06f, 1f);
				if (npcFlakGlowMat.HasProperty("_BaseColor")) npcFlakGlowMat.SetColor("_BaseColor", hotOrange);
				if (npcFlakGlowMat.HasProperty("_Color")) npcFlakGlowMat.SetColor("_Color", hotOrange);
			}

			// Dark metallic iron warhead body
			GameObject slug = GameObject.CreatePrimitive(PrimitiveType.Capsule);
			slug.name = "IronBody";
			UnityEngine.Object.Destroy(slug.GetComponent<Collider>());
			slug.transform.SetParent(root.transform, false);
			slug.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
			slug.transform.localScale = new Vector3(0.22f, 0.28f, 0.22f);
			Renderer sr = slug.GetComponent<Renderer>();
			sr.sharedMaterial = npcFlakMetalMat;
			sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

			// Hot burnt-orange rear thruster cap
			GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			cap.name = "FlakGlowCap";
			UnityEngine.Object.Destroy(cap.GetComponent<Collider>());
			cap.transform.SetParent(root.transform, false);
			cap.transform.localPosition = new Vector3(0f, 0f, -0.22f);
			cap.transform.localScale = Vector3.one * 0.20f;
			Renderer cr = cap.GetComponent<Renderer>();
			cr.sharedMaterial = npcFlakGlowMat;
			cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

			// Short gritty spark trail (NOT a long Boss comet!)
			if (hostileTrailMat == null)
			{
				Shader tSh = Shader.Find("NightShift/VfxParticleAdditive") ?? Resources.Load<Shader>("VfxParticleAdditive") ?? Shader.Find("Sprites/Default");
				hostileTrailMat = new Material(tSh);
				hostileTrailMat.SetColor("_TintColor", Color.white);
			}
			TrailRenderer tr = root.AddComponent<TrailRenderer>();
			tr.time = 0.065f;
			tr.minVertexDistance = 0.08f;
			tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			tr.receiveShadows = false;
			tr.sharedMaterial = hostileTrailMat;
			tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.14f), new Keyframe(1f, 0.01f));
			Gradient g = new Gradient();
			g.SetKeys(
				new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.42f, 0.08f), 0f), new GradientColorKey(new Color(0.5f, 0.12f, 0.04f), 1f) },
				new GradientAlphaKey[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) }
			);
			tr.colorGradient = g;

			return root;
		}

		private static readonly Dictionary<int, Material> hostileOrbOuterMats = new Dictionary<int, Material>();
		private static readonly Dictionary<int, Material> hostileOrbCoreMats = new Dictionary<int, Material>();
		private static Material hostileTrailMat;

		private static Material bossRimMat;

		private GameObject BuildHostileEnergyOrb()
		{
			BossStageProfile prof = game != null
				? game.CurrentBossProfile
				: new BossStageProfile(0, DemoGame.Danger, new Color(1f, 0.24f, 0.06f), new Color(1f, 0.96f, 0.85f), DemoGame.Danger, "", "", "", 2, false, false, false);

			GameObject root = new GameObject("BossDangerOrb");

			// 0. High-contrast dark-crimson danger outline shell (makes Boss bullets POP sharply off sunlit brown dirt!)
			if (bossRimMat == null)
			{
				Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
				bossRimMat = new Material(unlit);
				Color darkCrimson = new Color(0.32f, 0.03f, 0.06f, 1f);
				if (bossRimMat.HasProperty("_BaseColor")) bossRimMat.SetColor("_BaseColor", darkCrimson);
				if (bossRimMat.HasProperty("_Color")) bossRimMat.SetColor("_Color", darkCrimson);
			}
			GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			rim.name = "DangerContrastRim";
			UnityEngine.Object.Destroy(rim.GetComponent<Collider>());
			rim.transform.SetParent(root.transform, false);
			rim.transform.localScale = new Vector3(0.54f, 0.14f, 0.54f);
			rim.transform.localPosition = new Vector3(0f, -0.08f, 0f);
			Renderer rimR = rim.GetComponent<Renderer>();
			rimR.sharedMaterial = bossRimMat;
			rimR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			rimR.receiveShadows = false;

			int stageKey = game != null ? game.CurrentBossKit30.Stage : 1;
			// 1. Outer Fresnel plasma shell (BossSkillArt shader, animated energy veins)
			if (!hostileOrbOuterMats.TryGetValue(stageKey, out Material outerMat) || outerMat == null)
			{
				Shader sh = Shader.Find("NightShift/BossSkillArt") ?? Resources.Load<Shader>("BossSkillArt") ?? Shader.Find("Sprites/Default");
				outerMat = new Material(sh);
				outerMat.SetColor("_Color", prof.Primary);
				outerMat.SetColor("_CoreColor", prof.Core);
				outerMat.SetFloat("_Progress", 0.08f);
				outerMat.SetFloat("_Intensity", 2.2f);
				outerMat.SetFloat("_FresnelPow", 1.55f);
				outerMat.SetFloat("_ScrollSpeed", 7.0f);
				hostileOrbOuterMats[stageKey] = outerMat;
			}
			GameObject outer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			outer.name = "PlasmaShell";
			UnityEngine.Object.Destroy(outer.GetComponent<Collider>());
			outer.transform.SetParent(root.transform, false);
			outer.transform.localScale = new Vector3(0.52f, 0.52f, 0.58f);
			Renderer outerR = outer.GetComponent<Renderer>();
			outerR.sharedMaterial = outerMat;
			outerR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			outerR.receiveShadows = false;

			// 2. Vivid stage-tinted inner core (preserves Boss elemental hue!)
			if (!hostileOrbCoreMats.TryGetValue(stageKey, out Material coreMat) || coreMat == null)
			{
				Shader coreSh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
				coreMat = new Material(coreSh);
				Color brightCore = Color.Lerp(prof.Primary, prof.Core, 0.55f);
				if (coreMat.HasProperty("_BaseColor")) coreMat.SetColor("_BaseColor", brightCore);
				if (coreMat.HasProperty("_Color")) coreMat.SetColor("_Color", brightCore);
				hostileOrbCoreMats[stageKey] = coreMat;
			}
			GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			core.name = "PlasmaCore";
			UnityEngine.Object.Destroy(core.GetComponent<Collider>());
			core.transform.SetParent(root.transform, false);
			core.transform.localScale = new Vector3(0.24f, 0.24f, 0.28f);
			Renderer coreR = core.GetComponent<Renderer>();
			coreR.sharedMaterial = coreMat;
			coreR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			coreR.receiveShadows = false;

			// 3. Punchy short-tapered Boss danger ribbon (NO long pale sperm-tail!)
			if (hostileTrailMat == null)
			{
				Shader tSh = Shader.Find("NightShift/VfxParticleAdditive") ?? Resources.Load<Shader>("VfxParticleAdditive") ?? Shader.Find("Sprites/Default");
				hostileTrailMat = new Material(tSh);
				hostileTrailMat.SetColor("_TintColor", Color.white);
			}
			TrailRenderer tr = root.AddComponent<TrailRenderer>();
			tr.time = 0.13f;
			tr.minVertexDistance = 0.08f;
			tr.numCapVertices = 3;
			tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			tr.receiveShadows = false;
			tr.sharedMaterial = hostileTrailMat;
			tr.widthCurve = new AnimationCurve(
				new Keyframe(0f, 0.36f),
				new Keyframe(0.45f, 0.14f),
				new Keyframe(1f, 0.01f)
			);
			Gradient g = new Gradient();
			g.SetKeys(
				new GradientColorKey[]
				{
					new GradientColorKey(prof.Primary, 0f),
					new GradientColorKey(new Color(0.85f, 0.08f, 0.16f), 0.55f),
					new GradientColorKey(new Color(0.28f, 0.02f, 0.06f), 1f)
				},
				new GradientAlphaKey[]
				{
					new GradientAlphaKey(0.95f, 0f),
					new GradientAlphaKey(0.60f, 0.45f),
					new GradientAlphaKey(0f, 1f)
				}
			);
			tr.colorGradient = g;

			return root;
		}

		private void Update()
		{
			if (game == null || !game.Playing)
			{
				return;
			}
			float dt = Time.deltaTime;
			if (exploded)
			{
				secondaryTimer -= dt;
				if (secondaryTimer <= 0f)
				{
					Blast(profile.Damage * profile.SecondaryExplosionMultiplier, first: false);
					UnityEngine.Object.Destroy(base.gameObject);
				}
				return;
			}
			age += dt;
			if (age > 9f)
			{
				UnityEngine.Object.Destroy(base.gameObject);
				return;
			}
			if (grenade)
			{
				UpdateGrenade(dt);
				return;
			}
			bool saw = !hostile && profile.Module == ModuleKind.Saw;
			if (saw)
			{
				visual.Rotate(0f, 1100f * dt, 0f, Space.Self);
			}
			Vector3 old = base.transform.position;
			bool stop = false;
			bool turnBack = false;
			PressureTank struckTank = null;
			if (orbiting)
			{
				orbitAngle += dt * 360f;
				base.transform.position = game.PlayerCenter + new Vector3(Mathf.Cos(orbitAngle * (MathF.PI / 180f)), 0f, Mathf.Sin(orbitAngle * (MathF.PI / 180f))) * 1.8f;
				if (age >= 1f)
				{
					orbiting = false;
					direction = releaseDirection;
					initial = base.transform.position;
					travelled = 0f;
				}
			}
			else
			{
				if (returning)
				{
					direction = (game.PlayerCenter - base.transform.position).normalized;
					if (Vector3.Distance(game.PlayerCenter, base.transform.position) < 0.7f)
					{
						UnityEngine.Object.Destroy(base.gameObject);
						return;
					}
				}
				float step = profile.ProjectileSpeed * dt;
				if (!returning)
				{
					step = Mathf.Min(step, Mathf.Max(0f, profile.Range - travelled));
				}
				if (Physics.Raycast(old, direction, out var wall, step, -1, QueryTriggerInteraction.Ignore))
				{
					wall.collider.TryGetComponent(out struckTank);
					base.transform.position = wall.point;
					travelled += wall.distance;
					DemoEffects.Impact(wall.point, wall.normal, DemoGame.Yellow, 0.45f);
                    if(game.RunWorld.TryGetComponent<ShearFX>(out var polish))polish.Hit(wall.point,false);
					if (saw && bounces > 0 && !returning)
					{
						direction = Vector3.Reflect(direction, wall.normal);
						direction.y = 0f;
						direction.Normalize();
						bounces--;
						base.transform.position = wall.point + direction * 0.08f;
					}
					else if (saw && profile.SawReturn && !returning)
					{
						turnBack = true;
					}
					else
					{
						stop = true;
					}
				}
				else
				{
					base.transform.position += direction * step;
					travelled += step;
				}
				if (travelled >= profile.Range - 0.0001f && !returning)
				{
					if (saw && profile.SawReturn)
					{
						turnBack = true;
					}
					else
					{
						stop = true;
					}
				}
			}
			if (hostile)
			{
				if (DemoGame.SegmentDistance(game.PlayerCenter, old, base.transform.position) < 0.48f + profile.Radius)
				{
					game.DamagePlayer(profile.Damage, old, string.IsNullOrEmpty(profile.SourceName) ? "巡逻机火力" : profile.SourceName);
					DemoEffects.Impact(base.transform.position, -direction, DemoGame.Danger, 0.5f);
					stop = true;
				}
				if (stop)
				{
					struckTank?.Arm();
					UnityEngine.Object.Destroy(base.gameObject);
				}
				return;
			}
			foreach (DemoEnemy enemy in game.Enemies)
			{
				if (!(enemy == null) && !enemy.Body.IsDead && !hit.Contains(enemy) && !(DemoGame.SegmentDistance(enemy.Center, old, base.transform.position) > enemy.HitRadius + profile.Radius))
				{
					hit.Add(enemy);
					game.Hit(enemy, profile.Damage, profile.Module, profile.WeaponRank);
					if (!saw)
					{
						UnityEngine.Object.Destroy(base.gameObject);
						return;
					}
				}
			}
			struckTank?.Arm();
			if (turnBack)
			{
				BeginReturn();
			}
			else if (stop)
			{
				UnityEngine.Object.Destroy(base.gameObject);
			}
		}

		private void BeginReturn()
		{
			returning = true;
			hit.Clear();
			travelled = 0f;
		}

		private void UpdateGrenade(float dt)
		{
			visual.Rotate(140f * dt, 250f * dt, 80f * dt);
			if (!landed)
			{
				Vector3 previous = base.transform.position;
				float t = Mathf.Clamp01(age / travelTime);
				base.transform.position = Vector3.Lerp(initial, target, t) + Vector3.up * Mathf.Sin(t * MathF.PI) * 2f;
				if (Physics.Linecast(previous, base.transform.position, out var wall, -1, QueryTriggerInteraction.Ignore))
				{
					base.transform.position = wall.point - (base.transform.position - previous).normalized * 0.1f;
					landed = true;
				}
				if (!hostile && profile.GrenadeSticky)
				{
					FindAttachment();
				}
				if (t >= 1f)
				{
					landed = true;
				}
				return;
			}
			if (!hostile && profile.GrenadeSticky && attached == null)
			{
				FindAttachment();
			}
			if (attached != null && !attached.Body.IsDead)
			{
				base.transform.position = attached.Center;
			}
			if (landingWarning != null && (base.transform.position - warningPoint).sqrMagnitude > 0.25f)
			{
				warningPoint = base.transform.position;
				landingWarning.Circle(warningPoint, profile.Radius);
			}
			countdown -= dt;
			float pulse = 1f + 0.25f * Mathf.Sin(countdown * 35f);
			visual.localScale = Vector3.one * 0.25f * pulse;
			if (!(countdown > 0f))
			{
				Blast(profile.Damage, first: true);
				if (profile.GrenadeDouble && !hostile)
				{
					exploded = true;
					secondaryTimer = profile.SecondaryExplosionDelay;
					visual.gameObject.SetActive(value: false);
				}
				else
				{
					UnityEngine.Object.Destroy(base.gameObject);
				}
			}
		}

		private void FindAttachment()
		{
			foreach (DemoEnemy enemy in game.Enemies)
			{
				if (!(enemy == null) && !enemy.Body.IsDead && !(Vector3.Distance(base.transform.position, enemy.Center) > enemy.HitRadius + 0.45f))
				{
					attached = enemy;
					landed = true;
					base.transform.position = enemy.Center;
					DemoEffects.Beam(base.transform.position + Vector3.up * 0.4f, enemy.Center, DemoGame.Energy, 0.15f);
					break;
				}
			}
		}

		private void Blast(float damage, bool first)
		{
			Vector3 center = base.transform.position;
			center.y = 0.8f;
			game.ArmYardPressure(center, profile.Radius);
			if (landingWarning != null)
			{
				landingWarning.Hide();
			}
			DemoEffects.Explosion(center, profile.Radius, hostile ? DemoGame.Danger : DemoGame.Yellow);
			if (first && !hostile && profile.WeaponRank == WorkshopProgress.MaxRank)
				DemoEffects.PressStrike(center, profile.Radius, false);
			game.Sound.Play("explode", 0.65f);
			if (hostile)
			{
				if (Vector3.Distance(center, game.PlayerCenter) <= profile.Radius && !Physics.Linecast(center, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore))
				{
					game.DamagePlayer(damage, center, string.IsNullOrEmpty(profile.SourceName) ? "装载机 · 延时榴弹" : profile.SourceName);
				}
				return;
			}
			foreach (DemoEnemy enemy in game.Enemies)
			{
				if (enemy != null && !enemy.Body.IsDead && Vector3.Distance(center, enemy.Center) <= profile.Radius + 0.3f && !Physics.Linecast(center, enemy.Center, -1, QueryTriggerInteraction.Ignore))
				{
					game.Hit(enemy, damage, profile.Module, profile.WeaponRank);
				}
			}
			if (first && profile.FragmentCount > 0)
			{
				for (int i = 0; i < profile.FragmentCount; i++)
				{
					AttackProfile fragment = new AttackProfile
					{
						Module = ModuleKind.Grenade,
						Damage = profile.FragmentDamage,
						Range = 5f,
						ProjectileSpeed = 18f,
						Radius = 0.08f
					};
					Shoot(game, center, Quaternion.Euler(0f, (float)i * 360f / (float)profile.FragmentCount, 0f) * Vector3.forward, fragment, hostile: false);
				}
			}
		}

		private void OnDestroy()
		{
			if (landingWarning != null && landingWarning.Root != null)
			{
				UnityEngine.Object.Destroy(landingWarning.Root.gameObject);
			}
		}
	}
}
