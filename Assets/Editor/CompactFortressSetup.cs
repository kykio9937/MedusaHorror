using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;
using MedusaHorror.UI;

[InitializeOnLoad]
public static class CompactFortressSetup
{
    const string Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement";
    const string Target="Assets/Scenes/W2_Stronghold.unity";
    static CompactFortressSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying||!File.Exists("Temp/CompactFortressCommand.txt"))return;
        var command=File.ReadAllText("Temp/CompactFortressCommand.txt").Trim();File.Delete("Temp/CompactFortressCommand.txt");
        try{if(command=="apply")Apply();else if(command=="audit")Audit();else if(command=="finish")Finish();else if(command=="verify")CompactFortressValidation.Start();}catch(Exception e){File.WriteAllText(Work+"/紧凑堡垒错误.txt",e.ToString());Debug.LogException(e);}
    }
    [MenuItem("Medusa/主城/接入紧凑完整堡垒")]
    public static void Apply()
    {
        var active=EditorSceneManager.GetActiveScene();string original=active.path;
        if(active.isDirty)EditorSceneManager.SaveScene(active,Work+"/BeforeCompact_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        if(original==Target&&active.isDirty)throw new InvalidOperationException("主城有未保存修改，已备份，请先保存后再接入。");
        File.Copy(Target,Work+"/W2_BeforeCompact_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        var previous=EditorSceneManager.OpenScene(Target);
        var gameplay=GameObject.Find("CampaignGameplay");if(gameplay==null)throw new Exception("未找到原玩法容器。");
        var scene=EditorSceneManager.OpenScene("Assets/LeartesStudios/MythicCastle/Scene/Builtin_MythicCastle.unity",OpenSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
        foreach(var root in scene.GetRootGameObjects())
        {
            root.transform.position+=new Vector3(0,4.01f,-40);
            foreach(var camera in root.GetComponentsInChildren<Camera>(true))camera.gameObject.SetActive(false);
            foreach(var listener in root.GetComponentsInChildren<AudioListener>(true))listener.enabled=false;
            foreach(var t in root.GetComponentsInChildren<Transform>(true))GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            foreach(var light in root.GetComponentsInChildren<Light>(true))if(light.type!=LightType.Directional){light.shadows=LightShadows.None;light.renderMode=LightRenderMode.ForceVertex;}
        }
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gameplay,scene);EditorSceneManager.CloseScene(previous,true);
        var player=gameplay.GetComponentInChildren<ThirdPersonController>();
        foreach(var cam in gameplay.GetComponentsInChildren<Camera>()){cam.farClipPlane=300;cam.useOcclusionCulling=true;}
        Physics.SyncTransforms();
        var nav=new GameObject("CampaignNavigation").AddComponent<NavMeshSurface>();nav.collectObjects=CollectObjects.Volume;nav.center=new Vector3(0,15,0);nav.size=new Vector3(180,90,180);nav.useGeometry=NavMeshCollectGeometry.PhysicsColliders;nav.overrideVoxelSize=true;nav.voxelSize=.15f;nav.BuildNavMesh();
        if(nav.navMeshData==null)throw new Exception("原版完整地图导航生成失败。");
        var spawn=Position(new Vector3(0,0,0),Vector3.zero,false);player.transform.position=spawn+Vector3.up*.15f;
        var captain=gameplay.GetComponentInChildren<GuardCaptain>();captain.transform.position=Position(new Vector3(-4,0,4),spawn,true);
        foreach(var point in gameplay.GetComponentsInChildren<WorldTravelPoint>())
        {
            Vector3 desired=point.destination=="W2_Wasteland"?new Vector3(-10,0,-8):point.destination=="W0_Base"?new Vector3(8,0,-2):point.destination=="W1_Hospital"?new Vector3(-8,0,12):new Vector3(12,0,10);
            point.transform.position=Position(desired,spawn,true);
            foreach(var r in point.GetComponentsInChildren<Renderer>())r.enabled=false;
            foreach(var l in point.GetComponentsInChildren<Light>())l.enabled=false;
            var notice=point.GetComponent<ProximityNotice>();if(notice==null)notice=point.gameObject.AddComponent<ProximityNotice>();notice.radius=7;
            notice.title=point.destination=="W2_Wasteland"?"荒原出入口":point.destination=="W0_Base"?"保安队训练场":point.destination=="W1_Hospital"?"虚拟试炼接入站":"城际交通检查站";
            notice.description=point.destination=="W0_Base"?"按 E 进入训练场；10级后可学习第三人称观察。":point.destination=="W1_Hospital"?"按 E 重返医院试炼，完成后回到主城。":point.destination=="W2_Wasteland"?"按 E 前往旧村庄，完成巡防后向队长报告。":"20级开放；抵达中转站后购票，往返均需200信用点。";
            AddConsole(point.transform,notice.title);
        }
        var captainNotice=captain.GetComponent<ProximityNotice>();if(captainNotice==null)captainNotice=captain.gameObject.AddComponent<ProximityNotice>();captainNotice.title="保安队队长";captainNotice.description="靠近并对准队长按 E，了解世界、接取巡防委托。";captainNotice.radius=6;
        string navPath="Assets/Scenes/W2_CompactFortressNavigation.asset";var existing=AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);if(existing==null)AssetDatabase.CreateAsset(nav.navMeshData,navPath);else{EditorUtility.CopySerialized(nav.navMeshData,existing);nav.navMeshData=existing;}
        // 原场景颜色偏童话，使用独立材质副本做低饱和风化配色，不修改源资源。
        Directory.CreateDirectory("Assets/Art/CompactFortress/Materials");var materials=new System.Collections.Generic.Dictionary<Material,Material>();
        foreach(var renderer in scene.GetRootGameObjects().Where(r=>r!=gameplay).SelectMany(r=>r.GetComponentsInChildren<Renderer>(true)))
        {
            var slots=renderer.sharedMaterials;for(int i=0;i<slots.Length;i++)
            {var source=slots[i];if(source==null||source.shader==null||source.shader.name!="Standard")continue;if(!materials.TryGetValue(source,out var copy)){copy=new Material(source);if(copy.HasProperty("_Color"))copy.color=source.color*new Color(.72f,.7f,.65f,1);copy.enableInstancing=true;AssetDatabase.CreateAsset(copy,AssetDatabase.GenerateUniqueAssetPath("Assets/Art/CompactFortress/Materials/"+source.name+".mat"));materials[source]=copy;}slots[i]=copy;}renderer.sharedMaterials=slots;
        }
        EditorSceneManager.SaveScene(scene,Target);AssetDatabase.SaveAssets();Audit();
        if(original.Length>0&&original!=Target)EditorSceneManager.OpenScene(original);
    }
    static void AddConsole(Transform parent,string label)
    {
        var old=parent.Find("CompactServiceTerminal");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
        var prefab=Resources.Load<GameObject>("Transit/DispatchTerminal");if(prefab==null)return;
        var go=UnityEngine.Object.Instantiate(prefab,parent,false);go.name="CompactServiceTerminal";go.transform.localPosition=Vector3.zero;
        foreach(var c in go.GetComponentsInChildren<Collider>())c.isTrigger=true;
    }
    public static void Finish()
    {
        var original=EditorSceneManager.GetActiveScene().path;var scene=EditorSceneManager.OpenScene(Target);
        var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();var root=GameObject.Find("CampaignGameplay");
        var layout=root.GetComponent<FortressLayout>();if(layout==null)layout=root.AddComponent<FortressLayout>();layout.safeSpawn=player.transform.position;
        foreach(var point in root.GetComponentsInChildren<WorldTravelPoint>())
        {
            var terminal=point.transform.Find("CompactServiceTerminal");if(terminal==null)continue;
            var rs=terminal.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
            float s=1.45f/Mathf.Max(.01f,b.size.y);terminal.localScale*=s;
            terminal.position+=point.transform.position-new Vector3(b.center.x,b.min.y,b.center.z);
            // 缩放后重新对齐脚底，避免原大型站台模型遮挡道路。
            b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);terminal.position+=new Vector3(point.transform.position.x-b.center.x,point.transform.position.y-b.min.y,point.transform.position.z-b.center.z);
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Audit();if(original.Length>0&&original!=Target)EditorSceneManager.OpenScene(original);
    }
    static Vector3 Position(Vector3 desired,Vector3 origin,bool connected)
    {
        for(int radius=0;radius<=20;radius+=2)for(int i=0;i<12;i++)
        {
            var candidate=desired+new Vector3(Mathf.Cos(i*Mathf.PI/6)*radius,0,Mathf.Sin(i*Mathf.PI/6)*radius);
            if(!NavMesh.SamplePosition(candidate,out var hit,2,NavMesh.AllAreas))continue;
            if(connected){var path=new NavMeshPath();NavMesh.CalculatePath(origin,hit.position,NavMesh.AllAreas,path);if(path.status!=NavMeshPathStatus.PathComplete)continue;}
            return hit.position;
        }
        throw new Exception("找不到连通地面："+desired);
    }
    public static void Audit()
    {
        var scene=EditorSceneManager.OpenScene(Target);var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();var report=new StringBuilder();
        foreach(var point in UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>()){var path=new NavMeshPath();NavMesh.CalculatePath(player.transform.position,point.transform.position,NavMesh.AllAreas,path);report.AppendLine(point.destination+" "+point.transform.position+" "+path.status);if(path.status!=NavMeshPathStatus.PathComplete)throw new Exception("入口不可达 "+point.destination);}
        var rs=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Renderer>(true)).ToArray();report.AppendLine("renderers="+rs.Length+" colliders="+scene.GetRootGameObjects().Sum(r=>r.GetComponentsInChildren<Collider>(true).Length));
        File.WriteAllText(Work+"/紧凑堡垒接入验收.txt",report.ToString());
        var camera=new GameObject("FortressReview").AddComponent<Camera>();camera.transform.position=new Vector3(-11.28f,10.85f,-19.23f);camera.transform.rotation=Quaternion.Euler(.86f,55.07f,0);camera.farClipPlane=300;
        var rt=new RenderTexture(1400,900,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1400,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1400,900),0,0);image.Apply();File.WriteAllBytes(Work+"/FortressCandidates/主城接入实景.png",image.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(camera.gameObject);
    }
}
