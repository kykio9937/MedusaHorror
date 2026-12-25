using System.Collections;
using MedusaHorror.Core;
using MedusaHorror.Player;
using MedusaHorror.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MedusaHorror.Gameplay
{
    /// <summary>医院补给展示终端。没有领取奖励，避免学习示例影响真实存档经济。</summary>
    public sealed class SupplyTerminal : MonoBehaviour,IInteractable
    {
        public string Hint=>"[F] 查看补给终端";
        public bool CanInteract=>_panel==null&&!InputReader.blocked;
        readonly InteractionPanelInput _input=new InteractionPanelInput();
        GameObject _panel;
        Text _status,_body;
        Button _local,_remote;
        Transform _preview;
        SupplyContentLease _lease;
        Coroutine _operation;
        int _generation;
        public bool IsOpen=>_panel!=null;
        public bool ContentVisible=>_lease!=null&&_lease.Instance!=null&&_operation==null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot(){SceneManager.sceneLoaded+=Loaded;Loaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.name!=CampaignRoute.Trial||FindObjectOfType<SupplyTerminal>()!=null)return;
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="HospitalSupplyTerminal";
            go.transform.position=new Vector3(2, .55f, 5);go.transform.localScale=new Vector3(1,.9f,.65f);
            // 不实例化新材质，复用现有医院陈设材质。
            var source=FindObjectsOfType<MeshRenderer>();
            foreach(var r in source)if(r!=go.GetComponent<MeshRenderer>()&&r.sharedMaterial!=null){go.GetComponent<MeshRenderer>().sharedMaterial=r.sharedMaterial;break;}
            go.AddComponent<SupplyTerminal>();
        }
        public void Interact()
        {
            if(!CanInteract)return;_input.Open();BuildPanel();
            var anchor=new GameObject("SupplyPreviewAnchor");anchor.transform.SetParent(transform,false);
            anchor.transform.localPosition=new Vector3(0,.9f,0);_preview=anchor.transform;
            Begin(false);
        }
        void BuildPanel()
        {
            _panel=new GameObject("SupplyPanel",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            _panel.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;_panel.GetComponent<Canvas>().sortingOrder=160;
            var scaler=_panel.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            var card=new GameObject("Card",typeof(RectTransform),typeof(Image));var rt=card.GetComponent<RectTransform>();rt.SetParent(_panel.transform,false);rt.sizeDelta=new Vector2(760,570);rt.anchoredPosition=new Vector2(350,0);
            TextAt(rt,"医院补给终端",new Vector2(0,228),30);
            _status=TextAt(rt,"准备内容……",new Vector2(0,158),21);
            _body=TextAt(rt,"",new Vector2(0,12),22);_body.rectTransform.sizeDelta=new Vector2(680,240);_body.alignment=TextAnchor.UpperLeft;
            _local=ButtonAt(rt,"查看本地内容",new Vector2(-200,-190),()=>Begin(false));
            _remote=ButtonAt(rt,"检查更新 / 重试",new Vector2(20,-190),()=>Begin(true));
            ButtonAt(rt,"关闭",new Vector2(240,-190),Close);
            MenuTheme.Apply(rt);
        }
        Text TextAt(Transform parent,string text,Vector2 pos,int size)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(Text));var t=go.GetComponent<Text>();t.rectTransform.SetParent(parent,false);
            t.rectTransform.sizeDelta=new Vector2(690,65);t.rectTransform.anchoredPosition=pos;t.font=CjkFont.Get();t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.color=Color.white;t.text=text;t.raycastTarget=false;return t;
        }
        Button ButtonAt(Transform parent,string name,Vector2 pos,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));var rt=go.GetComponent<RectTransform>();rt.SetParent(parent,false);rt.sizeDelta=new Vector2(200,55);rt.anchoredPosition=pos;
            var button=go.GetComponent<Button>();button.onClick.AddListener(action);var label=TextAt(rt,name,Vector2.zero,20);label.rectTransform.sizeDelta=rt.sizeDelta;return button;
        }
        public void Begin(bool remote)
        {
            if(_operation!=null||_panel==null)return;
            _lease?.Dispose();_lease=null;
            _operation=ContentDelivery.Instance.StartCoroutine(OpenContent(remote,++_generation));
        }
        IEnumerator OpenContent(bool remote,int generation)
        {
            // yield一帧确保_operation已赋值，避免缓存命中同步完成导致按钮永久锁定。
            yield return null;
            var service=ContentDelivery.Instance;
            yield return service.Prepare(remote);
            if(generation!=_generation||_panel==null){_operation=null;yield break;}
            if(!string.IsNullOrEmpty(service.Error)){_body.text=service.Error;_operation=null;yield break;}
            var lease=new SupplyContentLease();_lease=lease;yield return lease.Load(_preview,!remote);
            if(generation!=_generation||_panel==null){lease.Dispose();_operation=null;yield break;}
            if(!string.IsNullOrEmpty(lease.Error)){_body.text=lease.Error;lease.Dispose();_lease=null;}
            else
            {
                var d=lease.Definition;_body.text=d.title+" · "+d.version+"\n\n"+d.description+"\n\n"+string.Join("\n",d.items)+"\n\n补给预览 · 暂不领取物品";
            }
            _operation=null;
        }
        void Update()
        {
            if(_panel==null)return;
            var service=ContentDelivery.Instance;
            _status.text=service.Status+(service.Busy?" · "+(service.Progress*100).ToString("F0")+"%":"");
            _local.interactable=_remote.interactable=_operation==null;
            if(InteractionPanelInput.Pressed(KeyCode.Escape))Close();
        }
        public void Close()
        {
            _generation++;if(_panel!=null)Destroy(_panel);_panel=null;_input.Close();
            _lease?.Dispose();_lease=null;
            if(_preview!=null)Destroy(_preview.gameObject);_preview=null;
            // 不停止正在加载的协程：完成后由代次检查释放句柄，避免关闭时泄漏。
        }
        void OnDestroy(){Close();}
    }
}
