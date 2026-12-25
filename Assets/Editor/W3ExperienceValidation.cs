using System;
using Role=MedusaHorror.Gameplay.StationNpcDialogue.Role;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using UnityEngine.UI;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;

namespace MedusaHorror.EditorTools
{
    [InitializeOnLoad] public static class W3ExperienceValidation
    {
        const string Key="Medusa.W3Experience",Work=W3ExperienceSetup.Work;
        static readonly StringBuilder Report=new StringBuilder();
        static int _stage,_checks,_errors,_warnings,_balance;
        static double _since;static float _time;static Vector3 _platform;
        static W3ExperienceValidation()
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
                Report.Clear();_checks=_errors=_warnings=0;SaveSystem.BeginDemo(SaveSystem.CreateNewData());
                SaveSystem.Data.level=20;SaveSystem.Data.coins=500;SaveSystem.Data.hospitalTrainingPassed=true;SaveSystem.Data.captainBriefingDone=true;SaveSystem.Save();
                SceneManager.LoadScene(CampaignRoute.Station);Next(0);
            }
            if(s==PlayModeStateChange.EnteredEditMode)
            {
                try
                {
                    var names=File.ReadAllLines(Work+"/save-files.txt");foreach(var f in Directory.GetFiles(Application.persistentDataPath))if(!names.Contains(Path.GetFileName(f)))throw new Exception("验收未预期的新文件 "+f);
                    foreach(var n in names){string a=Work+"/SaveBackup/"+n,b=Path.Combine(Application.persistentDataPath,n);if(!File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b)))throw new Exception("存档恢复不一致");}
                    File.AppendAllText(Work+"/result.txt","\n正式存档与检查点逐文件核对一致。\n");EditorSceneManager.OpenScene(SessionState.GetString(Key+".scene","Assets/Scenes/W1_Hospital.unity"));
                }finally{SessionState.SetBool(Key,false);if(Application.isBatchMode)EditorApplication.Exit(File.ReadAllText(Work+"/result.txt").Contains("错误=0")?0:1);}
            }
        }
        static void Next(int stage){Debug.Log("W3 stage "+stage);_stage=stage;_since=EditorApplication.timeSinceStartup;}
        static void Check(bool pass,string name){if(!pass)throw new Exception(name);_checks++;Report.AppendLine("PASS "+name);}
        static T Find<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindObjectOfType<T>();
        static void Warp(Vector3 p,float yaw=0)
        {
            var player=Find<ThirdPersonController>();var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=p;player.SetYaw(yaw);player.ResetVerticalMotion();cc.enabled=true;
        }
        static void View(string name,Vector3 eye,Vector3 to)
        {
            var c=new GameObject("Review").AddComponent<Camera>();
            c.transform.position=eye;c.transform.LookAt(to);c.nearClipPlane=.06f;
            c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=Camera.main.backgroundColor;
            var rt=RenderTexture.GetTemporary(1280,720,24);var old=RenderTexture.active;
            c.targetTexture=rt;c.Render();RenderTexture.active=rt;
            var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
            File.WriteAllBytes(Work+"/"+name+".png",tex.EncodeToPNG());
            c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.Destroy(tex);UnityEngine.Object.Destroy(c.gameObject);
        }
        static void Shot(string name){ScreenCapture.CaptureScreenshot(Work+"/"+name+".png");}
        static void PressF(Component target,Vector3 point)
        {
            var direction=target.transform.position-point;
            Warp(point,Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg);
            Physics.SyncTransforms();
            InputReader.debugOverrideEnabled=true;InputReader.debugInteractPulse=true;
        }
        static void Open()
        {
            InputReader.blocked=false;TrainDestinationPanel.Open(_platform,200);
        }
        static bool confirmingOffer;
        static Vector3 patrolStart;
        static readonly (Role role,float x,float z)[] Steps={
            (Role.Resident,-5.2f,-15.4f),(Role.Luggage,-5.55f,-.8f),(Role.Resident,-5.2f,-15.4f),
            (Role.Guard,-3.25f,-14),(Role.Missing,14.8f,-5),(Role.Guard,-3.25f,-14),
            (Role.Mechanic,12.6f,-8),(Role.Log,14.6f,-18.8f),(Role.Mechanic,12.6f,-8),
            (Role.Mechanic,12.6f,-8),(Role.Visitor,14.6f,-13),(Role.Patrol,12.65f,0),(Role.Commuter,-3.2f,0)
        };
        static StationNpcDialogue Actor(Role role)=>UnityEngine.Object.FindObjectsOfType<StationNpcDialogue>().Single(a=>a.role==role);
        static SubwayEncounter Side(bool west)=>UnityEngine.Object.FindObjectsOfType<SubwayEncounter>().Single(a=>(a.transform.position.x<0)==west);
        static void Life(double elapsed)
        {
            if(elapsed<.45)return;
            int i=(_stage-300)/2;
            if(i<Steps.Length)
            {
                var (role,x,z)=Steps[i];var a=Actor(role);
                if(_stage%2==0){
                    if(i==0&&!confirmingOffer)patrolStart=Actor(Role.Patrol).transform.position;
                    PressF(a,new Vector3(x,.21f,z==0?a.transform.position.z:z));Next(_stage+1);return;
                }
                InputReader.debugOverrideEnabled=false;
                if(confirmingOffer){
                    confirmingOffer=false;
                    Check(QuestSystem.Accepted(StationQuestCatalog.Jobs[i/3].id),"再次按 F 自愿接取 "+a.speaker);
                    Next(_stage+1);return;
                }
                var dlg=DialogueSystem.Ensure();
                if(i==0)Check(dlg.CurrentLine.Contains("旧村"),"重建后许婶从旧村抵达");
                Check(DialogueSystem.IsOpen&&dlg.Speaker==a.speaker,"F "+a.speaker+" / "+dlg.Speaker);
                for(int j=0;j<30&&DialogueSystem.IsOpen;j++)dlg.DebugAdvance();
                if(i<9){
                    string id=StationQuestCatalog.Jobs[i/3].id;
                    if(i%3==0){
                        Check(!QuestSystem.Accepted(id)&&a.Hint.Contains("接取"),"听完可直接离开 "+id);
                        confirmingOffer=true;Next(_stage-1);return;
                    }
                    Check(i%3==0?QuestSystem.Accepted(id):i%3==1?QuestSystem.Ready(id):QuestSystem.Claimed(id),"委托进度 "+id+" "+i%3);
                }
                if(i==9)Check(Wallet.Coins==740,"三项委托共240，重复交谈无重复奖励，余额 "+Wallet.Coins);
                if(i==11)Check(Vector3.Distance(a.transform.position,patrolStart)>.2f,"巡逻员有实际位移");
                Next(_stage+1);return;
            }
            if(i<Steps.Length+2){
                bool west=i==Steps.Length;var e=Side(west);
                if(_stage%2==0)PressF(e,new Vector3(west?-3.25f:12.6f,.21f,e.transform.position.z));
                else{InputReader.debugOverrideEnabled=false;Check(e.IsOpen,e.encounterName+" F 开启");e.Close();Check(!InputReader.blocked,"关闭恢复控制");}
                Next(_stage+1);return;
            }
            SaveSystem.Data.coins=500;SaveSystem.Data.level=20;SaveSystem.Data.fortressOutcome=2;
            PressF(Find<SurvivalMerchant>(),new Vector3(-3.1f,.15f,-7.6f));Next(200);
        }
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            try
            {
                double elapsed=EditorApplication.timeSinceStartup-_since;string scene=SceneManager.GetActiveScene().name;
                if(elapsed>90)throw new TimeoutException("阶段"+_stage);
                if(_stage>=300){Life(elapsed);return;}
                if(_stage==0&&elapsed>5&&(Find<StationBriefingPoint>()!=null||elapsed>25))
                {
                    var board=Find<TrainBoardPoint>();Check(board!=null,"W3存在登车交互点");_platform=board.stationReturn;
                    Report.AppendLine("站台返回点 "+_platform+" 登车点 "+board.transform.position);
                    Check(Find<StationBriefingPoint>()!=null,"站台调度终端已生成");
                    Check(Resources.Load<GameObject>("Transit/DispatchTerminal")!=null&&Resources.Load<GameObject>("Transit/RelayTerminal")!=null,"使用现有地铁素材生成站台/车载终端");
                    Check(Physics.RaycastAll(_platform+Vector3.up*2,Vector3.down,5,~0,QueryTriggerInteraction.Ignore).Any(h=>!h.transform.IsChildOf(Find<ThirdPersonController>().transform)&&h.normal.y>.6f),"站台返回点有物理地面");
                    var dispatch=Find<StationBriefingPoint>();
                    Check(dispatch.GetComponent<Collider>() && dispatch.GetComponentInChildren<Animator>().isHuman,"调度员有交互体和人形骨骼");
                    Check(Find<StationReturnPoint>() && !RenderSettings.skybox,"返程机存在且星空已移除");
                    SaveSystem.Data.fortressOutcome=4;
                    Check(StationExperience.Arrival.Contains("旧村"),"重建入站提示");
                    SaveSystem.Data.fortressOutcome=2;
                    Check(StationExperience.Arrival.Contains("守住"),"守城入站提示");
                    foreach(var animator in GameObject.Find("StationServices").GetComponentsInChildren<Animator>())
                        Debug.Log("PLAYBONE "+animator.name+" "+animator.GetBoneTransform(HumanBodyBones.LeftFoot).position+" "+animator.GetBoneTransform(HumanBodyBones.Head).position);
                    View("Station",new Vector3(-5.1f,1.52f,-9.15f),new Vector3(-3.95f,1,-6.8f));
                    View("Return",new Vector3(-4.9f,1.5f,-10.7f),Find<StationReturnPoint>().transform.position+Vector3.up*.8f);
                    View("WestLife",new Vector3(-3.8f,1.6f,-12),new Vector3(-6.5f,1,-15.4f));
                    View("EastLife",new Vector3(14.5f,1.6f,-16),new Vector3(12.5f,1.7f,-6));
                    View("Info",new Vector3(-4.9f,1.6f,-13),new Vector3(-4,2.6f,-21));
                    PressF(Actor(Role.Resident),new Vector3(-5.2f,.21f,-15.4f));Next(290);
                }
                else if(_stage==290&&elapsed>.45){
                    InputReader.debugOverrideEnabled=false;
                    Check(DialogueSystem.IsOpen&&DialogueSystem.Ensure().CurrentLine.Contains("护罩"),"守城后许婶来接药");
                    for(int n=0;n<30&&DialogueSystem.IsOpen;n++)DialogueSystem.Ensure().DebugAdvance();
                    Check(StationQuestCatalog.Jobs.All(j=>!QuestSystem.Accepted(j.id)&&QuestSystem.CanAccept(j.id)),"无前置，听完许婶对白不会接单");
                    Check(!UnityEngine.Object.FindObjectsOfType<StationNpcDialogue>().Any(a=>a.Tracked),"未接支线无任务点");
                    Open();Find<TrainDestinationPanel>().Select("W4_NeonStreet");
                    Check(TransitJourney.HasTicket&&Wallet.Coins==300&&Find<TrainRide>().Riding,"跳过调度和所有委托直接乘车");
                    SaveSystem.BeginDemo(SaveSystem.CreateNewData());SaveSystem.Data.level=20;SceneManager.LoadScene(CampaignRoute.Station);Next(291);
                }
                else if(_stage==291&&elapsed>4&&Find<StationBriefingPoint>()!=null){
                    SaveSystem.BeginDemo(SaveSystem.CreateNewData());
                    SaveSystem.Data.level=20;SaveSystem.Data.coins=500;SaveSystem.Data.hospitalTrainingPassed=true;
                    SaveSystem.Data.captainBriefingDone=true;SaveSystem.Data.fortressOutcome=4;
                    Next(300);
                }
                else if(_stage==200&&elapsed>.35)
                {
                    InputReader.debugOverrideEnabled=false;
                    var shop=Find<MedusaHorror.UI.SurvivalShop>();
                    Check(shop&&shop.Buy("supply_water","净水",20)&&Wallet.Coins==480,"站台购买饮水");
                    shop.Close();SaveSystem.Data.coins=500;
                    Next(201);
                }
                else if(_stage==201&&elapsed>.5)
                {
                    PressF(Find<StationBriefingPoint>(),new Vector3(-4.95f,.15f,-8.3f));Next(203);
                }
                else if(_stage==203&&elapsed>.4)
                {
                    InputReader.debugOverrideEnabled=false;
                    var board=Find<TrainBoardPoint>();
                    Check(DialogueSystem.IsOpen,"模拟 F 与调度员交谈");
                    for(int n=0;n<30&&DialogueSystem.IsOpen;n++)DialogueSystem.Ensure().DebugAdvance();
                    Check(SaveSystem.Data.stationBriefingRead,"线路说明持久化");
                    Check(CheckpointSystem.HasCheckpoint,"站台可保存检查点");
                    if(NavMesh.SamplePosition(Find<ThirdPersonController>().transform.position,out var start,3,NavMesh.AllAreas)&&NavMesh.SamplePosition(board.transform.position,out var end,3,NavMesh.AllAreas))
                    {var path=new NavMeshPath();Check(NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"出生区到登车点导航连通");}
                    SaveSystem.Data.fortressOutcome=0;
                    Warp(_platform);Open();Shot("destinations");Next(1);
                }
                else if(_stage==1&&elapsed>.3)
                {
                    var panel=Find<TrainDestinationPanel>();Check(panel!=null&&InputReader.blocked&&Cursor.visible,"购票界面有鼠标并屏蔽游戏输入");
                    SaveSystem.Data.coins=199;panel.Select("W4_NeonStreet");Check(Wallet.Coins==199&&!TransitJourney.HasTicket,"余额不足不扣款不生成票");
                    panel.Select("invalid");Check(!TransitJourney.HasTicket,"无效目的地被拒绝");
                    SaveSystem.Data.level=19;SaveSystem.Data.coins=500;panel.Select("W4_NeonStreet");Check(!TransitJourney.HasTicket,"低于20级无法绕过远行限制");SaveSystem.Data.level=20;
                    panel.Close();Check(!InputReader.blocked,"取消选站恢复输入");Open();Next(2);
                }
                else if(_stage==2&&elapsed>.2)
                {
                    var panel=Find<TrainDestinationPanel>();panel.Select("W4_NeonStreet");panel.Select("W4_NeonStreet");
                    Check(Wallet.Coins==300&&TransitJourney.HasTicket,"重复点击只扣一次200票款");
                    Check(Find<TrainRide>().Riding&&!InputReader.blocked,"购票成功实际进入车厢并恢复控制");
                    _time=Find<TrainRide>().JourneyTime;GameFlow.Ensure().Pause();Next(3);
                }
                else if(_stage==3&&elapsed>.5)
                {
                    Check(Mathf.Abs(Find<TrainRide>().JourneyTime-_time)<.05f,"暂停不推进列车行程");GameFlow.Ensure().Resume();var eye=Find<TrainRide>().transform.position+new Vector3(.65f,1.62f,1.4f);View("Window",eye,eye+new Vector3(3,-.35f,2.8f));
                    var aisle=Find<TrainRide>().transform.position+new Vector3(0,1.62f,-1.7f);
                    View("RelayCabinet",aisle+new Vector3(-.5f,0,3.65f),Find<TrainRelayPoint>().transform.position+Vector3.up*.65f);View("Passenger",aisle,aisle+new Vector3(.1f,-.12f,1));
                    var blockers=Physics.CapsuleCastAll(aisle+Vector3.forward-Vector3.up*1.23f,aisle+Vector3.forward-Vector3.up*.22f,.34f,Vector3.forward,13.7f,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(Find<ThirdPersonController>().transform)).ToArray();
                    foreach(var block in blockers)Debug.Log("BLOCK "+block.collider.name+" "+block.point+" "+block.collider.bounds);
                    Check(blockers.Length==0,"车厢中央可到车头");
                    Next(4);
                }
                else if(_stage==4&&Find<TrainRide>().RelayFault)
                {
                    var relay=Find<TrainRelayPoint>();
                    Warp(new Vector3(relay.transform.position.x-.9f,.15f,relay.transform.position.z-.7f),50);
                    Shot("relay-fault");_time=Find<TrainRide>().JourneyTime;Next(5);
                }
                else if(_stage==5&&elapsed>.5)
                {
                    var train=Find<TrainRide>();Check(Mathf.Abs(train.JourneyTime-_time)<.05f,"异常停车冻结行程，不自动到站");
                    var relay=Find<TrainRelayPoint>();Check(relay!=null&&relay.CanInteract,"车载配电终端在故障时可互动");
                    InputReader.debugOverrideEnabled=true;InputReader.debugInteractPulse=true;Next(51);
                }
                else if(_stage==51&&elapsed>.2)
                {
                    var relay=Find<TrainRelayPoint>();relay.Interact();
                    Check(SaveSystem.Data.trainRelayInspected&&!SaveSystem.Data.trainRelayRestored,"模拟F键路径可检查终端，同帧追加不跳过复位");
                    InputReader.debugOverrideEnabled=false;
                    Check(CheckpointSystem.Capture("故障处理中"),"车上可保存安全检查点");GameFlow.Ensure().LoadCheckpoint();Next(6);
                }
                else if(_stage==6&&!SceneLoader.IsLoading&&elapsed>4)
                {
                    Check(scene==CampaignRoute.Station&&!CheckpointSystem.Restoring,"读档返回W3站台");
                    Check(Vector3.Distance(Find<ThirdPersonController>().transform.position,_platform)<1,"读档不落在未生成车厢的空中");
                    Check(Wallet.Coins==300&&TransitJourney.HasTicket&&SaveSystem.Data.trainRelayInspected,"票款与检查进度恢复");
                    Open();Next(7);
                }
                else if(_stage==7&&elapsed>.2)
                {
                    Find<TrainDestinationPanel>().Resume();Check(Wallet.Coins==300&&Find<TrainRide>().Riding,"凭票继续不重新扣费");Next(8);
                }
                else if(_stage==8&&Find<TrainRide>().RelayFault)
                {
                    var relay=Find<TrainRelayPoint>();relay.Interact();Check(SaveSystem.Data.trainRelayRestored&&!Find<TrainRide>().RelayFault,"已检查后可复位恢复运行");
                    Shot("relay-restored");Check(CheckpointSystem.Capture("修复完成"),"修复后车上检查点保存");GameFlow.Ensure().Fail("列车验收死亡","读档恢复测试");Next(9);
                }
                else if(_stage==9&&elapsed>.5)
                {Check(GameFlow.Instance.State==RunState.Failed,"死亡面板正常打开");GameFlow.Ensure().LoadCheckpoint();Next(10);}
                else if(_stage==10&&!SceneLoader.IsLoading&&elapsed>4)
                {
                    Check(SaveSystem.Data.trainRelayRestored&&Wallet.Coins==300,"死亡读档保留已修复线路与已付车票");Open();Next(11);
                }
                else if(_stage==11&&elapsed>.2)
                {Find<TrainDestinationPanel>().Resume();Next(12);}
                else if(_stage==12&&scene=="W4_NeonStreet"&&!SceneLoader.IsLoading&&elapsed>3)
                {
                    Check(!TransitJourney.HasTicket&&SaveSystem.Data.trainTrips==1,"修复进度跳过故障并抵达W4，消耗一次车票");
                    Check(Find<NeonTrainArrival>()!=null,"到站衔接霓虹补给提示");Check(Wallet.Coins==300,"到站不重复扣费");
                    Check(!TransitJourney.CompleteArrival(scene)&&SaveSystem.Data.trainTrips==1,"重复到站通知不重复结算");Shot("neon-arrival");
                    Check(QuestSystem.Claimed(StationQuestCatalog.Signal),"读档和跨场景后保留站台调查");
                    Find<NeonExperience>().Interact(0,true);
                    Check(DialogueSystem.IsOpen&&DialogueSystem.Ensure().CurrentLine.Contains("方宁"),"霓虹联络台比对站台记录");
                    for(int n=0;n<30&&DialogueSystem.IsOpen;n++)DialogueSystem.Ensure().DebugAdvance();
                    SceneLoader.Load(CampaignRoute.Station);Next(13);
                }
                else if(_stage==13&&scene==CampaignRoute.Station&&!SceneLoader.IsLoading&&elapsed>3)
                {_platform=Find<TrainBoardPoint>().stationReturn;Warp(_platform);Open();Next(14);}
                else if(_stage==14&&elapsed>.2)
                {
                    Find<TrainDestinationPanel>().Select("W5_AlienGate");Check(Wallet.Coins==100,"异星线路票价200");Find<TrainRide>().Leave();Find<TrainRide>().Leave();
                    Check(Wallet.Coins==300&&!TransitJourney.HasTicket,"中止返回站台只退一次票款");
                    Check(Vector3.Distance(Find<ThirdPersonController>().transform.position,_platform)<1,"中止后恢复站台位置");Open();Next(15);
                }
                else if(_stage==15&&elapsed>.2)
                {
                    Find<TrainDestinationPanel>().Select("W5_AlienGate");SaveSystem.Data.trainRelayRestored=true;SaveSystem.Save();Next(151);
                }
                else if(_stage==151&&scene=="W5_AlienGate"&&!SceneLoader.IsLoading&&elapsed>3)
                {
                    Check(Wallet.Coins==100&&!TransitJourney.HasTicket&&SaveSystem.Data.lastTrainArrival=="W5_AlienGate","异星线路实际抵达W5并清票");
                    SceneLoader.Load(CampaignRoute.Station);Next(152);
                }
                else if(_stage==152&&scene==CampaignRoute.Station&&!SceneLoader.IsLoading&&elapsed>3)
                {
                    _platform=Find<TrainBoardPoint>().stationReturn;Warp(_platform);SaveSystem.Data.coins=500;Open();Next(153);
                }
                else if(_stage==153&&elapsed>.2)
                {
                    Find<TrainDestinationPanel>().Select("W4_NeonStreet");
                    CheckpointSystem.Load();Next(154);
                }
                else if(_stage==154&&!SceneLoader.IsLoading&&elapsed>4)
                {Open();Next(155);}
                else if(_stage==155&&elapsed>.2)
                {
                    Find<TrainDestinationPanel>().CancelTicket();Check(Wallet.Coins==500&&!TransitJourney.HasTicket,"读档后在站台取消车票退回原金额");Next(202);
                }
                else if(_stage==202&&elapsed>.5){PressF(Find<StationReturnPoint>(),new Vector3(-5.25f,.15f,-12));Next(204);}
                else if(_stage==204&&elapsed>.4){InputReader.debugOverrideEnabled=false;Check(TrainDestinationPanel.IsOpen,"模拟 F 通过返程机打开购票确认");Next(16);}
                else if(_stage==16&&elapsed>.2)
                {
                    SaveSystem.Data.coins=199;Find<TrainDestinationPanel>().Select(CampaignRoute.City);
                    Check(Wallet.Coins==199&&!TransitJourney.HasTicket&&(Find<TrainRide>()==null||!Find<TrainRide>().Riding),"回堡垒余额不足时不能登车且不扣费");
                    Check(!CampaignRoute.CanTravel(CampaignRoute.Station,CampaignRoute.City,out var reason),"无回城车票不能通过旧传送点绕过收费");
                    SaveSystem.Data.coins=500;_balance=300;Find<TrainDestinationPanel>().Select(CampaignRoute.City);
                    Check(Wallet.Coins==300&&Find<TrainRide>().Riding&&SaveSystem.Data.trainFare==200,"返回堡垒同样扣200信用点");Next(17);
                }
                else if(_stage==17&&scene==CampaignRoute.City&&!SceneLoader.IsLoading&&elapsed>3)
                {
                    Check(Wallet.Coins==_balance&&!TransitJourney.HasTicket,"收费返程实际抵达堡垒且只结算一次");Check(!InputReader.blocked,"到站输入不残留锁定");Finish();
                }
            }catch(Exception e){_errors++;Report.AppendLine("FAIL "+e);Finish();}
        }
        static void Finish(){InputReader.debugOverrideEnabled=false;File.WriteAllText(Work+"/result.txt",Report+"\n通过="+_checks+" 错误="+_errors+" 警告="+_warnings);EditorApplication.isPlaying=false;}
    }
}
