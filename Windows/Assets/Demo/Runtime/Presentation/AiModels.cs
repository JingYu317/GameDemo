using System.Collections.Generic;
using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// AI 生成模型（带烘焙贴图）的加载器。
    ///
    /// 与 MachineModels 的区别：MachineModels 走共享调色板，按材质名（Mill_*）
    /// 查表生成材质，全项目几十个模型共用同一批材质对象，能合批。
    /// AI 模型是「一张烘焙贴图 + 一个材质」，每个模型独占贴图，所以单独走一条路径，
    /// 不塞进调色板查表。
    ///
    /// 模型放在 Resources/NightShift/AI/ 下，材质名约定为 Mill_AI_&lt;名称&gt;。
    /// 找不到模型时返回 null，调用方回退到原有的代码拼装方案。
    /// </summary>
    internal static class AiModels
    {
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static Shader shader;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach (Material material in Materials.Values)
                if (material != null) Object.Destroy(material);
            Materials.Clear();
            shader = null;
        }

        /// <summary>模型是否可用（资源存在）。</summary>
        internal static bool Available(string name)
        {
            return Resources.Load<GameObject>("NightShift/AI/" + name) != null;
        }

        /// <summary>
        /// 载入 AI 模型并挂到 parent 下。找不到资源时返回 null。
        /// </summary>
        /// <param name="name">资源名，对应 Resources/NightShift/AI/&lt;name&gt;</param>
        /// <param name="parent">父节点</param>
        /// <param name="scale">统一缩放，用于把生成模型对齐到原有尺寸</param>
        /// <param name="fitTo">
        /// 可选：把模型整体缩放并平移，使它的包围盒中心落在 parent 原点、
        /// 最长边等于这个长度。AI 生成模型是标准化输出（约 1.9m 见方、中心在原点），
        /// 跟手工设定的尺寸对不上，所以接入时统一用这个对齐。
        /// </param>
        internal static Transform Build(string name, Transform parent, float fitTo = 0f)
        {
            var source = Resources.Load<GameObject>("NightShift/AI/" + name);
            if (source == null) return null;

            var pivot = new GameObject("AI_" + name).transform;
            pivot.SetParent(parent, false);

            var model = Object.Instantiate(source, pivot, false);
            if (fitTo > 0f && Fit(model.transform, fitTo))
            {
                // 缩放之后包围盒已经变了，重新取一次再把中心移到挂点。
                Bounds fitted = Measure(model.transform);
                model.transform.localPosition -= fitted.center * model.transform.localScale.x;
            }

            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    Material source2 = slots[i];
                    if (source2 == null) continue;
                    // FBX 导入时贴图会变成独立资源，需要在这里重新关联。
                    slots[i] = Finish(source2);
                }
                renderer.sharedMaterials = slots;
            }
            return pivot;
        }

        private static Material Finish(Material source)
        {
            string key = source.name;
            if (Materials.TryGetValue(key, out Material cached)) return cached;

            if (shader == null) shader = Resources.Load<Shader>("DispatchSurface");
            var material = new Material(shader) { name = key };
            // 贴图独立存放在 NightShift/AI/<模型名>.png，不依赖 FBX 内嵌
            // （Blender 导出的 FBX 不带贴图引用）。按模型名直接读资源更稳。
            string model = key.StartsWith("Mill_AI_") ? key.Substring("Mill_AI_".Length) : key;
            Texture map = Resources.Load<Texture2D>("NightShift/AI/" + model);
            if (map == null && source.mainTexture != null) map = source.mainTexture;
            if (map != null) material.SetTexture("_BaseMap", map);
            material.SetColor("_BaseColor", Color.white);
            // 生成模型自带烘焙光照和旧化，不要再叠加程序化磨损。
            material.SetFloat("_MachineFinish", 0f);
            material.SetFloat("_Wear", 0f);
            Materials.Add(key, material);
            return material;
        }

        /// <summary>模型在 parent 空间下的包围盒（忽略 parent 自身的缩放）。</summary>
        private static Bounds Measure(Transform model)
        {
            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        /// <summary>把模型最长边缩放到 length。返回是否做了调整。</summary>
        private static bool Fit(Transform model, float length)
        {
            Bounds bounds = Measure(model);
            float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (longest <= 0.0001f) return false;
            model.localScale = Vector3.one * (length / longest);
            return true;
        }
    }
}
