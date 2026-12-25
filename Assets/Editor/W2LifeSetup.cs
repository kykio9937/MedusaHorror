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

public static class W2LifeSetup
{
    const string Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement";
    public static void Inspect()
    {
        var scene=EditorSceneManager.OpenScene("Assets/_DLNK/Stronghold Village/DemoScene/Stronghold Village/Stronghold Exterior.unity");
        var root=scene.GetRootGameObjects().Single(r=>r.name=="_Stronghold Village");var sb=new StringBuilder();
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
        {
            if(!t.name.ToLowerInvariant().Contains("door")&&!t.name.Contains("GateBig")&&!t.name.Contains("Gate001")&&!t.name.Contains("Well"))continue;
            if(t.name.Contains("LOD"))continue;
            sb.AppendLine(PathOf(t)+" pos="+t.position+" rot="+t.eulerAngles+" renderers="+t.GetComponentsInChildren<Renderer>(true).Length+" collider="+t.GetComponentsInChildren<Collider>(true).Length);
        }
        File.WriteAllText(Work+"/W2房门结构.txt",sb.ToString());
    }
    static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
    const string Target="Assets/Scenes/W2_Stronghold.unity";
    static readonly Vector3 Offset=new Vector3(1110,64.5f,1120);
    const string People="Assets/Sci_Fi_Characters_Pack_Vol.2/";
    static readonly string[] Models={People+"Sci_Fi_Character_07/Prefabs/Sci_Fi_Character_07_01.prefab",People+"Sci_Fi_Character_010/Prefab/Omar_01.prefab",People+"Sci_Fi_Character_06/Prefabs/Sci_Fi_Character_06_01.prefab"};
    static StringBuilder report;
    public static void Apply()
    {
        report=new StringBuilder();File.Copy(Target,Work+"/W2_生活玩法接入前_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        var city=EditorSceneManager.OpenScene(Target);var gameplay=GameObject.Find("CampaignGameplay");var player=gameplay.GetComponentInChildren<ThirdPersonController>();
        var controller=player.GetComponentInChildren<Animator>().runtimeAnimatorController;
        var source=EditorSceneManager.OpenScene("Assets/_DLNK/Stronghold Village/DemoScene/Stronghold Village/Stronghold Exterior.unity",OpenSceneMode.Additive);
        var core=source.GetRootGameObjects().Single(r=>r.name=="_Stronghold Village");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(core,city);EditorSceneManager.CloseScene(source,true);UnityEngine.SceneManagement.SceneManager.SetActiveScene(city);
        foreach(var t in core.GetComponentsInChildren<Transform>(true))
            if(t!=null&&PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))PrefabUtility.UnpackPrefabInstance(t.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        var previous=city.GetRootGameObjects().Single(r=>r.name=="RealisticFortress_Core");UnityEngine.Object.DestroyImmediate(previous);core.name="RealisticFortress_Core";
        var well=core.transform.Find("_DECO/Well");if(well==null)throw new Exception("图三水井未找到");var trafficPos=well.position+Offset;UnityEngine.Object.DestroyImmediate(well.gameObject);
        foreach(var t in core.GetComponentsInChildren<Transform>(true))GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        // Remove complete author-demo wall segments outside the enclosed northern fortress, including collisions.
        foreach(var t in core.GetComponentsInChildren<Transform>(true).OrderByDescending(t=>PathOf(t).Length).ToArray())
            if(t!=null&&t!=core.transform&&t.position.z>45&&t.GetComponent<Renderer>()!=null)UnityEngine.Object.DestroyImmediate(t.gameObject);
        var excluded=new System.Collections.Generic.HashSet<Renderer>();
        foreach(var g in core.GetComponentsInChildren<LODGroup>(true)){var ls=g.GetLODs();if(ls.Length==0)continue;foreach(var l in ls.Skip(1))foreach(var r in l.renderers)if(r!=null&&!ls[0].renderers.Contains(r))excluded.Add(r);}
        int doors=0;
        foreach(var t in core.GetComponentsInChildren<Transform>(true).ToArray())
        {
            if(t.GetComponentInParent<DoorInteractable>()!=null)continue;
            bool hinge=t.name=="DoorPivot"||t.name=="DoorHingle"||t.name=="DoorBlade00b";
            bool leaf=t.name.StartsWith("Door_basic")&&t.GetComponent<Renderer>()!=null;
            if(!hinge&&!leaf)continue;
            var visible=t.GetComponentsInChildren<Renderer>(true).Where(r=>r.gameObject.activeInHierarchy&&!excluded.Contains(r)).ToArray();if(visible.Length==0)continue;
            if(PathOf(t).Contains("/LOD1/")||PathOf(t).Contains("/LOD2/"))continue;
            Transform pivot=t;
            if(leaf){var b=visible[0].bounds;var go=new GameObject("DoorHinge_"+t.name);go.transform.SetParent(t.parent,true);go.transform.position=new Vector3(b.min.x,b.center.y,b.center.z);t.SetParent(go.transform,true);pivot=go.transform;}
            var door=pivot.gameObject.AddComponent<DoorInteractable>();door.closedHint="打开房门";door.openedHint="关闭房门";door.openAngle=95;doors++;
        }
        core.transform.position+=Offset;RealisticFortressIntegration.Optimize(core,report);report.AppendLine("可开关房门="+doors);
        foreach(var l in core.GetComponentsInChildren<Light>(true)){l.shadows=LightShadows.None;l.range=Mathf.Min(l.range,7);}
        foreach(var p in core.GetComponentsInChildren<ReflectionProbe>(true))p.enabled=false;
        // Bake with doors open so the navigation includes room thresholds; save doors closed for gameplay.
        var allDoors=core.GetComponentsInChildren<DoorInteractable>();var rotations=allDoors.Select(d=>d.transform.rotation).ToArray();for(int i=0;i<allDoors.Length;i++)allDoors[i].transform.rotation=rotations[i]*Quaternion.Euler(0,allDoors[i].openAngle,0);
        foreach(var nav in city.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<NavMeshSurface>()).ToArray())UnityEngine.Object.DestroyImmediate(nav.gameObject);
        Physics.SyncTransforms();var surface=new GameObject("CampaignNavigation").AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Volume;surface.center=new Vector3(1130,120,1130);surface.size=new Vector3(300,100,360);surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideVoxelSize=true;surface.voxelSize=.18f;surface.BuildNavMesh();
        if(surface.navMeshData==null)throw new Exception("导航生成失败");var navData=AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Scenes/W2_RealisticFortressNavigation.asset");surface.RemoveData();EditorUtility.CopySerialized(surface.navMeshData,navData);surface.navMeshData=navData;surface.AddData();
        for(int i=0;i<allDoors.Length;i++)allDoors[i].transform.rotation=rotations[i];
        if(!NavMesh.SamplePosition(player.transform.position,out var spawnHit,6,NavMesh.AllAreas))throw new Exception("出生点导航缺失");var spawn=spawnHit.position;player.transform.position=spawn+Vector3.up*.15f;
        var hospital=gameplay.GetComponentsInChildren<WorldTravelPoint>().Single(p=>p.destination=="W1_Hospital");
        var training=gameplay.GetComponentsInChildren<WorldTravelPoint>().Single(p=>p.destination=="W0_Base");UnityEngine.Object.DestroyImmediate(training.gameObject);
        hospital.trainingHub=true;hospital.label="试炼与训练接入站 · 选择目的地";hospital.transform.position=Reach(new Vector3(-39,46,-7)+Offset,spawn);Service(hospital,"试炼与训练接入站","靠近终端按 E，选择医院试炼或保安队训练场。");
        var captain=gameplay.GetComponentInChildren<GuardCaptain>();captain.transform.position=Reach(new Vector3(-38,46,-1)+Offset,spawn);
        foreach(Transform t in captain.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
        captain.modelRootOffset=Person(captain.transform,Models[0],controller);captain.transform.rotation=Quaternion.Euler(0,180,0);
        var notice=captain.GetComponent<ProximityNotice>();if(notice!=null){notice.title="保安队长";notice.description="靠近队长按 E 交谈，可了解世界、接取任务或保存检查点。";notice.radius=3;}
        var station=gameplay.GetComponentsInChildren<WorldTravelPoint>().Single(p=>p.destination=="W3_Subway");station.transform.position=Reach(trafficPos,spawn);station.minimumLevel=20;station.label="中央交通门 · 前往列车中转站";Service(station,"中央交通门","20级开放。按 E 前往中转站，列车每程200信用点。");
        foreach(Transform t in station.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
        var frame=station.gameObject.GetComponent<PortalFrame>();if(frame==null)frame=station.gameObject.AddComponent<PortalFrame>();frame.spin=false;frame.targetHeight=4.4f;frame.localCenter=new Vector3(0,2.1f,0);frame.yaw=90;
        var old=GameObject.Find("W2Residents");if(old!=null)UnityEngine.Object.DestroyImmediate(old);var residents=new GameObject("W2Residents");
        AddNpc(residents.transform,"w2_supply",Models[1],Reach(new Vector3(-25,44,-26)+Offset,spawn),controller);
        AddNpc(residents.transform,"w2_medic",Models[2],Reach(new Vector3(-16,43,-27)+Offset,spawn),controller);
        AddNpc(residents.transform,"w2_watch",Models[0],Reach(new Vector3(4,41,-39)+Offset,spawn),controller);
        Site(residents.transform,"w2_supply",Reach(new Vector3(-40,46,-10)+Offset,spawn),"清点接入站补给箱");Site(residents.transform,"w2_watch",Reach(new Vector3(14,41,-43)+Offset,spawn),"检查城门外路况");
        var layout=gameplay.GetComponent<FortressLayout>();layout.revision=4;layout.safeSpawn=player.transform.position;
        report.AppendLine("统一训练入口="+hospital.transform.position+" 队长="+captain.transform.position+" 中央交通门="+station.transform.position);
        EditorSceneManager.SaveScene(city);AssetDatabase.SaveAssets();RealisticFortressIntegration.Finish();
        // Add residents to the existing village scene without replacing its art or previous quests.
        var wild=EditorSceneManager.OpenScene("Assets/Scenes/W2_Wasteland.unity");var oldResidents=GameObject.Find("W2Residents");if(oldResidents!=null)UnityEngine.Object.DestroyImmediate(oldResidents);var village=new GameObject("W2Residents");
        Physics.SyncTransforms();AddNpc(village.transform,"w2_village_radio",Models[1],Ground(new Vector3(1454,105,1220)),controller);AddNpc(village.transform,"w2_village_record",Models[2],Ground(new Vector3(1459,105,1228)),controller);
        Site(village.transform,"w2_medic",Ground(new Vector3(1462,105,1226)),"核对旧村药箱");Site(village.transform,"w2_village_radio",Ground(new Vector3(1453,106,1264)),"恢复北端信号终端");Site(village.transform,"w2_village_record",Ground(new Vector3(1432,106,1048)),"查阅餐馆居民名册");
        EditorSceneManager.SaveScene(wild);AssetDatabase.SaveAssets();File.WriteAllText(Work+"/W2生活玩法接入.txt",report.ToString());EditorSceneManager.OpenScene(Target);
    }
    static Vector3 Reach(Vector3 p,Vector3 spawn)
    {for(int radius=0;radius<=10;radius++)for(int i=0;i<12;i++){var c=p+new Vector3(Mathf.Cos(i*Mathf.PI/6)*radius,0,Mathf.Sin(i*Mathf.PI/6)*radius);if(!NavMesh.SamplePosition(c,out var h,5,NavMesh.AllAreas))continue;var path=new NavMeshPath();if(NavMesh.CalculatePath(spawn,h.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)return h.position;if(radius==0)report.AppendLine("诊断 origin="+spawn+" target="+h.position+" status="+path.status+" corners="+string.Join(" -> ",path.corners.Select(v=>v.ToString())));}File.WriteAllText(Work+"/W2接入导航诊断.txt",report.ToString());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),"Assets/Scenes/W2_LifeDiagnostic.unity",true);throw new Exception("位置不连通 "+p);}
    static Vector3 Ground(Vector3 p){foreach(var h in Physics.RaycastAll(p+Vector3.up*15,Vector3.down,40).Where(h=>h.normal.y>.7f).OrderBy(h=>Mathf.Abs(h.point.y-p.y)))if(!h.collider.isTrigger)return h.point;throw new Exception("地面缺失 "+p);}
    public static void FinalizeLayout()
    {
        var wild=EditorSceneManager.OpenScene("Assets/Scenes/W2_Wasteland.unity");Physics.SyncTransforms();
        foreach(var n in UnityEngine.Object.FindObjectsOfType<NpcQuestGiver>().Where(n=>n.transform.parent!=null&&n.transform.parent.name=="W2Residents")){var p=n.transform.position;p.y=104.3f;n.transform.position=Ground(p);}
        var record=UnityEngine.Object.FindObjectsOfType<W2QuestSite>().Single(s=>s.questId=="w2_village_record");record.transform.position=Ground(new Vector3(1432,105.8f,1048));
        EditorSceneManager.SaveScene(wild);EditorSceneManager.OpenScene(Target);File.WriteAllText(Work+"/W2生活最终检查.txt",string.Join("\n",UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Select(p=>p.label+" "+p.transform.position))+"\n队长="+UnityEngine.Object.FindObjectOfType<GuardCaptain>().transform.position+"\n房门="+UnityEngine.Object.FindObjectsOfType<DoorInteractable>().Length);
    }
    public static void Review()
    {
        var scene=EditorSceneManager.OpenScene(Target);Physics.SyncTransforms();
        var captain=UnityEngine.Object.FindObjectOfType<GuardCaptain>();
        var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();foreach(var r in player.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
        RealisticFortressIntegration.Shot("W2队长门口.png",new Vector3(1078,112.4f,1114),captain.transform.position+Vector3.up*1.1f,false,100);
        var hub=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Single(p=>p.trainingHub);
        RealisticFortressIntegration.Shot("W2统一训练入口.png",hub.transform.position+new Vector3(4,3,-4),hub.transform.position+Vector3.up,false,100);
        var station=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Single(p=>p.destination=="W3_Subway");
        var f=station.GetComponent<PortalFrame>();f.Build();
        RealisticFortressIntegration.Shot("W2中央交通门.png",station.transform.position+new Vector3(6,2.5f,-7),station.transform.position+Vector3.up*1.8f,false,100);
        var sb=new StringBuilder();
        foreach(var door in UnityEngine.Object.FindObjectsOfType<DoorInteractable>())
        {
            var p=door.transform.position;sb.AppendLine(PathOf(door.transform)+" "+p);
            var q=door.transform.rotation;door.transform.rotation=q*Quaternion.Euler(0,door.openAngle,0);Physics.SyncTransforms();
            if(PathOf(door.transform).Contains("ExteriorHouse03")&&door.name=="DoorPivot")
            {
                var outside=p+door.transform.parent.forward*2;outside.y=p.y+1.65f;
                RealisticFortressIntegration.Shot("W2开放房屋.png",outside,p+Vector3.up*1.3f,false,100);
            }
            door.transform.rotation=q;
        }
        File.WriteAllText(Work+"/W2可交互房门.txt",sb.ToString());
    }
    public static void InspectPlacement()
    {
        EditorSceneManager.OpenScene(Target);Physics.SyncTransforms();var sb=new StringBuilder();
        var captain=UnityEngine.Object.FindObjectOfType<GuardCaptain>();
        foreach(var r in captain.GetComponentsInChildren<Renderer>(true))sb.AppendLine("CAPTAIN "+r.name+" "+r.bounds+" enabled="+r.enabled);
        for(int z=1110;z<=1126;z+=2)for(int x=1068;x<=1082;x+=2)
        {
            var p=new Vector3(x,111,z);var hits=Physics.RaycastAll(p+Vector3.up*5,Vector3.down,9).Where(h=>h.normal.y>.7f&&!h.collider.isTrigger).OrderBy(h=>Mathf.Abs(h.point.y-110.6f)).ToArray();
            if(hits.Length==0)continue;var h=hits[0];var blocks=Physics.OverlapCapsule(h.point+Vector3.up*.5f,h.point+Vector3.up*1.5f,.3f,~0,QueryTriggerInteraction.Ignore).Where(c=>c.bounds.max.y>h.point.y+.6f).ToArray();
            sb.AppendLine("P "+h.point+" floor="+h.collider.name+" block="+string.Join(",",blocks.Select(c=>c.name)));
        }
        var doors=UnityEngine.Object.FindObjectsOfType<DoorInteractable>();
        foreach(var d in doors){var rs=d.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);sb.AppendLine("DOOR "+PathOf(d.transform)+" bounds="+b);}
        File.WriteAllText(Work+"/W2站位与门洞诊断.txt",sb.ToString());
        RealisticFortressIntegration.Shot("W2门口站位俯视.png",new Vector3(1076,138,1118),new Vector3(1076,110,1118),true,12);
    }
    public static void AuditPassages()
    {
        EditorSceneManager.OpenScene(Target);var sb=new StringBuilder();
        foreach(var d in UnityEngine.Object.FindObjectsOfType<DoorInteractable>())
        {
            var rs=d.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
            var normal=b.size.x<b.size.z?Vector3.right:Vector3.forward;
            var q=d.transform.rotation;d.transform.rotation=q*Quaternion.Euler(0,d.openAngle,0);Physics.SyncTransforms();
            var center=new Vector3(b.center.x,b.min.y+.9f,b.center.z);var start=center-normal*1.2f;
            var hits=Physics.CapsuleCastAll(start-Vector3.up*.45f,start+Vector3.up*.45f,.25f,normal,2.4f,~0,QueryTriggerInteraction.Ignore).Where(h=>h.collider.GetComponentInParent<ThirdPersonController>()==null).ToArray();
            sb.AppendLine(PathOf(d.transform)+" center="+center+" normal="+normal+" blocked="+string.Join(",",hits.Select(h=>h.collider.name+"["+h.collider.GetType().Name+" "+h.collider.bounds+"]")));
            d.transform.rotation=q;
        }
        File.WriteAllText(Work+"/W2房门通行诊断.txt",sb.ToString());
    }
    public static void FixDoorCollision()
    {
        EditorSceneManager.OpenScene(Target);var sb=new StringBuilder();int fixes=0;
        foreach(var d in UnityEngine.Object.FindObjectsOfType<DoorInteractable>())
        {
            var rs=d.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);var normal=b.size.x<b.size.z?Vector3.right:Vector3.forward;
            var q=d.transform.rotation;d.transform.rotation=q*Quaternion.Euler(0,d.openAngle,0);Physics.SyncTransforms();var center=new Vector3(b.center.x,b.min.y+1,b.center.z);var start=center-normal;
            foreach(var h in Physics.CapsuleCastAll(start-Vector3.up*.4f,start+Vector3.up*.4f,.23f,normal,2,~0,QueryTriggerInteraction.Ignore))
            {
                var c=h.collider;if(c==null||c.GetComponentInParent<ThirdPersonController>()!=null||c.GetComponentInParent<DoorInteractable>()!=null)continue;
                var filter=c.GetComponent<MeshFilter>();
                if(c is BoxCollider&&filter!=null&&filter.sharedMesh!=null)
                {var mc=c.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=filter.sharedMesh;UnityEngine.Object.DestroyImmediate(c);fixes++;}
            }
            d.transform.rotation=q;
        }
        sb.AppendLine("门洞范围方盒碰撞改为原模型精确碰撞="+fixes);EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());File.WriteAllText(Work+"/W2门洞碰撞修复.txt",sb.ToString());AuditPassages();
    }
    public static void FixPlacement()
    {
        report=new StringBuilder();EditorSceneManager.OpenScene(Target);Physics.SyncTransforms();var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();
        if(!NavMesh.SamplePosition(player.transform.position,out var origin,3,NavMesh.AllAreas))throw new Exception("出生点导航缺失");
        var captain=UnityEngine.Object.FindObjectOfType<GuardCaptain>();captain.transform.position=Reach(new Vector3(1075,110.6f,1117),origin.position);
        var hub=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Single(p=>p.trainingHub);hub.transform.position=Reach(new Vector3(1074,108.8f,1110),origin.position);
        foreach(Transform t in hub.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
        var model=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Transit/DispatchTerminal"),hub.transform,false);model.name="TrainingAccessTerminal";var rs=model.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);model.transform.localScale*=1.4f/b.size.y;b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);model.transform.position+=hub.transform.position-new Vector3(b.center.x,b.min.y,b.center.z);foreach(var c in model.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
        // Leave a visible pedestrian gap between the central gate and its surrounding loose decoration.
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());File.WriteAllText(Work+"/W2站位修正.txt","队长="+captain.transform.position+" 训练入口="+hub.transform.position);Review();
    }
    public static void FinalBake()
    {
        EditorSceneManager.OpenScene(Target);var doors=UnityEngine.Object.FindObjectsOfType<DoorInteractable>();var rotations=doors.Select(d=>d.transform.rotation).ToArray();
        for(int i=0;i<doors.Length;i++)doors[i].transform.rotation=rotations[i]*Quaternion.Euler(0,doors[i].openAngle,0);Physics.SyncTransforms();
        var surface=UnityEngine.Object.FindObjectOfType<NavMeshSurface>();var saved=surface.navMeshData;surface.BuildNavMesh();surface.RemoveData();EditorUtility.CopySerialized(surface.navMeshData,saved);surface.navMeshData=saved;surface.AddData();
        for(int i=0;i<doors.Length;i++)doors[i].transform.rotation=rotations[i];
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();
        AssetDatabase.DeleteAsset("Assets/Scenes/W2_LifeDiagnostic.unity");
    }
    static void Service(WorldTravelPoint p,string title,string description)
    {
        var box=p.GetComponent<BoxCollider>();box.center=Vector3.up;box.size=new Vector3(1.6f,2,1.6f);box.isTrigger=true;
        foreach(var c in p.GetComponentsInChildren<Collider>())if(c!=box){c.isTrigger=true;c.enabled=false;}
        var n=p.GetComponent<ProximityNotice>();if(n==null)n=p.gameObject.AddComponent<ProximityNotice>();n.title=title;n.description=description;n.radius=2.5f;
    }
    static Vector3 Person(Transform parent,string path,RuntimeAnimatorController controller)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab==null)throw new Exception("缺少人物 "+path);var go=UnityEngine.Object.Instantiate(prefab,parent,false);go.name="ResidentModel";
        foreach(var c in go.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
        var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);float scale=1.8f/Mathf.Max(.1f,b.size.y);go.transform.localScale*=scale;var offset=new Vector3(0,(parent.position.y-b.min.y)*scale,0);go.transform.localPosition=offset;
        var a=go.GetComponentInChildren<Animator>();if(a!=null){a.runtimeAnimatorController=controller;a.applyRootMotion=false;}return offset;
    }
    static void AddNpc(Transform root,string id,string model,Vector3 p,RuntimeAnimatorController controller)
    {var go=new GameObject(W2SideQuests.Get(id).npcName);go.transform.SetParent(root,false);go.transform.position=p;var col=go.AddComponent<CapsuleCollider>();col.center=Vector3.up*.9f;col.height=1.8f;col.radius=.35f;Person(go.transform,model,controller);go.AddComponent<NpcQuestGiver>().def=W2SideQuests.Get(id);report.AppendLine("NPC "+id+" "+p);}
    static void Site(Transform root,string id,Vector3 p,string label)
    {
        var go=new GameObject(label);go.transform.SetParent(root,false);go.transform.position=p;var box=go.AddComponent<BoxCollider>();box.center=Vector3.up*.6f;box.size=new Vector3(1.4f,1.2f,1.4f);box.isTrigger=true;var site=go.AddComponent<W2QuestSite>();site.questId=id;site.actionLabel=label;
        var prefab=Resources.Load<GameObject>("Transit/DispatchTerminal");if(prefab!=null){var model=UnityEngine.Object.Instantiate(prefab,go.transform,false);var rs=model.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);model.transform.localScale*=1.2f/Mathf.Max(.1f,b.size.y);b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);model.transform.position+=p-new Vector3(b.center.x,b.min.y,b.center.z);foreach(var c in model.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);}
        report.AppendLine("调查点 "+id+" "+p);
    }
}
