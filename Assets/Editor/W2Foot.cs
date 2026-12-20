using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;
public static class W2Foot{
 const string path="Assets/Scenes/W2_Stronghold.unity";
 static float Sole(Transform t){
 float y=9999;var mesh=new Mesh();
 foreach(var r in t.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled)){
 r.BakeMesh(mesh);foreach(var v in mesh.vertices)y=Mathf.Min(y,r.transform.TransformPoint(v).y);}
 Object.DestroyImmediate(mesh);return y;}
 static RaycastHit[] Hits(Vector3 p)=>Physics.RaycastAll(p+Vector3.up*4,Vector3.down,10,~0,QueryTriggerInteraction.Ignore).OrderByDescending(a=>a.point.y).ToArray();
 static Transform root;
 static Material mat;
 static GameObject Part(string name,Vector3 pos,Vector3 size,bool solid=false){
 var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
 o.name=name;o.transform.SetParent(root,true);o.transform.position=pos;o.transform.localScale=size;
 o.GetComponent<Renderer>().sharedMaterial=mat;
 if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());
 return o;
 }
 static GameObject Beam(string name,Vector3 a,Vector3 b,float w,float h,bool solid=false){
 var obj=Part(name,(a+b)/2,new Vector3(w,h,(b-a).magnitude),solid);
 obj.transform.rotation=Quaternion.LookRotation(b-a);return obj;
 }
 static void Walk(){
 var hero=Object.FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
 var cc=hero.GetComponent<CharacterController>();
 void Go(Vector3 pos,Vector3 dir,int steps,string test){
 cc.enabled=false;hero.transform.position=pos;cc.enabled=true;Physics.SyncTransforms();
 for(int i=0;i<steps;i++)cc.Move(dir*.05f+Vector3.down*.02f);
 Debug.Log("WALK "+test+" "+hero.transform.position);}
 Go(new Vector3(1120,105.9f,1061),Vector3.forward,640,"up");
 Go(hero.transform.position,Vector3.right,70,"wall");
 Go(new Vector3(1120,117.4f,1092),Vector3.back,640,"down");
 }
 public static void Fix(){
 var scene=EditorSceneManager.OpenScene(path);
 Physics.SyncTransforms();
 foreach(var t in Object.FindObjectsOfType<Transform>().Where(t=>t.name.StartsWith("StoryCast_"))){
 var npc=t.parent;
 var hit=Hits(npc.position).First(h=>!h.transform.IsChildOf(npc)&&h.normal.y>.65f);
 var gap=hit.point.y-Sole(t);
 if(Mathf.Abs(gap)>1.6f)throw new System.Exception(npc.name);
 if(npc.GetComponent<MedusaHorror.Gameplay.SurvivalMerchant>())npc.position+=Vector3.up*(gap+.01f);
 else if(Mathf.Abs(gap)>.05f)t.position+=Vector3.up*(gap+.01f);
 Debug.Log("ALIGN "+npc.name+" "+npc.position+" "+(Sole(t)-hit.point.y));
 }
 if(GameObject.Find("东侧城墙登高梯 · 钢构踏步"))throw new System.Exception("already built");
 var old=GameObject.Find("东侧城墙登高梯").transform;
 mat=old.GetComponent<MeshRenderer>().sharedMaterial;
 old.GetComponent<MeshRenderer>().enabled=false;
 if(!old.GetComponentInChildren<MeshCollider>()||!mat)throw new System.Exception("stair source");
 root=new GameObject("东侧城墙登高梯 · 钢构踏步").transform;
 root.SetParent(old.parent,true);
 Vector3 start=new Vector3(1120,105.7f,1061),end=new Vector3(1120,117.2f,1088);
 root.position=start;
 Vector3 At(float f)=>Vector3.Lerp(start,end,f);
 const int count=64;
 for(int i=0;i<count;i++){
 var c=At((i+.5f)/count);
 Part("防滑踏步",c-Vector3.up*.095f,new Vector3(3.24f,.19f,27f/count+.006f));
 }
 foreach(float side in new[]{-1f,1f}){
 var offset=Vector3.right*side*1.56f;
 Beam("梯梁",start+offset-Vector3.up*.17f,end+offset-Vector3.up*.17f,.18f,.35f);
 Beam("扶手",start+offset+Vector3.up*1.04f,end+offset+Vector3.up*1.04f,.095f,.095f);
 Beam("横杆",start+offset+Vector3.up*.52f,end+offset+Vector3.up*.52f,.055f,.055f);
 Beam("护栏碰撞",start+offset+Vector3.up*.51f,end+offset+Vector3.up*.51f,.12f,1.15f,true).GetComponent<Renderer>().enabled=false;
 for(int j=0;j<=16;j++){
 var q=At(j/16f)+offset;
 Part("栏柱",q+Vector3.up*.48f,new Vector3(.09f,1.14f,.09f));
 if(j==0||j%4!=0)continue;
 var floor=Physics.RaycastAll(q+Vector3.up,Vector3.down,25,~0,QueryTriggerInteraction.Ignore).First(h=>h.collider is TerrainCollider).point;
 float height=q.y-floor.y;
 if(height<.4f)continue;
 Part("承重柱",(q+floor)/2,new Vector3(.32f,height,.32f),true);
 Part("柱脚",floor+Vector3.up*.08f,new Vector3(.63f,.33f,.63f));
 Beam("斜撑",q-Vector3.up*Mathf.Min(2,height*.7f),q-Vector3.forward*1.95f-Vector3.up*.98f,.17f,.17f);
 }}
 Physics.SyncTransforms();
 if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("save");
 Verify();
 }
 public static void Verify(){
 EditorSceneManager.OpenScene(path);Physics.SyncTransforms();
 foreach(var m in Object.FindObjectsOfType<MedusaHorror.Gameplay.SurvivalMerchant>()){
 var t=m.transform.Cast<Transform>().First(a=>a.name.StartsWith("StoryCast_"));
 var ground=Hits(m.transform.position).First(h=>!h.transform.IsChildOf(m.transform)).point.y;
 var col=m.GetComponent<BoxCollider>();
 Debug.Log("MERCHANT "+m.name+" gap="+(Sole(t)-ground)+" trigger="+col.isTrigger+" bottom="+(col.bounds.min.y-ground));
 var a=t.GetComponentInChildren<Animator>();
 if(a&&a.runtimeAnimatorController){
 var clip=a.runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name.ToLower().Contains("idle")&&c.isHumanMotion);
 if(clip){clip.SampleAnimation(a.gameObject,clip.length*.5f);Debug.Log("POSE "+m.name+" "+clip.name+" gap="+(Sole(t)-ground));}
 }
 }
 SiegeSceneAudit.Render("东梯复查",new Vector3(1143,110,1071),new Vector3(1120,111,1075));
 SiegeSceneAudit.Render("商人复查",new Vector3(1091,109.95f,1096),new Vector3(1091,109.5f,1093));
 Walk();
 }
 public static void Scan(){
 EditorSceneManager.OpenScene(path);Physics.SyncTransforms();
 foreach(var t in Object.FindObjectsOfType<Transform>()){
 if(t.name.StartsWith("StoryCast_"))Debug.Log("FEET "+t.parent.name+" "+t.parent.position+" "+Sole(t)+" "+string.Join(" ",Hits(t.position).Take(6).Select(a=>a.collider.name+":"+a.point.y)));
 var r=t.GetComponent<MeshRenderer>();if(!r||!r.enabled)continue;
 var b=r.bounds;
 if((t.name.ToLower().Contains("stair")||t.name.ToLower().Contains("ramp")||t.name.Contains("梯")||b.size.y>3&&b.size.magnitude>7&&Mathf.Abs(t.up.y)>.55f&&Mathf.Abs(t.up.y)<.99f)&&b.center.y>90&&b.center.y<140)
 Debug.Log("STEP "+t.name+" "+b.center+" "+b.size+" rot="+t.eulerAngles+" parent="+t.parent);
 }
 }
}
