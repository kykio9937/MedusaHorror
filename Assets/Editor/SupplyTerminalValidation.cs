using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MedusaHorror.Gameplay;
using MedusaHorror.Core;
using MedusaHorror.Player;

namespace MedusaHorror.EditorTools
{
    [InitializeOnLoad] public static class SupplyTerminalValidation
    {
        const string Key="Supply.Integration",Work=ContentDeliveryBuild.Work;
        static double _start;static int _stage,_errors;
        static SupplyTerminalValidation()
        {
            EditorApplication.playModeStateChanged+=State;EditorApplication.update+=Tick;
            Application.logMessageReceived+=(m,s,t)=>{if(SessionState.GetBool(Key,false)&&EditorApplication.isPlaying&&(t==LogType.Exception||t==LogType.Error)){_errors++;File.AppendAllText(Work+"/hospital-errors.txt",m+"\n");}};
        }
        public static void Start()
        {
            if(EditorApplication.isPlaying||SceneManager.GetActiveScene().isDirty)throw new Exception("保存并退出播放后验证");
            Directory.CreateDirectory(Work+"/HospitalSaveBackup");var names=Directory.GetFiles(Application.persistentDataPath);
            File.WriteAllLines(Work+"/hospital-save-files.txt",names.Select(Path.GetFileName));foreach(var f in names)File.Copy(f,Work+"/HospitalSaveBackup/"+Path.GetFileName(f),true);
            SessionState.SetString(Key+".scene",SceneManager.GetActiveScene().path);SessionState.SetBool(Key,true);
            EditorSceneManager.OpenScene("Assets/Scenes/W1_Hospital.unity");EditorApplication.isPlaying=true;
        }
        static void State(PlayModeStateChange s)
        {
            if(!SessionState.GetBool(Key,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode){_stage=_errors=0;_start=EditorApplication.timeSinceStartup;}
            if(s==PlayModeStateChange.EnteredEditMode)
            {
                try
                {
                    var names=File.ReadAllLines(Work+"/hospital-save-files.txt");foreach(var f in Directory.GetFiles(Application.persistentDataPath))if(!names.Contains(Path.GetFileName(f)))File.Delete(f);
                    foreach(var n in names){string path=Path.Combine(Application.persistentDataPath,n);File.Copy(Work+"/HospitalSaveBackup/"+n,path,true);if(!File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(Work+"/HospitalSaveBackup/"+n)))throw new Exception("存档恢复失败");}
                    File.AppendAllText(Work+"/hospital-integration.txt","\n原存档逐文件恢复一致\n");EditorSceneManager.OpenScene(SessionState.GetString(Key+".scene","Assets/Scenes/W1_Hospital.unity"));
                }finally{SessionState.SetBool(Key,false);}
            }
        }
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            try
            {
                if(EditorApplication.timeSinceStartup-_start>60)throw new Exception("医院终端验收超时");
                var terminal=UnityEngine.Object.FindObjectOfType<SupplyTerminal>();var service=ContentDelivery.Instance;
                if(_stage==0&&EditorApplication.timeSinceStartup-_start>12&&!TrialAwakening.Playing)
                {
                    if(terminal==null)throw new Exception("医院未生成终端");
                    var player=UnityEngine.Object.FindObjectOfType<ThirdPersonController>();var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=new Vector3(2,.15f,3.1f);player.SetYaw(0);cc.enabled=true;
                    InputReader.blocked=false;terminal.Interact();_stage=1;
                }
                else if(_stage==1&&terminal.ContentVisible&&service.LeaseCount==1&&service.HandleCount==2&&!service.Busy)
                {ScreenCapture.CaptureScreenshot(Work+"/hospital-panel.png");_stage=2;}
                else if(_stage==2)
                {terminal.Close();_stage=3;}
                else if(_stage==3&&service.LeaseCount==0&&service.HandleCount==0)
                {
                    if(InputReader.blocked)throw new Exception("终端关闭未恢复输入");
                    if(_errors>0)throw new Exception("运行错误="+_errors);
                    File.WriteAllText(Work+"/hospital-integration.txt","PASS 医院终端生成、实际玩家交互、异步模型配置加载、面板截图、关闭释放、输入恢复\nerrors=0");EditorApplication.isPlaying=false;
                }
            }
            catch(Exception e){File.WriteAllText(Work+"/hospital-integration.txt","FAIL "+e);EditorApplication.isPlaying=false;}
        }
    }
}
