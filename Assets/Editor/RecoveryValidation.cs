using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;
using MedusaHorror.UI;
[InitializeOnLoad]
public static class RecoveryValidation
{
    const string Key="Recovery.Check",Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement/RecoveryCheck";
    static int stage,passes;static double since;static bool failed;static Vector3 death;static StringBuilder log=new StringBuilder();
    static RecoveryValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    public static void Start()
    {
        Directory.CreateDirectory(Work+"/saves");var files=Directory.GetFiles(Application.persistentDataPath).Where(p=>p.EndsWith(".json")||p.EndsWith(".txt")).ToArray();File.WriteAllLines(Work+"/files.txt",files.Select(Path.GetFileName));foreach(var f in files)File.Copy(f,Work+"/saves/"+Path.GetFileName(f),true);
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange s)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode){stage=passes=0;failed=false;log.Clear();SaveSystem.StartNewGame(SaveSystem.CurrentSlot);SaveSystem.Data.hospitalTrainingPassed=true;SaveSystem.Data.captainBriefingDone=true;InputReader.debugOverrideEnabled=true;since=EditorApplication.timeSinceStartup;}
        if(s==PlayModeStateChange.EnteredEditMode){var names=File.ReadAllLines(Work+"/files.txt");foreach(var f in Directory.GetFiles(Application.persistentDataPath).Where(p=>p.EndsWith(".json")||p.EndsWith(".txt")))if(!names.Contains(Path.GetFileName(f)))File.Delete(f);foreach(var n in names)File.Copy(Work+"/saves/"+n,Path.Combine(Application.persistentDataPath,n),true);SessionState.SetBool(Key,false);File.AppendAllText(Work+"/result.txt","\n原存档已恢复。\n");if(Application.isBatchMode)EditorApplication.Exit(failed?1:0);}
    }
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);log.AppendLine("通过："+msg);passes++;}
    static void Next(int n){stage=n;since=EditorApplication.timeSinceStartup;}
    static void Call(object o,string name,params object[] args){o.GetType().GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(o,args);}
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try
        {
            if(EditorApplication.timeSinceStartup-since>100)throw new Exception("阶段超时 "+stage);
            if(SceneLoader.IsLoading||EditorApplication.timeSinceStartup-since<3)return;
            var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();if(player==null)return;var d=SaveSystem.Data;
            if(stage==0)
            {
                InputReader.blocked=false;Check(!UnityEngine.Object.FindObjectsOfType<MonoBehaviour>().Any(b=>b.GetType().Name=="ActiveSkill"||b.GetType().Name=="SkillHud"),"主动技能组件和技能HUD已移除");d.level=15;d.unlockedSkills.Add("blade");d.unlockedSkills.Add("resist2");d.doubleJump=true;Progression.SyncUnlocks();Check(!Progression.Has("blade")&&!Progression.Has("resist2")&&!d.doubleJump,"旧档技能与二段跳不再生效");d.level=1;
                var survival=PlayerSurvival.Instance;d.health=100;d.hunger=d.thirst=100;survival.AdvanceNeeds(60);Check(Mathf.Abs(d.hunger-98.5f)<.01f&&Mathf.Abs(d.thirst-97.6f)<.01f,"饱食和饮水随60秒时间降低");survival.Damage(25);Check(d.health==75,"受到攻击扣除25生命");
                var panel=PlayerPanel.Ensure();panel.Open(0);Check(panel.IsOpen&&!AchievementSystem.Instance.IsOpen,"Tab状态面板不打开成就");Check(panel.GetComponentsInChildren<Image>(true).Count(i=>i.name=="Fill"&&i.transform.parent.name.StartsWith("StatusBar"))==3,"Tab属性页存在三个状态条");
                Inventory.Add("supply_medkit","急救包",1,"","消耗");Inventory.Add("supply_food","口粮",1,"","消耗");Inventory.Add("supply_water","净水",1,"","消耗");d.hunger=30;d.thirst=20;
                panel.Open(2);Check(panel.UseItem(Inventory.Items.FindIndex(i=>i.id=="supply_medkit"))&&d.health==100,"背包使用急救包恢复生命");Check(panel.UseItem(Inventory.Items.FindIndex(i=>i.id=="supply_food"))&&d.hunger==70,"背包口粮恢复饱食");Check(panel.UseItem(Inventory.Items.FindIndex(i=>i.id=="supply_water"))&&d.thirst==70,"背包净水恢复饮水");panel.Close();
                AchievementSystem.Instance.TogglePanel();Check(AchievementSystem.Instance.IsOpen&&!panel.IsOpen&&Cursor.visible&&InputReader.blocked,"成就独立打开并管理鼠标");AchievementSystem.Instance.Close();Check(!InputReader.blocked,"成就关闭恢复游戏输入");
                QuestSystem.Register(new QuestDef{id="check_collect",title="验证",kind=QuestKind.Collect,targetTag="check_item",need=2});QuestSystem.Accept("check_collect");Inventory.Add("check_item","任务部件",2,"","任务");QuestSystem.Report(QuestKind.Collect,"check_item",2);Check(QuestSystem.Claim("check_collect")&&Inventory.Count("check_item")==0,"交付收集任务消耗对应道具");
                Inventory.Add("hospital_clue_验证","医院线索",1,"","任务");Inventory.RemoveCompletedTasks(id=>id.StartsWith("hospital_clue_"));Check(Inventory.Count("hospital_clue_验证")==0,"完成医院阶段清理线索道具");
                var enemy=new GameObject("地图验证怪物");enemy.SetActive(false);enemy.transform.position=player.transform.position+Vector3.forward*12;var monster=enemy.AddComponent<Monster>();monster.enabled=false;enemy.SetActive(true);Call(LevelMinimap.Instance,"ScanTargets");Check(LevelMinimap.Instance.IconReport().Contains("Enemy 地图验证怪物"),"小地图注册怪物红点");monster.TakeDamage(10000);Call(LevelMinimap.Instance,"ScanTargets");Check(!LevelMinimap.Instance.IconReport().Contains("Enemy 地图验证怪物"),"怪物死亡移除地图标记");
                d.items.Clear();Inventory.Add("supply_food","口粮",3,"","消耗");Inventory.Add("test_task","任务件",1,"","任务");var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=MedusaHorror.Gameplay.VillageTrail.Safe;cc.enabled=true;death=player.transform.position;survival.Damage(10000);Check(GameFlow.Instance.State==RunState.Failed,"生命归零进入死亡选择");GameFlow.Instance.Respawn();Next(1);
            }
            else if(stage==1)
            {
                Check(d.items.Count==0&&d.droppedBackpacks.Count==1,"据点复活后背包清空且生成一份掉落记录");Check(Vector3.Distance(player.transform.position,death)>30&&player.transform.position.y>100,"W2复活回到堡垒中部而非死亡原地");Check(d.health>0&&d.hunger>0&&d.thirst>0,"复活恢复基本生存状态");var bag=UnityEngine.Object.FindObjectOfType<DroppedBackpackPickup>();Check(bag!=null&&Vector3.Distance(bag.transform.position,death)<1,"遗失背包在原死亡位置");
                Check(LevelMinimap.Instance.IconReport().Contains("遗失背包"),"遗失背包在地图中可追踪");string snapshot=JsonUtility.ToJson(d);SaveSystem.RestoreSnapshot(snapshot);Check(SaveSystem.Data.droppedBackpacks.Count==1,"背包掉落记录支持存档恢复");
                InputReader.blocked=false;bag.Interact();Check(Inventory.Count("supply_food")==3&&Inventory.Count("test_task")==1&&SaveSystem.Data.droppedBackpacks.Count==0,"拾取遗失背包恢复含任务物品的全部内容");bag.Interact();Check(Inventory.Count("supply_food")==3,"重复交互不会复制掉落物");
                Finish();
            }
        }
        catch(Exception e){failed=true;log.AppendLine("失败：阶段 "+stage+" "+e);Finish();}
    }
    static void Finish(){File.WriteAllText(Work+"/result.txt",log+"\n通过项："+passes);EditorApplication.isPlaying=false;}
}
