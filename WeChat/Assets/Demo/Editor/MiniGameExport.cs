#if TUANJIE_1_6_OR_NEWER
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift.Editor
{
    public static class MiniGameExport
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        public static void WeChat() => BuildMiniGame(true);
        public static void Douyin() => BuildMiniGame(false);

        public static void WebPreview()
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                target = BuildTarget.WebGL,
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = Output("WebPreview"),
                extraScriptingDefines = new[] { "NIGHTSHIFT_MINIGAME" }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Web preview failed to build.");
        }

        private static void BuildMiniGame(bool weChat)
        {
            string platform = weChat ? "WeChat" : "Douyin";
            string filter = weChat ? "weixin" : "douyin";
            var names = Enum.GetNames(typeof(MiniGameBuildSubtarget));
            Debug.Log("NightShift MiniGame subplatforms " + string.Join(", ", names));
            string match = names.FirstOrDefault(name => name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                weChat && name.IndexOf("wechat", StringComparison.OrdinalIgnoreCase) >= 0);
            if (match == null) throw new InvalidOperationException("Unavailable MiniGame subplatform " + platform);
            var subtarget = (MiniGameBuildSubtarget)Enum.Parse(typeof(MiniGameBuildSubtarget), match);

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.MiniGame, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.MiniGame, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.MiniGame, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            if (!weChat || Environment.GetEnvironmentVariable("NIGHTSHIFT_REUSE_WECHAT_BUILD") != "1")
            {
                PrepareMobileTextures();
                PrepareMobileAudio();
                PrepareMobileMeshes();
            }

            const string profileDirectory = "Assets/MiniGameProfiles";
            if (!AssetDatabase.IsValidFolder(profileDirectory)) AssetDatabase.CreateFolder("Assets", "MiniGameProfiles");
            string profileFile = profileDirectory + "/" + platform + ".asset";
            BuildProfile profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(profileFile);
            if (profile == null)
            {
                profile = BuildProfile.CreateInstance(BuildTarget.MiniGame, subtarget);
                AssetDatabase.CreateAsset(profile, profileFile);
            }

            var buildPath = typeof(BuildProfile).GetProperty("buildPath", Members).GetSetMethod(true);
            buildPath.Invoke(profile, new object[] { Output(platform) });
            object sdk = profile.miniGameSettings;
            Debug.Log("NightShift " + platform + " settings " + (sdk?.GetType().FullName ?? "missing"));
            if (sdk == null) throw new InvalidOperationException("Missing conversion SDK for " + platform);
            if (weChat) ConfigureWeChat(sdk);
            else ConfigureDouyin(sdk);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            BuildMiniGameError result = BuildPipeline.BuildMiniGame(profile, BuildOptions.None);
            Debug.Log("NightShift " + platform + " build result " + result);
            if (result != BuildMiniGameError.Succeeded)
                throw new InvalidOperationException(platform + " MiniGame export failed: " + result);
        }

        private static void ConfigureWeChat(object sdk)
        {
            if (sdk.GetType().Name == "DefaultWeChatMiniGameSettings")
                throw new InvalidOperationException("The WeChat adapter package has not registered its exporter.");
            Set(sdk, "m_AutomaticFillInstantGame", false);
            object project = Require(sdk, "ProjectConf");
            Require(sdk, "SDKOptions");
            var compile = Require(sdk, "CompileOptions");
            Set(compile, "Webgl2", true);
            Set(compile, "profilingFuncs", false);
            Require(sdk, "CompressTexture");
            Require(sdk, "FontOptions");
            Set(project, "Appid", Environment.GetEnvironmentVariable("NIGHTSHIFT_WX_APPID") ?? "touristappid");
            Set(project, "CDN", Environment.GetEnvironmentVariable("NIGHTSHIFT_WX_CDN") ?? "http://127.0.0.1:8766");
            Set(project, "projectName", PlayerSettings.productName);
            Set(project, "MemorySize", 256);
            Set(project, "compressDataPackage", true);
            Set(project, "Orientation", 1);
            Set(project, "assetLoadType", string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("NIGHTSHIFT_WX_CDN")) ? 1 : 0);
        }

        private static void ConfigureDouyin(object sdk)
        {
            Set(sdk, "appId", Environment.GetEnvironmentVariable("NIGHTSHIFT_TT_APPID") ?? "");
            Set(sdk, "wasmMemorySize", 256);
            Set(sdk, "orientation", 1);
            Set(sdk, "urlCacheList", Array.Empty<string>());
            Set(sdk, "dontCacheFileNames", Array.Empty<string>());
            Set(sdk, "isOldBuildFormat", false);
            Set(sdk, "needCompress", true);
        }

        // Keep the atlas coordinates intact when changing the storage format.
        private static void PrepareMobileTextures()
        {
            const string root = "Assets/Demo/Resources/NightShift/UI/";
            string[] plates =
            {
                "ConsoleHardware", "TitleLogo", "MillWordmark", "BenchIndex", "MillSymbols", "Polish/InspectionMenu",
                "Polish/FurnaceMenu", "Foundry/FurnaceKeyArt", "Foundry/ServiceBench", "Foundry/BurstPin"
            };
            foreach (string plate in plates)
            {
                var importer = AssetImporter.GetAtPath(root + plate + ".png") as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing UI texture " + plate);
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                if (width % 4 != 0 || height % 4 != 0)
                    importer.npotScale = TextureImporterNPOTScale.ToSmaller;
                foreach (string target in new[] { "WeixinMiniGame", "WebGL" })
                {
                    var settings = importer.GetPlatformTextureSettings(target);
                    settings.name = target;
                    settings.overridden = true;
                    settings.maxTextureSize = importer.maxTextureSize;
                    settings.format = TextureImporterFormat.ETC2_RGBA8;
                    settings.textureCompression = TextureImporterCompression.CompressedHQ;
                    settings.compressionQuality = 100;
                    importer.SetPlatformTextureSettings(settings);
                }
                importer.SaveAndReimport();
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(importer.assetPath);
                Debug.Log($"NightShift mobile texture {plate}: {texture.width}x{texture.height} {texture.format}");
            }
        }

        private static void PrepareMobileAudio()
        {
            foreach (string cue in new[] { "workshop", "combat", "boss", "extraction" })
            {
                string path = $"Assets/Demo/Resources/NightShift/Audio/music_{cue}.wav";
                if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                    throw new InvalidOperationException("Missing score cue " + path);
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.quality = .46f;
                settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                settings.sampleRateOverride = 32000;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }
        }

        private static void PrepareMobileMeshes()
        {
            const string root = "Assets/Demo/Resources/NightShift/";
            string[] largeModels =
            {
                "Machines/ServiceBay", "Machines/SalvageCoupling", "Machines/LoaderBody", "Machines/InspectionStand",
                "Dispatch/DispatchHall", "Dispatch/DispatchRecoveryBay", "Dispatch/DispatchForklift", "Dispatch/DispatchKiln"
            };
            foreach (string model in largeModels)
            {
                if (AssetImporter.GetAtPath(root + model + ".fbx") is not ModelImporter importer ||
                    importer.meshCompression == ModelImporterMeshCompression.Medium) continue;
                importer.meshCompression = ModelImporterMeshCompression.Medium;
                importer.SaveAndReimport();
            }
        }

        private static string Output(string platform)
        {
            string destination = Environment.GetEnvironmentVariable("NIGHTSHIFT_MINIGAME_OUTPUT");
            if (string.IsNullOrEmpty(destination))
                throw new InvalidOperationException("Set NIGHTSHIFT_MINIGAME_OUTPUT to a local output directory.");
            return Path.GetFullPath(Path.Combine(destination, platform));
        }

        private static object Require(object target, string name)
        {
            var field = Field(target, name);
            object value = field.GetValue(target);
            if (value != null) return value;
            value = Activator.CreateInstance(field.FieldType);
            field.SetValue(target, value);
            return value;
        }

        private static void Set(object target, string name, object value)
        {
            var field = Field(target, name);
            if (field.FieldType.IsEnum) value = Enum.ToObject(field.FieldType, value);
            field.SetValue(target, value);
        }

        private static FieldInfo Field(object target, string name)
        {
            return target.GetType().GetField(name, Members) ??
                throw new InvalidOperationException(target.GetType().FullName + " does not define " + name);
        }
    }
}
#endif
