using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OpenEye.EditorTools
{
    /// <summary>
    /// Tools > Open Eye > Build Web / Build and Run Web: one-click WebGL build into
    /// &lt;project root&gt;/Builds/Web (outside Assets), replacing the previous build.
    /// Building switches the active platform to Web.
    /// </summary>
    public static class WebBuild
    {
        const string GameScene = "Assets/_Game/Scenes/Game.unity";

        static string OutputDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "Web"));

        [MenuItem("Tools/Open Eye/Build Web")]
        public static void BuildWeb() => Build(BuildOptions.None);

        [MenuItem("Tools/Open Eye/Build and Run Web")]
        public static void BuildAndRunWeb() => Build(BuildOptions.AutoRunPlayer);   // Unity serves it locally + opens the browser

        static void Build(BuildOptions options)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog("Open Eye: Web build",
                    "The Web (WebGL) Build Support module isn't installed for this Unity version.\n\n" +
                    "Unity Hub > Installs > (this version) > Add modules > Web Build Support, then restart Unity.",
                    "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.SaveAssets();

            ApplyWebPlayerSettings();

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                EditorUtility.DisplayDialog("Open Eye: Web build", "No enabled scenes in the build list (File > Build Profiles).", "OK");
                return;
            }
            if (scenes.Length != 1 || scenes[0] != GameScene)
                Debug.LogWarning($"[Web build] The build list should contain only {GameScene}, but it has: {string.Join(", ", scenes)}");

            string output = OutputDir;
            if (Directory.Exists(output)) FileUtil.DeleteFileOrDirectory(output);   // replace the previous build
            Directory.CreateDirectory(output);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = options,
            });

            LogResult(report, output);
        }

        /// <summary>
        /// The settings the web build relies on (also saved in ProjectSettings). Re-applied each build so
        /// the build stays correct even if they're changed by accident. Everything else stays at its default.
        /// </summary>
        static void ApplyWebPlayerSettings()
        {
            PlayerSettings.productName = "Open Eye";
            PlayerSettings.companyName = "Zawali Studio";
            // Gzip + fallback: loads on any host (itch.io, local/school servers) without special server headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.defaultWebScreenWidth = 960;    // 16:9, matches the 1920x1080 artboards
            PlayerSettings.defaultWebScreenHeight = 540;
            PlayerSettings.WebGL.template = "APPLICATION:Default";   // has a fullscreen button
        }

        static void LogResult(BuildReport report, string output)
        {
            var summary = report.summary;
            // Measure the folder: the report's totalSize isn't always filled in for folder (web) builds.
            long bytes = Directory.Exists(output)
                ? new DirectoryInfo(output).GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length)
                : (long)summary.totalSize;
            double mb = bytes / (1024.0 * 1024.0);
            string duration = summary.totalTime.ToString(@"m\:ss");

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Web build] Succeeded: {mb:0.0} MB in {duration} -> {output}");
                EditorUtility.RevealInFinder(Path.Combine(output, "index.html"));
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"[Web build] {summary.result}: {summary.totalErrors} error(s) after {duration}.");
            foreach (var step in report.steps)
                foreach (var msg in step.messages)
                    if (msg.type == LogType.Error || msg.type == LogType.Exception)
                        sb.AppendLine($"- [{step.name}] {msg.content}");
            Debug.LogError(sb.ToString());
            if (Directory.Exists(output)) EditorUtility.RevealInFinder(output);
        }
    }
}
