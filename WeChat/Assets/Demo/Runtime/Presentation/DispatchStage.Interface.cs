using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    internal enum DispatchPanel { Main, Settings, Bindings, Parts, Recovery }

    internal sealed partial class DispatchStage
    {
        private sealed class Panel
        {
            internal Transform Face;
            internal Transform[] Legs;
            internal Rect Layout;
            internal Vector2 View;
        }

        private sealed class Entrance
        {
            internal Transform Face;
            internal Material Lamp;
        }

        private readonly Panel[] panels = new Panel[(int)DispatchPanel.Recovery + 1];
        private readonly Entrance[,] entrances = new Entrance[2, 2];
        private Mesh panelMesh, fastenerMesh;
        private Material blackenedIron, enamelFace, nickelBolt, socketBed;
        private int visiblePanel = -1;

        // Scene panels are anchored in the set. The hangar's travelling shot carries the
        // operator console with it so the first selectable orders stay within reach.
        internal SurfaceProjection PanelProjection(DispatchPanel panelId, Rect layout, Vector2 view,
            float depth, float yaw, float pitch)
        {
            int index = (int)panelId;
            Panel panel = panels[index];
            if (panel == null)
            {
                Transform parent = Mode == DispatchView.Bench ? bench : hangar;
                Transform surface = BuildFace(parent, panelId.ToString() + " steelwork", panelId == DispatchPanel.Parts);
                int legCount = panelId == DispatchPanel.Parts ? 2 : 1;
                panel = new Panel { Face = surface, Legs = new Transform[legCount] };
                for (int leg = 0; leg < panel.Legs.Length; leg++)
                    panel.Legs[leg] = Piece(surface, "Floor-mounted box section", Vector3.zero, Vector3.one, blackenedIron).transform;
                if (legCount == 1)
                    Piece(surface, "Pedestal collar", new Vector3(0, -.516f, .11f), new Vector3(.29f, .095f, .145f), enamelFace);
                panels[index] = panel;
            }
            if (panelId == DispatchPanel.Main || visiblePanel != index || panel.Layout != layout || panel.View != view)
            {
                if (visiblePanel >= 0 && visiblePanel != index) panels[visiblePanel].Face.gameObject.SetActive(false);
                Vector2 uv = layout.center / view;
                Vector3 center = new Vector3(uv.x, 1f - uv.y, depth);
                Vector3 extent = new Vector3(layout.width / view.x, layout.height / view.y, 0);
                Vector3 position = camera.ViewportToWorldPoint(center);
                Vector3 measured = camera.transform.InverseTransformVector(camera.ViewportToWorldPoint(center + extent) - position);
                panel.Face.SetPositionAndRotation(position, camera.transform.rotation * Quaternion.Euler(pitch, yaw, 0));
                panel.Face.localScale = new Vector3(measured.x, measured.y, measured.y);
                for (int leg = 0; leg < panel.Legs.Length; leg++)
                {
                    bool sharedLeg = panel.Legs.Length == 1;
                    float positionX = sharedLeg ? 0 : (leg == 0 ? -.36f : .36f);
                    Vector3 upper = new Vector3(positionX, -.43f, .12f);
                    float height = Mathf.Max(.06f, panel.Face.TransformPoint(upper).y - .025f);
                    float length = height / panel.Face.TransformVector(Vector3.up).y;
                    panel.Legs[leg].localPosition = upper - new Vector3(0, length * .5f, 0);
                    panel.Legs[leg].localScale = new Vector3((sharedLeg ? .22f : .073f) / measured.x, length, .12f / measured.y);
                }
                panel.Face.gameObject.SetActive(true);
                panel.Layout = layout;
                panel.View = view;
                visiblePanel = index;
            }
            return ProjectFace(panel.Face, layout);
        }

        internal void HideMenuPanel()
        {
            if (visiblePanel < 0) return;
            panels[visiblePanel].Face.gameObject.SetActive(false);
            visiblePanel = -1;
        }

        private SurfaceProjection ProjectFace(Transform face, Rect design)
        {
            Vector3 origin = new Vector3(-.5f - design.x / design.width, .5f + design.y / design.height, -.006f);
            var faceFromLayout = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(1f / design.width, -1f / design.height, 1));
            return new SurfaceProjection(camera.projectionMatrix * camera.worldToCameraMatrix * face.localToWorldMatrix * faceFromLayout);
        }

        internal SurfaceProjection EntranceProjection(bool full, bool live, Rect design) =>
            ProjectFace(entrances[full ? 1 : 0, live ? 1 : 0].Face, design);

        private void BuildEntranceSigns()
        {
            AddEntrance(false, false, new Vector3(-4.44f, 2.28f, 2.18f), 2.56f, true);
            AddEntrance(false, true, new Vector3(4.92f, 1.62f, 1.19f), 2.40f, true);
            AddEntrance(true, false, new Vector3(RecoveryBayX - 3.66f, 1.71f, 2.81f), 2.27f, false);
            AddEntrance(true, true, new Vector3(RecoveryBayX + 3.49f, 1.72f, 2.87f), 2.27f, false);
        }

        private void AddEntrance(bool full, bool live, Vector3 local, float width, bool wallMounted)
        {
            var sign = BuildFace(yard, live ? "Energized lane enamel sign" : "Service lane enamel sign", false);
            sign.localPosition = local;
            sign.localRotation = Quaternion.Euler(0, live ? -6f : 6f, 0);
            const float height = .67f;
            sign.localScale = new Vector3(width, height, height);
            if (!wallMounted)
                Piece(sign, "Square tube sign leg", new Vector3(-.12f, -local.y / height * .5f, .23f),
                    new Vector3(.064f, local.y / height, .27f), blackenedIron);
            var lamp = InterfaceMetal(live ? new Color32(64, 142, 134, 255) : new Color32(180, 113, 58, 255), .10f, .5f);
            Piece(sign, "Lane signal glass", new Vector3(-.365f, 0, -.006f),
                new Vector3(.027f, .40f, .021f), lamp);
            entrances[full ? 1 : 0, live ? 1 : 0] = new Entrance { Face = sign, Lamp = lamp };

            for (int i = 0; i < 4; i++)
            {
                float z = local.z - .51f - i * .59f;
                float x = local.x + (live ? .14f : -.16f) * i;
                for (int side = -1; side <= 1; side += 2)
                {
                    var socket = Piece(yard, "Inset aisle signal", new Vector3(x + side * .126f, .029f, z),
                        new Vector3(.298f, .027f, .117f), blackenedIron);
                    socket.transform.localRotation = Quaternion.Euler(0, side * 37, 0);
                    Piece(socket.transform, "Reflective glass strip", new Vector3(0, .49f, 0), new Vector3(.82f, .34f, .49f), lamp);
                }
            }
        }

        private void LightEntranceSigns(bool full)
        {
            for (int i = 0; i < 2; i++)
            {
                Entrance entrance = entrances[full ? 1 : 0, i];
                float level = i == 0 ? 1 - routeBlend : routeBlend;
                Color glass = i == 0 ? new Color32(255, 193, 105, 255) : new Color32(118, 224, 207, 255);
                entrance.Lamp.SetColor("_EmissionColor", glass.linear * Mathf.Lerp(.035f, 1.65f, level));
            }
        }

        private Material InterfaceMetal(Color color, float metallic, float smoothness)
        {
            var finish = new Material(Resources.Load<Shader>("DispatchSurface"));
            materials.Add(finish);
            finish.SetColor("_BaseColor", color);
            finish.SetFloat("_Metallic", metallic);
            finish.SetFloat("_Smoothness", smoothness);
            finish.SetFloat("_Wear", .43f);
            finish.SetFloat("_Brushed", .42f);
            return finish;
        }

        private Transform BuildFace(Transform parent, string name, bool partsTray)
        {
            if (panelMesh == null)
            {
                var plate = new[] { new Vector2(-.477f, -.5f), new Vector2(.477f, -.5f), new Vector2(.5f, -.464f),
                    new Vector2(.5f, .464f), new Vector2(.477f, .5f), new Vector2(-.477f, .5f),
                    new Vector2(-.5f, .464f), new Vector2(-.5f, -.464f) };
                var hex = new Vector2[6];
                for (int i = 0; i < hex.Length; i++)
                {
                    float angle = i * Mathf.PI / 3f;
                    hex[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .5f;
                }
                panelMesh = MakeHousingMesh(plate, "Brake-formed station steel");
                fastenerMesh = MakeHousingMesh(hex, "Hexagonal fastener");
                blackenedIron = InterfaceMetal(new Color32(68, 64, 72, 255), .22f, .44f);
                enamelFace = InterfaceMetal(new Color32(84, 96, 94, 255), .22f, .48f);
                nickelBolt = InterfaceMetal(new Color32(174, 156, 126, 255), .48f, .58f);
                socketBed = InterfaceMetal(new Color32(34, 32, 38, 255), .14f, .42f);
            }
            Transform face = Node(parent, name, Vector3.zero);
            float depth = partsTray ? .31f : .14f;
            Piece(face, "Cast housing", new Vector3(0, 0, depth * .64f), new Vector3(1.037f, 1.068f, depth), blackenedIron);
            Piece(face, "Enamel faceplate", new Vector3(0, 0, .023f), new Vector3(1, 1, .046f), enamelFace);
            Piece(face, "Sealed face insert", new Vector3(0, -.017f, .008f), new Vector3(.951f, .89f, .024f), socketBed);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    float screwWidth = partsTray ? .007f : .019f;
                    Piece(face, "Recessed face fastener", new Vector3(x * .472f, y * .458f, -.004f),
                        new Vector3(screwWidth, .030f, .013f), nickelBolt, fastenerMesh);
                }
            }
            return face;
        }

        private Renderer Piece(Transform parent, string name, Vector3 local, Vector3 scale, Material material, Mesh shape = null)
        {
            Transform piece = Node(parent, name, local);
            piece.localScale = scale;
            piece.gameObject.AddComponent<MeshFilter>().sharedMesh = shape != null ? shape : panelMesh;
            var renderer = piece.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static Mesh MakeHousingMesh(Vector2[] points, string name)
        {
            var vertices = new List<Vector3>(152);
            var triangles = new List<int>(200);
            var inset = new[] { .967f, 1f, 1f, .96f };
            var depth = new[] { -.5f, -.33f, .33f, .5f };
            Vector3 Ring(int ring, int vertex)
            {
                Vector2 p = points[vertex] * inset[ring];
                return new Vector3(p.x, p.y, depth[ring]);
            }
            for (int ring = 0; ring < 3; ring++)
            {
                for (int i = 0; i < points.Length; i++)
                {
                    int next = (i + 1) % points.Length;
                    int first = vertices.Count;
                    vertices.Add(Ring(ring, i)); vertices.Add(Ring(ring, next));
                    vertices.Add(Ring(ring + 1, next)); vertices.Add(Ring(ring + 1, i));
                    triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
                    triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 3);
                }
            }
            for (int i = 0; i < 2; i++)
            {
                int ring = i * 3;
                int first = vertices.Count;
                for (int j = 0; j < points.Length; j++) vertices.Add(Ring(ring, j));
                for (int j = 1; j < points.Length - 1; j++)
                {
                    triangles.Add(first);
                    triangles.Add(first + j + 1 - i);
                    triangles.Add(first + j + i);
                }
            }
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
