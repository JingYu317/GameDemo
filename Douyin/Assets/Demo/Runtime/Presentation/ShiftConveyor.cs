using UnityEngine;

namespace NightShift
{
	internal sealed class ShiftConveyor
	{
		private readonly Vector3 center;

		private readonly Transform[] arrows = new Transform[4];

		private float position;

		private float speed;

		internal ShiftConveyor(Transform parent, float x, float z)
		{
			center = ShiftWorld.At(x, z);
			Transform belt = ShiftWorld.Node(parent, "PoweredConveyor", center);
			DemoVisualFactory.CreateConveyorBed(belt);
			for (int i = 0; i < arrows.Length; i++)
			{
				arrows[i] = ShiftWorld.Node(belt, "BeltDirection", ShiftWorld.At(0f, (float)(i * 3) - 4.5f) + Vector3.up * 0.15f);
				ShiftWorld.Arrow(arrows[i], Vector3.zero, DemoGame.Yellow, 0.53f);
			}
		}

		internal void Run(float velocity)
		{
			if (!Mathf.Approximately(velocity, speed))
			{
				speed = velocity;
				Transform[] array = arrows;
				for (int i = 0; i < array.Length; i++)
				{
					array[i].localRotation = Quaternion.Euler(0f, (speed < 0f) ? 180 : 0, 0f);
				}
			}
		}

		internal void Tick(float dt)
		{
			if (speed != 0f)
			{
				position = Mathf.Repeat(position + speed * dt, 12f);
				for (int i = 0; i < arrows.Length; i++)
				{
					arrows[i].localPosition = new Vector3(0f, 0.15f, Mathf.Repeat((float)(i * 3) + position, 12f) - 6f);
				}
			}
		}

		internal Vector3 Drift(Vector3 p)
		{
			if (!(Mathf.Abs(p.x - center.x) < 1.53f) || !(Mathf.Abs(p.z - center.z) < 5.95f))
			{
				return Vector3.zero;
			}
			return Vector3.forward * speed;
		}
	}
}
