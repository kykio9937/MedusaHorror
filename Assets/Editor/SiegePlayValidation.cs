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
public static class SiegePlayValidation
{
    const string Key="Siege.PlayValidation",Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement/SiegeCheck";
    static int stage,passes;static double since;static bool failed;static StringBuilder report=new StringBuilder();
    static SiegePlayValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    public static void Start()
    {
        Directory.CreateDirectory(Work+"/saves");var files=Directory.GetFiles(Application.persistentDataPath).Where(p=>p.EndsWith(".json")||p.EndsWith(".txt")).ToArray();File.WriteAllLines(Work+"/files.txt",files.Select(Path.GetFileName));foreach(var f in files)File.Copy(f,Work+"/saves/"+Path.GetFileName(f),true);
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange s)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode){stage=passes=0;failed=false;report.Clear();SaveSystem.StartNewGame(SaveSystem.CurrentSlot);SaveSystem.Data.hospitalTrainingPassed=true;SaveSystem.Data.captainBriefingDone=true;InputReader.debugOverrideEnabled=true;since=EditorApplication.timeSinceStartup;}
        if(s==PlayModeStateChange.EnteredEditMode){var names=File.ReadAllLines(Work+"/files.txt");foreach(var f in Directory.GetFiles(Application.persistentDataPath).Where(p=>p.EndsWith(".json")||p.EndsWith(".txt")))if(!names.Contains(Path.GetFileName(f)))File.Delete(f);foreach(var n in names)File.Copy(Work+"/saves/"+n,Path.Combine(Application.persistentDataPath,n),true);SessionState.SetBool(Key,false);File.AppendAllText(Work+"/result.txt","\n原存档已恢复。\n");if(Application.isBatchMode)EditorApplication.Exit(failed?1:0);}
    }
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);report.AppendLine("通过："+text);passes++;}
    static void Next(int n){stage=n;since=EditorApplication.timeSinceStartup;}
    static void Call(object target,string method,params object[] args){target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,args);}
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try
        {
            if(EditorApplication.timeSinceStartup-since>100)throw new Exception("阶段超时 "+stage);
            if(SceneLoader.IsLoading||EditorApplication.timeSinceStartup-since<2)return;
            var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();if(player==null)return;
            var siege=FortressSiege.Instance;var d=SaveSystem.Data;
            if(stage==0)
            {
                InputReader.blocked=false;
                Check(siege!=null&&PlayerSurvival.Instance!=null,"堡垒攻城和生存组件自动接入");
                Check(UnityEngine.Object.FindObjectsOfType<SurvivalMerchant>().Length==2,"堡垒与村庄各有补给商人");
                Check(GameObject.Find("FortressAccessLadders")==null,"旧13条斜检修梯已移除");
                var original=player.transform.position;player.enabled=false;var cc=player.GetComponent<CharacterController>();
                Walk(player,new Vector3(1120,105.9f,1061),Vector3.forward,32);Check(player.transform.position.y>116.5f&&player.transform.position.z>1091,"玩家控制器从外侧阶梯登上城墙平台");
                for(int n=0;n<70;n++)cc.Move(Vector3.right*.05f+Vector3.down*.02f);Check(player.transform.position.y>116.4f&&player.transform.position.x>1123,"平台可侧向进入城墙步道");
                Walk(player,new Vector3(1120,117.4f,1092),Vector3.back,32);Check(player.transform.position.y<107&&player.transform.position.z<1062,"玩家控制器可下楼回到室外");cc.enabled=false;player.transform.position=original;cc.enabled=true;player.enabled=true;
                Check(UiAtlas.Frame!=null&&UiAtlas.Frame.texture.name=="Panel","全局面板加载Shift素材");
                d.level=14;Check(!siege.Fighting,"14级不触发攻城");
                d.health=40;d.hunger=20;d.thirst=20;Inventory.Add("supply_food","口粮",2,"","消耗");Inventory.Add("supply_water","饮水",1,"","消耗");Inventory.Add("supply_medkit","急救",1,"","消耗");
                Check(PlayerSurvival.Use("supply_food")&&d.hunger==60&&Inventory.Count("supply_food")==1,"食物恢复40并扣除一件");
                Check(PlayerSurvival.Use("supply_water")&&d.thirst==70,"饮水恢复50");Check(PlayerSurvival.Use("supply_medkit")&&d.health==85,"急救恢复45");d.hunger=100;Check(!PlayerSurvival.Use("supply_food")&&Inventory.Count("supply_food")==1,"满状态不消耗补给");
                SurvivalShop.Open();Check(Cursor.visible&&InputReader.blocked,"商店打开鼠标并屏蔽操作");UnityEngine.Object.FindObjectOfType<SurvivalShop>().Close();
                d.level=15;siege.Begin();Check(siege.Fighting&&d.fortressShield==siege.shieldMaximum,"15级攻城开始并初始化护罩");Call(siege,"SpawnWave",0);Next(1);
            }
            else if(stage==1)
            {
                var enemies=UnityEngine.Object.FindObjectsOfType<SiegeEnemy>();Check(enemies.Length==5,"第一波生成5个有效导航敌人");Check(enemies.Any(e=>e.ranged)&&enemies.Any(e=>!e.ranged),"近战与远程敌人同时存在");Check(enemies.All(e=>e.GetComponent<NavMeshAgent>().isOnNavMesh),"所有攻城怪落在导航网格");
                foreach(var e in enemies)Check(e.GetComponent<Monster>().Health>0,"敌人初始生命有效");
                float shield=d.fortressShield;siege.HitShield(30);Check(d.fortressShield==shield-30,"攻击扣除护罩耐久");foreach(var e in enemies)e.GetComponent<Monster>().TakeDamage(10000);typeof(FortressSiege).GetField("timer",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(siege,.1f);Next(7);
            }
            else if(stage==7)
            {
                Check(d.fortressWave==1&&UnityEngine.Object.FindObjectsOfType<SiegeEnemy>().Count(e=>!e.GetComponent<Monster>().IsDead)==8,"第一波清空后自动进入8怪第二波");
                foreach(var e in UnityEngine.Object.FindObjectsOfType<SiegeEnemy>())e.GetComponent<Monster>().TakeDamage(10000);typeof(FortressSiege).GetField("timer",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(siege,.1f);Next(2);
            }
            else if(stage==2)
            {
                Check(UnityEngine.Object.FindObjectsOfType<SiegeEnemy>().Any(e=>e.boss&&e.GetComponent<Monster>().maxHealth==900),"最终波包含900生命首领");
                foreach(var e in UnityEngine.Object.FindObjectsOfType<SiegeEnemy>())UnityEngine.Object.Destroy(e.gameObject);
                int coins=d.coins;siege.Win();Check(d.fortressOutcome==2&&d.coins==coins+700,"守城奖励700信用点");siege.Win();Check(d.coins==coins+700,"守城奖励不可重复领取");Check(CampaignRoute.CanTravel(CampaignRoute.City,CampaignRoute.Station,out _),"15级守住堡垒提前开放W3");
                d.fortressOutcome=1;siege.HitShield(100000);Check(d.fortressOutcome==3&&d.wanderer,"护罩归零触发失守与流浪者身份");Check(!GameObject.Find("RealisticFortress_Core"),"失守隐藏毁坏堡垒");Check(Vector3.Distance(player.transform.position,new Vector3(1207.8f,104.4f,1225.2f))<1,"失守撤离村庄");d.level=25;Check(!CampaignRoute.CanTravel(CampaignRoute.City,CampaignRoute.Station,out _),"失守后即使25级也不能绕过重建去W3");
                string json=JsonUtility.ToJson(d);d.fortressOutcome=0;SaveSystem.RestoreSnapshot(json);Check(SaveSystem.Data.fortressOutcome==3&&SaveSystem.Data.wanderer,"失守状态与身份持久化");Next(3);
            }
            else if(stage==3)
            {
                d=SaveSystem.Data;
                var pieces=UnityEngine.Object.FindObjectsOfType<FortressRecoveryPoint>().Where(p=>p.piece>=0).ToArray();Check(pieces.Length==3,"村庄3处重建组件");foreach(var p in pieces){p.Interact();p.Interact();Check(Inventory.Count("rebuild_"+p.piece)==1,"组件只可拾取一次");}
                var hub=UnityEngine.Object.FindObjectsOfType<FortressRecoveryPoint>().Single(p=>p.piece<0);hub.Interact();Check(d.fortressOutcome==4&&Enumerable.Range(0,3).All(i=>Inventory.Count("rebuild_"+i)==0),"重建消费三种材料");Check(CampaignRoute.CanTravel(CampaignRoute.City,CampaignRoute.Station,out _),"重建后恢复W3通行");
                SceneManager.LoadScene(CampaignRoute.City);Next(4);
            }
            else if(stage==4)
            {
                Check(Vector3.Distance(player.transform.position,new Vector3(1207.8f,104.4f,1225.2f))<8,"失守读档回村庄而非空堡垒");Check(GameObject.Find("村庄重建传送门")!=null,"重建后显示资源传送门");
                d.fortressOutcome=0;d.wanderer=false;SceneManager.LoadScene(CampaignRoute.Trial);Next(5);
            }
            else if(stage==5)
            {
                InputReader.blocked=false;player.enabled=false;var cc=player.GetComponent<CharacterController>();
                foreach(var route in new[]{new[]{new Vector3(0,.15f,132),new Vector3(0,8.15f,148)},new[]{new Vector3(11,8.15f,132),new Vector3(11,14.15f,148)}})
                {cc.enabled=false;player.transform.position=route[0];cc.enabled=true;Physics.SyncTransforms();for(int n=0;n<250;n++)cc.Move(new Vector3(0,-.035f,.075f));Check(player.transform.position.y>route[1].y-.7f&&player.transform.position.z>147,"医院楼梯可用角色控制器上行 "+route[1]);}
                Check(UnityEngine.Object.FindObjectOfType<MedusaBoss>().GetComponentInChildren<CreatureAnimation>()!=null,"医院首领使用资源怪物动画");
                var hunger=d.hunger;Call(PlayerSurvival.Instance,"Update");Check(d.hunger==hunger,"虚拟医院不消耗现实饱食值");
                PlayerSurvival.Instance.Damage(1000);Check(GameFlow.Instance.State==RunState.Failed,"生命归零打开死亡菜单");CheckpointSystem.RequestRestart();Check(d.health>0,"重新开始恢复生命避免死亡循环");Finish();
            }
        }
        catch(Exception e){failed=true;report.AppendLine("失败：阶段 "+stage+" "+e);Finish();}
    }
    static void Walk(ThirdPersonController player,Vector3 start,Vector3 direction,float length)
    {
        var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=start;cc.enabled=true;Physics.SyncTransforms();for(int i=0;i<length/.05f;i++)cc.Move(direction*.05f+Vector3.down*.02f);
    }
    static void Finish(){File.WriteAllText(Work+"/result.txt",report+"\n通过项："+passes);EditorApplication.isPlaying=false;}
}
