using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace NightShift
{
    internal sealed class YardPlanting : MonoBehaviour
    {
        private static readonly Color LeafShade = new Color32(77, 104, 48, 255);
        private static readonly Color LeafLight = new Color32(152, 172, 75, 255);
        private static readonly Color GroundShade = new Color32(83, 82, 61, 255);
        private static readonly Color GroundLight = new Color32(126, 129, 69, 255);
        private static readonly Color Petals = new Color32(238, 165, 60, 255);
        private static Material material;
        private Mesh mesh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMaterial()
        {
            if (material != null) Destroy(material);
            material = null;
        }

        internal static void Border(Transform parent, Vector3 start, Vector3 direction, float length,
            int clumps, int seed)
        {
            if (material == null)
            {
                var shader = Resources.Load<Shader>("YardPlanting");
                if (shader == null) return;
                material = new Material(shader) { name = "Verge plants" };
            }

            var patch = ShiftWorld.Node(parent, "Planted verge", start).gameObject.AddComponent<YardPlanting>();
            var builder = new PlantMesh(new Random(seed));
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            for (int i = 0; i < clumps; i++)
            {
                float along = length * (i + builder.Range(.19f, .83f)) / clumps;
                Vector3 point = direction * along + side * builder.Range(-.35f, .35f);
                builder.Clump(point, builder.Range(.56f, 1.20f), i % 4 == 1);
            }

            patch.mesh = builder.Finish();
            patch.gameObject.AddComponent<MeshFilter>().sharedMesh = patch.mesh;
            patch.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void OnDestroy() => Destroy(mesh);

        private sealed class PlantMesh
        {
            private readonly Random random;
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Color32> colors = new List<Color32>();
            private readonly List<int> triangles = new List<int>();

            internal PlantMesh(Random random) => this.random = random;
            internal float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

            internal void Clump(Vector3 point, float size, bool bloom)
            {
                Mound(point, size);
                float offset = Range(0, 2 * Mathf.PI);
                for (int j = 0; j < 16; j++)
                {
                    bool tall = j >= 10;
                    float angle = offset + j * 2.399963f;
                    Vector3 heading = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    Vector3 root = point + heading * Range(.16f, .56f) * size + Vector3.up * .115f;
                    float spread = Range(.34f, .85f) * size;
                    float height = Range(tall ? .37f : .09f, tall ? .84f : .34f) * size;
                    Color color = Color.Lerp(LeafShade, LeafLight, Range(.27f, .91f));
                    Leaf(root, heading, spread, height, Range(.105f, .23f) * size, color);
                }

                if (!bloom) return;
                for (int i = 0; i < 3; i++)
                {
                    float angle = offset + i * 2.1f;
                    Vector3 heading = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    Vector3 stem = point + heading * .44f * size + Vector3.up * .11f;
                    float height = Range(.41f, .72f) * size;
                    Leaf(stem, heading, .16f * size, height, .028f * size, LeafShade);
                    Vector3 flower = stem + heading * (.15f * size) + Vector3.up * height;
                    for (int j = 0; j < 5; j++)
                    {
                        float petal = angle + j * (2 * Mathf.PI / 5);
                        Vector3 fan = new Vector3(Mathf.Sin(petal), 0, Mathf.Cos(petal));
                        Leaf(flower, fan, .162f * size, -.035f * size, .061f * size, Petals);
                    }
                }
            }

            private void Mound(Vector3 point, float size)
            {
                int start = vertices.Count;
                Vertex(point + Vector3.up * (.18f * size), GroundLight);
                const int sides = 9;
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * (2 * Mathf.PI / sides);
                    float radius = size * Range(.69f, .99f);
                    Vertex(point + new Vector3(Mathf.Sin(angle) * radius, .009f, Mathf.Cos(angle) * radius),
                        Color.Lerp(GroundShade, GroundLight, Range(.08f, .42f)));
                }
                for (int i = 0; i < sides; i++) Face(start, start + 1 + i, start + 1 + (i + 1) % sides);
            }

            private void Leaf(Vector3 root, Vector3 heading, float length, float height, float width, Color color)
            {
                Vector3 side = Vector3.Cross(Vector3.up, heading) * width;
                Vector3 heel = root + heading * (length * .35f) + Vector3.up * (height * .73f);
                Vector3 fold = root + heading * (length * .67f) + Vector3.up * (height * 1.03f + width * .32f);
                int start = vertices.Count;
                Vertex(root, Color.Lerp(LeafShade, color, .38f));
                Vertex(heel - side * .75f, color * .89f);
                Vertex(fold - side * .83f, color);
                Vertex(root + heading * length + Vector3.up * height, Color.Lerp(color, LeafLight, .19f));
                Vertex(fold + side * .83f, color * .90f);
                Vertex(heel + side * .75f, color * .78f);
                Vertex(fold + Vector3.up * (width * .35f), color * 1.09f);
                for (int i = 0; i < 6; i++) Face(start + i, start + (i + 1) % 6, start + 6);
            }

            private void Vertex(Vector3 point, Color color)
            {
                vertices.Add(point);
                colors.Add(color);
            }

            private void Face(int a, int b, int c)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }

            internal Mesh Finish()
            {
                var result = new Mesh { name = "Verge leaves and ground cover" };
                result.SetVertices(vertices);
                result.SetColors(colors);
                result.SetTriangles(triangles, 0);
                result.RecalculateNormals();
                result.UploadMeshData(true);
                return result;
            }
        }
    }
}
