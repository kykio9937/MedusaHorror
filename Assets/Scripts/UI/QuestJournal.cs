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
            var sb=new StringBuilder("主线 · 苏醒之后\n");var d=SaveSystem.Data;
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="W1_Hospital")
            {body.text="探索记录 · 无名医院\n\n在病区寻找线索，掌握移动、搜索和战斗。留意门锁、楼梯与房间内的提示，找到离开的道路。\n\n医院内的具体目标会随探索更新。";return;}
            if(d.fortressOutcome==1)sb.AppendLine("紧急防卫：登上城墙使用远程武器，或从城门出击。击退三波怪物与裂隙首领，保护护罩。");
            else if(d.fortressOutcome==2)sb.AppendLine("堡垒守住了：队长已授予远行许可，中央交通门提前开放，可前往列车中转站。");
            else if(d.fortressOutcome==3)sb.AppendLine("堡垒失守：在村庄药箱、北端终端与南端餐馆附近回收三种组件，再到村庄传送装配台重建撤离门。流浪者状态下请留意补给。");
            else if(d.fortressOutcome==4)sb.AppendLine("新的旅程：村庄传送门已重建，前往装配台按 E，离开荒原抵达列车中转站。");
            else if(d.level>=13)sb.AppendLine("防卫准备：15级将迎来怪物进攻。向补给商人购买食物、饮水与急救包，确认城墙登高梯与城门路线。");
            sb.AppendLine(!d.captainBriefingDone?"在堡垒正门左侧找到保安队长，按 E 听取说明。":!d.firstWildPatrolAccepted?"向队长接取旧村巡防委托。":!d.firstWildPatrolDone?"沿城门外连接马路步行到村庄广场，再返回。":!d.firstWildPatrolClaimed?"向队长交付巡防报告，领取奖励。":"继续探索与帮助居民，达到20级后在中央交通门前往列车中转站。");
            sb.AppendLine("\n支线委托");int count=0;
            foreach(var state in d.quests){if(!state.accepted)continue;var q=QuestSystem.Get(state.id);if(q==null)continue;count++;sb.AppendLine("\n"+(state.claimed?"[已交付] ":state.progress>=q.need?"[可交付] ":"[进行中] ")+q.title);sb.AppendLine(q.desc);sb.AppendLine("进度 "+Mathf.Min(state.progress,q.need)+"/"+q.need+" · 委托人 "+q.npcName+" · "+q.rewardCoins+"信用点 / "+q.rewardXp+"经验");}
            if(count==0)sb.AppendLine("与堡垒军需员、医护和旧村居民交谈，接取委托。");body.text=sb.ToString();
        }
        public void Close(){if(panel!=null)panel.SetActive(false);input.Close();}
        void OnDestroy(){input.Close();}
    }
}
