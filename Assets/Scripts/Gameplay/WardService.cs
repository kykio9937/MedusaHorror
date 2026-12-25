using UnityEngine;
using MedusaHorror.Core;
using MedusaHorror.UI;
using MedusaHorror.Player;

namespace MedusaHorror.Gameplay
{
    public sealed class WardService : MonoBehaviour, IInteractable
    {
        public enum Use { Gate, Pump, Garden, Generator, Depot, Patrol, Beacon, Bunk, Dispatch, Lamp, Shop }
        public Use service;
        public Transform shutter;
        public WardService control;
        public Light beam;
        public bool Raised { get; private set; }
        Vector3 closed;
        float next;
        const string Job = "ward_power";
        static readonly string[] labels = { "升起北门", "净水井 · 饮水", "温床 · 采收口粮", "检查备用发电机", "军械库 · 补充弹药", "北门岗 · 查看布防", "角台 · 查看战况", "营房 · 急救", "值班台 · 接取可选巡检", "探照灯", "集市 · 购买补给" };
        public bool CanInteract => !DialogueSystem.IsOpen && !SceneLoader.IsLoading;
        public string Hint {
            get {
                if(control)return control.Hint;
                if(service==Use.Gate && Raised) return "降下北门";
                if(service==Use.Lamp) return beam.enabled?"关闭探照灯":"开启探照灯";
                if(service==Use.Dispatch && QuestSystem.Accepted(Job))return QuestSystem.Ready(Job)&&!QuestSystem.Claimed(Job)?"提交供电记录":"值班台 · 城防简报";
                if(Time.time<next)return labels[(int)service]+" · "+Mathf.CeilToInt(next-Time.time)+" 秒";
                return labels[(int)service];
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register(){
            QuestSystem.Register(new QuestDef{id=Job,title="夜班巡检",npcName="北门值班台",kind=QuestKind.Reach,targetTag="ward_online",need=1,rewardCoins=80,rewardXp=100,desc="检查南墙内侧菜园旁的备用发电机，恢复净水井供电后返回北门内的值班台。"});
        }
        void Awake(){ if(shutter)closed=shutter.position; }
        bool Occupied(){
            // Move can run earlier in this frame than the next physics sync.
            var player=FindObjectOfType<ThirdPersonController>();
            if(player){
                var p=player.transform.position-closed;
                if(Mathf.Abs(p.x)<4.85f && Mathf.Abs(p.z)<1.4f && p.y>-4.5f && p.y<3.5f)return true;
            }
            foreach(var c in Physics.OverlapBox(closed, new Vector3(4.65f,3.4f,1.15f),Quaternion.identity,~0,QueryTriggerInteraction.Collide))
                if(c.GetComponentInParent<Monster>())return true;
            return false;
        }
        void Update(){
            if(!shutter)return;
            if(!Raised && shutter.position.y>closed.y && Occupied())Raised=true;
            shutter.position=Vector3.MoveTowards(shutter.position,closed+Vector3.up*(Raised?6.25f:0),3.8f*Time.deltaTime);
        }
        public void Interact(){
            if(!CanInteract || Time.time<next)return;
            if(control){control.Interact();return;}
            var d=SaveSystem.Data;
            switch(service){
                case Use.Gate:
                    if(Raised && Occupied()){LootToast.Show("门下有人，无法降闸");return;}
                    Raised=!Raised;next=Time.time+.4f;return;
                case Use.Dispatch:
                    if(!QuestSystem.Accepted(Job)){QuestSystem.Accept(Job);if(d.wardGeneratorOnline){QuestSystem.Report(QuestKind.Reach,"ward_online");LootToast.Show("已有供电记录，可直接交班");return;}StoryBanner.Show("夜班巡检","南区净水井没电了。去南墙内侧检查发电机，再回北门岗交班。",7);return;}
                    if(QuestSystem.Ready(Job)&&!QuestSystem.Claimed(Job)){QuestSystem.Claim(Job);LootToast.Show("巡检已交班，奖励已结算");return;}
                    StoryBanner.Show("北门值班台",QuestSystem.Claimed(Job)?"供水正常。西侧有集市，东侧可训练和补充弹药。":"检查南区发电机，再回来交班。",6);return;
                case Use.Generator:
                    if(!QuestSystem.Accepted(Job)){
                        d.wardGeneratorOnline=true;SaveSystem.Save();
                        LootToast.Show("净水井供电正常 · 可在北门岗登记巡检");return;
                    }
                    if(!QuestSystem.Ready(Job)&&!QuestSystem.Claimed(Job)){QuestSystem.Report(QuestKind.Reach,"ward_online");LootToast.Show("净水井供电恢复，返回北门岗交班");return;}
                    LootToast.Show("机组运行中，净水井供电正常");return;
                case Use.Garden:
                    if(d.hunger>=100){LootToast.Show("饱食值已满");return;}
                    d.hunger=Mathf.Min(100,d.hunger+30);next=Time.time+120;LootToast.Show("食用蔬菜，恢复饱食");break;
                case Use.Pump:
                    if(!d.wardGeneratorOnline&&!QuestSystem.Ready(Job)&&!QuestSystem.Claimed(Job)){LootToast.Show("水泵停机 · 检查南墙菜园旁的发电机");return;}
                    if(d.thirst>=100){LootToast.Show("饮水值已满");return;}
                    d.thirst=Mathf.Min(100,d.thirst+40);next=Time.time+60;LootToast.Show("已饮用净水");break;
                case Use.Bunk:
                    if(FortressSiege.Instance&&FortressSiege.Instance.Fighting){LootToast.Show("警报期间无法休息");return;}
                    if(!PlayerSurvival.Instance || d.health>=PlayerSurvival.Instance.MaxHealth){LootToast.Show("生命值已满");return;}
                    d.health=Mathf.Min(PlayerSurvival.Instance.MaxHealth,d.health+25);next=Time.time+120;LootToast.Show("包扎完毕");break;
                case Use.Depot:
                    if(d.level<10){LootToast.Show("10 级开放军械库");return;}
                    bool added=false;
                    foreach(var w in FindObjectOfType<ThirdPersonController>().GetComponentsInChildren<PlayerWeapon>(true))
                        if(w.reserveAmmo<240){w.reserveAmmo=Mathf.Min(240,w.reserveAmmo+30);added=true;}
                    if(added)next=Time.time+90;
                    LootToast.Show(added?"已补充训练弹药":"备用弹药已满");return;
                case Use.Shop:SurvivalShop.Open();return;
                case Use.Lamp:beam.enabled=!beam.enabled;return;
                default:
                    StoryBanner.Show("城防通报",FortressSiege.Instance&&FortressSiege.Instance.Fighting?"护罩剩余 "+Mathf.CeilToInt(d.fortressShield)+" · 南侧角台可领弹药，北门小门可出击。":"北门小门常开，东西两侧内梯可登城，15 级起进入战备。",6);return;
            }
            SaveSystem.Save();
        }
    }
}
