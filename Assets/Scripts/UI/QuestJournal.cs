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
                W2ChoicePanel.Choice(rt,"关闭 · I / Esc",new Vector2(0,-355),new Vector2(300,55),Close);MenuTheme.Apply(rt);
            }
            panel.SetActive(true);input.Open();Refresh();
        }
        void Refresh()
        {
            var d=SaveSystem.Data;
            string scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string chapter=ChapterEntry(scene);
            if(chapter!=null){body.text=chapter;return;}
            var sb=new StringBuilder("荒原堡垒 · 守望者\n");
            if(d.fortressOutcome==1)sb.AppendLine("紧急防卫：登上城墙使用远程武器，或从城门出击。击退三波怪物与裂隙首领，保护护罩。");
            else if(d.fortressOutcome==2)sb.AppendLine("堡垒守住了：队长已授予远行许可，中央交通门提前开放，可前往列车中转站。");
            else if(d.fortressOutcome==3)sb.AppendLine("堡垒失守：在村庄药箱、北端终端与南端餐馆附近回收三种组件，再到村庄传送装配台重建撤离门。流浪者状态下请留意补给。");
            else if(d.fortressOutcome==4)sb.AppendLine("新的旅程：村庄传送门已重建，前往装配台按 E，离开荒原抵达列车中转站。");
            else if(d.level>=13)sb.AppendLine("防卫准备：15级将迎来怪物进攻。向补给商人购买食物、饮水与急救包，确认城墙登高梯与城门路线。");
            if(d.fortressOutcome==0)sb.AppendLine(!d.captainBriefingDone?"在堡垒正门左侧找到保安队长，按 E 听取说明。":!d.firstWildPatrolAccepted?"向队长接取旧村巡防委托。":!d.firstWildPatrolDone?"沿城门外连接马路步行到村庄广场，再返回。":!d.firstWildPatrolClaimed?"向队长交付巡防报告，领取奖励。":"继续探索与帮助居民，达到20级后在中央交通门前往列车中转站。");
            if(d.fortressOutcome==3 || d.fortressOutcome==4){body.text=sb.ToString();return;}
            if(d.firstWildPatrolClaimed && d.fortressOutcome==0)
                sb.AppendLine("巡防笔记 · 广场的呼救声隔几分钟就重播一次。下一次响起时，先看城外。");
            sb.AppendLine("\n支线委托");int count=0;
            foreach(var state in d.quests){if(!state.accepted)continue;var q=QuestSystem.Get(state.id);if(q==null)continue;count++;sb.AppendLine("\n"+(state.claimed?"[已交付] ":state.progress>=q.need?"[可交付] ":"[进行中] ")+q.title);sb.AppendLine(q.desc);sb.AppendLine("进度 "+Mathf.Min(state.progress,q.need)+"/"+q.need+" · 委托人 "+q.npcName+" · "+q.rewardCoins+"信用点 / "+q.rewardXp+"经验");}
            if(count==0)sb.AppendLine("与堡垒军需员、医护和旧村居民交谈，接取委托。");body.text=sb.ToString();
        }
        static string ChapterEntry(string scene)
        {
            var d=SaveSystem.Data;
            switch(scene)
            {
                case "W0_Base":
                    return "训练场 · 熟悉武器\n\n对准训练目标，轻点左键试一次挥砍，再按住左键连续出刀。松开后观察收招，再走出攻击距离。\n\n练习结束后从训练场出口返回。";
                case CampaignRoute.Trial:
                    if(IsolationRoute.Active)return IsolationRoute.Active.Target+"\n\n三短一长的求救声来自地下。对准物品或门按 E。医疗箱可选。解锁消防梯后下楼，在供电站查找研究日志。"+(IsolationRoute.Active.Taken(4)?"\n七号计划 · 重启码 0713。隔离舱与安全门共用电源。":"");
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
                    string route=TransitJourney.Destination==CampaignRoute.City?"荒原堡垒":TransitJourney.Destination=="W4_NeonStreet"?"霓虹街区":"异星之门";
                    return "列车中转站 · 末班车\n\n"+(TransitJourney.HasTicket?"已购票 · "+route+"。到列车入口继续行程，无需重复付款。":"沿地图绿色列车标记前往入口。单程 200 信用点，回堡垒也要买票。")+
                        (d.neonContractClaimed?"\n\n调查记录 · 霓虹终端把脉冲追到了异星线路。前往异星之门，查清另一端发生了什么。":"\n\n调度记录 · 旧村的呼救声混进了霓虹线。可以去街区联络台查证，也可以直接搭乘异星线。");
                case "W4_NeonStreet":
                    string task=NeonExperience.Instance!=null?NeonExperience.Instance.CurrentObjective():"前往街区联络台了解委托。";
                    return "霓虹街区 · 雨中的回声\n\n搜集补给，自由探索。可随时撤回车站。\n\n"+
                        (d.neonContractClaimed?"已交付 · 供电恢复。信号来自异星线路，回车站后可搭乘异星线。":!d.neonContractAccepted?"可选委托 · 到街区联络台调查反复响起的求援信号。":"可选委托 · "+task+
                        "\n西侧供电记录 "+((d.neonRelayMask&1)!=0?"已读取":"待调查")+"  /  北侧信号记录 "+((d.neonRelayMask&2)!=0?"已读取":"待调查")+
                        "\n清除污染体 "+((d.neonGuardMask&1)+((d.neonGuardMask>>1)&1)+((d.neonGuardMask>>2)&1))+"/3");
                case "W5_AlienGate":
                    return "异星之门 · 回声的另一端\n\n"+(d.neonContractClaimed?"和霓虹终端记录的一样，门框上的灯闪了三短一长。":"门框上的灯闪了三短一长。那是荒原的求援信号。")+
                        "\n\n"+(Object.FindObjectOfType<EndingChoice>()!=null?"在星门控制台按 E 查看可选结局与条件，决定如何回应求援。":"前往星门控制台，检查门的激活状态。可通过返程入口回到中转站。");
                default:return null;
            }
        }

        public void Close(){if(panel!=null)panel.SetActive(false);input.Close();}
        void OnDestroy(){input.Close();}
    }
}
