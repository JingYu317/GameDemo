using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
	internal sealed class FlywheelRim : MonoBehaviour
	{
		private Mesh mesh;

		private Material steel;

		internal static FlywheelRim Attach(Transform disc)
		{
			FlywheelRim rim = new GameObject("Cutting wake").AddComponent<FlywheelRim>();
			rim.transform.SetParent(disc, worldPositionStays: false);
			List<Vector3> vertices = new List<Vector3>();
			List<Vector2> uv = new List<Vector2>();
			List<int> triangles = new List<int>();
			AddStrip(vertices, uv, triangles, 12f, 143f, 0.46f, 0.16f);
			AddStrip(vertices, uv, triangles, 180f, 87f, 0.49f, 0.13f);
			AddStrip(vertices, uv, triangles, 292f, 43f, 0.47f, 0.095f);
			rim.mesh = new Mesh
			{
				name = "Three trailing cutting lips"
			};
			rim.mesh.SetVertices(vertices);
			rim.mesh.SetUVs(0, uv);
			rim.mesh.SetTriangles(triangles, 0);
			rim.gameObject.AddComponent<MeshFilter>().sharedMesh = rim.mesh;
			rim.steel = new Material(Resources.Load<Shader>("FlywheelRim"));
			MeshRenderer meshRenderer = rim.gameObject.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterial = rim.steel;
			meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
			meshRenderer.receiveShadows = false;
			return rim;
		}

		private static void AddStrip(List<Vector3> vertices, List<Vector2> uv, List<int> triangles, float angle, float length, float radius, float width)
		{
			int first = vertices.Count;
			for (int i = 0; i <= 24; i++)
			{
				float t = (float)i / 24f;
				float theta = (angle - length * t) * (MathF.PI / 180f);
				Vector3 ray = new Vector3(Mathf.Sin(theta), 0f, Mathf.Cos(theta));
				float outer = radius + (0.034f + width * Mathf.Sin(Mathf.Pow(t, 0.58f) * MathF.PI)) * (1f - t);
				vertices.Add(ray * (radius - 0.057f * (1f - t)) + Vector3.up * 0.049f);
				vertices.Add(ray * outer + Vector3.up * 0.052f);
				uv.Add(new Vector2(t, 0f));
				uv.Add(new Vector2(t, 1f));
				if (i != 0)
				{
					int j = first + 2 * i;
					triangles.Add(j - 2);
					triangles.Add(j);
					triangles.Add(j - 1);
					triangles.Add(j - 1);
					triangles.Add(j);
					triangles.Add(j + 1);
				}
			}
		}

		internal void Reverse()
		{
			steel.SetFloat("_Return", 1f);
		}

		private void OnDestroy()
		{
			if (mesh != null)
			{
				UnityEngine.Object.Destroy(mesh);
			}
			if (steel != null)
			{
				UnityEngine.Object.Destroy(steel);
			}
		}
	}
}
