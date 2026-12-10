using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using MedusaHorror.Gameplay;
using MedusaHorror.UI;
using MedusaHorror.Core;

namespace MedusaHorror.EditorTools
{
    public static class CampaignArtUpgrade
    {
        const string Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement";
        const string Art="Assets/Art/CampaignUpgrade";
        const string Base="Assets/_DLNK/Stronghold Village/[PREFABS]/00_Building Assets/";
        const string Wall=Base+"_BuildHouse/_Legacy/_Old Blocks/Strong Wall/StrongWall00.prefab";
        const string Tower=Base+"_BuildHouse/_Legacy/_Old Blocks/Strong Wall/SimpleWallTower00.prefab";
        const string House=Base+"Building Advanced/_Buildings Premade/Classic/House/CityHouse09 10x10.prefab";
        const string Gate=Base+"Building Props/Exterior/GatePassage00.prefab";
        const string People="Assets/Sci_Fi_Characters_Pack_Vol.2/";
        const string Omar=People+"Sci_Fi_Character_010/Prefab/Omar_01.prefab";
        const string Officer=People+"Sci_Fi_Character_06/Prefabs/Sci_Fi_Character_06_01.prefab";
        public static void CleanSceneRenderers()
        {
            foreach(var scenePath in new[]{CampaignWorldSetup.CityPath,"Assets/Scenes/W3_Subway.unity"})
            {
                var scene=EditorSceneManager.OpenScene(scenePath);int count=0;
                foreach(var root in scene.GetRootGameObjects())foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var filter=renderer.GetComponent<MeshFilter>();if(filter==null||filter.sharedMesh==null)continue;
                    var materials=renderer.sharedMaterials;int n=filter.sharedMesh.subMeshCount;
                    if(materials.Length>n){renderer.sharedMaterials=materials.Take(n).ToArray();count++;}
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Debug.Log(scenePath+" 清理多余材质槽 "+count);
            }
            AssetDatabase.SaveAssets();
        }
        public static void TuneStationLighting()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/W3_Subway.unity");
            foreach(var light in UnityEngine.Object.FindObjectsOfType<Light>(true))
            {light.intensity=Mathf.Min(light.intensity,.45f);light.range=Mathf.Min(light.range,9);light.shadows=LightShadows.None;}
            foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/LeartesStudios"}))
            {
                var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));if(m==null||!m.HasProperty("_EmissionColor"))continue;
                var tex=m.GetTexture("_EmissionMap");m.SetColor("_EmissionColor",tex!=null?Color.white*.12f:Color.black);EditorUtility.SetDirty(m);
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();FinishStation();
        }
        public static void FixCompleteSceneCompatibility()
        {
            var report=new System.Text.StringBuilder();
            foreach(string path in new[]{CampaignWorldSetup.CityPath,"Assets/Scenes/W3_Subway.unity"})
            {
                var scene=EditorSceneManager.OpenScene(path);int fixedBoxes=0;
                var collisionRoot=new GameObject("MirroredCollisionCompatibility").transform;
                foreach(var box in UnityEngine.Object.FindObjectsOfType<BoxCollider>(true))
                {
                    var scale=box.transform.lossyScale;if(scale.x>=0&&scale.y>=0&&scale.z>=0)continue;
                    var go=new GameObject(box.name+"_Collision");go.layer=box.gameObject.layer;go.transform.SetParent(collisionRoot);go.transform.position=box.transform.TransformPoint(box.center);go.transform.rotation=box.transform.rotation;go.SetActive(box.gameObject.activeInHierarchy);
                    var replacement=go.AddComponent<BoxCollider>();replacement.size=Vector3.Scale(box.size,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));replacement.isTrigger=box.isTrigger;replacement.sharedMaterial=box.sharedMaterial;replacement.enabled=box.enabled;
                    UnityEngine.Object.DestroyImmediate(box);fixedBoxes++;
                }
                // 原包使用 HDRP 烘焙数据，Built-in 中不能继续引用空光照图。
                if(path.Contains("W3_"))
                {
                    Lightmapping.lightingDataAsset=null;LightmapSettings.lightmaps=new LightmapData[0];
                    foreach(var renderer in UnityEngine.Object.FindObjectsOfType<Renderer>(true)){renderer.lightmapIndex=-1;renderer.realtimeLightmapIndex=-1;}
                    foreach(var light in UnityEngine.Object.FindObjectsOfType<Light>(true)){light.lightmapBakeType=LightmapBakeType.Realtime;if(light.intensity>20)light.intensity=2;}
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);report.AppendLine(path+" 已修正镜像碰撞体 "+fixedBoxes);
            }
            File.WriteAllText(Work+"/完整场景兼容修复.txt",report.ToString());FinishStation();
        }
        public static void FinishStation()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/W3_Subway.unity");
            var player=UnityEngine.Object.FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();var board=UnityEngine.Object.FindObjectOfType<TrainBoardPoint>();
            board.stationReturn=player.transform.position;
            var anchor=GameObject.Find("StationDispatchAnchor");if(anchor==null)anchor=new GameObject("StationDispatchAnchor");
            anchor.transform.position=Reachable(player.transform.position,player.transform.position+Vector3.right*2);
            var notice=board.GetComponent<ProximityNotice>();if(notice==null)notice=board.gameObject.AddComponent<ProximityNotice>();notice.title="列车登车口";notice.description="按 E 选择目的地，所有线路单程200信用点。";notice.radius=8;
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            foreach(var renderer in player.GetComponentsInChildren<Renderer>(true))renderer.forceRenderingOff=true;
            var camera=new GameObject("StationReviewCamera").AddComponent<Camera>();camera.transform.position=player.transform.position+Vector3.up*1.65f;camera.transform.LookAt(board.transform.position+Vector3.up*1.6f);camera.farClipPlane=600;camera.nearClipPlane=.05f;
            var rt=new RenderTexture(1600,1000,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();File.WriteAllBytes(Work+"/W3_完整站台实景.png",tex.EncodeToPNG());RenderTexture.active=null;camera.targetTexture=null;UnityEngine.Object.DestroyImmediate(tex);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
        public static void ApplyCompleteStation()
        {
            const string target="Assets/Scenes/W3_Subway.unity";
            var old=EditorSceneManager.OpenScene(target);var gameplay=new GameObject("StationGameplay");
            foreach(var root in old.GetRootGameObjects())
                if(root.GetComponent<Camera>()!=null||root.GetComponent<Cinemachine.CinemachineVirtualCamera>()!=null||root.GetComponentInChildren<MedusaHorror.Player.ThirdPersonController>()!=null||root.GetComponent<LevelIntro>()!=null||root.GetComponent<SubwayEncounter>()!=null||root.GetComponent<TrainBoardPoint>()!=null)
                    root.transform.SetParent(gameplay.transform,true);
            var scene=EditorSceneManager.OpenScene("Assets/LeartesStudios/SubwayStation/Scenes/SubwayStation.unity",OpenSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            foreach(var root in scene.GetRootGameObjects())
            {
                root.transform.position+=new Vector3(-37,-2,-20);
                foreach(var t in root.GetComponentsInChildren<Transform>(true))GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                foreach(var c in root.GetComponentsInChildren<Camera>(true))c.gameObject.SetActive(false);
                foreach(var listener in root.GetComponentsInChildren<AudioListener>(true))listener.enabled=false;
                foreach(var light in root.GetComponentsInChildren<Light>(true))if(light.intensity>20)light.intensity=2;
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    if(filter.sharedMesh==null||filter.GetComponent<Collider>()!=null)continue;
                    if(filter.name.Contains("LOD")&&!filter.name.Contains("LOD0"))continue;
                    var collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;
                }
            }
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gameplay,scene);EditorSceneManager.CloseScene(old,true);
            foreach(var g in AssetDatabase.FindAssets("t:Material",new[]{"Assets/LeartesStudios"}))ConvertMaterial(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)));
            var nav=new GameObject("StationNavigation").AddComponent<Unity.AI.Navigation.NavMeshSurface>();nav.collectObjects=Unity.AI.Navigation.CollectObjects.Volume;nav.center=new Vector3(0,2,0);nav.size=new Vector3(110,35,190);nav.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;nav.BuildNavMesh();
            if(nav.navMeshData==null)throw new InvalidOperationException("完整站台没有可生成的导航。");
            var player=gameplay.GetComponentInChildren<MedusaHorror.Player.ThirdPersonController>();player.transform.position=Walkable(new Vector3(-5,0,-10))+Vector3.up*.05f;
            Debug.Log("完整站台出生点 "+player.transform.position);
            var board=gameplay.GetComponentInChildren<TrainBoardPoint>();board.transform.position=Reachable(player.transform.position,new Vector3(5,0,0));
            foreach(var c in board.GetComponentsInChildren<Renderer>())c.enabled=false;
            var encounters=gameplay.GetComponentsInChildren<SubwayEncounter>();
            for(int i=0;i<encounters.Length;i++)encounters[i].transform.position=Reachable(player.transform.position,new Vector3(-3,0,15+i*9));
            string navPath="Assets/Scenes/W3_CompleteStationNavigation.asset";var existing=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(navPath);
            if(existing==null)AssetDatabase.CreateAsset(nav.navMeshData,navPath);else{EditorUtility.CopySerialized(nav.navMeshData,existing);nav.navMeshData=existing;}
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.16f,.19f,.23f);
            EditorSceneManager.SaveScene(scene,target);AssetDatabase.SaveAssets();
            File.WriteAllText(Work+"/W3完整场景接入结果.txt","Leartes 原版完整站台已接入，保留其原列车与原布局；旧站台几何未叠加。出生点="+player.transform.position+"；登车点="+board.transform.position+"。仍需票务和行车回归。\n");
        }
        public static void InspectStation()
        {
            var sb=new System.Text.StringBuilder();
            foreach(var path in new[]{"Assets/Scenes/W3_Subway.unity","Assets/LeartesStudios/SubwayStation/Scenes/SubwayStation.unity"})
            {
                var scene=EditorSceneManager.OpenScene(path);sb.AppendLine("SCENE "+path);
                foreach(var root in scene.GetRootGameObjects())
                {
                    sb.AppendLine("ROOT "+root.name+" "+root.transform.position);
                    foreach(var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if(t.GetComponents<MonoBehaviour>().Any(c=>c!=null&&c.GetType().Namespace!=null&&c.GetType().Namespace.StartsWith("MedusaHorror")))
                            sb.AppendLine("GAMEPLAY "+t.name+" "+t.position+" | "+string.Join(",",t.GetComponents<MonoBehaviour>().Where(c=>c!=null).Select(c=>c.GetType().Name)));
                        if(path.Contains("Leartes")&&(t.name.Contains("Train")||t.name.Contains("Floor")||t.name.Contains("Platform"))&&t.GetComponent<Renderer>()!=null)
                            sb.AppendLine("GEOMETRY "+t.name+" "+t.GetComponent<Renderer>().bounds);
                    }
                }
            }
            File.WriteAllText(Work+"/完整地铁玩法迁移检查.txt",sb.ToString());
        }
        public static void PrepareCharacterMeshes()
        {
            foreach(var path in AssetDatabase.GetDependencies(Omar,true).Where(p=>p.EndsWith(".FBX",StringComparison.OrdinalIgnoreCase)))
            {
                var importer=AssetImporter.GetAtPath(path) as ModelImporter;
                if(importer!=null&&!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}
            }
        }
        public static void ApplyCharacters()
        {
            Directory.CreateDirectory(Art);AssetDatabase.Refresh();
            string playerPath="Assets/Prefabs/Kazuko_W1_Player.prefab";
            string backup=Work+"/Kazuko_W1_Player.before-art.prefab";
            if(!File.Exists(backup))File.Copy(playerPath,backup);
            var player=PrefabUtility.LoadPrefabContents(playerPath);
            try
            {
                var old=player.GetComponentInChildren<Animator>();
                var rig=player.GetComponent<MedusaHorror.Player.PlayerAnimRig>();
                if(old==null||rig==null)throw new InvalidOperationException("缺少原角色动画接口，停止替换。");
                var controller=old.runtimeAnimatorController;
                string swordPath=Art+"/CampaignSword.prefab";
                if(AssetDatabase.LoadAssetAtPath<GameObject>(swordPath)==null)
                {
                    var sword=old.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Kazuko_claymore");
                    if(sword==null)throw new InvalidOperationException("未找到原剑模型，停止替换。");
                    var copy=UnityEngine.Object.Instantiate(sword.gameObject);copy.transform.SetParent(null);copy.transform.position=Vector3.zero;copy.transform.rotation=Quaternion.identity;
                    PrefabUtility.SaveAsPrefabAsset(copy,swordPath);UnityEngine.Object.DestroyImmediate(copy);
                }
                var body=CreatePerson(Omar,player.transform,"CampaignPlayerBody",1.78f,controller,out var offset);
                var anim=body.GetComponentInChildren<Animator>();
                var ik=body.AddComponent<MedusaHorror.Player.PlayerIKRig>();var oldIk=old.GetComponent<MedusaHorror.Player.PlayerIKRig>();
                if(oldIk!=null)EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(oldIk),ik);
                ik.animator=anim;ik.animRig=rig;rig.animator=anim;rig.modelRootYOffset=offset.y;rig.swordPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(swordPath);
                UnityEngine.Object.DestroyImmediate(old.gameObject);
                PrefabUtility.SaveAsPrefabAsset(player,playerPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(player);}
            var scene=EditorSceneManager.OpenScene(CampaignWorldSetup.CityPath);
            var captain=UnityEngine.Object.FindObjectOfType<GuardCaptain>();
            if(captain==null)throw new InvalidOperationException("未找到队长，停止替换。");
            var previous=captain.GetComponentInChildren<Animator>();var captainController=previous!=null?previous.runtimeAnimatorController:null;
            if(captainController==null)captainController=AssetDatabase.LoadAssetAtPath<GameObject>(playerPath).GetComponentInChildren<Animator>().runtimeAnimatorController;
            var model=CreatePerson(Officer,captain.transform,"Captain_FieldUniform",1.82f,captainController,out var captainOffset);
            captain.modelRootOffset=captainOffset;
            if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            File.WriteAllText(Work+"/人物接入结果.txt","主角 Omar 与队长战术装模型已接入，沿用现有控制器、视角规则和关键帧握点。需运行验证步行、三连击、切枪与存档。\n");
        }
        static GameObject CreatePerson(string path,Transform parent,string name,float height,RuntimeAnimatorController controller,out Vector3 offset)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(source==null)throw new InvalidOperationException("缺少人物："+path);
            var body=UnityEngine.Object.Instantiate(source,parent,false);body.name=name;
            var anim=body.GetComponentInChildren<Animator>();if(anim==null||!anim.isHuman)throw new InvalidOperationException("人物骨骼不兼容："+path);
            var rs=body.GetComponentsInChildren<SkinnedMeshRenderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
            float scale=height/b.size.y;body.transform.localScale*=scale;
            offset=new Vector3(0,-b.min.y*scale,0);body.transform.localPosition=offset;
            anim.runtimeAnimatorController=controller;anim.applyRootMotion=false;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            return body;
        }
        public static void ApplyCompleteFortress()
        {
            const string source="Assets/_DLNK/Stronghold Village/DemoScene/Stronghold Village/Stronghold Exterior.unity";
            var original=EditorSceneManager.OpenScene(CampaignWorldSetup.CityPath);
            var art=original.GetRootGameObjects().FirstOrDefault(g=>g.name=="Stronghold_ReplaceArtRoot");
            if(art==null)throw new InvalidOperationException("未找到旧玩法容器，请从接入前备份恢复后执行。");
            var gameplay=new GameObject("CampaignGameplay");
            foreach(var t in art.GetComponentsInChildren<Transform>(true).ToArray())
                if(t!=null&&(t.GetComponent<GuardCaptain>()!=null||t.GetComponent<WorldTravelPoint>()!=null))t.SetParent(gameplay.transform,true);
            foreach(var r in original.GetRootGameObjects())
                if(r!=gameplay&&r!=art&&(r.GetComponentInChildren<MedusaHorror.Player.ThirdPersonController>()!=null||r.GetComponent<Camera>()!=null||r.GetComponent<Cinemachine.CinemachineVirtualCamera>()!=null))r.transform.SetParent(gameplay.transform,true);
            var scene=EditorSceneManager.OpenScene(source,OpenSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            foreach(var root in scene.GetRootGameObjects())
            {
                foreach(var t in root.GetComponentsInChildren<Transform>(true))GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                foreach(var camera in root.GetComponentsInChildren<Camera>(true))camera.gameObject.SetActive(false);
                foreach(var listener in root.GetComponentsInChildren<AudioListener>(true))listener.enabled=false;
            }
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gameplay,scene);
            EditorSceneManager.CloseScene(original,true);
            // 保留原作者场景布局；仅移动玩法对象到可走道路上。
            Physics.SyncTransforms();
            var navGo=new GameObject("CampaignNavigation");var nav=navGo.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
            nav.collectObjects=Unity.AI.Navigation.CollectObjects.Volume;nav.center=new Vector3(-25,46,-20);nav.size=new Vector3(180,65,180);
            nav.useGeometry=UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;nav.overrideVoxelSize=true;nav.voxelSize=.16f;nav.BuildNavMesh();
            if(nav.navMeshData==null)throw new InvalidOperationException("完整堡垒导航生成失败。");
            var spawn=Walkable(new Vector3(-10,42,-20));
            var player=gameplay.GetComponentInChildren<MedusaHorror.Player.ThirdPersonController>();player.transform.position=spawn+Vector3.up*.15f;
            var captain=gameplay.GetComponentInChildren<GuardCaptain>();captain.transform.position=Walkable(spawn+new Vector3(-3,0,4));
            captain.transform.rotation=Quaternion.LookRotation(spawn-captain.transform.position);
            foreach(var point in gameplay.GetComponentsInChildren<WorldTravelPoint>())
            {
                Vector3 desired=point.destination=="W2_Wasteland"?new Vector3(3,42,-40):point.destination=="W3_Subway"?new Vector3(3,42,3):point.destination=="W0_Base"?new Vector3(-18,42,-20):new Vector3(-24,42,-11);
                point.transform.position=Walkable(desired);
                foreach(var light in point.GetComponentsInChildren<Light>())light.gameObject.SetActive(false);
            }
            foreach(var folder in new[]{"Assets/_DLNK","Assets/Sci_Fi_Characters_Pack_Vol.2","Assets/LeartesStudios"})
                foreach(var g in AssetDatabase.FindAssets("t:Material",new[]{folder}))ConvertMaterial(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)));
            string navPath="Assets/Scenes/W2_CompleteFortressNavigation.asset";
            var existing=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(navPath);
            if(existing==null)AssetDatabase.CreateAsset(nav.navMeshData,navPath);else{EditorUtility.CopySerialized(nav.navMeshData,existing);nav.navMeshData=existing;}
            EditorSceneManager.SaveScene(scene,CampaignWorldSetup.CityPath);AssetDatabase.SaveAssets();
            File.WriteAllText(Work+"/W2完整场景接入结果.txt","使用 Stronghold Exterior 原版完整地图，未叠加旧地图或重搭建筑。出生点="+spawn+"；队长="+captain.transform.position+"。需继续运行验收。\n");
        }
        static Vector3 Walkable(Vector3 desired)
        {
            if(UnityEngine.AI.NavMesh.SamplePosition(desired,out var hit,12,UnityEngine.AI.NavMesh.AllAreas))return hit.position;
            throw new InvalidOperationException("完整场景中找不到可走位置："+desired);
        }
        public static void FinishCompleteFortress()
        {
            var scene=EditorSceneManager.OpenScene(CampaignWorldSetup.CityPath);
            var player=UnityEngine.Object.FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
            var gameplay=GameObject.Find("CampaignGameplay").transform;
            var captain=UnityEngine.Object.FindObjectOfType<GuardCaptain>();
            var previous=captain.GetComponentInChildren<Animator>();
            var controller=player.GetComponentInChildren<Animator>().runtimeAnimatorController;
            CreatePerson(Officer,captain.transform,"Captain_FieldUniform",1.82f,controller,out var offset);captain.modelRootOffset=offset;
            if(previous!=null)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            if(!UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Any(p=>p.destination=="W0_Base"))
            {
                var go=new GameObject("GuardTrainingEntrance");go.transform.SetParent(gameplay,false);go.transform.position=Walkable(new Vector3(-18,42,-20));
                var collider=go.AddComponent<BoxCollider>();collider.center=Vector3.up;collider.size=new Vector3(2,2,2);collider.isTrigger=true;
                var point=go.AddComponent<WorldTravelPoint>();point.destination="W0_Base";point.label="保安队 · 进入训练场";
                var notice=go.AddComponent<ProximityNotice>();notice.title="保安队训练场";notice.description="按 E 进入；达到10级后，可在训练台解锁第三人称。";notice.radius=6;
            }
            var sb=new System.Text.StringBuilder();
            var points=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>();
            foreach(var point in points)
            {
                var path=new UnityEngine.AI.NavMeshPath();
                UnityEngine.AI.NavMesh.CalculatePath(player.transform.position,point.transform.position,UnityEngine.AI.NavMesh.AllAreas,path);
                if(path.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)point.transform.position=Reachable(player.transform.position,point.transform.position);
                UnityEngine.AI.NavMesh.CalculatePath(player.transform.position,point.transform.position,UnityEngine.AI.NavMesh.AllAreas,path);
                if(path.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)throw new InvalidOperationException("出生点无法走到入口："+point.name+" "+path.status);
                sb.AppendLine("PASS "+point.destination+" "+point.transform.position+" 导航路径完整");
            }
            var captainPath=new UnityEngine.AI.NavMeshPath();UnityEngine.AI.NavMesh.CalculatePath(player.transform.position,captain.transform.position,UnityEngine.AI.NavMesh.AllAreas,captainPath);
            if(captainPath.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete){captain.transform.position=Reachable(player.transform.position,captain.transform.position);UnityEngine.AI.NavMesh.CalculatePath(player.transform.position,captain.transform.position,UnityEngine.AI.NavMesh.AllAreas,captainPath);}
            if(captainPath.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)throw new InvalidOperationException("出生点无法走到队长。");
            sb.AppendLine("PASS 保安队队长导航路径完整");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Work+"/W2完整地图通路检查.txt",sb.ToString());
            Inspect();
        }
        static Vector3 Reachable(Vector3 from,Vector3 desired)
        {
            for(float radius=0;radius<=24;radius+=2)
                for(int i=0;i<16;i++)
                    for(int height=0;height<3;height++)
                    {
                        var candidate=desired+new Vector3(Mathf.Cos(i*Mathf.PI/8)*radius,height*2,Mathf.Sin(i*Mathf.PI/8)*radius);
                        if(!UnityEngine.AI.NavMesh.SamplePosition(candidate,out var hit,1.5f,UnityEngine.AI.NavMesh.AllAreas))continue;
                        var path=new UnityEngine.AI.NavMeshPath();UnityEngine.AI.NavMesh.CalculatePath(from,hit.position,UnityEngine.AI.NavMesh.AllAreas,path);
                        if(path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete)return hit.position;
                    }
            throw new InvalidOperationException("原地图附近没有与出生点连通的交互位置："+desired);
        }
        public static void Inspect()
        {
            var sb=new System.Text.StringBuilder();
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Kazuko_W1_Player.prefab");
            foreach(var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                var components=t.GetComponents<Component>();
                if(t==prefab.transform||components.Any(c=>c is Animator||c is MonoBehaviour))
                    sb.AppendLine("PLAYER "+t.name+" | "+string.Join(",",components.Where(c=>c!=null).Select(c=>c.GetType().Name)));
            }
            foreach(var c in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if(c==null)continue;var so=new SerializedObject(c);var it=so.GetIterator();
                while(it.NextVisible(true))if(it.propertyType==SerializedPropertyType.ObjectReference&&it.objectReferenceValue!=null)
                    sb.AppendLine(c.GetType().Name+"."+it.propertyPath+"="+it.objectReferenceValue.name+" | "+AssetDatabase.GetAssetPath(it.objectReferenceValue));
            }
            var train=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LeartesStudios/SubwayStation/Art/Prefabs/SM_Train_A.prefab");
            if(train!=null)foreach(var r in train.GetComponentsInChildren<Renderer>())sb.AppendLine("TRAIN "+r.name+" "+r.bounds);
            File.WriteAllText(Work+"/正式人物与列车接口.txt",sb.ToString());
            var scene=EditorSceneManager.OpenScene(CampaignWorldSetup.CityPath);
            var missing=scene.GetRootGameObjects().Sum(r=>r.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)));
            sb.AppendLine("W2 missing scripts="+missing);
            var player=UnityEngine.Object.FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
            foreach(var p in UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>())
            {
                var path=new UnityEngine.AI.NavMeshPath();UnityEngine.AI.NavMesh.CalculatePath(player.transform.position,p.transform.position,UnityEngine.AI.NavMesh.AllAreas,path);
                sb.AppendLine("入口 "+p.name+" "+p.destination+" "+p.transform.position+" path="+path.status);
            }
            File.WriteAllText(Work+"/正式人物与列车接口.txt",sb.ToString());
            var camera=new GameObject("ReviewCamera").AddComponent<Camera>();camera.transform.position=new Vector3(100,125,-140);camera.transform.LookAt(new Vector3(-25,45,-20));camera.farClipPlane=1600;camera.fieldOfView=55;
            var rt=new RenderTexture(1600,1000,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();File.WriteAllBytes(Work+"/W2_实际场景总览.png",tex.EncodeToPNG());RenderTexture.active=null;
            UnityEngine.Object.DestroyImmediate(tex);camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
        static void ConvertMaterial(Material m)
        {
            if(m==null)return;
            if(m.shader!=null&&m.shader.isSupported&&!m.shader.name.Contains("InternalError")&&!m.shader.name.Contains("Universal")&&!m.shader.name.Contains("HDRP")&&!m.shader.name.Contains("Shader Graphs"))return;
            Texture albedo=null,normal=null,emission=null;Vector2 tiling=Vector2.one,offset=Vector2.zero;
            var so=new SerializedObject(m);var textures=so.FindProperty("m_SavedProperties.m_TexEnvs");
            for(int i=0;textures!=null&&i<textures.arraySize;i++)
            {
                var pair=textures.GetArrayElementAtIndex(i);string key=pair.FindPropertyRelative("first").stringValue.ToLowerInvariant();
                var tex=pair.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;if(tex==null)continue;
                string n=tex.name.ToLowerInvariant();
                if(key=="_maintex"||key.Contains("albedo")||key.Contains("basecolor")||key=="_basemap"||n.EndsWith("_b")||n.Contains("albedo")||n.Contains("diffuse"))
                {albedo=tex;tiling=pair.FindPropertyRelative("second.m_Scale").vector2Value;offset=pair.FindPropertyRelative("second.m_Offset").vector2Value;}
                if(key.Contains("bump")||key.Contains("normalmap")||n.EndsWith("_n"))normal=tex;
                if(key.Contains("emission")||n.EndsWith("_e"))emission=tex;
            }
            m.shader=Shader.Find("Standard");m.shaderKeywords=new string[0];m.color=Color.white;m.mainTexture=albedo;m.mainTextureScale=tiling;m.mainTextureOffset=offset;m.SetFloat("_Glossiness",.22f);
            if(normal!=null){m.SetTexture("_BumpMap",normal);m.EnableKeyword("_NORMALMAP");}
            if(emission!=null){m.SetTexture("_EmissionMap",emission);m.SetColor("_EmissionColor",Color.white);m.EnableKeyword("_EMISSION");}
            m.renderQueue=-1;EditorUtility.SetDirty(m);
        }
    }
}
