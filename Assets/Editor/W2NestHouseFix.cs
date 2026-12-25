using System;
using System.Linq;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using MedusaHorror.Gameplay;

public static class W2NestHouseFix
{
    const string Scene = "Assets/Scenes/W2_Stronghold.unity";
    const string CaveRoot = "巢穴洞口_洞穴资源包";
    const string Foundation = "幸存者小屋_地基修复";

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var terrain = UnityEngine.Object.FindObjectOfType<Terrain>();
        var nest = UnityEngine.Object.FindObjectsOfType<TrailSite>().FirstOrDefault(s => s.kind == TrailSite.SiteKind.Nest);
        var house = UnityEngine.Object.FindObjectsOfType<TrailSite>().FirstOrDefault(s => s.kind == TrailSite.SiteKind.Survivor);
        if (!terrain || !nest || !house) throw new InvalidOperationException("W2 缺少地形、巢穴或幸存者小屋。");

        RepairHouseFoundation(house, terrain);
        ReplaceNestVisual(nest, terrain);

        var surface = GameObject.Find("CampaignNavigation").GetComponent<NavMeshSurface>();
        var nav = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Scenes/W2_RealisticFortressNavigation.asset");
        if (!nav) throw new InvalidOperationException("找不到 W2 导航资源");
        var backup = Path.GetFullPath("../PlayerAnimationWork/AssetReplacement/BeforeNestHouse");
        Directory.CreateDirectory(backup);
        foreach (var asset in new[] { Scene, AssetDatabase.GetAssetPath(nav) })
        {
            var file = Path.Combine(backup, Path.GetFileName(asset));
            if (!File.Exists(file)) File.Copy(asset, file);
        }
        var doors = UnityEngine.Object.FindObjectsOfType<DoorInteractable>();
        var rotations = doors.Select(door => door.transform.rotation).ToArray();
        var gate = UnityEngine.Object.FindObjectsOfType<WardService>().FirstOrDefault(service => service.shutter);
        try
        {
            foreach (var door in doors) door.transform.rotation *= Quaternion.Euler(0, door.openAngle, 0);
            if (gate) gate.gameObject.SetActive(false);
            Physics.SyncTransforms();
            surface.BuildNavMesh();
        }
        finally
        {
            for (var i = 0; i < doors.Length; i++) doors[i].transform.rotation = rotations[i];
            if (gate) gate.gameObject.SetActive(true);
        }
        var rebuilt = surface.navMeshData;
        if (!rebuilt || rebuilt == nav) throw new InvalidOperationException("导航烘焙未生成独立结果");
        surface.RemoveData();
        EditorUtility.CopySerialized(rebuilt, nav);
        surface.navMeshData = nav;
        surface.AddData();
        UnityEngine.Object.DestroyImmediate(rebuilt);
        EditorUtility.SetDirty(nav);
        Physics.SyncTransforms();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("W2 保存失败");
        AssetDatabase.SaveAssetIfDirty(nav);
        var p = nest.transform.position;
        SiegeSceneAudit.Render("W2巢穴入口", p + new Vector3(1, 2.4f, -13), p + Vector3.up * 2);
        var h = house.transform.position;
        SiegeSceneAudit.Render("W2小屋地基", h + new Vector3(10, 2, -10), h + new Vector3(6, 1, 4));
        VerifyWalk(terrain, p + new Vector3(0,0,-8), Vector3.forward, 8.6f, "进入巢穴");
        VerifyWalk(terrain, h + new Vector3(5.1f,0,-6.3f), Vector3.forward, 6.1f, "正门步道");
    }

    static void VerifyWalk(Terrain terrain, Vector3 start, Vector3 direction, float distance, string label)
    {
        start.y = Ground(terrain,start) + .1f;
        var probe = new GameObject("通行检查");
        try
        {
            probe.transform.position = start;
            var controller = probe.AddComponent<CharacterController>();
            controller.center = Vector3.up * .9f;
            controller.height = 1.8f;
            controller.radius = .28f;
            controller.stepOffset = .3f;
            Physics.SyncTransforms();
            for (float t=0; t<distance; t+=.04f)
                controller.Move(direction*.04f + Vector3.down*.055f);
            float traveled = Vector3.Dot(probe.transform.position-start,direction);
            Debug.Log($"W2WALK {label} {traveled:F2}/{distance:F2} 落点 {probe.transform.position}");
            if (traveled < distance-.25f) throw new InvalidOperationException(label+"未通过");
        }
        finally { UnityEngine.Object.DestroyImmediate(probe); }
    }

    static float Ground(Terrain terrain, Vector3 position) =>
        terrain.SampleHeight(position) + terrain.transform.position.y;

    static void RepairHouseFoundation(TrailSite house, Terrain terrain)
    {
        var p = house.transform.position;
        var old = house.transform.Find(Foundation);
        if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var root = new GameObject(Foundation).transform;
        root.SetParent(house.transform, true);
        root.position = p;
        var material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/_DLNK/Stronghold Village/Source/Materials/1.9/Bricks/StoneWall01.mat");
        if (!material) throw new InvalidOperationException("缺少小屋石砌材质");
        var center = p + new Vector3(6, 0, 6);
        float bottom = p.y;
        for (int x = 0; x <= 12; x += 2)
        for (int z = 0; z <= 12; z += 2)
            bottom = Mathf.Min(bottom, Ground(terrain, p + new Vector3(x, 0, z)));
        bottom -= .25f;
        Block(root, "石砌地基", new Vector3(center.x,(bottom+p.y-.08f)*.5f,center.z),
            new Vector3(11.96f,p.y-.08f-bottom,11.96f), material);

        var threshold = p + new Vector3(5.1f, .01f, .32f);
        var approach = threshold - Vector3.forward * 6;
        approach.y = Ground(terrain, approach) - .04f;
        var ramp = Block(root, "正门步道", (threshold + approach) * .5f, new Vector3(1.75f,.25f,
            Vector3.Distance(threshold,approach)), material);
        ramp.rotation = Quaternion.LookRotation(threshold - approach, Vector3.up);
        ramp.position -= ramp.up * .125f;
    }

    static Transform Block(Transform parent, string name, Vector3 center, Vector3 size, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetPositionAndRotation(center, Quaternion.identity);
        cube.transform.localScale = size;
        cube.transform.SetParent(parent, true);
        cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        return cube.transform;
    }

    static void ReplaceNestVisual(TrailSite nest, Terrain terrain)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(nest))
            PrefabUtility.UnpackPrefabInstance(nest.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (Transform child in nest.transform.Cast<Transform>().ToArray())
            UnityEngine.Object.DestroyImmediate(child.gameObject);
        foreach (var renderer in nest.GetComponents<Renderer>()) renderer.enabled = false;
        foreach (var collider in nest.GetComponents<Collider>()) UnityEngine.Object.DestroyImmediate(collider);

        var root = new GameObject(CaveRoot).transform;
        root.SetParent(nest.transform, true);
        var p = nest.transform.position;
        p.y = Ground(terrain,p);
        root.position = p;
        const string wall = "Walls/Cavern_Wall_Med-01";
        const string rock = "Rocks/Cavern_Boulder-01";
        Fit(root,wall,"左侧洞壁",p+new Vector3(-4,1.9f,0),new Vector3(2.6f,4.6f,9),90);
        Fit(root,wall,"右侧洞壁",p+new Vector3(4,1.9f,0),new Vector3(2.6f,4.6f,9),-90);
        Fit(root,wall,"后侧洞壁",p+new Vector3(0,1.9f,4.2f),new Vector3(9.5f,4.6f,2.5f),180);
        Fit(root,rock,"洞顶",p+new Vector3(0,5,0),new Vector3(11,3,10),0);
        Fit(root,"Crystals/CrystalShardCluster_B","感染结晶",p+new Vector3(2,.65f,2.7f),new Vector3(1.4f,1.5f,1.3f),25);
        var terminal = Resources.Load<GameObject>("Transit/RelayTerminal");
        if (!terminal) throw new InvalidOperationException("缺少巢穴核心终端");
        var core = UnityEngine.Object.Instantiate(terminal,root);
        core.name = "巢穴控制核心";
        core.transform.position = p + new Vector3(0, .1f, 2);
        var trigger = core.AddComponent<BoxCollider>();
        trigger.center = Vector3.up * .7f;
        trigger.size = new Vector3(1.4f,1.5f,1.15f);
        trigger.isTrigger = true;
        var light = core.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 6;
        light.intensity = 1.3f;
        light.color = new Color(.6f,.85f,.43f);
    }

    static void Fit(Transform parent, string path, string label, Vector3 center, Vector3 size, float yaw)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LowPolyCaverns/Prefabs/" + path + ".prefab");
        if (!prefab) throw new InvalidOperationException("缺少洞穴预制件：" + path);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = label;
        go.transform.rotation = Quaternion.Euler(0,yaw,0);
        var renderers = go.GetComponentsInChildren<Renderer>();
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        var scale = new Vector3(size.x / b.size.x,size.y / b.size.y,size.z / b.size.z);
        if (Mathf.Abs(yaw)==90) (scale.x,scale.z) = (scale.z,scale.x);
        go.transform.localScale = Vector3.Scale(go.transform.localScale,scale);
        b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        go.transform.position += center - b.center;
        go.transform.SetParent(parent,true);
    }
}
