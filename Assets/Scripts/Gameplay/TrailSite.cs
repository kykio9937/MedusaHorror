using UnityEngine;
using MedusaHorror.Core;
using MedusaHorror.UI;

namespace MedusaHorror.Gameplay
{
    public sealed class TrailSite : MonoBehaviour, IInteractable
    {
        const int WarehouseSupplies = 1 << 6;
        public enum SiteKind { Checkpoint, Watchtower, RadioTower, Warehouse, Nest, Survivor }
        public SiteKind kind;
        public int bit;
        public string label;
        public string Hint => kind==SiteKind.RadioTower?"通讯设施 · 安装保险丝":kind==SiteKind.Survivor?"受伤巡逻员 · 使用急救包救援":kind==SiteKind.Nest?"巢穴控制核心 · 清理外围怪物后关闭":label+" · 调查";
        public bool Completed=>(SaveSystem.Data.trailMask&(1<<bit))!=0;
        public static bool Ready(int bit)=>(SaveSystem.Data.trailMask&(1<<bit))!=0;
        public static string PreparationSummary=>"通讯"+(Ready(2)?"已恢复":"待修复")+" · 能源"+(Ready(3)?"已回收":"待搜集")+" · 救援"+(Ready(5)?"已完成":"待支援");
        void Start()
        {
            if (kind == SiteKind.Nest && !GetComponent<SiegeNest>()) gameObject.AddComponent<SiegeNest>();
        }

        public bool CanInteract => !DialogueSystem.IsOpen && !SceneLoader.IsLoading;
        public static int CompletedCount => CountBits(SaveSystem.Data.trailMask);
        static int CountBits(int value){int count=0;while(value>0){count+=value&1;value>>=1;}return count;}
        public static string Journal(){return "外围探索：已完成 "+CompletedCount+" / 6 个区域。检查站、哨塔、通讯塔、仓库、巢穴和幸存者小屋会影响攻城准备。\n"+PreparationSummary+"\n仓库提供保险丝和零件。通讯塔消耗保险丝。救援消耗急救包。巢穴清理减少第二波敌人。";}
        public void Interact()
        {
            if(!CanInteract)return;
            var data = SaveSystem.Data;
            bool suppliesMissing = kind == SiteKind.Warehouse &&
                (data.siegePreparationMask & WarehouseSupplies) == 0;
            if (Completed && !suppliesMissing)
            {
                LootToast.Show(label + " 已调查");
                return;
            }
            if (data.fortressOutcome != 0)
            {
                LootToast.Show("战前准备已结束。");
                return;
            }
            if (kind == SiteKind.RadioTower && !Inventory.RemovePending("siege_fuse"))
            {
                LootToast.Show("需要仓库中的保险丝，按 I 查看外围任务。");
                return;
            }
            if (kind == SiteKind.Survivor && !Inventory.RemovePending("supply_medkit"))
            {
                LootToast.Show("需要一份急救包，堡垒商人或外围仓库有补给。");
                return;
            }
            if (kind == SiteKind.Nest && (!TryGetComponent<SiegeNest>(out var nest) || !nest.Cleared))
            {
                LootToast.Show("先清理巢穴守卫，再关闭核心。");
                return;
            }

            bool firstVisit = !Completed;
            data.trailMask |= 1 << bit;
            if (suppliesMissing)
            {
                data.siegePreparationMask |= WarehouseSupplies;
                if (!Ready(2)) Inventory.AddPending("siege_fuse", "通讯保险丝", 1, "用于外围通讯塔", "任务");
                Inventory.AddPending("metal_parts", "金属零件", 6, "用于护罩节点应急维修", "材料");
                Inventory.AddPending("supply_medkit", "急救包", 1, "恢复45生命", "消耗");
                Inventory.AddPending("supply_food", "口粮", 1, "恢复饱食", "消耗");
            }
            if (firstVisit)
            {
                data.coins += 30;
                Progression.AddXp(60);
                Wallet.Notify();
            }
            else SaveSystem.Save();
            Inventory.Notify();
            StoryBanner.Show(label, firstVisit ? "调查完成 · 获得30信用点与60经验。" + PreparationSummary : "战备物资已补领。", 5);
            ObjectiveHud.Ensure().Show("外围探索 " + CompletedCount + " / 6 · 返回堡垒与队长确认攻城", 0, 0);
        }
    }
}
