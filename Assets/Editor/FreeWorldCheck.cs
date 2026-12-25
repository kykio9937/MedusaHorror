using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Core;
using MedusaHorror.Player;
using MedusaHorror.Gameplay;
using MedusaHorror.UI;
using U=UnityEngine.Object;
[InitializeOnLoad]
public static class FreeWorldCheck
{
    const string Key="FreeWorldCheck",Report="E:/UnityProjects/FreeWorldReport.txt";
    static double time;
    static int phase;
    static FreeWorldCheck(){EditorApplication.playModeStateChanged+=State;EditorApplication.update+=Tick;}
    public static void Run(){
        File.WriteAllText(Report,"");
        EditorSceneManager.OpenScene("Assets/Scenes/W2_Stronghold.unity");
        SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
    }
    static void State(PlayModeStateChange s){
        if(!SessionState.GetBool(Key,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode){
            SaveSystem.BeginDemo(SaveSystem.CreateNewData());SaveSystem.Data.hospitalTrainingPassed=true;
            phase=1;time=EditorApplication.timeSinceStartup;
        }
        if(s==PlayModeStateChange.EnteredEditMode){
            SessionState.SetBool(Key,false);EditorApplication.Exit(File.ReadAllText(Report).Contains("DONE")?0:1);
        }
    }
    static void Test(bool ok,string name){
        File.AppendAllText(Report,(ok?"PASS ":"FAIL ")+name+Environment.NewLine);
    }
    static void Go(string scene){
        phase++;time=EditorApplication.timeSinceStartup;SceneManager.LoadScene(scene);
    }
    static void Tick(){
        if(!SessionState.GetBool(Key,false)||phase==0||!EditorApplication.isPlaying)return;
        try{
            double elapsed=EditorApplication.timeSinceStartup-time;
            if(elapsed>80)throw new TimeoutException();
            if(elapsed<3||SceneLoader.IsLoading)return;
            var d=SaveSystem.Data;
            if(phase==1){
                d.level=20;
                Test(!d.firstWildPatrolAccepted&&CampaignRoute.CanTravel(CampaignRoute.City,CampaignRoute.Station,out var why)&&GuardCaptain.Guide.Contains("中央"),"W2 不接巡防也可远行");
                d.fortressOutcome=3;
                Test(!CampaignRoute.CanTravel(CampaignRoute.City,CampaignRoute.Station,out why),"失守后仍需重建");
                d.fortressOutcome=0;
                var nodes=U.FindObjectsOfType<WardService>();
                WardService Node(string name)=>nodes.FirstOrDefault(n=>n.service.ToString()==name);
                d.thirst=15;
                Node("Generator")?.Interact();Node("Pump")?.Interact();
                Test(d.thirst>15&&!QuestSystem.Accepted("ward_power"),"不接巡检修复供电并取水");
                Node("Dispatch")?.Interact();
                Test(QuestSystem.Ready("ward_power"),"先维修后登记");
                var npc=U.FindObjectsOfType<NpcQuestGiver>().FirstOrDefault(n=>n.def.id=="w2_supply");
                if(npc){
                    var player=U.FindObjectOfType<ThirdPersonController>();
                    var cc=player.GetComponent<CharacterController>();
                    cc.enabled=false;player.transform.position=npc.transform.position+npc.transform.forward;cc.enabled=true;
                    npc.Interact();for(int i=0;i<30&&DialogueSystem.IsOpen;i++)DialogueSystem.Ensure().DebugAdvance();
                    Test(!QuestSystem.Accepted(npc.def.id)&&npc.Hint.Contains("接取"),"居民对话可略过");
                    npc.Interact();Test(QuestSystem.Accepted(npc.def.id),"主动确认接单");
                }
                SaveSystem.BeginDemo(SaveSystem.CreateNewData());SaveSystem.Data.level=20;
                Go("W5_AlienGate");
            }else if(phase==2){
                Test(CampaignRoute.CanTravel("W5_AlienGate",CampaignRoute.Station,out var why)&&!d.quests.Any(q=>q.claimed),"W5 零委托可返程");
                var journal=U.FindObjectOfType<QuestJournal>();
                journal.Open();journal.ReviewGate();
                var choice=U.FindObjectOfType<EndingChoice>();
                Test(choice&&choice.IsOpen&&!journal.IsOpen,"任务面板接入星门");
                choice.Close();Test(!choice.IsOpen&&!InputReader.blocked,"退出星门继续探索");
                d.level=20;d.coins=3000;d.houses.Add("demo");d.trainTrips=3;
                Test(choice.Available(0)&&choice.Available(1)&&choice.Available(2),"零委托三结局条件");
                Go(CampaignRoute.Station);
            }else if(phase==3){
                Test(U.FindObjectOfType<TrainBoardPoint>()!=null,"实际载入中转站");
                Go(CampaignRoute.Trial);
            }else{
                Test(IsolationRoute.Active!=null&&!string.IsNullOrEmpty(IsolationRoute.Active.Target),"W1 试炼引导");
                if(!File.ReadAllText(Report).Contains("FAIL"))File.AppendAllText(Report,"DONE");
                phase=0;EditorApplication.isPlaying=false;
            }
        }catch(Exception e){File.AppendAllText(Report,"FAIL "+e);phase=0;EditorApplication.isPlaying=false;}
    }
}
