using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using MedusaHorror.Player;
using MedusaHorror.UI;

[InitializeOnLoad]
public static class CompactFortressValidation
{
    const string Key="CompactFortress.Validation",Work="E:/UnityProjects/PlayerAnimationWork/AssetReplacement/CompactFortressCheck";
    static StringBuilder report=new StringBuilder();static List<float> frames=new List<float>();static int stage,count,errors,warnings,lastFrame;static double since;
    static CompactFortressValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;Application.logMessageReceived+=(m,s,t)=>{if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;if(t==LogType.Error||t==LogType.Exception){errors++;report.AppendLine("ERROR "+m);}if(t==LogType.Warning){warnings++;report.AppendLine("WARNING "+m);}};}
    public static void Start()
    {
        if(EditorApplication.isPlaying||EditorSceneManager.GetActiveScene().isDirty)throw new Exception("先保存并退出运行。");
        Directory.CreateDirectory(Work+"/SaveBackup");var files=Directory.GetFiles(Application.persistentDataPath).Where(p=>p.EndsWith(".json")||p.EndsWith(".txt")).ToArray();File.WriteAllLines(Work+"/original-files.txt",files.Select(Path.GetFileName));foreach(var f in files)File.Copy(f,Work+"/SaveBackup/"+Path.GetFileName(f),true);
        SessionState.SetString(Key+".scene",SceneManager.GetActiveScene().path);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
    }
    static void State(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Key,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){report.Clear();frames.Clear();stage=count=errors=warnings=0;SaveSystem.StartNewGame(SaveSystem.CurrentSlot);SaveSystem.Data.hospitalTrainingPassed=true;SaveSystem.Data.captainBriefingDone=true;SceneManager.LoadScene(CampaignRoute.City);since=EditorApplication.timeSinceStartup;}
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            try{var names=File.ReadAllLines(Work+"/original-files.txt");foreach(var f in Directory.GetFiles(Application.persistentDataPath).Where(p=>p.EndsWith(".json")||p.EndsWith(".txt")))if(!names.Contains(Path.GetFileName(f)))File.Delete(f);foreach(var n in names){var a=Work+"/SaveBackup/"+n;var b=Path.Combine(Application.persistentDataPath,n);File.Copy(a,b,true);if(!File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b)))throw new Exception("存档恢复不一致");}File.AppendAllText(Work+"/result.txt","\n原存档逐文件恢复一致。\n");EditorSceneManager.OpenScene(SessionState.GetString(Key+".scene","Assets/Scenes/W2_Stronghold.unity"));}finally{SessionState.SetBool(Key,false);if(Application.isBatchMode)EditorApplication.Exit(errors==0?0:1);}
        }
    }
    static void Check(bool pass,string label){if(!pass)throw new Exception(label);count++;report.AppendLine("PASS "+label);}
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
        try
        {
            if(EditorApplication.timeSinceStartup-since>100)throw new Exception("运行验收超时");
            var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();if(player==null)return;
            if(stage==0&&EditorApplication.timeSinceStartup-since>5&&!SceneLoader.IsLoading)
            {
                var points=UnityEngine.Object.FindObjectsOfType<WorldTravelPoint>();Check(points.Length==4,"主城四个入口齐全");
                foreach(var p in points){var path=new NavMeshPath();NavMesh.CalculatePath(player.transform.position,p.transform.position,NavMesh.AllAreas,path);Check(path.status==NavMeshPathStatus.PathComplete,"出生点到 "+p.destination+" 导航连通");}
                var layout=UnityEngine.Object.FindObjectOfType<FortressLayout>();Check(layout!=null,"完整地图有布局版本标识");Check(layout.ResolveCheckpoint(new Vector3(-10,44,-20),0)==layout.safeSpawn,"旧地图检查点回到新安全出生点");
                var captain=UnityEngine.Object.FindObjectOfType<GuardCaptain>();Check(captain!=null&&captain.CanInteract,"队长可反复互动");captain.Interact();Check(UnityEngine.Object.FindObjectOfType<CaptainPanel>()!=null,"队长任务与世界说明面板可打开");
                var panel=UnityEngine.Object.FindObjectOfType<CaptainPanel>();if(panel!=null)UnityEngine.Object.Destroy(panel.gameObject);InputReader.blocked=false;Time.timeScale=1;
                Check(CheckpointSystem.Capture("紧凑堡垒验收"),"新地图可保存检查点");
                Check(UnityEngine.Object.FindObjectsOfType<Camera>().Count(c=>c.enabled&&c.targetTexture==null)==1,"仅一台主画面相机工作");
                Check(new MapLocationResolver(CampaignRoute.City).AreaName(captain.transform.position).Contains("保安队"),"小地图区域跟随新队长位置");
                var station=points.Single(p=>p.destination==CampaignRoute.Station);SaveSystem.Data.level=19;Check(!station.Available,"19级交通门保持关闭");SaveSystem.Data.level=20;Check(station.Available,"20级交通门开放");
                InputReader.debugOverrideEnabled=true;InputReader.debugMove=Vector2.zero;stage=1;lastFrame=Time.frameCount;
            }
            else if(stage==1&&lastFrame!=Time.frameCount)
            {
                lastFrame=Time.frameCount;frames.Add(Time.unscaledDeltaTime);if(frames.Count==120)player.SetYaw(player.transform.eulerAngles.y+90);if(frames.Count==240)player.SetYaw(player.transform.eulerAngles.y+90);
                if(frames.Count>=360){var sorted=frames.OrderBy(x=>x).ToArray();report.AppendLine("编辑器360帧: 平均FPS="+(1/frames.Average()).ToString("F1")+" P95帧耗时ms="+(sorted[(int)(sorted.Length*.95)]*1000).ToString("F1")+"；该数据受当前电脑其他程序和编辑器窗口影响。");Finish();}
            }
        }
        catch(Exception e){errors++;report.AppendLine("FAIL "+e);Finish();}
    }
    static void Finish(){InputReader.debugOverrideEnabled=false;InputReader.debugMove=Vector2.zero;File.WriteAllText(Work+"/result.txt",report+"\n通过="+count+" 错误="+errors+" 警告="+warnings);EditorApplication.isPlaying=false;}
}
