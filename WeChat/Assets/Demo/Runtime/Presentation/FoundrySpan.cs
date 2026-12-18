using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    internal sealed class FoundrySpan
    {
        const int RopeSides = 8;
        static readonly int TintId = Shader.PropertyToID("_Tint");
        readonly FoundryFxSurface surface;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector3[] direct = new Vector3[9];
        readonly List<Vector3> vertices = new List<Vector3>(96);
        readonly List<Vector3> normals = new List<Vector3>(96);
        readonly List<Vector2> uv = new List<Vector2>(96);
        readonly List<int> triangles = new List<int>(480);
        readonly bool braided;
        Color lastTint;
        Vector3 lastStart, lastEnd;
        float lastWidth, lastSag;

        internal Transform Root => surface.transform;
        internal bool Visible => surface.gameObject.activeSelf;

        internal FoundrySpan(Transform parent, string name, bool braided = false)
        {
            this.braided = braided;
            surface = FoundryFxSurface.Create(parent, name, braided ? DemoEffects.CableMaterial : DemoEffects.PressureStrip);
            Hide();
        }

        internal void Hide() => surface.gameObject.SetActive(false);

        internal void Show(Vector3 start, Vector3 end, float width, Color tint, float sag = 0)
        {
            if (Visible && lastStart == start && lastEnd == end && lastWidth == width && lastSag == sag)
            {
                Colorize(tint);
                return;
            }
            lastStart = start;
            lastEnd = end;
            lastWidth = width;
            lastSag = sag;
            for (int i = 0; i < direct.Length; i++)
            {
                float t = i / (float)(direct.Length - 1);
                direct[i] = Vector3.Lerp(start, end, t) - Vector3.up * (4f * t * (1f - t) * sag);
            }
            Draw(direct, direct.Length, width, tint);
        }

        internal void Show(Vector3[] path, int count, float width, Color tint)
        {
            lastWidth = -1;
            Draw(path, count, width, tint);
        }

        internal void Colorize(Color tint)
        {
            if (lastTint == tint && Visible) return;
            lastTint = tint;
            block.SetColor(TintId, tint);
            surface.Renderer.SetPropertyBlock(block);
        }

        void Draw(Vector3[] path, int count, float width, Color tint)
        {
            if (count < 2 || width <= 0) { Hide(); return; }
            vertices.Clear();
            normals.Clear();
            uv.Clear();
            triangles.Clear();
            int stride = braided ? RopeSides + 1 : 4;
            float length = 0;
            for (int i = 0; i < count; i++)
            {
                int next = Mathf.Min(count - 1, i + 1);
                int previous = Mathf.Max(0, i - 1);
                Vector3 tangent = (path[next] - path[previous]).normalized;
                if (tangent.sqrMagnitude < .5f) tangent = Vector3.forward;
                Vector3 side = Vector3.Cross(tangent, Vector3.up);
                if (side.sqrMagnitude < .001f) side = Vector3.Cross(tangent, Vector3.right);
                side.Normalize();
                Vector3 crown = Vector3.Cross(side, tangent);
                float along = i / (float)(count - 1);
                if (i > 0) length += Vector3.Distance(path[i], path[i - 1]);

                Vector3 center = path[i];
                if (braided)
                {
                    for (int j = 0; j <= RopeSides; j++)
                    {
                        float angle = j * (2 * Mathf.PI / RopeSides);
                        Vector3 normal = side * Mathf.Cos(angle) + crown * Mathf.Sin(angle);
                        Vertex(center, normal, width * .5f, length, j / (float)RopeSides);
                    }
                }
                else
                {
                    float swell = (.68f + .32f * Mathf.Sin(along * Mathf.PI)) * width * .5f;
                    Vertex(center, -side, swell, along, 0);
                    Vertex(center, side, swell, along, 1);
                    Vertex(center, -crown, swell, along, 0);
                    Vertex(center, crown, swell, along, 1);
                }

                if (i == 0) continue;
                int row = (i - 1) * stride;
                if (braided)
                {
                    for (int j = 0; j < RopeSides; j++) Quad(row + j, stride);
                }
                else
                {
                    Quad(row, stride);
                    Quad(row + 2, stride);
                }
            }

            surface.Mesh.Clear();
            surface.Mesh.SetVertices(vertices);
            surface.Mesh.SetNormals(normals);
            surface.Mesh.SetUVs(0, uv);
            surface.Mesh.SetTriangles(triangles, 0);
            Colorize(tint);
            surface.gameObject.SetActive(true);
        }

        void Vertex(Vector3 center, Vector3 normal, float radius, float u, float v)
        {
            vertices.Add(Root.InverseTransformPoint(center + normal * radius));
            normals.Add(Root.InverseTransformDirection(normal));
            uv.Add(new Vector2(u, v));
        }

        void Quad(int edge, int stride)
        {
            triangles.Add(edge);
            triangles.Add(edge + 1);
            triangles.Add(edge + stride);
            triangles.Add(edge + 1);
            triangles.Add(edge + stride + 1);
            triangles.Add(edge + stride);
        }
    }

    internal sealed class FoundryWake : MonoBehaviour
    {
        Color tint;
        Vector3 previous;
        float spacing, size, lifetime, carry;
        bool tracking;
        internal bool emitting;

        internal static FoundryWake Attach(GameObject target, Color color, float width, float seconds)
        {
            var wake = target.AddComponent<FoundryWake>();
            wake.tint = color;
            wake.size = Mathf.Max(.1f, width);
            wake.spacing = Mathf.Max(.21f, width * .85f);
            wake.lifetime = seconds;
            return wake;
        }

        void LateUpdate()
        {
            Vector3 now = transform.position;
            float distance = Vector3.Distance(previous, now);
            if (tracking && emitting && Time.deltaTime > 0 && distance > .001f && distance < 3.8f)
            {
                Vector3 forward = (now - previous) / distance;
                float next = spacing - carry;
                for (int i = 0; i < 4 && next <= distance; i++, next += spacing)
                    DemoEffects.Wake(previous + next * forward, forward, tint, size, lifetime);
                carry = Mathf.Repeat(distance + carry, spacing);
            }
            else carry = 0;
            previous = now;
            tracking = emitting;
        }

        void OnDisable() { tracking = false; carry = 0; }
    }
}
