#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;

public static class BuildScripts
{
    // Jenkins/로컬: -executeMethod BuildScripts.BuildLinuxHeadless
    public static void BuildLinuxHeadless()
    {
        var cwd = Directory.GetCurrentDirectory();
        var outputDir = Path.Combine(cwd, "Build/LinuxServer");
        Directory.CreateDirectory(outputDir);
        var exePath = Path.Combine(outputDir, "Server.x86_64");
        
        var group = BuildPipeline.GetBuildTargetGroup(BuildTarget.StandaloneLinux64);
        var prevDefines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(group));
        var mergedDefines = string.IsNullOrEmpty(prevDefines) ? "SERVER_BUILD" : prevDefines + ";SERVER_BUILD";
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(group), mergedDefines);

        var options = new BuildPlayerOptions
        {
            scenes = GetEnabledScenes(),
            locationPathName = exePath,
            target = BuildTarget.StandaloneLinux64,
            options = BuildOptions.CompressWithLz4,
            subtarget = (int)StandaloneBuildSubtarget.Server
        };

        var report = BuildPipeline.BuildPlayer(options);

        // 디파인 복구
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(group), prevDefines);

        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception($"Build failed: {report.summary.result} ({report.summary.totalErrors} errors)");

        TryChmod(exePath);
        UnityEngine.Debug.Log($"[Build] Linux headless built: {exePath}");
    }

    private static string[] GetEnabledScenes()
    {
        var list = new System.Collections.Generic.List<string>();
        foreach (var s in EditorBuildSettings.scenes) if (s.enabled) list.Add(s.path);
        return list.ToArray();
    }

    private static void TryChmod(string path)
    {
        try {
            var p = new System.Diagnostics.Process();
            p.StartInfo.FileName = "/bin/chmod";
            p.StartInfo.Arguments = $"+x \"{path}\"";
            p.StartInfo.UseShellExecute = false;
            p.Start();
            p.WaitForExit();
        } catch { /* Windows에선 무시 */ }
    }
}
#endif
