using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    internal readonly struct SurfaceProjection
    {
        private readonly Matrix4x4 clipFromLayout;
        internal bool Active { get; }

        internal SurfaceProjection(Matrix4x4 clipFromLayout)
        {
            this.clipFromLayout = clipFromLayout;
            Active = true;
        }

        internal Vector4 Clip(Vector2 point) => clipFromLayout * new Vector4(point.x, point.y, 0, 1);

        private Vector2 Screen(Vector2 point, Vector2 size)
        {
            Vector4 clip = Clip(point);
            return new Vector2(.5f + .5f * clip.x / clip.w, .5f - .5f * clip.y / clip.w) * size;
        }

        internal Rect Bounds(Rect source, Vector2 size)
        {
            if (!Active) return source;
            Vector2 a = Screen(source.min, size);
            Vector2 b = Screen(new Vector2(source.xMax, source.yMin), size);
            Vector2 c = Screen(source.max, size);
            Vector2 d = Screen(new Vector2(source.xMin, source.yMax), size);
            Vector2 min = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d));
            Vector2 max = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));
            return new Rect(min, max - min);
        }

        internal Vector2 LayoutPoint(Vector2 screen, Vector2 size)
        {
            if (!Active) return screen;
            float x = screen.x * 2f / size.x - 1;
            float y = 1 - screen.y * 2f / size.y;
            Matrix4x4 m = clipFromLayout;
            // Intersect the screen ray with the plane by solving its two projective equations.
            float a = m.m00 - x * m.m30, b = m.m01 - x * m.m31;
            float c = m.m10 - y * m.m30, d = m.m11 - y * m.m31;
            float u = x * m.m33 - m.m03, v = y * m.m33 - m.m13;
            float determinant = a * d - b * c;
            return Mathf.Abs(determinant) > 1e-8f
                ? new Vector2((u * d - b * v) / determinant, (a * v - u * c) / determinant)
                : new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        }
    }

    // Screen-space geometry in logical pixels. Consecutive draws that share an atlas use one batch.
    internal sealed class FoundryDraw : IDisposable
    {
        private sealed class Batch
        {
            internal readonly MaterialPropertyBlock Properties = new MaterialPropertyBlock();
            internal Texture Texture;
            internal int Start;
        }

        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private static readonly MeshUpdateFlags UpdateFlags =
            MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
        private readonly List<Vector3> positions = new List<Vector3>(4096);
        private readonly List<Vector4> uv = new List<Vector4>(4096);
        private readonly List<Color32> colors = new List<Color32>(4096);
        private readonly List<int> indices = new List<int>(6144);
        private readonly List<Batch> batches = new List<Batch>(96);
        private readonly Mesh mesh;
        private readonly Material material;
        private int batchCount;
        private float clipX;
        private float clipY;
        internal SurfaceProjection Surface { get; set; }
        internal float Opacity { get; set; } = 1;

        internal FoundryDraw()
        {
            mesh = new Mesh { name = "Foundry screen geometry", hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
            var shader = Resources.Load<Shader>("FoundryOverlay");
            if (shader == null) throw new MissingReferenceException("FoundryOverlay shader is missing.");
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        internal void Begin(Vector2 size)
        {
            positions.Clear();
            uv.Clear();
            colors.Clear();
            indices.Clear();
            batchCount = 0;
            clipX = 2f / size.x;
            clipY = 2f / size.y;
            Surface = default;
            Opacity = 1;
        }

        internal void Upload(float alpha=1f)
        {
            if (batchCount == 0) return;
            // Layouts can shrink on the next frame. Release the old index ranges before resizing vertices.
            mesh.Clear();
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uv);
            if(alpha<1) for(int j=0;j<colors.Count;j++){
                Color32 c=colors[j];c.a=(byte)(alpha*c.a);colors[j]=c;
            }
            mesh.SetColors(colors);
            mesh.SetIndexBufferParams(indices.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Count, UpdateFlags);
            mesh.subMeshCount = batchCount;
            for (int i = 0; i < batchCount; i++)
            {
                int first = batches[i].Start;
                int end = i == batchCount - 1 ? indices.Count : batches[i + 1].Start;
                mesh.SetSubMesh(i, new SubMeshDescriptor(first, end - first), UpdateFlags);
            }
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(2f, 2f, 1f));
        }

        internal void Draw(CommandBuffer commands)
        {
            for (int i = 0; i < batchCount; i++)
                commands.DrawMesh(mesh, Matrix4x4.identity, material, i, 0, batches[i].Properties);
        }

        // Non-interactive overlay geometry. UVs follow the clipped polygon.
        internal void HudQuad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color top,Color bottom,Texture portrait=null,Rect crop=default){
            Use(portrait?portrait:Texture2D.whiteTexture);
            int first=positions.Count;
            Vector2 UV(Vector2 p)=>portrait?new Vector2((p.x-crop.x)/crop.width,1-(p.y-crop.y)/crop.height):Vector2.zero;
            Vertex(a,UV(a),top);Vertex(b,UV(b),top);
            Vertex(c,UV(c),bottom);Vertex(d,UV(d),bottom);QuadIndices(first);
        }

        internal void Fill(Rect r, Color color) => Gradient(r, color, color, color, color);

        internal void Gradient(Rect r, Color topLeft, Color topRight, Color bottomRight, Color bottomLeft)
        {
            if (r.width <= 0 || r.height <= 0) return;
            Quad(r, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), topLeft, topRight, bottomRight, bottomLeft);
        }

        internal void Feather(Rect r, Color color)
        {
            Quad(r, Texture2D.whiteTexture, new Rect(0, 0, 1, 1), color, color, color, color, 3);
        }

        internal void ArtRegion(Texture2D atlas, Rect r, Rect region, Color tint)
        {
            if (atlas != null) Quad(r, atlas, region, tint, tint, tint, tint);
        }

        internal void ArtNineSlice(Texture2D atlas, Rect bounds, Rect pixels, Vector2 edge, Color tint)
        {
            if (atlas == null) return;
            // Source pieces are authored at 2x. Preserve the screws and chamfers when a plate changes size.
            Vector2 inset = Vector2.Min(edge * .5f, bounds.size * .5f);
            for (int row = 0; row < 3; row++)
            {
                Slice(row, bounds.height, inset.y, out float y, out float height);
                Slice(2 - row, pixels.height, edge.y, out float v, out float vHeight);
                if (height <= 0) continue;
                for (int column = 0; column < 3; column++)
                {
                    Slice(column, bounds.width, inset.x, out float x, out float width);
                    Slice(column, pixels.width, edge.x, out float u, out float uWidth);
                    if (width <= 0) continue;
                    var uv = new Rect((pixels.x + u) / atlas.width, (pixels.y + v) / atlas.height,
                        uWidth / atlas.width, vHeight / atlas.height);
                    ArtRegion(atlas, new Rect(bounds.x + x, bounds.y + y, width, height), uv, tint);
                }
            }
        }

        private static void Slice(int piece, float length, float edge, out float start, out float size)
        {
            switch (piece)
            {
                case 0: start = 0; size = edge; break;
                case 1: start = edge; size = length - edge * 2; break;
                default: start = length - edge; size = edge; break;
            }
        }

        internal void Plate(Rect r, float bevel, Color metal, Color shade, Color edge)
        {
            float cut = Mathf.Min(bevel, Mathf.Min(r.width, r.height) * .45f);
            var a = new Vector2(r.xMin, r.yMin);
            var b = new Vector2(r.xMax - cut, r.yMin);
            var c = new Vector2(r.xMax, r.yMin + cut);
            var d = new Vector2(r.xMax, r.yMax);
            var e = new Vector2(r.xMin + cut, r.yMax);
            var f = new Vector2(r.xMin, r.yMax - cut);

            Use(Texture2D.whiteTexture);
            int start = positions.Count;
            MetalVertex(a, r, metal);
            MetalVertex(b, r, metal);
            MetalVertex(c, r, Color.Lerp(metal, shade, cut / r.height));
            MetalVertex(d, r, shade);
            MetalVertex(e, r, shade);
            MetalVertex(f, r, Color.Lerp(metal, shade, 1 - cut / r.height));
            for (int i = 1; i < 5; i++) Triangle(start, start + i, start + i + 1);

            if (edge.a <= 0) return;
            Stroke(a, b, 1.15f, edge);
            Stroke(b, c, 1.15f, edge);
            Color darkEdge = WithAlpha(edge, edge.a * .45f);
            Stroke(c, d, 1f, darkEdge);
            Stroke(d, e, 1f, darkEdge);
            Stroke(e, f, 1f, darkEdge);
            Stroke(f, a, 1f, darkEdge);
        }

        internal void Stroke(Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 run = to - from;
            if (run.sqrMagnitude < .001f || color.a <= 0) return;
            Vector2 normal = new Vector2(-run.y, run.x).normalized * (width * .5f);
            Use(Texture2D.whiteTexture);
            int start = positions.Count;
            Vertex(from - normal, Vector2.zero, color);
            Vertex(to - normal, Vector2.zero, color);
            Vertex(to + normal, Vector2.zero, color);
            Vertex(from + normal, Vector2.zero, color);
            QuadIndices(start);
        }

        internal void Diamond(Vector2 center, float radius, Color tint)
        {
            Use(Texture2D.whiteTexture);
            int start = positions.Count;
            Vertex(center + Vector2.up * radius, Vector2.zero, tint);
            Vertex(center + Vector2.right * radius, Vector2.zero, tint);
            Vertex(center + Vector2.down * radius, Vector2.zero, tint);
            Vertex(center + Vector2.left * radius, Vector2.zero, tint);
            QuadIndices(start);
        }

        internal void Disc(Vector2 center, float radius, Color tint)
        {
            Use(Texture2D.whiteTexture);
            const int sides = 36;
            int hub = positions.Count;
            Vertex(center, Vector2.zero, tint);
            for (int i = 0; i < sides; i++)
            {
                Vertex(CirclePoint(center, radius, i * 360f / sides), Vector2.zero, tint);
                Triangle(hub, hub + 1 + i, hub + 1 + (i + 1) % sides);
            }
        }

        internal void Arc(Vector2 center, float radius, float width, float from, float sweep, Color tint)
        {
            if (sweep <= .001f || tint.a <= 0) return;
            int segments = Mathf.Max(3, Mathf.CeilToInt(sweep / 11f));
            Vector2 previous = CirclePoint(center, radius, from);
            for (int i = 1; i <= segments; i++)
            {
                Vector2 next = CirclePoint(center, radius, from + sweep * i / segments);
                Stroke(previous, next, width, tint);
                previous = next;
            }
        }

        private static Vector2 CirclePoint(Vector2 center, float radius, float degrees)
        {
            float theta = degrees * Mathf.Deg2Rad;
            return center + new Vector2(Mathf.Sin(theta), -Mathf.Cos(theta)) * radius;
        }

        internal void Part(Sprite sprite, Rect r, Color tint)
        {
            if (sprite == null) return;
            Rect pixels = sprite.rect;
            float scale = Mathf.Min(r.width / pixels.width, r.height / pixels.height);
            Vector2 size = pixels.size * scale;
            r = new Rect(r.center - size * .5f, size);
            Texture2D texture = sprite.texture;
            var crop = new Rect(pixels.x / texture.width, pixels.y / texture.height,
                pixels.width / texture.width, pixels.height / texture.height);
            Quad(r, texture, crop, tint, tint, tint, tint);
        }

        internal void Glyph(Texture2D atlas, Rect bounds, Rect crop, Color tint, float weight)
        {
            Quad(bounds, atlas, crop, tint, tint, tint, tint, 1, weight);
        }

        private void Quad(Rect r, Texture texture, Rect crop, Color a, Color b, Color c, Color d,
            float style = 0f, float weight = 0f)
        {
            Use(texture);
            int start = positions.Count;
            Vertex(new Vector2(r.xMin, r.yMin), new Vector2(crop.xMin, crop.yMax), a, style, weight);
            Vertex(new Vector2(r.xMax, r.yMin), new Vector2(crop.xMax, crop.yMax), b, style, weight);
            Vertex(new Vector2(r.xMax, r.yMax), new Vector2(crop.xMax, crop.yMin), c, style, weight);
            Vertex(new Vector2(r.xMin, r.yMax), new Vector2(crop.xMin, crop.yMin), d, style, weight);
            QuadIndices(start);
        }

        private void MetalVertex(Vector2 p, Rect r, Color tint)
        {
            Vertex(p, (p - r.min) / r.size, tint, 2f);
        }

        private void Vertex(Vector2 p, Vector2 t, Color tint, float style = 0f, float weight = 0f)
        {
            if (Surface.Active)
            {
                Vector4 clip = Surface.Clip(p);
                positions.Add(new Vector3(clip.x / clip.w, clip.y / clip.w, clip.w));
            }
            else positions.Add(new Vector3(p.x * clipX - 1f, 1f - p.y * clipY, 1f));
            uv.Add(new Vector4(t.x, t.y, style, weight));
            tint.a *= Opacity;
            colors.Add(tint);
        }

        private void Use(Texture texture)
        {
            if (batchCount > 0 && batches[batchCount - 1].Texture == texture) return;
            if (batchCount == batches.Count) batches.Add(new Batch());
            Batch batch = batches[batchCount++];
            batch.Texture = texture;
            batch.Start = indices.Count;
            batch.Properties.SetTexture(MainTex, texture);
        }

        private void QuadIndices(int first)
        {
            Triangle(first, first + 1, first + 2);
            Triangle(first, first + 2, first + 3);
        }

        private void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        internal static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(material);
        }
    }
}
