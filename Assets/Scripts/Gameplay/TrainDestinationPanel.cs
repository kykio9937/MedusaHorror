using UnityEngine;
using UnityEngine.UI;
using MedusaHorror.Core;
using MedusaHorror.UI;
using MedusaHorror.Player;

namespace MedusaHorror.Gameplay
{
    public class TrainDestinationPanel : MonoBehaviour
    {
        static TrainDestinationPanel _instance;
        readonly InteractionPanelInput _input = new InteractionPanelInput();
        Vector3 _return;
        int _fare;
        bool _chosen, _returnOnly;
        Text _feedback;
        public static bool IsOpen => _instance != null;
        public static void Open(Vector3 stationReturn, int fare, bool returnOnly=false)
        {
            if (_instance != null || DialogueSystem.IsOpen||SceneLoader.IsLoading||InputReader.blocked||(TrainRide.Instance!=null&&TrainRide.Instance.Riding)) return;
            _instance = new GameObject("TrainDestinationPanel").AddComponent<TrainDestinationPanel>();
            _instance._returnOnly=returnOnly; _instance._return = stationReturn; _instance._fare = TransitJourney.TicketPrice; _instance.Build();
        }
        void Build()
        {
            if(UnityEngine.EventSystems.EventSystem.current==null)
            {
                var events=new GameObject("TrainUIEvents",typeof(UnityEngine.EventSystems.EventSystem));events.transform.SetParent(transform,false);
#if ENABLE_INPUT_SYSTEM
                events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
                events.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            }
            _input.Open();
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); go.transform.SetParent(transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; go.GetComponent<Canvas>().sortingOrder = 500;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
            var panel = new GameObject("Destinations", typeof(RectTransform), typeof(Image)); panel.transform.SetParent(go.transform, false);
            var rt = panel.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(800, 580);
            panel.GetComponent<Image>().color = new Color(0.025f, 0.06f, 0.075f, 0.98f);
            Label(rt,_returnOnly?"城际中转站 · 返程售票":"城际中转站 · 远行线路", 32, new Vector2(0, 230), new Vector2(720, 50));
            _feedback=Label(rt,"余额 "+Wallet.Coins+" 信用点 · 所有线路单程 "+_fare+" 信用点",22,new Vector2(0,174),new Vector2(740,60));
            if(TransitJourney.HasTicket)
            {
                _feedback.text="已持有前往「"+SceneLoader.DisplayName(TransitJourney.Destination)+"」的车票\n继续乘车不再扣费；取消车票退回原票款。";
                Button(rt,"1 · 凭票继续行程",60,Resume);
                Button(rt,"2 · 取消车票并退费",-15,CancelTicket);
            }
            else if(_returnOnly) Button(rt,"1 · 返回荒原堡垒 · "+_fare+" 信用点",0,()=>Select(CampaignRoute.City));
            else
            {
                Button(rt,"1 · 霓虹街区 · "+_fare+"信用点（推荐首站）",70,()=>Select("W4_NeonStreet"));
                Button(rt,"2 · 异星之门 · "+_fare+"信用点",0,()=>Select("W5_AlienGate"));
                Button(rt,"3 · 荒原堡垒 · "+_fare+"信用点",-70,()=>Select(CampaignRoute.City));
            }
            Label(rt,_returnOnly?"确认车票后登车，返回荒原同样收取单程票价。":"霓虹：补给与城市探索  /  异星：深入未知区域\n车程中留意广播；撤回站台可退票。",19,new Vector2(0,-148),new Vector2(740,65));
            Button(rt,"关闭 / Esc",-230,Close);
            MenuTheme.Apply(rt);
        }
        static Text Label(Transform parent, string value, int size, Vector2 position, Vector2 dimensions)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = dimensions; rt.anchoredPosition = position;
            var text = go.GetComponent<Text>(); text.font = CjkFont.Get(); text.fontSize = size; text.alignment = TextAnchor.MiddleCenter; text.color = Color.white; text.text = value; text.raycastTarget = false; return text;
        }
        static void Button(Transform parent, string label, float y, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject("Destination", typeof(RectTransform), typeof(Image), typeof(Button)); go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(580, 55); rt.anchoredPosition = new Vector2(0, y);
            go.GetComponent<Image>().color = new Color(0.07f, 0.23f, 0.28f); go.GetComponent<Button>().onClick.AddListener(action);
            Label(rt, label, 24, Vector2.zero, new Vector2(560, 50));
        }
        public void Select(string destination)
        {
            if(_chosen || (_returnOnly && destination!=CampaignRoute.City))return;
            if(TransitJourney.HasTicket){Message("已有未完成车票，请先继续或取消。");return;}
            if(!TransitJourney.CanDepart(destination,out var reason)){Message(reason);return;}
            int fare=TransitJourney.TicketPrice;
            if(!Wallet.CanAfford(fare)){Message("信用点不足 · 需要 "+fare+"，当前 "+Wallet.Coins+"。探索站台获取信用点后再来购票。");return;}
            if(FindObjectOfType<PlayerPetrify>()==null){Message("无法登车，请关闭后重试。");return;}
            var train=TrainRide.Ensure(_return);
            if(!TransitJourney.Purchase(destination,fare)){Message("购票未完成，请重试。");return;}
            _chosen = true;
            Close();
            CheckpointSystem.Capture("已购车票 · 可凭票继续");train.Board();
            if(!train.Riding){TransitJourney.Cancel();CheckpointSystem.Capture("登车失败 · 已退票");}
        }
        void Message(string text){if(_feedback!=null)_feedback.text=text;LootToast.Show(text);}
        public void Resume()
        {
            if(_chosen||!TransitJourney.HasTicket)return;
            if(!TransitJourney.CanDepart(TransitJourney.Destination,out var reason)){Message(reason);return;}
            if(FindObjectOfType<PlayerPetrify>()==null){Message("无法登车，请重试。");return;}
            var train=TrainRide.Ensure(_return);_chosen=true;Close();train.Board();
        }
        public void CancelTicket()
        {
            if(_chosen||!TransitJourney.HasTicket)return;
            _chosen=true;int refund=TransitJourney.Cancel();Close();CheckpointSystem.Capture("站台退票");LootToast.Show("车票已取消 · 退回 "+refund+" 信用点");StationExperience.ShowObjective();
        }
        public void Close() { _input.Close();if(_instance==this)_instance=null;Destroy(gameObject); }
        void Update()
        {
            if (InteractionPanelInput.Pressed(KeyCode.Escape)) Close();
            else if (InteractionPanelInput.Pressed(KeyCode.Alpha1)){if(TransitJourney.HasTicket)Resume();else Select(_returnOnly?CampaignRoute.City:"W4_NeonStreet");}
            else if (InteractionPanelInput.Pressed(KeyCode.Alpha2)){if(TransitJourney.HasTicket)CancelTicket();else if(!_returnOnly)Select("W5_AlienGate");}
            else if (InteractionPanelInput.Pressed(KeyCode.Alpha3)) Select(CampaignRoute.City);
        }
        void OnDestroy() { _input.Close(); if (_instance == this) _instance = null; }
    }
}
