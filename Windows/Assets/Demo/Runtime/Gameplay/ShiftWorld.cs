using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
	internal static class ShiftWorld
	{
		internal static readonly Color Steel = new Color32(69, 84, 88, byte.MaxValue);

		internal static readonly Color Rubber = new Color32(32, 43, 46, byte.MaxValue);

		internal static readonly Color Ivory = new Color32(238, 234, 214, byte.MaxValue);

		private static readonly Dictionary<Color32, Material> paints = new Dictionary<Color32, Material>();

		internal static Vector3 At(float x, float z)
		{
			return new Vector3(x, 0f, z);
		}

		internal static Transform Node(Transform parent, string name, Vector3 local)
		{
			Transform transform = new GameObject(name).transform;
			transform.SetParent(parent, worldPositionStays: false);
			transform.localPosition = local;
			return transform;
		}

		internal static Transform Part(Transform parent, string name, PrimitiveType shape, Vector3 local, Vector3 size, Color color, bool lamp = false)
		{
			GameObject gameObject = GameObject.CreatePrimitive(shape);
			gameObject.name = name;
			Collider component = gameObject.GetComponent<Collider>();
			component.enabled = false;
			Object.Destroy(component);
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			gameObject.transform.localPosition = local;
			gameObject.transform.localScale = size;
			gameObject.GetComponent<Renderer>().sharedMaterial = (lamp ? DemoGeometry.Material(color) : Paint(color));
			return gameObject.transform;
		}

		internal static Transform Block(Transform parent, string name, Vector3 local, Vector3 size, Color color, bool lamp = false)
		{
			return Part(parent, name, PrimitiveType.Cube, local, size, color, lamp);
		}

		internal static Material Paint(Color color)
		{
			Color32 key = color;
			if (paints.TryGetValue(key, out var material) && material != null)
			{
				return material;
			}
			Shader shader = Shader.Find("Universal Render Pipeline/Lit");
			if (shader == null)
			{
				return DemoGeometry.Material(color);
			}
			material = new Material(shader)
			{
				name = "EquipmentPaint_" + key,
				enableInstancing = true
			};
			material.SetColor("_BaseColor", color);
			material.SetFloat("_Metallic", 0.32f);
			material.SetFloat("_Smoothness", 0.29f);
			paints[key] = material;
			return material;
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ClearPaints()
		{
			foreach (Material paint in paints.Values)
			{
				if (paint != null)
				{
					Object.Destroy(paint);
				}
			}
			paints.Clear();
		}

		internal static Transform Shutter(Transform parent, string name, Vector3 basePoint, float width)
		{
			Transform shutter = Node(parent, name, basePoint);
			Block(shutter, "SlidingGuard", Vector3.up * 0.72f, new Vector3(width, 1.44f, 0.48f), Steel).gameObject.AddComponent<BoxCollider>();
			int bands = Mathf.Max(2, Mathf.RoundToInt(width / 1.25f));
			for (int i = 0; i < bands; i++)
			{
				float x = ((float)i + 0.5f) * width / (float)bands - width * 0.5f;
				Block(shutter, "HazardStripe", new Vector3(x, 0.95f, -0.249f), new Vector3(0.25f, 0.57f, 0.025f), DemoGame.Yellow).localRotation = Quaternion.Euler(0f, 0f, -28f);
			}
			Block(shutter, "LockSignal", new Vector3(0f, 1.45f, 0f), new Vector3(1.3f, 0.09f, 0.48f), DemoGame.Danger, lamp: true);
			return shutter;
		}

		internal static Transform Breaker(Transform parent)
		{
			Transform unit = Node(parent, "ThrowBreaker", Vector3.zero);
			Block(unit, "CastBase", Vector3.up * 0.15f, new Vector3(1.46f, 0.3f, 0.92f), Rubber);
			Block(unit, "YellowHousing", Vector3.up * 0.63f, new Vector3(1.18f, 0.78f, 0.68f), DemoGame.Yellow);
			for (int side = -1; side <= 1; side += 2)
			{
				Block(unit, "Hazard", new Vector3((float)side * 0.32f, 0.63f, -0.35f), new Vector3(0.15f, 0.63f, 0.035f), Rubber).localRotation = Quaternion.Euler(0f, 0f, -24f);
				for (int rib = 0; rib < 3; rib++)
				{
					Part(unit, "CeramicRib", PrimitiveType.Cylinder, new Vector3((float)side * 0.44f, 1.03f + 0.13f * (float)rib, 0f), new Vector3(0.32f, 0.045f, 0.32f), Ivory);
				}
			}
			Block(unit, "LiveLink", Vector3.up * 1.41f, new Vector3(1.14f, 0.15f, 0.23f), DemoGame.Yellow, lamp: true);
			Block(unit, "StatusLight", new Vector3(0f, 0.73f, -0.35f), new Vector3(0.24f, 0.18f, 0.05f), DemoGame.Energy, lamp: true);
			return unit;
		}

		internal static void Workstation(Transform parent, Vector3 point, int type)
		{
			Transform unit = Node(parent, "WorkOrderStation", point + new Vector3(1.1f, 0f, 0.9f));
			Block(unit, "Foot", new Vector3(0f, 0.08f, 0f), new Vector3(0.92f, 0.16f, 0.76f), Rubber);
			Block(unit, "Cabinet", new Vector3(0f, 0.46f, 0f), new Vector3(0.78f, 0.64f, 0.59f), Steel);
			if (type == 1)
			{
				Part(unit, "WinchDrum", PrimitiveType.Cylinder, new Vector3(0f, 0.86f, 0f), new Vector3(0.52f, 0.42f, 0.52f), DemoGame.Yellow).localRotation = Quaternion.Euler(0f, 0f, 90f);
				Block(unit, "DrumGuard", new Vector3(0f, 0.94f, -0.28f), new Vector3(0.92f, 0.13f, 0.09f), Rubber);
			}
			else
			{
				Block(unit, "ControlFace", new Vector3(0f, 0.85f, 0f), new Vector3(0.87f, 0.15f, 0.66f), Rubber).localRotation = Quaternion.Euler(-12f, 0f, 0f);
				Block(unit, "SwitchStrip", new Vector3(0f, 0.95f, 0.04f), new Vector3(0.5f, 0.035f, 0.18f), DemoGame.Yellow, lamp: true);
			}
		}

		internal static Transform Cargo(Transform parent, Vector3 point, bool coreCradle)
		{
			Transform rack = Node(parent, coreCradle ? "CoreCradle" : "SealedPartsBin", point);
			Block(rack, "LoadingFoot", Vector3.up * 0.11f, new Vector3(1.42f, 0.22f, 1.1f), Rubber);
			Block(rack, "Bed", Vector3.up * 0.26f, new Vector3(1.32f, 0.17f, 1.08f), Steel);
			if (!coreCradle)
			{
				Block(rack, "Bin", Vector3.up * 0.6f, new Vector3(1.22f, 0.57f, 0.94f), Steel);
			}
			for (int side = -1; side <= 1; side += 2)
			{
				Block(rack, "ForkGuide", new Vector3((float)side * 0.5f, coreCradle ? 0.4f : 0.59f, 0f), new Vector3(0.14f, coreCradle ? 0.22f : 0.66f, 1f), DemoGame.Yellow);
			}
			return rack;
		}

		internal static Transform Cable(Transform parent, Vector3 anchor, Vector3 socket)
		{
            var rope = new FoundrySpan(parent, "Dock restraint", true);
            rope.Show(anchor, socket, .092f, new Color32(168, 143, 86, 255), .25f);
            return rope.Root;
		}

		internal static void Arrow(Transform parent, Vector3 point, Color color, float size)
		{
			for (int i = -1; i <= 1; i += 2)
			{
				Block(parent, "Chevron", point + new Vector3((float)i * 0.27f, 0f, 0f) * size, new Vector3(0.16f, 0.045f, 0.83f) * size, color, lamp: true).localRotation = Quaternion.Euler(0f, -i * 42, 0f);
			}
		}

		internal static Transform BuildSupport(Transform player, SupportKind kind)
		{
			Transform support = Node(player, "Support_" + kind, Vector3.zero);
			switch (kind)
			{
			case SupportKind.Drone:
			{
				Part(support, "Airframe", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.58f, 0.3f, 0.66f), Steel);
				Block(support, "Sensor", new Vector3(0f, 0.04f, 0.3f), new Vector3(0.19f, 0.09f, 0.08f), DemoGame.Energy, lamp: true);
				for (int j = -1; j <= 1; j += 2)
				{
					Part(support, "Duct", PrimitiveType.Cylinder, new Vector3((float)j * 0.34f, 0.01f, -0.04f), new Vector3(0.34f, 0.07f, 0.34f), Rubber);
					Part(support, "Rotor", PrimitiveType.Cylinder, new Vector3((float)j * 0.34f, 0.09f, -0.04f), new Vector3(0.24f, 0.015f, 0.24f), DemoGame.Yellow);
				}
				break;
			}
			case SupportKind.Shield:
			{
				support.localPosition = new Vector3(-0.43f, 1.08f, -0.15f);
				Block(support, "EmitterYoke", Vector3.zero, new Vector3(0.24f, 0.49f, 0.53f), Steel);
				for (int k = -1; k <= 1; k += 2)
				{
					Block(support, "ShieldBus", new Vector3(-0.13f, (float)k * 0.13f, 0f), new Vector3(0.07f, 0.07f, 0.46f), DemoGame.Energy, lamp: true);
				}
				break;
			}
			default:
			{
				support.localPosition = new Vector3(-0.28f, 1.05f, -0.37f);
				Part(support, "CoolantTank", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.3f, 0.3f, 0.3f), Steel);
				for (int i = -1; i <= 1; i++)
				{
					Part(support, "RadiatorFin", PrimitiveType.Cylinder, Vector3.up * i * 0.15f, new Vector3(0.4f, 0.027f, 0.4f), (i == 0) ? DemoGame.Energy : Rubber, i == 0);
				}
				break;
			}
			}
			return support;
		}
	}
}
