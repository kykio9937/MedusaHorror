using System.Collections;
using System.Collections.Generic;
using MedusaHorror.Core;
using MedusaHorror.Player;
using MedusaHorror.UI;
using UnityEngine;
using UnityEngine.AI;

namespace MedusaHorror.Gameplay
{
    /// <summary>W4 委托只保存事实进度；共用街区终端与存档中的记录进度。</summary>
    public sealed class NeonExperience : MonoBehaviour
    {
        public static NeonExperience Instance { get; private set; }
        public readonly List<NeonMissionPoint> Points = new List<NeonMissionPoint>();
        public const string ApartmentId = "W4_Apartment_7B";
        public const int HousingGrant = 800;
        public static bool ApartmentOwned => SaveSystem.Data.houses.Contains(ApartmentId);
        public static bool ExplorationDone => (SaveSystem.Data.neonScavengeMask & 28) == 28;
        public static bool MainComplete => ExplorationDone && ApartmentOwned;
        HousePurchase apartment;

        public static string MainObjective
        {
            get
            {
                int mask = SaveSystem.Data.neonScavengeMask;
                if ((mask & 4) == 0) return "主线 · 到西市查看配送柜";
                if ((mask & 8) == 0) return "主线 · 到北环查看急救柜";
                if ((mask & 16) == 0) return "主线 · 到东码头查看储水柜";
                if (ApartmentOwned) return "主线完成 · 已在霓虹街区安家";
                var home = Instance ? Instance.apartment : null;
                int price = Pricing.Apply(home ? home.price : HousingGrant);
                return "主线 · 整备街西侧一层，购买公寓 7B\n房价 " + price + " · 余额 " + Wallet.Coins;
            }
        }

        public Transform MainTarget
        {
            get
            {
                foreach (var point in Points)
                    if (point.id >= 6 && point.id <= 8 && point.HasSupply) return point.transform;
                return ExplorationDone && !ApartmentOwned && apartment ? apartment.transform : null;
            }
        }

        void GrantHousingSupport()
        {
            var data = SaveSystem.Data;
            if (!ExplorationDone || ApartmentOwned || data.neonHousingGrantReceived) return;
            data.neonHousingGrantReceived = true;
            Wallet.Add(HousingGrant);
            SaveSystem.Save();
            LootToast.Show("城区走访完成 · 置业补助 +800 信用点");
        }

        public static bool RelaysDone => (SaveSystem.Data.neonRelayMask & 3) == 3;
        public static bool ReadyToClaim => SaveSystem.Data.neonContractAccepted && RelaysDone;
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
            foreach (var house in FindObjectsOfType<HousePurchase>())
                if (house.houseId == ApartmentId) { apartment = house; break; }
            GrantHousingSupport();
            ShowObjective();
            if (!FindObjectOfType<NeonTrainArrival>() && !MainComplete)
                StoryBanner.Show("霓虹街区 · 安家", "走访西市、北环和东码头，领取置业补助。7B 在整备街西侧一层。", 7);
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
                    lines=new[]{QuestSystem.Claimed(StationQuestCatalog.Signal)?"方宁发来的波形和北端记录吻合。七分钟前，备用线路就重播了小满的旧录音。有人想在停电时把人引向轨道。":"这里是街区联络台。这是一份可选委托；你可以随时中断去探索或撤离。北侧停电后，巡防队认为西市商会挪用了备用线路，商会要求核对供电记录。",
                        "支线：调查西侧供电记录和北侧信号记录，核对双方说法，再回来报告。报酬600信用点和180经验。",
                        "按 F 读取终端即可，不需要购买商店装备。右侧目标卡会提示下一步，小地图会标出调查点。",
                        "出发前可取旁边的巡防应急补给，内有200信用点，每份存档只能领取一次。返程车票也要200信用点，请预留费用。"};
                else if(ReadyToClaim&&!data.neonContractClaimed)
                    lines=new[]{"两份记录表明，备用线路被异星接入端的信号占用。巡防队将撤销对西市商会的限制。",
                        "报酬已准备好。接下来可以在黑刃工坊或义体门诊整备，再前往南港航站楼，购票前往异星之门。"};
                else lines=new[]{data.neonContractClaimed?"感谢支援。异星之门的线路值得调查；南港空轨可直达异星或堡垒，单程200信用点。商店、公寓和应急补给仍可查看。":CurrentObjective(),"这里随时可以查看委托和保存检查点。已读取的记录会保留，无需从头重做。"};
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
                GrantHousingSupport();
                CheckpointSystem.Capture("城区走访 · " + id);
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
            StoryBanner.Show("终端记录",id==1?"西市商会记录：求援声在商会切换电源前就占用了备用线路。":"巡防队记录：来自异星线路的三短一长脉冲早于商会切换电源。",5);
            CheckpointSystem.Capture("街区信号调查");ShowObjective();
        }
        public string CurrentObjective()
        {
            var d=SaveSystem.Data;
            if(d.neonContractClaimed)return "自由探索 / 生存 · 补给、整备或撤离";
            if(!d.neonContractAccepted)return "自由探索 · 街区联络台可保存进度";
            if(!RelaysDone)return "信号调查 · "+((d.neonRelayMask&1)==0?"西侧供电记录":"北侧信号记录")+"（地图标记）";
            return "调查完成 · 返回联络台提交报告";
        }
        public void ShowObjective()
        {
            if(!SaveSystem.Data.neonContractAccepted||SaveSystem.Data.neonContractClaimed)
            {ObjectiveHud.Ensure().Show(CurrentObjective(),0,0);return;}
            int mask=SaveSystem.Data.neonRelayMask;
            ObjectiveHud.Ensure().Show(CurrentObjective(),(mask&1)+((mask>>1)&1),2);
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
}
