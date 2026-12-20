using System;
using Use=MedusaHorror.Gameplay.WardService.Use;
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
        Directory.CreateDirectory(Work);
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange s)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode){stage=passes=0;failed=false;report.Clear();SaveSystem.BeginDemo(SaveSystem.CreateNewData());SaveSystem.Data.hospitalTrainingPassed=true;SaveSystem.Data.captainBriefingDone=true;InputReader.debugOverrideEnabled=true;since=EditorApplication.timeSinceStartup;}
        if(s==PlayModeStateChange.EnteredEditMode){SessionState.SetBool(Key,false);File.AppendAllText(Work+"/result.txt","\n使用独立演示存档。\n");if(Application.isBatchMode)EditorApplication.Exit(failed?1:0);}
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
            if(stage==0 && Environment.GetCommandLineArgs().Contains("-wallOnly")){
                InputReader.blocked=false;
                var nodes=UnityEngine.Object.FindObjectsOfType<WardService>();
                WardService Node(Use use)=>nodes.First(n=>n.service==use);
                var inter=player.GetComponent<PlayerInteractor>();
                var find=typeof(PlayerInteractor).GetMethod("FindTarget",BindingFlags.NonPublic|BindingFlags.Instance);
                var cc=player.GetComponent<CharacterController>();
                var pos=player.transform.position;var rot=player.transform.rotation;
                player.enabled=false;
                NavMesh.SamplePosition(pos,out var origin,5,-1);
                int missing=0;
                foreach(var node in nodes){
                    bool found=false;
                    var bounds=node.GetComponentsInChildren<Collider>().First(c=>c.enabled).bounds;
                    foreach(float radius in new[]{1.45f,1.9f,2.5f,3.2f,3.8f,4.5f}){
                        for(int i=0;i<16;i++){
                            float a=i*Mathf.PI/8;
                            var p=bounds.center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius;
                            p.y=bounds.min.y;
                            if(!NavMesh.SamplePosition(p,out var nav,1.5f,-1))continue;
                            var route=new NavMeshPath();
                            if(!NavMesh.CalculatePath(origin.position,nav.position,-1,route)||route.status!=NavMeshPathStatus.PathComplete)continue;
                            cc.enabled=false;player.transform.position=nav.position;player.transform.forward=Vector3.ProjectOnPlane(bounds.center-nav.position,Vector3.up).normalized;cc.enabled=true;Physics.SyncTransforms();
                            if(object.ReferenceEquals(find.Invoke(inter,null),node)){found=true;break;}
                        }
                        if(found)break;
                    }
                    Debug.Log("NODE "+node.name+" "+bounds.center+" "+found);
                    if(!found)missing++;
                }
                cc.enabled=false;player.transform.SetPositionAndRotation(pos,rot);cc.enabled=true;player.enabled=true;
                Check(missing==0 && nodes.Length>=16,"外城交互点均可寻路且能被交互器选中");
                d.hunger=d.thirst=d.health=35;
                Node(Use.Pump).Interact();Check(d.thirst==35,"未供电时水井关闭");
                Node(Use.Dispatch).Interact();Node(Use.Generator).Interact();Node(Use.Pump).Interact();
                Check(d.thirst==75,"巡检恢复供水");
                Node(Use.Dispatch).Interact();Check(QuestSystem.Claimed("ward_power"),"交付巡检任务");
                int coins=d.coins;Node(Use.Dispatch).Interact();Check(d.coins==coins,"巡检不能重复领奖");
                string snapshot=JsonUtility.ToJson(d);SaveSystem.RestoreSnapshot(snapshot);d=SaveSystem.Data;Check(QuestSystem.Claimed("ward_power")&&d.health==35&&d.hunger==35&&d.thirst==75,"巡检与生存属性可序列化恢复");
                Check(new MapLocationResolver("W2_Stronghold").AreaName(new Vector3(1101,106,1033))=="南区 · 净水站","小地图识别新增街区");
                Check(UnityEngine.Object.FindObjectsOfType<TrainingDummy>().Length>=3,"东区三个受击训练靶");
                var weapon=player.GetComponentInChildren<PlayerWeapon>(true);
                d.level=9;weapon.reserveAmmo=0;Node(Use.Depot).Interact();Check(weapon.reserveAmmo==0,"低于十级不能领枪械弹药");
                d.level=10;weapon.reserveAmmo=10;
                Node(Use.Depot).Interact();Node(Use.Depot).Interact();Check(weapon.reserveAmmo==40,"军械弹药补给与冷却");
                Node(Use.Shop).Interact();Check(Cursor.visible&&InputReader.blocked,"集市打开鼠标商店");UnityEngine.Object.FindObjectOfType<SurvivalShop>().Close();
                Node(Use.Garden).Interact();Node(Use.Garden).Interact();Check(d.hunger==65,"采收和冷却");
                Node(Use.Bunk).Interact();Check(d.health==60,"营房急救");
                Node(Use.Lamp).Interact();Check(Node(Use.Lamp).beam.enabled,"探照灯开关");
                Node(Use.Lamp).Interact();
                var gate=nodes.First(n=>n.shutter);
                gate.Interact();Check(gate.Raised,"开启北门");Next(80);return;
            }
            if(stage==80){
                var gate=UnityEngine.Object.FindObjectsOfType<WardService>().First(n=>n.shutter);
                if(gate.transform.position.y<115.04f && EditorApplication.timeSinceStartup-since<10)return;
                Check(gate.Raised && gate.transform.position.y>=115.04f,"北门升起到位");
                var pos=player.transform.position;player.enabled=false;
                Walk(player,new Vector3(1146,105.9f,1150),Vector3.forward,8);
                gate.Interact();Check(gate.Raised,"门下有人防夹");
                Walk(player,player.transform.position,Vector3.forward,8);
                Check(player.transform.position.z>1165,"主门通行");
                gate.Interact();Check(!gate.Raised,"门外落闸");
                var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=pos;cc.enabled=true;player.enabled=true;Next(81);return;
            }
            if(stage==81){
                var gate=UnityEngine.Object.FindObjectsOfType<WardService>().First(n=>n.shutter);
                if(gate.transform.position.y>108.81f && EditorApplication.timeSinceStartup-since<10)return;
                Check(!gate.Raised && gate.transform.position.y<=108.81f,"闸门落位 "+gate.transform.position+" raised="+gate.Raised);
                var pos=player.transform.position;player.enabled=false;
                Walk(player,new Vector3(1138,105.9f,1150),Vector3.forward,16);
                Check(player.transform.position.z>1165,"关闭主门时小门通行");
                var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=pos;cc.enabled=true;player.enabled=true;
            }
            if(stage==0||stage==81)
            {
                InputReader.blocked=false;
                Check(siege!=null&&PlayerSurvival.Instance!=null,"堡垒攻城和生存组件自动接入");
                Check(UnityEngine.Object.FindObjectsOfType<SurvivalMerchant>().Length==2,"堡垒与村庄各有补给商人");
                Check(GameObject.Find("FortressAccessLadders")==null,"旧13条斜检修梯已移除");
                var original=player.transform.position;player.enabled=false;var cc=player.GetComponent<CharacterController>();
                var vendor=UnityEngine.Object.FindObjectsOfType<SurvivalMerchant>().OrderByDescending(m=>m.transform.position.z).First();
                var inter=player.GetComponent<PlayerInteractor>();
                var rot=player.transform.rotation;
                var route=new NavMeshPath();
                NavMesh.SamplePosition(original,out var from,5,-1);
                NavMesh.SamplePosition(vendor.transform.position+Vector3.back*1.5f,out var to,1,-1);
                NavMesh.CalculatePath(from.position,to.position,-1,route);
                Check(route.status==NavMeshPathStatus.PathComplete,"从堡垒到村庄商人面前寻路完整");var end=route.corners.Last();
                cc.enabled=false;player.transform.position=end;player.transform.forward=Vector3.ProjectOnPlane(vendor.transform.position-end,Vector3.up).normalized;cc.enabled=true;Physics.SyncTransforms();
                Check(inter&&object.ReferenceEquals(typeof(PlayerInteractor).GetMethod("FindTarget",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(inter,null),vendor),"村庄补给商人在交互范围内且无遮挡");
                player.transform.rotation=rot;
                foreach(int k in new[]{-1,1}){
                    float x=1086+81*k,z=k>0?1060:1040;
                    var foot=new Vector3(x,0,z);
                    foot.y=Physics.RaycastAll(foot+Vector3.up*160,Vector3.down,100).First(h=>h.collider is TerrainCollider).point.y+.25f;
                    Walk(player,foot,Vector3.forward,38);Check(player.transform.position.y>121&&player.transform.position.z>z+37,"从内侧上墙 "+k);
                    Walk(player,player.transform.position,Vector3.right*k,9);Check(Mathf.Abs(player.transform.position.x-x)>8&&player.transform.position.y>121,"进入巡逻道 "+k);
                    Walk(player,new Vector3(x,121.7f,z+38),Vector3.back,38);Check(player.transform.position.y<foot.y+1&&player.transform.position.z<z+1,"下楼回城 "+k);
                }cc.enabled=false;player.transform.position=original;cc.enabled=true;player.enabled=true;
                if(!Environment.GetCommandLineArgs().Contains("-wallOnly"))Check(UiAtlas.Frame!=null&&UiAtlas.Frame.texture.name=="Panel","全局面板加载Shift素材");
                d.level=14;Check(!siege.Fighting,"14级不触发攻城");
                d.health=40;d.hunger=20;d.thirst=20;Inventory.Add("supply_food","口粮",2,"","消耗");Inventory.Add("supply_water","饮水",1,"","消耗");Inventory.Add("supply_medkit","急救",1,"","消耗");
                Check(PlayerSurvival.Use("supply_food")&&d.hunger==60&&Inventory.Count("supply_food")==1,"食物恢复40并扣除一件");
                Check(PlayerSurvival.Use("supply_water")&&d.thirst==70,"饮水恢复50");Check(PlayerSurvival.Use("supply_medkit")&&d.health==85,"急救恢复45");d.hunger=100;Check(!PlayerSurvival.Use("supply_food")&&Inventory.Count("supply_food")==1,"满状态不消耗补给");
                SurvivalShop.Open();Check(Cursor.visible&&InputReader.blocked,"商店打开鼠标并屏蔽操作");UnityEngine.Object.FindObjectOfType<SurvivalShop>().Close();
                d.level=15;siege.Begin();Check(siege.Fighting&&d.fortressShield==siege.shieldMaximum,"15级攻城开始并初始化护罩");var box=UnityEngine.Object.FindObjectOfType<WallAmmo>();var gun=player.GetComponentInChildren<PlayerWeapon>(true);gun.reserveAmmo=10;box.Interact();box.Interact();Check(gun.reserveAmmo==55&&!box.CanInteract,"城墙弹药补给与冷却");Call(siege,"SpawnWave",0);Next(1);
            }
            else if(stage==1)
            {
                var enemies=UnityEngine.Object.FindObjectsOfType<SiegeEnemy>();Check(enemies.Length==5,"第一波生成5个有效导航敌人");Check(enemies.Any(e=>e.ranged)&&enemies.Any(e=>!e.ranged),"近战与远程敌人同时存在");Check(enemies.All(e=>e.GetComponent<NavMeshAgent>().isOnNavMesh),"所有攻城怪落在导航网格");
                Check(enemies.All(e=>Vector3.Distance(e.transform.position,siege.center)>120),"首波位于外墙之外");foreach(var e in enemies)Check(e.GetComponent<Monster>().Health>0,"敌人初始生命有效");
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
                var fort=GameObject.Find("RealisticFortress_Core");Check(fort!=null,"失守前堡垒可见");d.fortressOutcome=1;siege.HitShield(100000);Check(d.fortressOutcome==3&&d.wanderer,"护罩归零触发失守与流浪者身份");Check(fort && !fort.activeInHierarchy,"失守隐藏毁坏堡垒");Check(Vector3.Distance(player.transform.position,new Vector3(1207.8f,104.4f,1225.2f))<1,"失守撤离村庄");d.level=25;Check(!CampaignRoute.CanTravel(CampaignRoute.City,CampaignRoute.Station,out _),"失守后即使25级也不能绕过重建去W3");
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
                if(Environment.GetCommandLineArgs().Contains("-wallOnly")){Finish();return;} d.fortressOutcome=0;d.wanderer=false;SceneManager.LoadScene(CampaignRoute.Trial);Next(5);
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
        var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=start;cc.enabled=true;Physics.SyncTransforms();float vy=-2;const float dt=1f/60;for(int i=0;i<Mathf.RoundToInt(length/.05f);i++){if(cc.isGrounded)vy=player.groundStickVelocity;vy+=player.gravity*dt;cc.Move(direction*.05f+Vector3.up*vy*dt);}Debug.Log("PLAYWALK "+start+" to "+player.transform.position);
    }
    static void Finish(){File.WriteAllText(Work+"/result.txt",report+"\n通过项："+passes);EditorApplication.isPlaying=false;}
}
