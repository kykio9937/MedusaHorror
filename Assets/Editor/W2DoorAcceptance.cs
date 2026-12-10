using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;

public static class W2DoorAcceptance
{
    const string Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement",Folder="Assets/Art/RealisticFortress/AcceptedDoorways";
    public static void RepairAndAudit()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");Directory.CreateDirectory(Folder);AssetDatabase.Refresh();var core=GameObject.Find("RealisticFortress_Core");var sb=new StringBuilder();int cuts=0;
        foreach(var d in core.GetComponentsInChildren<DoorInteractable>())
        {
            var rs=d.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);bool nx=b.size.x<b.size.z;var normal=nx?Vector3.right:Vector3.forward;
            if(d.name.StartsWith("DoorHinge_"))
            {var children=d.transform.Cast<Transform>().ToArray();var poses=children.Select(t=>t.position).ToArray();d.transform.position=new Vector3(nx?b.center.x:b.min.x,b.min.y,nx?b.min.z:b.center.z);for(int i=0;i<children.Length;i++)children[i].position=poses[i];}
            var gap=new Bounds(new Vector3(b.center.x,b.min.y+1.2f,b.center.z),new Vector3(nx?2.6f:Mathf.Max(1.15f,b.size.x+.15f),Mathf.Max(2.4f,b.size.y+.1f),nx?Mathf.Max(1.15f,b.size.z+.15f):2.6f));
            foreach(var f in core.GetComponentsInChildren<MeshFilter>())
            {
                if(f.sharedMesh==null||f.GetComponentInParent<DoorInteractable>()!=null)continue;var r=f.GetComponent<Renderer>();if(r==null||!r.bounds.Intersects(gap))continue;
                var cut=W2DoorwayCutouts.Cut(f.sharedMesh,f.transform,gap);if(cut!=null){f.sharedMesh=Save(cut);cuts++;}
            }
            Physics.SyncTransforms();
            foreach(var c in Physics.OverlapBox(gap.center,gap.extents,Quaternion.identity,~0,QueryTriggerInteraction.Ignore).OfType<MeshCollider>().Distinct())
            {if(c.sharedMesh==null||!c.transform.IsChildOf(core.transform)||c.GetComponentInParent<DoorInteractable>()!=null)continue;var cut=W2DoorwayCutouts.Cut(c.sharedMesh,c.transform,gap);if(cut!=null){c.sharedMesh=Save(cut);cuts++;}}
            var q=d.transform.rotation;bool clear=false;float chosen=95;
            foreach(float angle in new[]{95f,-95f,120f,-120f})
            {d.transform.rotation=q*Quaternion.Euler(0,angle,0);Physics.SyncTransforms();var origin=new Vector3(b.center.x,b.min.y+1.1f,b.center.z)-normal;
                if(!Physics.CapsuleCastAll(origin-Vector3.up*.55f,origin+Vector3.up*.55f,.27f,normal,2,~0,QueryTriggerInteraction.Ignore).Any(h=>!h.collider.isTrigger&&h.collider.GetComponentInParent<ThirdPersonController>()==null)){clear=true;chosen=angle;break;}}
            d.transform.rotation=q;d.openAngle=chosen;
            sb.AppendLine((clear?"PASS":"FAIL")+" "+Path(d.transform)+" 门洞="+b.center+" 开门="+chosen);
        }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();File.WriteAllText(Work+"/W2全房门验收.txt",sb+"\n修复墙面与碰撞="+cuts);
    }
    static Mesh Save(Mesh mesh){AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Folder+"/Doorway.asset"));return mesh;}
    static string Path(Transform t)=>t.parent==null?t.name:Path(t.parent)+"/"+t.name;
    public static void AddLandings()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");var old=GameObject.Find("DoorThresholdLandings");if(old!=null)UnityEngine.Object.DestroyImmediate(old);var root=new GameObject("DoorThresholdLandings");
        var material=GameObject.Find("RealisticFortress_Core").GetComponentsInChildren<MeshRenderer>().First(r=>r.sharedMaterial!=null&&r.sharedMaterial.name.ToLowerInvariant().Contains("wood")).sharedMaterial;
        foreach(var d in UnityEngine.Object.FindObjectsOfType<DoorInteractable>())
        {var rs=d.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);bool nx=b.size.x<b.size.z;var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Threshold_"+d.name;go.transform.SetParent(root.transform);go.transform.position=new Vector3(b.center.x,b.min.y-.12f,b.center.z);go.transform.localScale=new Vector3(nx?3.8f:Mathf.Max(1.3f,b.size.x+.2f),.2f,nx?Mathf.Max(1.3f,b.size.z+.2f):3.8f);go.GetComponent<Renderer>().sharedMaterial=material;}
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());W2ConnectedWorldSetup.BakeAndAudit();
    }
    public static void AddAccessLadders()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");var old=GameObject.Find("FortressAccessLadders");if(old!=null)UnityEngine.Object.DestroyImmediate(old);var root=new GameObject("FortressAccessLadders");var terrain=UnityEngine.Object.FindObjectOfType<Terrain>();var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();NavMesh.SamplePosition(player.transform.position,out var spawn,3,NavMesh.AllAreas);var sb=new StringBuilder();
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_DLNK/Stronghold Village/[PREFABS]/01_Props & Items/_Item Props/Tools/Ladder00.prefab");
        foreach(var door in UnityEngine.Object.FindObjectsOfType<DoorInteractable>())
        {
            var rs=door.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);var normal=b.size.x<b.size.z?Vector3.right:Vector3.forward;
            var candidates=new[]{normal,-normal};bool added=false;
            foreach(var dir in candidates)
            {
                var top=new Vector3(b.center.x,b.min.y+.08f,b.center.z)+dir*1.5f;var bottom=top;bottom.y=terrain.SampleHeight(bottom)+terrain.transform.position.y+.1f;
                bool reachable=false;NavMeshHit h=default;
                for(int radius=0;radius<=20&&!reachable;radius+=2)for(int angle=0;angle<12;angle++)
                {var sample=bottom+new Vector3(Mathf.Cos(angle*Mathf.PI/6)*radius,0,Mathf.Sin(angle*Mathf.PI/6)*radius);sample.y=terrain.SampleHeight(sample)+terrain.transform.position.y;
                    if(!NavMesh.SamplePosition(sample,out h,1.5f,NavMesh.AllAreas)||h.position.y>top.y-.8f)continue;var path=new NavMeshPath();if(NavMesh.CalculatePath(spawn.position,h.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete){reachable=true;break;}}
                if(!reachable)continue;bottom=h.position+Vector3.up*.08f;
                var go=new GameObject("检修梯_"+door.name);go.transform.SetParent(root.transform);go.transform.position=bottom;var ladder=go.AddComponent<FortressAccessLadder>();ladder.bottom=bottom;ladder.top=top;
                Endpoint(go.transform,bottom,"Bottom");Endpoint(go.transform,top,"Top");
                int pieces=Mathf.CeilToInt(Vector3.Distance(top,bottom)/3);for(int i=0;i<pieces;i++)
                {
                    var model=UnityEngine.Object.Instantiate(prefab,go.transform,false);model.name="LadderSegment";foreach(var c in model.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
                    var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    if(bounds.size.z>bounds.size.y)model.transform.Rotate(90,0,0);else if(bounds.size.x>bounds.size.y)model.transform.Rotate(0,0,90);
                    bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);float height=Vector3.Distance(top,bottom)/pieces;model.transform.localScale*=height/Mathf.Max(.1f,bounds.size.y);model.transform.rotation=Quaternion.FromToRotation(Vector3.up,(top-bottom).normalized)*model.transform.rotation;bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);model.transform.position+=Vector3.Lerp(bottom,top,(i+.5f)/pieces)-bounds.center;
                }
                sb.AppendLine("PASS "+Path(door.transform)+" 检修梯 "+bottom+" -> "+top);added=true;break;
            }
            if(!added)sb.AppendLine("CHECK "+Path(door.transform)+" 未增检修梯，保持原有楼层路径");
        }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());File.WriteAllText(Work+"/W2高层通行补齐.txt",sb.ToString());
    }
    static void Endpoint(Transform parent,Vector3 point,string name){var go=new GameObject(name);go.transform.SetParent(parent);go.transform.position=point;var c=go.AddComponent<BoxCollider>();c.isTrigger=true;c.center=Vector3.up;c.size=new Vector3(1.5f,2,1.5f);}
}
