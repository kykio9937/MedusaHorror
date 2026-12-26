using MedusaHorror.Core;
using MedusaHorror.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MedusaHorror.UI
{
    public sealed class NeonContractPanel:MonoBehaviour
    {
        static NeonContractPanel _instance;
        readonly InteractionPanelInput _input=new InteractionPanelInput();
        NeonExperience _owner;
        public static bool IsOpen=>_instance!=null;
        public static void Open(NeonExperience owner)
        {
            if(_instance!=null||InteractionPanelInput.GameplayBlocked)return;
            _instance=new GameObject("NeonContractPanel").AddComponent<NeonContractPanel>();_instance._owner=owner;_instance.Build();
        }
        void Build()
        {
            _input.Open();
            if(UnityEngine.EventSystems.EventSystem.current==null)
            {
                var events=new GameObject("NeonUIEvents",typeof(UnityEngine.EventSystems.EventSystem));events.transform.SetParent(transform,false);
#if ENABLE_INPUT_SYSTEM
                events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
                events.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            }
            var canvas=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.transform.SetParent(transform,false);
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=510;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            var panel=new GameObject("NeonChoices",typeof(RectTransform),typeof(Image));panel.transform.SetParent(canvas.transform,false);
            var rt=panel.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.sizeDelta=new Vector2(820,650);panel.GetComponent<Image>().color=new Color(.025f,.04f,.08f,.98f);
            Label(rt,"街区联络台 · 自由探索与生存",250,30);
            Label(rt,"支线可选，不限制商店、探索和撤离。\n"+_owner.CurrentObjective(),175,21);
            Choice(rt,SaveSystem.Data.neonContractClaimed?"查看已完成的委托":NeonExperience.ReadyToClaim?"提交支线报告 · 领取报酬":SaveSystem.Data.neonContractAccepted?"查看支线进度":"接取可选支线 · 异常信号（600信用点）",65,Review);
            Choice(rt,"街区生存与交通说明",-20,Explain);
            Choice(rt,"仅保存检查点 · 继续探索",-105,SaveOnly);
            Choice(rt,"关闭 / Esc",-220,Close);
            MenuTheme.Apply(rt);
        }
        void Label(Transform parent,string value,float y,int size)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var rt=go.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.anchoredPosition=new Vector2(0,y);rt.sizeDelta=new Vector2(760,80);
            var text=go.GetComponent<Text>();text.font=CjkFont.Get();text.fontSize=size;text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.text=value;text.raycastTarget=false;
        }
        void Choice(Transform parent,string text,float y,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject("Choice",typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);var rt=go.GetComponent<RectTransform>();rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.anchoredPosition=new Vector2(0,y);rt.sizeDelta=new Vector2(730,65);
            go.GetComponent<Image>().color=new Color(.08f,.14f,.23f);go.GetComponent<Button>().onClick.AddListener(action);Label(rt,text,0,22);
        }
        public void Review(){var owner=_owner;Close();if(owner!=null)owner.Interact(0,true);}
        public void SaveOnly(){Close();LootToast.Show(CheckpointSystem.Capture("街区联络台 · 自由探索")?"检查点已保存 · 未接取新委托":"检查点保存失败");}
        public void Explain()
        {
            Close();DialogueSystem.Ensure().Play("街区生活",new[]{"南侧商店区可购物和保存。巡防队与西市商会因备用线路发生纠纷，联络台正在收集双方的记录。",
                "应急补给每份存档限领一次。街区各处的遗留物资可补充信用点和消耗品。",
                "南港可免费接驳中转站，直达堡垒或异星单程200信用点。在登车口选站购票。"});
        }
        public void Close(){_input.Close();if(_instance==this)_instance=null;Destroy(gameObject);}
        void Update()
        {
            if(InteractionPanelInput.Pressed(KeyCode.Escape))Close();
            else if(InteractionPanelInput.Pressed(KeyCode.Alpha1))Review();
            else if(InteractionPanelInput.Pressed(KeyCode.Alpha2))Explain();
            else if(InteractionPanelInput.Pressed(KeyCode.Alpha3))SaveOnly();
        }
        void OnDestroy(){_input.Close();if(_instance==this)_instance=null;}
    }
}
