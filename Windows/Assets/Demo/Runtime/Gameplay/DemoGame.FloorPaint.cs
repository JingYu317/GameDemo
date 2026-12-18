using System.Collections.Generic;
using UnityEngine;
using static NightShift.ShiftWorld;

namespace NightShift
{
    public sealed partial class DemoGame
    {
        private sealed partial class FloorEvent
        {
            // Marks, grates, bay numbers and boost pads share one mesh per floor.
            private readonly Mesh deck, fittings, transfers;
            private float boostUntil, rearmAt;
            private int contact = -1;
            private readonly Vector3[] Pads =
            {
                At(-17,-4), At(17,4), At(5,-19), At(-5,19),
                At(-46,9), At(46,-9), At(12,38), At(-12,-38)
            };

            internal void Release()
            {
                if (deck != null) Object.Destroy(deck);
                if (fittings != null) Object.Destroy(fittings);
                if (transfers != null) Object.Destroy(transfers);
            }
            internal float WalkScale => game.elapsed < boostUntil ? 1.45f : 1f;

            private void CheckBoost()
            {
                int current = -1;
                for (int i=0; i<Pads.Length; i++)
                {
                    Vector3 d = game.Player.position - Pads[i];
                    if (Mathf.Abs(d.x) <= 1.48f && Mathf.Abs(d.z) <= 1.48f) { current = i; break; }
                }
                if (!game.DrivingLoader && current >= 0 && current != contact && game.elapsed >= rearmAt)
                {
                    boostUntil = game.elapsed + 3f;
                    rearmAt = game.elapsed + 5f;
                    game.BattleNote("加速  3 秒",1f);
                    game.Sound.Play("dispatch_switch", .65f);
                    DemoEffects.SurfaceScuff(game.Player.position,-game.Player.forward);
                }
                contact = current;
            }

