using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    // The ram, crosshead and hoist lines have independent travel. All measurements are in yard metres.
    internal sealed class DropHammerRig
    {
        internal static readonly Color Orange = new Color32(255, 122, 42, 255);
        private static readonly Color Enamel = new Color32(243, 173, 50, 255);
        private static readonly Color Machined = new Color32(161, 172, 170, 255);
        private readonly Transform rig, head, ram, target, brackets, outer, hotBand;
        private readonly Transform[] hoist = new Transform[2];
        private readonly GroundOutline footprint;
        private Vector3 lastSight = Vector3.positiveInfinity;
        private bool lastBlocked, firstContact, secondContact;
        private float priorHeight;
        private readonly Transform[] jaws = new Transform[4];
        private readonly FoundryFxSurface compression;
        private float lastRadius, lastFollowup;
        private const int Slices = 64;
        private readonly FoundryFxSurface aftershock;
        private readonly MaterialPropertyBlock pigment = new MaterialPropertyBlock();
        private readonly Vector3[] bandVertices = new Vector3[(Slices + 1) * 2];
        private readonly Vector3[] bandSpokes = new Vector3[Slices + 1];
        private readonly StampAftermath deck;
        private readonly Transform vents;
        private static Mesh casting;

        internal DropHammerRig(Transform parent)
        {
            rig = ShiftWorld.Node(parent, "GantryStamp", Vector3.zero);
            deck = ShiftWorld.Node(parent,"Buckled deck",Vector3.zero).gameObject.AddComponent<StampAftermath>();
            deck.Initialize();
            head = ShiftWorld.Node(rig, "Crosshead", Vector3.zero);
            ram = ShiftWorld.Node(head, "FloatingDie", Vector3.zero);
            hotBand = ShiftWorld.Node(ram, "HotWindings", Vector3.zero);
            Cast(ram,"Blunted die",.25f,new Vector3(3.24f,.49f,2.66f),ShiftWorld.Steel);
            Cast(ram,"Ground edge",.46f,new Vector3(3.12f,.10f,2.59f),Machined);
            Transform tooling = MachineModels.Build("EnginePress", ram, new Vector3(0, .42f, -.52f));
            tooling.localScale = new Vector3(1.20f, .87f, 1.56f);
            Disc(ram, "Piston", .72f, 1.54f, .29f, Machined);
            for (int i = 0; i < 3; i++)
            {
                Disc(ram, "Windings", .59f + i * .15f, 1.91f, .043f, ShiftWorld.Rubber);
                Disc(hotBand, "Hot seam", .65f + i * .15f, 1.94f, .023f, Orange, true);
            }
            Cast(head,"Press shoulders",1.31f,new Vector3(2.89f,.66f,1.94f),Enamel);
            vents = ShiftWorld.Node(head,"Superheated exhaust vanes",Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.24f;
                for (int i = -1; i <= 1; i++)
                {
                    ShiftWorld.Block(ram,"Milled toe",new Vector3(i*.80f,.14f,side*1.18f),
                        new Vector3(.40f,.24f,.15f),Machined);
                    ShiftWorld.Block(vents,"Annular exhaust",new Vector3(i*.52f,1.12f,side*.99f),
                        new Vector3(.38f,.17f,.055f),Orange,true);
                    ShiftWorld.Block(head,"Warning slash",new Vector3(i*.63f,1.37f,side*.975f),
                        new Vector3(.21f,.28f,.035f),ShiftWorld.Rubber).localRotation=Quaternion.Euler(0,0,-24);
                }
                ShiftWorld.Block(head,"Worn guide",new Vector3(x*.61f,1.66f,0),
                    new Vector3(.09f,.045f,1.40f),Machined);
                ShiftWorld.Block(head, "End cap", new Vector3(x,1.51f,0), new Vector3(.21f,.51f,1.18f), ShiftWorld.Steel);
                for (int face = -1; face <= 1; face += 2)
                {
                    ShiftWorld.Block(head, "Cage strut", new Vector3(x * .78f,1.04f,face * .40f),
                        new Vector3(.14f,.77f,.16f), Machined).localRotation = Quaternion.Euler(0,0,-side * 15);
                }
                Vector3 ear = new Vector3(x,1.8f,0);
                ShiftWorld.Block(head, "Shackle", ear, new Vector3(.32f,.48f,.36f), Machined);
                Eye(head, ear + Vector3.forward * .20f);
                Transform sling = ShiftWorld.Block(head,"Bridle",Vector3.zero,Vector3.one,ShiftWorld.Steel);
                Span(sling, ear, new Vector3(side * .28f,2.85f,0), .15f);
                hoist[(side + 1) / 2] = ShiftWorld.Block(rig, "Hoist line", Vector3.zero,Vector3.one,Machined);
            }
            ShiftWorld.Block(head, "Sheave block", new Vector3(0,2.84f,0), new Vector3(.79f,.45f,.55f), Enamel);
            for (int face=-1;face<=1;face+=2)
            {
                Transform wheel=ShiftWorld.Part(head,"Sheave cheek",PrimitiveType.Cylinder,new Vector3(0,2.79f,face*.26f),
                    new Vector3(.69f,.072f,.69f),ShiftWorld.Steel);
                wheel.localRotation=Quaternion.Euler(90,0,0);
            }
            Eye(head, new Vector3(0,2.85f,.30f));
            target = ShiftWorld.Node(parent,"GantryFloorSight",Vector3.zero);
            footprint = new GroundOutline(target,"Protected ram footprint", new Color(1,.64f,.24f,.65f), .14f);
            brackets = ShiftWorld.Node(target,"Landing corners",Vector3.zero);
            outer = ShiftWorld.Node(target,"Hot reach",Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                Transform corner = ShiftWorld.Node(brackets,"Sight quadrant",Vector3.zero);
                jaws[i] = corner;
                corner.localRotation = Quaternion.Euler(0,45 + 90*i,0);
                ShiftWorld.Block(corner,"Inner range",new Vector3(0,.085f,DemoGame.CraneRadius-.18f),
                    new Vector3(.73f,.036f,.15f),DemoGame.Energy,true);
                ShiftWorld.Block(corner,"Notch",new Vector3(0,.087f,DemoGame.CraneRadius-.38f),new Vector3(.10f,.035f,.40f),ShiftWorld.Ivory,true);
            }
            // This single projected mesh is independent from the first hit's area.
            aftershock = FoundryFloor.Create(outer, "Aftershock sectors");
            aftershock.transform.localPosition = Vector3.up * .163f;
            var uv = new Vector2[bandVertices.Length];
            var faces = new int[(Slices - 8) * 6];
            int index = 0;
            for (int i = 0; i <= Slices; i++)
            {
                float angle = (i + .5f) * Mathf.PI * 2f / Slices;
                bandSpokes[i] = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                int p = i * 2;
                uv[p] = new Vector2(i / (float)Slices, 0);
                uv[p + 1] = new Vector2(i / (float)Slices, .98f);
                if (i == Slices || i % 8 == 7) continue;
                faces[index++] = p; faces[index++] = p + 1; faces[index++] = p + 3;
                faces[index++] = p; faces[index++] = p + 3; faces[index++] = p + 2;
            }
            aftershock.Mesh.MarkDynamic();
            aftershock.Mesh.vertices = bandVertices;
            aftershock.Mesh.uv = uv;
            aftershock.Mesh.triangles = faces;
            ShiftWorld.Block(target,"Cross",Vector3.up*.09f,new Vector3(.64f,.03f,.09f),ShiftWorld.Ivory,true);
            ShiftWorld.Block(target,"Hair",Vector3.up*.09f,new Vector3(.09f,.03f,.64f),ShiftWorld.Ivory,true);
            // Four independently tapered vents in a single mesh. The charge is read in the
            // descending tool itself, leaving the projected hit radii unchanged.
            if (FoundryFxSurface.ExhaustMaterial != null)
            {
                compression = FoundryFxSurface.Create(head, "Ram blowoff", FoundryFxSurface.ExhaustMaterial);
                var points = new Vector3[16];
                var coords = new Vector2[16];
                var hues = new Color[16];
                var tris = new int[24];
                for (int i = 0; i < 4; ++i)
                {
                    int p = 4 * i, t = 6 * i;
                    float side = i % 2 == 0 ? -1 : 1;
                    float face = i < 2 ? -1 : 1;
                    Vector3 jet = new Vector3(.52f * side, 0, 1.02f * face);
                    Vector3 tip = jet + new Vector3(side * .46f, i % 3 == 0 ? 1.92f : 1.46f, face * .59f);
                    points[p] = jet - Vector3.right * .47f;
                    points[p+1] = jet + Vector3.right * .47f;
                    points[p+2] = tip - Vector3.right * .67f;
                    points[p+3] = tip + Vector3.right * .67f;
                    coords[p] = new Vector2(0,.23f); coords[p+1] = new Vector2(1,.23f);
                    coords[p+2] = Vector2.up; coords[p+3] = Vector2.one;
                    hues[p] = hues[p+1] = new Color(2.5f,.72f,.105f,.97f);
                    hues[p+2] = hues[p+3] = new Color(.91f,.18f,.034f,.04f);
                    tris[t]=p; tris[t+1]=p+1; tris[t+2]=p+2;
                    tris[t+3]=p+2; tris[t+4]=p+1; tris[t+5]=p+3;
                }
                compression.Mesh.vertices=points;
                compression.Mesh.uv=coords;
                compression.Mesh.colors=hues;
                compression.Mesh.triangles=tris;
                compression.transform.localPosition=Vector3.up*1.12f;
            }
            Finish();
        }

        private static void Disc(Transform parent,string name,float y,float diameter,float halfHeight,Color tint,bool lamp=false)
        {
            ShiftWorld.Part(parent,name,PrimitiveType.Cylinder,Vector3.up*y,new Vector3(diameter,halfHeight,diameter),tint,lamp);
        }

        private static void Cast(Transform parent,string name,float y,Vector3 size,Color paint)
        {
            if (casting==null) casting=ChamferedCasting();
            ShiftWorld.Block(parent,name,Vector3.up*y,size,paint).GetComponent<MeshFilter>().sharedMesh=casting;
        }

        private static Mesh ChamferedCasting()
        {
            Vector2[] outline={ new Vector2(-.5f,-.31f),new Vector2(-.31f,-.5f),new Vector2(.31f,-.5f),new Vector2(.5f,-.31f),
                new Vector2(.5f,.31f),new Vector2(.31f,.5f),new Vector2(-.31f,.5f),new Vector2(-.5f,.31f) };
            float[] widths={.89f,1,1,.80f}, heights={-.5f,-.32f,.20f,.50f};
            var pts=new List<Vector3>(); var tris=new List<int>();
            Vector3 Point(int j,int ring) => new Vector3(outline[j].x*widths[ring],heights[ring],outline[j].y*widths[ring]);
            for (int j=0;j<8;j++)
            {
                int k=(j+1)%8;
                for (int h=0;h<3;h++)
                {
                    int n=pts.Count; pts.Add(Point(j,h));pts.Add(Point(j,h+1));pts.Add(Point(k,h+1));pts.Add(Point(k,h));
                    tris.Add(n);tris.Add(n+1);tris.Add(n+2);tris.Add(n);tris.Add(n+2);tris.Add(n+3);
                }
                int cap=pts.Count; pts.Add(Vector3.up*.5f);pts.Add(Point(k,3));pts.Add(Point(j,3));
                pts.Add(Vector3.down*.5f);pts.Add(Point(j,0));pts.Add(Point(k,0));
                for (int i=0;i<6;i++) tris.Add(cap+i);
            }
            var result=new Mesh {name="Cast die with ground bevels"};
            result.SetVertices(pts);result.SetTriangles(tris,0);result.RecalculateNormals();return result;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetMesh()
        {
            if (casting != null) Object.Destroy(casting);
            casting = null;
        }

        private static void Eye(Transform parent,Vector3 p)
        {
            Transform pin = ShiftWorld.Part(parent,"Pin",PrimitiveType.Cylinder,p,new Vector3(.24f,.05f,.24f),ShiftWorld.Ivory);
            pin.localRotation=Quaternion.Euler(90,0,0);
        }

        private static void Span(Transform piece,Vector3 from,Vector3 to,float width)
        {
            Vector3 delta = to-from;
            piece.localPosition = (from+to)*.5f;
            piece.localRotation = Quaternion.FromToRotation(Vector3.up,delta.normalized);
            piece.localScale = new Vector3(width,delta.magnitude,width);
        }

        internal void Preview(Vector3 at, bool blocked, float first, float followup)
        {
            target.position = at;
            target.gameObject.SetActive(true);
            outer.gameObject.SetActive(followup > 0f && !blocked);
            brackets.gameObject.SetActive(!blocked);
            // Never scale a mesh already clipped in world metres. Only the four corner fittings scale.
            brackets.localScale = Vector3.one * (first / DemoGame.CraneRadius);
            foreach (var jaw in jaws) jaw.localPosition = Vector3.zero;
            if ((lastSight - at).sqrMagnitude < .0025f && lastBlocked == blocked &&
                lastRadius == first && lastFollowup == followup) return;
            footprint.Colorize(blocked ? new Color(1f, .13f, .06f, .93f) : new Color(.35f, .94f, .97f, .90f));
            footprint.ClippedCircle(at, first);
            if (outer.gameObject.activeSelf)
            {
                Vector3 origin = at + Vector3.up * .76f;
                float inside = followup > first ? first + .045f : first - .28f;
                for (int i = 0; i <= Slices; i++)
                {
                    float reach = GroundPressure.Clip(origin, bandSpokes[i], followup);
                    bandVertices[i * 2] = bandSpokes[i] * Mathf.Min(inside, reach);
                    bandVertices[i * 2 + 1] = bandSpokes[i] * reach;
                }
                aftershock.Mesh.vertices = bandVertices;
                aftershock.Mesh.RecalculateBounds();
                FoundryFloor.Tint(aftershock, pigment, new Color(1f,.46f,.11f,.94f), 0, 1.65f);
            }
            lastSight = at;
            lastBlocked = blocked;
            lastRadius = first;
            lastFollowup = followup;
        }

        internal void Drop(bool hot)
        {
            rig.position=target.position; rig.rotation=Quaternion.Euler(0,-18,0);
            firstContact = secondContact = false;
            priorHeight = 7.4f;
            rig.gameObject.SetActive(true); hotBand.gameObject.SetActive(hot); Travel(7.4f,false);
        }

        internal void Travel(float height,bool charged)
        {
            head.localPosition=Vector3.up*height;
            ram.localPosition=Vector3.up*(height<.13f?.06f:charged?-.32f:-.1f);
            float compressionRatio = 1f - Mathf.Clamp01(height / (charged ? 3.4f : 7.4f));
            bool dropping = priorHeight > height && height > .045f;
            priorHeight = height;
            vents.gameObject.SetActive(charged || dropping);
            if (!firstContact)
                foreach (var jaw in jaws)
                    jaw.localPosition = jaw.forward * (-1.64f * compressionRatio * compressionRatio);
            if (compression != null)
            {
                float thrust = dropping ? (charged ? .81f : .54f) + compressionRatio : .0f;
                if (charged && !secondContact && !dropping) thrust = .49f;
                compression.gameObject.SetActive(thrust > .01f);
                compression.transform.localScale = new Vector3(1f, thrust, 1f);
            }
            for (int i=0;i<2;i++)
            {
                float x=(i==0?-1:1)*.21f;
                Span(hoist[i],new Vector3(x,height+2.93f,0),new Vector3(x,35f,0),.058f);
            }
        }

        internal void Contact(bool second, float radius, bool hit)
        {
            firstContact = true;
            secondContact = second;
            Travel(0, second);
            brackets.gameObject.SetActive(false);
            footprint.Hide();
            if (second) outer.gameObject.SetActive(false);
            else if (outer.gameObject.activeSelf)
                FoundryFloor.Tint(aftershock, pigment, new Color(1f, .44f, .075f, .93f), 0, 1.8f);
            if (hit) deck.Strike(rig.position, radius, second);
        }

        internal void AgeMark(float dt)
        {
            deck.Animate(dt);
        }
        internal void HideTarget()
        {
            target.gameObject.SetActive(false);
            brackets.gameObject.SetActive(true);
            lastSight = Vector3.positiveInfinity;
        }
        internal void Finish() { rig.gameObject.SetActive(false); HideTarget(); }
    }
}
