using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;

public static class W2ConnectedWorldSetup
{
    const string Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement",Target="Assets/Scenes/W2_Stronghold.unity";
    public static void Inspect()
    {
        var scene=EditorSceneManager.OpenScene(Target);var sb=new StringBuilder();
        var roads=GameObject.Find("UrbanEnvironment").transform.Find("Roads");
        foreach(var f in roads.GetComponentsInChildren<MeshFilter>())sb.AppendLine("ROAD "+f.name+" "+f.transform.position+" rotation="+f.transform.eulerAngles+" bounds="+f.GetComponent<Renderer>().bounds+" material="+AssetDatabase.GetAssetPath(f.GetComponent<Renderer>().sharedMaterial));
        foreach(var door in UnityEngine.Object.FindObjectsOfType<DoorInteractable>())sb.AppendLine("DOOR "+Path(door.transform)+" pos="+door.transform.position);
        File.WriteAllText(Work+"/W2道路与门检查.txt",sb.ToString());
    }
    static string Path(Transform t)=>t.parent==null?t.name:Path(t.parent)+"/"+t.name;
    public static void Apply()
    {
        File.Copy(Target,Work+"/W2_无缝道路前_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        var city=EditorSceneManager.OpenScene(Target);
        var wild=EditorSceneManager.OpenScene("Assets/Scenes/W2_Wasteland.unity",OpenSceneMode.Additive);
        var residents=wild.GetRootGameObjects().Single(r=>r.name=="W2Residents");residents.name="VillageResidents";UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(residents,city);
        EditorSceneManager.CloseScene(wild,true);UnityEngine.SceneManagement.SceneManager.SetActiveScene(city);
        foreach(var p in UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Where(p=>p.destination=="W2_Wasteland"))UnityEngine.Object.DestroyImmediate(p.gameObject);
        var core=GameObject.Find("RealisticFortress_Core");
        foreach(var d in core.GetComponentsInChildren<DoorInteractable>().Where(d=>Path(d.transform).Contains("/Walls/StrongWallGate")))
        {d.transform.rotation*=Quaternion.Euler(0,d.openAngle,0);UnityEngine.Object.DestroyImmediate(d);}
        // Also open the large castle entrance: no E interaction along the outdoor approach.
        foreach(var t in core.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="GateBig00").ToArray())t.gameObject.SetActive(false);
        var hub=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Single(p=>p.trainingHub);
        hub.transform.position=new Vector3(1095,106.8f,1099);Physics.SyncTransforms();
        var terrain=UnityEngine.Object.FindObjectOfType<Terrain>();hub.transform.position=new Vector3(1095,terrain.SampleHeight(hub.transform.position)+terrain.transform.position.y+.05f,1099);
        hub.gameObject.name="训练接入站_医院与W0";
        var frame=hub.GetComponent<PortalFrame>();if(frame==null)frame=hub.gameObject.AddComponent<PortalFrame>();frame.spin=false;frame.targetHeight=3.2f;frame.localCenter=new Vector3(0,1.55f,0);
        foreach(Transform t in hub.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
        var notice=hub.GetComponent<ProximityNotice>();notice.radius=3;notice.description="按 E 打开训练选择：医院试炼 / W0保安队训练场。队长可为你标记入口。";
        var layout=UnityEngine.Object.FindObjectOfType<FortressLayout>();layout.revision=5;
        BuildRoad(terrain);
        EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(s=>!s.path.EndsWith("/W2_Wasteland.unity")).ToArray();
        EditorSceneManager.SaveScene(city);AssetDatabase.SaveAssets();
        File.Copy("Assets/Scenes/W2_Wasteland.unity",Work+"/W2_Wasteland_删除前备份.unity",true);
        AssetDatabase.DeleteAsset("Assets/Scenes/W2_Wasteland.unity");
        File.WriteAllText(Work+"/W2无缝世界接入.txt","旧村NPC与调查点已迁入主城，旧独立场景删除；外门常开；训练入口="+hub.transform.position);
    }
    public static void BuildRoad(Terrain terrain)
    {
        var old=GameObject.Find("FortressVillageRoad");if(old!=null)UnityEngine.Object.DestroyImmediate(old);
        var root=new GameObject("FortressVillageRoad");var roads=GameObject.Find("UrbanEnvironment").transform.Find("Roads");
        var material=roads.GetComponentsInChildren<Renderer>().First(r=>r.sharedMaterial!=null).sharedMaterial;
        var points=new[]{new Vector3(1113,0,1131),new Vector3(1130,0,1144),new Vector3(1146,0,1150),new Vector3(1146,0,1166),new Vector3(1174,0,1175),new Vector3(1192,0,1191),new Vector3(1205.5f,0,1204)};
        var verts=new System.Collections.Generic.List<Vector3>();var uv=new System.Collections.Generic.List<Vector2>();var tri=new System.Collections.Generic.List<int>();float length=0;
        for(int seg=0;seg<points.Length-1;seg++)
        {
            var dir=(points[seg+1]-points[seg]).normalized;var right=new Vector3(dir.z,0,-dir.x)*3.2f;int steps=Mathf.CeilToInt(Vector3.Distance(points[seg],points[seg+1])/1.5f);
            for(int j=0;j<=steps;j++)
            {var c=Vector3.Lerp(points[seg],points[seg+1],j/(float)steps);for(int side=0;side<2;side++){var p=c+(side==0?-right:right);p.y=terrain.SampleHeight(p)+terrain.transform.position.y+.06f;verts.Add(p);uv.Add(new Vector2(side,length/6));}if(j<steps)length+=Vector3.Distance(points[seg],points[seg+1])/steps;}
        }
        for(int i=0;i<verts.Count/2-1;i++){int a=i*2;tri.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});}
        var mesh=new Mesh{name="FortressVillageRoad"};mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        const string path="Assets/Art/RealisticFortress/FortressVillageRoad.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(saved==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,saved);mesh=saved;}
        root.AddComponent<MeshFilter>().sharedMesh=mesh;root.AddComponent<MeshRenderer>().sharedMaterial=material;root.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    public static void BakeAndAudit()
    {
        W2LifeSetup.FinalBake();EditorSceneManager.OpenScene(Target);Physics.SyncTransforms();var sb=new StringBuilder();
        var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();NavMesh.SamplePosition(player.transform.position,out var spawn,3,NavMesh.AllAreas);
        foreach(var d in UnityEngine.Object.FindObjectsOfType<DoorInteractable>())
        {
            var rs=d.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);var normal=b.size.x<b.size.z?Vector3.right:Vector3.forward;var q=d.transform.rotation;d.transform.rotation=q*Quaternion.Euler(0,d.openAngle,0);Physics.SyncTransforms();
            sb.AppendLine("DOOR "+Path(d.transform));
            foreach(int sign in new[]{-1,1})
            {
                var p=new Vector3(b.center.x,b.min.y+.25f,b.center.z)+normal*sign*1.45f;
                var hits=Physics.RaycastAll(p+Vector3.up*1,Vector3.down,3,~0,QueryTriggerInteraction.Ignore).Where(h=>h.normal.y>.65f).OrderBy(h=>Mathf.Abs(h.point.y-b.min.y)).ToArray();
                if(hits.Length==0){sb.AppendLine("  FAIL 地面缺失 side="+sign+" "+p);continue;}
                var ground=hits[0].point;var path=new NavMeshPath();bool sampled=NavMesh.SamplePosition(ground,out var nav,1.3f,NavMesh.AllAreas);if(sampled)NavMesh.CalculatePath(spawn.position,nav.position,NavMesh.AllAreas,path);
                sb.AppendLine("  "+(sampled&&path.status==NavMeshPathStatus.PathComplete?"PASS":"FAIL")+" side="+sign+" ground="+ground+" nav="+(sampled?path.status.ToString():"missing"));
            }
            d.transform.rotation=q;
        }
        var village=new Vector3(1207.8f,104.2f,1225.2f);var vp=new NavMeshPath();NavMesh.SamplePosition(village,out var villageNav,3,NavMesh.AllAreas);NavMesh.CalculatePath(spawn.position,villageNav.position,NavMesh.AllAreas,vp);sb.AppendLine("VILLAGE "+vp.status);
        var hub=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Single(p=>p.trainingHub);sb.AppendLine("HUB "+hub.transform.position);
        File.WriteAllText(Work+"/W2高层与塔楼路线验收.txt",sb.ToString());
        RealisticFortressIntegration.Shot("W2堡垒村庄连接路.png",new Vector3(1160,300,1165),new Vector3(1160,105,1165),true,110);
    }
}
