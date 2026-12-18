using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
	internal sealed class FlywheelCut : MonoBehaviour
	{
		private const float Reach = 9f;

		private const float Radius = 1.03f;

		private readonly HashSet<DemoEnemy> contacts = new HashSet<DemoEnemy>();

		private DemoGame game;

		private Transform rotor;

		private FlywheelRim rim;

		private Vector3 direction;

		private float dealt;

		private float distance;

		private float age;

		private bool returning;

		internal static void Launch(DemoGame game, Vector3 muzzle, Vector3 direction, float damage)
		{
			GameObject root = new GameObject("Returning flywheel");
			root.transform.SetParent(game.RunWorld, worldPositionStays: false);
			root.transform.position = muzzle;
			FlywheelCut cut = root.AddComponent<FlywheelCut>();
			cut.game = game;
			cut.direction = direction;
			cut.dealt = damage;
			cut.rotor = DemoVisualFactory.CreateSawDisc().transform;
			cut.rotor.SetParent(root.transform, worldPositionStays: false);
			cut.rotor.localScale = Vector3.one * 2.34f;
			cut.rotor.localRotation = Quaternion.Euler(13f, 0f, -9f);
			cut.rim = FlywheelRim.Attach(cut.rotor);
			for (int i = 0; i < 3; i++)
			{
				GameObject obj = new GameObject("Hot cutting edge");
				obj.transform.SetParent(cut.rotor, worldPositionStays: false);
				obj.transform.localPosition = Quaternion.AngleAxis((float)(i * 120), Vector3.up) * new Vector3(0.49f, 0.042f, 0f);
				ForkliftRig.Trail(obj, (i == 0) ? Color.white : DemoGame.Energy, (i == 0) ? 0.23f : 0.16f, 0.17f).emitting = true;
			}
			ForkliftRig.Trail(root, DemoGame.Yellow, 0.23f, 0.12f).emitting = true;
		}

		private void Update()
		{
			if (!game.Playing)
			{
				return;
			}
			float dt = Time.deltaTime;
			age += dt;
			Vector3 start = base.transform.position;
			Vector3 target = game.PlayerCenter + Vector3.up * 0.12f;
			if (age > 1.85f || (returning && Vector3.Distance(target, start) < 0.48f))
			{
				Object.Destroy(base.gameObject);
				return;
			}
			Vector3 forward = (returning ? (target - start).normalized : direction);
			float step = Mathf.Min((float)(returning ? 19 : 17) * dt, returning ? Vector3.Distance(start, target) : (9f - distance));
			RaycastHit hit;
			bool blocked = Physics.SphereCast(start, 0.38f, forward, out hit, step, -1, QueryTriggerInteraction.Ignore);
			if (blocked)
			{
				step = Mathf.Max(0f, hit.distance - 0.04f);
			}
			Vector3 end = start + forward * step;
			CutThrough(start, end);
			base.transform.position = end;
			rotor.Rotate(0f, (float)(returning ? (-1400) : 1150) * dt, 0f, Space.Self);
			if (!returning)
			{
				distance += step;
			}
			if (blocked)
			{
				DemoEffects.Impact(hit.point, hit.normal, DemoGame.Yellow, 1.2f);
				if (hit.collider.TryGetComponent(out PressureTank tank)) tank.Arm();
			}
			if (returning && blocked)
			{
				Object.Destroy(base.gameObject);
			}
			else if (!returning && (blocked || distance >= 8.98f))
			{
				contacts.Clear();
				returning = true;
				rim.Reverse();
				DemoEffects.Vent(end, -forward);
			}
		}

		private void CutThrough(Vector3 a, Vector3 b)
		{
			Vector3 segment = b - a;
			foreach (DemoEnemy enemy in game.Enemies)
			{
				if (!(enemy == null) && !enemy.Body.IsDead && !contacts.Contains(enemy))
				{
					float t = Mathf.Clamp01(Vector3.Dot(enemy.Center - a, segment) / Mathf.Max(1E-05f, segment.sqrMagnitude));
					Vector3 nearest = a + t * segment;
					if (!(Vector3.Distance(nearest, enemy.Center) > 1.03f + enemy.HitRadius) && !Physics.Linecast(nearest, enemy.Center, -1, QueryTriggerInteraction.Ignore))
					{
						contacts.Add(enemy);
						game.HitFrom(enemy, dealt, ModuleKind.Saw, enemy.Center - segment.normalized * 2f);
						game.RecordFlywheelHit();
						Vector3 tangent = Vector3.Cross(Vector3.up, segment.normalized);
						DemoEffects.Impact(nearest, tangent, returning ? DemoGame.Energy : DemoGame.Yellow, 1.35f);
						DemoEffects.Beam(nearest - tangent * 0.69f, nearest + tangent * 0.96f + Vector3.up * 0.16f, Color.white, 0.095f);
					}
				}
			}
		}
	}
}
