using UnityEngine;

namespace MedusaHorror.Gameplay
{
    /// <summary>W1 objective state: collect 5 key items, then the exit stargate unlocks.</summary>
    public static class W1ObjectiveState
    {
        public const int Total = 5;
        static readonly System.Collections.Generic.HashSet<string> Collected = new System.Collections.Generic.HashSet<string>();
        public static int Count => Collected.Count;
        public static bool Complete { get { var r=IsolationRoute.Active;return r ? r.Ready(0)&&r.Ready(1) : Count >= Total; } }

        public static void Reset() { Collected.Clear(); }

        public static void Collect(string label)
        {
            if (!Collected.Add(label)) return;
            if(IsolationRoute.Active)return;
            LootToast.Show("获得：" + label + "（" + Count + "/" + Total + "）");
            if (Count < Total) return;
            var portals = Object.FindObjectsOfType<MedusaHorror.Gameplay.ExitPortal>(true);
            foreach (var p in portals) p.requireActivation = false;
            LootToast.Show("物品已集齐 · 在控制台接通备用电源");
        }
    }

    /// <summary>Trigger pickup that feeds W1ObjectiveState.</summary>
    [RequireComponent(typeof(Collider))]
    public class W1ObjectivePickup : MonoBehaviour, IInteractable
    {
        public string label = "线索";
        public float spinSpeed = 60f;
        bool _taken;
        public LevelGoalPoint goal;
        public string Hint => "拾取「" + label + "」 · 医院线索";
        public bool CanInteract => !_taken && !MedusaHorror.Player.InputReader.blocked;

        public string legacyLabel;
        int index=-1;
        void Awake()
        {
            if(!IsolationRoute.Active)return;
            index=System.Array.IndexOf(IsolationRoute.Active.items,this);
            legacyLabel=label;
            if(index>=0)label=new[]{"值班室钥匙","医疗人员权限卡","应急医疗箱","备用保险丝","研究员工作日志"}[index];
        }
        void Reset() { GetComponent<Collider>().isTrigger = true; }

        void Update()
        {
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        }

        public void RestoreCollected()
        {
            _taken=true;W1ObjectiveState.Collect(label);
            if(goal!=null&&goal.owner!=null)goal.owner.CompletePoint(goal);
            gameObject.SetActive(false);
        }
        public void Interact()
        {
            if (!CanInteract) return;
            if(index==1&&!IsolationRoute.Active.Taken(0)){LootToast.Show("卡盒上了锁，先找到值班室钥匙。");return;}
            _taken = true;
            W1ObjectiveState.Collect(label);
            if (goal != null && goal.owner != null) goal.owner.CompletePoint(goal);
            if(index>=0){
                string[] notes={"钥匙上刻着「值班室 · 07」。广播又响了三短一长。","钥匙打开了值班室的卡盒。这张卡可以解除消防梯封锁。","已收好一份急救包。受伤后打开 Tab 背包使用，可恢复 45 点生命。","备用保险丝完好。配电柜贴着便条「重启码见值班日志」。","第七号研究计划，重启码 0713。隔离舱与安全门共用电源，请勿同时开启。"};
                MedusaHorror.UI.StoryBanner.Show(label,notes[index],6);
                if(index==2){
                    MedusaHorror.Core.Inventory.Add("supply_medkit","急救包",1,"恢复45生命","消耗");
                    gameObject.SetActive(false);
                    return;
                }
            }
            string id = "hospital_clue_" + label;
            if (MedusaHorror.Core.Inventory.Count(id) == 0)
                MedusaHorror.Core.Inventory.Add(id, label, 1, "隔离设施物品。打开任务面板查看使用位置。", "任务");
            gameObject.SetActive(false);
        }
    }
}
