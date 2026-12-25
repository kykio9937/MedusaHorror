using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using MedusaHorror.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
namespace MedusaHorror.UI
{
    public sealed class W2ChoicePanel:MonoBehaviour
    {
        public static W2ChoicePanel Instance {get;private set;}
        readonly InteractionPanelInput input=new InteractionPanelInput();
        int openedFrame;
        public void Choose(int index)
        {
            if(index<0||index>1)return;Close();SceneLoader.Load(index==0?"W1_Hospital":"W0_Base");
        }
        public static void OpenTraining()
        {
            if(Instance!=null)return;
            Instance=new GameObject("TrainingDestinationPanel").AddComponent<W2ChoicePanel>();
            Instance.Build("试炼与训练接入站",new[]{"医院试炼 · 返回苏醒之地","保安队训练场 · 10级解锁第三人称","返回"},new Action[]{()=>SceneLoader.Load("W1_Hospital"),()=>SceneLoader.Load("W0_Base"),()=>{}});
        }
        public static void EnsureEvents()
        {
            if(EventSystem.current!=null)return;
            var go=new GameObject("InteractionEvents",typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }
        public static RectTransform Canvas(Transform parent,string name)
        {
            EnsureEvents();var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(parent,false);go.GetComponent<UnityEngine.Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;go.GetComponent<UnityEngine.Canvas>().sortingOrder=520;var s=go.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1920,1080);return go.GetComponent<RectTransform>();
        }
        public static Text Label(Transform parent,string text,Vector2 position,Vector2 size,int font=24)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var rt=go.GetComponent<RectTransform>();rt.sizeDelta=size;rt.anchoredPosition=position;var t=go.GetComponent<Text>();t.text=text;t.font=CjkFont.Get();t.fontSize=font;t.color=Color.white;t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;return t;
        }
        public static Button Choice(Transform parent,string text,Vector2 position,Vector2 size,Action action)
        {
            var go=new GameObject(text,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);var rt=go.GetComponent<RectTransform>();rt.sizeDelta=size;rt.anchoredPosition=position;Label(rt,text,Vector2.zero,size-Vector2.one*20,23);var b=go.GetComponent<Button>();b.onClick.AddListener(()=>action());return b;
        }
        void Build(string title,string[] labels,Action[] actions)
        {
            input.Open();openedFrame=Time.frameCount;var canvas=Canvas(transform,"ChoicesCanvas");var go=new GameObject("Panel",typeof(RectTransform),typeof(Image));go.transform.SetParent(canvas,false);var rt=go.GetComponent<RectTransform>();rt.sizeDelta=new Vector2(760,460);
            Label(rt,title,new Vector2(0,160),new Vector2(650,60),32);
            for(int i=0;i<labels.Length;i++){int index=i;Choice(rt,labels[i],new Vector2(0,65-i*82),new Vector2(660,64),()=>{Close();actions[index]();});}
            Label(rt,"F / 1 医院 · 2 训练场 · 鼠标选择 · Esc 关闭",new Vector2(0,-190),new Vector2(660,40),19);MenuTheme.Apply(rt);
        }
        void Update()
        {
            if(Time.frameCount<=openedFrame+1)return;
            if(InteractionPanelInput.Pressed(KeyCode.Escape)){Close();return;}
            if(InteractionPanelInput.Pressed(KeyCode.Alpha1)){Close();SceneLoader.Load("W1_Hospital");}
            else if(InteractionPanelInput.Pressed(KeyCode.Alpha2)){Close();SceneLoader.Load("W0_Base");}
            else if(InteractionPanelInput.Pressed(KeyCode.F))Choose(0);
        }
        public void Close(){input.Close();Destroy(gameObject);}
        void OnDestroy(){input.Close();if(Instance==this)Instance=null;}
    }
}
