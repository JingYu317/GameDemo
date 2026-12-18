using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift
{
    internal sealed class FoundryFxSurface : MonoBehaviour
    {
        private static readonly int Atlas = Shader.PropertyToID("_FxAtlas");
        private static Material exhaust;
        internal static Material ExhaustMaterial
        {
            get
            {
                if (exhaust != null) return exhaust;
                var shader = Resources.Load<Shader>("MillExhaust");
                if (shader == null) return null;
                exhaust = new Material(shader) { name = "Foundry exhaust" };
                BindArt(exhaust);
                return exhaust;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetExhaust()
        {
            if (exhaust != null) Destroy(exhaust);
            exhaust = null;
        }

        internal Mesh Mesh { get; private set; }
        internal MeshRenderer Renderer { get; private set; }

        internal static void BindArt(Material material)
        {
            if (material.HasProperty(Atlas))
                material.SetTexture(Atlas, Resources.Load<Texture2D>("NightShift/Effects/FoundryFxAtlas"));
        }

        internal static FoundryFxSurface Create(Transform parent, string name, Material material)
        {
            var part = ShiftWorld.Node(parent, name, Vector3.zero).gameObject.AddComponent<FoundryFxSurface>();
            part.Mesh = new Mesh { name = name };
            part.Mesh.MarkDynamic();
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
            part.Renderer = part.gameObject.AddComponent<MeshRenderer>();
            part.Renderer.sharedMaterial = material;
            part.Renderer.shadowCastingMode = ShadowCastingMode.Off;
            part.Renderer.receiveShadows = false;
            return part;
        }

        private void OnDestroy() => Destroy(Mesh);
    }
}
