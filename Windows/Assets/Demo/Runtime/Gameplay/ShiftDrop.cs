using UnityEngine;

namespace NightShift
{
	internal sealed class ShiftDrop
	{
		internal readonly ShiftDropKind Kind;

		internal readonly int Amount;

		internal readonly Transform Object;

		private readonly float phase;

		private float age;

		private Vector3 magneticDestination;

		private bool inMagneticLift;

		internal Vector3 Ground { get; private set; }

		internal ShiftDrop(Transform parent, Vector3 ground, ShiftDropKind kind, int amount)
		{
			ground.y = 0f;
			Kind = kind;
			Amount = amount;
			Ground = ground;
			phase = ground.x * 0.9f + ground.z;
			Object = ShiftWorld.Node(parent, "Drop_" + kind, ground + Vector3.up * 0.35f);
			switch (kind)
			{
			case ShiftDropKind.Parts:
			{
				ShiftWorld.Block(Object, "AlloyBracket", Vector3.zero, new Vector3(0.47f, 0.19f, 0.29f), ShiftWorld.Steel);
				for (int j = -1; j <= 1; j += 2)
				{
					ShiftWorld.Block(Object, "BracketEar", new Vector3((float)j * 0.21f, 0.09f, 0f), new Vector3(0.1f, 0.25f, 0.3f), DemoGame.Yellow, lamp: true);
				}
				break;
			}
			case ShiftDropKind.Battery:
			{
				ShiftWorld.Part(Object, "Cell", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.32f, 0.25f, 0.32f), DemoGame.Energy, lamp: true);
				for (int k = -1; k <= 1; k += 2)
				{
					ShiftWorld.Part(Object, "Cap", PrimitiveType.Cylinder, new Vector3(0f, (float)k * 0.24f, 0f), new Vector3(0.35f, 0.04f, 0.35f), ShiftWorld.Rubber);
				}
				break;
			}
			default:
			{
				ShiftWorld.Block(Object, "ReactorGlass", Vector3.zero, Vector3.one * 0.61f, DemoGame.Energy, lamp: true).localRotation = Quaternion.Euler(35f, 45f, 12f);
				for (int i = -1; i <= 1; i += 2)
				{
					ShiftWorld.Part(Object, "InductionCollar", PrimitiveType.Cylinder, Vector3.up * ((float)i * 0.42f), new Vector3(0.83f, 0.065f, 0.83f), DemoGame.Yellow);
				}
				break;
			}
			}
		}

		internal void Transfer(Vector3 destination)
		{
			inMagneticLift = true;
			magneticDestination = destination;
			DemoEffects.Beam(Ground + Vector3.up * 0.5f, destination + Vector3.up * 0.5f, DemoGame.Energy, 0.22f);
		}

		internal bool Tick(DemoGame game, float dt, Vector3 belt)
		{
			age += dt;
			if (inMagneticLift)
			{
				Ground = Vector3.MoveTowards(Ground, magneticDestination, dt * 9f);
				if ((Ground - magneticDestination).sqrMagnitude < 0.003f)
				{
					inMagneticLift = false;
				}
			}
			else
			{
				Ground += belt * dt;
			}
			Vector3 player = game.Player.position;
			if (Vector3.Distance(Ground, player) < 2.45f && age >= 0.25f && !Physics.Linecast(Ground + Vector3.up * 0.65f, game.PlayerCenter, -1, QueryTriggerInteraction.Ignore))
			{
				Object.position = Vector3.MoveTowards(Object.position, game.PlayerCenter, dt * 11f);
				if ((Object.position - game.PlayerCenter).sqrMagnitude < 0.22f)
				{
					return true;
				}
			}
			else
			{
				Object.position = Ground + Vector3.up * (0.39f + 0.08f * Mathf.Sin(phase + age * 3f));
			}
			Object.Rotate(0f, (float)((Kind == ShiftDropKind.Core) ? 76 : 45) * dt, 0f);
			return false;
		}
	}
}
