using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Gameplay;
using System.Linq;
public static class FullIsolationInstall
{
    public static void Run()
    {
        if (!Application.isBatchMode) throw new System.Exception("Batch only");
        const string target = "Assets/Scenes/W1_Hospital.unity";
        var source = EditorSceneManager.OpenScene(target);
        var route = Object.FindObjectOfType<IsolationRoute>();
        var panels = Object.FindObjectsOfType<IsolationConsole>();
        var camera = Camera.main;
        if (!route || panels.Length != 2 || route.items.Length != 5) throw new System.Exception("W1 gameplay");
        var old = route.nodes.Select(n => n.parent.gameObject).Distinct().ToList();
        if (old.Count != 3) throw new System.Exception("W1 groups");
        var world = EditorSceneManager.OpenScene("Assets/W1Full/World.unity", OpenSceneMode.Additive);
        var tour = world.GetRootGameObjects().Select(g => g.GetComponent<IsolationTour>()).Single(t => t);
        var points = tour.nodes;
        var roots = points.Select(n => n.parent.gameObject).Distinct().ToArray();
        if (roots.Length != 3 || points.Length != 9) throw new System.Exception("World");
        foreach (var root in roots) SceneManager.MoveGameObjectToScene(root,source);
        route.nodes = points;
        EditorSceneManager.CloseScene(world,true);
        foreach (var root in old) Object.DestroyImmediate(root);
        route.hero.transform.position = points[0].position + Vector3.up*.12f;
        camera.transform.position = route.hero.transform.position + Vector3.up*1.62f;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.black;
        route.boss.transform.position = points[7].position;
        route.gate.transform.position = points[8].position;
        int[] indices = {0,1,2,4,5};
        for (int i=0;i<5;i++) route.items[i].transform.position = points[indices[i]].position + Vector3.up*.78f;
        foreach (var p in panels) p.transform.position = points[p.from*3+2].position + Vector3.up*1.27f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.34f,.38f,.43f);
        RenderSettings.skybox = null;
        foreach(var root in roots){
            var renderers=root.GetComponentsInChildren<MeshRenderer>(true);
            int bad=renderers.Count(r=>r.sharedMaterials.Any(m=>!m||!m.shader||m.shader.name.Contains("Error")));
            int absent=root.GetComponentsInChildren<MeshFilter>(true).Count(f=>!f.sharedMesh);
            Debug.Log("WORLD "+root.name+" meshes="+renderers.Length+" broken="+bad+" missing="+absent);
            if(bad+absent>0)throw new System.Exception("Missing assets");
        }
        if (!EditorSceneManager.SaveScene(source,target)) throw new System.Exception("W1 save");
        IsolationNavigation.Rebuild();
    }
}
