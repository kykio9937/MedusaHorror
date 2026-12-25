using UnityEngine;
using MedusaHorror.Player;
using MedusaHorror.Core;
using MedusaHorror.UI;
namespace MedusaHorror.Gameplay {
[DefaultExecutionOrder(-50)]
public class IsolationRoute:MonoBehaviour{
 public Transform[] nodes;
 public MedusaBoss boss;
 public ExitPortal gate;
 public W1ObjectivePickup[] items;
 public static IsolationRoute Active;
 public ThirdPersonController hero;
 bool started,done;
 int last=-1;
 void Awake(){guidePath=new UnityEngine.AI.NavMeshPath();Active=this;ExitPortal.ResetStaticState();HospitalExploration.Reset();}
 void OnDestroy(){if(Active==this)Active=null;}
 public int Access {get;private set;}
 public int Zone=>hero.transform.position.x<16?0:hero.transform.position.x<46?1:2;
 public bool Taken(int i)=>!items[i].gameObject.activeSelf;
 public bool Ready(int zone)=>zone==0?Taken(0)&&Taken(1):Taken(3)&&Taken(4);
 public string Target=>Zone==0?(Access>=1?"穿过检查室双开门，沿消防楼梯下楼":!Taken(0)?"追查求救广播 · 寻找值班室钥匙":!Taken(1)?"用钥匙取出医疗人员权限卡":"在隔离控制台刷卡，解锁消防梯"):Zone==1?(Access>=2?"沿东侧安全门追查录音来源":!Taken(3)?"修复供电 · 寻找备用保险丝":!Taken(4)?"寻找研究日志中的重启码":"安装保险丝，输入日志中的重启码"):!ExitPortal.BossDefeated?"核心实验室 · 击败守望者":"紧急撤离 · 进入光门";
 public void RestoreAccess(int level){Access=Mathf.Clamp(level,0,2);}
 void Start(){
     gameObject.AddComponent<WardSignal>().Bind(this);
     var main=Camera.main;
     if(main && hero && !FindObjectOfType<ThirdPersonCameraInput>()){
         var view=main.GetComponent<IsolationView>();
         if(!view)view=main.gameObject.AddComponent<IsolationView>();
         view.Bind(hero);
     }

 // 线索放在通往控制台的可达路径上，避免与面板重合或被墙挡住。
 SetClue(0,0,1,1.65f);
 if(!CheckpointSystem.Restoring && !CheckpointSystem.Duel && Vector3.Distance(hero.transform.position,nodes[0].position)<.75f){
     var toward=items[0].transform.position-hero.transform.position;
     toward.y=0;
     if(toward.sqrMagnitude>.1f)hero.SetYaw(Quaternion.LookRotation(toward).eulerAngles.y);
 }
 SetClue(2,2,1,2.6f);
 SetClue(4,5,4,2.6f);
 foreach(var panel in FindObjectsOfType<IsolationConsole>()){
 var col=panel.GetComponent<Collider>();
 if(col)col.isTrigger=true;
 }
 foreach(var a in nodes)foreach(Transform child in a)
 if(child.name=="Sphere")child.gameObject.SetActive(false);

 boss.minimumArenaY=-4;boss.wakeByFloorTrigger=true;
 boss.ApplyStats(680,3.15f,.35f,2.1f,1.65f);
 if(!boss.GetComponent<HospitalBossChallenge>())boss.gameObject.AddComponent<HospitalBossChallenge>();
 }
 void SetClue(int i,int start,int end,float distance){
 var path=new UnityEngine.AI.NavMeshPath();
 UnityEngine.AI.NavMeshHit a,b;
 if(!UnityEngine.AI.NavMesh.SamplePosition(nodes[start].position,out a,2,-1)||
 !UnityEngine.AI.NavMesh.SamplePosition(nodes[end].position,out b,2,-1)||
 !UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,-1,path))return;
 var corners=path.corners;
 for(int j=1;j<corners.Length;j++){
 float len=Vector3.Distance(corners[j-1],corners[j]);
 if(distance>len){distance-=len;continue;}
 items[i].transform.position=Vector3.MoveTowards(corners[j-1],corners[j],distance)+Vector3.up*.88f;
 if(items[i].goal)items[i].goal.transform.position=items[i].transform.position;
 break;
 }
 }
 public void Place(int zone){
 var c=hero.GetComponent<CharacterController>();
 c.enabled=false;hero.transform.position=nodes[zone*3].position+Vector3.up*.08f;
 hero.SetYaw(Quaternion.LookRotation(nodes[zone*3+1].position-hero.transform.position).eulerAngles.y);
 c.enabled=true;Physics.SyncTransforms();
 }
 public bool Transfer(int from){
 if(Zone!=from||from<0||from>1||Vector3.Distance(hero.transform.position,nodes[3*from+2].position)>2.5f)return false;
 if(!Ready(from)){LootToast.Show(Target);return false;}
 if(Access>from)return false;
 Access=from+1;
 if(from==1)Inventory.RemoveCompletedTasks(id=>id.StartsWith("hospital_clue_"));
 CheckpointSystem.Capture(from==0?"地下供电站":"核心实验室");
 StoryBanner.Show(from==0?"消防梯 · 权限通过":"七号研究计划 · 录音档案",from==0?"消防梯已解锁。回到检查室，穿过蓝灯双开门，下楼寻找备用电源。":"“有人听见吗？” 录制于 17 年前，已循环 62,091 次。东侧安全门开启。",9);
 return true;
 }
 void Update(){
 if(!hero||CheckpointSystem.Restoring||SceneLoader.IsLoading)return;
 if(hero.transform.position.y< -5)Place(Zone);
 if(Zone==2&&Access==2&&W1ObjectiveState.Complete&&!started&&!ExitPortal.BossDefeated){started=true;StoryBanner.Show("七号隔离舱 · 密封失效","供电恢复，舱内传来撞击声。守望者醒了，避开它的凝视！",6);boss.WakeNow();}
 if(!done&&(ExitPortal.BossDefeated||boss&&boss.IsDead)){
 done=true;ExitPortal.NotifyBossDefeated();SaveSystem.Data.hospitalTrainingPassed=true;SaveSystem.Save();
 StoryBanner.Show("紧急撤离","广播终于安静了。撤离通道已开启，循灯光离开实验室。",5);
 }
 int k=Access*100+Zone*10+W1ObjectiveState.Count+(done?30:0);
 RefreshGuide(k);
 if(last!=k){last=k;ObjectiveHud.Ensure().Show(Target,0,0);}
 }
 UnityEngine.AI.NavMeshPath guidePath;
 readonly Vector3[] guideCorners = new Vector3[96];
 float nextGuide;
 int guideState = -1;
 string guideText;
 public int GuidedTurns {get;private set;}
 public string GuideText => guideText;

