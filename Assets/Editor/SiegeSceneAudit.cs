using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MedusaHorror.Gameplay;
public static class SiegeSceneAudit
{
    const string Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement";
    public static void Inspect()
    {
        var log=new StringBuilder();
        foreach(string scene in new[]{"W2_Stronghold","W1_Hospital"})
        {
            var s=EditorSceneManager.OpenScene("Assets/Scenes/"+scene+".unity");Physics.SyncTransforms();
            foreach(var t in s.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>t.name.Contains("楼梯")||t.name.Contains("登高梯")||t.name.Contains("TrainingBoss")||t.name=="RealisticFortress_Core"))
            {
                var rs=t.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);log.AppendLine(scene+" "+t.name+" bounds="+b+" rot="+t.eulerAngles+" colliders="+t.GetComponentsInChildren<Collider>().Length);
                if(t.name.Contains("TrainingBoss"))foreach(Transform child in t)log.AppendLine("  child "+child.name+" "+string.Join(",",child.GetComponents<Component>().Select(c=>c.GetType().Name)));
                if(t.name.Contains("楼梯")||t.name.Contains("登高梯")){for(int i=0;i<=8;i++){var p=new Vector3(b.center.x,b.max.y+5,Mathf.Lerp(b.min.z,b.max.z,i/8f));if(Physics.Raycast(p,Vector3.down,out var hit,b.size.y+15,~0,QueryTriggerInteraction.Ignore))log.AppendLine("  surface "+hit.point+" "+hit.collider.name);}}
            }
            if(scene.StartsWith("W2"))
            {
                Traverse(log,"东梯上行",new Vector3(1167,105.9f,1060),Vector3.forward,38);
                Traverse(log,"东梯下行",new Vector3(1167,121.7f,1098),Vector3.back,38);
                for(int z=1040;z<=1130;z+=5){log.Append("GRID z="+z);for(int x=1030;x<=1130;x+=5){var hits=Physics.RaycastAll(new Vector3(x,125,z),Vector3.down,25,~0,QueryTriggerInteraction.Ignore).Where(h=>h.normal.y>.7f).OrderByDescending(h=>h.point.y).Take(3);log.Append(" x"+x+":"+string.Join(",",hits.Select(h=>h.point.y.ToString("F1"))));}log.AppendLine();}
                Render("攻城前堡垒",new Vector3(1180,160,1220),new Vector3(1080,110,1100));
            }
            else
            {
                foreach(float x in new[]{-14f,-8f,-3f,0,3f,8f,14f})Traverse(log,"门锁绕行x="+x,new Vector3(x,.2f,128),Vector3.forward,6);
                Render("医院新楼梯",new Vector3(0,2,133),new Vector3(0,6,144));
            }
        }
        File.WriteAllText(Work+"/攻城场景结构检查.txt",log.ToString());
    }
    static void Traverse(StringBuilder log,string name,Vector3 start,Vector3 direction,float distance)
    {
        var go=new GameObject("通行检查胶囊");go.transform.position=start;var cc=go.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.3f;cc.center=Vector3.up*.9f;cc.stepOffset=.35f;cc.slopeLimit=50;Physics.SyncTransforms();
        int count=Mathf.CeilToInt(distance/.05f);for(int i=0;i<count;i++)cc.Move(direction*.05f+Vector3.down*.02f);log.AppendLine("通行 "+name+" 起点="+start+" 终点="+go.transform.position);
        foreach(var h in Physics.CapsuleCastAll(go.transform.position+Vector3.up*.4f,go.transform.position+Vector3.up*1.5f,.28f,direction,1,~0,QueryTriggerInteraction.Ignore).Where(h=>h.collider.gameObject!=go))log.AppendLine("阻挡 "+h.collider.name+" 路径="+Hierarchy(h.transform)+" point="+h.point+" normal="+h.normal+" bounds="+h.collider.bounds);
        Object.DestroyImmediate(go);
    }
    static string Hierarchy(Transform t)=>t.parent==null?t.name:Hierarchy(t.parent)+"/"+t.name;
    public static void Render(string name,Vector3 position,Vector3 target)
    {
        var go=new GameObject("AuditCamera");var c=go.AddComponent<Camera>();go.transform.position=position;go.transform.LookAt(target);c.farClipPlane=900;c.fieldOfView=65;
        var rt=new RenderTexture(1280,720,24);c.targetTexture=rt;c.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(Work+"/"+name+".png",tex.EncodeToPNG());RenderTexture.active=previous;c.targetTexture=null;Object.DestroyImmediate(tex);Object.DestroyImmediate(rt);Object.DestroyImmediate(go);
    }
}
