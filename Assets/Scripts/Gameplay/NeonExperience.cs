using System.Collections;
using System.Collections.Generic;
using MedusaHorror.Core;
using MedusaHorror.Player;
using MedusaHorror.UI;
using UnityEngine;
using UnityEngine.AI;

namespace MedusaHorror.Gameplay
{
    /// <summary>W4 委托只保存事实进度；每次进场从进度重建终端和未击败敌人。</summary>
    public sealed class NeonExperience : MonoBehaviour
    {
        public static NeonExperience Instance { get; private set; }
        public readonly List<NeonMissionPoint> Points = new List<NeonMissionPoint>();
        public readonly List<Monster> Guards = new List<Monster>();
        readonly List<int> _guardIds = new List<int>();

        bool _ready;
        readonly List<Monster> _roamers = new List<Monster>();
        readonly float[] _respawnAt = new float[4];
        public static bool RelaysDone => (SaveSystem.Data.neonRelayMask & 3) == 3;
        public static bool GuardsDone => (SaveSystem.Data.neonGuardMask & 7) == 7;
        public static bool ReadyToClaim => SaveSystem.Data.neonContractAccepted && RelaysDone && GuardsDone;
        public static void Ensure()
        {
            if(FindObjectOfType<NeonExperience>()==null)new GameObject("NeonExperience").AddComponent<NeonExperience>();
        }
        void Awake(){Instance=this;}
        void OnDestroy(){if(Instance==this)Instance=null;}
        IEnumerator Start()
        {
            while(SceneLoader.IsLoading||CheckpointSystem.Restoring)yield return null;
            yield return new WaitForSeconds(.6f);
            // 点位由编辑器在真实场景中验收；若资源缺失仍保留可替换终端。
            AddPoint(0,"街区联络台",new Vector3(-18,1,-58.5f),"Transit/DispatchTerminal");
            AddPoint(1,"西侧供电记录",new Vector3(-27,1,-37),"Transit/RelayTerminal");
            AddPoint(2,"北侧信号记录",new Vector3(-24,1,-16),"Transit/RelayTerminal");
            AddPoint(3,"巡防应急补给",new Vector3(-21,1,-51),"Transit/RelayTerminal");
            AddPoint(4,"旧街补给箱",new Vector3(-3,1,-30),"Transit/RelayTerminal");
            AddPoint(5,"北侧遗留补给",new Vector3(-12,1,-2),"Transit/RelayTerminal");
            AddPoint(6,"西市配送柜",new Vector3(-77,1,-32),"Transit/RelayTerminal");
            AddPoint(7,"北环急救柜",new Vector3(-39,1,48),"Transit/RelayTerminal");
            AddPoint(8,"东码头储水柜",new Vector3(54,1,16),"Transit/RelayTerminal");
            for(int i=0;i<_respawnAt.Length;i++)_roamers.Add(null);
            _ready=true;RebuildGuards();ShowObjective();
            if(!FindObjectOfType<NeonTrainArrival>())StoryBanner.Show("霓虹街区 · 自由探索","这里可以自由探索、搜集补给、整备或撤离。北侧街巷有污染体；联络台提供可选委托，不影响任何出口。南港空轨可直达异星或堡垒，单程200信用点。",7);
        }
        void AddPoint(int id,string label,Vector3 desired,string resource)
        {
            if(!FindFloor(desired,out var floor))
            {Debug.LogError("霓虹委托点缺少可达地面："+label);return;}
            var prefab=Resources.Load<GameObject>(resource);
            var go=prefab!=null?Instantiate(prefab):GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name="NeonMission_"+id;go.transform.SetParent(transform,false);go.transform.position=floor;go.transform.rotation=Quaternion.Euler(0,90,0);
            var point=go.AddComponent<NeonMissionPoint>();point.id=id;point.label=label;Points.Add(point);
        }
        public static bool FindFloor(Vector3 desired,out Vector3 floor)
        {
            floor=desired;
            if(!NavMesh.SamplePosition(desired,out var nav,5,NavMesh.AllAreas))return false;
            // 使用导航表面附近的物理地面，避免把箱顶、屋顶当成地板。
            float best=3;bool found=false;
            foreach(var hit in Physics.RaycastAll(nav.position+Vector3.up*.35f,Vector3.down,2,~0,QueryTriggerInteraction.Ignore))
                if(hit.normal.y>.7f&&hit.collider.GetComponentInParent<ThirdPersonController>()==null&&hit.distance<best)
                {floor=hit.point;best=hit.distance;found=true;}
            return found;
        }
        public void Interact(int id,bool reviewContract=false)
        {
            if(InputReader.blocked||SceneLoader.IsLoading||(GameFlow.Instance!=null&&!GameFlow.Instance.IsRunning))return;
            if(id==0&&!reviewContract){NeonContractPanel.Open(this);return;}
            if(id==0)
            {
                var data=SaveSystem.Data;
                string[] lines;
                if(!data.neonContractAccepted)
                    lines=new[]{QuestSystem.Claimed(StationQuestCatalog.Signal)?"方宁发来的波形和北端记录吻合。七分钟前，备用线路就重播了小满的旧录音。有人想在停电时把人引向轨道。":"这里是街区联络台。这是一份可选委托；你可以随时中断去探索或撤离。北侧终端出现了与荒原石化污染相同的脉冲。",
                        "支线：调查西侧供电记录和北侧信号记录，清除异常信号吸引的三只污染体，再回来报告。报酬600信用点和180经验。",
                        "按 F 读取终端即可，不需要购买商店装备。右侧目标卡会提示下一步，小地图会标出调查点。",
                        "出发前可取旁边的巡防应急补给，内有200信用点，每份存档只能领取一次。返程车票也要200信用点，请预留费用。"};
                else if(ReadyToClaim&&!data.neonContractClaimed)
                    lines=new[]{"污染信号已切断，商户可以恢复供电。记录显示信号并不来自城市，而是从异星接入线路传来。",
                        "报酬已准备好。接下来可以在黑刃工坊或义体门诊整备，再前往南港航站楼，购票前往异星之门。"};
                else lines=new[]{data.neonContractClaimed?"感谢支援。异星之门的线路值得调查；南港空轨可直达异星或堡垒，单程200信用点。商店、公寓和应急补给仍可查看。":CurrentObjective(),"这里随时可以查看委托和保存检查点。调查与击败的目标会保留，无需从头重做。"};
                DialogueSystem.Ensure().Play("霓虹街区 · 联络员",lines,()=>{
                    data.neonContractAccepted=true;
                    if(ReadyToClaim&&!data.neonContractClaimed)
                    {
                        data.neonContractClaimed=true;Wallet.Add(600);Progression.AddXp(180);
                        LootToast.Show("可选支线完成 · +600信用点 · +180经验");
                    }
                    SaveSystem.Save();CheckpointSystem.Capture("街区联络台");ShowObjective();
                });return;
            }
            if(id==3)
            {
                if(SaveSystem.Data.neonEmergencySupplyTaken){LootToast.Show("应急补给已领取");return;}
                SaveSystem.Data.neonEmergencySupplyTaken=true;Wallet.Add(200);SaveSystem.Save();
                CheckpointSystem.Capture("巡防应急补给");LootToast.Show("应急补给 · +200信用点 · 请预留返程车费");return;
            }
            if(id>=6&&id<=8)
            {
                int flag=1<<(id-4);
                if((SaveSystem.Data.neonScavengeMask&flag)!=0){LootToast.Show("柜内已空");return;}
                SaveSystem.Data.neonScavengeMask|=flag;
                string item=id==6?"口粮":id==7?"急救包":"净水";
                Inventory.Add(id==6?"supply_food":id==7?"supply_medkit":"supply_water",item,id==7?1:2,"在背包中使用恢复状态","消耗");
                StoryBanner.Show(item+(id==7?" ×1":" ×2"),id==6?"配送单：北环医护站已停电，药品暂存北环急救柜。":id==7?"值班记录：求救声每隔七分钟重复一次。最后一辆送水车去了东码头。":"船员留言：三短一长。那是异星先遣队的呼号，南港应该还留着录音。",5);
                return;
            }
            if(id==4||id==5)
            {
                int supplyBit=1<<(id-4);
                if((SaveSystem.Data.neonScavengeMask&supplyBit)!=0){LootToast.Show("这处补给已经取走了");return;}
                SaveSystem.Data.neonScavengeMask|=supplyBit;Wallet.Add(150);
                if(PlayerSurvival.Instance) SaveSystem.Data.health=Mathf.Min(PlayerSurvival.Instance.MaxHealth,SaveSystem.Data.health+35);
                SaveSystem.Save();LootToast.Show("探索补给 · +150信用点 · 恢复生命");return;
            }
            if(id<1||id>2||!SaveSystem.Data.neonContractAccepted){LootToast.Show("可选调查 · 联络台提供信号解码权限");return;}
            int bit=1<<(id-1);
            if((SaveSystem.Data.neonRelayMask&bit)!=0){LootToast.Show("记录已读取 · "+CurrentObjective());return;}
            SaveSystem.Data.neonRelayMask|=bit;SaveSystem.Save();
            StoryBanner.Show("终端记录",id==1?"西侧断电后，求援声还在响。它借用了备用线路。":"北侧接收记录里有三短一长的脉冲。发信端在异星线路上。",5);
            RebuildGuards();CheckpointSystem.Capture("街区信号调查");ShowObjective();
        }
        public GameObject infectedModel;
        public RuntimeAnimatorController infectedMotion;
        void PrepareBody(GameObject go)
        {
            if(!infectedModel||!infectedMotion)return;
            var model=Instantiate(infectedModel,go.transform,false);
            var actor=model.GetComponentInChildren<Animator>();
            actor.runtimeAnimatorController=infectedMotion;
            actor.applyRootMotion=false;
            foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
            var body=go.AddComponent<CapsuleCollider>();
            body.isTrigger=true;body.center=Vector3.up*.95f;body.height=1.9f;body.radius=.53f;
            model.AddComponent<NeonInfectedMotion>().actor=actor;
        }
        void RebuildGuards()
        {
            if(!RelaysDone||SaveSystem.Data.neonContractClaimed||Guards.Count>0)return;
            for(int i=0;i<3;i++)
            {
                if((SaveSystem.Data.neonGuardMask&(1<<i))!=0)continue;
                if(!FindFloor(new Vector3(-21+i*3,1,-2),out var floor))
                {Debug.LogError("霓虹污染体缺少导航地面："+i);continue;}
                var go=new GameObject("NeonPollutedGuard_"+i);go.SetActive(false);go.transform.SetParent(transform,false);go.transform.position=floor;
                PrepareBody(go);
                var monster=go.AddComponent<Monster>();monster.displayName=i==2?"脉冲污染体 · 核心":"脉冲污染体";
                monster.maxHealth=i==2?210:110;monster.detectRange=13;monster.loseRange=24;
                monster.chaseSpeed=i==2?2.4f:3.1f;monster.damage=i==2?14:9;monster.attackInterval=i==2?2.6f:2;
                monster.coinReward=0;monster.xpReward=0;go.SetActive(true);
                monster.respectWalls=true;
                int guardId=i;monster.Died+=dead=>GuardDefeated(dead,guardId);
                var leash=go.AddComponent<NeonThreatLeash>();leash.home=floor;
                Guards.Add(monster);_guardIds.Add(i);
            }
        }
        void Update()
        {
            if(!_ready||SceneLoader.IsLoading||CheckpointSystem.Restoring)return;
            UpdateRoamers();


        }
        void GuardDefeated(Monster dead,int id)
        {
            if(!dead.IsDead||(SaveSystem.Data.neonGuardMask&(1<<id))!=0)return;
            SaveSystem.Data.neonGuardMask|=1<<id;
            int index=Guards.IndexOf(dead);if(index>=0){Guards.RemoveAt(index);_guardIds.RemoveAt(index);}
            SaveSystem.Save();ShowObjective();
            if(GuardsDone)StoryBanner.Show("支线可交付","污染体已清除。愿意的话可返回联络台提交记录，领取报酬。",5);
        }
        public string CurrentObjective()
        {
            var d=SaveSystem.Data;
            if(d.neonContractClaimed)return "自由探索 / 生存 · 补给、整备或撤离";
            if(!d.neonContractAccepted)return "自由探索 · 街区联络台可保存进度";
            if(!RelaysDone)return "信号调查 · "+((d.neonRelayMask&1)==0?"西侧供电记录":"北侧信号记录")+"（地图标记）";
            if(!GuardsDone)return "清除污染体 · 北侧接入区";
            return "巡防完成 · 返回联络台领取报酬";
        }
        public void ShowObjective()
        {
            if(!SaveSystem.Data.neonContractAccepted||SaveSystem.Data.neonContractClaimed)
            {ObjectiveHud.Ensure().Show(CurrentObjective(),0,0);return;}
            int count=(SaveSystem.Data.neonGuardMask&1)+((SaveSystem.Data.neonGuardMask>>1)&1)+((SaveSystem.Data.neonGuardMask>>2)&1);
            ObjectiveHud.Ensure().Show(CurrentObjective(),RelaysDone?count:((SaveSystem.Data.neonRelayMask&1)+((SaveSystem.Data.neonRelayMask>>1)&1)),RelaysDone?3:2);
        }
        void UpdateRoamers()
        {
            if(InputReader.blocked||(GameFlow.Instance!=null&&!GameFlow.Instance.IsRunning))return;
            var player=PlayerRef.Transform;if(player==null)return;
            for(int i=0;i<_respawnAt.Length;i++)
            {
                var home=i switch {0=>new Vector3(2,1,-34),1=>new Vector3(-5,1,6),2=>new Vector3(-72,1,-28),_=>new Vector3(48,1,12)};
                if(_roamers[i]!=null)continue;
                if(_respawnAt[i]==0)_respawnAt[i]=Time.time+3;
                if(Time.time<_respawnAt[i])continue;
                float distance=Vector3.Distance(home,player.position);
                if(distance<16||distance>55)continue; // 不在玩家眼前补刷。
                if(!FindFloor(home,out var floor))continue;
                var go=new GameObject("NeonRoamer_"+i);go.SetActive(false);go.transform.SetParent(transform,false);go.transform.position=floor;
                PrepareBody(go);
                var monster=go.AddComponent<Monster>();monster.displayName="街巷污染体";monster.maxHealth=95;monster.detectRange=11;monster.loseRange=19;monster.coinReward=40;monster.xpReward=30;
                monster.respectWalls=true;
                int roamerId=i;monster.Died+=dead=>_respawnAt[roamerId]=Time.time+90;
                go.SetActive(true);var leash=go.AddComponent<NeonThreatLeash>();leash.home=floor;
                _roamers[i]=monster;_respawnAt[i]=Time.time+90;
            }
        }
    }
    public sealed class NeonMissionPoint : MonoBehaviour,IInteractable
    {
        public int id;public string label;
        public string Hint=>label+(id==0?" · 可选委托 / 保存进度":id>=3?" · 领取补给":" · 读取记录");
        public bool CanInteract=>NeonExperience.Instance!=null&&!InteractionPanelInput.GameplayBlocked;
        public bool IsCurrentTarget=>id==0?(SaveSystem.Data.neonContractAccepted&&NeonExperience.ReadyToClaim&&!SaveSystem.Data.neonContractClaimed):id>=3?false:SaveSystem.Data.neonContractAccepted&&(SaveSystem.Data.neonRelayMask&(1<<(id-1)))==0;
        public bool HasSupply=>id==3?!SaveSystem.Data.neonEmergencySupplyTaken:(id>=4&&id<=8)&&(SaveSystem.Data.neonScavengeMask&(1<<(id-4)))==0;
        public void Interact(){if(CanInteract)NeonExperience.Instance.Interact(id);}
    }
    // 污染体停留在北侧危险区域，不把敌人带入商店与出生区。
    [DefaultExecutionOrder(-20)] public sealed class NeonThreatLeash:MonoBehaviour
    {
        public Vector3 home;
        void Update()
        {
            var player=PlayerRef.Transform;
            var agent=GetComponent<NavMeshAgent>();
            var monster=GetComponent<Monster>();if(monster==null||monster.IsDead)return;
            if(InputReader.blocked||SceneLoader.IsLoading||(GameFlow.Instance!=null&&!GameFlow.Instance.IsRunning))
            {monster.enabled=false;if(agent!=null&&agent.isOnNavMesh)agent.isStopped=true;return;}
            bool retreat=transform.position.z < -42||(player!=null&&player.position.z < -44)||Vector3.Distance(transform.position,home)>24;
            monster.enabled=!retreat;
            if(!retreat)return;
            if(agent!=null&&agent.isOnNavMesh){agent.isStopped=false;agent.SetDestination(home);}
        }
    }
}
