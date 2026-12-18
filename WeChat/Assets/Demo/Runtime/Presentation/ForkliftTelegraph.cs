using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    internal sealed class ForkliftTelegraph
    {
        private readonly GameObject root;
        private readonly Mesh mesh;
        private readonly Material tape;
        private static readonly int Progress = Shader.PropertyToID("_Lock");
        private const int Rays = 32;

        internal ForkliftTelegraph(Transform parent)
        {
            root = new GameObject("Fork path");
            root.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Projected fork path" };
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            tape = new Material(Resources.Load<Shader>("ForkliftTape"));
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = tape;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Hide();
        }

        private void Place(Vector3 start, Vector3 direction, bool sector)
        {
            root.transform.SetPositionAndRotation(start + Vector3.up * .14f, Quaternion.LookRotation(direction));
            mesh.Clear();
            tape.SetFloat("_Fan", sector ? 1 : 0);
            Animate(0);
            root.SetActive(true);
        }

        internal void Lane(Vector3 start, Vector3 direction, float length, float halfWidth)
        {
            Place(start, direction, false);
            mesh.vertices = new[] { new Vector3(-halfWidth,0,0), new Vector3(halfWidth,0,0),
                new Vector3(-halfWidth,0,length), new Vector3(halfWidth,0,length) };
            mesh.uv = new[] { new Vector2(-1,0), new Vector2(1,0), new Vector2(-1,1), new Vector2(1,1) };
            mesh.triangles = new[] { 0,2,1, 2,3,1 };
        }

        internal void Fan(Vector3 start, Vector3 direction, float radius, float halfAngle)
        {
            Place(start, direction, true);
            var points = new Vector3[(Rays+1)*2];
            var uvs = new Vector2[points.Length];
            var tris = new int[Rays*6];
            for (int i = 0; i <= Rays; i++)
            {
                float fraction = 2f*i/Rays-1;
                Vector3 ray = Quaternion.AngleAxis(fraction*halfAngle,Vector3.up)*Vector3.forward;
                float reach = radius;
                if (Physics.Raycast(start+Vector3.up*.7f,root.transform.TransformDirection(ray),out RaycastHit hit,radius,~0,QueryTriggerInteraction.Ignore))
                    reach = Mathf.Max(.21f,hit.distance-.05f);
                int n = i*2;
                points[n] = ray*.2f; points[n+1] = ray*reach;
                uvs[n] = new Vector2(fraction,0); uvs[n+1] = new Vector2(fraction,1);
                if (i == Rays) continue;
                int t = i*6;
                tris[t]=n; tris[t+1]=n+1; tris[t+2]=n+2;
                tris[t+3]=n+2; tris[t+4]=n+1; tris[t+5]=n+3;
            }
            mesh.vertices=points; mesh.uv=uvs; mesh.triangles=tris;
        }

        internal void Animate(float progress) => tape.SetFloat(Progress, Mathf.Clamp01(progress));
        internal void Hide() { if (root != null) root.SetActive(false); }
        internal void Dispose() { Object.Destroy(mesh); Object.Destroy(tape); if(root!=null) Object.Destroy(root); }
    }
}
