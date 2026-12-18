using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// Loads Poly Haven CC0 AAA scanned PBR 3D models & 2K hangar concrete floor textures,
    /// upgrading their materials cleanly to URP/Lit PBR with Albedo + Normal + Emission maps.
    /// </summary>
    internal static class AaaWorkshopProps
    {
        private static readonly Dictionary<string, Material> cachedMaterials = new Dictionary<string, Material>();
        private static readonly Dictionary<int, Material> hangarFloorMats = new Dictionary<int, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache()
        {
            cachedMaterials.Clear();
            hangarFloorMats.Clear();
        }

        private static Shader GetUrpLit()
        {
            return Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                ?? Shader.Find("Standard");
        }

        internal static GameObject CreateAaaHangarFloor(Transform parent, float width, float depth, float y, int theme = 0)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = $"IndustrialFactoryFloor_T{theme}";
            Object.Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, y, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(width, depth, 1f);

            int tKey = Mathf.Clamp(theme, 0, 7);
            if (!hangarFloorMats.TryGetValue(tKey, out Material floorMat) || floorMat == null)
            {
                floorMat = new Material(GetUrpLit());
                var diff = Resources.Load<Texture2D>($"NightShift/AAA/Textures/Floors/Floor_Theme{tKey}");
                Vector2 tiling = new Vector2(width / 14.0f, depth / 14.0f);
                if (diff != null)
                {
                    diff.wrapMode = TextureWrapMode.Repeat;
                    floorMat.SetTexture("_BaseMap", diff);
                    floorMat.SetTextureScale("_BaseMap", tiling);
                    floorMat.mainTexture = diff;
                    floorMat.mainTextureScale = tiling;
                }
                floorMat.SetColor("_BaseColor", new Color(0.92f, 0.90f, 0.88f, 1f));
                floorMat.SetFloat("_Smoothness", (tKey == 1 || tKey == 3 || tKey == 7) ? 0.28f : 0.16f);
                floorMat.SetFloat("_Metallic", (tKey == 1 || tKey == 7) ? 0.22f : 0.04f);
                hangarFloorMats[tKey] = floorMat;
            }

            var rend = quad.GetComponent<Renderer>();
            rend.sharedMaterial = floorMat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return quad;
        }

        internal static Material GetModelPbrMaterial(string modelName, float smoothness = 0.42f, float metallic = 0.25f)
        {
            if (cachedMaterials.TryGetValue(modelName, out Material existing) && existing != null)
                return existing;

            var mat = new Material(GetUrpLit());
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            Texture2D[] textures = Resources.LoadAll<Texture2D>("NightShift/AAA/Models/" + modelName + "/textures");
            Texture2D diff = null, norm = null, em = null;
            for (int i = 0; i < textures.Length; i++)
            {
                string n = textures[i].name.ToLowerInvariant();
                if (diff == null && (n.Contains("diff") || n.Contains("albedo") || n.Contains("base")))
                    diff = textures[i];
                else if (norm == null && n.Contains("nor"))
                    norm = textures[i];
                else if (em == null && n.Contains("em"))
                    em = textures[i];
            }

            if (diff != null)
            {
                mat.SetTexture("_BaseMap", diff);
                mat.mainTexture = diff;
            }
            if (norm != null)
            {
                mat.SetTexture("_BumpMap", norm);
                mat.SetFloat("_BumpScale", 0.9f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (em != null)
            {
                mat.SetTexture("_EmissionMap", em);
                mat.SetColor("_EmissionColor", Color.white * 2.2f);
                mat.EnableKeyword("_EMISSION");
            }

            cachedMaterials[modelName] = mat;
            return mat;
        }

        /// <summary>
        /// Spawns a Poly Haven AAA FBX model scaled to targetHeight (in metres), grounded flush at Y=0,
        /// with URP/Lit PBR material and optional BoxCollider.
        /// </summary>
        internal static Transform Spawn(Transform parent, string modelName, Vector3 position, Quaternion rotation,
            float targetHeight, bool addCollider = true, float smoothness = 0.42f, float metallic = 0.25f)
        {
            var prefab = Resources.Load<GameObject>("NightShift/AAA/Models/" + modelName + "/" + modelName);
            if (prefab == null) return null;

            GameObject host = new GameObject("AAA_" + modelName);
            host.transform.SetParent(parent, false);
            host.transform.localPosition = position;
            // Measure local bounds at identity rotation first so rotated props never get huge bloated AABB colliders!
            host.transform.localRotation = Quaternion.identity;

            GameObject inst = Object.Instantiate(prefab, host.transform);
            inst.transform.localPosition = Vector3.zero;
            // Keep the imported FBX axis correction. The host carries the requested world yaw.
            inst.transform.localScale = Vector3.one;

            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.Destroy(c);

            Material pbr = GetModelPbrMaterial(modelName, smoothness, metallic);
            var renderers = inst.GetComponentsInChildren<Renderer>();
            Bounds combined = new Bounds();
            bool hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                int matCount = Mathf.Max(1, r.sharedMaterials.Length);
                var mats = new Material[matCount];
                for (int m = 0; m < matCount; m++) mats[m] = pbr;
                r.sharedMaterials = mats;
                if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                else combined.Encapsulate(r.bounds);
            }

            if (hasBounds && combined.size.y > 0.001f)
            {
                float s = targetHeight / combined.size.y;
                inst.transform.localScale = Vector3.one * s;
                float minYOffset = (combined.min.y - host.transform.position.y) * s;
                inst.transform.localPosition = new Vector3(0f, -minYOffset, 0f);

                if (addCollider)
                {
                    var box = host.AddComponent<BoxCollider>();
                    Vector3 sz = combined.size * s;
                    // Tightly hug the visible mesh footprint (0.68x X/Z) so there are ZERO invisible air walls!
                    box.size = new Vector3(Mathf.Max(0.32f, sz.x * 0.68f), Mathf.Max(0.8f, sz.y), Mathf.Max(0.32f, sz.z * 0.68f));
                    Vector3 localCenter = (combined.center - host.transform.position) * s;
                    box.center = new Vector3(localCenter.x, box.size.y * 0.5f, localCenter.z);
                }
            }
            host.transform.localRotation = rotation;
            return host.transform;
        }
    }
}
