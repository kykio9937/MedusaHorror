using UnityEditor;
using System.Linq;
public static class InterviewBuild
{
    public static void Run()
    {
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
            target=BuildTarget.StandaloneWindows64,
            locationPathName="E:/UnityProjects/PlayerAnimationWork/Interview23/Build/EmberFrontier.exe",
=======
            locationPathName="E:/UnityProjects/PlayerAnimationWork/Interview27/Build/EmberFrontier.exe",
>>>>>>> 676240f (统一 Windows 演示包文件名为 EmberFrontier)
            options=BuildOptions.None
        }).summary;
        UnityEngine.Debug.Log("[INTERVIEW] "+result.result+" errors="+result.totalErrors+" warnings="+result.totalWarnings);
        if(result.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Build failed");
    }
}
