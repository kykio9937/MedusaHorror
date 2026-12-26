using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
public static class IsolationColliderRepair
{
    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    public static void Inspect()
    {
        foreach(var name in new[]{"W1_Hospital","W2_Stronghold","W3_Subway"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            int missing=0;
            foreach(var t in scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true)))
            {
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0)continue;
                Debug.Log("[Broken] "+name+" "+AnimationUtility.CalculateTransformPath(t,null)+" "+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject));
                missing++;
            }
            Debug.Log("[Inspect] "+name+" missing="+missing);
        }
    }
    public static void Run()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/W1_Hospital.unity");
        int sizes=0, mirrors=0;
        foreach(var box in scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<BoxCollider>(true)).ToArray())
        {
            var t=box.transform;
            if(box.size!=Abs(box.size)){
                box.size=Abs(box.size);
                PrefabUtility.RecordPrefabInstancePropertyModifications(box);
                EditorUtility.SetDirty(box);
                sizes++;
            }
            if(t.lossyScale==Abs(t.lossyScale))continue;
            if(!t.root.name.StartsWith("01 ")&&!t.root.name.StartsWith("03 "))continue;
            var child=new GameObject("Collision_PositiveScale");
            child.layer=box.gameObject.layer;
            child.tag=box.tag;
            child.transform.SetParent(t,false);
            child.transform.localPosition=box.center;
            child.transform.localScale=new Vector3(Mathf.Sign(t.lossyScale.x),Mathf.Sign(t.lossyScale.y),Mathf.Sign(t.lossyScale.z));
            var copy=child.AddComponent<BoxCollider>();
            EditorUtility.CopySerialized(box,copy);
            copy.center=Vector3.zero;
            if(child.transform.lossyScale!=Abs(child.transform.lossyScale))throw new System.Exception("scale "+t.name);
            Object.DestroyImmediate(box);
            mirrors++;
        }
        Debug.Log("[ColliderFix] sizes="+sizes+" mirrors="+mirrors);
        if(sizes+mirrors>0 && !EditorSceneManager.SaveScene(scene))throw new System.Exception("save failed");
        EditorApplication.EnterPlaymode();
    }
}
