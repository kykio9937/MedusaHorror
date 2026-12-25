using System.Collections;
using MedusaHorror.Core;
using MedusaHorror.Player;
using MedusaHorror.UI;
using UnityEngine;
using UnityEngine.UI;

namespace MedusaHorror.Gameplay
{
    public sealed class StationExperience:MonoBehaviour
    {
        public static void Ensure(){if(FindObjectOfType<StationExperience>()==null)new GameObject("StationExperience").AddComponent<StationExperience>();}
        IEnumerator Start()
        {
            while(SceneLoader.IsLoading)yield return null;
            yield return new WaitForSeconds(.8f);
            var player=FindObjectOfType<ThirdPersonController>();var board=FindObjectOfType<TrainBoardPoint>();
            if(player==null||board==null)yield break;
            var dispatcher = GameObject.Find("StationDispatcher");
            if (dispatcher && !dispatcher.GetComponent<StationBriefingPoint>())
                dispatcher.AddComponent<StationBriefingPoint>();
            var kiosk = GameObject.Find("StationReturnGate");
            if (kiosk && !kiosk.GetComponent<StationReturnPoint>())
                kiosk.AddComponent<StationReturnPoint>();
            var notice = board.GetComponent<ProximityNotice>() ?? board.gameObject.AddComponent<ProximityNotice>();
            notice.title="列车入口";
            notice.description="按 F 选择目的地。单程 200 信用点，持票续乘免费。";
            notice.radius=5;
            ShowObjective();
            StoryBanner.Show("城际中转站", TransitJourney.HasTicket ? "车票已保留，前往绿色登车口续乘。" :
                Arrival+"  可向调度员咨询线路，蓝色标记可购买补给。",7);
        }
        public static string Arrival => SaveSystem.Data.fortressOutcome switch
        {
            2 => "堡垒守住了。队长托你核对的那段信号，昨晚也出现在霓虹线。",
            4 => "旧村的备用门接通了。霓虹线能送来药品，站里也在调查一段求援信号。",
            _ => "昨晚的末班车带回了一段反复播放的求援录音。"
        };

        public static string Target
        {
            get
            {
                var train=TrainRide.Instance;
                if(train && train.Riding)
                {
                    if(train.RelayFault)return SaveSystem.Data.trainRelayInspected?"按 F 复位右侧配电终端":"按 F 检查右侧配电终端";
                    return "行驶中 · "+SceneLoader.DisplayName(train.nextScene);
                }
                if(TransitJourney.HasTicket)return "凭票续乘 · "+SceneLoader.DisplayName(TransitJourney.Destination);

                if(Wallet.Coins<TransitJourney.TicketPrice)return "自由探索 · 单程需 200 信用点";
                return "主引导 · 经南端天桥到东站台选乘列车";
            }
        }
        public static void ShowObjective()=>ObjectiveHud.Ensure().Show(Target,0,1);
    }

    public sealed class StationReturnPoint : MonoBehaviour,IInteractable
    {
        public string Hint=>"返程售票机 · 荒原堡垒 200 信用点";
        public bool CanInteract=>!InteractionPanelInput.GameplayBlocked;
        public void Interact()
        {
            var board=FindObjectOfType<TrainBoardPoint>();
            if(board && CanInteract)TrainDestinationPanel.Open(board.stationReturn,TransitJourney.TicketPrice,true);
        }
    }

    public sealed class StationBriefingPoint:MonoBehaviour,IInteractable
    {
        public string Hint=>"调度员林岚 · 询问线路 / 保存进度";
        public bool CanInteract=>!DialogueSystem.IsOpen&&!InputReader.blocked;
        public void Interact()
        {
            if(!CanInteract)return;
            DialogueSystem.Ensure().Play("调度员 · 林岚",new[]{
                QuestSystem.Claimed(StationQuestCatalog.Signal)?"方宁传来的时间戳对上了。我已通知站内安保，这次的呼救是旧录音。":StationExperience.Arrival,
                SaveSystem.Data.neonContractClaimed?"你从街区带回的记录指向异星线。去星门时，留意那串灯光。":
                    "三声短响，一声长响。我们掐断了旧村的接收器，录音还在继续。去霓虹街区的联络台找原始记录吧。",
                "向南上楼，过天桥到东站台。蓝色标记处有食物、净水和急救包。绿色登车口可选线路，返程售票机也能买回堡垒的票。每程 200 信用点。",
                "中途停车就检查车厢右侧的配电终端，再按 F 复位。车票可以续用，从车头撤回站台会退票。"
            },()=>{
                SaveSystem.Data.stationBriefingRead=true;
                SaveSystem.Save();
                bool saved=CheckpointSystem.Capture("中转站 · 林岚");
                StationExperience.ShowObjective();
                LootToast.Show(saved?"线路说明已记录 · 检查点已保存":"检查点保存失败");
            });
        }
    }
    public sealed class NeonTrainArrival:MonoBehaviour
    {
        IEnumerator Start()
        {
            while(SceneLoader.IsLoading)yield return null;
            var upper=System.Array.Find(FindObjectsOfType<SkyportLift>(),lift=>lift.upper);
            var player=FindObjectOfType<MedusaHorror.Player.ThirdPersonController>();
            if(upper&&player&&!CheckpointSystem.Restoring){
                var cc=player.GetComponent<CharacterController>();cc.enabled=false;
                player.transform.position=upper.Landing+Vector3.forward*2;
                player.SetYaw(180);player.ResetVerticalMotion();cc.enabled=true;
            }
            yield return new WaitForSeconds(1);
            StoryBanner.Show("霓虹站 · 抵达", "按 F 乘电梯下楼，沿大道进入街区。异星线收到三短一长的求救信号，联络台可调查来源。",7);
        }
    }
}
