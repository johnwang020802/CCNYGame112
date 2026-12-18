using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menu: Build > Web Build (Under 200 MB)
/// Does a clean WebGL build with textures capped at 1024 so the .data file fits itch.io's limit.
/// </summary>
public static class WebBuildTool
{
    private const int MaxTextureSize = 1024;

    [MenuItem("Build/Web Build (Under 200 MB)")]
    public static void BuildWeb()
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string outputPath = Path.Combine(projectRoot, "WebBuild");

        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogError("WebBuildTool: no scenes are enabled in Build Settings.");
            return;
        }

        // Settings for a small web build
        EditorUserBuildSettings.overrideMaxTextureSize = MaxTextureSize;
        EditorUserBuildSettings.buildScriptsOnly = false;
        EditorUserBuildSettings.development = false;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
        PlayerSettings.WebGL.decompressionFallback = false;

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            string dataFile = Directory.GetFiles(Path.Combine(outputPath, "Build"), "*.data*").FirstOrDefault();
            float mb = dataFile != null ? new FileInfo(dataFile).Length / (1024f * 1024f) : 0f;
            Debug.Log($"WebBuildTool: build succeeded -> {outputPath}  (.data file: {mb:F1} MB)");
            EditorUtility.RevealInFinder(outputPath);
        }
        else
        {
            Debug.LogError($"WebBuildTool: build {summary.result} with {summary.totalErrors} error(s).");
        }
    }
}
