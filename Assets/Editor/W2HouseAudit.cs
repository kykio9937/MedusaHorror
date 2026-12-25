using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class W2HouseAudit
{
    const string Scene = "Assets/Scenes/W2_Stronghold.unity";

    public static void Inspect()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var root = GameObject.Find("W2_ExplorationRoute");
        var terrain = UnityEngine.Object.FindObjectOfType<Terrain>();
        if (!root) throw new Exception("找不到 W2_ExplorationRoute");
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child == root.transform) continue;
            var renderers = child.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) continue;
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            var terrainY = terrain ? terrain.SampleHeight(bounds.center) + terrain.transform.position.y : 0;
            var missing = renderers.Count(renderer => renderer.sharedMaterial == null);
            Debug.Log($"W2AUDIT {child.name} pos={child.position} bounds={bounds.min}->{bounds.max} terrainY={terrainY:F2} missingMaterials={missing} colliders={child.GetComponentsInChildren<Collider>(true).Length}");
        }
        foreach (var sceneRoot in scene.GetRootGameObjects())
        {
            var renderers = sceneRoot.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) continue;
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            if (bounds.size.x < 3 || bounds.size.z < 3) continue;
            Debug.Log($"W2ROOT {sceneRoot.name} pos={sceneRoot.transform.position} bounds={bounds.min}->{bounds.max}");
            foreach (var child in sceneRoot.GetComponentsInChildren<Transform>(true))
            {
                if (!child.name.ToLowerInvariant().Contains("house") && !child.name.ToLowerInvariant().Contains("building") && !child.name.ToLowerInvariant().Contains("rural")) continue;
                var rs = child.GetComponentsInChildren<Renderer>(true);
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                Debug.Log($"W2HOUSE {sceneRoot.name}/{child.name} pos={child.position} bounds={b.min}->{b.max} colliders={child.GetComponentsInChildren<Collider>(true).Length}");
            }
            if (sceneRoot.name == "UrbanEnvironment" && terrain)
            {
                foreach (var child in sceneRoot.transform)
                {
                    var t = (Transform)child;
                    var rs = t.GetComponentsInChildren<Renderer>(true);
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds;
                    foreach (var r in rs) b.Encapsulate(r.bounds);
                    var y = terrain.SampleHeight(b.center) + terrain.transform.position.y;
                    var gap = b.min.y - y;
                    if (gap > 0.8f || gap < -5f)
                        Debug.Log($"W2GAP {t.name} pos={t.position} bounds={b.min}->{b.max} terrainY={y:F2} gap={gap:F2} colliders={t.GetComponentsInChildren<Collider>(true).Length}");
                    Debug.Log($"W2URBAN {t.name} bounds={b.min}->{b.max} terrainY={y:F2} gap={gap:F2}");
                }
                var properties = sceneRoot.transform.Find("PropertiesAndBuildings");
                if (properties)
                    foreach (Transform child in properties)
                    {
                        var rs = child.GetComponentsInChildren<Renderer>(true);
                        if (rs.Length == 0) continue;
                        var b = rs[0].bounds;
                        foreach (var r in rs) b.Encapsulate(r.bounds);
                        var y = terrain.SampleHeight(b.center) + terrain.transform.position.y;
                        Debug.Log($"W2PROPERTY {child.name} pos={child.position} bounds={b.min}->{b.max} terrainY={y:F2} gap={b.min.y-y:F2}");
                    }
            }
        }
        EditorSceneManager.CloseScene(scene, true);
    }
}
