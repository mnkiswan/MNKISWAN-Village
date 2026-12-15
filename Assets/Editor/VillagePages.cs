using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class VillagePages
{
    public static void Build()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-repairSwan") >= 0)
            MeshyHeroes.RepairWeights("SWAN");
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-repairMnki") >= 0)
            MeshyHeroes.RepairWeights("MNKI");
        PlayerSettings.WebGL.template = "PROJECT:Village";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.nameFilesAsHashes = true;
        PlayerSettings.runInBackground = true;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/Village",
            target = BuildTarget.WebGL
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Web build failed. See the Unity build log.");
    }
}
