using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class SouthForecourtLayout
{
    const string SceneName = "W4_NeonStreet";
    const string LayoutName = "南港 · 站前广场";
    const string Art = "Assets/SkyportArt/";
    const string BenchPath = "Assets/LeartesStudios/SubwayStation/Art/Prefabs/SM_Bench_01.prefab";

    [MenuItem("MedusaHorror/W4/预览南港站前布局")]
    public static void Preview()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != SceneName || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请退出播放并打开 W4_NeonStreet。");

        var terminal = scene.GetRootGameObjects().FirstOrDefault(o => o.name == "南港航站楼");
        if (terminal == null || terminal.transform.Find("机场原景 · 南候机厅") == null)
            throw new InvalidOperationException("找不到现有南港站体和候机厅。");

        if (terminal.transform.Find(LayoutName))
            throw new InvalidOperationException("站前布局已存在，可在层级面板中启用、隐藏或撤销。");

        var hull = Require<Material>(Art + "Hull.mat");
        var guide = Require<Material>(Art + "Guide.mat");
        var warning = Require<Material>(Art + "Warning.mat");
        var bench = Require<GameObject>(BenchPath);

        Physics.SyncTransforms();
        var route = new NavMeshPath();
        if (!NavMesh.SamplePosition(new Vector3(0, 1, -116), out var outside, 2f, NavMesh.AllAreas)
            || !NavMesh.SamplePosition(new Vector3(0, 1, -141), out var inside, 2f, NavMesh.AllAreas)
            || !NavMesh.CalculatePath(outside.position, inside.position, NavMesh.AllAreas, route)
            || route.status != NavMeshPathStatus.PathComplete)
            throw new InvalidOperationException("当前场景没有完整的南港进站导航，请先核对站体版本。");

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("预览南港站前布局");
        var layout = new GameObject(LayoutName);
        layout.transform.SetParent(terminal.transform, false);
        Undo.RegisterCreatedObjectUndo(layout, "预览南港站前布局");

        try
        {
            Build(layout.transform, hull, guide, warning, bench);
            if (layout.GetComponentsInChildren<Collider>(true).Any(c => c.enabled))
                throw new InvalidOperationException("布局预览含有意外的启用碰撞体。");
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = layout;
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/W4_NeonStreet.unity");
        Preview();
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("南港场景保存失败。");
        Debug.Log("[SouthForecourt] Saved " + scene.path);
    }

    static void Build(Transform root, Material hull, Material guide, Material warning, GameObject bench)
    {
        var canopy = Section(root, "轴线 · 入口雨棚");
        Panel(canopy, "主体", new Vector3(0, 5.42f, -123.6f), new Vector3(8.4f, .27f, 4.3f), hull);
        Panel(canopy, "入口横梁", new Vector3(0, 5.12f, -121.46f), new Vector3(8.4f, .36f, .3f), hull);
        Panel(canopy, "入口灯带", new Vector3(0, 4.99f, -121.29f), new Vector3(8.1f, .075f, .04f), guide);

        foreach (int side in new[]{-1, 1})
        {
            var wing = Section(root, side < 0 ? "西侧 · 候车前场" : "东侧 · 站务前场");
            var accent = side < 0 ? guide : warning;
            float x = side * 7.85f;
            Panel(wing, "侧翼雨棚", new Vector3(x, 4.35f, -124.05f), new Vector3(7.2f, .23f, 3.8f), hull);
            Panel(wing, "侧翼檐口", new Vector3(x, 4.23f, -122.13f), new Vector3(7.2f, .095f, .075f), accent);
            foreach (float post in new[]{4.5f, 11.15f})
                Panel(wing, "檐柱", new Vector3(side * post, 2.64f, -122.65f),
                    new Vector3(.21f, 3.39f, .23f), hull);

            foreach (float slot in new[]{6.25f, 9.75f})
                Panel(wing, "下照灯", new Vector3(side * slot, 4.21f, -124.04f),
                    new Vector3(.85f, .04f, .17f), guide);

            if (side < 0)
            {
                var seating = (GameObject)PrefabUtility.InstantiatePrefab(bench, wing);
                seating.name = "西侧候车座椅";
                seating.transform.SetPositionAndRotation(new Vector3(x, 1.02f, -125.53f), Quaternion.identity);
                foreach (var collider in seating.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
            }
            else
            {
                Panel(wing, "站务信息板", new Vector3(x, 2.43f, -125.65f),
                    new Vector3(3.9f, 1.36f, .22f), hull);
                Panel(wing, "信息板上沿", new Vector3(x, 3.04f, -125.52f),
                    new Vector3(3.6f, .055f, .04f), accent);
                foreach (float rail in new[]{1.83f, 3.88f})
                    Panel(wing, "信息板支架", new Vector3(x + rail - 2.85f, 1.47f, -125.65f),
                        new Vector3(.17f, 1.04f, .18f), hull);
            }
        }
    }

    static Transform Section(Transform root, string name)
    {
        var section = new GameObject(name).transform;
        section.SetParent(root, false);
        return section;
    }

    static void Panel(Transform section, string name, Vector3 center, Vector3 size, Material material)
    {
        var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        panel.name = name;
        panel.transform.SetParent(section, false);
        panel.transform.SetPositionAndRotation(center, Quaternion.identity);
        var scale = section.lossyScale;
        panel.transform.localScale = new Vector3(size.x / scale.x, size.y / scale.y, size.z / scale.z);
        panel.GetComponent<MeshRenderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(panel.GetComponent<BoxCollider>());
    }

    static T Require<T>(string path) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset) throw new InvalidOperationException("缺少本机素材 " + path);
        return asset;
    }
}
