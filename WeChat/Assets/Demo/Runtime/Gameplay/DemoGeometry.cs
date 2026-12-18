using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
	internal static class DemoGeometry
	{
		private static readonly Dictionary<Color32, Material> materials = new Dictionary<Color32, Material>();

		public static Material Material(Color color)
		{
			Color32 key = color;
			if (materials.TryGetValue(key, out var result) && result != null)
			{
				return result;
			}
			Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
			if (shader == null)
			{
				shader = Shader.Find("Sprites/Default");
			}
			result = new Material(shader)
			{
				name = "DemoShared_" + key
			};
			result.color = color;
			if (result.HasProperty("_BaseColor"))
			{
				result.SetColor("_BaseColor", color);
			}
			materials[key] = result;
			return result;
		}

		public static GameObject Box(string name, Color color)
		{
			GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
			gameObject.name = name;
			Collider component = gameObject.GetComponent<Collider>();
			component.enabled = false;
			Object.Destroy(component);
			gameObject.GetComponent<Renderer>().sharedMaterial = Material(color);
			return gameObject;
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void Reset()
		{
			foreach (Material value in materials.Values)
			{
				if (value != null)
				{
					Object.Destroy(value);
				}
			}
			materials.Clear();
		}
	}
}
