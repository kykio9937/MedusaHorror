using UnityEngine;
using MedusaHorror.Core;
using MedusaHorror.UI;

namespace MedusaHorror.Gameplay
{
    public class GuardCaptain : MonoBehaviour, IInteractable
    {
        [Tooltip("模型脚底对齐偏移；不同人物不再共用固定高度。")]
        public Vector3 modelRootOffset = new Vector3(0, 0.16f, 0);
        [Tooltip("启用后保留场景内手动设置的模型位置和朝向。")]
        public bool preserveScenePlacement;
        Animator _animator;
        void Start()
        {
            _animator=GetComponentInChildren<Animator>();
            foreach(var t in GetComponentsInChildren<Transform>(true))if(t.name=="Kazuko_claymore")t.gameObject.SetActive(false);
            var player=FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
            if(!preserveScenePlacement&&player!=null){var d=player.transform.position-transform.position;d.y=0;if(d.sqrMagnitude>0.01f)transform.rotation=Quaternion.LookRotation(d);}
        }
        void LateUpdate()
        {
            if(!preserveScenePlacement&&_animator!=null&&_animator.transform!=transform){_animator.transform.localPosition=modelRootOffset;_animator.transform.localRotation=Quaternion.identity;}
        }
        public string Hint => SaveSystem.Data.captainBriefingDone ? "保安队队长 · 交谈 / 巡防委托" : "保安队队长 · 听他说明情况";
        public bool CanInteract => !DialogueSystem.IsOpen && !SceneLoader.IsLoading;
        public static readonly string[] FirstBriefing =
        {
            "醒醒，孩子。先别拔掉手上的线。听见风声了吗？这里是荒原堡垒。我是保安队队长。",
            "你刚才参加的是成年前的虚拟生存考核。医院是我们照着旧档案还原的。那段求救录音是真的，十七年前就送到了这里。",
            "三短一长。那天守夜人听见这个信号，从医院救出了几个孩子。旧村至今还这么求救。你在墙里长大，今天起，也该学着守护墙外的人了。",
            "还有件事。你在七号隔离舱见过的那种异变，巡逻队昨天在旧村外也发现了。出门时，多留意地上的痕迹。",
            "现在先在堡垒里认认路。从北门旁的小门出去，沿路就能走到村庄，不用传送。记得回来补给，别逞强。",
            "想再练习，就去城内单独的试炼门。只有在那里才能重新进入那所医院；试炼结束会回到这里。",
            "出生点与中央广场之间的蓝色训练门可以选择医院试炼或独立训练场。达到 10 级自动解锁枪械和双视角，按 T 切换。",
            "等你成长到15级，可以自愿参加堡垒防卫。先在商人处备好口粮、净水和急救包。远程武器可在城墙射击，近战可从城门出击。怪物中还有能够腐蚀护罩的投射者。",
            "守住堡垒，我会提前授予远行许可；否则通常要20级才能通过中央交通门。若护罩失守，先撤回旧村，收集三种备用组件，重建通往列车中转站的传送装置。活下来，才有下一段路。"
        };
        public void Interact()
        {
            if (!CanInteract) return;
            if (!SaveSystem.Data.captainBriefingDone && SaveSystem.Data.hospitalTrainingPassed)
            {
                DialogueSystem.Ensure().Play("保安队队长", FirstBriefing, CompleteBriefing);
                return;
            }
            if (!SaveSystem.Data.hospitalTrainingPassed)
            {
                DialogueSystem.Ensure().Play("保安队队长", new[] { "先去城内的试炼门熟悉武器。回来以后，我会带你认识这片荒原。" }); return;
            }
            var data = SaveSystem.Data;
            if (data.fortressOutcome >= 3)
            {
                DialogueSystem.Ensure().Play("保安队队长", new[]
                {
                    "我把还活着的守卫撤到了旧村。堡垒的主门已经断电，别回去找交通站。",
                    data.fortressOutcome == 4 ? "装配台那座门可以送你去中转站。去找一条能带物资回来的路线。"
                        : "从药箱旁、北端终端和南端餐馆找回三件备用组件，在村庄装配台组装。你先去中转站，我留下照顾伤员。"
                });
                return;
            }
            CaptainPanel.Open(this);
        }
        public void DiscussPatrol()
        {
            if(!SaveSystem.Data.firstWildPatrolAccepted&&!SaveSystem.Data.firstWildPatrolDone)
            {
                DialogueSystem.Ensure().Play("保安队队长",new[]{"第一次巡防不要求你逞英雄。沿城门外连接马路走到村庄，确认广场的情况，再平安回到这里。","委托：旧村侦察。报告奖励100信用点与120经验。准备好了，就沿马路出发。"},()=>{SaveSystem.Data.firstWildPatrolAccepted=true;SaveSystem.Save();ShowObjective();LootToast.Show("已接取委托 · 旧村侦察");});return;
            }
            if (SaveSystem.Data.firstWildPatrolDone && !SaveSystem.Data.firstWildPatrolClaimed)
            {
                DialogueSystem.Ensure().Play("保安队队长", new[] { "你也听到了？村里说那盏求援灯早就断电了。可每回它响，城外的怪物就往村里靠。", "这是巡防补给，拿好。荒原没有固定的安全路线；先照顾好自己，再去帮助别人。" }, () =>
                {
                    if (SaveSystem.Data.firstWildPatrolClaimed) return;
                    SaveSystem.Data.firstWildPatrolClaimed = true; Wallet.Add(100); Progression.AddXp(120); SaveSystem.Save();
                    LootToast.Show("首次巡防完成 · 信用点 +100 · 经验 +120"); ShowObjective();
                }); return;
            }
            DialogueSystem.Ensure().Play("保安队队长", new[]
            {
                "北门内的值班台有巡检委托，旁边的小门随时能通行。先去旧村庄查看情况，再平安回来向我报告。",
                Progression.Level < 20 ? "交通门还需要 " + (20 - Progression.Level) + " 级。巡防、完成当地委托和对付怪物都能帮助你成长。" : "你已经达到 20 级，中央交通门已开放。列车票价会在上车前显示，确认目的地再出发。"
            });
        }
        static void CompleteBriefing()
        {
            SaveSystem.Data.captainBriefingDone = true; SaveSystem.Save(); ShowObjective();
        }
        public static string Guide
        {
            get
            {
                var d=SaveSystem.Data;
                switch(d.fortressOutcome)
                {
                    case 1:return "紧急防卫 · 保护护罩，击退三波敌人";
                    case 2:return "主引导 · 守城成功，中央交通门已开放";
                    case 3:return "主引导 · 在旧村回收三件组件重建交通门";
                    case 4:return "主引导 · 旧村交通门已开放";
                }
                if(d.siegePreparing)return "防卫倒计时 · 前往北门";
                if(d.level>=20)return "主引导 · 中央交通门可通往中转站";
                if(d.level>=15)return "荒原探索 · 可参加守城或升至20级远行";
                return d.captainBriefingDone?"荒原探索 · 15级可守城，20级开放交通门":"主引导 · 可向城门左侧的队长了解荒原";
            }
        }
        public static void ShowObjective()=>ObjectiveHud.Ensure().Show(Guide,0,0);
    }
}
