using UnityEngine;

namespace NightShift
{
    internal sealed class GroundOutline
    {
        const int Steps = 48;
        internal readonly Transform Root;

        readonly FoundryFxSurface surface;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Vector3[] vertices = new Vector3[(Steps + 1) * 2];
        readonly Vector2[] uv = new Vector2[(Steps + 1) * 2];
        readonly int[] faces = new int[Steps * 3];
        Color tint;
        readonly float density;
        float previousRadius = -1;
        float previousArc;
        int previousShape = -1;

        internal GroundOutline(Transform parent, string name, Color color, float weight)
        {
            tint = color;
            density = Mathf.Clamp(.75f + weight * 2.4f, .75f, 1.2f);
            surface = FoundryFloor.Create(parent, name);
            Root = surface.transform;
            for (int i = 0; i <= Steps; i++)
            {
                uv[i * 2] = new Vector2(i / (float)Steps, 0);
                uv[i * 2 + 1] = new Vector2(i / (float)Steps, 1);
                if (i == Steps) break;
                faces[i * 3] = i * 2;
                faces[i * 3 + 1] = i * 2 + 3;
                faces[i * 3 + 2] = i * 2 + 1;
            }
            Hide();
        }

        internal void Charge02(ShearFX local,float progress){
            if(!Root.gameObject.activeSelf)return;
            surface.Renderer.sharedMaterial=local.Warning;
            block.SetVector("_Pulse",new Vector4(progress,previousShape==2?0:previousShape==1?3:4,0,1));
            surface.Renderer.SetPropertyBlock(block);
        }
        internal void Hide() => Root.gameObject.SetActive(false);
        internal void Circle(Vector3 center, float radius) => Fan(center, Vector3.forward, radius, 0f, 360f, false);
        internal void OpenRing(Vector3 center, Vector3 gap, float radius, float halfOpening) =>
            Fan(center, gap, radius, halfOpening, 360f - halfOpening, false);
        internal void Sector(Vector3 center, Vector3 forward, float radius, float halfDegrees) =>
            Fan(center, forward, radius, -halfDegrees, halfDegrees, false);
        internal void ClippedCircle(Vector3 center, float radius) =>
            Fan(center, Vector3.forward, radius, 0f, 360f, true);

        void Fan(Vector3 center, Vector3 forward, float radius, float start, float end, bool clip)
        {
            Place(center, forward);
            int shape = end - start >= 359.9f ? 0 : 1;
            if (!clip && previousShape == shape && previousRadius == radius && previousArc == start) return;
            previousShape = clip ? -1 : shape;
            previousRadius = radius;
            previousArc = start;

            for (int i = 0; i <= Steps; i++)
            {
                float angle = Mathf.Lerp(start, end, i / (float)Steps) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                float depth = clip ? GroundPressure.Clip(center + Vector3.up * .76f, dir, radius) : radius;
                vertices[i * 2] = Vector3.zero;
                vertices[i * 2 + 1] = dir * depth;
            }
            surface.Mesh.Clear();
            surface.Mesh.vertices = vertices;
            surface.Mesh.uv = uv;
            surface.Mesh.triangles = faces;
            FoundryFloor.Tint(surface, block, tint, shape, density);
        }

        internal void Lane(Vector3 from, Vector3 direction, float length, float halfWidth)
        {
            Place(from, direction);
            if (previousShape == 2 && previousRadius == length && previousArc == halfWidth) return;
            previousShape = 2;
            previousRadius = length;
            previousArc = halfWidth;
            FoundryFloor.Quad(surface.Mesh, -halfWidth, halfWidth, 0, length);
            FoundryFloor.Tint(surface, block, tint, 2, density);
        }

        internal void Colorize(Color color)
        {
            if (tint == color) return;
            tint = color;
            if (previousShape >= 0) FoundryFloor.Tint(surface, block, tint, previousShape, density);
        }

        void Place(Vector3 ground, Vector3 forward)
        {
            ground.y = .161f;
            forward.y = 0;
            Root.SetPositionAndRotation(ground, forward.sqrMagnitude > .0001f
                ? Quaternion.LookRotation(forward) : Quaternion.identity);
            Root.gameObject.SetActive(true);
        }
    }

    internal static class FoundryFloor
    {
        static readonly int TintId = Shader.PropertyToID("_Tint");
        static readonly int ShapeId = Shader.PropertyToID("_Shape");
        static readonly int DensityId = Shader.PropertyToID("_Density");
        static readonly Vector2[] QuadUV = { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        static readonly int[] QuadFaces = { 0, 1, 2, 0, 2, 3 };
        static Material material;

        internal static FoundryFxSurface Create(Transform parent, string name)
        {
            if (material == null)
            {
                material = new Material(Resources.Load<Shader>("FoundryFloor")) { name = "Ground paint and projections" };
                FoundryFxSurface.BindArt(material);
            }
            return FoundryFxSurface.Create(parent, name, material);
        }

        internal static void Quad(Mesh mesh, float left, float right, float near, float far)
        {
            mesh.Clear();
            mesh.vertices = new[]
            {
                new Vector3(left, 0, near), new Vector3(left, 0, far),
                new Vector3(right, 0, far), new Vector3(right, 0, near)
            };
            mesh.uv = QuadUV;
            mesh.triangles = QuadFaces;
        }

        internal static void Tint(FoundryFxSurface surface, MaterialPropertyBlock block, Color color, int shape, float density)
        {
            block.SetColor(TintId, color);
            block.SetFloat(ShapeId, shape);
            block.SetFloat(DensityId, density);
            surface.Renderer.SetPropertyBlock(block);
        }
    }

    internal sealed class FloorStamp
    {
        readonly FoundryFxSurface surface;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly int tile;
        Color tint;
        internal bool Visible => surface.gameObject.activeSelf;

        internal FloorStamp(Transform parent, string name, int tile)
        {
            this.tile = tile;
            surface = FoundryFloor.Create(parent, name);
            FoundryFloor.Quad(surface.Mesh, -.5f, .5f, -.5f, .5f);
            Hide();
        }

        internal void Show(Vector3 center, Vector3 direction, float width, float length, Color color)
        {
            direction.y = 0;
            surface.transform.SetPositionAndRotation(center, direction.sqrMagnitude > .0001f
                ? Quaternion.LookRotation(direction) : Quaternion.identity);
            surface.transform.localScale = new Vector3(width, 1, length);
            if (tint != color || !Visible)
            {
                tint = color;
                FoundryFloor.Tint(surface, block, color, tile, 1);
            }
            surface.gameObject.SetActive(true);
        }

        internal void Hide() => surface.gameObject.SetActive(false);
    }
}
