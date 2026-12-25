using UnityEngine;
using UnityEngine.UI;
using MedusaHorror.Gameplay;
using MedusaHorror.Core;
namespace MedusaHorror.UI
{
    public class CaptainPanel:MonoBehaviour
    {
        static CaptainPanel _instance;
        readonly InteractionPanelInput _input=new InteractionPanelInput();
        GuardCaptain _captain;
        public static void Open(GuardCaptain captain)
        {
            if(_instance!=null)return;_instance=new GameObject("CaptainPanel").AddComponent<CaptainPanel>();_instance._captain=captain;_instance.Build();
        }
        void Build()
        {
            W2ChoicePanel.EnsureEvents();
            _input.Open();
            var canvas=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=510;
            var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            var panel=new GameObject("CaptainChoices",typeof(RectTransform),typeof(Image));panel.transform.SetParent(canvas.transform,false);var rt=panel.GetComponent<RectTransform>();rt.sizeDelta=new Vector2(700,650);rt.anchorMin=rt.anchorMax=new Vector2(0.5f,0.5f);
            Label(rt,"保安队队长 · 有什么想问的？",250,30);
            Choice(rt,"可选 · 接取巡防 / 交付报告",150,()=>{var captain=_captain;Close();captain.DiscussPatrol();});
            Choice(rt,"了解这个世界",65,()=>Talk(new[]{"石化灾害之后，许多道路与旧城市都被怪物占据。堡垒靠城墙、巡防队和彼此支援的居民维持生活。","城外的旧村庄保留着物资和幸存者的线索。利用掩体躲避袭击，带上急救物资，永远为撤退留条路。","信用点用于补给、装备和列车。任务与探索帮助你成长，但不要只追着等级跑，活着回城才是巡防的第一条规矩。"}));
            Choice(rt,"找到训练入口 / 第三人称解锁",-20,()=>Talk(new[]{"训练接入站在中央广场通往出生点的路旁，是一座蓝色能量门，医院和W0共用。我会标记它；沿屏幕和左上角地图的训练入口标记走过去，按 F 选择目的地。","达到10级自动解锁枪械和双视角，按 T 切换。训练场可练习射击。"},()=>{
                var point=FindObjectsOfType<WorldTravelPoint>();foreach(var p in point)if(p.trainingHub)TrainingNavigation.Mark(p.transform);
            }));
            var siege=FortressSiege.Instance;
            if (SaveSystem.Data.fortressOutcome == 2)
                Choice(rt, (SaveSystem.Data.siegeDebriefed ? "回顾战后报告 · " : "战后报告 · ") + FortressSiege.RatingName, -105, () =>
                    Talk(new[] { "护罩撑到了最后。北门由我们接防，你可以从中央交通门前往列车中转站。",
                                 "把七号隔离舱的异常记录带过去。旧村的求救信号和这次袭击可能有关。" },
                         () => { SaveSystem.Data.siegeDebriefed = true; SaveSystem.Save(); }));
            else if (siege && siege.CanPrepare && !SaveSystem.Data.siegeOrdersAccepted)
                Choice(rt, "可选 · 报名守城", -105, () => Talk(new[]
                {
                    "旧村的信号又出现了。先去检查站和哨塔侦察，再从仓库拿零件，修通讯塔、救巡逻员，能做多少做多少。",
                    "准备好就回来确认出战。倒计时结束后北门接敌。战中可用金属零件在城墙节点维修护罩。"
                }, () => { SaveSystem.Data.siegeOrdersAccepted = true; SaveSystem.Save(); ObjectiveHud.Ensure().Show("战前准备 · 按 I 查看外围任务", 0, 0); }));
            else if (siege && siege.CanPrepare)
                Choice(rt, "确认出战 · 开始防守倒计时", -105, () => { Close(); siege.Prepare(); });
            else Choice(rt, "交通与堡垒防卫", -105, () => Talk(new[]
            {
                "15级可以参加防卫，去城墙射击或从北门小门出击。护罩受损时到墙上的维修节点。",
                "守住堡垒可提前前往中转站，护罩保留越多，奖励越好。通常20级开放交通门。",
                "护罩归零后撤到村庄。回收三个备用组件，在装配台重建撤离传送门。"
            }));
            Choice(rt,"保存安全检查点",-190,()=>{Close();if(CheckpointSystem.Capture("保安队驻地"))LootToast.Show("驻地检查点已保存");});
            Choice(rt,"结束交谈",-270,Close);MenuTheme.Apply(rt);
        }
        void Talk(string[] lines,System.Action completed=null){Close();DialogueSystem.Ensure().Play("保安队队长",lines,completed);}
        static void Label(Transform parent,string value,float y,int size)
        {
            var go=new GameObject("Label",typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var rt=go.GetComponent<RectTransform>();rt.sizeDelta=new Vector2(650,60);rt.anchoredPosition=new Vector2(0,y);var t=go.GetComponent<Text>();t.font=CjkFont.Get();t.fontSize=size;t.color=Color.white;t.text=value;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;
        }
        static void Choice(Transform parent,string value,float y,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject("Choice",typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);var rt=go.GetComponent<RectTransform>();rt.sizeDelta=new Vector2(600,62);rt.anchoredPosition=new Vector2(0,y);go.GetComponent<Button>().onClick.AddListener(action);Label(rt,value,0,24);
        }
        void Update(){if(InteractionPanelInput.Pressed(KeyCode.Escape))Close();}
        public void Close(){_input.Close();Destroy(gameObject);}
        void OnDestroy(){_input.Close();if(_instance==this)_instance=null;}
    }
    public class TrainingNavigation:MonoBehaviour
    {
        Transform _target;float _life=30;GameObject _marker;
        public static void Mark(Transform target)
        {
            var old=FindObjectOfType<TrainingNavigation>();if(old!=null)Destroy(old.gameObject);
            var go=new GameObject("TrainingNavigation");go.AddComponent<TrainingNavigation>()._target=target;
            StoryBanner.Show("训练场入口已标记","沿左上角地图标记找到训练场终端，靠近后按 F 进入。",6);
        }
        void Update()
        {
            _life-=Time.deltaTime;if(_target==null||_life<=0){Destroy(gameObject);return;}
            if(_marker==null){_marker=GameObject.CreatePrimitive(PrimitiveType.Sphere);_marker.transform.SetParent(transform,false);Destroy(_marker.GetComponent<Collider>());_marker.transform.localScale=Vector3.one*0.4f;_marker.GetComponent<Renderer>().material.color=Color.cyan;}
            _marker.transform.position=_target.position+Vector3.up*(2.5f+Mathf.Sin(Time.time*2)*0.15f);
        }
    }
}
