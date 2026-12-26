using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;
using MedusaHorror.UI;

[InitializeOnLoad]
public static class W2LifeValidation
{
    const string Key="W2Life.Validation",Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement/W2LifeCheck";
    static int stage,passes,errors;static double since;static StringBuilder report=new StringBuilder();static Quaternion doorRotation;static DoorInteractable door;static Bounds entryBounds;
    static FortressAccessLadder[] ladders;static int ladderIndex;static bool descending;
    static W2LifeValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;}
    public static void Start()
    {
        Directory.CreateDirectory(Work+"/saves");var files=Directory.GetFiles(Application.persistentDataPath).Where(p=>p.EndsWith(".json")||p.EndsWith(".txt")).ToArray();File.WriteAllLines(Work+"/files.txt",files.Select(Path.GetFileName));foreach(var f in files)File.Copy(f,Work+"/saves/"+Path.GetFileName(f),true);
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");EditorApplication.isPlaying=true;
    }
    static void State(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){stage=passes=errors=0;report.Clear();SaveSystem.StartNewGame(SaveSystem.CurrentSlot);SaveSystem.Data.hospitalTrainingPassed=true;SaveSystem.Data.captainBriefingDone=true;InputReader.debugOverrideEnabled=true;since=EditorApplication.timeSinceStartup;}
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            var names=File.ReadAllLines(Work+"/files.txt");foreach(var f in Directory.GetFiles(Application.persistentDataPath).Where(p=>p.EndsWith(".json")||p.EndsWith(".txt")))if(!names.Contains(Path.GetFileName(f)))File.Delete(f);foreach(var n in names)File.Copy(Work+"/saves/"+n,Path.Combine(Application.persistentDataPath,n),true);
            SessionState.SetBool(Key,false);File.AppendAllText(Work+"/result.txt","\n原存档已恢复。\n");EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");if(Application.isBatchMode)EditorApplication.Exit(errors==0?0:1);
        }
    }
    static void Check(bool condition,string text){if(!condition)throw new Exception(text);passes++;report.AppendLine("PASS "+text);}
    static void Next(int n){stage=n;since=EditorApplication.timeSinceStartup;}
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try
        {
            if(EditorApplication.timeSinceStartup-since>90)throw new Exception("阶段超时 "+stage);
            if(SceneLoader.IsLoading||EditorApplication.timeSinceStartup-since<1.5)return;
            var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();if(player==null)return;
            if(stage==0)
            {
                Check(!DialogueSystem.IsOpen,"抵达堡垒不自动弹队长对话");
                var points=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>();Check(points.Length==2&&points.Count(p=>p.trainingHub)==1,"医院与W0共用入口，旧村传送入口已移除");
                Check(!Application.CanStreamedLevelBeLoaded("W2_Wasteland")&&CampaignRoute.ResolveScene("W2_Wasteland")==CampaignRoute.City,"旧独立场景删除且旧场景名兼容到主城");
                Check(UnityEngine.Object.FindObjectsOfType<DoorInteractable>().All(d=>!d.transform.IsChildOf(GameObject.Find("RealisticFortress_Core").transform)||!d.name.Contains("DoorBlade")),"外围大门无需E直接通行");
                var hub=points.Single(p=>p.trainingHub);var station=points.Single(p=>p.destination=="W3_Subway");SaveSystem.Data.level=19;Check(!station.Available,"19级交通关闭");SaveSystem.Data.level=20;Check(station.Available,"20级交通开放");
                Check(station.GetComponent<PortalFrame>()!=null&&station.GetComponent<PortalFrame>().Built,"中央交通门资源模型已生成");
                var journal=UnityEngine.Object.FindObjectOfType<QuestJournal>();Check(journal!=null,"任务面板系统存在");journal.Open();Check(journal.IsOpen&&Cursor.visible&&InputReader.blocked,"任务面板打开显示鼠标并屏蔽攻击");journal.Close();Check(!InputReader.blocked,"关闭任务面板恢复操作");
                var captain=UnityEngine.Object.FindObjectOfType<GuardCaptain>();captain.Interact();Check(UnityEngine.Object.FindObjectOfType<CaptainPanel>()!=null,"队长E交互打开任务与世界面板");UnityEngine.Object.FindObjectOfType<CaptainPanel>().Close();
                door=UnityEngine.Object.FindObjectsOfType<DoorInteractable>().First();Check(UnityEngine.Object.FindObjectsOfType<DoorInteractable>().Length>=10,"原包房屋门扇已独立开放");doorRotation=door.transform.rotation;door.Interact();
                var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=hub.transform.position+Vector3.back*1.4f;cc.enabled=true;player.SetYaw(0);InputReader.blocked=false;Physics.SyncTransforms();
                var interactor=player.GetComponent<PlayerInteractor>();var selected=typeof(PlayerInteractor).GetMethod("FindTarget",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(interactor,null);Check(object.ReferenceEquals(selected,hub),"靠近训练入口玩家交互器能选中目标");InputReader.debugInteractPulse=true;Next(1);
            }
            else if(stage==1)
            {
                Check(Quaternion.Angle(doorRotation,door.transform.rotation)>50,"开门动画实际转动门扇");Check(W2ChoicePanel.Instance!=null,"玩家E输入打开训练目的地菜单");W2ChoicePanel.Instance.Choose(0);Next(2);
            }
            else if(stage==2&&SceneManager.GetActiveScene().name=="W1_Hospital")
            {Check(true,"医院试炼实际异步加载成功");SceneManager.LoadScene("W2_Stronghold");Next(3);}
            else if(stage==3&&SceneManager.GetActiveScene().name=="W2_Stronghold")
            {UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Single(p=>p.trainingHub).Interact();W2ChoicePanel.Instance.Choose(1);Next(4);}
            else if(stage==4&&SceneManager.GetActiveScene().name=="W0_Base")
            {Check(true,"W0训练场实际异步加载成功");SceneManager.LoadScene("W2_Stronghold");Next(5);}
            else if(stage==5&&SceneManager.GetActiveScene().name=="W2_Stronghold")
            {
                var npc=UnityEngine.Object.FindObjectsOfType<NpcQuestGiver>().Single(n=>n.def.id=="w2_supply");var tester=UnityEngine.Object.FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();var prior=tester.transform.position;tester.GetComponent<CharacterController>().enabled=false;tester.transform.position=npc.transform.position+npc.transform.forward;npc.Interact();while(DialogueSystem.IsOpen)DialogueSystem.Ensure().DebugAdvance();Check(!QuestSystem.Accepted("w2_supply"),"交谈不自动接单");npc.Interact();tester.transform.position=prior;tester.GetComponent<CharacterController>().enabled=true;Check(QuestSystem.Accepted("w2_supply"),"再次互动接取整备任务");
                var site=UnityEngine.Object.FindObjectsOfType<W2QuestSite>().Single(s=>s.questId=="w2_supply");site.Interact();while(DialogueSystem.IsOpen)DialogueSystem.Ensure().DebugAdvance();Check(QuestSystem.Ready("w2_supply"),"调查点推进任务");npc.Interact();while(DialogueSystem.IsOpen)DialogueSystem.Ensure().DebugAdvance();Check(QuestSystem.Claimed("w2_supply"),"返回NPC交付奖励");Check(!QuestSystem.Claim("w2_supply"),"任务奖励不能重复领取");
                Check(CheckpointSystem.Capture("堡垒生活验证"),"新布局可以保存检查点");Next(6);
            }
            else if(stage==6&&SceneManager.GetActiveScene().name=="W2_Stronghold")
            {
                Check(UnityEngine.Object.FindObjectsOfType<NpcQuestGiver>().Count(n=>n.def.id.StartsWith("w2_village"))==2,"旧村新增两名居民");
                var defs=W2SideQuests.All;Check(defs.All(q=>QuestSystem.Get(q.id)!=null),"五项新支线跨场景定义保留");Check(QuestSystem.Claimed("w2_supply"),"任务领奖状态跨场景保留");
                Check(UnityEngine.Object.FindObjectsOfType<NpcQuestGiver>().Where(n=>n.def.id.StartsWith("w2_village")).All(n=>n.transform.position.y<107),"旧村新增NPC位于街面");
                Check(GameObject.Find("FortressVillageRoad")!=null,"堡垒到村庄连接马路存在");
                Check(UnityEngine.Object.FindObjectOfType<TrainingEntranceGuide>()!=null,"训练入口持续定位提示已启用");Next(7);
            }
            else if(stage==7&&SceneManager.GetActiveScene().name=="W2_Stronghold")
            {
                foreach(var d in UnityEngine.Object.FindObjectsOfType<DoorInteractable>())d.SetOpen(true);Next(8);
            }
            else if(stage==8)
            {
                player.enabled=false;var cc=player.GetComponent<CharacterController>();
                // Door geometry moves on opening, so use the closed-pose bounds for the threshold crossing.
                foreach(var d in UnityEngine.Object.FindObjectsOfType<DoorInteractable>())
                {
                    var open=d.transform.rotation;d.transform.rotation=open*Quaternion.Euler(0,-d.openAngle,0);var rs=d.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);d.transform.rotation=open;Physics.SyncTransforms();
                    var normal=b.size.x<b.size.z?Vector3.right:Vector3.forward;var p=b.center;p.y=b.min.y+.1f;cc.enabled=false;player.transform.position=p-normal*.85f;cc.enabled=true;Physics.SyncTransforms();
                    for(int n=0;n<24;n++)cc.Move(normal*(1.7f/24));
                    bool forward=Vector3.Dot(player.transform.position-p,normal)>.55f;
                    for(int n=0;n<24;n++)cc.Move(-normal*(1.7f/24));
                    bool backward=Vector3.Dot(player.transform.position-p,normal)<-.55f;
                    report.AppendLine((forward&&backward?"PASS":"FAIL")+" 实测门洞往返 "+d.name+" "+p+" forward="+forward+" return="+backward);if(forward&&backward)passes++;else errors++;
                }
                player.enabled=true;
                SaveSystem.Data.level=20;UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Single(w=>w.destination=="W3_Subway").Interact();Next(9);
            }
            else if(stage==9&&SceneManager.GetActiveScene().name=="W3_Subway")
            {
                Check(true,"中央20级交通门实际加载W3成功");SceneManager.LoadScene("W2_Stronghold");Next(10);
            }
            else if(stage==10)
            {
                ladders=UnityEngine.Object.FindObjectsOfType<FortressAccessLadder>();Check(ladders.Length==13,"13处高层与塔楼检修通路齐全");ladderIndex=0;descending=false;Time.timeScale=4;StartLadder(player);Next(11);
            }
            else if(stage==11&&!InputReader.blocked)
            {
                var ladder=ladders[ladderIndex];Check(Vector3.Distance(player.transform.position,descending?ladder.bottom:ladder.top)<.7f,"检修梯"+ladderIndex+(descending?"下行":"上行")+"落点及控制恢复");
                if(!descending){descending=true;ladder.Interact();since=EditorApplication.timeSinceStartup;}
                else{ladderIndex++;descending=false;if(ladderIndex>=ladders.Length){Time.timeScale=1;Finish();}else{StartLadder(player);since=EditorApplication.timeSinceStartup;}}
            }
        }
        catch(Exception e){errors++;report.AppendLine("FAIL "+e);Finish();}
    }
    static void StartLadder(ThirdPersonController player){var c=player.GetComponent<CharacterController>();c.enabled=false;player.transform.position=ladders[ladderIndex].bottom;c.enabled=true;InputReader.blocked=false;ladders[ladderIndex].Interact();}
    static void Finish(){InputReader.debugOverrideEnabled=false;File.WriteAllText(Work+"/result.txt",report+"\n通过="+passes+" 错误="+errors);EditorApplication.isPlaying=false;}
}
