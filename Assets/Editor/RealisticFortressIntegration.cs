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
public static class RealisticFortressIntegration
{
    const string Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement";
    static RealisticFortressIntegration(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string command="Temp/RealisticFortressCommand.txt";
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlaying||!File.Exists(command))return;
        var action=File.ReadAllText(command).Trim();File.Delete(command);
        try{if(action=="views")Views();else Inspect();}catch(Exception e){File.WriteAllText(Work+"/写实堡垒检查错误.txt",e.ToString());Debug.LogException(e);}
    }
    static void Inspect()
    {
        var setup=EditorSceneManager.GetSceneManagerSetup();
        var sb=new StringBuilder();
        try
        {
            foreach(var path in new[]{"Assets/_DLNK/Stronghold Village/DemoScene/Stronghold Village/Stronghold Exterior.unity","Assets/Scenes/W2_Wasteland.unity"})
            {
                var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                sb.AppendLine("SCENE "+path);
                foreach(var root in scene.GetRootGameObjects())Describe(root.transform,sb,0);
                EditorSceneManager.CloseScene(scene,true);
            }
            File.WriteAllText(Work+"/写实堡垒分组与荒原落点.txt",sb.ToString());
        }
        finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
    }
    static void Describe(Transform t,StringBuilder sb,int depth)
    {
        var rs=t.GetComponentsInChildren<Renderer>(true);
        var bounds=new Bounds(t.position,Vector3.zero);
        if(rs.Length>0){bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);}
        sb.AppendLine(new string(' ',depth*2)+t.name+" pos="+t.position+" renderers="+rs.Length+" bounds="+bounds);
        var terrain=t.GetComponent<Terrain>();if(terrain!=null)sb.AppendLine("TERRAIN size="+terrain.terrainData.size+" position="+t.position);
        if(depth<2)foreach(Transform child in t)Describe(child,sb,depth+1);
    }
    static void Views()
    {
        var setup=EditorSceneManager.GetSceneManagerSetup();var sb=new StringBuilder();
        try
        {
            var source=EditorSceneManager.OpenScene("Assets/_DLNK/Stronghold Village/DemoScene/Stronghold Village/Stronghold Exterior.unity",OpenSceneMode.Additive);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(source);
            foreach(var r in source.GetRootGameObjects())if(r.name!="_Stronghold Village")r.SetActive(false);
            foreach(var t in source.GetRootGameObjects().Single(r=>r.name=="_Stronghold Village").GetComponentsInChildren<Transform>(true))
                if(t.name.ToLowerInvariant().Contains("gate"))sb.AppendLine("GATE "+t.name+" "+t.position);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;
            var sun=new GameObject("ReviewSun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(55,30,0);
            Shot("写实核心俯视.png",new Vector3(-25,170,0),new Vector3(-25,42,0),true,110);
            Shot("写实核心斜视.png",new Vector3(95,115,100),new Vector3(-25,45,-10),false,100);
            EditorSceneManager.CloseScene(source,true);
            var wild=EditorSceneManager.OpenScene("Assets/Scenes/W2_Wasteland.unity",OpenSceneMode.Additive);UnityEngine.SceneManagement.SceneManager.SetActiveScene(wild);
            var terrain=wild.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Terrain>()).Single();
            for(int z=1060;z<=1340;z+=20){for(int x=960;x<=1160;x+=20)sb.Append(x+","+z+":"+terrain.SampleHeight(new Vector3(x,0,z)).ToString("F1")+" ");sb.AppendLine();}
            Shot("原荒原候选落点.png",new Vector3(1120,450,1190),new Vector3(1120,100,1190),true,230);
            File.WriteAllText(Work+"/写实堡垒城门与地形.txt",sb.ToString());EditorSceneManager.CloseScene(wild,true);
        }finally{if(setup.Any(s=>s.isLoaded))EditorSceneManager.RestoreSceneManagerSetup(setup);}
    }
    public static void Shot(string name,Vector3 pos,Vector3 target,bool ortho,float size)
    {
        var camera=new GameObject("FortressIntegrationReview").AddComponent<Camera>();camera.transform.position=pos;camera.transform.LookAt(target,ortho?Vector3.forward:Vector3.up);camera.orthographic=ortho;camera.orthographicSize=size;camera.farClipPlane=1000;
        var rt=new RenderTexture(1400,1000,24);var previous=RenderTexture.active;
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var tex=new Texture2D(1400,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1400,1000),0,0);tex.Apply();File.WriteAllBytes(Work+"/"+name,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);}
        finally{RenderTexture.active=previous;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(camera.gameObject);}
    }
    const string Target="Assets/Scenes/W2_Stronghold.unity", Art="Assets/Art/RealisticFortress";
    static readonly Vector3 Offset=new Vector3(1110,64.5f,1120);
    public static void Apply()
    {
        Directory.CreateDirectory(Art+"/Meshes");AssetDatabase.Refresh();
        File.Copy(Target,Work+"/W2_卡通堡垒接入前_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        var current=EditorSceneManager.OpenScene(Target);
        var gameplay=current.GetRootGameObjects().Single(r=>r.name=="CampaignGameplay");
        var source=EditorSceneManager.OpenScene("Assets/_DLNK/Stronghold Village/DemoScene/Stronghold Village/Stronghold Exterior.unity",OpenSceneMode.Additive);
        var core=source.GetRootGameObjects().Single(r=>r.name=="_Stronghold Village");
        // Copy height samples before closing the source; its terrain and material assets stay untouched.
        var sourceTerrain=source.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Terrain>()).Single();
        var sourceData=sourceTerrain.terrainData;var sourcePosition=sourceTerrain.transform.position;
        var target=EditorSceneManager.OpenScene("Assets/Scenes/W2_Wasteland.unity",OpenSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(target);
        // Keep the original wasteland art, with the current player/captain/services replacing duplicate gameplay.
        foreach(var root in target.GetRootGameObjects())
        {
            if(root.GetComponent<Light>()!=null||root.GetComponent<WindZone>()!=null||root.GetComponent<Terrain>()!=null||root.name=="UrbanEnvironment"||root.name=="NatureEnvironment"||root.name=="ReflectionProbes")continue;
            UnityEngine.Object.DestroyImmediate(root);
        }
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(core,target);
        core.name="RealisticFortress_Core";
        if(PrefabUtility.IsPartOfPrefabInstance(core))PrefabUtility.UnpackPrefabInstance(core,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        foreach(var t in core.GetComponentsInChildren<Transform>(true))GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        // The north-west wall continues into the discarded author demo; retain only the enclosed fortress.
        foreach(var t in core.GetComponentsInChildren<Transform>(true).OrderByDescending(t=>Depth(t)).ToArray())
            if(t!=null&&t!=core.transform&&t.GetComponent<Renderer>()!=null&&t.position.z>48)UnityEngine.Object.DestroyImmediate(t.gameObject);
        core.transform.position+=Offset;
        foreach(var light in core.GetComponentsInChildren<Light>(true)){light.shadows=LightShadows.None;light.renderMode=LightRenderMode.ForceVertex;light.range=Mathf.Min(light.range,8);}
        foreach(var probe in core.GetComponentsInChildren<ReflectionProbe>(true))probe.enabled=false;
        var terrain=target.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Terrain>()).Single();
        const string terrainPath=Art+"/W2_FortressTerrain.asset";
        var data=UnityEngine.Object.Instantiate(terrain.terrainData);var oldData=AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
        if(oldData==null)AssetDatabase.CreateAsset(data,terrainPath);else{EditorUtility.CopySerialized(data,oldData);UnityEngine.Object.DestroyImmediate(data);data=oldData;}
        terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;
        int n=data.heightmapResolution;var heights=data.GetHeights(0,0,n,n);var origin=terrain.transform.position;
        for(int z=0;z<n;z++)for(int x=0;x<n;x++)
        {
            float wx=origin.x+x*data.size.x/(n-1),wz=origin.z+z*data.size.z/(n-1);
            float sx=wx-Offset.x,sz=wz-Offset.z;
            float edge=Mathf.Max(Mathf.Max(-87-sx,sx-32),Mathf.Max(-91-sz,sz-45));
            float blend=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(edge/18));if(blend<=0)continue;
            float h=sourceData.GetInterpolatedHeight((sx-sourcePosition.x)/sourceData.size.x,(sz-sourcePosition.z)/sourceData.size.z)+Offset.y-origin.y;
            heights[z,x]=Mathf.Lerp(heights[z,x],h/data.size.y,blend);
        }
        data.SetHeights(0,0,heights);terrain.Flush();terrain.detailObjectDistance=45;terrain.treeDistance=200;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gameplay,target);
        EditorSceneManager.CloseScene(current,true);EditorSceneManager.CloseScene(source,true);
        var report=new StringBuilder();Optimize(core,report);
        Physics.SyncTransforms();
        var nav=new GameObject("CampaignNavigation").AddComponent<NavMeshSurface>();nav.collectObjects=CollectObjects.Volume;nav.center=new Vector3(1130,120,1130);nav.size=new Vector3(300,90,360);nav.useGeometry=NavMeshCollectGeometry.PhysicsColliders;nav.overrideVoxelSize=true;nav.voxelSize=.22f;nav.BuildNavMesh();
        if(nav.navMeshData==null)throw new Exception("写实堡垒导航生成失败");
        const string navPath="Assets/Scenes/W2_RealisticFortressNavigation.asset";var oldNav=AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
        if(oldNav==null)AssetDatabase.CreateAsset(nav.navMeshData,navPath);else{EditorUtility.CopySerialized(nav.navMeshData,oldNav);nav.navMeshData=oldNav;}
        var player=gameplay.GetComponentInChildren<ThirdPersonController>();var spawn=Walk(new Vector3(-10,42,-20)+Offset);
        player.transform.position=spawn+Vector3.up*.15f;
        var captain=gameplay.GetComponentInChildren<GuardCaptain>();captain.transform.position=Connected(new Vector3(-13,42,-15)+Offset,spawn);
        foreach(var p in gameplay.GetComponentsInChildren<WorldTravelPoint>())
        {
            Vector3 desired=p.destination=="W2_Wasteland"?new Vector3(8,41,-40):p.destination=="W0_Base"?new Vector3(-18,43,-20):p.destination=="W1_Hospital"?new Vector3(-24,43,-11):new Vector3(3,41,3);
            p.transform.position=Connected(desired+Offset,spawn);report.AppendLine("入口 "+p.destination+" "+p.transform.position);
        }
        var layout=gameplay.GetComponent<FortressLayout>();if(layout==null)layout=gameplay.AddComponent<FortressLayout>();layout.revision=3;layout.safeSpawn=player.transform.position;
        foreach(var camera in gameplay.GetComponentsInChildren<Camera>()){camera.farClipPlane=350;camera.useOcclusionCulling=true;}
        Lightmapping.lightingDataAsset=null;LightmapSettings.lightmaps=new LightmapData[0];
        foreach(var r in target.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Renderer>(true))){r.lightmapIndex=-1;r.realtimeLightmapIndex=-1;}
        EditorSceneManager.SaveScene(target,Target);AssetDatabase.SaveAssets();
        report.AppendLine("原 W2 荒原环境 + Stronghold Village 核心，布局版本3。原 W2_Wasteland 与原包资源未修改。");
        report.AppendLine("总 Renderer="+target.GetRootGameObjects().Sum(r=>r.GetComponentsInChildren<Renderer>(true).Length)+" Collider="+target.GetRootGameObjects().Sum(r=>r.GetComponentsInChildren<Collider>(true).Length));
        File.WriteAllText(Work+"/写实堡垒接入结果.txt",report.ToString());
        Shot("写实堡垒接入总览.png",new Vector3(1100,330,1140),new Vector3(1100,105,1140),true,180);
        Shot("写实堡垒院内.png",spawn+new Vector3(0,1.7f,0),captain.transform.position+Vector3.up*1.4f,false,100);
    }
    static int Depth(Transform t){int n=0;while(t.parent!=null){n++;t=t.parent;}return n;}
    public static void Finish()
    {
        var scene=EditorSceneManager.OpenScene(Target);var sb=new StringBuilder();int missing=0;
        foreach(var t in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)))missing+=GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        var terrain=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Terrain>()).Single();
        // The old wasteland grass profile uses oversized clumps inside the new courtyard.
        // Clear details only in the fortress footprint, preserving the rest of the original wasteland.
        var data=terrain.terrainData;int n=data.detailResolution;
        if(n>0)for(int layer=0;layer<data.detailPrototypes.Length;layer++)
        {var detail=data.GetDetailLayer(0,0,n,n,layer);for(int z=0;z<n;z++)for(int x=0;x<n;x++){float wx=terrain.transform.position.x+x*data.size.x/n,wz=terrain.transform.position.z+z*data.size.z/n;if(wx>1018&&wx<1152&&wz>1020&&wz<1175)detail[z,x]=0;}data.SetDetailLayer(0,0,layer,detail);}
        data.treeInstances=data.treeInstances.Where(tree=>{var p=terrain.transform.position+Vector3.Scale(tree.position,data.size);return p.x<1018||p.x>1152||p.z<1020||p.z>1175;}).ToArray();
        var core=GameObject.Find("RealisticFortress_Core");
        foreach(var t in core.GetComponentsInChildren<Transform>(true))if(t.name.StartsWith("StrongWall")&&t.position.z>Offset.z+45)sb.AppendLine("外围延长墙 "+t.name+" "+t.position);
        var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();
        sb.AppendLine("移除缺失脚本="+missing+" 出生点="+player.transform.position);
        foreach(var point in UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>())
        {var path=new NavMeshPath();NavMesh.CalculatePath(player.transform.position,point.transform.position,NavMesh.AllAreas,path);sb.AppendLine(point.destination+" "+path.status);if(path.status!=NavMeshPathStatus.PathComplete)throw new Exception("入口不连通");}
        var village=Walk(MedusaHorror.Gameplay.VillageTrail.Safe);var villagePath=new NavMeshPath();NavMesh.CalculatePath(player.transform.position,village,NavMesh.AllAreas,villagePath);sb.AppendLine("堡垒到旧村庄 "+villagePath.status+" 转折点="+villagePath.corners.Length);
        if(villagePath.status!=NavMeshPathStatus.PathComplete)throw new Exception("堡垒到村庄广场旁未连通");
        sb.AppendLine("路径 "+string.Join(" -> ",villagePath.corners.Select(p=>p.ToString())));
        var gate=Walk(new Vector3(1127,106,1076));var toGate=new NavMeshPath();NavMesh.CalculatePath(player.transform.position,gate,NavMesh.AllAreas,toGate);sb.AppendLine("院内到城门外="+toGate.status+" "+string.Join(" -> ",toGate.corners.Select(p=>p.ToString())));
        var toVillage=new NavMeshPath();NavMesh.CalculatePath(gate,village,NavMesh.AllAreas,toVillage);sb.AppendLine("城门外到村庄="+toVillage.status+" "+string.Join(" -> ",toVillage.corners.Select(p=>p.ToString())));
        Directory.CreateDirectory(Art+"/Materials");
        var replacements=new System.Collections.Generic.Dictionary<Material,Material>();
        foreach(var r in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ParticleSystemRenderer>(true)))
        {
            var slots=r.sharedMaterials;
            for(int i=0;i<slots.Length;i++)
            {
                var material=slots[i];if(material!=null&&material.shader!=null&&material.shader.isSupported)continue;
                if(material==null){r.enabled=false;continue;}
                if(r.name.ToLowerInvariant().Contains("refraction")){r.enabled=false;continue;}
                if(!replacements.TryGetValue(material,out var copy))
                {copy=new Material(Shader.Find("Particles/Standard Unlit"));copy.name=material.name+"_Builtin";if(material.HasProperty("_MainTex"))copy.mainTexture=material.GetTexture("_MainTex");copy.SetFloat("_Mode",2);copy.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);copy.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);copy.SetFloat("_ZWrite",0);copy.renderQueue=3000;AssetDatabase.CreateAsset(copy,AssetDatabase.GenerateUniqueAssetPath(Art+"/Materials/"+copy.name+".mat"));replacements[material]=copy;}
                slots[i]=copy;
            }
            r.sharedMaterials=slots;
        }
        // Trim the author-demo wall extension after spatial merging; the enclosed northern wall ends at z=45.
        foreach(var f in core.GetComponentsInChildren<MeshFilter>())
        {
            var mesh=f.sharedMesh;if(mesh==null||!AssetDatabase.GetAssetPath(mesh).StartsWith(Art+"/Meshes/"))continue;
            var vertices=mesh.vertices;var triangles=mesh.triangles;var keep=new System.Collections.Generic.List<int>();
            for(int i=0;i<triangles.Length;i+=3){var center=(vertices[triangles[i]]+vertices[triangles[i+1]]+vertices[triangles[i+2]])/3;if(center.z<=Offset.z+45){keep.Add(triangles[i]);keep.Add(triangles[i+1]);keep.Add(triangles[i+2]);}}
            if(keep.Count!=triangles.Length){mesh.triangles=keep.ToArray();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);}
        }
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        var captain=UnityEngine.Object.FindObjectOfType<GuardCaptain>();
        foreach(var r in player.GetComponentsInChildren<Renderer>(true))r.forceRenderingOff=true;
        Shot("写实堡垒院内.png",player.transform.position+Vector3.up*1.65f,captain.transform.position+Vector3.up*1.5f,false,100);
        Shot("写实堡垒外观.png",new Vector3(1170,122,1175),new Vector3(1080,114,1100),false,100);
        File.WriteAllText(Work+"/写实堡垒收尾.txt",sb.ToString());
    }
    static Vector3 Walk(Vector3 desired){if(NavMesh.SamplePosition(desired,out var hit,8,NavMesh.AllAreas))return hit.position;throw new Exception("无可走地面 "+desired);}
    static Vector3 Connected(Vector3 desired,Vector3 spawn)
    {
        for(int rad=0;rad<=18;rad+=2)for(int i=0;i<12;i++)
        {var p=desired+new Vector3(Mathf.Cos(i*Mathf.PI/6)*rad,0,Mathf.Sin(i*Mathf.PI/6)*rad);if(!NavMesh.SamplePosition(p,out var hit,3,NavMesh.AllAreas))continue;var path=new NavMeshPath();if(NavMesh.CalculatePath(spawn,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)return hit.position;}
        throw new Exception("目标无法连通 "+desired);
    }
    public static void Optimize(GameObject core,StringBuilder report)
    {
        int before=core.GetComponentsInChildren<Renderer>(true).Length;
        // Keep the authored highest-detail geometry, then merge by material and 12m cell for local culling.
        var excluded=new System.Collections.Generic.HashSet<Renderer>();
        foreach(var group in core.GetComponentsInChildren<LODGroup>(true))
        {var lods=group.GetLODs();foreach(var l in lods.Skip(1))foreach(var r in l.renderers)if(r!=null&&!lods[0].renderers.Contains(r))excluded.Add(r);UnityEngine.Object.DestroyImmediate(group);}
        var batches=new System.Collections.Generic.Dictionary<string,System.Collections.Generic.List<CombineInstance>>();
        var mats=new System.Collections.Generic.Dictionary<string,Material>();
        foreach(var r in core.GetComponentsInChildren<MeshRenderer>(true))
        {
            var f=r.GetComponent<MeshFilter>();if(excluded.Contains(r)||r.GetComponentInParent<DoorInteractable>()!=null||!r.enabled||!r.gameObject.activeInHierarchy||f==null||f.sharedMesh==null)continue;
            var m=r.sharedMaterials;var c=r.bounds.center;
            for(int s=0;s<Mathf.Min(m.Length,f.sharedMesh.subMeshCount);s++)
            {if(m[s]==null)continue;string key=Mathf.FloorToInt(c.x/12)+"_"+Mathf.FloorToInt(c.z/12)+"_"+m[s].GetInstanceID();if(!batches.ContainsKey(key)){batches[key]=new System.Collections.Generic.List<CombineInstance>();mats[key]=m[s];}batches[key].Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=s,transform=r.localToWorldMatrix});}
        }
        var combined=new GameObject("FortressSpatialBatches");combined.transform.SetParent(core.transform,true);int idx=0;
        foreach(var pair in batches)
        {
            var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,name="FortressCell_"+idx};mesh.CombineMeshes(pair.Value.ToArray(),true,true);mesh.RecalculateBounds();
            string path=Art+"/Meshes/Cell_"+idx+++".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}
            var go=new GameObject(mesh.name);go.transform.SetParent(combined.transform,true);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=mats[pair.Key];renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;renderer.receiveShadows=true;
        }
        foreach(var r in core.GetComponentsInChildren<MeshRenderer>(true).Where(r=>!r.transform.IsChildOf(combined.transform)&&r.GetComponentInParent<DoorInteractable>()==null).ToArray())UnityEngine.Object.DestroyImmediate(r);
        // Existing colliders preserve doors/stairs. Correct negative-scale boxes without touching the resource prefabs.
        foreach(var box in core.GetComponentsInChildren<BoxCollider>(true).ToArray())
        {var scale=box.transform.lossyScale;if(scale.x>=0&&scale.y>=0&&scale.z>=0)continue;var go=new GameObject("FortressCollision");go.transform.SetParent(core.transform,true);go.transform.position=box.transform.TransformPoint(box.center);go.transform.rotation=box.transform.rotation;go.SetActive(box.gameObject.activeInHierarchy);var replacement=go.AddComponent<BoxCollider>();replacement.size=Vector3.Scale(box.size,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));replacement.isTrigger=box.isTrigger;replacement.enabled=box.enabled;UnityEngine.Object.DestroyImmediate(box);}
        report.AppendLine("核心 Renderer "+before+" → "+core.GetComponentsInChildren<Renderer>(true).Length+"，保留原建筑布局与碰撞。");
    }
}