 bool Measure(Vector3 start, Vector3 destination, out float length, out Vector3 next)
 {
     length = 0;
     next = destination;
     UnityEngine.AI.NavMeshHit end;
     if(Mathf.Abs(destination.y-start.y)<1.6f)destination.y=start.y;
     if (!UnityEngine.AI.NavMesh.SamplePosition(destination,out end,1.6f,-1) ||
         !UnityEngine.AI.NavMesh.CalculatePath(start,end.position,-1,guidePath) ||
         guidePath.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) return false;
     int count = guidePath.GetCornersNonAlloc(guideCorners);
     if (count == 0 || count == guideCorners.Length) return false;
     bool selected = false;
     for (int n=1;n<count;n++)
     {
         length += Vector3.Distance(guideCorners[n-1],guideCorners[n]);
         if (!selected && Vector3.Distance(start,guideCorners[n])>.5f)
         {
             next=guideCorners[n];
             selected=true;
         }
     }
     length+=Vector3.Distance(end.position,destination);
     return true;
 }

 void RefreshGuide(int state)
 {
     if (state==guideState && Time.unscaledTime<nextGuide) return;
     nextGuide=Time.unscaledTime+.15f;
     guideState=state;
     int zone=Zone;
     Vector3 origin=hero.transform.position;
     UnityEngine.AI.NavMeshHit start;
     if (!UnityEngine.AI.NavMesh.SamplePosition(origin,out start,1.4f,-1))
     {
         guideText="返回通道后继续探索";
         return;
     }
     bool searching=zone<2 && Access<=zone && !Ready(zone);
     bool fighting=zone==2 && !done && boss;
     bool onward=Access>zone;
     Vector3 target=onward?nodes[zone*3+3].position:fighting ? boss.transform.position : nodes[zone*3+2].position;
     Vector3 waypoint=target;
     float distance=float.PositiveInfinity;
     string label=onward?(zone==0?"消防楼梯":"安全门"):searching?"线索":fighting?"守望者":zone==2?"撤离门":"控制台";
     if(searching)
     {
         for(int i=0;i<items.Length;i++)
         {
             var item=items[i];
             if(i==2 || (i==1&&!Taken(0)) || (i==4&&!Taken(3)) || !item || !item.gameObject.activeInHierarchy || (i<3?0:1)!=zone)continue;
             if(!Measure(start.position,item.transform.position,out float len,out Vector3 turn) || len>=distance)continue;
             distance=len;
             waypoint=turn;
             target=item.transform.position;
         }
     }
     else if(!Measure(start.position,target,out distance,out waypoint))distance=float.PositiveInfinity;
     if(float.IsInfinity(distance)){guideText=label+" · 沿通道寻找入口";return;}
     var dir=Vector3.ProjectOnPlane(waypoint-origin,Vector3.up);
     var cam=Camera.main;
     var facing=Vector3.ProjectOnPlane(cam?cam.transform.forward:hero.transform.forward,Vector3.up);
     float angle=Vector3.SignedAngle(facing,dir,Vector3.up);
     string heading=Mathf.Abs(angle)>145?"回头":angle>22?"右转":angle< -22?"左转":"直行";
     bool bend=Vector3.ProjectOnPlane(waypoint-target,Vector3.up).magnitude>.8f && distance>2;
     if(bend)GuidedTurns++;
     var rayOrigin=origin+Vector3.up*1.1f;
     if (dir.sqrMagnitude>.01f && Physics.Raycast(rayOrigin,dir.normalized,out var obstacle,Mathf.Min(3f,dir.magnitude+.2f),~0,QueryTriggerInteraction.Ignore))
     {
         var door=obstacle.collider.GetComponentInParent<FacilityDoor>();
         if(door && !door.Open && door.clearance<=Access)
         {
             guideText=obstacle.distance<1.9f?"对准蓝灯下的门 · 按 F 开门":label+" · 前往蓝灯门";
             return;
         }
     }
     if(!onward && distance<1.85f && zone<2)guideText=label+" · 对准后按 F";
     else if(bend)guideText=label+" · "+heading+" "+dir.magnitude.ToString("F1")+" 米至转角";
     else guideText=label+" · "+heading+" "+distance.ToString("F1")+" 米";
 }
 void OnGUI(){
     if(!hero||InputReader.blocked||SceneLoader.IsLoading||TrialAwakening.Playing||string.IsNullOrEmpty(guideText))return;
     GUI.Box(new Rect(Screen.width/2-138,32,276,29),guideText);
 }
}
}
