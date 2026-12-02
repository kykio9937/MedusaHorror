using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace MedusaHorror.Core
{
    /// <summary>目录更新仅在没有活跃租约时执行。目录和依赖下载句柄由本服务所有。</summary>
    public sealed class ContentDelivery : MonoBehaviour
    {
        public const string ModelKey="hospital.supply.model", ConfigKey="hospital.supply.config", Label="hospital-supply";
        static ContentDelivery _instance;
        public static ContentDelivery Instance
        {
            get
            {
                if(_instance==null){var go=new GameObject("ContentDelivery");DontDestroyOnLoad(go);_instance=go.AddComponent<ContentDelivery>();}
                return _instance;
            }
        }
        public bool Busy {get;private set;}
        public bool Initialized {get;private set;}
        public string Status {get;private set;}="尚未检查资源";
        public string Error {get;private set;}="";
        public long DownloadBytes {get;private set;}
        public long DownloadedBytes {get;private set;}
        public float Progress {get;private set;}
        public int LeaseCount {get;private set;}
        public int HandleCount {get;private set;}
        public int CatalogChanges {get;private set;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics(){_instance=null;}
        public void AcquireLease(){LeaseCount++;}
        public void ReleaseLease(){LeaseCount=Mathf.Max(0,LeaseCount-1);}
        internal void AcquiredHandle(){HandleCount++;}
        internal void ReleasedHandle(){HandleCount=Mathf.Max(0,HandleCount-1);}
        public IEnumerator Prepare(bool checkRemote)
        {
            // Unity主线程协程串行入口；不并发修改目录。
            while(Busy)yield return null;
            Busy=true;Error="";DownloadBytes=DownloadedBytes=0;Progress=0;CatalogChanges=0;
            try
            {
                if(!Initialized)
                {
                    Status="初始化本地资源目录";
                    var init=Addressables.InitializeAsync(false);AcquiredHandle();
                    yield return init;
                    bool ok=init.Status==AsyncOperationStatus.Succeeded;
                    if(!ok)Error="资源目录初始化失败，请检查安装内容。";
                    Addressables.Release(init);ReleasedHandle();
                    if(!ok)yield break;Initialized=true;
                }
                if(checkRemote)
                {
                    if(LeaseCount>0){Error="请关闭补给预览后再更新资源。";yield break;}
                    Status="检查资源版本";
                    var check=Addressables.CheckForCatalogUpdates(false);AcquiredHandle();yield return check;
                    bool ok=check.Status==AsyncOperationStatus.Succeeded;
                    var ids=ok?check.Result:null;
                    if(!ok)Error="暂时无法连接资源服务；可重试或查看本地内容。";
                    // Result复制后即可释放句柄，避免持有目录查询结果。
                    var catalogs=ids!=null?new System.Collections.Generic.List<string>(ids):null;
                    Addressables.Release(check);ReleasedHandle();if(!ok)yield break;
                    if(catalogs!=null&&catalogs.Count>0)
                    {
                        Status="更新资源目录";
                        var update=Addressables.UpdateCatalogs(catalogs,false);AcquiredHandle();yield return update;
                        ok=update.Status==AsyncOperationStatus.Succeeded;
                        if(ok)CatalogChanges=catalogs.Count;else Error="目录更新失败，请重试。";
                        Addressables.Release(update);ReleasedHandle();if(!ok)yield break;
                    }
                }
                Status="计算需要下载的内容";
                string label=checkRemote?Label:"hospital-supply-local";
                var size=Addressables.GetDownloadSizeAsync(label);AcquiredHandle();yield return size;
                bool sized=size.Status==AsyncOperationStatus.Succeeded;
                if(sized)DownloadBytes=size.Result;else Error="无法读取补给资源信息。";
                Addressables.Release(size);ReleasedHandle();if(!sized)yield break;
                if(DownloadBytes>0)
                {
                    Status="下载补给内容";
                    var download=Addressables.DownloadDependenciesAsync(label,false);AcquiredHandle();
                    while(!download.IsDone)
                    {
                        var stats=download.GetDownloadStatus();DownloadedBytes=stats.DownloadedBytes;Progress=stats.Percent;yield return null;
                    }
                    bool ok=download.Status==AsyncOperationStatus.Succeeded;
                    if(!ok)Error="下载未完成，请检查网络后重试。已成功缓存的资源会复用。";
                    Addressables.Release(download);ReleasedHandle();if(!ok)yield break;
                }
                DownloadedBytes=DownloadBytes;Progress=1;Status=checkRemote?"补给内容已就绪":"本地内容已就绪";
            }
            finally{Busy=false;}
        }
    }

    /// <summary>一个预览拥有一份租约和两个资产句柄；实例先销毁再释放依赖。</summary>
    public sealed class SupplyContentLease : IDisposable
    {
        AsyncOperationHandle<GameObject> _model;
        AsyncOperationHandle<TextAsset> _config;
        readonly ContentDelivery _service;
        bool _disposed,_loading,_disposeRequested;
        public GameObject Instance {get;private set;}
        public SupplyDefinition Definition {get;private set;}
        public string Error {get;private set;}
        public SupplyContentLease(){_service=ContentDelivery.Instance;_service.AcquireLease();}
        public IEnumerator Load(Transform parent, bool local=false)
        {
            if(_disposed)yield break;
            _loading=true;
            _model=Addressables.LoadAssetAsync<GameObject>(ContentDelivery.ModelKey+(local?".local":""));_service.AcquiredHandle();
            _config=Addressables.LoadAssetAsync<TextAsset>(ContentDelivery.ConfigKey+(local?".local":""));_service.AcquiredHandle();
            yield return _model;yield return _config;
            _loading=false;
            if(_disposeRequested){Dispose();yield break;}
            if(_disposed)yield break;
            if(_model.Status!=AsyncOperationStatus.Succeeded||_config.Status!=AsyncOperationStatus.Succeeded)
            {Error="补给内容加载失败，请关闭后重试。";yield break;}
            try
            {
                Definition=JsonUtility.FromJson<SupplyDefinition>(_config.Result.text);
                if(Definition==null||Definition.schema!=1||string.IsNullOrEmpty(Definition.title)||Definition.items==null)
                    throw new FormatException("补给配置格式不兼容");
                Instance=UnityEngine.Object.Instantiate(_model.Result,parent,false);
            }
            catch(Exception e){Error="补给配置无效："+e.Message;}
        }
        public void Dispose()
        {
            if(_disposed)return;_disposed=true;
            if(_loading){_disposed=false;_disposeRequested=true;return;}
            if(Instance!=null){Instance.SetActive(false);UnityEngine.Object.Destroy(Instance);Instance=null;}
            if(_model.IsValid()){Addressables.Release(_model);_service.ReleasedHandle();}
            if(_config.IsValid()){Addressables.Release(_config);_service.ReleasedHandle();}
            _service.ReleaseLease();
        }
    }
    [Serializable] public class SupplyDefinition
    {
        public int schema=1;
        public string version,title,description;
        public string[] items;
    }
}
