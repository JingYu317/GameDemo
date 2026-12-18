using UnityEngine;

namespace NightShift
{
	internal sealed class FreightRig
	{
		internal Transform Cart;

		internal Transform Load;

		internal Transform Hook;

		internal Transform Cable;

		internal Transform Marker;

		internal readonly Transform[] Wheels = new Transform[4];

		internal readonly Transform[] Levers = new Transform[2];

		internal readonly Transform[] Gates = new Transform[2];

		internal Light FurnaceLight;

		internal Transform TowWire;

		private float furnacePower = 4f;

		internal void DrawCable(Vector3 socket)
		{
			Vector3 car = Cart.position + Vector3.up * 0.84f;
			Vector3 delta = socket - car;
			if (delta.sqrMagnitude < 0.01f)
			{
				ReleaseCable();
				return;
			}
			TowWire.gameObject.SetActive(value: true);
			TowWire.position = (car + socket) * 0.5f;
			TowWire.rotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
			TowWire.localScale = new Vector3(0.09f, delta.magnitude * 0.5f, 0.09f);
		}

		internal void ReleaseCable()
		{
			TowWire.gameObject.SetActive(value: false);
		}

		internal void WarnDischarge()
		{
			Vector3 center = FurnaceRun.Bend(hot: true) + Vector3.up * 0.15f;
			DemoEffects.Beam(FurnaceLight.transform.position, center, DemoGame.Yellow, 0.32f);
			furnacePower = 14f;
		}

		internal void Roll(Vector3 to, Vector3 direction, float distance)
		{
			Cart.position = to;
			if (direction.sqrMagnitude > 0.01f)
			{
				Cart.rotation = Quaternion.LookRotation(direction);
			}
			Transform[] wheels = Wheels;
			for (int i = 0; i < wheels.Length; i++)
			{
				wheels[i].Rotate(Vector3.right, distance * 181f, Space.Self);
			}
		}

		internal void ThrowPoints(bool hot)
		{
			Levers[hot ? 1 : 0].localRotation = Quaternion.Euler(52f, 0f, 0f);
		}

		internal void OpenGate(bool hot)
		{
			Gates[hot ? 1 : 0].localRotation = Quaternion.Euler(0f, 0f, 84f);
		}

		internal void ArmFurnace()
		{
			furnacePower = 10f;
		}

		internal void Discharge()
		{
			furnacePower = 6f;
			DemoEffects.Hammer(FurnaceRun.Bend(hot: true) + Vector3.up * 0.17f);
			DemoEffects.Beam(FurnaceLight.transform.position, FurnaceRun.Bend(hot: true) + Vector3.up * 2.4f, DemoGame.Energy, 0.31f);
		}

		internal void Signal(Vector3 player, Vector3 target, FurnacePhase phase, bool boosted)
		{
			FurnaceLight.intensity = furnacePower + 0.57f * Mathf.Sin(Time.time * 4.7f);
			Vector3 to = target - player;
			bool show = to.magnitude > 2f;
			Marker.gameObject.SetActive(show);
			if (show)
			{
				Marker.position = player + to.normalized * 1.9f + Vector3.up * 0.22f;
				Marker.rotation = Quaternion.LookRotation(to.normalized);
			}
			if (phase == FurnacePhase.Departing || phase == FurnacePhase.Hauling)
			{
				Load.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * (float)(boosted ? 19 : 9)) * (boosted ? 3.8f : 1.2f));
			}
		}

		internal void Unload(float t)
		{
			Marker.gameObject.SetActive(value: false);
			float lower = Mathf.SmoothStep(0f, 1f, t / 0.38f);
			float raise = Mathf.SmoothStep(0f, 1f, (t - 0.38f) / 0.62f);
			float height = 4.8f - 2.86f * lower + 2.45f * raise;
			Hook.localPosition = Vector3.up * height;
			Cable.localScale = new Vector3(0.055f, 5.12f - height, 0.055f);
			Cable.localPosition = Vector3.up * ((5.12f + height) * 0.5f);
			Load.localPosition = Vector3.up * (0.95f + 2.45f * raise);
		}
	}
}
