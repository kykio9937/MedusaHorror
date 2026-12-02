using System;
using System.Collections;
using System.IO;
using System.Text;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace MedusaHorror.Diagnostics
{
    /// <summary>Development构建中从命令行启动真实Bundle验收；无参数不运行。</summary>
    public sealed class ContentDeliveryProbe : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        string _version,_report;
        readonly StringBuilder _log=new StringBuilder();int _checks;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string version=null,report=null;
            foreach(var arg in Environment.GetCommandLineArgs())
            {if(arg.StartsWith("--supply-verify="))version=arg.Substring(16);if(arg.StartsWith("--supply-report="))report=arg.Substring(16);}
            if(version==null)
            {
                if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="ContentDeliveryLab")
                    new GameObject("SupplyTerminalPreview").AddComponent<SupplyTerminal>().Interact();
                return;
            }
            var p=new GameObject("ContentDeliveryProbe").AddComponent<ContentDeliveryProbe>();p._version=version;p._report=report??Path.Combine(Application.persistentDataPath,"supply-report.txt");p.StartCoroutine(p.Guarded(p.Run()));
        }
        IEnumerator Guarded(IEnumerator routine)
        {
            // 将嵌套协程展平，确保加载异常也能写出验收失败报告。
            var stack=new System.Collections.Generic.Stack<IEnumerator>();stack.Push(routine);
            while(stack.Count>0)
            {
                object current=null;bool next=false;
                try{next=stack.Peek().MoveNext();if(next)current=stack.Peek().Current;}
                catch(Exception e){Finish("FAIL "+e);yield break;}
                if(!next){stack.Pop();continue;}
                if(current is IEnumerator child)stack.Push(child);else yield return current;
            }
            Finish("PASS checks="+_checks);
        }
        void Check(bool pass,string message){if(!pass)throw new Exception(message);_checks++;_log.AppendLine("PASS "+message);}
        IEnumerator Run()
        {
            bool expectCatalogChange=_version=="v2";
            if(_version=="retry")_version="v2";
            var service=ContentDelivery.Instance;yield return service.Prepare(false);Check(service.Error.Length==0,"内置目录离线初始化");
            var parent=new GameObject("SupplyProbeAnchor").transform;
            using(var local=new SupplyContentLease())
            {
                yield return local.Load(parent,true);Check(local.Error==null&&local.Definition.version=="v1","内置V1配置可用");
                Check(local.Instance!=null,"内置模型实际实例化");
            }
            yield return null;Check(service.HandleCount==0&&service.LeaseCount==0,"释放后句柄与租约归零");
            if(_version=="offline"||_version=="corrupt")
            {
                if(_version=="corrupt")
                {
                    var clear=Addressables.ClearDependencyCacheAsync(ContentDelivery.Label,false);yield return clear;Addressables.Release(clear);
                }
                yield return service.Prepare(true);Check(service.Error.Length>0,"远端异常有明确失败状态");
                Check(!service.Busy&&service.HandleCount==0,"失败后退出忙碌状态并释放句柄");
                yield return service.Prepare(false);Check(service.Error.Length==0,"失败后允许重试并回到本地");
                using(var local=new SupplyContentLease()){yield return local.Load(parent,true);Check(local.Definition?.version=="v1","断网/损坏时内置内容仍可查看");}
                yield break;
            }
            yield return service.Prepare(true);Check(service.Error.Length==0,"远端检查与依赖下载成功");
            _log.AppendLine("catalogChanges="+service.CatalogChanges+" requiredBytes="+service.DownloadBytes+" downloaded="+service.DownloadedBytes);
            if(expectCatalogChange)Check(service.CatalogChanges>0,"旧客户端检测到V2目录更新");
            using(var lease=new SupplyContentLease())
            {
                yield return lease.Load(parent);Check(lease.Error==null,"远端模型与配置成功加载");
                Check(lease.Definition.version==_version,"同一客户端读取配置版本 "+_version);
                Check(lease.Instance.transform.Find(_version=="v2"?"ExtraCompartment":"Case")!=null,"实际模型版本与配置一致");
                if(_version=="v2")Check(lease.Definition.items.Length==3,"V2物品列表真实变化");
                yield return service.Prepare(true);Check(service.Error.Length>0,"活跃租约禁止目录更新");
            }
            for(int i=0;i<12;i++)
            {
                var lease=new SupplyContentLease();var loading=lease.Load(parent);Check(loading.MoveNext(),"发起异步加载 "+i);
                lease.Dispose();while(loading.MoveNext())yield return loading.Current;
                yield return null;Check(service.HandleCount==0&&service.LeaseCount==0,"加载中关闭不泄漏 "+i);
            }
            for(int i=0;i<5;i++)
            {
                using(var lease=new SupplyContentLease()){yield return lease.Load(parent);Check(lease.Instance!=null,"重复打开 "+i);}
                yield return null;Check(parent.childCount==0&&service.HandleCount==0&&service.LeaseCount==0,"关闭后实例与所有权归零 "+i);
            }
            yield return service.Prepare(true);Check(service.Error.Length==0&&service.DownloadBytes==0,"重复打开复用缓存，无须重新下载");
            // 场景拥有者销毁时，后台加载仍结束并释放自己的租约。
            var terminal=new GameObject("ClosingTerminal").AddComponent<SupplyTerminal>();terminal.Interact();UnityEngine.Object.Destroy(terminal.gameObject);
            for(int i=0;i<30;i++)yield return null;
            Check(service.HandleCount==0&&service.LeaseCount==0,"加载中销毁终端后资源释放");
            Check(!MedusaHorror.Player.InputReader.blocked,"关闭终端恢复输入");
            var rt=RenderTexture.GetTemporary(960,540,24);var camera=Camera.main;
            using(var lease=new SupplyContentLease())
            {
                yield return lease.Load(parent);camera.targetTexture=rt;camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;
                var picture=new Texture2D(960,540,TextureFormat.RGB24,false);picture.ReadPixels(new Rect(0,0,960,540),0,0);picture.Apply();
                File.WriteAllBytes(Path.ChangeExtension(_report,"png"),picture.EncodeToPNG());UnityEngine.Object.Destroy(picture);RenderTexture.active=old;camera.targetTexture=null;
            }
            RenderTexture.ReleaseTemporary(rt);
        }
        void Finish(string result)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_report));File.WriteAllText(_report,_log+result+"\nUnity="+Application.unityVersion+"\n");Application.Quit(result.StartsWith("PASS")?0:1);
        }
#endif
    }
}
