using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class FortressPerformanceAudit
{
    static FortressPerformanceAudit(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/FortressPerformanceAudit.txt"))return;
        File.Delete("Temp/FortressPerformanceAudit.txt");Run();
    }
    [MenuItem("Medusa/诊断/记录当前场景性能负担")]
    public static void Run()
    {
        var scene=SceneManager.GetActiveScene();var sb=new StringBuilder();sb.AppendLine("场景="+scene.path+" playing="+Application.isPlaying+" dirty="+scene.isDirty);
        var roots=scene.GetRootGameObjects();
        foreach(var root in roots)
        {
            var rs=root.GetComponentsInChildren<Renderer>(true);var active=rs.Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            long triangles=0;foreach(var r in active){var f=r.GetComponent<MeshFilter>();if(f!=null&&f.sharedMesh!=null)for(int i=0;i<f.sharedMesh.subMeshCount;i++)triangles+=(long)f.sharedMesh.GetIndexCount(i)/3;}
            sb.AppendLine(root.name+" objects="+root.GetComponentsInChildren<Transform>(true).Length+" renderers="+rs.Length+" active="+active.Length+" triangles="+triangles+" colliders="+root.GetComponentsInChildren<Collider>(true).Length+" LOD="+root.GetComponentsInChildren<LODGroup>(true).Length+" lights="+root.GetComponentsInChildren<Light>(true).Length);
        }
        var lights=roots.SelectMany(r=>r.GetComponentsInChildren<Light>(true)).Where(l=>l.enabled&&l.gameObject.activeInHierarchy).ToArray();
        sb.AppendLine("灯光 active="+lights.Length+" realtime="+lights.Count(l=>l.lightmapBakeType!=LightmapBakeType.Baked)+" shadow="+lights.Count(l=>l.shadows!=LightShadows.None));
        foreach(var c in roots.SelectMany(r=>r.GetComponentsInChildren<Camera>(true)))sb.AppendLine("CAMERA "+c.name+" enabled="+c.enabled+" far="+c.farClipPlane);
        sb.AppendLine("QUALITY "+QualitySettings.names[QualitySettings.GetQualityLevel()]+" pixelLights="+QualitySettings.pixelLightCount+" shadowDistance="+QualitySettings.shadowDistance+" LODBias="+QualitySettings.lodBias);
        foreach(var t in roots.SelectMany(r=>r.GetComponentsInChildren<Terrain>(true)))sb.AppendLine("TERRAIN "+t.name+" detailDistance="+t.detailObjectDistance+" density="+t.detailObjectDensity+" treeDistance="+t.treeDistance);
        var output="E:/UnityProjects/PlayerAnimationWork/AssetReplacement/W2性能负担审查.txt";File.WriteAllText(output,sb.ToString());Debug.Log("性能负担审查已写入 "+output);
    }
}
