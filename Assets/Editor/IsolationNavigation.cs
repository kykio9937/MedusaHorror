using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using MedusaHorror.Gameplay;
using System.Linq;

public static class IsolationNavigation
{
    public static void Rebuild()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/W1_Hospital.unity");
        var route = Object.FindObjectOfType<IsolationRoute>();
        var surface = Object.FindObjectOfType<NavMeshSurface>();
        var oldData = surface.navMeshData;
        var dataPath = AssetDatabase.GetAssetPath(oldData);
        if (!dataPath.StartsWith("Assets/W1Isolation/")) throw new System.Exception("Unexpected navigation asset " + dataPath);
        var original = surface.GetBuildSettings();
        Debug.Log("BAKE original radius=" + original.agentRadius + " height=" + original.agentHeight);
        var sources = new System.Collections.Generic.List<NavMeshBuildSource>();
        foreach (var panel in Object.FindObjectsOfType<IsolationConsole>())
            panel.GetComponent<Collider>().isTrigger=true;
        Physics.SyncTransforms();
        foreach(var index in new[]{0,3,6})
        {
            var area = new System.Collections.Generic.List<NavMeshBuildSource>();
            NavMeshBuilderCollect(route.nodes[index].parent,area);
            sources.AddRange(area);
        }
        surface.RemoveData();
        var bounds = new Bounds(new Vector3(35,3,0),new Vector3(390,36,120));
        int highest=-1;
        NavMeshData best=null;
        foreach(float radius in new[]{original.agentRadius,.36f,.32f,.28f})
        {
            var settings=original;
            settings.agentRadius=radius;
            settings.overrideVoxelSize=true;
            settings.voxelSize=.075f;
            settings.overrideTileSize=true;
            settings.tileSize=192;
            settings.minRegionArea=.4f;
            var data=UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
            if(!data)continue;
            var handle=NavMesh.AddNavMeshData(data);
            int passed=0;
            for(int i=0;i<9;i++)
            {
                if(i==8)continue;
                var aa=route.nodes[i].position;
                var bb=route.nodes[i+1].position;
                var path=new NavMeshPath();
                bool ok=NavMesh.SamplePosition(aa,out var p,1.5f,-1)&&NavMesh.SamplePosition(bb,out var q,1.5f,-1)&&NavMesh.CalculatePath(p.position,q.position,-1,path)&&path.status==NavMeshPathStatus.PathComplete;
                if(ok)passed++;else Debug.Log("FAIL "+aa+" "+bb+" "+string.Join(";",path.corners));
                Debug.Log("BAKE "+radius+" segment="+i+" "+ok);
            }
            handle.Remove();
            if(passed>highest){highest=passed;best=data;}
            if(passed==8)break;
        }
        if(highest!=8){throw new System.Exception("BAKE partial "+highest);}
        EditorUtility.CopySerialized(best,oldData);
        EditorUtility.SetDirty(oldData);
        surface.navMeshData=oldData;
        surface.AddData();
        AssetDatabase.SaveAssets();
        Debug.Log("BAKE saved "+dataPath);
    }
    static void NavMeshBuilderCollect(Transform root,System.Collections.Generic.List<NavMeshBuildSource> area)
    {
        UnityEngine.AI.NavMeshBuilder.CollectSources(root,~0,NavMeshCollectGeometry.PhysicsColliders,0,new System.Collections.Generic.List<NavMeshBuildMarkup>(),area);
    }
}
