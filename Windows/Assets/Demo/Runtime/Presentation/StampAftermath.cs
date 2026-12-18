using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    // Steel peeled up by the die. The ground scars and tumbling fragments share one draw,
    // even when the player has disabled camera shake and large fire plumes.
    internal sealed class StampAftermath : MonoBehaviour
    {
        private const int Shards = 15;
        private readonly Vector3[] rays = new Vector3[Shards];
        private readonly float[] reach = new float[Shards];
        private readonly List<Vector3> vertices = new List<Vector3>(Shards * 80);
        private readonly List<Color> colors = new List<Color>(Shards * 80);
        private readonly List<int> indices = new List<int>(Shards * 120);
        private readonly Color oxide = new Color(.075f,.042f,.035f);
        private readonly Color carbon = new Color(.023f,.018f,.016f);
        private float age;
        private bool hot;
        private Mesh mesh;
        private Material finish;

        internal void Initialize()
        {
            gameObject.SetActive(false);
            var shader = Resources.Load<Shader>("VfxParticleAlpha");
            if (shader == null) return;
            finish = new Material(shader) {name = "Split steel and slag"};
            mesh = new Mesh {name = "Torn deck and airborne fragments"};
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = gameObject.AddComponent<MeshRenderer>();
            surface.sharedMaterial = finish;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
        }

        internal void Strike(Vector3 at, float radius, bool second)
        {
            if (mesh == null) return;
            transform.position = at;
            hot = second;
            age = 0;
            gameObject.SetActive(true);
            for (int i = 0; i < Shards; i++)
            {
                float skew = Noise(i);
                float angle = (i + skew * .71f + (hot ? .44f : 0f)) * 2f * Mathf.PI / Shards;
                rays[i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                reach[i] = GroundPressure.Clip(at + Vector3.up * .72f, rays[i], radius) - .14f;
            }
            Animate(0);
        }

        internal void Animate(float dt)
        {
            if (!gameObject.activeSelf) return;
            age += dt;
            if (age >= 1.34f) { gameObject.SetActive(false); return; }
            vertices.Clear();
            colors.Clear();
            indices.Clear();
            Impression();
            for (int i = 0; i < Shards; ++i)
            {
                float local = age - i % 4 * .012f;
                if (reach[i] < .85f || local < 0f) continue;
                Tear(i, local);
            }
            mesh.Clear();
            if (vertices.Count == 0) return;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
        }

        private static float Noise(int i) => Mathf.Repeat(Mathf.Sin((i+13)*117.33f)*4105.723f,1f);

        // Uneven, heat-stained recess under the actual die. The silhouette stays after the hoist retracts.
        private void Impression()
        {
            float cooling=1f-Mathf.SmoothStep(0f,1f,(age-.045f)/(hot?.73f:.47f));
            float fade=1f-Mathf.SmoothStep(0f,1f,(age-.52f)/.80f);
            float front=1f-Mathf.Pow(1f-Mathf.Clamp01((age+.012f)/.22f),3f);
            float steam=1f-Mathf.SmoothStep(0f,1f,(age-.04f)/.34f);
            Vector3 origin=Vector3.up*.074f;
            Color pit=Color.Lerp(new Color(.022f,.026f,.035f),new Color(.48f,.065f,.006f),cooling);
            pit.a=.8f*fade;
            for(int i=0;i<Shards;i++)
            {
                int j=(i+1)%Shards;
                if(reach[i]<=.28f || reach[j]<=.28f) continue;
                Vector3 a = rays[i]*Mathf.Min(1.12f+.61f*Noise(i+21),reach[i]*.7f);
                Vector3 b = rays[j]*Mathf.Min(1.12f+.61f*Noise(j+21),reach[j]*.7f);
                Vector3 c = rays[i]*(reach[i]*(.78f+.21f*Noise(i+5)));
                Vector3 d = rays[j]*(reach[j]*(.78f+.21f*Noise(j+5)));
                Color rim=Color.Lerp(carbon,new Color(2.42f,.62f,.055f),cooling*(.5f+.46f*Noise(i+77)));
                rim.a=fade*.92f;
                Color ash=new Color(.036f,.018f,.02f,.48f*fade);
                Color shade=new Color(.014f,.014f,.022f,0);
                Face(origin,origin,origin+a*.93f,origin+b*.93f,pit,pit,ash,ash);
                Face(origin+a*.93f,origin+b*.93f,origin+a,origin+b,ash,ash,rim,rim);
                Face(origin+a,origin+b,origin+c,origin+d,rim,rim,shade,shade);
                if (steam<=.001f) continue;
                Vector3 crown=Vector3.up*steam*front*(hot?.86f:.51f);
                Vector3 curl=Vector3.up*steam*front*(.4f+Noise(i+25)*1.45f);
                Vector3 jcurl=Vector3.up*steam*front*(.4f+Noise(j+25)*1.45f);
                Vector3 p = origin+front*c, q=origin+front*d;
                Color flame=new Color(3.8f,1.2f,.13f,steam*(hot?.62f:.45f));
                Color smoke=new Color(.86f,.39f,.088f,steam*.24f);
                Color mist=new Color(.42f,.27f,.15f,0);
                Face(origin+c*front*.47f,origin+d*front*.47f,p,q,smoke,smoke,flame,flame);
                Face(p,q,p+crown*.44f,q+crown*.44f,flame,flame,smoke,smoke);
                Face(p+crown*.44f,q+crown*.44f,p+curl,q+jcurl,smoke,smoke,mist,mist);
            }
        }

        private void Tear(int i, float t)
        {
            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / .155f), 3f);
            float fade = 1f - Mathf.SmoothStep(0, 1, (age - .61f) / .73f);
            float heat = 1f - Mathf.SmoothStep(0, 1, (t - .09f) / (hot ? .79f : .46f));
            Color edge = Color.Lerp(oxide, hot ? new Color(2.6f,.49f,.04f) : new Color(1.65f,.62f,.11f), heat);
            Color glow = Color.Lerp(edge, new Color(3.1f,1.73f,.53f), heat * heat);
            float width = (.112f + Noise(i+27)*.265f) * open;
            Vector3 dir = rays[i], side = Vector3.Cross(Vector3.up, dir);
            Vector3 start = Vector3.up * .087f + dir * (.22f * reach[i]);
            Vector3 tip = start + dir * ((.27f+.49f*Noise(i+45)) * reach[i] * open);
            Vector3 knee = Vector3.Lerp(start, tip, .29f+.45f*Noise(i+29)) + side * ((Noise(i+4)*2.3f-1.2f) * width);
            Vector3 rim = side * width * (i%3==0 ? .29f : .64f);
            Vector3 split = knee + rim * .31f;
            Color charred = carbon;
            charred.a = .8f * fade;
            Color cool = oxide;
            cool.a = .45f * fade;
            edge.a = glow.a = fade;
            // A torn, faceted recess instead of a uniform circle on the concrete.
            Face(start, knee - rim, knee + rim, tip, cool, charred, charred, cool);
            Face(start, split - rim * .63f, split, tip, cool, edge, glow, cool);
            Face(split, knee + rim, tip, tip, edge, charred, cool, cool);
            float u = Mathf.Clamp01(t / (.42f + i % 4 * .085f));
            float lift = 4f * u * (1f - u) * (hot ? 1.93f : 1.14f) * (.77f + i % 5 * .11f);
            float size = width * (1f - Mathf.SmoothStep(0,1,(u-.67f)/.33f));
            if (size <= 0f) return;
            Vector3 center = dir * (reach[i] * (.38f + .52f * (1 - (1 - u)*(1 - u)))) + Vector3.up * (.095f + lift);
            var spin = Quaternion.Euler(107f + u * (223 + i * 7), i * 53, u * (168 + i * 12));
            Vector3 across = spin * Vector3.right * size * .78f;
            Vector3 along = spin * Vector3.forward * size * (1f + i % 4 * .39f);
            Vector3 curl = spin * Vector3.up * size * .48f;
            Vector3 a = center - along - across, b = center + along - across * .54f;
            Vector3 c = center - along * .47f + across, d = center + along * .61f + across + curl;
            Color steel = Color.Lerp(new Color(.11f,.15f,.17f), new Color(.47f,.51f,.5f), Mathf.Abs(spin.w));
            var offset = new Vector3(.27f,-1f,.12f)*lift;
            Color shadow=new Color(.004f,.005f,.009f,.51f/(1f+lift));
            var foot = center+offset;
            Vector3 sx = dir*size, sz=side*size;
            Face(foot-sx-sz,foot+sx-sz,foot-sx+sz,foot+sx+sz,shadow,shadow,shadow,shadow);
            Face(a, b, c, d, steel, steel, carbon, oxide);
            Face(b, d, b + curl, d + curl * .42f, edge, glow, steel, glow);
            Face(a, b, a + curl * .5f, b + curl, carbon, steel, edge, glow);
        }

        private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            colors.Add(ca); colors.Add(cb); colors.Add(cc); colors.Add(cd);
            indices.Add(n); indices.Add(n+1); indices.Add(n+2);
            indices.Add(n+2); indices.Add(n+1); indices.Add(n+3);
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (finish != null) Destroy(finish);
        }
    }
}