            private Mesh MarkDeck(Transform root, int stage)
            {
                // Keep speed boosts clear of the ends of the two live tracks.
                if (PlantFor(stage).Kind == Fixture.Train)
                {
                    Pads[0] = At(-17,-9);
                    Pads[1] = At(17,9);
                }
                var vertices = new List<Vector3>(3800);
                var indices = new List<int>[4];
                for (int i=0; i<indices.Length; i++) indices[i] = new List<int>();
                const int iron = 0, slate = 1, ochre = 2, chalk = 3;
                void Patch(int ink,float x,float z,float width,float depth,float angle = 0)
                {
                    Vector3 center = new Vector3(x,.028f+ink*.004f,z);
                    float a = angle*Mathf.Deg2Rad;
                    var u = At(Mathf.Cos(a),-Mathf.Sin(a)) * (width*.5f);
                    var v = At(Mathf.Sin(a), Mathf.Cos(a)) * (depth*.5f);
                    int n = vertices.Count;
                    vertices.Add(center-u-v); vertices.Add(center-u+v);
                    vertices.Add(center+u+v); vertices.Add(center+u-v);
                    var list = indices[ink];
                    list.Add(n);list.Add(n+1);list.Add(n+2);list.Add(n);list.Add(n+2);list.Add(n+3);
                }
                void Grate(float x,float z)
                {
                    Patch(iron,x,z,2.1f,.76f);
                    for(int i=-6;i<=6;i++) Patch(slate,x+.153f*i,z,.068f,.66f);
                    Patch(ochre,x-1.22f,z,.16f,.76f);Patch(ochre,x+1.22f,z,.16f,.76f);
                }
                // Stencilled two-digit bay ID. Split strokes keep it distinct from HUD numerals.
                void Digit(int num, float x, float z)
                {
                    if (num == 1)
                    {
                        Patch(chalk,x,z,.29f,2.92f);
                        Patch(chalk,x-.32f,z+1.1f,.49f,.29f,-32);
                        Patch(chalk,x,z-1.32f,1.06f,.25f);
                        return;
                    }
                    int bits = new[]{63,6,91,79,102,109,125,7,127,111}[num];
                    for (int s=0;s<7;s++)
                    {
                        if ((bits & 1<<s) == 0) continue;
                        if (s==0 || s==3 || s==6) Patch(chalk,x,z+(s==0?1.32f:s==3?-1.32f:0),1.25f,.25f);
                        else Patch(chalk,x+(s<3?.69f:-.69f),z+(s==1||s==5?.66f:-.66f),.26f,1.02f);
                    }
                }
                void Bay(float x,float z)
                {
                    Digit(stage/10,x-1.04f,z); Digit(stage%10,x+1.04f,z);
                    for(int k=-1;k<=1;k+=2)
                    {
                        Patch(chalk,x+k*2.35f,z,.095f,2.92f);
                        Patch(chalk,x+k*2.12f,z+1.42f,.55f,.09f);
                        Patch(chalk,x+k*2.12f,z-1.42f,.55f,.09f);
                    }
                }
                Bay(-6.35f,-8.4f);
                for(int side=-1;side<=1;side+=2)
                {
                    Bay(54*side,22*side);
                    Grate(8.71f*side,-5.8f*side); Grate(6.1f*side,16*side);
                    for(int k=-3;k<=3;k++)
                    {
                        Grate(35.6f*side,k*13+3);
                        Grate(k*19+2,side*28.4f);
                    }
                    // Broken loading lanes leave wide breaks across every junction.
                    for(int i=-11;i<=11;i++)
                    {
                        float x=6.1f*i;
                        if (i%5!=0)
                        {
                            Patch(ochre,x,side*16.9f,3.98f,.16f);
                            Patch(ochre,x,side*17.3f,3.98f,.075f);
                        }
                        if (Mathf.Abs(i)>2) Patch(chalk,x,side*5.5f,2.9f,.12f);
                        Patch(chalk,x,side*42,3.1f,.12f);
                    }
                    for(int j=-8;j<=8;j++)
                    {
                        float z=j*5.9f;
                        Patch(ochre,side*38,z,.18f,3.22f);
                        if (Mathf.Abs(j)>=3 && j%3!=0) Patch(chalk,side*10.4f,z,.12f,3.3f);
                        Patch(ochre,side*60,z,.14f,3.22f);
                    }
                    for(int mark=-1;mark<=1;mark+=2)
                    {
                        float x=side*6.9f, z=mark*12.6f;
                        if (side*mark>0) x=side*2.1f;
                        for(int n=-2;n<=2;n++)Patch(ochre,x+n*.53f,z,.24f,1.09f,side*32);
                        Patch(ochre,x,z-mark*.7f,3.23f,.12f);
                    }
                }
                if(PlantFor(stage).Kind==Fixture.Train)
                {
                    foreach(float z in new float[]{-4,4})
                    {
                        Patch(iron,0,z,34.6f,2.78f);
                        for(int k=-18;k<=18;k++)
                            Patch(slate,k*.93f,z,.34f,2.62f);
                        for(int s=-1;s<=1;s+=2)
                        {
                            Patch(chalk,0,z+s*.84f,34.4f,.13f);
                            for(int k=-3;k<=3;k++)
                                Patch(ochre,s*16.6f+.21f*k,z, .1f,2.55f,14);
                        }
                    }
                }
                var mesh = new Mesh {name="Factory floor paint"};
                mesh.SetVertices(vertices);
                mesh.subMeshCount=indices.Length;
                for(int i=0;i<indices.Length;i++) mesh.SetTriangles(indices[i],i);
                mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                var marks = Node(root,"Wayfinding",Vector3.zero).gameObject;
                marks.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer = marks.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.sharedMaterials=new[] {
                    Paint(Rubber),Paint(Steel),Paint(new Color32(209,147,53,255)),
                    Paint(new Color32(151,151,139,255)) };
                return mesh;
            }
        }
    }
}
