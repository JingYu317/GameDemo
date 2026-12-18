using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    // Triangles sit flat on the deck. Rays are sampled once at contact and reused throughout the wave.
    internal sealed class GroundPressure : MonoBehaviour
    {
        internal enum Form { Detonation, Pulse, Stamp, Warning }

        private const int Sectors = 64;
        private const int Profile = 4;
        private const int CrestStart=(Sectors+1)*Profile;
        private const int Petals=32;
        private const int Size=CrestStart+Petals*6;
        private bool raised;
        private static readonly int EffectForm = Shader.PropertyToID("_EffectForm");
        private readonly Vector3[] spokes = new Vector3[Sectors + 1];
        private readonly float[] reach = new float[Sectors + 1];
        private readonly Vector3[] vertices = new Vector3[Size];
        private readonly Color[] colors = new Color[Size];
        private readonly MaterialPropertyBlock finish = new MaterialPropertyBlock();
        private Mesh mesh;
        private MeshRenderer surface;
        private Color tint;
        private float radius, age, sweepTime, falloff;
        private bool followsSkillClock;
        private Form form;

        internal static GroundPressure Create(Transform host, Material material)
        {
            var pressure = ShiftWorld.Node(host, "Deck pressure", Vector3.zero).gameObject.AddComponent<GroundPressure>();
            pressure.mesh = new Mesh { name = "Wall-clipped pressure strip" };
            pressure.mesh.MarkDynamic();
            var uv = new Vector2[pressure.vertices.Length];
            var indices = new int[Sectors * (Profile - 1) * 6+Petals*12];
            for (int i = 0; i <= Sectors; i++)
            {
                float phase = i / (float)Sectors;
                float angle = phase * Mathf.PI * 2;
                pressure.spokes[i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                int p = i * Profile;
                uv[p] = new Vector2(phase, 0f);
                uv[p + 1] = new Vector2(phase, .48f);
                uv[p + 2] = new Vector2(phase, .81f);
                uv[p + 3] = new Vector2(phase, 1f);
                if (i == Sectors) continue;
                for (int row = 0; row < Profile - 1; row++)
                {
                    int a = p + row, b = a + Profile;
                    int n = (i * (Profile - 1) + row) * 6;
                    indices[n] = a;
                    indices[n + 1] = a + 1;
                    indices[n + 2] = b;
                    indices[n + 3] = b;
                    indices[n + 4] = a + 1;
                    indices[n + 5] = b + 1;
                }
            }
            for(int i=0;i<Petals;i++)
            {
                int first=CrestStart+i*6;
                float x=(2*i+.5f)/Sectors;
                int at=Sectors*(Profile-1)*6+i*12;
                for(int j=0;j<3;j++)
                {
                    float t=j==0?.18f:j==1?.72f:.91f;
                    uv[first+j*2]=new Vector2(x-.014f,t);
                    uv[first+j*2+1]=new Vector2(x+.014f,t);
                    if(j==2)continue;
                    int a=first+2*j;
                    indices[at++]=a; indices[at++]=a+2; indices[at++]=a+1;
                    indices[at++]=a+1; indices[at++]=a+2; indices[at++]=a+3;
                }
            }
            pressure.mesh.vertices = pressure.vertices;
            pressure.mesh.uv = uv;
            pressure.mesh.SetTriangles(indices, 0, false);
            pressure.surface = pressure.gameObject.AddComponent<MeshRenderer>();
            pressure.surface.sharedMaterial = material;
            pressure.surface.shadowCastingMode = ShadowCastingMode.Off;
            pressure.surface.receiveShadows = false;
            pressure.gameObject.AddComponent<MeshFilter>().sharedMesh = pressure.mesh;
            pressure.gameObject.SetActive(false);
            return pressure;
        }

        internal void Begin(Vector3 origin, Color color, float range, float travel = .2f, float linger = .18f,
            bool followsSkillClock = false, Form form = Form.Detonation)
        {
            transform.position = new Vector3(origin.x, .105f, origin.z);
            tint = color;
            radius = range;
            sweepTime = travel;
            falloff = linger;
            this.followsSkillClock = followsSkillClock;
            if(raised)System.Array.Clear(vertices,CrestStart,Size-CrestStart);
            raised=form==Form.Pulse || form==Form.Stamp;
            this.form = form;
            finish.SetFloat(EffectForm, (float)form);
            surface.SetPropertyBlock(finish);
            age = 0;
            SampleCover(origin);
            mesh.bounds = new Bounds(Vector3.up * 1f, new Vector3(2 * range + .4f, 3.4f, 2 * range + .4f));
            Shape(form == Form.Warning ? radius : Mathf.Min(.43f, range * .24f), 1f);
            gameObject.SetActive(true);
        }

        internal void ChargeWarning(Vector3 origin, Color color, float range) =>
            Begin(origin, color, range, followsSkillClock: true, form: Form.Warning);

        internal void RaiseWarning(float charge) => Shape(radius, Mathf.Lerp(.52f, .90f, Mathf.SmoothStep(0, 1, charge)));

        internal void SampleCover(Vector3 origin)
        {
            for (int i = 0; i < Sectors; i++)
                reach[i] = Clip(origin, spokes[i], radius);
            reach[Sectors] = reach[0];
        }

        internal static float Clip(Vector3 origin, Vector3 direction, float distance)
        {
            return Physics.Raycast(origin, direction, out RaycastHit wall, distance, -1, QueryTriggerInteraction.Ignore)
                ? Mathf.Max(0, wall.distance - .026f) : distance;
        }

        internal static float ReachAt(float fraction)
        {
            float t = 1 - Mathf.Clamp01(fraction);
            return 1 - t * t;
        }

        private void Update()
        {
            if (!followsSkillClock) Draw(age + Time.deltaTime);
        }

        internal void Draw(float seconds)
        {
            age = seconds;
            float strength = 1f - Mathf.Clamp01((age - sweepTime) / falloff);
            if (strength <= 0)
            {
                Hide();
                return;
            }
            Shape(Mathf.Max(Mathf.Min(.43f, radius * .24f), radius * ReachAt(age / sweepTime)), strength);
        }

        private void Shape(float distance, float strength)
        {
            bool warning = form == Form.Warning;
            bool pulse = form == Form.Pulse;
            float thickness = warning ? Mathf.Min(radius * .63f, 1.12f) : Mathf.Lerp(.51f, form == Form.Stamp ? 1.34f : pulse ? 1.68f : .96f, distance / radius);
            float height = form == Form.Stamp ? .72f : pulse ? .81f : .40f;
            for (int i = 0; i <= Sectors; i++)
            {
                float edge = Mathf.Min(distance, reach[i]);
                float tail = Mathf.Max(0, Mathf.Min((warning ? edge : distance) - thickness, edge));
                float phase = i * Mathf.PI * 2 / Sectors;
                float fracture = .72f + .16f * Mathf.Sin(phase * 7f + 1.3f) + .12f * Mathf.Cos(phase * 13f);
                float ridge = warning ? 0f : height * fracture * strength * Mathf.Clamp01((edge - tail) * 1.6f);
                // The outer edge follows the actual damage sweep. Roll the wake under
                // it in uneven lobes, preserving gaps left by the cover samples.
                float surge = pulse ? .50f + .31f * Mathf.Sin(phase * 5 - age * 8) + .19f * Mathf.Cos(phase * 9 + age * 13) : 1f;
                if (pulse)
                {
                    tail = Mathf.Lerp(edge, tail, .46f + .54f * surge);
                    ridge *= .37f + surge * 1.18f;
                }
                int p = i * Profile;
                vertices[p] = spokes[i] * tail;
                vertices[p + 1] = spokes[i] * Mathf.Lerp(tail, edge, .48f) + Vector3.up * ridge * .28f;
                vertices[p + 2] = spokes[i] * Mathf.Lerp(tail, edge, .81f) + Vector3.up * ridge;
                vertices[p + 3] = spokes[i] * edge;
                Color band = tint;
                float wallFade = warning ? 1f : 1f - Mathf.SmoothStep(0, 1, (distance - edge) / thickness);
                band.a *= strength * Mathf.Clamp01(edge * 2.6f) * wallFade;
                if (pulse)
                {
                    colors[p] = new Color(.013f, .095f, .16f, band.a * .33f);
                    colors[p+1] = new Color(.014f, .46f, .61f, band.a * (.46f + surge * .52f));
                    colors[p+2] = new Color(.18f + surge * .44f, .99f, 1.14f, band.a * (.56f + surge * .44f));
                    colors[p+3] = new Color(.07f, .78f, .86f, band.a);
                }
                else for (int row = 0; row < Profile; row++) colors[p + row] = band;
            }
            if(raised)
            {
                float phase=age/sweepTime;
                float cool=Mathf.Clamp01((age-sweepTime)/falloff);
                for(int j=0;j<Petals;j++)
                {
                    int k=2*j, index=CrestStart+j*6;
                    float seed=(j*17%31)/31f;
                    Vector3 d=spokes[k], side=new Vector3(-d.z,0,d.x);
                    float cap=Mathf.Min(reach[k],Mathf.Min(reach[(k+1)%Sectors],reach[(k+Sectors-1)%Sectors]));
                    float end=Mathf.Min(distance,cap);
                    float life=Mathf.Clamp01((age-.036f*seed)/(sweepTime+falloff*(.44f+.52f*seed)));
                    float launch=Mathf.Sin(life*Mathf.PI);
                    float weight=(j%3==0?1:.55f)*(.76f+.45f*seed);
                    float lift=launch*weight*Mathf.Min(pulse?1.32f:2.32f,end*.73f);
                    float slide=pulse?.99f:.62f+.22f*seed+.14f*life;
                    float r=end*slide;
                    float width=Mathf.Min((pulse?.52f:.61f)*weight,r*.115f);
                    float a=strength*Mathf.Clamp01(phase*6)*Mathf.Clamp01((cap-distance+.85f)*1.18f)*Mathf.Clamp01((1-life)*5);
                    Vector3 toe=d*Mathf.Max(0,r-1.35f*weight)+Vector3.up*.06f;
                    Vector3 crown=d*(r*.86f)+Vector3.up*(lift*.64f+.09f);
                    Vector3 tip=d*r+Vector3.up*(lift+.11f)+side*((seed-.5f)*width*(pulse?2.7f:1f));
                    vertices[index]=toe-side*width*.42f;
                    vertices[index+1]=toe+side*width*.42f;
                    vertices[index+2]=crown-side*width;
                    vertices[index+3]=crown+side*width;
                    vertices[index+4]=tip-side*width*.09f;
                    vertices[index+5]=tip+side*width*.09f;
                    Color ember=pulse?new Color(.06f,1.16f,1.8f):new Color(2.2f,.53f,.07f);
                    Color glow=pulse?new Color(1.16f,2.35f,2.7f):new Color(2.7f,1.83f,.52f);
                    ember.a=a*1.8f;
                    glow.a=a*(1-cool)*2.1f;
                    colors[index]=colors[index+1]=new Color(.14f,.1f,.065f,a*.6f);
                    colors[index+2]=colors[index+3]=ember;
                    colors[index+4]=colors[index+5]=glow;
                }
            }
            mesh.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetColors(colors);
        }

        internal void Hide() => gameObject.SetActive(false);

        private void OnDestroy() => Destroy(mesh);
    }
}
