using System;
using System.IO;
using System.Linq;
using System.Text;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;
using MedusaHorror.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MedusaHorror.EditorTools
{
    [InitializeOnLoad] public static class W4ExperienceValidation
    {
        const string Key="Medusa.W4Experience",Work=W4ExperienceSetup.Work;
        static readonly StringBuilder Report=new StringBuilder();
        static int _stage,_checks,_errors,_warnings,_money,_hits;
        static double _since;static Monster _target;static Vector3 _pausedPosition;
        static W4ExperienceValidation()
        {
            EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;
            Application.logMessageReceived+=(m,s,t)=>{if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;
                if(t==LogType.Error||t==LogType.Exception){_errors++;Report.AppendLine("ERROR "+m);}if(t==LogType.Warning){_warnings++;Report.AppendLine("WARNING "+m);}};
        }
        public static void Start()
        {
            if(EditorApplication.isPlaying||SceneManager.GetActiveScene().isDirty)throw new Exception("先保存并停止播放");
            Directory.CreateDirectory(Work+"/SaveBackup");var files=Directory.GetFiles(Application.persistentDataPath);File.WriteAllLines(Work+"/save-files.txt",files.Select(Path.GetFileName));
            foreach(var f in files)File.Copy(f,Work+"/SaveBackup/"+Path.GetFileName(f),true);
            SessionState.SetString(Key+".scene",SceneManager.GetActiveScene().path);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
        }
        static void State(PlayModeStateChange s)
        {
            if(!SessionState.GetBool(Key,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode)
            {
                Report.Clear();_checks=_errors=_warnings=0;SaveSystem.StartNewGame(SaveSystem.CurrentSlot);
                SaveSystem.Data.level=20;SaveSystem.Data.coins=500;SaveSystem.Data.hospitalTrainingPassed=true;SaveSystem.Data.captainBriefingDone=true;SaveSystem.Save();
                SceneManager.LoadScene("W4_NeonStreet");Next(0);
            }
            if(s==PlayModeStateChange.EnteredEditMode)
            {
                try
                {
                    var names=File.ReadAllLines(Work+"/save-files.txt");foreach(var f in Directory.GetFiles(Application.persistentDataPath))if(!names.Contains(Path.GetFileName(f)))File.Delete(f);
                    foreach(var n in names){string a=Work+"/SaveBackup/"+n,b=Path.Combine(Application.persistentDataPath,n);File.Copy(a,b,true);if(!File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b)))throw new Exception("存档恢复不一致");}
                    File.AppendAllText(Work+"/result.txt","\n用户原存档与检查点逐文件恢复一致。\n");var original=SessionState.GetString(Key+".scene","");if(!string.IsNullOrEmpty(original))EditorSceneManager.OpenScene(original);
                }finally{SessionState.SetBool(Key,false);if(Application.isBatchMode)EditorApplication.Exit(File.ReadAllText(Work+"/result.txt").Contains("错误=0")?0:1);}
            }
        }
        static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindObjectOfType<T>();
        static NeonExperience Owner=>Find<NeonExperience>();
        static NeonMissionPoint Point(int id)=>Owner.Points.First(p=>p.id==id);
        static void Next(int stage){_stage=stage;_since=EditorApplication.timeSinceStartup;File.WriteAllText(Work+"/progress.txt","stage="+stage+" checks="+_checks);}
        static void Check(bool pass,string label){if(!pass)throw new Exception(label);_checks++;Report.AppendLine("PASS "+label);}
        static void Warp(Vector3 p,float yaw=0)
        {
            var player=Find<ThirdPersonController>();var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=p;player.SetYaw(yaw);player.ResetVerticalMotion();cc.enabled=true;Physics.SyncTransforms();
        }
        static void FacePoint(int id)
        {
            var target=Point(id).transform.position;var pos=target+new Vector3(1,0,-1.5f);
            if(NeonExperience.FindFloor(pos,out var floor))pos=floor+Vector3.up*.12f;
            var direction=target-pos;Warp(pos,Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg);
            InputReader.debugOverrideEnabled=true;
        }
        static void PressE(){InputReader.debugInteractPulse=true;}
        static void Advance(){for(int i=0;i<20&&DialogueSystem.IsOpen;i++)DialogueSystem.Ensure().DebugAdvance();}
        static void Shot(string name){ScreenCapture.CaptureScreenshot(Work+"/"+name+".png");}
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            try
            {
                double elapsed=EditorApplication.timeSinceStartup-_since;
                if(elapsed>70)throw new TimeoutException("W4阶段"+_stage);
                if(_stage==0&&elapsed>12&&Owner!=null&&Owner.Points.Count==6)
                {
                    Check(!SaveSystem.Data.neonContractAccepted&&LevelObjective.Active==null,"W4默认自由探索，不强制接取或完成任务");
                    Check(CampaignRoute.CanTravel("W4_NeonStreet",CampaignRoute.Station,out var reason),"未接支线也能撤离至中转站");
                    Check(!CampaignRoute.CanTravel("W4_NeonStreet",CampaignRoute.City,out reason),"旧直达堡垒路线不能绕过列车购票");
                    Check(Find<ExitPortal>().nextSceneOverride==CampaignRoute.Station,"出口保持返回交通线");
                    Report.AppendLine("初始状态 time="+Time.time+" inputBlocked="+InputReader.blocked+" flow="+GameFlow.Instance.State+" player="+Find<ThirdPersonController>().transform.position);
                    Check(UnityEngine.Object.FindObjectsOfType<Monster>().Length>0,"不接任务也有自由探索污染体");
                    var player=Find<ThirdPersonController>();NavMesh.SamplePosition(player.transform.position,out var start,3,NavMesh.AllAreas);
                    foreach(var point in Owner.Points)
                    {
                        var floor=point.transform.position;
                        Check(Physics.Raycast(floor+Vector3.up*.15f,Vector3.down,1,~0,QueryTriggerInteraction.Ignore),"点位有地面："+point.label);
                        Check(NavMesh.SamplePosition(floor,out var end,2,NavMesh.AllAreas),"点位有导航："+point.label);
                        var path=new NavMeshPath();Check(NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"出生点可达："+point.label);
                    }
                    Point(1).Interact();Check(SaveSystem.Data.neonRelayMask==0,"未接可选委托不会误推进调查");
                    FacePoint(0);Next(1);
                }
                else if(_stage==1&&elapsed>.3){PressE();Next(2);}
                else if(_stage==2&&elapsed>.4)
                {
                    Check(NeonContractPanel.IsOpen&&InputReader.blocked&&Cursor.visible,"真实E键打开可用鼠标的可选委托面板");Shot("contract-panel");
                    Find<NeonContractPanel>().SaveOnly();Check(!SaveSystem.Data.neonContractAccepted&&CheckpointSystem.HasCheckpoint,"仅保存不会接取支线");
                    Check(!InputReader.blocked,"关闭联络台恢复游戏输入");Point(0).Interact();Next(3);
                }
                else if(_stage==3&&elapsed>.2)
                {
                    Find<NeonContractPanel>().GetComponentsInChildren<Button>().First(b=>b.GetComponentInChildren<Text>().text.StartsWith("接取")).onClick.Invoke();
                    Check(DialogueSystem.IsOpen,"点击接取按钮播放委托说明");Advance();Check(SaveSystem.Data.neonContractAccepted,"说明结束接取可选支线");
                    Point(3).Interact();Point(3).Interact();Check(Wallet.Coins==700&&SaveSystem.Data.neonEmergencySupplyTaken,"应急补给只发200一次");
                    FacePoint(1);Next(4);
                }
                else if(_stage==4&&elapsed>.3){PressE();Next(5);}
                else if(_stage==5&&elapsed>.3)
                {
                    Check(SaveSystem.Data.neonRelayMask==1,"真实E键读取西侧供电记录");Point(1).Interact();Check(SaveSystem.Data.neonRelayMask==1,"重复调查不增加进度");
                    Check(CampaignRoute.CanTravel("W4_NeonStreet",CampaignRoute.Station,out var reason),"支线进行中仍可离开");
                    CheckpointSystem.Load();Next(6);
                }
                else if(_stage==6&&!SceneLoader.IsLoading&&elapsed>4&&Owner!=null&&Owner.Points.Count==6)
                {
                    Check(SaveSystem.Data.neonRelayMask==1&&Wallet.Coins==700,"调查检查点恢复支线和补给金额");
                    Point(3).Interact();Check(Wallet.Coins==700,"读档后不重复领取应急补给");FacePoint(2);Next(7);
                }
                else if(_stage==7&&elapsed>.3){PressE();Next(8);}
                else if(_stage==8&&elapsed>.5)
                {
                    Check(NeonExperience.RelaysDone&&Owner.Guards.Count==3,"两处记录读完生成三只支线污染体");
                    var renderer=Owner.Guards[0].GetComponentsInChildren<Renderer>().First(r=>r.name=="Torso");var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
                    Check(block.GetColor("_Color").r<.8f,"污染体保留石质暗色而非全白材质");
                    _target=Owner.Guards[0];_pausedPosition=_target.transform.position;GameFlow.Ensure().Pause();Next(9);
                }
                else if(_stage==9&&elapsed>.6)
                {
                    Check(Vector3.Distance(_target.transform.position,_pausedPosition)<.15f,"暂停时污染体停止移动");GameFlow.Ensure().Resume();
                    Warp(_target.transform.position+Vector3.back*1.4f);Shot("combat");_hits=Find<MeleeWeapon>().TotalHits;InputReader.debugOverrideEnabled=true;InputReader.debugFire=true;InputReader.debugFireHeld=true;Next(10);
                }
                else if(_stage==10&&elapsed>1.5)
                {
                    Check(Find<MeleeWeapon>().TotalHits>_hits,"实际左键输入路径可用剑命中支线污染体");InputReader.debugFire=false;InputReader.debugFireHeld=false;
                    if(_target!=null)_target.TakeDamage(10000);Next(11);
                }
                else if(_stage==11&&elapsed>.3)
                {
                    Check(SaveSystem.Data.neonGuardMask!=0,"击败污染体写入支线进度");
                    Warp(new Vector3(-20,1.1f,-62));CheckpointSystem.Capture("支线战斗中断");
                    GameFlow.Ensure().Fail("W4验收死亡","测试支线战斗读档");Next(12);
                }
                else if(_stage==12&&elapsed>.3){GameFlow.Ensure().LoadCheckpoint();Next(13);}
                else if(_stage==13&&!SceneLoader.IsLoading&&elapsed>4&&Owner!=null&&Owner.Points.Count==6)
                {
                    Check(SaveSystem.Data.neonGuardMask!=0&&Owner.Guards.Count<3,"死亡读档保留击败进度，不重刷已击败目标");
                    foreach(var guard in Owner.Guards.ToArray())if(guard!=null)guard.TakeDamage(10000);Next(14);
                }
                else if(_stage==14&&elapsed>.4)
                {
                    Check(NeonExperience.ReadyToClaim,"剩余污染体清除后可交付");
                    _money=Wallet.Coins;Owner.Interact(0,true);Advance();
                    Check(SaveSystem.Data.neonContractClaimed&&Wallet.Coins==_money+600,"可选支线交付只发600信用点");
                    _money=Wallet.Coins;Owner.Interact(0,true);Advance();Check(Wallet.Coins==_money,"重复交付不重复发奖励");
                    SaveSystem.Data.health=50;Point(4).Interact();Point(4).Interact();Check(Wallet.Coins==_money+150&&SaveSystem.Data.health==85,"危险区补给恢复生命且不能重复领取");
                    Shot("exploration");Point(0).Interact();Find<NeonContractPanel>().SaveOnly();CheckpointSystem.Load();Next(15);
                }
                else if(_stage==15&&!SceneLoader.IsLoading&&elapsed>4&&Owner!=null&&Owner.Points.Count==6)
                {
                    Check(SaveSystem.Data.neonContractClaimed&&Owner.Guards.Count==0,"完成后的读档不重刷支线或重发奖励");
                    _money=Wallet.Coins;Point(4).Interact();Check(Wallet.Coins==_money,"已搜集补给跨读档保持用尽");
                    Check(!SaveSystem.IsCleared("W4_NeonStreet"),"可选支线不冒充强制主线通关");
                    var weapon=UnityEngine.Object.FindObjectsOfType<ShopPoint>().First(p=>p.kind==ShopPoint.ShopKind.Weapon);weapon.Interact();Shot("shop");Next(16);
                }
                else if(_stage==16&&elapsed>.4)
                {
                    var shop=UnityEngine.Object.FindObjectsOfType<ShopPoint>().First(p=>p.IsOpen);Check(Cursor.visible&&InputReader.blocked,"商店显示鼠标并锁定游戏输入");
                    var button=shop.GetComponentsInChildren<Button>().First(b=>b.GetComponentInChildren<Text>().text.Contains("刃口强化 I"));
                    _money=Wallet.Coins;button.onClick.Invoke();Check(Wallet.Coins==_money-Pricing.Apply(400),"鼠标购买按钮实际扣款并强化");
                    Check(!shop.Buy(0),"商店不重复购买已装备商品");shop.Close();Check(!InputReader.blocked,"离开商店恢复输入");
                    SceneLoader.Load(CampaignRoute.Station);Next(17);
                }
                else if(_stage==17&&SceneManager.GetActiveScene().name==CampaignRoute.Station&&!SceneLoader.IsLoading&&elapsed>4)
                {
                    Check(SaveSystem.Data.neonContractClaimed,"撤离中转站保留自由探索与支线进度");
                    SaveSystem.Data.coins=500;var board=Find<TrainBoardPoint>();TrainDestinationPanel.Open(board.stationReturn,200);Find<TrainDestinationPanel>().Select(CampaignRoute.City);
                    Check(Wallet.Coins==300&&TransitJourney.HasTicket&&Find<TrainRide>().Riding,"自由探索撤离后付200车费返回堡垒");Next(18);
                }
                else if(_stage==18&&SceneManager.GetActiveScene().name==CampaignRoute.City&&!SceneLoader.IsLoading&&elapsed>3)
                {Check(Wallet.Coins==300&&!TransitJourney.HasTicket,"实际抵达堡垒不重复扣费");Finish();}
            }
            catch(Exception e){_errors++;Report.AppendLine("FAIL "+e);Finish();}
        }
        static void Finish()
        {
            InputReader.debugFire=InputReader.debugFireHeld=InputReader.debugOverrideEnabled=false;
            File.WriteAllText(Work+"/result.txt",Report+"\n通过="+_checks+" 错误="+_errors+" 警告="+_warnings);EditorApplication.isPlaying=false;
        }
    }
}
