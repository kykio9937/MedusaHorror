using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MedusaHorror.Gameplay;

public static class W2DoorwayCutouts
{
    struct V {public Vector3 p,n;public Vector2 uv;public static V Lerp(V a,V b,float t)=>new V{p=Vector3.Lerp(a.p,b.p,t),n=Vector3.Lerp(a.n,b.n,t).normalized,uv=Vector2.Lerp(a.uv,b.uv,t)};}
    const string Art="Assets/Art/RealisticFortress/DoorwayMeshes";
    static int index;
    public static void Apply()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");Directory.CreateDirectory(Art);AssetDatabase.Refresh();var core=GameObject.Find("RealisticFortress_Core");int cuts=0;index=0;
        foreach(var door in core.GetComponentsInChildren<DoorInteractable>())
        {
            if(!Path(door.transform).Contains("/Houses/"))continue;
            var rs=door.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
            bool xNormal=b.size.x<b.size.z;var gap=new Bounds(new Vector3(b.center.x,b.min.y+Mathf.Max(2.15f,b.size.y)/2+.04f,b.center.z),new Vector3(xNormal?1.0f:Mathf.Max(.95f,b.size.x-.08f),Mathf.Max(2.15f,b.size.y)+.08f,xNormal?Mathf.Max(.95f,b.size.z-.08f):1.0f));
            // Only the static wall batches are cut; door leaves and frames remain independent.
            foreach(var f in core.GetComponentsInChildren<MeshFilter>())
            {
                if(f.GetComponentInParent<DoorInteractable>()!=null||f.sharedMesh==null||!AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith("Assets/Art/RealisticFortress/Meshes/"))continue;
                var r=f.GetComponent<Renderer>();if(r==null||!r.bounds.Intersects(gap))continue;
                var cut=Cut(f.sharedMesh,f.transform,gap);if(cut!=null){f.sharedMesh=Save(cut);cuts++;}
            }
            Physics.SyncTransforms();
            foreach(var collider in Physics.OverlapBox(gap.center,gap.extents,Quaternion.identity,~0,QueryTriggerInteraction.Ignore))
            {
                if(!collider.transform.IsChildOf(core.transform)||collider.GetComponentInParent<DoorInteractable>()!=null)continue;
                var mc=collider as MeshCollider;if(mc==null||mc.sharedMesh==null)continue;
                var cut=Cut(mc.sharedMesh,mc.transform,gap);if(cut!=null){mc.sharedMesh=Save(cut);cuts++;}
            }
        }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();File.WriteAllText("E:/UnityProjects/PlayerAnimationWork/AssetReplacement/W2门洞切割结果.txt","可见墙面与碰撞网格切割="+cuts);W2LifeSetup.AuditPassages();
    }
    static string Path(Transform t)=>t.parent==null?t.name:Path(t.parent)+"/"+t.name;
    static Mesh Save(Mesh mesh)
    {
        string path=AssetDatabase.GenerateUniqueAssetPath(Art+"/Doorway_"+index+++".asset");AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    public static Mesh Cut(Mesh mesh,Transform transform,Bounds gap)
    {
        var vs=mesh.vertices;var ns=mesh.normals;var uv=mesh.uv;var ts=mesh.triangles;var outV=new List<V>();bool changed=false;
        var planes=new[]{new Plane(Vector3.right,new Vector3(gap.min.x,0,0)),new Plane(Vector3.left,new Vector3(gap.max.x,0,0)),new Plane(Vector3.up,new Vector3(0,gap.min.y,0)),new Plane(Vector3.down,new Vector3(0,gap.max.y,0)),new Plane(Vector3.forward,new Vector3(0,0,gap.min.z)),new Plane(Vector3.back,new Vector3(0,0,gap.max.z))};
        for(int i=0;i<ts.Length;i+=3)
        {
            var tri=new List<V>();for(int j=0;j<3;j++){int k=ts[i+j];tri.Add(new V{p=transform.TransformPoint(vs[k]),n=ns.Length==vs.Length?ns[k]:Vector3.up,uv=uv.Length==vs.Length?uv[k]:Vector2.zero});}
            var bounds=new Bounds(tri[0].p,Vector3.zero);bounds.Encapsulate(tri[1].p);bounds.Encapsulate(tri[2].p);if(!bounds.Intersects(gap)){outV.AddRange(tri);continue;}
            var inside=tri;var outside=new List<List<V>>();
            foreach(var plane in planes){if(inside.Count==0)break;var a=Clip(inside,plane,false);if(a.Count>=3)outside.Add(a);inside=Clip(inside,plane,true);}
            if(inside.Count<3){outV.AddRange(tri);continue;}changed=true;
            foreach(var polygon in outside)for(int j=1;j+1<polygon.Count;j++){outV.Add(polygon[0]);outV.Add(polygon[j]);outV.Add(polygon[j+1]);}
        }
        if(!changed)return null;
        var result=new Mesh{name=mesh.name+"_Doorway",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};result.SetVertices(outV.Select(v=>transform.InverseTransformPoint(v.p)).ToList());result.SetNormals(outV.Select(v=>v.n).ToList());result.SetUVs(0,outV.Select(v=>v.uv).ToList());result.SetTriangles(Enumerable.Range(0,outV.Count).ToArray(),0);result.RecalculateBounds();result.RecalculateTangents();return result;
    }
    static List<V> Clip(List<V> polygon,Plane plane,bool inside)
    {
        var result=new List<V>();for(int i=0;i<polygon.Count;i++){var a=polygon[i];var b=polygon[(i+1)%polygon.Count];float da=plane.GetDistanceToPoint(a.p),db=plane.GetDistanceToPoint(b.p);bool ia=inside?da>=0:da<=0,ib=inside?db>=0:db<=0;if(ia)result.Add(a);if(ia!=ib)result.Add(V.Lerp(a,b,da/(da-db)));}return result;
    }
}
