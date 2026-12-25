using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using Unity.AI.Navigation;
using System.Linq;
using MedusaHorror.Gameplay;

public static class W2ExplorationSetup
{
    const string Scene="Assets/Scenes/W2_Stronghold.unity";
    static readonly (string name,string prefab,float x,float z,TrailSite.SiteKind kind,int bit)[] Sites={
        ("废弃军事检查站","BetonWall1",1200,1160,TrailSite.SiteKind.Checkpoint,0),
        ("废弃哨塔","SemiTower00",1260,1168,TrailSite.SiteKind.Watchtower,1),
        ("受损通讯塔","SM_Generator",1318,1205,TrailSite.SiteKind.RadioTower,2),
        ("废弃物资仓库","SubUrbRuinedProperty1",1372,1238,TrailSite.SiteKind.Warehouse,3),
        ("怪物巢穴","Rock7",1328,1300,TrailSite.SiteKind.Nest,4),
        ("幸存者小屋","RuralHouse00",1418,1258,TrailSite.SiteKind.Survivor,5)
    };
    public static void Run()
    {
        var scene=EditorSceneManager.OpenScene(Scene);var root=GameObject.Find("W2_ExplorationRoute")??new GameObject("W2_ExplorationRoute");
        var assets=AssetDatabase.GetAllAssetPaths();
        foreach(var s in Sites)
        {
            if(root.transform.Find(s.name)!=null)continue;
            var path=assets.FirstOrDefault(p=>p.EndsWith("/"+s.prefab+".prefab")&&(p.Contains("ApocalypticWasteland")||p.Contains("Stronghold Village")||p.Contains("SubwayStation")));
            var go=path!=null?PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)) as GameObject:GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=s.name;go.transform.SetParent(root.transform);go.transform.position=new Vector3(s.x,105.5f,s.z);go.transform.localScale*=s.prefab=="Rock7"?2f:1.2f;
            var site=go.AddComponent<TrailSite>();site.kind=s.kind;site.bit=s.bit;site.label=s.name;
            if(!go.GetComponentsInChildren<Collider>().Any())go.AddComponent<BoxCollider>();
            var marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);marker.name=s.name+"_互动标记";marker.transform.SetParent(go.transform);marker.transform.localPosition=Vector3.up*2f;marker.transform.localScale=new Vector3(.2f,.05f,.2f);Object.DestroyImmediate(marker.GetComponent<Collider>());marker.GetComponent<Renderer>().sharedMaterial=AssetDatabase.GetBuiltinExtraResource<Material>("Default-Material.mat");
        }
        var surface=Object.FindObjectOfType<NavMeshSurface>();if(surface){surface.BuildNavMesh();EditorUtility.SetDirty(surface);}
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
    public static void AlignRound34Sites()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var surface = GameObject.Find("CampaignNavigation").GetComponent<NavMeshSurface>();
        var terrain = Object.FindObjectOfType<Terrain>();
        const string navPath = "Assets/Scenes/W2_RealisticFortressNavigation.asset";
        var navAsset = AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
        if (!navAsset) throw new System.InvalidOperationException("未找到 W2 写实堡垒导航资产。");
        var backup = System.IO.Path.GetFullPath("../PlayerAnimationWork/AssetReplacement/SiegeCheck/BeforeRound34");
        System.IO.Directory.CreateDirectory(backup);
        foreach (string path in new[] { Scene, navPath })
        {
            var destination = System.IO.Path.Combine(backup, System.IO.Path.GetFileName(path));
            if (!System.IO.File.Exists(destination)) System.IO.File.Copy(path, destination);
        }

        if (!NavMesh.SamplePosition(VillageTrail.Safe, out var village, 5, NavMesh.AllAreas))
            throw new System.InvalidOperationException("村庄安全点没有有效导航。");

        foreach (var site in Object.FindObjectsOfType<TrailSite>())
        {
            if (site.kind != TrailSite.SiteKind.Nest && site.kind != TrailSite.SiteKind.Survivor) continue;
            var original = site.transform.position;
            bool nest = site.kind == TrailSite.SiteKind.Nest;
            var preferred = nest ? new Vector3(1328, 0, 1259) : original;
            bool placed = false;
            for (int step = 0; step <= 8 && !placed; step++)
            for (int side = 0; side < (step == 0 ? 1 : 12) && !placed; side++)
            {
                float angle = side * Mathf.PI / 6;
                var candidate = preferred + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (step * 4);
                candidate.y = terrain.SampleHeight(candidate) + terrain.transform.position.y;
                if (!NavMesh.SamplePosition(candidate, out var floor, 1.5f, NavMesh.AllAreas)) continue;
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(village.position, floor.position, NavMesh.AllAreas, path)
                    || path.status != NavMeshPathStatus.PathComplete) continue;
                if (nest && !NestRingWalkable(candidate, terrain, path)) continue;
                site.transform.position = candidate;
                Debug.Log("外围探索点落地 " + site.name + " " + original + " → " + candidate);
                placed = true;
            }
            if (!placed) throw new System.InvalidOperationException("无法找到可达位置：" + site.name);
        }

        var doors = Object.FindObjectsOfType<DoorInteractable>();
        var rotations = doors.Select(door => door.transform.rotation).ToArray();
        foreach (var door in doors) door.transform.rotation *= Quaternion.Euler(0, door.openAngle, 0);
        var gate = Object.FindObjectsOfType<WardService>().FirstOrDefault(service => service.shutter);
        if (gate) gate.gameObject.SetActive(false);
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        var rebuilt = surface.navMeshData;
        surface.RemoveData();
        EditorUtility.CopySerialized(rebuilt, navAsset);
        surface.navMeshData = navAsset;
        surface.AddData();
        Object.DestroyImmediate(rebuilt);
        EditorUtility.SetDirty(navAsset);
        for (int i = 0; i < doors.Length; i++) doors[i].transform.rotation = rotations[i];
        if (gate) gate.gameObject.SetActive(true);
        Physics.SyncTransforms();
        if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("无法保存 W2 场景。");
        AssetDatabase.SaveAssets();
    }

    static bool NestRingWalkable(Vector3 center, Terrain terrain, NavMeshPath path)
    {
        if (!NavMesh.SamplePosition(center, out var entry, 1.5f, NavMesh.AllAreas)) return false;
        for (int i = 0; i < 3; i++)
        {
            float angle = i * Mathf.PI * 2 / 3;
            var guard = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 8;
            float height = terrain.SampleHeight(guard) + terrain.transform.position.y;
            if (Mathf.Abs(height - center.y) > 2) return false;
            guard.y = height;
            if (!NavMesh.SamplePosition(guard, out var floor, 2, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(entry.position, floor.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete) return false;
        }
        return true;
    }
}
