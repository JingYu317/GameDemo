using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightShift.Editor
{
    internal static class RecoveredDemoBuild
    {
        private const string ScenePath = "Assets/Demo/Scenes/NightShiftDemo.unity";
        private const string RenderingFolder = "Assets/Demo/Rendering";
        private const string ResourceMaterialFolder = "Assets/Demo/Resources/RenderMaterials";
        private const string PipelinePath = RenderingFolder + "/NightShiftPipeline.asset";
        private const string RendererPath = RenderingFolder + "/NightShiftRenderer.asset";

        [InitializeOnLoadMethod]
        private static void ConfigureOnFirstImport()
        {
            EditorApplication.delayCall += () =>
            {
                if (GraphicsSettings.defaultRenderPipeline == null &&
                    AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                {
                    ConfigureRendering();
                }
            };
        }

        [MenuItem("失控车间/构建 Windows 试玩")]
        public static void BuildWindows() => BuildPlayerTo("Build/Windows/NightShiftScrapper.exe");

        [MenuItem("失控车间/构建精修试玩")]
        public static void BuildPolishedWindows() => BuildPlayerTo("Build/Polished/NightShiftScrapper.exe");

        [MenuItem("失控车间/构建自绘界面试玩")]
        public static void BuildFoundryWindows() => BuildPlayerTo("Build/Foundry/NightShiftScrapper.exe");

        [MenuItem("失控车间/构建夜班调度试玩")]
        public static void BuildDispatchWindows()
        {
            SetStandaloneIcon();
            BuildPlayerTo("Build/Dispatch/失控车间.exe");
        }

        [MenuItem("失控车间/构建实战界面试玩")]
        public static void BuildCombatWindows()
        {
            SetStandaloneIcon();
            BuildPlayerTo("Build/CombatHud/失控车间.exe");
        }

        [MenuItem("失控车间/构建限时回收试玩")]
        public static void BuildRecoveryWindows()
        {
            SetStandaloneIcon();
            BuildPlayerTo("Build/Recovery/失控车间.exe");
        }

        [MenuItem("失控车间/构建断电抢运试玩")]
        public static void BuildBreakoutWindows()
        {
            SetStandaloneIcon();
            BuildPlayerTo("Build/Breakout/失控车间.exe");
        }

        [MenuItem("失控车间/构建机修版试玩")]
        public static void BuildMillWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/Mill/失控车间.exe");
        }

        [MenuItem("失控车间/构建车间版试玩")]
        public static void BuildWorkshopWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/Workshop/失控车间.exe");
        }

        [MenuItem("失控车间/构建动态车间试玩")]
        public static void BuildLiveBayWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/LiveBay/失控车间.exe");
        }

        [MenuItem("失控车间/构建调度界面试玩")]
        public static void BuildWorkshopUiWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/WorkshopUI/失控车间.exe");
        }

        [MenuItem("失控车间/构建厂区选关试玩")]
        public static void BuildDispatchCinemaWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/DispatchCinema/失控车间.exe");
        }

        [MenuItem("失控车间/构建自绘调度台试玩")]
        public static void BuildControlDeskWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/ControlDesk/失控车间.exe");
        }

        [MenuItem("失控车间/构建货叉改装与战斗试玩")]
        public static void BuildFoundryCombatWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/FoundryCombat/失控车间.exe");
        }

        [MenuItem("失控车间/构建分料闸试玩")]
        public static void BuildPrecisionYardWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/PrecisionYard/失控车间.exe");
        }

        [MenuItem("失控车间/构建战斗精修版")]
        public static void BuildImpactPassWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/ImpactPass/失控车间.exe");
        }

        [MenuItem("失控车间/构建首捆加急工单版")]
        public static void BuildYardShiftWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/YardShift/失控车间.exe");
        }

        [MenuItem("失控车间/构建整班作业版")]
        public static void BuildNightRunWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/NightRun/失控车间.exe");
        }

        [MenuItem("失控车间/构建拆件委托版")]
        public static void BuildBreakerYardWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/BreakerYard/失控车间.exe");
        }

        [MenuItem("失控车间/构建九站主线版")]
        public static void BuildLongShiftWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/LongShift/失控车间.exe");
        }

        [MenuItem("失控车间/构建熔铁吊场版")]
        public static void BuildReflowWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/Reflow/失控车间.exe");
        }

        [MenuItem("Night Shift/Build Moving Bridge Windows")]
        public static void BuildMovingBridgeWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/MovingBridge/失控车间.exe");
        }

        [MenuItem("Night Shift/Build Foundry Finish Windows")]
        public static void BuildFoundryFinishWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/FoundryFinish/失控车间.exe");
        }

        public static void BuildCampaignWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/Campaign30/失控车间.exe");
        }

        public static void BuildFactoryChallengeWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/FactoryChallenge/失控车间.exe");
        }

        public static void BuildFoundryOverhaulWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/FoundryOverhaul/失控车间.exe");
        }

        public static void BuildNightCrewWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/NightCrew/失控车间.exe");
        }

        public static void BuildShiftResultsWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/CampaignResults/失控车间.exe");
        }

        public static void BuildWorkshopProgressWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/WorkshopProgress/失控车间.exe");
        }

        public static void BuildUpgradeBenchWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/PartsWorkshop/失控车间.exe");
        }

        public static void BuildDayShiftWindows()
        {
            SetStandaloneIcon("MillAppIcon");
            BuildPlayerTo("Build/DayShift/失控车间.exe");
        }

        private static void SetStandaloneIcon(string name = "LastShiftIcon")
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(RenderingFolder + "/" + name + ".png");
            if (icon == null) return;
            int slots = PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Standalone).Length;
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Standalone, Enumerable.Repeat(icon, slots).ToArray());
        }

        public static void BuildLobbyBatch() => BuildPlayerTo("Build/Daylight/Workshop.exe");
        public static void BuildZenithBatch() => BuildPlayerTo("Build/Zenith06/Workshop.exe");
        public static void BuildPrismBatch() => BuildPlayerTo("Build/Prism05/Workshop.exe");
        public static void BuildAeroBatch() => BuildPlayerTo("Build/Aero04/Workshop.exe");
        public static void BuildArthroBatch() => BuildPlayerTo("Build/Arthro03/Workshop.exe");
        public static void BuildForgeBatch() => BuildPlayerTo("Build/Forge02/Workshop.exe");
        public static void BuildBeasts() => BuildPlayerTo("Build/Beasts01/Workshop.exe");

        public static void BuildPlants() => BuildPlayerTo("Build/Plants30/Workshop.exe");

        private static void BuildPlayerTo(string relativePath)
        {
            if (GraphicsSettings.defaultRenderPipeline == null)
                ConfigureRendering();

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
                throw new InvalidOperationException("Enable at least one scene in Build Settings.");

            string output = Path.GetFullPath(relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Windows build {report.summary.result}: {report.summary.totalErrors} errors");
            }

            Debug.Log($"NightShift build succeeded: {output}");
        }

        private static void ConfigureRendering()
        {
            EnsureFolder(RenderingFolder);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.renderingMode = RenderingMode.ForwardPlus;
                AssetDatabase.CreateAsset(renderer, RendererPath);
                var overlay = ScriptableObject.CreateInstance<FoundryOverlayPass>();
                overlay.name = "Foundry Overlay";
                AssetDatabase.AddObjectToAsset(overlay, renderer);
                renderer.rendererFeatures.Add(overlay);
                EditorUtility.SetDirty(renderer);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.supportsCameraDepthTexture = true;
                pipeline.supportsCameraOpaqueTexture = true;
                pipeline.shadowDistance = 50f;
                pipeline.shadowCascadeCount = 4;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            // Runtime geometry selects these shaders by name, which doesn't make a build dependency.
            EnsureFolder(ResourceMaterialFolder);
            SaveShaderReference("Lit", "Universal Render Pipeline/Lit");
            SaveShaderReference("Unlit", "Universal Render Pipeline/Unlit");
            GraphicsSettings.defaultRenderPipeline = pipeline;

            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void SaveShaderReference(string name, string shaderName)
        {
            string path = $"{ResourceMaterialFolder}/{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"Missing shader: {shaderName}");
            AssetDatabase.CreateAsset(new Material(shader), path);
        }
    }
}
