using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using System.IO;
using System.Linq;
using MedusaHorror.Player;
using MedusaHorror.Gameplay;
using MedusaHorror.Core;
[InitializeOnLoad]
public static class SkyportTest
{
    const string Key="Skyport.Run",Dir="E:/UnityProjects/SkyWork/";
    static int stage;
    static double start;
    static ThirdPersonController hero;
    static SkyportLift down,up;
    static string Scene=>SceneManager.GetActiveScene().name;
    static void Log(string s)=>File.AppendAllText(Dir+"test.txt",s+"\n");
    static SkyportTest(){
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool(Key,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode){
                SaveSystem.BeginDemo(SaveSystem.CreateNewData());
                SaveSystem.Data.level=20;SaveSystem.Data.coins=500;SaveSystem.Data.hospitalTrainingPassed=true;SaveSystem.Data.captainBriefingDone=true;
                SceneManager.LoadScene("W4_NeonStreet");Next(0);
            }
            if(s==PlayModeStateChange.EnteredEditMode){SessionState.SetBool(Key,false);EditorApplication.Exit(stage==99?0:1);}
        };
        EditorApplication.update+=Tick;
    }
    public static void Run(){
        File.WriteAllText(Dir+"test.txt","W4 Play Mode\n");SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
    }
    static void Next(int i){stage=i;start=EditorApplication.timeSinceStartup;Log("stage "+i+" "+(hero?hero.transform.position.ToString():""));}
    static void Check(bool ok,string msg){if(!ok)throw new System.Exception(msg);Log("PASS "+msg);}
    static void Shot(string name,Vector3 pos,Vector3 target){
        var go=new GameObject("AuditView");var cam=go.AddComponent<Camera>();cam.CopyFrom(Camera.main);
        cam.enabled=false;cam.fieldOfView=68;cam.transform.position=pos;cam.transform.LookAt(target);
        var rt=RenderTexture.GetTemporary(1120,630,24);var old=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        var tex=new Texture2D(1120,630,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1120,630),0,0);
        File.WriteAllBytes(Dir+name+".png",tex.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);Object.Destroy(go);
    }
    static Vector3[] route;
    static int waypoint;
    static bool WalkTo(Vector3 target,float range=.35f){
        var dir=target-hero.transform.position;dir.y=0;
        if(dir.magnitude<=range){InputReader.debugMove=Vector2.zero;InputReader.debugRun=false;return true;}
        hero.SetYaw(Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg);
        InputReader.debugMove=Vector2.up*Mathf.Min(1,dir.magnitude*2);
        InputReader.debugRun=dir.magnitude>3;
        return false;
    }
    static void Setup(){
        hero=Object.FindObjectOfType<ThirdPersonController>();var lifts=Object.FindObjectsOfType<SkyportLift>();down=lifts.First(x=>!x.upper);up=lifts.First(x=>x.upper);
        InputReader.debugOverrideEnabled=true;
    }
    static void Tick(){
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||stage<0||stage==99)return;
        double elapsed=EditorApplication.timeSinceStartup-start;
        try{
            if(elapsed>90)throw new System.Exception("timeout "+stage);
            if(SceneLoader.IsLoading)return;
            switch(stage){
            case 0:
                if(elapsed<7||!NeonExperience.Instance||NeonExperience.Instance.Points.Count<6||!Object.FindObjectOfType<ThirdPersonController>())break;
                Setup();
                Check(SaveSystem.DemoActive,"隔离存档");
                foreach(var lift in new[]{down,up}){
                    var anim=lift.left.GetComponentInParent<Animation>();
                    Check(anim&&!anim.playAutomatically&&!anim.isPlaying,"关闭自播放 "+lift.name);
                    Check(lift.left.GetComponent<Renderer>().bounds.min.x<=lift.right.GetComponent<Renderer>().bounds.max.x,"待机门扇闭合 "+lift.name);
                }
                var borders=down.transform.parent.GetComponentsInChildren<BoxCollider>()
                    .Where(b=>b.name=="安全挡板"||b.name=="轨道防护").ToArray();
                Check(borders.Length>=16&&borders.All(b=>b.bounds.size.y>4.5f),"站楼周边防护高度 "+borders.Length);
                Shot("exterior",new Vector3(0,4,-107),new Vector3(0,11,-135));
                Check(down.transform.parent.Find("机场原景 · 南候机厅").childCount>50,"机场原景与陈设加载");
                Shot("entry",new Vector3(1,2.65f,-118),new Vector3(0,4.5f,-132));
                Shot("seats",new Vector3(-20,2.65f,-141),new Vector3(-11,2.9f,-132));
                Shot("counter",new Vector3(-5,2.65f,-140),new Vector3(-10,3,-146));
                Shot("lounge",new Vector3(-16,2.65f,-150),new Vector3(11,3,-141));
                Shot("reverse",new Vector3(0,2.65f,-150),new Vector3(0,3,-127));
                Shot("hall",new Vector3(0,2.65f,-130),new Vector3(0,3,-141));
                Shot("platform",up.Landing+new Vector3(-5,1.58f,-2),up.Landing+new Vector3(6,1.88f,6));
                Shot("overview",new Vector3(43,37,-84),new Vector3(2,12,-139));
                var path=new NavMeshPath();
                Check(NavMesh.CalculatePath(hero.transform.position,down.Landing,-1,path)&&path.status==NavMeshPathStatus.PathComplete,"重载后出生点至电梯导航");
                route=path.corners;waypoint=1;
                Log("路线 "+string.Join(" ",route.Select(c=>c.ToString())));
                foreach(var point in NeonExperience.Instance.Points)Check(NavMesh.CalculatePath(hero.transform.position,point.transform.position,-1,path)&&path.status==NavMeshPathStatus.PathComplete,point.label);
                foreach(var t in Object.FindObjectsOfType<MeshRenderer>().Where(r=>r.bounds.center.z< -126.9f&&r.name.StartsWith("Street_Road")))Log("残留 "+t.name+" "+t.bounds);
                Next(1);break;
            case 1:
                if(elapsed>75)throw new System.Exception("行走受阻 "+hero.transform.position+" 目标 "+route[waypoint]);
                if(!WalkTo(route[waypoint])||++waypoint<route.Length)break;
                hero.SetYaw(180);
                InputReader.debugMove=Vector2.zero;InputReader.debugRun=false;Next(2);break;
            case 2:
                if(elapsed<.5)break;
                Check(Vector3.Distance(hero.transform.position,down.Landing)<2,"控制器沿南港大道进入航站楼 "+hero.transform.position);
                InputReader.debugInteractPulse=true;Next(3);break;
            case 3:
                if(elapsed<1||down.Moving)break;
                Check(Vector3.Distance(hero.transform.position,up.Landing)<.6f,"F 上行");
                Check(!SkyportLift.Active && up.left.GetComponent<Renderer>().bounds.min.x<=up.right.GetComponent<Renderer>().bounds.max.x,"到站门扇复位并释放输入");
                Next(20);break;
            case 20:
                if(!WalkTo(up.Landing+new Vector3(6,0,3.5f)))break;
                hero.SetYaw(0);Next(21);break;
            case 21:
                if(elapsed<.7)break;
                var map=MedusaHorror.UI.LevelMinimap.Instance;
                Log(map?map.IconReport():"无地图");
                Check(map&&map.IconReport().Contains("空轨登车口")&&map.CurrentArea.Contains("空轨站台"),"上层小地图登车口与定位");
                InputReader.debugInteractPulse=true;Next(22);break;
            case 22:
                if(elapsed<.6)break;
                Check(TrainDestinationPanel.IsOpen,"连续步行至登车口并按 F");
                Object.FindObjectOfType<TrainDestinationPanel>().Close();Next(23);break;
            case 23:
                if(elapsed<.4||!WalkTo(up.Landing))break;
                hero.SetYaw(180);Next(4);break;
            case 4:
                if(elapsed<.4)break;InputReader.debugInteractPulse=true;Next(5);break;
            case 5:
                if(elapsed<1||up.Moving)break;Check(Vector3.Distance(hero.transform.position,down.Landing)<.6f,"F 下行");
                var deckPath=new NavMeshPath();Check(NavMesh.CalculatePath(up.Landing,up.Landing+new Vector3(6,0,3),-1,deckPath)&&deckPath.status==NavMeshPathStatus.PathComplete,"站台到登车口");
                Check(!MedusaHorror.UI.LevelMinimap.Instance.IconReport().Contains("空轨登车口"),"下层隐藏跨层登车口");
                hero.SetYaw(180);Next(24);break;
            case 24:
                if(elapsed<.5)break;
                InputReader.debugInteractPulse=true;Next(25);break;
            case 25:
                if(elapsed<1||down.Moving)break;
                Check(hero.transform.position.y>18,"再次上行");
                Next(26);break;
            case 26:
                if(!WalkTo(up.Landing+new Vector3(6,0,3.5f)))break;
                hero.SetYaw(0);Next(6);break;
            case 6:
                if(elapsed<.5)break;InputReader.debugInteractPulse=true;Next(7);break;
            case 7:
                if(elapsed<.5)break;
                Check(TrainDestinationPanel.IsOpen,"F 登车面板");
                var panel=Object.FindObjectOfType<TrainDestinationPanel>();
                SaveSystem.Data.coins=10;panel.Select(CampaignRoute.City);Check(!TransitJourney.HasTicket&&Wallet.Coins==10,"余额不足不扣费");
                SaveSystem.Data.coins=500;panel.Select(CampaignRoute.City);
                Check(Wallet.Coins==300&&TrainRide.Instance.Riding&&CampaignRoute.CanTravel(Scene,CampaignRoute.City,out _),"直达堡垒车票与车厢");
                TrainRide.Instance.Leave();TrainRide.Instance.Leave();Check(Wallet.Coins==500&&!TransitJourney.HasTicket,"下车只退一次");
                Next(8);break;
            case 8:
                if(elapsed<1)break;
                Object.FindObjectOfType<TrainBoardPoint>().Interact();Object.FindObjectOfType<TrainDestinationPanel>().Select("W5_AlienGate");
                Check(TrainRide.Instance.Riding&&Wallet.Coins==300,"异星登车");
                Check(CheckpointSystem.Capture("站台读档")&&CheckpointSystem.Load(),"乘车读档");Next(9);break;
            case 9:
                if(elapsed<4||CheckpointSystem.Restoring||!Object.FindObjectOfType<ThirdPersonController>())break;
                Setup();Check(hero.transform.position.y>18&&TransitJourney.HasTicket,"读档返回站台");
                Object.FindObjectOfType<TrainBoardPoint>().Interact();Object.FindObjectOfType<TrainDestinationPanel>().Resume();
                Check(Wallet.Coins==300&&TrainRide.Instance.Riding,"凭票续程");Next(10);break;
            case 10:
                if(TrainRide.Instance&&TrainRide.Instance.RelayFault){TrainRide.Instance.InspectRelay();TrainRide.Instance.InspectRelay();}
                if(Scene!="W5_AlienGate"||elapsed<4)break;
                Check(!TransitJourney.HasTicket&&Wallet.Coins==300,"实际抵达异星");SceneManager.LoadScene("W4_NeonStreet");Next(11);break;
            case 11:
                if(elapsed<4||!Object.FindObjectOfType<ThirdPersonController>())break;
                Setup();Object.FindObjectOfType<TrainBoardPoint>().Interact();Object.FindObjectOfType<TrainDestinationPanel>().Select(CampaignRoute.Station);Next(12);break;
            case 12:
                if(Scene!=CampaignRoute.Station||elapsed<4)break;
                Check(!TransitJourney.HasTicket&&Wallet.Coins==300,"实际免费接驳中转站");Next(13);break;
            case 13:
                if(elapsed<3)break;
                Check(!Resources.FindObjectsOfTypeAll<GameObject>().Any(g=>g.scene==SceneManager.GetActiveScene() && GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g)>0),"W3 含隐藏物体无缺失组件");
                var w3=Object.FindObjectOfType<TrainBoardPoint>();
                Check(w3!=null,"W3 登车点");w3.Interact();Object.FindObjectOfType<TrainDestinationPanel>().Select("W4_NeonStreet");
                Check(Wallet.Coins==100&&TrainRide.Instance.Riding,"W3 购票返回霓虹");Next(14);break;
            case 14:
                if(TrainRide.Instance&&TrainRide.Instance.RelayFault){TrainRide.Instance.InspectRelay();TrainRide.Instance.InspectRelay();}
                if(Scene!="W4_NeonStreet"||elapsed<4)break;Next(15);break;
            case 15:
                if(elapsed<3)break;Setup();
                Check(hero.transform.position.y>18&&!TransitJourney.HasTicket,"W3 抵达南港站台");
                SaveSystem.Data.coins=500;Object.FindObjectOfType<TrainBoardPoint>().Interact();Object.FindObjectOfType<TrainDestinationPanel>().Select(CampaignRoute.City);Next(16);break;
            case 16:
                if(Scene!=CampaignRoute.City||elapsed<4)break;
                Check(Wallet.Coins==300&&!TransitJourney.HasTicket,"实际抵达堡垒");Next(99);EditorApplication.isPlaying=false;break;
            }
        }catch(System.Exception e){Log("FAIL "+e);stage=-1;EditorApplication.isPlaying=false;}
    }
}


