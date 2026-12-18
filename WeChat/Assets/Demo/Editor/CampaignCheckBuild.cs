#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace NightShift.Editor
{
    internal static class CampaignCheckBuild
    {
        public static void Build()
        {
            string path = Path.GetFullPath(Environment.GetEnvironmentVariable("NIGHTSHIFT_CAMPAIGN_PLAYER")
                ?? ".work/CampaignRebalance/Player/CampaignCheck.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                target = BuildTarget.StandaloneWindows64,
                locationPathName = path,
                extraScriptingDefines = new[] { "NIGHTSHIFT_CAMPAIGN_CHECK" }
            });
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Campaign check build failed");
        }
    }
}
#endif
