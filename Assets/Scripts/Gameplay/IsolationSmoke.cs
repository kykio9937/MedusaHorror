using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;
using System.Collections;
using System.Linq;
using UnityEngine.AI;
#if UNITY_EDITOR
public class IsolationSmoke:MonoBehaviour{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
 static void Boot(){
 if(!System.Array.Exists(System.Environment.GetCommandLineArgs(),x=>x=="-isolationSmoke"))return;
 SaveSystem.BeginDemo(new SaveData());
 var go=new GameObject("IsolationSmoke");DontDestroyOnLoad(go);go.AddComponent<IsolationSmoke>();
 }
 void Check(bool ok,string label){if(!ok||!label.StartsWith("walk "))Debug.Log("TEST "+label+" "+ok);if(!ok)UnityEditor.EditorApplication.Exit(2);}
 Vector3[] Grid(CharacterController cc, Vector3 dest,float range){
 var start=cc.transform.position;
 var todo=new System.Collections.Generic.Queue<Vector2Int>();
 var prev=new System.Collections.Generic.Dictionary<Vector2Int,Vector2Int>();
 todo.Enqueue(Vector2Int.zero);prev[Vector2Int.zero]=Vector2Int.zero;
 var dirs=new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
 Vector3 Pos(Vector2Int a)=>start+new Vector3(a.x*.32f,0,a.y*.32f);
 var radius=cc.radius+.035f;
 while(todo.Count>0 && prev.Count<45000){
 var u=todo.Dequeue();var cur=Pos(u);
 if(Vector3.ProjectOnPlane(cur-dest,Vector3.up).magnitude<range && (dest.y<cur.y+.35f || !Physics.Linecast(cur+Vector3.up*1.4f,dest,~0,QueryTriggerInteraction.Ignore))){
 var way=new System.Collections.Generic.List<Vector3>{cur};
 while(u!=Vector2Int.zero){u=prev[u];way.Add(Pos(u));}
 way.Reverse();return way.ToArray();}
 foreach(var dir in dirs){
 var v=u+dir;if(prev.ContainsKey(v))continue;
 var q=Pos(v);if(!Physics.Raycast(q+Vector3.up*.32f,Vector3.down,.8f,~0,QueryTriggerInteraction.Ignore))continue;
 if(Physics.OverlapCapsule(q+Vector3.up*(radius+.15f),q+Vector3.up*(cc.height-radius),radius,~0,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(cc.transform)))continue;
 prev[v]=u;todo.Enqueue(v);
 }}
 return new Vector3[0];
 }
 IEnumerator Walk(IsolationRoute r,Transform goal,float range){
 var body=r.hero.GetComponent<CharacterController>();
 var path=new NavMeshPath();
 NavMeshHit a,b;
 bool ok=NavMesh.SamplePosition(body.transform.position,out a,2,-1)&&NavMesh.SamplePosition(goal.position,out b,2,-1)&&NavMesh.CalculatePath(a.position,b.position,-1,path)&&path.status==NavMeshPathStatus.PathComplete;
 Debug.Log("WALK "+goal.name+" from="+body.transform.position+" target="+goal.position+" nav="+ok);
 var points=Mathf.Abs(body.transform.position.y-goal.position.y)>1.6f?new Vector3[0]:Grid(body,goal.position,range);if(points.Length==0&&ok)points=path.corners.Concat(new[]{goal.position}).ToArray();
 Check(points.Length>0,"route "+goal.name);
 for(int k=0;k<points.Length;k++){
 float end=Time.realtimeSinceStartup+10;
 while(Time.realtimeSinceStartup<end){
 var delta=Vector3.ProjectOnPlane(points[k]-body.transform.position,Vector3.up);
 if(k>=points.Length-1 && Vector3.ProjectOnPlane(goal.position-body.transform.position,Vector3.up).magnitude<range && !Physics.Linecast(body.transform.position+Vector3.up*1.5f,goal.position,~0,QueryTriggerInteraction.Ignore))yield break;
 if(delta.magnitude<.065f)break; if(goal.GetComponent<MedusaBoss>() && Vector3.Distance(goal.position,body.transform.position)<1.75f)yield break;
 r.hero.SetYaw(Quaternion.LookRotation(delta).eulerAngles.y);
 foreach(var door in FindObjectsOfType<FacilityDoor>()){
 var near=door.transform.InverseTransformPoint(body.transform.position+Vector3.up);
 if(Mathf.Abs(near.z)<1.45f&&Mathf.Abs(near.x)<1.1f&&!door.Open&&door.clearance<=r.Access){
 if(!Physics.Linecast(body.transform.position+Vector3.up*1.4f,door.transform.position,out var blocker,~0,QueryTriggerInteraction.Ignore)||blocker.collider.GetComponentInParent<FacilityDoor>()==door){
 var direction=door.transform.position-body.transform.position;
 direction.y=0;
 if(direction.sqrMagnitude>.001f)r.hero.SetYaw(Quaternion.LookRotation(direction).eulerAngles.y);
 yield return null;
 aim=door.transform;
 InputReader.debugInteractPulse=true;
 yield return null;
 yield return null;
 aim=null;
 yield return new WaitForSeconds(.65f);
 if(door.Open)Debug.Log("TEST F opened "+door.name+" "+!door.barrier.enabled);
 }
 }}
 body.Move(Vector3.ClampMagnitude(delta,.06f)-Vector3.up*.05f);
 yield return null;
 }
 Check(Time.realtimeSinceStartup<end,"walk "+k+" "+body.transform.position);
 }
 }
 static Transform aim;
 public static void AimForTest(){
 if(aim && aim.gameObject.activeInHierarchy && Camera.main)
 Camera.main.transform.LookAt(aim.GetComponent<Collider>().bounds.center);
 }
 IEnumerator Press(IsolationRoute r,Transform t){
 for(int i=0;i<5;i++){
 var v=t.position-r.hero.transform.position;v.y=0;
 if(v.sqrMagnitude>.001f)r.hero.SetYaw(Quaternion.LookRotation(v).eulerAngles.y);
 yield return null;
 aim=t; Debug.Log("CAM "+Camera.main.transform.position+" fp="+PlayerViewMode.IsFirstPerson);Debug.Log("AIM "+t.name+" pos="+r.hero.transform.position+" distance="+Vector3.Distance(t.position,r.hero.transform.position));
 InputReader.debugInteractPulse=true;
 yield return null;
 yield return null;
 aim=null; if(!t.gameObject.activeInHierarchy||Vector3.Distance(t.position,r.hero.transform.position)>4)break;
 for(int j=0;j<3;j++){r.hero.GetComponent<CharacterController>().Move(v.normalized*.055f);yield return null;}
 }
 }
 IEnumerator Start(){
 yield return new WaitForSecondsRealtime(3);
 for(int n=0;n<180 && (TrialAwakening.Playing||InputReader.blocked||SceneLoader.IsLoading);n++)yield return new WaitForSecondsRealtime(.1f);
 Debug.Log("TEST ready blocked="+InputReader.blocked+" awake="+TrialAwakening.Playing);

 var r=IsolationRoute.Active;
 Check(r&&r.hero&&r.boss&&r.gate,"references");
 if(!r)yield break;
 Check(SaveSystem.DemoActive,"demo");
 InputReader.debugOverrideEnabled=true;Check(!r.gate.Activated,"locked");
 var eye=Camera.main;
 var yaw=r.hero.transform.eulerAngles.y;
 var startPos=r.hero.transform.position;
 var forward=r.hero.transform.forward;
 InputReader.debugMove=Vector2.up;
 float startTime=Time.time;
 while(Time.time-startTime<.38f)yield return null;
 InputReader.debugMove=Vector2.zero;
 yield return new WaitForSecondsRealtime(.25f);
 Check(Vector3.Dot(r.hero.transform.position-startPos,forward)>.15f,"W movement");
 Check(Vector3.Distance(eye.transform.position,r.hero.transform.position+Vector3.up*1.62f)<.14f,"camera follows walk");
 float pitch=eye.transform.eulerAngles.x;
 var reader=r.hero.GetComponent<InputReader>();
 InputReader.debugMouseDelta=new Vector2(55f,18f)/reader.lookSensitivity;
 yield return new WaitForSecondsRealtime(.55f);
 Check(Mathf.Abs(Mathf.DeltaAngle(eye.transform.eulerAngles.y,yaw+55))<4,"mouse yaw");
 Check(Mathf.Abs(Mathf.DeltaAngle(eye.transform.eulerAngles.x,pitch-18))<4,"mouse pitch");
 InputReader.debugMouseDelta=new Vector2(-55f,-18f)/reader.lookSensitivity;
 yield return new WaitForSecondsRealtime(.55f);
 Check(Mathf.Abs(Mathf.DeltaAngle(eye.transform.eulerAngles.x,pitch))<4,"pitch return");
  for(int z=0;z<2;z++){
 Check(!FindObjectsOfType<IsolationConsole>().First(x=>x.from==z).CanInteract,"locked console");
 Check(!r.Transfer(z),"early"+z);
 for(int i=z==0?0:3;i<(z==0?3:5);i++){
 if(i==0&&Vector3.Distance(r.hero.transform.position,r.items[i].transform.position)<1f){
 var dir=r.nodes[1].position-r.hero.transform.position;dir.y=0;
 for(int n=0;n<20;n++){r.hero.GetComponent<CharacterController>().Move(dir.normalized*.06f);yield return null;}
 }
 yield return Walk(r,r.items[i].transform,1.35f);
 yield return null;
 Debug.Log("TEST pickup="+r.items[i].label+" can="+r.items[i].CanInteract+" count="+W1ObjectiveState.Count); yield return Press(r,r.items[i].transform);
 Check(W1ObjectiveState.Count==i+1,"collect"+i);
 if(i==1)Check(r.Ready(0)&&!r.Taken(2),"optional medkit");
 if(i==2)Check(Inventory.Count("supply_medkit")>0,"usable kit");
 }
 var panel=FindObjectsOfType<IsolationConsole>().First(x=>x.from==z);
 yield return Walk(r,panel.transform,1.25f);yield return Press(r,panel.transform);yield return null;Check(r.Zone==z&&r.Access==z+1,"unlock in place "+z);
 yield return Walk(r,r.nodes[z*3+3],.65f);
 Check(r.Zone==z+1,"walk to zone "+(z+1));
 if(z==0){
 yield return Walk(r,r.nodes[0],.75f);Check(r.Zone==0,"return upstairs");
 yield return Walk(r,r.nodes[3],.75f);Check(r.Zone==1,"return downstairs");
 }
 }
 Check(r.GuidedTurns>0,"turn guidance "+r.GuidedTurns);
 Check(!r.gate.Activated,"boss lock");
 Check(CheckpointSystem.HasCheckpoint,"checkpoint");
 Check(CheckpointSystem.Load(),"reload");
 yield return new WaitForSecondsRealtime(3); for(int n=0;n<300 && (CheckpointSystem.Restoring||TrialAwakening.Playing||SceneLoader.IsLoading);n++)yield return new WaitForSecondsRealtime(.1f);
 r=IsolationRoute.Active;
 Check(r&&r.Access==2&&W1ObjectiveState.Complete,"restore");
 InputReader.debugOverrideEnabled=true;
 var approach=r.boss.transform;
 yield return Walk(r,approach,1.85f);
 var sword=r.hero.GetComponent<MeleeWeapon>();
 float until=Time.realtimeSinceStartup+35;
 while(Time.realtimeSinceStartup<until&&!r.boss.IsDead){
 var dir=r.boss.transform.position-r.hero.transform.position;dir.y=0;
 if(dir.magnitude>.05f)r.hero.SetYaw(Quaternion.LookRotation(dir).eulerAngles.y);
 if(dir.magnitude>1.6f)r.hero.GetComponent<CharacterController>().Move(dir.normalized*.045f);
 InputReader.debugFire=sword.Ready;InputReader.debugFireHeld=true;
 yield return null;
 }
 InputReader.debugFire=InputReader.debugFireHeld=false;
 Check(r.boss.IsDead,"sword kill swings="+sword.SwingCount);
 yield return new WaitForSecondsRealtime(2);
 Check(r.gate.Activated,"unlocked");
 Check(r.GuideText!=null && r.GuideText.Contains("撤离门"),"exit guidance");
 yield return Walk(r,r.gate.transform,.85f);InputReader.debugOverrideEnabled=false;
 for(int t=0;t<450&&SceneManager.GetActiveScene().name!=CampaignRoute.City;t++)yield return new WaitForSecondsRealtime(.1f);
 Check(SceneManager.GetActiveScene().name==CampaignRoute.City,"arrived W2");
 yield return new WaitForSecondsRealtime(2);
 Debug.Log("TEST FINISHED");
 UnityEditor.EditorApplication.Exit(0);
 }
}
#endif
