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
    static Vector3 originalPosition;
    static Quaternion originalRotation;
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
                d.level=15;
                var sites=UnityEngine.Object.FindObjectsOfType<TrailSite>();
                TrailSite Site(TrailSite.SiteKind kind)=>sites.Single(p=>p.kind==kind);
                Site(TrailSite.SiteKind.RadioTower).Interact();
                Check(!TrailSite.Ready(2),"没有保险丝无法修复通讯");
                d.trailMask |= 1 << 3;
                Site(TrailSite.SiteKind.Warehouse).Interact();
                Check(Inventory.Count("metal_parts")==6 && Inventory.Count("siege_fuse")==1,"旧档已调查仓库仍可领取战备物资");
                Site(TrailSite.SiteKind.Warehouse).Interact();
                Check(Inventory.Count("metal_parts")==6,"仓库补领不可重复");
                Site(TrailSite.SiteKind.RadioTower).Interact();
                Site(TrailSite.SiteKind.Survivor).Interact();
                Check(TrailSite.Ready(2)&&TrailSite.Ready(5)&&Inventory.Count("siege_fuse")==0&&Inventory.Count("supply_medkit")==0,"通讯恢复、救援以及两种物资扣除");
                Site(TrailSite.SiteKind.Nest).Interact();
                Check(!TrailSite.Ready(4),"巢穴核心不能提前关闭");
                var nest = Site(TrailSite.SiteKind.Nest);
                foreach (var site in sites)
                {
                    var origin = site.transform.position;
                    var closest = NavMesh.SamplePosition(origin, out var area, 100, -1) ? area.position.ToString() : "无";
                    Debug.Log("外围导航 " + site.name + " " + origin + " 最近 " + closest);
                }
                originalPosition = player.transform.position;
                originalRotation = player.transform.rotation;
                Check(NavMesh.SamplePosition(nest.transform.position + Vector3.right * 12, out var nestEntry, 12, -1),"巢穴附近存在可通行落点");
                MovePlayer(player, nestEntry.position);
                Next(90);
            }
            else if(stage==90)
            {
                var guards = UnityEngine.Object.FindObjectsOfType<Monster>().Where(m=>m.displayName.StartsWith("巢穴")).ToArray();
                if(guards.Length < 3 && EditorApplication.timeSinceStartup-since < 15)return;
                Check(guards.Length==3 && guards.All(m=>m.GetComponent<NavMeshAgent>().isOnNavMesh),"靠近巢穴后实际生成三只守卫 · 数量 "+guards.Length+" · 玩家 "+player.transform.position+" · 巢穴组件 "+(UnityEngine.Object.FindObjectOfType<SiegeNest>()!=null)+" · 事件 "+d.fortressOutcome);
                foreach(var guard in guards)guard.TakeDamage(10000);
                Check(d.nestDefeatedMask==7,"巢穴守卫击杀逐只记录");
                var sites=UnityEngine.Object.FindObjectsOfType<TrailSite>();
                TrailSite Site(TrailSite.SiteKind kind)=>sites.Single(p=>p.kind==kind);
                Site(TrailSite.SiteKind.Nest).Interact();
                Check(TrailSite.Ready(4),"消灭巢穴守卫后可关闭核心");
                MovePlayer(player, originalPosition);
                player.transform.rotation = originalRotation;
                Site(TrailSite.SiteKind.Watchtower).Interact();
                siege.Prepare();
                Check(d.siegeSeconds==90,"哨塔侦察将备战延长为90秒");
                SaveSystem.RestoreSnapshot(JsonUtility.ToJson(d));
                d=SaveSystem.Data;
                Check(d.siegePreparing && d.siegeSeconds>85,"备战状态及倒计时可恢复");
                siege.Begin();Check(siege.Fighting&&Mathf.Approximately(siege.ShieldCapacity,siege.shieldMaximum*1.2f)&&Mathf.Abs(d.fortressShield-siege.ShieldCapacity)<100,"15级攻城开始并初始化护罩 "+d.fortressShield+" / "+siege.ShieldCapacity+" · 状态 "+d.fortressOutcome);var box=UnityEngine.Object.FindObjectOfType<WallAmmo>();var gun=player.GetComponentInChildren<PlayerWeapon>(true);gun.reserveAmmo=10;box.Interact();box.Interact();Check(gun.reserveAmmo==55&&!box.CanInteract,"城墙弹药补给与冷却");Call(siege,"SpawnWave",0);Next(1);
            }
            else if(stage==1)
            {
                var enemies=UnityEngine.Object.FindObjectsOfType<SiegeEnemy>();Check(enemies.Length==5,"第一波生成5个有效导航敌人");Check(enemies.Any(e=>e.ranged)&&enemies.Any(e=>!e.ranged),"近战与远程敌人同时存在");Check(enemies.All(e=>e.GetComponent<NavMeshAgent>().isOnNavMesh),"所有攻城怪落在导航网格");
                Check(enemies.All(e=>Vector3.Distance(e.transform.position,siege.center)>120),"首波位于外墙之外");foreach(var e in enemies)Check(e.GetComponent<Monster>().Health>0,"敌人初始生命有效");
                var nodes=UnityEngine.Object.FindObjectsOfType<ShieldRepairStation>();
                Check(nodes.Length>=2 && nodes.All(n=>n.GetComponentsInChildren<Renderer>().Length>1),"城墙有两处实体维修台及救援后的守卫模型");
                var node=nodes.First();
                siege.HitShield(400);
                float damaged=siege.Shield;
                node.Interact();node.Interact();
                Check(siege.Shield>damaged && siege.Shield<=siege.ShieldCapacity && Inventory.Count("metal_parts")==3,"每个维修节点仅恢复一次并消耗三个零件");
                float shield=d.fortressShield;siege.HitShield(30);Check(d.fortressShield==shield-30,"攻击扣除护罩耐久");foreach(var e in enemies)e.GetComponent<Monster>().TakeDamage(10000);typeof(FortressSiege).GetField("timer",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(siege,.1f);Next(7);
            }
            else if(stage==7)
            {
                Check(d.fortressWave==1&&UnityEngine.Object.FindObjectsOfType<SiegeEnemy>().Count(e=>!e.GetComponent<Monster>().IsDead)==5,"清理巢穴后第二波由8只降为5只");
                foreach(var e in UnityEngine.Object.FindObjectsOfType<SiegeEnemy>())e.GetComponent<Monster>().TakeDamage(10000);typeof(FortressSiege).GetField("timer",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(siege,.1f);Next(70);
            }
            else if(stage==70)
            {
                Check(!UnityEngine.Object.FindObjectsOfType<SiegeEnemy>().Any(e=>e.boss),"首领生成前有预警窗口");
                Next(2);
            }
            else if(stage==2)
            {
                var boss=UnityEngine.Object.FindObjectsOfType<SiegeEnemy>().FirstOrDefault(e=>e.boss);
                if(!boss && EditorApplication.timeSinceStartup-since<15)return;
                Check(boss && boss.GetComponent<Monster>().maxHealth==900,"最终波包含900生命首领");
                Call(boss,"Charge",player.transform.position,false);
                Check(boss.GetComponentInChildren<LineRenderer>().enabled,"首领震荡有可见范围提示");
                Check((bool)typeof(SiegeEnemy).GetMethod("InStrike",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(boss,new object[]{player.transform.position}) &&
                    !(bool)typeof(SiegeEnemy).GetMethod("InStrike",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(boss,new object[]{player.transform.position+Vector3.forward*8}),"向外移动可躲过震荡");
                boss.GetComponent<Monster>().TakeDamage(210);
                var unit = UnityEngine.Object.FindObjectsOfType<SiegeEnemy>().First(e=>!e.boss);
                unit.GetComponent<Monster>().TakeDamage(10000);
                Next(75);
            }
            else if(stage==75)
            {
                Check(d.siegeBossHealth>0 && d.siegeBossHealth<900 && d.siegeDefeatedMask!=0,"波次内击杀与首领剩余血量已记录");
                Check(CheckpointSystem.Capture("北门决战回归")&&CheckpointSystem.Load(),"保存并重新加载攻城检查点");
                Next(76);
            }
            else if(stage==76)
            {
                var enemies = UnityEngine.Object.FindObjectsOfType<SiegeEnemy>().Where(e=>!e.GetComponent<Monster>().IsDead).ToArray();
                var boss = enemies.FirstOrDefault(e=>e.boss);
                if(!boss && EditorApplication.timeSinceStartup-since<15)return;
                Check(boss && boss.GetComponent<Monster>().Health<900 && enemies.Length==11,"读档恢复首领余血且不复活已击败敌人");
                foreach(var unit in enemies)unit.GetComponent<Monster>().TakeDamage(10000);
                typeof(FortressSiege).GetField("timer",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(siege,20f);
                Next(71);
            }
            else if(stage==71)
            {
                Check(d.siegeBossHealth==0,"首领击败状态已记录");
                siege.HitShield(siege.Shield-siege.ShieldCapacity*.65f);
                foreach(var e in UnityEngine.Object.FindObjectsOfType<SiegeEnemy>())UnityEngine.Object.Destroy(e.gameObject);
                int coins=d.coins;siege.Win();Check(d.fortressOutcome==2&&d.coins==coins+600&&d.siegeRating==3,"65%护罩获得A评级与600信用点");siege.Win();Check(d.coins==coins+600,"守城奖励不可重复领取");Check(CampaignRoute.CanTravel(CampaignRoute.City,CampaignRoute.Station,out _),"15级守住堡垒提前开放W3");
                var transit=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>().Single(p=>p.destination==CampaignRoute.Station);
                transit.Interact();
                Next(72);
            }
            else if(stage==72)
            {
                Check(SceneManager.GetActiveScene().name==CampaignRoute.Station,"守城路线从中央交通门进入W3");
                d.fortressOutcome=1;
                SceneManager.LoadScene(CampaignRoute.City);
                Next(73);
            }
            else if(stage==73)
            {
                var fort=GameObject.Find("RealisticFortress_Core");Check(fort!=null,"失守前堡垒可见");d.fortressOutcome=1;siege.HitShield(100000);Check(d.fortressOutcome==3&&d.wanderer,"护罩归零触发失守与流浪者身份");Check(fort && !fort.activeInHierarchy,"失守隐藏毁坏堡垒");Check(Vector3.Distance(player.transform.position,MedusaHorror.Gameplay.VillageTrail.Safe)<1,"失守撤离村庄");d.level=25;Check(!CampaignRoute.CanTravel(CampaignRoute.City,CampaignRoute.Station,out _),"失守后即使25级也不能绕过重建去W3");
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
                Check(Vector3.Distance(player.transform.position,MedusaHorror.Gameplay.VillageTrail.Safe)<8,"失守读档回村庄而非空堡垒");Check(GameObject.Find("村庄重建传送门")!=null,"重建后显示资源传送门");
                UnityEngine.Object.FindObjectsOfType<FortressRecoveryPoint>().Single(p=>p.piece<0).Interact();
                Next(74);
            }
            else if(stage==74)
            {
                Check(SceneManager.GetActiveScene().name==CampaignRoute.Station,"重建路线从村庄传送门进入W3");
                if(Environment.GetCommandLineArgs().Contains("-wallOnly")){Finish();return;} d.fortressOutcome=0;d.wanderer=false;SceneManager.LoadScene(CampaignRoute.Trial);Next(5);
            }
            else if(stage==5)
            {
                if(TrialAwakening.Playing || CheckpointSystem.Restoring)return;
                InputReader.blocked=false;
                var route=IsolationRoute.Active;
                Check(route && route.hero==player,"当前 W1 使用隔离区路线");
                var door=FireStairDoor();
                var approach=StairApproach(door);
                player.enabled=false;
                door.Interact();
                Check(!door.Open && door.barrier.enabled,"未刷卡时消防门保持锁闭");
                Walk(player,approach,door.transform.forward,2.6f);
                Check(Vector3.Dot(player.transform.position-door.transform.position,door.transform.forward)<0,"实体消防门挡住未获权限的玩家");

                // 上一阶段的测试存档不携带 W1 线索，直接恢复刷卡后的权限。
                route.RestoreAccess(1);
                door.Interact();
                Next(50);
            }
            else if(stage==50)
            {
                var door=FireStairDoor();
                if(door.barrier.enabled && EditorApplication.timeSinceStartup-since<6)return;
                Check(door.Open && !door.barrier.enabled,"获准后消防门完全开启");
                var upper=StairApproach(door);
                var direction=door.transform.forward;
                // 下行距离覆盖门、斜坡和地下平台。返程从实测落点连续走回。
                Walk(player,upper,direction,9.4f);
                var lower=player.transform.position;
                Check(IsolationRoute.Active.Zone==1 && upper.y-lower.y>2.4f &&
                    Vector3.Dot(lower-upper,direction)>9.0f,"角色控制器下消防楼梯进入供电站 "+lower);
                Walk(player,lower,-direction,9.4f,false);
                Check(IsolationRoute.Active.Zone==0 && Vector3.Distance(player.transform.position,upper)<.35f,
                    "角色控制器原路上楼回到检查室 "+player.transform.position);
                var motion=IsolationRoute.Active.boss.GetComponentInChildren<SpecimenMotion>();
                Check(motion && motion.actor && motion.actor.runtimeAnimatorController,"隔离区守望者已接入资源动画控制器");
                float hunger=d.hunger, thirst=d.thirst;
                PlayerSurvival.Instance.AdvanceNeeds(60);
                Check(d.hunger==hunger && d.thirst==thirst,"虚拟医院不消耗现实饱食和饮水");
                PlayerSurvival.Instance.Damage(1000);Check(GameFlow.Instance.State==RunState.Failed,"生命归零打开死亡菜单");CheckpointSystem.RequestRestart();Check(d.health>0,"重新开始恢复生命避免死亡循环");Finish();
            }
        }
        catch(Exception e){failed=true;report.AppendLine("失败：阶段 "+stage+" "+e);Finish();}
    }
    static void MovePlayer(ThirdPersonController player, Vector3 position)
    {
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.position = position;
        controller.enabled = true;
        Physics.SyncTransforms();
    }

    static FacilityDoor FireStairDoor()=>UnityEngine.Object.FindObjectsOfType<FacilityDoor>().Single(door=>door.clearance==1);

    static Vector3 StairApproach(FacilityDoor door)
    {
        var position=door.transform.position-door.transform.forward*1.2f;
        if(!Physics.Raycast(position,Vector3.down,out var floor,2f,~0,QueryTriggerInteraction.Ignore))
            throw new Exception("消防门前缺少地面 "+position);
        return floor.point+Vector3.up*.05f;
    }

    static void Walk(ThirdPersonController player,Vector3 start,Vector3 direction,float length,bool placeAtStart=true)
    {
        var cc=player.GetComponent<CharacterController>();
        if(placeAtStart)
        {
            cc.enabled=false;player.transform.position=start;cc.enabled=true;
            Physics.SyncTransforms();
        }
        float vy=-2;
        const float dt=1f/60;
        for(int i=0;i<Mathf.RoundToInt(length/.05f);i++)
        {
            if(cc.isGrounded)vy=player.groundStickVelocity;
            vy+=player.gravity*dt;
            cc.Move(direction*.05f+Vector3.up*vy*dt);
        }
        Debug.Log("PLAYWALK "+start+" to "+player.transform.position);
    }
    static void Finish(){File.WriteAllText(Work+"/result.txt",report+"\n通过项："+passes);EditorApplication.isPlaying=false;}
}
