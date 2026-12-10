using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using EditorAnimatorController = UnityEditor.Animations.AnimatorController;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;

public static class SiegeCampaignSetup
{
    const string Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement";
    const string Base="Assets/RPGMonsterBundlePBR/RPGMonsterWave01PBR/";
    public static void Apply()
    {
        Directory.CreateDirectory("Assets/Resources/Siege");Directory.CreateDirectory("Assets/Resources/UI/Shift");AssetDatabase.Refresh();
        foreach(string name in new[]{"Orc","EvilMage","Golem"})MakeMonster(name);
        CopyUI();
        var city=EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");Backup(city.path);
        var ladders=GameObject.Find("FortressAccessLadders");if(ladders!=null)UnityEngine.Object.DestroyImmediate(ladders);
        var newRoot=new GameObject("SiegeCampaignServices");
        var old=city.GetRootGameObjects().FirstOrDefault(r=>r!=newRoot&&r.name==newRoot.name);if(old!=null)UnityEngine.Object.DestroyImmediate(old);
        var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();var model=UnityEngine.Object.FindObjectOfType<GuardCaptain>().GetComponentInChildren<Animator>();
        MakeService<SurvivalMerchant>(newRoot.transform,"堡垒补给商人",new Vector3(1091,107.4f,1093),model);
        MakeService<SurvivalMerchant>(newRoot.transform,"村庄补给商人",new Vector3(1204,104.3f,1228),model);
        MakeService<FortressRecoveryPoint>(newRoot.transform,"村庄传送装配台",new Vector3(1208,104.3f,1223),null);
        Vector3[] sites={new Vector3(1212,104.3f,1230),new Vector3(1205,104.8f,1284),new Vector3(1184,105.8f,1041)};
        for(int i=0;i<3;i++){var site=MakeService<FortressRecoveryPoint>(newRoot.transform,"传送组件回收点"+i,sites[i],null);site.piece=i;site.label=new[]{"回收相位线圈","回收能源电池","回收控制芯片"}[i];}
        // Keep just two useful, upright wall access routes using the authored stairs asset.
        var stairs=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ApocalypticWasteland/UrbanAssets/Prefabs/MetalStairs.prefab");
        if(stairs!=null)
        {
            Fit(stairs,newRoot.transform,"东侧城墙登高梯",new Bounds(new Vector3(1120,111.45f,1074.5f),new Vector3(3.6f,11.5f,27)));
            Ramp(newRoot.transform.Find("东侧城墙登高梯"),new Vector3(1120,105.7f,1061),new Vector3(1120,117.2f,1088));
            var platform=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ApocalypticWasteland/UrbanAssets/Prefabs/MetalPlatformShort1.prefab");
            if(platform!=null)Fit(platform,newRoot.transform,"城墙登梯落脚平台",new Bounds(new Vector3(1120,117.1f,1090.5f),new Vector3(3.6f,.2f,5)));
            var obstruction=GameObject.Find("RealisticFortress_Core").transform.Find("Walls/StrongWallGate00/BrickBase004 (6)/lod/BrickBase00_lod008");if(obstruction!=null)obstruction.gameObject.SetActive(true);
            var entryNotch=GameObject.Find("RealisticFortress_Core").transform.Find("Walls/StrongWallCorner00 (2)/BrickBase004");if(entryNotch!=null)entryNotch.gameObject.SetActive(false);
        }
        Bake();EditorSceneManager.SaveScene(city);
        var hospital=EditorSceneManager.OpenScene("Assets/Scenes/W1_Hospital.unity");Backup(hospital.path);
        foreach(var boss in UnityEngine.Object.FindObjectsOfType<MedusaBoss>(true))
        {
            var oldVisual=boss.transform.Find("BossVisual_Replaceable");if(oldVisual!=null)UnityEngine.Object.DestroyImmediate(oldVisual.gameObject);
            if(boss.transform.Find("ResourceBossVisual")==null){var visual=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Siege/EvilMage"),boss.transform,false);visual.name="ResourceBossVisual";visual.transform.localScale*=1.2f;}
        }
        foreach(var monster in UnityEngine.Object.FindObjectsOfType<Monster>(true))
        {
            foreach(Transform t in monster.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);
            var visual=UnityEngine.Object.Instantiate(Resources.Load<GameObject>(monster.kind==Monster.Kind.Spitter?"Siege/EvilMage":"Siege/Orc"),monster.transform,false);visual.name="ResourceCreatureVisual";
        }
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ApocalypticWasteland/UrbanAssets/Prefabs/MetalStairs.prefab");
        if(prefab!=null)
        {
            var previous=GameObject.Find("HospitalResourceStairs");if(previous!=null)UnityEngine.Object.DestroyImmediate(previous);
            foreach(var t in hospital.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>t.name.StartsWith("Floor2Stairs_")||t.name.StartsWith("RoofStairs_")).ToArray())if(t!=null)UnityEngine.Object.DestroyImmediate(t.gameObject);
            var root=new GameObject("HospitalResourceStairs");Fit(prefab,root.transform,"一楼至二楼资源楼梯",new Bounds(new Vector3(0,4,140),new Vector3(3.6f,8,16)));Fit(prefab,root.transform,"二楼至天台资源楼梯",new Bounds(new Vector3(11,11,140),new Vector3(3.6f,6,16)));
        }
        var gate=GameObject.Find("TrainingCredentialGate");
        if(gate!=null)
        {
            var mat=gate.GetComponent<Renderer>().sharedMaterial;
            // Close both bypass lanes; the existing credential gate remains the only opening.
            Wall("StairGateWestSeal",new Vector3(-9.1f,3.9f,130.8f),new Vector3(13.7f,7.8f,.4f),mat);
            Wall("StairGateEastSeal",new Vector3(9.1f,3.9f,130.8f),new Vector3(13.7f,7.8f,.4f),mat);
            Wall("StairGateTopSeal",new Vector3(0,5.5f,130.8f),new Vector3(4.5f,4.6f,.4f),mat);
        }
        Bake();EditorSceneManager.SaveScene(hospital);AssetDatabase.SaveAssets();
        File.WriteAllText(Work+"/攻城与生存场景接入.txt","攻城服务、村庄恢复点、两处城墙资源梯及医院资源楼梯已接入。需要运行验收与视觉检查。\n");
    }
    static void Backup(string path){File.Copy(path,Work+"/"+Path.GetFileNameWithoutExtension(path)+"_BeforeSiege_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);}
    static void Bake()
    {
        Physics.SyncTransforms();foreach(var surface in UnityEngine.Object.FindObjectsOfType<NavMeshSurface>())
        {
            var saved=surface.navMeshData;surface.BuildNavMesh();if(saved!=null){surface.RemoveData();EditorUtility.CopySerialized(surface.navMeshData,saved);surface.navMeshData=saved;surface.AddData();EditorUtility.SetDirty(saved);}
        }
    }
    static void Ramp(Transform visual,Vector3 bottom,Vector3 top)
    {
        foreach(var c in visual.GetComponentsInChildren<Collider>())c.enabled=false;
        var go=new GameObject("平滑阶梯碰撞");go.transform.SetParent(visual,false);var right=Vector3.Cross(Vector3.up,(top-bottom).normalized).normalized*1.45f;
        var mesh=new Mesh();mesh.vertices=new[]{go.transform.InverseTransformPoint(bottom-right),go.transform.InverseTransformPoint(bottom+right),go.transform.InverseTransformPoint(top-right),go.transform.InverseTransformPoint(top+right)};mesh.triangles=new[]{0,2,1,2,3,1};mesh.RecalculateNormals();mesh.RecalculateBounds();
        Directory.CreateDirectory("Assets/Resources/Siege/Collision");string path="Assets/Resources/Siege/Collision/"+visual.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old!=null){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);go.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    static void MakeMonster(string name)
    {
        string path=Base+"Meshes/Character/"+name+"Mesh.fbx";var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(source==null)throw new Exception("缺少怪物模型 "+path);
        var root=new GameObject(name);var model=UnityEngine.Object.Instantiate(source,root.transform,false);var rs=model.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);model.transform.localScale*=((name=="Golem")?3.4f:1.85f)/b.size.y;b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);model.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
        foreach(var r in rs)r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/RPGMonsterBundlePBR/CommonStuffs/Materials/PBRDefault.mat");
        var anim=model.GetComponent<Animator>();if(anim==null)anim=model.AddComponent<Animator>();
        string ctl="Assets/Resources/Siege/"+name+".controller";var controller=AssetDatabase.LoadAssetAtPath<EditorAnimatorController>(ctl);if(controller==null)controller=EditorAnimatorController.CreateAnimatorControllerAtPath(ctl);
        var sm=controller.layers[0].stateMachine;foreach(var s in sm.states)sm.RemoveState(s.state);if(!controller.parameters.Any(p=>p.name=="Moving"))controller.AddParameter("Moving",AnimatorControllerParameterType.Bool);
        var clips=Directory.GetFiles(Base+"Animations/"+name,"*.fbx").SelectMany(p=>AssetDatabase.LoadAllAssetsAtPath(p.Replace('\\','/')).OfType<AnimationClip>()).Where(c=>!c.name.StartsWith("__")).ToArray();
        var idle=sm.AddState("Idle");idle.motion=clips.FirstOrDefault(c=>c.name.ToLowerInvariant().Contains("idle"));var walk=sm.AddState("Walk");walk.motion=clips.FirstOrDefault(c=>c.name.ToLowerInvariant().Contains("walk"))??idle.motion;sm.defaultState=idle;
        var a=idle.AddTransition(walk);a.hasExitTime=false;a.duration=.15f;a.AddCondition(AnimatorConditionMode.If,0,"Moving");var z=walk.AddTransition(idle);z.hasExitTime=false;z.duration=.15f;z.AddCondition(AnimatorConditionMode.IfNot,0,"Moving");anim.runtimeAnimatorController=controller;anim.applyRootMotion=false;model.AddComponent<CreatureAnimation>();
        foreach(string trigger in new[]{"Attack","Die"})if(!controller.parameters.Any(p=>p.name==trigger))controller.AddParameter(trigger,AnimatorControllerParameterType.Trigger);
        var attack=sm.AddState("Attack");attack.motion=clips.FirstOrDefault(c=>c.name.ToLowerInvariant().Contains("attack01"))??idle.motion;
        var dead=sm.AddState("Dead");dead.motion=clips.FirstOrDefault(c=>c.name.ToLowerInvariant().Contains("die"))??idle.motion;
        foreach(var state in new[]{idle,walk}){var tr=state.AddTransition(attack);tr.hasExitTime=false;tr.duration=.1f;tr.AddCondition(AnimatorConditionMode.If,0,"Attack");}
        var exit=attack.AddTransition(idle);exit.hasExitTime=true;exit.exitTime=.9f;exit.duration=.15f;
        foreach(var state in new[]{idle,walk,attack}){var tr=state.AddTransition(dead);tr.hasExitTime=false;tr.duration=.1f;tr.AddCondition(AnimatorConditionMode.If,0,"Die");}
        PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Siege/"+name+".prefab");UnityEngine.Object.DestroyImmediate(root);
    }
    static T MakeService<T>(Transform parent,string name,Vector3 pos,Animator npc) where T:Component
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=pos;var col=go.AddComponent<BoxCollider>();col.center=Vector3.up;col.size=new Vector3(1.4f,2,1.4f);col.isTrigger=true;
        if(npc!=null){var body=UnityEngine.Object.Instantiate(npc.gameObject,go.transform,false);body.transform.localPosition=Vector3.zero;}
        else{var terminal=Resources.Load<GameObject>("Transit/DispatchTerminal");if(terminal!=null)Fit(terminal,go.transform,"操作终端",new Bounds(pos+Vector3.up*.7f,new Vector3(1,1.4f,.8f)));}
        return go.AddComponent<T>();
    }
    static void Fit(GameObject prefab,Transform parent,string name,Bounds bounds)
    {
        var go=UnityEngine.Object.Instantiate(prefab,parent);go.name=name;go.transform.position=Vector3.zero;var rs=go.GetComponentsInChildren<Renderer>();if(rs.Length==0)return;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
        go.transform.localScale=Vector3.Scale(go.transform.localScale,new Vector3(bounds.size.x/Mathf.Max(.01f,b.size.x),bounds.size.y/Mathf.Max(.01f,b.size.y),bounds.size.z/Mathf.Max(.01f,b.size.z)));b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);go.transform.position+=bounds.center-b.center;
    }
    static void Wall(string name,Vector3 p,Vector3 scale,Material mat){var old=GameObject.Find(name);if(old!=null)UnityEngine.Object.DestroyImmediate(old);var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.position=p;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=mat;}
    static void CopyUI()
    {
        string source="Assets/Shift - Complete Sci-Fi UI/Textures/Border/Cut/Cut Frame - 3px.png";string dest="Assets/Resources/UI/Shift/Panel.png";if(!File.Exists(dest))AssetDatabase.CopyAsset(source,dest);
        source="Assets/Shift - Complete Sci-Fi UI/Textures/Background/Background Basic.png";dest="Assets/Resources/UI/Shift/Background.png";if(!File.Exists(dest))AssetDatabase.CopyAsset(source,dest);
    }
}
