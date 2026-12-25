using System.Text;
using UnityEngine;
using UnityEngine.UI;
using MedusaHorror.Core;
using MedusaHorror.Gameplay;
namespace MedusaHorror.UI
{
    public sealed class QuestJournal:MonoBehaviour
    {
        readonly InteractionPanelInput input=new InteractionPanelInput();GameObject panel;Text body;float timer;
        public bool IsOpen=>panel!=null&&panel.activeSelf;
        public static void Ensure(){if(FindObjectOfType<QuestJournal>()==null)new GameObject("QuestJournal").AddComponent<QuestJournal>();}
        void Update()
        {
            if(InteractionPanelInput.Pressed(KeyCode.I)){if(IsOpen)Close();else if(!InteractionPanelInput.GameplayBlocked&&!InteractionPanelInput.ClosingThisFrame)Open();return;}
            if(IsOpen&&InteractionPanelInput.Pressed(KeyCode.Escape)){Close();return;}
            if(IsOpen&&(timer-=Time.unscaledDeltaTime)<=0){timer=.25f;Refresh();}
        }
        GameObject endingAction;
        public void ReviewGate()
        {
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="W5_AlienGate")return;
            Close();
            var terminal=Object.FindObjectOfType<EndingChoice>();
            if(!terminal)terminal=new GameObject("AlienGateLink").AddComponent<EndingChoice>();
            terminal.Interact();
        }
        public void Open()
        {
            if(panel==null)
            {
                var canvas=W2ChoicePanel.Canvas(transform,"JournalCanvas");panel=canvas.gameObject;
                var go=new GameObject("Journal",typeof(RectTransform),typeof(Image));go.transform.SetParent(canvas,false);var rt=go.GetComponent<RectTransform>();rt.sizeDelta=new Vector2(1000,820);
                W2ChoicePanel.Label(rt,"荒原行记 · 任务",new Vector2(0,355),new Vector2(900,60),34);
                var scrollGo=new GameObject("Scroll",typeof(RectTransform),typeof(ScrollRect));scrollGo.transform.SetParent(rt,false);var sr=scrollGo.GetComponent<RectTransform>();sr.sizeDelta=new Vector2(900,600);
                var viewport=new GameObject("Viewport",typeof(RectTransform),typeof(Image),typeof(Mask));viewport.transform.SetParent(sr,false);var vr=viewport.GetComponent<RectTransform>();vr.anchorMin=Vector2.zero;vr.anchorMax=Vector2.one;vr.offsetMin=vr.offsetMax=Vector2.zero;viewport.GetComponent<Image>().color=new Color(.02f,.04f,.05f,.8f);viewport.GetComponent<Mask>().showMaskGraphic=true;
                body=W2ChoicePanel.Label(vr,"",Vector2.zero,new Vector2(850,600),23);var br=body.rectTransform;br.anchorMin=br.anchorMax=new Vector2(.5f,1);br.pivot=new Vector2(.5f,1);body.alignment=TextAnchor.UpperLeft;
                var fit=body.gameObject.AddComponent<ContentSizeFitter>();fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
                var scroll=scrollGo.GetComponent<ScrollRect>();scroll.viewport=vr;scroll.content=br;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
                W2ChoicePanel.Choice(rt,"连接星门 · 查看结局",new Vector2(330,-355),new Vector2(300,55),ReviewGate);
                endingAction=rt.GetChild(rt.childCount-1).gameObject;
                W2ChoicePanel.Choice(rt,"关闭 · I / Esc",new Vector2(0,-355),new Vector2(300,55),Close);MenuTheme.Apply(rt);
            }
            endingAction.SetActive(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="W5_AlienGate");panel.SetActive(true);input.Open();Refresh();
        }
        void Refresh()
        {
            var d=SaveSystem.Data;
            string scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string chapter=ChapterEntry(scene);
            if(chapter!=null){body.text=chapter;return;}
            var sb=new StringBuilder("荒原堡垒 · 守望者\n");
            if(FortressSiege.Instance && d.fortressOutcome==0)sb.AppendLine(TrailSite.Journal());
            if(d.fortressOutcome==1)sb.AppendLine("紧急防卫：登上城墙使用远程武器，或从城门出击。击退三波怪物与裂隙首领，保护护罩。城墙维修台消耗3个金属零件，每处限用一次。巨兽蓄力时离开地面红圈。");
            else if(d.fortressOutcome==2)sb.AppendLine("守城评级 · "+FortressSiege.RatingName+"。按 F 与队长交接异常记录，或从中央交通门前往列车中转站。");
            else if(d.fortressOutcome==3)sb.AppendLine("堡垒失守：在村庄药箱、北端终端与南端餐馆附近回收三种组件，再到村庄传送装配台重建撤离门。流浪者状态下请留意补给。");
            else if(d.fortressOutcome==4)sb.AppendLine("新的旅程：村庄传送门已重建，前往装配台按 F，离开荒原抵达列车中转站。");
            if(d.fortressOutcome==0){
                sb.AppendLine(GuardCaptain.Guide);
                sb.AppendLine("可选防卫 · 15级后可向队长报名，确认出战才开始倒计时。守住可提前开放交通门。");
                sb.AppendLine("可选巡防 · "+(d.firstWildPatrolClaimed?"已交付":d.firstWildPatrolDone?"向队长交付报告":d.firstWildPatrolAccepted?"沿马路前往旧村广场":"可在队长处接取，或直接探索旧村。"));
            }
            if(d.firstWildPatrolClaimed && d.fortressOutcome==0)
                sb.AppendLine("巡防笔记 · 广场的呼救声隔几分钟就重播一次。下一次响起时，先看城外。");
            sb.AppendLine("\n支线委托");int count=0;
            foreach(var state in d.quests){if(!state.accepted||state.id==StationQuestCatalog.Bag||state.id==StationQuestCatalog.Search||state.id==StationQuestCatalog.Signal)continue;var q=QuestSystem.Get(state.id);if(q==null)continue;count++;sb.AppendLine("\n"+(state.claimed?"[已交付] ":state.progress>=q.need?"[可交付] ":"[进行中] ")+q.title);sb.AppendLine(q.desc);sb.AppendLine("进度 "+Mathf.Min(state.progress,q.need)+"/"+q.need+" · 委托人 "+q.npcName+" · "+q.rewardCoins+"信用点 / "+q.rewardXp+"经验");}
            if(count==0)sb.AppendLine("可以自由探索。与居民交谈后再按 F 才接取委托。");body.text=sb.ToString();
        }
        static string ChapterEntry(string scene)
        {
            var d=SaveSystem.Data;
            switch(scene)
            {
                case "W0_Base":
                    return "训练场 · 熟悉武器\n\n对准训练目标，轻点左键试一次挥砍，再按住左键连续出刀。松开后观察收招，再走出攻击距离。\n\n练习结束后从训练场出口返回。";
                case CampaignRoute.Trial:
                    if(IsolationRoute.Active)return IsolationRoute.Active.Target+"\n\n三短一长的求救声来自地下。对准物品或门按 F。医疗箱可选。解锁消防梯后下楼，在供电站查找研究日志。"+(IsolationRoute.Active.Taken(4)?"\n七号计划 · 重启码 0713。隔离舱与安全门共用电源。":"");
                    var pages=new StringBuilder("无名医院 · 床头的呼叫灯\n\n");
                    pages.AppendLine("灯闪了三下，停了一会儿，又亮了很久。走廊里明明没有人，谁在按铃？");
                    var objective=LevelObjective.Active;
                    var goal=objective!=null&&!objective.IsDone?objective.NextTarget():null;
                    if(objective!=null&&objective.IsDone)pages.AppendLine("检查二楼通往天台的路，清除拦路的威胁后从天台离开。");
                    else if(goal!=null&&!string.IsNullOrWhiteSpace(goal.label))pages.AppendLine("当前目标 · "+goal.label);
                    pages.AppendLine(HospitalExploration.NorthRouteReady?"北侧门锁 · 已找到编号和解锁步骤。":"可选调查 · "+HospitalExploration.MissingRouteHint);
                    foreach(var note in Object.FindObjectsOfType<HospitalExploration>(true))
                        foreach(var key in HospitalExploration.Found)
                            if(key==note.id)pages.AppendLine("已调查 · "+note.title);
                    return pages.ToString();
                case CampaignRoute.Station:
                    return "城际中转站 · 末班车\n\n"+StationExperience.Target+"\n\n"+StationExperience.Arrival+
                        (d.stationBriefingRead?"\n调度记录已保存。三短一长的信号来自霓虹线。":"\n可向林岚咨询线路，也可直接到东站台购票。")+
                        "\n\n站台服务 · 蓝色标记可买口粮、净水和急救包。绿色登车口可选线路，入站处的返程机可买回堡垒的车票。单程 200 信用点。"+
                        (TransitJourney.HasTicket?"\n持票续乘免费。车头撤回站台可退票。故障时对准右侧配电终端按 F 检查，再按 F 复位。":"")+
                        (d.neonContractClaimed?"\n\n调查进展 · 追踪异星线路。":"\n\n可选调查 · 去霓虹联络台核实录音。")+StationQuestCatalog.Journal();
                case "W4_NeonStreet":
                    string task=NeonExperience.Instance!=null?NeonExperience.Instance.CurrentObjective():"前往街区联络台了解委托。";
                    return "霓虹街区 · 雨中的回声\n\n搜集补给，自由探索。沿南港大道进入航站楼，按 F 乘电梯到空轨站。中转站接驳免费，堡垒和异星线单程 200。\n\n"+
                        (d.neonContractClaimed?"已交付 · 供电恢复。信号来自异星线路，回车站后可搭乘异星线。":!d.neonContractAccepted?"可选委托 · 到街区联络台调查反复响起的求援信号。":"可选委托 · "+task+
                        "\n西侧供电记录 "+((d.neonRelayMask&1)!=0?"已读取":"待调查")+"  /  北侧信号记录 "+((d.neonRelayMask&2)!=0?"已读取":"待调查")+
                        "\n清除污染体 "+((d.neonGuardMask&1)+((d.neonGuardMask>>1)&1)+((d.neonGuardMask>>2)&1))+"/3");
                case "W5_AlienGate":
                    return "异星之门 · 回声的另一端\n\n"+(d.neonContractClaimed?"和霓虹终端记录的一样，门框上的灯闪了三短一长。":"门框上的灯闪了三短一长。那是荒原的求援信号。")+
                        "\n\n"+("可选 · 点击下方连接星门查看结局，按 Esc 返回探索。交通接入点可返回中转站。");
                default:return null;
            }
        }

        public void Close(){if(panel!=null)panel.SetActive(false);input.Close();}
        void OnDestroy(){input.Close();}
    }
}
