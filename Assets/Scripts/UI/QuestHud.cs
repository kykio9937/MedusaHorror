using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;

namespace MedusaHorror.UI
{
    /// <summary>
    /// 右上角任务追踪：列出已接、未交付的任务与进度。任务状态变化即时刷新。
    /// </summary>
    public class QuestHud : MonoBehaviour
    {
        static QuestHud _inst;

        Text _text;
        Canvas _canvas;
        bool _hidden;
        float _refreshTimer;
        readonly StringBuilder _sb = new StringBuilder(256);

        public static QuestHud Instance { get { return _inst; } }

        public static QuestHud Ensure()
        {
            if (_inst != null) return _inst;
            var go = new GameObject("QuestHud");
            _inst = go.AddComponent<QuestHud>();
            return _inst;
        }

        void Awake()
        {
            if (_inst != null && _inst != this) { Destroy(gameObject); return; }
            _inst = this;
            BuildUi();
            QuestSystem.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            QuestSystem.Changed -= Refresh;
            if (_inst == this) _inst = null;
        }
        void Update(){_refreshTimer-=Time.unscaledDeltaTime;if(_refreshTimer<=0){_refreshTimer=.5f;Refresh();}}

        void BuildUi()
        {
            var canvasGo = new GameObject("Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 54;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("Panel", typeof(RectTransform));
            panel.transform.SetParent(canvasGo.transform, false);
            var prt = (RectTransform)panel.transform;
            prt.anchorMin = new Vector2(0f, 1f);
            prt.anchorMax = new Vector2(0f, 1f);
            prt.pivot = new Vector2(0f, 1f);
            prt.sizeDelta = new Vector2(310f, 250f);
            prt.anchoredPosition = new Vector2(24f, -486f);
            var bg=panel.AddComponent<Image>();bg.color=new Color(.025f,.04f,.05f,.85f);bg.raycastTarget=false;

            var txtGo = new GameObject("Quests", typeof(RectTransform));
            txtGo.transform.SetParent(panel.transform, false);
            var trt = (RectTransform)txtGo.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(6f, 6f);
            trt.offsetMax = new Vector2(-6f, -6f);
            _text = txtGo.AddComponent<Text>();
            _text.font = CjkFont.Get();
            _text.fontSize = 19;
            _text.alignment = TextAnchor.UpperLeft;
            _text.color = new Color(0.88f, 0.86f, 0.80f, 0.95f);
            _text.raycastTarget = false;
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        void Refresh()
        {
            if (_text == null) return;
            if (_hidden) { if (_canvas != null) _canvas.gameObject.SetActive(false); return; }
            string currentWorld=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if(currentWorld=="W0_Base"){_text.text="自由训练 · 练习结束可从出口返回";_canvas.gameObject.SetActive(true);return;}
            var route = IsolationRoute.Active;
            if (route && route.hero)
            {
                _text.text = route.Target;
                if (_canvas != null) _canvas.gameObject.SetActive(true);
                return;
            }
            if(currentWorld==CampaignRoute.Trial){_text.text="医疗隔离区 · 寻找出口";_canvas.gameObject.SetActive(true);return;}
            _sb.Length = 0;
            _sb.AppendLine("任务追踪  ·  I 查看任务");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="W2_Stronghold")
            {
                _sb.AppendLine(GuardCaptain.Guide);
            }
            string world=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if(world=="W4_NeonStreet" || world=="W5_AlienGate" || world=="W2_Stronghold")
            {
                if(world=="W4_NeonStreet")
                {
                    _sb.AppendLine(NeonExperience.MainObjective);
                    var area=LevelMinimap.Instance?.CurrentArea;
                    if(TrainRide.Instance&&TrainRide.Instance.Riding)
                        _sb.AppendLine(TrainRide.Instance.RelayFault?"配电故障 · 靠近配电箱按 F 检修":"空轨行驶中 · 等待到站");
                    else if(SkyportLift.Active)_sb.AppendLine(SkyportLift.Active.upper?"下行 · 前往街区":"上行 · 前往空轨站台");
                    else if(area=="空轨站台 · 登车口")_sb.AppendLine("按 F 选站 · 中转站免费\n堡垒 / 异星 200 信用点");
                    else if(area=="南港航站楼 · 空轨站台")_sb.AppendLine("沿地灯到登车口按 F 选站\n接驳免费 · 城际 200 · 电梯下楼");
                    else if(area=="南港航站楼 · 到达厅")_sb.AppendLine("沿蓝色灯带至电梯 · 按 F 上楼");
                    else _sb.AppendLine("自由探索 · 沿南港大道乘电梯到空轨站");
                }
                if(world=="W5_AlienGate")_sb.AppendLine("异星探索 · 留意补给，可调查星门或撤离");
                _text.text=_sb.ToString();
                _canvas.gameObject.SetActive(true);
                return;
            }
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name==CampaignRoute.Station)
            {
                _sb.AppendLine(StationExperience.Target);
                if(!TrainRide.Instance || !TrainRide.Instance.Riding)
                    _sb.AppendLine("蓝 · 补给商    绿 · 登车 / 返程\n单程 200 · 余额 "+Wallet.Coins);
                _text.text=_sb.ToString();
                _canvas.gameObject.SetActive(true);
                return;
            }
            var quests = SaveSystem.Data.quests;
            int shown = 0;
            for (int i = 0; i < quests.Count && shown < 4; i++)
            {
                var s = quests[i];
                if (!s.accepted || s.claimed || s.id==StationQuestCatalog.Bag || s.id==StationQuestCatalog.Search || s.id==StationQuestCatalog.Signal) continue;
                var d = QuestSystem.Get(s.id);
                if (d == null) continue;

                if (shown > 0) _sb.Append('\n');
                bool ready = s.progress >= d.need;
                _sb.Append(ready ? "● " : "○ ").Append(d.title);
                _sb.Append("  ").Append(Mathf.Min(s.progress, d.need)).Append('/').Append(d.need);
                if (ready) _sb.Append("  可交付");
                shown++;
            }

            if(shown==0)_sb.AppendLine("暂无支线 · 与居民交谈获取委托");
            _text.text = _sb.ToString();
            if (_canvas != null) _canvas.gameObject.SetActive(true);
        }

        public void SetShown(bool show)
        {
            _hidden = !show;
            if (show) Refresh();
            else if (_canvas != null) _canvas.gameObject.SetActive(false);
        }
    }
}
